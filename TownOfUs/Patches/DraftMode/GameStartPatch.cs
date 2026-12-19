using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Modules.DraftMode;
using TownOfUs.Options;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Patches.DraftMode
{
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
    public static class GameStartPatch
    {
        internal static bool SkipIntercept;
        internal static bool PostDraftCountdownActive;
        internal static bool ShipStartInProgress;

        [HarmonyPrefix]
        public static bool Prefix(GameStartManager __instance, out bool __state)
        {
            __state = true;

            if (!AmongUsClient.Instance.AmHost)
            {
                return true;
            }

            if (SkipIntercept)
            {
                if (PostDraftCountdownActive)
                {
                    __state = false;
                    return false;
                }
                return true;
            }

            if (DraftManager.IsDraftActive)
            {
                __instance.ResetStartState();
                __state = false;
                return false;
            }

            var roleOpts = OptionGroupSingleton<RoleOptions>.Instance;
            if (roleOpts == null)
            {
                return true;
            }

            var distrib = roleOpts.CurrentRoleDistribution();
            if (distrib is not RoleDistribution.Draft)
            {
                return true;
            }

            var players = PlayerControl.AllPlayerControls
                .Where(p => p != null && !p.Data.Disconnected && !SpectatorRole.TrackedSpectators.Contains(p.GetBestPlayerDenomination()))
                .ToList();

            if (players.Count == 0)
            {
                return true;
            }

            __state = false;
            __instance.ResetStartState();
            if (!DraftEngine.TryStart(players))
            {
                var msg = MiraLocaleManager.Get("TouDraftInvalidPool",
                    "The enabled roles cannot fill all draft slots. Check the role list, role counts and exclusions.");
                var notif = Helpers.CreateAndShowNotification($"<color=#FF5050><b>{msg}</b></color>", Color.red, new Vector3(0f, 1f, -20f));
                notif.AdjustNotification();
            }

            return false;
        }

        [HarmonyPostfix]
        public static void Postfix(GameStartManager __instance, bool __state)
        {
            if (!__state)
            {
                return;
            }

            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();
        }
    }

    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CoBegin))]
    public static class DraftIntroCutsceneBeginPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();
        }
    }

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static class DraftShipStatusStartPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            GameStartPatch.ShipStartInProgress = true;
        }

        [HarmonyPostfix]
        public static void Postfix()
        {
            GameStartPatch.ShipStartInProgress = false;
            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();
        }
    }
}