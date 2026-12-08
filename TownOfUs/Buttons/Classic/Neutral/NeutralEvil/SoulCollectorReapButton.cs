using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class SoulCollectorReapButton : TownOfUsRoleButton<SoulCollectorRole, PlayerControl>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.SoulCollectorReap", "Reap");
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.SoulCollector;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapCooldown + MapCooldown, 25f, 120f);
    public override float EffectDuration => 1f;
    public override bool ZeroIsInfinite { get; set; } = true;
    public override int MaxUses => (int)OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapUses.Value;

    public override ButtonUsesMode UsesMode => ButtonUsesMode.PerRound;
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyNeutAssets.ReapSprite : TouNeutAssets.ReapSprite;
    public override bool UsableInDeath => true;

    public static Ignite CreateIgnite(Vector3 location)
    {
        var igniteRadius = OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapRadius.Value;

        var gameObject = MiscUtils.CreateSpherePrimitive(location, igniteRadius);
        var material = new Material(AuAvengersAnims.IgniteMaterial);
        var color = TownOfUsColors.SoulCollector;
        material.SetColor("_ForegroundColor", color.SetAlpha(0.13333334f));
        material.SetColor("_BackgroundColor", color.DarkenRelative(0.35f).SetAlpha(0.13725491f));
        material.SetColor("_OutlineColor", color.LightenRelative(0.15f).SetAlpha(0.1254902f));
        gameObject.GetComponent<MeshRenderer>().material = material;

        var ignite = new Ignite
        {
            Transform = gameObject.transform
        };

        return ignite;
    }
    [HideFromIl2Cpp] public Ignite? Ignite { get; set; }

    public override bool CanUse()
    {
        var shouldShow = GetTarget() != null;

        if (shouldShow && !PlayerControl.LocalPlayer.HasDied() && Timer <= 0)
        {
            var pos = PlayerControl.LocalPlayer.transform.position;
            pos.z += 0.001f;

            if (Ignite == null)
            {
                Ignite = CreateIgnite(pos);
            }
            else
            {
                Ignite.Transform.localPosition = pos;
            }
        }
        else
        {
            Ignite?.Clear();
            Ignite = null;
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
                OptionGroupSingleton<SoulCollectorOptions>.Instance.ReapRadius.Value * ShipStatus.Instance.MaxLightRadius).Select(x => new KeyValuePair<byte, string>(x.PlayerId, x.Data.PlayerName))
            .ToDictionary(x => x.Key, x => x.Value);

        SoulCollectorRole.RpcReapPlayers(PlayerControl.LocalPlayer, newTargets);
    }

    public override void OnEffectEnd()
    {
        // Nothing!
    }
}