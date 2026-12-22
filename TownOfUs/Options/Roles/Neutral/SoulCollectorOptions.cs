using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class SoulCollectorOptions : AbstractRoleOptionGroup<SoulCollectorRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.SoulCollector", "Soul Collector");

    [ModdedNumberOption("TownOfUsMira.Role.SoulCollector.Options.ReapCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ReapCooldown { get; set; } = 25f;
    public ModdedNumberOption ReapUses { get; } = new("TownOfUsMira.Role.SoulCollector.Options.ReapUses", 5f, 0f, 30f, 1f, "∞", "#", MiraNumberSuffixes.None, "0");
    public ModdedNumberOption ReapRadius { get; set; } = new("TownOfUsMira.Role.SoulCollector.Options.ReapRadius", 0.3f, 0.05f, 1f, 0.05f,
        MiraNumberSuffixes.Distance, "0.00");
    public ModdedNumberOption LivingReapsToGainPassiveSoul { get; } = new("TownOfUsMira.Role.SoulCollector.Options.LivingReapsToGainPassiveSoul", 3f, 0f, 10f, 1f, "#", "#", MiraNumberSuffixes.None, "0");
    public ModdedNumberOption SoulsNeededToWin { get; } = new("TownOfUsMira.Role.SoulCollector.Options.SoulsNeededToWin", 6f, 3f, 10f, 1f, "#", "#", MiraNumberSuffixes.None, "0");

    [ModdedNumberOption("TownOfUsMira.Role.SoulCollector.Options.CollectCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float CollectCooldown { get; set; } = 5f;
    public ModdedNumberOption CollectUses { get; } = new("TownOfUsMira.Role.SoulCollector.Options.CollectUses", 5f, 0f, 30f, 1f, "∞", "#", MiraNumberSuffixes.None, "0");

    [ModdedEnumOption<ScWinOptions>("TownOfUsMira.Role.SoulCollector.Options.AfterWin", "", null, ["TownOfUsMira.Role.SoulCollector.Options.WinEnumEndsGame", "TownOfUsMira.Role.SoulCollector.Options.WinEnumCondemns", "TownOfUsMira.Role.SoulCollector.Options.WinEnumNothing"])]
    public ScWinOptions DeathWin { get; set; } = ScWinOptions.EndsGame;

    public ModdedToggleOption DeathAnonymizeWin { get; set; } =
        new("TouOptionNeutAnonymousVictoryWin", false)
        {
            Visible = () => OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathWin is not ScWinOptions.EndsGame
        };

    // TODO: UNCOMMENT AFTERWARDS
    /*public ModdedNumberOption RoundsNeededForArmageddon { get; } = new(
        "TownOfUsMira.Role.SoulCollector.Options.RoundsNeededForArmageddon", 1f, 0f, 5f, 1f, "#", "#", MiraNumberSuffixes.None, "0")
    {
        Visible = () => OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathWin is ScWinOptions.EndsGame
    };*/

    [ModdedToggleOption("TownOfUsMira.Role.SoulCollector.Options.CanVent")]
    public bool CanVent { get; set; }

    [ModdedToggleOption("TownOfUsMira.Role.SoulCollector.Options.ImpVision")]
    public bool ImpostorVision { get; set; } = true;
}
public enum ScWinOptions
{
    EndsGame,
    Condemns,
    Nothing
}