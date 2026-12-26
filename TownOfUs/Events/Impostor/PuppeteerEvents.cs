using MiraAPI.Events;
using TownOfUs.AnimationSystem.Events;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

[RegisterEventContainer]
public static class PuppeteerEvents
{
    [RegisterEvent]
    public static void BeforeKillAnim(BeforeKillAnimationEvent @event)
    {
        var killer = @event.Killer.Object;
        if (killer && killer.Data.Role is PuppeteerRole { Controlled: var controlled } && controlled != null)
        {
            Warning("Displaying puppet instead of real killer");
            @event.DisplayedKiller = controlled.Data;
        }
    }
}
