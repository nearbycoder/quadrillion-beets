using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beets
{
    /// <summary>
    /// How the game sits on a phone or tablet. Held sideways it fills the screen. Held upright, such as an iPad, or an
    /// iPhone Duo half folded like a laptop, the game takes the top and the rest becomes a deck with the controls and a map.
    /// It also keeps the interface clear of cameras and folds.
    /// </summary>
    [DefaultExecutionOrder(-65)]
    public class Deck : MonoBehaviour
    {
        static Deck I;
        static float share = 1;
        /// <summary>Whether there is a deck below the game.</summary>
        public static bool Upright => share < 1;
        /// <summary>The part of the screen the game is drawn on, in pixels.</summary>
        public static Vector2 Size => new Vector2(Screen.width, Screen.height * share);
        /// <summary>Where the touch controls go.</summary>
        public static VisualElement Box => Upright ? I.box : null;
        /// <summary>The map, while there is one to tap.</summary>
        public static VisualElement Map => Upright && I.mapOn ? I.window : null;

        const float W = 1600, H = W * 606 / 962; // the map is larger than the window it shows through
        VisualElement root, box, window, sheet, me, field, goal, money, bag;
        readonly List<VisualElement> goals = new List<VisualElement>();
        int w, h;
        float yMax;
        float goalT, lookT;
        bool mapOn;

        void Awake()
        {
            I = this;
            share = 1;
            corner = null;
        }
        void Update()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            root = Hud.I.Root;
            if (w != Screen.width || h != Screen.height || yMax != Screen.safeArea.yMax) Fit();
            if ((lookT -= Time.unscaledDeltaTime) < 0) Look();
            Clear();
            if (Upright) Follow();
        }
        /// <summary>The screen changed shape: turned, folded, unfolded, or put next to another app.</summary>
        void Fit()
        {
            w = Screen.width;
            h = Screen.height;
            yMax = Screen.safeArea.yMax;
            bool up = h > w * 1.05f;
            float top = h - Screen.safeArea.yMax;
            share = up ? Mathf.Min(.5f, (w * .75f + top) / h) : 1; // the fold is exactly half way
            root.style.flexGrow = 0;
            root.style.bottom = StyleKeyword.Auto;
            root.style.height = Length.Percent(100 * share);
            root.EnableInClassList("upright", up);
            if (up && box == null) Build();
            box?.Show(up);
            (up ? box : root.Q("hud")).Add(root.Q("tools"));
            if (up) box.style.height = Length.Percent(100 * (1 - share) / share);
            box?.EnableInClassList("tall", up && h * (1 - share) > w * 1.1f); // a phone, with room to spare below the map
            Camera.main.rect = new Rect(0, 1 - share, 1, share);
            lookT = 0;
            Settings.Fit();
        }

        // ---- cameras and folds ------------------------------------------------------------------
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern bool BeetsRegion(int kind, float[] share);
#else
        static bool BeetsRegion(int kind, float[] share) => false;
#endif
        readonly float[] part = new float[4];
        static Rect? corner;
        /// <summary>An iPhone Duo's outer camera only takes a corner, so the rest of that side can be used.</summary>
        public static Rect Safe
        {
            get {
                var s = Screen.safeArea;
                return corner == null ? s : new Rect(0, s.y, Screen.width, s.height);
            }
        }
        /// <summary>How far menus have to stay from the sides, in pixels.</summary>
        public static float Edge => Mathf.Max(Safe.xMin, Screen.width - Safe.xMax) * .85f;
        void Look()
        {
            lookT = .5f;
            corner = BeetsRegion(0, part) ? new Rect(part[0], part[1], part[2], part[3]) : (Rect?)null;
            root.EnableInClassList("creased", BeetsRegion(1, part) && part[3] > part[2]);
        }
        void Clear()
        {
            float k = root.resolvedStyle.width, e = Edge * k / Mathf.Max(Screen.width, 1);
            if (float.IsNaN(e)) return;
            var c = corner ?? default;
            float gap = c.width * k; // the width of the corner, for whatever is in it
            bool left = c.x < .5f, top = c.y < .5f;
            float At(bool l, bool t) => corner != null && l == left && t == top ? gap : 0;
            float drop = c.height * h / Mathf.Max(Screen.width, 1) * k; // and its height
            if (field == null)
            {
                field = root.Q("field");
                goal = root.Q("goal");
                money = root.Q("money");
                bag = root.Q("bag");
            }
            field.style.marginLeft = goal.style.marginLeft = At(true, true);
            money.style.marginTop = At(false, true) > 0 ? drop - 20 : 0;
            if (box != null) box.style.paddingBottom = Screen.safeArea.yMin * k / Mathf.Max(Screen.width, 1);
            if (!Upright)
            {
                bag.style.marginLeft = At(true, false);
                float up = At(false, false) > 0 ? 40 - drop : 0;
                if (root.Q("touch") is VisualElement pad)
                    foreach (var b in pad.Children())
                        if (b.name != "t-pause" && b.ClassListContains("tbtn")) b.style.translate = new Translate(0, up);
            }
            foreach (var v in root.Children())
                if (v.ClassListContains("side"))
                    foreach (var i in v.Children())
                    {
                        if (!i.ClassListContains("fill")) i.style.marginLeft = i.style.marginRight = Mathf.Max(0, e - 20);
                    }
                else if (v.ClassListContains("veil"))
                {
                    v.style.paddingTop = Upright ? (h - yMax) * k / Mathf.Max(Screen.width, 1) : 0;
                    v.style.paddingLeft = e + At(true, false);
                    v.style.paddingRight = e + At(false, false);
                    if (v.Q(null, "tabs") is VisualElement tabs)
                    {
                        tabs.style.paddingLeft = At(true, true);
                        tabs.style.paddingRight = At(false, true);
                    }
                }
        }

        // ---- the deck ---------------------------------------------------------------------------
        void Build()
        {
            box = root.El("deck");
            box.SendToBack();
            var beets = Resources.Load<Texture2D>("Icons/beets");
            box.generateVisualContent += x => Pattern(x, beets);
            window = box.El("window");
            sheet = window.El("sheet");
            sheet.style.width = W;
            sheet.style.height = H;
            sheet.style.backgroundImage = Resources.Load<Texture2D>("World/map");
            for (int i = 0; i < 2; i++)
            {
                var p = window.El("pin goal");
                p.Icon("star");
                goals.Add(p);
            }
            me = window.El("pin arrow");
            me.Icon("arrow", "icon arrow");
        }
        static void Pattern(MeshGenerationContext x, Texture2D t)
        {
            const float size = 170;
            var r = x.visualElement.contentRect;
            int nx = Mathf.CeilToInt(r.width / size), ny = Mathf.CeilToInt(r.height / size);
            if (nx < 1 || ny < 1 || nx * ny > 4000) return;
            var m = x.Allocate(nx * ny * 4, nx * ny * 6, t);
            for (int i = 0; i < nx * ny; i++)
            {
                for (int c = 0; c < 4; c++)
                {
                    var q = new Vector2(c % 2, c / 2);
                    m.SetNextVertex(new Vertex
                    {
                        position = new Vector3((i % nx + q.x) * size, (i / nx + q.y) * size, Vertex.nearZ),
                        uv = m.uvRegion.position + Vector2.Scale(new Vector2(q.x, 1 - q.y), m.uvRegion.size),
                        tint = new Color32(255, 120, 170, 24)
                    });
                }
                foreach (int c in new[] { 0, 1, 2, 2, 1, 3 }) m.SetNextIndex((ushort)(i * 4 + c));
            }
        }
        static Vector2 At(Vector3 p)
        {
            var r = Game.I.W.Meta.mapRect;
            return new Vector2(Mathf.InverseLerp(r.x0, r.x1, p.x) * W, (1 - Mathf.InverseLerp(r.z0, r.z1, p.z)) * H);
        }
        /// <summary>The land around the player, with the goals held at the edge when they are further away.</summary>
        void Follow()
        {
            var G = Game.I;
            Vector3 p = G.Player.transform.position;
            mapOn = !G.InMenu && !Cine.Playing && p.y > -15 && p.x < 150;
            window.EnableInClassList("off", !mapOn);
            box.EnableInClassList("idle", G.InMenu);
            box.EnableInClassList("nopad", In.Device != Device.Touch);
            var s = new Vector2(window.resolvedStyle.width, window.resolvedStyle.height);
            if (!mapOn || !(s.x > 1)) return;
            Vector2 at = At(p), o = s / 2 - at;
            o = new Vector2(Mathf.Clamp(o.x, s.x - W, 0), Mathf.Clamp(o.y, s.y - H, 0));
            sheet.style.left = o.x;
            sheet.style.top = o.y;
            me.style.left = at.x + o.x;
            me.style.top = at.y + o.y;
            me.style.rotate = new Rotate(G.Player.Yaw);
            if ((goalT -= Time.unscaledDeltaTime) > 0) return;
            goalT = .1f;
            var l = G.Goals();
            for (int i = 0; i < goals.Count; i++)
            {
                bool any = i < l.Count && l[i].at != null;
                goals[i].Show(any);
                if (!any) continue;
                var q = At(Route.To(p, l[i].at.Value)) + o;
                goals[i].style.left = Mathf.Clamp(q.x, 30, s.x - 30);
                goals[i].style.top = Mathf.Clamp(q.y, 30, s.y - 30);
                goals[i][0].style.backgroundImage = Ui.Tex(l[i].icon);
            }
        }
    }
}
