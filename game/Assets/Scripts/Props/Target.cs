using System.Collections;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>
    /// A bullseye on a post, on a wall or under a balloon. Anything thrown or fired counts, and so does an explosion close by.
    /// </summary>
    public class Target : Interactable
    {
        Transform bull, balloon;
        Vector3 p0;
        float phase;
        bool falling;
        void Awake()
        {
            bull = Part("Bull");
            balloon = Part("Balloon");
            p0 = transform.position;
            phase = p0.x * .7f + p0.z * .3f;
        }
        public override string Prompt => null;
        public override void Use() {}
        public override void Refresh()
        {
            StopAllCoroutines();
            falling = false;
            transform.position = p0;
            if (balloon) balloon.gameObject.SetActive(!Flag);
            if (bull)
            {
                bull.gameObject.SetActive(!balloon || !Flag);
                bull.localRotation = Quaternion.Euler(Flag ? -82 : 0, 0, 0);
            }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = !Flag;
        }
        public static int Left => FindObjectsByType<Target>(FindObjectsSortMode.None).Count(t => !t.Flag);
        public void Hit()
        {
            if (Flag || falling) return;
            Flag = true;
            falling = true;
            G.Earn(25);
            Vector3 at = bull ? bull.position : transform.position;
            Sfx.Play("target", 1, at);
            Fx.Coins(at, 20);
            Fx.Sparkle(at, new Color(1, .9f, .5f), 18, 2);
            int n = G.Flags.Count(f => f.StartsWith("target")), all = FindObjectsByType<Target>(FindObjectsSortMode.None).Length;
            if (n >= all)
            {
                G.Souls += 3;
                G.Earn(500);
                G.Achieve("targets");
                Hud.I.Big("Every target down!", "+500 coins and 3 Beet Souls");
            }
            else if (n % 5 == 0)
            {
                G.Souls++;
                Hud.I.Big($"Target {n} of {all}", "+1 Beet Soul");
            }
            else
                Hud.I.Big($"Target {n} of {all}", $"{5 - n % 5} more for a Beet Soul");
            G.Dirty();
            StartCoroutine(balloon ? Pop() : Fold());
        }
        IEnumerator Fold()
        {
            for (float k = 0; k < 1; k += Time.deltaTime / .9f)
            {
                bull.localRotation = Quaternion.Euler(-82 * Cine.Bounce(k), 0, 0);
                yield return null;
            }
            bull.localRotation = Quaternion.Euler(-82, 0, 0);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }
        IEnumerator Pop()
        {
            Sfx.Play("boom", .35f, balloon.position, 2);
            Fx.Boom2(balloon.position + Vector3.up * 2.4f, 1.1f, new Color(.95f, .35f, .62f));
            balloon.gameObject.SetActive(false);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Cine.Toss(bull, Vector3.up * 1.5f + Random.insideUnitSphere, 260, Mathf.Max(G.W.Height(p0.x, p0.z), .1f) + .3f, 3);
            yield break;
        }
        void Update()
        {
            if (!balloon || Flag || G == null) return;
            float t = Time.time * .7f + phase;
            transform.position = p0 + new Vector3(Mathf.Sin(t * .6f) * .35f, Mathf.Sin(t) * .28f, Mathf.Cos(t * .5f) * .3f);
            if (bull) bull.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4, 0, Mathf.Cos(t) * 3);
        }
        /// <summary>Explosions knock out any target they reach.</summary>
        public static void Blast(Vector3 p, float r)
        {
            foreach (var c in Physics.OverlapSphere(p, r * .75f, ~(1 << 2), QueryTriggerInteraction.Collide))
            {
                var t = c.GetComponentInParent<Target>();
                if (t) t.Hit();
            }
        }
    }
}
