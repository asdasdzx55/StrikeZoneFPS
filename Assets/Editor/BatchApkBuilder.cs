using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StrikeZone
{
    public static class BatchApkBuilder
    {
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            ApplyGameIcons();
            Environment.SetEnvironmentVariable("JAVA_TOOL_OPTIONS", "-Dfile.encoding=UTF-8 -Duser.language=en -Duser.country=US");
            string userSdk = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Android\Sdk");
            string userNdk = Path.Combine(userSdk, "ndk", "23.1.7779620");
            EditorPrefs.SetBool("SdkUseEmbedded", false);
            EditorPrefs.SetString("AndroidSdkRoot", userSdk);
            EditorPrefs.SetBool("NdkUseEmbedded", false);
            EditorPrefs.SetString("AndroidNdkRoot", userNdk);
            var t = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            if (t != null)
            {
                var pSdk = t.GetProperty("sdkRootPath");
                if (pSdk != null && Directory.Exists(userSdk))
                {
                    pSdk.SetValue(null, userSdk);
                    Debug.Log($"[BatchApkBuilder] sdkRootPath set to {pSdk.GetValue(null)}");
                }
                var pNdk = t.GetProperty("ndkRootPath");
                if (pNdk != null && Directory.Exists(userNdk))
                {
                    pNdk.SetValue(null, userNdk);
                    Debug.Log($"[BatchApkBuilder] ndkRootPath set to {pNdk.GetValue(null)}");
                }
            }

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.StrikeZone.FPS");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            string outPath = "Build/StrikeZoneFPS.apk";
            Directory.CreateDirectory("Build");
            string[] scenes = { "Assets/Scenes/ArenaDepot.unity", "Assets/Scenes/DesertOutpost.unity", "Assets/Scenes/MegaOutpost.unity", "Assets/Scenes/StoryCampaign.unity", "Assets/Scenes/SecretLabCore.unity", "Assets/Scenes/TacticalStronghold.unity", "Assets/Scenes/PubgVillage.unity", "Assets/Scenes/IndustrialDistrict.unity", "Assets/Scenes/FactoryYard.unity", "Assets/Scenes/CountryHouse.unity" };

            Debug.Log("[BatchApkBuilder] Starting BuildPipeline.BuildPlayer for Android...");
            BuildReport report = BuildPipeline.BuildPlayer(scenes, outPath, BuildTarget.Android, BuildOptions.None);
            ReportAndValidate(report);
        }

        public static void BuildWin64()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            ApplyGameIcons();
            string outPath = "Build/StrikeZoneFPS.exe";
            Directory.CreateDirectory("Build");
            string[] scenes = { "Assets/Scenes/ArenaDepot.unity", "Assets/Scenes/DesertOutpost.unity", "Assets/Scenes/MegaOutpost.unity", "Assets/Scenes/StoryCampaign.unity", "Assets/Scenes/SecretLabCore.unity", "Assets/Scenes/TacticalStronghold.unity", "Assets/Scenes/PubgVillage.unity", "Assets/Scenes/IndustrialDistrict.unity", "Assets/Scenes/FactoryYard.unity", "Assets/Scenes/CountryHouse.unity" };

            Debug.Log("[BatchApkBuilder] Starting BuildPipeline.BuildPlayer for Win64...");
            BuildReport report = BuildPipeline.BuildPlayer(scenes, outPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
            ReportAndValidate(report);
        }

        public static void ApplyGameIcons()
        {
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/AppIcon.png");
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            SetTargetIcons(NamedBuildTarget.Android, icon);
            SetTargetIcons(NamedBuildTarget.Standalone, icon);
        }

        private static void SetTargetIcons(NamedBuildTarget target, Texture2D icon)
        {
            var sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes == null || sizes.Length == 0) return;
            Texture2D[] arr = new Texture2D[sizes.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = icon;
            PlayerSettings.SetIcons(target, arr, IconKind.Application);
        }

        private static void ReportAndValidate(BuildReport report)
        {
            Debug.Log($"[BatchApkBuilder] Result={report.summary.result} Errors={report.summary.totalErrors} Warnings={report.summary.totalWarnings} Size={report.summary.totalSize}");

            if (report.summary.result != BuildResult.Succeeded)
            {
                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                            Debug.LogError($"[BuildErr] {msg.content}");
                    }
                }
                EditorApplication.Exit(1);
            }
        }
    }
}
