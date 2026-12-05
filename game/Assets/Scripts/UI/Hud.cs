using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beets
{
    /// <summary>Everything drawn over the world while playing.</summary>
    [DefaultExecutionOrder(50)]
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public float Grip = -1;
        public VisualElement Root { get; private set; }
        VisualElement hud, fieldCard, fieldFill, bagFill, toolsBox, promptBox, gripBox, gripFill, big, toasts, ach, fade,
            buffs, vision, soulRow, keyRow, manRow, propRow, flash, barT, barB, tip;
        Label fieldName, fieldSub, fieldReward, coins, keys, mans, souls, props, gain, bagCount, prompt, bigT, bigS, achT,
            achS, saved, tabHint, tabKey;
        float gainT, bigT0, achT0, savedT, shown;
        double gainSum;
        /// <summary>A line at the top of the screen and the marker in the world that belongs to it.</summary>
        class GoalRow
        {
            public VisualElement row, icon, mark, pin, arrow;
            public Label text, dist;
            public string last, lastIcon;
            public Vector3? at;
        }
        readonly GoalRow[] goals = new GoalRow[2];
        readonly Queue<(string, string)> bigs = new Queue<(string, string)>();
        readonly Queue<Ach> achs = new Queue<Ach>();
        readonly List<(VisualElement e, float t)> live = new List<(VisualElement, float)>();
        bool dirty = true;
        Game G;
        VisualElement cool;

        public static string Money(double c) => c >= 1e6     ? (c / 1e6).ToString("0.00") + "M"
                                                : c >= 10000 ? (c / 1000).ToString("0.0") + "K"
                                                : c >= 100 || Math.Abs(c - Math.Round(c)) < .001 ? c.ToString("0")
                                                                                                 : c.ToString("0.00");

        void Awake()
        {
            I = this;
            if (Application.isMobilePlatform && !Game.Web) gameObject.AddComponent<Deck>();
            Root = GetComponent<UIDocument>().rootVisualElement;
            Root.AddToClassList("root");
            Root.pickingMode = PickingMode.Ignore;
            hud = Root.El("fill", "hud");
            vision = hud.El("fill hide", "vision");
            fieldCard = hud.El("card", "field");
            fieldName = fieldCard.Text("", "name h");
            fieldSub = fieldCard.Text("", "sub");
            fieldFill = fieldCard.El("bar").El();
            fieldReward = fieldCard.Text("", "sub");
            for (int i = 0; i < 2; i++)
            {
                var k = goals[i] = new GoalRow { mark = hud.El("mark hide" + (i > 0 ? " second" : "")) };
                k.arrow = k.mark.El("arrow");
                k.arrow.Icon("arrow", "tipp");
                k.pin = k.mark.El("pin").Icon("star");
                k.dist = k.mark.Text("", "h");
            }
            var gb = hud.El(null, "goal");
            foreach (var k in goals)
            {
                k.row = gb.El("card row hide" + (k == goals[1] ? " two" : ""));
                k.icon = k.row.Icon("star");
                k.text = k.row.Text("", "h");
            }
            tip = hud.El("card row", "tip");
            tip.Plate("star");
            var tc = tip.El("grow");
            tc.Text("", "t h");
            tc.Text("", "s");
            var m = hud.El(null, "money");
            Label Row(string icon, string c, out VisualElement r)
            {
                r = m.El("card row");
                r.Icon(icon);
                return r.Text("0", c + " h");
            }
            coins = Row("coin", "coins", out _);
            keys = Row("key", "small", out keyRow);
            mans = Row("mandrake", "small", out manRow);
            souls = Row("soul", "small", out soulRow);
            props = Row("propeller", "small", out propRow);
            var tab = m.El("card row tab", "tab");
            tabKey = tab.Text("", "pic");
            tabHint = tab.Text("Upgrades");
            gain = hud.Text("", "h", "gain");
            var b = hud.El("card", "bag");
            var br = b.El("row");
            br.Icon("beet");
            bagCount = br.Text("", "count h");
            bagFill = b.El("bar").El();
            toolsBox = hud.El(null, "tools");
            buffs = hud.El(null, "buffs");
            hud.El(null, "cross");
            gripBox = hud.El("bar", "grip");
            gripFill = gripBox.El();
            var pb = hud.El(null, "prompt");
            promptBox = pb.El("card hide");
            prompt = promptBox.Text("");
            big = hud.El(null, "big");
            bigT = big.Text("", "t h");
            bigS = big.Text("", "s");
            toasts = hud.El(null, "toasts");
            ach = hud.El("card row", "ach");
            ach.Icon("trophy").Tint(new Color32(190, 120, 0, 255));
            var ac = ach.El("grow");
            achT = ac.Text("", "h");
            achS = ac.Text("", "s");
            saved = hud.Text("Saved", null, "saved");
            barT = Root.El("bars", "barT");
            barB = Root.El("bars", "barB");
            flash = Root.El("fill", "flash");
            fade = Root.El("fill", "fade");
            In.Changed += Renamed;
            Renamed();
        }
        void OnDestroy() => In.Changed -= Renamed;
        /// <summary>The player picked up a different device, so every button needs its other name.</summary>
        void Renamed()
        {
            dirty = true;
            if (promptRaw != null) prompt.text = In.Say(promptRaw);
            tabKey.text = In.Say("[TAB]");
            tabKey.Show(In.Device != Device.Touch);
            Root.EnableInClassList("pad", In.Device == Device.Pad);
            if (nowTip != null) Tip(nowTip);
            if (G) Tools();
            UnityEngine.Cursor.visible = In.Arrow && UnityEngine.Cursor.lockState != CursorLockMode.Locked;
        }
        void Start()
        {
            G = Game.I;
            G.Changed += () => dirty = true;
        }
        public void ShowHud(bool on) => hud.Show(on);

        // ---- scripted scenes ------------------------------------------------------------------
        /// <summary>Black bars above and below, and nothing else on screen.</summary>
        public void Bars(bool on)
        {
            barT.EnableInClassList("on", on);
            barB.EnableInClassList("on", on);
            hud.EnableInClassList("cine", on);
        }
        /// <summary>Fill the screen with a colour over some seconds. Zero seconds clears it again.</summary>
        public void Flash(Color c, float sec)
        {
            flash.style.backgroundColor = c;
            flash.style.transitionDuration = new List<TimeValue> { new TimeValue(sec > 0 ? sec : .7f) };
            flash.style.opacity = sec > 0 ? 1 : 0;
        }
        public bool HasPrompt { get; private set; }
        public VisualElement Slot(int i) => G.Tools.Count > 1 && i + 1 < toolsBox.childCount ? toolsBox[i + 1] : null;
        Tips.Tip nowTip;
        public void Tip(Tips.Tip t)
        {
            tip.EnableInClassList("on", t != null);
            if (t != null && t != nowTip) Sfx.Play("goal", .5f);
            nowTip = t;
            if (t == null) return;
            tip[0].RemoveFromHierarchy();
            tip.Plate(t.icon).SendToBack();
            tip.Q<Label>(null, "t").text = t.title;
            tip.Q<Label>(null, "s").text = In.Lines(t.text);
        }

        // ---- messages ------------------------------------------------------------------
        public void Toast(string s)
        {
            s = In.Say(s);
            if (live.Count > 0 && live[live.Count - 1].e is Label l && l.text == s)
            {
                live[live.Count - 1] = (l, Time.unscaledTime + 2.4f);
                return;
            }
            var e = toasts.Text(s, "card");
            live.Add((e, Time.unscaledTime + 2.4f));
            if (live.Count > 4)
            {
                live[0].e.RemoveFromHierarchy();
                live.RemoveAt(0);
            }
        }
        public void Gain(double c)
        {
            gainSum = gainT > 0 ? gainSum + c : c;
            gainT = 1.3f;
            gain.text = "+" + Money(gainSum);
            dirty = true;
        }
        public void Big(string t, string s) => bigs.Enqueue((t, s));
        string title;
        float titleT;
        public void Title(string t)
        {
            title = t;
            titleT = Time.unscaledTime;
        }
        public void Achievement(Ach a) => achs.Enqueue(a);
        public void Saved()
        {
            saved.style.opacity = 1;
            savedT = 1.6f;
        }
        string promptRaw;
        public void Prompt(string s)
        {
            if (s == promptRaw) return;
            promptRaw = s;
            HasPrompt = s != null;
            promptBox.Show(s != null);
            if (s != null) prompt.text = In.Say(s);
        }
        float goalT;
        public void Objective()
        {
            goalT = .5f;
            Safe();
            var l = G.Goals();
            for (int i = 0; i < 2; i++)
            {
                var r = goals[i];
                bool on = i < l.Count;
                r.row.Show(on);
                r.at = on ? l[i].at : null;
                if (!on)
                {
                    r.last = null;
                    continue;
                }
                string s = In.Say(l[i].text.Replace(" / ", "\u00a0/\u00a0"));
                if (r.lastIcon != l[i].icon)
                {
                    r.lastIcon = l[i].icon;
                    r.icon.style.backgroundImage = r.pin.style.backgroundImage = Ui.Tex(l[i].icon);
                }
                if (s == r.last) continue;
                if (r.last != null && s.Split(' ')[0] != r.last.Split(' ')[0])
                {
                    r.row.style.scale = new Scale(Vector3.one * 1.14f);
                    r.row.schedule.Execute(() => r.row.style.scale = new Scale(Vector3.one)).StartingIn(260);
                    Sfx.Play("goal", .6f);
                }
                r.last = s;
                r.text.text = s;
            }
        }
        Rect safe;
        float safeK;
        /// <summary>Stay clear of camera notches and rounded corners, and the edge a television can hide.</summary>
        void Safe()
        {
            var s = Deck.Safe;
            if (Game.Console) s = new Rect(s.width * .03f, s.height * .03f, s.width * .94f, s.height * .94f);
            float k = Root.resolvedStyle.width / Screen.width;
            if (s == safe && k == safeK || Screen.width < 1 || float.IsNaN(k) || k <= 0) return;
            safe = s;
            safeK = k;
            hud.style.left = s.xMin * k;
            hud.style.right = (Screen.width - s.xMax) * k;
            hud.style.top = (Screen.height - s.yMax) * k;
            hud.style.bottom = Deck.Upright ? 0 : s.yMin * k * .5f;
        }
        /// <summary>Keep the markers over their places, or at the edge of the screen pointing the way.</summary>
        void Marks()
        {
            var cam = G.Player.cam;
            float w = hud.resolvedStyle.width, h = hud.resolvedStyle.height;
            foreach (var r in goals)
            {
                bool on = r.at != null && !Cine.Playing;
                if (on)
                {
                    Vector3 me = G.Player.transform.position, p = Route.To(me, r.at.Value);
                    float d = Vector3.Distance(me, p);
                    on = d > 5.5f;
                    if (on)
                    {
                        Vector3 v = cam.transform.InverseTransformPoint(p);
                        float k = 1 / (Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * Mathf.Max(Mathf.Abs(v.z), .1f));
                        var q = new Vector2(v.x * k * h / w, -v.y * k); // -1 to 1 across the screen
                        if (v.z < 0)
                        {
                            q.y = Mathf.Max(q.y, .3f); // behind: slide round the bottom edge
                            q = q.normalized * 3;
                        }
                        float lx = 1 - 110 / w, ly = .62f;
                        float over = Mathf.Max(Mathf.Abs(q.x) / lx, Mathf.Abs(q.y) / ly);
                        r.mark.EnableInClassList("edge", over > 1);
                        if (over > 1)
                        {
                            r.arrow.style.rotate = new Rotate(Mathf.Atan2(q.y * h, q.x * w) * Mathf.Rad2Deg);
                            q /= over;
                        }
                        r.mark.style.left = (q.x * .5f + .5f) * w;
                        r.mark.style.top = (q.y * .5f + .5f) * h;
                        r.mark.style.opacity = Mathf.Clamp01((d - 5.5f) / 3);
                        string t = Mathf.RoundToInt(d) + " m";
                        if (r.dist.text != t) r.dist.text = t;
                    }
                }
                r.mark.Show(on);
            }
        }
        public void Fade(Action mid)
        {
            var p = G.Player;
            p.Frozen = true;
            fade.style.opacity = 1;
            fade.schedule
                .Execute(() =>
                         {
                             mid();
                             fade.schedule
                                 .Execute(() =>
                                          {
                                              fade.style.opacity = 0;
                                              p.Frozen = false;
                                          })
                                 .StartingIn(160);
                         })
                .StartingIn(260);
        }
        public void FadeTo(float a) => fade.style.opacity = a;

        public void Tools()
        {
            toolsBox.Clear();
            cool = null;
            toolsBox.Show(G.Tools.Count > 1);
            toolsBox.Text(In.Pad("[PREV]"), "pic padonly");
            for (int i = 0; i < G.Tools.Count; i++)
            {
                var s = toolsBox.El("slot" + (i == G.Player.belt.Slot ? " on" : ""));
                s.Icon(Upgrades.GroupById[G.Tools[i]].icon);
                if (i == G.Player.belt.Slot) cool = s.El("cool");
                if (In.Device == Device.Keys) s.Text((i + 1).ToString(), "num h");
            }
            toolsBox.Text(In.Pad("[NEXT]"), "pic padonly");
        }

        void Refresh()
        {
            dirty = false;
            keys.text = G.Keys.ToString();
            mans.text = G.Mandrakes.ToString();
            souls.text = G.Souls.ToString();
            props.text = G.Propellers.ToString();
            keyRow.Show(G.Keys > 0);
            manRow.Show(G.Mandrakes > 0);
            soulRow.Show(G.Souls > 0);
            propRow.Show(G.Propellers > 0);
            bagCount.text = $"{G.BagCount} / {G.Capacity}";
            bagFill.style.width = Length.Percent(100f * G.BagCount / G.Capacity);
            Objective();
            int n =
                Upgrades.Groups
                    .Where(g => g.tab == "Player" || g.tab == "Robots" && Robot.All.Any(r => r.Fixed) || G.Tools.Contains(g.id))
                    .Sum(g => g.ups.Count(u => !G.Maxed(u) && G.Coins >= G.Cost(u)));
            tabHint.text = n > 0 ? $"Upgrades ({n})" : "Upgrades";
        }
        float fieldT;
        void Field()
        {
            if ((fieldT -= Time.unscaledDeltaTime) > 0) return;
            fieldT = .2f;
            int f = G.Field;
            fieldCard.Show(f >= 0);
            if (f < 0) return;
            var m = G.W.Meta.fields[f];
            int s = G.Beets.Sold[f];
            bool done = G.FieldIsDone(f);
            fieldName.text = WorldData.ZoneName(m.zone) + " " + m.num;
            fieldSub.text = done ? "Cleared!" : $"{s:N0} / {m.count:N0} sold";
            fieldFill.style.width = Length.Percent(100f * s / m.count);
            fieldReward.text = done && m.reward != "key" && m.reward != "propeller" && !G.ZoneDone(m.zone)
                                   ? Game.RewardText(m.reward) + " here"
                                   : "Reward: " + G.RewardOf(f);
        }

        void LateUpdate()
        {
            if (!G || G.InMenu) return;
            float dt = Time.unscaledDeltaTime;
            if (dirty) Refresh();
            Field();
            if ((goalT -= dt) < 0) Objective();
            Marks();
            shown = Math.Abs(G.Coins - shown) < .01 ? (float)G.Coins : Mathf.Lerp(shown, (float)G.Coins, dt * 10);
            coins.text = Money(Math.Round(shown * 100) / 100);
            gainT -= dt;
            gain.style.opacity = Mathf.Clamp01(gainT * 3);
            gripBox.Show(Grip > 0 && Grip < 1);
            gripFill.style.width = Length.Percent(Grip * 100);
            Grip = -1;
            if (cool != null) cool.style.height = Length.Percent(G.Player.belt.Cooldown01 * 100);
            if ((savedT -= dt) < 0) saved.style.opacity = 0;
            vision.Show(G.Player.VisionLeft > 0);
            if ((bigT0 -= dt) < 0)
            {
                big.EnableInClassList("on", false);
                if (bigT0 < -.4f && title != null && bigs.Count == 0)
                {
                    // an area's name is only worth showing on the way in
                    if (Time.unscaledTime - titleT < 5) bigs.Enqueue((title, ""));
                    title = null;
                }
                if (bigT0 < -.4f && bigs.Count > 0)
                {
                    var (t, s) = bigs.Dequeue();
                    bigT.text = In.Say(t);
                    bigS.text = In.Say(s);
                    big.EnableInClassList("on", true);
                    bigT0 = bigs.Count > 0 ? 1.8f : 3.2f;
                }
            }
            if ((achT0 -= dt) < 0)
            {
                ach.EnableInClassList("on", false);
                if (achT0 < -.5f && achs.Count > 0)
                {
                    var a = achs.Dequeue();
                    achT.text = a.name;
                    achS.text = a.desc;
                    ach.EnableInClassList("on", true);
                    achT0 = 3.4f;
                }
            }
            while (live.Count > 0 && live[0].t < Time.unscaledTime)
            {
                live[0].e.RemoveFromHierarchy();
                live.RemoveAt(0);
            }
            if (G.Buffs.Count != buffs.childCount)
            {
                buffs.Clear();
                foreach (var k in G.Buffs.Keys)
                {
                    var r = buffs.El("card row");
                    r.Icon(k == "income" ? "price" : k == "speed" ? "sprint" : "speed");
                    r.Text("", null, k);
                }
            }
            foreach (var k in G.Buffs)
            {
                var l = buffs.Q<Label>(k.Key);
                if (l != null) l.text = $"{(int)k.Value / 60}:{(int)k.Value % 60:00}";
            }
        }
    }

    /// <summary>The cave and the Great Gate island are only reached by lift and well, so point at those first.</summary>
    public static class Route
    {
        static int Layer(Vector3 p) => p.y < -15 ? 1 : p.x > 150 ? 2 : 0;
        static Elevator[] lifts;
        static Portal[] wells;
        public static Vector3 To(Vector3 me, Vector3 p)
        {
            int a = Layer(me), b = Layer(p);
            if (a == b) return p;
            if (lifts == null || !lifts[0])
            {
                lifts = UnityEngine.Object.FindObjectsByType<Elevator>(FindObjectsSortMode.None);
                wells = UnityEngine.Object.FindObjectsByType<Portal>(FindObjectsSortMode.None);
            }
            if (a == 1) return lifts.First(l => l.to != "cave").transform.position + Vector3.up * 2;
            if (a == 2) return wells.First(w => w.back).transform.position + Vector3.up * 1.6f;
            return b == 1 ? lifts.First(l => l.to == "cave").transform.position + Vector3.up * 2
                          : wells.First(w => !w.back).transform.position + Vector3.up * 1.6f;
        }
    }
}
