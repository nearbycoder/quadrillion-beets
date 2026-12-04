using System.Linq;
using UnityEngine;

namespace Beets
{
    public class SoulPylon : Interactable
    {
        public int id;
        Transform orb;
        float lit, y0;
        Renderer r;
        MaterialPropertyBlock mpb;
        void Awake()
        {
            orb = Part("Orb");
            mpb = new MaterialPropertyBlock();
            if (orb)
            {
                y0 = orb.localPosition.y;
                r = orb.GetComponent<Renderer>();
            }
        }
        bool Lit => G.Flags.Contains("pylon" + id);
        public override string Prompt => Lit ? null : G.Mandrakes > 0 ? "[E] Offer a Mandrake" : "The pylon wants a Mandrake";
        public override void Refresh() => lit = Lit ? 1 : 0;
        public override void Use()
        {
            if (Lit) return;
            if (G.Mandrakes < 1)
            {
                Sfx.Play("deny");
                return;
            }
            G.Mandrakes--;
            G.Souls++;
            G.Flags.Add("pylon" + id);
            StartCoroutine(Light());
            G.Dirty();
            G.Save();
        }
        System.Collections.IEnumerator Light()
        {
            int n = G.Flags.Count(f => f.StartsWith("pylon"));
            yield return StandingStone.Offer(transform, new Vector3(0, 1.22f, .66f), new Color(.5f, .9f, 1));
            Sfx.Play("stone");
            G.Player.Shake(.4f);
            Fx.Sparkle(transform.position + Vector3.up * 5, new Color(.5f, .9f, 1), 50, 3);
            var gate = FindFirstObjectByType<GreatGate>();
            Cine.Bolt(transform.position + Vector3.up * 5.1f, gate.transform.position + Vector3.up * 6, new Color(.6f, .95f, 1), 1.2f, .2f);
            if (n < 3)
            {
                Hud.I.Big($"Pylon {n} of 3", "+1 Beet Soul");
                yield break;
            }
            G.Advance(12);
            while (Cine.Playing) yield return null;
            Cine.Play(gate.Opening());
        }
        void Update()
        {
            if (G == null || !orb) return;
            lit = Mathf.MoveTowards(lit, Lit ? 1 : 0, Time.deltaTime);
            var p = orb.localPosition;
            p.y = y0 + Mathf.Sin(Time.time * 1.4f + id) * .12f * lit;
            orb.localPosition = p;
            orb.Rotate(0, Time.deltaTime * 60 * lit, 0);
            mpb.SetColor("_Tint", Color.Lerp(new Color(.15f, .16f, .2f), new Color(.6f, 1.2f, 1.5f), lit));
            mpb.SetFloat("_Emit", lit * 2);
            r.SetPropertyBlock(mpb);
        }
    }
}
