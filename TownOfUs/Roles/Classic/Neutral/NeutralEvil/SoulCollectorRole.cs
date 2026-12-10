using System.Collections;
using AmongUs.GameOptions;
using CorsacCosmetics.Tools;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using Reactor.Utilities;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Modules.Anims;
using TownOfUs.Options;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class SoulCollectorRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, ICrewVariant, IProgressTally, IContinuesGame
{
    [HideFromIl2Cpp]
    public string GetSoulTally(SoulCollectorOptions opts)
    {
        var playersAlive = PlayerControl.AllPlayerControls.Count(x => !x.HasDied() && !x.IsJailed() && x != Player);
        var completed = NumberOfSouls;
        var totalTasks = playersAlive < 3 ? 2 : (int)opts.SoulsNeededToWin;
        var colorbase = Color.yellow;
        var color = Color.yellow;
        if (completed <= 0)
        {
            color = TownOfUsColors.ImpSoft;
        }
        else if (completed >= totalTasks)
        {
            color = TownOfUsColors.Doomsayer;
        }
        else if (completed > totalTasks / 2)
        {
            var fraction = ((completed * 0.4f) / totalTasks);
            Color color2 = TownOfUsColors.Doomsayer;
            color = new
            ((color2.r * fraction + colorbase.r * (1 - fraction)),
                (color2.g * fraction + colorbase.g * (1 - fraction)),
                (color2.b * fraction + colorbase.b * (1 - fraction)));
        }
        else if (completed < totalTasks / 2)
        {
            var fraction = ((completed * 0.9f) / totalTasks);
            Color color2 = TownOfUsColors.ImpSoft;
            color = new
            ((colorbase.r * fraction + color2.r * (1 - fraction)),
                (colorbase.g * fraction + color2.g * (1 - fraction)),
                (colorbase.b * fraction + color2.b * (1 - fraction)));
        }

        return $"{color.ToTextColor()}({completed}/{totalTasks})</color>";
    }
    public bool ProgressOnName(bool localDead, bool inMeeting, bool amOwner, out string progress)
    {
        var opts = OptionGroupSingleton<SoulCollectorOptions>.Instance;
        if (amOwner || localDead)
        {
            progress = GetSoulTally(opts);
            return true;
        }

        progress = string.Empty;
        return false;
    }

    public string ProgressOnSummaryNormal => string.Empty;

    public string ProgressOnSummaryDetailed =>
        string.Empty;

    public int NumberOfSouls { get; set; }

    public void AddSoul()
    {
        NumberOfSouls++;
        if (NumberOfSouls >= (int)OptionGroupSingleton<SoulCollectorOptions>.Instance.SoulsNeededToWin.Value)
        {
            Coroutines.Start(CoTransform());
        }
    }

    public IEnumerator CoTransform()
    {
        if (!MeetingHud.Instance)
        {
            yield return new WaitForSeconds(2.4f);
        }
        if (Player.AmOwner)
        {
            RpcTriggerDeath(Player);
        }
    }
    [MethodRpc((uint)TownOfUsRpc.TriggerDeath, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcTriggerDeath(PlayerControl player)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(player);
            return;
        }
        if (player.HasDied() || (player.Data.Role is not DeathRole && player.Data.Role is not SoulCollectorRole))
        {
            return;
        }
        var modifiers =
            ModifierUtils.GetActiveModifiers<ReapedModifier>();

        modifiers.Do(x =>
            x.RemoveSelf());
        if (player.Data.Role is not DeathRole)
        {
            player.ChangeRole(RoleId.Get<DeathRole>());
        }
    }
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

    public RoleBehaviour CrewVariant => RoleManager.Instance.GetRole((RoleTypes)RoleId.Get<DeputyRole>());
    public DoomableType DoomHintType => DoomableType.Fearmonger;
    public string IdPart => "SoulCollector";
    public bool ContinuesGame => (NumberOfSouls - 1) >= (int)OptionGroupSingleton<SoulCollectorOptions>.Instance.SoulsNeededToWin.Value;

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Reap", "Reap"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Reap.WikiDescription"),
                    TouNeutAssets.ReapSprite),
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Collect", "Collect"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Collect.WikiDescription"),
                    TouNeutAssets.CollectSprite)
            ];
        }
    }

    public Color RoleColor => TownOfUsColors.SoulCollector;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;
    public bool HasImpostorVision => OptionGroupSingleton<SoulCollectorOptions>.Instance.ImpostorVision;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.SoulCollector, "TouMira.Role.Neutral.SoulCollector", 1.45f),
        IntroSound = TouAudio.PhantomIntroSound,
        Icon = TouRoleIcons.SoulCollector,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        MaxRoleCount = 1,
        CanUseVent = OptionGroupSingleton<SoulCollectorOptions>.Instance.CanVent,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };
    public bool WinConditionMet()
    {
        if (Player.HasDied() || MiscUtils.KillersAliveCount == 0)
        {
            return false;
        }

        var result = MiscUtils.GetImpactfulLivingPlayers().Count <= 2 && MiscUtils.KillersAliveCount == 1;

        return result;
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

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return WinConditionMet();
    }

    [MethodRpc((uint)TownOfUsRpc.ReapPlayers)]
    public static void RpcReapPlayers(PlayerControl player, Dictionary<byte, string> targets)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(player);
            return;
        }
        var victims = PlayerControl.AllPlayerControls.Where(x => targets.ContainsKey(x.PlayerId));
        foreach (var victim in victims)
        {
            victim.AddModifier<ReapedModifier>(player.PlayerId);
        }

        if (player.Data.Role is SoulCollectorRole { ShowOutfit: true } scRole)
        {
            scRole.PlayReapAnimation();
        }
    }

    public void PlayReapAnimation()
    {
        if (PlayerScythe && PlayerScytheAnimator)
        {
            PlayerScytheAnimator.SetTrigger("PlayAnimation");
        }
    }
    public void PlayCollectAnimation()
    {
        if (PlayerLantern && PlayerLanternAnimator)
        {
            PlayerLanternAnimator.SetTrigger("PlayAnimation");
        }
    }
    public GameObject PlayerScythe { get; set; }
    public Animator PlayerScytheAnimator { get; set; }
    public GameObject PlayerLantern { get; set; }
    public Animator PlayerLanternAnimator { get; set; }
    public bool ShowOutfit { get; set; }

    public void FixedUpdate()
    {
        if (!Player || Player.Data.Role is not SoulCollectorRole || MeetingHud.Instance)
        {
            return;
        }

        var toShow = !Player.IsConcealed() && ShowOutfit || Player.AmOwner;
        if (PlayerScythe)
        {
            PlayerScythe.SetActive(toShow);
        }
        if (PlayerLantern)
        {
            PlayerLantern.SetActive(toShow);
        }
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);

        if (Player.AmOwner && !LegacyAssets.IsLegacy)
        {
            HudManager.Instance.ImpostorVentButton.graphic.sprite = TouNeutAssets.ReaperVentSprite.LoadAsset();
            HudManager.Instance.ImpostorVentButton.buttonLabelText.SetOutlineColor(TownOfUsColors.SoulCollector);
        }

        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;

        var body = FindObjectsOfType<DeadBody>().FirstOrDefault(x =>
            x.ParentId == PlayerControl.LocalPlayer.PlayerId && !TutorialManager.InstanceExists);
        var fakePlayer = FakePlayer.FakePlayers.FirstOrDefault(x =>
            x.PlayerId == PlayerControl.LocalPlayer.PlayerId && !TutorialManager.InstanceExists);

        ShowOutfit = Player.AmOwner ||
                     (PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !body && !fakePlayer?.body);

        PlayerScythe = AnimStore.SpawnAnimBody(Player, TouAssets.SoulCollectorReap.LoadAsset(), false, 0f, -0.3f, 0.1f)!;
        PlayerScytheAnimator = PlayerScythe.GetComponent<Animator>();

        PlayerLantern = AnimStore.SpawnAnimBody(Player, TouAssets.SoulCollectorCollect.LoadAsset(), false, 0f, -0.3f, -1.5f)!;
        PlayerLanternAnimator = PlayerLantern.GetComponent<Animator>();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
        if (Player.AmOwner && !LegacyAssets.IsLegacy)
        {
            HudManager.Instance.ImpostorVentButton.graphic.sprite = TouAssets.VentSprite.LoadAsset();
            HudManager.Instance.ImpostorVentButton.buttonLabelText.SetOutlineColor(TownOfUsColors.Impostor);
        }
        if (PlayerScythe)
        {
            PlayerScythe.Destroy();
            PlayerScytheAnimator = null!;
        }
        if (PlayerLantern)
        {
            PlayerLantern.Destroy();
            PlayerLanternAnimator = null!;
        }
    }
}