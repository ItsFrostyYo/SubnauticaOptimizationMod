using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.OptimizationsMod.Optimizations
{
    [HarmonyPatch(typeof(LargeWorldStreamer), "LoadSettings")]
    internal static class StreamingBudget
    {
        private static readonly MethodInfo GetStreamingSettingsFile =
            typeof(LargeWorldStreamer).GetMethod("GetStreamingSettingsFileForQualityLevel", BindingFlags.Public | BindingFlags.Static);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var readPreset = AccessTools.Method(typeof(StreamingBudget), nameof(ReadPreset));
            foreach (var instruction in instructions)
            {
                // Replace the file read on 2018. 2021 loads its full preset before the postfix.
                if (instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method
                    && method.DeclaringType == typeof(File) && method.Name == nameof(File.ReadAllText))
                {
                    var parameters = method.GetParameters();
                    if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
                    {
                        instruction.operand = readPreset;
                    }
                }
                yield return instruction;
            }
        }

        private static string ReadPreset(string path)
        {
            return ReadEmbeddedPreset(path) ?? File.ReadAllText(path);
        }

        private static void Postfix(object ___settings)
        {
            if (GetStreamingSettingsFile == null || ___settings == null) return;

            var path = (string)GetStreamingSettingsFile.Invoke(null, new object[] { QualitySettings.GetQualityLevel() });
            var json = ReadEmbeddedPreset(path);
            // Fields absent from the mod JSON, including the 2021 octree settings, keep their loaded values.
            if (json != null) JsonUtility.FromJsonOverwrite(json, ___settings);
        }

        private static string ReadEmbeddedPreset(string path)
        {
            string preset = Path.GetFileName(path);
            using (var stream = typeof(StreamingBudget).Assembly.GetManifestResourceStream(preset))
            {
                if (stream != null)
                {
                    using (var reader = new StreamReader(stream))
                    {
                        return reader.ReadToEnd();
                    }
                }
            }
            return null;
        }
    }
}
