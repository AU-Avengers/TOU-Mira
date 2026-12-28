using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace TownOfUs.Options;

public sealed class VanillaTweakOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Options.Groups.VanillaTweaks");
    public override uint GroupPriority => 1;
    public override LoadableAsset<Sprite> Sprite => TouRoleIcons.Scientist;

    public ModdedEnumOption<NameSight> HideNamesOutOfSight { get; set; } =
        new("TouOptionPlayerNameHiding", NameSight.Basic, "TouOptionPlayerNameHidingEnum");

    public ModdedEnumOption<ValidNameTweak> HidePlayerNamesValid { get; set; } =
        new("TouOptionHidePlayerNamesValid", ValidNameTweak.JustPlayerNames, string.Empty, null,
        [
            "TouOptionHidePlayerNamesValidEnumJustPlayerNames",
            "TouOptionHidePlayerNamesValidEnumToNonRevealed",
            "TouOptionHidePlayerNamesValidEnumToNonEveryone"
        ])
        {
            Visible = () =>
                OptionGroupSingleton<VanillaTweakOptions>.Instance.HideNamesOutOfSight.Value is not NameSight.Basic
        };

    public ModdedToggleOption TickCooldownsInMinigame { get; set; } =
        new("TouOptionTickCooldownsInMinigame", true);

    public ModdedToggleOption ParallelMedbay { get; set; } =
        new("TouOptionParallelMedbay", true);

    public ModdedToggleOption MedscanWalk { get; set; } =
        new("TouOptionMedscanWalk", true);

    public ModdedEnumOption<SkipState> SkipButtonDisable { get; set; } =
        new("TouOptionSkipButtonDisable", SkipState.No, string.Empty, null,
            [
                "TouOptionSkipButtonDisableEnumNever",
                "TouOptionSkipButtonDisableEnumEmergency",
                "TouOptionSkipButtonDisableEnumAlways"
            ]);

    public ModdedToggleOption HideVentAnimationNotInVision { get; set; } =
        new("TouOptionHideVentAnimationNotInVision", true);

    public ModdedEnumOption<PetVisibility> ShowPetsMode { get; set; } =
        new("TouOptionShowPetsMode", PetVisibility.AlwaysVisible, string.Empty, null,
            [
                "TouOptionShowPetsModeEnumClientSide",
                "TouOptionShowPetsModeEnumWhenAlive",
                "TouOptionShowPetsModeEnumAlwaysVisible"
            ]);

    public ModdedEnumOption<PetHidden> HidePetsOnBodyRemove { get; set; } =
        new("TouOptionHidePetsOnBodyRemove", PetHidden.DuringRound, string.Empty, null,
            [
                "TouOptionHidePetsOnBodyRemoveEnumNever",
                "TouOptionHidePetsOnBodyRemoveEnumDuringRound",
                "TouOptionHidePetsOnBodyRemoveEnumAlways"
            ])
        {
            Visible = () =>
                OptionGroupSingleton<VanillaTweakOptions>.Instance.ShowPetsMode.Value
                is not PetVisibility.WhenAlive,
            SharedWith = [typeof(TownOfUs.Roles.Impostor.JanitorRole), typeof(TownOfUs.Roles.Neutral.ChefRole), typeof(ViperRole)]

        };

    public bool CanPauseCooldown => !TickCooldownsInMinigame &&
                                   (Minigame.Instance &&
                                    Minigame.Instance is not IngameWikiMinigame);

    public PetHidden PetVisibilityUponDeath =>
        (ShowPetsMode.Value is PetVisibility.WhenAlive)
            ? PetHidden.Never
            : HidePetsOnBodyRemove;
}
public enum NameSight
{
    Basic,
    RoomBased,
    Harsh,
    AlwaysHidden
}
public enum ValidNameTweak
{
    JustPlayerNames,
    NonRevealed,
    Everyone
}

public enum SkipState
{
    No,
    Emergency,
    Always
}

public enum PetVisibility
{
    ClientSide,
    WhenAlive,
    AlwaysVisible
}

public enum PetHidden
{
    Never,
    DuringRound,
    Remove
}
