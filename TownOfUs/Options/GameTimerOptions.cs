using MiraAPI.GameModes;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace TownOfUs.Options;

public sealed class GameTimerOptions : AbstractOptionGroup<ClassicMode>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Options.Groups.GameTimer");
    public override LoadableAsset<Sprite> Sprite => TouAssets.TimerImpSprite;
    public override bool ShowInMatchInfoGuide => GameTimerEnabled;
    public override uint GroupPriority => 5;

    [ModdedToggleOption("TouOptionGameTimerEnabled")]
    public bool GameTimerEnabled { get; set; } = false;

    public ModdedNumberOption PauseInMeetings { get; } =
        new("TouOptionGameTimerPauseInMeetings", 5f, 1f, 10f, 1f, MiraNumberSuffixes.None, "0")
        {
            Visible = () => OptionGroupSingleton<GameTimerOptions>.Instance.GameTimerEnabled
        };

    public ModdedEnumOption<GameTimerType> TimerEndOption { get; } =
        new("TouOptionGameTimerEndOption", GameTimerType.GameDraw, string.Empty, null,
        [
            "TouOptionGameTimerEndEnumImpostorWin",
            "TouOptionGameTimerEndEnumGameDraw"
        ])
        {
            Visible = () => OptionGroupSingleton<GameTimerOptions>.Instance.GameTimerEnabled
        };

    public ModdedNumberOption GameTimeLimit { get; } =
        new("TouOptionGameTimerTimeLimit", 15f, 1f, 30f, 0.5f, MiraNumberSuffixes.None, "0.0m")
        {
            Visible = () => OptionGroupSingleton<GameTimerOptions>.Instance.GameTimerEnabled
        };
}

public enum GameTimerType
{
    Impostors,
    GameDraw
}

public enum PauseInMeetingsType
{
    Below5Minutes,
    Below10Minutes,
    Always
}