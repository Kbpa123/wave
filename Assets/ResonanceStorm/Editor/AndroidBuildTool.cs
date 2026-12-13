#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ResonanceStorm.Editor
{
    /// <summary>
    /// One-click Android APK builder & fresh-state tester for Resonance Storm.
    /// Disables the "Made with Unity" splash screen, locks Landscape orientation,
    /// configures ARM64 IL2CPP + fresh package ID, and outputs Builds/Android/ResonanceStorm.apk.
    /// </summary>
    public static class AndroidBuildTool
    {
        private const string OutputRelativePath = "Builds/Android/ResonanceStorm.apk";

        [MenuItem("ResonanceStorm/一键打包安卓 APK (Release)")]
        public static void BuildAndroidApkMenu()
        {
            BuildAndroidApk(revealInExplorer: true);
        }

        [MenuItem("ResonanceStorm/重置本地存档 (恢复初次游玩状态)")]
        public static void ResetLocalSaveData()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[ResonanceStorm] 本地 PlayerPrefs 已清空，下次运行将处于全新初次游玩状态（0 结晶 / 仅解锁标准波协议 / 高级主武器未解锁 / 无遗产蓝图）。");
        }

        [MenuItem("ResonanceStorm/解锁全部高级主武器 (测试用)")]
        public static void UnlockAllAdvancedWeaponsMenu()
        {
            WeaponUnlockManager.UnlockAllForTesting();
            Debug.Log("[ResonanceStorm] 已解锁全部 3 把高级主武器（方波矩阵 / 双点弦波 / 轨道回旋镖），可在商店直接刷出体验！");
        }

        /// <summary>
        /// CLI entrypoint: Unity.exe -batchmode -quit -projectPath ... -executeMethod ResonanceStorm.Editor.AndroidBuildTool.BuildFromCLI
        /// </summary>
        public static void BuildFromCLI()
        {
            bool ok = BuildAndroidApk(revealInExplorer: false);
            if (!ok) EditorApplication.Exit(1);
        }

        public static bool BuildAndroidApk(bool revealInExplorer)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                string msg =
                    "当前 Unity 6000.2.9f1 尚未安装 Android Build Support 模块！\n\n" +
                    "请打开 Unity Hub -> Installs -> 点击 6000.2.9f1 右上角齿轮 -> Add modules -> 勾选：\n" +
                    "1. Android Build Support\n" +
                    "2. OpenJDK\n" +
                    "3. Android SDK & NDK Tools\n\n" +
                    "安装完成后重启 Unity，再次点击菜单栏 [ResonanceStorm -> 一键打包安卓 APK] 即可直接生成 APK！";
                Debug.LogError("[ResonanceStorm] " + msg);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("缺少 Android 构建模块", msg, "知道了");
                return false;
            }

            // 1. Apply clean release Android settings
            PlayerSettings.productName = "共振风暴";
            PlayerSettings.companyName = "ResonanceStorm";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.resonancestorm.game");
            PlayerSettings.Android.bundleVersionCode = 1;

            // Turn OFF "Made with Unity" splash screen
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            // Apply App Icon (Default + Android Legacy/Round/Adaptive)
            ApplyAppIcon();

            // Lock Landscape orientation for the Left Console + Right Observatory layout
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Target modern Android phones (ARM64 + IL2CPP, API 26+)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle = false; // Output standalone .apk

            // Switch to Android if needed
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            // Ensure output directory exists
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputFullPath = Path.Combine(projectRoot, OutputRelativePath);
            string outDir = Path.GetDirectoryName(outputFullPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            // Collect enabled build scenes
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path))
                    scenes.Add(s.path);
            }
            if (scenes.Count == 0)
                scenes.Add("Assets/Scenes/SampleScene.unity");

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputFullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[ResonanceStorm] 开始构建安卓 APK -> {outputFullPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                float mb = summary.totalSize / (1024f * 1024f);
                Debug.Log($"[ResonanceStorm] 安卓 APK 打包成功！大小: {mb:0.2} MB，路径: {outputFullPath}");
                if (revealInExplorer && !Application.isBatchMode)
                    EditorUtility.RevealInFinder(outputFullPath);
                return true;
            }

            Debug.LogError($"[ResonanceStorm] 安卓 APK 打包失败: {summary.result} (错误数: {summary.totalErrors})");
            return false;
        }

        private static void ApplyAppIcon()
        {
            const string iconPath = "Assets/ResonanceStorm/Art/AppIcon.png";
            var importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
                if (!importer.isReadable) { importer.isReadable = true; changed = true; }
                if (importer.maxTextureSize < 1024) { importer.maxTextureSize = 1024; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex == null)
            {
                Debug.LogWarning($"[ResonanceStorm] 未找到应用图标: {iconPath}");
                return;
            }

            // 1. Default global icon
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

            // 2. Android Legacy, Round & Adaptive icons (fills every mipmap density slot cleanly)
            SetAndroidIconsForKind(AndroidPlatformIconKind.Legacy, iconTex, isAdaptive: false);
            SetAndroidIconsForKind(AndroidPlatformIconKind.Round, iconTex, isAdaptive: false);
            SetAndroidIconsForKind(AndroidPlatformIconKind.Adaptive, iconTex, isAdaptive: true);

            AssetDatabase.SaveAssets();
            Debug.Log($"[ResonanceStorm] 已应用全套应用图标: {iconPath}");
        }

        private static void SetAndroidIconsForKind(PlatformIconKind kind, Texture2D tex, bool isAdaptive)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (icons == null || icons.Length == 0) return;
            for (int i = 0; i < icons.Length; i++)
            {
                if (isAdaptive)
                {
                    icons[i].SetTexture(tex, 0); // Background layer
                    icons[i].SetTexture(tex, 1); // Foreground layer
                }
                else
                {
                    icons[i].SetTexture(tex);
                }
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }
}
#endif
