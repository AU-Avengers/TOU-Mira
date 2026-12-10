using System.Collections;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Modifiers.Game.Assailant;
using TownOfUs.Modifiers.Game.Impostor;
using TownOfUs.Options.Modifiers.Impostor;
using UnityEngine;

namespace TownOfUs.Events.Modifiers;

[RegisterEventContainer]
public static class TelepathEvents
{
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        var source = @event.Source;
        var victim = @event.Target;
        Coroutines.Start(CoGetTelepathInfo(source, victim));
    }

    private static IEnumerator CoGetTelepathInfo(PlayerControl source, PlayerControl victim)
    {
        yield return new WaitForSeconds(0.2f);
        GetTelepathInfo(source, victim);
    }
    public static void GetTelepathInfo(PlayerControl source, PlayerControl victim)
    {
        if (PlayerControl.LocalPlayer.HasModifier<TelepathModifier>() && !source.AmOwner && !victim.AmOwner &&
            source.IsImpostorAligned())
        {
            var text = string.Empty;
            var flashAlpha = 0f;
            var options = OptionGroupSingleton<TelepathOptions>.Instance;
            if (MeetingHud.Instance &&
                source.TryGetModifier<AssassinModifier>(out var assassin) && assassin.LastAttemptedVictim)
            {
                if (source == victim && options.KnowFailedGuess)
                {
                    flashAlpha = 0.4f;
                    text = MiraLocaleManager.Get("TownOfUsMira.Modifier.TelepathFailedGuess")
                        .Replace("<player>", victim.Data.PlayerName)
                        .Replace("<target>", assassin.LastAttemptedVictim!.Data.PlayerName)
                        .Replace("<guess>", assassin.LastGuessedItem);
                    var notif1 = Helpers.CreateAndShowNotification($"<b>{text}</b>", Color.white,
                        new Vector3(0f, 1f, -20f),
                        spr: TouModifierIcons.Telepath);
                    notif1.AdjustNotification();
                }
                else if (source != victim && options.KnowCorrectGuess)
                {
                    flashAlpha = 0.05f;
                    text = MiraLocaleManager.Get("TownOfUsMira.Modifier.TelepathCorrectGuess")
                        .Replace("<player>", source.Data.PlayerName).Replace("<target>", victim.Data.PlayerName)
                        .Replace("<role>", assassin.LastGuessedItem);
                }
            }
            else if (!MeetingHud.Instance)
            {
                if (source != victim)
                {
                    flashAlpha = 0.05f;
                    text = MiraLocaleManager.Get("TownOfUsMira.Modifier.TelepathKill")
                        .Replace("<player>", source.Data.PlayerName);
                    if (options.KnowKillLocation)
                    {
                        victim.AddModifier<TelepathDeathNotifierModifier>(PlayerControl.LocalPlayer);
                    }
                }
                else if (options.KnowDeath)
                {
                    flashAlpha = 0.4f;
                    text = TownOfUsColors.ImpSoft.ToTextColor() +
                           MiraLocaleManager.Get("TownOfUsMira.Modifier.TelepathDeath")
                               .Replace("<player>", victim.Data.PlayerName) + "</color>";
                    if (options.KnowDeathLocation)
                    {
                        victim.AddModifier<TelepathDeathNotifierModifier>(PlayerControl.LocalPlayer);
                    }
                }
            }

            if (text != string.Empty)
            {
                Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.ImpSoft, alpha: flashAlpha));
                var notif1 = Helpers.CreateAndShowNotification($"<b>{text}</b>", Color.white, new Vector3(0f, 1f, -20f),
                    spr: TouModifierIcons.Telepath);
                notif1.AdjustNotification();
            }
        }
    }
}
