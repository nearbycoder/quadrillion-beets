using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>First-person controller: movement, looking, interacting and carrying things.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        public Camera cam;
        public Transform bag;
        public ToolBelt belt;
        CharacterController cc;
        Game G;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public Vector3 Vel { get; private set; }
        public Vector3 SafePos { get; private set; }
        public Vector3 Spawn => G.W.OnGround(G.W.Meta.spawn.x, G.W.Meta.spawn.z) + Vector3.up * .1f;
        public Interactable Aim { get; private set; }
        public Crate Holding { get; private set; }
        public Robot HoldingBot { get; private set; }
        public float VisionLeft { get; private set; }
        public bool Frozen;
        /// <summary>Scripted camera pose, and how much of it to use.</summary>
        public Vector3 ShotPos;
        public Quaternion ShotRot = Quaternion.identity;
        public float ShotW;
        /// <summary>While set, the player stands on something that moves and can only look around.</summary>
        public System.Func<Vector3> Ride;
        float vy, coyote, stepT, safeT, shake, bobT, bobA, land, visionCd, useT;
        Vector3 knock;
        bool wasGround;
        float baseFov = 72;
        public static float Fov = 72;

        void Awake() { cc = GetComponent<CharacterController>(); }
        void Start() { G = Game.I; }

        public void Place(Vector3 p, float yaw)
        {
            cc.enabled = false;
            transform.position = p + Vector3.up * .05f;
            cc.enabled = true;
            Yaw = yaw;
            Pitch = 4;
            vy = 0;
            knock = Vector3.zero;
            SafePos = p;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Physics.SyncTransforms();
        }
        public void Equip(int i) => belt.Equip(i);
        public void LookAt(Vector3 p)
        {
            var d = p - cam.transform.position;
            Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
        public void Shake(float a) => shake = Mathf.Max(shake, a);
        public void Knock(Vector3 v)
        {
            knock = new Vector3(v.x, 0, v.z);
            vy = v.y;
        }
        public void Unstuck()
        {
            Place(SafePos, Yaw);
            G.Paused = false;
        }

        /// <summary>Where the player is aiming on the ground, marched over the heightfield.</summary>
        public Vector3 GroundAim(float max)
        {
            Vector3 o = cam.transform.position, d = cam.transform.forward;
            float t = 0;
            while (t < max)
            {
                t += .12f + t * .02f;
                Vector3 p = o + d * t;
                float h = G.W.Height(p.x, p.z);
                if (p.y < h + .06f) return new Vector3(p.x, h, p.z);
            }
            Vector3 e = o + d * max;
            e.y = G.W.Height(e.x, e.z);
            return e;
        }

        void Update()
        {
            if (G == null || G.InMenu || G.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Frozen || Ride != null)
            {
                var l = In.Look;
                Yaw += l.x;
                Pitch = Mathf.Clamp(Pitch - l.y, -88, 88);
            }
            transform.rotation = Quaternion.Euler(0, Yaw, 0);
            if (Ride != null)
            {
                cc.enabled = false;
                transform.position = Ride();
                cc.enabled = true;
                Vel = Vector3.zero;
                vy = 0;
            }
            else
                Move(dt);
            CameraRig(dt);
            if (Frozen)
            {
                Aim = null;
                Hud.I.Prompt(null);
                return;
            }
            FindAim();
            Interact(dt);
            Vision(dt);
        }

        void Move(float dt)
        {
            Vector2 m = Frozen ? Vector2.zero : In.Move;
            bool ground = cc.isGrounded;
            coyote = ground ? .12f : coyote - dt;
            bool run = In.Sprint && m.y > .1f;
            float speed = 4.6f * (run ? G.Stat("sprint") / 100 : 1) * G.Bonus("speed");
            if (Holding) speed *= .86f;
            speed = Mathf.Min(speed, 15);
            Vector3 want = transform.TransformDirection(new Vector3(m.x, 0, m.y)) * speed, v = Vel;
            v.y = 0;
            v = Vector3.Lerp(v, want, 1 - Mathf.Exp(-dt * (ground ? 12 : 4)));
            if (ground && vy < 0) vy = -4;
            vy -= 21 * dt;
            if (!Frozen && In.Jump && coyote > 0)
            {
                vy = Mathf.Sqrt(2 * 21 * G.Stat("jump"));
                coyote = 0;
                Sfx.Play("jump", .5f);
            }
            Vel = v;
            knock = Vector3.Lerp(knock, Vector3.zero, dt * 2.5f);
            var flags = cc.Move((v + knock + Vector3.up * vy) * dt);
            if ((flags & CollisionFlags.Above) != 0 && vy > 0) vy = 0;
            float sp = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            if (ground && !wasGround)
            {
                land = Mathf.Clamp01(-vy / 18);
                if (-vy > 5)
                {
                    Sfx.Play("land", Mathf.Clamp01(-vy / 14) * .7f);
                    Fx.Dust(transform.position, 4);
                }
            }
            wasGround = ground;
            bobA = Mathf.Lerp(bobA, ground ? Mathf.Clamp01(sp / 6) : 0, dt * 8);
            bobT += sp * dt * 1.55f;
            if (ground && sp > 1 && (stepT += sp * dt) > 2.25f)
            {
                stepT = 0;
                Sfx.Play(G.Zone == 5 ? "step_stone" : "step", .26f);
                if (run) Fx.Dust(transform.position, 1, .35f);
            }
            Vector3 p = transform.position;
            Well -= dt;
            if (ground && (safeT -= dt) < 0 && p.y > .55f | p.y < -15 && !G.W.Blocked(p.x, p.z))
            {
                safeT = .8f;
                SafePos = p;
            }
            if (p.y < -.35f && p.y > -15 || p.y < -75 || p.y < -15 && !InCave(p))
            {
                Fx.Splash(p);
                Sfx.Play("splash");
                Hud.I.Fade(() => Place(SafePos, Yaw));
                vy = 0;
                if (p.y < -75) Place(SafePos, Yaw);
            }
        }
        /// <summary>Counts down after leaving a well, so it does not swallow the player again straight away.</summary>
        public float Well;
        public void Turn(float deg) => Yaw += deg;
        public void Tilt(float deg) => Pitch = deg;
        bool InCave(Vector3 p)
        {
            var c = G.W.Meta.cave;
            return (p.x - c.x) * (p.x - c.x) + (p.z - c.z) * (p.z - c.z) < (c.r + 12) * (c.r + 12);
        }

        void CameraRig(float dt)
        {
            shake = Mathf.MoveTowards(shake, 0, dt * 1.3f);
            land = Mathf.MoveTowards(land, 0, dt * 2.6f);
            float s = shake * shake * 14, t = Time.time * 24;
            var bob = new Vector3(Mathf.Sin(bobT) * .022f, -Mathf.Abs(Mathf.Cos(bobT)) * .045f, 0) * bobA;
            cam.transform.localPosition = new Vector3(0, 1.62f - land * .22f, 0) + bob;
            cam.transform.localRotation =
                Quaternion.Euler(Pitch + (Mathf.PerlinNoise(t, 0) - .5f) * s, (Mathf.PerlinNoise(0, t) - .5f) * s,
                                 (Mathf.PerlinNoise(t, t) - .5f) * s * .7f);
            baseFov = Mathf.Lerp(baseFov, Fov + (In.Sprint && bobA > .8f ? 5 : 0), dt * 6);
            cam.fieldOfView = baseFov;
            if (ShotW > 0)
            {
                var t0 = cam.transform;
                t0.SetPositionAndRotation(Vector3.Lerp(t0.position, ShotPos, ShotW), Quaternion.Slerp(t0.rotation, ShotRot, ShotW));
                cam.fieldOfView = Mathf.Lerp(baseFov, 60, ShotW);
            }
        }

        static readonly RaycastHit[] hits = new RaycastHit[24];
        void FindAim()
        {
            Aim = null;
            float best = 99;
            var r = new Ray(cam.transform.position, cam.transform.forward);
            float wall = 4;
            if (Physics.Raycast(r, out var w, 4, ~(1 << 2), QueryTriggerInteraction.Collide))
            {
                var i = w.collider.GetComponentInParent<Interactable>();
                if (i && Valid(i, w.distance))
                {
                    Aim = i;
                    return;
                }
                if (!w.collider.isTrigger) wall = w.distance + .7f;
            }
            int n = Physics.SphereCastNonAlloc(r, .38f, hits, 3.3f, ~(1 << 2), QueryTriggerInteraction.Collide);
            for (int k = 0; k < n; k++)
            {
                var i = hits[k].collider.GetComponentInParent<Interactable>();
                if (i && hits[k].distance < Mathf.Min(best, wall) && Valid(i, hits[k].distance))
                {
                    best = hits[k].distance;
                    Aim = i;
                }
            }
        }
        bool Valid(Interactable i, float d) => d < i.Range && i.Prompt != null && (!Holding || i is SellChute) && (!HoldingBot);

        void Interact(float dt)
        {
            string p = null;
            if (HoldingBot)
            {
                p = "[E] Put the robot down";
                if (In.UseDown)
                {
                    HoldingBot.Drop(Ahead(1.6f));
                    HoldingBot = null;
                    return;
                }
            }
            else if (Holding)
            {
                p = Aim is SellChute ? Aim.Prompt : "[LMB] Throw   [E] Put down";
                if (In.FireDown)
                {
                    Throw(11);
                    return;
                }
                if (In.UseDown)
                {
                    if (Aim is SellChute c && c.Open)
                    {
                        var k = Holding;
                        Holding = null;
                        c.Take(k);
                    }
                    else
                        Throw(.6f);
                    return;
                }
            }
            else if (Aim != null)
            {
                p = Aim.Prompt;
                if (In.UseDown)
                {
                    useT = 0;
                    Aim.Use();
                }
                else if (In.Use)
                {
                    useT += dt;
                    if (useT > .45f)
                    {
                        useT = -99;
                        Aim.HoldUse();
                    }
                }
            }
            Hud.I.Prompt(p);
        }
        Vector3 Ahead(float d)
        {
            var f = transform.position + transform.forward * d;
            f.y = Mathf.Max(G.W.Height(f.x, f.z), transform.position.y - 1.5f);
            return f;
        }
        void Throw(float v)
        {
            var k = Holding;
            Holding = null;
            k.Release(cam.transform.forward * v + Vector3.up * (v > 2 ? 2.4f : 0) + Vel * .6f);
            Sfx.Play("throw", .6f);
        }
        public void Grab(Crate c)
        {
            if (Holding || HoldingBot) return;
            Holding = c;
            c.Hold(cam.transform);
            Sfx.Play("pick", .8f);
        }
        public void Grab(Robot r)
        {
            if (Holding || HoldingBot) return;
            HoldingBot = r;
            r.Lift(cam.transform);
            Sfx.Play("pick", .8f);
        }
        public void DropAll()
        {
            if (Holding) Throw(.5f);
            if (HoldingBot)
            {
                HoldingBot.Drop(Ahead(1.6f));
                HoldingBot = null;
            }
        }

        void Vision(float dt)
        {
            visionCd -= dt;
            VisionLeft -= dt;
            if (In.VisionDown && G.Lv("vision") > 0 && visionCd < 0)
            {
                VisionLeft = G.Stat("vision");
                visionCd = VisionLeft + 6;
                Sfx.Play("vision");
            }
            Shader.SetGlobalFloat("_BeetVision", Mathf.Clamp01(VisionLeft * 2));
        }
    }
}
