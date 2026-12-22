using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class ImitatorOptions : AbstractRoleOptionGroup<ImitatorRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Imitator", "Imitator");

    public ModdedToggleOption ImitateNeutrals { get; set; } = new("TouOptionImitatorImitateNeutrals", true);

    public ModdedToggleOption ImitateImpostors { get; set; } = new("TouOptionImitatorImitateImpostors", true);

    public ModdedToggleOption ImitateBasicCrewmate { get; set; } = new("TouOptionImitatorImitateBasicCrewmate", true);

    public ModdedEnumOption<CacheRoleGuess> ImitatorGuess { get; set; } = new("TouOptionImitatorGuessAs",
        CacheRoleGuess.ActiveOrCachedRole, string.Empty, null,
        [
            "TouOptionImitatorGuessEnumCached", "TouOptionImitatorGuessEnumActive",
            "TouOptionImitatorGuessEnumActiveOrCached"
        ]);
}