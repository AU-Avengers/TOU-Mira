using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using TownOfUs.Achievements;
using TownOfUs.Modifiers.Impostor.Herbalist;
using TownOfUs.Options;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

[RegisterEventContainer]
public static class HerbalistEvents
{
    [RegisterEvent(-800)]
    public static void MiraButtonClickEventHandler(MiraButtonClickEvent @event)
    {
        var button = @event.Button as CustomActionButton<PlayerControl>;
        var target = button?.Target;

        if (target == null || button == null || !button.CanClick())
        {
            return;
        }

        CheckForClericBarrier(@event, target, PlayerControl.LocalPlayer);
    }

    [RegisterEvent(-800)]
    public static void MiraButtonCancelledEventHandler(MiraButtonCancelledEvent @event)
    {
        var source = PlayerControl.LocalPlayer;
        var button = @event.Button as CustomActionButton<PlayerControl>;
        var target = button?.Target;

        if (target && !target!.HasModifier<HerbalistProtectionModifier>())
        {
            return;
        }

        ResetButtonTimer(source, button);
    }

    [RegisterEvent(-800)]
    public static void BeforeMurderEventHandler(BeforeMurderEvent @event)
    {
        var source = @event.Source;
        var target = @event.Target;

        if (CheckForClericBarrier(@event, target, source))
        {
            ResetButtonTimer(source);
        }
    }

    [RegisterEvent(-800)]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        if (PlayerControl.LocalPlayer.Data.Role is not HerbalistRole)
        {
            return;
        }
        // All-Knowing: every living non-impostor other than the local player is exposed.
        var alive = PlayerControl.AllPlayerControls.ToArray()
            .Where(x => !x.AmOwner && !x.HasDied() && !x.Data.Disconnected).ToList();
        var nonImpOthers = alive.Count(x => !x.IsImpostorAligned());
        var unexposedNonImpOthers = alive.Count(x =>
            !x.IsImpostorAligned() && !x.HasModifier<HerbalistExposedModifier>());
        if (unexposedNonImpOthers == 0 && nonImpOthers >= 2)
        {
            TouAchievements.AllKnowing.Unlock();
        }
    }
    private static bool CheckForClericBarrier(MiraCancelableEvent @event, PlayerControl target,
        PlayerControl source)
    {
        if (MeetingHud.Instance || ExileController.Instance)
        {
            return false;
        }

        if (!target.TryGetModifier<HerbalistProtectionModifier>(out var protectMod,
                x => x.Herbalist.PlayerId != source.PlayerId) ||
            target.PlayerId == source.PlayerId ||
            @event is BeforeMurderEvent { IgnoreDefense: true } ||
            @event is ExtendedMiraButtonClickEvent { IgnoreDefense: true })
        {
            return false;
        }

        MiscUtils.LogInfo(TownOfUsEventHandlers.LogLevel.Error, $"{target.Data.PlayerName} has herbalist protection, stopping an interaction from {source.Data.PlayerName}!");
        @event.Cancel();

        var cleric = protectMod.Herbalist.GetRole<HerbalistRole>();

        if (cleric != null && (TutorialManager.InstanceExists || source.AmOwner))
        {
            HerbalistRole.RpcHerbalistBarrierAttacked(cleric.Player, source, target);
        }

        return true;
    }

    private static void ResetButtonTimer(PlayerControl source, CustomActionButton<PlayerControl>? button = null)
    {
        var reset = OptionGroupSingleton<GeneralOptions>.Instance.TempSaveCdReset;

        button?.SetTimer(reset);

        // Reset impostor kill cooldown if they attack a shielded player
        if (!source.AmOwner || !source.IsImpostor())
        {
            return;
        }

        source.SetKillTimer(reset);
    }
}