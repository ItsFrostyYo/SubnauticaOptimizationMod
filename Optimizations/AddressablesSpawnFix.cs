using System.Reflection;
using HarmonyLib;
using SNSRModLoader;

namespace ItsFrosti.OptimizationsMod.Optimizations
{
    [TargetVersions(GameVersion.March2023, GameVersion.October2025)]
    [HarmonyPatch]
    internal static class AddressablesSpawnFix
    {
        // Resolve Addressables only on modern builds so the same DLL works on legacy Mono.
        private static readonly System.Type Request = AccessTools.TypeByName("AddressablesPrefabSpawnRequest");
        private static readonly FieldInfo Handle = AccessTools.Field(Request, "handle");

        private static MethodBase TargetMethod() => AccessTools.Method(Request, "OnHandleCompleted");

        // An inline spawn can release the pooled request before its deferred completion arrives.
        private static bool Prefix(object __instance, object __0) => __0.Equals(Handle.GetValue(__instance));
    }
}
