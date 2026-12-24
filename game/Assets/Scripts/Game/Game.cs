using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Beets
{
    [Serializable]
    public class KV
    {
        public string k;
        public int v;
    }
    [Serializable]
    public class RobotSave
    {
        public string type, home;
        public Vector3 p;
        public bool prop;
    }
    [Serializable]
    public class CrateSave
    {
        public Vector3 p;
        public int[] n;
    }
    [Serializable]
    public class SaveData
    {
        public int version = 1; // 2: every key belongs to one gate
        public double coins;
        public int keys, mandrakes, souls, props, step, ngplus;
        public float time;
        public long total;
        public List<KV> ups = new List<KV>();
        public List<string> flags = new List<string>(), tools = new List<string>(), ach = new List<string>();
        public int[] sold, bag;
        public string beets;
        [NonSerialized] public byte[] plantStates;
        public List<RobotSave> robots = new List<RobotSave>();
        public List<CrateSave> crates = new List<CrateSave>();
        public List<Vector3> mandrakeAt = new List<Vector3>();
        public Vector3 pos;
        public float yaw;
        public bool finished;
    }

    /// <summary>Economy, progression and save state. Everything else asks this class.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public double Coins;
        public int Mandrakes, Souls, Propellers, Step, NgPlus;
        public long TotalSold;
        public float PlayTime;
        public bool Finished;
        public readonly Dictionary<string, int> Level = new Dictionary<string, int>();
        public readonly HashSet<string> Flags = new HashSet<string>(), Ach = new HashSet<string>();
        public readonly List<string> Tools = new List<string> { "Hand" };
        public int[] Bag;
        public int BagCount;
        public WorldData W;
        public BeetWorld Beets;
        public GrassField Grass;
        public Player Player;
        public bool Paused, InMenu = true;
        public readonly Dictionary<string, float> Buffs = new Dictionary<string, float>();
        public event Action Changed;
        public event Action<int> FieldDone;
        public static string SaveDir;
        /// <summary>Three farms can be kept side by side.</summary>
        public const int Slots = 3;
        public static int Slot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("slot", 0), 0, Slots - 1);
            set => PlayerPrefs.SetInt("slot", value);
        }
        public static string PathOf(int slot) => Path.Combine(SaveDir ?? Application.persistentDataPath,
                                                       slot == 0 ? "save.json" : $"save{slot + 1}.json");
        public string SavePath => PathOf(SaveDir != null ? 0 : Slot);
        public static bool NoSave;
        float autosave = 15;
        bool[] done;
        bool[] mandrakeOut;
        readonly bool[] zoneDone = new bool[8];
        readonly List<string> buffKeys = new List<string>(4);
        static readonly string[] zoneAch = { "garden", "meadow", "maze", "terraces", "bluffs", "cave", "gate", "secret" };
        readonly object saveLock = new object();
        Task pendingSave;
        Camera mainCam;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            if (Settings.Phone) gameObject.AddComponent<Pace>();
#if ENABLE_WINMD_SUPPORT && !UNITY_EDITOR
            // On an Xbox, B also means Back, and an app that does not answer Back is closed.
            UnityEngine.WSA.Application.InvokeOnUIThread(
                () => Windows.UI.Core.SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) => e.Handled = true, false);
#endif
            W = WorldData.Load();
            Bag = new int[W.Meta.fields.Length];
            done = new bool[Bag.Length];
            mandrakeOut = new bool[Bag.Length];
            SceneryBatch.Build();
            Beets = FindFirstObjectByType<BeetWorld>();
            Beets.Init(W);
            Grass = FindFirstObjectByType<GrassField>();
            Grass.Init(W);
            Player = FindFirstObjectByType<Player>();
            gates = FindObjectsByType<Gate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            plinths = FindObjectsByType<KeyPedestal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            stones = FindObjectsByType<StandingStone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            pylons = FindObjectsByType<SoulPylon>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            portals = FindObjectsByType<Portal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            RecomputeZones();
        }
        Gate[] gates;
        KeyPedestal[] plinths;
        StandingStone[] stones;
        SoulPylon[] pylons;
        Portal[] portals;

        // ---- keys ------------------------------------------------------------------------------
        /// <summary>The order the areas open in. Each key is earned in the area before its gate.</summary>
        static readonly int[] chain = { 0, 1, 2, 3, 4 };
        static readonly string[] keyNames = { "Garden key", "Meadow key", "Maze key", "Terrace key", "Bluffs key" };
        public static string KeyName(int zone) => keyNames[Mathf.Clamp(zone, 0, 4)];
        public bool HasKey(int zone) => Flags.Contains("holdkey" + zone);
        public int Keys => Flags.Count(f => f.StartsWith("holdkey"));
        public void GiveKey(int zone) => Flags.Add("holdkey" + zone);
        public void UseKey(int zone) => Flags.Remove("holdkey" + zone);
        public Gate GateTo(int zone) => Array.Find(gates, g => g.zone == zone);
        public bool IsOpen(int zone) => zone > 4 || GateTo(zone).Flag;
        KeyPedestal PlinthFor(int zone) => Array.Find(plinths, k => k.IsKey && k.gate == zone);
        /// <summary>One line saying where the key to a gate is.</summary>
        public string KeyHint(int zone)
        {
            if (HasKey(zone)) return "You have the " + KeyName(zone);
            var k = PlinthFor(zone);
            if (k.field < 0) return $"The {KeyName(zone)} is in the barn";
            var f = W.Meta.fields[k.field];
            return k.Ready ? $"The {KeyName(zone)} is waiting on its pedestal in {WorldData.ZoneName(f.zone)}"
                           : $"Sell all of {WorldData.ZoneName(f.zone)} {f.num} to earn the {KeyName(zone)}";
        }
        public void GateOpened(int zone)
        {
            Advance(zone == 0 ? 6 : 8);
            Dirty();
            Save();
        }

        // ---- stats -------------------------------------------------------------------------
        public int Lv(string id) => Level.TryGetValue(id, out int v) ? v : 0;
        public float Stat(string id)
        {
            var u = Upgrades.ById[id];
            return u.v[Mathf.Min(Lv(id), u.v.Length - 1)];
        }
        public int Count(string id) => Mathf.RoundToInt(Stat(id));
        public bool Ability(string g) => Flags.Contains("ability_" + g);
        public float Cost(Upgrade u) => u.cost[Mathf.Min(Lv(u.id), u.Max - 1)];
        public bool Maxed(Upgrade u) => Lv(u.id) >= u.Max;
        public bool Maxed(Group g) => g.ups.All(Maxed);
        public bool Buy(Upgrade u)
        {
            if (Maxed(u) || Coins < Cost(u))
            {
                Sfx.Play("deny");
                return false;
            }
            Coins -= Cost(u);
            Level[u.id] = Lv(u.id) + 1;
            Sfx.Play("upgrade");
            if (Step == 2) Advance(3);
            if (Upgrades.Tab("Robots").All(Maxed)) Achieve("maxbots");
            if (Upgrades.Tab("Player").All(Maxed)) Achieve("maxall");
            Dirty();
            return true;
        }
        public bool BuyAbility(Group g)
        {
            if (Ability(g.id) || !Maxed(g) || Souls < g.souls)
            {
                Sfx.Play("deny");
                return false;
            }
            Souls -= g.souls;
            Flags.Add("ability_" + g.id);
            Sfx.Play("stone");
            Hud.I.Toast(g.ability + " unlocked!");
            Dirty();
            return true;
        }
        public bool Pay(float c)
        {
            if (Coins < c)
            {
                Sfx.Play("deny");
                Hud.I.Toast("Not enough coins");
                return false;
            }
            Coins -= c;
            Sfx.Play("buy");
            Dirty();
            return true;
        }
        public void Earn(double c, bool show = true)
        {
            Coins += c;
            if (show) Hud.I.Gain(c);
            Dirty();
        }
        public void Dirty() => Changed?.Invoke();

        /// <summary>Field bonuses are local until the whole zone is cleared, then they follow you everywhere.</summary>
        public float Bonus(string type, int zone = -2)
        {
            if (zone == -2) zone = Zone;
            float b = 0;
            for (int i = 0; i < done.Length; i++)
            {
                if (!done[i]) continue;
                var f = W.Meta.fields[i];
                if (f.zone != zone && !ZoneDone(f.zone)) continue;
                if (f.reward == type) b += type == "income" ? .03f : .06f;
                if (type == "income" && f.reward == "bigincome") b += .15f;
            }
            if (Buffs.ContainsKey(type)) b += type == "income" ? .2f : .4f;
            return 1 + b;
        }
        public float Price => Stat("price") * Bonus("income") * (1 + NgPlus * .25f);
        public bool FieldIsDone(int f) => done[f];
        public bool ZoneDone(int z) => z >= 0 && z < zoneDone.Length && zoneDone[z];
        void RecomputeZones()
        {
            for (int z = 0; z < zoneDone.Length; z++) zoneDone[z] = true;
            var fields = W.Meta.fields;
            for (int i = 0; i < done.Length; i++)
                if (!done[i])
                {
                    int z = fields[i].zone;
                    if (z >= 0 && z < zoneDone.Length) zoneDone[z] = false;
                }
        }

        // ---- where am I -----------------------------------------------------------------------
        public int Zone { get; private set; } = -1;
        public int Field { get; private set; } = -1;
        float locT;
        void Locate()
        {
            if ((locT -= Time.deltaTime) > 0) return;
            locT = .25f;
            Vector3 p = Player.transform.position;
            int i = Beets.Nearest(p, 7, ~0);
            if (i >= 0)
                Field = Beets.Field[i];
            else
            {
                float bd = 1e9f;
                int bf = -1;
                for (int f = 0; f < W.Meta.fields.Length; f++)
                {
                    var m = W.Meta.fields[f];
                    float d = Vector2.Distance(new Vector2(m.x, m.z), new Vector2(p.x, p.z)), r = Mathf.Sqrt(m.count * .085f) + 7;
                    if (d < r && d < bd)
                    {
                        bd = d;
                        bf = f;
                    }
                }
                Field = bf;
            }
            int z = Field >= 0 ? W.Meta.fields[Field].zone : HubZone(p);
            if (z != Zone)
            {
                Zone = z;
                if (z >= 0 && Flags.Add("seen" + z)) Hud.I.Title(WorldData.ZoneName(z));
            }
            if (Zone == 2 && (p - new Vector3(66, p.y, 53)).sqrMagnitude < 30) Achieve("center");
        }
        static readonly float[] sec = { 150, 73, -3, -88, -160 };
        int HubZone(Vector3 p)
        {
            if (p.y < -15) return 5;
            if (p.x > 175) return 6;
            float r = new Vector2(p.x, p.z).magnitude;
            if (r < 37) return -1;
            float a = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
            if (a > 73 && a < 150) return 1;
            if (a > -3 && a <= 73) return 2;
            if (a > -88 && a <= -3) return 4;
            if (a > -160 && a <= -88) return 3;
            return 0;
        }

        // ---- bag and selling ---------------------------------------------------------------------
        public int Capacity => Count("bag");
        public int Room => Capacity - BagCount;
        public bool Take(int beet, Transform into)
        {
            if (Room <= 0)
            {
                BagFull();
                if (Room <= 0) return false;
            }
            if (Beets.IsHoming(beet)) return false;
            Bag[Beets.Field[beet]]++;
            BagCount++;
            Beets.Home(beet, into);
            Achieve("first");
            if (Step == 0 && BagCount + TotalSold >= 5) Advance(1);
            Dirty();
            return true;
        }
        float fullT;
        public void BagFull()
        {
            if (Ability("Body") && BagCount >= 50)
            {
                var n = (int[])Bag.Clone();
                Array.Clear(Bag, 0, Bag.Length);
                BagCount = 0;
                Crate.Spawn(Player.transform.position - Player.transform.forward * 1.1f + Vector3.up * .8f, n);
                Sfx.Play("box");
                Dirty();
                return;
            }
            if (Time.time > fullT)
            {
                fullT = Time.time + 1.5f;
                Hud.I.Toast("Your bag is full");
                Sfx.Play("deny", .4f);
            }
        }
        public double Sell(int[] n, Vector3 at)
        {
            int c = 0;
            for (int i = 0; i < n.Length; i++)
                if (n[i] > 0)
                {
                    c += n[i];
                    Beets.Sold[i] += n[i];
                }
            if (c == 0) return 0;
            double v = c * Price;
            TotalSold += c;
            Earn(v);
            Sfx.Play("sell", .9f, at);
            Fx.Coins(at, Mathf.Clamp(c / 6, 3, 26));
            if (Step == 1) Advance(2);
            for (int i = 0; i < n.Length; i++)
                if (n[i] > 0 && !done[i] && Beets.Sold[i] >= W.Meta.fields[i].count) Complete(i);
            Dirty();
            return v;
        }
        public void SellBag(Vector3 at)
        {
            if (BagCount == 0)
            {
                Hud.I.Toast("Nothing to sell yet");
                Sfx.Play("deny", .5f);
                return;
            }
            var n = (int[])Bag.Clone();
            Array.Clear(Bag, 0, Bag.Length);
            BagCount = 0;
            Sell(n, at);
        }
        static readonly Dictionary<string, string> rewardText =
            new Dictionary<string, string> { { "speed", "Movement +6%" },
                                             { "harvest", "Harvest speed +6%" },
                                             { "income", "Income +3%" },
                                             { "power", "Pull power +6%" },
                                             { "key", "Key" },
                                             { "propeller", "Propeller" },
                                             { "bigincome", "Income +15%" } };
        public static string RewardText(string r) => rewardText[r];
        /// <summary>What clearing a field pays, naming the key if it is one.</summary>
        public string RewardOf(int f)
        {
            string r = W.Meta.fields[f].reward;
            return r == "key" ? KeyName(Array.Find(plinths, k => k.field == f).gate) : RewardText(r);
        }
        void Complete(int f)
        {
            done[f] = true;
            RecomputeZones();
            var m = W.Meta.fields[f];
            Sfx.Play("field");
            Hud.I.Big(WorldData.ZoneName(m.zone) + " " + m.num + " cleared!",
                      m.reward == "key"         ? KeyName(Array.Find(plinths, k => k.field == f).gate) + " unlocked!  Look for the golden light"
                      : m.reward == "propeller" ? "Propeller unlocked!  Look for the golden light"
                                                : RewardText(m.reward));
            if (f == 0 && Step < 4) Advance(4);
            if (ZoneDone(m.zone)) Achieve(zoneAch[m.zone]);
            FieldDone?.Invoke(f);
            Save();
        }
        public void OnUprooted(int beet)
        {
            int f = Beets.Field[beet];
            var m = W.Meta.fields[f];
            if (Beets.Planted[f] < m.count * .55f && !mandrakeOut[f] && m.count >= 700 && m.zone != 7)
            {
                mandrakeOut[f] = true;
                Mandrake.Spawn(Beets.Pos[beet]);
                if (Step == 8) Hud.I.Objective();
            }
            if (m.zone >= 2 && m.zone != 7 && UnityEngine.Random.value < .0011f) BoomBeet.Spawn(Beets.Pos[beet]);
        }

        // ---- objectives -------------------------------------------------------------------------------
        public struct Goal
        {
            public string text, icon;
            public Vector3? at;
            public Goal(string t, string i = "star", Vector3? p = null)
            {
                text = t;
                icon = i;
                at = p;
            }
        }
        /// <summary>What to do next: the way to the next area, and the story of the standing stones alongside it.</summary>
        public List<Goal> Goals()
        {
            var l = new List<Goal>(2);
            if (Step == 0)
                l.Add(new Goal($"Pull up beets with [LMB]   {Mathf.Min(BagCount + TotalSold, 5)} / 5", "beet"));
            else if (Step == 1)
                l.Add(new Goal("Sell your beets at the chute  [E]", "chute",
                               SellChute.Nearest(Player.transform.position, -1)?.transform.position + Vector3.up * 1.6f));
            else if (Step == 2)
                l.Add(new Goal("Press [TAB] and buy an upgrade", "price"));
            else
            {
                if (NextKey() is Goal k) l.Add(k);
                if (Step >= 8 && Story() is Goal t) l.Add(t);
            }
            return l;
        }
        Goal? NextKey()
        {
            foreach (int z in chain)
            {
                var g = GateTo(z);
                if (g.Flag) continue;
                if (HasKey(z)) return new Goal("Unlock " + Gate.Where(z), "lock", g.transform.position + Vector3.up * 1.9f);
                var k = PlinthFor(z);
                Vector3 at = k.transform.position + Vector3.up * 2;
                if (k.field < 0) return new Goal($"Fetch the {KeyName(z)} from the barn", "key", at);
                if (k.Ready) return new Goal($"Take the {KeyName(z)} from its pedestal", "key", at);
                var f = W.Meta.fields[k.field];
                return new Goal($"{KeyName(z)}: sell all of {WorldData.ZoneName(f.zone)} {f.num}   {Beets.Sold[k.field]:N0} / {f.count:N0}", "key", at);
            }
            return null;
        }
        Goal? Story()
        {
            int lit = Flags.Count(x => x.StartsWith("stone")), py = Flags.Count(x => x.StartsWith("pylon"));
            Vector3 me = Player.transform.position;
            Vector3? loose = Mandrake.All.Count > 0 ? Mandrake.All[0].transform.position + Vector3.up * 1.6f : (Vector3?)null;
            if (Step <= 9)
            {
                if (Mandrakes > 0)
                    return new Goal($"Offer your Mandrake to a standing stone   {lit} / 6 awake", "stone",
                                    stones.Where(x => !x.Lit)
                                            .OrderBy(x => (x.transform.position - me).sqrMagnitude)
                                            .Select(x => (Vector3?)(x.transform.position + Vector3.up * 2.6f))
                                            .FirstOrDefault());
                return loose != null ? new Goal("Catch the Mandrake!", "mandrake", loose)
                       : lit > 0    ? new Goal($"Find more Mandrakes for the standing stones   {lit} / 6 awake", "mandrake")
                                    : new Goal("Keep harvesting big fields. Something is stirring in the soil", "mandrake");
            }
            if (Step == 10)
                return new Goal("Jump into the well", "well",
                                Array.Find(portals, x => !x.back).transform.position + Vector3.up * 1.8f);
            if (Step == 11)
                return Mandrakes > 0 || loose == null
                           ? new Goal($"Light the soul pylons with Mandrakes   {py} / 3", "soul",
                                      pylons.Where(x => !Flags.Contains("pylon" + x.id))
                                          .OrderBy(x => (x.transform.position - me).sqrMagnitude)
                                          .Select(x => (Vector3?)(x.transform.position + Vector3.up * 3))
                                          .FirstOrDefault())
                           : new Goal("Catch the Mandrake!", "mandrake", loose);
            if (Step == 12) return new Goal("Enter the Great Gate", "gate", new Vector3(299, 8.4f, 0));
            return null;
        }
        public void Advance(int s)
        {
            if (s > Step)
            {
                Step = s;
                Hud.I.Objective();
                Dirty();
            }
        }
        public void Achieve(string id)
        {
            if (!Ach.Add(id)) return;
            var a = Achievements.All.First(x => x.id == id);
            Hud.I.Achievement(a);
            Sfx.Play("ach", .7f);
        }
        public void GiveTool(string t)
        {
            if (Tools.Contains(t)) return;
            Tools.Add(t);
            Hud.I.Big("New tool: " + Upgrades.GroupById[t].name, "Swap tools with [SCROLL]");
            Sfx.Play("field");
            if (Tools.Count >= 8) Achieve("tools");
            Player.Equip(Tools.Count - 1);
            Dirty();
            Save();
        }

        void Update()
        {
            if (!InMenu) Locate();
            if (Paused || InMenu) return;
            PlayTime += Time.deltaTime;
            if (Buffs.Count > 0)
            {
                buffKeys.Clear();
                foreach (var k in Buffs.Keys) buffKeys.Add(k);
                for (int i = 0; i < buffKeys.Count; i++)
                {
                    string k = buffKeys[i];
                    if ((Buffs[k] -= Time.deltaTime) <= 0)
                    {
                        Buffs.Remove(k);
                        Dirty();
                    }
                }
            }
            if ((autosave -= Time.deltaTime) < 0)
            {
                autosave = Web ? 15 : 60;
                Save();
            }
        }
        void LateUpdate()
        {
            var cam = mainCam ? mainCam : (mainCam = Player && Player.cam ? Player.cam : Camera.main);
            if (!cam) return;
            Shader.SetGlobalVector("_PlayerPos", InMenu ? new Vector3(0, -99, 0) : Player.transform.position);
            if (InMenu || Film.Free) Shader.SetGlobalVector("_PlayerPos", cam.transform.position + Vector3.down * 6);
            Beets.Draw(cam);
            Grass.Draw(cam);
        }
        void OnApplicationQuit()
        {
            if (!InMenu) Save(true);
            else FlushSave();
        }
        /// <summary>Phones and consoles stop an app without quitting it, so save as soon as it goes to the background.</summary>
        void OnApplicationPause(bool away)
        {
            if (away && !InMenu && (Web || Console || Application.isMobilePlatform)) Save(true);
        }
        /// <summary>A browser tab can close without a word, so the web version saves more often.</summary>
        public static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        /// <summary>The Xbox version is a Universal Windows app.</summary>
        public static bool Console => Application.platform == RuntimePlatform.WSAPlayerX64;
        void OnApplicationFocus(bool here)
        {
            if (!here && Web && !InMenu) Save(true);
        }

        // ---- save / load ---------------------------------------------------------------------------------
        public void FlushSave()
        {
            Task t;
            lock (saveLock) t = pendingSave;
            try
            {
                t?.Wait(2500);
            }
            catch
            {
                // ignore wait errors on shutdown
            }
        }
        public SaveData Peek(int slot = -1)
        {
            FlushSave();
            string f = slot < 0 ? SavePath : PathOf(slot);
            return ReadSave(f) ?? ReadSave(f + ".tmp");
        }

        SaveData ReadSave(string f)
        {
            try
            {
                if (!File.Exists(f)) return null;
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(f));
                if (s?.sold == null || s.bag == null || string.IsNullOrEmpty(s.beets)) return null;
                s.plantStates = Beets.DecodeStates(s.beets);
                s.ups ??= new List<KV>();
                s.flags ??= new List<string>();
                s.tools ??= new List<string> { "Hand" };
                s.ach ??= new List<string>();
                s.robots ??= new List<RobotSave>();
                s.crates ??= new List<CrateSave>();
                s.mandrakeAt ??= new List<Vector3>();
                return s;
            }
            catch
            {
                return null;
            }
        }
        public void Save(bool sync = false)
        {
            if (NoSave || InMenu) return;
            if (!Menus.I.Open) Thumb.Take();
            byte[] rawBeets = Beets.PackRaw();
            var s = new SaveData { version = 2,          coins = Coins,        keys = Keys,        mandrakes = Mandrakes,
                                   souls = Souls,        props = Propellers, step = Step,
                                   ngplus = NgPlus,      time = PlayTime,    total = TotalSold,
                                   sold = (int[])Beets.Sold.Clone(), bag = (int[])Bag.Clone(), beets = "__BEETS__",
                                   pos = Player.SafePos, yaw = Player.Yaw,   finished = Finished };
            foreach (var k in Level) s.ups.Add(new KV { k = k.Key, v = k.Value });
            s.flags.AddRange(Flags);
            s.tools.AddRange(Tools);
            s.ach.AddRange(Ach);
            foreach (var r in Robot.All)
                if (r.Fixed)
                {
                    s.robots.Add(
                        new RobotSave { type = r.type.ToString(), home = r.uid, p = r.transform.position, prop = r.Flying });
                    if (r.Held > 0)
                        s.crates.Add(new CrateSave { p = r.transform.position + Vector3.up, n = (int[])r.hold.Clone() });
                    foreach (var c in r.load) s.crates.Add(new CrateSave { p = r.transform.position + Vector3.up, n = c.n });
                }
            foreach (var c in Crate.All)
                if (!c.hauled) s.crates.Add(new CrateSave { p = c.transform.position, n = c.n });
            foreach (var m in Mandrake.All) s.mandrakeAt.Add(m.transform.position);
            string jsonStub = JsonUtility.ToJson(s);
            string dest = SavePath;
            void Write()
            {
                string payload = jsonStub.Replace("\"__BEETS__\"", "\"" + BeetWorld.CompressRaw(rawBeets) + "\"");
                File.WriteAllText(dest + ".tmp", payload);
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(dest + ".tmp", dest);
            }
            if (sync || Web)
            {
                FlushSave();
                try
                {
                    lock (saveLock) Write();
                    Hud.I.Saved();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save failed: " + e.Message);
                }
                return;
            }
            Hud.I.Saved();
            lock (saveLock)
            {
                Task prev = pendingSave;
                pendingSave = Task.Run(() =>
                {
                    try { prev?.Wait(); } catch {}
                    try
                    {
                        lock (saveLock) Write();
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("Save failed: " + e.Message);
                    }
                });
            }
        }
        public void NewGame(bool plus = false)
        {
            SaveData old = plus ? Peek() : null;
            ResetState();
            if (old != null)
            {
                NgPlus = old.ngplus + 1;
                Coins = old.coins;
                Souls = old.souls;
                TotalSold = old.total;
                foreach (var k in old.ups) Level[k.k] = k.v;
                Tools.Clear();
                Tools.AddRange(old.tools);
                foreach (var a in old.ach) Ach.Add(a);
                foreach (var f in old.flags)
                    if (f.StartsWith("ability_") || f.StartsWith("fig") || f.StartsWith("target")) Flags.Add(f);
                Step = 3;
            }
            Begin(Player.Spawn, W.Meta.spawn.yaw);
        }
        public void Continue()
        {
            var s = Peek();
            if (s == null)
            {
                NewGame();
                return;
            }
            ResetState();
            Coins = s.coins;
            Mandrakes = s.mandrakes;
            Souls = s.souls;
            Propellers = s.props;
            Step = s.step;
            NgPlus = s.ngplus;
            PlayTime = s.time;
            TotalSold = s.total;
            Finished = s.finished;
            foreach (var k in s.ups) Level[k.k] = k.v;
            foreach (var f in s.flags) Flags.Add(f);
            foreach (var a in s.ach) Ach.Add(a);
            Tools.Clear();
            Tools.AddRange(s.tools);
            Array.Copy(s.sold, Beets.Sold, Math.Min(s.sold.Length, Beets.Sold.Length));
            Array.Copy(s.bag, Bag, Math.Min(s.bag.Length, Bag.Length));
            BagCount = Bag.Sum();
            Beets.Unpack(s.plantStates);
            for (int i = 0; i < done.Length; i++)
            {
                done[i] = Beets.Sold[i] >= W.Meta.fields[i].count;
                mandrakeOut[i] = Beets.Planted[i] < W.Meta.fields[i].count * .55f;
            }
            RecomputeZones();
            if (s.version < 2) Migrate(s);
            foreach (var c in s.crates) Crate.Spawn(c.p, c.n);
            foreach (var p in s.mandrakeAt) Mandrake.Spawn(p);
            Begin(s.pos, s.yaw);
            foreach (var r in s.robots)
            {
                var b = Robot.All.Find(x => x.uid == r.home);
                if (b) b.Restore(r);
            }
        }
        /// <summary>
        /// Farms from before keys had names. Any area that was already being farmed gets its gate opened, and
        /// keys that had been picked up but not used go to the next gates along.
        /// </summary>
        void Migrate(SaveData s)
        {
            int opened = 0, spare = s.keys;
            foreach (int z in chain)
            {
                var g = GateTo(z);
                bool farmed = false;
                for (int i = 0; i < done.Length; i++)
                    if (W.Meta.fields[i].zone == z && Beets.Sold[i] > 0) farmed = true;
                // the garden gate opens from the inside, so having been anywhere else is enough
                if (z == 0) farmed = s.flags.Any(f => f.StartsWith("gate") || f.StartsWith("seen") && f != "seen0");
                if (!g.Flag && farmed)
                {
                    Flags.Add(g.uid);
                    opened++;
                }
                var k = PlinthFor(z);
                if (Flags.Contains(g.uid))
                    Flags.Add(k.uid);
                else if (spare > 0)
                {
                    spare--;
                    Flags.Add(k.uid);
                    GiveKey(z);
                }
                else
                    Flags.Remove(k.uid);
            }
            if (opened > 0)
                Hud.I.Big("Welcome back!", opened == 1 ? "The gate you had climbed over is now open"
                                                       : $"The {opened} gates you had climbed over are now open");
        }
        void ResetState()
        {
            Coins = 0;
            Mandrakes = Souls = Propellers = Step = NgPlus = 0;
            TotalSold = 0;
            PlayTime = 0;
            Finished = false;
            Level.Clear();
            Flags.Clear();
            Ach.Clear();
            Buffs.Clear();
            Tools.Clear();
            Tools.Add("Hand");
            Array.Clear(Bag, 0, Bag.Length);
            BagCount = 0;
            Array.Clear(done, 0, done.Length);
            Array.Clear(mandrakeOut, 0, done.Length);
            RecomputeZones();
            Menus.I?.InvalidateBook();
            foreach (var c in Crate.All.ToArray()) c.Kill();
            foreach (var m in Mandrake.All.ToArray()) Destroy(m.gameObject);
            Cine.Abort();
            Beets.ReplantAll();
            Zone = Field = -1;
        }
        void Begin(Vector3 p, float yaw)
        {
            InMenu = false;
            Paused = false;
            foreach (var i in FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) i.Refresh();
            Player.Place(p, yaw);
            Player.Equip(0);
            Hud.I.Objective();
            Menus.I?.PrewarmBook();
            Dirty();
        }
    }
}
