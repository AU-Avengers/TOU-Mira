using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Achievements;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Buttons.Neutral;

public sealed class SoulCollectorReapButton : TownOfUsRoleButton<SoulCollectorRole, PlayerControl>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.SoulCollectorReap", "Reap");
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.SoulCollector;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapCooldown + MapCooldown, 5f, 120f);
    public override float EffectDuration => 0.5f;
    public override bool ZeroIsInfinite { get; set; } = true;
    public override int MaxUses => (int)OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapUses.Value;

    public override ButtonUsesMode UsesMode => ButtonUsesMode.PerRound;
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyNeutAssets.ReapSprite : TouNeutAssets.ReapSprite;
    public override bool UsableInDeath => true;

    public GameObject RadiusObject;
    public SpriteRenderer FadedRadius;
    public SpriteRenderer InnerRadius;
    public SpriteRenderer OuterRadius;

    public override bool CanUse()
    {
        var shouldShow = GetTarget() != null;

        if (shouldShow && !PlayerControl.LocalPlayer.HasDied() && Timer <= 0)
        {
            var pos = PlayerControl.LocalPlayer.transform.position;
            pos.z += 0.001f;

            if (!RadiusObject)
            {
                var radius = OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapRadius.Value;
                RadiusObject = Object.Instantiate(TouAssets.ScReapRadius.LoadAsset());
                RadiusObject.transform.GetChild(0).transform.localScale = new Vector3(
                    radius * ShipStatus.Instance.MaxLightRadius / 4f,
                    radius * ShipStatus.Instance.MaxLightRadius / 4f,
                    radius * ShipStatus.Instance.MaxLightRadius / 4f);
                FadedRadius = RadiusObject.transform.GetChild(0).GetChild(0).GetComponent<SpriteRenderer>();
                InnerRadius = RadiusObject.transform.GetChild(0).GetChild(1).GetComponent<SpriteRenderer>();
                OuterRadius = RadiusObject.transform.GetChild(0).GetChild(2).GetComponent<SpriteRenderer>();
            }

            RadiusObject.transform.position = pos;
            RadiusObject.SetActive(true);
            float t = Mathf.PingPong(Time.time, 1f);
        
            var fadedAlpha = Mathf.Lerp(0.05f, 1f, t);
            var fadedColor = FadedRadius.color;
            fadedColor.a = fadedAlpha;
            FadedRadius.color = fadedColor;
        
            var innerAlpha = Mathf.Lerp(0, 0.25f, t);
            var innerColor = InnerRadius.color;
            innerColor.a = innerAlpha;
            InnerRadius.color = innerColor;
        
            var outerAlpha = Mathf.Lerp(0.1f, 0.375f, t);
            var outerColor = OuterRadius.color;
            outerColor.a = outerAlpha;
            OuterRadius.color = outerColor;
        }
        else
        {
            if (RadiusObject)
            {
                RadiusObject.SetActive(false);
            }
        }

        return base.CanUse();
    }

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapRadius.Value * ShipStatus.Instance.MaxLightRadius,
            predicate: x => !x.HasModifier<ReapedModifier>());
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }
        var newTargets = Helpers.GetClosestPlayers(PlayerControl.LocalPlayer,
                OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapRadius.Value * ShipStatus.Instance.MaxLightRadius).Where(x => !x.HasDied()).Select(x => new KeyValuePair<byte, string>(x.PlayerId, x.Data.PlayerName))
            .ToDictionary(x => x.Key, x => x.Value);
        if (newTargets.Count > 2 && HudManagerHelper.Instance.CurrentRound == 1)
        {
            TouAchievements.DeathWish.Unlock();
        }
        if (newTargets.Count == PlayerControl.AllPlayerControls.Where(x => !x.HasDied() && !x.AmOwner).Count() && HudManagerHelper.Instance.CurrentRound < 4)
        {
            TouAchievements.EarlyHarvest.Unlock();
        }

        SoulCollectorRole.RpcReapPlayers(PlayerControl.LocalPlayer, newTargets);
    }

    public override void OnEffectEnd()
    {
        // Nothing!
    }
}