using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_IOS
using System.IO;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace Beets.EditorTools
{
    /// <summary>What an iPhone and an iPad need to know about the game.</summary>
    public static class Phone
    {
        public static void Build(bool simulator, Action export)
        {
            Settings();
            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            int mobileLevel = Array.IndexOf(QualitySettings.names, "Mobile");
            if (!mobile || mobileLevel < 0) throw new InvalidOperationException("Missing the mobile render pipeline or quality level.");
            int previousLevel = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(mobileLevel, false);
            var previousQualityPipeline = QualitySettings.renderPipeline;
            var previousDefault = GraphicsSettings.defaultRenderPipeline;
            int previousAA = QualitySettings.antiAliasing;
            try
            {
                // The iOS surface is created before game settings are loaded. Match its sample count from the first frame.
                GraphicsSettings.defaultRenderPipeline = QualitySettings.renderPipeline = mobile;
                QualitySettings.antiAliasing = mobile.msaaSampleCount == 1 ? 0 : mobile.msaaSampleCount;
                export();
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = previousDefault;
                QualitySettings.renderPipeline = previousQualityPipeline;
                QualitySettings.antiAliasing = previousAA;
                QualitySettings.SetQualityLevel(previousLevel, false);
            }
        }

        static void Settings()
        {
            PlayerSettings.enableFrameTimingStats = true; // Pace watches these
            PlayerSettings.accelerometerFrequency = 0;
            string build = Environment.GetEnvironmentVariable("BEETS_BUILD");
            if (!string.IsNullOrEmpty(build)) PlayerSettings.iOS.buildNumber = build;
            PlayerSettings.iOS.requiresFullScreen = false;
            PlayerSettings.iOS.hideHomeButton = false;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All; // thumbs are near the edges
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            var logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Icons/logo.png");
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            foreach (iOSLaunchScreenImageType t in Enum.GetValues(typeof(iOSLaunchScreenImageType))) PlayerSettings.iOS.SetLaunchScreenImage(logo, t);
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            foreach (string n in new[] { "iOSLaunchScreen", "iOSLaunchScreeniPad" })
            {
                if (so.FindProperty(n + "BackgroundColor") is SerializedProperty c) c.colorValue = new Color32(42, 8, 24, 255);
                if (so.FindProperty(n + "FillPct") is SerializedProperty f) f.floatValue = 44;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
#if UNITY_IOS
        [PostProcessBuild(50)]
        static void Plist(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var doc = new PlistDocument();
            doc.ReadFromFile(file);
            var p = doc.root;
            p.SetBoolean("GCSupportsControllerUserInteraction", true);
            p.CreateArray("GCSupportedGameControllers").AddDict().SetString("ProfileName", "ExtendedGamepad");
            p.SetBoolean("GCSupportsGameMode", true);
            p.SetString("LSApplicationCategoryType", "public.app-category.games");
            p.SetBoolean("UIApplicationSupportsIndirectInputEvents", true); // a mouse or trackpad on an iPad
            p.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            p.SetBoolean("CADisableMinimumFrameDurationOnPhone", true); // allows 120 frames a second
            p.SetBoolean("UIRequiresFullScreen", false);
            void Turns(string key, params string[] ways)
            {
                var a = p.CreateArray(key);
                foreach (string w in ways) a.AddString("UIInterfaceOrientation" + w);
            }
            Turns("UISupportedInterfaceOrientations", "LandscapeRight", "LandscapeLeft", "Portrait", "PortraitUpsideDown");
            Turns("UISupportedInterfaceOrientations~ipad", "LandscapeRight", "LandscapeLeft", "Portrait", "PortraitUpsideDown");
            doc.WriteToFile(file);
        }
#endif
    }
}
