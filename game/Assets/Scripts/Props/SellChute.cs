using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>Buys beets: straight from the bag, from crates, and from the ground once suction is upgraded.</summary>
    public class SellChute : Interactable
    {
        public static readonly List<SellChute> All = new List<SellChute>();
        public int cost, zone;
        public GameObject openModel, lockedModel;
        public bool Open => cost == 0 || Flag;
        float t;
        readonly List<int> hit = new List<int>();

        void Awake()
        {
            All.Add(this);
            t = Random.value * .2f;
        }
        void OnDestroy() => All.Remove(this);
        public override string Prompt => !Open              ? $"[E] Unlock this chute  -  {Money(cost)}"
                                         : G.Player.Holding ? $"[E] Sell crate  ({G.Player.Holding.Count} beets)"
                                         : G.BagCount > 0   ? $"[E] Sell {G.BagCount} beets"
                                                            : "Beet chute";
        public override void Refresh()
        {
            if (openModel) openModel.SetActive(Open);
            if (lockedModel) lockedModel.SetActive(!Open);
        }
        public override void Use()
        {
            if (Open)
            {
                G.SellBag(transform.position + Vector3.up * 1.1f);
                return;
            }
            if (!G.Pay(cost)) return;
            Flag = true;
            Refresh();
            G.Achieve("chute");
            Fx.Coins(transform.position + Vector3.up, 16);
            Sfx.Play("unlock");
        }
        public void Take(Crate c)
        {
            if (!c) return;
            if (c.thrown && (c.thrownFrom - transform.position).magnitude > 12) G.Achieve("dunk");
            int[] n = c.n;
            c.Kill();
            G.Sell(n, transform.position + Vector3.up * 1.1f);
        }
        public static SellChute Nearest(Vector3 p, int zone) => All.Where(c => c.Open && (zone < 0 || c.zone == zone))
                                                                    .OrderBy(c => (c.transform.position - p).sqrMagnitude)
                                                                    .FirstOrDefault();

        void Update()
        {
            if (G == null || G.InMenu || G.Paused || !Open || (t -= Time.deltaTime) > 0) return;
            t = .2f;
            Vector3 p = transform.position;
            for (int i = Crate.All.Count - 1; i >= 0; i--)
            {
                var c = Crate.All[i];
                if (!c.held && !c.hauled && (c.transform.position - p).sqrMagnitude < 4.4f)
                {
                    Take(c);
                    return;
                }
            }
            float r = G.Stat("suction");
            if (r <= 0) return;
            var B = G.Beets;
            B.Query(p, r, BeetWorld.AnyLoose, hit, 40);
            int[] n = null;
            foreach (int i in hit)
                if (!B.IsHoming(i))
                {
                    n ??= new int[G.Bag.Length];
                    n[B.Field[i]]++;
                    B.Home(i, transform);
                }
            if (n != null) G.Sell(n, p + Vector3.up);
        }
    }
}
