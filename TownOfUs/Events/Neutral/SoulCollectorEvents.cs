using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Buttons.Neutral;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Events.Neutral;

[RegisterEventContainer]
public static class SoulCollectorEvents
{
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        var target = @event.Target;

        if (!target.HasModifier<ReapedModifier>())
        {
            return;
        }
        var soulCollector = CustomRoleUtils.GetActiveRolesOfType<SoulCollectorRole>().FirstOrDefault();
        if (soulCollector == null)
        {
            return;
        }

        var body = @event.DeadBody;
        if (body == null)
        {
            return;
        }

        var comp = body.gameObject.AddComponent<SoulCollectibleBody>();
        comp.SetUpSoul(target);
        if (soulCollector.Player.AmOwner)
        {
            Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.SoulCollector));
        }
    }

    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent @event)
    {
        var reaped = ModifierUtils.GetActiveModifiers<ReapedModifier>(x => !x.Player.HasDied()).ToList();
        var soulCollector = CustomRoleUtils.GetActiveRolesOfType<SoulCollectorRole>().FirstOrDefault();
        if (soulCollector != null)
        {
            var opts = OptionGroupSingleton<SoulCollectorOptions>.Instance;

            if (reaped.Count >= opts.LivingReapsToGainPassiveSoul.Value)
            {
                soulCollector.AddSoul();
            }
        }
        reaped.Do(x => x.RemoveSelf());
    }

    [RegisterEvent]
    public static void EjectionEventHandler(EjectionEvent _)
    {
        var death = CustomRoleUtils.GetActiveRolesOfType<DeathRole>().FirstOrDefault();
        if (death != null && !death.Player.HasDied())
        {
            if (death.Player.AmOwner)
            {
                var notif1 = Helpers.CreateAndShowNotification(
                    MiraLocaleManager.Get("TownOfUsMira.Role.DeathVictoryMessageSelf").Replace("<role>", $"{TownOfUsColors.Death.ToTextColor()}{death.GetRoleName()}</color>"),
                    Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Death);

                notif1.AdjustNotification();
            }
            else
            {
                string message;
                LoadableAsset<Sprite> icon;

                if (OptionGroupSingleton<SoulCollectorOptions>.Instance.DeathAnonymizeWin)
                {
                    message = MiraLocaleManager.Get("TouNeutAnonymousVictoryMessage");
                    icon = TouRoleIcons.Neutral;
                }
                else
                {
                    message = MiraLocaleManager.Get("TownOfUsMira.Role.DeathVictoryMessage")
                        .Replace("<role>", $"{TownOfUsColors.Death.ToTextColor()}{death.GetRoleName()}</color>");
                    icon = TouRoleIcons.Death;
                }

                var notif1 = Helpers.CreateAndShowNotification(
                    message.Replace("<player>", death.Player.Data.PlayerName),
                    Color.white, new Vector3(0f, 1f, -20f), spr: icon);

                notif1.AdjustNotification();
            }
            var stats = GameHistory.PlayerStats[death.Player.PlayerId];
            stats.DeathString = MiraLocaleManager.Get("DiedToWinning");
            stats.RoundOfDeath = HudManagerHelper.Instance.CurrentRound;
            stats.DiedThisRound = false;
            stats.PlayerState = StoredPlayerState.Dead;
            stats.LockDeathInfo = true;

            new TouAbilityEvent(AbilityType.DeathWin, death.Player).InvokeEvent();

            death.Player.Exiled();
        }
    }

    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            return;
        }

        var death = CustomRoleUtils.GetActiveRolesOfType<DeathRole>().FirstOrDefault();
        var opts = OptionGroupSingleton<SoulCollectorOptions>.Instance;
        if (death != null && !death.Player.HasDied())
        {
            if (death.Player.AmOwner)
            {
                var notif1 = Helpers.CreateAndShowNotification(
                    $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.DeathWonSelf").Replace("<role>", $"{TownOfUsColors.Death.ToTextColor()}{death.GetRoleName()}</color>")}</b>",
                    Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Death);

                notif1.AdjustNotification();

                PlayerControl.LocalPlayer.DelayExile();

                if (opts.DeathWin is ScWinOptions.Drains)
                {
                    CustomButtonSingleton<ExeTormentButton>.Instance.SetActive(true, death);
                    GameHistory.RpcUpdateLocalDeathHandler(PlayerControl.LocalPlayer, PlayerControl.LocalPlayer,
                        "DiedToWinning", HudManagerHelper.Instance.CurrentRound, DeathHandlerOverride.SetTrue,
                        lockInfo: DeathHandlerOverride.SetTrue);
                    var notif2 = Helpers.CreateAndShowNotification(
                        $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.DeathDrainFeedback")}</b>",
                        Color.white, new Vector3(0f, 0.85f, -20f));
                    notif2.AdjustNotification();
                }
                else
                {
                    GameHistory.RpcUpdateLocalDeathHandler(PlayerControl.LocalPlayer, PlayerControl.LocalPlayer,
                        "DiedToWinning", HudManagerHelper.Instance.CurrentRound, DeathHandlerOverride.SetFalse,
                        lockInfo: DeathHandlerOverride.SetTrue);
                }
            }
            else
            {
                string message;
                LoadableAsset<Sprite> icon;

                if (opts.DeathAnonymizeWin)
                {
                    message = MiraLocaleManager.Get("TouNeutAnonymousVictoryMessage");
                    icon = TouRoleIcons.Neutral;
                }
                else
                {
                    message = MiraLocaleManager.Get("TownOfUsMira.Role.DeathVictoryMessage");
                    icon = TouRoleIcons.Death;
                }

                var notif1 = Helpers.CreateAndShowNotification(
                    message.Replace("<player>", death.Player.Data.PlayerName),
                    Color.white, new Vector3(0f, 1f, -20f), spr: icon);

                notif1.AdjustNotification();
            }
            var stats = GameHistory.PlayerStats[death.Player.PlayerId];
            stats.DeathString = MiraLocaleManager.Get("DiedToWinning");
            stats.RoundOfDeath = HudManagerHelper.Instance.CurrentRound;
            stats.DiedThisRound = false;
            stats.PlayerState = StoredPlayerState.Dead;
            stats.LockDeathInfo = true;

            new TouAbilityEvent(AbilityType.DeathWin, death.Player).InvokeEvent();

            death.Player.Exiled();
        }
    }
}