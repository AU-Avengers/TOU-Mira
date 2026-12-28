using MiraAPI.GameOptions;
using MiraAPI.Networking;
using TownOfUs.Options.Modifiers.Alliance;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class WerewolfKillButton : TownOfUsKillRoleButton<WerewolfRole, PlayerControl>, IDiseaseableButton,
    IKillButton, ILegacyCapable
{
    public override string Name => TranslationController.Instance.GetStringWithDefault(StringNames.KillLabel, "Kill");
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Werewolf;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<WerewolfOptions>.Instance.RampageKillCooldown, 0.5f, 120f);
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyVanillaAssets.KillSprite : TouNeutAssets.WerewolfKillSprite;

    public void SetDiseasedTimer(float multiplier)
    {
        SetTimer(Cooldown * multiplier);
    }
    public GameObject RampageLockedButton { get; set; }

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        RampageLockedButton = Button!.CreateDisabledButtonSprite(TouAssets.RampageLockSprite);
    }

    public override bool CanUse()
    {
        var onRampage = Role && Role.Rampaging;
        RampageLockedButton.SetActive(!onRampage);

        return onRampage && base.CanUse();
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            Error("Werewolf Shoot: Target is null");
            return;
        }

        PlayerControl.LocalPlayer.RpcCustomMurder(Target, MeetingCheck.OutsideMeeting);
    }

    public override PlayerControl? GetTarget()
    {
        if (!OptionGroupSingleton<LoversOptions>.Instance.LoversKillEachOther && PlayerControl.LocalPlayer.IsLover())
        {
            return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance, false, x => !x.IsLover());
        }

        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance);
    }
}