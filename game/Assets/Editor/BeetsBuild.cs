using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using FaceInfo = UnityEngine.TextCore.FaceInfo;
using GlyphMetrics = UnityEngine.TextCore.GlyphMetrics;
using GlyphRect = UnityEngine.TextCore.GlyphRect;
using Object = UnityEngine.Object;
using SpriteAsset = UnityEngine.TextCore.Text.SpriteAsset;
using SpriteCharacter = UnityEngine.TextCore.Text.SpriteCharacter;
using SpriteGlyph = UnityEngine.TextCore.Text.SpriteGlyph;

namespace Beets.EditorTools
{
    /// <summary>
    /// Rebuilds everything derived from the Blender export: import settings, materials and the farm
    /// scene. Run from the Beets menu, or headless with -executeMethod.
    /// </summary>
    public static class BeetsBuild
    {
        const string ScenePath = "Assets/Scenes/Farm.unity";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("Beets/1. Reimport assets")]
        public static void Assets()
        {
            Textures();
            Materials();
            Models();
            Pipeline();
            Debug.Log("BEETS assets done");
        }
        [MenuItem("Beets/2. Rebuild farm scene")]
        public static void Scene()
        {
            Textures();
            Materials();
            BuildScene();
            Debug.Log("BEETS scene done");
        }
        public static void All()
        {
            Assets();
            BuildScene();
            Debug.Log("BEETS all done");
        }
        // ---- builds ------------------------------------------------------------------
        [MenuItem("Beets/3. Build/Mac")]
        public static void Mac() => Player(BuildTarget.StandaloneOSX, "Quadrillion Beets.app");
        [MenuItem("Beets/3. Build/Windows")]
        public static void Windows() => Player(BuildTarget.StandaloneWindows64, "Windows/Quadrillion Beets.exe");
        [MenuItem("Beets/3. Build/Linux")]
        public static void Linux() => Player(BuildTarget.StandaloneLinux64, "Linux/QuadrillionBeets.x86_64");
        [MenuItem("Beets/3. Build/Android (Google Play bundle)")]
        public static void Android() => BuildAndroid(playBundle: true);
        [MenuItem("Beets/3. Build/Android (direct APK)")]
        public static void AndroidApk() => BuildAndroid(playBundle: false);

        static void BuildAndroid(bool playBundle)
        {
            string key = Environment.GetEnvironmentVariable("BEETS_ANDROID_KEYSTORE");
            string password = Environment.GetEnvironmentVariable("BEETS_ANDROID_UPLOAD_PASSWORD");
            if (string.IsNullOrEmpty(key) || !File.Exists(key) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException("Set BEETS_ANDROID_KEYSTORE and BEETS_ANDROID_UPLOAD_PASSWORD to sign an Android release.");
#if UNITY_ANDROID
            if (playBundle)
            {
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
            }
#endif
            var previousSigning = (PlayerSettings.Android.useCustomKeystore, PlayerSettings.Android.keystoreName,
                                   PlayerSettings.Android.keyaliasName, PlayerSettings.Android.keystorePass,
                                   PlayerSettings.Android.keyaliasPass);
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            string appId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string productName = PlayerSettings.productName;
            try
            {
                if (!playBundle)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, appId + ".direct");
                    PlayerSettings.productName = productName + " (Direct)";
                }
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keyaliasName = "upload";
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = password;
                EditorUserBuildSettings.buildAppBundle = playBundle;
                Player(BuildTarget.Android, playBundle ? "QuadrillionBeets.aab" : "QuadrillionBeets-Android.apk");
            }
            finally
            {
                (PlayerSettings.Android.useCustomKeystore, PlayerSettings.Android.keystoreName,
                 PlayerSettings.Android.keyaliasName, PlayerSettings.Android.keystorePass,
                 PlayerSettings.Android.keyaliasPass) = previousSigning;
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                if (!playBundle)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, appId);
                    PlayerSettings.productName = productName;
                }
            }
        }
        [MenuItem("Beets/3. Build/iPhone and iPad (Xcode project)")]
        public static void IOS() => BuildPhone(false);
        public static void Simulator() => BuildPhone(true);
        static void BuildPhone(bool simulator) => Phone.Build(simulator, () => Player(BuildTarget.iOS, "iOS"));
        [MenuItem("Beets/3. Build/Web")]
        public static void Web()
        {
            PlayerSettings.WebGL.template = "PROJECT:Beets";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // plain file hosts such as GitHub Pages send no headers for it
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            Player(BuildTarget.WebGL, "Web");
        }
        /// <summary>Writes a Visual Studio project for a native Xbox app. Only Unity on Windows has the module for it; see .github/workflows/xbox.yml.</summary>
        [MenuItem("Beets/3. Build/Xbox (Visual Studio project)")]
        public static void Xbox()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WindowsStoreApps, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WSAPlayer, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WSAPlayer, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 });
            EditorUserBuildSettings.wsaUWPBuildType = WSAUWPBuildType.D3D;
            EditorUserBuildSettings.wsaArchitecture = "x64";
            EditorUserBuildSettings.wsaMinUWPSDK = "10.0.18362.0";
            PlayerSettings.WSA.packageName = "BeetFarm.QuadrillionBeets";
            PlayerSettings.WSA.packageVersion = new Version(PlayerSettings.bundleVersion + ".0.0");
            PlayerSettings.WSA.applicationDescription = "Pull up 86,396 beets.";
            PlayerSettings.WSA.tileBackgroundColor = new Color32(255, 176, 32, 255);
            PlayerSettings.WSA.splashScreenBackgroundColor = new Color32(42, 8, 24, 255);
            PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.InternetClient, true);
            PlayerSettings.WSA.SetTargetDeviceFamily(PlayerSettings.WSATargetFamily.Xbox, true);
            PlayerSettings.WSA.SetTargetDeviceFamily(PlayerSettings.WSATargetFamily.Desktop, true); // to test it on a PC
            void Tile(string file, PlayerSettings.WSAImageType type) =>
                PlayerSettings.WSA.SetVisualAssetsImage($"Assets/Xbox/{file}.png", type, PlayerSettings.WSAImageScale._200);
            Tile("store", PlayerSettings.WSAImageType.PackageLogo);
            Tile("splash", PlayerSettings.WSAImageType.SplashScreenImage);
            Tile("small", PlayerSettings.WSAImageType.UWPSquare44x44Logo);
            Tile("tile", PlayerSettings.WSAImageType.UWPSquare150x150Logo);
            Tile("large", PlayerSettings.WSAImageType.UWPSquare310x310Logo);
            Tile("wide", PlayerSettings.WSAImageType.UWPWide310x150Logo);
            Player(BuildTarget.WSAPlayer, "Xbox");
            // Ask the console for a game's share of its processor, graphics and memory.
            foreach (string m in Directory.GetFiles(Out("Xbox"), "Package.appxmanifest", SearchOption.AllDirectories))
            {
                string s = File.ReadAllText(m);
                if (s.Contains("expandedResources")) continue;
                if (!s.Contains("xmlns:rescap=")) s = s.Replace("<Package ", "<Package xmlns:rescap=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities\" ");
                s = s.Replace("IgnorableNamespaces=\"", "IgnorableNamespaces=\"rescap ");
                int at = s.IndexOf("<DeviceCapability") is int d && d >= 0 ? d : s.IndexOf("</Capabilities>");
                File.WriteAllText(m, s.Insert(at, "<rescap:Capability Name=\"expandedResources\" />"));
            }
        }
        static string Out(string name) =>
            Path.Combine(Environment.GetEnvironmentVariable("BEETS_OUT") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../build")), name);
        static void Player(BuildTarget t, string name)
        {
            var group = BuildPipeline.GetBuildTargetGroup(t);
            if (group == BuildTargetGroup.Standalone) PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // Joining the scenery into big meshes saves little on a modern card and makes the download 100 MB larger.
            typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, new object[] { t, 0, 0 });
            string path = Out(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = t, targetGroup = group });
            Debug.Log($"BEETS build {t} {r.summary.result} {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} errors");
            if (t == BuildTarget.Android && r.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build {r.summary.result}. See the build log for details.");
            if (r.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(3);
        }

        // ---- import ------------------------------------------------------------------
        static void Textures()
        {
            void T(string p, Action<TextureImporter> f)
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(p);
                if (t == null)
                {
                    Debug.LogWarning("BEETS missing " + p);
                    return;
                }
                string was = EditorJsonUtility.ToJson(t);
                f(t);
                if (EditorJsonUtility.ToJson(t) != was) t.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles("Assets/Textures", "*.png"))
                T(f, t =>
                     {
                         string n = Path.GetFileNameWithoutExtension(f);
                         t.sRGBTexture = n.StartsWith("P_") || n == "Leaves";
                         t.alphaIsTransparency = n.StartsWith("P_") || n == "Leaves";
                         t.wrapMode = n.StartsWith("P_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                         t.mipmapEnabled = true;
                         t.anisoLevel = 8;
                         t.mipMapsPreserveCoverage = n == "Leaves";
                         t.alphaTestReferenceValue = .35f;
                         t.maxTextureSize = 1024;
                     });
            foreach (var f in Directory.GetFiles("Assets/UI/Art", "*.png"))
                T(f, t =>
                     {
                         t.mipmapEnabled = false;
                         t.alphaIsTransparency = true;
                         t.wrapMode = f.Contains("pattern") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                         t.npotScale = TextureImporterNPOTScale.None;
                         t.textureCompression = TextureImporterCompression.Uncompressed;
                     });
            foreach (var f in Directory.GetFiles("Assets/Resources/Icons", "*.png"))
                T(f, t =>
                     {
                         t.mipmapEnabled = true;
                         t.alphaIsTransparency = true;
                         t.wrapMode = TextureWrapMode.Clamp;
                         t.npotScale = TextureImporterNPOTScale.None;
                         t.textureCompression = f.Contains("logo") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                     });
            T("Assets/Resources/World/splat.png", t =>
                                                  {
                                                      t.sRGBTexture = false;
                                                      t.wrapMode = TextureWrapMode.Clamp;
                                                      t.npotScale = TextureImporterNPOTScale.None;
                                                      t.textureCompression = TextureImporterCompression.Uncompressed;
                                                      t.mipmapEnabled = false;
                                                      t.alphaIsTransparency = false;
                                                      t.maxTextureSize = 2048;
                                                  });
            T("Assets/Resources/World/map.png", t =>
                                                {
                                                    t.wrapMode = TextureWrapMode.Clamp;
                                                    t.npotScale = TextureImporterNPOTScale.None;
                                                    t.mipmapEnabled = false;
                                                    t.maxTextureSize = 2048;
                                                });
        }
        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/" + n + ".png");
        static Material M(string name, string shader, Action<Material> f = null)
        {
            string p = $"Assets/Materials/{name}.mat";
            var sh = Shader.Find(shader);
            if (!sh) throw new Exception("BEETS no shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m)
            {
                Directory.CreateDirectory("Assets/Materials");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, p);
            }
            m.shader = sh;
            m.enableInstancing = true;
            f?.Invoke(m);
            EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }
        static void Prop(string name, string detail, float amt, float scale, bool tri = false, float spec = 0, float moss = 0,
                         float emit = 0, bool two = false) => M(name, "Beets/Prop",
                                                                m =>
                                                                {
                                                                    m.SetTexture("_Detail", Tex("Textures/" + detail));
                                                                    m.SetFloat("_DetailAmt", amt);
                                                                    m.SetFloat("_DetailScale", scale);
                                                                    m.SetFloat("_Spec", spec);
                                                                    m.SetFloat("_Moss", moss);
                                                                    m.SetFloat("_Emit", emit);
                                                                    m.SetFloat("_Cull", two ? 0 : 2);
                                                                    m.SetFloat("_Tri", tri ? 1 : 0);
                                                                    if (tri)
                                                                        m.EnableKeyword("_TRIPLANAR");
                                                                    else
                                                                        m.DisableKeyword("_TRIPLANAR");
                                                                });
        static void Materials()
        {
            Prop("Paint", "Paint", .5f, 1, spec: .12f);
            Prop("Plastic", "Paint", .2f, 1, spec: .35f);
            Prop("Leafy", "Paint", .3f, 1, two: true);
            Prop("Wood", "Wood", .75f, 1);
            Prop("Bark", "Bark", .9f, 1);
            Prop("Metal", "Paint", .5f, 1, spec: .55f);
            mats["Metal"].SetFloat("_Metal", 1);
            Prop("Cloth", "Cloth", .6f, 1.5f);
            Prop("Hay", "Hay", 1, .5f, true);
            Prop("Rubber", "Paint", .4f, 1, spec: .05f);
            Prop("Glaze", "Paint", .2f, 1, spec: .8f);
            Prop("Emit", "Paint", .1f, 1, emit: 1.1f);
            Prop("RockMoss", "Rock", .8f, .28f, true, moss: 1);
            Prop("Rock", "Rock", .7f, .5f, true);
            Prop("CaveRock", "Rock", .9f, .16f, true);
            M("Leaves", "Beets/Foliage", m => m.SetTexture("_Leaf", Tex("Textures/Leaves")));
            M("Glass", "Beets/Glass");
            M("Screen", "Beets/Screen");
            M("Water", "Beets/Water");
            M("Water2", "Beets/Flow");
            M("Vortex", "Beets/Vortex");
            M("FX_Beam", "Beets/Beam");
            M("Sky", "Beets/Sky");
            M("Terrain", "Beets/Terrain",
              m =>
              {
                  m.SetTexture("_Splat", Tex("Resources/World/splat"));
                  m.SetTexture("_Ground", Tex("Textures/Ground"));
                  m.SetTexture("_Rock", Tex("Textures/Rock"));
                  m.SetVector("_Rect", new Vector4(-150.5f, -300.5f, 481, 451));
              });
            M("BeetPlants", "Beets/Plants",
              m =>
              {
                  m.SetFloat("_IsGrass", 0);
                  m.SetFloat("_Sway", .16f);
                  m.SetFloat("_FadeFar", 400);
              });
            M("GrassPlants", "Beets/Plants",
              m =>
              {
                  m.SetFloat("_IsGrass", 1);
                  m.EnableKeyword("_IS_GRASS");
                  m.SetFloat("_Sway", .3f);
                  m.SetFloat("_FadeFar", 48);
              });
            M("FlowerPlants", "Beets/Plants",
              m =>
              {
                  m.SetFloat("_IsGrass", 0);
                  m.SetFloat("_Sway", .3f);
                  m.SetFloat("_FadeFar", 60);
              });
            void Fx(string n, string tex, bool add, float boost) => M(n, "Beets/FX",
                                                                      m =>
                                                                      {
                                                                          if (tex != null)
                                                                              m.SetTexture("_MainTex", Tex("Textures/" + tex));
                                                                          m.SetFloat("_Boost", boost);
                                                                          m.SetFloat("_Src", 5);
                                                                          m.SetFloat("_Dst", add ? 1 : 10);
                                                                          m.SetFloat("_Soft", n == "FX_Puff" ? .7f : 0);
                                                                      });
            Fx("FX_Disc", "P_Disc", false, 1);
            Fx("FX_Puff", "P_Puff", false, 1);
            Fx("FX_Star", "P_Star", true, 1.6f);
            Fx("FX_Leaf", "P_Leaf", false, 1);
            Fx("FX_Swirl", "P_Swirl", false, 1);
            Fx("FX_Bolt", "P_Soft", true, 2.4f);
            M("FX_Flash", "Beets/FX",
              m =>
              {
                  m.SetFloat("_Src", 5);
                  m.SetFloat("_Dst", 1);
                  m.SetColor("_Tint", new Color(1, .7f, .35f, .35f));
              });
            AssetDatabase.SaveAssets();
        }
        static void Models()
        {
            foreach (var f in Directory.GetFiles("Assets/Models", "*.fbx", SearchOption.AllDirectories))
            {
                var im = (ModelImporter)AssetImporter.GetAtPath(f);
                bool nature = f.Contains("Nature"), world = f.Contains("World");
                im.importAnimation = false;
                im.animationType = ModelImporterAnimationType.None;
                im.importCameras = im.importLights = false;
                im.importNormals = ModelImporterNormals.Import;
                im.importTangents = ModelImporterTangents.None;
                im.isReadable = !world;
                im.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                im.meshCompression = ModelImporterMeshCompression.Off;
                foreach (var m in mats)
                    if (!m.Key.StartsWith("FX_"))
                        im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.Key), m.Value);
                im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Plant"), mats["Leafy"]);
                im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Rock"),
                            nature ? mats["RockMoss"] : mats["Rock"]);
                im.SaveAndReimport();
            }
        }
        static void Pipeline()
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            a.supportsCameraDepthTexture = true;
            a.supportsCameraOpaqueTexture = false;
            a.supportsHDR = true;
            a.msaaSampleCount = 4;
            a.shadowDistance = 95;
            a.shadowCascadeCount = 4;
            a.cascade2Split = .25f;
            a.cascade3Split = new Vector2(.1f, .3f);
            a.cascade4Split = new Vector3(.08f, .22f, .5f);
            var so = new SerializedObject(a);
            void S(string n, Action<SerializedProperty> f)
            {
                var p = so.FindProperty(n);
                if (p == null)
                    Debug.LogWarning("BEETS no prop " + n);
                else
                    f(p);
            }
            S("m_SoftShadowsSupported", p => p.boolValue = true);
            S("m_SoftShadowQuality", p => p.intValue = 3);
            S("m_MainLightShadowmapResolution", p => p.intValue = 4096);
            S("m_ShadowDepthBias", p => p.floatValue = .6f);
            S("m_ShadowNormalBias", p => p.floatValue = .6f);
            S("m_AdditionalLightShadowsSupported", p => p.boolValue = false);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(a);
            GraphicsSettings.defaultRenderPipeline = a;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = a;
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1);
            foreach (var r in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
                if (r is ScriptableRendererFeature f)
                {
                    var fo = new SerializedObject(f);
                    var st = fo.FindProperty("m_Settings");
                    if (st == null) continue;
                    void P(string n, Action<SerializedProperty> g)
                    {
                        var p = st.FindPropertyRelative(n);
                        if (p != null) g(p);
                    }
                    P("AfterOpaque", p => p.boolValue = true);
                    P("Downsample", p => p.boolValue = false);
                    P("Source", p => p.intValue = 0);
                    P("NormalSamples", p => p.intValue = 1);
                    P("BlurQuality", p => p.intValue = 0);
                    P("Intensity", p => p.floatValue = .55f);
                    P("Radius", p => p.floatValue = .35f);
                    P("Falloff", p => p.floatValue = 60);
                    fo.ApplyModifiedProperties();
                    EditorUtility.SetDirty(f);
                }
            PlayerSettings.companyName = "Beet Farm";
            PlayerSettings.productName = "Quadrillion Beets";
            PlayerSettings.bundleVersion = "1.3";
            foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.iOS, NamedBuildTarget.Android })
                PlayerSettings.SetApplicationIdentifier(t, "com.beetfarm.quadrillionbeets");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; // phones are held sideways
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.SplashScreen.show = false;
            var icon = Tex("UI/appicon");
            if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        // ---- scene ------------------------------------------------------------------------
        [Serializable]
        class KV
        {
            public string k, v;
        }
        [Serializable]
        class Item
        {
            public string m, k;
            public float x, y, z, yaw, pitch, roll, s;
            public KV[] p;
            public string G(string n, string d = "")
            {
                var q = p == null ? null : p.FirstOrDefault(i => i.k == n);
                return q == null ? d : q.v;
            }
            public float F(string n, float d = 0) => float.TryParse(G(n), System.Globalization.NumberStyles.Float,
                                                                    System.Globalization.CultureInfo.InvariantCulture,
                                                                    out float v)
                                                         ? v
                                                         : d;
        }
        [Serializable]
        class Items
        {
            public Item[] items;
        }
        static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        static GameObject Model(string n)
        {
            if (models.Count == 0 || models.Values.Any(v => !v))
            {
                models.Clear();
                foreach (var f in Directory.GetFiles("Assets/Models", "*.fbx", SearchOption.AllDirectories))
                    models[Path.GetFileNameWithoutExtension(f)] = AssetDatabase.LoadAssetAtPath<GameObject>(f);
            }
            return models.TryGetValue(n, out var g) ? g : throw new Exception("BEETS no model " + n);
        }
        static Mesh MeshOf(string n) => Model(n).GetComponentInChildren<MeshFilter>().sharedMesh;
        static GameObject Put(string m, Transform parent, Vector3 p, Quaternion r, float s = 1)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Model(m), parent);
            g.transform.SetPositionAndRotation(p, r);
            g.transform.localScale = Vector3.one * s;
            return g;
        }
        static void Solid(GameObject g, bool convex)
        {
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                c.convex = convex;
            }
        }
        static void Hull(GameObject g, string part)
        {
            var t = Parts.Find(g.transform, part);
            if (!t) return;
            var c = t.gameObject.AddComponent<MeshCollider>();
            c.sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
            c.convex = true;
        }
        /// <summary>An invisible wall that can be switched off.</summary>
        static GameObject Blocker(GameObject on, Vector3 c, Vector3 size, int layer = 2)
        {
            var w = new GameObject("Blocker") { layer = layer };
            w.transform.SetParent(on.transform, false);
            var b = w.AddComponent<BoxCollider>();
            b.center = c;
            b.size = size;
            return w;
        }
        static Bounds LocalBounds(GameObject g)
        {
            Bounds b = default;
            bool first = true;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                var mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    c = g.transform.InverseTransformPoint(f.transform.TransformPoint(c));
                    if (first)
                    {
                        b = new Bounds(c, Vector3.zero);
                        first = false;
                    }
                    else
                        b.Encapsulate(c);
                }
            }
            return b;
        }
        static BoxCollider Box(GameObject g, float grow = 0, bool trigger = false)
        {
            var b = LocalBounds(g);
            var c = g.AddComponent<BoxCollider>();
            c.center = b.center;
            c.size = b.size + Vector3.one * grow;
            c.isTrigger = trigger;
            return c;
        }
        static void Static(GameObject g, int layer = 0, bool shadows = true)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>())
            {
                t.gameObject.layer = layer;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
            if (!shadows)
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }
        static void Lamp(Transform t, Vector3 at, Color c, float power, float range)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(t, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = c;
            l.intensity = power;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("World").transform;
            WorldLoad();
            var terrain = Put("Terrain", root, Vector3.zero, Quaternion.identity);
            terrain.transform.rotation = Model("Terrain").transform.rotation;
            Solid(terrain, false);
            Static(terrain);
            var items = JsonUtility.FromJson<Items>(File.ReadAllText("Assets/Editor/placements.json")).items;
            var count = new Dictionary<string, int>();
            var groups = new Dictionary<string, Transform>();
            var tags = new Dictionary<string, GameObject>();
            var shops = new List<ToolShop>();
            foreach (var it in items)
            {
                string key = it.k == "" ? "sign" : it.k;
                if (!groups.TryGetValue(key, out var par))
                {
                    par = groups[key] = new GameObject(key).transform;
                    par.SetParent(root, false);
                }
                count.TryGetValue(key, out int idx);
                count[key] = idx + 1;
                string uid = key + idx;
                var pos = new Vector3(it.x, it.y, it.z);
                var rot = Quaternion.Euler(it.pitch, it.yaw, it.roll);
                if (key == "sell")
                {
                    Chute(par, it, pos, rot, uid);
                    continue;
                }
                var g = Put(it.m, par, pos, rot, it.s);
                g.name = it.m + " " + idx;
                T I<T>()
                    where T : Interactable
                {
                    var c = g.AddComponent<T>();
                    c.uid = uid;
                    return c;
                }
                switch (key)
                {
                case "barn":
                    Solid(g, false);
                    Static(g);
                    break;
                case "sign":
                    Box(g);
                    Static(g, 8);
                    break;
                case "solid":
                    if (it.m.StartsWith("Hay") || it.m.StartsWith("Fence") || it.m == "Hedge" || it.m == "Barrel" || it.m == "Slab")
                        Box(g);
                    else
                        Solid(g, true);
                    Static(g);
                    break;
                case "deco":
                    if (it.m == "StoneWall") Box(g);
                    Static(g, it.m == "StoneWall" ? 9 : 8);
                    if (it.y < -15 && it.m.StartsWith("Crystal")) Lamp(g.transform, new Vector3(0, 1.3f, 0), new Color(.72f, .42f, 1), 5, 11);
                    if (it.y < -15 && it.m == "GlowShroom") Lamp(g.transform, new Vector3(0, .8f, 0), new Color(.25f, 1, .85f), 4, 8);
                    break;
                case "rail":
                    Static(g, 9);
                    break;
                case "tree":
                {
                    var c = g.AddComponent<CapsuleCollider>();
                    c.radius = .42f;
                    c.height = 6;
                    c.center = Vector3.up * 3;
                    Static(g);
                    break;
                }
                case "cliff":
                    Solid(g, false);
                    Static(g);
                    break;
                case "far":
                    Static(g);
                    break;
                case "windmill":
                    Solid(g, true);
                    g.AddComponent<Spinner>();
                    break;
                case "lamp":
                    Static(g, 8, false);
                    Lamp(g.transform, new Vector3(0, .1f, .35f), new Color(1, .84f, .62f), 2.2f, 8);
                    break;
                case "lantern":
                    Box(g);
                    Static(g, 9);
                    Lamp(g.transform, new Vector3(0, 2.5f, 1.05f), new Color(1, .80f, .55f), it.F("bright") > 0 ? 12 : 3,
                         it.F("bright") > 0 ? 26 : 10);
                    break;
                case "shop":
                case "pickup":
                {
                    Box(g, .35f, true);
                    var t = I<ToolShop>();
                    t.tool = it.G("tool");
                    t.price = (int)it.F("price");
                    shops.Add(t);
                    break;
                }
                case "price":
                    tags[it.G("tool")] = g;
                    break;
                case "shelf":
                    Static(g, 8);
                    break;
                case "figslot":
                {
                    Static(g, 8);
                    int id = (int)it.F("id");
                    var fig = items.First(i => i.k == "figurine" && (int)i.F("id") == id);
                    var d = Put(fig.m, par, pos + Vector3.up * .05f, rot, .62f);
                    Box(d, .05f);
                    var f = d.AddComponent<Figurine>();
                    f.uid = "shelf" + id;
                    f.id = id;
                    f.shelf = true;
                    f.title = FigName(fig.m);
                    break;
                }
                case "figurine":
                {
                    Box(g, .3f, true);
                    var f = I<Figurine>();
                    f.id = (int)it.F("id");
                    f.title = FigName(it.m);
                    break;
                }
                case "rescue":
                    Box(g);
                    I<RescueLever>();
                    break;
                case "keyped":
                {
                    Solid(g, true);
                    var k = I<KeyPedestal>();
                    k.field = (int)it.F("field");
                    k.reward = it.G("reward", "key");
                    k.gate = (int)it.F("gate");
                    break;
                }
                case "chest":
                    Box(g);
                    I<Chest>().coins = it.F("coins");
                    break;
                case "coins":
                    I<CoinPile>().coins = it.F("coins", 5);
                    break;
                case "target":
                    Hull(g, "Bull");
                    Hull(g, "Balloon");
                    I<Target>();
                    break;
                case "giant":
                {
                    var c = g.AddComponent<SphereCollider>();
                    var b = LocalBounds(g);
                    c.radius = b.size.x * .34f;
                    c.center = new Vector3(0, b.max.y * .1f, 0);
                    I<GiantBeet>();
                    break;
                }
                case "portal":
                case "portalback":
                {
                    // only the rim is solid, so the player can fall down the middle once the cap has gone
                    var rim = g.GetComponent<MeshFilter>();
                    if (!rim)
                        rim = g.GetComponentsInChildren<MeshFilter>()
                                  .OrderByDescending(f => f.sharedMesh.bounds.size.x)
                                  .First(f => !f.name.StartsWith("C") && !f.name.StartsWith("V") && !f.name.StartsWith("Glow"));
                    rim.gameObject.AddComponent<MeshCollider>().sharedMesh = rim.sharedMesh;
                    var po = I<Portal>();
                    po.back = key == "portalback";
                    po.lid = Blocker(g, new Vector3(0, .53f, 0), new Vector3(2.4f, .2f, 2.4f), 0);
                    break;
                }
                case "stone":
                    Solid(g, true);
                    I<StandingStone>().id = (int)it.F("id");
                    break;
                case "pylon":
                    Solid(g, true);
                    I<SoulPylon>().id = (int)it.F("id");
                    break;
                case "greatgate":
                {
                    Solid(g, false);
                    I<GreatGate>().wall = Blocker(g, new Vector3(0, 18, 0), new Vector3(7, 40, .6f));
                    break;
                }
                case "juice":
                    Box(g, .5f, true);
                    I<Juice>();
                    break;
                case "fountain":
                    Solid(g, true);
                    I<Fountain>().buff = it.G("buff");
                    break;
                case "gate":
                {
                    Solid(g, false);
                    var ga = I<Gate>();
                    ga.zone = (int)it.F("zone");
                    ga.wall = Blocker(g, new Vector3(0, 18, 0), new Vector3(9, 40, .4f));
                    break;
                }
                case "robot":
                {
                    var c = g.AddComponent<CapsuleCollider>();
                    c.center = new Vector3(0, .55f, 0);
                    c.height = 1.15f;
                    c.radius = .42f;
                    var r = I<Robot>();
                    r.type = (RobotType)Enum.Parse(typeof(RobotType), it.G("type"));
                    r.cost = (int)it.F("cost");
                    var pr = Parts.Find(g.transform, "Propeller");
                    if (pr) pr.gameObject.SetActive(false);
                    break;
                }
                case "elevator":
                {
                    Solid(g, false);
                    var e = I<Elevator>();
                    e.to = it.G("to");
                    bool top = e.to == "cave";
                    var cage = Put("Cage", g.transform, pos, rot);
                    void Wall(float x, float y, float z, float sx, float sy, float sz)
                    {
                        var b = cage.AddComponent<BoxCollider>();
                        b.center = new Vector3(x, y, z);
                        b.size = new Vector3(sx, sy, sz);
                    }
                    Wall(0, -.04f, 0, 2.4f, .16f, 2.4f);
                    Wall(-1.2f, 1.3f, 0, .1f, 2.6f, 2.4f);
                    Wall(1.2f, 1.3f, 0, .1f, 2.6f, 2.4f);
                    Wall(0, 1.3f, -1.2f, 2.4f, 2.6f, .1f);
                    Lamp(cage.transform, new Vector3(0, 2.2f, 0), new Color(1, .78f, .5f), 3.2f, 7);
                    e.cage = cage.transform;
                    e.away = top ? -9.6f : 16;
                    e.pulley = top ? 5.15f : 25;
                    if (top)
                    {
                        var shaft = Put("Shaft", g.transform, pos, rot);
                        Solid(shaft, false);
                        Static(shaft, 0, false);
                    }
                    break;
                }
                default:
                    Debug.LogWarning("BEETS kind? " + key);
                    break;
                }
            }
            foreach (var s in shops)
                if (tags.TryGetValue(s.tool, out var tag)) s.tag3d = tag;

            var meta = WorldData.I.Meta;
            var bar = new GameObject("Barriers").transform;
            bar.SetParent(root, false);
            foreach (var b in meta.barriers)
            {
                var a = new Vector3(b.ax, 0, b.az);
                var c = new Vector3(b.bx, 0, b.bz);
                var g = new GameObject("Barrier");
                g.transform.SetParent(bar);
                g.transform.position = (a + c) / 2 + Vector3.up * 14;
                g.transform.rotation = Quaternion.LookRotation(c - a);
                g.layer = 2;
                g.AddComponent<BoxCollider>().size = new Vector3(.5f, 40, (c - a).magnitude + .5f);
            }
            var w = GameObject.CreatePrimitive(PrimitiveType.Plane);
            w.name = "Sea";
            Object.DestroyImmediate(w.GetComponent<Collider>());
            w.transform.SetParent(root);
            w.transform.position = new Vector3(90, .25f, 0);
            w.transform.localScale = Vector3.one * 240;
            var wr = w.GetComponent<Renderer>();
            wr.sharedMaterial = mats["Water"];
            wr.shadowCastingMode = ShadowCastingMode.Off;

            // light, sky and post-processing
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(47, -38, 0);
            sun.color = new Color(1, .95f, .84f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .86f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = mats["Sky"];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            var vol = new GameObject("Post").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = Profile();
            var env = new GameObject("Environment").AddComponent<Env>();
            env.sun = sun;
            env.noise = Tex("Textures/Noise");

            // systems
            var sys = new GameObject("Game");
            var beets = sys.AddComponent<BeetWorld>();
            beets.lod0 = MeshOf("Beet_LOD0");
            beets.lod1 = MeshOf("Beet_LOD1");
            beets.lod2 = MeshOf("Beet_LOD2");
            beets.lod3 = MeshOf("Beet_LOD3");
            beets.material = mats["BeetPlants"];
            var grass = sys.AddComponent<GrassField>();
            GrassField.Layer L(string m, string mat, float per, float dist, float lo, float hi, float patch) =>
                new GrassField.Layer { mesh = MeshOf(m), mat = mats[mat], perM2 = per,  dist = dist,
                                       min = lo,         max = hi,        patch = patch };
            grass.layers = new[] { L("Grass", "GrassPlants", 5.5f, 46, .8f, 1.35f, 0),
                                   L("GrassTall", "GrassPlants", 1.6f, 42, .8f, 1.3f, .5f),
                                   L("FlowerWhite", "FlowerPlants", .5f, 55, .8f, 1.3f, .55f),
                                   L("FlowerPink", "FlowerPlants", .5f, 55, .8f, 1.3f, .58f),
                                   L("FlowerBlue", "FlowerPlants", .5f, 55, .8f, 1.3f, .58f) };
            sys.AddComponent<Game>();
            sys.AddComponent<Sfx>();
            sys.AddComponent<Fx>();
            sys.AddComponent<Cine>();
            var refs = sys.AddComponent<Refs>();
            foreach (var n in new[] { "Crate",     "Mandrake", "BoomBeet",     "GiantBeet",      "Key",
                                      "Propeller", "Grenade",  "Boomerang",    "Plane",          "Drone",
                                      "Radio",     "Hand",     "Pitchfork",    "Rake",           "Vacuum",
                                      "Launcher",  "Beacon",   "RobotPlucker", "RobotCollector", "RobotHauler",
                                      "Grip" })
                refs.prefabs.Add(Model(n));
            refs.materials = mats.Values.Where(m => m.name.StartsWith("FX_")).ToList();
            var pl = new GameObject("Player") { layer = 2 };
            var cc = pl.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = .34f;
            cc.center = new Vector3(0, .92f, 0);
            cc.stepOffset = .45f;
            cc.slopeLimit = 52;
            cc.skinWidth = .04f;
            var p = pl.AddComponent<Player>();
            var sp = meta.spawn;
            pl.transform.position = WorldData.I.OnGround(sp.x, sp.z);
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.transform.SetParent(pl.transform, false);
            cam.transform.localPosition = Vector3.up * 1.62f;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 900;
            cam.fieldOfView = 72;
            cam.gameObject.AddComponent<AudioListener>();
            var dist = new float[32];
            dist[8] = 75;
            dist[9] = 150;
            p.cam = cam;
            var lc = cam.gameObject.AddComponent<LayerCull>();
            lc.distances = dist;
            var ud = cam.GetUniversalAdditionalCameraData();
            ud.renderPostProcessing = true;
            ud.antialiasing = AntialiasingMode.None;
            ud.requiresDepthTexture = true;
            var bag = new GameObject("Bag").transform;
            bag.SetParent(pl.transform, false);
            bag.localPosition = new Vector3(.22f, .85f, .25f);
            p.bag = bag;
            p.belt = pl.AddComponent<ToolBelt>();
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Panel.asset");
            if (!ps)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, "Assets/UI/Panel.asset");
            }
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Theme.tss");
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = .6f;
            ps.dynamicAtlasSettings.minAtlasSize = 1024;
            ps.dynamicAtlasSettings.maxAtlasSize = 4096;
            ps.dynamicAtlasSettings.maxSubTextureSize = 512;
            ps.textSettings = ButtonPictures();
            EditorUtility.SetDirty(ps);
            var ui = new GameObject("UI");
            ui.AddComponent<UIDocument>().panelSettings = ps;
            ui.AddComponent<Hud>();
            ui.AddComponent<Menus>();
            ui.AddComponent<Tips>();
            ui.AddComponent<TouchPad>();
            sys.AddComponent<AutoTest>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
        [Serializable]
        class Sheet
        {
            [Serializable]
            public class R
            {
                public string name;
                public int x, y, w, h;
            }
            public R[] rects;
        }
        /// <summary>Lets text show pictures of keys and controller buttons, drawn by blender/buttons.py.</summary>
        static PanelTextSettings ButtonPictures()
        {
            const string png = "Assets/UI/Buttons.png", at = "Assets/UI/Buttons.asset", st = "Assets/UI/Text.asset";
            var im = (TextureImporter)AssetImporter.GetAtPath(png);
            string was = EditorJsonUtility.ToJson(im);
            im.alphaIsTransparency = im.mipmapEnabled = true;
            im.wrapMode = TextureWrapMode.Clamp;
            im.npotScale = TextureImporterNPOTScale.None;
            im.textureCompression = TextureImporterCompression.Uncompressed;
            im.maxTextureSize = 2048;
            if (EditorJsonUtility.ToJson(im) != was) im.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            var a = AssetDatabase.LoadAssetAtPath<SpriteAsset>(at);
            if (!a)
            {
                a = ScriptableObject.CreateInstance<SpriteAsset>();
                AssetDatabase.CreateAsset(a, at);
            }
            void Set(string n, object v)
            {
                const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                for (var t = typeof(SpriteAsset); t != null; t = t.BaseType)
                    if (t.GetProperty(n, F | BindingFlags.DeclaredOnly) is PropertyInfo p && p.GetSetMethod(true) != null)
                    {
                        p.GetSetMethod(true).Invoke(a, new[] { v });
                        return;
                    }
                throw new Exception("no setter " + n);
            }
            var face = new FaceInfo { pointSize = 86, scale = 1, lineHeight = 100, ascentLine = 80, descentLine = -24, capLine = 58, baseline = 0 };
            var glyphs = new List<SpriteGlyph>();
            var chars = new List<SpriteCharacter>();
            foreach (var r in JsonUtility.FromJson<Sheet>(File.ReadAllText("Assets/UI/Buttons.json")).rects)
            {
                var g = new SpriteGlyph((uint)glyphs.Count, new GlyphMetrics(r.w, r.h, 7, 95, r.w + 14), new GlyphRect(r.x, r.y, r.w, r.h), 1, 0);
                glyphs.Add(g);
                chars.Add(new SpriteCharacter(0xFFFE, g) { name = r.name, scale = 1 });
            }
            Set("version", "1.1.0");
            Set("faceInfo", face);
            Set("spriteSheet", tex);
            Set("spriteGlyphTable", glyphs);
            Set("spriteCharacterTable", chars);
            var m = AssetDatabase.LoadAllAssetsAtPath(at).OfType<Material>().FirstOrDefault();
            if (!m)
            {
                m = new Material(Shader.Find("Text/Sprite") ? Shader.Find("Text/Sprite") : Shader.Find("Hidden/TextCore/Sprite")) { name = "Buttons" };
                AssetDatabase.AddObjectToAsset(m, a);
            }
            m.SetTexture("_MainTex", tex);
            Set("material", m);
            a.UpdateLookupTables();
            EditorUtility.SetDirty(a);
            var s = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(st);
            if (!s)
            {
                s = ScriptableObject.CreateInstance<PanelTextSettings>();
                AssetDatabase.CreateAsset(s, st);
            }
            s.defaultSpriteAsset = a;
            EditorUtility.SetDirty(s);
            return s;
        }
        static void WorldLoad()
        {
            typeof(WorldData).GetProperty("I").SetValue(null, null);
            WorldData.Load();
        }
        static string FigName(string m) => "Beet " + m.Substring(4);
        static void Chute(Transform par, Item it, Vector3 pos, Quaternion rot, string uid)
        {
            var g = new GameObject("Chute " + uid);
            g.transform.SetParent(par);
            g.transform.SetPositionAndRotation(pos, rot);
            var s = g.AddComponent<SellChute>();
            s.uid = uid;
            s.cost = (int)it.F("cost");
            s.zone = (int)it.F("zone");
            s.openModel = Put("SellChute", g.transform, pos, rot);
            s.lockedModel = Put("SellChuteLocked", g.transform, pos, rot);
            var b = LocalBounds(s.openModel);
            var c = g.AddComponent<BoxCollider>();
            c.center = b.center;
            c.size = b.size;
            if (s.cost == 0)
                s.lockedModel.SetActive(false);
            else
                s.openModel.SetActive(false);
        }
        static VolumeProfile Profile()
        {
            const string path = "Assets/Settings/Farm.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!p)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            T Get<T>()
                where T : VolumeComponent
            {
                if (!p.TryGet(out T c))
                {
                    c = p.Add<T>();
                    AssetDatabase.AddObjectToAsset(c, p);
                }
                return c;
            }
            var b = Get<Bloom>();
            b.threshold.Override(1.05f);
            b.intensity.Override(.5f);
            b.scatter.Override(.62f);
            Get<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var c = Get<ColorAdjustments>();
            c.postExposure.Override(.12f);
            c.contrast.Override(9);
            c.saturation.Override(12);
            var v = Get<Vignette>();
            v.intensity.Override(.2f);
            v.smoothness.Override(.5f);
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
