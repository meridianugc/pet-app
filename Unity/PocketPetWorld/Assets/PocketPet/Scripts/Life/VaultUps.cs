using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A piece of equipment standing in your inner vault: which upgrade it is, its left front half meter, and which way it looks.
    [Serializable] public class BuiltFix { public int k, x, z, t; public bool off; public BuiltFix Copy() => (BuiltFix)MemberwiseClone(); }

    /// What you can buy for the inner vault. You buy each once, in three steps, and it stands in the vault of every home.
    /// What each one does when it counts is in LifeVaultUps.cs, what it looks like in TownVaultFixtures.cs.
    public class VaultUp
    {
        public string Key, Name, Icon; public int W, D; public int[] Price; public string[] Levels, Does;
        /// The round door and the lasers aren't furniture: they have no place of their own.
        public bool Stands => W > 0;

        public const int Cash = 0, Wash = 1, Gold = 2, Fence = 3, Door = 4, Stock = 5, Security = 6, Records = 7, Radio = 8;
        public static readonly VaultUp[] All =
        {
            new VaultUp { Key = "cash", Name = "Cash", Icon = "dollar-banknote", W = 8, D = 3, Price = new[] { 75000, 200000, 600000 }, Levels = new[] { "Cash shelves", "Counting machines", "Full cash wall" }, Does = new[] { "Keeps $500,000 of dirty cash safe in a raid", "Keeps $2 million safe in a raid", "All your dirty cash is safe in a raid" } },
            new VaultUp { Key = "wash", Name = "Wash room", Icon = "bathtub", W = 10, D = 3, Price = new[] { 120000, 350000, 900000 }, Levels = new[] { "One machine", "Three machines", "Full laundry line" }, Does = new[] { "Washes $10,000 a day by itself", "Washes $30,000 a day by itself", "Washes $75,000 a day by itself" } },
            new VaultUp { Key = "gold", Name = "Gold", Icon = "coin", W = 8, D = 3, Price = new[] { 80000, 220000, 700000 }, Levels = new[] { "One pallet", "Gold wall", "Gold room" }, Does = new[] { "Room for 25 bars. Police can't take gold", "Room for 100 bars. Police can't take gold", "Room for 400 bars. Police can't take gold" } },
            new VaultUp { Key = "fence", Name = "Fence desk", Icon = "handshake", W = 6, D = 4, Price = new[] { 50000, 150000, 400000 }, Levels = new[] { "A desk", "Back office", "Private buyer" }, Does = new[] { "Sell your stash here. Stolen things bring 10% more", "Stolen things bring 20% more", "Stolen things bring 35% more" } },
            new VaultUp { Key = "door", Name = "Vault door", Icon = "locked", Price = new[] { 90000, 250000, 650000 }, Levels = new[] { "Steel door", "Blast door", "Round gold door" }, Does = new[] { "15 more seconds before SWAT breaks in", "30 more seconds before SWAT breaks in", "A full minute more before SWAT breaks in" } },
            new VaultUp { Key = "stock", Name = "Stock room", Icon = "package", W = 10, D = 3, Price = new[] { 60000, 200000, 500000 }, Levels = new[] { "Racks", "Cold storage", "Hidden wall" }, Does = new[] { "Saves 1,000 bags in a raid. Your stash can move in here", "Saves 5,000 bags in a raid", "Saves every bag in a raid" } },
            new VaultUp { Key = "security", Name = "Security", Icon = "video-camera", W = 5, D = 3, Price = new[] { 75000, 250000, 600000 }, Levels = new[] { "Cameras", "Laser grid", "Guards and shutters" }, Does = new[] { "You hear about a raid an hour earlier", "Lasers slow SWAT down by 20 seconds", "Two guards fight beside you in a raid" } },
            new VaultUp { Key = "records", Name = "Records room", Icon = "clipboard", W = 5, D = 3, Price = new[] { 60000, 180000, 450000 }, Levels = new[] { "Shredder", "Furnace", "Inside man" }, Does = new[] { "The police case shrinks a little every night", "The police case shrinks twice as fast", "Your man at the station makes it shrink four times as fast" } },
            new VaultUp { Key = "radio", Name = "Police radio", Icon = "megaphone", W = 6, D = 3, Price = new[] { 40000, 120000, 300000 }, Levels = new[] { "Radio", "Map screen", "Wall of screens" }, Does = new[] { "Patrol cars show on your map", "Roadblocks show on your map too", "The police helicopter shows on your map too" } },
        };
        /// The inner vault itself: dug out, with the ready-made rooms in it.
        public const int RoomPrice = 150000;
        public static readonly int[] KeepCash = { 0, 500000, 2000000, int.MaxValue }, KeepBags = { 400, 1000, 5000, int.MaxValue }, WashDay = { 0, 10000, 30000, 75000 }, GoldRoom = { 0, 25, 100, 400 }, DoorTime = { 0, 15, 30, 60 }, FencePart = { 0, 10, 20, 35 };
        public static readonly float[] CaseNight = { 0, 1, 2, 4 };

        /// What a one kilo bar goes for that day. It wanders, never far from its usual price, and a day's price is the same however often you look.
        public static int GoldPrice(int day)
        {
            float Roll(int d) { uint h = (uint)d * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xFFFF) / 65535f * 2 - 1; }
            float s = Mathf.Sin(day * 0.37f) * 0.05f + Mathf.Sin(day * 0.113f + 2) * 0.05f + Roll(day) * 0.035f; return Mathf.RoundToInt(86000 * (1 + s) / 100) * 100;
        }
        /// The dealer keeps a slice of every bar you sell.
        public static int GoldBack(int day) => Mathf.RoundToInt(GoldPrice(day) * 0.95f / 100) * 100;
    }

    /// The same drawing as a house, for a vault dug out of the rock: one story, a hall at the front that's always there with the way in
    /// and the elevator, the big door, and rock behind every outer wall.
    public partial class HomePlan
    {
        public bool Deep;
        /// How far each upgrade is, and how full the cash and gold shelves are: only for how it looks.
        public int[] Ups = new int[VaultUp.All.Length]; public float[] Full = { 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        public int Lamp, Glow;                          // the ceiling lights: their shape and their color
        public readonly List<BuiltFix> Fixes = new List<BuiltFix>();
        public const int DeepNX = 48, DeepNZ = 62, DeepFront = 12; const int HallX0 = 15, HallX1 = 28;      // the hall: 6.5 by 5 m, open from 20 to 28
        public static readonly RectInt Hall = new RectInt(HallX0, 2, HallX1 - HallX0, DeepFront - 2);
        /// The middle of the way in from the vault, and of the big door, in half meters across.
        public const int WayX = 24; public const int RoundDoor = 10;
        static readonly BuiltLift DeepLift = new BuiltLift { x = HallX0, z = 5, t = 3 };
        public static HomePlan Strong() => new HomePlan(DeepNX, DeepNZ) { Deep = true };
        bool InHall(int x, int z) => Deep && Hall.Contains(new Vector2Int(x, z));
        public int Floor0 => Deep ? 90 : FloorPrice; public int Wall0 => Deep ? 120 : WallPrice; public int Paint0 => Deep ? 20 : PaintPrice;

        /// The hall stays, every outer edge has rock behind it, and no wall stands loose in the rock.
        void DigOut()
        {
            for (int x = Hall.xMin; x < Hall.xMax; x++) for (int z = Hall.yMin; z < Hall.yMax; z++) if (Slab[0, x, z] == 0) Slab[0, x, z] = 1;
            for (int l = 1; l < Levels; l++) for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) Slab[l, x, z] = 0;
            foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? NX : NZ); at++) for (int u = 0; u < (z ? NZ : NX); u++)
                    {
                        var (ax, az) = Beside(z, at, u, 0); var (bx, bz) = Beside(z, at, u, 1); bool a = Ok(0, ax, az) && Slab[0, ax, az] > 0, b = Ok(0, bx, bz) && Slab[0, bx, bz] > 0; var e = At(0, z, at, u);
                        if (!a && !b) { if (e.On) Put(0, z, at, u, default); }
                        else if ((a != b || InHall(ax, az) != InHall(bx, bz)) && !e.On) { var like = Near(z, at, u); like.On = true; Put(0, z, at, u, like); }
                    }
            Ramp = 0; Roof = 1; Stairs.Clear(); Lift = DeepLift.Copy();
            bool open = Slab[0, WayX, DeepFront] > 0 && Slab[0, WayX - 1, DeepFront] > 0; Gaps.RemoveAll(g => g.k == RoundDoor || g.at == Hall.yMin && !g.z); Gaps.Add(new BuiltGap { l = 0, z = false, at = Hall.yMin, m = WayX * 2, k = 4, f = 0 }); if (open) Gaps.Add(new BuiltGap { l = 0, z = false, at = DeepFront, m = WayX * 2, k = RoundDoor });
        }
        /// The look of the wall just along this one, for a piece that fills itself in.
        Edge Near(bool z, int at, int u) { for (int d = 1; d < 8; d++) foreach (int s in new[] { d, -d }) { var e = At(0, z, at, u + s); if (e.On) return e; } return default; }

        // ---------- Equipment ----------

        public static RectInt Foot(BuiltFix f) { var u = VaultUp.All[f.k]; return (f.t & 1) == 0 ? new RectInt(f.x, f.z, u.W, u.D) : new RectInt(f.x, f.z, u.D, u.W); }
        /// Where you stand to use it: a strip a meter deep along its front.
        public static RectInt Before(BuiltFix f) { var r = Foot(f); return f.t == 0 ? new RectInt(r.xMin, r.yMin - 2, r.width, 2) : f.t == 1 ? new RectInt(r.xMin - 2, r.yMin, 2, r.height) : f.t == 2 ? new RectInt(r.xMin, r.yMax, r.width, 2) : new RectInt(r.xMax, r.yMin, 2, r.height); }
        public string FixNo(BuiltFix f, BuiltFix but = null)
        {
            RectInt foot = Foot(f), free = Before(f), all = Both(foot, free); if (!All(all, (x, z) => Slab[0, x, z] > 0)) return "It needs floor under it and in front of it";
            if (!All(foot, (x, z) => !InHall(x, z))) return "The hall has to stay open"; if (Crossed(0, all)) return "There's a wall in the way";
            foreach (var o in Fixes) if (o != f && o != but && !o.off && (Foot(o).Overlaps(all) || Before(o).Overlaps(foot))) return VaultUp.All[o.k].Name + " is in the way";
            foreach (var g in Gaps) if (Kinds[g.k].Door && DoorWay(g).Overlaps(foot)) return "A door opens onto that spot"; return null;
        }
        /// A meter of floor on both sides of a door.
        static RectInt DoorWay(BuiltGap g) { Span(g, out float a, out float b); int u0 = Mathf.FloorToInt(a * 2 + 0.01f), u1 = Mathf.CeilToInt(b * 2 - 0.01f); return g.z ? new RectInt(g.at - 2, u0, 4, u1 - u0) : new RectInt(u0, g.at - 2, u1 - u0, 4); }
        public BuiltFix FixOver(int x, int z) { foreach (var f in Fixes) if (!f.off && Has(Foot(f), x, z)) return f; return null; }
        /// How many half meters of its back stand against a wall.
        int Backed(BuiltFix f) { var r = Foot(f); int n = 0; bool z = (f.t & 1) == 1; int at = f.t == 0 ? r.yMax : f.t == 2 ? r.yMin : f.t == 1 ? r.xMax : r.xMin; for (int u = z ? r.yMin : r.xMin; u < (z ? r.yMax : r.xMax); u++) if (Wall(0, z, at, u)) n++; return n; }
        public bool Against(BuiltFix f) => Backed(f) >= VaultUp.All[f.k].W;
        /// Puts it where the ready-made vault has it, or else against the first wall with room for it. False when there is none.
        public bool PlaceFix(int kind)
        {
            var f = Fixes.Find(q => q.k == kind); if (f == null) Fixes.Add(f = new BuiltFix { k = kind, off = true }); if (!f.off) return true;
            var d = DeepSpot(kind); BuiltFix best = d != null && FixNo(d, f) == null ? d : null; float most = -1e9f;
            if (best == null) for (int t = 0; t < 4; t++) for (int x = Side; x < NX - Side; x++) for (int z = DeepFront; z < NZ - Side; z++) { var c = new BuiltFix { k = kind, x = x, z = z, t = t }; int w = VaultUp.All[kind].W, b = Backed(c); if (b < w) continue; float s = -(x - WayX) * (x - WayX) * 0.05f - z * 0.1f; if (s <= most || FixNo(c, f) != null) continue; most = s; best = c; }
            if (best == null) return false; f.x = best.x; f.z = best.z; f.t = best.t; f.off = false; return true;
        }
        static BuiltFix DeepSpot(int k) { switch (k) { case VaultUp.Gold: return F(k, 20, 41, 0); case VaultUp.Cash: return F(k, 33, 24, 1); case VaultUp.Security: return F(k, 12, 13, 3); case VaultUp.Radio: return F(k, 12, 23, 3); case VaultUp.Wash: return F(k, 32, 53, 0); case VaultUp.Fence: return F(k, 4, 32, 0); case VaultUp.Records: return F(k, 2, 14, 3); case VaultUp.Stock: return F(k, 6, 53, 0); } return null; BuiltFix F(int kind, int x, int z, int t) => new BuiltFix { k = kind, x = x, z = z, t = t }; }

        /// The ready-made vault: a long hall with the gold at its end, the laundry and the stock room behind it, an office and a records room on the left.
        public void StrongStarter()
        {
            Array.Clear(Slab, 0, Slab.Length); Array.Clear(EZ, 0, EZ.Length); Array.Clear(EX, 0, EX.Length); Gaps.Clear(); Stairs.Clear(); foreach (var f in Fixes) f.off = true; Lamp = 0; Glow = 0; Work(); var black = new Edge();
            RectInt R(int x0, int z0, int x1, int z1) => new RectInt(x0, z0, x1 - x0, z1 - z0);
            AddRoom(0, R(12, 12, 36, 44), 0, black); AddRoom(0, R(2, 12, 12, 24), 1, black); AddRoom(0, R(2, 24, 12, 36), 1, black); AddRoom(0, R(2, 44, 23, 56), 3, new Edge { P = 3, Q = 3 }); AddRoom(0, R(23, 44, 46, 56), 3, new Edge { P = 3, Q = 3 });
            void G(bool z, int at, int half, string key) { var g = new BuiltGap { l = 0, z = z, at = at, m = half, k = Array.FindIndex(Kinds, q => q.Key == key), f = 0, d = 1 }; if (GapNo(g) == null) Gaps.Add(g); else Debug.Log("[vault] no place for " + key + ": " + GapNo(g)); }
            G(true, 12, 42, "open"); G(true, 12, 65, "picture"); G(false, 44, 32, "open"); G(false, 44, 64, "open"); G(false, 24, 9, "inside"); Clean();
        }
    }
}
