using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TownOfUs.Networking;
using TownOfUs.Options;
using TownOfUs.Options.Maps;
using TownOfUs.Patches.PrefabChanging;
using TownOfUs.Roles.Other;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TownOfUs.Patches;

[HarmonyPatch]
internal static class CancelCountdownStart
{
    internal static PassiveButton CancelStartButton;
    private static bool _initialized;

    private static void CreateCancelButton(GameStartManager instance)
    {
        if (!instance.StartButton)
        {
            CancelStartButton = null!;
            Warning("[CancelCountdownStart] StartButton missing; cancel button not created.");
            return;
        }

        if (CancelStartButton && CancelStartButton.transform.parent == instance.transform)
            return;

        if (CancelStartButton)
            Object.Destroy(CancelStartButton.gameObject);

        CancelStartButton = Object.Instantiate(instance.StartButton, instance.StartButton.transform.parent);
        CancelStartButton.name = "CancelButton";

        var label = CancelStartButton.buttonText;
        label.gameObject.GetComponent<TextTranslatorTMP>()?.OnDestroy();
        label.text = "";

        var inactiveSprites = CancelStartButton.inactiveSprites;
        if (inactiveSprites)
        {
            var inactiveRenderer = inactiveSprites.GetComponent<SpriteRenderer>();
            if (inactiveRenderer)
                inactiveRenderer.color = new Color(0.8f, 0f, 0f, 1f);

            var shine = inactiveSprites.transform.Find("Shine");
            if (shine) shine.gameObject.SetActive(false);
        }

        var activeRenderer = CancelStartButton.activeSprites
            ? CancelStartButton.activeSprites.GetComponent<SpriteRenderer>()
            : null;
        if (activeRenderer)
            activeRenderer!.color = Color.red;

        CancelStartButton.activeTextColor = CancelStartButton.inactiveTextColor = Color.white;

        CancelStartButton.OnClick = new Button.ButtonClickedEvent();
        CancelStartButton.OnClick.AddListener((UnityAction)(() =>
        {
            if (instance.countDownTimer < 4f)
                instance.ResetStartState();
        }));
        CancelStartButton.gameObject.SetActive(false);
    }

    internal static GameStartManager? SafeGameStartManager =>
        GameStartManager.InstanceExists ? GameStartManager.Instance : null;

    internal static void HideStartButtons()
    {
        if (SafeGameStartManager is { } manager && manager && manager.StartButton)
            manager.StartButton.gameObject.SetActive(false);

        if (CancelStartButton)
            CancelStartButton.gameObject.SetActive(false);
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
    [HarmonyPostfix]
    public static void PostfixBeginGame(GameStartManager __instance)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        var dict = new Dictionary<byte, string>();
        byte i = 0;
        foreach (var name in SpectatorRole.TrackedSpectators)
            dict.Add(i++, name);
        Rpc<SetSpectatorListRpc>.Instance.Send(PlayerControl.LocalPlayer, dict);

        if (OptionGroupSingleton<HostSpecificOptions>.Instance.MultiplayerFreeplay.Value)
            ShowWarning("TouMultiplayerFreeplayWarning", "Warning: Multiplayer Freeplay is enabled. The game will not end automatically.");
        else if (OptionGroupSingleton<HostSpecificOptions>.Instance.NoGameEnd && TownOfUsPlugin.IsDevBuild)
            ShowWarning("TouNoGameEndWarning", "Warning: No Game End is enabled. The game will not end automatically.");

        var map = (ExpandedMapNames)GameOptionsManager.Instance.CurrentGameOptions.MapId;
        var defaultDoor = map switch
        {
            ExpandedMapNames.Skeld or ExpandedMapNames.Dleks => MapDoorType.Skeld,
            ExpandedMapNames.Polus => MapDoorType.Polus,
            ExpandedMapNames.Airship => MapDoorType.Airship,
            ExpandedMapNames.Fungle => MapDoorType.Fungle,
            ExpandedMapNames.Submerged => MapDoorType.Submerged,
            _ => MapDoorType.None
        };
        RpcSetRandomDoors(PlayerControl.LocalPlayer, (int)RandomDoorMapOptions.GetRandomDoorType(defaultDoor));
    }

    private static void ShowWarning(string key, string fallback)
        => Helpers.CreateAndShowNotification($"<color=#FF0000><b>{MiraLocaleManager.Get(key, fallback)}</b></color>", Color.red, new Vector3(0f, 1f, -20f)).AdjustNotification();

    [MethodRpc((uint)TownOfUsRpc.SetRandomDoors)]
    public static void RpcSetRandomDoors(PlayerControl player, int doorType)
    {
        if (!player.IsHost() || doorType == (int)MapDoorType.None) return;
        MapDoorPatches.RandomDoorType = (MapDoorType)doorType;
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
    [HarmonyPostfix]
    public static void PostfixStart(GameStartManager __instance)
    {
        DraftMode.GameStartPatch.PostDraftCountdownActive = false;
        __instance.MinPlayers = 1;
        CreateCancelButton(__instance);
        UpdateButtonText(__instance);
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPrefix]
    public static bool PrefixUpdate()
    {
        return IsInLobby();
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPostfix]
    public static void PostfixUpdate(GameStartManager __instance)
    {
        if (IsInLobby() && !_initialized) UpdateButtonText(__instance);
    }

    private static bool IsInLobby()
    {
        return LobbyBehaviour.Instance;
    }

    public static void UpdateButtonText(GameStartManager instance)
    {
        if (!instance || !instance.StartButton || !instance.StartButton.buttonText) return;

        var opts = OptionGroupSingleton<RoleOptions>.Instance;
        if (opts?.RoleAssignmentType == null) return;

        if (!_initialized)
        {
            opts.RoleAssignmentType.ChangedEvent += _ =>
            {
                if (SafeGameStartManager is { } manager)
                {
                    UpdateButtonText(manager);
                }
            };
            _initialized = true;
        }

        var isDraft = opts.CurrentRoleDistribution() is RoleDistribution.Draft;
        var newText = isDraft ? MiraLocaleManager.Get("TouStartDraftButton", "Start Draft") : "Start";

        var label = instance.StartButton.buttonText;
        if (label.text != newText)
        {
            label.text = newText;
            label.gameObject.GetComponent<TextTranslatorTMP>()?.OnDestroy();
        }
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.ResetStartState))]
    [HarmonyPrefix]
    public static void PrefixReset(GameStartManager __instance)
    {
        if (__instance.startState is GameStartManager.StartingStates.Countdown)
        {
            SoundManager.Instance.StopSound(__instance.gameStartSound);
            if (AmongUsClient.Instance.AmHost)
                GameManager.Instance.LogicOptions.SyncOptions();
        }
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.SetStartCounter))]
    [HarmonyPrefix]
    public static void PrefixCounter(GameStartManager __instance, sbyte sec)
    {
        if (sec == -1)
            SoundManager.Instance.StopSound(__instance.gameStartSound);
        else if (CancelStartButton)
            CancelStartButton.gameObject.SetActive(false);
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.ToggleButtonGlyphs))]
    [HarmonyPrefix]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarAnalyzer.CSharp",
        "S3400",
        Justification = "Harmony uses this return value to skip the native method.")]
    public static bool PrefixToggleButtonGlyphs()
    {
        return !DraftMode.GameStartPatch.ShipStartInProgress;
    }
}