using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Interfaces;
using TownOfUs.Options;
using TownOfUs.Roles;

namespace TownOfUs.Modules.DraftMode;

public sealed record DraftCopy(ushort RoleId, RoleAlignment Alignment, int Chance, int Weight);

public static class DraftRolePool
{
    public const ushort HiddenRoleId = ushort.MaxValue;

    public static readonly RoleAlignment[] Crew =
    [
        RoleAlignment.CrewmateInvestigative, RoleAlignment.CrewmateKilling, RoleAlignment.CrewmateProtective,
        RoleAlignment.CrewmatePower, RoleAlignment.CrewmateSupport, RoleAlignment.Crewmate
    ];

    public static readonly RoleAlignment[] Impostor =
    [
        RoleAlignment.ImpostorConcealing, RoleAlignment.ImpostorKilling, RoleAlignment.ImpostorPower,
        RoleAlignment.ImpostorSupport, RoleAlignment.Impostor
    ];

    public static readonly RoleAlignment[] Neutral =
    [
        RoleAlignment.NeutralBenign, RoleAlignment.NeutralEvil, RoleAlignment.NeutralKilling,
        RoleAlignment.NeutralOutlier
    ];

    public static bool IsVanillaRole(ushort roleId) =>
        roleId is (ushort)RoleTypes.Crewmate or (ushort)RoleTypes.Impostor;

    public static List<DraftCopy> Build()
    {
        var blocked = MiscUtils.SpawnableRoles
            .Where(x => x is ISpawnChange { NoSpawn: true })
            .Select(x => x.Role)
            .ToHashSet();

        bool Allowed(RoleBehaviour role) => !blocked.Contains(role.Role) && role is not ITownOfUsRole { IsDraftable: false };

        var pool = new List<DraftCopy>();
        foreach (var alignment in Crew.Concat(Impostor).Concat(Neutral))
        {
            foreach (var (_, roleType, chance) in MiscUtils.GetRolesToAssign(alignment, Allowed))
            {
                if (chance <= 0 || IsVanillaRole(roleType))
                {
                    continue;
                }

                var weight = MiscUtils.GetRegisteredRole((RoleTypes)roleType) is IDoubleDraftRole { IsDoubleDraftRole: true } ? 2 : 1;
                pool.Add(new DraftCopy(roleType, alignment, chance, weight));
            }
        }
        if (pool.Count > 0)
        {
            pool.Add(new DraftCopy((ushort)RoleTypes.Crewmate, RoleAlignment.Crewmate, 1, 1));
            pool.Add(new DraftCopy((ushort)RoleTypes.Impostor, RoleAlignment.Impostor, 1, 1));
            var impCount = pool.Count(x => x.Alignment == RoleAlignment.Impostor);
            var impOpts = OptionGroupSingleton<RoleDraftImpOptions>.Instance;
            for (var i = impCount; i < (int)impOpts.MaxImpostors; i++)
            {
                pool.Add(new DraftCopy((ushort)RoleTypes.Impostor, RoleAlignment.Impostor, 1, 1));
            }
        }

        return pool;
    }

    public static string GetRoleNameFromId(ushort id)
    {
        var role = DraftUiManager.ResolveRole(id);
        return role ? role.GetRoleName() : null!;
    }

    public static bool IsImpostorRoleId(ushort id) => MiscUtils.GetRegisteredRole((RoleTypes)id)?.IsImpostor() ?? false;

    public static bool IsNeutralRoleId(ushort id) => MiscUtils.GetRegisteredRole((RoleTypes)id)?.IsNeutral() ?? false;
}
