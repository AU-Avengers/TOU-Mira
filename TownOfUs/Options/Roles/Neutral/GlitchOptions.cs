using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class GlitchOptions : AbstractRoleOptionGroup<GlitchRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Glitch", "Glitch");

    [ModdedNumberOption("TouOptionGlitchKillCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float KillCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionGlitchMimicCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float MimicCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionGlitchMimicDuration", 5f, 15f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float MimicDuration { get; set; } = 10f;

    [ModdedToggleOption("TouOptionGlitchMoveInMimicMenu")]
    public bool MoveWithMenu { get; set; } = true;

    [ModdedNumberOption("TouOptionGlitchHackCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float HackCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionGlitchHackDuration", 5f, 15f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float HackDuration { get; set; } = 10f;
    public ModdedEnumOption<GlitchVent> CanVent { get; set; } = new("TouOptionGlitchCanVent", GlitchVent.Always, string.Empty, null,
        ["TouOptionGlitchCanVentEnumNever", "TouOptionGlitchCanVentEnumUnlessMimicking", "TouOptionGlitchCanVentEnumAlways"]);
}

public enum GlitchVent
{
    Never,
    Unmimic,
    Always,
}