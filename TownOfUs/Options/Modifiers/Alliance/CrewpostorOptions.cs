using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Modifiers.Game.Alliance;
using UnityEngine;

namespace TownOfUs.Options.Modifiers.Alliance;

public sealed class CrewpostorOptions : AbstractTouModifierOptionGroup<CrewpostorModifier>
{
    public override Func<bool> GroupVisible => () => RoleOptions.IsClassicRoleAssignment;
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Modifier.Crewpostor", "Crewpostor");
    public override uint GroupPriority => 10;
    public override Color GroupColor => Palette.ImpostorRoleHeaderRed;

    public ModdedToggleOption CrewpostorReplacesImpostor { get; set; } =
        new("TouOptionCrewpostorReplacesImpostor", true);

    public ModdedToggleOption CanAlwaysSabotage { get; set; } =
        new("TouOptionCrewpostorCanAlwaysSabotage", false);

    public ModdedToggleOption CrewpostorVision { get; set; } =
        new("TouOptionCrewpostorVision", true);

    public ModdedToggleOption ShowsAsImpostor { get; set; } =
        new("TouOptionCrewpostorShowsAsImpostor", false);

    public ModdedNumberOption CrewpostorMinPlayers { get; set; } =
        new("TouOptionCrewpostorMinPlayers", 4f, 2f, 15f, 1f,
            MiraNumberSuffixes.None, "0.#");
}
