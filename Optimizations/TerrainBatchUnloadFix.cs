using System;
using System.Reflection;
using HarmonyLib;
using SNSRModLoader;

namespace ItsFrosti.OptimizationsMod.Optimizations
{
    [TargetVersions(GameVersion.March2023, GameVersion.October2025)]
    [HarmonyPatch]
    internal static class TerrainBatchUnloadFix
    {
        // The 2018 assembly has no BatchOctrees type.
        private static readonly Type Batch = AccessTools.TypeByName("WorldStreaming.BatchOctrees");
        private static readonly FieldInfo State = AccessTools.Field(Batch, "state");
        private static readonly int Cancelled = (int)Enum.Parse(State.FieldType, "LoadingToUnloading");
        private static readonly object Queued = Enum.Parse(State.FieldType, "QueuedForUnloading");
        private static readonly MethodInfo Enqueue = AccessTools.Method(AccessTools.Field(Batch, "streamer").FieldType, "EnqueueForUnloading");

        private static MethodBase TargetMethod() => AccessTools.Method(Batch, "EndLoading");

        private static bool Prefix(object __instance, int ___state, object ___streamer)
        {
            if (___state != Cancelled) return true;

            // EndUnloadOctrees will pick up any pending reloadId after releasing the old batch.
            State.SetValue(__instance, Queued);
            Enqueue.Invoke(___streamer, new[] { __instance });
            return false;
        }
    }
}
