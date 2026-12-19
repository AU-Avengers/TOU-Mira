using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using TownOfUs.Options;
using TownOfUs.Roles;
using Random = UnityEngine.Random;
namespace TownOfUs.Modules.DraftMode;

public sealed record DraftSpreadOffer(DraftFaction Faction, bool Forced);

public sealed class DraftPlan
{
    private readonly List<RoleAlignment[]> _seats;
    private readonly Dictionary<RoleAlignment, int> _caps;
    private readonly Dictionary<RoleAlignment, int> _extraCrewCaps = [];

    private DraftPlan(List<RoleAlignment[]> seats, Dictionary<RoleAlignment, int> caps)
    {
        _seats = seats;
        _caps = caps;
    }

    public int SeatCount => _seats.Count;
    public bool UsesRoleList { get; private init; }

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
            RoleListOption bucket = slots[i];
            seats.Add(Alignments(bucket));
            if (bucket == RoleListOption.CrewBasic)
            {
                pool.Add(new DraftCopy((ushort)RoleTypes.Crewmate, RoleAlignment.Crewmate, 100, 1));
            }
            else if (bucket == RoleListOption.ImpBasic)
            {
                pool.Add(new DraftCopy((ushort)RoleTypes.Impostor, RoleAlignment.Impostor, 100, 1));
            }
        }

        while (seats.Count < players)
        {
            var bucket = Random.RandomRangeInt(0, 4) == 0
                ? RoleListOption.CrewRandom
                : RoleListOption.NonImp;
            seats.Add(Alignments(bucket));
        }

        return new DraftPlan(seats, []) { UsesRoleList = true };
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

        var seats = new List<RoleAlignment[]>();
        var totalHostile = impSeats + neutSeats;
        if (totalHostile > 0)
        {
            var hostileTypes = new List<RoleAlignment[]>();
            hostileTypes.AddRange(Enumerable.Repeat(DraftRolePool.Impostor, impSeats));
            hostileTypes.AddRange(Enumerable.Repeat(DraftRolePool.Neutral, neutSeats));
            Shuffle(hostileTypes);

            var step = Math.Max(1, (int)Math.Round((double)players / totalHostile));
            var hostileIndex = 0;
            for (var i = 0; i < players; i++)
            {
                if (hostileIndex < hostileTypes.Count && i % step == 0)
                {
                    seats.Add(hostileTypes[hostileIndex++]);
                }
                else
                {
                    seats.Add(DraftRolePool.Crew);
                }
            }
            while (hostileIndex < hostileTypes.Count)
            {
                seats.Add(hostileTypes[hostileIndex++]);
            }
        }
        else
        {
            seats.AddRange(Enumerable.Repeat(DraftRolePool.Crew, crewSeats));
        }

        return new DraftPlan(seats, caps);
    }

    public List<DraftSpreadOffer?> AssignSpreadOffers(
        IReadOnlyList<DraftCopy> picks,
        IReadOnlyList<int> turnPositions,
        int totalPicks)
    {
        var impostorDeficit = Math.Max(0, RequiredSeats(DraftFaction.Impostor) -
            picks.Where(x => IsFaction(x.Alignment, DraftFaction.Impostor)).Sum(x => x.Weight));
        var neutralDeficit = Math.Max(0, RequiredSeats(DraftFaction.Neutral) -
            picks.Where(x => IsFaction(x.Alignment, DraftFaction.Neutral)).Sum(x => x.Weight));
        var requiredHostileSeats = RequiredSeats(DraftFaction.Impostor) + RequiredSeats(DraftFaction.Neutral);
        var pickedHostileSeats = picks
            .Where(x => IsFaction(x.Alignment, DraftFaction.Impostor) || IsFaction(x.Alignment, DraftFaction.Neutral))
            .Sum(x => x.Weight);
        var scheduledHostileSeats = 0;
        var offers = Enumerable.Repeat<DraftSpreadOffer?>(null, turnPositions.Count).ToList();

        if (totalPicks <= 0 || requiredHostileSeats == 0)
        {
            return offers;
        }

        for (var i = 0; i < turnPositions.Count; i++)
        {
            var position = Math.Clamp(turnPositions[i], 1, totalPicks);
            var hostileSeatsDue = position * requiredHostileSeats / totalPicks;
            if (hostileSeatsDue <= pickedHostileSeats + scheduledHostileSeats)
            {
                continue;
            }

            var remainingDeficit = impostorDeficit + neutralDeficit;
            if (remainingDeficit <= 0)
            {
                break;
            }

            var roll = Random.RandomRangeInt(0, remainingDeficit);
            var factionToLock = roll < impostorDeficit
                ? DraftFaction.Impostor
                : DraftFaction.Neutral;
            offers[i] = new DraftSpreadOffer(factionToLock, true);
            if (factionToLock == DraftFaction.Impostor)
            {
                impostorDeficit--;
            }
            else
            {
                neutralDeficit--;
            }

            scheduledHostileSeats++;
        }

        return offers;
    }

    public static bool IsFaction(RoleAlignment alignment, DraftFaction faction) => faction switch
    {
        DraftFaction.Impostor => alignment == RoleAlignment.Impostor || DraftRolePool.Impostor.Contains(alignment),
        DraftFaction.Neutral => DraftRolePool.Neutral.Contains(alignment),
        DraftFaction.Crewmate => alignment == RoleAlignment.Crewmate || DraftRolePool.Crew.Contains(alignment),
        _ => false
    };

    public int RemainingSpreadNeed(IReadOnlyList<DraftCopy> picks, DraftFaction faction)
    {
        var pickedWeight = picks
            .Where(copy => IsFaction(copy.Alignment, faction))
            .Sum(copy => copy.Weight);
        return Math.Max(0, RequiredSeats(faction) - pickedWeight);
    }

    private int RequiredSeats(DraftFaction faction)
    {
        return _seats.Count(seat =>
            seat.Length > 0 && seat.All(alignment => IsFaction(alignment, faction)));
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
        return alignments.Sum(a => Math.Min(caps[a], pool.Count(x => x.Alignment == a)));
    }

    public bool CanComplete(IReadOnlyList<DraftCopy> picks, IEnumerable<DraftCopy> supply)
    {
        if (UsesRoleList)
        {
            // A double pick consumes two listed seats and replaces one with a crew pick.
            var seats = new List<RoleAlignment[]>(_seats);
            seats.AddRange(Enumerable.Repeat(DraftRolePool.Crew, picks.Sum(x => x.Weight - 1)));
            return CanFillList(seats, picks, supply.ToList());
        }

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

        return TryMatch(_seats, candidates, mandatory, out _);
    }

    private static bool CanFillList(List<RoleAlignment[]> seats, IReadOnlyList<DraftCopy> picks, List<DraftCopy> supply)
    {
        // Try ordinary copies first. A double must be taken in full or left out.
        var single = supply.Where(x => x.Weight == 1).ToList();
        if (CanMatchList(seats, picks, single))
        {
            return true;
        }

        var extra = supply.FirstOrDefault(x => x.Weight > 1);
        if (extra == null || picks.Sum(x => x.Weight) >= seats.Count)
        {
            return false;
        }

        var remaining = supply.Where(x => x.RoleId != extra.RoleId).ToList();
        if (remaining.Any(x => x.Weight > 1) && CanFillList(seats, picks, remaining))
        {
            return true;
        }

        supply.Remove(extra);
        supply.RemoveAll(x => DraftEngine.Clashes(extra.RoleId, x.RoleId));
        return CanFillList([.. seats, .. Enumerable.Repeat(DraftRolePool.Crew, extra.Weight - 1)],
            [.. picks, extra], supply);
    }

    private static bool CanMatchList(List<RoleAlignment[]> seats, IReadOnlyList<DraftCopy> picks, List<DraftCopy> supply)
    {
        var candidates = picks.SelectMany(x => Enumerable.Repeat(x.Alignment, x.Weight)).ToList();
        var mandatory = candidates.Count;
        candidates.AddRange(supply.Select(x => x.Alignment));
        if (!TryMatch(seats, candidates, mandatory, out var owner)) return false;

        // A conflicting match can only be repaired by omitting one of the two roles.
        var selected = owner.Where(i => i >= mandatory).Select(i => supply[i - mandatory].RoleId).Distinct().ToList();
        for (var i = 0; i < selected.Count; i++)
        {
            for (var j = 0; j < i; j++)
            {
                if (DraftEngine.Clashes(selected[i], selected[j]))
                {
                    return CanMatchList(seats, picks, supply.Where(x => x.RoleId != selected[i]).ToList()) ||
                           CanMatchList(seats, picks, supply.Where(x => x.RoleId != selected[j]).ToList());
                }
            }
        }

        return true;
    }

    private static bool TryMatch(List<RoleAlignment[]> seats, List<RoleAlignment> candidates, int mandatory, out int[] owner)
    {
        owner = Enumerable.Repeat(-1, seats.Count).ToArray();
        var matched = 0;
        for (var i = 0; i < candidates.Count && (i < mandatory || matched < seats.Count); i++)
        {
            if (TryAssign(i, candidates, owner, new bool[seats.Count], seats))
            {
                matched++;
            }
            else if (i < mandatory)
            {
                return false;
            }
        }

        return matched == seats.Count;
    }

    public bool DropSeat(IReadOnlyList<DraftCopy> picks, List<DraftCopy> supply)
    {
        if (UsesRoleList)
        {
            // The active list is always the first N slots for the remaining N players.
            if (_seats.Count == 0) return false;
            _seats.RemoveAt(_seats.Count - 1);
            return CanComplete(picks, supply);
        }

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

    private static bool TryAssign(int candidate, List<RoleAlignment> candidates, int[] owner, bool[] seen, List<RoleAlignment[]> seats)
    {
        for (var s = 0; s < seats.Count; s++)
        {
            if (seen[s] || !seats[s].Contains(candidates[candidate]))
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

    private static RoleAlignment[] Alignments(RoleListOption bucket)
    {
        RoleAlignment[] crew = DraftRolePool.Crew;
        RoleAlignment[] imp = DraftRolePool.Impostor;
        RoleAlignment[] neut = DraftRolePool.Neutral;

        return bucket switch
        {
            RoleListOption.CrewBasic => [RoleAlignment.Crewmate],
            RoleListOption.ImpBasic => [RoleAlignment.Impostor],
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
            RoleListOption.ImpConceal => [RoleAlignment.ImpostorConcealing],
            RoleListOption.ImpKilling => [RoleAlignment.ImpostorKilling],
            RoleListOption.ImpPower => [RoleAlignment.ImpostorPower],
            RoleListOption.ImpSupport => [RoleAlignment.ImpostorSupport],
            RoleListOption.ImpCommon => [RoleAlignment.ImpostorConcealing, RoleAlignment.ImpostorSupport],
            RoleListOption.ImpSpecial => [RoleAlignment.ImpostorKilling, RoleAlignment.ImpostorPower],
            RoleListOption.ImpRandom => imp,
            RoleListOption.NonImp => [.. crew, .. neut],
            RoleListOption.Any => [.. crew, .. imp, .. neut],
            _ => []
        };
    }
}
