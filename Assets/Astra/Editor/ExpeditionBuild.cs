using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Astra.Editor
{
    public static class ExpeditionBuild
    {
        const string Scene = "Assets/Astra/Vesper.unity";
        const BuildTargetGroup Android = BuildTargetGroup.Android;

        [MenuItem("Astra/Set up Vesper")]
        public static void Setup()
        {
            PlayerSettings.companyName = "Astra";
            PlayerSettings.productName = "Vesper Wilds";
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,
                new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Astra/VesperIcon.png")},IconKind.Application);
            PlayerSettings.bundleVersion = "0.3.0";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.astra.vesperwilds");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
            EditorUserBuildSettings.buildAppBundle = false;

            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget config))
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
                config = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(config, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, config, true);
            }
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            ConfigureXR(config,BuildTargetGroup.Standalone);
            if (BuildPipeline.IsBuildTargetSupported(Android, BuildTarget.Android))
                ConfigureXR(config,Android);
            if (!File.Exists(Scene))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Vesper • Living valley", typeof(Expedition));
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                EditorSceneManager.SaveScene(scene, Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene,true) };
            AssetDatabase.SaveAssets();
        }

        static void ConfigureXR(XRGeneralSettingsPerBuildTarget config, BuildTargetGroup platform)
        {
            if (!config.HasManagerSettingsForBuildTarget(platform))
                config.CreateDefaultManagerSettingsForBuildTarget(platform);
            var general = config.SettingsForBuildTarget(platform);
            general.InitManagerOnStart = platform==Android;
            if (general.Manager.activeLoaders.Count == 0 &&
                !XRPackageMetadataStore.AssignLoader(general.Manager, typeof(OpenXRLoader).FullName, platform))
                throw new BuildFailedException("Could not assign OpenXR.");
            EditorUtility.SetDirty(general.Manager);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(config);
            FeatureHelpers.RefreshFeatures(platform);
            var open = OpenXRSettings.GetSettingsForBuildTargetGroup(platform);
            if (!open) throw new BuildFailedException("OpenXR settings unavailable for " + platform);
            open.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            if (platform==Android) open.latencyOptimization=OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
            foreach (var feature in open.GetFeatures())
            {
                feature.enabled = feature is MetaQuestFeature || feature is OculusTouchControllerProfile ||
                    feature is MetaQuestTouchPlusControllerProfile;
                if (feature is MetaQuestFeature)
                {
                    var item = new SerializedObject(feature);
                    var targets = item.FindProperty("targetDevices");
                    for (int i=0; i<targets.arraySize; i++)
                    {
                        var t = targets.GetArrayElementAtIndex(i);
                        t.FindPropertyRelative("enabled").boolValue =
                            t.FindPropertyRelative("visibleName").stringValue.StartsWith("Quest 3");
                    }
                    item.ApplyModifiedPropertiesWithoutUndo();
                }
                if (feature.enabled) Debug.Log("Enabled " + feature.name);
                EditorUtility.SetDirty(feature);
            }
            EditorUtility.SetDirty(open);
        }

        [MenuItem("Astra/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Vesper.exe");
        [MenuItem("Astra/Build Quest 3")]
        public static void Quest() => Build(BuildTarget.Android, "Builds/Vesper-Quest3.apk");

        static void Build(BuildTarget target, string path)
        {
            Setup();
            if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
                throw new BuildFailedException("Unity did not load support for " + target + ". Check the Unity license and installed build modules.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, path, target, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(report.summary.result.ToString());
            if (target==BuildTarget.StandaloneWindows64)
                File.WriteAllText("Builds/Windows/Quest Link.cmd","@echo off\r\n\"%~dp0Vesper.exe\" -vr\r\n");
            Debug.Log($"Packaged {path} ({report.summary.totalSize:N0} bytes)");
        }
    }
}
