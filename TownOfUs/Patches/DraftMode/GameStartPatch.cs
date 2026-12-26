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

            if (!HasEnoughRoles(players.Count, out var missing))
            {
                __instance.ResetStartState();
                var msg = MiraLocaleManager.Get("TouDraftNotEnoughRoles", "Not enough roles enabled for Draft mode. Need at least {0} role slots, have {1}.")
                    .Replace("{0}", players.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    .Replace("{1}", (players.Count - missing).ToString(System.Globalization.CultureInfo.InvariantCulture));

                var notif = Helpers.CreateAndShowNotification($"<color=#FF5050><b>{msg}</b></color>", Color.red, new Vector3(0f, 1f, -20f));
                notif.AdjustNotification();
                __state = false;
                return false;
            }

            __state = false;
            __instance.ResetStartState();
            DraftEngine.Start(players);
            return false;
        }

        private static bool HasEnoughRoles(int playerCount, out int missing)
        {
            var pool = DraftRolePool.Build();
            if (pool.Count == 0)
            {
                missing = playerCount;
                return false;
            }

            var plan = DraftPlan.Create(playerCount, pool);
            var canComplete = plan.CanComplete([], pool);
            missing = canComplete ? 0 : playerCount;
            return canComplete;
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