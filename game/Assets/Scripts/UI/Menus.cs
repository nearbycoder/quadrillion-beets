using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Beets
{
    /// <summary>Title screen, pause, farms and settings, plus moving around any menu with a controller.
    /// The upgrade book is in Book.cs.</summary>
    [DefaultExecutionOrder(60)]
    public partial class Menus : MonoBehaviour
    {
        public static Menus I;
        VisualElement main, menu, pause, settings, confirm, farms;
        VisualElement flashEl, fadeEl, warmFontEl;
        DepthOfField blurDof;
        int warmFrames;
        bool warmDone;
        Game G;
        VisualElement Root => Hud.I.Root;
        float camT;
        public bool Open => menu != null || pause != null || settings != null || confirm != null || farms != null;
        void Awake() => I = this;
        void OnDestroy()
        {
            In.Unplugged -= Unplugged;
            RenderPipelineManager.endCameraRendering -= OnWarmCamera;
        }
        void Start()
        {
            G = Game.I;
            Ui.Warm();
            map = Resources.Load<Texture2D>("World/map");
            flashEl = Root.Q("flash");
            fadeEl = Root.Q("fade");
            blur = new GameObject("Menu blur").AddComponent<Volume>();
            blur.isGlobal = true;
            blur.priority = 50;
            blur.weight = 0;
            blurDof = blur.profile.Add<DepthOfField>(true);
            blurDof.mode.value = DepthOfFieldMode.Gaussian;
            blurDof.gaussianStart.value = 0;
            blurDof.gaussianEnd.value = .1f;
            ring = Root.El("ring padonly");
            ring.style.opacity = 0;
            Settings.Load();
            ApplyBlurQuality();
            WarmStartup();
            Title();
            In.Unplugged += Unplugged;
        }
        public void ApplyBlurQuality()
        {
            if (!blurDof) return;
            bool hq = Settings.HighQualityBlur;
            blurDof.highQualitySampling.value = hq;
            blurDof.gaussianMaxRadius.value = hq ? 1.5f : 1f;
            if (!Settings.MenuBlur && blur && warmFrames == 0) blur.weight = 0;
        }
        /// <summary>Compiles the menu DoF pipeline and populates dynamic SDF font atlases during startup instead of hitching on first menu open.</summary>
        void WarmStartup()
        {
            warmFrames = 2;
            if (Settings.MenuBlur)
            {
                blurDof.gaussianMaxRadius.value = .5f;
                blur.weight = 1;
            }
            const string glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:/-+%!?'\"()\u00d7";
            warmFontEl = Root.El();
            warmFontEl.style.position = Position.Absolute;
            warmFontEl.style.width = 2;
            warmFontEl.style.height = 2;
            warmFontEl.style.overflow = Overflow.Hidden;
            warmFontEl.style.opacity = .002f;
            warmFontEl.Text(glyphs).style.fontSize = 14;
            warmFontEl.Text(glyphs, "h").style.fontSize = 14;
            RenderPipelineManager.endCameraRendering += OnWarmCamera;
        }
        void OnWarmCamera(ScriptableRenderContext _, Camera cam)
        {
            if (warmFrames <= 0 || cam != Camera.main) return;
            if (--warmFrames == 0)
            {
                RenderPipelineManager.endCameraRendering -= OnWarmCamera;
                warmDone = true;
            }
        }

        void Cursor(bool free)
        {
            UnityEngine.Cursor.lockState = free || In.Device == Device.Touch ? CursorLockMode.None : CursorLockMode.Locked;
            UnityEngine.Cursor.visible = free && In.Arrow;
            hadLock = false;
            if (!free) In.Hush();
        }
        bool hadLock;
        /// <summary>A browser gives the pointer back on Escape without telling the game, and only takes it again on a click.</summary>
        void WebPointer()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer || In.Device != Device.Keys || G.InMenu || Open) return;
            bool locked = UnityEngine.Cursor.lockState == CursorLockMode.Locked;
            if (hadLock && !locked)
                Pause();
            else if (!locked && UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true)
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            hadLock = locked;
        }

        // ---- how menus appear ------------------------------------------------------------------
        Volume blur;
        /// <summary>A layer over the game. It fades in, and whatever sits on it pops into place.</summary>
        VisualElement Veil(string cls = "", string name = null)
        {
            var v = Root.El(("fill veil pre " + cls).Trim(), name);
            v.pickingMode = PickingMode.Position;
            v.schedule.Execute(() => v.RemoveFromClassList("pre")).StartingIn(15);
            return v;
        }
        VisualElement Box(VisualElement veil, string title, string name = null)
        {
            var b = veil.El("panel box", name);
            b.Ribbon(title);
            return b;
        }
        static void Close(ref VisualElement e)
        {
            e?.RemoveFromHierarchy();
            e = null;
        }

        // ---- controller focus ------------------------------------------------------------------
        VisualElement at, hints, hintsFor, ring, lastTop;
        /// <summary>A page from outside this class, such as the credits, that also needs its buttons to work.</summary>
        public VisualElement Extra;
        VisualElement Top => confirm ?? settings ?? farms ?? pause ?? menu ?? Extra ?? main;
        /// <summary>Where the player was on each page, so going back does not lose their place.</summary>
        readonly ConditionalWeakTable<VisualElement, VisualElement> places = new ConditionalWeakTable<VisualElement, VisualElement>();
        readonly ConditionalWeakTable<VisualElement, System.Action> hovered = new ConditionalWeakTable<VisualElement, System.Action>();
        /// <summary>Rows that left and right change in place.</summary>
        public static readonly ConditionalWeakTable<VisualElement, System.Action<int>> Adjust =
            new ConditionalWeakTable<VisualElement, System.Action<int>>();

        /// <summary>The line at the bottom that says which controller button does what on this page.</summary>
        void Hints(VisualElement top)
        {
            if (hints == null) hints = Root.El("hints padonly");
            if (top == hintsFor) return;
            hintsFor = top;
            hints.Clear();
            hints.Show(top != null);
            if (top == null) return;
            ring.BringToFront();
            hints.BringToFront();
            flashEl?.BringToFront();
            fadeEl?.BringToFront();
            void H(string k, string t)
            {
                hints.Text(In.Pad(k), "pic");
                hints.Text(t, "h");
            }
            if (top == menu)
            {
                if (tab == "Guide" || tab == "Awards")
                    H("[MOUSE]", "Scroll");
                else if (tab != "Map")
                    H("[OK]", "Buy");
                H("[PREV][NEXT]", "Change page");
                H("[BACK]", "Close");
                return;
            }
            H("[OK]", "Select");
            if (top == settings) H("[ADJUST]", "Change");
            if (top == pause)
                H("[BACK]", "Resume");
            else if (top != main && top != Extra)
                H("[BACK]", "Back");
        }
        void Unplugged()
        {
            if (!G.InMenu && !Open && !Cine.Playing && Extra == null && In.Bot == null) Pause();
        }
        static bool Usable(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 0;
        VisualElement Default(VisualElement top)
        {
            if (places.TryGetValue(top, out var was) && was.panel != null && Usable(was)) return was;
            var all = top.Query(null, "nav").Where(Usable).ToList();
            return all.FirstOrDefault(e => e.ClassListContains("first")) ??
                   all.FirstOrDefault(e => e.ClassListContains("tabb") && e.ClassListContains("on")) ?? all.FirstOrDefault();
        }
        void Focus(VisualElement e)
        {
            at?.RemoveFromClassList("focus");
            at = e;
            if (e == null) return;
            e.AddToClassList("focus");
            if (Top is VisualElement t)
            {
                places.Remove(t);
                places.Add(t, e);
            }
            for (var p = e.parent; p != null; p = p.parent)
                if (p is ScrollView v)
                {
                    v.ScrollTo(e);
                    break;
                }
            hovered.TryGetValue(e, out var h);
            h?.Invoke();
        }
        void Navigate()
        {
            var top = Top;
            Hints(top);
            if (top != null && In.Device != Device.Touch && UnityEngine.Cursor.lockState != CursorLockMode.Locked)
                UnityEngine.Cursor.visible = In.Arrow;
            if (top == null || In.Device != Device.Pad)
            {
                if (at != null) Focus(null);
                return;
            }
            if (at != null && (at.panel == null || !top.Contains(at)))
            {
                at.RemoveFromClassList("focus");
                at = null;
            }
            var d = In.Nav;
            if (at == null)
                Focus(Default(top));
            else if (d.x != 0 && Adjust.TryGetValue(at, out var change))
                change(d.x);
            else if (d != Vector2Int.zero)
            {
                Vector2 c = at.worldBound.center, dir = new Vector2(d.x, -d.y);
                VisualElement best = null;
                float score = 1e9f;
                foreach (var e in top.Query(null, "nav").ToList())
                {
                    if (e == at || !Usable(e)) continue;
                    Vector2 v = e.worldBound.center - c;
                    float ahead = Vector2.Dot(v, dir), side = Mathf.Abs(Vector2.Dot(v, new Vector2(dir.y, dir.x)));
                    if (ahead < 4) continue;
                    float k = ahead + side * 2.4f;
                    if (k < score)
                    {
                        score = k;
                        best = e;
                    }
                }
                if (best != null)
                {
                    Focus(best);
                    Sfx.Play("hover", .3f);
                }
            }
            if (Mathf.Abs(In.Reel) > .2f && top.Q<ScrollView>() is ScrollView long_)
                long_.scrollOffset -= new Vector2(0, In.Reel * 1500 * Time.unscaledDeltaTime);
            if (In.Submit && at?.userData is System.Action a) a();
            if (In.BackDown && Extra == null && top != main) Back();
            if (menu != null && top == menu && In.Page != 0)
            {
                int i = System.Array.IndexOf(tabs, tab);
                Tab(tabs[(i + In.Page + tabs.Length) % tabs.Length]);
                Sfx.Play("click", .4f);
            }
        }
        /// <summary>A glowing ring glides to whatever the controller has selected.</summary>
        void Ring()
        {
            bool on = at != null && at.panel != null && !at.ClassListContains("item") && Usable(at);
            float dt = Time.unscaledDeltaTime;
            float target = on ? 1 : 0;
            if (ring.style.opacity.value != target)
                ring.style.opacity = Mathf.MoveTowards(ring.style.opacity.value, target, dt * 9);
            if (!on) return;
            var r = Root.WorldToLocal(at.worldBound);
            float k = ringAt.width < 1 || ring.style.opacity.value < .2f ? 1 : 1 - Mathf.Exp(-dt * 26);
            ringAt = new Rect(Vector2.Lerp(ringAt.position, r.position, k), Vector2.Lerp(ringAt.size, r.size, k));
            float m = 10 + Mathf.Sin(Time.unscaledTime * 5) * 1.2f;
            ring.style.left = ringAt.x - m;
            ring.style.top = ringAt.y - m;
            ring.style.width = ringAt.width + m * 2;
            ring.style.height = ringAt.height + m * 2;
        }
        Rect ringAt;

        void Back()
        {
            Sfx.Play("close", .4f);
            if (confirm != null)
                Close(ref confirm);
            else if (settings != null)
                CloseSettings();
            else if (farms != null)
                Close(ref farms);
            else if (menu != null)
                CloseMenu();
            else if (pause != null)
                Resume();
        }
        bool wasOpen;
        void Update()
        {
            if (warmDone)
            {
                warmDone = false;
                ApplyBlurQuality();
                if (!Open) blur.weight = 0;
                warmFontEl?.RemoveFromHierarchy();
                warmFontEl = null;
            }
            Navigate();
            bool open = Open;
            if (warmFrames == 0)
            {
                float wantBlur = open && Settings.MenuBlur ? 1 : 0;
                if (blur.weight != wantBlur) blur.weight = Mathf.MoveTowards(blur.weight, wantBlur, Time.unscaledDeltaTime * 6);
            }
            if (open != wasOpen)
            {
                wasOpen = open;
                Hud.I.SetUnderMenu(open);
                main?.EnableInClassList("under", open);
            }
            if (G.InMenu)
            {
                MenuCam();
                return;
            }
            WebPointer();
            if (Extra != null) return;
            if (Cine.Playing && !open)
            {
                if (In.EscDown) Pause();
                return;
            }
            if (In.EscDown)
            {
                if (open)
                    Back();
                else
                    Pause();
            }
            else if (In.TabDown && pause == null && settings == null)
            {
                if (menu != null)
                    CloseMenu();
                else
                    OpenMenu(tab == "Map" ? "Player" : tab);
            }
            else if (In.MapDown && pause == null && settings == null && (menu == null || In.Device != Device.Pad))
            {
                if (menu != null)
                    CloseMenu();
                else
                    OpenMenu("Map");
            }
            if (menu != null && tab == "Map") Pins();
        }
        void LateUpdate() => Ring();
        void OnApplicationFocus(bool f)
        {
            if (!f && G && !G.InMenu && !Open && In.Bot == null && !Application.isEditor) Pause();
        }

        // ---- title ---------------------------------------------------------------------------
        static string Summary(SaveData s) => $"{s.sold.Sum(x => (long)x) * 100 / Game.I.Beets.N}% harvested   {(int)s.time / 3600}h {(int)s.time / 60 % 60}m" +
                                             (s.ngplus > 0 ? $"   NG+{s.ngplus}" : s.finished ? "   Finished" : "");
        public void Title()
        {
            Cine.Abort();
            GetComponent<Tips>()?.Clear();
            G.InMenu = true;
            G.Paused = false;
            Time.timeScale = 1;
            Close(ref pause);
            HideBook();
            Hud.I.ShowHud(false);
            Cursor(true);
            Close(ref main);
            main = Root.El("fill pre side", "main");
            var m = main;
            m.schedule.Execute(() => m.RemoveFromClassList("pre")).StartingIn(60);
            main.El("fill shade");
            var l = main.El("left");
            l.El("logo").style.backgroundImage = Ui.Tex("logo");
            var s = G.Peek();
            if (s != null)
                l.Item("play", "Continue", $"Farm {Game.Slot + 1}   {Summary(s)}", () => Go(G.Continue)).AddToClassList("first");
            l.Item("sprout", "New game", null,
                   () =>
                   {
                       int free = -1;
                       for (int i = Game.Slots - 1; i >= 0; i--)
                           if (G.Peek(i) == null) free = i;
                       if (free < 0)
                           Farms();
                       else
                       {
                           Game.Slot = free;
                           Go(() => G.NewGame());
                       }
                   });
            if (s != null) l.Item("farm", "My farms", null, Farms);
            if (s != null && s.finished)
                l.Item("again", "New game +", null,
                       () => Ask("New game +", "Replant everything and keep your upgrades, tools and souls. Beets sell for 25% more.",
                                 "Replant", () => Go(() => G.NewGame(true))));
            l.Item("gear", "Settings", null, OpenSettings);
            if (Application.platform != RuntimePlatform.Android) l.Item("coffee", "Buy me a coffee", null, Coffee);
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) l.Item("exit", "Quit", null, Application.Quit);
            main.Text($"v{Application.version}", "foot");
            flashEl?.BringToFront();
            fadeEl?.BringToFront();
        }
        public static void Coffee() => Application.OpenURL("https://buymeacoffee.com/nearbycoder");
        /// <summary>Pick one of the three farms, or clear one to start again.</summary>
        void Farms()
        {
            Close(ref farms);
            farms = Veil();
            var b = Box(farms, "My farms", "farms");
            var row = b.El("row plots");
            for (int i = 0; i < Game.Slots; i++)
            {
                int k = i;
                var s = G.Peek(i);
                var r = row.El("plot" + (k == Game.Slot && s != null ? " on" : ""));
                var shot = r.El("shot");
                if (s != null && Thumb.Load(k) is Texture2D t)
                    shot.style.backgroundImage = t;
                else
                    shot.Icon(s == null ? "sprout" : "farm");
                r.Text("Farm " + (k + 1), "n h");
                r.Text(s == null ? "Empty field" : Summary(s), "s");
                void Start()
                {
                    Game.Slot = k;
                    Close(ref farms);
                    Go(() => G.NewGame());
                }
                var go = r.Wide(s == null ? "sprout" : "play", s == null ? "Plant" : "Play", "alt",
                                () =>
                                {
                                    if (s == null)
                                        Start();
                                    else
                                    {
                                        Game.Slot = k;
                                        Close(ref farms);
                                        Go(G.Continue);
                                    }
                                });
                if (k == Game.Slot) go.AddToClassList("first");
                if (s != null)
                    r.Button("Start over", "link",
                             () => Ask($"Clear farm {k + 1}?", "Everything on this farm will be lost.", "Start over", Start));
            }
            b.Button("Back", "btn dim", Back);
        }
        void Dev() => Close(ref main);
        void Go(System.Action a)
        {
            Close(ref main);
            Close(ref confirm);
            Cursor(false);
            a();
            PrewarmBook();
            Hud.I.ShowHud(true);
            Hud.I.FadeTo(1);
            Root.schedule.Execute(() => Hud.I.FadeTo(0)).StartingIn(150);
        }
        void MenuCam()
        {
            var c = Camera.main;
            if (!c) return;
            camT += Time.deltaTime;
            float a = .55f + Mathf.Sin(camT * .05f) * .35f;
            Vector3 f = new Vector3(-26, 0, 60);
            Vector3 p = f + new Vector3(Mathf.Sin(a + 2.6f) * 22, 0, Mathf.Cos(a + 2.6f) * 22);
            p.y = G.W.Height(p.x, p.z) + 4.2f;
            f.y = G.W.Height(f.x, f.z) + 2.8f;
            c.transform.position = p;
            c.transform.rotation = Quaternion.LookRotation(f - p) * Quaternion.Euler(0, -14, 0);
            c.fieldOfView = 55;
        }
        void Ask(string t, string s, string ok, System.Action yes)
        {
            confirm = Veil();
            var b = Box(confirm, t);
            b.Text(s, "text");
            var r = b.El("row pair");
            r.Button("Cancel", "btn dim first", Back);
            r.Button(ok, "btn",
                     () =>
                     {
                         Close(ref confirm);
                         yes();
                     });
        }

        // ---- pause ------------------------------------------------------------------------------
        public void Pause()
        {
            if (Game.NoSave)
                Thumb.Take();
            else
                G.Save();
            G.Paused = true;
            Time.timeScale = 0;
            Cursor(true);
            pause = Veil("side", "pause");
            pause.El("fill shade");
            var b = pause.El("left");
            b.Text("Paused", "title h");
            b.Item("play", "Resume", null, Resume).AddToClassList("first");
            b.Item("gear", "Settings", null, OpenSettings);
            b.Item("help", "I'm stuck", "Puts you back on safe ground",
                   () =>
                   {
                       Resume();
                       G.Player.Unstuck();
                   });
            b.Item("home", "Back to the hub", null,
                   () =>
                   {
                       Resume();
                       Hud.I.Fade(() => G.Player.Place(G.Flags.Any(f => f.StartsWith("gate")) ? G.W.OnGround(-30, 0) : G.Player.Spawn, 90));
                   });
            b.Item("exit", "Save and quit", null,
                   () =>
                   {
                       G.Paused = false;
                       G.Save(true);
                       Title();
                   });

            var c = pause.El("panel status");
            c.Text("Next up", "cap h");
            foreach (var q in G.Goals())
            {
                var r = c.El("row todo");
                r.Plate(q.icon);
                r.Text(In.Lines(q.text), "t");
            }
            c.Text("This farm", "cap h");
            var g = c.El("row facts");
            void Fact(string icon, string v, string n)
            {
                var f = g.El("fact");
                f.Plate(icon);
                f.Text(v, "v h");
                f.Text(n, "s");
            }
            long sold = G.Beets.Sold.Sum(x => (long)x);
            Fact("beet", $"{sold * 100 / G.Beets.N}%", "harvested");
            Fact("duration", $"{(int)G.PlayTime / 3600}h {(int)G.PlayTime / 60 % 60}m", "on the farm");
            Fact("trophy", $"{G.Ach.Count}/{Achievements.All.Length}", "awards");
        }
        void Resume()
        {
            Close(ref pause);
            G.Paused = false;
            Time.timeScale = 1;
            Cursor(false);
        }
        void OpenSettings()
        {
            Close(ref settings);
            settings = Veil();
            Settings.Build(Box(settings, "Settings", "settings"), Back);
        }
        void CloseSettings()
        {
            Close(ref settings);
            Settings.Store();
        }
    }
}
