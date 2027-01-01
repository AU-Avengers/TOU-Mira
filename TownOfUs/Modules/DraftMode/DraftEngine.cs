using System.Collections;
using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using Reactor.Utilities;
using TownOfUs.Options;
using TownOfUs.Patches.DraftMode;
using TownOfUs.Roles;
using TownOfUs.Roles.Other;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.DraftMode;

public static class DraftEngine
{
    private const float SubmissionGrace = 1f;
    private const float ReadyResendDelay = 2.5f;
    private const float MinShuffleWindow = 5f;
    private const float PostDraftCountdown = 5f;
    private const float DiversityPenalty = 0.3f;

    private static readonly Dictionary<int, DraftCopy> Picked = [];
    private static readonly Dictionary<int, List<ushort>> Offers = [];
    private static readonly Dictionary<int, HashSet<ushort>> Seen = [];
    private static readonly Dictionary<int, int> ShufflesUsed = [];
    private static readonly Dictionary<int, float> AnnouncedAt = [];
    private static readonly HashSet<int> Resent = [];
    private static readonly HashSet<int> DroppedSlots = [];
    private static readonly Dictionary<int, DraftSpreadOffer> SpreadOffers = [];
    private static readonly Dictionary<int, List<RoleAlignment>> LockedOfferFactions = [];
    private static readonly Dictionary<ushort, RoleBehaviour?> Roles = [];

    private static List<DraftCopy> _basePool = [];
    private static List<DraftCopy> _pool = [];
    private static DraftPlan _plan = null!;
    private static bool _running;
    private static int _session;
    private static int _turn;
    private static int _doubleDraftCrewSlotsRemaining;

    private static RoleOptions Opts => OptionGroupSingleton<RoleOptions>.Instance;

    private static RoleBehaviour? RoleOf(ushort id)
    {
        if (!Roles.TryGetValue(id, out var role))
        {
            Roles[id] = role = MiscUtils.GetRegisteredRole((RoleTypes)id);
        }

        return role;
    }

    private static bool Active(int session) => _running && _session == session && DraftManager.IsDraftActive;

    public static void Start(List<PlayerControl> players)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        players = players
            .Where(p => p != null && p.Data != null && !p.Data.Disconnected &&
                       !SpectatorRole.TrackedSpectators.Contains(p.GetBestPlayerDenomination()))
            .ToList();

        Stop();
        _basePool = DraftRolePool.Build();
        if (_basePool.Count == 0)
        {
            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Error, "[DraftEngine] Role pool is empty, starting the game normally");
            Coroutines.Start(StartGame(0f));
            return;
        }

        var slots = Enumerable.Range(1, players.Count).ToArray();
        DraftPlan.Shuffle(slots);
        var playerSlots = new Dictionary<byte, int>();
        for (var i = 0; i < players.Count; i++)
        {
            playerSlots[players[i].PlayerId] = slots[i];
        }

        Roles.Clear();
        _plan = DraftPlan.Create(players.Count, _basePool);
        _pool = [.. _basePool];
        _turn = 0;
        _doubleDraftCrewSlotsRemaining = 0;
        _running = true;

        DraftManager.Begin(playerSlots);
        DraftNetworkHelper.BroadcastStart(playerSlots);
        Coroutines.Start(Run(_session));
    }

    public static void Cancel()
    {
        Stop();
        DraftNetworkHelper.BroadcastCancelDraft();
    }

    public static void OnPick(byte playerId, int index, ushort roleId)
    {
        if (!_running) return;

        var state = DraftManager.GetStateForPlayer(playerId);
        if (state is not { IsPickingNow: true, HasPicked: false } || !Offers.TryGetValue(state.SlotNumber, out var offer)) return;

        var slot = state.SlotNumber;
        if (roleId == 0 && index == offer.Count && Opts.ShowRandomOption)
        {
            var offeredRoles = offer
                .Select(id => _pool.FirstOrDefault(copy => copy.RoleId == id))
                .Where(copy => copy != null)
                .Cast<DraftCopy>()
                .ToList();
            Commit(slot, Choose(offeredRoles, 1).FirstOrDefault(), false);
            return;
        }

        if (index < 0 || index >= offer.Count || offer[index] != roleId)
        {
            Announce(slot);
            return;
        }

        var copy = _pool.FirstOrDefault(x => x.RoleId == roleId);
        if (copy == null)
        {
            Offer(slot);
            return;
        }

        Commit(slot, copy, false);
    }

    public static void RequestShuffle(byte playerId)
    {
        if (!_running) return;

        var state = DraftManager.GetStateForPlayer(playerId);
        if (state is not { IsPickingNow: true, HasPicked: false }) return;

        var slot = state.SlotNumber;
        if (Opts.ShufflesPerPlayer > 0 && ShufflesUsed.GetValueOrDefault(slot) >= Opts.ShufflesPerPlayer) return;

        ShufflesUsed[slot] = ShufflesUsed.GetValueOrDefault(slot) + 1;
        if (DraftManager.TurnTimeLeft < MinShuffleWindow)
        {
            DraftManager.TurnTimeLeft = MinShuffleWindow;
        }

        Offer(slot, isShuffle: true);
    }

    private static void Stop()
    {
        _session++;
        _running = false;
        Picked.Clear();
        Offers.Clear();
        Seen.Clear();
        ShufflesUsed.Clear();
        AnnouncedAt.Clear();
        Resent.Clear();
        DroppedSlots.Clear();
        SpreadOffers.Clear();
        LockedOfferFactions.Clear();
        _doubleDraftCrewSlotsRemaining = 0;
    }

    private static IEnumerator Run(int session)
    {
        var concurrency = Math.Clamp(Opts.ConcurrentPicks, 1, 2);
        while (Active(session))
        {
            PruneGone();
            var pending = DraftManager.States.Where(s => !s.HasPicked && !s.IsDisconnected).Select(s => s.SlotNumber).OrderBy(x => x).ToList();
            if (pending.Count == 0) break;

            _turn++;
            var batch = pending.Take(concurrency).ToList();
            ScheduleSpreadOffers(pending);
            foreach (var slot in batch)
            {
                Seen[slot] = [];
                Offer(slot);
            }

            yield return Wait(batch, session);
            yield return new WaitForSeconds(0.5f);
        }

        if (Active(session))
        {
            Finish();
        }
    }

    private static void ScheduleSpreadOffers(List<int> pending)
    {
        var pendingSet = pending.ToHashSet();
        var picks = Picked.Values.ToList();

        // Keep previously scheduled hostile offers for slots that are still pending.
        var existingHostile = SpreadOffers
            .Where(pair => pendingSet.Contains(pair.Key) &&
                           (pair.Value.Faction == RoleAlignment.Impostor || pair.Value.Faction == RoleAlignment.Neutral))
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        SpreadOffers.Clear();

        var crewCandidates = pending.ToList();
        DraftPlan.Shuffle(crewCandidates);
        var forcedCrewSlots = crewCandidates
            .Take(Math.Min(_doubleDraftCrewSlotsRemaining, pending.Count))
            .ToHashSet();

        foreach (var slot in forcedCrewSlots)
        {
            SpreadOffers[slot] = new DraftSpreadOffer(RoleAlignment.Crewmate, true);
            existingHostile.Remove(slot);
        }

        // Trim any excess scheduled hostile offers (e.g. if an unscheduled pick took one).
        var impNeed = _plan.RemainingSpreadNeed(picks, RoleAlignment.Impostor);
        var neutNeed = _plan.RemainingSpreadNeed(picks, RoleAlignment.Neutral);
        var keptImp = 0;
        var keptNeut = 0;
        foreach (var (slot, offer) in existingHostile.OrderBy(pair => pair.Key))
        {
            if (offer.Faction == RoleAlignment.Impostor && keptImp < impNeed)
            {
                SpreadOffers[slot] = offer;
                keptImp++;
            }
            else if (offer.Faction == RoleAlignment.Neutral && keptNeut < neutNeed)
            {
                SpreadOffers[slot] = offer;
                keptNeut++;
            }
        }

        if (keptImp >= impNeed && keptNeut >= neutNeed)
        {
            return;
        }

        var assignableSlots = pending
            .Where(slot => !forcedCrewSlots.Contains(slot) && !SpreadOffers.ContainsKey(slot))
            .ToList();
        if (assignableSlots.Count == 0)
        {
            return;
        }

        var completedPicks = DraftManager.States.Count(state => state.HasPicked && !state.IsDisconnected);
        var activeSlots = DraftManager.States.Count(state => !state.IsDisconnected);
        var turnPositions = assignableSlots
            .Select(slot => completedPicks + pending.IndexOf(slot) + 1)
            .ToList();
        var offers = _plan.AssignSpreadOffers(
            picks,
            turnPositions,
            activeSlots,
            keptImp,
            keptNeut);
        for (var i = 0; i < assignableSlots.Count; i++)
        {
            if (offers[i] is { } offer)
            {
                SpreadOffers[assignableSlots[i]] = offer;
            }
        }
    }

    private static IEnumerator Wait(List<int> batch, int session)
    {
        var graceUntil = 0f;
        while (Active(session) && batch.Any(IsOpen))
        {
            PruneGone();
            foreach (var slot in batch.Where(IsOpen).ToList())
            {
                var state = DraftManager.GetStateForSlot(slot);
                if (Offers[slot].Count == 0)
                {
                    AutoPick(slot);
                }
                else if (state is not { IsPickerReady: true } && Time.time - AnnouncedAt[slot] > ReadyResendDelay && Resent.Add(slot))
                {
                    Announce(slot);
                }
            }

            if (DraftManager.TurnTimeLeft > 0f)
            {
                graceUntil = 0f;
            }
            else if (graceUntil == 0f)
            {
                graceUntil = Time.time + SubmissionGrace;
            }

            if (DraftManager.TurnTimeLeft <= 0f)
            {
                foreach (var slot in batch.Where(IsOpen).ToList())
                {
                    var state = DraftManager.GetStateForSlot(slot);
                    if (state == null || DraftManager.IsBot(state.PlayerId) || Time.time >= graceUntil)
                    {
                        AutoPick(slot);
                    }
                }
            }

            yield return null;
        }
    }

    private static bool IsOpen(int slot) => DraftManager.GetStateForSlot(slot) is { HasPicked: false, IsDisconnected: false };

    private static void PruneGone()
    {
        foreach (var state in DraftManager.States.Where(s => !DroppedSlots.Contains(s.SlotNumber) && (s.IsDisconnected || DraftManager.IsPlayerGone(s.PlayerId))).ToList())
        {
            Drop(state.SlotNumber);
        }
    }

    private static void Drop(int slot)
    {
        if (!DroppedSlots.Add(slot)) return;

        if (Picked.Remove(slot, out var pickedCopy) && pickedCopy.Weight > 1)
        {
            var extraSeats = pickedCopy.Weight - 1;
            _plan.RemoveCrewSeats(extraSeats);
            _doubleDraftCrewSlotsRemaining = Math.Max(0, _doubleDraftCrewSlotsRemaining - extraSeats);
        }

        Offers.Remove(slot);
        SpreadOffers.Remove(slot);
        LockedOfferFactions.Remove(slot);
        DraftManager.MarkDisconnected(slot);
        _plan.DropSeat([.. Picked.Values]);
        RebuildPool();
        Revalidate();
    }

    private static void RebuildPool()
    {
        _pool = [.. _basePool];
        foreach (var copy in Picked.Values)
        {
            Take(copy);
        }
    }

    private static void Take(DraftCopy copy)
    {
        var index = _pool.FindIndex(x => x.RoleId == copy.RoleId);
        if (index >= 0)
        {
            _pool.RemoveAt(index);
        }

        _pool.RemoveAll(x => Clashes(copy.RoleId, x.RoleId));
    }

    private static bool Clashes(ushort a, ushort b)
    {
        return a != b && RoleOf(a) is { } roleA && RoleOf(b) is { } roleB && MiscUtils.AreRolesExclusive(roleA, roleB);
    }

    private static IEnumerable<DraftCopy> Without(params DraftCopy[] taken)
    {
        var skipped = new HashSet<ushort>();
        foreach (var x in _pool)
        {
            if (taken.Any(t => t.RoleId == x.RoleId && skipped.Add(t.RoleId)))
            {
                continue;
            }

            if (!taken.Any(t => Clashes(t.RoleId, x.RoleId)))
            {
                yield return x;
            }
        }
    }

    private static bool IsLegal(DraftCopy copy, List<DraftCopy> picks)
    {
        return _plan.CanComplete([.. picks, copy], Without(copy));
    }

    private static List<DraftCopy> Legal(int slot, bool respectReserved)
    {
        var concurrent = Offers.Where(o => o.Key != slot).SelectMany(o => o.Value).ToList();
        var picks = Picked.Values.ToList();
        var legal = _pool.GroupBy(x => x.RoleId)
            .Where(g => !respectReserved || g.Count() > concurrent.Count(id => id == g.Key))
            .Select(g => g.First())
            .Where(c => IsLegal(c, picks))
            .ToList();
        var targetCount = Math.Max(1, Opts.OfferedRolesCount);
        var needCrewFallback = legal.Count(copy =>
            !DraftRolePool.IsVanillaRole(copy.RoleId) &&
            DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Crewmate)) < targetCount;
        var needImpFallback = legal.Count(copy =>
            !DraftRolePool.IsVanillaRole(copy.RoleId) &&
            DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Impostor)) < targetCount;

        return legal.Where(copy =>
            !DraftRolePool.IsVanillaRole(copy.RoleId) ||
            (copy.RoleId == (ushort)RoleTypes.Impostor ? needImpFallback : needCrewFallback)).ToList();
    }

    private static int ReservedHostileOffers(int slot)
    {
        return Offers
            .Where(pair => pair.Key != slot && IsOpen(pair.Key))
            .Count(pair => pair.Value.Any(roleId =>
                IsRoleInFaction(roleId, RoleAlignment.Impostor) ||
                IsRoleInFaction(roleId, RoleAlignment.Neutral)));
    }

    private static List<DraftCopy> Offerable(int slot, HashSet<ushort> seen)
    {
        var legal = Legal(slot, true);
        var picks = Picked.Values.ToList();
        var targetCount = Math.Max(1, Opts.OfferedRolesCount);
        var spreadOffer = SpreadOffers.GetValueOrDefault(slot);
        var impostorsLeft = RemainingFactionOffers(slot, RoleAlignment.Impostor);
        var neutralsLeft = RemainingFactionOffers(slot, RoleAlignment.Neutral);

        var activePending = DraftManager.States.Count(s => !s.HasPicked && !s.IsDisconnected);
        var hostileRemaining = _plan.HostileSeatsRemaining(picks);
        var mustFillHostile = hostileRemaining > 0 && activePending <= hostileRemaining;

        var crewChoices = legal
            .Where(copy => DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Crewmate))
            .ToList();
        var impChoices = impostorsLeft > 0
            ? legal.Where(copy => DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Impostor)).ToList()
            : [];
        var neutChoices = neutralsLeft > 0
            ? legal.Where(copy => DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Neutral)).ToList()
            : [];

        if (spreadOffer != null && spreadOffer.Faction == RoleAlignment.Crewmate)
        {
            if (crewChoices.Count > 0)
            {
                return crewChoices;
            }

            SpreadOffers.Remove(slot);
            return UnscheduledOfferable(legal, picks, slot, seen, targetCount, crewChoices, impChoices, neutChoices);
        }

        if (mustFillHostile)
        {
            var neededFactions = new[] { RoleAlignment.Impostor, RoleAlignment.Neutral }
                .Where(faction => _plan.RemainingSpreadNeed(picks, faction) > 0 && RemainingFactionOffers(slot, faction) > 0)
                .OrderByDescending(faction => _plan.RemainingSpreadNeed(picks, faction))
                .ToList();
            var forcedChoices = legal
                .Where(copy => neededFactions.Any(faction => DraftPlan.IsFaction(copy.Alignment, faction)))
                .ToList();
            if (forcedChoices.Count > 0)
            {
                return forcedChoices;
            }
        }

        if (spreadOffer != null)
        {
            var guaranteedChoices = spreadOffer.Faction == RoleAlignment.Impostor
                ? impChoices
                : neutChoices;
            if (guaranteedChoices.Count > 0)
            {
                var offer = new List<DraftCopy>();
                var otherHostileFaction = spreadOffer.Faction == RoleAlignment.Impostor
                    ? RoleAlignment.Neutral
                    : RoleAlignment.Impostor;
                var otherHostileChoices = spreadOffer.Faction == RoleAlignment.Impostor
                    ? neutChoices
                    : impChoices;
                var hasVariety = crewChoices.Count > 0 || otherHostileChoices.Count > 0;
                var guaranteedCount = targetCount <= 2
                    ? 1
                    : Math.Max(2, (targetCount + 1) / 2);
                if (hasVariety)
                {
                    guaranteedCount = Math.Min(guaranteedCount, targetCount - 1);
                }

                var unseenGuaranteed = guaranteedChoices.Where(x => !seen.Contains(x.RoleId)).ToList();
                offer.AddRange(Choose(unseenGuaranteed, guaranteedCount));
                TopUp(offer, guaranteedChoices, guaranteedCount);

                var varietyLimit = targetCount - offer.Count;
                var completedPicks = DraftManager.States.Count(state => state.HasPicked && !state.IsDisconnected);
                var activeSlots = DraftManager.States.Count(state => !state.IsDisconnected);
                if (varietyLimit > 0 && otherHostileChoices.Count > 0 &&
                    _plan.RemainingSpreadNeed(picks, otherHostileFaction) > 0 &&
                    _plan.CanOfferHostileNow(completedPicks + 1, activeSlots, picks, ReservedHostileOffers(slot) + 1) &&
                    (crewChoices.Count == 0 || Random.value < 0.35f))
                {
                    var unseenOther = otherHostileChoices.Where(x => !seen.Contains(x.RoleId)).ToList();
                    offer.AddRange(Choose(unseenOther.Count > 0 ? unseenOther : otherHostileChoices, 1));
                }

                var unseenCrew = crewChoices.Where(x => !seen.Contains(x.RoleId)).ToList();
                TopUp(offer, unseenCrew, targetCount);
                TopUp(offer, crewChoices, targetCount);
                if (offer.Count < targetCount)
                {
                    TopUp(offer, unseenGuaranteed, targetCount);
                    TopUp(offer, guaranteedChoices, targetCount);
                }

                return offer;
            }

            SpreadOffers.Remove(slot);
        }

        return UnscheduledOfferable(legal, picks, slot, seen, targetCount, crewChoices, impChoices, neutChoices);
    }

    private static List<DraftCopy> UnscheduledOfferable(
        List<DraftCopy> legal,
        List<DraftCopy> picks,
        int slot,
        HashSet<ushort> seen,
        int targetCount,
        List<DraftCopy> crewChoices,
        List<DraftCopy> impChoices,
        List<DraftCopy> neutChoices)
    {
        if (legal.Count == 0)
        {
            return legal;
        }

        var completedPicks = DraftManager.States.Count(state => state.HasPicked && !state.IsDisconnected);
        var activeSlots = DraftManager.States.Count(state => !state.IsDisconnected);
        var canOfferHostile = targetCount > 1 &&
            _plan.CanOfferHostileNow(completedPicks + 1, activeSlots, picks, ReservedHostileOffers(slot));

        if (canOfferHostile && (impChoices.Count > 0 || neutChoices.Count > 0))
        {
            var impNeed = impChoices.Count > 0 ? _plan.RemainingSpreadNeed(picks, RoleAlignment.Impostor) : 0;
            var neutNeed = neutChoices.Count > 0 ? _plan.RemainingSpreadNeed(picks, RoleAlignment.Neutral) : 0;
            var totalNeed = impNeed + neutNeed;
            if (totalNeed > 0)
            {
                var hostileChoices = Random.RandomRangeInt(0, totalNeed) < impNeed ? impChoices : neutChoices;
                var maxHostileCards = crewChoices.Count > 0 ? Math.Max(1, targetCount - 1) : targetCount;
                var hostileCount = targetCount >= 3 && hostileChoices.Count >= 2 && Random.value < 0.5f
                    ? Math.Min(maxHostileCards, Math.Max(2, (targetCount + 1) / 2))
                    : 1;
                var offer = new List<DraftCopy>();
                var unseenHostile = hostileChoices.Where(x => !seen.Contains(x.RoleId)).ToList();
                offer.AddRange(Choose(unseenHostile, hostileCount));
                TopUp(offer, hostileChoices, hostileCount);

                var unseenCrew = crewChoices.Where(x => !seen.Contains(x.RoleId)).ToList();
                TopUp(offer, unseenCrew, targetCount);
                TopUp(offer, crewChoices, targetCount);
                if (offer.Count > 0)
                {
                    return offer;
                }
            }
        }

        if (crewChoices.Count > 0)
        {
            return crewChoices;
        }

        var neededFaction = new[] { RoleAlignment.Impostor, RoleAlignment.Neutral }
            .Where(faction => _plan.RemainingSpreadNeed(picks, faction) > 0)
            .OrderByDescending(faction => _plan.RemainingSpreadNeed(picks, faction))
            .FirstOrDefault();
        var neededChoices = legal
            .Where(copy => DraftPlan.IsFaction(copy.Alignment, neededFaction))
            .ToList();
        return neededChoices.Count > 0 ? Choose(neededChoices, 1) : legal;
    }

    private static bool IsRoleInFaction(ushort roleId, RoleAlignment faction) =>
        _basePool.Any(copy => copy.RoleId == roleId && DraftPlan.IsFaction(copy.Alignment, faction));

    private static int RemainingFactionOffers(int slot, RoleAlignment faction)
    {
        var reserved = Offers
            .Where(pair => pair.Key != slot && IsOpen(pair.Key))
            .Count(pair => pair.Value.Any(roleId => IsRoleInFaction(roleId, faction)));
        return Math.Max(0, _plan.RemainingFactionAllowance(Picked.Values.ToList(), faction) - reserved);
    }

    private static DraftCopy LastResortCopy(int slot)
    {
        var picks = Picked.Values.ToList();
        if (SpreadOffers.TryGetValue(slot, out var spreadOffer))
        {
            var requiredRole = _pool.FirstOrDefault(candidate =>
                DraftPlan.IsFaction(candidate.Alignment, spreadOffer.Faction) &&
                (spreadOffer.Faction == RoleAlignment.Crewmate ||
                 _plan.RemainingFactionAllowance(picks, spreadOffer.Faction) > 0));
            if (requiredRole != null)
            {
                return requiredRole;
            }
        }

        var copy = _pool.FirstOrDefault(candidate =>
                       DraftPlan.IsFaction(candidate.Alignment, RoleAlignment.Crewmate)) ??
                   _pool.FirstOrDefault(candidate =>
                       DraftPlan.IsFaction(candidate.Alignment, RoleAlignment.Neutral) &&
                       _plan.RemainingFactionAllowance(picks, RoleAlignment.Neutral) > 0) ??
                   _pool.FirstOrDefault(candidate =>
                       DraftPlan.IsFaction(candidate.Alignment, RoleAlignment.Impostor) &&
                       _plan.RemainingFactionAllowance(picks, RoleAlignment.Impostor) > 0);
        if (copy != null)
        {
            return copy;
        }

        copy = new DraftCopy((ushort)RoleTypes.Crewmate, RoleAlignment.Crewmate, 1, 1);
        _basePool.Add(copy);
        _pool.Add(copy);
        return copy;
    }

    private static List<DraftCopy> Choose(List<DraftCopy> candidates, int count)
    {
        var chosen = new List<DraftCopy>();
        while (chosen.Count < count)
        {
            var remaining = candidates.Where(c => chosen.All(x => x.RoleId != c.RoleId)).ToList();
            if (remaining.Count == 0) break;

            var weights = remaining
                .Select(c => c.Chance * Mathf.Pow(DiversityPenalty, chosen.Count(x => x.Alignment == c.Alignment)))
                .ToList();
            var roll = Random.value * weights.Sum();
            var index = 0;
            while (index < remaining.Count - 1 && (roll -= weights[index]) > 0f)
            {
                index++;
            }

            chosen.Add(remaining[index]);
        }

        return chosen;
    }

    private static void TopUp(List<DraftCopy> chosen, List<DraftCopy> source, int count)
    {
        if (chosen.Count >= count) return;

        var rest = source.Where(x => chosen.All(c => c.RoleId != x.RoleId)).ToList();
        chosen.AddRange(Choose(rest, count - chosen.Count));
    }

    private static List<DraftCopy> RandomCrewBucket(int slot, bool respectReserved)
    {
        return Legal(slot, respectReserved).Where(x => DraftRolePool.Crew.Contains(x.Alignment)).ToList();
    }

    private static List<DraftCopy> RandomImpostorBucket(int slot, bool respectReserved)
    {
        return Legal(slot, respectReserved).Where(x => DraftRolePool.Impostor.Contains(x.Alignment)).ToList();
    }

    private static RoleAlignment FactionOf(RoleAlignment alignment)
    {
        if (DraftPlan.IsFaction(alignment, RoleAlignment.Impostor)) return RoleAlignment.Impostor;
        if (DraftPlan.IsFaction(alignment, RoleAlignment.Neutral)) return RoleAlignment.Neutral;
        return RoleAlignment.Crewmate;
    }

    private static List<DraftCopy> ShuffleWithLockedFactions(
        int slot,
        HashSet<ushort> seen,
        List<RoleAlignment> lockedFactions,
        int impostorsLeft,
        int neutralsLeft)
    {
        var legal = Legal(slot, true);
        var chosen = new List<DraftCopy>();

        foreach (var group in lockedFactions.GroupBy(f => f))
        {
            var faction = group.Key;
            var needed = group.Count();
            if (faction == RoleAlignment.Impostor && impostorsLeft <= 0) continue;
            if (faction == RoleAlignment.Neutral && neutralsLeft <= 0) continue;

            var candidates = legal.Where(x => FactionOf(x.Alignment) == faction).ToList();
            var unseen = candidates.Where(x => !seen.Contains(x.RoleId) && chosen.All(c => c.RoleId != x.RoleId)).ToList();
            chosen.AddRange(Choose(unseen, needed));

            if (chosen.Count(c => FactionOf(c.Alignment) == faction) < needed)
            {
                var remaining = candidates.Where(x => chosen.All(c => c.RoleId != x.RoleId)).ToList();
                chosen.AddRange(Choose(remaining, needed - chosen.Count(c => FactionOf(c.Alignment) == faction)));
            }
        }

        return chosen;
    }

    private static void Offer(int slot, bool isShuffle = false)
    {
        var seen = Seen.TryGetValue(slot, out var known) ? known : Seen[slot] = [];
        var count = Math.Max(1, Opts.OfferedRolesCount);

        var impostorsLeft = RemainingFactionOffers(slot, RoleAlignment.Impostor);
        var neutralsLeft = RemainingFactionOffers(slot, RoleAlignment.Neutral);
        List<DraftCopy> chosen;
        if (isShuffle && LockedOfferFactions.TryGetValue(slot, out var lockedFactions) && lockedFactions.Count > 0)
        {
            chosen = ShuffleWithLockedFactions(slot, seen, lockedFactions, impostorsLeft, neutralsLeft);
        }
        else
        {
            var preferred = Offerable(slot, seen)
                .Where(x =>
                    (impostorsLeft > 0 || !DraftPlan.IsFaction(x.Alignment, RoleAlignment.Impostor)) &&
                    (neutralsLeft > 0 || !DraftPlan.IsFaction(x.Alignment, RoleAlignment.Neutral)))
                .ToList();
            chosen = Choose(preferred.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
            TopUp(chosen, preferred, count);
        }
        if (chosen.Count < count)
        {
            var crewFallback = RandomCrewBucket(slot, true);
            var impostorFallback = impostorsLeft > 0 ? RandomImpostorBucket(slot, true) : [];
            var spreadOffer = SpreadOffers.GetValueOrDefault(slot);
            var impostorFirst = spreadOffer?.Faction == RoleAlignment.Impostor;

            if (!impostorFirst)
            {
                TopUp(chosen, crewFallback.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
                if (chosen.Count == 0 && impostorsLeft > 0)
                {
                    TopUp(chosen, impostorFallback.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
                }
            }
            else if (chosen.Count == 0)
            {
                TopUp(chosen, impostorFallback.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
                if (chosen.Count == 0)
                {
                    TopUp(chosen, crewFallback.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
                }
            }

            if (chosen.Count == 0)
            {
                var first = impostorFirst ? impostorFallback : crewFallback;
                var second = impostorFirst ? crewFallback : impostorFallback;
                if (impostorFirst || first == crewFallback || impostorsLeft > 0)
                {
                    TopUp(chosen, first, count);
                }
                TopUp(chosen, second, count);
            }

            var crewUnreserved = RandomCrewBucket(slot, false);
            var impostorUnreserved = impostorsLeft > 0 ? RandomImpostorBucket(slot, false) : [];
            if (!impostorFirst)
            {
                TopUp(chosen, crewUnreserved, count);
                if (chosen.Count == 0 && impostorsLeft > 0)
                {
                    TopUp(chosen, impostorUnreserved, count);
                }
            }
            else if (chosen.Count == 0)
            {
                TopUp(chosen, impostorUnreserved, count);
                if (chosen.Count == 0)
                {
                    TopUp(chosen, crewUnreserved, count);
                }
            }
        }

        if (chosen.Count == 0)
        {
            chosen.Add(LastResortCopy(slot));
            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning,
                $"[DraftEngine] Using a last-resort role for slot {slot} because no plan-legal offer was available");
        }

        if (chosen.Count < count)
        {
            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning,
                $"[DraftEngine] Only {chosen.Count}/{count} legal roles exist for slot {slot}");
        }

        if (isShuffle && chosen.Count(x => !seen.Contains(x.RoleId)) < count)
        {
            var state = DraftManager.GetStateForSlot(slot);
            if (state != null)
            {
                DraftNetworkHelper.NotifyShuffleLimited(state.PlayerId);
            }
        }

        DraftPlan.Shuffle(chosen);
        LockedOfferFactions[slot] = chosen.Select(c => FactionOf(c.Alignment)).ToList();
        seen.UnionWith(chosen.Select(x => x.RoleId));
        Offers[slot] = chosen.Select(x => x.RoleId).ToList();
        Announce(slot);
    }

    private static void Announce(int slot)
    {
        var state = DraftManager.GetStateForSlot(slot);
        state?.IsPickerReady = false;
        AnnouncedAt[slot] = Time.time;
        if (state == null)
        {
            return;
        }
        DraftNetworkHelper.SendTurnAnnouncement(slot, state.PlayerId, Offers[slot], _turn);
    }

    private static void Revalidate()
    {
        foreach (var slot in Offers.Keys.ToList())
        {
            var legal = Legal(slot, false)
                .Where(copy =>
                    (RemainingFactionOffers(slot, RoleAlignment.Impostor) > 0 ||
                     !DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Impostor)) &&
                    (RemainingFactionOffers(slot, RoleAlignment.Neutral) > 0 ||
                     !DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Neutral)))
                .Select(x => x.RoleId)
                .ToHashSet();
            if (IsOpen(slot) && Offers[slot].Any(id =>
                DraftRolePool.IsVanillaRole(id)
                    ? !_pool.Any(x => x.RoleId == id)
                    : !legal.Contains(id)))
            {
                Offer(slot);
            }
        }
    }

    private static void AutoPick(int slot)
    {
        var offer = Offers.GetValueOrDefault(slot) ?? [];
        var roleId = offer.Count > 0 ? offer[Random.RandomRangeInt(0, offer.Count)] : (ushort)0;
        var copy = _pool.FirstOrDefault(x => offer.Count > 0 && x.RoleId == roleId);
        Commit(slot, copy ?? LastResortCopy(slot), true);
    }

    private static void Commit(int slot, DraftCopy? copy, bool timedOut)
    {
        var state = DraftManager.GetStateForSlot(slot);
        if (state == null || state.HasPicked) return;

        copy ??= LastResortCopy(slot);
        var picked = Picked.Values.ToList();
        if ((DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Impostor) &&
             _plan.RemainingFactionAllowance(picked, RoleAlignment.Impostor) <= 0) ||
            (DraftPlan.IsFaction(copy.Alignment, RoleAlignment.Neutral) &&
             _plan.RemainingFactionAllowance(picked, RoleAlignment.Neutral) <= 0))
        {
            Offer(slot);
            return;
        }

        var fulfillsCrewSeat = SpreadOffers.TryGetValue(slot, out var spreadOffer) &&
            spreadOffer.Faction == RoleAlignment.Crewmate;

        state.ChosenRoleId = copy.RoleId;
        state.HasPicked = true;
        Offers.Remove(slot);
        SpreadOffers.Remove(slot);
        LockedOfferFactions.Remove(slot);

        if (fulfillsCrewSeat)
        {
            _doubleDraftCrewSlotsRemaining = Math.Max(0, _doubleDraftCrewSlotsRemaining - 1);
        }

        Picked[slot] = copy;
        Take(copy);
        if (copy.Weight > 1)
        {
            var extraSeats = copy.Weight - 1;
            _plan.AddCrewSeats(extraSeats, _basePool);
            _doubleDraftCrewSlotsRemaining += extraSeats;
        }

        DraftNetworkHelper.BroadcastPickConfirmed(slot, state.ChosenRoleId, timedOut);
        Revalidate();
    }

    private static void Finish()
    {
        _running = false;
        GameStartPatch.PostDraftCountdownActive = true;
        TownOfUs.Patches.CancelCountdownStart.HideStartButtons();

        var mode = Opts.DraftRecap;
        var entries = DraftManager.States
            .Where(s => !s.IsDisconnected && s.HasPicked)
            .OrderBy(s => s.SlotNumber)
            .Select(s => Recap(s, mode))
            .ToList();

        DraftApplier.StorePendingDraftStates(DraftManager.States);
        DraftNetworkHelper.BroadcastRecap(entries, mode);
        Coroutines.Start(StartGame(mode != DraftRecapMode.Nothing ? 6f : 0f));
    }

    private static RecapEntry Recap(DraftSlotState state, DraftRecapMode mode)
    {
        var name = DraftRolePool.GetRoleNameFromId(state.ChosenRoleId) ?? "Unknown";
        var role = DraftUiManager.ResolveRole(state.ChosenRoleId);
        if (!role)
        {
            return new RecapEntry(state.SlotNumber, name, "FFFFFF", string.Empty);
        }

        var teamAlignment = RoleAlignment.GameOutlier;
        if (role.IsNeutral())
            teamAlignment = RoleAlignment.Neutral;
        else if (role.IsImpostor())
            teamAlignment = RoleAlignment.Impostor;
        else if (role.IsCrewmate())
            teamAlignment = RoleAlignment.Crewmate;
        var label = mode switch
        {
            DraftRecapMode.Role => name,
            DraftRecapMode.Alignment => MiscUtils.GetParsedRoleAlignment(role),
            _ => MiscUtils.GetParsedRoleAlignment(teamAlignment)
        };
        var color = mode == DraftRecapMode.Role ? role.TeamColor : MiscUtils.GetRoleFactionColor(role, true);
        var faction = role is ICustomRole { Team: var custom } ? custom.ToString() : role.TeamType.ToString();
        var icon = mode == DraftRecapMode.Role ? MiscUtils.GetRoleTmpIcon(role) : $"<sprite name=\"AmongUs.Role.{faction}\">";
        return new RecapEntry(state.SlotNumber, label, ColorUtility.ToHtmlStringRGB(color), icon);
    }

    private static IEnumerator StartGame(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        var client = AmongUsClient.Instance;
        if (!client.AmHost ||
            TownOfUs.Patches.CancelCountdownStart.SafeGameStartManager is not { } manager ||
            !manager ||
            client.GameState != InnerNet.InnerNetClient.GameStates.Joined)
        {
            yield break;
        }

        GameStartPatch.SkipIntercept = true;
        GameStartPatch.PostDraftCountdownActive = true;
        var minPlayers = manager.MinPlayers;

        TownOfUs.Patches.CancelCountdownStart.HideStartButtons();

        manager.ResetStartState();
        TownOfUs.Patches.BetterMaps.MapPatches.ApplySelectedMap();
        manager.MinPlayers = 1;
        manager.startState = GameStartManager.StartingStates.Countdown;

        var remaining = PostDraftCountdown;
        while (client.GameState == InnerNet.InnerNetClient.GameStates.Joined && remaining > 0f)
        {
            remaining -= Time.deltaTime;
            manager.countDownTimer = Mathf.Max(0f, remaining);
            yield return null;
        }

        if (client.GameState == InnerNet.InnerNetClient.GameStates.Joined &&
            TownOfUs.Patches.CancelCountdownStart.SafeGameStartManager is { } activeManager)
        {
            activeManager.ResetStartState();
            activeManager.ReallyBegin(false);
        }

        if (TownOfUs.Patches.CancelCountdownStart.SafeGameStartManager is { } finalManager)
        {
            finalManager.MinPlayers = minPlayers;
        }

        GameStartPatch.SkipIntercept = false;
    }
}
