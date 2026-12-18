using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Achievements;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class DoomsayerRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, ICrewVariant, IContinuesGame, IProgressTally
{
    [HideFromIl2Cpp]
    public string GetGuessTally(DoomsayerOptions opts)
    {
        var playersAlive = PlayerControl.AllPlayerControls.Count(x => !x.HasDied() && !x.IsJailed() && x != Player);
        var completed = NumberOfGuesses;
        var totalTasks = playersAlive < 3 ? 2 : (int)opts.DoomsayerGuessesToWin;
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
        var opts = OptionGroupSingleton<DoomsayerOptions>.Instance;
        if ((!opts.DoomsayerGuessAllAtOnce || inMeeting) && amOwner || !opts.DoomsayerGuessAllAtOnce && localDead)
        {
            progress = GetGuessTally(opts);
            return true;
        }

        progress = string.Empty;
        return false;
    }

    public string ProgressOnSummaryNormal => string.Empty;

    public string ProgressOnSummaryDetailed =>
        string.Empty;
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

    private MeetingMenu meetingMenu;

    public int NumberOfGuesses { get; set; }
    public int IncorrectGuesses { get; set; }
    public bool AllGuessesCorrect { get; set; }
    public bool IsInFinalMeeting { get; set; }

    [HideFromIl2Cpp] public List<PlayerControl> AllVictims { get; } = [];

    public bool ContinuesGame => !Player.HasDied()
        && OptionGroupSingleton<DoomsayerOptions>.Instance.DoomContinuesGame
        && Helpers.GetAlivePlayers().Count > 1
        && !IsInFinalMeeting;
    public RoleBehaviour CrewVariant => RoleManager.Instance.GetRole((RoleTypes)RoleId.Get<VigilanteRole>());
    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Doomsayer";

    public string RoleLongDescription =>
        MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.TabDescription").Replace("<guessCount>",
            $"{(int)OptionGroupSingleton<DoomsayerOptions>.Instance.DoomsayerGuessesToWin}");

    public Color RoleColor => TownOfUsColors.Doomsayer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Doomsayer, "TouMira.Role.Neutral.Doomsayer", 1.45f),
        IntroSound = TouAudio.QuestionSound,
        Icon = TouRoleIcons.Doomsayer,
        OptionsScreenshot = TouBanners.DoomsayerRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public bool MetWinCon => AllGuessesCorrect;

    public bool WinConditionMet()
    {
        if (Player.HasDied())
        {
            return false;
        }

        var opts = OptionGroupSingleton<DoomsayerOptions>.Instance;
        if (Helpers.GetAlivePlayers().Count == 1 &&
            ((NumberOfGuesses > 0 && !opts.DoomsayerGuessAllAtOnce) || opts.DoomsayerGuessAllAtOnce))
        {
            return true;
        }

        if (OptionGroupSingleton<DoomsayerOptions>.Instance.DoomWin is not DoomWinOptions.EndsGame)
        {
            return false;
        }

        return AllGuessesCorrect;
    }

    public string RoleWikiDescription => GetAdvancedDescription();
    public string GetAdvancedDescription()
    {
        var opts = OptionGroupSingleton<DoomsayerOptions>.Instance;
        var shownDesc = MiraLocaleManager.Get(opts.CantObserve
            ? "TownOfUsMira.Role.Doomsayer.WikiDescription"
            : "TownOfUsMira.Role.DoomsayerWikiDescriptionIfCanObserve");
        return
            shownDesc.Replace("<guessCount>", $"{(int)opts.DoomsayerGuessesToWin}") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Observe", "Observe"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Observe.WikiDescription"),
                    TouNeutAssets.Observe)
            ];
        }
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);

        if (Player.AmOwner)
        {
            meetingMenu = new MeetingMenu(
                this,
                ClickGuess,
                MeetingAbilityType.Click,
                TouAssets.Guess,
                null!,
                IsExempt);
        }
    }

    public override void OnMeetingStart()
    {
        RoleBehaviourStubs.OnMeetingStart(this);

        var opts = OptionGroupSingleton<DoomsayerOptions>.Instance;

        if (opts.DoomsayerGuessAllAtOnce)
        {
            NumberOfGuesses = 0;
        }

        var meeting = MeetingHud.Instance;
        if (Player.AmOwner && meeting != null)
        {
            meetingMenu.GenButtons(meeting,
                Player.AmOwner && !Player.HasDied() && !Player.HasModifier<JailedModifier>());

            IncorrectGuesses = 0;
            AllVictims.Clear();
            AllGuessesCorrect = false;

            // Check if the Doomsayer has any guesses left this meeting.
            // If not, flag this as their final meeting so ContinuesGame stops blocking game end.
            if (!IsInFinalMeeting && opts.DoomContinuesGame)
            {
                var playersAlive = PlayerControl.AllPlayerControls.Count(x => !x.HasDied() && !x.IsJailed() && x != Player);
                var guessesNeeded = playersAlive < 3 ? 2 : (int)opts.DoomsayerGuessesToWin;
                var guessableCount = meeting.playerStates?.Count(va => !IsExempt(va)) ?? 0;

                // In non-AllAtOnce mode: used up all cumulative guesses
                bool outOfGuesses = !opts.DoomsayerGuessAllAtOnce && NumberOfGuesses >= guessesNeeded;
                // In either mode: no guessable targets remain
                bool noTargets = guessableCount == 0;

                if (outOfGuesses || noTargets)
                {
                    IsInFinalMeeting = true;
                }
            }
        }

        GenerateReport();
    }

    public override void OnVotingComplete()
    {
        RoleBehaviourStubs.OnVotingComplete(this);

        if (Player.AmOwner)
        {
            meetingMenu.HideButtons();
        }
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);

        if (Player.AmOwner)
        {
            meetingMenu?.Dispose();
            meetingMenu = null!;
        }

        if (!Player.HasModifier<BasicGhostModifier>() && AllGuessesCorrect)
        {
            Player.AddModifier<BasicGhostModifier>();
        }
    }

    private void GenerateReport()
    {
        Info($"Generating Doomsayer report");

        var reportBuilder = new StringBuilder();

        if (!Player)
        {
            return;
        }

        if (!Player.AmOwner)
        {
            return;
        }

        foreach (var player in GameData.Instance.AllPlayers.Where(x => !x.Object.HasDied() && x.Object.HasModifier<DoomsayerObservedModifier>()))
        {
            var role = player.Object.Data.Role;
            var doomableRole = role as IDoomable;
            var undoomableRole = role as IUnguessable;
            var hintType = DoomableType.Default;
            if (player.Object.TryGetModifierOfType<ICachedRole>(out var cachedMod))
            {
                role = cachedMod.CachedRole;
                doomableRole = role as IDoomable;
            }

            if (undoomableRole != null)
            {
                role = undoomableRole.AppearAs;
                doomableRole = role as IDoomable;
            }

            if (doomableRole != null)
            {
                hintType = doomableRole.DoomHintType;
            }

            var fallback = MiraLocaleManager.Get("TownOfUsMira.Role.DoomsayerRoleHintDefault");
            var hint = MiraLocaleManager.Get($"TownOfUsMira.Role.DoomsayerRoleHint{hintType}");

            if (hint.Contains("STRMISS"))
            {
                reportBuilder.AppendLine(TownOfUsPlugin.Culture,
                    $"{fallback.Replace("<player>", player.PlayerName)}\n");
            }
            else
            {
                reportBuilder.AppendLine(TownOfUsPlugin.Culture, $"{hint.Replace("<player>", player.PlayerName)}\n");
            }

            var roles = MiscUtils.GetPotentialRoles().Where(x => (x is not IDoomable { DoomHintType: not DoomableType.Default } ||
                x is not IUnguessable) && !x.IsDead && CustomRoleUtils.CanSpawnOnCurrentMode(x)).ToList();

            var allRoles = MiscUtils.AllRoles.Where(x => (x is IDoomable doomRole && doomRole.DoomHintType == DoomableType.Default &&
                x is not IUnguessable || x is not IDoomable) && !x.IsDead && CustomRoleUtils.CanSpawnOnCurrentMode(x)).Where(x => x is IGuessable && !roles.Contains(x)).ToList();

            if (allRoles.Count > 0)
            {
                foreach (var addedRole in allRoles)
                {
                    if (addedRole is IGuessable { CanBeGuessed: true })
                    {
                        roles.Add(addedRole);
                    }
                }
            }
            roles = roles.OrderBy(x => x.GetRoleName()).ToList();
            var lastRole = roles[^1];

            if (hintType != DoomableType.Default)
            {
                roles = MiscUtils.GetPotentialRoles().Where(x => x is IDoomable { DoomHintType: var doomHint } && doomHint == hintType &&
                    x is not IUnguessable && !x.IsDead && CustomRoleUtils.CanSpawnOnCurrentMode(x)).ToList();

                allRoles = MiscUtils.AllRoles.Where(x => x is IDoomable doomRole && doomRole.DoomHintType == hintType &&
                                                               x is not IUnguessable && !x.IsDead && CustomRoleUtils.CanSpawnOnCurrentMode(x)).Where(x => x is IGuessable && !roles.Contains(x)).ToList();
                if (allRoles.Count > 0)
                {
                    foreach (var addedRole in allRoles)
                    {
                        if (addedRole is IGuessable { CanBeGuessed: true })
                        {
                            roles.Add(addedRole);
                        }
                    }
                }
                roles = roles.OrderBy(x => x.GetRoleName()).ToList();
                lastRole = roles[^1];
            }

            if (roles.Count != 0)
            {
                reportBuilder.Append(TownOfUsPlugin.Culture, $"(");
                foreach (var role2 in roles)
                {
                    if (role2 == lastRole)
                    {
                        reportBuilder.Append(TownOfUsPlugin.Culture,
                            $"{MiscUtils.GetReliableHyperlinkText(lastRole)})");
                    }
                    else
                    {
                        reportBuilder.Append(TownOfUsPlugin.Culture,
                            $"{MiscUtils.GetReliableHyperlinkText(role2)}, ");
                    }
                }
            }

            TouAchievementEvents.OnDoomsayerObserveReport(Player, player.PlayerId, roles.Select(x => x.Role));

            player.Object.RemoveModifier<DoomsayerObservedModifier>();
        }

        var report = reportBuilder.ToString();

        if (HudManager.Instance && report.Length > 0)
        {
            var title =
                $"<color=#{TownOfUsColors.Doomsayer.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.DoomsayerMessageTitle")}</color>";
            MiscUtils.AddFakeChat(Player.Data, title, report, false, true);
        }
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
        return AllGuessesCorrect || WinConditionMet();
    }

    public void ClickGuess(PlayerVoteArea voteArea, MeetingHud meetingHud)
    {
        if (meetingHud.state == MeetingHud.MeetingStates.Discussion)
        {
            return;
        }

        if (Minigame.Instance)
        {
            return;
        }

        var player = GameData.Instance.GetPlayerById(voteArea.PlayerId).Object;
        var options = OptionGroupSingleton<DoomsayerOptions>.Instance;
        var currentRound = HudManagerHelper.Instance.CurrentRound;

        var shapeMenu = GuesserMenu.Create();
        shapeMenu.BeginWithExtra(
            false,
            AlignmentMatch,
            IsRoleValid,
            ClickRoleHandle,
            onAlignmentClick: ClickAlignmentHandle);

        void ClickRoleHandle(RoleBehaviour role)
        {
            TouAchievementEvents.OnDoomsayerGuessAttempt(Player, voteArea.PlayerId, role.Role);

            var realRole = player.Data.Role;


            var pickVictim = role.Role == realRole.Role;
            if (player.TryGetModifierOfType<ICachedRole>(out var cachedMod))
            {
                pickVictim = cachedMod.GuessMode switch
                {
                    // Checks for the role the player is at the moment
                    CacheRoleGuess.ActiveRole => role.Role == realRole.Role,
                    // Checks for the cached role itself (like Imitator or Traitor)
                    CacheRoleGuess.CachedRole => role.Role == cachedMod.CachedRole.Role,
                    // Checks if it's the cached or active role
                    _ => role.Role == cachedMod.CachedRole.Role || role.Role == realRole.Role,
                };
            }
            var victim = pickVictim ? player : Player;

            ClickHandler(victim, voteArea.PlayerId);
        }

        void ClickAlignmentHandle(RoleAlignment alignment)
        {
            var victim = GuesserMenu.IsCorrectAlignmentGuess(player, alignment) ? player : Player;
            ClickHandler(victim, voteArea.PlayerId);
        }

        bool AlignmentMatch(RoleAlignment alignment)
        {
            return alignment switch
            {
                RoleAlignment.NeutralBenign or
                    RoleAlignment.NeutralEvil or
                    RoleAlignment.NeutralKilling or
                    RoleAlignment.NeutralOutlier => IsAlignmentGuessAvailable(
                        options.NeutralAlignmentGuessing.Value),
                RoleAlignment.ImpostorConcealing or
                    RoleAlignment.ImpostorKilling or
                    RoleAlignment.ImpostorPower or
                    RoleAlignment.ImpostorSupport => IsAlignmentGuessAvailable(
                        options.ImpostorAlignmentGuessing.Value),
                _ => false
            };
        }

        bool IsAlignmentGuessAvailable(AlignmentGuessMode mode)
        {
            return mode switch
            {
                AlignmentGuessMode.After1Round => currentRound > 1,
                AlignmentGuessMode.After2Rounds => currentRound > 2,
                AlignmentGuessMode.After3Rounds => currentRound > 3,
                AlignmentGuessMode.After4Rounds => currentRound > 4,
                AlignmentGuessMode.After5Rounds => currentRound > 5,
                AlignmentGuessMode.Always => true,
                _ => false
            };
        }

        void ClickHandler(PlayerControl victim, byte targetId)
        {
            var opts = OptionGroupSingleton<DoomsayerOptions>.Instance;

            if (opts.DoomsayerGuessAllAtOnce)
            {
                NumberOfGuesses++;
            }

            meetingMenu?.HideSingle(targetId);

            var playersAlive = PlayerControl.AllPlayerControls.Count(x => !x.HasDied() && !x.IsJailed() && x != Player);

            if (victim == Player)
            {
                IncorrectGuesses++;
                if (!opts.DoomsayerGuessAllAtOnce)
                {
                    Coroutines.Start(MiscUtils.CoFlash(Color.red));
                    meetingMenu?.HideButtons();
                    shapeMenu.Close();
                    return;
                }
            }
            else if (!opts.DoomsayerGuessAllAtOnce)
            {
                Coroutines.Start(MiscUtils.CoFlash(Color.green));
                NumberOfGuesses++;
            }
            else
            {
                AllVictims.Add(victim);
            }

            if (((NumberOfGuesses < 2 && playersAlive < 3) ||
                 (NumberOfGuesses < (int)opts.DoomsayerGuessesToWin && playersAlive > 2)) &&
                opts.DoomsayerGuessAllAtOnce)
            {
                shapeMenu.Close();
                return;
            }

            if (IncorrectGuesses > 0 && opts.DoomsayerGuessAllAtOnce)
            {
                var text = NumberOfGuesses - AllVictims.Count == 1
                    ? $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.DoomsayerMisguessOne")}</b>"
                    : $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.DoomsayerMisguessMultiple").Replace("<misguessCount>", $"{NumberOfGuesses - AllVictims.Count}")}</b>";
                var notif1 = Helpers.CreateAndShowNotification(
                    text, Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Doomsayer);

                notif1.AdjustNotification();

                Coroutines.Start(MiscUtils.CoFlash(Color.red));
            }
            else if (opts.DoomsayerGuessAllAtOnce)
            {
                if (opts.DoomsayerKillOnlyLast)
                {
                    if (victim != Player && victim.TryGetModifier<OracleBlessedModifier>(out var oracleMod))
                    {
                        OracleRole.RpcOracleBlessNotify(PlayerControl.LocalPlayer, oracleMod.Oracle, victim);
                    }
                    else
                    {
                        Player.RpcMeetingMurder(victim, MeetingAnimation.PlayerNameplateAnimation, CustomTouMurderRpcs.GetRandomMeetingAnim(DeathAnimType.Nameplate),
                            causeOfDeath: "Doomsayer");
                    }
                }
                else
                {
                    foreach (var victim2 in AllVictims)
                    {
                        if (victim2.TryGetModifier<OracleBlessedModifier>(out var oracleMod))
                        {
                            OracleRole.RpcOracleBlessNotify(PlayerControl.LocalPlayer, oracleMod.Oracle, victim2);
                        }
                        else
                        {
                            Player.RpcMeetingMurder(victim2, MeetingAnimation.PlayerNameplateAnimation, CustomTouMurderRpcs.GetRandomMeetingAnim(DeathAnimType.Nameplate),
                                causeOfDeath: "Doomsayer");
                        }
                    }
                }
            }
            else
            {
                if (victim != Player && victim.TryGetModifier<OracleBlessedModifier>(out var oracleMod))
                {
                    OracleRole.RpcOracleBlessNotify(PlayerControl.LocalPlayer, oracleMod.Oracle, victim);

                    MeetingMenu.Instances.Do(x => x.HideSingle(victim.PlayerId));

                    shapeMenu.Close();

                    return;
                }

                // no incorrect guesses so this should be the target not the Doomsayer
                Player.RpcMeetingMurder(victim, MeetingAnimation.PlayerNameplateAnimation, CustomTouMurderRpcs.GetRandomMeetingAnim(DeathAnimType.Nameplate),
                    causeOfDeath: "Doomsayer");
            }

            if (opts.DoomsayerGuessAllAtOnce || NumberOfGuesses == (int)opts.DoomsayerGuessesToWin)
            {
                meetingMenu?.HideButtons();
            }

            shapeMenu.Close();
        }
    }

    public bool IsExempt(PlayerVoteArea voteArea)
    {
        return voteArea.PlayerId == Player.PlayerId ||
               Player.Data.IsDead || voteArea.AmDead ||
               voteArea.GetPlayer()?.HasModifier<JailedModifier>() == true ||
               voteArea.GetPlayer()?.Data.Role is MayorRole { Revealed: true } ||
               voteArea.GetPlayer()?.IsRevealed() == true ||
               (Player.IsLover() && voteArea.GetPlayer()?.IsLover() == true);
    }

    private static bool IsRoleValid(RoleBehaviour role)
    {
        var unguessableRole = role as IUnguessable;
        if (role.IsDead || role is IGhostRole || (unguessableRole != null && !unguessableRole.IsGuessable))
        {
            return false;
        }

        if (role.GetRoleAlignment() == RoleAlignment.CrewmateInvestigative)
        {
            return OptionGroupSingleton<DoomsayerOptions>.Instance.DoomGuessInvest;
        }

        return true;
    }

    [MethodRpc((uint)TownOfUsRpc.DoomsayerWin)]
    public static void RpcDoomsayerWin(PlayerControl player)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(player);
            return;
        }
        if (player.Data.Role is not DoomsayerRole doom)
        {
            Error("RpcDoomsayerWin - Invalid Doomsayer");
            return;
        }

        if (GameHistory.PlayerStats.TryGetValue(player.PlayerId, out var stats))
        {
            stats.CorrectAssassinKills = doom.NumberOfGuesses;
        }

        doom.AllGuessesCorrect = true;
    }
}