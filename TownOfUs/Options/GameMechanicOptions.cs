using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace TownOfUs.Options;

public sealed class GameMechanicOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Options.Groups.GameMechanics");
    public override uint GroupPriority => 1;
    public override LoadableAsset<Sprite> Sprite => TouRoleIcons.Engineer;

    /*[ModdedToggleOption("TouOptionHideNamesOutOfSight")]
    public bool HideNamesOutOfSight { get; set; } = true;*/

    [ModdedToggleOption("TouOptionCrewKillersContinue")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Crewmate.JailorRole), typeof(TownOfUs.Roles.Crewmate.SwapperRole), typeof(TownOfUs.Roles.Crewmate.PoliticianRole), typeof(TownOfUs.Roles.Crewmate.ProsecutorRole), typeof(TownOfUs.Roles.Crewmate.TimeLordRole))]
    public bool CrewKillersContinue { get; set; } = true;

    [ModdedToggleOption("TouOptionAnonymousShields")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Crewmate.MedicRole), typeof(TownOfUs.Roles.Crewmate.WardenRole), typeof(TownOfUs.Roles.Crewmate.ClericRole), typeof(TownOfUs.Roles.Crewmate.MirrorcasterRole) )]
    public bool AnonymousShields { get; set; } = false;

    public ModdedEnumOption<BodyVitalsMode> CleanedBodiesAppearance { get; set; } =
        new("TouOptionCleanedBodiesAppearance", BodyVitalsMode.Missing, string.Empty, null,
            [
                "TouOptionCleanedBodiesAppearanceEnumMissing",
                "TouOptionCleanedBodiesAppearanceEnumDead",
                "TouOptionCleanedBodiesAppearanceEnumDisconnected"
            ])
            {
                SharedWith = [typeof(TownOfUs.Roles.Impostor.JanitorRole), typeof(TownOfUs.Roles.Neutral.ChefRole), typeof(ViperRole)]
            };

    public ModdedEnumOption<KillColor> KillAnimationBackgroundColor { get; set; } =
        new("TouOptionKillAnimationBackgroundColor", KillColor.Red, string.Empty, null,
            [
                "TouOptionKillAnimationBackgroundColorEnumRed",
                "TouOptionKillAnimationBackgroundColorEnumFaction",
                "TouOptionKillAnimationBackgroundColorEnumRoleColor"
            ]);

    public ModdedToggleOption ShowInfoSensitiveKillAnimations { get; set; } =
        new("TouOptionShowInfoSensitiveKillAnimations", true);

    public ModdedNumberOption PlayerCountWhenSabotagesDisable { get; set; } =
        new("TouOptionPlayerCountWhenSabotagesDisable",
            2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0.#");

    public ModdedToggleOption CanSabotageWhenDead { get; set; } =
        new("TouOptionCanSabotageWhenDead", true);

    public ModdedNumberOption PlayerCountWhenVentsDisable { get; set; } =
        new("TouOptionPlayerCountWhenVentsDisable",
            2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0.#");

    public ModdedToggleOption GhostwalkerFixSabos { get; set; } =
        new("TouOptionGhostwalkerFixSabos", false)
        {
        SharedWith = [typeof(TownOfUs.Roles.Neutral.SpectreRole), typeof(TownOfUs.Roles.Crewmate.HaunterRole)],
        };

    public ModdedEnumOption<GhostwalkerVentMode> GhostwalkerVentSpawn { get; set; } =
        new("TouOptionGhostwalkerVentSpawn", GhostwalkerVentMode.Crewmates, string.Empty, null,
            [
                "TouOptionGhostwalkerVentSpawnEnumNone",
                "TouOptionGhostwalkerVentSpawnEnumCrewmates",
                "TouOptionGhostwalkerVentSpawnEnumEvils",
                "TouOptionGhostwalkerVentSpawnEnumAll"
            ]){
        SharedWith = [typeof(TownOfUs.Roles.Neutral.SpectreRole), typeof(TownOfUs.Roles.Crewmate.HaunterRole)],
        };

    [ModdedNumberOption("TouOptionTempSaveCdReset", 0f, 15f, 0.5f,
        MiraNumberSuffixes.Seconds, "0.#")]
    public float TempSaveCdReset { get; set; } = 5f;

    public ModdedNumberOption FullSaveCdMultiplier { get; set; } =
        new("TouOptionFullSaveCdMultiplier",
            0.5f, 0.25f, 1f, 0.05f, MiraNumberSuffixes.Multiplier, "0.#");
}
public enum GhostwalkerVentMode
{
    None,
    Crewmates,
    Evils,
    All,
}

public enum BodyVitalsMode
{
    Missing,
    Dead,
    Disconnected
}

public enum KillColor
{
    Red,
    Faction,
    RoleColor
}
