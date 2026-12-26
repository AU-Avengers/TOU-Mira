using HarmonyLib;
using TownOfUs.Roles;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch]
public static class GhostRoleSabotagePatches
{
    [HarmonyPatch(typeof(Minigame), nameof(Minigame.Begin))]
    [HarmonyPrefix]
    public static bool GhostRoleSabotageMinigamePatch(Minigame __instance)
    {
        var flag = __instance.TryCast<AuthGame>() != null || __instance.TryCast<AirshipAuthGame>() != null || __instance.TryCast<TuneRadioMinigame>() != null || // Comms Minigames
                   __instance.TryCast<ReactorMinigame>() != null || // Reactor Minigame
                   __instance.TryCast<KeypadGame>() != null || // Oxygen Minigame
                   __instance.TryCast<SwitchMinigame>() != null; // Lights Minigame

        if (flag && PlayerControl.LocalPlayer.Data.Role is IGhostRole)
        {
            try
            {
                Minigame.Instance.Close();
                Minigame.Instance.Close();
            }
            catch
            {
                // ignored
            }
            return false;
        }

        return true;
    }
}