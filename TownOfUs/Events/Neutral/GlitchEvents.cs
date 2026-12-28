using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Modifiers;
using TownOfUs.Achievements;
using TownOfUs.Modifiers.Game.Alliance;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Roles.Impostor;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Events.Neutral;

[RegisterEventContainer]
public static class GlitchEvents
{
    [RegisterEvent]
    public static void MiraButtonClickEventHandler(MiraButtonClickEvent @event)
    {
        var source = PlayerControl.LocalPlayer;
        var button = @event.Button;

        if (button == null || !button.CanClick())
        {
            return;
        }

        CheckForGlitchHacked(@event, source);
    }

    [RegisterEvent]
    public static void VanillaButtonClickEventHandler(VanillaButtonClickEvent @event)
    {
        var source = PlayerControl.LocalPlayer;
        var button = @event.Button;

        if (button == null)
        {
            return;
        }

        CheckForGlitchHacked(@event, source);
    }

    [RegisterEvent]
    public static void BeforeMurderEventHandler(BeforeMurderEvent @event)
    {
        var source = @event.Source;

        CheckForGlitchHacked(@event, source);
    }

    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        var source = @event.Source;
        var victim = @event.Target;
        if (source.AmOwner && source.Data.Role is GlitchRole && (victim.HasModifier<CrewpostorModifier>() ||
                                                                 victim.HasModifier<TraitorCacheModifier>() ||
                                                                 victim.GetRoleWhenAlive() is TraitorRole))
        {
            TouAchievements.WhiteHat.Unlock();
        }
    }

    private static void CheckForGlitchHacked(MiraCancelableEvent miraEvent, PlayerControl source)
    {
        if (MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        if (!source.HasModifier<GlitchHackedModifier>())
        {
            return;
        }

        miraEvent.Cancel();
        MiscUtils.LogInfo(TownOfUsEventHandlers.LogLevel.Error,
            $"{source.Data.PlayerName} was hacked, cancelling their interaction!");

        if (source.AmOwner)
        {
            GlitchRole.RpcTriggerGlitchHack(source, false);
        }
    }
}
