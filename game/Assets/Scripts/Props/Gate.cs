using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>A chained farm gate. Each one takes its own key.</summary>
    public class Gate : Interactable
    {
        public int zone;
        public GameObject wall; // invisible, as tall as the cliffs on either side
        Transform l, r, padlock, chainL, chainR;
        float open;
        bool busy;
        static readonly Color cyan = new Color(.35f, .95f, 1);
        void Awake()
        {
            l = Part("DoorL");
            r = Part("DoorR");
            padlock = Part("Lock");
            chainL = Part("ChainL");
            chainR = Part("ChainR");
        }
        readonly List<int> sealedCells = new List<int>();
        public override float Range => 4;
        public override string Prompt => Flag || busy ? null
                                         : G.HasKey(zone)
                                             ? "[E] Unlock " + Where(zone)
                                             : char.ToUpper(Where(zone)[0]) + Where(zone).Substring(1) + " is locked.  It needs the " + Game.KeyName(zone);
        /// <summary>The first gate is the way out of the garden and not into it.</summary>
        public static string Where(int zone) => zone == 0 ? "the garden gate" : "the gate to " + WorldData.ZoneName(zone);
        public override void Refresh()
        {
            StopAllCoroutines();
            busy = false;
            open = Flag ? 1 : 0;
            foreach (var t in new[] { padlock, chainL, chainR })
                if (t)
                {
                    t.gameObject.SetActive(!Flag);
                    Cine.Glow(t, Color.black, 0);
                }
            Pose(open);
            Seal();
        }
        public override void Use()
        {
            if (Flag || busy) return;
            if (!G.HasKey(zone))
            {
                Sfx.Play("deny");
                Hud.I.Toast(G.KeyHint(zone));
                StartCoroutine(Rattle());
                return;
            }
            busy = true;
            Cine.Play(Unlock());
        }
        IEnumerator Rattle()
        {
            for (float t = 0; t < .4f; t += Time.deltaTime)
            {
                padlock.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60) * 14 * (1 - t / .4f));
                yield return null;
            }
            padlock.localRotation = Quaternion.identity;
        }

        /// <summary>Key into the padlock, a turn, the chain bursts, and the doors swing open.</summary>
        IEnumerator Unlock()
        {
            Vector3 f = transform.forward, right = transform.right, hole = transform.TransformPoint(new Vector3(0, .90f, .26f));
            var key = Refs.Make("Key", G.Player.cam.transform.TransformPoint(new Vector3(-.3f, -.4f, .6f))).transform;
            key.localScale = Vector3.one * .40f;
            var turned = Quaternion.LookRotation(Vector3.Cross(f, Vector3.up), f);
            Vector3 k0 = key.position;
            Cine.Side(Cine.Look(hole + f * 1.05f + right * .85f + Vector3.up * .42f, hole + f * .14f, .7f));
            Sfx.Play("equip", .6f);
            Vector3 near = hole + f * .42f, deep = hole + f * .05f;
            yield return Cine.Over(.75f, k =>
                                         {
                                             k = Cine.Ease(k);
                                             key.position = Vector3.Lerp(k0, near, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .12f;
                                             key.rotation = Quaternion.Slerp(Quaternion.Euler(0, 200, 30), turned, k);
                                         });
            yield return Cine.Wait(.12f);
            Sfx.Play("lever", .7f, hole, 1.5f);
            yield return Cine.Over(.22f, k => key.position = Vector3.Lerp(near, deep, k * k));
            yield return Cine.Wait(.14f);
            Sfx.Play("unlock", 1, hole);
            yield return Cine.Over(.32f, k => key.rotation = Quaternion.AngleAxis(-95 * Cine.Ease(k), f) * turned);

            // the lock lights up from inside, then goes
            var parts = new[] { padlock, chainL, chainR };
            yield return Cine.Over(.55f, k =>
                                         {
                                             foreach (var t in parts) Cine.Glow(t, cyan * 1.6f, k * k);
                                             padlock.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * 70) * 5 * k);
                                             if (Random.value < .35f) Fx.Sparkle(hole, cyan, 1, .6f);
                                         });
            padlock.localRotation = Quaternion.identity;
            Sfx.Play("boom", .45f, hole, 1.7f);
            Sfx.Play("stone", .8f, hole);
            Fx.Sparkle(hole, cyan, 26, 2.6f);
            Fx.Dust(hole, 10, .5f);
            G.Player.Shake(.35f);
            float floor = transform.position.y + .06f;
            Cine.Toss(padlock, f * 2.2f + Vector3.up * 2.6f, 420, floor + .1f);
            Cine.Toss(chainL, f * 1.4f - right * 1.4f + Vector3.up * 2.2f, 260, floor + .05f);
            Cine.Toss(chainR, f * 1.4f + right * 1.4f + Vector3.up * 2.4f, 260, floor + .05f);
            Cine.Toss(key, f * .8f + Vector3.up * 3.4f, 600, floor + .1f, 1.2f);
            G.UseKey(zone);
            Flag = true;
            Seal();

            Cine.Side(Cine.Look(transform.position + f * 6.2f + Vector3.up * 2.1f, transform.position + Vector3.up * 1.5f, .8f));
            yield return Cine.Wait(.35f);
            Sfx.Play("gate");
            Fx.Dust(transform.position, 16, .9f);
            yield return Cine.Over(1.5f, k => Pose(open = Cine.Bounce(k)));
            if (zone == 0)
                Hud.I.Big("The farm is yours!", "There is a barn, and a lot more beets");
            else
                Hud.I.Title(WorldData.ZoneName(zone));
            G.Flags.Add("seen" + zone);
            G.GateOpened(zone);
            busy = false;
            yield return Cine.Wait(.35f);
        }

        /// <summary>A locked gate also stops Mandrakes and robots, which follow the navigation mask and not colliders.</summary>
        void Seal()
        {
            foreach (int c in sealedCells) G.W.Block[c] = 0;
            sealedCells.Clear();
            if (Flag) return;
            for (float x = -6; x <= 6; x += .5f)
                for (float z = -1; z <= 1; z += .5f)
                {
                    Vector3 p = transform.TransformPoint(new Vector3(x, 0, z));
                    int c = G.W.Cell(p.x, p.z);
                    if (c >= 0 && G.W.Block[c] == 0)
                    {
                        G.W.Block[c] = 1;
                        sealedCells.Add(c);
                    }
                }
        }
        void Pose(float k)
        {
            // the doors swing away from whoever unlocked them
            if (l) l.localRotation = Quaternion.Euler(0, -102 * k, 0);
            if (r) r.localRotation = Quaternion.Euler(0, 102 * k, 0);
            if (wall) wall.SetActive(!Flag);
        }
    }
}
