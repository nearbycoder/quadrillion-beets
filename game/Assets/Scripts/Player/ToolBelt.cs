using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>Everything the player can hold: view models, swings and what each tool does to the beets.</summary>
    public class ToolBelt : MonoBehaviour
    {
        struct Pose
        {
            public Vector3 p, r;
            public float s;
            public Pose(Vector3 p, Vector3 r, float s)
            {
                this.p = p;
                this.r = r;
                this.s = s;
            }
        }
        static readonly Dictionary<string, Pose> poses = new Dictionary<string, Pose> {
            { "Hand", new Pose(new Vector3(.30f, -.36f, .50f), new Vector3(58, -14, -8), .8f) },
            { "Pitchfork", new Pose(new Vector3(.30f, -.42f, .42f), new Vector3(62, -8, 4), .62f) },
            { "Rake", new Pose(new Vector3(.30f, -.40f, .36f), new Vector3(56, -10, 4), .62f) },
            { "Vacuum", new Pose(new Vector3(.28f, -.30f, .42f), new Vector3(0, -5, 0), .55f) },
            { "Launcher", new Pose(new Vector3(.27f, -.28f, .42f), new Vector3(0, -4, 0), .55f) },
            { "Boomerang", new Pose(new Vector3(.32f, -.22f, .55f), new Vector3(60, 30, 0), .6f) },
            { "Airstrike", new Pose(new Vector3(.26f, -.28f, .50f), new Vector3(-8, 14, -4), .8f) },
            { "Beacon", new Pose(new Vector3(.34f, -.20f, .66f), new Vector3(6, 0, -8), .5f) },
        };
        /// <summary>A glove on a tool: where, which way the handle runs there, and where the arm leaves to, seen from the camera.</summary>
        struct Hold
        {
            public Vector3 p, axis, arm;
            public float s;
            public Hold(Vector3 p, Vector3 axis, Vector3 arm, float s = 1)
            {
                this.p = p;
                this.axis = axis;
                this.arm = arm;
                this.s = s;
            }
        }
        static readonly Dictionary<string, Hold[]> hands = new Dictionary<string, Hold[]> {
            { "Pitchfork", new[] { new Hold(new Vector3(0, .24f, 0), Vector3.up, new Vector3(-.5f, -1, -.4f)), new Hold(new Vector3(0, -.12f, 0), Vector3.up, new Vector3(.6f, -1, -.3f)) } },
            { "Rake", new[] { new Hold(new Vector3(0, .24f, 0), Vector3.up, new Vector3(-.5f, -1, -.4f)), new Hold(new Vector3(0, -.12f, 0), Vector3.up, new Vector3(.6f, -1, -.3f)) } },
            { "Vacuum", new[] { new Hold(new Vector3(0, .150f, -.02f), Vector3.forward, new Vector3(1, -.5f, -.3f)) } },
            { "Launcher", new[] { new Hold(new Vector3(0, .166f, -.03f), Vector3.forward, new Vector3(1, -.5f, -.3f)) } },
            { "Boomerang", new[] { new Hold(new Vector3(.24f, -.03f, 0), new Vector3(-.74f, .67f, 0), new Vector3(.4f, -1, -.4f)) } },
            { "Airstrike", new[] { new Hold(new Vector3(0, -.11f, .012f), Vector3.up, new Vector3(.4f, -1, -1), 1.25f) } },
            { "Beacon", new[] { new Hold(new Vector3(0, -.42f, 0), Vector3.up, new Vector3(.4f, -.6f, -1)) } },
        };
        static string Model(string t) => t == "Airstrike" ? "Radio" : t;

        public int Slot { get; private set; }
        public string Tool => slotOk ? G.Tools[Slot] : "Hand";
        bool slotOk => G && Slot < G.Tools.Count;
        public float Cooldown01 { get; private set; }
        Game G;
        BeetWorld B;
        Player P;
        Transform root, model, drum;
        float cd, cdMax = 1, swing = 1, kick, raise = 1, lag, vacCarry;
        Vector2 sway;
        readonly List<int> hit = new List<int>();
        int away;
        Transform beacon;

        void Start()
        {
            G = Game.I;
            B = G.Beets;
            P = GetComponentInParent<Player>();
            root = new GameObject("View").transform;
            root.SetParent(P.cam.transform, false);
        }

        public void Equip(int i)
        {
            if (!root) Start();
            Slot = Mathf.Clamp(i, 0, G.Tools.Count - 1);
            if (model) Destroy(model.gameObject);
            model = Refs.Make(Model(Tool), Vector3.zero, default, root).transform;
            var o = poses[Tool];
            model.localPosition = o.p;
            model.localRotation = Quaternion.Euler(o.r);
            model.localScale = Vector3.one * o.s;
            if (hands.TryGetValue(Tool, out var hs))
                foreach (var h in hs) Glove(model, h, o.s, Quaternion.Euler(o.r));
            Dress(model);
            drum = Parts.Find(model, "Drum");
            raise = 1;
            swing = 1;
            cd = Mathf.Max(cd, .15f);
            Hud.I.Tools();
            Sfx.Play("equip", .4f);
        }
        static void Glove(Transform on, Hold h, float scale, Quaternion pose)
        {
            var g = Refs.Make("Grip", Vector3.zero, default, on).transform;
            g.localPosition = h.p;
            g.localRotation = Quaternion.LookRotation(-Vector3.ProjectOnPlane(Quaternion.Inverse(pose) * h.arm, h.axis), h.axis);
            g.localScale = Vector3.one * (h.s * .8f / scale);
        }
        static void Dress(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                r.gameObject.layer = 2;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
        }

        // ---- the key in the left hand -----------------------------------------------------
        Transform keyHand;
        float keyT, keyUp;
        Gate[] gates;
        /// <summary>Hold the new key up for a moment.</summary>
        public void ShowKey(float sec) => keyT = sec;
        void KeyHand(float dt)
        {
            gates ??= FindObjectsByType<Gate>(FindObjectsSortMode.None);
            bool near = false;
            if (G.Keys > 0)
                foreach (var g in gates)
                    if (!g.Flag && G.HasKey(g.zone) && (g.transform.position - P.transform.position).sqrMagnitude < 81) near = true;
            keyT -= dt;
            keyUp = Mathf.MoveTowards(keyUp, near || keyT > 0 && G.Keys > 0 ? 1 : 0, dt * 2.6f);
            if (keyUp <= 0)
            {
                if (keyHand) Destroy(keyHand.gameObject);
                return;
            }
            if (!keyHand)
            {
                keyHand = new GameObject("KeyHand").transform;
                keyHand.SetParent(root, false);
                var k = Refs.Make("Key", Vector3.zero, default, keyHand).transform;
                k.localScale = Vector3.one * .34f;
                k.localPosition = new Vector3(0, -.02f, 0);
                k.localRotation = Quaternion.Euler(0, 70, 0);
                Glove(keyHand, new Hold(new Vector3(0, .02f, 0), Vector3.up, new Vector3(-.35f, 0, -1), .8f), 1, Quaternion.identity);
                Dress(keyHand);
            }
            float e = Cine.Ease(keyUp), t = Time.time;
            keyHand.localPosition = new Vector3(-.31f, -.37f - (1 - e) * .5f + Mathf.Sin(t * 1.5f) * .006f, .62f);
            keyHand.localRotation = Quaternion.Euler(-12, 24 + Mathf.Sin(t * 1.1f) * 4, 6);
        }

        void Update()
        {
            if (!G || G.InMenu)
            {
                if (root) root.gameObject.SetActive(false);
                return;
            }
            if (G.Paused || !model) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            bool show = !P.Holding && !P.HoldingBot && !P.Frozen;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            int s = In.Slot;
            if (s >= 0 && s < G.Tools.Count && s != Slot) Equip(s);
            int w = In.Scroll;
            if (w != 0 && G.Tools.Count > 1) Equip((Slot + w + G.Tools.Count) % G.Tools.Count);
            cd -= dt;
            Cooldown01 = Mathf.Clamp01(cd / cdMax);
            Animate(dt);
            KeyHand(dt);
            B.Hot = -1;
            if (!show) return;
            if (Tool == "Hand") Highlight();
            if (In.Alt && cd <= 0 && Tool != "Hand")
            {
                if (GrabLoose(3.4f, 1.25f, 4 + G.Count("hmulti") * 3) > 0)
                {
                    Wait(1 / (G.Stat("hspeed") * Harvest));
                }
                return;
            }
            bool go = In.Fire && (In.FireDown || Tool != "Hand" || G.Lv("hold") > 0);
            if (Tool == "Vacuum")
            {
                Vacuum(go, dt);
                return;
            }
            if (go && cd <= 0) Fire();
        }
        float Harvest => G.Bonus("harvest");
        float Power => G.Bonus("power");
        void Wait(float t)
        {
            cd = cdMax = t;
            swing = 0;
        }

        void Animate(float dt)
        {
            raise = Mathf.MoveTowards(raise, 0, dt * 4);
            kick = Mathf.Lerp(kick, 0, dt * 9);
            swing = Mathf.MoveTowards(swing, 1, dt / Mathf.Clamp(cdMax * .95f, .12f, .55f));
            var l = In.Look;
            sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(l, 6), dt * 10);
            float k = Mathf.Sin(Mathf.Pow(swing, .6f) * Mathf.PI);
            var o = poses[Tool];
            Vector3 p = o.p, r = o.r;
            switch (Tool)
            {
            case "Hand":
                p += new Vector3(-.10f, -.02f - .16f * k, .26f * k);
                r += new Vector3(38 * k, 0, 10 * k);
                break;
            case "Pitchfork":
            {
                float a = swing < .35f ? swing / .35f : 1 - (swing - .35f) / .65f;
                p += new Vector3(-.10f * a, .04f + .02f * a, .50f * a);
                r += new Vector3(50 * a, 0, 0);
                break;
            }
            case "Rake":
            {
                float a = swing < .25f ? swing / .25f : 1 - (swing - .25f) / .75f;
                p += new Vector3(-.05f, -.06f * a, .55f * a);
                r += new Vector3(44 * a, 0, 0);
                break;
            }
            case "Boomerang":
                p.y -= away > 0 ? 1 : 0;
                r.x -= 50 * k;
                break;
            case "Beacon":
                p += new Vector3(0, -.2f, .3f) * k;
                break;
            case "Airstrike":
                p += new Vector3(-.1f, .12f, -.05f) * k;
                break;
            }
            p.z -= kick * .16f;
            r.x -= kick * 9;
            float t = Time.time;
            float sp = new Vector2(P.Vel.x, P.Vel.z).magnitude;
            lag += sp * dt * 1.55f;
            p += new Vector3(Mathf.Sin(lag) * .012f * Mathf.Min(sp, 6) / 5 - sway.x * .004f,
                             Mathf.Sin(t * 1.6f) * .004f - Mathf.Abs(Mathf.Cos(lag)) * .014f * Mathf.Min(sp, 6) / 5 -
                                 sway.y * .004f - raise * .5f,
                             0);
            model.localPosition = p;
            model.localRotation = Quaternion.Euler(r) * Quaternion.identity;
            root.localRotation = Quaternion.Euler(sway.y * .5f, -sway.x * .6f, 0);
            if (drum) drum.localRotation = Quaternion.Slerp(drum.localRotation, Quaternion.Euler(0, 0, drumTurn), dt * 12);
        }
        float drumTurn;

        // ---- hand -----------------------------------------------------------------
        void Highlight()
        {
            Vector3 a = P.GroundAim(3.6f);
            if ((a - P.transform.position).sqrMagnitude > 14) return;
            int i = B.Nearest(a, 1.1f, BeetWorld.OnlyPlanted | 1 << (int)BeetState.Loose);
            B.Hot = i;
            if (i >= 0 && B.State[i] == BeetState.Planted) Hud.I.Grip = B.Grip01(i);
        }
        int GrabLoose(float reach, float r, int max)
        {
            if (G.Room <= 0 && !G.Ability("Body"))
            {
                G.BagFull();
                return 0;
            }
            B.Query(P.GroundAim(reach), r, BeetWorld.AnyLoose, hit, 200);
            int n = 0;
            foreach (int i in hit)
            {
                if (n >= max) break;
                if (!B.IsHoming(i) && G.Take(i, P.bag)) n++;
            }
            if (n > 0) Sfx.Play("pick", .5f);
            return n;
        }

        void Fire()
        {
            switch (Tool)
            {
            case "Hand":
                HandPull();
                break;
            case "Pitchfork":
                Fork();
                break;
            case "Rake":
                Rake();
                break;
            case "Launcher":
                Launch();
                break;
            case "Boomerang":
                if (away == 0)
                {
                    Wait(G.Stat("bspeed") / Harvest);
                    int n = G.Ability("Boomerang") ? 3 : 1;
                    away = n;
                    for (int i = 0; i < n; i++) Boomerang.Throw(P, (i - (n - 1) * .5f) * 22, () => away--);
                    Sfx.Play("throw");
                }
                break;
            case "Airstrike":
                Strike();
                break;
            case "Beacon":
                PlaceBeacon();
                break;
            }
        }
        void HandPull()
        {
            Wait(1 / (G.Stat("hspeed") * Harvest));
            int m = G.Count("hmulti");
            if (B.Hot < 0) return;
            Vector3 a = B.Pos[B.Hot];
            if (B.State[B.Hot] == BeetState.Loose)
            {
                B.Query(a, 1.1f + m * .1f, BeetWorld.AnyLoose, hit, 80);
                int n = 0;
                foreach (int i in hit)
                    if (n < 4 + m * 3 && !B.IsHoming(i) && G.Take(i, P.bag)) n++;
                if (n > 0) Sfx.Play("pick", .6f);
                return;
            }
            if (G.Room <= 0 && !G.Ability("Body"))
            {
                G.BagFull();
                return;
            }
            B.Query(a, .5f + m * .22f, BeetWorld.OnlyPlanted, hit, 60);
            hit.Sort((x, y) => (B.Pos[x] - a).sqrMagnitude.CompareTo((B.Pos[y] - a).sqrMagnitude));
            bool any = false;
            for (int k = 0; k < Mathf.Min(m, hit.Count); k++)
            {
                int i = hit[k];
                if (B.Pull(i, G.Stat("hpower") * Power, Vector3.up * 3))
                {
                    any = true;
                    Fx.Dirt(B.Pos[i], 9);
                    G.Take(i, P.bag);
                    if (Random.value * 100 < G.Stat("luck"))
                    {
                        G.Earn(1);
                        Fx.Coins(B.Pos[i], 3);
                        Sfx.Play("coin", .6f);
                    }
                }
                else
                    Fx.Dirt(B.Pos[i], 2);
            }
            if (any && G.Ability("Hand"))
            {
                B.Explode(a, 1.5f, G.Stat("hpower") * 2, .6f);
                Fx.Dust(a, 5);
            }
            Sfx.Play(any ? "pop" : "tug", any ? .8f : .45f);
        }

        // ---- pitchfork and rake -------------------------------------------------------
        void Fork()
        {
            Wait(1 / (G.Stat("pfspeed") * Harvest));
            StartCoroutine(Stab());
        }
        IEnumerator Stab()
        {
            yield return new WaitForSeconds(Mathf.Min(.13f, cdMax * .3f));
            Vector3 f = P.transform.forward, a = P.GroundAim(2.6f), me = P.transform.position;
            a.y = me.y;
            if ((a - me).magnitude < .5f) a = me + f * .5f;
            float L = G.Stat("pflen"), W = G.Stat("pfwidth"), pw = G.Stat("pfpower") * Power;
            Sfx.Play("stab", .6f);
            int n = Dig(a + f * (L * .5f - .5f), f, W, L, pw);
            P.Shake(n > 0 ? .16f : .08f);
            if (!G.Ability("Pitchfork")) yield break;
            for (int k = 1; k <= 6; k++)
            {
                yield return new WaitForSeconds(.05f);
                Vector3 q = a + f * (L * .5f + k * 1.1f);
                if (G.W.Blocked(q.x, q.z)) break;
                Dig(q, f, W * .8f, 1.2f, pw * .6f);
            }
        }
        int Dig(Vector3 c, Vector3 f, float w, float l, float power)
        {
            c.y = G.W.Height(c.x, c.z);
            Vector3 r = new Vector3(f.z, 0, -f.x);
            B.Query(c, new Vector2(w, l).magnitude * .5f + .9f, BeetWorld.OnlyPlanted, hit);
            int n = 0, fx = 0;
            foreach (int i in hit)
            {
                Vector3 d = B.Pos[i] - c;
                if (Mathf.Abs(Vector3.Dot(d, r)) > w * .5f || Mathf.Abs(Vector3.Dot(d, f)) > l * .5f) continue;
                if (B.Pull(i, power, Vector3.up * Random.Range(2.4f, 4f) + Random.insideUnitSphere * .8f))
                {
                    n++;
                    if (fx++ < 10) Fx.Dirt(B.Pos[i], 5);
                }
            }
            if (n == 0)
                Fx.Dirt(c, 5);
            else
                Sfx.Play("pop", .7f, c);
            return n;
        }
        void Rake()
        {
            Wait(1 / (G.Stat("rkspeed") * Harvest));
            if (P.Pitch > 74)
            {
                P.Shake(1);
                P.Knock(-P.transform.forward * 4 + Vector3.up * 3);
                Sfx.Play("bonk");
                G.Achieve("rake");
                return;
            }
            Vector3 me = P.transform.position, f = P.transform.forward, r = P.transform.right;
            float L = G.Stat("rklen"), W = G.Stat("rkwidth");
            B.Query(me + f * L * .5f, L * .5f + W * .5f, BeetWorld.AnyLoose, hit);
            int n = 0;
            foreach (int i in hit)
            {
                if (B.IsHoming(i)) continue;
                Vector3 d = B.Pos[i] - me;
                float z = Vector3.Dot(d, f), x = Vector3.Dot(d, r);
                if (z < .9f || z > L + .4f || Mathf.Abs(x) > W * .5f) continue;
                n++;
                if (G.Ability("Rake") && G.Room > 0)
                {
                    G.Take(i, P.bag);
                    continue;
                }
                Vector3 to = me + f * 1.15f - B.Pos[i];
                to.y = 0;
                B.Shove(i, to.normalized * Mathf.Min(G.Stat("rkpull") * 1.5f, to.magnitude * 2.6f) + Vector3.up * 1.1f);
            }
            Sfx.Play("rake", .6f);
            Fx.Dust(me + f * 1.8f, 3);
            if (n > 0) P.Shake(.08f);
        }

        // ---- vacuum ------------------------------------------------------------------------
        float spinUp;
        void Vacuum(bool on, float dt)
        {
            spinUp = Mathf.MoveTowards(spinUp, on ? 1 : 0, dt * (on ? 4 : 2));
            Sfx.Loop("vacuum", spinUp * .4f, .6f + spinUp * .5f);
            if (!on) return;
            kick = Mathf.Max(kick, .15f + Mathf.PerlinNoise(Time.time * 20, 0) * .1f);
            float R = G.Stat("vrad"), D = G.Stat("vrange");
            Vector3 o = P.transform.position + Vector3.up * .2f, f = P.cam.transform.forward;
            Vector3 a = P.GroundAim(D);
            Vector3 c = Vector3.Lerp(o, a, .62f);
            float half = (a - o).magnitude * .5f + R;
            if (Random.value < dt * 30)
                Fx.Swirl(Vector3.Lerp(a, P.bag.position, Random.value * .5f) + Random.insideUnitSphere * .3f,
                         new Color(1, 1, 1, .35f));
            if (G.Room <= 0 && !G.Ability("Body"))
            {
                G.BagFull();
                return;
            }
            B.Query(c, half, G.Ability("Vacuum") ? BeetWorld.AnyLoose | BeetWorld.OnlyPlanted : BeetWorld.AnyLoose, hit);
            vacCarry = Mathf.Min(vacCarry + G.Stat("vcount") * Harvest * dt, 20);
            Vector3 dir = (a - o);
            float len = Mathf.Max(dir.magnitude, .1f);
            dir /= len;
            for (int k = 0; k < hit.Count && vacCarry >= 1; k++)
            {
                int i = hit[k];
                if (B.IsHoming(i)) continue;
                Vector3 d = B.Pos[i] - o;
                float t = Vector3.Dot(d, dir);
                if (t < -.4f || t > len + R) continue;
                if ((d - dir * t).magnitude > R * Mathf.Lerp(.7f, 1.1f, t / len)) continue;
                if (!G.Take(i, P.bag)) break;
                vacCarry--;
                Sfx.Play("suck", .35f);
                if (B.State[i] == BeetState.Planted) Fx.Dirt(B.Pos[i], 4);
            }
        }

        // ---- launcher, airstrike, beacon ------------------------------------------------------
        void Launch()
        {
            Wait(1 / (G.Stat("lrate") * Harvest));
            kick = 1;
            drumTurn += 60;
            Sfx.Play("launch");
            P.Shake(.2f);
            var c = P.cam.transform;
            Grenade.Fire(c.position + c.forward * .7f + c.right * .18f - c.up * .14f,
                         c.forward * G.Stat("ldist") + Vector3.up * 1.5f + P.Vel * .4f, G.Stat("lrad"), G.Stat("lpower") * Power,
                         G.Ability("Launcher") ? 5 : 0);
        }
        void Strike()
        {
            Vector3 a = P.GroundAim(90);
            if (a.y < .4f && a.y > -15)
            {
                Hud.I.Toast("Aim at solid ground");
                Wait(.4f);
                return;
            }
            if (P.transform.position.y < -15)
            {
                Hud.I.Toast("No signal down here");
                Wait(.6f);
                return;
            }
            Wait(G.Stat("acool"));
            Sfx.Play("radio");
            Airstrike.Call(a, P.transform.forward);
            G.Achieve("strike");
        }
        void PlaceBeacon()
        {
            Wait(.8f);
            Vector3 a = P.GroundAim(5);
            if (G.W.Blocked(a.x, a.z))
            {
                Hud.I.Toast("Robots can't get there");
                return;
            }
            if (!beacon) beacon = Refs.Make("Beacon", a).transform;
            beacon.position = a;
            beacon.localScale = Vector3.one;
            Sfx.Play("beacon", 1, a);
            Fx.Sparkle(a + Vector3.up, new Color(.4f, 1, .9f), 24);
            Robot.CallTo(beacon, G.Count("bnum"));
        }
        public void ClearBeacon()
        {
            if (beacon) Destroy(beacon.gameObject);
            beacon = null;
        }
    }

    public static class Parts
    {
        /// <summary>Find a model part by name; Blender may have added a numeric suffix.</summary>
        public static Transform Find(Transform t, string n)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == n || c.name.StartsWith(n + ".") || c.name.StartsWith(n + " ") || c.name.EndsWith("_" + n)) return c;
            return null;
        }
    }
}
