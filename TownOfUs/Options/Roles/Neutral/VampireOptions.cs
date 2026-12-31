using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class VampireOptions : AbstractRoleOptionGroup<VampireRole>, IWikiSummaryProvider
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Vampire", "Vampire");

    [ModdedNumberOption("TouOptionVampireBiteCooldown", 5f, 120f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float BiteCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionVampireMaxVamps", 2, 5, 1, MiraNumberSuffixes.None, "0")]
    public float MaxVampires { get; set; } = 2;

    [ModdedToggleOption("TouOptionVampireImpostorVision")]
    public bool HasVision { get; set; } = true;

    [ModdedToggleOption("TouOptionVampireNewVampsAssassinate")]
    public bool CanGuessAsNewVamp { get; set; } = true;
    public ModdedToggleOption ConvertNeutralBenign { get; set; } = new("TouOptionVampireConvertNeutralBenign", true);
    public ModdedToggleOption ConvertNeutralEvil { get; set; } = new("TouOptionVampireConvertNeutralEvil", true);
    public ModdedToggleOption ConvertNeutralOutlier { get; set; } = new("TouOptionVampireConvertNeutralOutlier", false);
    public ModdedToggleOption ConvertLovers { get; set; } = new("TouOptionVampireConvertLovers", false);

    [ModdedToggleOption("TouOptionVampireNewVampiresConvert")]
    public bool CanConvertAsNewVamp { get; set; } = true;

    [ModdedToggleOption("TouOptionVampireCanVent")]
    public bool CanVent { get; set; } = true;

    public IReadOnlyDictionary<StringNames, WikiSummaryGroup> SummaryGroups =>
        new Dictionary<StringNames, WikiSummaryGroup>
        {
            [ConvertNeutralBenign.StringName] = new(
                new HashSet<StringNames>
                {
                    ConvertNeutralEvil.StringName,
                    ConvertNeutralOutlier.StringName,
                },
                GetWikiOptionSummaryLines),
        };

    private string[] GetWikiOptionSummaryLines()
    {
        var title = MiraLocaleManager.Get("TouOptionVampireValidNeutralConversions");
        var nbValid = ConvertNeutralBenign;
        var neValid = ConvertNeutralEvil;
        var noValid = ConvertNeutralOutlier;

        if (!nbValid && !neValid && !noValid)
        {
            var newArray = new []
                { $"{title}: {MiraLocaleManager.Get("TouOptionVampireNeutConvertNone")}" };
            return newArray;
        }

        var selected = new List<string>();
        if (nbValid) selected.Add(MiraLocaleManager.Get("TouOptionVampireNeutConvertBenign"));
        if (neValid) selected.Add(MiraLocaleManager.Get("TouOptionVampireNeutConvertEvil"));
        if (noValid) selected.Add(MiraLocaleManager.Get("TouOptionVampireNeutConvertOutlier"));

        var names = selected
            .Distinct();

        var newArray2 = new []
            { $"{title}: {string.Join(", ", names)}" };
        return newArray2;
    }
}
