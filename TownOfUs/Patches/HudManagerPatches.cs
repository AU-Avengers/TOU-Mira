using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using TownOfUs.Achievements;
using TownOfUs.Modules;
using HarmonyLib;
using MiraAPI;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using MiraAPI.PluginLoading;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.DraftMode;
using TownOfUs.Options;
using TownOfUs.Options.Maps;
using TownOfUs.Patches.Options;
using TownOfUs.Patches.DraftMode;
using TownOfUs.Roles;
using TownOfUs.Roles.Neutral;
using TownOfUs.Roles.Other;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Color = UnityEngine.Color;
using ModCompatibility = TownOfUs.Modules.ModCompatibility;
using Object = UnityEngine.Object;

namespace TownOfUs.Patches;

[HarmonyPatch]
public static class HudManagerPatches
{
    public static ProgressTracking PlayerNameProgress = ProgressTracking.Always;
    public static NameStyle RoleNameStyle = NameStyle.TopSmall;
    public static bool UseVanillaWiki;
    public static bool RoleOnTop => RoleNameStyle is NameStyle.Top or NameStyle.TopSmall;
    public static bool RoleIsSmall => RoleNameStyle is NameStyle.BottomSmall or NameStyle.TopSmall;
    public static bool IconOnRoleName;
    public static GameObject ZoomButton;
    public static GameObject WikiButton;
    public static GameObject OldVanillaWikiButton;
    public static GameObject RoleList;
    public static string RoleListPrefixText = string.Empty;
    public static TextMeshPro RoleListTextComp;
    public static bool IsHoveringRoleList;
    public static int DisplayedRoleListSlots { get; private set; }
    public static bool HasAdjustedSubButton;

    public static bool Zooming;
    public static bool CamouflageCommsEnabled;

    private static readonly Dictionary<byte, string> LastNameplateTexts = new();
    private static readonly StringBuilder RoleListBuilder = new();
    private static string? _lastRoleListText;
    private static float _lastRoleListUpdateTime;
    private const float RoleListUpdateInterval = 1f;

    private static void RefreshUIAnchors()
    {
        ResolutionManager.ResolutionChanged.Invoke(
            (float)Screen.width / Screen.height,
            Screen.width,
            Screen.height,
            Screen.fullScreen
        );

        foreach (var ap in Object.FindObjectsOfType<AspectPosition>())
            ap.AdjustPosition();
    }

    public static void AdjustCameraSize(float size)
    {
        if (!HudManager.InstanceExists)
        {
            return;
        }

        var instance = HudManager.Instance;
        Camera.main?.orthographicSize = size;

        instance.UICamera?.orthographicSize = size;

        if (size <= 3f)
        {
            Zooming = false;
            instance.ShadowQuad.gameObject.SetActive(!PlayerControl.LocalPlayer.Data.IsDead);
        }
        else
        {
            Zooming = true;
            instance.ShadowQuad.gameObject.SetActive(false);
        }

        ZoomButton.transform.Find("Inactive").GetComponent<SpriteRenderer>().sprite =
            Zooming ? TouAssets.ZoomPlus : TouAssets.ZoomMinus;
        ZoomButton.transform.Find("Active").GetComponent<SpriteRenderer>().sprite =
            Zooming ? TouAssets.ZoomPlusActive : TouAssets.ZoomMinusActive;

        RefreshUIAnchors();
    }

    public static void ButtonClickZoom()
    {
        if (MeetingHud.Instance || ExileController.Instance)
        {
            ZoomButton.SetActive(false);
            return;
        }

        AdjustCameraSize(!Zooming ? 12f : 3f);
    }

    public static void ScrollZoom(bool zoomOut = false, float mult = 1.25f)
    {
        if (MeetingHud.Instance || ExileController.Instance)
        {
            ZoomButton.SetActive(false);
            return;
        }

        var size = Camera.main!.orthographicSize;
        size = zoomOut ? size * mult : size / mult;
        size = Mathf.Clamp(size, 3, 15);
        if (Camera.main!.orthographicSize == size)
        {
            return;
        }

        AdjustCameraSize(size);
    }

    public static void ResetZoom()
    {
        ZoomButton.SetActive(false);
        AdjustCameraSize(3f);
    }

    public static void CheckForScrollZoom()
    {
        var scrollWheel = Input.GetAxis("Mouse ScrollWheel");
        var axisRaw = ConsoleJoystick.player.GetAxisRaw(55);

        if (scrollWheel == 0 && Input.touchCount < 3 && axisRaw == 0)
        {
            return;
        }
        if (Input.touchCount == 3)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            Vector2 touch0PrevPos = touch0.position - touch0.deltaPosition;
            Vector2 touch1PrevPos = touch1.position - touch1.deltaPosition;

            float prevTouchDeltaMag = (touch0PrevPos - touch1PrevPos).magnitude;
            float currentTouchDeltaMag = (touch0.position - touch1.position).magnitude;
            float deltaMagnitudeDiff = currentTouchDeltaMag - prevTouchDeltaMag;

            switch (deltaMagnitudeDiff)
            {
                case > 0:
                    {
                        ScrollZoom(false, 1.05f);
                        break;
                    }
                case < 0:
                    {
                        ScrollZoom(true, 1.05f);
                        break;
                    }
            }
        }

        if (scrollWheel > 0 || axisRaw > 0)
        {
            ScrollZoom();
        }
        else if (scrollWheel < 0 || axisRaw < 0)
        {
            ScrollZoom(true);
        }
    }

    public static void UpdateTeamChat()
    {
        TeamChatPatches.TeamChatManager.RegisterBuiltInChats();

        var availableChats = TeamChatPatches.TeamChatManager.GetAllAvailableChats();
        var isValid = MeetingHud.Instance && (availableChats.Count > 0 || TeamChatPatches.LocalPlayerDeadKnows);

        if (!TeamChatPatches.TeamChatButton)
        {
            return;
        }

        if (TeamChatPatches.TeamChatActive && !isValid && HudManager.Instance.Chat.IsOpenOrOpening)
        {
            TeamChatPatches.TeamChatActive = false;
            TeamChatPatches.CurrentChatIndex = -1;
            TeamChatPatches.UpdateChat();
        }

        TeamChatPatches.TeamChatButton.SetActive(isValid);
    }

    public static bool CommsSaboActive()
    {
        if (!TownOfUsMapOptions.IsCamoCommsOn())
        {
            return false;
        }

        var isActive = false;
        if (VanillaSystemCheckPatches.HudCommsSystem != null)
        {
            isActive = VanillaSystemCheckPatches.HudCommsSystem.IsActive;
        }
        else if (VanillaSystemCheckPatches.HqCommsSystem != null)
        {
            isActive = VanillaSystemCheckPatches.HqCommsSystem.IsActive;
        }

        return isActive;
    }

    public static string GetRoleForSlot(RoleListOption slotValue)
    {
        var newVal = (int)slotValue;
        var roleListText = StoredRoleBuckets;
        if (newVal >= 0 && newVal < roleListText.Count)
        {
            return roleListText[newVal];
        }

        return "<color=#696969>???</color>";
    }

    public static string GetRoleForSlot(int slotValue)
    {
        var roleListText = StoredRoleBuckets;
        if (slotValue >= 0 && slotValue < roleListText.Count)
        {
            return roleListText[slotValue];
        }

        return "<color=#696969>???</color>";
    }

    public static void UpdateRoleList(HudManager instance)
    {
        if (!LobbyBehaviour.Instance)
        {
            if (RoleList)
            {
                RoleList.SetActive(false);
            }

            LastNameplateTexts.Clear();
            return;
        }

        var roleAssignmentType = OptionGroupSingleton<RoleOptions>.Instance.CurrentRoleDistribution();

        if (CancelCountdownStart.SafeGameStartManager is { } gameStartManager)
        {
            var postDraftCountdown = GameStartPatch.PostDraftCountdownActive;
            if (gameStartManager.StartButton)
            {
                gameStartManager.StartButton.gameObject.SetActive(!postDraftCountdown);
            }

            if (CancelCountdownStart.CancelStartButton && AmongUsClient.Instance.AmHost)
            {
                CancelCountdownStart.CancelStartButton.gameObject.SetActive(
                    gameStartManager.startState is GameStartManager.StartingStates.Countdown &&
                    !postDraftCountdown);
                if (GameStartManager.Instance.StartButton)
                {
                    GameStartManager.Instance.StartButton.gameObject.SetActive(!CancelCountdownStart.CancelStartButton.gameObject.activeSelf);
                }
            }

            CancelCountdownStart.UpdateButtonText(gameStartManager);
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null)
            {
                continue;
            }

            var playerName = player.Data.PlayerName ?? "Unknown";

            var isHost = player.IsHost();
            var isTrackedSpectator = SpectatorRole.TrackedSpectators.Contains(player.GetBestPlayerDenomination());

            if (isHost || isTrackedSpectator)
            {
                var playerInfoSb = new StringBuilder("<size=80%>");

                if (isHost)
                {
                    playerInfoSb.Append(TownOfUsColors.Jester.ToTextColor());
                    playerInfoSb.Append(StoredHostLocale);
                    if (isTrackedSpectator)
                    {
                        playerInfoSb.Append(' ');
                    }
                }

                if (isTrackedSpectator)
                {
                    playerInfoSb.Append(Color.yellow.ToTextColor());
                    playerInfoSb.Append('(');
                    playerInfoSb.Append(StoredSpectatingLocale);
                    playerInfoSb.Append(")</color>");
                }

                if (isHost)
                {
                    playerInfoSb.Append("</color>");
                }
                playerInfoSb.Append("</size>\n");
                playerInfoSb.Append(playerName);

                playerName = playerInfoSb.ToString();
            }

            var playerColor = Color.white;

            if (!LastNameplateTexts.TryGetValue(player.PlayerId, out var lastText) || lastText != playerName)
            {
                player.cosmetics.nameText.text = playerName;
                player.cosmetics.nameText.color = playerColor;
                player.cosmetics.nameText.alignment = TextAlignmentOptions.Bottom;
                LastNameplateTexts[player.PlayerId] = playerName;
            }
        }

        if (!RoleList)
        {
            var pingTracker = Object.FindObjectOfType<PingTracker>(true);
            RoleList = Object.Instantiate(pingTracker.gameObject, instance.transform);
            RoleList.GetComponent<PingTracker>().Destroy();
            RoleList.name = "RoleListText";
            var pos = RoleList.gameObject.GetComponent<AspectPosition>();
            pos.Alignment = AspectPosition.EdgeAlignments.LeftTop;
            pos.DistanceFromEdge = new Vector3(0.43f, 0.1f, 1f);

            RoleListTextComp = RoleList.GetComponent<TextMeshPro>();
            RoleListTextComp.alignment = TextAlignmentOptions.TopLeft;
            RoleListTextComp.verticalAlignment = VerticalAlignmentOptions.Top;
            RoleListTextComp.fontSize = RoleListTextComp.fontSizeMin = RoleListTextComp.fontSizeMax = 3f;
            RoleListTextComp.text = string.Empty;
            _lastRoleListText = null;
            _lastRoleListUpdateTime = 0f;
            RoleList.SetActive(false);
            var hoverComp = instance.gameObject.GetComponent<RoleListHoverComponent>()
                         ?? instance.gameObject.AddComponent<RoleListHoverComponent>();
            hoverComp.TextTarget = RoleListTextComp;
        }
        else
        {
            if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek or TouGamemode.Other || roleAssignmentType is not RoleDistribution.RoleList && roleAssignmentType is not RoleDistribution.MinMaxList && roleAssignmentType is not RoleDistribution.Draft)
            {
                RoleList.SetActive(false);
                return;
            }

            if (!DraftSidebarManager.IsActive &&
                Time.time - _lastRoleListUpdateTime < RoleListUpdateInterval)
            {
                RoleList.SetActive(true);
                return;
            }

            _lastRoleListUpdateTime = Time.time;
            RoleListBuilder.Clear();
            RoleListBuilder.Append("<color=#FFD700>");
            var players = GameData.Instance.PlayerCount - SpectatorRole.TrackedSpectators.Count;

            var list = OptionGroupSingleton<RoleOptions>.Instance;
            var maxSlots = Math.Min(players, list.Slots.Count);
            DisplayedRoleListSlots = maxSlots;

            switch (roleAssignmentType)
            {
                case RoleDistribution.RoleList:
                    RoleListBuilder.Append(RoleListPrefixText);
                    RoleListBuilder.Append(StoredRoleList);
                    RoleListBuilder.Append(":</color>\n");
                    for (var i = 0; i < maxSlots; i++)
                    {
                        var slotValue = i >= list.Slots.Count
                            ? (RoleListOption)(-1)
                            : list.Slots[i];

                        RoleListBuilder.AppendLine(GetRoleForSlot(slotValue));
                    }

                    AppendExclusiveRoles(RoleListBuilder);
                    break;
                case RoleDistribution.MinMaxList:
                    RoleListBuilder.Append(StoredFactionList);
                    RoleListBuilder.Append(":</color>\n");
                    AppendMinMaxLine(list.MinNeutralBenign.Value, list.MaxNeutralBenign.Value, NeutralBenigns);
                    AppendMinMaxLine(list.MinNeutralEvil.Value, list.MaxNeutralEvil.Value, NeutralEvils);
                    AppendMinMaxLine(list.MinNeutralKiller.Value, list.MaxNeutralKiller.Value, NeutralKillers);
                    AppendMinMaxLine(list.MinNeutralOutlier.Value, list.MaxNeutralOutlier.Value, NeutralOutliers);
                    AppendExclusiveRoles(RoleListBuilder);
                    break;
                case RoleDistribution.Draft:
                    if (!DraftSidebarManager.IsActive)
                    {
                        var draftOpts = OptionGroupSingleton<RoleDraftRoleListOptions>.Instance;
                        var draftCrewOpts = OptionGroupSingleton<RoleDraftCrewOptions>.Instance;
                        var draftImpOpts = OptionGroupSingleton<RoleDraftImpOptions>.Instance;
                        var draftNeutOpts = OptionGroupSingleton<RoleDraftNeutOptions>.Instance;
                        RoleListBuilder.Append(StoredDraftTitle);
                        RoleListBuilder.Append(":</color>\n");
                        if (list.UseRoleListForPool)
                        {
                            for (var i = 0; i < maxSlots; i++)
                            {
                                var slotValue = i >= draftOpts.Slots.Count
                                                ? (RoleListOption)(-1)
                                                : draftOpts.Slots[i];

                                RoleListBuilder.AppendLine(GetRoleForSlot(slotValue));
                            }
                        }
                        else
                        {
                            var crewInvestigative = MiraLocaleManager.Get("CrewInvestigative.Colored");
                            var crewKilling = MiraLocaleManager.Get("CrewKilling.Colored");
                            var crewPower = MiraLocaleManager.Get("CrewPower.Colored");
                            var crewProtective = MiraLocaleManager.Get("CrewProtective.Colored");
                            var crewSupport = MiraLocaleManager.Get("CrewSupport.Colored");

                            var impConcealing = MiraLocaleManager.Get("ImpConcealing.Colored");
                            var impKilling = MiraLocaleManager.Get("ImpKilling.Colored");
                            var impPower = MiraLocaleManager.Get("ImpPower.Colored");
                            var impSupport = MiraLocaleManager.Get("ImpSupport.Colored");

                            var neutralBenign = MiraLocaleManager.Get("NeutralBenign.Colored");
                            var neutralEvil = MiraLocaleManager.Get("NeutralEvil.Colored");
                            var neutralKilling = MiraLocaleManager.Get("NeutralKilling.Colored");
                            var neutralOutlier = MiraLocaleManager.Get("NeutralOutlier.Colored");

                            var impostors = MiraLocaleManager.Get("TouOptionAltruistKillerEnumImpostors");
                            var neutrals = MiraLocaleManager.Get("TouOptionAltruistKillerEnumNeutrals");
                            var none = MiraLocaleManager.Get("DraftNone");

                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {crewInvestigative}: {draftCrewOpts.MaxCrewInvestigative.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {crewKilling}: {draftCrewOpts.MaxCrewKilling.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {crewPower}: {draftCrewOpts.MaxCrewPower.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {crewProtective}: {draftCrewOpts.MaxCrewProtective.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┗ {crewSupport}: {draftCrewOpts.MaxCrewSupport.Value} {StoredMaximum}");

                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"{TownOfUsColors.ImpSoft.ToTextColor()}{impostors}</color>: {draftImpOpts.MaxImpostors.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {impConcealing}: {draftImpOpts.MaxImpConcealing.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {impKilling}: {draftImpOpts.MaxImpKilling.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┣ {impPower}: {draftImpOpts.MaxImpPower.Value} {StoredMaximum}");
                            RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                $"┗ {impSupport}: {draftImpOpts.MaxImpSupport.Value} {StoredMaximum}");

                            if (draftNeutOpts.MaxNeutrals > 0)
                            {
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"{TownOfUsColors.Neutral.ToTextColor()}{neutrals}</color>: {draftNeutOpts.MaxNeutrals.Value} {StoredMaximum}");
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"┣ {neutralBenign}: {draftNeutOpts.MaxNeutBenign.Value} {StoredMaximum}");
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"┣ {neutralEvil}: {draftNeutOpts.MaxNeutEvil.Value} {StoredMaximum}");
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"┣ {neutralKilling}: {draftNeutOpts.MaxNeutKilling.Value} {StoredMaximum}");
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"┗ {neutralOutlier}: {draftNeutOpts.MaxNeutOutlier.Value} {StoredMaximum}");
                            }
                            else
                            {
                                RoleListBuilder.AppendLine(TownOfUsPlugin.Culture,
                                    $"{TownOfUsColors.Neutral.ToTextColor()}{neutrals}</color>: {none}");
                            }
                        }

                        AppendExclusiveRoles(RoleListBuilder);
                    }
                    else
                    {
                        DraftSidebarManager.DrawSidebar(RoleListTextComp);
                        RoleList.SetActive(true);
                        _lastRoleListText = null;
                        return;
                    }

                    break;
            }

            var roleListText = RoleListBuilder.ToString();
            if (!IsHoveringRoleList && _lastRoleListText != roleListText)
            {
                RoleListTextComp.text = roleListText;
                _lastRoleListText = roleListText;
            }

            RoleList.SetActive(true);
        }
    }

    private static void AppendMinMaxLine(float min, float max, string label)
    {
        RoleListBuilder.Append(label);
        RoleListBuilder.Append(": ");
        RoleListBuilder.Append(min);
        RoleListBuilder.Append(' ');
        RoleListBuilder.Append(StoredMinimum);
        RoleListBuilder.Append(", ");
        RoleListBuilder.Append(max);
        RoleListBuilder.Append(' ');
        RoleListBuilder.AppendLine(StoredMaximum);
    }

    private static void AppendExclusiveRoles(StringBuilder builder)
    {
        var groups = MiscUtils.GetExclusiveRoleGroups();
        if (groups.Count == 0)
        {
            return;
        }

        builder.Append("\n<color=#FFD700>");
        builder.Append(StoredExclusiveRoles);
        builder.Append(":</color>\n");
        var linkIndex = 0;
        foreach (var group in groups)
        {
            var names = new List<string>();
            foreach (var role in group)
            {
                names.Add(FormatExclusiveRole(role, ref linkIndex));
            }

            builder.AppendLine(string.Join("<color=#696969> / </color>", names));
        }
    }

    private static string FormatExclusiveRole(RoleBehaviour role, ref int linkIndex)
    {
        var name = $"{role.TeamColor.ToTextColor()}{role.GetRoleName()}</color>";
        var isVanilla = Enum.IsDefined(role.Role);
        if (!isVanilla && role is not IWikiDiscoverable && !SoftWikiEntries.RoleEntries.ContainsKey(role))
        {
            return name;
        }

        var linkId = isVanilla ? $"AmongUs.Roles.{role.Role}" : role.GetType().FullName;
        return $"<link=\"{linkId}:{linkIndex++}\">{name}</link>";
    }

    public static void CreateZoomButton(HudManager instance)
    {
        if (!ZoomButton && MiraHudHelper.UiTopRight && MiraHudHelper.ExtraUiTopRight)
        {
            ZoomButton = Object.Instantiate(instance.MapButton.gameObject, MiraHudHelper.ExtraUiTopRight.transform);
            ZoomButton.GetComponent<PassiveButton>().OnClick = new Button.ButtonClickedEvent();
            ZoomButton.GetComponent<PassiveButton>().OnClick.AddListener(new Action(ButtonClickZoom));
            ZoomButton.name = "ZoomButton";
            var inactive = ZoomButton.transform.Find("Inactive");
            inactive.GetComponent<SpriteRenderer>().sprite =
            TouAssets.ZoomMinus;
            inactive.localPosition = new Vector3(0, 0.021f, -0.1f);
            var active = ZoomButton.transform.Find("Active");
            active.GetComponent<SpriteRenderer>().sprite =
            TouAssets.ZoomMinusActive;
            active.localPosition = new Vector3(0, 0.021f, -0.1f);
            ZoomButton.GetComponentInChildren<AspectPosition>().Destroy();
            MiraApiSettings.SetUpButtonPositions();
        }
    }

    public static void UpdateSubmergedButtons(HudManager instance, IGhostRole ghost)
    {
        if (ModCompatibility.IsSubmerged())
        {
            if (!HasAdjustedSubButton && MiraHudHelper.SubmergedFloorButton && MiraHudHelper.ExtraUiTopRight)
            {
                PassiveButton buttonBehavior = MiraHudHelper.SubmergedFloorButton.GetComponent<PassiveButton>();
                buttonBehavior.OnClick.RemoveAllListeners();
                buttonBehavior.OnClick = new Button.ButtonClickedEvent();
                buttonBehavior.OnClick.AddListener(new Action(ChangeSubFloor));

                MiraApiSettings.SetUpButtonPositions();
                HasAdjustedSubButton = true;
            }
            if (MiraHudHelper.SubmergedFloorButton)
            {
                MiraHudHelper.SubmergedFloorButton.SetActive(!ghost.GhostActive);
            }
        }
    }

    private static void ChangeSubFloor()
    {
        ModCompatibility.ChangeFloor(PlayerControl.LocalPlayer.transform.position.y <= -5);
    }

    public static void CreateWikiButton(HudManager instance)
    {
        if (!WikiButton && MiraHudHelper.UiTopRight && MiraHudHelper.ExtraUiTopRight && MiraHudHelper.VanillaMatchInfoButton)
        {
            WikiButton = Object.Instantiate(instance.MapButton.gameObject, MiraHudHelper.ExtraUiTopRight.transform);
            WikiButton.name = "WikiButton";
            WikiButton.GetComponent<PassiveButton>().OnClick = new Button.ButtonClickedEvent();
            WikiButton.GetComponent<PassiveButton>().OnClick.AddListener((UnityAction)(() =>
            {
                if (Minigame.Instance)
                {
                    return;
                }

                IngameWikiMinigame.Create().Begin(null);
            }));

            var inactive = WikiButton.transform.Find("Inactive");
            inactive.GetComponent<SpriteRenderer>().sprite =
                TouAssets.WikiButton;
            inactive.localPosition = new Vector3(0, 0.021f, -0.1f);
            var active = WikiButton.transform.Find("Active");
            active.GetComponent<SpriteRenderer>().sprite =
                TouAssets.WikiButtonActive;
            active.localPosition = new Vector3(0, 0.021f, -0.1f);

            WikiButton.GetComponentInChildren<AspectPosition>().Destroy();
            OldVanillaWikiButton = MiraHudHelper.VanillaMatchInfoButton;
            MiraHudHelper.VanillaMatchInfoButton = null!;
            MiraApiSettings.SetUpButtonPositions();
        }

        if (WikiButton)
        {
            WikiButton.SetActive(!UseVanillaWiki && !ShouldBlockWikiMenu);
        }

        if (OldVanillaWikiButton)
        {
            OldVanillaWikiButton.SetActive(UseVanillaWiki && !ShouldBlockWikiMenu);
        }
    }

    public static bool CanZoom =>
        ((PlayerControl.LocalPlayer.DiedOtherRound() &&
          (PlayerControl.LocalPlayer.Data.Role is IGhostRole { Caught: true } ||
           PlayerControl.LocalPlayer.Data.Role is not IGhostRole)) ||
         (TutorialManager.InstanceExists &&
          LocalSettingsTabSingleton<TouLocalTabPractice>.Instance.ZoomingInPractice.Value) ||
         (GameStartManager.InstanceExists &&
          LocalSettingsTabSingleton<TouLocalTabPractice>.Instance.ZoomingInLobby.Value)) &&
        !(DraftManager.IsDraftActive || IsAnyMenuOpen);

    public static bool IsAnyMenuOpen =>
        HudManager.Instance.GameMenu.IsOpen ||
        HudManager.Instance.Chat.IsOpenOrOpening ||
        MeetingHud.Instance || Minigame.Instance ||
        PlayerCustomizationMenu.Instance ||
        FriendsListUI.Instance && FriendsListUI.Instance.IsOpen ||
        MatchInfoGuide.Instance && MatchInfoGuide.Instance.IsActive ||
        GameStartManager.InstanceExists &&
        (GameStartManager.Instance.RulesViewPanel &&
         GameStartManager.Instance.RulesViewPanel.active ||
         GameSettingMenu.Instance) ||
        AchievementsAPIHelper.HasOpenMenu();

    public static bool ShouldBlockWikiMenu =>
        !(Minigame.Instance is IngameWikiMinigame || !Minigame.Instance) ||
        PlayerCustomizationMenu.Instance ||
        GameSettingMenu.Instance ||
        AchievementsAPIHelper.HasOpenMenu();

    private static bool _registeredSoftModifiers;
    public static string StoredTasksText { get; private set; } = "Tasks";
    public static string StoredHostLocale { get; private set; } = "Host";
    public static string StoredSpectatingLocale { get; private set; } = "Spectator";
    public static string StoredRoleList { get; private set; } = "Set Role List";
    public static string StoredFactionList { get; private set; } = "Neutral Faction List";
    public static string StoredExclusiveRoles { get; private set; } = "Can't Spawn Together";
    public static string NeutralBenigns { get; private set; } = "Neutral Benigns";
    public static string NeutralEvils { get; private set; } = "Neutral Evils";
    public static string NeutralOutliers { get; private set; } = "Neutral Outliers";
    public static string NeutralKillers { get; private set; } = "Neutral Killers";
    public static string StoredMinimum { get; private set; } = "Min";
    public static string StoredMaximum { get; private set; } = "Max";
    public static string StoredDraftTitle { get; private set; } = "Draft Mode";
    public static readonly List<string> StoredRoleBuckets =
    [
        "CrewInvestigative",
        "CrewKilling",
        "CrewProtective",
        "CrewPower",
        "CrewSupport",

        "CommonCrew",
        "SpecialCrew",
        "RandomCrew",

        "NeutralBenign",
        "NeutralEvil",
        "NeutralKilling",
        "NeutralOutlier",

        "CommonNeutral",
        "SpecialNeutral",
        "WildcardNeutral",
        "RandomNeutral",

        "ImpConcealing",
        "ImpKilling",
        "ImpPower",
        "ImpSupport",

        "CommonImp",
        "SpecialImp",
        "RandomImp",

        "NonImp",
        "Any"
    ];

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPostfix]
    public static void HudManagerStartPatch(HudManager __instance)
    {
        __instance.gameObject.AddComponent<HudManagerHelper>();
        RoleNameStyle = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.RoleNameStyle.Value;
        UseVanillaWiki = LocalSettingsTabSingleton<TouLocalTabButtons>.Instance.UseVanillaRoleGuide.Value;
        PlayerNameProgress = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.DisplayPlayerProgress.Value;
        IconOnRoleName = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.ShowRoleIcons.Value;
        StoredHostLocale = TranslationController.Instance.GetString(StringNames.HostNounEmpty);
        StoredTasksText = TranslationController.Instance.GetString(StringNames.Tasks);
        StoredSpectatingLocale = MiraLocaleManager.Get("TownOfUsMira.Role.Spectator");
        StoredRoleList = MiraLocaleManager.Get("SetRoleList");
        StoredFactionList = MiraLocaleManager.Get("NeutralFactionList");
        StoredExclusiveRoles = MiraLocaleManager.Get("ExclusiveRolesList");
        StoredDraftTitle = MiraLocaleManager.Get("StoredDraftTitle");
        List<string> lists =
        [
            MiraLocaleManager.Get("NeutralBenigns"),
            MiraLocaleManager.Get("NeutralEvils"),
            MiraLocaleManager.Get("NeutralOutliers"),
            MiraLocaleManager.Get("NeutralKillers")
        ];
        List<string> listsNew = [];
        var neutKeyword = MiraLocaleManager.Get("MiraApi.RoleTeam.Neutral");
        foreach (var alignment in lists)
        {
            var text = alignment;
            if (text.Contains(neutKeyword))
            {
                text = text.Replace(neutKeyword, $"<color=#8A8A8A>{neutKeyword}</color>");
            }
            else if (alignment.Contains("Neutral"))
            {
                text = text.Replace("Neutral", "<color=#8A8A8A>Neutral</color>");
            }

            listsNew.Add(text);
        }

        NeutralBenigns = listsNew[0];
        NeutralEvils = listsNew[1];
        NeutralOutliers = listsNew[2];
        NeutralKillers = listsNew[3];
        StoredMinimum = MiraLocaleManager.Get("MinimumShort");
        StoredMaximum = MiraLocaleManager.Get("MaximumShort");
        StoredRoleBuckets.Clear();
        foreach (var bucket in RoleOptions.OptionStrings)
        {
            StoredRoleBuckets.Add(MiraLocaleManager.Get(bucket));
        }
        if (!_registeredSoftModifiers)
        {
            var modifiers = MiscUtils.AllModifiers.Where(x =>
                x.ParentMod != MiraPluginManager.GetPluginByGuid("auavengers.tou.mira") && x is GameModifier &&
                x is not IWikiDiscoverable).ToList();
            foreach (var modifier in modifiers)
            {
                SoftWikiEntries.RegisterModifierEntry(modifier);
                MiscUtils.AllOverallWikiModifiers = MiscUtils.AllOverallWikiModifiers.AddItem(modifier);
            }

            _registeredSoftModifiers = true;
        }

        TownOfUsColors.UseBasic = false;
        BucketTooltipData.AllRoles.Clear();
        foreach (var pair in TooltipAlignments)
        {
            var allRoles = MiscUtils.GetRegisteredRoles(pair.Value).ToList();
            BucketTooltipData.RoleEntry[] roleEntry = [];
            foreach (var role in allRoles)
            {
                if (role.Role is RoleTypes.CrewmateGhost or RoleTypes.ImpostorGhost ||
                    role.Role == (RoleTypes)RoleId.Get<NeutralGhostRole>())
                {
                    continue;
                }
                // Warning($"Adding: {role.GetRoleName()}, {role.Role}, {role.GetNamespace()}");
                roleEntry = roleEntry.AddToArray(new(role.GetRoleName(), role.Role, role.GetNamespace(false), role.TeamColor));
            }
            BucketTooltipData.AllRoles.Add(pair.Key, roleEntry);
        }

        TownOfUsColors.UseBasic = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance
            .UseCrewmateTeamColorToggle.Value;
    }

    internal static readonly Dictionary<RoleListOption, RoleAlignment> TooltipAlignments = new()
    {
        { RoleListOption.CrewInvest, RoleAlignment.CrewmateInvestigative },
        { RoleListOption.CrewKilling, RoleAlignment.CrewmateKilling },
        { RoleListOption.CrewProtective, RoleAlignment.CrewmateProtective },
        { RoleListOption.CrewPower, RoleAlignment.CrewmatePower },
        { RoleListOption.CrewSupport, RoleAlignment.CrewmateSupport },

        { RoleListOption.NeutBenign, RoleAlignment.NeutralBenign },
        { RoleListOption.NeutEvil, RoleAlignment.NeutralEvil },
        { RoleListOption.NeutKilling, RoleAlignment.NeutralKilling },
        { RoleListOption.NeutOutlier, RoleAlignment.NeutralOutlier },

        { RoleListOption.ImpConceal, RoleAlignment.ImpostorConcealing },
        { RoleListOption.ImpKilling, RoleAlignment.ImpostorKilling },
        { RoleListOption.ImpPower, RoleAlignment.ImpostorPower },
        { RoleListOption.ImpSupport, RoleAlignment.ImpostorSupport },
    };

    public static string GetNamespace(this RoleBehaviour role, bool useHyphens)
    {
        var text = role.GetType().FullName!;
        if (Enum.IsDefined(role.Role))
        {
            text = $"AmongUs.Roles.{role.Role}";
        }
        if (useHyphens)
        {
            text = text.Replace('.', '-');
        }

        return text;
    }

    public static string GetNamespace(this BaseModifier modifier, bool useHyphens)
    {
        var text = modifier.GetType().FullName!;
        if (useHyphens)
        {
            text = text.Replace('.', '-');
        }

        return text;
    }
}