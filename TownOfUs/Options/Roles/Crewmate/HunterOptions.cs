using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class HunterOptions : AbstractRoleOptionGroup<HunterRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Hunter", "Hunter");

    [ModdedNumberOption("TouOptionHunterKillCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float HunterKillCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionHunterStalkCooldown", 1f, 30f, 1f, MiraNumberSuffixes.Seconds)]
    public float HunterStalkCooldown { get; set; } = 20f;

    [ModdedNumberOption("TouOptionHunterStalkDuration", 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float HunterStalkDuration { get; set; } = 25f;

    public ModdedNumberOption StalkUses { get; } = new("TouOptionHunterStalkUses", 5f, -1f, 30f, 1f, "0", "∞",
        MiraNumberSuffixes.None, "0");

    public ModdedNumberOption StalkPerTasks { get; } = new("TouOptionHunterStalksPerTasks", 1f, 0f, 15f, 1f, "Off", "#",
        MiraNumberSuffixes.None, "0")
    {
        Visible = () => OptionGroupSingleton<HunterOptions>.Instance.StalkUses != -1
    };

    public ModdedEnumOption<StalkTriggered> StalkTriggeredBy { get; set; } = new("TouOptionHunterStalkTriggeredBy",
        StalkTriggered.Always, string.Empty, null,
        [
            "TouOptionHunterStalkTriggerEnumAlways", "TouOptionHunterStalkTriggerEnumInteraction"
        ]);

    public ModdedToggleOption SeesTypeOfInteraction { get; } = new("TouOptionHunterSeesTypeOfInteraction", true)
    {
        Visible = () =>
            OptionGroupSingleton<HunterOptions>.Instance.StalkTriggeredBy.Value is StalkTriggered.Always
    };

    [ModdedToggleOption("TouOptionHunterRetributionOnVote")]
    public bool RetributionOnVote { get; set; } = true;

    public ModdedEnumOption<RetributionVoteTarget> RetributionOnVoteTarget { get; set; } = new("TouOptionHunterRetributionOnVoteTarget",
        RetributionVoteTarget.Random, string.Empty, null,
        [
            "TouOptionHunterRetributionEnumFirst", "TouOptionHunterRetributionEnumLast", "TouOptionHunterRetributionEnumRandom"
        ])
    {
        Visible = () =>
            OptionGroupSingleton<HunterOptions>.Instance.RetributionOnVote
    };

    [ModdedToggleOption("TouOptionHunterSameRoundKillPunishment")]
    public bool SameRoundKillPunishment { get; set; } = true;

    [ModdedToggleOption("TouOptionHunterHunterBodyReport")]
    public bool HunterBodyReport { get; set; } = false;
}

public enum StalkTriggered
{
    Always,
    Interactions
}

public enum RetributionVoteTarget
{
    First,
    Last,
    Random
}