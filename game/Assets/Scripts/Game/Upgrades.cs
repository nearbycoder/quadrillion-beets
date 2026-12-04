using System.Collections.Generic;
using System.Linq;

namespace Beets
{
    public class Upgrade
    {
        public string id, group, name, desc, icon, unit;
        public float[] v, cost;
        public int Max => cost.Length;
    }
    public class Group
    {
        public string id, tab, name, icon, ability, abilityDesc;
        public int souls;
        public List<Upgrade> ups = new List<Upgrade>();
    }

    public static class Upgrades
    {
        public static readonly List<Group> Groups = new List<Group>();
        public static readonly Dictionary<string, Upgrade> ById = new Dictionary<string, Upgrade>();
        public static readonly Dictionary<string, Group> GroupById = new Dictionary<string, Group>();
        static Group cur;

        static void G(string id, string tab, string name, string icon, string ability = null, string ad = null, int souls = 0)
        {
            cur = new Group { id = id, tab = tab, name = name, icon = icon, ability = ability, abilityDesc = ad, souls = souls };
            Groups.Add(cur);
            GroupById[id] = cur;
        }
        static void U(string id, string name, string icon, string desc, string unit, float[] v, float[] c)
        {
            var u = new Upgrade { id = id, group = cur.id, name = name, desc = desc, icon = icon, unit = unit, v = v, cost = c };
            cur.ups.Add(u);
            ById[id] = u;
        }
        static float[] A(params float[] f) => f;

        static Upgrades()
        {
            // ---- player ----------------------------------------------------------------
            G("Hand", "Player", "Bare Hands", "t_Hand", "Ground Pound",
              "Your hands hit so hard that nearby beets jump out of the soil", 1);
            U("hold", "Hold to Pull", "hold", "Keep the button held to keep pulling", "", A(0, 1), A(1));
            U("hpower", "Grip", "power", "Pull beets out with fewer tugs", "Pull power", A(20, 30, 42, 56, 75, 100, 140, 200),
              A(1.5f, 3, 7, 18, 45, 110, 260));
            U("hspeed", "Quick Hands", "speed", "Tug more often", "Tugs per second",
              A(2.4f, 2.8f, 3.3f, 3.9f, 4.6f, 5.5f, 6.5f, 8), A(2, 4, 9, 22, 50, 120, 280));
            U("hmulti", "Armful", "multi", "Grab several beets at once", "Beets at once", A(1, 2, 3, 5), A(10, 60, 260));
            U("luck", "Lucky Roots", "luck", "Sometimes there is a coin stuck to the beet", "Coin chance %", A(0, 2, 4, 7, 10),
              A(8, 35, 120, 320));
            G("Body", "Player", "Farmer", "person", "Auto-Boxing", "A full bag packs itself into a crate and drops it behind you",
              2);
            U("bag", "Bigger Bag", "capacity", "Carry more beets", "Capacity", A(5, 15, 50, 100, 200, 350, 500, 750, 1000),
              A(1, 4, 14, 40, 100, 220, 450, 900));
            U("sprint", "Sprint", "sprint", "Hold Shift to run", "Run speed %", A(100, 130, 145, 160, 180), A(5, 25, 90, 240));
            U("jump", "Spring Boots", "jump", "Jump higher", "Jump height m", A(1.1f, 1.5f, 2f, 2.6f, 3.3f, 4.2f),
              A(12, 40, 110, 260, 520));
            U("vision", "Beet Vision", "vision", "Press V to make every beet glow", "Seconds", A(0, 6, 10, 16), A(6, 30, 90));
            G("Sell", "Player", "Beet Chutes", "chute");
            U("price", "Better Prices", "price", "Every beet sells for more", "Coins per beet",
              A(.25f, .40f, .60f, .85f, 1.15f, 1.5f), A(45, 180, 600, 1700, 3800));
            U("suction", "Suction", "radius", "Chutes swallow loose beets around them", "Radius m", A(0, 1.8f, 2.6f, 3.6f, 5),
              A(40, 140, 380, 900));
            G("Fount", "Player", "Fountains", "fountain");
            U("fdur", "Long Drink", "duration", "Fountain buffs last longer", "Seconds", A(60, 90, 130, 180, 240),
              A(20, 60, 160, 380));
            U("frefill", "Fresh Spring", "refill", "Fountains refill faster", "Refill seconds", A(240, 180, 130, 90, 60),
              A(20, 60, 160, 380));
            // ---- tools ------------------------------------------------------------------
            G("Pitchfork", "Tools", "Pitchfork", "t_Pitchfork", "Faultline",
              "Every stab sends a crack racing forward through the rows", 1);
            U("pfpower", "Digging Power", "power", "Dig up beets with fewer stabs", "Dig power",
              A(80, 100, 125, 155, 190, 235, 290, 360, 450), A(6, 14, 32, 70, 150, 300, 560, 950));
            U("pfspeed", "Stab Speed", "speed", "Dig more often", "Stabs per second", A(1.5f, 1.7f, 1.95f, 2.2f, 2.6f, 3f, 3.6f),
              A(8, 20, 50, 120, 280, 600));
            U("pfwidth", "Wide Tines", "width", "Dig a wider patch", "Width m", A(1.3f, 1.6f, 1.9f, 2.25f, 2.65f, 3.2f),
              A(10, 30, 80, 200, 480));
            U("pflen", "Long Reach", "length", "Dig a longer patch", "Length m", A(1.3f, 1.6f, 1.95f, 2.3f, 2.75f, 3.4f),
              A(10, 30, 80, 200, 480));
            G("Rake", "Tools", "Rake", "t_Rake", "Magnet Tines", "Raked beets jump straight into your bag", 1);
            U("rkspeed", "Rake Speed", "speed", "Rake more often", "Rakes per second", A(1.2f, 1.5f, 1.9f, 2.4f, 3f),
              A(12, 35, 90, 220));
            U("rkwidth", "Wide Rake", "width", "Rake a wider patch", "Width m", A(1.8f, 2.3f, 2.9f, 3.6f, 4.5f),
              A(12, 35, 90, 220));
            U("rklen", "Long Rake", "length", "Rake from farther away", "Reach m", A(2.6f, 3.3f, 4.1f, 5f, 6.2f),
              A(12, 35, 90, 220));
            U("rkpull", "Hard Rake", "gather", "Drag beets closer together", "Strength", A(3.6f, 4.6f, 5.8f, 7.2f),
              A(25, 80, 200));
            G("Vacuum", "Tools", "Beet Vacuum", "t_Vacuum", "Turbo Motor", "The vacuum rips beets straight out of the ground", 3);
            U("vcount", "Throughput", "capacity", "Swallow more beets", "Beets per second", A(14, 22, 32, 46, 64, 90, 125, 170),
              A(30, 75, 160, 320, 600, 1000, 1600));
            U("vrad", "Wide Nozzle", "radius", "Suck from a wider area", "Radius m", A(.9f, 1.2f, 1.5f, 1.9f, 2.4f, 3f),
              A(30, 80, 190, 420, 850));
            U("vrange", "Long Hose", "distance", "Suck from farther away", "Range m", A(2.6f, 3.2f, 3.9f, 4.7f, 5.8f, 7f),
              A(30, 80, 190, 420, 850));
            G("Launcher", "Tools", "Beet Launcher", "t_Launcher", "Cluster Beets", "Every shot bursts into five more", 2);
            U("lrad", "Bigger Boom", "radius", "Blast a larger area", "Blast radius m", A(2.4f, 2.9f, 3.5f, 4.2f, 5f),
              A(120, 300, 700, 1500));
            U("lrate", "Quick Drum", "speed", "Fire more often", "Shots per second", A(.8f, 1.1f, 1.5f, 2.1f), A(120, 350, 900));
            U("lpower", "Hotter Beets", "power", "Loosen tougher beets", "Blast power", A(180, 260, 380, 600), A(100, 280, 700));
            U("ldist", "Long Barrel", "toss", "Fire farther", "Velocity m/s", A(17, 22, 28, 36), A(60, 160, 380));
            G("Boomerang", "Tools", "Boomerang", "t_Boomerang", "Triplets", "Throw three at once", 2);
            U("bwidth", "Wide Arc", "width", "Cut a wider path", "Width m", A(1.4f, 1.9f, 2.5f, 3.2f), A(250, 600, 1300));
            U("brange", "Strong Throw", "distance", "Fly farther", "Range m", A(14, 19, 25, 32), A(200, 480, 1000));
            U("bspeed", "Quick Catch", "speed", "Throw again sooner", "Cooldown s", A(1.2f, .9f, .6f, .35f), A(200, 480, 1000));
            G("Airstrike", "Tools", "Airstrike", "t_Radio", "Cleanup Crew",
              "Drones follow the plane and collect every loose beet", 3);
            U("acool", "Hotline", "speed", "Call the plane more often", "Cooldown s", A(45, 34, 25, 17, 10),
              A(300, 700, 1500, 3000));
            U("abombs", "Payload", "multi", "Drop more bombs", "Bombs", A(6, 9, 13, 18), A(400, 1000, 2200));
            U("arad", "Heavy Bombs", "radius", "Bigger craters", "Blast radius m", A(4, 4.8f, 5.8f, 7), A(400, 1000, 2200));
            G("Beacon", "Tools", "Robo-Beacon", "t_Beacon", "Overclock", "Robots near the beacon work at double speed", 1);
            U("bnum", "Signal", "robots", "Call more robots", "Robots called", A(2, 4, 7, 12, 20), A(60, 180, 450, 1000));
            U("bboost", "Good Vibes", "bolt", "Robots near the beacon work faster", "Speed bonus %", A(20, 35, 55, 80),
              A(90, 260, 650));
            // ---- robots ------------------------------------------------------------------
            G("Plucker", "Robots", "Pluckers", "t_RobotPlucker");
            U("pmove", "Wheels", "sprint", "Pluckers drive faster", "Speed m/s", A(1.6f, 2.2f, 3f, 4f), A(60, 200, 520));
            U("prate", "Pull Speed", "speed", "Pluckers pull more often", "Pulls per second",
              A(1.2f, 1.6f, 2.1f, 2.8f, 3.6f, 4.6f), A(50, 130, 300, 650, 1300));
            U("pcount", "Grabbers", "multi", "Pluckers pull more beets at once", "Beets at once", A(2, 3, 5, 7, 10),
              A(70, 200, 520, 1200));
            U("ppower", "Servo Power", "power", "Pluckers pull harder", "Pull power", A(60, 95, 150, 240, 380),
              A(60, 170, 420, 950));
            G("Collector", "Robots", "Collectors", "t_RobotCollector");
            U("cmove", "Wheels", "sprint", "Collectors drive faster", "Speed m/s", A(1.8f, 2.5f, 3.4f, 4.5f), A(60, 200, 520));
            U("cpick", "Big Scoops", "gather", "Collectors pick up more at once", "Beets at once", A(3, 5, 8, 12, 18, 26),
              A(50, 130, 320, 700, 1400));
            U("cbox", "Bigger Boxes", "capacity", "More beets in every crate", "Beets per crate", A(50, 80, 120, 180, 260, 400),
              A(60, 150, 340, 720, 1400));
            G("Hauler", "Robots", "Haulers", "t_RobotHauler");
            U("hmove", "Wheels", "sprint", "Haulers drive faster", "Speed m/s", A(2f, 2.8f, 3.8f, 5f, 6.5f),
              A(60, 170, 420, 900));
            U("hcap", "Forklift", "capacity", "Haulers carry more crates", "Crates", A(1, 2, 3, 4), A(220, 600, 1400));
        }
        public static IEnumerable<Group> Tab(string t) => Groups.Where(g => g.tab == t);
    }

    public class Ach
    {
        public string id, name, desc;
        public Ach(string i, string n, string d)
        {
            id = i;
            name = n;
            desc = d;
        }
    }
    public static class Achievements
    {
        public static readonly Ach[] All = {
            new Ach("first", "Root Cause", "Pull your first beet"),
            new Ach("garden", "Garden Variety", "Sell every beet in the Sunken Garden"),
            new Ach("meadow", "Outstanding In Your Field", "Sell every beet in Barnside Meadow"),
            new Ach("maze", "Hay There", "Sell every beet in the Hay Maze"),
            new Ach("terraces", "Step By Step", "Sell every beet on the Terrace Steps"),
            new Ach("bluffs", "Called Your Bluff", "Sell every beet on the Sea Bluffs"),
            new Ach("cave", "Rock Bottom", "Sell every beet in Root Hollow"),
            new Ach("gate", "Gatecrasher", "Sell every beet at the Great Gate"),
            new Ach("secret", "Off The Beeten Path", "Clear the Secret Patch"),
            new Ach("center", "Lost And Found", "Reach the middle of the maze"),
            new Ach("chest", "Finders Keepers", "Open a chest"),
            new Ach("fountain", "Stay Hydrated", "Drink from a fountain"),
            new Ach("chute", "Down The Hatch", "Unlock another beet chute"),
            new Ach("robot", "Percussive Maintenance", "Fix a robot"),
            new Ach("angry", "Personal Space", "Make a robot angry"),
            new Ach("mandrake", "Screaming Salad", "Catch a Mandrake"),
            new Ach("stone", "Wakey Wakey", "Wake a standing stone"),
            new Ach("portal", "Well, Well, Well", "Open the portal"),
            new Ach("boom", "Beet Down", "Get blown up by a boom beet"),
            new Ach("defuse", "Cool As A Cucumber", "Defuse a boom beet"),
            new Ach("rake", "Classic Slapstick", "Get hit by your own rake"),
            new Ach("elevator", "Going Down", "Ride the mine elevator"),
            new Ach("dunk", "Nothing But Net", "Throw a crate into a chute from 12 m away"),
            new Ach("strike", "Air Mail", "Call an airstrike"),
            new Ach("giant", "The Root Of All Evil", "Pull up the giant beet"),
            new Ach("tools", "Fully Stocked", "Own every tool"),
            new Ach("maxbots", "Industrial Revolution", "Max out every robot upgrade"),
            new Ach("maxall", "Unbeetable", "Max out every player upgrade"),
            new Ach("fig1", "Shelf Life", "Find a figurine"),
            new Ach("figs", "Beet Collector", "Find all ten figurines"),
            new Ach("targets", "Sharpshooter", "Hit every target"),
            new Ach("end", "Full Circle", "Find out what is behind the Great Gate"),
        };
    }
}
