using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;
using TownOfUs.Achievements;
using TownOfUs.Buttons.Neutral;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Events.Neutral;

[RegisterEventContainer]
public static class JuggernautEvents
{
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        if (@event.Source is not { AmOwner: true, Data.Role: JuggernautRole juggernaut } || MeetingHud.Instance)
        {
            return;
        }

        juggernaut.KillCount++;
        var button = CustomButtonSingleton<JuggernautKillButton>.Instance;
        var totalCooldown = JuggernautKillButton.BaseCooldown;
        var newCooldown = button.Cooldown;
        var percent = newCooldown / totalCooldown;
        if (percent > 0.9f)
        {
            button.OverrideSprite(TouNeutAssets.JuggKillSprite);
        }
        else if (percent > 0.65f)
        {
            button.OverrideSprite(TouNeutAssets.JuggKillSprite2);
        }
        else if (percent > 0.25f)
        {
            button.OverrideSprite(TouNeutAssets.JuggKillSprite3);
        }
        else
        {
            button.OverrideSprite(TouNeutAssets.JuggKillSprite4);
        }
        button.ResetCooldownAndOrEffect();
        if (newCooldown == 0)
        {
            TouAchievements.Ballistic.Unlock();
        }
    }
}