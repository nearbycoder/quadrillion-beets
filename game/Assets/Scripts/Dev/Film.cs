using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Beets
{
    /// <summary>
    /// Records trailer footage from the game itself, at any size and with real motion blur: time is slowed down
    /// so that several moments are drawn and averaged into every frame. Driven by the "film" command of AutoTest:
    ///
    ///   film name seconds
    ///     key  time  x y z  x y z  fov roll     camera position, what it looks at (y can be g+1.5, above the ground)
    ///     at   time  command                    any AutoTest command, at that moment of the clip
    ///     sky  dawn|day|dusk|storm              lighting
    ///     hand amount, focus metres fstop       handheld wobble, shallow focus (0 metres follows what the camera looks at)
    ///   end
    ///
    /// Without keys the clip is recorded through the player's eyes.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class Film : MonoBehaviour
    {
        public static bool Free { get; private set; }
        class Key
        {
            public float t, fov, roll;
            public Vector3 p, at;
        }
        struct Mood
        {
            public float yaw, pitch, power, fogK;
            public Color sun, fog, sky, side, ground, top, mid, hor, cloud, shade;
            public float exposure;
        }
        static readonly Dictionary<string, Mood> moods = new Dictionary<string, Mood> {
            ["dawn"] = new Mood { yaw = 98,  pitch = 9, power = 2.1f, fogK = .0075f, sun = new Color(1, .56f, .27f), fog = new Color(.98f, .62f, .47f),
                                  sky = new Color(.46f, .42f, .64f), side = new Color(.62f, .42f, .42f), ground = new Color(.32f, .2f, .22f),
                                  top = new Color(.16f, .2f, .5f), mid = new Color(.86f, .42f, .46f), hor = new Color(1.3f, .72f, .38f), cloud = new Color(1.25f, .78f, .62f), exposure = .45f, shade = new Color(.62f, .36f, .5f) },
            ["morning"] = new Mood { yaw = 98,  pitch = 22, power = 1.9f, fogK = .0045f, sun = new Color(1, .78f, .5f), fog = new Color(.98f, .8f, .68f),
                                     sky = new Color(.5f, .56f, .76f), side = new Color(.62f, .56f, .52f), ground = new Color(.4f, .32f, .28f),
                                     top = new Color(.08f, .32f, .78f), mid = new Color(.4f, .66f, .92f), hor = new Color(1.15f, .86f, .62f), cloud = new Color(1.2f, 1.02f, .9f), exposure = .15f, shade = new Color(.74f, .66f, .78f) },
            ["night"] = new Mood { yaw = 60, pitch = 34, power = .8f, fogK = .0075f, sun = new Color(.5f, .62f, 1), fog = new Color(.14f, .13f, .33f),
                                   sky = new Color(.24f, .24f, .56f), side = new Color(.2f, .17f, .42f), ground = new Color(.12f, .08f, .22f),
                                   top = new Color(.015f, .015f, .09f), mid = new Color(.08f, .06f, .26f), hor = new Color(.3f, .16f, .46f),
                                   exposure = .55f, cloud = new Color(.22f, .18f, .46f), shade = new Color(.07f, .05f, .2f) },
            ["dusk"] = new Mood { yaw = -70, pitch = 11, power = 2, fogK = .006f, sun = new Color(1, .42f, .26f), fog = new Color(.72f, .36f, .5f),
                                  sky = new Color(.36f, .3f, .6f), side = new Color(.5f, .3f, .46f), ground = new Color(.26f, .14f, .22f),
                                  top = new Color(.07f, .06f, .3f), mid = new Color(.5f, .18f, .5f), hor = new Color(1.3f, .5f, .36f), cloud = new Color(1.1f, .5f, .52f), exposure = .35f, shade = new Color(.36f, .18f, .42f) },
        };

        const int Fps = 30;
        int W = 2560, H = 1440, sub = 16, open = 9;
        float clock, secs, hand, dof = -1, stop = 2.8f, slow = 1;
        string mood = "day";
        Vector3? from;
        bool on;
        int tick;
        readonly List<Key> keys = new List<Key>();
        readonly List<(float t, string cmd)> acts = new List<(float, string)>();
        RenderTexture rt, sum, fin;
        Material add, sky0;
        Texture2D back;
        Process ff;
        Volume vol;
        DepthOfField focus;
        ColorAdjustments grade;
        Camera cam;
        Env env;
        Vector3 look;
        Quaternion sunWas;
        Color sunCol;
        AutoTest test;
        Game G;

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        Vector3 At(string x, string y, string z)
        {
            var v = new Vector3(F(x), 0, F(z));
            v.y = y[0] == 'g' ? G.W.Height(v.x, v.z) + F(y.Substring(1).TrimStart('+')) : F(y);
            return v;
        }
        public IEnumerator Run(AutoTest t, string[] head, List<string[]> lines, string dir)
        {
            test = t;
            G = Game.I;
            cam = Camera.main;
            env = FindFirstObjectByType<Env>();
            string name = head[1];
            secs = F(head[2]);
            bool draft = Environment.GetCommandLineArgs().Contains("-draft");
            if (draft) (W, H, sub, open) = (640, 360, 2, 1);
            keys.Clear();
            acts.Clear();
            hand = 0;
            from = null;
            dof = -1;
            mood = "day";
            float pre = .4f;
            foreach (var a in lines)
                switch (a[0])
                {
                case "key":
                    keys.Add(new Key { t = F(a[1]), p = At(a[2], a[3], a[4]), at = At(a[5], a[6], a[7]), fov = a.Length > 8 ? F(a[8]) : 50,
                                       roll = a.Length > 9 ? F(a[9]) : 0 });
                    break;
                case "at":
                    acts.Add((F(a[1]), string.Join(" ", a.Skip(2))));
                    break;
                case "sky":
                    mood = a[1];
                    break;
                case "hand":
                    hand = F(a[1]);
                    break;
                case "from": // where Mandrakes think the player is, next to the camera
                    from = new Vector3(F(a[1]), 0, F(a[2]));
                    break;
                case "pre":
                    pre = F(a[1]);
                    break;
                case "focus":
                    dof = F(a[1]);
                    stop = a.Length > 2 ? F(a[2]) : 2.8f;
                    break;
                }
            acts.Sort((a, b) => a.t.CompareTo(b.t));
            Free = keys.Count > 0;
            G.Player.enabled = !Free;
            G.Player.belt.enabled = !Free;
            cam.transform.Find("View").gameObject.SetActive(!Free);
            Stage();
            Directory.CreateDirectory(dir);
            ff = Process.Start(new ProcessStartInfo("/opt/homebrew/bin/ffmpeg",
                                                    $"-v error -y -f rawvideo -pix_fmt rgba -s {W}x{H} -r {Fps} -i - -vf vflip,format=yuv420p " +
                                                    $"-c:v libx264 -preset veryfast -crf {(draft ? 24 : 9)} \"{Path.Combine(dir, name + ".mp4")}\"") {
                UseShellExecute = false, RedirectStandardInput = true
            });
            wav = new List<float>();
            heard = AudioRenderer.Start();
            AudioListener.volume = Sfx.Master = .9f;
            Sfx.MusicVol = 0;
            UnityEngine.Random.InitState(7);
            Time.captureDeltaTime = 1f / (Fps * sub);
            clock = -pre;
            tick = 0;
            on = true;
            while (clock < secs) yield return null;
            on = false;
            ff.StandardInput.Close();
            ff.WaitForExit();
            Time.captureDeltaTime = 0;
            if (heard) AudioRenderer.Stop();
            AudioListener.volume = Sfx.Master = 0;
            Wav(Path.Combine(dir, name + ".wav"));
            Time.timeScale = 1;
            env.sun.transform.rotation = sunWas;
            env.sun.color = sunCol;
            RenderSettings.skybox = sky0;
            vol.weight = 0;
            cam.targetTexture = was;
            Debug.Log($"BEETS filmed {name} {secs}s");
        }
        RenderTexture was;
        void Stage()
        {
            if (!rt)
            {
                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                fin = new RenderTexture(rt.descriptor);
                sum = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                back = new Texture2D(W, H, TextureFormat.RGBA32, false);
                add = new Material(Resources.Load<Shader>("Film"));
                sky0 = RenderSettings.skybox;
                vol = new GameObject("Film volume").AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 100;
                focus = vol.profile.Add<DepthOfField>();
                focus.mode.Override(DepthOfFieldMode.Bokeh);
                grade = vol.profile.Add<ColorAdjustments>();
            }
            was = cam.targetTexture;
            sunWas = env.sun.transform.rotation;
            sunCol = env.sun.color;
            RenderSettings.skybox = new Material(sky0);
            vol.weight = 1;
            focus.active = dof >= 0;
            cam.targetTexture = rt;
            QualitySettings.lodBias = 4;
            BeetWorld.Quality = 1.7f;
            BeetWorld.Tall = 26;
            GrassField.Quality = 1;
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset a || (a = UniversalRenderPipeline.asset) != null)
            {
                a.renderScale = W > 1000 ? 1.5f : 1;
                a.shadowDistance = 120;
            }
        }

        // ---- every moment --------------------------------------------------------------------
        void Update()
        {
            if (!on) return;
            clock += Time.captureDeltaTime;
            while (acts.Count > 0 && clock >= acts[0].t)
            {
                var c = acts[0].cmd;
                acts.RemoveAt(0);
                test.Do(c);
            }
            if (Free) Pose();
        }
        void Pose()
        {
            int i = 0;
            while (i < keys.Count - 2 && clock > keys[i + 1].t) i++;
            Key K(int k) => keys[Mathf.Clamp(k, 0, keys.Count - 1)];
            Key a = K(i), b = K(i + 1), z = K(i - 1), y = K(i + 2);
            float u = b.t > a.t ? Mathf.Clamp01((clock - a.t) / (b.t - a.t)) : 0;
            if (keys.Count == 2) u = Mathf.Lerp(u, Mathf.SmoothStep(0, 1, u), .55f); // a move between two points starts and ends softly
            Vector3 C(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) =>
                .5f * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u * u * u);
            var p = C(z.p, a.p, b.p, y.p);
            look = C(z.at, a.at, b.at, y.at);
            float t = clock * 1.1f, r = Mathf.Lerp(a.roll, b.roll, u);
            Vector3 N(float s, float f) => new Vector3(Mathf.PerlinNoise(t * f, s) - .5f, Mathf.PerlinNoise(s, t * f) - .5f, Mathf.PerlinNoise(t * f, s + 9) - .5f);
            p += N(3, .8f) * hand * .25f;
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.2f);
            var e = N(1, 1) * hand * 3 + N(5, 13) * shake * shake * 9;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p) * Quaternion.Euler(e.x, e.y, r + e.z * .6f));
            cam.fieldOfView = Mathf.Lerp(a.fov, b.fov, u);
            G.Player.transform.position = p + (from ?? Vector3.zero) + Vector3.up * 40; // keeps things near the camera awake, without standing in the picture
        }
        static float shake;
        public static void Shake(float k) => shake = Mathf.Max(shake, k);

        void LateUpdate()
        {
            if (!on) return;
            if (moods.TryGetValue(mood, out var m) && cam.transform.position.y > -15)
            {
                env.sun.transform.rotation = Quaternion.Euler(m.pitch, m.yaw, 0);
                env.sun.color = m.sun;
                env.sun.intensity = m.power;
                RenderSettings.fogColor = m.fog;
                RenderSettings.fogDensity = m.fogK;
                RenderSettings.ambientSkyColor = m.sky;
                RenderSettings.ambientEquatorColor = m.side;
                RenderSettings.ambientGroundColor = m.ground;
                var s = RenderSettings.skybox;
                s.SetColor("_Top", m.top);
                s.SetColor("_Mid", m.mid);
                s.SetColor("_Hor", m.hor);
                s.SetColor("_Cloud", m.cloud);
                s.SetColor("_Shade", m.shade);
            }
            grade.postExposure.Override(.12f + (cam.transform.position.y > -15 ? m.exposure : 0));
            if (focus.active)
            {
                focus.focusDistance.Override(dof > 0 ? dof : Vector3.Distance(cam.transform.position, look));
                focus.aperture.Override(stop);
                focus.focalLength.Override(50);
            }
            if (heard)
            {
                var b = new Unity.Collections.NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Unity.Collections.Allocator.Temp);
                AudioRenderer.Render(b);
                if (clock >= 0) wav.AddRange(b);
                b.Dispose();
            }
            if (clock < 0) return;
            int k = tick++ % sub;
            if (k >= open) return;
            cam.Render();
            add.SetFloat("_K", 1f / open);
            add.SetFloat("_Dst", k == 0 ? 0 : 1);
            Graphics.Blit(rt, sum, add);
            if (k < open - 1) return;
            add.SetFloat("_K", 1);
            add.SetFloat("_Dst", 0);
            Graphics.Blit(sum, fin, add);
            var o = RenderTexture.active;
            RenderTexture.active = fin;
            back.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = o;
            var d = back.GetRawTextureData();
            ff.StandardInput.BaseStream.Write(d, 0, d.Length);
        }

        List<float> wav;
        bool heard;
        void Wav(string f)
        {
            using (var w = new BinaryWriter(File.Create(f)))
            {
                int rate = AudioSettings.outputSampleRate, n = wav.Count * 2;
                w.Write("RIFF".ToCharArray());
                w.Write(36 + n);
                w.Write("WAVEfmt ".ToCharArray());
                w.Write(16);
                w.Write((short)1);
                w.Write((short)2);
                w.Write(rate);
                w.Write(rate * 4);
                w.Write((short)4);
                w.Write((short)16);
                w.Write("data".ToCharArray());
                w.Write(n);
                foreach (float v in wav) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            }
        }

        // ---- special effects -----------------------------------------------------------------
        /// <summary>The whole field sprouts, spreading outwards from one spot.</summary>
        public static IEnumerator Grow(Vector3 c, float speed, float far)
        {
            var B = Game.I.Beets;
            var ids = new List<int>();
            for (int i = 0; i < B.N; i++)
                if (B.State[i] == BeetState.Planted && !B.Shown(i) && (B.Pos[i] - c).sqrMagnitude < far * far)
                {
                    ids.Add(i);
                    B.Resize(i, 0);
                }
            ids.Sort((a, b) => (B.Pos[a] - c).sqrMagnitude.CompareTo((B.Pos[b] - c).sqrMagnitude));
            int from = 0;
            for (float t = 0; from < ids.Count; t += Time.deltaTime)
            {
                for (int k = from; k < ids.Count; k++)
                {
                    int i = ids[k];
                    float u = (t - (B.Pos[i] - c).magnitude / speed - (i & 15) * .012f) / .55f;
                    if (u < -.4f) break;
                    B.Resize(i, u <= 0 ? 0 : u >= 1 ? 1 : 1 - Mathf.Pow(1 - u, 3) * Mathf.Cos(u * 9));
                    if (u >= 1 && k == from) from++;
                }
                yield return null;
            }
        }
        public static void Bare(Vector3 c, float r)
        {
            var B = Game.I.Beets;
            for (int i = 0; i < B.N; i++)
                if (new Vector2(B.Pos[i].x - c.x, B.Pos[i].z - c.z).sqrMagnitude < r * r) B.Resize(i, 0);
        }
        /// <summary>Clear the picture of beets, apart from the one nearest a spot.</summary>
        public static int Only(Vector3 c, float far)
        {
            var B = Game.I.Beets;
            int keep = B.Nearest(c, 6, BeetWorld.OnlyPlanted);
            for (int i = 0; i < B.N; i++)
                if (i != keep && (B.Pos[i] - c).sqrMagnitude < far * far) B.Resize(i, 0);
            return keep;
        }
        public static IEnumerator Sprout(int i, float sec)
        {
            var B = Game.I.Beets;
            for (float u = 0; u < 1; u += Time.deltaTime / sec)
            {
                B.Resize(i, 1 - Mathf.Pow(1 - u, 3) * Mathf.Cos(u * 9));
                yield return null;
            }
            B.Resize(i, 1);
        }

        /// <summary>A shockwave that throws every beet it passes into the air.</summary>
        public static IEnumerator Burst(Vector3 c, float speed, float far, float up)
        {
            var B = Game.I.Beets;
            var ids = new List<int>();
            for (int i = 0; i < B.N; i++)
                if (B.State[i] != BeetState.Gone && (B.Pos[i] - c).sqrMagnitude < far * far) ids.Add(i);
            ids.Sort((a, b) => (B.Pos[a] - c).sqrMagnitude.CompareTo((B.Pos[b] - c).sqrMagnitude));
            float t = 0, boom = 0;
            foreach (int i in ids)
            {
                float d = (B.Pos[i] - c).magnitude;
                while (d > t * speed)
                {
                    yield return null;
                    t += Time.deltaTime;
                    if (t < boom) continue;
                    boom = t + .07f;
                    for (int k = 0; k < 5; k++)
                    {
                        var p = c + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * t * speed;
                        p.y = Game.I.W.Height(p.x, p.z);
                        Fx.Dirt(p, 10);
                        Fx.Dust(p, 3, 1.6f);
                    }
                    Sfx.Play("boom", .5f);
                }
                var o = (B.Pos[i] - c) / Mathf.Max(d, .1f);
                B.Loosen(i, o * UnityEngine.Random.Range(1, 4f) + Vector3.up * up * UnityEngine.Random.Range(.55f, 1.2f));
            }
        }
        /// <summary>Beets falling out of the sky.</summary>
        public static IEnumerator Rain(Vector3 c, float r, int n, float h, float sec)
        {
            var B = Game.I.Beets;
            int at = 0;
            for (float t = 0; t < sec; t += Time.deltaTime)
            {
                for (int want = Mathf.RoundToInt(n * t / sec); at < want && at < B.N; at++)
                {
                    var q = UnityEngine.Random.insideUnitCircle * r;
                    B.Pos[at] = c + new Vector3(q.x, h + UnityEngine.Random.value * 2, q.y);
                    B.Scale[at] = 1.1f;
                    B.Loosen(at, new Vector3(0, -2, 0));
                }
                yield return null;
            }
        }
        /// <summary>Ranks of robots rolling forward together.</summary>
        public static IEnumerator March(Vector3 c, Vector3 dir, int cols, int rows, float gap, float speed, bool air)
        {
            var side = Vector3.Cross(Vector3.up, dir);
            var rot = Quaternion.LookRotation(dir);
            var all = new List<Transform>();
            var kinds = new[] { "RobotPlucker", "RobotCollector", "RobotHauler" };
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    var src = Robot.All.First(x => x && "Robot" + x.type == kinds[(k + r) % 3]);
                    var g = Instantiate(src.gameObject);
                    var b = g.GetComponent<Robot>();
                    b.enabled = false;
                    Robot.All.Remove(b);
                    var pr = Parts.Find(g.transform, "Propeller");
                    if (pr) pr.gameObject.SetActive(air);
                    foreach (var q in g.GetComponentsInChildren<Renderer>())
                        foreach (var m in q.materials)
                            if (m.HasProperty("_Mood")) m.SetFloat("_Mood", (k * 3 + r) % 4 == 0 ? 3 : 2);
                    g.transform.position = c + side * ((k - (cols - 1) * .5f) * gap) - dir * (r * gap * 1.1f) + dir * (k % 2 * .5f);
                    all.Add(g.transform);
                    extras.Add(g);
                }
            for (float t = 0; all[0]; t += Time.deltaTime)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var p = all[i].position + dir * speed * Time.deltaTime;
                    p.y = Game.I.W.Height(p.x, p.z) + (air ? 3.4f + Mathf.Sin(t * 2 + i) * .35f : Mathf.Abs(Mathf.Sin(t * 9 + i * 1.7f)) * .07f);
                    all[i].SetPositionAndRotation(p, rot * Quaternion.Euler(air ? 12 : 0, 0, Mathf.Sin(t * 7 + i) * 2.5f));
                    for (int w = 0; w < 4; w++) Parts.Find(all[i], "Wheel" + w)?.Rotate(speed * Time.deltaTime * 190, 0, 0);
                    if (air) Parts.Find(all[i], "Propeller")?.Rotate(0, 1500 * Time.deltaTime, 0);
                    if (!air && UnityEngine.Random.value < Time.deltaTime * 1.5f) Fx.Dust(p - dir * .5f, 1, .6f);
                }
                yield return null;
            }
        }
        static readonly List<GameObject> extras = new List<GameObject>();
        public static void Clear()
        {
            foreach (var g in extras) Destroy(g);
            extras.Clear();
        }
        /// <summary>The wrong beet to pull.</summary>
        public static IEnumerator Gag(Vector3 p, Vector3 face)
        {
            var d = face - p;
            d.y = 0;
            var rot = Quaternion.LookRotation(d);
            var m = Refs.Make("Mandrake", p, rot).transform;
            extras.Add(m.gameObject);
            var box = new Bounds(p, Vector3.zero);
            foreach (var q in m.GetComponentsInChildren<Renderer>()) box.Encapsulate(q.bounds);
            float down = -(box.max.y - p.y) * .56f, y = down;
            Transform a = Parts.Find(m, "ArmL"), b = Parts.Find(m, "ArmR"), l = Parts.Find(m, "LegL"), r = Parts.Find(m, "LegR");
            if (a) a.localScale = b.localScale = Vector3.zero;
            for (float t = 0; t < 2.2f; t += Time.deltaTime) // it looks like any other beet, until it trembles
            {
                float k = t % .9f > .5f ? 1 : 0;
                m.SetPositionAndRotation(p + Vector3.up * (y + (t > 1.9f ? (t - 1.9f) * .3f : 0)), rot * Quaternion.Euler(Mathf.Sin(t * 46) * 4 * k, 0, Mathf.Cos(t * 38) * 5 * k));
                if (k > 0 && UnityEngine.Random.value < Time.deltaTime * 14) Fx.Dirt(p, 1);
                yield return null;
            }
            Fx.Dirt(p, 40);
            Fx.Dust(p, 5, .5f);
            float v = 3.6f;
            if (a) a.localScale = b.localScale = Vector3.one;
            Sfx.Play("mandrake", 1);
            for (float t = 0; t < 1.55f; t += Time.deltaTime) // up it comes, screaming
            {
                y += v * Time.deltaTime;
                v -= 12 * Time.deltaTime;
                if (y < 0 && v < 0) y = v = 0;
                float s = Mathf.Sin(t * 46);
                m.position = p + Vector3.up * y;
                m.rotation = rot * Quaternion.Euler(-7 + s * 2, s * 4, s * 5);
                m.localScale = new Vector3(1 - s * .02f, 1 + s * .04f, 1 - s * .02f);
                if (a) a.localRotation = Quaternion.Euler(s * 14, 0, s * 12);
                if (b) b.localRotation = Quaternion.Euler(-s * 14, 0, s * 12);
                yield return null;
            }
            var away = Quaternion.Euler(0, 166, 0) * d.normalized;
            for (float t = 0; t < 6; t += Time.deltaTime) // and off it goes
            {
                float s = Mathf.Sin(t * 24) * 55;
                var q = m.position + away * Mathf.Min(1, t * 3) * 4.6f * Time.deltaTime;
                q.y = Game.I.W.Height(q.x, q.z) + Mathf.Abs(Mathf.Sin(t * 12)) * .2f;
                m.SetPositionAndRotation(q, Quaternion.Slerp(m.rotation, Quaternion.LookRotation(away) * Quaternion.Euler(0, 0, s * .12f), Time.deltaTime * 14));
                if (l) l.localRotation = Quaternion.Euler(s, 0, 0);
                if (r) r.localRotation = Quaternion.Euler(-s, 0, 0);
                if (a) a.localRotation = Quaternion.Euler(-s * .4f, 0, s * .2f);
                if (b) b.localRotation = Quaternion.Euler(s * .4f, 0, s * .2f);
                if (UnityEngine.Random.value < Time.deltaTime * 12) Fx.Dust(q, 1, .5f);
                yield return null;
            }
        }
    }
}
