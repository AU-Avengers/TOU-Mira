using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using TownOfUs.Events;
using TownOfUs.Interfaces;
using TownOfUs.Events.Impostor;
using TownOfUs.Events.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Game.Alliance;
using TownOfUs.Modifiers.Game.Crewmate;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.DraftMode;
using TownOfUs.Networking;
using TownOfUs.Patches.Options;
using TownOfUs.Roles;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Patches;

[HarmonyPatch]
public static class LobbyBehaviourPatches
{
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    [HarmonyPatch(typeof(TutorialManager), nameof(TutorialManager.Awake))]
    [HarmonyPostfix]
    [SuppressMessage("Critical Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Used to prevent lag.")]
    public static void LobbyStartPatch()
    {
        ProsecutorRole.HasProsecutedBefore = false;
        ParasiteEvents.NextKillFromParasite = false;
        LoverEvents.NextKillFromLovers = false;
        NoisemakerModifier.ActiveNoisemakerTriggers.Clear();
        CustomTouMurderRpcs.StoredKillAnimations = [];
        HaunterRole.ResetReveals();
        GameTimerPatch.ResetTimer();
        foreach (var role in GameHistory.AllRoles)
        {
            if (!role || role is not ITownOfUsRole touRole) //This code will shit absolute bricks if this is removed
            {
                continue;
            }

            try
            {
                touRole.LobbyStart();
            }
            catch (Exception e)
            {
                Error($"LobbyStart failed for role {role.GetType().Name}: {e}");
            }

            if (touRole is ITownOfUsLocalControlRole controlRole)
            {
                controlRole.State.ClearAll();
            }
        }

        foreach (var controlMod in ModifierUtils.GetActiveModifiers<TimedModifier>(x => x is IControlledModifier))
        {
            controlMod.RemoveSelf();
        }

        // Hacky fix, I know. - Atony
        foreach (var modifier in ModifierManager.Modifiers.OfType<TouBaseGameModifier>())
        {
            _ = modifier.Configuration.PopUpIconTmp;
        }

        TeamChatPatches.CleanUpChats();
        GameHistory.ClearAll();
        FakeChatHistory.ClearAll();
        TownOfUsEventHandlers.ResetRulesShownTracking();
        ScreenFlash.Clear();
        MeetingMenu.ClearAll();
        EgotistModifier.CooldownReduction = 0f;
        EgotistModifier.SpeedMultiplier = 1f;
        UpCommandRequests.Clear();

        // Clear Time Lord snapshot data to prevent stale positions from previous games
        TimeLordRewindSystem.Reset();
        MiraAPI.Utilities.Extensions.ClearGarbageCollector();
        FakePlayer.ClearAll();
        StonedPlayer.ClearAll(true);
        SoulCollectibleObject.ClearAll(true);
        if (TutorialManager.InstanceExists)
        {
            foreach (var mod in MiscUtils.AllBaseGameModifiers)
            {
                mod.BeforeModifierSpawns();
            }
        }
        else
        {
            HudManagerHelper.RefreshPlatformData();
        }
        if (!DraftManager.IsDraftActive) return;
        DraftManager.Reset(cancelledBeforeCompletion: true);
        DraftCancelButton.Hide();
        DraftShuffleButton.HideAndReset();
        DraftSidebarManager.Deactivate();

        // Force a collection now so the unavoidable startup allocation burst
        // pauses here instead of during the first movement.
        GC.Collect();
    }
}