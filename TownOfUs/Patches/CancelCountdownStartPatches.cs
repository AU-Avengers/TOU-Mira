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

        CancelStartButton = Object.Instantiate(instance.StartButton, instance.transform);
        CancelStartButton.name = "CancelButton";

        var label = CancelStartButton.buttonText;
        label.gameObject.GetComponent<TextTranslatorTMP>()?.OnDestroy();
        label.text = "";

        CancelStartButton.inactiveSprites.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0f, 0f, 1f);
        CancelStartButton.activeSprites.GetComponent<SpriteRenderer>().color = Color.red;

        var shine = CancelStartButton.inactiveSprites.transform.Find("Shine");
        if (shine) shine.gameObject.SetActive(false);

        CancelStartButton.activeTextColor = CancelStartButton.inactiveTextColor = Color.white;

        CancelStartButton.OnClick = new Button.ButtonClickedEvent();
        CancelStartButton.OnClick.AddListener((UnityAction)(() =>
        {
            if (instance.countDownTimer < 4f)
                instance.ResetStartState();
        }));
        CancelStartButton.gameObject.SetActive(false);
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
    [HarmonyPostfix]
    public static void PostfixBeginGame(GameStartManager __instance)
    {
        var opts = OptionGroupSingleton<RoleOptions>.Instance;
        if (opts.CurrentRoleDistribution() is RoleDistribution.Draft)
        {
            string recapText = opts.DraftRecap.Value switch
            {
                DraftRecapMode.Role => MiraLocaleManager.Get("TouDraftRecapModeRole", "Role"),
                DraftRecapMode.Faction => MiraLocaleManager.Get("TouDraftRecapModeFaction", "Faction"),
                DraftRecapMode.Alignment => MiraLocaleManager.Get("Alignment", "Alignment"),
                _ => string.Empty
            };

            string msg = opts.DraftRecap == DraftRecapMode.Nothing
                ? MiraLocaleManager.Get("TouDraftRecapDisabled", "No Draft recap will be displayed.")
                : MiraLocaleManager.Get("TouDraftRecapEnabled", "Draft Mode Recap will display <recap>.")
                    .Replace("<recap>", recapText);

            var notif = Helpers.CreateAndShowNotification($"<b>{msg}</b>", Color.white, new Vector3(0f, 1f, -20f), spr: TouAssets.IconDraftMode);
            notif.AdjustNotification();
        }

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
        __instance.MinPlayers = 1;
        CreateCancelButton(__instance);
        UpdateButtonText(__instance);
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPostfix]
    public static void PostfixUpdate(GameStartManager __instance)
    {
        if (!_initialized) UpdateButtonText(__instance);
    }

    public static void UpdateButtonText(GameStartManager instance)
    {
        if (!instance || !instance.StartButton || !instance.StartButton.buttonText) return;

        var opts = OptionGroupSingleton<RoleOptions>.Instance;
        if (opts?.RoleAssignmentType == null) return;

        if (!_initialized)
        {
            opts.RoleAssignmentType.ChangedEvent += _ => UpdateButtonText(GameStartManager.Instance);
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
}