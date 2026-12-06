using AmongUs.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using Reactor.Networking.Rpc;
using Rewired;
using TownOfUs.Networking;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Patches;
using TownOfUs.Patches.Misc;
using TownOfUs.Roles;
using UnityEngine;

namespace TownOfUs.Buttons.Lobby;

public sealed class LobbyHostSetRoleButton : TownOfUsButton, IAurialBypassButton
{
    public override string Name => MiraLocaleManager.Get("FreeplaySetRoleButton", "Set Roles");
    public override Color TextOutlineColor => new Color32(231, 89, 105, 255);
    public override float Cooldown => 0.001f;
    public override float InitialCooldown => 0.001f;
    public override float EffectDuration => 3;
    public override ButtonLocation Location => ButtonLocation.BottomLeft;
    public override LoadableAsset<Sprite> Sprite => TouAssets.FreeplayRoleSprite;

    public override bool ZeroIsInfinite { get; set; } = true;
    public override bool UsableInDeath => true;

    public static bool ButtonAvailable => TownOfUsPlugin.IsDevBuild && !TownOfUsPlugin.IsBetaBuild;
    public override bool Enabled(RoleBehaviour? role)
    {
        return ButtonAvailable && LobbyBehaviour.Instance && PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.IsHost();
    }

    public override void ClickHandler()
    {
        if (!CanClick())
        {
            return;
        }

        OnClick();
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.NetTransform.Halt();

        if (Minigame.Instance)
        {
            return;
        }

        var player1Menu = CustomPlayerMenu.Create();
        player1Menu.PhoneUI.GetChild(0).GetComponent<SpriteRenderer>().material =
            PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.material;
        player1Menu.PhoneUI.GetChild(1).GetComponent<SpriteRenderer>().material =
            PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.material;

        player1Menu.Begin(
            _ => true,
            plr =>
            {
                player1Menu.ForceClose();

                if (plr == null)
                {
                    return;
                }

                var roleMenu = GuesserMenu.Create();
                roleMenu.BeginWithExtra(true, _ => false, IsRoleValid, ClickRoleHandle, noneMatch: ClickNothingHandle);

                void ClickRoleHandle(RoleBehaviour role)
                {
                    var roleIdentifier = role.GetNamespace(true);
                    ChatPatches.RpcForcePlayerRole(PlayerControl.LocalPlayer, plr);
                    UpCommandRequests.SetRequest(plr.Data.PlayerName, roleIdentifier);
                    roleMenu.ForceClose();
                }

                void ClickNothingHandle(int _)
                {
                    UpCommandRequests.RemoveRequest(plr.Data.PlayerName);
                    roleMenu.ForceClose();
                }
            });

        foreach (var panel in player1Menu.potentialVictims)
        {
            var roleNameSize = HudManagerPatches.RoleIsSmall ? "80%" : "100%";
            var roleOnTop = HudManagerPatches.RoleOnTop;
            var colorPlayerNames = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.ColorPlayerNameToggle.Value;
            var playerText = panel.NameText;
            var color = Color.white;
            var roleName = $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(RoleTypes.Crewmate, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}Random</color></size>";
            if (UpCommandRequests.TryGetRequestRole(panel.NameText.text, out var role))
            {
                color = role.TeamColor;
                roleName = $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{role.GetRoleName()}</color></size>";
            }
            var playerName = playerText.text;
            if (!string.IsNullOrEmpty(roleName))
            {
                if (roleOnTop)
                {
                    if (colorPlayerNames)
                    {
                        playerName = $"{roleName}\n{color.ToTextColor()}{playerName}</color>";
                    }
                    else
                    {
                        playerName = $"{roleName}\n{playerName}";
                    }
                }
                else
                {
                    if (colorPlayerNames)
                    {
                        playerName = $"{color.ToTextColor()}{playerName}</color>\n{roleName}";
                    }
                    else
                    {
                        playerName = $"{playerName}\n{roleName}";
                    }
                }
            }
            playerText.text = playerName;
        }
    }

    private static bool IsRoleValid(RoleBehaviour role)
    {
        if (role is IGhostRole)
        {
            return true;
        }

        if (role.IsDead)
        {
            return false;
        }

        return true;
    }
}