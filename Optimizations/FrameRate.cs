using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.OptimizationsMod.Optimizations
{
    internal static class FrameRate
    {
        internal static void Apply()
        {
            Application.targetFrameRate = PluginSettings.FrameRateCap;
            int applied = Application.targetFrameRate;
        }

        [HarmonyPatch(typeof(MainMenuController), "Start")]
        private static class ApplyMainMenuFrameRate
        {
            private static void Postfix() => Apply();
        }

        [HarmonyPatch(typeof(MainMenuContinue), "Start")]
        private static class ApplyContinueFrameRate
        {
            private static void Postfix() => Apply();
        }
    }
}
