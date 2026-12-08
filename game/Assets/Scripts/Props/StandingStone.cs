using System.Collections;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>Six of these open the well. Each wants more Mandrakes than the last, and every one offered gives back a Beet
    /// Soul.</summary>
    public class StandingStone : Interactable
    {
        static readonly int[] hunger = { 1, 1, 2, 2, 3, 3 };
        public int id;
        Renderer glow;
        MaterialPropertyBlock mpb;
        float lit, lastLit = -1f;
        static readonly Color violet = new Color(.72f, .5f, 1);
        void Awake()
        {
            var t = Part("Glow");
            if (t) glow = t.GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
        }
        public bool Lit => G.Flags.Contains("stone" + id);
        int Fed => G.Flags.Count(f => f.StartsWith("fed" + id));
        public override string Prompt =>
            Lit ? (G.Mandrakes > 0 ? "[E] Offer a spare Mandrake for its soul" : null)
                : $"{(G.Mandrakes > 0 ? "[E] Offer a Mandrake" : "The stone is hungry for Mandrakes")}   {Fed} / {hunger[id]}";
        public override void Refresh()
        {
            lit = Lit ? 1 : 0;
            lastLit = -1f;
        }
        public override void Use()
        {
            if (G.Mandrakes < 1)
            {
                Sfx.Play("deny");
                return;
            }
            G.Mandrakes--;
            G.Souls++;
            bool was = Lit;
            G.Flags.Add($"fed{id}_{Fed}");
            if (Fed >= hunger[id]) G.Flags.Add("stone" + id);
            int n = G.Flags.Count(f => f.StartsWith("stone"));
            bool woke = !was && Lit;
            if (Lit) G.Achieve("stone");
            if (G.Step < 9) G.Advance(9);
            bool open = woke && n >= 6;
            if (open)
            {
                G.Advance(10);
                G.Achieve("portal");
            }
            G.Dirty();
            G.Save();
            Cine.Side(Offer(transform, new Vector3(0, .98f, .46f), violet));
            StartCoroutine(Wake(woke, open));
        }
        IEnumerator Wake(bool woke, bool open)
        {
            yield return new WaitForSeconds(1.15f);
            Sfx.Play("stone");
            G.Player.Shake(.3f);
            if (woke)
            {
                var well = FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => !p.back);
                Vector3 c = well.transform.position + Vector3.up * .6f;
                for (int k = 0; k < 3; k++)
                {
                    Cine.Bolt(transform.position + Vector3.up * 2.4f, c, violet, .4f, .12f);
                    yield return new WaitForSeconds(.16f);
                }
                if (open)
                {
                    yield return new WaitForSeconds(.4f);
                    while (Cine.Playing) yield return null;
                    Cine.Play(well.Opening());
                    yield break;
                }
                Hud.I.Big("The stone is awake!", $"+1 Beet Soul.  {G.Flags.Count(f => f.StartsWith("stone"))} of 6 stones");
            }
            else
                Hud.I.Big("+1 Beet Soul", Lit ? "Spend souls on tool abilities in the upgrade menu" : $"This stone wants {hunger[id] - Fed} more");
        }

        /// <summary>A Mandrake hops from the player into the bowl, curls up and turns into light.</summary>
        public static IEnumerator Offer(Transform at, Vector3 bowl, Color c)
        {
            var P = Game.I.Player;
            Vector3 a = P.cam.transform.TransformPoint(new Vector3(0, -.5f, .9f)), b = at.TransformPoint(bowl);
            var m = Refs.Make("Mandrake", a).transform;
            Sfx.Play("mandrake", .6f, a, 1.25f);
            for (float k = 0; k < 1; k += Time.deltaTime / .65f)
            {
                m.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .9f;
                m.rotation = Quaternion.Euler(k * 360, at.eulerAngles.y, 0);
                m.localScale = Vector3.one * Mathf.Lerp(.55f, .34f, k);
                yield return null;
            }
            m.SetPositionAndRotation(b, Quaternion.Euler(0, at.eulerAngles.y, 0));
            Fx.Dust(b, 3, .25f);
            for (float k = 0; k < 1; k += Time.deltaTime / .5f)
            {
                Cine.Glow(m, c * 2.2f, k);
                m.localScale = new Vector3(1 - k * .4f, 1 + Mathf.Sin(k * 18) * .12f, 1 - k * .4f) * .34f;
                if (Random.value < .5f) Fx.Sparkle(b + Vector3.up * .2f, c, 1, .7f);
                yield return null;
            }
            Destroy(m.gameObject);
            Fx.Sparkle(b + Vector3.up * .3f, c, 34, 2.2f);
            // its soul comes back
            for (float k = 0; k < 1; k += Time.deltaTime / .8f)
            {
                Vector3 q = Vector3.Lerp(b + Vector3.up * .5f, P.bag.position, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.3f;
                Fx.Sparkle(q, Color.Lerp(c, Color.white, .4f), 1, .15f);
                yield return null;
            }
            Sfx.Play("catch", .5f);
        }
        void Update()
        {
            if (G == null || !glow) return;
            float target = Lit ? 1 : Fed / (float)hunger[id] * .35f;
            if (lit <= 0f && target <= 0f && lastLit == 0f) return;
            lit = Mathf.MoveTowards(lit, target, Time.deltaTime);
            float k = lit * (1 + .18f * Mathf.Sin(Time.time * 2 + id));
            if (Mathf.Abs(k - lastLit) < .002f) return;
            lastLit = k;
            mpb.SetColor("_Tint", Color.Lerp(new Color(.16f, .14f, .2f), Color.white, k));
            mpb.SetFloat("_Emit", k * 1.8f);
            glow.SetPropertyBlock(mpb);
        }
    }
}
