using UnityEngine;

namespace Beets
{
    /// <summary>All particles, emitted from a handful of shared systems.</summary>
    public class Fx : MonoBehaviour
    {
        static Fx I;
        ParticleSystem dirt, puff, star, leaf, coin, swirl;
        void Awake() { I = this; }
        void Start()
        {
            dirt = Make("FX_Disc", 1.4f, .9f, 2.2f);
            puff = Make("FX_Puff", -.06f, 1.1f, 0);
            star = Make("FX_Star", -.1f, .8f, 0);
            leaf = Make("FX_Leaf", .5f, 1.4f, 1.5f);
            coin = Make("FX_Disc", 1.3f, .9f, 0);
            swirl = Make("FX_Swirl", 0, .35f, 0);
            var s = puff.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .4f, 1, 1.6f));
        }
        ParticleSystem Make(string mat, float g, float life, float spin)
        {
            var go = new GameObject(mat);
            go.transform.parent = transform;
            var p = go.AddComponent<ParticleSystem>();
            p.Stop();
            var m = p.main;
            m.loop = false;
            m.playOnAwake = false;
            m.startLifetime = life;
            m.gravityModifier = g;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 3000;
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = p.emission;
            e.enabled = false;
            var sh = p.shape;
            sh.enabled = false;
            var c = p.colorOverLifetime;
            c.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.9f, .55f), new GradientAlphaKey(0, 1) });
            c.color = gr;
            if (spin > 0)
            {
                var r = p.rotationOverLifetime;
                r.enabled = true;
                r.z = new ParticleSystem.MinMaxCurve(-spin, spin);
            }
            var rd = go.GetComponent<ParticleSystemRenderer>();
            rd.sharedMaterial = Refs.Mat(mat);
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }
        static void E(ParticleSystem s, Vector3 p, int n, float sp, float up, Color a, Color b, float s0, float s1,
                      float spread = .2f, float life = 0)
        {
            if (!s) return;
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitSphere * sp;
                v.y = Mathf.Abs(v.y) * .5f + up * Random.Range(.5f, 1.1f);
                var e = new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * spread, velocity = v,
                                                        startColor = Color.Lerp(a, b, Random.value),
                                                        startSize = Random.Range(s0, s1), rotation = Random.Range(0, 360f) };
                if (life > 0) e.startLifetime = life * Random.Range(.7f, 1.2f);
                s.Emit(e, 1);
            }
        }
        static readonly Color D0 = new Color(.30f, .15f, .08f), D1 = new Color(.50f, .30f, .17f),
                              L0 = new Color(.35f, .65f, .15f), L1 = new Color(.6f, .85f, .25f);
        public static void Dirt(Vector3 p, int n = 8)
        {
            if (!I) return;
            E(I.dirt, p, n, 1.6f, 2.6f, D0, D1, .03f, .1f);
            E(I.leaf, p + Vector3.up * .25f, n / 3, 1.2f, 1.6f, L0, L1, .06f, .13f);
        }
        public static void Dust(Vector3 p, int n = 4, float s = .5f)
        {
            if (I) E(I.puff, p, n, .8f, .5f, new Color(.72f, .56f, .42f, .35f), new Color(.85f, .72f, .58f, .3f), s * .6f, s);
        }
        public static void Coins(Vector3 p, int n)
        {
            if (!I) return;
            E(I.coin, p + Vector3.up * .3f, n, 1.4f, 4.4f, new Color(1, .75f, .12f), new Color(1, .9f, .45f), .08f, .16f);
            E(I.star, p + Vector3.up * .5f, n / 2 + 2, 1.2f, 1.2f, new Color(1, .95f, .5f), Color.white, .12f, .3f);
        }
        public static void Sparkle(Vector3 p, Color c, int n = 10, float sp = 1.2f)
        {
            if (I) E(I.star, p, n, sp, .9f, c, Color.Lerp(c, Color.white, .55f), .08f, .26f, .4f + n * .006f);
        }
        public static void Swirl(Vector3 p, Color c)
        {
            if (I) E(I.swirl, p, 1, .05f, 0, c, c, .5f, .9f, .05f, .25f);
        }
        public static void Splash(Vector3 p, Color? c = null)
        {
            if (I) E(I.coin, p, 26, 1.6f, 3, c ?? new Color(.5f, .9f, 1), Color.white, .03f, .09f, .25f);
        }
        public static void Drip(Vector3 p, Color c)
        {
            if (I) E(I.coin, p, 1, .5f, .9f, c, Color.white, .012f, .03f, .03f, .4f);
        }
        /// <summary>A soft pop without the dirt, for balloons.</summary>
        public static void Boom2(Vector3 p, float r, Color c)
        {
            if (!I) return;
            E(I.dirt, p, 34, r * 3.4f, 1, c, Color.white, .07f, .20f, r * .6f);
            E(I.puff, p, 6, r, .4f, Color.white, c, r * .4f, r * .8f, r * .4f, .5f);
        }
        public static void Boom(Vector3 p, float r, Color c)
        {
            if (!I) return;
            E(I.puff, p, 16, r * 1.1f, 1.2f, Color.Lerp(c, Color.white, .3f), c * .7f, r * .5f, r * .95f, r * .35f, .7f);
            E(I.star, p, 14, r * 2.2f, 2, new Color(1, .9f, .5f), Color.white, .3f, .8f);
            Dirt(p, 28);
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.transform.position = p;
            g.GetComponent<Renderer>().sharedMaterial = Refs.Mat("FX_Flash");
            g.AddComponent<Flash>().r = r;
            Sfx.Play("boom", .9f, p);
            var pl = Game.I.Player;
            float d = Vector3.Distance(pl.transform.position, p);
            pl.Shake(Mathf.Clamp01(1.2f - d / 30) * .55f);
        }
    }
    public class Flash : MonoBehaviour
    {
        public float r = 3;
        float t;
        MaterialPropertyBlock mpb;
        Renderer rd;
        void Update()
        {
            t += Time.deltaTime * 4.5f;
            mpb ??= new MaterialPropertyBlock();
            rd ??= GetComponent<Renderer>();
            transform.localScale = Vector3.one * r * (.7f + .9f * Mathf.Sqrt(Mathf.Min(t, 1)));
            mpb.SetColor("_Tint", new Color(1, .62f, .3f, .3f * Mathf.Max(0, 1 - t) * (1 - t)));
            rd.SetPropertyBlock(mpb);
            if (t > 1) Destroy(gameObject);
        }
    }
}
