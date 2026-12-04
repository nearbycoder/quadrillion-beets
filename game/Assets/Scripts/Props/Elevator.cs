using System.Collections;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>The mine lift. The cage really goes down the shaft, and comes out through the roof of the cave.</summary>
    public class Elevator : Interactable
    {
        public string to;
        public Transform cage;
        public float away;   // where the cage goes, relative to its resting height
        public float pulley; // top of the rope, relative to the same
        Transform gl, gr, rope;
        float y, shut;
        bool busy;

        /// <summary>The cage is mostly air, so the whole inside of it counts as something to point at.</summary>
        void Awake()
        {
            var inside = gameObject.AddComponent<BoxCollider>();
            inside.isTrigger = true;
            inside.center = new Vector3(0, 1.4f, 0);
            inside.size = new Vector3(2.2f, 2.6f, 2.2f);
            gl = Parts.Find(cage, "GateL");
            gr = Parts.Find(cage, "GateR");
            rope = Parts.Find(cage, "Rope");
            Set(0);
            Gates(0);
        }
        public override float Range => 4;
        public override string Prompt => busy ? null : to == "cave" ? "[E] Ride down to Root Hollow" : "[E] Ride up to the surface";
        public override void Refresh()
        {
            busy = false;
            Set(0);
            Gates(0);
        }
        Vector3 Floor => cage.position + Vector3.up * .06f;
        void Set(float v)
        {
            y = v;
            cage.localPosition = Vector3.up * v;
            if (rope) rope.localScale = new Vector3(1, Mathf.Max(.1f, pulley - v - 2.95f), 1);
        }
        void Gates(float k)
        {
            shut = k;
            if (gl) gl.localRotation = Quaternion.Euler(0, -(1 - k) * 96, 0);
            if (gr) gr.localRotation = Quaternion.Euler(0, (1 - k) * 96, 0);
        }
        public override void Use()
        {
            if (busy || Cine.Playing) return;
            busy = true;
            G.Achieve("elevator");
            Cine.Play(Ride(FindObjectsByType<Elevator>(FindObjectsSortMode.None).First(e => e != this)), false);
        }
        IEnumerator Ride(Elevator o)
        {
            var P = G.Player;
            o.busy = true;
            Vector3 a = P.transform.position;
            float k0 = 0, turn = Mathf.DeltaAngle(P.Yaw, transform.eulerAngles.y), done = 0;
            P.Ride = () => Vector3.Lerp(a, Floor, k0);
            // step in and turn to face the gates
            yield return Cine.Over(.9f, k =>
                                        {
                                            k0 = Cine.Ease(Mathf.Min(1, k * 1.6f));
                                            float t = turn * Cine.Ease(k);
                                            P.Turn(t - done);
                                            done = t;
                                        });
            P.Ride = () => Floor;
            Sfx.Play("lever", .8f);
            yield return Cine.Over(.6f, k => Gates(Cine.Ease(k)));
            Sfx.Play("land", .5f);
            P.Shake(.14f);
            yield return Cine.Wait(.25f);
            Sfx.Play("elevator");
            yield return Cine.Over(away < 0 ? 4.2f : 3.6f, k =>
                                                          {
                                                              Set(away * k * k * (1.6f - .6f * k));
                                                              Sfx.Loop("vacuum", .10f, .45f);
                                                              if (Random.value < Time.deltaTime * 3) P.Shake(.05f);
                                                          });
            yield return Cine.Cut(() =>
                                  {
                                      o.Set(o.away);
                                      o.Gates(1);
                                      P.Turn(o.transform.eulerAngles.y - transform.eulerAngles.y);
                                      P.Ride = () => o.Floor;
                                      Set(0);
                                      Gates(0);
                                  });
            yield return Cine.Over(o.away > 0 ? 5.4f : 3.4f, k =>
                                                            {
                                                                float e = 1 - (1 - k) * (1 - k) * (1 + .5f * k);
                                                                o.Set(o.away * (1 - e));
                                                                Sfx.Loop("vacuum", .10f * (1 - k), .45f);
                                                            });
            o.Set(0);
            Sfx.Loop("vacuum", 0);
            Sfx.Play("land", .8f);
            P.Shake(.2f);
            Fx.Dust(o.transform.position, 10, .6f);
            yield return Cine.Over(.6f, k => o.Gates(1 - Cine.Ease(k)));
            P.Ride = null;
            P.Place(o.Floor, P.Yaw);
            busy = o.busy = false;
        }
    }
}
