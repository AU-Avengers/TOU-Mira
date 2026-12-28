using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using UnityEngine;

namespace TownOfUs.Options;

public sealed class RoleExclusionOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Options.Groups.RoleExclusions");
    public override uint GroupPriority => 2;
    public override LoadableAsset<Sprite> Sprite => TouRoleIcons.Ambassador;
    public override Func<bool> GroupVisible => () => RoleOptions.IsClassicRoleAssignment;

    [ModdedToggleOption("TouOptionExclusiveCleaningRoles")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Impostor.JanitorRole), typeof(TownOfUs.Roles.Neutral.ChefRole), typeof(ViperRole))]
    public bool CleaningRoles { get; set; } = false;

    [ModdedToggleOption("TouOptionExclusiveFramingRoles")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Impostor.MorphlingRole), typeof(ShapeshifterRole))]
    public bool FramingRoles { get; set; } = false;

    [ModdedToggleOption("TouOptionExclusiveRevivingRoles")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Crewmate.TimeLordRole), typeof(TownOfUs.Roles.Crewmate.AltruistRole))]
    public bool RevivingRoles { get; set; } = false;

    [ModdedToggleOption("TouOptionExclusiveBlindingRoles")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Impostor.GrenadierRole), typeof(TownOfUs.Roles.Impostor.EclipsalRole))]
    public bool BlindingRoles { get; set; } = false;

    [ModdedToggleOption("TouOptionExclusiveMunicipalRoles")]
    [ModdedOptionSharedWith(typeof(TownOfUs.Roles.Crewmate.OfficerRole), typeof(TownOfUs.Roles.Crewmate.SheriffRole))]
    public bool MunicipalRoles { get; set; } = false;
}
