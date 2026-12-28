using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Buttons;
using TownOfUs.Options;
using UnityEngine;

namespace TownOfUs.Modifiers.Other;

public sealed class RoleblockedModifier(PlayerControl roleblocker, bool invertControls, bool hangover, float blockDuration, float hangoverDuration) : DisabledModifier
{
    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Modifier.Roleblocked");
    public override bool HideOnUi => false;
    public override LoadableAsset<Sprite>? ModifierIcon => TouRoleIcons.Barkeeper;
    public override bool Unique => false;
    public override bool CanUseAbilities => false;
    public override bool CanUseConsoles => !OptionGroupSingleton<RoleblockOptions>.Instance.RoleblockAffectsConsoles;
    public override bool CanOpenMap => CanUseConsoles;
    public override bool CanReport => CanUseConsoles;
    public override float Duration => blockDuration;
    public float HangoverDuration => hangoverDuration;
    public bool InvertControls => invertControls;
    public bool Hangover => hangover;
    public override bool AutoStart => true;
    public PlayerControl Roleblocker = roleblocker;
    private List<GameObject> CustomButtonBlockedSprites { get; } = [];
    private GameObject ReportButtonBlockedSprite { get; set; }
    private GameObject KillButtonBlockedSprite { get; set; }
    private GameObject VentButtonBlockedSprite { get; set; }
    private GameObject UseButtonBlockedSprite { get; set; }
    private GameObject SabotageButtonBlockedSprite { get; set; }

    public override string GetDescription()
    {
        return MiraLocaleManager.Get("TownOfUsMira.Modifier.RoleblockedDescription");
    }

    public override void OnActivate()
    {
        base.OnActivate();
        if (Player.AmOwner)
        {
            ReportButtonBlockedSprite = !CanUseConsoles ? HudManager.Instance.ReportButton.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite) : null!;
            ReportButtonBlockedSprite?.SetHackActive(true);
            KillButtonBlockedSprite = HudManager.Instance.KillButton.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite);
            KillButtonBlockedSprite.SetHackActive(true);
            VentButtonBlockedSprite = HudManager.Instance.ImpostorVentButton.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite);
            VentButtonBlockedSprite.SetHackActive(true);
            UseButtonBlockedSprite = !CanUseConsoles ? HudManager.Instance.UseButton.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite) : null!;
            UseButtonBlockedSprite?.SetHackActive(true);
            SabotageButtonBlockedSprite = !CanUseConsoles ? HudManager.Instance.SabotageButton.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite) : null!;
            SabotageButtonBlockedSprite?.SetHackActive(true);
            foreach (var button in CustomButtonManager.Buttons)
            {
                if (button is FakeVentButton)
                {
                    continue;
                }

                var sprite = button!.Button!.CreateDisabledButtonSprite(TouAssets.RoleblockLockSprite);
                CustomButtonBlockedSprites.Add(sprite);
                sprite.SetHackActive(true);
            }
        }
    }

    public override void OnDeactivate()
    {
        if (!Player.HasDied())
        {
            if (Player.AmOwner)
            {
                var notif1 = Helpers.CreateAndShowNotification(
                    $"<b>{MiraLocaleManager.Get("TownOfUsMira.Modifier.RoleblockedEndNotification")}</b>", Color.white,
                    spr: TouRoleIcons.Barkeeper);

                notif1.Text.SetOutlineThickness(0.35f);
                notif1.transform.localPosition = new Vector3(0f, 1f, -20f);
            }

            if (Hangover)
            {
                var autoStart = MeetingHud.Instance == null && ExileController.Instance == null;
                Player.AddModifier<HangoverModifier>(HangoverDuration, autoStart);
            }
        }

        if (Player.AmOwner)
        {
            ReportButtonBlockedSprite?.Destroy();
            KillButtonBlockedSprite?.Destroy();
            VentButtonBlockedSprite?.Destroy();
            UseButtonBlockedSprite?.Destroy();
            SabotageButtonBlockedSprite?.Destroy();
            foreach (var sprite in CustomButtonBlockedSprites)
            {
                sprite.Destroy();
            }
        }
    }

    public override void OnMeetingStart()
    {
        Player.RemoveModifier(this);
    }

    public override void OnDeath(DeathReason reason)
    {
        base.OnDeath(reason);
        Player.RemoveModifier(this);
    }
}