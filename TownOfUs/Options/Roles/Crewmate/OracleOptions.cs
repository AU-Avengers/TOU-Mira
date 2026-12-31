using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class OracleOptions : AbstractRoleOptionGroup<OracleRole>, IWikiSummaryProvider
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Oracle", "Oracle");

    [ModdedNumberOption("TouOptionOracleConfessCooldown", 1f, 30f, 1f, MiraNumberSuffixes.Seconds)]
    public float ConfessCooldown { get; set; } = 20f;

    [ModdedNumberOption("TouOptionOracleBlessCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float BlessCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionOracleRevealAccuracy", 0f, 100f, suffixType: MiraNumberSuffixes.Percent)]
    public float RevealAccuracyPercentage { get; set; } = 80f;

    public ModdedToggleOption ShowNeutralBenignAsEvil { get; set; } = new("TouOptionOracleNeutralBenignShowEvil", false);

    public ModdedToggleOption ShowNeutralEvilAsEvil { get; set; } = new("TouOptionOracleNeutralEvilShowEvil", false);

    public ModdedToggleOption ShowNeutralKillingAsEvil { get; set; } = new("TouOptionOracleNeutralKillingShowEvil", true);

    public ModdedToggleOption ShowNeutralOutlierAsEvil { get; set; } = new("TouOptionOracleNeutralOutlierShowEvil", true);

    public IReadOnlyDictionary<StringNames, WikiSummaryGroup> SummaryGroups =>
        new Dictionary<StringNames, WikiSummaryGroup>
        {
            [ShowNeutralBenignAsEvil.StringName] = new(
                new HashSet<StringNames>
                {
                    ShowNeutralEvilAsEvil.StringName,
                    ShowNeutralKillingAsEvil.StringName,
                    ShowNeutralOutlierAsEvil.StringName,
                },
                GetWikiOptionSummaryLines),
        };

    private string[] GetWikiOptionSummaryLines()
    {
        var title = MiraLocaleManager.Get("TouOptionOracleNeutralsThatShowEvil");
        var nbValid = ShowNeutralBenignAsEvil;
        var neValid = ShowNeutralEvilAsEvil;
        var nkValid = ShowNeutralKillingAsEvil;
        var noValid = ShowNeutralOutlierAsEvil;

        if (!nbValid && !neValid && !nkValid && !noValid)
        {
            var newArray = new []
                { $"{title}: {MiraLocaleManager.Get("TouOptionOracleNeutBadNone")}" };
            return newArray;
        }

        var selected = new List<string>();
        if (nbValid) selected.Add(MiraLocaleManager.Get("TouOptionOracleNeutBadBenign"));
        if (neValid) selected.Add(MiraLocaleManager.Get("TouOptionOracleNeutBadEvil"));
        if (nkValid) selected.Add(MiraLocaleManager.Get("TouOptionOracleNeutBadKilling"));
        if (noValid) selected.Add(MiraLocaleManager.Get("TouOptionOracleNeutBadOutlier"));

        var names = selected
            .Distinct();

        var newArray2 = new []
            { $"{title}: {string.Join(", ", names)}" };
        return newArray2;
    }
}