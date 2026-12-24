using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Unity.Profiling;
using Cursor = UnityEngine.Cursor;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Beets
{
    /// <summary>
    /// Development harness. "-shots file" renders a list of views, "-play seconds" lets a bot play the
    /// opening and logs progress. Does nothing in a normal launch.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class AutoTest : MonoBehaviour
    {
        static bool Windowed => !Application.isBatchMode;
        string outDir;
        RenderTexture rt, ui;
        Game G;
        static string Arg(string n)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : Environment.GetEnvironmentVariable("BEETS" + n.Replace('-', '_')); // iOS drops arguments
        }
        IEnumerator Start()
        {
            string shots = Arg("-shots"), play = Arg("-play");
            if (shots == null && play == null) yield break;
            Game.NoSave = true;
            Game.SaveDir = Arg("-out");
            G = Game.I;
            outDir = Arg("-out") ?? ".";
            In.Bot = new In.BotInput();
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            AudioListener.volume = 0;
            Sfx.Master = 0;
            if (!Windowed)
            {
                rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32,
                                       RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
                ui = new RenderTexture(rt.descriptor);
                Camera.main.targetTexture = rt;
                foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                {
                    d.panelSettings.targetTexture = ui;
                    d.panelSettings.clearColor = true;
                    d.panelSettings.colorClearValue = Color.clear;
                }
            }
            yield return null;
            yield return null;
            if (shots != null) yield return Shots(File.ReadAllLines(shots));
            if (play != null)
            {
                var b = gameObject.AddComponent<FarmBot>();
                b.StartCoroutine(b.Run(float.Parse(play)));
                while (!b.Done) yield return null;
                Snap("bot");
            }
            Application.Quit();
        }
        Texture2D Read(RenderTexture r, TextureFormat f)
        {
            var t = new Texture2D(r.width, r.height, f, false);
            var o = RenderTexture.active;
            RenderTexture.active = r;
            t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0);
            RenderTexture.active = o;
            return t;
        }
        /// <summary>The interface is drawn to its own texture here, so lay it over the 3D view by hand.</summary>
        public void Snap(string name)
        {
            if (Windowed)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
                return;
            }
            var a = Read(rt, TextureFormat.RGBA32);
            var b = Read(ui, TextureFormat.RGBA32);
            var p = a.GetPixels32();
            var q = b.GetPixels32();
            for (int i = 0; i < p.Length; i++)
            {
                int k = 255 - q[i].a;
                p[i] =
                    new Color32((byte)Mathf.Min(255, q[i].r + p[i].r * k / 255), (byte)Mathf.Min(255, q[i].g + p[i].g * k / 255),
                                (byte)Mathf.Min(255, q[i].b + p[i].b * k / 255), 255);
            }
            a.SetPixels32(p);
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), a.EncodeToPNG());
            Destroy(a);
            Destroy(b);
        }
        void Spot(Vector3 t, float dist, float up, float fov, float yaw)
        {
            var cam = G.Player.cam;
            G.Player.Frozen = true;
            G.Player.enabled = G.Player.belt.enabled = false;
            cam.transform.Find("View").gameObject.SetActive(false);
            cam.orthographic = false;
            cam.fieldOfView = fov;
            Vector3 eye = t + Vector3.up * (dist < 4 ? .3f : .6f), best = t, sun = -FindFirstObjectByType<Env>().sun.transform.forward;
            float top = -99;
            for (int k = 0; k < 36 && dist > 0; k++)
            {
                float a = yaw >= 0 ? yaw : k * 10;
                Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward, p = t + d * dist + Vector3.up * up;
                if (t.y > -15) p.y = Mathf.Max(p.y, G.W.Height(p.x, p.z) + .9f);
                float s = Vector3.Dot(d, sun) * .5f;
                if (Physics.CheckSphere(p, .9f, ~(1 << 2), QueryTriggerInteraction.Ignore)) s -= 5;
                foreach (var off in new[] { Vector3.zero, Vector3.up * .5f, cam.transform.right * .5f, -cam.transform.right * .5f })
                    if (Physics.Linecast(p, eye + off + d * .5f, ~(1 << 2), QueryTriggerInteraction.Ignore)) s -= 1.5f;
                if (s <= top) continue;
                top = s;
                best = p;
            }
            G.Player.transform.position = best + Vector3.down * 1.6f;
            cam.transform.position = best;
            if (dist > 0) cam.transform.rotation = Quaternion.LookRotation(eye - best);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.sharedMaterial && r.sharedMaterial.name == "Water") r.enabled = dist > 0;
            if (dist > 0 && top < -1) Debug.Log($"BEETS blocked view of {t}");
        }
        IEnumerator Probe(int n, string tag)
        {
            string was = null;
            for (int f = 0; f < n; f++)
            {
                string R(string c)
                {
                    var e = Hud.I.Root.Q("menu")?.Q(null, c);
                    if (e == null) return "-";
                    var r = e.worldBound;
                    return $"{r.x:0},{r.y:0},{r.width:0}x{r.height:0}";
                }
                var v = Hud.I.Root.Q("menu")?.Q<ScrollView>();
                string s = $"book {R("book")} panel {R("panel")} tab {R("on")} list {R("list")} tile {R("tile")} last {Hud.I.Root.Q("menu")?.Query(null, "tile").Last()?.worldBound.y:0} detail {R("detail")} scroll {v?.scrollOffset.y:0} bar {v?.verticalScroller.resolvedStyle.display} {v?.contentViewport.layout.width:0}";
                if (s != was) Debug.Log($"BEETS probe {tag} f{f} {s}");
                was = s;
                yield return null;
            }
        }
        int render, only;

        // Real input: "real" hands control back to the keyboard and mouse code, and the rest queue device events.
        readonly System.Collections.Generic.HashSet<Key> keys = new System.Collections.Generic.HashSet<Key>();
        Vector2 pointer;
        bool button;
        void Real()
        {
            In.Bot = null;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
        }
        void SendKey(string name, bool on)
        {
            var k = (Key)Enum.Parse(typeof(Key), name);
            if (on)
                keys.Add(k);
            else
                keys.Remove(k);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys.ToArray()));
        }
        void SendMouse(Vector2 delta) => InputSystem.QueueStateEvent(
            Mouse.current, new MouseState { position = pointer, delta = delta }.WithButton(MouseButton.Left, button));

        void LateUpdate()
        {
            if (Windowed && In.Bot != null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (render > 0)
            {
                render--;
                if (!Windowed) Camera.main.Render();
            }
        } // batch mode never draws cameras on its own
        IEnumerator Frames(int n)
        {
            render = n;
            while (render > 0) yield return null;
        }

        public void Do(string raw)
        {
            var a = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0 || a[0].StartsWith("#")) return;
            float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
            try
            {
                switch (a[0])
                {
                case "real":
                    Real();
                    break;
                case "hold": // which way up: Portrait, LandscapeLeft, LandscapeRight
                    Screen.orientation = (ScreenOrientation)Enum.Parse(typeof(ScreenOrientation), a[1]);
                    break;
                case "key":
                    SendKey(a[1], a[2] == "1");
                    break;
                case "point":
                    pointer = new Vector2(F(1), Screen.height - F(2));
                    SendMouse(Vector2.zero);
                    break;
                case "button":
                    button = a[1] == "1";
                    SendMouse(Vector2.zero);
                    break;
                case "turn":
                    SendMouse(new Vector2(F(1), F(2)));
                    break;
                case "touch": // x y, as a share of the screen, and 1 down or 0 up
                    Real();
                    InputSystem.QueueStateEvent(Touchscreen.current ?? InputSystem.AddDevice<Touchscreen>(), new TouchState
                    {
                        touchId = 1,
                        position = new Vector2(F(1) * Screen.width, (1 - F(2)) * Screen.height),
                        phase = a[3] == "0" ? UnityEngine.InputSystem.TouchPhase.Ended : a[3] == "1" ? UnityEngine.InputSystem.TouchPhase.Began : UnityEngine.InputSystem.TouchPhase.Moved
                    });
                    break;
                case "pad":
                    Real();
                    if (a[1] == "1")
                        InputSystem.AddDevice<Gamepad>();
                    else
                        InputSystem.RemoveDevice(Gamepad.current);
                    break;
                case "stick":
                    InputSystem.QueueStateEvent(Gamepad.current, new GamepadState { leftStick = new Vector2(F(1), F(2)) });
                    break;
                case "reel":
                    InputSystem.QueueStateEvent(Gamepad.current, new GamepadState { rightStick = new Vector2(0, F(1)) });
                    break;
                case "title":
                    Menus.I.Title();
                    break;
                case "new":
                    G.NewGame();
                    FindFirstObjectByType<Menus>().SendMessage("Dev");
                    Hud.I.ShowHud(true);
                    break;
                case "go":
                {
                    var p = G.W.OnGround(F(1), F(2));
                    if (a.Length > 5) p.y = F(5);
                    G.Player.Place(p, F(3));
                    G.Player.LookAt(G.Player.cam.transform.position + Quaternion.Euler(F(4), F(3), 0) * Vector3.forward);
                    break;
                }
                case "fly":
                {
                    G.Player.Frozen = true;
                    G.Player.enabled = false;
                    G.Player.cam.transform.SetPositionAndRotation(new Vector3(F(1), F(2), F(3)),
                                                                  Quaternion.Euler(F(5), F(4), 0));
                    break;
                }
                case "save":
                    Game.NoSave = false;
                    G.Save();
                    break;
                case "load":
                    G.Continue();
                    break;
                case "move":
                    In.Bot.move = new Vector2(F(1), F(2));
                    break;
                case "hud":
                    Hud.I.ShowHud(a[1] == "1");
                    break;
                case "spot": // x y z distance height fov [yaw]: look at something from the clearest side
                    Spot(new Vector3(F(1), F(2), F(3)), F(4), F(5), F(6), a.Length > 7 ? F(7) : -1);
                    break;
                case "plan": // x z height half-size: a map view from straight above
                    Spot(new Vector3(F(1), F(3), F(2)), 0, 0, 60, 0);
                    G.Player.cam.orthographic = true;
                    G.Player.cam.orthographicSize = F(4);
                    G.Player.cam.transform.rotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "walk":
                    G.Player.enabled = true;
                    G.Player.Frozen = false;
                    break;
                case "coins":
                    G.Coins += F(1);
                    G.Dirty();
                    break;
                case "keys":
                    for (int z = 0, n = (int)F(1); z < 5 && n > 0; z++)
                        if (!G.IsOpen(z) && !G.HasKey(z))
                        {
                            G.GiveKey(z);
                            n--;
                        }
                    G.Dirty();
                    break;
                case "souls":
                    G.Souls += (int)F(1);
                    G.Dirty();
                    break;
                case "mand":
                    G.Mandrakes += (int)F(1);
                    G.Dirty();
                    break;
                case "tool":
                    G.GiveTool(a[1]);
                    break;
                case "equip":
                    G.Player.Equip(G.Tools.IndexOf(a[1]));
                    break;
                case "lv":
                    G.Level[a[1]] = (int)F(2);
                    G.Dirty();
                    break;
                case "maxall":
                    foreach (var u in Upgrades.ById.Values) G.Level[u.id] = u.Max;
                    G.Dirty();
                    break;
                case "fire":
                    In.Bot.fire = In.Bot.fireDown = a[1] == "1";
                    break;
                case "use":
                    In.Bot.useDown = a[1] == "1";
                    break;
                case "menu":
                    Menus.I.OpenMenu(a[1]);
                    break;
                case "tap": // class, and which one
                    ((Action)Hud.I.Root.Query(null, a[1]).ToList()[(int)F(2)].userData)();
                    break;
                case "scroll":
                    Hud.I.Root.Q("menu").Q<ScrollView>().scrollOffset = new Vector2(0, F(1));
                    break;
                case "music":
                    Debug.Log($"BEETS music zone={G.Zone} {Sfx.Playing}");
                    break;
                case "probe": // log where the parts of the book are for the next few frames
                    StartCoroutine(Probe((int)F(1), a.Length > 2 ? a[2] : ""));
                    break;
                case "close":
                    Menus.I.CloseMenu();
                    break;
                case "pause":
                    Menus.I.Pause();
                    break;
                case "tips":
                    Tips.Force = a[1] == "1";
                    break;
                case "boom":
                    G.Beets.Explode(G.Player.GroundAim(40), F(1));
                    break;
                case "robots":
                    foreach (var r in Robot.All)
                        if (!r.Fixed)
                        {
                            G.Coins += r.cost;
                            r.Use();
                        }
                    break;
                case "grow": // x z speed radius
                    StartCoroutine(Film.Grow(G.W.OnGround(F(1), F(2)), F(3), F(4)));
                    break;
                case "only":
                    only = Film.Only(G.W.OnGround(F(1), F(2)), F(3));
                    if (a.Length > 4) G.Beets.Resize(only, 0);
                    break;
                case "burst": // x z speed radius height
                    StartCoroutine(Film.Burst(G.W.OnGround(F(1), F(2)), F(3), F(4), F(5)));
                    break;
                case "rain": // x z radius number height seconds
                    StartCoroutine(Film.Rain(G.W.OnGround(F(1), F(2)), F(3), (int)F(4), F(5), F(6)));
                    break;
                case "march": // x z dx dz columns rows gap speed [air]
                    StartCoroutine(Film.March(G.W.OnGround(F(1), F(2)), new Vector3(F(3), 0, F(4)).normalized, (int)F(5), (int)F(6), F(7), F(8), a.Length > 9));
                    break;
                case "bare": // x z radius: no beets here
                    Film.Bare(G.W.OnGround(F(1), F(2)), F(3));
                    break;
                case "clear":
                    Film.Clear();
                    break;
                case "mandrake": // x z
                    Mandrake.Spawn(G.W.OnGround(F(1), F(2)));
                    break;
                case "boombeet":
                    BoomBeet.Spawn(G.W.OnGround(F(1), F(2)));
                    break;
                case "gag": // x z, facing x z
                    StartCoroutine(Film.Gag(G.W.OnGround(F(1), F(2)), G.W.OnGround(F(3), F(4))));
                    break;
                case "act": // use the nearest thing of a kind: class x z
                    FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(i => i.GetType().Name == a[1])
                        .OrderBy(i => new Vector2(i.transform.position.x - F(2), i.transform.position.z - F(3)).magnitude).First().Use();
                    break;
                case "scene": // a scripted moment: portal or gate
                    if (a[1] == "portal")
                        Cine.Play(FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => !p.back).Opening());
                    else
                        Cine.Play(FindFirstObjectByType<GreatGate>().Opening());
                    break;
                case "ability":
                    foreach (var g in Upgrades.Groups) G.Flags.Add("ability_" + g.id);
                    break;
                case "sprout":
                    StartCoroutine(Film.Sprout(only, F(1)));
                    break;
                case "pluck":
                    G.Beets.Loosen(only, new Vector3(0, F(1), 0));
                    break;
                case "shake":
                    Film.Shake(F(1));
                    break;
                case "air": // x z dx dz
                    Airstrike.Call(G.W.OnGround(F(1), F(2)), new Vector3(F(3), 0, F(4)));
                    break;
                case "blast": // x z radius
                    G.Beets.Explode(G.W.OnGround(F(1), F(2)), F(3));
                    Fx.Boom(G.W.OnGround(F(1), F(2)), F(3), new Color(1, .5f, .2f));
                    break;
                case "time":
                    Time.timeScale = F(1);
                    break;
                case "look":
                    G.Player.LookAt(new Vector3(F(1), F(2), F(3)));
                    break;
                case "spin":
                    In.Bot.look = new Vector2(F(1), F(2));
                    break;
                case "run":
                    In.Bot.sprint = a[1] == "1";
                    break;
                case "jump":
                    In.Bot.jump = a[1] == "1";
                    break;
                case "ending":
                    Ending.Play();
                    break;
                case "flag":
                    G.Flags.Add(a[1]);
                    foreach (var i in FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        i.Refresh();
                    break;
                case "spawn":
                    if (a[1] == "mandrake")
                        Mandrake.Spawn(G.Player.GroundAim(8));
                    else if (a[1] == "boom")
                        BoomBeet.Spawn(G.Player.GroundAim(8));
                    else
                        Crate.Spawn(G.Player.GroundAim(6) + Vector3.up, new int[G.Bag.Length]);
                    break;
                case "quality":
                    Settings.Quality((int)F(1));
                    QualitySettings.vSyncCount = 0;
                    break;
                case "nosave":
                    Game.NoSave = a[1] == "1";
                    break;
                case "resume":
                    Menus.I.SendMessage("Resume");
                    break;
                case "settings":
                    Menus.I.SendMessage("OpenSettings");
                    break;
                case "log":
                    Debug.Log(
                        $"BEETS t={Time.time:0.0} hot={G.Beets.Hot} aimAt={G.Player.GroundAim(3.6f)} fire={In.Fire} frozen={G.Player.Frozen} planted={G.Beets.State.Count(b => b == BeetState.Planted)} loose={G.Beets.State.Count(b => b != BeetState.Planted && b != BeetState.Gone)} bag={G.BagCount} robots={Robot.All.Count(r => r.Fixed)} crates={Crate.All.Count} inCrates={Crate.All.Sum(c => c.Count)} mandrakes={FindObjectsByType<Mandrake>(FindObjectsSortMode.None).Length} tools={string.Join("+", G.Tools)} levels={G.Level.Values.Sum()} souls={G.Souls} flags={G.Flags.Count}");
                    Debug.Log(
                        $"BEETS aim={G.Player.Aim} prompt={(G.Player.Aim ? G.Player.Aim.Prompt : "")} pos={G.Player.transform.position} field={G.Field} zone={G.Zone} coins={G.Coins} drawn={G.Beets.Drawn}");
                    break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("BEETS cmd " + raw + ": " + e);
            }
        }

        /// <summary>One command per line: "go x z yaw pitch [y]", "wait s", "shot name", "cmd text".</summary>
        IEnumerator Shots(string[] lines)
        {
            for (int at = 0; at < lines.Length; at++)
            {
                var a = lines[at].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (a.Length == 0 || a[0].StartsWith("#")) continue;
                float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                Do(lines[at]);
                if (a[0] == "film")
                {
                    var clip = new System.Collections.Generic.List<string[]>();
                    while (lines[++at].Trim() != "end")
                        clip.Add(lines[at].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).DefaultIfEmpty("").ToArray());
                    yield return (GetComponent<Film>() ?? gameObject.AddComponent<Film>()).Run(this, a, clip, outDir);
                }
                if (a[0] == "press")
                    foreach (var b in a.Skip(1))
                    {
                        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState((GamepadButton)Enum.Parse(typeof(GamepadButton), b)));
                        yield return null;
                        yield return null;
                        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState());
                        yield return new WaitForSecondsRealtime(.12f);
                    }
                if (a[0] == "wait") yield return new WaitForSecondsRealtime(F(1));
                if (a[0] == "shot")
                {
                    yield return Frames(3);
                    Snap(a[1]);
                }
                if (a[0] == "fps")
                {
                    render = 9999;
                    int f0 = Time.frameCount;
                    float t0 = Time.realtimeSinceStartup;
                    yield return new WaitForSecondsRealtime(2);
                    Debug.Log($"BEETS fps {a[1]} {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0}");
                    render = 0;
                }
                if (a[0] == "prof") yield return Profile(a[1], a.Length > 2 ? F(2) : 2f);
                if (a[0] == "spike") yield return Spike(a[1], string.Join(" ", a.Skip(2)));
            }
        }

        IEnumerator Profile(string tag, float sec)
        {
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var shadows = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            render = 9999;
            yield return null;
            var dts = new System.Collections.Generic.List<float>(512);
            long sumD = 0, sumS = 0, sumT = 0, sumSh = 0, sumGc = 0;
            float t0 = Time.realtimeSinceStartup, prev = t0;
            while (Time.realtimeSinceStartup - t0 < sec)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                dts.Add((now - prev) * 1000f);
                prev = now;
                sumD += draws.LastValue;
                sumS += setpass.LastValue;
                sumT += tris.LastValue;
                sumSh += shadows.LastValue;
                sumGc += gc.LastValue;
            }
            render = 0;
            int n = Mathf.Max(1, dts.Count);
            dts.Sort();
            float avgMs = dts.Sum() / n, p95 = dts[Mathf.Min(n - 1, (int)(n * .95f))], maxMs = dts[n - 1];
            Debug.Log(
                $"BEETS prof {tag} fps={1000f / Mathf.Max(avgMs, .01f):0.0} ms={avgMs:0.00} p95={p95:0.00} max={maxMs:0.00} " +
                $"draws={sumD / n} setpass={sumS / n} tris={sumT / n / 1000}k shadows={sumSh / n} gc={sumGc / n / 1024f:0.1}KB drawn={G.Beets.Drawn}");
        }

        IEnumerator Spike(string tag, string cmd)
        {
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            render = 30;
            yield return null;
            float t0 = Time.realtimeSinceStartup;
            Do(cmd);
            float cmdMs = (Time.realtimeSinceStartup - t0) * 1000f;
            var ms = new float[15];
            var ds = new long[15];
            long peakD = 0, totalGc = 0;
            float prev = t0;
            for (int i = 0; i < ms.Length; i++)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                ms[i] = (now - prev) * 1000f;
                prev = now;
                ds[i] = draws.LastValue;
                if (draws.LastValue > peakD) peakD = draws.LastValue;
                totalGc += gc.LastValue;
            }
            render = 0;
            Debug.Log(
                $"BEETS spike {tag} cmd={cmdMs:0.0}ms peak={ms.Max():0.0}ms f0..5=[{ms[0]:0.0},{ms[1]:0.0},{ms[2]:0.0},{ms[3]:0.0},{ms[4]:0.0},{ms[5]:0.0}] " +
                $"d0..5=[{ds[0]},{ds[1]},{ds[2]},{ds[3]},{ds[4]},{ds[5]}] peakDraws={peakD} gc15f={totalGc / 1024f:0.0}KB");
        }
    }
}
