using MiraAPI.GameOptions;
using TownOfUs.Options;
using TownOfUs.Roles;
using Random = UnityEngine.Random;
namespace TownOfUs.Modules.DraftMode;

public sealed record DraftSpreadOffer(RoleAlignment Faction, bool Forced);

public sealed class DraftPlan
{
    private readonly List<RoleAlignment[]> _seats;
    private readonly Dictionary<RoleAlignment, int> _caps;
    private readonly Dictionary<RoleAlignment, int> _factionCaps;
    private readonly Dictionary<RoleAlignment, int> _extraCrewCaps = [];
    private int? _scheduledOfferWindowStart;
    private int _scheduledOfferWindowSize;

    private DraftPlan(
        List<RoleAlignment[]> seats,
        Dictionary<RoleAlignment, int> caps,
        Dictionary<RoleAlignment, int>? factionCaps = null)
    {
        _seats = seats;
        _caps = caps;
        _factionCaps = factionCaps ?? [];
    }

    public int SeatCount => _seats.Count;

    public static DraftPlan Create(int players, List<DraftCopy> pool)
    {
        return OptionGroupSingleton<RoleOptions>.Instance.UseRoleListForPool
            ? FromRoleList(players, pool)
            : FromManualAmounts(players, pool);
    }

    private static DraftPlan FromRoleList(int players, List<DraftCopy> pool)
    {
        var slots = OptionGroupSingleton<RoleDraftRoleListOptions>.Instance.Slots;
        var seats = new List<RoleAlignment[]>();
        for (var i = 0; i < Math.Min(players, slots.Count); i++)
        {
            seats.Add(Alignments(slots[i]));
        }

        while (seats.Count < players)
        {
            var bucket = Random.RandomRangeInt(0, 4) == 0
                ? RoleListOption.CrewRandom
                : RoleListOption.NonImp;
            seats.Add(Alignments(bucket));
        }

        Shuffle(seats);
        var plan = new DraftPlan(seats, []);
        plan.WidenUnavailableFactionBuckets(pool);
        var impOptions = OptionGroupSingleton<RoleDraftImpOptions>.Instance;
        var neutOptions = OptionGroupSingleton<RoleDraftNeutOptions>.Instance;
        plan._factionCaps[RoleAlignment.Impostor] = Math.Max(
            plan.RequiredSeats(RoleAlignment.Impostor), (int)impOptions.MaxImpostors);
        plan._factionCaps[RoleAlignment.Neutral] = Math.Max(
            plan.RequiredSeats(RoleAlignment.Neutral), (int)neutOptions.MaxNeutrals);
        return plan;
    }

    private static DraftPlan FromManualAmounts(int players, List<DraftCopy> pool)
    {
        var crew = OptionGroupSingleton<RoleDraftCrewOptions>.Instance;
        var imp = OptionGroupSingleton<RoleDraftImpOptions>.Instance;
        var neut = OptionGroupSingleton<RoleDraftNeutOptions>.Instance;

        var caps = new Dictionary<RoleAlignment, int>
        {
            [RoleAlignment.CrewmateInvestigative] = crew.MaxCrewInvestigative,
            [RoleAlignment.CrewmateKilling] = crew.MaxCrewKilling,
            [RoleAlignment.CrewmatePower] = crew.MaxCrewPower,
            [RoleAlignment.CrewmateProtective] = crew.MaxCrewProtective,
            [RoleAlignment.CrewmateSupport] = crew.MaxCrewSupport,
            [RoleAlignment.ImpostorConcealing] = imp.MaxImpConcealing,
            [RoleAlignment.ImpostorKilling] = imp.MaxImpKilling,
            [RoleAlignment.ImpostorPower] = imp.MaxImpPower,
            [RoleAlignment.ImpostorSupport] = imp.MaxImpSupport,
            [RoleAlignment.NeutralBenign] = neut.MaxNeutBenign,
            [RoleAlignment.NeutralEvil] = neut.MaxNeutEvil,
            [RoleAlignment.NeutralKilling] = neut.MaxNeutKilling,
            [RoleAlignment.NeutralOutlier] = neut.MaxNeutOutlier
        };

        var impSeats = Math.Min(imp.MaxImpostors, Capacity(DraftRolePool.Impostor, caps, pool));
        var neutSeats = Math.Min(neut.MaxNeutrals, Capacity(DraftRolePool.Neutral, caps, pool));
        impSeats = Math.Clamp(impSeats, 0, Math.Max(0, players - 1));
        neutSeats = Math.Clamp(neutSeats, 0, Math.Max(0, players - impSeats - 1));
        var crewSeats = players - impSeats - neutSeats;

        if (Capacity(DraftRolePool.Crew, caps, pool) < crewSeats)
        {
            foreach (var alignment in DraftRolePool.Crew)
            {
                caps.Remove(alignment);
            }
        }

        var seats = Enumerable.Repeat(DraftRolePool.Crew, players).ToList();
        var totalHostile = impSeats + neutSeats;
        if (totalHostile > 0)
        {
            var hostileTypes = new List<RoleAlignment[]>();
            hostileTypes.AddRange(Enumerable.Repeat(DraftRolePool.Impostor, impSeats));
            hostileTypes.AddRange(Enumerable.Repeat(DraftRolePool.Neutral, neutSeats));
            Shuffle(hostileTypes);

            for (var h = 0; h < hostileTypes.Count; h++)
            {
                seats[(h * players) / hostileTypes.Count] = hostileTypes[h];
            }
        }

        var plan = new DraftPlan(seats, caps);
        if (totalHostile > 0 && players > 0)
        {
            var minWindowSize = Math.Min(players, Math.Max(totalHostile, (players * 2 + 2) / 3));
            plan._scheduledOfferWindowSize = Random.RandomRangeInt(minWindowSize, players + 1);
            var maxWindowStart = players - plan._scheduledOfferWindowSize + 1;
            plan._scheduledOfferWindowStart = Random.RandomRangeInt(1, maxWindowStart + 1);
        }

        return plan;
    }

    public List<DraftSpreadOffer?> AssignSpreadOffers(
        IReadOnlyList<DraftCopy> picks,
        IReadOnlyList<int> turnPositions,
        int totalPicks,
        int alreadyScheduledImpostor = 0,
        int alreadyScheduledNeutral = 0)
    {
        var impostorDeficit = Math.Max(0, RemainingSpreadNeed(picks, RoleAlignment.Impostor) - alreadyScheduledImpostor);
        var neutralDeficit = Math.Max(0, RemainingSpreadNeed(picks, RoleAlignment.Neutral) - alreadyScheduledNeutral);
        var requiredHostileSeats = ScheduledSeats(RoleAlignment.Impostor) + ScheduledSeats(RoleAlignment.Neutral);
        var offers = Enumerable.Repeat<DraftSpreadOffer?>(null, turnPositions.Count).ToList();

        var remainingHostileSeats = Math.Min(impostorDeficit + neutralDeficit, turnPositions.Count);
        if (totalPicks <= 0 || requiredHostileSeats == 0 || remainingHostileSeats == 0)
        {
            return offers;
        }

        var completedHostileSeats = requiredHostileSeats - impostorDeficit - neutralDeficit;
        var (windowStart, windowSize) = GetEffectiveWindow(totalPicks, requiredHostileSeats);
        var idealPositions = Enumerable.Range(completedHostileSeats + 1, remainingHostileSeats)
            .Select(seat => _scheduledOfferWindowStart.HasValue
                ? windowStart - 1 +
                  ((seat * 2 - 1) * windowSize + requiredHostileSeats) / (2 * requiredHostileSeats)
                : ((seat * 2 - 1) * totalPicks + requiredHostileSeats) / (2 * requiredHostileSeats))
            .ToList();
        var availablePositions = Enumerable.Range(0, turnPositions.Count).ToList();

        for (var i = 0; i < remainingHostileSeats; i++)
        {
            var remainingDeficit = impostorDeficit + neutralDeficit;
            if (remainingDeficit <= 0)
            {
                break;
            }

            var idealPosition = idealPositions[i];
            var weights = availablePositions
                .Select(index =>
                {
                    var distance = Math.Abs(idealPosition - turnPositions[index]);
                    var weight = 100_000;
                    for (var step = 0; step < distance; step++)
                    {
                        weight = Math.Max(1, weight / 2);
                    }

                    return weight;
                })
                .ToList();
            var rollPosition = Random.RandomRangeInt(0, weights.Sum());
            var selectedPosition = 0;
            for (; selectedPosition < weights.Count - 1; selectedPosition++)
            {
                rollPosition -= weights[selectedPosition];
                if (rollPosition < 0)
                {
                    break;
                }
            }

            var offerPosition = availablePositions[selectedPosition];
            availablePositions.RemoveAt(selectedPosition);

            var roll = Random.RandomRangeInt(0, remainingDeficit);
            var factionToLock = roll < impostorDeficit
                ? RoleAlignment.Impostor
                : RoleAlignment.Neutral;
            offers[offerPosition] = new DraftSpreadOffer(factionToLock, true);
            if (factionToLock == RoleAlignment.Impostor)
            {
                impostorDeficit--;
            }
            else
            {
                neutralDeficit--;
            }
        }

        return offers;
    }

    public static bool IsFaction(RoleAlignment alignment, RoleAlignment faction) => faction switch
    {
        RoleAlignment.Impostor => DraftRolePool.Impostor.Contains(alignment),
        RoleAlignment.Neutral => alignment == RoleAlignment.Neutral || DraftRolePool.Neutral.Contains(alignment),
        RoleAlignment.Crewmate => DraftRolePool.Crew.Contains(alignment),
        _ => false
    };

    public int RemainingSpreadNeed(IReadOnlyList<DraftCopy> picks, RoleAlignment faction)
    {
        var pickedWeight = picks
            .Where(copy => IsFaction(copy.Alignment, faction))
            .Sum(copy => copy.Weight);
        return Math.Max(0, ScheduledSeats(faction) - pickedWeight);
    }

    public int HostileSeatsRemaining(IReadOnlyList<DraftCopy> picks) =>
        RemainingSpreadNeed(picks, RoleAlignment.Impostor) +
        RemainingSpreadNeed(picks, RoleAlignment.Neutral);

    private (int start, int size) GetEffectiveWindow(int totalSlots, int requiredHostileSeats)
    {
        if (_scheduledOfferWindowStart is not { } rawStart || _scheduledOfferWindowSize <= 0)
        {
            return (1, Math.Max(1, totalSlots));
        }

        var size = Math.Min(totalSlots, Math.Max(Math.Min(totalSlots, requiredHostileSeats), _scheduledOfferWindowSize));
        var maxStart = Math.Max(1, totalSlots - size + 1);
        var start = Math.Clamp(rawStart, 1, maxStart);
        return (start, size);
    }

    public bool CanOfferHostileNow(
        int turnPosition,
        int totalSlots,
        IReadOnlyList<DraftCopy> picks,
        int reservedHostileOffers)
    {
        var totalHostile = ScheduledSeats(RoleAlignment.Impostor) + ScheduledSeats(RoleAlignment.Neutral);
        if (totalHostile <= 0 || totalSlots <= 0)
        {
            return false;
        }

        var pickedHostile = picks
            .Where(copy =>
                IsFaction(copy.Alignment, RoleAlignment.Impostor) ||
                IsFaction(copy.Alignment, RoleAlignment.Neutral))
            .Sum(copy => copy.Weight);
        var (windowStart, windowSize) = GetEffectiveWindow(totalSlots, totalHostile);
        var turn = Math.Max(1, turnPosition);
        if (turn < windowStart)
        {
            return false;
        }

        var progress = Math.Min(windowSize, turn - windowStart + 1);
        var unlockedByTurn = (progress * totalHostile + windowSize / 2) / windowSize;
        return pickedHostile + reservedHostileOffers < Math.Min(totalHostile, unlockedByTurn);
    }

    public int RemainingFactionAllowance(IReadOnlyList<DraftCopy> picks, RoleAlignment faction)
    {
        if (!_factionCaps.TryGetValue(faction, out var cap))
        {
            return RemainingSpreadNeed(picks, faction);
        }

        var pickedWeight = picks
            .Where(copy => IsFaction(copy.Alignment, faction))
            .Sum(copy => copy.Weight);
        return Math.Max(0, cap - pickedWeight);
    }

    private int RequiredSeats(RoleAlignment faction)
    {
        return _seats.Count(seat =>
            seat.Length > 0 && seat.All(alignment => IsFaction(alignment, faction)));
    }

    private int ScheduledSeats(RoleAlignment faction)
    {
        var required = RequiredSeats(faction);
        if (!_factionCaps.TryGetValue(faction, out var cap))
        {
            return required;
        }

        var eligibleSeats = _seats.Count(seat => seat.Any(alignment => IsFaction(alignment, faction)));
        return Math.Min(Math.Max(required, cap), eligibleSeats);
    }

    public void AddCrewSeats(int count, IReadOnlyList<DraftCopy> pool)
    {
        if (_caps.Count > 0)
        {
            var alignment = DraftRolePool.Crew
                .OrderByDescending(candidate => pool.Count(copy => copy.Alignment == candidate) - _caps.GetValueOrDefault(candidate))
                .ThenByDescending(candidate => pool.Count(copy => copy.Alignment == candidate))
                .FirstOrDefault();
            _caps[alignment] = _caps.GetValueOrDefault(alignment) + count;
            _extraCrewCaps[alignment] = _extraCrewCaps.GetValueOrDefault(alignment) + count;
        }

        for (var i = 0; i < count; i++)
        {
            _seats.Add(DraftRolePool.Crew);
        }
    }

    public void RemoveCrewSeats(int count)
    {
        while (count-- > 0)
        {
            var capAlignment = _extraCrewCaps.FirstOrDefault(pair => pair.Value > 0).Key;
            if (_extraCrewCaps.GetValueOrDefault(capAlignment) > 0)
            {
                _extraCrewCaps[capAlignment]--;
                _caps[capAlignment]--;
            }

            var index = _seats.FindLastIndex(seat => seat.SequenceEqual(DraftRolePool.Crew));
            if (index < 0) return;
            _seats.RemoveAt(index);
        }
    }

    internal static void Shuffle<T>(IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = Random.RandomRangeInt(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private static int Capacity(RoleAlignment[] alignments, Dictionary<RoleAlignment, int> caps, List<DraftCopy> pool)
    {
        return alignments.Sum(a => Math.Min(caps.GetValueOrDefault(a, int.MaxValue), pool.Count(x => x.Alignment == a)));
    }

    public bool CanComplete(IReadOnlyList<DraftCopy> picks, IEnumerable<DraftCopy> supply)
    {
        var candidates = new List<RoleAlignment>();
        foreach (var group in picks.GroupBy(x => x.Alignment))
        {
            var weight = group.Sum(x => x.Weight);
            if (weight > CapFor(group.Key))
            {
                return false;
            }

            candidates.AddRange(Enumerable.Repeat(group.Key, weight));
        }

        var mandatory = candidates.Count;
        foreach (var group in supply.GroupBy(x => x.Alignment))
        {
            var room = CapFor(group.Key) - picks.Where(x => x.Alignment == group.Key).Sum(x => x.Weight);
            candidates.AddRange(Enumerable.Repeat(group.Key, Math.Max(0, Math.Min(room, group.Count()))));
        }

        var owner = Enumerable.Repeat(-1, _seats.Count).ToArray();
        var matched = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            if (i >= mandatory && matched >= _seats.Count)
            {
                break;
            }

            var assigned = TryAssign(i, candidates, owner, new bool[_seats.Count]);
            if (i < mandatory && !assigned)
            {
                return false;
            }

            if (assigned)
            {
                matched++;
            }
        }

        return matched >= _seats.Count;
    }

    public bool DropSeat(IReadOnlyList<DraftCopy> picks)
    {
        var picked = picks.SelectMany(x => Enumerable.Repeat(x.Alignment, x.Weight)).ToList();
        foreach (var seat in _seats.OrderByDescending(x => x.Length).ToList())
        {
            var index = _seats.IndexOf(seat);
            var rest = _seats.Where((_, i) => i != index).ToList();
            var owner = Enumerable.Repeat(-1, rest.Count).ToArray();
            if (picked.Select((_, i) => i).All(i => TryAssign(i, picked, owner, new bool[rest.Count], rest)))
            {
                _seats.RemoveAt(index);
                return true;
            }
        }

        return false;
    }

    private int CapFor(RoleAlignment alignment) => _caps.GetValueOrDefault(alignment, int.MaxValue);

    private bool TryAssign(int candidate, List<RoleAlignment> candidates, int[] owner, bool[] seen, List<RoleAlignment[]>? seats = null)
    {
        seats ??= _seats;
        for (var s = 0; s < seats.Count; s++)
        {
            if (seen[s] || !CanAssign(candidates[candidate], seats[s]))
            {
                continue;
            }

            seen[s] = true;
            if (owner[s] == -1 || TryAssign(owner[s], candidates, owner, seen, seats))
            {
                owner[s] = candidate;
                return true;
            }
        }

        return false;
    }

    private static bool CanAssign(RoleAlignment alignment, RoleAlignment[] seat) => alignment switch
    {
        RoleAlignment.Crewmate => seat.Contains(RoleAlignment.Crewmate),
        RoleAlignment.Impostor => seat.Contains(RoleAlignment.Impostor),
        _ => seat.Contains(alignment)
    };

    private void WidenUnavailableFactionBuckets(IReadOnlyList<DraftCopy> pool)
    {
        var availableRoles = pool
            .Where(copy => !DraftRolePool.IsVanillaRole(copy.RoleId))
            .SelectMany(copy => Enumerable.Repeat(copy.Alignment, copy.Weight))
            .ToList();

        while (true)
        {
            var owner = Enumerable.Repeat(-1, _seats.Count).ToArray();
            for (var candidate = 0; candidate < availableRoles.Count; candidate++)
            {
                TryAssign(candidate, availableRoles, owner, new bool[_seats.Count]);
            }

            var unfilledSeat = Enumerable.Range(0, _seats.Count)
                .FirstOrDefault(index => owner[index] == -1 && IsRestrictedSeat(_seats[index]), -1);
            if (unfilledSeat < 0)
            {
                return;
            }

            var seat = _seats[unfilledSeat];
            RoleAlignment faction;
            if (seat.All(alignment => IsFaction(alignment, RoleAlignment.Impostor)))
            {
                faction = RoleAlignment.Impostor;
            }
            else if (seat.All(alignment => IsFaction(alignment, RoleAlignment.Neutral)))
            {
                faction = RoleAlignment.Neutral;
            }
            else
            {
                faction = RoleAlignment.Crewmate;
            }

            var factionAlignments = faction switch
            {
                RoleAlignment.Impostor => DraftRolePool.Impostor,
                RoleAlignment.Neutral => DraftRolePool.Neutral,
                _ => DraftRolePool.Crew
            };
            _seats[unfilledSeat] = seat.SequenceEqual(factionAlignments)
                ? [.. DraftRolePool.Crew, .. DraftRolePool.Impostor, .. DraftRolePool.Neutral]
                : factionAlignments;
        }
    }

    private static bool IsRestrictedSeat(RoleAlignment[] seat)
    {
        if (seat.Length == 0)
        {
            return false;
        }

        return seat.All(alignment => IsFaction(alignment, RoleAlignment.Crewmate)) ||
               seat.All(alignment => IsFaction(alignment, RoleAlignment.Impostor)) ||
               seat.All(alignment => IsFaction(alignment, RoleAlignment.Neutral));
    }

    private static RoleAlignment[] Alignments(RoleListOption bucket)
    {
        RoleAlignment[] crew = DraftRolePool.Crew;
        RoleAlignment[] imp = DraftRolePool.Impostor;
        RoleAlignment[] neut = DraftRolePool.Neutral;

        return bucket switch
        {
            RoleListOption.CrewBasic => crew,
            RoleListOption.CrewInvest => [RoleAlignment.CrewmateInvestigative],
            RoleListOption.CrewKilling => [RoleAlignment.CrewmateKilling],
            RoleListOption.CrewProtective => [RoleAlignment.CrewmateProtective],
            RoleListOption.CrewPower => [RoleAlignment.CrewmatePower],
            RoleListOption.CrewSupport => [RoleAlignment.CrewmateSupport],
            RoleListOption.CrewCommon => [RoleAlignment.CrewmateInvestigative, RoleAlignment.CrewmateProtective, RoleAlignment.CrewmateSupport],
            RoleListOption.CrewSpecial => [RoleAlignment.CrewmateKilling, RoleAlignment.CrewmatePower],
            RoleListOption.CrewRandom => crew,
            RoleListOption.NeutBenign => [RoleAlignment.NeutralBenign],
            RoleListOption.NeutEvil => [RoleAlignment.NeutralEvil],
            RoleListOption.NeutKilling => [RoleAlignment.NeutralKilling],
            RoleListOption.NeutOutlier => [RoleAlignment.NeutralOutlier],
            RoleListOption.NeutCommon => [RoleAlignment.NeutralBenign, RoleAlignment.NeutralEvil],
            RoleListOption.NeutSpecial => [RoleAlignment.NeutralKilling, RoleAlignment.NeutralOutlier],
            RoleListOption.NeutWildcard => [RoleAlignment.NeutralBenign, RoleAlignment.NeutralEvil, RoleAlignment.NeutralOutlier],
            RoleListOption.NeutRandom => neut,
            RoleListOption.ImpBasic => imp,
            RoleListOption.ImpConceal => [RoleAlignment.ImpostorConcealing],
            RoleListOption.ImpKilling => [RoleAlignment.ImpostorKilling],
            RoleListOption.ImpPower => [RoleAlignment.ImpostorPower],
            RoleListOption.ImpSupport => [RoleAlignment.ImpostorSupport],
            RoleListOption.ImpCommon => [RoleAlignment.ImpostorConcealing, RoleAlignment.ImpostorSupport],
            RoleListOption.ImpSpecial => [RoleAlignment.ImpostorKilling, RoleAlignment.ImpostorPower],
            RoleListOption.ImpRandom => imp,
            RoleListOption.NonImp => [.. crew, .. neut],
            _ => [.. crew, .. imp, .. neut]
        };
    }
}
