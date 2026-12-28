using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Attributes;
using TMPro;
using TownOfUs.Events;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Game.Universal;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modifiers.Impostor.Venerer;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Options;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Patches;
using TownOfUs.Patches.ControlSystem;
using TownOfUs.Patches.Roles;
using TownOfUs.Roles;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using TownOfUs.Utilities.Appearances;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TownOfUs.Modules.Components;

[RegisterInIl2Cpp]
public sealed class HudManagerHelper(nint cppPtr) : MonoBehaviour(cppPtr)
{
    internal static Dictionary<int, string> PlatformAssociations = new();
    private static bool HasFetchedIcons;
    private static ZiplineBehaviour[] Ziplines = [];

    public static HudManagerHelper Instance { get; private set; }
    public float DeathTimer;
    public int CurrentRound { get; set; } = 1;
    public GameObject VentButtonDisabledSprite { get; set; }
    public GameObject SabotageButtonDisabledSprite { get; set; }
    public static void RefreshPlatformData()
    {
        PlatformAssociations.Clear();
        if (!HasFetchedIcons)
        {
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.BlankSprite,
                "Platform.Blank", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformEpic,
                "Platform.Epic", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformItch,
                "Platform.Itch", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformStarlight,
                "Platform.Starlight", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformSteam,
                "Platform.Steam", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformWindows,
                "Platform.Windows", 1.45f);
            TmpSpriteUtils.CreateSpriteAsset(TouAssets.PlatformUnknown,
                "Platform.Unknown", 1.45f);
            HasFetchedIcons = true;
        }

        foreach (var client in AmongUsClient.Instance.allClients)
        {
            var platform = client.PlatformData.Platform;
            var icon = platform switch
            {
                Platforms.StandaloneEpicPC => "<sprite name=\"Platform.Epic\">",
                Platforms.StandaloneItch => "<sprite name=\"Platform.Itch\">",
                Platforms.Android or (Platforms)112 => "<sprite name=\"Platform.Starlight\">",
                Platforms.StandaloneSteamPC => "<sprite name=\"Platform.Steam\">",
                Platforms.StandaloneWin10 or Platforms.Xbox => "<sprite name=\"Platform.Windows\">",
                _ => "<sprite name=\"Platform.Unknown\">"
            };
            PlatformAssociations.Add(client.Id, icon);
        }
    }

    public void Awake()
    {
        Instance = this;
    }

#pragma warning disable S2325
#pragma warning disable CA1822
    public void Start()
    {
        HudManagerPatches.HasAdjustedSubButton = false;
        foreach (var button in CustomButtonManager.Buttons)
        {
            try
            {
                if (button.Button == null)
                {
                    continue;
                }
                var pb = button.Button.GetComponent<PassiveButton>();
                pb.OnClick = new Button.ButtonClickedEvent();
                pb.OnClick.AddListener((UnityAction)(() =>
                {
                    // Invoke the generic button click event.
                    var genericEvent = new ExtendedMiraButtonClickEvent(button);
                    if (PlayerControl.LocalPlayer.TryGetModifier<IndirectAttackerModifier>(out var indirectMod))
                    {
                        Warning($"Has Attacker Modifier!");
                        genericEvent.IsIndirectInteraction = true;
                        genericEvent.IgnoreDefense = indirectMod.IgnoreShield;
                    }

                    if (ModCompatibility.ExposedEventHandlers.TryGetValue(typeof(ExtendedMiraButtonClickEvent),
                            out var handlers) && handlers != null && handlers.Count != 0)
                    {
                        foreach (var handler in handlers)
                        {
                            try
                            {
                                ((Action<ExtendedMiraButtonClickEvent>)handler.EventHandler).Invoke(genericEvent);
                            }
                            catch (Exception ex)
                            {
                                Error($"Error invoking event handler for {nameof(ExtendedMiraButtonClickEvent)}: {ex.ToString()}");
                            }
                        }
                    }
                    if (ModCompatibility.ExposedEventHandlers.TryGetValue(typeof(MiraButtonClickEvent),
                            out var otherHandlers) && otherHandlers != null && otherHandlers.Count != 0)
                    {
                        foreach (var handler in otherHandlers)
                        {
                            try
                            {
                                ((Action<MiraButtonClickEvent>)handler.EventHandler).Invoke(genericEvent);
                            }
                            catch (Exception ex)
                            {
                                Error($"Error invoking event handler for {nameof(MiraButtonClickEvent)}: {ex.ToString()}");
                            }
                        }
                    }
                    if (genericEvent.IsCancelled)
                    {
                        new MiraButtonCancelledEvent(button).InvokeEvent();
                    }

                    // Invoke the button click event for specific button.
                    var eventType = CustomButtonManager.EventTypes[button.GetType()];
                    var @event = (MiraCancelableEvent)Activator.CreateInstance(eventType, button, genericEvent)!;
                    var specificInvoked = @event.InvokeEvent(eventType);
                    if (@event.IsCancelled)
                    {
                        var cancelEventType = CustomButtonManager.CancelledEventTypes[button.GetType()];
                        var cancelEvent = (MiraEvent)Activator.CreateInstance(cancelEventType, button)!;
                        cancelEvent.InvokeEvent(cancelEventType);
                    }

                    if (specificInvoked)
                    {
                        if (!@event.IsCancelled)
                        {
                            button.ClickHandler();
                        }
                    }
                    else
                    {
                        if (!genericEvent.IsCancelled)
                        {
                            button.ClickHandler();
                        }
                    }
                }));
            }
            catch (Exception e)
            {
                Error($"Failed to create custom button {button.GetType().Name}: {e}");
            }
        }
        VentButtonDisabledSprite = HudManager.Instance.ImpostorVentButton.CreateDeathDisabledSprite();
        SabotageButtonDisabledSprite = HudManager.Instance.SabotageButton.CreateDeathDisabledSprite();
    }

    public static void TweakLocalGhostAppearance()
    {
        if (!PlayerControl.LocalPlayer.Data.IsDead)
        {
            return;
        }

        if (MeetingHud.Instance)
        {
            return;
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player.AmOwner)
            {
                continue;
            }

            if (!player.Data.IsDead)
            {
                continue;
            }

            switch (player.Data.Role)
            {
                case IGhostRole { Caught: false }:
                    continue;
            }

            var show = LocalSettingsTabSingleton<TouLocalTabPreferences>.Instance.DeadSeeGhostsToggle.Value;
            var bodyForms = player.gameObject.transform.GetChild(2).gameObject;

            foreach (var form in bodyForms.GetAllChildren())
            {
                if (form.activeSelf)
                {
                    form.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, show ? 1f : 0f);
                }
            }

            if (player.cosmetics.HasPetEquipped())
            {
                player.cosmetics.CurrentPet.Visible = show;
            }

            player.cosmetics.gameObject.SetActive(show);
            player.gameObject.transform.GetChild(4).gameObject.SetActive(show);
        }

        if (OptionGroupSingleton<SentryOptions>.Instance.DeployedCamerasVisibility is SentryDeployedCamerasVisibility.AfterMeeting)
        {
            foreach (var cameraPair in SentryRole.Cameras)
            {
                if (cameraPair.Key == null || cameraPair.Key.gameObject == null)
                {
                    continue;
                }

                cameraPair.Key.gameObject.SetActive(true);
                var spriteRenderer = cameraPair.Key.gameObject.GetComponent<SpriteRenderer>();
                spriteRenderer?.color = Color.white;
            }
        }
    }
    public void FixedUpdate()
    {
        if (!HudManager.InstanceExists || !PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data)
        {
            return;
        }

        var instance = HudManager.Instance;

        HudManagerPatches.CreateWikiButton(instance);
        HudManagerPatches.CreateZoomButton(instance);

        HudManagerPatches.UpdateRoleList(instance);
        HudManagerPatches.UpdateTeamChat();

        if (!PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data || !PlayerControl.LocalPlayer.Data.Role ||
            !ShipStatus.Instance ||
            (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started &&
             !TutorialManager.InstanceExists))
        {
            return;
        }

        TweakLocalGhostAppearance();
        UpdateCamouflageComms();
        UpdateRoleNameText();

        if (!TutorialManager.InstanceExists)
        {
            GameTimerPatch.UpdateGameTimer(instance);
        }
    }
    public void Update()
    {
        if (!HudManager.InstanceExists || !PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data)
        {
            return;
        }

        if (DeathTimer > 0)
        {
            DeathTimer -= Time.deltaTime;
        }

        var instance = HudManager.Instance;
        Bindings.UpdateKeybinds(instance);

        if (HudManagerPatches.CanZoom)
        {
            HudManagerPatches.CheckForScrollZoom();
        }
        if (!PlayerControl.LocalPlayer.Data.Role ||
            !ShipStatus.Instance ||
            (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started &&
             !TutorialManager.InstanceExists))
        {
            return;
        }

        var role = PlayerControl.LocalPlayer.Data.Role;
        var ghostRole = role as IGhostRole;
        PuppeteerOverlayPatch.RunPuppetOverlay();
        ParasiteOverlayPatch.RunOvertakeOverlay();
        ControlledPlayerInteractionPatches.UpdateControlledUseButton(instance);
        SentryCameraPortablePatch.ApplyPortableBlinkState();
        TimeLordPatches.RecordTimeLordSnapshot(instance);
        if (PlayerControl.LocalPlayer.Data.IsDead && ghostRole != null)
        {
            HudManagerPatches.UpdateSubmergedButtons(instance, ghostRole);
        }
    }
#pragma warning restore CA1822
#pragma warning restore S2325
    public static void UpdateCamouflageComms()
    {
        var isActive = HudManagerPatches.CommsSaboActive();
        if (PlayerControl.LocalPlayer.IsHysteria())
        {
            return;
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            var appearanceType = player.GetAppearanceType();
            if (isActive)
            {
                if (player.Data.Role is IGhostRole)
                {
                    continue;
                }

                if (appearanceType != TownOfUsAppearances.Swooper && appearanceType != TownOfUsAppearances.Camouflage)
                {
                    player.SetCamouflage();
                }
            }
            else
            {
                if (appearanceType == TownOfUsAppearances.Camouflage &&
                    !player.HasModifier<VenererCamouflageModifier>())
                {
                    player.SetCamouflage(false);
                }
            }
        }

        if (isActive)
        {
            HudManagerPatches.CamouflageCommsEnabled = true;

            foreach (var fakePlayer in FakePlayer.FakePlayers)
            {
                fakePlayer.Camo();
            }

            foreach (var fakePlayer in StonedPlayer.FakePlayers)
            {
                fakePlayer.Camo();
            }

            CamouflageZiplineHands();

            return;
        }

        if (HudManagerPatches.CamouflageCommsEnabled)
        {
            HudManagerPatches.CamouflageCommsEnabled = false;
            FakePlayer.FakePlayers.Do(x => x.UnCamo());
            StonedPlayer.FakePlayers.Do(x => x.UnCamo());
        }
    }

    private static void CamouflageZiplineHands()
    {
        if (MiscUtils.GetCurrentMap != ExpandedMapNames.Fungle)
        {
            return;
        }

        if (Ziplines.Length == 0 || !Ziplines[0])
        {
            Ziplines = UnityEngine.Object.FindObjectsOfType<ZiplineBehaviour>();
        }

        foreach (var zipline in Ziplines)
        {
            foreach (var entry in zipline.playerIdHands)
            {
                var player = MiscUtils.PlayerById(entry.Key);
                if (!entry.Value || !player || player.GetAppearanceType() != TownOfUsAppearances.Camouflage)
                {
                    continue;
                }

                foreach (var rend in entry.Value.GetComponentsInChildren<SpriteRenderer>())
                {
                    PlayerMaterial.SetColors(Color.grey, rend);
                }
            }
        }
    }

    public static string GetDiedR1ExtraNameTextForDisplayedIdentity(PlayerControl player, bool useDisguise)
    {
        if (useDisguise && player.TryGetModifier<DisguisedModifier>(out var disguise) && disguise.Target != null)
        {
            player = disguise.Target;
        }

        if (player.TryGetModifier<FirstRoundIndicator>(out var mod, x => x.Visible))
        {
            return mod.ExtraNameText;
        }

        return string.Empty;
    }

    public static bool HasSetMeetingColorText;
    public static void UpdateRoleNameText()
    {
        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var taskOpt = OptionGroupSingleton<PostmortemOptions>.Instance;

        var roleNameSize = HudManagerPatches.RoleIsSmall ? "80%" : "100%";
        var roleOnTop = HudManagerPatches.RoleOnTop;

        var colorPlayerNames = LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.ColorPlayerNameToggle.Value;
        var localDead = PlayerControl.LocalPlayer.HasDied();
        var localGhost = localDead && genOpt.TheDeadKnow;
        NameSight sightMode = OptionGroupSingleton<VanillaTweakOptions>.Instance.HideNamesOutOfSight;
        var hideApplicableCheck = OptionGroupSingleton<VanillaTweakOptions>.Instance.HidePlayerNamesValid.Value;
        var fullyHide = sightMode is NameSight.AlwaysHidden;
        var hideOutOfSight = sightMode is not NameSight.Basic && !localDead && HudManager.InstanceExists && HudManager.Instance.ShadowQuad.gameObject.active;
        var localImp = PlayerControl.LocalPlayer.IsImpostorAligned() &&
                       genOpt is
                       { ImpsKnowRoles.Value: true, FFAImpostorMode: false };
        var localVamp = PlayerControl.LocalPlayer.GetRoleWhenAlive() is VampireRole;
        var useMiraApiChecks =
            !localDead && (!PlayerControl.LocalPlayer.IsImpostorAligned() || !genOpt.FFAImpostorMode);

        if (MeetingHud.Instance)
        {
            foreach (var playerVA in MeetingHud.Instance.playerStates)
            {
                if (!playerVA.gameObject || !playerVA.gameObject.active)
                {
                    continue;
                }
                var player = MiscUtils.PlayerById(playerVA.PlayerId)!;
                if (!HasSetMeetingColorText)
                {
                    playerVA.ColorBlindName.transform.localPosition = new Vector3(-0.93f, -0.2f, -0.1f);
                }

                var curText = playerVA.NameText.text;
                if (!player || !player.Data || !player.Data.Role)
                {
                    var data = EndGamePatches.ContainedMeetingData.PlayerMeetingRecords.FirstOrDefault(x => x.PlayerId == playerVA.PlayerId);
                    if (data != null)
                    {
                        EndGamePatches.ContainedMeetingData.DisplayRecordData(
                            playerVA.NameText,
                            data,
                            LocalSettingsTabSingleton<TouLocalTabPlayers>.Instance.ColorPlayerNameToggle.Value,
                            PlayerControl.LocalPlayer.HasDied() && OptionGroupSingleton<GeneralOptions>.Instance.TheDeadKnow);
                    }
                    playerVA.NameText.fontSize = 2f;
                    playerVA.NameText.ForceMeshUpdate();
                    if (playerVA.NameText.m_lineNumber > 1)
                    {
                        playerVA.NameText.fontSize = 2f - playerVA.NameText.m_lineNumber * 0.075f;
                    }
                    continue;
                }

                if (player.Data?.Disconnected == true)
                {
                    EndGamePatches.ContainedMeetingData.AddPlayerData(player);
                    // don't wanna leak info!
                    continue;
                }

                var (playerColor, playerName) = GetRoleNameText(player, genOpt.FFAImpostorMode, taskOpt, roleNameSize, roleOnTop, colorPlayerNames, localDead, localGhost, localImp, localVamp, useMiraApiChecks, true);

                if (curText != playerName)
                {
                    playerVA.NameText.text = playerName;
                    playerVA.NameText.fontSize = 2f;
                    playerVA.NameText.ForceMeshUpdate();
                    if (playerVA.NameText.m_lineNumber > 1)
                    {
                        playerVA.NameText.fontSize = 2f - playerVA.NameText.m_lineNumber * 0.15f;
                    }
                }

                playerVA.NameText.color = playerColor;
            }

            HasSetMeetingColorText = true;
        }
        else
        {
            HasSetMeetingColorText = false;
            var isVisible = TutorialManager.InstanceExists || PlayerControl.LocalPlayer.DiedOtherRound();
            var controlledViewpoint = PlayerControl.LocalPlayer.Data.Role switch
            {
                PuppeteerRole puppeteerRole => puppeteerRole.Controlled,
                ParasiteRole parasiteRole => parasiteRole.Controlled,
                _ => null
            };

            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || !player.Data || !player.Data.Role)
                {
                    continue;
                }

                var (playerColor, playerName) = GetRoleNameText(player, genOpt.FFAImpostorMode, taskOpt, roleNameSize, roleOnTop, colorPlayerNames, localDead, localGhost, localImp, localVamp, useMiraApiChecks, false, isVisible);

                var ogPlayerName = player.GetAppearance().PlayerName ?? "Unknown";
                var isPlayerValidToToggle = !hideOutOfSight ||
                                            hideApplicableCheck is ValidNameTweak.Everyone ||
                                            hideApplicableCheck is ValidNameTweak.NonRevealed && !_couldSeeRole ||
                                            hideApplicableCheck is ValidNameTweak.JustPlayerNames &&
                                            playerName == ogPlayerName;
                if (hideOutOfSight && !player.AmOwner && isPlayerValidToToggle)
                {
                    if (fullyHide)
                    {
                        playerName = string.Empty;
                        player.cosmetics.colorBlindText.enabled = false;
                    }
                    else
                    {
                        var playerPosition = player.GetTruePosition();
                        var localPosition = PlayerControl.LocalPlayer.GetTruePosition();
                        var inVision = VentPatches.InVision(player);
                        var inSameRoom = MiscUtils.AreLocationsInSameRoom(localPosition, playerPosition);

                        if (controlledViewpoint != null)
                        {
                            var controlledPosition = controlledViewpoint.GetTruePosition();
                            inVision |= VentPatches.InVision(player, controlledViewpoint);
                            inSameRoom |= MiscUtils.AreLocationsInSameRoom(controlledPosition, playerPosition);
                        }

                        var visibleBySight = inVision || (sightMode is NameSight.RoomBased && inSameRoom);
                        if (!visibleBySight)
                        {
                            playerName = string.Empty;
                            player.cosmetics.colorBlindText.enabled = false;
                        }
                        else
                        {
                            player.cosmetics.colorBlindText.enabled = true;
                        }
                    }
                }
                else
                {
                    player.cosmetics.colorBlindText.enabled = true;
                }

                player.cosmetics.nameText.text = playerName;
                player.cosmetics.nameText.color = playerColor;

                player.cosmetics.nameText.alignment = TextAlignmentOptions.Bottom;
            }
        }

        if (HudManager.Instance.TaskPanel)
        {
            if (!TabTextTmp)
            {
                TabTextTmp = HudManager.Instance.TaskPanel.tab.transform.FindChild("TabText_TMP")
                    .GetComponent<TextMeshPro>();
            }

            if (TabTextTmp)
            {
                var newTabText = $"{HudManagerPatches.StoredTasksText} {PlayerControl.LocalPlayer.TaskInfo()}";
                if (TabTextTmp.text != newTabText)
                {
                    TabTextTmp.SetText(newTabText);
                }
            }
        }
    }
    public static TextMeshPro TabTextTmp;

    private static bool _couldSeeRole;
    internal static (Color PlayerColor, string PlayerName) GetRoleNameText(PlayerControl player, bool isImpFfa, PostmortemOptions taskOpt, string roleNameSize, bool roleOnTop, bool colorPlayerNames, bool localDead, bool localGhost, bool localImp, bool localVamp, bool useMiraApiChecks, bool inMeeting, bool isVisible = true, bool removeCod = false)
    {
        // End Shared of loop
        _couldSeeRole = false;
        if (!inMeeting && localGhost)
        {
            localGhost = isVisible;
        }

        var revealMods = player.GetModifiers<BaseRevealModifier>(x => x.Visible).ToList();

        var playerName = player.GetAppearance().PlayerName ?? "Unknown";
        var playerColor = Color.white;

        playerColor = playerColor.UpdateTargetColor(player);
        playerName = playerName.UpdateTargetSymbols(player, !isVisible);
        playerName = playerName.UpdateProtectionSymbols(player, !isVisible);
        playerName = playerName.UpdateAllianceSymbols(player, !isVisible);
        playerName = playerName.UpdateStatusSymbols(player, !isVisible);

        var localSleuth = SleuthModifier.SleuthVisibilityFlag(player);
        var role = player.Data.Role;
        if (localSleuth || role.Role is RoleTypes.ImpostorGhost or RoleTypes.CrewmateGhost ||
            role.Role == (RoleTypes)(RoleId.Get<NeutralGhostRole>()))
        {
            role = player.GetRoleWhenAlive();
        }
        var customRole = player.Data.Role as ICustomRole;
        var color = Color.white;

        var roleName = "";
        var topText = "";
        var bottomText = "";
        var playerIsImp = player.IsImpostorAligned();
        var impostorBuddy = localImp && playerIsImp;
        var vampBuddy = localVamp && role is VampireRole;
        var revealed = revealMods.Any(x => x.RevealRole);
        var localFairy = FairyRole.FairySeesRoleVisibilityFlag(player);
        if (player.AmOwner || vampBuddy || impostorBuddy || revealed || localGhost || localFairy || localSleuth || useMiraApiChecks && customRole != null && customRole.CanLocalPlayerSeeRole(player))
        {
            _couldSeeRole = true;
            if (!isImpFfa && playerIsImp && !OptionGroupSingleton<GeneralOptions>.Instance.ImpsKnowRoles && !player.AmOwner && !revealed && !localGhost && !localSleuth)
            {
                role = RoleManager.Instance.GetRole(RoleTypes.Impostor);
            }
            color = role.TeamColor;
            roleName = $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{role.GetRoleName()}</color></size>";

            if (role.Role is RoleTypes.GuardianAngel)
            {
                roleName = $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{TranslationController.Instance.GetString(StringNames.GuardianAngelRole)}</color></size>";
            }
            else if (role.Role is RoleTypes.SpiritGuide)
            {
                roleName = $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{TranslationController.Instance.GetString(StringNames.SpiritGuideRole)}</color></size>";
            }

            var revealedRole = revealMods.FirstOrDefault(x => x.RevealRole && x.ShownRole != null);
            if (revealedRole != null)
            {
                color = revealedRole.ShownRole!.TeamColor;
                roleName =
                    $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(revealedRole.ShownRole!, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{revealedRole.ShownRole!.GetRoleName()}</color></size>";
            }

            if (!player.HasModifier<VampireBittenModifier>() && role is VampireRole && (vampBuddy || localGhost))
            {
                roleName += $"<size={roleNameSize}><color=#FFFFFF> (<color=#A22929>OG</color>)</color></size>";
            }

            if (player.HasModifier<AmbassadorRetrainedModifier>() && (impostorBuddy || localGhost))
            {
                roleName += $"<size={roleNameSize}><color=#FFFFFF> (<color=#D63F42>Retrained</color>)</color></size>";
            }

            if (player.TryGetModifierOfType<ICachedRole>(out var cache, x => x.Visible) &&
                cache.CanDisplayForRole(role))
            {
                var cachedName = cache.CachedRoleName == "" ? MiscUtils.GetToggledRoleTmpIcon(cache.CachedRole, HudManagerPatches.IconOnRoleName) + cache.CachedRole.GetRoleName() : cache
                            .CachedRoleName;
                roleName = cache.ShowCurrentRoleFirst
                    ? $"<size={roleNameSize}>{MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{role.GetRoleName()}</color> ({cache.CachedRole.TeamColor.ToTextColor()}{cachedName}</color>)</size>"
                    : $"<size={roleNameSize}>{cache.CachedRole.TeamColor.ToTextColor()}{cachedName}</color> ({MiscUtils.GetToggledRoleTmpIcon(role, HudManagerPatches.IconOnRoleName)}{color.ToTextColor()}{role.GetRoleName()}</color>)</size>";
            }

            if (removeCod)
            {
                topText += "<cod>\n";
            }
            else if (localDead && isVisible &&
                     GameHistory.PlayerStats.TryGetValue(player.PlayerId, out var stats) &&
                     stats.PlayerState != StoredPlayerState.Alive)
            {
                topText +=
                    $"<size={(inMeeting ? 60 : 75)}%>『{Color.yellow.ToTextColor()}{stats.DeathString}</color>』</size>\n";
            }
        }
        else if (removeCod)
        {
            topText += "<cod>\n";
        }

        var revealedColorMod = revealMods.FirstOrDefault(x => x.NameColor != null);
        if (revealedColorMod != null)
        {
            playerColor = (Color)revealedColorMod.NameColor!;
            playerName = $"{playerColor.ToTextColor()}{playerName}</color>";
        }

        var addedRoleNameText = revealMods.FirstOrDefault(x => x.ExtraRoleText != string.Empty);
        if (addedRoleNameText != null)
        {
            roleName += $"<size={roleNameSize}>{addedRoleNameText.ExtraRoleText}</size>";
        }

        if (HudManagerPatches.PlayerNameProgress == ProgressTracking.Always ||
            HudManagerPatches.PlayerNameProgress == ProgressTracking.OnSelf && player.AmOwner ||
            HudManagerPatches.PlayerNameProgress == ProgressTracking.OnOthers && !player.AmOwner)
        {
            if (player.Data.Role is IProgressTally tally && tally.ProgressOnName(localDead, false, player.AmOwner, out var progress))
            {
                var placement = tally.TallyPlacement(false);
                if (HudManagerPatches.RoleIsSmall && placement == TallyLocation.Auto || placement == TallyLocation.RoleName)
                {
                    if (roleName != string.Empty)
                    {
                        roleName += " ";
                    }

                    roleName += $"<size={roleNameSize}>{progress}</size>";
                }
                else if (placement == TallyLocation.Auto || placement == TallyLocation.PlayerName)
                {
                    playerName += $" {progress}";
                }
                else if (placement == TallyLocation.BelowName)
                {
                    bottomText += $"\n{progress}";
                }
                else if (placement == TallyLocation.AboveName)
                {
                    topText += $"{progress}\n";
                }
            }
            else if ((player.AmOwner || (taskOpt.ShowTaskDead && isVisible && localDead)) &&
                             player.IsCrewmate())
            {
                if (HudManagerPatches.RoleIsSmall)
                {
                    if (roleName != string.Empty)
                    {
                        roleName += " ";
                    }

                    roleName += $"<size={roleNameSize}>{player.TaskInfo()}</size>";
                }
                else
                {
                    playerName += $" {player.TaskInfo()}";
                }
            }
        }

        if (inMeeting)
        {
            if (player.TryGetModifier<OracleConfessModifier>(out var confess, x => x.ConfessToAll))
            {
                var accuracy = OptionGroupSingleton<OracleOptions>.Instance.RevealAccuracyPercentage;
                var revealText = confess.RevealedFaction switch
                {
                    ModdedRoleTeams.Crewmate =>
                            $"\n<size=75%>{Palette.CrewmateBlue.ToTextColor()}({accuracy}% Crew) </color></size>",
                    ModdedRoleTeams.Custom =>
                            $"\n<size=75%>{TownOfUsColors.Neutral.ToTextColor()}({accuracy}% Neut) </color></size>",
                    ModdedRoleTeams.Impostor =>
                            $"\n<size=75%>{TownOfUsColors.ImpSoft.ToTextColor()}({accuracy}% Imp) </color></size>",
                    _ => string.Empty
                };

                bottomText += revealText;
            }
        }
        else
        {
            if (player.AmOwner && player.TryGetModifier<ScatterModifier>(out var scatter) && !player.HasDied())
            {
                roleName += $" - {scatter.GetDescription()}";
            }
        }

        var addedPlayerNameText = revealMods.FirstOrDefault(x =>
            x.ExtraNameText != string.Empty && x is not FirstRoundIndicator);
        if (addedPlayerNameText != null)
        {
            playerName += addedPlayerNameText.ExtraNameText;
        }

        var diedR1Text = GetDiedR1ExtraNameTextForDisplayedIdentity(player, true);
        if (!string.IsNullOrEmpty(diedR1Text))
        {
            bottomText += diedR1Text;
        }

        if (inMeeting)
        {
            if (HaunterRole.HaunterVisibilityFlag(player))
            {
                playerColor = TownOfUsColors.HaunterRevealed;
                color = TownOfUsColors.HaunterRevealed;
            }
        }
        else
        {
            if (player.AmOwner && player.Data.Role is IGhostRole { GhostActive: true })
            {
                playerColor = Color.clear;
            }
        }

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

        if (!string.IsNullOrEmpty(topText))
        {
            playerName = $"{topText}{playerName}";
        }
        if (!string.IsNullOrEmpty(bottomText))
        {
            playerName = $"{playerName}{bottomText}";
        }

        return (playerColor, playerName);
    }
}