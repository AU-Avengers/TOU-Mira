using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using TownOfUs.Events.TouEvents;
using TownOfUs.Options;
using TownOfUs.Patches;

namespace TownOfUs.Events;

[RegisterEventContainer]
public static class VanillaTweakEvents
{
    public static void AdjustAllPetVisibility()
    {
        PetVisibility petMode = OptionGroupSingleton<VanillaTweakOptions>.Instance.ShowPetsMode;
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek or TouGamemode.Other || petMode is PetVisibility.AlwaysVisible)
        {
            return;
        }

        if (petMode is PetVisibility.ClientSide)
        {
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player.AmOwner)
                {
                    continue;
                }
                var pet = player.cosmetics.currentPet;
                if (!pet)
                {
                    continue;
                }

                player.cosmetics.TogglePet(false);
            }
        }
        else if (petMode is PetVisibility.WhenAlive)
        {
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player.AmOwner)
                {
                    continue;
                }
                var pet = player.cosmetics.currentPet;
                if (!pet)
                {
                    continue;
                }

                player.cosmetics.TogglePet(!player.HasDied());
            }
        }
    }

    public static void AdjustPetVisibility(PlayerControl player, bool? forced = null)
    {
        PetVisibility petMode = OptionGroupSingleton<VanillaTweakOptions>.Instance.ShowPetsMode;
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek or TouGamemode.Other || petMode is PetVisibility.AlwaysVisible || player.AmOwner)
        {
            return;
        }
        var pet = player.cosmetics.currentPet;
        if (!pet)
        {
            return;
        }

        if (petMode is PetVisibility.ClientSide)
        {
            player.cosmetics.TogglePet(false);
        }
        else if (petMode is PetVisibility.WhenAlive)
        {
            player.cosmetics.TogglePet(forced != null ? forced.GetValueOrDefault() : !player.HasDied());
        }
    }

    [RegisterEvent(1000000)]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            if (ShipStatus.Instance.Systems.TryGetValue(SystemTypes.Ventilation, out var comms))
            {
                var ventilationSystem = comms.TryCast<VentilationSystem>();
                VanillaSystemCheckPatches.VentSystem = ventilationSystem!;
            }

            if (ShipStatus.Instance.Systems.TryGetValue(SystemTypes.Comms, out var commsSystem))
            {
                if (ShipStatus.Instance.Type == ShipStatus.MapType.Hq ||
                    ShipStatus.Instance.Type == ShipStatus.MapType.Fungle)
                {
                    var hqSystem = commsSystem.Cast<HqHudSystemType>();
                    VanillaSystemCheckPatches.HqCommsSystem = hqSystem;
                }
                else
                {
                    var hudSystem = commsSystem.Cast<HudOverrideSystemType>();
                    VanillaSystemCheckPatches.HudCommsSystem = hudSystem;
                }
            }

            VanillaSystemCheckPatches.ShroomSabotageSystem = UnityEngine.Object.FindObjectOfType<MushroomMixupSabotageSystem>();
            var foundVentSys = VanillaSystemCheckPatches.VentSystem != null;
            var foundHqSys = VanillaSystemCheckPatches.HqCommsSystem != null;
            var foundHudSys = VanillaSystemCheckPatches.HudCommsSystem != null;
            var foundMixUpSys = VanillaSystemCheckPatches.ShroomSabotageSystem != null;
            Warning(
                $"Found: {(foundMixUpSys ? "Mix-Up System" : "No Mix-Up System")}, {(foundVentSys ? "Vent System" : "No Vent System")}, {(foundHqSys ? "Hq Comms System" : "No Hq Comms System")}, {(foundHudSys ? "Hud Comms System" : "No Hud Comms System")}");
        }
        if (VanillaSystemCheckPatches.VentSystem != null)
        {
            Warning($"Remedied vent bugs!");
            // This fixes an issue within vanilla where any players who were removed out of vents via a meeting can be "kicked" out of the vent they were previously in, even if they aren't in there.
            VanillaSystemCheckPatches.VentSystem.PlayersInsideVents.Clear();
        }
        AdjustAllPetVisibility();
    }

    [RegisterEvent(1000000)]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek)
        {
            return;
        }
        AdjustPetVisibility(@event.Target, false);
    }

    [RegisterEvent(1000000)]
    public static void AfterDeathEventHandler(PlayerDeathEvent @event)
    {
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek)
        {
            return;
        }
        AdjustPetVisibility(@event.Player, false);
    }

    [RegisterEvent(1000000)]
    public static void OnReviveEvent(PlayerReviveEvent @event)
    {
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek)
        {
            return;
        }
        AdjustPetVisibility(@event.Player, true);
    }
}