using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Beets
{
    public static class Settings
    {
        static int quality = 2;
        public static int QualityLevel => quality;
        public static bool MenuBlur => quality > 0;
        static readonly float[] grassQ = { .25f, .60f, 1f },
                                beetQ = { .60f, .80f, 1f },
                                scaleQ = { .70f, .85f, 1f },
                                shadowDistQ = { 35f, 55f, 80f };
        static readonly int[] cascadeQ = { 1, 2, 3 }, shadowResQ = { 1024, 2048, 2048 };
        static bool? mobileGpu;
        /// <summary>Detects mobile GPUs even when running the Windows/Linux build through a compatibility layer like DroidDeck.</summary>
        public static bool IsMobileGpu
        {
            get {
                if (mobileGpu.HasValue) return mobileGpu.Value;
                if (Application.isMobilePlatform) return (mobileGpu = true).Value;
                string g = (SystemInfo.graphicsDeviceName ?? "") + " " + (SystemInfo.graphicsDeviceVendor ?? "");
                mobileGpu = g.IndexOf("Adreno", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Turnip", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Mali", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Immortalis", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Xclipse", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("PowerVR", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Freedreno", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("Panfrost", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            g.IndexOf("VirGL", System.StringComparison.OrdinalIgnoreCase) >= 0;
                return mobileGpu.Value;
            }
        }
        static float Get(string k, float d) => PlayerPrefs.GetFloat(k, d);
        public static void Load()
        {
            In.Sensitivity = Get("sens", 1);
            In.InvertY = Get("invert", 0) > 0;
            Player.Fov = Get("fov", 72);
            Sfx.Master = Get("vol", .8f);
            Sfx.MusicVol = Get("music", .5f);
            int defQ = Application.isMobilePlatform ? 0 : (Application.platform == RuntimePlatform.WebGLPlayer || IsMobileGpu) ? 1 : 2;
            Quality(Mathf.Clamp((int)Get("quality", defQ), 0, 2));
            Size(Mathf.Clamp((int)Get("uisize", 1), 0, 2));
        }
        public static void Store()
        {
            if (Game.NoSave) return;
            PlayerPrefs.SetFloat("sens", In.Sensitivity);
            PlayerPrefs.SetFloat("invert", In.InvertY ? 1 : 0);
            PlayerPrefs.SetFloat("fov", Player.Fov);
            PlayerPrefs.SetFloat("vol", Sfx.Master);
            PlayerPrefs.SetFloat("music", Sfx.MusicVol);
            PlayerPrefs.SetFloat("quality", quality);
            PlayerPrefs.SetFloat("uisize", size);
            PlayerPrefs.Save();
        }
        static int size = 1;
        /// <summary>Text has to be a readable size in the hand as well as on a desk, so small screens get a larger interface.</summary>
        public static void Size(int i)
        {
            size = i;
            var d = Hud.I.GetComponent<UIDocument>().panelSettings;
            float h = Screen.dpi > 1 ? Mathf.Min(Screen.width, Screen.height) / Screen.dpi : 9; // inches
            float k = !Application.isMobilePlatform ? 1 : h < 4.2f ? 1.62f : h < 7 ? 1.3f : 1.15f;
            k *= new[] { .85f, 1, 1.25f }[i];
            d.referenceResolution = new Vector2Int(Mathf.RoundToInt(1920 / k), Mathf.RoundToInt(1080 / k));
            Hud.I.Root.EnableInClassList("compact", k > 1.4f);
        }
        public static void Quality(int q)
        {
            q = Mathf.Clamp(q, 0, 2);
            quality = q;
            GrassField.Quality = grassQ[q];
            BeetWorld.Quality = beetQ[q];
            QualitySettings.vSyncCount = 1;
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset a || (a = UniversalRenderPipeline.asset) != null)
            {
                a.renderScale = scaleQ[q];
                a.upscalingFilter = UpscalingFilterSelection.Auto;
                a.shadowDistance = shadowDistQ[q];
                a.shadowCascadeCount = cascadeQ[q];
                a.mainLightShadowmapResolution = shadowResQ[q];
                a.msaaSampleCount = q == 0 ? 1 : (q == 1 || IsMobileGpu) ? 2 : 4;
                foreach (var d in a.rendererDataList)
                    if (d)
                        foreach (var f in d.rendererFeatures)
                            if (f && f.name.Contains("AmbientOcclusion")) f.SetActive(q >= 2);
            }
            if (LayerCull.I) LayerCull.I.Apply(q);
            if (Env.I) Env.I.ApplyShadows();
        }
        public static void Build(VisualElement b, System.Action close)
        {
            VisualElement Row(string icon, string n)
            {
                var r = b.El("set row nav");
                r.pickingMode = PickingMode.Position;
                r.Plate(icon);
                r.Text(n, "l");
                return r;
            }
            void Slide(string icon, string n, float lo, float hi, float v, System.Func<float, string> f, System.Action<float> set)
            {
                var r = Row(icon, n);
                var s = new Slider(lo, hi) { value = v, fill = true };
                r.Add(s);
                var t = r.Text(f(v), "val h");
                s.RegisterValueChangedCallback(e =>
                                               {
                                                   set(e.newValue);
                                                   t.text = f(e.newValue);
                                               });
                Menus.Adjust.Add(r, d => s.value += d * (hi - lo) / 20);
            }
            void Pick(string icon, string n, string[] o, int cur, System.Action<int> set)
            {
                var r = Row(icon, n);
                var seg = r.El("seg row");
                var all = new Label[o.Length];
                void To(int k)
                {
                    cur = k;
                    set(k);
                    for (int j = 0; j < all.Length; j++) all[j].EnableInClassList("on", j == k);
                }
                for (int i = 0; i < o.Length; i++)
                {
                    int k = i;
                    all[i] = seg.Button(o[i], "opt" + (i == cur ? " on" : ""), () => To(k));
                    all[i].RemoveFromClassList("nav");
                }
                void Step(int d)
                {
                    To((cur + d + o.Length) % o.Length);
                    Sfx.Play("click", .4f);
                }
                Menus.Adjust.Add(r, Step);
                r.userData = (System.Action)(() => Step(1));
            }
            string Pc(float v) => Mathf.RoundToInt(v * 100) + "%";
            Slide("accuracy", "Look speed", .1f, 3, In.Sensitivity, v => v.ToString("0.0"), v => In.Sensitivity = v);
            Pick("length", "Invert look", new[] { "Off", "On" }, In.InvertY ? 1 : 0, i => In.InvertY = i == 1);
            Slide("vision", "Field of view", 55, 100, Player.Fov, v => v.ToString("0"), v => Player.Fov = v);
            Slide("sound", "Volume", 0, 1, Sfx.Master, Pc, v => Sfx.Master = v);
            Slide("music", "Music", 0, 1, Sfx.MusicVol, Pc, v => Sfx.MusicVol = v);
            Pick("picture", "Graphics", new[] { "Low", "Medium", "High" }, quality, Quality);
            Pick("text", "Text size", new[] { "Small", "Normal", "Large" }, size, Size);
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer)
                Pick("window", "Window", new[] { "Full screen", "Window" }, Screen.fullScreen ? 0 : 1,
                     i =>
                     {
                         if (i == 0)
                             Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                         else
                             Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
                     });
            b.Button("Done", "btn alt", close);
        }
    }
}
