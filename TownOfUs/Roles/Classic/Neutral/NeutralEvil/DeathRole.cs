using System.Text;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class DeathRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IUnguessable, IAnnounceableKill, IContinuesGame
{
    public void AnnounceKill(PlayerControl source, PlayerControl victim)
    {
        var anonWin = OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathAnonymizeWin.Value;
        var text = anonWin
            ? MiraLocaleManager.Get("TownOfUsMira.Role.AnonymousVictoryKillNotif").Replace("<source>", source.Data.PlayerName)
            : MiraLocaleManager.Get("TownOfUsMira.Role.DeathDrainNotif");
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{text.Replace("<victim>", victim.Data.PlayerName)}</b>",
            Color.white, new Vector3(0f, 2f, -20f), spr: anonWin ? TouRoleIcons.Neutral : TouRoleIcons.Death);
        notif.AdjustNotification();
        notif.alphaTimer = 5f;
    }
    public string GetAmountText(int amount, int chance, string source)
    {
        return $"Transforms from {AppearAs.GetRoleName()} ({source})";
    }
    public bool? ForceShowRoleOnWiki => MiscUtils.GetPotentialRoles().Contains(AppearAs) ? true : null;
    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }
        ImportantTextTask orCreateTask = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        orCreateTask.Text = $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralEvilTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    public bool Announced { get; set; }
    public bool IsDraftable => false;
    public DoomableType DoomHintType => DoomableType.Fearmonger;
    public string YouAreText => MiraLocaleManager.Get("YouAre");
    public string YouWereText => MiraLocaleManager.Get("YouWere");
    public string IdPart => "Death";
    public string RoleMedDescriptionLocale => $"TownOfUsMira.Role.{IdPart}.TabDescription";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Death;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;
    public bool HasImpostorVision => true;
    public bool ContinuesGame => !Player.HasDied();

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Death, "TouMira.Role.Neutral.Death", 1.45f),
        HideSettings = true,
        CanModifyChance = false,
        DefaultChance = 0,
        DefaultRoleCount = 0,
        MaxRoleCount = 0,
        IntroSound = TouAudio.PhantomIntroSound,
        Icon = TouRoleIcons.Death,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };
    public bool TriggerEndGame { get; set; }
    public bool AboutToWin { get; set; }

    public bool MetWinCon => TriggerEndGame;

    public bool WinConditionMet()
    {
        if (Player.HasDied())
        {
            return false;
        }

        return TriggerEndGame && OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathWin is ScWinOptions.EndsGame && !MeetingHud.Instance && !ExileController.Instance;
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return TriggerEndGame || AboutToWin;
    }

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var stringB = new StringBuilder();
        stringB.AppendLine(TownOfUsPlugin.Culture,
            $"{RoleColor.ToTextColor()}{YouAreText}<b> {this.GetRoleName()},‎ ‎ ‎ \n<size=80%>{this.GetRoleIntroBlurb()}</size></b></color>");
        stringB.AppendLine(TownOfUsPlugin.Culture,
            $"<size=60%>{MiraLocaleManager.Get("Alignment")}: <b>{MiscUtils.GetParsedRoleAlignment(RoleAlignment, true)}</b></size>");
        stringB.Append("<size=70%>");
        stringB.AppendLine(TownOfUsPlugin.Culture, $"{this.GetRoleLongDescription()}");

        return stringB;
    }

    public bool IsGuessable => false;
    public RoleBehaviour AppearAs => RoleManager.Instance.GetRole((RoleTypes)RoleId.Get<SoulCollectorRole>());
    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        if (!Player.HasModifier<InvulnerabilityModifier>())
        {
            Player.AddModifier<InvulnerabilityModifier>(false, false, false);
        }

        if (MeetingHud.Instance)
        {
            SetUpNotif();
        }
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
        Player.TryRemoveModifier<InvulnerabilityModifier>();

        if (!Player.HasModifier<BasicGhostModifier>() && TriggerEndGame)
        {
            Player.AddModifier<BasicGhostModifier>();
        }
    }

    public override void OnMeetingStart()
    {
        RoleBehaviourStubs.OnMeetingStart(this);

        SetUpNotif();
    }

    public void SetUpNotif()
    {
        if (Announced)
        {
            return;
        }
        Announced = true;
        var title = $"<color=#{TownOfUsColors.SoulCollector.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.DeathMessageTitle")}</color>";
        var msg = MiraLocaleManager.Get("TownOfUsMira.Role.DeathAnnounceMessage");

        var notif1 = Helpers.CreateAndShowNotification(
            $"<b>{msg.Replace("<role>", $"{TownOfUsColors.Death.ToTextColor()}{this.GetRoleName()}</color>")}</b>", Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Death);

        notif1.AdjustNotification();

        var opts = OptionGroupSingleton<SoulCollectorOptions>.Instance;
        var extraText = (int)opts.RoundsNeededForArmageddon.Value switch
        {
            0 =>
                "InstaWin",
            1 =>
                "OneRoundWin",
            _ =>
                "MultiRoundWin",
        };
        if (opts.DeathWin is ScWinOptions.Nothing)
        {
            extraText = "Nothing";
        }
        else if (opts.DeathWin is ScWinOptions.Condemns)
        {
            extraText = "DrainSoul";
        }

        extraText = MiraLocaleManager.Get($"TownOfUsMira.Role.DeathAnnounceMessage.{extraText}").Replace("<amount>",
            opts.RoundsNeededForArmageddon.Value.ToString(TownOfUsPlugin.Culture));

        msg += "\n\n" + extraText;
        MiscUtils.CreateFakedChatWithSprite(TouAssets.SoulCollectorPlayerSprite, PlayerControl.LocalPlayer.Data,
            title, msg.Replace("<role>", MiscUtils.GetReliableHyperlinkText(this)), false, true, true, -0.4f);
    }

    public override bool CanUse(IUsable usable)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(usable, Player))
        {
            return false;
        }

        var console = usable.TryCast<Console>()!;
        return console == null || console.AllowImpostor;
    }
}