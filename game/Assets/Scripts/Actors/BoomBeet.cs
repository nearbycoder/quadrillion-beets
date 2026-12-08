using UnityEngine;

namespace Beets
{
    /// <summary>A volatile beet that hops after the player and explodes, unless someone pulls its fuse.</summary>
    public class BoomBeet : Interactable
    {
        public static int ActiveCount;
        float t, hop;
        bool done;
        MaterialPropertyBlock mpb;
        Renderer[] rs;
        void OnEnable() => ActiveCount++;
        void OnDisable() => ActiveCount--;
        public static void Spawn(Vector3 p)
        {
            if (ActiveCount > 1) return;
            var go = Refs.Make("BoomBeet", p);
            go.AddComponent<BoomBeet>();
            var c = go.AddComponent<SphereCollider>();
            c.isTrigger = true;
            c.radius = .8f;
            c.center = Vector3.up * .6f;
            Fx.Dirt(p, 24);
            Sfx.Play("fuse", .9f, p);
        }
        void Start()
        {
            rs = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
        }
        public override string Prompt => done ? null : "[E] Pull the fuse!";
        public override void Use()
        {
            if (done) return;
            done = true;
            G.Achieve("defuse");
            G.Earn(6 + G.Price * 40);
            Sfx.Play("catch");
            Fx.Coins(transform.position, 14);
            Destroy(gameObject);
        }
        void Update()
        {
            if (G.Paused || done) return;
            float dt = Time.deltaTime;
            t += dt;
            hop += dt * 2.2f;
            Vector3 p = transform.position, d = G.Player.transform.position - p;
            d.y = 0;
            float far = d.magnitude;
            if (far > 1.2f && far < 26)
            {
                Vector3 q = p + d.normalized * dt * 3.2f;
                if (!G.W.Blocked(q.x, q.z)) p = q;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 8);
            }
            p.y = G.W.Height(p.x, p.z) + Mathf.Abs(Mathf.Sin(hop * Mathf.PI)) * .55f;
            transform.position = p;
            float f = Mathf.Max(0, Mathf.Sin(t * t * 2.4f));
            mpb.SetColor("_Flash", new Color(1, .45f, .2f, f * 1.6f));
            foreach (var r in rs) r.SetPropertyBlock(mpb);
            transform.localScale = Vector3.one * (1 + f * .12f);
            if (t < 6 && !(far < 1.5f && t > 2.4f)) return;
            done = true;
            Vector3 at = transform.position + Vector3.up * .3f;
            Fx.Boom(at, 5, new Color(1, .5f, .2f));
            G.Beets.Explode(at, 5);
            if (far < 5.5f)
            {
                G.Player.Knock(d.normalized * 11 + Vector3.up * 8);
                G.Achieve("boom");
            }
            Destroy(gameObject);
        }
    }
}
