using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Events;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Game.Universal;
using TownOfUs.Modifiers.HnsGame.Crewmate;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Options;
using TownOfUs.Options.Maps;
using TownOfUs.Options.Modifiers.Universal;
using TownOfUs.Patches;
using UnityEngine;

namespace TownOfUs.Utilities.Appearances;

public static class AppearanceExtensions
{
    public static void ResetAppearance(this PlayerControl player, bool override_checks = false, bool fullReset = false)
    {
        // swooper unswoop mid camo - needs testing
        if (TownOfUsMapOptions.IsCamoCommsOn() &&
            player.GetAppearanceType() == TownOfUsAppearances.Swooper)
        {
            var active = false;
            if (VanillaSystemCheckPatches.HqCommsSystem != null)
            {
                active = VanillaSystemCheckPatches.HqCommsSystem.IsActive;
            }
            else if (VanillaSystemCheckPatches.HudCommsSystem != null)
            {
                active = VanillaSystemCheckPatches.HudCommsSystem.IsActive;
            }

            if (active)
            {
                player.SetCamouflage();
                return;
            }
        }

        // preventing glitch from morphing -> camo -> unmorph early sorta thing...
        if (player.GetAppearanceType() == TownOfUsAppearances.Camouflage && !override_checks)
        {
            return;
        }
        if (fullReset)
        {
            player.RawSetAppearance(new VisualAppearance(player.GetDefaultAppearance(), TownOfUsAppearances.Default)
            {
                Size = new Vector3(0.7f, 0.7f, 1f)
            });
        }
        else
        {
            player.RawSetAppearance(player.GetDefaultModifiedAppearance());
        }

        // The "just in case" section
        player.SetHatAndVisorAlpha(1f);
        player.cosmetics.skin.layer.color = player.cosmetics.skin.layer.color.SetAlpha(1f);
        foreach (var rend in player.cosmetics.currentPet.renderers)
        {
            rend.color = rend.color.SetAlpha(1f);
        }

        foreach (var shadow in player.cosmetics.currentPet.shadows)
        {
            shadow.color = shadow.color.SetAlpha(1f);
        }
    }

    public static void SetCamouflage(this PlayerControl player, bool toggle = true)
    {
        if (toggle && player.GetAppearanceType() != TownOfUsAppearances.Camouflage && !player.HasDied())
        {
            player.RawSetAppearance(new VisualAppearance(player.GetDefaultAppearance(), TownOfUsAppearances.Camouflage)
            {
                ColorId = player.Data.DefaultOutfit.ColorId,
                HatId = "hat_NoHat",
                SkinId = "skin_None",
                VisorId = "visor_EmptyVisor",
                PlayerName = string.Empty,
                PetId = "pet_EmptyPet",
                NameVisible = false,
                PlayerMaterialColor = Color.grey,
                Size = (OptionGroupSingleton<AdvancedSabotageOptions>.Instance.HidePlayerSizeInCamo) ? new Vector3(0.7f, 0.7f, 1f) : player.GetAppearance().Size
            });
        }
        else if (!toggle && player.TryGetModifierOfType<IVisualAppearance>(out var mod, x => x.VisualPriority))
        {
            player.RawSetAppearance(mod.GetVisualAppearance()!);
            player.cosmetics.ToggleNameVisible(true);
        }
        else if (!toggle)
        {
            player.ResetAppearance(true);
            player.cosmetics.ToggleNameVisible(true);
        }
    }

    public static void RawSetAppearance(this PlayerControl player, IVisualAppearance iVisualAppearance)
    {
        player.RawSetAppearance(iVisualAppearance.GetVisualAppearance()!);
    }

    public static void RawSetAppearance(this PlayerControl player, VisualAppearance appearance)
    {
        player.RawSetName(appearance.PlayerName);
        player.RawSetColor(appearance.ColorId);
        player.RawSetHat(appearance.HatId, appearance.ColorId);
        player.RawSetSkin(appearance.SkinId, appearance.ColorId);
        player.RawSetVisor(appearance.VisorId, appearance.ColorId);
        player.RawSetPet(appearance.PetId, appearance.ColorId);

        player.cosmetics.currentBodySprite.BodySprite.color = appearance.RendererColor;
        if (player.cosmetics.GetLongBoi() != null)
        {
            player.cosmetics.GetLongBoi().headSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().neckSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().foregroundNeckSprite.color = appearance.RendererColor;
        }

        if (appearance.PlayerMaterialColor != null)
        {
            PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                player.cosmetics.currentBodySprite.BodySprite);
            if (player.cosmetics.GetLongBoi() != null)
            {
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().headSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().neckSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().foregroundNeckSprite);
            }
        }

        if (appearance.PlayerMaterialBackColor != null)
        {
            // Ensure we're using instance materials to prevent shared material issues
            var bodyMaterial = player.cosmetics.currentBodySprite.BodySprite.material;
            bodyMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                var headMaterial = player.cosmetics.GetLongBoi().headSprite.material;
                var neckMaterial = player.cosmetics.GetLongBoi().neckSprite.material;
                var foregroundNeckMaterial = player.cosmetics.GetLongBoi().foregroundNeckSprite.material;
                headMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                neckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                foregroundNeckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            }
        }

        if (appearance.PlayerMaterialVisorColor != null)
        {
            player.cosmetics.currentBodySprite.BodySprite.material.SetColor(ShaderID.VisorColor,
                (Color)appearance.PlayerMaterialVisorColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                player.cosmetics.GetLongBoi().headSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().neckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().foregroundNeckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
            }
        }

        if (appearance.NameColor != null)
        {
            player.cosmetics.nameText.color = (Color)appearance.NameColor;
        }
        else if (player.IsImpostorAligned())
        {
            player.cosmetics.nameText.color = TownOfUsColors.Impostor;
        }

        player.cosmetics.ToggleNameVisible(appearance.NameVisible);

        player.cosmetics.colorBlindText.color = appearance.ColorBlindTextColor;

        player.transform.localScale = appearance.Size;

        if (player.CurrentOutfitType != 0)
        {
            player.Data.Outfits.Remove(player.CurrentOutfitType);
        }

        player.CurrentOutfitType = (PlayerOutfitType)appearance.AppearanceType;

        // This was originally removed by Pietro, but without it, ladders and ziplines are extremely broken
        if (player.CurrentOutfitType != 0)
        {
            player.Data.SetOutfit(player.CurrentOutfitType, appearance);
        }

        VanillaTweakEvents.AdjustPetVisibility(player);
    }

    public static void RawSetAppearance(this PoolablePlayer player, VisualAppearance appearance)
    {
        player.SetName(appearance.PlayerName);
        player.SetBodyColor(appearance.ColorId);
        player.cosmetics.SetHat(appearance.HatId, appearance.ColorId);
        player.cosmetics.SetSkin(appearance.SkinId, appearance.ColorId);
        player.cosmetics.SetVisor(appearance.VisorId, appearance.ColorId);
        // player.SetPet(appearance.PetId, appearance.ColorId);

        player.cosmetics.currentBodySprite.BodySprite.color = appearance.RendererColor;
        if (player.cosmetics.GetLongBoi() != null)
        {
            player.cosmetics.GetLongBoi().headSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().neckSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().foregroundNeckSprite.color = appearance.RendererColor;
        }

        if (appearance.PlayerMaterialColor != null)
        {
            PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                player.cosmetics.currentBodySprite.BodySprite);
            if (player.cosmetics.GetLongBoi() != null)
            {
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().headSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().neckSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().foregroundNeckSprite);
            }
        }

        if (appearance.PlayerMaterialBackColor != null)
        {
            // Ensure we're using instance materials to prevent shared material issues
            var bodyMaterial = player.cosmetics.currentBodySprite.BodySprite.material;
            bodyMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                var headMaterial = player.cosmetics.GetLongBoi().headSprite.material;
                var neckMaterial = player.cosmetics.GetLongBoi().neckSprite.material;
                var foregroundNeckMaterial = player.cosmetics.GetLongBoi().foregroundNeckSprite.material;
                headMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                neckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                foregroundNeckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            }
        }

        if (appearance.PlayerMaterialVisorColor != null)
        {
            player.cosmetics.currentBodySprite.BodySprite.material.SetColor(ShaderID.VisorColor,
                (Color)appearance.PlayerMaterialVisorColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                player.cosmetics.GetLongBoi().headSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().neckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().foregroundNeckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
            }
        }

        if (appearance.NameColor != null)
        {
            player.cosmetics.nameText.color = (Color)appearance.NameColor;
        }

        player.cosmetics.ToggleNameVisible(appearance.NameVisible);

        player.cosmetics.colorBlindText.color = appearance.ColorBlindTextColor;

        player.transform.localScale = appearance.Size;
    }

    public static void RawSetMeetingAppearance(this PoolablePlayer player, VisualAppearance appearance)
    {
        player.cosmetics.SetMaskType(PlayerMaterial.MaskType.ScrollingUI);
        player.SetName(appearance.PlayerName);
        player.SetBodyColor(appearance.ColorId);
        player.cosmetics.SetHat(appearance.HatId, appearance.ColorId);
        Warning($"Applying {appearance.HatId}");
        player.cosmetics.SetSkin(appearance.SkinId, appearance.ColorId);
        Warning($"Applying {appearance.SkinId}");
        player.cosmetics.SetVisor(appearance.VisorId, appearance.ColorId);
        Warning($"Applying {appearance.VisorId}");
        // player.SetPet(appearance.PetId, appearance.ColorId);

        player.cosmetics.currentBodySprite.BodySprite.color = appearance.RendererColor;
        if (player.cosmetics.GetLongBoi() != null)
        {
            player.cosmetics.GetLongBoi().headSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().neckSprite.color = appearance.RendererColor;
            player.cosmetics.GetLongBoi().foregroundNeckSprite.color = appearance.RendererColor;
        }

        if (appearance.PlayerMaterialColor != null)
        {
            PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                player.cosmetics.currentBodySprite.BodySprite);
            if (player.cosmetics.GetLongBoi() != null)
            {
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().headSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().neckSprite);
                PlayerMaterial.SetColors((Color)appearance.PlayerMaterialColor,
                    player.cosmetics.GetLongBoi().foregroundNeckSprite);
            }
        }

        if (appearance.PlayerMaterialBackColor != null)
        {
            // Ensure we're using instance materials to prevent shared material issues
            var bodyMaterial = player.cosmetics.currentBodySprite.BodySprite.material;
            bodyMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                var headMaterial = player.cosmetics.GetLongBoi().headSprite.material;
                var neckMaterial = player.cosmetics.GetLongBoi().neckSprite.material;
                var foregroundNeckMaterial = player.cosmetics.GetLongBoi().foregroundNeckSprite.material;
                headMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                neckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
                foregroundNeckMaterial.SetColor(ShaderID.BackColor, (Color)appearance.PlayerMaterialBackColor);
            }
        }

        if (appearance.PlayerMaterialVisorColor != null)
        {
            player.cosmetics.currentBodySprite.BodySprite.material.SetColor(ShaderID.VisorColor,
                (Color)appearance.PlayerMaterialVisorColor);
            if (player.cosmetics.GetLongBoi() != null)
            {
                player.cosmetics.GetLongBoi().headSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().neckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
                player.cosmetics.GetLongBoi().foregroundNeckSprite.material.SetColor(ShaderID.VisorColor,
                    (Color)appearance.PlayerMaterialVisorColor);
            }
        }
    }

    private static bool IsMushroomMixUpActive => VanillaSystemCheckPatches.ShroomSabotageSystem &&
                                                 VanillaSystemCheckPatches.ShroomSabotageSystem.IsActive;

    /// <summary>
    /// Fixes a player's outfit if Mushroom Mix Up is active.
    /// </summary>
    public static void ResetMushroomMixUpOutfit(this PlayerControl player)
    {
        if (!IsMushroomMixUpActive || player == null || player.Data.IsDead)
        {
            return;
        }

        var system = VanillaSystemCheckPatches.ShroomSabotageSystem;
        if (!system.currentMixups.ContainsKey(player.PlayerId))
        {
            return;
        }

        var playerOutfit = system.ConvertToPlayerOutfit(system.currentMixups[player.PlayerId]);
        playerOutfit.NamePlateId = player.Data.DefaultOutfit.NamePlateId;

        player.MixUpOutfit(playerOutfit);
    }

    /// <summary>
    /// Fixes forced outfits when Mushroom Mix Up changes it.
    /// </summary>
    public static void CheckMixUpAppearance(this PlayerControl player, IVisualAppearance appearance)
    {
        if (!IsMushroomMixUpActive)
        {
            return;
        }

        if (player.GetAppearanceType() == TownOfUsAppearances.MushroomMixUp)
        {
            player.RawSetAppearance(appearance);
        }

        player.cosmetics.ToggleNameVisible(false);
    }

    public static TownOfUsAppearances GetAppearanceType(this PlayerControl player)
    {
        return (TownOfUsAppearances)player.CurrentOutfitType;
    }

    public static VisualAppearance GetAppearance(this PlayerControl player)
    {
        var appearance = player.GetDefaultModifiedAppearance();

        if (player.Data.Role is IVisualAppearance visualRole)
        {
            appearance = visualRole.GetVisualAppearance()!;
        }

        if (player.TryGetModifierOfType<IVisualAppearance>(out var visualMod2, x => !x.VisualPriority) &&
            visualMod2.GetVisualAppearance() != null)
        {
            appearance = visualMod2.GetVisualAppearance()!;
        }

        if (player.TryGetModifierOfType<IVisualAppearance>(out var visualMod, x => x.VisualPriority) &&
            visualMod.GetVisualAppearance() != null)
        {
            appearance = visualMod.GetVisualAppearance()!;
        }

        return appearance;
    }

    public static VisualAppearance GetDefaultAppearance(this PlayerControl playerControl)
    {
        if (playerControl.MyPhysics.bodyType is PlayerBodyTypes.Horse or PlayerBodyTypes.LongSeeker or PlayerBodyTypes.Classic)
        {
            return new VisualAppearance(playerControl.Data.DefaultOutfit, TownOfUsAppearances.Default)
            {
                SkinId = "skin_None"
            };
        }
        return new VisualAppearance(playerControl.Data.DefaultOutfit, TownOfUsAppearances.Default);
    }

    public static VisualAppearance GetDefaultModifiedAppearance(this PlayerControl playerControl)
    {
        var appearance = new VisualAppearance(playerControl.Data.DefaultOutfit, TownOfUsAppearances.Default);
        if (playerControl.MyPhysics.bodyType is PlayerBodyTypes.Horse or PlayerBodyTypes.LongSeeker or PlayerBodyTypes.Classic)
        {
            appearance = new VisualAppearance(playerControl.Data.DefaultOutfit, TownOfUsAppearances.Default)
            {
                SkinId = "skin_None"
            };
        }

        if (!playerControl.TryGetComponent<ModifierComponent>(out _))
        {
            return appearance;
        }

        if (playerControl.TryGetModifier<MiniModifier>(out var mini))
        {
            appearance = mini.GetVisualAppearance()!;
        }
        else if (playerControl.TryGetModifier<GiantModifier>(out var giant))
        {
            appearance = giant.GetVisualAppearance()!;
        }
        else if (playerControl.TryGetModifier<HnsMiniModifier>(out var miniHns))
        {
            appearance = miniHns.GetVisualAppearance()!;
        }
        else if (playerControl.TryGetModifier<HnsGiantModifier>(out var giantHns))
        {
            appearance = giantHns.GetVisualAppearance()!;
        }
        else if (playerControl.TryGetModifier<FlashModifier>(out var flash))
        {
            appearance = flash.GetVisualAppearance()!;
        }

        return appearance;
    }

    /// <summary>
    /// Gets the speed multiplier derived from the player's visual appearance without
    /// allocating a <see cref="VisualAppearance"/> instance in the common case.
    /// Called from the movement hot path (<see cref="LogicOptions.GetPlayerSpeedMod"/>),
    /// so it must avoid per-frame allocations when no modifiers are active (e.g. lobby).
    /// </summary>
    public static float GetSpeedMultiplier(this PlayerControl player)
    {
        if (!player.TryGetComponent<ModifierComponent>(out var modifierComponent))
        {
            return 1f;
        }

        var activeModifiers = modifierComponent.ActiveModifiers;
        if (activeModifiers == null || activeModifiers.IsEmpty)
        {
            return 1f;
        }

        // Only a handful of visual modifiers change movement speed. If any other visual
        // modifier is active it may take precedence and override the speed, so fall back
        // to the full appearance computation in that case.
        var hasSpeedModifier = false;
        var hasOtherVisualModifier = false;

        foreach (var modifier in activeModifiers)
        {
            if (modifier is not IVisualAppearance)
            {
                continue;
            }

            if (modifier is MiniModifier or GiantModifier or FlashModifier or DuelModifier)
            {
                hasSpeedModifier = true;
            }
            else
            {
                hasOtherVisualModifier = true;
            }
        }

        if (hasOtherVisualModifier)
        {
            return player.GetAppearance().Speed;
        }

        if (!hasSpeedModifier)
        {
            return 1f;
        }

        if (player.HasModifier<MiniModifier>())
        {
            return OptionGroupSingleton<MiniOptions>.Instance.MiniSpeed;
        }

        if (player.HasModifier<GiantModifier>())
        {
            return OptionGroupSingleton<GiantOptions>.Instance.GiantSpeed;
        }

        if (player.HasModifier<FlashModifier>())
        {
            return OptionGroupSingleton<FlashOptions>.Instance.FlashSpeed;
        }

        if (player.HasModifier<DuelModifier>())
        {
            return OptionGroupSingleton<DuelistOptions>.Instance.DuelSpeed.Value;
        }

        return 1f;
    }

    public static bool IsVisibleToOthers(this PlayerControl playerControl)
    {
        return !playerControl.shouldAppearInvisible && playerControl.Visible && !playerControl.inVent &&
               !playerControl.HasModifier<ConcealedModifier>(x => !x.VisibleToOthers) &&
               !playerControl.HasModifier<DisabledModifier>(x => !x.IsConsideredAlive);
    }

    public static bool ShouldAllowVisualChanges(this PlayerControl playerControl)
    {
        return !playerControl.HasModifier<ConcealedModifier>(x => x.HaltsAllVisualChanges);
    }
}