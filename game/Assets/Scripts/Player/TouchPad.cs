using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Beets
{
    /// <summary>On-screen controls. Left thumb walks, right thumb looks, and the buttons sit under the right thumb.</summary>
    [DefaultExecutionOrder(-60)]
    public class TouchPad : MonoBehaviour
    {
        public static Vector2 Move, Look;
        public static bool Run;
        static readonly HashSet<string> held = new HashSet<string>(), down = new HashSet<string>();
        public static bool Held(string b) => held.Contains(b);
        public static bool Down(string b) => down.Contains(b);

        class Finger
        {
            public string on;
            public Vector2 from, last;
        }
        readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
        readonly Dictionary<string, VisualElement> buttons = new Dictionary<string, VisualElement>();
        VisualElement pad, stick, knob;
        bool shown;

        void Build()
        {
            pad = Hud.I.Root.Q("hud").El("fill", "touch");
            stick = pad.El("stick hide");
            knob = stick.El("knob");
            void B(string id, string icon, string cls = "")
            {
                var b = pad.El("tbtn " + cls, "t-" + id);
                b.Icon(icon);
                buttons[id] = b;
            }
            B("fire", "beet", "big");
            B("jump", "jump");
            B("use", "hold");
            B("alt", "capacity");
            B("vision", "vision", "small");
            B("pause", "pause", "small");
            Settle();
        }
        bool deck;
        /// <summary>The controls have the lower half of the screen to themselves when it is held upright.</summary>
        void Settle()
        {
            deck = Deck.Upright;
            (Deck.Box ?? Hud.I.Root.Q("hud")).Add(pad);
            fingers.Clear();
            held.Clear();
            Move = Vector2.zero;
            Run = false;
            foreach (var b in buttons.Values) b.RemoveFromClassList("on");
            Rest();
        }
        /// <summary>Nothing is on the stick. On the deck it waits in its place; over the game it would only be in the way.</summary>
        void Rest()
        {
            if (stick == null) return;
            stick.Show(deck);
            stick.RemoveFromClassList("held");
            stick.style.left = stick.style.top = StyleKeyword.Null;
            knob.style.translate = new Translate(0, 0);
        }
        void Update()
        {
            In.Track();
            down.Clear();
            Look = Vector2.zero;
            var G = Game.I;
            bool on = In.Device == Device.Touch && G && !G.InMenu && !G.Paused && !Menus.I.Open;
            if (on && pad == null) Build();
            if (pad != null && on != shown)
            {
                shown = on;
                pad.Show(on);
                Hud.I.Root.EnableInClassList("touch", In.Device == Device.Touch);
            }
            if (pad != null && deck != Deck.Upright) Settle();
            var ts = Touchscreen.current;
            if (!on || ts == null)
            {
                if (fingers.Count > 0) Settle();
                return;
            }
            buttons["use"].Show(Hud.I.HasPrompt);
            buttons["vision"].Show(G.Lv("vision") > 0);
            buttons["alt"].Show(G.Player.belt.Tool != "Hand");
            foreach (TouchControl t in ts.touches)
            {
                var ph = t.phase.ReadValue();
                int id = t.touchId.ReadValue();
                Vector2 p = t.position.ReadValue();
                if (ph == TouchPhase.Began)
                    Begin(id, p);
                else if (ph == TouchPhase.Moved || ph == TouchPhase.Stationary)
                    Drag(id, p);
                else if (ph == TouchPhase.Ended || ph == TouchPhase.Canceled)
                    End(id);
            }
        }
        Vector2 ToPanel(Vector2 p) => RuntimePanelUtils.ScreenToPanel(pad.panel, new Vector2(p.x, Screen.height - p.y));
        void Begin(int id, Vector2 p)
        {
            if (fingers.ContainsKey(id)) return;
            var f = fingers[id] = new Finger { from = p, last = p };
            var q = ToPanel(p);
            foreach (var b in buttons)
                if (b.Value.resolvedStyle.display != DisplayStyle.None && Grow(b.Value.worldBound, 14).Contains(q))
                {
                    f.on = b.Key;
                    held.Add(b.Key);
                    down.Add(b.Key);
                    b.Value.AddToClassList("on");
                    return;
                }
            for (int i = 0; i < Game.I.Tools.Count; i++)
                if (Hud.I.Slot(i) is VisualElement s && Grow(s.worldBound, 4).Contains(q))
                {
                    f.on = "slot";
                    Game.I.Player.Equip(i);
                    return;
                }
            if (Deck.Map is VisualElement map && map.worldBound.Contains(q))
            {
                f.on = "map";
                down.Add("map");
                return;
            }
            if (Hud.I.Root.Q("tab") is VisualElement m && Grow(m.worldBound, 10).Contains(q))
            {
                f.on = "menu";
                down.Add("menu");
                return;
            }
            if (deck ? q.y > pad.worldBound.y && p.x < Screen.width * .5f : p.x < Screen.width * .42f)
            {
                f.on = "stick";
                stick.Show(true);
                stick.style.left = q.x - pad.worldBound.x - 90;
                stick.style.top = q.y - pad.worldBound.y - 90;
                stick.AddToClassList("held");
                knob.style.translate = new Translate(0, 0);
            }
            else
                f.on = "look";
        }
        static Rect Grow(Rect r, float m) => new Rect(r.x - m, r.y - m, r.width + m * 2, r.height + m * 2);
        void Drag(int id, Vector2 p)
        {
            if (!fingers.TryGetValue(id, out var f)) return;
            if (f.on == "stick")
            {
                var d = ToPanel(p) - ToPanel(f.from);
                var k = Vector2.ClampMagnitude(d, 80);
                knob.style.translate = new Translate(k.x, k.y);
                Move = new Vector2(k.x, -k.y) / 80;
                Run = d.magnitude > 104;
            }
            else if (f.on == "look" || f.on == "fire") // the fire thumb can keep aiming
                Look += (p - f.last) * (150f / Mathf.Max(Mathf.Min(Screen.width, Screen.height), 1));
            f.last = p;
        }
        void End(int id)
        {
            if (!fingers.TryGetValue(id, out var f)) return;
            fingers.Remove(id);
            if (f.on == "stick")
            {
                Move = Vector2.zero;
                Run = false;
                Rest();
            }
            else if (f.on != null && buttons.TryGetValue(f.on, out var b))
            {
                held.Remove(f.on);
                b.RemoveFromClassList("on");
            }
        }
    }
}
