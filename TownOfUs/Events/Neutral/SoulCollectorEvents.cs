using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using Reactor.Utilities;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;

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
                soulCollector.NumberOfSouls++;
            }
        }
        reaped.Do(x => x.RemoveSelf());
    }
}