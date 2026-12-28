using Reactor.Utilities;
using UnityEngine;

namespace TownOfUs.Assets;

public static class TouAssets
{
    internal const string ShortPath = "TownOfUs.Resources";
    private const string CounterPath = "TownOfUs.Resources.AbilityCounters";
    private const string SubmergedPath = "TownOfUs.Resources.Submerged";
    private const string SettingIconPath = "TownOfUs.Resources.SettingIcons";
    private const string ElementIconPath = "TownOfUs.Resources.ElementIcons";
    private const string LocalTabsPath = "TownOfUs.Resources.LocalTabs";
    private static string BetaIdentifier => TownOfUsPlugin.IsDevBuild ? "Beta" : string.Empty;

    public static readonly AssetBundle MainBundle = AssetBundleManager.Load(TownOfUsPlugin.TouAssembly, "tou-assets");
    public static LoadableBundleSubAssetHolder MeetingAbilityHolder { get; } = new("MeetingAbilitySprites", MainBundle);
    public static LoadableBundleSubAssetHolder AbilityHolder { get; } = new("AbilitySprites", MainBundle);
    public static LoadableBundleSubAssetHolder RoleBannerHolder { get; } = new(["RoleBannerSprites1", "RoleBannerSprites2"], MainBundle);
    public static LoadableBundleSubAssetHolder UiSpriteHolder { get; } = new("UiSprites", MainBundle);

    public static LoadableAsset<Sprite> Banner => TownOfUsPlugin.LegacyMode.Value is LegacyVisuals.Disabled ? new LoadableResourceAsset($"{ShortPath}.Banner{BetaIdentifier}.png", TownOfUsPlugin.TouAssembly) : LegacyAssets.Banner;
    public static LoadableAsset<Sprite> BannerDark { get; } = new LoadableResourceAsset($"{ShortPath}.BannerDark.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> BarkeeperDrinkSpill { get; } =
        new LoadableResourceAsset($"{ShortPath}.BarkeeperDrinkSpill.png", TownOfUsPlugin.TouAssembly, 200f);

    public static LoadableAsset<Sprite> TouMiraIcon { get; } =
        new LoadableResourceAsset($"{ShortPath}.TouMiraIcon.png", TownOfUsPlugin.TouAssembly, 600);

    public static LoadableAsset<Sprite> FoolsMenuSprite(int value)
    {
        var sprite = FoolsNormal;
        switch (value)
        {
            case 1:
                sprite = FoolsHorse;
                break;
            case 2:
                sprite = FoolsLong;
                break;
            case 3:
                sprite = FoolsLongHorse;
                break;
        }

        return sprite;
    }

    public static LoadableAsset<Sprite> LegacyMenuSprite(LegacyVisuals value)
    {
        var sprite = LegacyDisabled;
        switch (value)
        {
            /*case LegacyVisuals.Players:
                sprite = LegacyPlayers;
                break;*/
            case LegacyVisuals.Art:
                sprite = LegacyArt;
                break;
                /*case LegacyVisuals.Full:
                    sprite = LegacyFull;
                    break;*/
        }

        return sprite;
    }
    public static LoadableAsset<Sprite> DleksBanner { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.DleksBanner.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> DleksText { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.DleksText.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> DleksTextAlt { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.DleksText.png", TownOfUsPlugin.TouAssembly, 155f);

    public static LoadableAsset<Sprite> DleksIcon { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.DleksIcon.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> LegacyDisabled { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.LegacyDisabled.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> LegacyPlayers { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.LegacyPlayers.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> LegacyArt { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.LegacyArt.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> LegacyFull { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.LegacyFull.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> FoolsNormal { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.Normal.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> FoolsHorse { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.Horse.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> FoolsLong { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.Long.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> FoolsLongHorse { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.LongHorse.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> DiscordServer { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.DiscordServer.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> SourceCode { get; } =
        new LoadableResourceAsset($"{ShortPath}.Menus.SourceCode.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> BlankSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.BlankSprite.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> RangeSprite { get; } = new LoadableResourceAsset($"{ShortPath}.Range.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> CircleSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.Circle.png", TownOfUsPlugin.TouAssembly, 512);

    public static LoadableAsset<Sprite> AuAvengersSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.AuAvengers.png", TownOfUsPlugin.TouAssembly, 290);

    public static LoadableAsset<Sprite> AuAvengersLogo { get; } =
        new LoadableResourceAsset($"{ShortPath}.AuAvengersLogo.png", TownOfUsPlugin.TouAssembly, 200);

    public static LoadableAsset<Sprite> AbilityCounterHerbsSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Herbs.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> AbilityCounterKillSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Kill.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> AbilityCounterPlayerSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Player.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> AbilityCounterVentSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Vent.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> AbilityCounterBodySprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Body.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> AbilityCounterClickSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.MouseClick.png", TownOfUsPlugin.TouAssembly, 120f);

    public static LoadableAsset<Sprite> AbilityCounterBasicSprite { get; } =
        new LoadableResourceAsset($"{CounterPath}.Basic.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> FirstRoundLockSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.RoundOneLock.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> RampageLockSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.RampageLock.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> RoleblockLockSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.RoleblockLock.png", TownOfUsPlugin.TouAssembly);

    public static readonly LoadableAsset<GameObject> RoleSelectionGame =
        new LoadableBundleAsset<GameObject>("SelectRoleGame", MainBundle);

    public static readonly LoadableAsset<GameObject> AltRoleSelectionGame =
        new LoadableBundleAsset<GameObject>("AmbassadorRoleGame", MainBundle);

    public static readonly LoadableAsset<GameObject> ConfirmMinigame =
        new LoadableBundleAsset<GameObject>("AmbassadorConfirmGame", MainBundle);

    public static LoadableAsset<GameObject> WikiPrefab { get; } =
        new LoadableBundleAsset<GameObject>("IngameWiki", MainBundle);

    public static LoadableAsset<GameObject> FirstRoundShield { get; } =
        new LoadableBundleAsset<GameObject>("FirstRoundShieldBubble", MainBundle);

    public static LoadableAsset<GameObject> ClericBarrier { get; } =
        new LoadableBundleAsset<GameObject>("ClericBarrier", MainBundle);

    public static LoadableAsset<GameObject> MedicShield { get; } =
        new LoadableBundleAsset<GameObject>("MedicShield", MainBundle);

    public static LoadableAsset<GameObject> MagicMirror { get; } =
        new LoadableBundleAsset<GameObject>("MagicMirror", MainBundle);

    public static LoadableAsset<GameObject> WraithRobe { get; } =
        new LoadableBundleAsset<GameObject>("WraithCosmetic", MainBundle);

    public static LoadableAsset<AnimationClip> WraithScareRobeAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("WraithScareRobeAnim", MainBundle);

    public static LoadableAsset<AnimationClip> WraithScareHandsAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("WraithScareHandsAnim", MainBundle);

    public static LoadableAsset<AnimationClip> WraithHandsAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("WraithHandsAnim", MainBundle);

    public static LoadableAsset<GameObject> ScReapRadius { get; } =
        new LoadableBundleAsset<GameObject>("ScReapRadius", MainBundle);

    public static LoadableAsset<GameObject> SoulCollectorReap { get; } =
        new LoadableBundleAsset<GameObject>("SoulCollectorReap", MainBundle);

    public static LoadableAsset<GameObject> SoulCollectorCollect { get; } =
        new LoadableBundleAsset<GameObject>("SoulCollectorCollect", MainBundle);

    public static LoadableAsset<GameObject> LooseSoul1 { get; } =
        new LoadableBundleAsset<GameObject>("LooseSoul1", MainBundle);

    public static LoadableAsset<GameObject> LooseSoul2 { get; } =
        new LoadableBundleAsset<GameObject>("LooseSoul2", MainBundle);

    public static LoadableAsset<Sprite> SoulCollectorPlayerSprite { get; } =
        new LoadableBundleAsset<Sprite>("SoulCollectorPlayer", MainBundle);

    public static LoadableAsset<Sprite> JailorPlayerSprite { get; } =
        new LoadableBundleAsset<Sprite>("JailorPlayer", MainBundle);

    public static LoadableAsset<Sprite> SpellslingerPlayerSprite { get; } =
        new LoadableBundleAsset<Sprite>("SpellslingerPlayer", MainBundle);

    public static LoadableAsset<Sprite> TrapperPlayerSprite { get; } =
        new LoadableBundleAsset<Sprite>("TrapperPlayer", MainBundle);

    public static LoadableAsset<Sprite> PlaguebearerPlayerSprite { get; } =
        new LoadableBundleAsset<Sprite>("PlaguebearerPlayer", MainBundle);

    public static LoadableAsset<GameObject> ParasiteOverlay { get; } =
        new LoadableBundleAsset<GameObject>("ParasiteOverlayObj", MainBundle);

    public static LoadableAsset<GameObject> WardenFort { get; } =
        new LoadableBundleAsset<GameObject>("WardenFort", MainBundle);

    public static LoadableAsset<GameObject> EclipsedPrefab { get; } =
        new LoadableBundleAsset<GameObject>("Eclipsed", MainBundle);

    public static LoadableAsset<GameObject> HexBombDeathPrefab { get; } =
        new LoadableBundleAsset<GameObject>("HexDeathAnimation", MainBundle);

    public static LoadableAsset<GameObject> AmbushPrefab { get; } =
        new LoadableBundleAsset<GameObject>("Ambush", MainBundle);

    public static LoadableAsset<GameObject> AmbushKillOverlayPrefab { get; } =
        new LoadableBundleAsset<GameObject>("AmbushKillOverlay", MainBundle);

    public static LoadableAsset<GameObject> EscapistMarkPrefab { get; } =
        new LoadableBundleAsset<GameObject>("EscapistMark", MainBundle);

    public static LoadableAsset<GameObject> VentExplodePrefab { get; } =
        new LoadableBundleAsset<GameObject>("MinerVentCreate", MainBundle);

    public static LoadableAsset<Sprite> MinerVentSprite { get; } =
        new LoadableBundleAsset<Sprite>("MinerVent", MainBundle);

    public static LoadableAsset<GameObject> MinerVentPrefab { get; } =
        new LoadableBundleAsset<GameObject>("MinerVent", MainBundle);

    public static LoadableAsset<GameObject> MeetingDeathPrefab { get; } =
        new LoadableBundleAsset<GameObject>("DeathAnimation", MainBundle);

    public static LoadableAsset<GameObject> MayorRevealPrefab { get; set; } =
        new LoadableBundleAsset<GameObject>("MayorReveal", MainBundle);

    public static LoadableAsset<GameObject> MayorPostRevealPrefab { get; set; } =
        new LoadableBundleAsset<GameObject>("MayorPostReveal", MainBundle);

    public static LoadableAsset<GameObject> MediumSpirit { get; } = new LoadableBundleAsset<GameObject>("MediumSpirit", MainBundle);

    public static LoadableAsset<RuntimeAnimatorController> WarlockKillButtonAnimator { get; } =
        new LoadableBundleAsset<RuntimeAnimatorController>("WarlockKillAnimator", MainBundle);

    public static LoadableAsset<AnimationClip> HeartbeatAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("HeartbeatAnim", MainBundle);

    public static LoadableAsset<AnimationClip> SentryCamOffAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("SentryCamOffAnimation", MainBundle);

    public static LoadableAsset<AnimationClip> SentryCamOnAnim { get; } =
        new LoadableBundleAsset<AnimationClip>("SentryCamOnAnimation", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathAnim1 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingShotFront", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathBloodAnim1 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingShotFrontBlood", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathAnim2 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingShotRight", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathBloodAnim2 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingShotRightBlood", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathAnim3 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingBody", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathBloodAnim3 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingBodyBlood", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathAnim4 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingLaserPlayer", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathBloodAnim4 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingLaserBlood", MainBundle);

    public static LoadableAsset<AnimationClip> MeetingDeathAnim5 { get; } =
        new LoadableBundleAsset<AnimationClip>("DeathMeetingMelt", MainBundle);

    public static LoadableAsset<GameObject> ScatterUI { get; } =
        new LoadableBundleAsset<GameObject>("ScatterUI", MainBundle);

    public static LoadableAsset<Sprite> MenuOption { get; } =
        new LoadableBundleAsset<Sprite>("MenuOption.png", MainBundle);

    public static LoadableAsset<Sprite> MenuOptionActive { get; } =
        new LoadableBundleAsset<Sprite>("MenuOptionActive.png", MainBundle);

    public static LoadableAsset<Sprite> WikiButton { get; } =
        new LoadableBundleSubAsset("WikiButton", UiSpriteHolder);

    public static LoadableAsset<Sprite> WikiButtonActive { get; } =
        new LoadableBundleSubAsset("WikiButtonActive", UiSpriteHolder);

    public static LoadableAsset<Sprite> ZoomPlus { get; } = new LoadableBundleSubAsset("Plus", UiSpriteHolder);
    public static LoadableAsset<Sprite> ZoomMinus { get; } = new LoadableBundleSubAsset("Minus", UiSpriteHolder);

    public static LoadableAsset<Sprite> ZoomPlusActive { get; } =
        new LoadableBundleSubAsset("PlusActive", UiSpriteHolder);

    public static LoadableAsset<Sprite> ZoomMinusActive { get; } =
        new LoadableBundleSubAsset("MinusActive", UiSpriteHolder);

    public static LoadableAsset<Sprite> TeamChatSwitch { get; } =
        new LoadableResourceAsset($"{ShortPath}.TeamChatSwitch.png", TownOfUsPlugin.TouAssembly, 105f);

    public static LoadableAsset<Sprite> BarryButtonSprite { get; } =
        new LoadableBundleSubAsset("BarryButton", AbilityHolder);

    public static LoadableAsset<Sprite> FreeplayRoleSprite { get; } =
        new LoadableBundleSubAsset("FreeplayRoleButton", AbilityHolder);

    public static LoadableAsset<Sprite> FreeplayResetSprite { get; } =
        new LoadableBundleSubAsset("FreeplayResetButton", AbilityHolder);

    public static LoadableAsset<Sprite> FreeplayModifierSprite { get; } =
        new LoadableBundleSubAsset("FreeplayModifierButton", AbilityHolder);

    public static LoadableAsset<Sprite> BroadcastSprite { get; } =
        new LoadableBundleSubAsset("BroadcastButton", AbilityHolder);

    public static LoadableAsset<Sprite> DisperseSprite { get; } =
        new LoadableBundleSubAsset("DisperseButton", AbilityHolder);

    public static LoadableAsset<Sprite> VitalsSprite { get; } =
        new LoadableBundleSubAsset("VitalsButton", AbilityHolder);

    public static LoadableAsset<Sprite> CameraSprite { get; } =
        new LoadableBundleSubAsset("CamButton", AbilityHolder);

    public static LoadableAsset<Sprite> AdminSprite { get; } =
        new LoadableBundleSubAsset("AdminButton", AbilityHolder);

    public static LoadableAsset<Sprite> OverclockSprite { get; } =
        new LoadableBundleSubAsset("OverclockerOverButton", AbilityHolder);

    public static LoadableAsset<Sprite> UnderclockSprite { get; } =
        new LoadableBundleSubAsset("OverclockerUnderButton", AbilityHolder);

    public static LoadableAsset<Sprite> KillSprite { get; } = new LoadableBundleSubAsset("KillButton", AbilityHolder);
    public static LoadableAsset<Sprite> VentSprite { get; } = new LoadableBundleSubAsset("VentButton", AbilityHolder);

    public static LoadableAsset<Sprite> HysteriaSprite { get; } =
        new LoadableBundleSubAsset("MassHysteriaSprite", AbilityHolder);

    public static LoadableAsset<Sprite> HysteriaCleanSprite { get; } = HysteriaSprite;

    public static LoadableAsset<Sprite> ProsecutorToggleSprite { get; } =
        new LoadableBundleSubAsset("ProsecutorToggleSprite", AbilityHolder);

    public static LoadableAsset<Sprite> ShootMeetingSprite { get; } =
        new LoadableBundleSubAsset("Shoot", MeetingAbilityHolder);
    public static LoadableAsset<Sprite> ToggleDisabledSprite { get; } = new LoadableResourceAsset($"{ShortPath}.ToggleDisabled.png", TownOfUsPlugin.TouAssembly);
    public static LoadableAsset<Sprite> ToggleEnabledSprite { get; } = new LoadableResourceAsset($"{ShortPath}.ToggleEnabled.png", TownOfUsPlugin.TouAssembly);
    public static LoadableAsset<Sprite> DeathDisabledSprite { get; } = new LoadableResourceAsset($"{ShortPath}.DeathDisabledSprite.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ProsecuteMeetingSprite { get; } =
        new LoadableResourceAsset($"{ShortPath}.ProsecuteSprite.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> BlackmailLetterSprite { get; } =
        new LoadableBundleAsset<Sprite>("BlackmailLetter", MainBundle);

    public static LoadableAsset<Sprite> BlackmailOverlaySprite { get; } =
        new LoadableBundleAsset<Sprite>("BlackmailOverlay", MainBundle);

    public static LoadableAsset<Sprite> FootprintSprite { get; } =
        new LoadableBundleAsset<Sprite>("Footprint", MainBundle);

    public static LoadableAsset<Sprite> SwapActive { get; } =
        new LoadableBundleSubAsset("SwapActive", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> SwapInactive { get; } =
        new LoadableBundleSubAsset("SwapDisabled", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> RevealButtonSprite { get; } =
        new LoadableBundleSubAsset("MayorRevealSprite", AbilityHolder);

    public static LoadableAsset<Sprite> RevealCleanSprite { get; } = RevealButtonSprite;

    public static LoadableAsset<Sprite> Guess { get; } = new LoadableBundleSubAsset("Guess", MeetingAbilityHolder);
    public static LoadableAsset<Sprite> InJailSprite { get; } = new LoadableBundleAsset<Sprite>("InJail", MainBundle);

    public static LoadableAsset<Sprite> JailCellSprite { get; } =
        new LoadableBundleAsset<Sprite>("JailCell", MainBundle);

    public static LoadableAsset<Sprite> ImitateSelectSprite { get; } =
        new LoadableBundleSubAsset("ImitateSelect", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> ImitateDeselectSprite { get; } =
        new LoadableBundleSubAsset("ImitateDeselect", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> ExecuteSprite { get; } =
        new LoadableBundleSubAsset("Execute", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> ExecuteCleanSprite { get; } = ExecuteSprite;

    public static LoadableAsset<Sprite> RetrainSprite { get; } =
        new LoadableBundleSubAsset("Retrain", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> RetrainCleanSprite { get; } = RetrainSprite;
    public static LoadableAsset<Sprite> Hacked { get; } = new LoadableBundleAsset<Sprite>("Hacked", MainBundle);

    public static LoadableAsset<Sprite> TribunalSprite { get; } =
        new LoadableBundleSubAsset("Tribunal", MeetingAbilityHolder);

    public static LoadableAsset<Sprite> TribunalClearSprite { get; } = TribunalSprite;

    public static LoadableAsset<Sprite> BarricadeVentSprite { get; } =
        new LoadableBundleAsset<Sprite>("BarricadeVent1.png", MainBundle);

    public static LoadableAsset<Sprite> BarricadeVentSprite2 { get; } =
        new LoadableBundleAsset<Sprite>("BarricadeVent2.png", MainBundle);

    public static LoadableAsset<Sprite> BarricadeVentSprite3 { get; } =
        new LoadableBundleAsset<Sprite>("BarricadeVent3.png", MainBundle);

    public static LoadableAsset<Sprite> BarricadeFungleSprite { get; } =
        new LoadableBundleAsset<Sprite>("BarricadePlant.png", MainBundle);

    public static LoadableAsset<Sprite> LighterSprite { get; } = new LoadableBundleAsset<Sprite>("Lighter", MainBundle);
    public static LoadableAsset<Sprite> DarkerSprite { get; } = new LoadableBundleAsset<Sprite>("Darker", MainBundle);

    public static LoadableAsset<Sprite> ArrowSprite
    {
        get
        {
            var sprite = ArrowBasicSprite;
            switch (LocalSettingsTabSingleton<TouLocalTabGameplay>.Instance.ArrowStyleEnum.Value)
            {
                case ArrowStyleType.DarkGlow:
                    sprite = ArrowDarkOutSprite;
                    break;
                case ArrowStyleType.ColorGlow:
                    sprite = ArrowLightOutSprite;
                    break;
                case ArrowStyleType.Legacy:
                    sprite = ArrowLegacySprite;
                    break;
            }

            return sprite;
        }
    }

    public static LoadableAsset<Sprite> ArrowBasicSprite { get; } =
        new LoadableBundleAsset<Sprite>("Arrow.png", MainBundle);

    public static LoadableAsset<Sprite> ArrowDarkOutSprite { get; } =
        new LoadableBundleAsset<Sprite>("ArrowDarkOut.png", MainBundle);

    public static LoadableAsset<Sprite> ArrowLightOutSprite { get; } =
        new LoadableBundleAsset<Sprite>("ArrowLightOut.png", MainBundle);

    public static LoadableAsset<Sprite> ArrowLegacySprite { get; } =
        new LoadableBundleAsset<Sprite>("ArrowLegacy", MainBundle);

    public static LoadableAsset<Sprite> CrimeSceneSprite { get; } =
        new LoadableBundleAsset<Sprite>("CrimeScene", MainBundle);

    public static LoadableAsset<Sprite> ScreenFlash { get; } =
        new LoadableBundleAsset<Sprite>("ScreenFlash", MainBundle);

    public static LoadableAsset<Sprite> KillBG { get; } = new LoadableBundleAsset<Sprite>("KillBackground", MainBundle);

    public static LoadableAsset<Sprite> ColorKillBg { get; } = new LoadableBundleAsset<Sprite>("KillBackgroundColor", MainBundle);

    public static LoadableAsset<Sprite> NeutKillBg { get; } = new LoadableBundleAsset<Sprite>("KillBackgroundNeut", MainBundle);

    public static LoadableAsset<Sprite> CrewKillBg { get; } = new LoadableBundleAsset<Sprite>("KillBackgroundCrew", MainBundle);

    public static LoadableAsset<Sprite> GhostwalkerVentSprite { get; } = new LoadableBundleSubAsset("GhostwalkerVentSprite", AbilityHolder);

    public static LoadableAsset<Sprite> VitalBgMissin { get; } =
        new LoadableResourceAsset($"{ShortPath}.VitalBgMissin.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> RetributionBG { get; } =
        new LoadableBundleAsset<Sprite>("RetributionBackground", MainBundle);

    public static LoadableAsset<Sprite> GameSummarySprite { get; } =
        new LoadableBundleAsset<Sprite>("GameSummaryButton", MainBundle);

    public static LoadableAsset<Sprite> MapVentSprite { get; } =
        new LoadableBundleAsset<Sprite>("MapVent.png", MainBundle);

    public static LoadableAsset<Sprite> MapBodySprite { get; } =
        new LoadableBundleAsset<Sprite>("MapBody.png", MainBundle);

    public static LoadableAsset<Sprite> WikiBgSprite { get; } = new LoadableBundleAsset<Sprite>("WikiBg", MainBundle);

    public static LoadableAsset<Sprite> TimerDrawSprite { get; } =
        new LoadableBundleAsset<Sprite>("TimerDraw", MainBundle);

    public static LoadableAsset<Sprite> TimerImpSprite { get; } =
        new LoadableBundleAsset<Sprite>("TimerImp", MainBundle);

    public static LoadableAsset<Sprite> TerminologySprite { get; } =
        new LoadableBundleAsset<Sprite>("Terminology", MainBundle);

    public static LoadableAsset<Sprite> ActionSprite { get; } =
        new LoadableBundleAsset<Sprite>("Action", MainBundle);

    public static LoadableAsset<Sprite> JailUnmute { get; } =
        new LoadableResourceAsset($"{ShortPath}.JailUnmute.png", TownOfUsPlugin.TouAssembly, 900f);

    public static LoadableAsset<Sprite> MayorPet { get; } =
        new LoadableResourceAsset($"{ShortPath}.MayorPet.png", TownOfUsPlugin.TouAssembly, 500f);

    public static LoadableAsset<Sprite> SubmergedFloorDown { get; } =
        new LoadableResourceAsset($"{SubmergedPath}.FloorDown.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> SubmergedFloorDownHover { get; } =
        new LoadableResourceAsset($"{SubmergedPath}.FloorDownHover.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> SubmergedFloorUp { get; } =
        new LoadableResourceAsset($"{SubmergedPath}.FloorUp.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> SubmergedFloorUpHover { get; } =
        new LoadableResourceAsset($"{SubmergedPath}.FloorUpHover.png", TownOfUsPlugin.TouAssembly);

    public static readonly LoadableAsset<GameObject> ProsecuteAnimation =
        new LoadableBundleAsset<GameObject>("ProsecuteAnimation", MainBundle);

    public static readonly LoadableAsset<Sprite> DeputyOutfit =
        new LoadableBundleAsset<Sprite>("DeputyOutfit", MainBundle);

    public static readonly LoadableAsset<GameObject> DeputyKillOverlayPrefab =
        new LoadableBundleAsset<GameObject>("DeputyKillOverlay", MainBundle);

    public static readonly LoadableAsset<AnimationClip> DeputyKillOutfitLoop =
        new LoadableBundleAsset<AnimationClip>("Deputy_Kill_Loop-Outfit_Anim", MainBundle);

    public static readonly LoadableAsset<Sprite> DeputyRevealBg =
        new LoadableBundleAsset<Sprite>("DeputyRevealBg", MainBundle);

    public static readonly LoadableAsset<GameObject> MedusaStonedPlayer =
        new LoadableBundleAsset<GameObject>("StonedPlayer", MainBundle);

    public static LoadableAsset<AnimationClip> MedusaStoneMove { get; } =
        new LoadableBundleAsset<AnimationClip>("MedusaStoneMoveAnim", MainBundle);

    public static LoadableAsset<AnimationClip> MesudaStoneCrack { get; } =
        new LoadableBundleAsset<AnimationClip>("MedusaStoneCrackAnim", MainBundle);

    public static LoadableAsset<AnimationClip> MesudaStoneVisor { get; } =
        new LoadableBundleAsset<AnimationClip>("MedusaStoneVisorAnim", MainBundle);

    public static LoadableAsset<AnimationClip> MesudaStoneShatter { get; } =
        new LoadableBundleAsset<AnimationClip>("MedusaStoneShatterAnim", MainBundle);

    public static LoadableAsset<Sprite> IconSkeld { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Skeld.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconMira { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Mira.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconPolus { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Polus.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconDleks { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Dleks.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconAirship { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Airship.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconFungle { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Fungle.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconLevelImposter { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.LevelImposter.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconSubmerged { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Submerged.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> IconTownOfPolus { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.TownOfPolus.png", TownOfUsPlugin.TouAssembly, 200f);

    public static LoadableAsset<Sprite> IconDraftMode { get; } =
        new LoadableResourceAsset($"{SettingIconPath}.Draft.png", TownOfUsPlugin.TouAssembly, 345f);

    public static LoadableAsset<Sprite> ChefProgressFedRainbow { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefFedRainbow.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressFedUncolored { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefFedUncolored.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressBodyFlash { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefBodyFlash.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressBodyGiant { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefBodyGiant.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressBodyMini { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefBodyMini.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressBodyNormal { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefBodyNormal.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> ChefProgressNone { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.ChefNone.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> MercBribeGood { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.BribeGood.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> MercBribeBad { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.BribeBad.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformEpic { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformEpic.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformItch { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformItch.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformStarlight { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformStarlight.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformSteam { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformSteam.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformWindows { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformWindows.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> PlatformUnknown { get; } =
        new LoadableResourceAsset($"{ElementIconPath}.PlatformUnknown.png", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<Sprite> LocalActions { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Actions.png", TownOfUsPlugin.TouAssembly, 175f);

    public static LoadableAsset<Sprite> LocalButtons { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Buttons.png", TownOfUsPlugin.TouAssembly, 175f);

    public static LoadableAsset<Sprite> LocalLobby { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Lobby.png", TownOfUsPlugin.TouAssembly, 175f);

    public static LoadableAsset<Sprite> LocalPlayers { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Players.png", TownOfUsPlugin.TouAssembly, 175f);

    public static LoadableAsset<Sprite> LocalPreferences { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Preferences.png", TownOfUsPlugin.TouAssembly, 175f);

    public static LoadableAsset<Sprite> LocalGameplay { get; } =
        new LoadableResourceAsset($"{LocalTabsPath}.Gameplay.png", TownOfUsPlugin.TouAssembly, 175f);

    public static void Initialize()
    {
        MeetingAbilityHolder.TryInit();
        AbilityHolder.TryInit();
        RoleBannerHolder.TryInit();
        UiSpriteHolder.TryInit();
        AuAvengersAnims.Initialize();
    }
}
