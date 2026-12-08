using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Beets
{
    public enum RobotType
    {
        Plucker,
        Collector,
        Hauler
    }

    /// <summary>
    /// Farm robots. Pluckers pull beets, Collectors pack the loose ones into crates and Haulers
    /// drive crates to the nearest open chute. Each keeps to its own zone unless a beacon calls.
    /// </summary>
    public class Robot : Interactable
    {
        public static readonly List<Robot> All = new List<Robot>();
        public RobotType type;
        public int cost;
        public bool Fixed { get; private set; }
        public bool Flying { get; private set; }
        public int[] hold;
        public int Held { get; private set; }
        public readonly List<Crate> load = new List<Crate>();

        Vector3 home0;
        Quaternion rot0;
        Vector3 home;
        int zone;
        Transform beacon;
        Renderer screen;
        Material face;
        Transform prop, armL, armR;
        readonly List<Transform> wheels = new List<Transform>();
        List<Vector3> path;
        Vector3 goal;
        float think, work, happy, angry, speed, hop, stuck, blinkT, throwT, lastMood = -1f, lastBlink = -1f;
        int target = -1, pets, skip;
        Crate crate;
        SellChute chute;
        bool lifted, arrived;
        Vector3 last;
        readonly List<int> hit = new List<int>();
        static int frame;

        void Awake()
        {
            All.Add(this);
            home0 = home = transform.position;
            rot0 = transform.rotation;
            prop = Part("Propeller");
            armL = Part("ArmL");
            armR = Part("ArmR");
            for (int i = 0; i < 4; i++)
            {
                var w = Part("Wheel" + i);
                if (w) wheels.Add(w);
            }
            var s = Part("Screen");
            if (s && s.TryGetComponent(out screen))
                face = screen.material;
            else
                foreach (var r in GetComponentsInChildren<Renderer>())
                    for (int i = 0; i < r.sharedMaterials.Length; i++)
                        if (r.sharedMaterials[i] && r.sharedMaterials[i].name.StartsWith("Screen"))
                        {
                            screen = r;
                            face = r.materials[i];
                        }
        }
        void OnDestroy() => All.Remove(this);
        public override void Refresh()
        {
            Fixed = Flying = lifted = false;
            Held = 0;
            hold = new int[G.Bag.Length];
            load.Clear();
            crate = null;
            chute = null;
            target = -1;
            path = null;
            happy = angry = 0;
            beacon = null;
            transform.SetParent(null);
            transform.SetPositionAndRotation(home0, rot0);
            home = home0;
            zone = ZoneAt(home);
            if (prop) prop.gameObject.SetActive(false);
            Face(5);
        }
        public void Restore(RobotSave s)
        {
            Fixed = true;
            Flying = s.prop;
            if (prop) prop.gameObject.SetActive(Flying);
            transform.position = home = s.p;
            zone = ZoneAt(home);
            Face(1);
        }
        int ZoneAt(Vector3 p)
        {
            int i = G.Beets.FindFar(p, 70, ~0);
            return i >= 0 ? G.Beets.ZoneOf(i) : 1;
        }
        void Face(float mood)
        {
            if (face && mood != lastMood)
            {
                lastMood = mood;
                face.SetFloat("_Mood", mood);
            }
        }
        string Id => type.ToString();

        // ---- player interaction ---------------------------------------------------------
        public override string Prompt => lifted                        ? null
                                         : !Fixed                      ? $"[E] Fix this {Id}  -  {Money(cost)}"
                                         : G.Propellers > 0 && !Flying ? "[E] Attach a propeller"
                                         : angry > 0                   ? "It wants to be left alone"
                                                                       : "[E] Pet   (hold to carry)";
        public override void Use()
        {
            if (!Fixed)
            {
                if (!G.Pay(cost)) return;
                Fixed = true;
                Face(2);
                happy = 6;
                hop = 1;
                Sfx.Play("robot_on", 1, transform.position);
                Fx.Sparkle(transform.position + Vector3.up, new Color(.5f, 1, .8f), 24);
                G.Achieve("robot");
                return;
            }
            if (G.Propellers > 0 && !Flying)
            {
                G.Propellers--;
                Flying = true;
                prop.gameObject.SetActive(true);
                happy = 10;
                Sfx.Play("upgrade");
                G.Dirty();
                return;
            }
            if (angry > 0) return;
            pets++;
            if (pets > 6)
            {
                pets = 0;
                Anger();
                return;
            }
            happy = 25;
            hop = 1;
            Sfx.Play("robot_happy", .8f, transform.position);
            Fx.Sparkle(transform.position + Vector3.up * 1.4f, new Color(1, .5f, .7f), 7);
        }
        public override void HoldUse()
        {
            if (Fixed && angry <= 0) G.Player.Grab(this);
        }
        public void Anger()
        {
            angry = 12;
            happy = 0;
            path = null;
            Face(3);
            Sfx.Play("robot_angry", 1, transform.position);
            G.Achieve("angry");
        }
        public void Lift(Transform cam)
        {
            lifted = true;
            Release();
            beacon = null;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            transform.SetParent(cam);
            transform.localPosition = new Vector3(0, -1.25f, 1.7f);
            transform.localRotation = Quaternion.Euler(0, 180, 0);
            Face(4);
        }
        public void Drop(Vector3 p)
        {
            lifted = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            transform.SetParent(null);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, G.Player.Yaw, 0));
            home = p;
            zone = ZoneAt(p);
            Face(1);
            Sfx.Play("land", .6f, p);
        }
        public static void CallTo(Transform b, int n)
        {
            foreach (var r in All)
                if (r.beacon)
                {
                    r.beacon = null;
                    r.path = null;
                }
            foreach (var r in All.Where(r => r.Fixed && !r.lifted)
                         .OrderBy(r => (r.transform.position - b.position).sqrMagnitude)
                         .Take(n))
            {
                r.beacon = b;
                r.Release();
                r.happy = 8;
                r.hop = 1;
            }
        }
        void Release()
        {
            target = -1;
            if (crate) crate.claimed = null;
            crate = null;
            path = null;
            chute = null;
        }

        // ---- brain -----------------------------------------------------------------------------
        float Rate => G.Bonus("harvest", zone) * (happy > 0 ? 1.15f : 1) *
                      (beacon ? (1 + G.Stat("bboost") / 100) * (G.Ability("Beacon") ? 2 : 1) : 1);
        float Top => G.Stat(type == RobotType.Plucker     ? "pmove"
                            : type == RobotType.Collector ? "cmove"
                                                          : "hmove") *
                     G.Bonus("speed", zone) * (Flying ? 1.35f : 1) * (beacon ? 1.25f : 1);
        Vector3 Anchor => beacon ? beacon.position : home;
        float Area => beacon ? 16 : 75;
        int Zone => beacon ? -1 : zone;

        void Update()
        {
            if (Time.frameCount != frame)
            {
                frame = Time.frameCount;
                Nav.SearchesLeft = 2;
            }
            if (G == null || G.Paused || lifted) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Fixed)
            {
                if (Random.value < dt * .5f) Fx.Dust(transform.position + Vector3.up * 1.1f, 1, .25f);
                return;
            }
            happy -= dt;
            hop = Mathf.MoveTowards(hop, 0, dt * 1.8f);
            pets = happy < 18 ? 0 : pets;
            if (face)
            {
                blinkT -= dt;
                if (blinkT < -.12f) blinkT = Random.Range(2f, 5f);
                float bl = blinkT < 0 ? 1f : 0f;
                if (bl != lastBlink)
                {
                    lastBlink = bl;
                    face.SetFloat("_Blink", bl);
                }
            }
            if (angry > 0)
            {
                Angry(dt);
                return;
            }
            Face(happy > 0 ? 2 : 1);
            work -= dt * Rate;
            think -= dt;
            switch (type)
            {
            case RobotType.Plucker:
                Pluck(dt);
                break;
            case RobotType.Collector:
                Collect(dt);
                break;
            default:
                Haul(dt);
                break;
            }
            Body(dt);
        }
        void Angry(float dt)
        {
            angry -= dt;
            Vector3 to = G.Player.transform.position - transform.position;
            to.y = 0;
            if (to.magnitude < 22)
            {
                Go(G.Player.transform.position, 1.7f, dt);
                throwT -= dt;
                if (to.magnitude < 2 && throwT < 0)
                {
                    throwT = 2;
                    G.Player.Knock(to.normalized * 7 + Vector3.up * 4);
                    G.Player.Shake(.4f);
                    Sfx.Play("bonk", .8f, transform.position);
                }
            }
            if (angry <= 0) Face(1);
            Body(dt);
        }

        bool Seek(int mask, float reach, float dt)
        {
            var B = G.Beets;
            bool ok = target >= 0 && (mask >> (int)B.State[target] & 1) != 0 && !B.IsHoming(target);
            if (!ok)
            {
                target = -1;
                if (think > 0)
                {
                    speed = 0;
                    return false;
                }
                think = .35f + Random.value * .2f;
                target = B.Nearest(transform.position, 4, mask, Zone);
                if (target < 0) target = B.FindFar(Anchor, Area, mask, Zone);
                path = null;
                arrived = false;
                if (target < 0)
                {
                    think = 2.5f;
                    return false;
                }
            }
            return Go(B.Pos[target], reach, dt);
        }
        void Pluck(float dt)
        {
            if (!Seek(BeetWorld.OnlyPlanted, 1.15f, dt)) return;
            if (work > 0) return;
            work = 1 / G.Stat("prate");
            var B = G.Beets;
            Vector3 a = B.Pos[target];
            B.Query(a, .75f + G.Stat("pcount") * .09f, BeetWorld.OnlyPlanted, hit, 40);
            int m = G.Count("pcount"), n = 0;
            bool any = false;
            foreach (int i in hit)
            {
                if (n++ >= m) break;
                if (B.Pull(i, G.Stat("ppower") * G.Bonus("power", zone), Vector3.up * 3 + Random.insideUnitSphere))
                {
                    any = true;
                    if (Near(45)) Fx.Dirt(B.Pos[i], 4);
                }
            }
            swing = 1;
            if (Near(25)) Sfx.Play(any ? "pop" : "tug", .3f, a);
        }
        void Collect(float dt)
        {
            int cap = G.Count("cbox");
            if (Held >= cap || Held > 0 && target < 0 && idle > 4)
            {
                Box();
                return;
            }
            if (!Seek(BeetWorld.AnyLoose, 1.3f, dt))
            {
                idle = target < 0 ? idle + dt : 0;
                return;
            }
            idle = 0;
            if (work > 0) return;
            work = .55f;
            var B = G.Beets;
            B.Query(B.Pos[target], 1.3f, BeetWorld.AnyLoose, hit, 80);
            int m = Mathf.Min(G.Count("cpick"), cap - Held), n = 0;
            foreach (int i in hit)
            {
                if (n >= m) break;
                if (B.IsHoming(i)) continue;
                hold[B.Field[i]]++;
                Held++;
                B.Home(i, mouth);
                n++;
            }
            swing = 1;
            target = -1;
            think = 0;
            if (n > 0 && Near(25)) Sfx.Play("suck", .3f, transform.position);
        }
        float idle;
        Transform _mouth;
        Transform mouth
        {
            get {
                if (!_mouth)
                {
                    _mouth = new GameObject("Mouth").transform;
                    _mouth.SetParent(transform, false);
                    _mouth.localPosition = new Vector3(0, 1, 0);
                }
                return _mouth;
            }
        }
        void Box()
        {
            if (Held == 0) return;
            var n = (int[])hold.Clone();
            System.Array.Clear(hold, 0, hold.Length);
            Held = 0;
            idle = 0;
            Crate.Spawn(transform.position - transform.forward * 1.25f + Vector3.up * .7f, n);
            if (Near(40)) Sfx.Play("box", .7f, transform.position);
            hop = .6f;
        }

        void Haul(float dt)
        {
            int cap = G.Count("hcap");
            if (load.Count < cap)
            {
                if (!crate || crate.hauled || crate.held || crate.claimed != this)
                {
                    crate = null;
                    if (think <= 0)
                    {
                        think = .6f;
                        Crate best = null;
                        float bestD = float.MaxValue;
                        Vector3 me = transform.position;
                        for (int i = 0; i < Crate.All.Count; i++)
                        {
                            var c = Crate.All[i];
                            if (c.hauled || c.held || c.claimed) continue;
                            Vector3 cp = c.transform.position;
                            if (beacon ? (cp - beacon.position).sqrMagnitude >= 3600f : !ZoneNear(c)) continue;
                            float d = (cp - me).sqrMagnitude;
                            if (d < bestD)
                            {
                                bestD = d;
                                best = c;
                            }
                        }
                        crate = best;
                        if (crate)
                        {
                            crate.claimed = this;
                            path = null;
                        }
                    }
                }
                if (crate)
                {
                    if (Go(crate.transform.position, 1.5f, dt))
                    {
                        crate.Haul(transform, load.Count);
                        load.Add(crate);
                        crate = null;
                        path = null;
                        think = 0;
                        swing = 1;
                        if (Near(30)) Sfx.Play("pick", .6f, transform.position);
                    }
                    return;
                }
            }
            if (load.Count == 0)
            {
                speed = 0;
                return;
            }
            if (!chute)
            {
                chute = SellChute.Nearest(transform.position, beacon ? -1 : zone);
                if (!chute) chute = SellChute.Nearest(transform.position, -1);
                path = null;
                if (!chute)
                {
                    speed = 0;
                    return;
                }
            }
            if (Go(chute.transform.position, 2.2f, dt))
            {
                foreach (var c in load.ToArray()) chute.Take(c);
                load.Clear();
                chute = null;
                path = null;
                hop = .8f;
            }
        }
        bool ZoneNear(Crate c)
        {
            int f = 0;
            for (int i = 0; i < c.n.Length; i++)
                if (c.n[i] > c.n[f]) f = i;
            return G.W.Meta.fields[f].zone == zone;
        }

        public override string ToString() =>
            $"{type} z{zone} at {transform.position:0.0} home {home:0.0} load {load.Count} held {Held} crate {(crate ? crate.transform.position.ToString("0.0") : "-")} " +
            $"chute {(chute ? chute.uid + chute.transform.position.ToString("0.0") : "-")} path {path?.Count ?? -1} blocked {G.W.Blocked(transform.position.x, transform.position.z)} " +
            $"route {(chute ? Nav.Path(transform.position, chute.transform.position, out _) != null : crate && Nav.Path(transform.position, crate.transform.position, out _) != null)}";

        // ---- moving ------------------------------------------------------------------------------
        float swing;
        bool Near(float d) => (transform.position - G.Player.transform.position).sqrMagnitude < d * d;
        /// <summary>How often this trip has run into something. Each time the robot reaches a little further, so
        /// nothing can stay out of its grasp for good.</summary>
        int jam;
        bool Go(Vector3 to, float reach, float dt)
        {
            bool there = Drive(to, jam > 7 ? 1e6f : reach + jam * .7f, dt);
            if (there) jam = 0;
            return there;
        }
        bool Drive(Vector3 to, float reach, float dt)
        {
            Vector3 p = transform.position, d = to - p;
            d.y = 0;
            if (d.magnitude < reach)
            {
                speed = Mathf.MoveTowards(speed, 0, dt * 14);
                Turn(d, dt);
                arrived = true;
                path = null;
                return speed < .5f;
            }
            if (arrived && d.magnitude < reach * 1.35f)
            {
                Turn(d, dt);
                speed = 0;
                return true;
            }
            arrived = false;
            Vector3 next = to;
            if (!Flying)
            {
                if (path == null || (goal - to).sqrMagnitude > 2)
                {
                    path = Nav.Path(p, to, out bool busy);
                    goal = to;
                    if (busy)
                    {
                        path = null;
                        return false;
                    }
                    if (path == null)
                    {
                        jam++;
                        if (++skip > 3)
                        {
                            skip = 0;
                            transform.position = home;
                        }
                        target = -1;
                        if (crate)
                        {
                            crate.claimed = null;
                            crate = null;
                        }
                        think = 1.5f;
                        return false;
                    }
                    skip = 0;
                }
                while (path.Count > 1 && Flat(path[0] - p) < .6f) path.RemoveAt(0);
                next = path[0];
            }
            Vector3 dir = next - p;
            dir.y = 0;
            Turn(dir, dt);
            float face01 = Mathf.Clamp01(Vector3.Dot(transform.forward, dir.normalized));
            speed = Mathf.MoveTowards(speed, Top * (.15f + .85f * face01 * face01), dt * 9);
            Vector3 q = p + transform.forward * speed * dt;
            foreach (var r in All)
                if (r != this && r.Fixed && !r.lifted)
                {
                    Vector3 s = p - r.transform.position;
                    s.y = 0;
                    float m = s.magnitude;
                    if (m < 1.25f && m > .01f) q += s / m * (1.25f - m) * dt * 2.5f;
                }
            if (!Flying && G.W.Blocked(q.x, q.z) && !G.W.Blocked(p.x, p.z))
            {
                if (!G.W.Blocked(q.x, p.z))
                    q.z = p.z;
                else if (!G.W.Blocked(p.x, q.z))
                    q.x = p.x;
                else
                    q = new Vector3(p.x, 0, p.z);
            }
            transform.position = new Vector3(q.x, p.y, q.z);
            if ((stuck += dt) > 2)
            {
                if (Flat(transform.position - last) < .25f)
                {
                    jam++;
                    path = null;
                    target = -1;
                    transform.position += transform.right * Random.Range(-.6f, .6f);
                }
                last = transform.position;
                stuck = 0;
            }
            return false;
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        void Turn(Vector3 d, float dt)
        {
            d.y = 0;
            if (d.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0, transform.eulerAngles.y, 0),
                                                              Quaternion.LookRotation(d), dt * 260);
        }
        float roll;
        void Body(float dt)
        {
            Vector3 p = transform.position;
            float y = G.W.Height(p.x, p.z) + (Flying ? .9f + Mathf.Sin(Time.time * 2.2f + home.x) * .12f : 0) +
                      Mathf.Sin(hop * Mathf.PI) * .5f;
            p.y = Mathf.Lerp(p.y, y, dt * (Flying ? 4 : 18));
            transform.position = p;
            roll += speed * dt * 190;
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(roll, 0, 0);
            if (Flying && prop) prop.Rotate(0, dt * 1500, 0, Space.Self);
            swing = Mathf.MoveTowards(swing, 0, dt * 3.5f);
            float a = Mathf.Sin(swing * Mathf.PI) * 62 + (happy > 23 ? Mathf.Sin(Time.time * 18) * 35 - 60 : 0);
            if (armL) armL.localRotation = Quaternion.Euler(a, 0, 0);
            if (armR) armR.localRotation = Quaternion.Euler(a, 0, 0);
            if (!Flying && speed > .5f && Random.value < dt * 2 && Near(30)) Fx.Dust(p, 1, .3f);
        }
    }
}
