using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class MirrorcasterOptions : AbstractRoleOptionGroup<MirrorcasterRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Mirrorcaster", "Mirrorcaster");

    [ModdedEnumOption<MirrorOption>("TouOptionMirrorcasterWhoGetsMurderAttemptIndicator", "", null,
        ["TouOptionMirrorcasterNotifEnumMirrorcaster", "TouOptionMirrorcasterNotifEnumMirrorcasterAndKiller"])]
    public MirrorOption WhoGetsNotification { get; set; } = MirrorOption.MirrorcasterAndKiller;

    public ModdedNumberOption MirrorCooldown { get; } =
        new($"TouOptionMirrorcasterMagicMirrorCooldown", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption MirrorDuration { get; } =
        new($"TouOptionMirrorcasterMagicMirrorDuration", 30f, 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption UnleashCooldown { get; } =
        new($"TouOptionMirrorcasterUnleashCooldown", 15f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds);

    public ModdedEnumOption<MirrorAttackInfo> AttackInformationGiven { get; set; } = new("TouOptionMirrorcasterAttackInformationGiven", MirrorAttackInfo.Subalignment, string.Empty, null,
        ["TouOptionMirrorcasterInfoEnumRole", "TouOptionMirrorcasterInfoEnumSubalignment", "TouOptionMirrorcasterInfoEnumFaction", "TouOptionMirrorcasterInfoEnumNothing"]);

    [ModdedToggleOption("TouOptionMirrorcasterAccumulateMultipleUnleashes")]
    public bool MultiUnleash { get; set; } = false;

    [ModdedNumberOption("TouOptionMirrorcasterMaxNumberOfMagicMirrors", 1f, 15f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxMirrors { get; set; } = 5f;
}

public enum MirrorOption
{
    Mirrorcaster,
    MirrorcasterAndKiller
}

public enum MirrorAttackInfo
{
    Role,
    Subalignment,
    Faction,
    Nothing
}