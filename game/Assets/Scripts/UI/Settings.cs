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
        public static bool HighQualityBlur => quality >= 2;
        static readonly float[] grassQ = { .30f, .70f, 1f, 1.20f },
                                beetQ = { .65f, .85f, 1f, 1.25f },
                                scaleQ = { .75f, .90f, 1f, 1f },
                                shadowDistQ = { 40f, 60f, 85f, 110f };
        static readonly int[] cascadeQ = { 1, 2, 3, 4 },
                              shadowResQ = { 1024, 2048, 2048, 4096 },
                              msaaQ = { 1, 2, 4, 4 };
        static float Get(string k, float d) => PlayerPrefs.GetFloat(k, d);
        public static void Load()
        {
            In.Sensitivity = Get("sens", 1);
            In.InvertY = Get("invert", 0) > 0;
            Player.Fov = Get("fov", 72);
            Sfx.Master = Get("vol", .8f);
            Sfx.MusicVol = Get("music", .5f);
            Rate(Mathf.Clamp((int)Get("rate", 0), 0, 1));
            int defQ = Phone ? Pace.Suits : Application.isMobilePlatform ? 0 : Game.Web || Game.Console ? 1 : 2;
            Quality(Mathf.Clamp((int)Get("quality", defQ), 0, 3));
            Size(Mathf.Clamp((int)Get("uisize", 1), 0, 2));
            loaded = true;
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
            PlayerPrefs.SetFloat("rate", rate);
            PlayerPrefs.Save();
        }
        /// <summary>The iPhone and iPad app. The Android app has its own tuning and uses the ordinary settings.</summary>
        public static bool Phone => Application.platform == RuntimePlatform.IPhonePlayer;
        /// <summary>An app for a phone or tablet, as opposed to a phone's browser.</summary>
        public static bool App => Application.isMobilePlatform && !Game.Web;
        static int rate;
        static void Rate(int i)
        {
            rate = i;
            if (Phone) Application.targetFrameRate = Pace.Target = i == 1 ? 120 : 60;
        }
        static int size = 1;
        static bool loaded;
        /// <summary>The screen changed shape, so the interface may need to be larger or smaller.</summary>
        public static void Fit()
        {
            if (loaded) Size(size);
        }
        /// <summary>Text has to be a readable size in the hand as well as on a desk, so small screens get a larger interface.</summary>
        public static void Size(int i)
        {
            size = i;
            var d = Hud.I.GetComponent<UIDocument>().panelSettings;
            var px = Deck.Size;
            if (px.x < 1 || px.y < 1) return;
            float h = Screen.dpi > 1 ? Mathf.Min(px.x, px.y) / Screen.dpi : 9; // inches
            float k = Game.Console ? 1.15f : !Application.isMobilePlatform ? 1 : h < 4.2f ? 1.62f : h < 7 ? 1.3f : 1.15f;
            k *= new[] { .85f, 1, 1.25f }[i];
            var r = new Vector2(1920, 1080) / k;
            // The interface covers the deck too, but has to be sized for the part the game is on.
            float scale = Mathf.Pow(px.x / r.x, 1 - d.match) * Mathf.Pow(px.y / r.y, d.match);
            if (Deck.Upright) r = new Vector2(Screen.width, Screen.height) / scale;
            Hud.I.Root.EnableInClassList("narrow", Phone && (px.x - 2 * Deck.Edge) / scale < 1370);
            Hud.I.Root.EnableInClassList("square", Phone && px.x / px.y < 1.75f);
            d.referenceResolution = Vector2Int.RoundToInt(r);
            Hud.I.Root.EnableInClassList("compact", k > 1.4f);
        }
        public static void Quality(int q)
        {
            q = Mathf.Clamp(q, 0, 3);
            quality = q;
            GrassField.Quality = grassQ[q];
            BeetWorld.Quality = beetQ[q];
            QualitySettings.vSyncCount = 1;
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset a || (a = UniversalRenderPipeline.asset) != null)
            {
                if (Phone)
                {
                    Pace.Cap(a, new[] { .6f, .75f, .9f, 1f }[q]);
                    a.shadowDistance = new[] { 35, 60, 95, 110 }[q];
                    a.shadowCascadeCount = Mathf.Min(q + 2, 4);
                    a.mainLightShadowmapResolution = q == 0 ? 1024 : q == 1 ? 2048 : 4096;
                }
                else
                {
                    a.renderScale = scaleQ[q];
                    a.upscalingFilter = UpscalingFilterSelection.Auto;
                    a.shadowDistance = shadowDistQ[q];
                    a.shadowCascadeCount = cascadeQ[q];
                    a.mainLightShadowmapResolution = shadowResQ[q];
                    a.msaaSampleCount = msaaQ[q]; // iOS fixes this when it makes the screen, before the settings are read
                }
                foreach (var d in a.rendererDataList)
                    if (d)
                        foreach (var f in d.rendererFeatures)
                            if (f && f.name.Contains("AmbientOcclusion")) f.SetActive(q >= 2);
            }
            if (LayerCull.I) LayerCull.I.Apply(q);
            if (Env.I) Env.I.ApplyShadows();
            if (Menus.I) Menus.I.ApplyBlurQuality();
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
            Pick("picture", "Graphics", new[] { "Low", "Medium", "High", "Ultra" }, quality, Quality);
            Pick("text", "Text size", new[] { "Small", "Normal", "Large" }, size, Size);
            if (Phone && Screen.currentResolution.refreshRateRatio.value > 100)
                Pick("speed", "Frame rate", new[] { "60", "120" }, rate, Rate);
            if (!Application.isMobilePlatform && !Game.Web && !Game.Console)
                Pick("window", "Window", new[] { "Full screen", "Window" }, Screen.fullScreen ? 0 : 1,
                     i =>
                     {
                         if (i == 0)
                             Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                         else
                             Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
                     });
            var actions = Phone ? b.El("row pair") : b;
            if (App)
                actions.Button("Privacy policy", "btn dim",
                    () => Application.OpenURL("https://nearbycoder.github.io/quadrillion-beets/privacy/"));
            actions.Button("Done", "btn alt", close);
        }
    }
}
