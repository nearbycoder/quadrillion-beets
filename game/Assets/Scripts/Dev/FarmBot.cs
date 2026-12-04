using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Beets
{
    /// <summary>
    /// Plays the game through the normal controls at high speed and logs when it reaches each
    /// milestone. Used to check that the game can be finished and how long it takes.
    /// </summary>
    public class FarmBot : MonoBehaviour
    {
        Game G;
        Player P;
        BeetWorld B;
        In.BotInput I;
        public bool Done;
        float limit, real0;
        int f0, lastI, tries;
        readonly HashSet<string> said = new HashSet<string>();
        readonly List<int> tmp = new List<int>();
        float lastLog;
        string Clock => $"{(int)G.PlayTime / 60:00}:{(int)G.PlayTime % 60:00}";
        void Say(string s)
        {
            if (said.Add(s)) Debug.Log($"BEETS [{Clock}] {s}  (coins {G.Coins:0}, sold {G.TotalSold})");
        }

        public IEnumerator Run(float minutes)
        {
            G = Game.I;
            P = G.Player;
            B = G.Beets;
            I = In.Bot;
            limit = minutes * 60;
            G.NewGame();
            Menus.I.SendMessage("Dev");
            Hud.I.ShowHud(true);
            Time.captureDeltaTime = 1 / 30f;
            real0 = Time.realtimeSinceStartup;
            f0 = Time.frameCount;
            yield return null;
            G.FieldDone += f => Say($"cleared {WorldData.ZoneName(G.W.Meta.fields[f].zone)} {G.W.Meta.fields[f].num}");
            while (G.PlayTime < limit && !G.Finished)
            {
                yield return Errands();
                if (G.Finished) break;
                yield return Harvest();
                yield return Sell();
                Shop();
                if (G.PlayTime - lastLog > 300)
                {
                    lastLog = G.PlayTime;
                    Debug.Log(
                        $"BEETS [{Clock}] ... coins {G.Coins:0} sold {G.TotalSold} fps {(Time.frameCount - f0) / (Time.realtimeSinceStartup - real0):0} zone {Zone} bag {G.Capacity} tools {G.Tools.Count} robots {Robot.All.Count(r => r.Fixed)} crates {Crate.All.Count} mand {G.Mandrakes} step {G.Step}");
                }
            }
            Say(G.Finished ? "FINISHED THE GAME" : "time limit");
            Debug.Log("BEETS levels " + string.Join(" ", G.Level.Select(l => l.Key + l.Value)));
            Done = true;
        }

        /// <summary>With "-full", every field has to be cleared before the bot goes to the Great Gate.</summary>
        readonly bool full = System.Environment.GetCommandLineArgs().Contains("-full");
        bool Open(int z) =>
            z == 0 || z < 5 && G.Flags.Contains(FindObjectsByType<Gate>(FindObjectsSortMode.None).First(g => g.zone == z).uid) ||
            z == 5 && Open(3) || z == 6 && G.Step >= 11;
        int Left(int z)
        {
            int n = 0;
            for (int i = 0; i < G.W.Meta.fields.Length; i++)
                if (G.W.Meta.fields[i].zone == z) n += G.W.Meta.fields[i].count - B.Sold[i];
            return n;
        }
        int Zone
        {
            get {
                if (P.transform.position.x > 170 && Left(6) > 0) return 6;
                foreach (int z in new[] { 0, 1, 2, 3, 4, 5, 6 })
                    if (Open(z) && Left(z) > 0) return z;
                return 0;
            }
        }

        // ---- moving about ----------------------------------------------------------------
        IEnumerator GoTo(Vector3 to, float reach)
        {
            float t = 0, stuck = 0;
            Vector3 last = P.transform.position;
            List<Vector3> path = null;
            int re = 0;
            while (t < 120)
            {
                Vector3 p = P.transform.position, d = to - p;
                d.y = 0;
                if (d.magnitude < reach) break;
                if (path == null)
                {
                    Nav.SearchesLeft = 9;
                    path = Nav.Path(p, to, out _, 200000);
                    if (path == null)
                    {
                        Say($"NO PATH {p:0} -> {to:0}");
                        P.Place(G.W.OnGround(to.x, to.z) + Vector3.up * .2f, 0);
                        break;
                    }
                }
                while (path.Count > 1 && Flat(path[0] - p) < .7f) path.RemoveAt(0);
                P.LookAt(new Vector3(path[0].x, P.cam.transform.position.y, path[0].z));
                I.move = Vector2.up;
                I.sprint = true;
                I.jump = stuck > .5f;
                yield return null;
                t += Time.deltaTime;
                stuck += Time.deltaTime;
                if (Flat(P.transform.position - last) > .5f)
                {
                    last = P.transform.position;
                    stuck = 0;
                }
                else if (stuck > 1.6f)
                {
                    path = null;
                    stuck = 0;
                    if (++re > 3)
                    {
                        Debug.Log($"BEETS [{Clock}] STUCK at {p:0.0} going to {to:0.0}");
                        P.Place(G.W.OnGround(to.x, to.z) + Vector3.up * .2f, 0);
                        break;
                    }
                    I.move = new Vector2(Random.Range(-1f, 1f), -1);
                    yield return new WaitForSeconds(.5f);
                }
            }
            I.move = Vector2.zero;
            I.jump = false;
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        IEnumerator Use(Interactable i, float reach = 1.9f)
        {
            Vector3 at = i.transform.position;
            if (i is Gate) at += i.transform.forward * 2.6f;
            yield return GoTo(at + i.transform.forward * .3f, i is Gate ? 1 : reach);
            for (int k = 0; k < 6; k++)
            {
                var c = i.GetComponentInChildren<Collider>();
                P.LookAt(k % 2 == 0 && c ? c.bounds.center : i.transform.position + Vector3.up * (.3f + k * .2f));
                yield return null;
                yield return null;
                if (P.Aim == i)
                {
                    I.useDown = true;
                    yield return null;
                    I.useDown = false;
                    yield return null;
                    while (Cine.Playing) yield return null;
                    yield break;
                }
                Vector3 to = i.transform.position - P.transform.position;
                if (Flat(to) > 1.3f)
                {
                    P.LookAt(i.transform.position);
                    I.move = Vector2.up;
                    yield return new WaitForSeconds(.12f);
                    I.move = Vector2.zero;
                }
            }
            Say($"CAN'T AIM at {i.GetType().Name} {i.uid} aim={P.Aim} dist={Flat(i.transform.position - P.transform.position):0.0}");
            i.Use();
            yield return null;
            while (Cine.Playing) yield return null;
        }

        // ---- errands: keys, gates, tools, stones, robots -------------------------------------------
        IEnumerator Errands()
        {
            foreach (var m in FindObjectsByType<Mandrake>(FindObjectsSortMode.None))
            {
                float t = 0;
                while (m && t < 40)
                {
                    if (!Nav.Line(P.transform.position, m.transform.position))
                    {
                        yield return GoTo(m.transform.position, 4);
                        t += 1;
                        if (!m) break;
                    }
                    P.LookAt(m.transform.position + Vector3.up * .6f);
                    I.move = Vector2.up;
                    I.sprint = true;
                    if (P.Aim == m)
                    {
                        I.useDown = true;
                        yield return null;
                        I.useDown = false;
                        Say("caught mandrake " + G.Mandrakes);
                    }
                    yield return null;
                    t += Time.deltaTime;
                }
                I.move = Vector2.zero;
                if (m)
                    Say($"mandrake got away at {m.transform.position:0} me {P.transform.position:0} blocked {G.W.Blocked(m.transform.position.x, m.transform.position.z)}");
            }
            foreach (var k in FindObjectsByType<KeyPedestal>(FindObjectsSortMode.None))
                if (!G.Flags.Contains(k.uid) &&
                    (k.field < 0 ? Open(0) && G.Flags.Any(f => f.StartsWith("gate")) : G.FieldIsDone(k.field)))
                {
                    yield return new WaitForSeconds(.3f);
                    yield return Use(k);
                    Say($"took reward of field {k.field}, keys {G.Keys}");
                }
            if (G.Keys > 0)
                foreach (int z in new[] { 0, 1, 2, 3, 4 })
                {
                    var g = FindObjectsByType<Gate>(FindObjectsSortMode.None).First(q => q.zone == z);
                    if (!G.Flags.Contains(g.uid) && G.HasKey(z))
                    {
                        yield return Use(g, 2.6f);
                        yield return new WaitForSeconds(1.5f);
                        Say("opened gate to " + WorldData.ZoneName(z));
                    }
                }
            if (!G.Flags.Any(f => f.StartsWith("gate"))) yield break;
            foreach (var s in FindObjectsByType<ToolShop>(FindObjectsSortMode.None))
                if (!G.Tools.Contains(s.tool) && s.price > 0 && s.tool != "Rake" && s.tool != "Beacon" &&
                    G.Coins > s.price * 1.1f)
                {
                    yield return Use(s, 2.2f);
                    Say("bought " + s.tool);
                }
            if (Zone != 5 && Zone != 6)
                foreach (var s in FindObjectsByType<StandingStone>(FindObjectsSortMode.None))
                    while (G.Mandrakes > 0 && !s.Lit)
                    {
                        yield return Use(s, 2.2f);
                        Say("woke stone, souls " + G.Souls);
                    }
            if (G.Step == 10)
            {
                yield return Use(FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => !p.back), 5);
                yield return Settle();
                Say("went through the portal to " + P.transform.position);
            }
            if (G.Step == 11 && (!full || Enumerable.Range(0, 7).All(z => Left(z) == 0)))
                foreach (var s in FindObjectsByType<SoulPylon>(FindObjectsSortMode.None))
                    if (G.Mandrakes > 0 && !G.Flags.Contains("pylon" + s.id))
                    {
                        yield return Use(s, 2.2f);
                        Say("lit pylon " + s.id);
                    }
            if (G.Step == 12)
            {
                yield return new WaitForSeconds(8);
                yield return Use(FindFirstObjectByType<Juice>(), 1.8f);
                yield return new WaitForSeconds(2);
            }
            foreach (var r in Robot.All.ToArray())
                if (!r.Fixed && r.cost < G.Coins * .6f &&
                    G.W.Meta.fields.Any(
                        f => f.zone == Zone &&
                             (new Vector2(f.x, f.z) - new Vector2(r.transform.position.x, r.transform.position.z)).magnitude <
                                 60) &&
                    Nav.Path(P.transform.position, r.transform.position, out _, 200000) != null &&
                    (Zone == 5) == (r.transform.position.y < -15) && (Zone == 6) == (r.transform.position.x > 170))
                {
                    if (r.transform.position.y > -15 &&
                        Nav.Path(P.transform.position, r.transform.position, out _, 200000) == null)
                        continue;
                    yield return Use(r);
                    Say("fixed " + r.name);
                }
        }
        void Shop()
        {
            for (int n = 0; n < 40; n++)
            {
                var u = Upgrades.Groups
                            .Where(g => g.tab == "Player" && g.id != "Fount" || g.tab == "Tools" && G.Tools.Contains(g.id) ||
                                        g.tab == "Robots" && Robot.All.Any(r => r.Fixed && r.type.ToString() == g.id))
                            .SelectMany(g => g.ups)
                            .Where(q => !G.Maxed(q) && q.id != "vision" && q.id != "jump")
                            .OrderBy(q => G.Cost(q) * (q.id == "bag" || q.id == "price" ? .45f : 1))
                            .FirstOrDefault();
                float next = G.Tools.Contains("Vacuum")      ? G.Tools.Contains("Launcher") ? 1e9f : 1600
                             : G.Tools.Contains("Pitchfork") ? 600
                                                             : 1e9f;
                if (u != null && next < 1e8f && G.Cost(u) > next * .14f) break;
                if (u == null || G.Cost(u) > G.Coins * (G.Tools.Count < 2 && G.TotalSold > 120 ? .4f : .75f)) break;
                G.Buy(u);
            }
            foreach (var g in Upgrades.Groups)
                if (g.ability != null && !G.Ability(g.id) && G.Maxed(g) && G.Souls >= g.souls)
                {
                    G.BuyAbility(g);
                    Say("ability " + g.ability);
                }
        }

        // ---- harvesting ------------------------------------------------------------------------------
        /// <summary>Screen fades run in real time, so wait for the player to be able to move again.</summary>
        IEnumerator Settle()
        {
            yield return new WaitForSeconds(.5f);
            while (P.Frozen) yield return null;
            yield return new WaitForSeconds(.5f);
        }

        int idles;
        IEnumerator Harvest()
        {
            int z = Zone;
            bool island = P.transform.position.x > 170;
            if ((z == 6) != island && P.transform.position.y > -15)
            {
                yield return Use(FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => p.back == island), 5);
                yield return Settle();
                Say($"took the portal {(island ? "home" : "to the far island")}, now at {P.transform.position:0}");
            }
            if (z == 5 && P.transform.position.y > -15)
            {
                Say("heading to the cave");
                yield return Use(FindObjectsByType<Elevator>(FindObjectsSortMode.None).First(e => e.to == "cave"), 2.5f);
                yield return Settle();
                Say("in the cave at " + P.transform.position);
            }
            if (z != 5 && P.transform.position.y < -15)
            {
                yield return Use(FindObjectsByType<Elevator>(FindObjectsSortMode.None).First(e => e.to != "cave"), 2.5f);
                yield return Settle();
            }
            bool idle = B.FindFar(P.transform.position, 150, BeetWorld.AnyLoose | BeetWorld.OnlyPlanted, z) < 0;
            bool hauler = Robot.All.Any(r => r.Fixed && r.type == RobotType.Hauler);
            if (idle || !hauler && Crate.All.Count > 2)
                foreach (var c in Crate.All.ToArray())
                {
                    if (!c || c.hauled || c.claimed || (c.transform.position - P.transform.position).magnitude > 160) continue;
                    P.Equip(0);
                    yield return Use(c);
                    if (P.Holding != c)
                    {
                        Say("could not lift crate " + c.Count);
                        continue;
                    }
                    yield return Use(SellChute.Nearest(P.transform.position, z), 2.1f);
                    if (P.Holding)
                    {
                        Say("CRATE SALE FAILED");
                        P.DropAll();
                    }
                    else
                        Say("sold a crate by hand");
                }
            if (idle && ++idles == 30)
            {
                Nav.SearchesLeft = 99;
                foreach (var r in Robot.All)
                    if (r.Fixed) Debug.Log("BEETS idle " + r);
                foreach (var c in Crate.All) Debug.Log($"BEETS idle crate {c.Count} at {c.transform.position:0.0} hauled {c.hauled} claimed {c.claimed}");
            }
            if (!idle) idles = 0;
            if (idle)
            {
                yield return new WaitForSeconds(3);
                yield break;
            }
            float t0 = G.PlayTime;
            bool vac = G.Tools.Contains("Vacuum"), fork = G.Tools.Contains("Pitchfork"), gun = G.Tools.Contains("Launcher");
            while (G.Room > 0 && G.PlayTime - t0 < 150)
            {
                int loose = B.Nearest(P.transform.position, fork || vac ? 14 : 5, BeetWorld.AnyLoose, z);
                B.Query(P.transform.position, 7, BeetWorld.AnyLoose, tmp);
                bool collect = loose >= 0 && (tmp.Count > (vac ? 40 : 12) || !fork);
                int i = collect ? loose : B.FindFar(P.transform.position, 120, BeetWorld.OnlyPlanted, z);
                if (i < 0) i = B.FindFar(P.transform.position, 120, BeetWorld.AnyLoose, z);
                if (i < 0) break;
                collect = B.State[i] != BeetState.Planted;
                if (i == lastI)
                    tries++;
                else
                {
                    lastI = i;
                    tries = 0;
                }
                string want = collect ? vac ? "Vacuum" : "Hand" : gun && tries < 3 ? "Launcher" : fork ? "Pitchfork" : "Hand";
                if (P.belt.Tool != want) P.Equip(G.Tools.IndexOf(want));
                yield return GoTo(B.Pos[i], want == "Launcher" ? 8 : want == "Pitchfork" ? 1.8f : 1.5f);
                Vector3 a = B.Pos[i];
                float t = 0;
                while (t < (want == "Vacuum"     ? 1.2f
                            : want == "Launcher" ? .5f
                                                 : 3) &&
                       G.Room > 0 && (want == "Vacuum" || B.State[i] == (collect ? B.State[i] : BeetState.Planted)) &&
                       B.State[i] != BeetState.Gone)
                {
                    if (collect)
                    {
                        if (B.IsHoming(i)) break;
                        a = B.Pos[i];
                    }
                    P.LookAt(a);
                    I.fire = I.fireDown = true;
                    yield return null;
                    t += Time.deltaTime;
                }
                I.fire = I.fireDown = false;
                if (t > 2.9f)
                    Say($"beet {i} ({B.State[i]}) would not come out with {want}: at {B.Pos[i]:0.0} me {P.transform.position:0.0} hot {B.Hot} aim {P.GroundAim(3.6f):0.0} blocked {G.W.Blocked(B.Pos[i].x, B.Pos[i].z)} grip {B.Grip01(i):0.0}");
            }
        }
        IEnumerator Sell()
        {
            if (G.BagCount == 0) yield break;
            var c = SellChute.Nearest(P.transform.position, Zone);
            yield return Use(c, 2.1f);
            if (G.BagCount > 0) Say("SALE FAILED at " + c.uid);
        }
    }
}
