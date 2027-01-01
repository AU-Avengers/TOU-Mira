using UnityEngine;

namespace TownOfUs.Assets;

public static class TouSymbols
{
    internal const string ShortPath = "TownOfUs.Resources.Symbols";

    public static LoadableAsset<Sprite> ArsonistDoused { get; } =
    new LoadableResourceAsset($"{ShortPath}.ArsonistDoused.png", TownOfUsPlugin.TouAssembly);

    public static readonly string ArsonistDousedText = MiscUtils.GetTmpIcon("TouMira.Symbol.ArsonistDoused");

    public static LoadableAsset<Sprite> BlackmailerBlackmailed { get; } =
        new LoadableResourceAsset($"{ShortPath}.BlackmailerBlackmailed.png", TownOfUsPlugin.TouAssembly);

    public static readonly string BlackmailerBlackmailedText = MiscUtils.GetTmpIcon("TouMira.Symbol.BlackmailerBlackmailed");

    public static LoadableAsset<Sprite> ClericBarrier { get; } =
        new LoadableResourceAsset($"{ShortPath}.ClericBarrier.png", TownOfUsPlugin.TouAssembly);

    public static readonly string ClericBarrierText = MiscUtils.GetTmpIcon("TouMira.Symbol.ClericBarrier");

    public static LoadableAsset<Sprite> DeputyCamped { get; } =
        new LoadableResourceAsset($"{ShortPath}.DeputyCamped.png", TownOfUsPlugin.TouAssembly);

    public static readonly string DeputyCampedText = MiscUtils.GetTmpIcon("TouMira.Symbol.DeputyCamped");

    public static LoadableAsset<Sprite> ExecutionerTarget { get; } =
        new LoadableResourceAsset($"{ShortPath}.ExecutionerTarget.png", TownOfUsPlugin.TouAssembly);

    public static readonly string ExecutionerTargetText = MiscUtils.GetTmpIcon("TouMira.Symbol.ExecutionerTarget");

    public static LoadableAsset<Sprite> FairyBestowed { get; } =
        new LoadableResourceAsset($"{ShortPath}.FairyBestowed.png", TownOfUsPlugin.TouAssembly);

    public static readonly string FairyBestowedText = MiscUtils.GetTmpIcon("TouMira.Symbol.FairyBestowed");

    public static LoadableAsset<Sprite> FairyTarget { get; } =
        new LoadableResourceAsset($"{ShortPath}.FairyTarget.png", TownOfUsPlugin.TouAssembly);

    public static readonly string FairyTargetText = MiscUtils.GetTmpIcon("TouMira.Symbol.FairyTarget");

    public static LoadableAsset<Sprite> GuardianAngelProtected { get; } =
        new LoadableResourceAsset($"{ShortPath}.GuardianAngelProtected.png", TownOfUsPlugin.TouAssembly);

    public static readonly string GuardianAngelProtectedText = MiscUtils.GetTmpIcon("TouMira.Symbol.GuardianAngelProtected");

    public static LoadableAsset<Sprite> HerbalistBarrier { get; } =
        new LoadableResourceAsset($"{ShortPath}.HerbalistBarrier.png", TownOfUsPlugin.TouAssembly);

    public static readonly string HerbalistBarrierText = MiscUtils.GetTmpIcon("TouMira.Symbol.HerbalistBarrier");

    public static LoadableAsset<Sprite> HunterCaught { get; } =
        new LoadableResourceAsset($"{ShortPath}.HunterCaught.png", TownOfUsPlugin.TouAssembly);

    public static readonly string HunterCaughtText = MiscUtils.GetTmpIcon("TouMira.Symbol.HunterCaught");

    public static LoadableAsset<Sprite> HunterStalked { get; } =
        new LoadableResourceAsset($"{ShortPath}.HunterStalked.png", TownOfUsPlugin.TouAssembly);

    public static readonly string HunterStalkedText = MiscUtils.GetTmpIcon("TouMira.Symbol.HunterStalked");

    public static LoadableAsset<Sprite> HypnotistHypno { get; } =
        new LoadableResourceAsset($"{ShortPath}.HypnotistHypno.png", TownOfUsPlugin.TouAssembly);

    public static readonly string HypnotistHypnoText = MiscUtils.GetTmpIcon("TouMira.Symbol.HypnotistHypno");

    public static LoadableAsset<Sprite> ImpostorControlled { get; } =
        new LoadableResourceAsset($"{ShortPath}.ImpostorControlled.png", TownOfUsPlugin.TouAssembly);

    public static readonly string ImpostorControlledText = MiscUtils.GetTmpIcon("TouMira.Symbol.ImpostorControlled");

    public static LoadableAsset<Sprite> InquisitorHeretic { get; } =
        new LoadableResourceAsset($"{ShortPath}.InquisitorHeretic.png", TownOfUsPlugin.TouAssembly);

    public static readonly string InquisitorHereticText = MiscUtils.GetTmpIcon("TouMira.Symbol.InquisitorHeretic");

    public static LoadableAsset<Sprite> JailorJailed { get; } =
        new LoadableResourceAsset($"{ShortPath}.JailorJailed.png", TownOfUsPlugin.TouAssembly);

    public static readonly string JailorJailedText = MiscUtils.GetTmpIcon("TouMira.Symbol.JailorJailed");

    public static LoadableAsset<Sprite> LookoutWatched { get; } =
        new LoadableResourceAsset($"{ShortPath}.LookoutWatched.png", TownOfUsPlugin.TouAssembly);

    public static readonly string LookoutWatchedText = MiscUtils.GetTmpIcon("TouMira.Symbol.LookoutWatched");

    public static LoadableAsset<Sprite> MedicShield { get; } =
        new LoadableResourceAsset($"{ShortPath}.MedicShield.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MedicShieldText = MiscUtils.GetTmpIcon("TouMira.Symbol.MedicShield");

    public static LoadableAsset<Sprite> MercenaryBadBribe { get; } =
        new LoadableResourceAsset($"{ShortPath}.MercenaryBadBribe.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MercenaryBadBribeText = MiscUtils.GetTmpIcon("TouMira.Symbol.MercenaryBadBribe");

    public static LoadableAsset<Sprite> MercenaryGoodBribe { get; } =
        new LoadableResourceAsset($"{ShortPath}.MercenaryGoodBribe.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MercenaryGoodBribeText = MiscUtils.GetTmpIcon("TouMira.Symbol.MercenaryGoodBribe");

    public static LoadableAsset<Sprite> MercenaryGuarded { get; } =
        new LoadableResourceAsset($"{ShortPath}.MercenaryGuarded.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MercenaryGuardedText = MiscUtils.GetTmpIcon("TouMira.Symbol.MercenaryGuarded");

    public static LoadableAsset<Sprite> MirrorcasterMagicMirror { get; } =
        new LoadableResourceAsset($"{ShortPath}.MirrorcasterMagicMirror.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MirrorcasterMagicMirrorText = MiscUtils.GetTmpIcon("TouMira.Symbol.MirrorcasterMagicMirror");

    public static LoadableAsset<Sprite> MonarchKnighted { get; } =
        new LoadableResourceAsset($"{ShortPath}.MonarchKnighted.png", TownOfUsPlugin.TouAssembly);

    public static readonly string MonarchKnightedText = MiscUtils.GetTmpIcon("TouMira.Symbol.MonarchKnighted");

    public static LoadableAsset<Sprite> OracleBlessed { get; } =
        new LoadableResourceAsset($"{ShortPath}.OracleBlessed.png", TownOfUsPlugin.TouAssembly);

    public static readonly string OracleBlessedText = MiscUtils.GetTmpIcon("TouMira.Symbol.OracleBlessed");

    public static LoadableAsset<Sprite> PlaguebearerInfected { get; } =
        new LoadableResourceAsset($"{ShortPath}.PlaguebearerInfected.png", TownOfUsPlugin.TouAssembly);

    public static readonly string PlaguebearerInfectedText = MiscUtils.GetTmpIcon("TouMira.Symbol.PlaguebearerInfected");

    public static LoadableAsset<Sprite> PoliticianCampaigned { get; } =
        new LoadableResourceAsset($"{ShortPath}.PoliticianCampaigned.png", TownOfUsPlugin.TouAssembly);

    public static readonly string PoliticianCampaignedText = MiscUtils.GetTmpIcon("TouMira.Symbol.PoliticianCampaigned");

    public static LoadableAsset<Sprite> SoulCollectorReaped { get; } =
        new LoadableResourceAsset($"{ShortPath}.SoulCollectorReaped.png", TownOfUsPlugin.TouAssembly);

    public static readonly string SoulCollectorReapedText = MiscUtils.GetTmpIcon("TouMira.Symbol.SoulCollectorReaped");

    public static LoadableAsset<Sprite> SpellslingerHexed { get; } =
        new LoadableResourceAsset($"{ShortPath}.SpellslingerHexed.png", TownOfUsPlugin.TouAssembly);

    public static readonly string SpellslingerHexedText = MiscUtils.GetTmpIcon("TouMira.Symbol.SpellslingerHexed");

    public static LoadableAsset<Sprite> WardenFortified { get; } =
        new LoadableResourceAsset($"{ShortPath}.WardenFortified.png", TownOfUsPlugin.TouAssembly);

    public static readonly string WardenFortifiedText = MiscUtils.GetTmpIcon("TouMira.Symbol.WardenFortified");

    public static void CreateTmpSymbol(this LoadableAsset<Sprite> sprite, string name, string source = "TouMira")
    {
        TmpSpriteUtils.CreateSpriteAsset(sprite,
            $"{source}.Symbol.{name}", 1.45f);
    }
    public static void InitAllSymbols()
    {
        ArsonistDoused.CreateTmpSymbol("ArsonistDoused");
        BlackmailerBlackmailed.CreateTmpSymbol("BlackmailerBlackmailed");
        ClericBarrier.CreateTmpSymbol("ClericBarrier");
        DeputyCamped.CreateTmpSymbol("DeputyCamped");
        ExecutionerTarget.CreateTmpSymbol("ExecutionerTarget");
        FairyBestowed.CreateTmpSymbol("FairyBestowed");
        FairyTarget.CreateTmpSymbol("FairyTarget");
        GuardianAngelProtected.CreateTmpSymbol("GuardianAngelProtected");
        HerbalistBarrier.CreateTmpSymbol("HerbalistBarrier");
        HunterCaught.CreateTmpSymbol("HunterCaught");
        HunterStalked.CreateTmpSymbol("HunterStalked");
        HypnotistHypno.CreateTmpSymbol("HypnotistHypno");
        ImpostorControlled.CreateTmpSymbol("ImpostorControlled");
        InquisitorHeretic.CreateTmpSymbol("InquisitorHeretic");
        JailorJailed.CreateTmpSymbol("JailorJailed");
        LookoutWatched.CreateTmpSymbol("LookoutWatched");
        MedicShield.CreateTmpSymbol("MedicShield");
        MercenaryBadBribe.CreateTmpSymbol("MercenaryBadBribe");
        MercenaryGoodBribe.CreateTmpSymbol("MercenaryGoodBribe");
        MercenaryGuarded.CreateTmpSymbol("MercenaryGuarded");
        MirrorcasterMagicMirror.CreateTmpSymbol("MirrorcasterMagicMirror");
        MonarchKnighted.CreateTmpSymbol("MonarchKnighted");
        OracleBlessed.CreateTmpSymbol("OracleBlessed");
        PlaguebearerInfected.CreateTmpSymbol("PlaguebearerInfected");
        PoliticianCampaigned.CreateTmpSymbol("PoliticianCampaigned");
        SoulCollectorReaped.CreateTmpSymbol("SoulCollectorReaped");
        SpellslingerHexed.CreateTmpSymbol("SpellslingerHexed");
        WardenFortified.CreateTmpSymbol("WardenFortified");
    }
}
