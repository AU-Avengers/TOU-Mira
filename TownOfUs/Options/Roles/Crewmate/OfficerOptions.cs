using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class OfficerOptions : AbstractRoleOptionGroup<OfficerRole>, IWikiSummaryProvider
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Officer", "Officer");

    public ModdedNumberOption ShootCooldown { get; set; } = new("TouOptionOfficerShootCooldown", 5f, 2.5f, 30f, 2.5f,
        MiraNumberSuffixes.Seconds);

    public ModdedNumberOption LoadCooldown { get; set; } = new("TouOptionOfficerLoadCooldown", 30f, 2.5f, 120f, 2.5f,
        MiraNumberSuffixes.Seconds);

    public ModdedToggleOption CanSelfReport { get; set; } = new("TouOptionOfficerCanSelfReport", false);

    public ModdedToggleOption FirstRoundShooting { get; set; } = new("TouOptionOfficerFirstRound", false);

    public ModdedToggleOption CanOnlyShootActiveKillers { get; set; } =
        new("TouOptionOfficerCanOnlyShootActiveKillers", true);

    public ModdedToggleOption CrewKillingAreInnocent { get; set; } =
        new("TouOptionOfficerCrewKillingAreInnocent", false)
        {
            Visible = () => OptionGroupSingleton<OfficerOptions>.Instance.CanOnlyShootActiveKillers
        };

    public ModdedToggleOption NonKillingNeutralsAreInnocent { get; set; } =
        new("TouOptionOfficerNonKillingNeutralsAreInnocent", false)
        {
            Visible = () => !OptionGroupSingleton<OfficerOptions>.Instance.CanOnlyShootActiveKillers
        };

    public ModdedNumberOption MaxBulletsTotal { get; set; } = new("TouOptionOfficerMaxBulletsTotal", 9f, 3f, 15f, 1f,
        MiraNumberSuffixes.None);

    public ModdedNumberOption MaxBulletsAtOnce { get; set; } = new("TouOptionOfficerMaxBulletsAtOnce", 3f, 2f, 9f, 1f,
        MiraNumberSuffixes.None);

    public ModdedNumberOption RoundsPunished { get; set; } = new("TouOptionOfficerRoundPunishment", 1f, 1f, 5f, 1f,
        MiraNumberSuffixes.None);

    public IReadOnlyDictionary<StringNames, WikiSummaryGroup> SummaryGroups =>
        new Dictionary<StringNames, WikiSummaryGroup>
        {
            [ShootCooldown.StringName] = new(
                new HashSet<StringNames>
                {
                    LoadCooldown.StringName,
                    MaxBulletsTotal.StringName,
                    MaxBulletsAtOnce.StringName
                },
                GetWikiOptionSummaryLines),
        };

    private string[] GetWikiOptionSummaryLines()
    {
        var bullets = MiraLocaleManager.Get("TouOptionOfficerBulletsSummary");
        int maxBullets = MaxBulletsTotal;
        int activeBullets = MaxBulletsAtOnce;
        var cooldowns = MiraLocaleManager.Get("TouOptionOfficerCooldownSummary");
        var shootCd = ShootCooldown.Value;
        var loadCd = LoadCooldown.Value;

        var newArray2 = new []
        {
            cooldowns.Replace("<shoot>", shootCd.ToString(TownOfUsPlugin.Culture)).Replace("<load>", loadCd.ToString(TownOfUsPlugin.Culture)),
            bullets.Replace("<once>", activeBullets.ToString(TownOfUsPlugin.Culture)).Replace("<total>", maxBullets.ToString(TownOfUsPlugin.Culture))
        };
        return newArray2;
    }
}
