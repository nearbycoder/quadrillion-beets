using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beets
{
    /// <summary>Small helpers for building UI Toolkit trees in code.</summary>
    public static class Ui
    {
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        static bool warmed;
        public static void Warm()
        {
            if (warmed) return;
            warmed = true;
            foreach (var t in Resources.LoadAll<Texture2D>("Icons")) icons[t.name] = t;
        }
        public static Texture2D Tex(string n)
        {
            if (!icons.TryGetValue(n, out var t)) icons[n] = t = Resources.Load<Texture2D>("Icons/" + n);
            return t;
        }
        public static VisualElement El(this VisualElement p, string cls = null, string name = null)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            if (cls != null)
                foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            p.Add(e);
            return e;
        }
        public static Label Text(this VisualElement p, string t, string cls = null, string name = null)
        {
            var e = new Label(t) { name = name, pickingMode = PickingMode.Ignore };
            if (cls != null)
                foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            p.Add(e);
            return e;
        }
        public static VisualElement Icon(this VisualElement p, string n, string cls = "icon")
        {
            var e = p.El(cls);
            e.style.backgroundImage = Tex(n);
            return e;
        }
        public static Label Button(this VisualElement p, string t, string cls, System.Action click)
        {
            var b = p.Text(t, cls);
            b.AddToClassList("h");
            b.Click(click);
            return b;
        }
        /// <summary>A button with an icon in front of the words.</summary>
        public static VisualElement Wide(this VisualElement p, string icon, string t, string cls, System.Action click)
        {
            var b = p.El("wide row " + cls);
            b.Icon(icon).EnableInClassList("coin", icon == "coin");
            b.Text(t, "h");
            b.Click(click);
            return b;
        }
        /// <summary>One line of a full-screen menu.</summary>
        public static VisualElement Item(this VisualElement p, string icon, string t, string sub, System.Action click)
        {
            var b = p.El("item row");
            b.El("plate").Icon(icon);
            var c = b.El();
            c.Text(t, "t h");
            if (sub != null) c.Text(sub, "s");
            b.Click(click);
            return b;
        }
        /// <summary>An icon on a round coloured plate.</summary>
        public static VisualElement Plate(this VisualElement p, string icon, string cls = "")
        {
            bool art = icon.StartsWith("t_") || icon == "coin" || icon == "beet" || icon == "mandrake";
            var e = p.El(("plate " + cls).Trim());
            e.EnableInClassList("pale", art);
            e.Icon(icon).EnableInClassList("art", art);
            return e;
        }
        /// <summary>The title on a ribbon across the top of a panel.</summary>
        public static void Ribbon(this VisualElement p, string t) => p.El("ribbon").Text(t, "h");
        public static void Click(this VisualElement e, System.Action click)
        {
            e.pickingMode = PickingMode.Position;
            e.AddToClassList("nav");
            e.userData = (System.Action)(() =>
                                         {
                                             Sfx.Play("click", .5f);
                                             click();
                                         });
            e.RegisterCallback<ClickEvent>(_ => ((System.Action)e.userData)());
            e.RegisterCallback<PointerEnterEvent>(
                _ => Sfx.Play("hover", .25f));
        }
        public static VisualElement Tint(this VisualElement e, Color c)
        {
            e.style.unityBackgroundImageTintColor = c;
            return e;
        }
        public static readonly Color Beet = new Color32(186, 32, 94, 255), Ink = new Color32(74, 34, 46, 255);
        public static void Show(this VisualElement e, bool on) => e.EnableInClassList("hide", !on);
    }
}
