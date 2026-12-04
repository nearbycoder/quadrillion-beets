using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>Flies out along the ground, uproots everything in its path and brings beets back.</summary>
    public class Boomerang : MonoBehaviour
    {
        Player P;
        Vector3 dir, side;
        float dist, range, angle;
        bool back;
        System.Action caught;
        readonly List<int> hit = new List<int>();
        readonly List<int> got = new List<int>();
        float snd;
        public static void Throw(Player p, float yaw, System.Action done)
        {
            var go = Refs.Make("Boomerang", p.cam.transform.position + p.transform.forward);
            var b = go.AddComponent<Boomerang>();
            b.P = p;
            b.dir = Quaternion.Euler(0, yaw, 0) * p.transform.forward;
            b.side = new Vector3(b.dir.z, 0, -b.dir.x);
            b.range = Game.I.Stat("brange");
            b.caught = done;
            go.transform.localScale = Vector3.one * 1.15f;
            b.o = p.transform.position;
        }
        Vector3 o;
        void Update()
        {
            var G = Game.I;
            if (G.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .04f), sp = 17 * G.Bonus("harvest");
            Vector3 p = transform.position;
            if (!back)
            {
                dist += sp * dt;
                float k = dist / range;
                p = o + dir * dist + side * Mathf.Sin(k * Mathf.PI) * range * .14f;
                if (k >= 1) back = true;
            }
            else
            {
                Vector3 to = P.bag.position - p;
                if (to.magnitude < 1)
                {
                    caught?.Invoke();
                    Sfx.Play("pick", .7f);
                    Destroy(gameObject);
                    return;
                }
                p += to.normalized * sp * dt;
            }
            p.y = Mathf.Lerp(transform.position.y, G.W.Height(p.x, p.z) + .55f, dt * 10);
            transform.position = p;
            angle += dt * 1300;
            transform.rotation = Quaternion.Euler(0, angle, 0);
            if ((snd -= dt) < 0)
            {
                snd = .16f;
                Sfx.Play("whoosh", .4f, p);
            }
            float w = G.Stat("bwidth");
            G.Beets.Query(p - Vector3.up * .4f, w * .5f + .3f, BeetWorld.OnlyPlanted | (back ? BeetWorld.AnyLoose : 0), hit);
            int fx = 0;
            foreach (int i in hit)
            {
                if (G.Beets.State[i] == BeetState.Planted)
                {
                    if (G.Beets.Pull(i, 400, Vector3.up * 3.4f) && fx++ < 4) Fx.Dirt(G.Beets.Pos[i], 4);
                }
                else if (back && !G.Beets.IsHoming(i) && G.Room > 0)
                    G.Take(i, P.bag);
            }
            foreach (var c in Physics.OverlapSphere(p, .5f, ~(1 << 2), QueryTriggerInteraction.Collide))
            {
                var t = c.GetComponentInParent<Target>();
                if (t) t.Hit();
            }
        }
        void OnDestroy()
        {
            if (!back) caught?.Invoke();
        }
    }
}
