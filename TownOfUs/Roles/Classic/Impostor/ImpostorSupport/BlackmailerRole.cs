using System.Text;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Events;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class BlackmailerRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, ICrewVariant
{
    public RoleBehaviour CrewVariant => RoleManager.Instance.GetRole((RoleTypes)RoleId.Get<SpyRole>());
    public void FixedUpdate()
    {
        if (!Player || Player.Data.Role is not BlackmailerRole || Player.HasDied() || !Player.AmOwner ||
            MeetingHud.Instance || (!HudManager.Instance.UseButton.isActiveAndEnabled &&
                                    !HudManager.Instance.PetButton.isActiveAndEnabled))
        {
            return;
        }

        HudManager.Instance.KillButton.ToggleVisible(OptionGroupSingleton<BlackmailerOptions>.Instance.BlackmailerKill ||
                                                     Player != null && (Player.HasModifierOfType<ICachedRole>() || MiscUtils.ImpAliveCount == 1));
    }

    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Blackmailer";
    public string RoleMedDescriptionLocale => $"TownOfUsMira.Role.{IdPart}.IntroBlurb";

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Blackmailer, "TouMira.Role.Impostor.Blackmailer", 1.45f),
        UseVanillaKillButton = true,
        OptionsScreenshot = TouBanners.BlackmailerRoleBanner,
        Icon = TouRoleIcons.Blackmailer
    };

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var stringB = ITownOfUsRole.SetNewTabText(this);
        var bmedPlayer = ModifierUtils
            .GetPlayersWithModifier<BlackmailedModifier>(x => x.BlackMailerId == Player.PlayerId)
            .FirstOrDefault();
        if (bmedPlayer != null && !bmedPlayer.HasDied())
        {
            stringB.AppendLine(TownOfUsPlugin.Culture,
                $"\n{TouSymbols.BlackmailerBlackmailedText} {MiraLocaleManager.Get("TownOfUsMira.Role.Blackmailer.TargetText").Replace("<player>", $"<b>{bmedPlayer.Data.PlayerName}</b>")}");
        }

        return stringB;
    }

    public string RoleWikiDescription => GetAdvancedDescription();
    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription").Replace("<symbol>", "<color=#2A1119>M</color>") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Blackmail", "Blackmail"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Blackmail.WikiDescription"),
                    TouImpAssets.BlackmailSprite)
            ];
        }
    }

    [MethodRpc((uint)TownOfUsRpc.Blackmail, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcBlackmail(PlayerControl source, PlayerControl target)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(source);
            return;
        }
        var existingBmed = PlayerControl.AllPlayerControls.FirstOrDefault(x => x.HasModifier<BlackmailedModifier>(x => x.BlackMailerId == source.PlayerId));

        existingBmed?.RemoveModifier<BlackmailedModifier>();

        var modifier = new BlackmailedModifier(source.PlayerId);
        target.AddModifier(modifier);
        var touAbilityEvent = new TouAbilityEvent(AbilityType.BlackmailerBlackmail, source, target);
        touAbilityEvent.InvokeEvent();
    }
}