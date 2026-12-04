using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>A hidden collectible; once found it stands on the shelf in the barn.</summary>
    public class Figurine : Interactable
    {
        public int id;
        public string title;
        public bool shelf;
        string Key => "fig" + id;
        bool Found => G.Flags.Contains(Key);
        public override string Prompt => shelf ? (Found ? title : null) : Found ? null : "[E] Pick up " + title;
        public override void Refresh() => gameObject.SetActive(Found == shelf);
        public override void Use()
        {
            if (shelf)
            {
                Sfx.Play("squeak");
                return;
            }
            G.Flags.Add(Key);
            G.Achieve("fig1");
            int n = G.Flags.Count(f => f.StartsWith("fig"));
            if (n >= 10) G.Achieve("figs");
            Hud.I.Big(title, $"Figurine {n} of 10 - it is on the shelf in the barn");
            Sfx.Play("field");
            Fx.Sparkle(transform.position, new Color(1, .9f, .4f), 20);
            foreach (var f in FindObjectsByType<Figurine>(FindObjectsInactive.Include, FindObjectsSortMode.None)) f.Refresh();
            G.Dirty();
        }
    }
}
