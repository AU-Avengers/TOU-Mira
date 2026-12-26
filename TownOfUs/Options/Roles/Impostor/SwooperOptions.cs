using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class SwooperOptions : AbstractRoleOptionGroup<SwooperRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Swooper", "Swooper");

    [ModdedNumberOption("TouOptionSwooperSwoopUsesPerRound", 0f, 10f, 1f, MiraNumberSuffixes.None, "0", true)]
    public float MaxSwoops { get; set; } = 0f;

    [ModdedNumberOption("TouOptionSwooperSwoopCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float SwoopCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionSwooperSwoopDuration", 5f, 15f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float SwoopDuration { get; set; } = 10f;

    public ModdedEnumOption<SwoopTracking> TrackedMidSwoop { get; set; } = new("TouOptionSwooperTrackedWhileInvisible", SwoopTracking.Always, string.Empty, null,
        ["TouOptionSwooperTrackingEnumNever", "TouOptionSwooperTrackingEnumNotByRadar", "TouOptionSwooperTrackingEnumAlways"]);

    public ModdedEnumOption<SwooperVent> CanVent { get; set; } = new("TouOptionSwooperCanVent", SwooperVent.Visible, string.Empty, null,
        ["TouOptionSwooperVentEnumNever", "TouOptionSwooperVentEnumWhileVisible", "TouOptionSwooperVentEnumAlways"]);
}

public enum SwooperVent
{
    Never,
    Visible,
    Always,
}

public enum SwoopTracking
{
    Never,
    NonRadar,
    Always
}