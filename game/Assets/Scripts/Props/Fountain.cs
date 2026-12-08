using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>A bowl of something good. Drinking empties it and the spout slowly fills it again.</summary>
    public class Fountain : Interactable
    {
        public string buff;
        Transform water, stream;
        float wait, total = 1, level = 1, y0;
        bool posed;
        MaterialPropertyBlock m;
        Renderer wr, sr;
        static readonly Dictionary<string, string> text =
            new Dictionary<string, string> { { "speed", "Swift water: run 40% faster" },
                                             { "income", "Golden water: beets sell for 20% more" },
                                             { "harvest", "Wild water: harvest 40% faster" } };
        Color Tone => buff == "speed"    ? new Color(.45f, .95f, 1.05f)
                      : buff == "income" ? new Color(1.5f, 1.05f, .42f)
                                         : new Color(.75f, 1.25f, .5f);
        void Awake()
        {
            water = Part("Water");
            stream = Part("Stream");
            m = new MaterialPropertyBlock();
            if (water) y0 = water.localPosition.y;
            wr = water ? water.GetComponent<Renderer>() : null;
            sr = stream ? stream.GetComponent<Renderer>() : null;
        }
        public override string Prompt => wait > 0 ? $"Refilling  {Mathf.CeilToInt(wait)}s" : "[E] Drink  -  " + text[buff];
        public override void Refresh()
        {
            wait = 0;
            level = 1;
            posed = false;
            Pose();
        }
        public override void Use()
        {
            if (wait > 0)
            {
                Sfx.Play("deny", .6f);
                return;
            }
            G.Buffs[buff] = G.Stat("fdur");
            total = wait = G.Stat("frefill") + G.Stat("fdur") * .5f;
            Sfx.Play("drink");
            Fx.Splash(transform.TransformPoint(new Vector3(0, 1.1f, .12f)), Tone);
            Hud.I.Toast(text[buff]);
            G.Achieve("fountain");
            G.Dirty();
        }
        /// <summary>The bowl is round inside, so the surface has to shrink as it drops or it would poke through the stone.</summary>
        void Pose()
        {
            posed = true;
            if (!water) return;
            float r = level < .3f ? Mathf.Lerp(.30f, .47f, level / .3f) : level < .75f ? Mathf.Lerp(.47f, .55f, (level - .3f) / .45f) : Mathf.Lerp(.55f, .572f, (level - .75f) * 4);
            water.localPosition = new Vector3(water.localPosition.x, y0 - .145f * (1 - level), water.localPosition.z);
            water.localScale = new Vector3(r / .572f, 1, r / .572f);
            water.gameObject.SetActive(level > .02f);
            m.SetColor("_Tint", Tone);
            wr.SetPropertyBlock(m);
            if (!stream) return;
            // the spout runs while the bowl is filling and trickles once it is full
            bool run = wait <= 0 || wait < total - 1.2f;
            stream.gameObject.SetActive(run);
            float w = wait > 0 ? 1 : .62f;
            stream.localScale = new Vector3(w, 1, w);
            sr.SetPropertyBlock(m);
        }
        void Update()
        {
            if (G == null || G.Paused) return;
            bool moving = wait > 0 || level < 1f || !posed;
            if (wait > 0) wait -= Time.deltaTime;
            if (moving)
            {
                float want = wait > 0 ? Mathf.Clamp01(1 - wait / total) : 1;
                level = Mathf.MoveTowards(level, want, Time.deltaTime * (want < level ? 1.1f : .6f));
                Pose();
            }
            if ((G.Player.transform.position - transform.position).sqrMagnitude < 1600 && Random.value < Time.deltaTime * 5 &&
                stream && stream.gameObject.activeSelf)
                Fx.Drip(transform.TransformPoint(new Vector3(0, 1.06f - .145f * (1 - level), -.165f)), Tone);
        }
    }
}
