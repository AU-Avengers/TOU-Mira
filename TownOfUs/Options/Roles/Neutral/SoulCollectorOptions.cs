using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class SoulCollectorOptions : AbstractRoleOptionGroup<SoulCollectorRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.SoulCollector", "Soul Collector");

    [ModdedNumberOption("TouOptionSoulCollectorReapCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ReapCooldown { get; set; } = 25f;
    public ModdedNumberOption ReapUses { get; } = new("TouOptionSoulCollectorReapUses", 5f, 0f, 30f, 1f, "∞", "#", MiraNumberSuffixes.None, "0");
    public ModdedNumberOption ReapRadius { get; set; } = new("TouOptionSoulCollectorReapRadius", 0.3f, 0.05f, 1f, 0.05f,
        MiraNumberSuffixes.Distance, "0.00");
    public ModdedNumberOption LivingReapsToGainPassiveSoul { get; } = new("TouOptionSoulCollectorLivingReapsToGainPassiveSoul", 3f, 0f, 10f, 1f, "#", "#", MiraNumberSuffixes.None, "0");
    public ModdedNumberOption SoulsNeededToWin { get; } = new("TouOptionSoulCollectorSoulsNeededToWin", 6f, 3f, 10f, 1f, "#", "#", MiraNumberSuffixes.None, "0");

    [ModdedNumberOption("TouOptionSoulCollectorCollectCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float CollectCooldown { get; set; } = 5f;
    public ModdedNumberOption CollectUses { get; } = new("TouOptionSoulCollectorCollectUses", 5f, 0f, 30f, 1f, "∞", "#", MiraNumberSuffixes.None, "0");

    [ModdedEnumOption<ScWinOptions>("TouOptionSoulCollectorAfterWin", ["TouOptionSoulCollectorWinEnumEndsGame", "TouOptionSoulCollectorWinEnumDrains", "TouOptionSoulCollectorWinEnumNothing"])]
    public ScWinOptions DeathWin { get; set; } = ScWinOptions.EndsGame;

    public ModdedToggleOption DeathAnonymizeWin { get; set; } =
        new("TouOptionNeutAnonymousVictoryWin", false)
        {
            Visible = () => OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathWin is not ScWinOptions.EndsGame
        };

    public ModdedNumberOption RoundsNeededForArmageddon { get; } = new(
        "TouOptionSoulCollectorRoundsNeededForArmageddon", 1f, 0f, 5f, 1f, "#", "#", MiraNumberSuffixes.None, "0")
    {
        Visible = () => OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathWin is ScWinOptions.EndsGame
    };

    [ModdedToggleOption("TouOptionSoulCollectorCanVent")]
    public bool CanVent { get; set; }

    [ModdedToggleOption("TouOptionSoulCollectorImpVision")]
    public bool ImpostorVision { get; set; } = true;
}
public enum ScWinOptions
{
    EndsGame,
    Drains,
    Nothing
}