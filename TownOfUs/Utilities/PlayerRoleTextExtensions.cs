using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Game.Alliance;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modifiers.Impostor.Herbalist;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Options;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Utilities;

public static class PlayerRoleTextExtensions
{
    private static Func<GuardianAngelTargetModifier, bool> GuardianAngelPredicate { get; } =
        gaModifier => gaModifier.OwnerId == PlayerControl.LocalPlayer.PlayerId;

    private static Func<MercenaryGuardModifier, bool> MercenaryGuardPredicate { get; } =
        mercModifier => mercModifier.Mercenary.AmOwner;

    private static Func<MedicShieldModifier, bool> MedicShieldPredicate { get; } =
        msModifier => msModifier.AllMedics.Contains(PlayerControl.LocalPlayer);

    private static Func<OracleBlessedModifier, bool> OracleBlessPredicate { get; } =
        msModifier => msModifier.Oracle.AmOwner;

    private static Func<MagicMirrorModifier, bool> MagicMirrorPredicate { get; } =
        mmModifier => mmModifier.Mirrorcaster.AmOwner;

    private static Func<ClericBarrierModifier, bool> ClericBarrierPredicate { get; } =
        cbModifier => cbModifier.Cleric.AmOwner;

    private static Func<WardenFortifiedModifier, bool> WardenFortifiedPredicate { get; } =
        wfModifier => wfModifier.Warden.AmOwner;

    private static Func<PoliticianCampaignedModifier, bool> PoliticianCampaignedPredicate { get; } =
        pcModifier => pcModifier.Politician.AmOwner && pcModifier.Politician.IsCrewmate();
    private static Func<MercenaryBribedModifier, bool> MercenaryBribedPredicate { get; } =
        mbModifier => mbModifier.Mercenary.AmOwner;
    private static Func<ExecutionerTargetModifier, bool> ExecutionerTargetPredicate { get; } =
        etModifier => etModifier.OwnerId == PlayerControl.LocalPlayer.PlayerId;
    private static Func<HunterStalkedModifier, bool> HunterStalkedPredicate { get; } =
        hsModifier => hsModifier.Hunter.AmOwner;
    private static Func<DeputyCampedModifier, bool> DeputyCampedPredicate { get; } =
        depModifier => depModifier.Deputy.AmOwner;
    private static Func<LookoutWatchedModifier, bool> LookoutWatchedPredicate { get; } =
        loModifier => loModifier.Lookout.AmOwner;
    private static Func<JailedModifier, bool> JailorJailedPredicate { get; } =
        jlModifier => jlModifier.JailorId == PlayerControl.LocalPlayer.PlayerId;
    private static Func<ReapedModifier, bool> ScReapedPredicate { get; } =
        scModifier => scModifier.OwnerId == PlayerControl.LocalPlayer.PlayerId && (scModifier.WasCollected || !MeetingHud.Instance);
    private static Func<BaseRevealModifier, bool> RevealVisibleRolePredicate { get; } =
        revealModifier => revealModifier.Visible && revealModifier.RevealRole;

    private static Func<PlaguebearerInfectedModifier, bool> PbPredicate1 { get; } =
        pbModifier => pbModifier.PlagueBearerId == PlayerControl.LocalPlayer.PlayerId
                      && pbModifier.PlagueBearerId != pbModifier.Player.PlayerId;

    private static Func<PlaguebearerInfectedModifier, bool> PbPredicate2 { get; } =
        pbModifier => pbModifier.PlagueBearerId != pbModifier.Player.PlayerId;

    private static Func<ArsonistDousedModifier, bool> ArsonistDousedPredicate { get; } =
        adModifier => adModifier.ArsonistId == PlayerControl.LocalPlayer.PlayerId;

    private static Func<BlackmailedModifier, bool> BlackmailedPredicate { get; } =
        bmModifier => bmModifier.BlackMailerId == PlayerControl.LocalPlayer.PlayerId;

    private static Func<HypnotisedModifier, bool> HypnotisedPredicate { get; } =
        hModifier => hModifier.Hypnotist.AmOwner;

    private static Func<SpellslingerHexedModifier, bool> SpellslingerHexedPredicate { get; } =
        shModifier => shModifier.Spellslinger.AmOwner;

    private static Func<PuppeteerControlModifier, bool> PuppeteerControlledPredicate { get; } =
        shModifier => shModifier.Controller.AmOwner;

    private static Func<ParasiteInfectedModifier, bool> ParasiteOvertakenPredicate { get; } =
        shModifier => shModifier.Controller.AmOwner;

    private static Func<HerbalistProtectionModifier, bool> HerbalistBarrierPredicate { get; } =
        cbModifier => cbModifier.Herbalist.AmOwner;

    public static Color UpdateTargetColor(this Color color, PlayerControl player, bool hidden = false)
    {
        return color.UpdateTargetColor(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static Color UpdateTargetColor(this Color color, PlayerControl player, DataVisibility visibility)
    {
        if (player.HasModifier<EclipsalBlindModifier>() && PlayerControl.LocalPlayer.IsImpostor())
        {
            color = Color.black;
        }

        if (player.HasModifier<GrenadierFlashModifier>() && !player.IsImpostor() &&
            PlayerControl.LocalPlayer.IsImpostor())
        {
            color = Color.black;
        }

        if (player.HasModifier<SeerGoodRevealModifier>() && PlayerControl.LocalPlayer.IsRole<SeerRole>())
        {
            color = Color.green;
        }
        else if (player.HasModifier<SeerEvilRevealModifier>() && PlayerControl.LocalPlayer.IsRole<SeerRole>())
        {
            color = Color.red;
        }

        return color;
    }

    public static string UpdateAllSymbols(this string name, PlayerControl player, bool hidden = false)
    {
        return name.UpdateAllSymbols(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static string UpdateAllSymbols(this string name, PlayerControl player, DataVisibility visibility)
    {
        return name.UpdateTargetSymbols(player, visibility)
                   .UpdateProtectionSymbols(player, visibility)
                   .UpdateAllianceSymbols(player, visibility)
                   .UpdateStatusSymbols(player, visibility);
    }

    public static string UpdateTargetSymbols(this string name, PlayerControl player, bool hidden = false)
    {
        return name.UpdateTargetSymbols(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static string UpdateTargetSymbols(this string name, PlayerControl player, DataVisibility visibility)
    {
        var hidden = visibility == DataVisibility.Hidden;
        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var isDead = visibility is DataVisibility.Show ||
                     PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !hidden;

        if (player.HasModifier(MercenaryBribedPredicate) &&
            (PlayerControl.LocalPlayer.IsRole<MercenaryRole>() ||
             PlayerControl.LocalPlayer.GetRoleWhenAlive() is MercenaryRole))
        {
            name +=
                $" {(!player.HasDied() && MercenaryRole.CanWinWithBribedPlayer(player) ? TouSymbols.MercenaryGoodBribeText : TouSymbols.MercenaryBadBribeText)}";
        }

        if (player.HasModifier(PoliticianCampaignedPredicate) &&
            (PlayerControl.LocalPlayer.IsRole<PoliticianRole>() || PlayerControl.LocalPlayer.IsRole<MayorRole>()))
        {
            name += $" {TouSymbols.PoliticianCampaignedText}";
        }

        if ((player.HasModifier(ExecutionerTargetPredicate) &&
             PlayerControl.LocalPlayer.IsRole<ExecutionerRole>())
            || (player.HasModifier<ExecutionerTargetModifier>() && isDead))
        {
            name += $" {TouSymbols.ExecutionerTargetText}";
        }

        if (player.HasModifier<InquisitorHereticModifier>() && (visibility is DataVisibility.Show ||
                                                                PlayerControl.LocalPlayer.HasDied() &&
                                                                (PlayerControl.LocalPlayer.GetRoleWhenAlive() is
                                                                    InquisitorRole || genOpt.TheDeadKnow) && !hidden))
        {
            name += $" {TouSymbols.InquisitorHereticText}";
        }

        if (PlayerControl.LocalPlayer.Data.Role is HunterRole { CaughtPlayers: var caught })
        {
            if (caught.Contains(player))
            {
                name += $" {TouSymbols.HunterCaughtText}";
            }
            else if (player.HasModifier(HunterStalkedPredicate))
            {
                name += $" {TouSymbols.HunterStalkedText}";
            }
        }
        
        if (PlayerControl.LocalPlayer.Data.Role is DeputyRole &&
            player.HasModifier(DeputyCampedPredicate))
        {
            name += $" {TouSymbols.DeputyCampedText}";
        }

        if (PlayerControl.LocalPlayer.Data.Role is LookoutRole &&
            player.HasModifier(LookoutWatchedPredicate))
        {
            name += $" {TouSymbols.LookoutWatchedText}";
        }

        if (PlayerControl.LocalPlayer.Data.Role is JailorRole &&
            player.HasModifier(JailorJailedPredicate))
        {
            name += $" {TouSymbols.JailorJailedText}";
        }
        
        if (PlayerControl.LocalPlayer.Data.Role is SoulCollectorRole &&
            player.HasModifier(ScReapedPredicate))
        {
            name += $" {TouSymbols.SoulCollectorReapedText}";
        }


        return name;
    }

    public static string UpdateProtectionSymbols(this string name, PlayerControl player, bool hidden = false)
    {
        return name.UpdateProtectionSymbols(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static string UpdateProtectionSymbols(this string name, PlayerControl player, DataVisibility visibility)
    {
        var hidden = visibility == DataVisibility.Hidden;
        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var isDead = visibility is DataVisibility.Show || PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !hidden;

        if (player.Data != null && !player.Data.Disconnected &&
            ((player.HasModifier(GuardianAngelPredicate) &&
              PlayerControl.LocalPlayer.IsRole<FairyRole>())
             || (player.HasModifier<GuardianAngelTargetModifier>() &&
                 (isDead
                  || (player.AmOwner &&
                      OptionGroupSingleton<FairyOptions>.Instance.FairyTargetKnows)))))
        {
            name += (player.HasModifier<GuardianAngelProtectModifier>() &&
                     OptionGroupSingleton<FairyOptions>.Instance.ShowProtect is not ProtectOptions.Fairy)
                ? $" {TouSymbols.FairyBestowedText}"
                : $" {TouSymbols.FairyTargetText}";
        }

        if ((player.HasModifier(MedicShieldPredicate) &&
             PlayerControl.LocalPlayer.IsRole<MedicRole>())
            || (player.HasModifier<MedicShieldModifier>() &&
                (isDead
                 || (player.AmOwner && player.HasModifier<MedicShieldModifier>(med => med.VisibleSymbol)))))
        {
            name += $" {TouSymbols.MedicShieldText}";
        }

        if ((player.HasModifier(OracleBlessPredicate) &&
             PlayerControl.LocalPlayer.IsRole<OracleRole>())
            || (player.HasModifier<OracleBlessedModifier>() &&
                isDead))
        {
            name += $" {TouSymbols.OracleBlessedText}";
        }

        if ((player.HasModifier(MercenaryGuardPredicate) &&
             PlayerControl.LocalPlayer.IsRole<MercenaryRole>())
            || (player.HasModifier<MercenaryGuardModifier>() && isDead))
        {
            name += $" {TouSymbols.MercenaryGuardedText}";
        }

        if ((player.HasModifier(MagicMirrorPredicate) &&
             PlayerControl.LocalPlayer.IsRole<MirrorcasterRole>())
            || (player.HasModifier<MagicMirrorModifier>() &&
                (isDead
                 || (player.AmOwner && player.HasModifier<MagicMirrorModifier>(mm => mm.VisibleSymbol)))))
        {
            name += $" {TouSymbols.MirrorcasterMagicMirrorText}";
        }

        if ((player.HasModifier(ClericBarrierPredicate) &&
             PlayerControl.LocalPlayer.IsRole<ClericRole>())
            || (player.HasModifier<ClericBarrierModifier>() &&
                (isDead
                 || (player.AmOwner && player.HasModifier<ClericBarrierModifier>(cleric => cleric.VisibleSymbol)))))
        {
            name += $" {TouSymbols.ClericBarrierText}";
        }

        if ((player.HasModifier(HerbalistBarrierPredicate) &&
             PlayerControl.LocalPlayer.IsRole<HerbalistRole>())
            || (player.HasModifier<HerbalistProtectionModifier>() &&
                (isDead
                 || (player.AmOwner && player.HasModifier<HerbalistProtectionModifier>(herbalist => herbalist.VisibleSymbol)))))
        {
            name += $" {(isDead || PlayerControl.LocalPlayer.IsImpostorAligned() ? TouSymbols.HerbalistBarrierText : TouSymbols.ClericBarrierText)}";
        }

        if ((player.HasModifier(WardenFortifiedPredicate) &&
             PlayerControl.LocalPlayer.IsRole<WardenRole>())
            || (player.HasModifier<WardenFortifiedModifier>() &&
                (isDead
                 || (player.AmOwner && player.HasModifier<WardenFortifiedModifier>(warden => warden.VisibleSymbol)))))
        {
            name += $" {TouSymbols.WardenFortifiedText}";
        }

        if (player.protectedByGuardianId != -1 && isDead)
        {
            name += $" {TouSymbols.GuardianAngelProtectedText}";
        }

        return name;
    }

    public static string UpdateAllianceSymbols(this string name, PlayerControl player, bool hidden = false)
    {
        return name.UpdateAllianceSymbols(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static string UpdateAllianceSymbols(this string name, PlayerControl player, DataVisibility visibility)
    {
        var hidden = visibility == DataVisibility.Hidden;
        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var isDead = visibility is DataVisibility.Show || PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !hidden;

        if (player.HasModifier<LoverModifier>() && (PlayerControl.LocalPlayer.HasModifier<LoverModifier>() || isDead))
        {
            name += "<color=#FF66CC> ♥</color>";
        }

        if (player.IsCrewmate() && player.TryGetModifier<EgotistModifier>(out var egoMod) && (player.AmOwner ||
                (EgotistModifier.EgoVisibilityFlag(player) &&
                 (player.HasModifier(RevealVisibleRolePredicate))) || isDead))
        {
            name += $"<color=#FFFFFF> (<color=#669966>{egoMod.ShortName}</color>)</color>";
        }

        if (player.IsCrewmate() && player.TryGetModifier<CrewpostorModifier>(out var postorMod) && (CrewpostorModifier.CrewpostorVisibilityFlag(player) || isDead))
        {
            name += $"<color=#FFFFFF> (<color=#D64042>{postorMod.ShortName}</color>)</color>";
        }

        return name;
    }

    public static string UpdateStatusSymbols(this string name, PlayerControl player, bool hidden = false)
    {
        return name.UpdateStatusSymbols(player, hidden ? DataVisibility.Hidden : DataVisibility.Dependent);
    }

    public static string UpdateStatusSymbols(this string name, PlayerControl player, DataVisibility visibility)
    {
        var hidden = visibility == DataVisibility.Hidden;
        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var isImp = visibility is DataVisibility.Show || PlayerControl.LocalPlayer.IsImpostor() && genOpt.ImpsKnowRoles && !genOpt.FFAImpostorMode;
        var isDead = visibility is DataVisibility.Show || PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !hidden;

        if ((player.HasModifier(PbPredicate1) && PlayerControl.LocalPlayer.IsRole<PlaguebearerRole>())
            || (player.HasModifier(PbPredicate2) && isDead))
        {
            name += $" {TouSymbols.PlaguebearerInfectedText}";
        }

        if ((player.HasModifier(ArsonistDousedPredicate) && PlayerControl.LocalPlayer.IsRole<ArsonistRole>())
            || (player.HasModifier<ArsonistDousedModifier>() && isDead))
        {
            name += $" {TouSymbols.ArsonistDousedText}";
        }

        // This doesn't check for the role itself incase external mods make use of these functions
        if (player.HasModifier(PuppeteerControlledPredicate)
            || player.HasModifier(ParasiteOvertakenPredicate)
            || ((player.HasModifier<PuppeteerControlModifier>() || player.HasModifier<ParasiteInfectedModifier>()) && (isDead || isImp)))
        {
            name += $" {TouSymbols.ImpostorControlledText}";
        }

        if ((player.HasModifier(BlackmailedPredicate) &&
             PlayerControl.LocalPlayer.IsRole<BlackmailerRole>())
            || (player.HasModifier<BlackmailedModifier>() && (isDead || isImp)))
        {
            name += $" {TouSymbols.BlackmailerBlackmailedText}";
        }

        if ((player.HasModifier(HypnotisedPredicate) &&
             PlayerControl.LocalPlayer.IsRole<HypnotistRole>())
            || (player.HasModifier<HypnotisedModifier>() && (isDead || isImp)))
        {
            name += $" {TouSymbols.HypnotistHypnoText}";
        }

        if (player.HasModifier(SpellslingerHexedPredicate) &&
            PlayerControl.LocalPlayer.IsRole<SpellslingerRole>()
            || player.HasModifier<SpellslingerHexedModifier>() && (isDead || isImp))
        {
            name += $" {TouSymbols.SpellslingerHexedText}";
        }
        if (player.HasModifier<KnightedModifier>() && (PlayerControl.LocalPlayer.HasDied() && genOpt.TheDeadKnow && !hidden || PlayerControl.LocalPlayer.IsRole<MonarchRole>()))
            name += $" {TouSymbols.MonarchKnightedText}";

        return name;
    }
}

public enum DataVisibility
{
    Hidden,
    Dependent,
    Show
}