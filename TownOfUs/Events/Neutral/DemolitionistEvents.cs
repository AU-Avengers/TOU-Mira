using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using TownOfUs.Patches;

namespace TownOfUs.Events.Neutral;

[RegisterEventContainer]
public static class DemolitionistEvents
{
    [RegisterEvent]
    public static void OnMeetingStart(StartMeetingEvent _)
    {
        DemolitionistSabotageState.StopForMeeting();
    }
}