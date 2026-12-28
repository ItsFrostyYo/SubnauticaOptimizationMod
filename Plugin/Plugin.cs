using System;
using HarmonyLib;
using SNSRModLoader;
using System.Reflection;
using System.Runtime.InteropServices;
using ModPlugin = ItsFrosti.OptimizationsMod.Plugin;

[assembly: AssemblyTitle(ModPlugin.PluginName)]
[assembly: AssemblyProduct(ModPlugin.PluginName)]
[assembly: AssemblyVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyFileVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyInformationalVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyDescription("Optimization Mod for Subnautica using SNSRModLoader.")]
[assembly: AssemblyCopyright("Copyright © 2026 ItsFrosti")]
[assembly: Guid("c7bc4d63-b1be-4dda-968d-a89d88c47032")]
[assembly: ComVisible(false)]

namespace ItsFrosti.OptimizationsMod
{
    [SNSRModLoader(PluginId, PluginName, PluginVersion,
        AutomaticUpdate = Plugin.AutomaticUpdateEnabled,
        UpdateRepository = Plugin.UpdateRepository,
        UpdateManifestUrl = Plugin.UpdateManifestUrl)]
    [TargetVersions(GameVersion.September2018, GameVersion.December2021,
        GameVersion.March2023, GameVersion.October2025)]
    public sealed class Plugin : SNSRModLoader.Plugin
    {
        public const string PluginId = "ItsFrosti.OptimizationsMod";
        public const string PluginName = "Optimizations Mod";
        public const string PluginVersion = "1.3.0";
        public const bool AutomaticUpdateEnabled = true;
        public const string UpdateRepository = "ItsFrostyYo/SubnauticaOptimizationMod";
        public const string UpdateManifestUrl = "https://raw.githubusercontent.com/" + UpdateRepository + "/main/dist/mod-update.xml";

        private bool legacySettings;

        public override void Load(PluginContext context)
        {
            foreach (var type in typeof(Plugin).Assembly.GetTypes())
            {
                if (type == typeof(Plugin)) continue;
                var targets = (TargetVersionsAttribute)Attribute.GetCustomAttribute(type, typeof(TargetVersionsAttribute));
                if (targets == null || Array.IndexOf(targets.Versions, context.GameVersion) < 0) continue;

                if (type == typeof(PluginSettings))
                {
                    PluginSettings.Initialize(context.Settings);
                    legacySettings = true;
                }
                context.Harmony.CreateClassProcessor(type).Patch();
                context.Logger.Info("Enabled " + type.Name + " for " + context.GameVersion);
            }
            context.Logger.Info("Subnautica Optimization Mod Loaded");
        }

        public override void Unload()
        {
            if (legacySettings) Optimizations.KeepBaseBundle.ReleaseRetained();
        }
    }
}
