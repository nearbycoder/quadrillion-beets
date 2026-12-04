using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>A crop duster that carpet-bombs a strip of field, then optional drones that tidy up.</summary>
    public class Airstrike : MonoBehaviour
    {
        public static void Call(Vector3 at, Vector3 dir)
        {
            var a = new GameObject("Airstrike").AddComponent<Airstrike>();
            a.StartCoroutine(a.Run(at, dir));
        }
        IEnumerator Run(Vector3 at, Vector3 dir)
        {
            var G = Game.I;
            dir.y = 0;
            dir.Normalize();
            Vector3 a = at - dir * 150;
            a.y = at.y + 22;
            var pl = Refs.Make("Plane", a, Quaternion.LookRotation(dir)).transform;
            var prop = Parts.Find(pl, "Prop");
            int n = G.Count("abombs"), done = 0;
            float r = G.Stat("arad"), gap = r * 1.15f, first = -gap * (n - 1) * .5f;
            Sfx.Play("plane", 1);
            for (float d = -150; d < 170; d += Time.deltaTime * 46)
            {
                if (G.Paused)
                {
                    yield return null;
                    d -= Time.deltaTime * 46;
                    continue;
                }
                pl.position = new Vector3(at.x, at.y + 22 + Mathf.Max(0, d - 60) * .15f, at.z) + dir *d;
                pl.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, Mathf.Sin(d * .05f) * 6);
                if (prop) prop.Rotate(0, 0, Time.deltaTime * 2000);
                while (done < n && d > first + done * gap - 24)
                {
                    Grenade.Fire(pl.position - Vector3.up, dir * 14 + Vector3.down * 4, r, 9999, 0, true);
                    done++;
                }
                yield return null;
            }
            Destroy(pl.gameObject);
            if (G.Ability("Airstrike"))
                for (int i = 0; i < 5; i++)
                {
                    var dr = Refs.Make("Drone", at + dir * (i - 2) * gap * n * .2f + Vector3.up * 30).AddComponent<Drone>();
                    dr.home = at + dir * (i - 2) * gap * n * .2f;
                }
            Destroy(gameObject);
        }
    }

    /// <summary>Collects loose beets around its drop point, then leaves them in a crate.</summary>
    public class Drone : MonoBehaviour
    {
        public Vector3 home;
        int[] n;
        int count, target = -1;
        float life = 14, t;
        readonly List<int> hit = new List<int>();
        void Start() { n = new int[Game.I.Bag.Length]; }
        void Update()
        {
            var G = Game.I;
            if (G.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            life -= dt;
            var B = G.Beets;
            Vector3 p = transform.position;
            foreach (Transform c in transform)
                if (c.name.StartsWith("Prop") || c.name.StartsWith("Rotor")) c.Rotate(0, dt * 1800, 0);
            if (life < 0)
            {
                if (count > 0)
                {
                    Crate.Spawn(new Vector3(p.x, G.W.Height(p.x, p.z) + 1, p.z), (int[])n.Clone());
                    count = 0;
                    System.Array.Clear(n, 0, n.Length);
                }
                transform.position += Vector3.up * dt * 14;
                if (life < -4) Destroy(gameObject);
                return;
            }
            if (target < 0 || B.State[target] == BeetState.Gone || B.IsHoming(target))
                target = B.FindFar(home, 16, BeetWorld.AnyLoose);
            Vector3 to = target >= 0 ? B.Pos[target] + Vector3.up * 1.7f : home + Vector3.up * 4;
            transform.position = Vector3.MoveTowards(p, to, dt * 11);
            if ((t -= dt) > 0 || (to - p).magnitude > 1.5f || target < 0) return;
            t = .18f;
            B.Query(B.Pos[target], 2, BeetWorld.AnyLoose, hit, 26);
            foreach (int i in hit)
                if (!B.IsHoming(i))
                {
                    n[B.Field[i]]++;
                    count++;
                    B.Home(i, transform);
                }
            Sfx.Play("suck", .4f, p);
            target = -1;
        }
        void OnDestroy()
        {
            if (count > 0 && Game.I && Game.I.gameObject.scene.isLoaded) Crate.Spawn(home + Vector3.up, n);
        }
    }
}
