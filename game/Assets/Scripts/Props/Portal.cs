using System.Collections;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>The well in the hub and its twin on the Great Gate island. Six standing stones keep it capped.</summary>
    public class Portal : Interactable
    {
        public bool back;
        public GameObject lid; // keeps people out while it is sealed
        readonly Transform[] caps = new Transform[12];
        readonly Vector3[] home = new Vector3[12];
        readonly Renderer[] cracks = new Renderer[6];
        readonly float[] lit = new float[6];
        Transform hub, vortex;
        Renderer ring;
        MaterialPropertyBlock m;
        bool opening, travelling;
        Beam beam;
        static readonly Color violet = new Color(.72f, .5f, 1);
        void Awake()
        {
            m = new MaterialPropertyBlock();
            for (int i = 0; i < 12; i++)
            {
                caps[i] = Part("Cap" + i);
                if (caps[i]) home[i] = caps[i].localPosition;
            }
            for (int i = 0; i < 6; i++) cracks[i] = Part("Crack" + i)?.GetComponent<Renderer>();
            hub = Part("CapHub");
            vortex = Part("Vortex");
            ring = Part("Glow")?.GetComponent<Renderer>();
            // the opening itself counts as something to look at
            var hole = gameObject.AddComponent<BoxCollider>();
            hole.isTrigger = true;
            hole.center = new Vector3(0, 1, 0);
            hole.size = new Vector3(2.7f, 1.3f, 2.7f);
            glow = new GameObject("Glow light").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.down * .7f;
            glow.type = LightType.Point;
            glow.color = violet;
            glow.range = 6;
        }
        Light glow;
        static int Stones => Game.I.Flags.Count(f => f.StartsWith("stone"));
        bool Open => (back || Stones >= 6) && !opening;
        public override float Range => 4.5f;
        public override string Prompt => travelling || opening ? null
                                         : Open ? "[E] Jump in"
                                                : $"The well is sealed.  Standing stones awake: {Stones} / 6";
        public override void Refresh()
        {
            opening = travelling = false;
            if (beam) Destroy(beam.gameObject);
            for (int i = 0; i < 6; i++) lit[i] = back || G.Flags.Contains("stone" + i) ? 1 : 0;
            Caps(!Open);
        }
        void Caps(bool on)
        {
            for (int i = 0; i < 12; i++)
                if (caps[i])
                {
                    caps[i].gameObject.SetActive(on);
                    caps[i].localPosition = home[i];
                    caps[i].localRotation = Quaternion.identity;
                }
            if (hub) hub.gameObject.SetActive(on);
            if (vortex) vortex.gameObject.SetActive(!on);
            if (lid) lid.SetActive(on);
        }
        public override void Use()
        {
            if (travelling || opening) return;
            if (!Open)
            {
                Sfx.Play("deny");
                return;
            }
            Cine.Play(Leap(), false);
        }

        /// <summary>Last stone awake: lightning runs in from all six, the cap lifts, breaks up and falls away.</summary>
        public IEnumerator Opening()
        {
            opening = true;
            Caps(true);
            Vector3 c = transform.position + Vector3.up * .6f;
            var stones = FindObjectsByType<StandingStone>(FindObjectsSortMode.None).OrderBy(s => s.id).ToArray();
            yield return Cine.Cut(() =>
                                  {
                                      G.Player.ShotW = 1;
                                      G.Player.ShotPos = c + new Vector3(-5.6f, 6.4f, -10.4f);
                                      G.Player.ShotRot = Quaternion.LookRotation(c - G.Player.ShotPos);
                                  });
            Cine.Side(Cine.Look(c + new Vector3(-3.4f, 4.6f, -6.4f), c, 4.5f));
            foreach (var s in stones)
            {
                Cine.Bolt(s.transform.position + Vector3.up * 2.6f, c, violet, .9f, .16f);
                Sfx.Play("stone", .8f, s.transform.position, .8f + s.id * .09f);
                Fx.Sparkle(s.transform.position + Vector3.up * 2.4f, violet, 14, 1.6f);
                G.Player.Shake(.18f);
                yield return Cine.Wait(.32f);
            }
            beam = Cine.Light(transform.position + Vector3.up * .3f, 1.5f, 60, violet, .9f);
            Sfx.Play("portal");
            yield return Cine.Over(1.5f, k =>
                                         {
                                             float q = Cine.Ease(k);
                                             for (int i = 0; i < 12; i++)
                                                 if (caps[i])
                                                 {
                                                     caps[i].localPosition = home[i] + new Vector3(home[i].x * .9f * q, q * 1.5f + Mathf.Sin(k * 9 + i) * .05f * k, home[i].z * .9f * q);
                                                     caps[i].localRotation = Quaternion.Euler(Mathf.Sin(i * 2.1f) * 24 * q, q * 40, Mathf.Cos(i * 1.7f) * 24 * q);
                                                 }
                                             if (hub)
                                             {
                                                 hub.localPosition = new Vector3(0, .55f + q * 2.1f, 0);
                                                 hub.localRotation = Quaternion.Euler(0, q * 400, 0);
                                             }
                                             if (Random.value < .5f) Cine.Bolt(c, c + new Vector3(Random.Range(-2.4f, 2.4f), Random.Range(1, 3f), Random.Range(-2.4f, 2.4f)), violet, .16f, .07f);
                                             G.Player.Shake(.12f);
                                         });
            if (vortex) vortex.gameObject.SetActive(true);
            yield return Cine.Wait(.2f);
            Sfx.Play("boom", .8f);
            G.Player.Shake(.7f);
            Fx.Sparkle(c, violet, 70, 4);
            Fx.Dust(c, 18, 1.1f);
            for (int i = 0; i < 12; i++)
                if (caps[i]) Cine.Toss(caps[i], home[i].normalized * Random.Range(4, 6.5f) + Vector3.up * Random.Range(1, 4f), 300, transform.position.y + .42f, 2.6f);
            if (hub) Cine.Toss(hub, new Vector3(3, 6, 1), 400, transform.position.y + .42f, 2.6f);
            if (hub) hub.localPosition = new Vector3(0, .55f, 0);
            opening = false;
            Caps(false);
            Cine.Side(Cine.Look(c + new Vector3(-.8f, 5.2f, -1.7f), transform.position, 1.7f));
            yield return Cine.Wait(1.9f);
            Hud.I.Big("The well is open!", "Jump in");
            if (beam) beam.Kill();
            yield return Cine.Wait(.5f);
        }

        /// <summary>Hop over the rim and drop.</summary>
        IEnumerator Leap()
        {
            var P = G.Player;
            travelling = true;
            Vector3 a = P.transform.position, b = transform.position + Vector3.down * 1.5f;
            float k0 = 0;
            P.Ride = () => Vector3.Lerp(a, b, k0) + Vector3.up * (4 * k0 * (1 - k0) * 1.9f * (1 - k0 * .4f));
            Sfx.Play("jump", .6f);
            yield return Cine.Over(.8f, k =>
                                        {
                                            k0 = Mathf.Pow(k, 1.25f);
                                            P.Tilt(Mathf.Lerp(4, 72, k));
                                        });
            yield return Through();
        }
        IEnumerator Through()
        {
            travelling = true;
            var P = G.Player;
            var to = FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => p.back != back);
            Sfx.Play("portal");
            P.DropAll();
            Hud.I.Flash(violet, .16f);
            yield return new WaitForSecondsRealtime(.3f);
            P.Ride = null;
            float yaw = to.back ? 90 : 120;
            P.Place(to.transform.position + Vector3.up * .1f, yaw);
            P.Tilt(-30);
            P.Well = 1.2f;
            P.Knock(Quaternion.Euler(0, yaw, 0) * Vector3.forward * 9.5f + Vector3.up * 13.5f);
            Fx.Sparkle(to.transform.position + Vector3.up, violet, 50, 4);
            Sfx.Play("whoosh");
            Hud.I.Flash(violet, 0);
            if (to.back && G.Step < 11) G.Advance(11);
            travelling = false;
        }
        void Update()
        {
            if (G == null || G.InMenu) return;
            for (int i = 0; i < 6; i++)
            {
                lit[i] = Mathf.MoveTowards(lit[i], back || G.Flags.Contains("stone" + i) ? 1 : 0, Time.deltaTime * .7f);
                if (cracks[i]) Tint(cracks[i], lit[i] * (1 + .25f * Mathf.Sin(Time.time * 2.4f + i)));
            }
            if (ring) Tint(ring, Open ? 1.2f + .3f * Mathf.Sin(Time.time * 2) : .05f);
            glow.intensity = Mathf.MoveTowards(glow.intensity, Open ? 9 : 0, Time.deltaTime * 9);
            if (!Open) return;
            if (Random.value < Time.deltaTime * 7) Fx.Sparkle(transform.position + Vector3.up * .4f, violet, 1, 1);
            // falling in by accident works too
            var P = G.Player;
            Vector3 d = P.transform.position - transform.position;
            if (!travelling && !Cine.Playing && P.Well <= 0 && d.y < -.35f && d.y > -4 && new Vector2(d.x, d.z).magnitude < 1.4f)
                Cine.Play(Through(), false);
        }
        void Tint(Renderer r, float k)
        {
            m.SetColor("_Tint", Color.Lerp(new Color(.16f, .14f, .2f), Color.white, k));
            m.SetFloat("_Emit", k * 1.7f);
            r.SetPropertyBlock(m);
        }
    }
}
