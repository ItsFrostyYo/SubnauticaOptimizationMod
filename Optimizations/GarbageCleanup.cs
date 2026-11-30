using HarmonyLib;

namespace ItsFrosti.OptimizationsMod.Optimizations
{
    [HarmonyPatch(typeof(MainGameController), "UpdateAutoAssetCollection")]
    internal static class GarbageCleanup
    {
        private static bool Prefix()
        {
            if (Player.main == null) return true;
            switch (Player.main.GetBiomeString())
            {
                case "Precursor_Gun_ControlRoom":
                case "crashedZone":
                case "crashedShip":
                case "CrashedShip_Interior_LivingArea":
                    return false;
                default:
                    return true;
            }
        }
    }
}
