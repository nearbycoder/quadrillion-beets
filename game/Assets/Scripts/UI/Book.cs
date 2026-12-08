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
        VisualElement bookRoot, panel, bodyHost, soulPurse;
        Label soulLabel, coinLabel;
        VisualElement[] tabButtons;
        readonly Dictionary<string, TabPage> pages = new Dictionary<string, TabPage>();
        TabPage activePage;
        Fountain[] mapFountains;
        Gate[] mapGates;
        IVisualElementScheduledItem bookReveal;
        int bookGen;

        class TabPage
        {
            public VisualElement body, detail, selTile;
            public ScrollView list;
            public Upgrade sel;
            public Group selG;
            public readonly List<System.Action> live = new List<System.Action>();
            public System.Action liveDetail;
            public int stamp;
        }

        public void InvalidateBook()
        {
            bookGen++;
            foreach (var p in pages.Values) p.body.RemoveFromHierarchy();
            pages.Clear();
            activePage = null;
        }

        void HideBook()
        {
            bookReveal?.Pause();
            bookReveal = null;
            if (bookRoot != null)
            {
                bookRoot.Show(false);
                bookRoot.AddToClassList("pre");
                bookRoot.name = "menu-closed";
            }
            menu = null;
        }

        void Refresh()
        {
            RefreshPurse();
            if (activePage == null) return;
            var list = activePage.live;
            for (int i = 0; i < list.Count; i++) list[i]();
            activePage.liveDetail?.Invoke();
        }
        void RefreshPurse()
        {
            if (soulPurse != null)
            {
                bool showSoul = G.Souls > 0 || tab == "Tools";
                soulPurse.Show(showSoul);
                if (showSoul)
                {
                    string sv = G.Souls.ToString();
                    if (soulLabel.text != sv) soulLabel.text = sv;
                }
            }
            if (coinLabel != null)
            {
                string cv = Hud.Money(G.Coins);
                if (coinLabel.text != cv) coinLabel.text = cv;
            }
        }

        void EnsureBookShell()
        {
            if (bookRoot != null) return;
            bookRoot = new VisualElement { name = "menu-closed", pickingMode = PickingMode.Position };
            bookRoot.AddToClassList("fill");
            bookRoot.AddToClassList("book-veil");
            bookRoot.AddToClassList("pre");
            bookRoot.Show(false);
            int idx = Root.childCount;
            if (ring != null) idx = Mathf.Min(idx, Root.IndexOf(ring));
            if (hints != null) idx = Mathf.Min(idx, Root.IndexOf(hints));
            if (flashEl != null) idx = Mathf.Min(idx, Root.IndexOf(flashEl));
            if (fadeEl != null) idx = Mathf.Min(idx, Root.IndexOf(fadeEl));
            if (idx >= 0 && idx < Root.childCount) Root.Insert(idx, bookRoot);
            else Root.Add(bookRoot);
            panel = bookRoot.El("book");
            var t = panel.El("tabs");
            t.Text(In.Pad("[PREV]"), "pic padonly");
            tabButtons = new VisualElement[tabs.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                string k = tabs[i];
                var b = tabButtons[i] = t.El("tabb row");
                b.Icon(tabIcons[i]);
                b.Text(k, "h");
                b.Click(() => Tab(k));
            }
            t.Text(In.Pad("[NEXT]"), "pic padonly");
            t.El("grow");
            soulPurse = t.El("row purse");
            soulPurse.Icon("soul");
            soulLabel = soulPurse.Text("0", "h");
            var coinPurse = t.El("row purse");
            coinPurse.Icon("coin").EnableInClassList("art", true);
            coinLabel = coinPurse.Text("0", "h");
            var x = t.El("shut");
            x.Text("\u00d7", "h");
            x.Click(CloseMenu);
            bodyHost = panel.El("panel");
        }

        /// <summary>Builds the upgrade book shell and default Player tab during scene entry so the first Tab press has no spike.</summary>
        public void PrewarmBook()
        {
            EnsureBookShell();
            if (!pages.ContainsKey("Player"))
            {
                string prev = tab;
                tab = "Player";
                ShowTab();
                tab = prev;
            }
        }

        public void OpenMenu(string t)
        {
            tab = t;
            Cursor(true);
            G.Player.Frozen = true;
            EnsureBookShell();
            bookRoot.name = "menu";
            bookRoot.AddToClassList("pre");
            bookRoot.Show(true);
            bookReveal?.Pause();
            bookReveal = bookRoot.schedule.Execute(() => bookRoot.RemoveFromClassList("pre")).StartingIn(15);
            menu = bookRoot;
            hintsFor = null;
            Sfx.Play("open", .6f);
            ShowTab();
        }
        public void CloseMenu()
        {
            HideBook();
            G.Player.Frozen = false;
            Cursor(false);
            Sfx.Play("close", .5f);
        }
        void Tab(string k)
        {
            if (tab == k && activePage != null) return;
            tab = k;
            hintsFor = null;
            if (menu != null) places.Remove(menu);
            ShowTab();
        }

        int StampOf(string k)
        {
            int h = bookGen * 397;
            if (k == "Tools") return h ^ (G.Tools.Count * 31);
            if (k == "Guide")
            {
                int seen = 0;
                for (int i = 0; i < Tips.All.Count; i++)
                    if (Tips.All[i].Seen) seen++;
                return h ^ (seen * 31) ^ (int)In.Device;
            }
            if (k == "Awards") return h ^ (G.Ach.Count * 31) ^ (G.Flags.Count * 17);
            if (k == "Map")
            {
                int openChutes = 0;
                for (int i = 0; i < SellChute.All.Count; i++)
                    if (SellChute.All[i].Open) openChutes++;
                int fixedBots = 0;
                for (int i = 0; i < Robot.All.Count; i++)
                    if (Robot.All[i].Fixed) fixedBots++;
                return h ^ (openChutes * 131) ^ (fixedBots * 17) ^ (G.Flags.Count * 7) ^ (G.Step * 53);
            }
            return h;
        }

        void ShowTab()
        {
            for (int i = 0; i < tabs.Length; i++) tabButtons[i].EnableInClassList("on", tabs[i] == tab);
            int stamp = StampOf(tab);
            if (pages.TryGetValue(tab, out var page) && page.stamp != stamp)
            {
                page.body.RemoveFromHierarchy();
                pages.Remove(tab);
                page = null;
            }
            if (activePage != null && activePage != page) activePage.body.Show(false);
            if (page == null)
            {
                page = new TabPage { stamp = stamp, body = bodyHost.El("body") };
                pages[tab] = page;
                activePage = page;
                if (tab == "Map")
                    BuildMap(page);
                else
                {
                    page.list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
                    page.list.AddToClassList("list");
                    page.list.mouseWheelScrollSize = 900;
                    page.body.Add(page.list);
                    if (tab == "Awards")
                        BuildAwards(page);
                    else if (tab == "Guide")
                        BuildGuide(page);
                    else
                        BuildShop(page);
                }
            }
            else
            {
                activePage = page;
                page.body.Show(true);
                if (tab == "Map")
                    RefreshMap(page);
                else
                    Refresh();
            }
            RefreshPurse();
        }

        // ---- upgrades ------------------------------------------------------------------------------
        void BuildShop(TabPage page)
        {
            if (page.sel == null && page.selG == null)
                page.sel = Upgrades.Tab(tab)
                               .FirstOrDefault(g => tab != "Tools" || G.Tools.Contains(g.id))
                               ?.ups.OrderBy(u => G.Maxed(u) ? 1e9f : G.Cost(u))
                               .First();
            foreach (var g in Upgrades.Tab(tab))
            {
                bool own = tab != "Tools" || G.Tools.Contains(g.id);
                var box = page.list.El("group" + (own ? "" : " off"));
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
                int max = 0;
                for (int i = 0; i < g.ups.Count; i++) max += g.ups[i].Max;
                int lastLv = -1;
                page.live.Add(() =>
                              {
                                  int lv = 0;
                                  for (int i = 0; i < g.ups.Count; i++) lv += G.Lv(g.ups[i].id);
                                  if (lv == lastLv) return;
                                  lastLv = lv;
                                  count.text = lv == max ? "Complete" : $"{lv} / {max}";
                                  count.EnableInClassList("done", lv == max);
                              });
                var w = box.El("tiles");
                foreach (var u in g.ups) Tile(page, w, u);
                if (g.ability != null) Soul(page, w, g);
            }
            page.detail = page.body.El("detail");
            Refresh();
            Detail(page);
        }
        void Tile(TabPage page, VisualElement w, Upgrade u)
        {
            bool initialOn = u == page.sel;
            var e = w.El("tile" + (initialOn ? " first on" : ""));
            if (initialOn) page.selTile = e;
            e.Plate(u.icon);
            e.Text(u.name, "n");
            var pips = Pips(e, u.Max);
            var price = Price(e);
            int lastLv = -1;
            int lastCan = -1;
            page.live.Add(() =>
                          {
                              int lv = G.Lv(u.id);
                              bool max = lv >= u.Max;
                              int can = !max && G.Coins >= G.Cost(u) ? 1 : 0;
                              if (lv == lastLv && can == lastCan) return;
                              lastLv = lv;
                              lastCan = can;
                              e.EnableInClassList("max", max);
                              e.EnableInClassList("can", can == 1);
                              pips(lv);
                              price(max ? "check" : "coin", max ? "Max" : Hud.Money(G.Cost(u)));
                          });
            Pick(page, e, () => page.sel == u,
                 () =>
                 {
                     page.sel = u;
                     page.selG = null;
                     Detail(page);
                 },
                 () => G.Buy(u));
        }
        void Soul(TabPage page, VisualElement w, Group g)
        {
            bool initialOn = g == page.selG;
            var e = w.El("tile soul" + (initialOn ? " first on" : ""));
            if (initialOn) page.selTile = e;
            e.Plate("soul");
            e.Text(g.ability, "n");
            e.El("pips");
            var price = Price(e);
            int lastState = -1;
            page.live.Add(() =>
                          {
                              bool have = G.Ability(g.id), can = !have && G.Maxed(g) && G.Souls >= g.souls;
                              int st = have ? 2 : can ? 1 : 0;
                              if (st == lastState) return;
                              lastState = st;
                              e.EnableInClassList("max", have);
                              e.EnableInClassList("can", can);
                              e.EnableInClassList("off", !have && !can);
                              price(have ? "check" : "soul", have ? "Owned" : g.souls.ToString());
                          });
            Pick(page, e, () => page.selG == g,
                 () =>
                 {
                     page.selG = g;
                     page.sel = null;
                     Detail(page);
                 },
                 () => G.BuyAbility(g));
        }
        static System.Action<int> Pips(VisualElement e, int max)
        {
            var p = e.El("pips");
            for (int i = 0; i < max; i++) p.El("pip");
            int last = -1;
            return on =>
                   {
                       if (on == last) return;
                       last = on;
                       for (int i = 0; i < max; i++) p[i].EnableInClassList("on", i < on);
                   };
        }
        static System.Action<string, string> Price(VisualElement e)
        {
            var r = e.El("price row");
            var i = r.Icon("coin");
            var n = r.Text("", "h");
            string lastIcon = "coin", lastText = "";
            i.EnableInClassList("art", true);
            return (icon, t) =>
                   {
                       if (icon != lastIcon)
                       {
                           lastIcon = icon;
                           i.style.backgroundImage = Ui.Tex(icon);
                           i.EnableInClassList("art", icon == "coin");
                       }
                       if (t != lastText)
                       {
                           lastText = t;
                           n.text = t;
                       }
                   };
        }
        /// <summary>Hover shows a tile's details and a click buys it. On a touch screen the first tap only shows the details.</summary>
        void Pick(TabPage page, VisualElement e, System.Func<bool> on, System.Action show, System.Func<bool> buy)
        {
            e.pickingMode = PickingMode.Position;
            e.AddToClassList("nav");
            void Show()
            {
                if (on()) return;
                show();
                page.selTile?.RemoveFromClassList("on");
                page.selTile = e;
                e.AddToClassList("on");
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
        void Detail(TabPage page)
        {
            page.detail.Clear();
            page.liveDetail = null;
            if (page.selG != null)
            {
                var g = page.selG;
                page.detail.Plate("soul", "soul");
                page.detail.Text(g.ability, "n h");
                page.detail.Text(g.abilityDesc, "d");
                page.detail.El("grow");
                if (G.Ability(g.id))
                    page.detail.Text("Owned", "owned h");
                else if (!G.Maxed(g))
                    page.detail.Text($"Max out {g.name} first", "d");
                else
                    page.detail.Wide("soul", $"Unlock for {g.souls}", G.Souls < g.souls ? "dim" : "violet",
                                     () =>
                                     {
                                         if (!G.BuyAbility(g)) return;
                                         Refresh();
                                         Detail(page);
                                     });
                return;
            }
            var u = page.sel;
            if (u == null)
            {
                page.detail.Plate("lock");
                page.detail.Text("No tools yet", "n h");
                page.detail.Text("The barn sells the first one. Each tool brings upgrades of its own.", "d");
                return;
            }
            bool maxed = G.Maxed(u);
            page.detail.Plate(u.icon);
            page.detail.Text(u.name, "n h");
            page.detail.Text(u.desc, "d");
            var level = page.detail.Text("", "lv");
            var pips = Pips(page.detail, u.Max);
            page.detail.El("grow");
            Label from = null, to = null, buy = null;
            VisualElement wide = null;
            if (u.unit != "")
            {
                var r = page.detail.El("row change");
                from = r.Text("", "h");
                if (!maxed)
                {
                    r.Icon("arrow");
                    to = r.Text("", "h to");
                }
                page.detail.Text(u.unit, "u");
            }
            page.detail.El("grow");
            if (maxed)
                page.detail.Text("Maxed out", "owned h");
            else
            {
                wide = page.detail.Wide("coin", "", "alt",
                                        () =>
                                        {
                                            if (G.Buy(u)) Refresh();
                                        });
                buy = wide.Q<Label>();
            }
            page.liveDetail = () =>
                              {
                                  if (G.Maxed(u) != maxed)
                                  {
                                      Detail(page);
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
            page.liveDetail();
        }

        // ---- guide and awards ----------------------------------------------------------------------
        void BuildGuide(TabPage page)
        {
            var w = page.list.El("tiles");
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
        void BuildAwards(TabPage page)
        {
            var w = page.list.El("tiles");
            foreach (var a in Achievements.All.OrderBy(a => G.Ach.Contains(a.id) ? 0 : 1))
            {
                var e = w.El("award row" + (G.Ach.Contains(a.id) ? " on" : ""));
                e.Plate("trophy");
                var c = e.El("grow");
                c.Text(a.name, "n h");
                c.Text(a.desc, "s");
            }
            page.detail = page.body.El("detail");
            page.detail.Plate("trophy", "gold");
            page.detail.Text($"{G.Ach.Count} / {Achievements.All.Length}", "n h");
            page.detail.Text("awards", "d");
            Label Stat(string icon, string a)
            {
                var r = page.detail.El("row stat");
                r.Icon(icon);
                r.Text(a, "l");
                return r.Text("", "h");
            }
            var soldL = Stat("price", "Beets sold");
            var figL = Stat("star", "Figurines");
            var tgtL = Stat("accuracy", "Targets");
            var timeL = Stat("duration", "Time");
            page.live.Add(() =>
                          {
                              soldL.text = G.TotalSold.ToString("N0");
                              figL.text = G.Flags.Count(f => f.StartsWith("fig")) + " / 10";
                              tgtL.text = G.Flags.Count(f => f.StartsWith("target")).ToString();
                              timeL.text = $"{(int)G.PlayTime / 3600}h {(int)G.PlayTime / 60 % 60}m";
                          });
            Refresh();
        }

        // ---- map -------------------------------------------------------------------------------------
        Texture2D map;
        VisualElement sheet, me;
        readonly List<(VisualElement e, Robot r)> bots = new List<(VisualElement, Robot)>();
        readonly List<(Label l, int field)> mapLabels = new List<(Label, int)>();
        void BuildMap(TabPage page)
        {
            bots.Clear();
            mapLabels.Clear();
            mapFountains ??= FindObjectsByType<Fountain>(FindObjectsSortMode.None);
            mapGates ??= FindObjectsByType<Gate>(FindObjectsSortMode.None);
            var m = page.body.El(null, "map");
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
                var l = sheet.Text("", "lab h");
                Put(l, new Vector3(f.x, 0, f.z));
                mapLabels.Add((l, i));
            }
            foreach (var c in SellChute.All)
                if (c.Open && c.zone != 5) Pin(c.transform.position, "chute");
            foreach (var f in mapFountains)
                if (f.transform.position.y > -15) Pin(f.transform.position, "fountain");
            foreach (var g in mapGates)
                if (!G.Flags.Contains(g.uid)) Pin(g.transform.position, G.HasKey(g.zone) ? "key" : "lock");
            foreach (var r in Robot.All)
                if (r.Fixed && r.transform.position.y > -15) bots.Add((Pin(r.transform.position, "robots"), r));
            foreach (var q in G.Goals())
                if (q.at is Vector3 gp) Pin(Route.To(new Vector3(0, 5, 0), gp), q.icon).AddToClassList("goal");
            me = Pin(Vector3.zero, "arrow");
            RefreshMap(page);

            page.detail = page.body.El("detail keys");
            page.detail.Text("Gates", "cap h");
            for (int z = 0; z < 5; z++)
            {
                bool open = G.IsOpen(z);
                var r = page.detail.El("row gate" + (open ? " done" : G.HasKey(z) ? " have" : ""));
                r.Plate(open ? "check" : G.HasKey(z) ? "key" : "lock");
                var c = r.El("grow");
                c.Text(WorldData.ZoneName(z), "n h");
                if (!open) c.Text(G.KeyHint(z), "s");
            }
            page.detail.El("grow");
            var leg = page.detail.El("legend");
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
        void RefreshMap(TabPage page)
        {
            for (int k = 0; k < mapLabels.Count; k++)
            {
                var (l, i) = mapLabels[k];
                var f = G.W.Meta.fields[i];
                bool done = G.FieldIsDone(i);
                string txt = done ? "Done" : $"{100 * G.Beets.Sold[i] / f.count}%";
                if (l.text != txt) l.text = txt;
                l.EnableInClassList("done", done);
            }
            Pins();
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
