using UnityEngine;

namespace Beets
{
    /// <summary>An explosive beet from the launcher, or a bomb from the plane.</summary>
    public class Grenade : MonoBehaviour
    {
        Vector3 v, spin;
        float r, power, life = 6;
        int cluster;
        bool bomb;
        public static void Fire(Vector3 p, Vector3 v, float r, float power, int cluster = 0, bool bomb = false)
        {
            var go = Refs.Make("Grenade", p);
            var g = go.AddComponent<Grenade>();
            g.v = v;
            g.r = r;
            g.power = power;
            g.cluster = cluster;
            g.bomb = bomb;
            g.spin = Random.insideUnitSphere * 500;
            if (bomb) go.transform.localScale = Vector3.one * 2;
        }
        void Update()
        {
            var G = Game.I;
            if (G.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .04f);
            v.y -= 14 * dt;
            Vector3 p = transform.position, d = v * dt;
            transform.Rotate(spin * dt);
            if (Random.value < dt * 25) Fx.Dust(p, 1, .3f);
            life -= dt;
            if (Physics.SphereCast(p, .14f, d.normalized, out var h, d.magnitude + .05f, ~(1 << 2),
                                   QueryTriggerInteraction.Collide))
            {
                var t = h.collider.GetComponentInParent<Target>();
                if (t) t.Hit();
                var b = h.collider.GetComponentInParent<Robot>();
                if (b && b.Fixed) b.Anger();
                if (!h.collider.isTrigger || t)
                {
                    Boom(h.point);
                    return;
                }
            }
            p += d;
            transform.position = p;
            if (p.y < G.W.Height(p.x, p.z) + .1f || life < 0 || p.y < .1f && p.y > -15) Boom(p);
        }
        void Boom(Vector3 p)
        {
            var G = Game.I;
            Fx.Boom(p, r, new Color(1, .35f, .45f));
            G.Beets.Explode(p, r, power);
            Target.Blast(p, r);
            float d = (G.Player.transform.position - p).magnitude;
            if (d < r && !bomb)
            {
                Vector3 k = G.Player.transform.position - p;
                k.y = 0;
                G.Player.Knock(k.normalized * 5 + Vector3.up * 9);
            }
            for (int i = 0; i < cluster; i++)
            {
                Vector3 q = Quaternion.Euler(0, i * 360f / cluster, 0) * Vector3.forward;
                Fire(p + Vector3.up * .5f, q * 4.6f + Vector3.up * 6, r * .75f, power * .7f);
            }
            Destroy(gameObject);
        }
    }
}
