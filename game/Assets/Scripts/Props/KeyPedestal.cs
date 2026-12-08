using System.Collections;
using UnityEngine;

namespace Beets
{
    /// <summary>
    /// Holds a key or a propeller. The prize is always on show: dim while its field still has beets in it,
    /// and lit by a column of light once it can be taken. Field -1 is free.
    /// </summary>
    public class KeyPedestal : Interactable
    {
        public int field, gate;
        public string reward;
        GameObject item;
        Beam beam;
        Renderer icon;
        MaterialPropertyBlock m;
        float t, ready, lastLit = -1f;
        static readonly Color gold = new Color(1, .82f, .35f);
        public bool Ready => field < 0 || G.FieldIsDone(field);
        public bool IsKey => reward == "key";
        Vector3 Top => transform.position + Vector3.up * 1.12f;

        void Awake()
        {
            m = new MaterialPropertyBlock();
            Transform k = Part("IconKey"), p = Part("IconProp");
            if (!k || !p) return;
            k.gameObject.SetActive(IsKey);
            p.gameObject.SetActive(!IsKey);
            icon = (IsKey ? k : p).GetComponent<Renderer>();
        }
        public override string Prompt
        {
            get {
                if (Flag) return null;
                string what = IsKey ? Game.KeyName(gate) : "propeller";
                if (Ready) return "[E] Take the " + what;
                var f = G.W.Meta.fields[field];
                return $"Sell all of {WorldData.ZoneName(f.zone)} {f.num} to earn the {what}   {G.Beets.Sold[field]:N0} / {f.count:N0}";
            }
        }
        public override void Refresh()
        {
            if (item) Destroy(item);
            item = null;
            if (beam) Destroy(beam.gameObject);
            beam = null;
            ready = !Flag && Ready ? 1 : 0;
            lastLit = -1f;
        }
        public override void Use()
        {
            if (Flag) return;
            if (!Ready)
            {
                Sfx.Play("deny", .6f);
                return;
            }
            Flag = true;
            Sfx.Play("field");
            Fx.Sparkle(Top + Vector3.up * .4f, gold, 30, 1.6f);
            if (beam) beam.Kill();
            beam = null;
            var it = item;
            item = null;
            Cine.Side(Fly(it));
            if (IsKey)
            {
                G.GiveKey(gate);
                Hud.I.Big("Got the " + Game.KeyName(gate) + "!", "It opens " + Gate.Where(gate));
            }
            else
            {
                G.Propellers++;
                Hud.I.Big("Got a propeller!", "Give it to any robot you have fixed and it can fly");
            }
            G.Dirty();
            G.Save();
        }
        /// <summary>The prize hops off the plinth and into the player's hand.</summary>
        IEnumerator Fly(GameObject it)
        {
            if (!it) yield break;
            it.transform.SetParent(null, true);
            Paint(it, 1);
            Vector3 a = it.transform.position, s = it.transform.localScale;
            var cam = G.Player.cam.transform;
            for (float k = 0; k < 1; k += Time.deltaTime / .62f)
            {
                Vector3 b = cam.TransformPoint(new Vector3(-.30f, -.34f, .62f));
                float e = Cine.Ease(k);
                it.transform.position = Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .55f;
                it.transform.Rotate(0, Time.deltaTime * 520, 0, Space.World);
                it.transform.localScale = s * Mathf.Lerp(1, .42f, e);
                if (Random.value < Time.deltaTime * 30) Fx.Sparkle(it.transform.position, gold, 1, .3f);
                yield return null;
            }
            Destroy(it);
            if (IsKey) G.Player.belt.ShowKey(3.2f);
        }
        void Paint(GameObject g, float k)
        {
            m.Clear();
            m.SetColor("_Tint", Color.Lerp(new Color(.20f, .21f, .30f), Color.white, k));
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(m);
        }
        void Update()
        {
            if (G == null || G.InMenu) return;
            if (icon)
            {
                float lit = Flag ? 0 : Mathf.Lerp(.25f, 1.6f + Mathf.Sin(Time.time * 3) * .3f, ready);
                if (Mathf.Abs(lit - lastLit) > .004f)
                {
                    lastLit = lit;
                    m.Clear();
                    m.SetColor("_Tint", Color.white * Mathf.Clamp(lit, .18f, 1));
                    m.SetFloat("_Emit", lit);
                    icon.SetPropertyBlock(m);
                }
            }
            if (Flag) return;
            if (!item)
            {
                item = Refs.Make(IsKey ? "Key" : "Propeller", Top, default, transform);
                if (IsKey) item.transform.localScale = Vector3.one * .8f;
                Paint(item, ready);
            }
            if (Ready && ready < 1)
            {
                if (ready <= 0)
                {
                    Sfx.Play("unlock", 1, transform.position);
                    Fx.Sparkle(Top + Vector3.up * .4f, gold, 40, 2);
                }
                ready = Mathf.MoveTowards(ready, 1, Time.deltaTime * 1.4f);
                Paint(item, ready);
            }
            if (ready > 0 && !beam) beam = Cine.Light(transform.position + Vector3.up * .9f, .5f, 26, gold, .34f);
            t += Time.deltaTime * Mathf.Lerp(.35f, 1, ready);
            float pop = Mathf.Sin(ready * Mathf.PI) * .5f;
            item.transform.localPosition = new Vector3(0, (IsKey ? 1.16f : 1.4f) + (.06f + Mathf.Sin(t * 2) * .06f) * ready + pop, 0);
            item.transform.localRotation = Quaternion.Euler(0, t * 75, IsKey ? 0 : 12);
            if (ready >= 1 && Random.value < Time.deltaTime * 4) Fx.Sparkle(item.transform.position + Vector3.up * .5f, gold, 1, .4f);
        }
    }
}
