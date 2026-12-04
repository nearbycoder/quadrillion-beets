using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beets
{
    /// <summary>The book of upgrades, with the map, the guide and the awards as its other pages.</summary>
    public partial class Menus
    {
        static readonly string[] tabs = { "Player", "Tools", "Robots", "Map", "Guide", "Awards" };
        static readonly string[] tabIcons = { "person", "tools", "robots", "map", "book", "trophy" };
        string tab = "Player";
        VisualElement panel, body, detail;
        ScrollView list;
        Upgrade sel;
        Group selG;
        /// <summary>What changes on the open page after buying something, so it updates in place.</summary>
        readonly List<System.Action> live = new List<System.Action>();
        System.Action liveDetail;
        void Refresh()
        {
            foreach (var f in live) f();
            liveDetail?.Invoke();
        }

        public void OpenMenu(string t)
        {
            tab = t;
            sel = null;
            selG = null;
            list = null;
            Cursor(true);
            G.Player.Frozen = true;
            menu = Veil("", "menu");
            panel = menu.El("book");
            Sfx.Play("open", .6f);
            Build();
        }
        public void CloseMenu()
        {
            Close(ref menu);
            G.Player.Frozen = false;
            Cursor(false);
            Sfx.Play("close", .5f);
        }
        void Tab(string k)
        {
            tab = k;
            sel = null;
            selG = null;
            list = null;
            hintsFor = null;
            places.Remove(menu);
            Build();
        }
        void Build()
        {
            panel.Clear();
            live.Clear();
            liveDetail = null;
            var t = panel.El("tabs");
            t.Text(In.Pad("[PREV]"), "pic padonly");
            for (int i = 0; i < tabs.Length; i++)
            {
                string k = tabs[i];
                var b = t.El("tabb row" + (k == tab ? " on" : ""));
                b.Icon(tabIcons[i]);
                b.Text(k, "h");
                b.Click(() => Tab(k));
            }
            t.Text(In.Pad("[NEXT]"), "pic padonly");
            t.El("grow");
            void Purse(string icon, System.Func<string> v)
            {
                var r = t.El("row purse");
                r.Icon(icon).EnableInClassList("art", icon == "coin");
                var n = r.Text(v(), "h");
                live.Add(() => n.text = v());
            }
            if (G.Souls > 0 || tab == "Tools") Purse("soul", () => G.Souls.ToString());
            Purse("coin", () => Hud.Money(G.Coins));
            var x = t.El("shut");
            x.Text("\u00d7", "h");
            x.Click(CloseMenu);
            body = panel.El("panel").El("body");
            if (tab == "Map")
            {
                BuildMap();
                return;
            }
            list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.AddToClassList("list");
            list.mouseWheelScrollSize = 900;
            body.Add(list);
            if (tab == "Awards")
                BuildAwards();
            else if (tab == "Guide")
                BuildGuide();
            else
                BuildShop();
        }

        // ---- upgrades ------------------------------------------------------------------------------
        void BuildShop()
        {
            if (sel == null && selG == null)
                sel = Upgrades.Tab(tab)
                          .FirstOrDefault(g => tab != "Tools" || G.Tools.Contains(g.id))
                          ?.ups.OrderBy(u => G.Maxed(u) ? 1e9f : G.Cost(u))
                          .First();
            foreach (var g in Upgrades.Tab(tab))
            {
                bool own = tab != "Tools" || G.Tools.Contains(g.id);
                var box = list.El("group" + (own ? "" : " off"));
                var h = box.El("row ghead");
                if (g.icon.StartsWith("t_")) h.Icon(g.icon);
                h.Text(g.name, "h");
                if (!own)
                {
                    h.Text(g.id == "Airstrike"   ? "Hidden somewhere high up"
                           : g.id == "Boomerang" ? "Buried under something enormous"
                                                 : "Sold in the barn",
                           "where");
                    continue;
                }
                h.El("rule");
                var count = h.Text("", "count");
                live.Add(() =>
                         {
                             int lv = g.ups.Sum(u => G.Lv(u.id)), max = g.ups.Sum(u => u.Max);
                             count.text = lv == max ? "Complete" : $"{lv} / {max}";
                             count.EnableInClassList("done", lv == max);
                         });
                var w = box.El("tiles");
                foreach (var u in g.ups) Tile(w, u);
                if (g.ability != null) Soul(w, g);
            }
            detail = body.El("detail");
            Refresh();
            Detail();
        }
        void Tile(VisualElement w, Upgrade u)
        {
            var e = w.El("tile" + (u == sel ? " first on" : ""));
            e.Plate(u.icon);
            e.Text(u.name, "n");
            var pips = Pips(e, u.Max);
            var price = Price(e);
            live.Add(() =>
                     {
                         bool max = G.Maxed(u);
                         e.EnableInClassList("max", max);
                         e.EnableInClassList("can", !max && G.Coins >= G.Cost(u));
                         pips(G.Lv(u.id));
                         price(max ? "check" : "coin", max ? "Max" : Hud.Money(G.Cost(u)));
                     });
            Pick(e, () => sel == u,
                 () =>
                 {
                     sel = u;
                     selG = null;
                     Detail();
                 },
                 () => G.Buy(u));
        }
        void Soul(VisualElement w, Group g)
        {
            var e = w.El("tile soul" + (g == selG ? " first on" : ""));
            e.Plate("soul");
            e.Text(g.ability, "n");
            e.El("pips");
            var price = Price(e);
            live.Add(() =>
                     {
                         bool have = G.Ability(g.id), can = !have && G.Maxed(g) && G.Souls >= g.souls;
                         e.EnableInClassList("max", have);
                         e.EnableInClassList("can", can);
                         e.EnableInClassList("off", !have && !can);
                         price(have ? "check" : "soul", have ? "Owned" : g.souls.ToString());
                     });
            Pick(e, () => selG == g,
                 () =>
                 {
                     selG = g;
                     sel = null;
                     Detail();
                 },
                 () => G.BuyAbility(g));
        }
        static System.Action<int> Pips(VisualElement e, int max)
        {
            var p = e.El("pips");
            for (int i = 0; i < max; i++) p.El("pip");
            return on =>
                   {
                       for (int i = 0; i < max; i++) p[i].EnableInClassList("on", i < on);
                   };
        }
        static System.Action<string, string> Price(VisualElement e)
        {
            var r = e.El("price row");
            var i = r.Icon("coin");
            var n = r.Text("", "h");
            return (icon, t) =>
                   {
                       i.style.backgroundImage = Ui.Tex(icon);
                       i.EnableInClassList("art", icon == "coin");
                       n.text = t;
                   };
        }
        /// <summary>Hover shows a tile's details and a click buys it. On a touch screen the first tap only shows the details.</summary>
        void Pick(VisualElement e, System.Func<bool> on, System.Action show, System.Func<bool> buy)
        {
            e.pickingMode = PickingMode.Position;
            e.AddToClassList("nav");
            void Show()
            {
                if (on()) return;
                show();
                list.Query(null, "tile").ForEach(x => x.EnableInClassList("on", x == e));
                Sfx.Play("hover", .25f);
            }
            void Buy()
            {
                if (!on()) Show();
                if (!buy()) return;
                Refresh();
                e.AddToClassList("bought");
                e.schedule.Execute(() => e.RemoveFromClassList("bought")).StartingIn(110);
            }
            hovered.Remove(e);
            hovered.Add(e, Show);
            e.userData = (System.Action)Buy;
            e.RegisterCallback<PointerEnterEvent>(_ =>
                                                  {
                                                      if (In.Device != Device.Touch) Show();
                                                  });
            e.RegisterCallback<ClickEvent>(_ =>
                                           {
                                               if (In.Device == Device.Touch && !on())
                                                   Show();
                                               else
                                                   Buy();
                                           });
        }
        static string Num(float v) => v >= 100 || Mathf.Approximately(v, Mathf.Round(v)) ? v.ToString("0") : v.ToString("0.##");
        void Detail()
        {
            detail.Clear();
            liveDetail = null;
            if (selG != null)
            {
                var g = selG;
                detail.Plate("soul", "soul");
                detail.Text(g.ability, "n h");
                detail.Text(g.abilityDesc, "d");
                detail.El("grow");
                if (G.Ability(g.id))
                    detail.Text("Owned", "owned h");
                else if (!G.Maxed(g))
                    detail.Text($"Max out {g.name} first", "d");
                else
                    detail.Wide("soul", $"Unlock for {g.souls}", G.Souls < g.souls ? "dim" : "violet",
                                () =>
                                {
                                    if (!G.BuyAbility(g)) return;
                                    Refresh();
                                    Detail();
                                });
                return;
            }
            var u = sel;
            if (u == null)
            {
                detail.Plate("lock");
                detail.Text("No tools yet", "n h");
                detail.Text("The barn sells the first one. Each tool brings upgrades of its own.", "d");
                return;
            }
            bool maxed = G.Maxed(u);
            detail.Plate(u.icon);
            detail.Text(u.name, "n h");
            detail.Text(u.desc, "d");
            var level = detail.Text("", "lv");
            var pips = Pips(detail, u.Max);
            detail.El("grow");
            Label from = null, to = null, buy = null;
            VisualElement wide = null;
            if (u.unit != "")
            {
                var r = detail.El("row change");
                from = r.Text("", "h");
                if (!maxed)
                {
                    r.Icon("arrow");
                    to = r.Text("", "h to");
                }
                detail.Text(u.unit, "u");
            }
            detail.El("grow");
            if (maxed)
                detail.Text("Maxed out", "owned h");
            else
            {
                wide = detail.Wide("coin", "", "alt",
                                   () =>
                                   {
                                       if (G.Buy(u)) Refresh();
                                   });
                buy = wide.Q<Label>();
            }
            liveDetail = () =>
                         {
                             if (G.Maxed(u) != maxed)
                             {
                                 Detail();
                                 return;
                             }
                             int l = G.Lv(u.id);
                             level.text = $"Level {l} / {u.Max}";
                             pips(l);
                             if (from != null) from.text = Num(u.v[l]);
                             if (to != null) to.text = Num(u.v[l + 1]);
                             if (maxed) return;
                             buy.text = "Buy for " + Hud.Money(G.Cost(u));
                             wide.EnableInClassList("dim", G.Coins < G.Cost(u));
                             wide.EnableInClassList("alt", G.Coins >= G.Cost(u));
                         };
            liveDetail();
        }

        // ---- guide and awards ----------------------------------------------------------------------
        void BuildGuide()
        {
            var w = list.El("tiles");
            foreach (var q in Tips.All.Where(x => x.Seen))
            {
                var r = w.El("guide row");
                r.Plate(q.icon);
                var c = r.El("grow");
                c.Text(q.title, "n h");
                c.Text(In.Lines(q.text), "s");
            }
            int more = Tips.All.Count(x => !x.Seen);
            if (more == 0) return;
            var n = w.El("guide row new");
            n.Plate("help");
            n.Text($"{more} more to discover on the farm", "n h");
        }
        void BuildAwards()
        {
            var w = list.El("tiles");
            foreach (var a in Achievements.All.OrderBy(a => G.Ach.Contains(a.id) ? 0 : 1))
            {
                var e = w.El("award row" + (G.Ach.Contains(a.id) ? " on" : ""));
                e.Plate("trophy");
                var c = e.El("grow");
                c.Text(a.name, "n h");
                c.Text(a.desc, "s");
            }
            detail = body.El("detail");
            detail.Plate("trophy", "gold");
            detail.Text($"{G.Ach.Count} / {Achievements.All.Length}", "n h");
            detail.Text("awards", "d");
            void S(string icon, string a, string b)
            {
                var r = detail.El("row stat");
                r.Icon(icon);
                r.Text(a, "l");
                r.Text(b, "h");
            }
            S("price", "Beets sold", G.TotalSold.ToString("N0"));
            S("star", "Figurines", G.Flags.Count(f => f.StartsWith("fig")) + " / 10");
            S("accuracy", "Targets", G.Flags.Count(f => f.StartsWith("target")).ToString());
            S("duration", "Time", $"{(int)G.PlayTime / 3600}h {(int)G.PlayTime / 60 % 60}m");
        }

        // ---- map -------------------------------------------------------------------------------------
        Texture2D map;
        VisualElement sheet, me;
        readonly List<(VisualElement e, Robot r)> bots = new List<(VisualElement, Robot)>();
        void BuildMap()
        {
            bots.Clear();
            var m = body.El(null, "map");
            sheet = m.El("sheet");
            sheet.style.backgroundImage = map;
            m.RegisterCallback<GeometryChangedEvent>(_ =>
                                                     {
                                                         float k = Mathf.Min(m.resolvedStyle.width / map.width, m.resolvedStyle.height / map.height);
                                                         sheet.style.width = map.width * k;
                                                         sheet.style.height = map.height * k;
                                                     });
            for (int i = 0; i < G.W.Meta.fields.Length; i++)
            {
                var f = G.W.Meta.fields[i];
                if (f.zone == 5 || f.zone == 7 && !G.Flags.Contains("seen7")) continue;
                bool done = G.FieldIsDone(i);
                var l = sheet.Text(done ? "Done" : $"{100 * G.Beets.Sold[i] / f.count}%", "lab h" + (done ? " done" : ""));
                Put(l, new Vector3(f.x, 0, f.z));
            }
            foreach (var c in SellChute.All)
                if (c.Open && c.zone != 5) Pin(c.transform.position, "chute");
            foreach (var f in FindObjectsByType<Fountain>(FindObjectsSortMode.None))
                if (f.transform.position.y > -15) Pin(f.transform.position, "fountain");
            foreach (var g in FindObjectsByType<Gate>(FindObjectsSortMode.None))
                if (!G.Flags.Contains(g.uid)) Pin(g.transform.position, G.HasKey(g.zone) ? "key" : "lock");
            foreach (var r in Robot.All)
                if (r.Fixed && r.transform.position.y > -15) bots.Add((Pin(r.transform.position, "robots"), r));
            foreach (var q in G.Goals())
                if (q.at is Vector3 gp) Pin(Route.To(new Vector3(0, 5, 0), gp), q.icon).AddToClassList("goal");
            me = Pin(Vector3.zero, "arrow");
            Pins();

            detail = body.El("detail keys");
            detail.Text("Gates", "cap h");
            for (int z = 0; z < 5; z++)
            {
                bool open = G.IsOpen(z);
                var r = detail.El("row gate" + (open ? " done" : G.HasKey(z) ? " have" : ""));
                r.Plate(open ? "check" : G.HasKey(z) ? "key" : "lock");
                var c = r.El("grow");
                c.Text(WorldData.ZoneName(z), "n h");
                if (!open) c.Text(G.KeyHint(z), "s");
            }
            detail.El("grow");
            var leg = detail.El("legend");
            void Key(string icon, string t)
            {
                var r = leg.El("row");
                r.Icon(icon, "icon " + icon);
                r.Text(t);
            }
            Key("chute", "Beet chute");
            Key("fountain", "Fountain");
            Key("robots", "Robot");
            Key("arrow", "You");
        }
        VisualElement Pin(Vector3 p, string icon)
        {
            var e = sheet.El("pin " + icon);
            e.Icon(icon, "icon " + icon);
            Put(e, p);
            return e;
        }
        void Put(VisualElement e, Vector3 p)
        {
            var r = G.W.Meta.mapRect;
            e.style.left = Length.Percent(100 * Mathf.InverseLerp(r.x0, r.x1, p.x));
            e.style.top = Length.Percent(100 * (1 - Mathf.InverseLerp(r.z0, r.z1, p.z)));
        }
        void Pins()
        {
            if (me == null) return;
            foreach (var b in bots) Put(b.e, b.r.transform.position);
            Put(me, G.Player.transform.position);
            me.style.rotate = new Rotate(G.Player.Yaw);
            me.Show(G.Player.transform.position.y > -15);
        }
    }
}
