using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules.Components;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Events.Neutral;

[RegisterEventContainer]
public static class SoulCollectorEvents
{
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        if (!CustomRoleUtils.GetActiveRolesOfType<SoulCollectorRole>().Any() || !@event.Target.HasModifier<ReapedModifier>())
        {
            return;
        }

        var body = @event.DeadBody;
        if (body == null)
        {
            return;
        }

        body.gameObject.AddComponent<SoulCollectibleBody>();
    }
}