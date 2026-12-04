using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>A box of beets that can be carried, thrown into a chute or hauled by robots.</summary>
    public class Crate : Interactable
    {
        public static readonly List<Crate> All = new List<Crate>();
        public int[] n;
        public int Count;
        public bool hauled, held;
        public Robot claimed;
        public Vector3 thrownFrom;
        public bool thrown;
        Rigidbody rb;
        Collider col;
        Vector3 safe;
        float t;

        public static Crate Spawn(Vector3 p, int[] n)
        {
            var go = Refs.Make("Crate", p, Quaternion.Euler(0, Random.Range(0, 360), 0));
            var c = go.AddComponent<Crate>();
            c.n = n;
            c.Count = n.Sum();
            c.safe = p;
            var b = go.AddComponent<BoxCollider>();
            b.center = new Vector3(0, .34f, 0);
            b.size = new Vector3(.95f, .68f, .7f);
            c.col = b;
            c.rb = go.AddComponent<Rigidbody>();
            c.rb.mass = 12;
            c.rb.linearDamping = .1f;
            c.rb.angularDamping = 1.5f;
            c.rb.interpolation = RigidbodyInterpolation.Interpolate;
            c.rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            All.Add(c);
            return c;
        }
        public void Kill()
        {
            All.Remove(this);
            if (this) Destroy(gameObject);
        }
        void OnDestroy() => All.Remove(this);
        public override string Prompt => hauled || held ? null : $"[E] Carry crate  ({Count} beets)";
        public override void Use() => G.Player.Grab(this);
        public void Hold(Transform cam)
        {
            held = true;
            claimed = null;
            rb.isKinematic = true;
            col.enabled = false;
            transform.SetParent(cam);
            transform.localPosition = new Vector3(0, -.92f, 1.15f);
            transform.localRotation = Quaternion.identity;
        }
        public void Release(Vector3 v)
        {
            transform.SetParent(null);
            transform.localScale = Vector3.one;
            held = hauled = false;
            col.enabled = true;
            rb.isKinematic = false;
            rb.linearVelocity = v;
            rb.angularVelocity = Random.insideUnitSphere * v.magnitude * .25f;
            thrownFrom = transform.position;
            thrown = v.magnitude > 5;
        }
        public void Haul(Transform t, int slot)
        {
            hauled = true;
            rb.isKinematic = true;
            col.enabled = false;
            transform.SetParent(t);
            transform.localPosition = new Vector3(0, .34f + slot * .5f, -.62f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * .72f;
        }
        void OnCollisionEnter(Collision c)
        {
            if (thrown && c.collider.GetComponentInParent<Target>() is Target t) t.Hit();
        }
        void Update()
        {
            if (hauled || held || (t -= Time.deltaTime) > 0) return;
            t = .5f;
            Vector3 p = transform.position;
            float h = G.W.Height(p.x, p.z);
            if (p.y < h - 1.2f || p.y < .2f && p.y > -15 || p.y < -80)
            {
                transform.position = safe + Vector3.up;
                rb.linearVelocity = Vector3.zero;
            }
            else if (!G.W.Blocked(p.x, p.z) && rb.linearVelocity.sqrMagnitude < .1f)
                safe = p;
        }
    }
}
