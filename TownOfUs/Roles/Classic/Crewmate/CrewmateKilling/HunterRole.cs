using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Events;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class HunterRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITouCrewRole, IWikiDiscoverable, IDoomable
{
    public override bool IsAffectedByComms => false;

    public PlayerControl? LastVoted { get; set; }

    [MethodRpc((uint)TownOfUsRpc.SetRetributionVictim)]
    public static void RpcSetRetributionVictim(PlayerControl hunter, PlayerControl victim)
    {
        if (hunter.Data.Role is not HunterRole hunterRole)
        {
            return;
        }

        hunterRole.LastVoted = victim;
    }

    [HideFromIl2Cpp] public List<PlayerControl> CaughtPlayers { get; } = [];

    [HideFromIl2Cpp] public Dictionary<byte, int> CaughtRounds { get; } = [];

    public bool PendingShame { get; set; }

    public DoomableType DoomHintType => DoomableType.Hunter;
    public string IdPart => "Hunter";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<CustomButtonWikiDescription> Abilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Stalk", "Stalk"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Stalk.WikiDescription")
                        .Replace("<hunterMaxStalkUsages>",
                            $"{(int)OptionGroupSingleton<HunterOptions>.Instance.StalkUses}"),
                    TouCrewAssets.StalkButtonSprite)
            ];
        }
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Stalk", "Stalk"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Stalk.WikiDescription")
                        .Replace("<hunterMaxStalkUsages>",
                            $"{(int)OptionGroupSingleton<HunterOptions>.Instance.StalkUses}"),
                    TouCrewAssets.StalkButtonSprite)
            ];
        }
    }

    public Color RoleColor => TownOfUsColors.Hunter;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateKilling;

    public bool IsPowerCrew =>
        CaughtPlayers.Any(x => !x.HasDied()); // Disable end game checks if a Hunter has alive targets

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Hunter, "TouMira.Role.Crewmate.Hunter", 1.45f),
        Icon = TouRoleIcons.Hunter,
        OptionsScreenshot = TouBanners.HunterRoleBanner,
        IntroSound = TouAudio.OtherIntroSound
    };

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var stringB = ITownOfUsRole.SetNewTabText(this);
        var stalkedPlayer = ModifierUtils.GetPlayersWithModifier<HunterStalkedModifier>(x => x.Hunter.AmOwner)
            .FirstOrDefault();
        if (stalkedPlayer != null && !stalkedPlayer.HasDied() && !CaughtPlayers.Contains(stalkedPlayer))
        {
            stringB.AppendLine(TownOfUsPlugin.Culture, $"\n{TouSymbols.HunterStalkedText}{MiraLocaleManager.Get("TownOfUsMira.Role.HunterStalking")}: <b>{stalkedPlayer.Data.PlayerName}</b>");
        }
        if (CaughtPlayers.Count != 0)
        {
            stringB.AppendLine(TownOfUsPlugin.Culture,
                $"\n<b>{TouSymbols.HunterCaughtText}{MiraLocaleManager.Get("TownOfUsMira.Role.HunterCaughtPlayersText")}</b>");
        }

        foreach (var player in CaughtPlayers)
        {
            var newText = $"<b><size=80%>{player.Data.PlayerName}</size></b>";
            stringB.AppendLine(TownOfUsPlugin.Culture, $"{newText}");
        }

        return stringB;
    }

    [MethodRpc((uint)TownOfUsRpc.CatchPlayer)]
    public static void RpcCatchPlayer(PlayerControl source, PlayerControl hunter, bool playerInteraction)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(source);
            return;
        }
        if (hunter.Data.Role is not HunterRole { CaughtPlayers: var players, CaughtRounds: var rounds })
        {
            Error("RpcCatchPlayer - Invalid hunter");
            return;
        }

        if (!players.Contains(source))
        {
            players.Add(source);
            rounds[source.PlayerId] = HudManagerHelper.Instance.CurrentRound;

            if (hunter.AmOwner)
            {
                Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.Hunter));

                CustomButtonSingleton<HunterStalkButton>.Instance.ResetCooldownAndOrEffect();
                var text = playerInteraction && OptionGroupSingleton<HunterOptions>.Instance.SeesTypeOfInteraction
                    ? MiraLocaleManager.Get("TownOfUsMira.Role.HunterCaughtInteractionNotif")
                    : MiraLocaleManager.Get("TownOfUsMira.Role.HunterCaughtAbilityNotif");

                var notif1 = Helpers.CreateAndShowNotification(
                    $"<b>{text.Replace("<player>", source.Data.PlayerName)}</b>",
                    Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Hunter);
                notif1.AdjustNotification();
            }
        }

        source.TryRemoveModifier<HunterStalkedModifier>();
    }

    public static void Retribution(PlayerControl hunter, PlayerControl target)
    {
        if (hunter.Data.Role is not HunterRole)
        {
            Error("Retribution - Invalid hunter");
            return;
        }

        if (target.HasModifier<InvulnerabilityModifier>())
        {
            Error("Retribution - Target cannot be killed!");
            return;
        }

        if (hunter.AmOwner)
        {
            hunter.RpcCustomMurder(target, resetKillTimer: false, createDeadBody: false, teleportMurderer: false,
                showKillAnim: false, playKillSound: false);
        }

        // this sound normally plays on the source only
        SoundManager.Instance.PlaySound(hunter.KillSfx, false, 0.8f);

        // this kill animations normally plays on the target only
        HudManager.Instance.KillOverlay.ShowKillAnimation(hunter.Data, target.Data);

        var touAbilityEvent = new TouAbilityEvent(AbilityType.HunterRetribution, hunter, target);
        touAbilityEvent.InvokeEvent();
    }
}