using System.Collections;
using AmongUs.GameOptions;
using LibCpp2IL;
using MiraAPI.Events;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Game;
using TownOfUs.Modifiers.Game.Alliance;
using TownOfUs.Modifiers.Game.Crewmate;
using TownOfUs.Modifiers.Game.Impostor;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modules;
using TownOfUs.Options;
using TownOfUs.Options.Maps;
using TownOfUs.Options.Modifiers.Alliance;
using TownOfUs.Patches;
using TownOfUs.Patches.Options;
using TownOfUs.Roles;
using TownOfUs.Roles.Impostor;
using TownOfUs.Utilities.Appearances;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace TownOfUs.Utilities;

public static class Extensions
{
    public static bool IsGhostDead(this NetworkedPlayerInfo data)
    {
        return data.Role is IGhostRole { GhostActive: var active } ? !active : data.IsDead;
    }

    public static ITownOfUsRole? GetTownOfUsRole(this PlayerControl player)
    {
        var role = player.Data?.Role as ITownOfUsRole;

        return role;
    }

    public static T? GetRole<T>(this PlayerControl player) where T : RoleBehaviour
    {
        var role = player.Data?.Role as T;

        return role;
    }

    public static bool IsRole<T>(this PlayerControl player) where T : RoleBehaviour
    {
        return player.Data?.Role is T;
    }

    public static bool IsLover(this PlayerControl player)
    {
        return player?.HasModifier<LoverModifier>() == true;
    }

    public static bool IsLoverWithPlayer(this PlayerControl player, PlayerControl player2)
    {
        return player?.TryGetModifier<LoverModifier>(out var love) == true && love.OtherLover == player2;
    }

    public static bool IsImpostorAligned(this PlayerControl player)
    {
        return player?.Data && player?.Data?.Role && (player?.Data?.Role.IsImpostor() == true ||
                                                      player?.HasModifier<AllianceGameModifier>(x =>
                                                          x.TrueFactionType is AlliedFaction.Impostor) == true);
    }

    public static bool IsImpostor(this PlayerControl player)
    {
        return player?.Data && player?.Data?.Role && player?.Data?.Role.IsImpostor() == true;
    }

    public static bool IsImpostor(this RoleBehaviour role)
    {
        return role is ICustomRole { Team: var roleTeam } 
            ? roleTeam is ModdedRoleTeams.Impostor
            : role.TeamType is RoleTeamTypes.Impostor;
    }

    public static bool IsTraitor(this PlayerControl player)
    {
        if (player == null || player.Data == null || player.Data.Role == null)
        {
            return false;
        }

        return (player.HasModifier<TraitorCacheModifier>() || player.Data.Role is TraitorRole) ||
               (OptionGroupSingleton<CrewpostorOptions>.Instance.ShowsAsImpostor &&
                player.HasModifier<CrewpostorModifier>());
    }

    public static bool IsCrewmate(this PlayerControl player)
    {
        return player.Data && player.Data.Role && player.Data.Role.IsCrewmate();
    }

    public static bool IsCrewmate(this RoleBehaviour role)
    {
        return role is ICustomRole { Team: var roleTeam }
            ? roleTeam == ModdedRoleTeams.Crewmate
            : role.TeamType == RoleTeamTypes.Crewmate;
    }

    public static bool IsNeutral(this PlayerControl player)
    {
        return player.Data && player.Data.Role && player.Data.Role.IsNeutral();
    }

    public static bool IsNeutral(this RoleBehaviour role)
    {
        return role is ICustomRole { Team: ModdedRoleTeams.Custom };
    }

    public static bool Is(this PlayerControl player, RoleTypes roleType)
    {
        return player != null && player.Data != null && player.Data.Role != null && player.Data.Role.Role == roleType;
    }

    public static bool Is(this PlayerControl player, RoleAlignment roleAlignment)
    {
        if (player.Data.Role.GetRoleAlignment() == roleAlignment)
        {
            return true;
        }

        return false;
    }

    public static bool Is(this PlayerControl player, ModdedRoleTeams team)
    {
        if (player.Data.Role is ITownOfUsRole { Team: var roleTeam } && roleTeam == team)
        {
            return true;
        }

        if (team == ModdedRoleTeams.Impostor)
        {
            return player.IsImpostor();
        }

        if (team == ModdedRoleTeams.Crewmate)
        {
            return player.IsCrewmate();
        }

        return false;
    }

    public static bool IsJailed(this PlayerControl player)
    {
        return player.HasModifier<JailedModifier>() && !player.HasDied();
    }

    public static bool IsHysteria(this PlayerControl player)
    {
        return player.HasModifier<HypnotisedModifier>(x => x.HysteriaActive);
    }

    public static bool HasDied(this PlayerControl player)
    {
        return !player || !player.Data || player.Data.IsDead || player.Data.Disconnected;
    }

    public static IEnumerator CoClean(this DeadBody body)
    {
        yield return CoCleanCustom(body, BodyVitalsMode.Disconnected);
    }

    public static IEnumerator CoCleanCustom(this DeadBody body, BodyVitalsMode result)
    {
        var renderer = body.bodyRenderers[^1];
        if (NoisemakerModifier.ActiveNoisemakerTriggers.TryGetValue(body.ParentId, out var noisemakerTrigger) && noisemakerTrigger && noisemakerTrigger.duration > 1)
        {
            // this stops the alert from staying forever
            noisemakerTrigger.StopAllCoroutines();
            noisemakerTrigger.SetDuration(1);
        }
        yield return MiscUtils.PerformTimedAction(1f, t => renderer.color = renderer.color.SetAlpha(1 - t));
        var tweakOpt = OptionGroupSingleton<VanillaTweakOptions>.Instance;
        var hidePets = tweakOpt.PetVisibilityUponDeath;
        if (hidePets is not PetHidden.Never)
        {
            var player = MiscUtils.PlayerById(body.ParentId);
            if (player != null && !player.AmOwner && player.cosmetics.currentPet)
            {
                MiscUtils.RemovePet(player, hidePets);
            }
        }

        if (result is BodyVitalsMode.Disconnected)
        {
            body.gameObject.DeepDestroy();
        }
        else
        {
            body.Reported = true;
            body.myCollider.enabled = false;
            if (result is BodyVitalsMode.Missing)
            {
                var player = MiscUtils.PlayerById(body.ParentId);
                if (player != null)
                {
                    VitalsBodyPatches.AddMissingPlayer(player.Data);
                }
            }
        }
    }

    public static void ClearBody(this DeadBody body)
    {
        var tweakOpt = OptionGroupSingleton<VanillaTweakOptions>.Instance;
        var hidePets = tweakOpt.PetVisibilityUponDeath;
        if (hidePets is not PetHidden.Never)
        {
            var player = MiscUtils.PlayerById(body.ParentId);
            if (player != null && !player.AmOwner && player.cosmetics.currentPet)
            {
                MiscUtils.RemovePet(player, hidePets);
            }
        }

        body.gameObject.DeepDestroy();
    }

    public static void OverrideOnClickListeners(this PassiveButton passive, Action action, bool enabled = true)
    {
        if (!passive)
        {
            return;
        }

        passive.OnClick?.RemoveAllListeners();
        passive.OnClick = new Button.ButtonClickedEvent();
        passive.OnClick.AddListener(action);
        passive.enabled = enabled;
    }

    public static void OverrideOnMouseOverListeners(this PassiveButton passive, Action action, bool enabled = true)
    {
        if (!passive)
        {
            return;
        }

        passive.OnMouseOver?.RemoveAllListeners();
        passive.OnMouseOver = new UnityEvent();
        passive.OnMouseOver.AddListener(action);
        passive.enabled = enabled;
    }

    public static void OverrideOnMouseOutListeners(this PassiveButton passive, Action action, bool enabled = true)
    {
        if (!passive)
        {
            return;
        }

        passive.OnMouseOut?.RemoveAllListeners();
        passive.OnMouseOut = new UnityEvent();
        passive.OnMouseOut.AddListener(action);
        passive.enabled = enabled;
    }

    public static void DestroyAll(this IEnumerable<Component> collection)
    {
        foreach (var item in collection)
        {
            if (item == null)
            {
                continue;
            }

            Object.Destroy(item);

            if (item.gameObject == null)
            {
                return;
            }

            Object.Destroy(item.gameObject);
        }
    }

    public static void SetRole(this ShapeshifterPanel panel, int index, RoleBehaviour roleBehaviour, Action onClick)
    {
        panel.shapeshift = onClick;
        panel.PlayerIcon.SetFlipX(false);
        panel.PlayerIcon.ToggleName(false);
        panel.PlayerIcon.gameObject.SetActive(false);

        SpriteRenderer[] componentsInChildren = panel.GetComponentsInChildren<SpriteRenderer>();

        foreach (var spriteRend in componentsInChildren)
        {
            spriteRend.material.SetInt(PlayerMaterial.MaskLayer, index + 2);
        }

        panel.PlayerIcon.SetMaskLayer(index + 2);
        panel.PlayerIcon.cosmetics.SetMaskType(PlayerMaterial.MaskType.ComplexUI);

        foreach (var hand in panel.PlayerIcon.Hands)
        {
            hand.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            hand.gameObject.active = false;
        }

        foreach (var sprite in panel.PlayerIcon.OtherBodySprites)
        {
            sprite.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            sprite.gameObject.active = false;
        }

        var roleIcon = Object.Instantiate(panel.Background, panel.transform).gameObject;
        roleIcon.name = "RoleIcon";
        roleIcon.GetComponent<PassiveButton>().Destroy();
        roleIcon.gameObject.transform.localScale = new Vector3(0.21f, 0.9f, 1);
        roleIcon.gameObject.transform.localPosition += new Vector3(-0.964f, 0, -2);

        Sprite roleImg = TouRoleIcons.RandomImp;

        if (roleBehaviour.IsCrewmate())
        {
            roleImg = TouRoleIcons.RandomCrew;
        }
        else if (roleBehaviour.IsNeutral())
        {
            roleImg = TouRoleIcons.RandomNeut;
        }

        if (roleBehaviour is ICustomRole { Configuration.Icon: { } icon })
        {
            roleImg = icon;
        }
        else if (roleBehaviour.RoleIconSolid != null)
        {
            roleImg = roleBehaviour.RoleIconSolid;
        }

        roleIcon.gameObject.GetComponent<SpriteRenderer>().sprite = roleImg;
        roleIcon.gameObject.SetActive(true);

        var color = roleBehaviour is ICustomRole { RoleColor: var roleColor } ? roleColor : roleBehaviour.TeamColor;

        var alignment = MiscUtils.GetParsedRoleAlignment(roleBehaviour, true);

        var finalString =
            $"<size=88%>{roleBehaviour.GetRoleName()}</size>\n<size=70%><color=white>{alignment}</color></size>";

        panel.LevelNumberText.transform.parent.gameObject.SetActive(false);
        panel.NameText.color = color;
        panel.NameText.text = finalString;
        panel.NameText.alignment = TextAlignmentOptions.Right;
        panel.NameText.transform.localPosition += Vector3.left * 0.05f;
    }

    public static void SetModifier(this ShapeshifterPanel panel, int index, BaseModifier modifier, Action onClick)
    {
        panel.shapeshift = onClick;
        panel.PlayerIcon.SetFlipX(false);
        panel.PlayerIcon.ToggleName(false);
        panel.PlayerIcon.gameObject.SetActive(false);

        SpriteRenderer[] componentsInChildren = panel.GetComponentsInChildren<SpriteRenderer>();

        foreach (var spriteRend in componentsInChildren)
        {
            spriteRend.material.SetInt(PlayerMaterial.MaskLayer, index + 2);
        }

        panel.PlayerIcon.SetMaskLayer(index + 2);
        panel.PlayerIcon.cosmetics.SetMaskType(PlayerMaterial.MaskType.ComplexUI);

        foreach (var hand in panel.PlayerIcon.Hands)
        {
            hand.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            hand.gameObject.active = false;
        }

        foreach (var sprite in panel.PlayerIcon.OtherBodySprites)
        {
            sprite.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            sprite.gameObject.active = false;
        }

        var roleIcon = Object.Instantiate(panel.Background, panel.transform).gameObject;
        roleIcon.name = "RoleIcon";
        roleIcon.GetComponent<PassiveButton>().Destroy();
        roleIcon.gameObject.transform.localScale = new Vector3(0.21f, 0.9f, 1);
        roleIcon.gameObject.transform.localPosition += new Vector3(-0.964f, 0, -2);

        var modImg = TouRoleIcons.RandomAny;

        var faction = modifier.GetModifierFaction();
        if (faction.ToDisplayString().Contains("Crewmate"))
        {
            modImg = TouRoleIcons.RandomCrew;
        }
        else if (faction.ToDisplayString().Contains("Neutral"))
        {
            modImg = TouRoleIcons.RandomNeut;
        }
        else if (faction.ToDisplayString().Contains("Impostor"))
        {
            modImg = TouRoleIcons.RandomImp;
        }

        if (modifier.ModifierIcon != null)
        {
            modImg = modifier.ModifierIcon;
        }

        roleIcon.gameObject.GetComponent<SpriteRenderer>().sprite = modImg;
        roleIcon.gameObject.SetActive(true);

        var teamName = MiscUtils.GetParsedModifierFaction(faction, true);
        var finalString =
            $"<size=88%>{modifier.ModifierName}<color=white> ({MiraLocaleManager.Get("Modifier")})</size>\n<size=70%>{teamName}</color></size>";
        var color = MiscUtils.GetModifierColour(modifier);

        panel.LevelNumberText.transform.parent.gameObject.SetActive(false);
        panel.NameText.color = color;
        panel.NameText.text = finalString;
        panel.NameText.alignment = TextAlignmentOptions.Right;
        panel.NameText.transform.localPosition += Vector3.left * 0.05f;
    }

    public static void SetNone(this ShapeshifterPanel panel, int index, int _, Action onClick)
    {
        panel.shapeshift = onClick;
        panel.PlayerIcon.SetFlipX(false);
        panel.PlayerIcon.ToggleName(false);
        panel.PlayerIcon.gameObject.SetActive(false);

        SpriteRenderer[] componentsInChildren = panel.GetComponentsInChildren<SpriteRenderer>();

        foreach (var spriteRend in componentsInChildren)
        {
            spriteRend.material.SetInt(PlayerMaterial.MaskLayer, index + 2);
        }

        panel.PlayerIcon.SetMaskLayer(index + 2);
        panel.PlayerIcon.cosmetics.SetMaskType(PlayerMaterial.MaskType.ComplexUI);

        foreach (var hand in panel.PlayerIcon.Hands)
        {
            hand.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            hand.gameObject.active = false;
        }

        foreach (var sprite in panel.PlayerIcon.OtherBodySprites)
        {
            sprite.sharedMaterial = CosmeticsLayer.GetBodyMaterial(PlayerMaterial.MaskType.ComplexUI);
            sprite.gameObject.active = false;
        }

        var roleIcon = Object.Instantiate(panel.Background, panel.transform).gameObject;
        roleIcon.name = "RoleIcon";
        roleIcon.GetComponent<PassiveButton>().Destroy();
        roleIcon.gameObject.transform.localScale = new Vector3(0.21f, 0.9f, 1);
        roleIcon.gameObject.transform.localPosition += new Vector3(-0.964f, 0, -2);

        roleIcon.gameObject.GetComponent<SpriteRenderer>().sprite = TouRoleIcons.RandomAny;
        roleIcon.gameObject.SetActive(true);

        var finalString =
            "<size=88%>Randomize\nRole</size>";
        panel.LevelNumberText.transform.parent.gameObject.SetActive(false);
        panel.NameText.color = Color.white;
        panel.NameText.text = finalString;
        panel.NameText.alignment = TextAlignmentOptions.Right;
        panel.NameText.transform.localPosition += Vector3.left * 0.05f;
    }


    public static ShapeshifterPanel GetVictimPanel(this CustomPlayerMenu playerMenu, NetworkedPlayerInfo player)
    {
        return playerMenu.potentialVictims.First(victim =>
            victim.NameText.text == player.PlayerName || victim.ColorBlindName.text == player.PlayerName);
    }

    [MethodRpc((uint)TownOfUsRpc.ChangeRole)]
    public static void RpcChangeRole(this PlayerControl player, ushort newRoleType, bool recordRole = true)
    {
        ChangeRole(player, newRoleType, recordRole);
    }

    public static void ChangeRole(this PlayerControl player, ushort newRoleType, bool recordRole = true)
    {
        player.roleAssigned = false;

        var data = player.Data;

        if (data.Role)
        {
            data.Role.Deinitialize(player);
        }

        // Object.Destroy(data.Role.gameObject);
        var newRole = RoleManager.Instance.GetRole((RoleTypes)newRoleType);
        var roleBehaviour = Object.Instantiate(newRole, data.gameObject.transform);
        var oldRole = player.Data.Role;

        roleBehaviour.Initialize(player);

        if (player.AmOwner && HudManager.InstanceExists)
        {
            HudManager.Instance.SetHudActive(player, roleBehaviour, true);

            if (MeetingHud.Instance || ExileController.Instance)
            {
                HudManager.Instance.SetHudActive(player, roleBehaviour, false);
            }
        }

        player.Data.Role = roleBehaviour;
        player.Data.RoleType = roleBehaviour.Role;

        if (!roleBehaviour.IsDead)
        {
            player.Data.RoleWhenAlive = new Il2CppSystem.Nullable<RoleTypes>(roleBehaviour.Role);
        }

        if (recordRole)
        {
            GameHistory.RegisterRole(player, roleBehaviour);
        }

        roleBehaviour.AdjustTasks(player);

        // player.MyPhysics.ResetMoveState();

        player.Data.Role.SpawnTaskHeader(player);

        if (TutorialManager.InstanceExists && HudManager.InstanceExists)
        {
            HudManagerPatches.ZoomButton.SetActive(true);
        }

        var changeRoleEvent = new ChangeRoleEvent(player, oldRole, newRole);
        changeRoleEvent.InvokeEvent();
    }

    [MethodRpc((uint)TownOfUsRpc.PlayerExile)]
    public static void RpcPlayerExile(this PlayerControl player)
    {
        player.Exiled();
    }

    [MethodRpc((uint)TownOfUsRpc.SetPos)]
    public static void RpcSetPos(this PlayerControl player, Vector2 pos)
    {
        player.transform.position = pos;
        player.NetTransform.SnapTo(pos);
    }

    [MethodRpc((uint)TownOfUsRpc.ForceEnterVent)]
    public static void RpcForceEnterVent(this PlayerControl player, Vector2 pos, int id, bool kickOut)
    {
        Coroutines.Start(CoEnterVent(player, pos, id, kickOut));
    }

    public static IEnumerator CoEnterVent(PlayerControl player, Vector2 pos, int id, bool kickOut)
    {
        player.transform.position = pos;
        player.NetTransform.SnapTo(pos);
        var myPlayer = player.MyPhysics;

        var vent = ShipStatus.Instance.AllVents.FirstOrDefault(v => v.Id == id);
        if (vent == null)
        {
            yield break;
        }
        player.NetTransform.SetPaused(true);
        if (player.AmOwner)
        {
            myPlayer.inputHandler.enabled = true;
        }

        if (!kickOut)
        {
            yield return new WaitForSeconds(0.1f);
        }
        player.inVent = true;
        DebugAnalytics.Instance.Analytics.VentUsed(player.Data);
        vent.EnterVent(player);
        if (player.Data.Role is IGhostRole { ShouldUseLivingBody: false })
        {
            player.cosmetics.SetGhost();
            myPlayer.Animations.PlayGhostIdleAnimation();
        }
        else
        {
            player.cosmetics.AnimateSkinEnterVent();
            player.cosmetics.AnimateSkinIdle();
            myPlayer.Animations.PlayIdleAnimation();
        }
        player.Visible = false;
        player.walkingToVent = false;
        foreach (var anim in player.currentRoleAnimations)
        {
            anim.ToggleRenderer(false);
        }
        if (player.AmOwner)
        {
            VentilationSystem.Update(VentilationSystem.Operation.Enter, id);
            myPlayer.inputHandler.enabled = false;
        }
    }

    public static void GhostFade(this PlayerControl player)
    {
        player.Visible = true;
        var color = new Color(1f, 1f, 1f, 0f);

        var maxDistance = ShipStatus.Instance.MaxLightRadius *
                          GameOptionsManager.Instance.currentNormalGameOptions.CrewLightMod;

        if (!PlayerControl.LocalPlayer)
        {
            return;
        }

        var distance = (PlayerControl.LocalPlayer.GetTruePosition() - player.GetTruePosition()).magnitude;

        var distPercent = distance / maxDistance;
        distPercent = Mathf.Max(0, distPercent - 1);

        var velocity = player.gameObject.GetComponent<Rigidbody2D>().velocity.magnitude;
        color.a = 0.07f + velocity / player.MyPhysics.GhostSpeed * 0.13f;
        color.a = Mathf.Lerp(color.a, 0, distPercent);

        if (player.GetAppearanceType() != TownOfUsAppearances.PlayerOnly)
        {
            var fade = new VisualAppearance(player.GetDefaultModifiedAppearance(), TownOfUsAppearances.PlayerOnly)
            {
                HatId = "hat_NoHat",
                SkinId = "skin_None",
                VisorId = "visor_EmptyVisor",
                PlayerName = string.Empty,
                PetId = "pet_EmptyPet",
                RendererColor = color,
                NameColor = Color.clear,
                ColorBlindTextColor = Color.clear,
                NameVisible = false
            };

            player.RawSetAppearance(fade);
        }

        player!.cosmetics.currentBodySprite.BodySprite.color = color;
        if (player.cosmetics.GetLongBoi() != null)
        {
            player.cosmetics.GetLongBoi().headSprite.color = color;
            player.cosmetics.GetLongBoi().neckSprite.color = color;
            player.cosmetics.GetLongBoi().foregroundNeckSprite.color = color;
        }
    }

    public static void WraithGhostFade(this PlayerControl player, bool alwaysShowRobe, bool displayFully, out Color color)
    {
        player.Visible = true;
        color = new Color(1f, 1f, 1f, 0f);

        var maxDistance = ShipStatus.Instance.MaxLightRadius *
                          GameOptionsManager.Instance.currentNormalGameOptions.CrewLightMod;

        if (!PlayerControl.LocalPlayer)
        {
            return;
        }

        if (displayFully)
        {
            color.a = 1;
        }
        else
        {
            var distance = (PlayerControl.LocalPlayer.GetTruePosition() - player.GetTruePosition()).magnitude;

            var distPercent = distance / maxDistance;
            distPercent = Mathf.Max(0, distPercent - 1);

            var velocity = player.gameObject.GetComponent<Rigidbody2D>().velocity.magnitude;
            color.a = (alwaysShowRobe ? 0.17f : 0f) + velocity / player.MyPhysics.GhostSpeed * 0.73f;
            color.a = Mathf.Lerp(color.a, 0, distPercent);
        }

        if (player.GetAppearanceType() != TownOfUsAppearances.PlayerOnly)
        {
            var fade = new VisualAppearance(player.GetDefaultModifiedAppearance(), TownOfUsAppearances.PlayerOnly)
            {
                ColorId = TownOfUsPlayerColors.DryRed.ColorId,
                HatId = "hat_NoHat",
                SkinId = "skin_None",
                VisorId = "visor_EmptyVisor",
                PlayerName = string.Empty,
                PetId = "pet_EmptyPet",
                RendererColor = color,
                NameColor = Color.clear,
                ColorBlindTextColor = Color.clear,
                NameVisible = false
            };

            player.RawSetAppearance(fade);
        }

        player!.cosmetics.currentBodySprite.BodySprite.color = color;
        if (player.cosmetics.GetLongBoi() != null)
        {
            player.cosmetics.GetLongBoi().headSprite.color = color;
            player.cosmetics.GetLongBoi().neckSprite.color = color;
            player.cosmetics.GetLongBoi().foregroundNeckSprite.color = color;
        }
    }

    public static void SpawnAtRandomVent(this PlayerControl player)
    {
        List<Vent> vents;

        var cleanVentTasks = player.myTasks.Where(x => x.TaskType == TaskTypes.VentCleaning);

        if (cleanVentTasks != null)
        {
            var ids = cleanVentTasks.Where(x => !x.IsComplete)
                .ToList()
                .ConvertAll(x => x.FindConsoles().ToArray()[0].ConsoleId);

            vents = ShipStatus.Instance.AllVents.Where(x => !ids.Contains(x.Id)).ToList();
        }
        else
        {
            vents = ShipStatus.Instance.AllVents.ToList();
        }

        var startingVent = vents[Random.RandomRangeInt(0, vents.Count)];

        var pos = new Vector2(startingVent.transform.position.x, startingVent.transform.position.y + 0.3636f);

        if (ModCompatibility.IsSubmerged())
        {
            ModCompatibility.ChangeFloor(startingVent.transform.position.y > -7f);
        }

        player.RpcForceEnterVent(pos, startingVent.Id, true);
    }

    public static void VentAtRandomVent(this PlayerControl player)
    {
        List<Vent> vents;

        var cleanVentTasks = player.myTasks.Where(x => x.TaskType == TaskTypes.VentCleaning).ToList();

        if (cleanVentTasks != null)
        {
            var ids = cleanVentTasks.Where(x => !x.IsComplete)
                .ToList()
                .ConvertAll(x => x.FindConsoles().ToArray()[0].ConsoleId);

            vents = ShipStatus.Instance.AllVents.Where(x => !ids.Contains(x.Id)).ToList();
        }
        else
        {
            vents = ShipStatus.Instance.AllVents.ToList();
        }

        var startingVent = vents[Random.RandomRangeInt(0, vents.Count)];

        var pos = new Vector2(startingVent.transform.position.x, startingVent.transform.position.y + 0.3636f);

        if (ModCompatibility.IsSubmerged())
        {
            ModCompatibility.ChangeFloor(startingVent.transform.position.y > -7f);
        }
        player.RpcForceEnterVent(pos, startingVent.Id, false);
    }

    public static void Shuffle<T>(this List<T> list)
    {
        for (var i = list.Count - 1; i > 0; --i)
        {
            var j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public static T TakeFirst<T>(this List<T> list)
    {
        return list.RemoveAndReturn(0);
    }

    public static List<T> Pad<T>(this List<T> list, int max, T item)
    {
        if (list.Count < max)
        {
            var diff = max - list.Count;

            for (var i = 0; i < diff; i++)
            {
                list.Add(item);
            }
        }

        return list;
    }

    [MethodRpc((uint)TownOfUsRpc.CatchGhost)]
    public static void RpcCatchGhost(this PlayerControl player)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(player);
            return;
        }

        if (player.Data.Role is IGhostRole ghost)
        {
            ghost.Clicked();
            if (player.AmOwner)
            {
                if (Minigame.Instance)
                {
                    Minigame.Instance.Close();
                    Minigame.Instance.Close();
                }
                HudManagerPatches.ZoomButton.SetActive(true);
            }
        }
    }

    public static void SetOutline(this Vent vent, bool on, bool mainTarget, Color color)
    {
        vent.myRend.material.SetFloat(ShaderID.Outline, on ? 1 : 0);
        vent.myRend.material.SetColor(ShaderID.OutlineColor, color);
        vent.myRend.material.SetColor(ShaderID.AddColor, mainTarget ? color : Color.clear);
    }

    public static float GetKillCooldown(this PlayerControl player)
    {
        return Math.Clamp(UnderdogModifier.GetKillCooldown(player) + TownOfUsMapOptions.GetMapBasedCooldownDifference(),
            5f, 120f);
    }
    public static float GetReducedKillCooldown(this PlayerControl player)
    {
        return Math.Clamp(UnderdogModifier.GetKillCooldown(player) + TownOfUsMapOptions.GetMapBasedCooldownDifference(),
            5f, 120f) * OptionGroupSingleton<GameMechanicOptions>.Instance.FullSaveCdMultiplier.Value;
    }
    public static void ResetButtonCooldown(this CustomActionButton button, bool applyMultiplier = false)
    {
        button.ResetCooldownAndOrEffect();
        button.SetTimer(button.Timer * (applyMultiplier ? OptionGroupSingleton<GameMechanicOptions>.Instance.FullSaveCdMultiplier.Value : 1f));
    }

    /// <summary>
    ///     Gets the closest player that matches the given criteria that also isn't hidden by other roles.
    /// </summary>
    /// <param name="playerControl">The player object.</param>
    /// <param name="includeImpostors">Whether impostors should be included in the search.</param>
    /// <param name="distance">The radius to search within.</param>
    /// <param name="ignoreColliders">Whether colliders should be ignored when searching.</param>
    /// <param name="predicate">Optional predicate to test if the object is valid.</param>
    /// <returns>The closest player if there is one, false otherwise.</returns>
    public static PlayerControl? GetClosestLivingPlayer(
        this PlayerControl playerControl,
        bool includeImpostors,
        float distance,
        bool ignoreColliders = false,
        Predicate<PlayerControl>? predicate = null)
    {
        var filteredPlayers = Helpers.GetClosestPlayers(playerControl, distance, ignoreColliders)
            .Where(playerInfo => !playerInfo.Data.Disconnected &&
                                 playerInfo.PlayerId != playerControl.PlayerId &&
                                 ((playerInfo.HasModifier<DisabledModifier>(mod => mod.IsConsideredAlive)) ||
                                  !playerInfo.HasModifier<DisabledModifier>()) &&
                                 !playerInfo.Data.IsDead &&
                                 (includeImpostors || !playerInfo.IsImpostorAligned()))
            .ToList();

        return predicate != null ? filteredPlayers.Find(predicate) : filteredPlayers.FirstOrDefault();
    }

    public static GameObject CreateHackedIcon(this ActionButton button)
    {
        var hackedSprite = new GameObject("HackedSprite");
        hackedSprite.transform.SetParent(button.transform);
        hackedSprite.transform.localPosition = new Vector3(0, 0, -10f);
        hackedSprite.gameObject.layer = button.gameObject.layer;

        var render = hackedSprite.AddComponent<SpriteRenderer>();
        render.sprite = LegacyAssets.IsLegacy ? LegacyAssets.Hacked : TouAssets.Hacked;

        hackedSprite.SetHackActive(false);

        return hackedSprite;
    }

    public static void SetHackActive(this GameObject hackedSprite, bool isActive)
    {
        if (hackedSprite && hackedSprite.gameObject)
        {
            hackedSprite.gameObject.SetActive(isActive);
            hackedSprite.GetComponent<SpriteRenderer>().enabled = isActive;
        }
    }

    public static GameObject CreateDeathDisabledSprite(this ActionButton button)
    {
        var hackedSprite = new GameObject("DisabledSprite");
        hackedSprite.transform.SetParent(button.transform);
        hackedSprite.transform.localPosition = new Vector3(0, 0, -10f);
        hackedSprite.gameObject.layer = button.gameObject.layer;

        var render = hackedSprite.AddComponent<SpriteRenderer>();
        render.sprite = TouAssets.DeathDisabledSprite;

        hackedSprite.SetActive(false);

        return hackedSprite;
    }

    public static void FillWhere<T>(this List<T> source, List<T> destination, Predicate<T> match)
    {
        destination.Clear(); // Clear the reusable list
        for (int i = 0; i < source.Count; i++)
        {
            if (match(source[i]))
            {
                destination.Add(source[i]);
            }
        }
    }

    /// <summary>
    /// Process a <see cref="List{T}"/> backwards and clear it.
    /// <para/>
    /// The provided <see cref="Action{T}"/> can perform the removal itself.
    /// </summary>
    /// <typeparam name="T">The type of item.</typeparam>
    /// <param name="source">The list to process and clear.</param>
    /// <param name="action">The processor action. Can remove the item from the list.</param>
    public static void ProcessAndClear<T>(this List<T> source, Action<T> action)
    {
        for (int i = source.Count - 1; i >= 0; i--)
        {
            var item = source[i];
            action(item);
            source.Remove(item);
        }
    }

    /// <summary>
    /// Process a <see cref="List{T}"/> backwards and clear it.
    /// <para/>
    /// The provided <see cref="Func{T, TResult}"/> can perform the removal itself.
    /// If it returns <see langword="true"/>, it will try to remove the item from the list.
    /// </summary>
    /// <typeparam name="T">The type of item.</typeparam>
    /// <param name="source">The list to process and clear.</param>
    /// <param name="action">The processor function. If returns <see langword="true"/>, it will remove the item from the list.</param>
    public static void ProcessAndClear<T>(this List<T> source, Func<T, bool> action)
    {
        for (int i = source.Count - 1; i >= 0; i--)
        {
            if (action(source[i]))
                source.RemoveAt(i);
        }
    }

    #region Il2Cpp List LINQ Extensions
    public static List<T> ToList<T>(this Il2CppSystem.Collections.Generic.List<T> list)
    {
        return list.ToArray().ToList();
    }

    public static IEnumerable<T> Where<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().Where(predicate);
    }

    public static bool Any<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().Any(predicate);
    }

    public static bool All<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().All(predicate);
    }

    public static int Count<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().Count(predicate);
    }

    public static T First<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().First(predicate);
    }

    public static T? FirstOrDefault<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().FirstOrDefault(predicate);
    }

    public static IEnumerable<T> Excluding<T>(this Il2CppSystem.Collections.Generic.List<T> list, Func<T, bool> predicate)
    {
        return list.ToArray().Excluding(predicate);
    }
    #endregion
}