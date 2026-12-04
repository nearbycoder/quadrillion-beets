using UnityEngine;

namespace Beets
{
    /// <summary>A beet with legs. It bursts out of the soil and has to be chased down.</summary>
    public class Mandrake : Interactable
    {
        public static readonly System.Collections.Generic.List<Mandrake> All = new System.Collections.Generic.List<Mandrake>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        Transform legL, legR, armL, armR;
        float t, tired, speed, dirT, scream;
        Vector3 dir;
        bool caught;
        Vector3 home;
        int zone;
        public static Mandrake Spawn(Vector3 p)
        {
            var go = Refs.Make("Mandrake", p);
            var m = go.AddComponent<Mandrake>();
            var c = go.AddComponent<CapsuleCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0, .7f, 0);
            c.radius = .75f;
            c.height = 1.8f;
            m.home = p;
            Sfx.Play("mandrake", 1, p);
            Fx.Boom(p, 1.4f, new Color(.8f, .3f, .6f));
            if (Time.timeSinceLevelLoad > 2) Hud.I.Toast("A Mandrake is loose! Catch it!");
            return m;
        }
        void Start()
        {
            legL = Part("LegL");
            legR = Part("LegR");
            armL = Part("ArmL");
            armR = Part("ArmR");
            dir = Random.insideUnitSphere;
            dir.y = 0;
            tired = 16;
        }
        public override float Range => 3.4f;
        public override string Prompt => caught ? null : "[E] Catch it!";
        public override void Use()
        {
            if (caught) return;
            caught = true;
            G.Mandrakes++;
            Sfx.Play("catch");
            Fx.Sparkle(transform.position + Vector3.up, new Color(1, .5f, .9f), 30, 2);
            G.Achieve("mandrake");
            Hud.I.Big("Mandrake caught!", "The standing stones are hungry");
            if (G.Step == 8) G.Advance(9);
            G.Dirty();
            Destroy(gameObject);
        }
        void Update()
        {
            if (G == null || G.Paused || caught) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            t += dt;
            Vector3 p = transform.position, d = p - G.Player.transform.position;
            d.y = 0;
            float far = d.magnitude;
            bool flee = far < 11;
            tired = flee ? tired - dt : Mathf.Min(16, tired + dt * .5f);
            float want = flee ? (tired > 0 ? 5.4f : 2.4f) : t % 7 < 2.5f ? 1.3f : 0;
            if ((dirT -= dt) < 0)
            {
                dirT = flee ? .22f : 2.4f;
                Vector3 w = flee ? d.normalized : Random.insideUnitSphere;
                if (flee) w += (home - p).normalized * Mathf.Clamp01((home - p).magnitude / 45);
                w.y = 0;
                w.Normalize();
                float best = -9;
                for (int k = 0; k < 12; k++)
                {
                    Vector3 q = Quaternion.Euler(0, k * 30, 0) * w;
                    float s = Vector3.Dot(q, w);
                    for (float r = 1; r < 5; r++)
                        if (G.W.Blocked(p.x + q.x * r, p.z + q.z * r))
                        {
                            s -= 3 / r;
                            break;
                        }
                    if (s > best)
                    {
                        best = s;
                        dir = q;
                    }
                }
            }
            speed = Mathf.Lerp(speed, want, dt * 5);
            if (speed > .2f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 9);
            Vector3 n = p + dir * speed * dt;
            if (G.W.Blocked(n.x, n.z))
            {
                n = p;
                dirT = 0;
            }
            n.y = G.W.Height(n.x, n.z) + Mathf.Abs(Mathf.Sin(t * 11)) * .12f * Mathf.Min(1, speed);
            transform.position = n;
            float s0 = Mathf.Sin(t * (6 + speed * 3)) * Mathf.Min(1, speed) * 48;
            if (legL) legL.localRotation = Quaternion.Euler(s0, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-s0, 0, 0);
            float up = flee ? 0 : -160; // modelled with its arms in the air
            if (armL) armL.localRotation = Quaternion.Euler(up - s0 * .5f, 0, 0);
            if (armR) armR.localRotation = Quaternion.Euler(up + s0 * .5f, 0, 0);
            if (flee && (scream -= dt) < 0)
            {
                scream = Random.Range(1.2f, 2.4f);
                Sfx.Play("mandrake", .55f, p);
            }
            if (Random.value < dt * 4) Fx.Sparkle(p + Vector3.up, new Color(1, .5f, .9f), 1, .5f);
        }
    }
}
