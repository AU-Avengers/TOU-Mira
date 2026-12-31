using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class BootleggerOptions : AbstractRoleOptionGroup<BootleggerRole>, IWikiSummaryProvider
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Bootlegger", "Bootlegger");

    public ModdedNumberOption RoleblockCooldown { get; } =
        new("TouOptionBarkeeperRoleblockCooldown", 22.5f, 15f, 120f, 2.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption RoleblockDelayMin { get; } =
        new("TouOptionBarkeeperRoleblockDelayMin", 1.5f, 1f, 10f, 0.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption RoleblockDelayMax { get; } =
        new("TouOptionBarkeeperRoleblockDelayMax", 5f, 1f, 10f, 0.5f, MiraNumberSuffixes.Seconds);

    public ModdedEnumOption<PoisonTrigger> PoisonRoleblockTrigger { get; } =
        new("TouOptionBootleggerPoisonTriggersOn", PoisonTrigger.OnDurationEnd, string.Empty, null,
            ["TouOptionBootleggerPoisonTriggerEnumDelayEnd", "TouOptionBootleggerPoisonTriggerEnumMeetingStart", "TouOptionBootleggerPoisonTriggerEnumMeetingEnd"]);

    public ModdedNumberOption ForcedPoisonDelay { get; } =
        new("TouOptionBootleggerPoisonDelay", 15f, 5f, 30f, 2.5f, MiraNumberSuffixes.Seconds)
        {
            Visible = () => OptionGroupSingleton<BootleggerOptions>.Instance.PoisonRoleblockTrigger.Value is PoisonTrigger.OnDurationEnd
        };

    public IReadOnlyDictionary<StringNames, WikiSummaryGroup> SummaryGroups =>
        new Dictionary<StringNames, WikiSummaryGroup>
        {
            [RoleblockDelayMin.StringName] = new(
                new HashSet<StringNames>
                {
                    RoleblockDelayMax.StringName,
                },
                GetWikiOptionSummaryLines),
        };

    private string[] GetWikiOptionSummaryLines()
    {
        string[] array =
        [
            MiraLocaleManager.Get("TouOptionBarkeeperRoleblockDelaySummarized")
                .Replace("<min>", RoleblockDelayMin.Value.ToString(TownOfUsPlugin.Culture))
                .Replace("<max>", RoleblockDelayMax.Value.ToString(TownOfUsPlugin.Culture))
        ];
        return array;
    }
}

public enum PoisonTrigger
{
    OnDurationEnd,
    OnMeetingStart,
    OnMeetingEnd
}