using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    // What is kept of a home you built, in half meters from the left front corner of its lot.
    [Serializable] public class BuiltFloor { public int l, x0, z0, x1, z1, f; }
    [Serializable] public class BuiltWall { public int l, at, a, b, o, p, q; public bool z; }
    [Serializable] public class BuiltGap { public int l, at, m, k, f, d; public bool z; public BuiltGap Copy() => (BuiltGap)MemberwiseClone(); }
    [Serializable] public class BuiltStair { public int l, x, z, t, f; public BuiltStair Copy() => (BuiltStair)MemberwiseClone(); }
    /// The elevator: its left front half meter, and which way it opens (0 the street, 1 left, 2 back, 3 right).
    [Serializable] public class BuiltLift { public int x, z, t; public BuiltLift Copy() => (BuiltLift)MemberwiseClone(); }
    [Serializable]
    public class BuiltHome
    {
        public string lot = ""; public bool owned; public int spent, roof, ramp, garage, lamp, glow;      // ramp: 0 none, else the half meter line down its middle + 1; garage: how it is dressed
        public List<BuiltFloor> floors = new List<BuiltFloor>(); public List<BuiltWall> walls = new List<BuiltWall>();
        public List<BuiltGap> gaps = new List<BuiltGap>(); public List<BuiltStair> stairs = new List<BuiltStair>(); public List<BuiltLift> lifts = new List<BuiltLift>(); public List<BuiltFix> fixes = new List<BuiltFix>();
        /// What you were in the middle of when the game was put away: the drawing, not paid for yet.
        public string draft = "";
        public bool Empty => floors.Count == 0 && walls.Count == 0;
    }

    /// A door or window you can put in a wall.
    public class GapKind { public string Name, Key; public float W, H, Sill; public int Price; public bool Door; public int Panes = 1; }

    /// The drawing of a home: which half meters have a floor, where the walls stand, what's in them. All the rules live here
    /// (what may go where, what is indoors, where the roof goes, what it costs), without anything to look at, so they can be tested alone.
    public partial class HomePlan
    {
        public const float Cell = 0.5f, Story = 3.2f, Ground = 0.15f, Thick = 0.3f, T = 0.08f;
        public const int Levels = 3, StairW = 3, StairN = 9;
        public readonly int NX, NZ;
        public static float FloorY(int l) => Ground + l * Story;
        public float X(float gx) => (gx - NX * 0.5f) * Cell;
        public float Z(float gz) => gz * Cell;
        /// How much stays open round the edge of the lot: front (the street), and the other three sides.
        public const int Front = 6, Side = 2;

        public struct Edge { public bool On; public byte O, P, Q; }      // O the cladding on any side in the open; P and Q the paint indoors on the low and the high side

        public static readonly GapKind[] Kinds =
        {
            new GapKind { Name = "Front door", Key = "front", W = 1.15f, H = 2.4f, Door = true, Price = 1800 },
            new GapKind { Name = "Double doors", Key = "double", W = 2.0f, H = 2.4f, Door = true, Price = 2600 },
            new GapKind { Name = "Glass slider", Key = "slider", W = 3.6f, H = 2.6f, Door = true, Price = 4200 },
            new GapKind { Name = "Inside door", Key = "inside", W = 1.0f, H = 2.15f, Door = true, Price = 450 },
            new GapKind { Name = "Open passage", Key = "open", W = 1.6f, H = 2.5f, Door = true, Price = 300 },
            new GapKind { Name = "Window", Key = "window", W = 1.5f, H = 1.4f, Sill = 0.95f, Price = 700 },
            new GapKind { Name = "Tall window", Key = "tall", W = 1.4f, H = 2.6f, Sill = 0.08f, Price = 1100 },
            new GapKind { Name = "Picture window", Key = "picture", W = 3.0f, H = 1.75f, Sill = 0.75f, Price = 1700, Panes = 2 },
            new GapKind { Name = "Strip window", Key = "strip", W = 2.0f, H = 0.55f, Sill = 1.95f, Price = 500 },
            new GapKind { Name = "Glass wall", Key = "glass", W = 3.4f, H = 2.78f, Sill = 0.04f, Price = 3400, Panes = 3 },
            new GapKind { Name = "Vault door", Key = "round", W = 2.3f, H = 2.5f, Door = true, Price = 0 },
        };
        public const int LotPrice = 60000, FloorPrice = 45, WallPrice = 95, PaintPrice = 6, StairPrice = 4500, RampPrice = 85000, GarageLook = 2500, LiftPrice = 28000, LiftStory = 9000;

        // Everything by level, across, along.
        public readonly byte[,,] Slab;                 // 0 none, else the floor's finish + 1
        public readonly Edge[,,] EZ, EX;               // walls along z standing on line x, and along x standing on line z
        public readonly List<BuiltGap> Gaps = new List<BuiltGap>(); public readonly List<BuiltStair> Stairs = new List<BuiltStair>();
        public int Ramp, Garage; public BuiltLift Lift;       // the way down to your own garage, and the elevator
        public int Roof;                               // 0 wide eaves, 1 a parapet, 2 thin with a wooden soffit

        // Worked out by Work().
        public bool[,,] Hole, Closed, In, Top; public int[,,] Room; public int[] Rooms = new int[Levels];

        public HomePlan(int nx, int nz)
        {
            NX = nx; NZ = nz; Slab = new byte[Levels, nx, nz]; EZ = new Edge[Levels, nx + 1, nz]; EX = new Edge[Levels, nx, nz + 1];
            Hole = new bool[Levels, nx, nz]; Closed = new bool[Levels, nx, nz]; In = new bool[Levels, nx, nz]; Top = new bool[Levels, nx, nz]; Room = new int[Levels, nx, nz];
        }

        // ---------- In and out of the save ----------

        public HomePlan Read(BuiltHome h)
        {
            Array.Clear(Slab, 0, Slab.Length); Array.Clear(EZ, 0, EZ.Length); Array.Clear(EX, 0, EX.Length); Gaps.Clear(); Stairs.Clear(); Roof = h.roof; Ramp = h.ramp; Garage = h.garage; Lift = h.lifts != null && h.lifts.Count > 0 ? h.lifts[0].Copy() : null; Lamp = h.lamp; Glow = h.glow; Fixes.Clear(); if (h.fixes != null) foreach (var f in h.fixes) if (f.k >= 0 && f.k < VaultUp.All.Length) Fixes.Add(f.Copy());
            foreach (var f in h.floors) for (int x = f.x0; x < f.x1; x++) for (int z = f.z0; z < f.z1; z++) if (Ok(f.l, x, z)) Slab[f.l, x, z] = (byte)(f.f + 1);
            foreach (var w in h.walls) for (int u = w.a; u < w.b; u++) if (EdgeOk(w.l, w.z, w.at, u)) Put(w.l, w.z, w.at, u, new Edge { On = true, O = (byte)w.o, P = (byte)w.p, Q = (byte)w.q });
            foreach (var g in h.gaps) if (g.k >= 0 && g.k < Kinds.Length) Gaps.Add(g.Copy()); foreach (var s in h.stairs) Stairs.Add(s.Copy());
            Clean(); return this;
        }
        /// Fills the lists of h from this drawing.
        public BuiltHome Write(BuiltHome h)
        {
            h.roof = Roof; h.lamp = Lamp; h.glow = Glow; h.fixes = new List<BuiltFix>(); foreach (var f in Fixes) h.fixes.Add(f.Copy()); h.floors = new List<BuiltFloor>(); h.walls = new List<BuiltWall>(); h.gaps = new List<BuiltGap>(); h.stairs = new List<BuiltStair>();
            for (int l = 0; l < Levels; l++)
            {
                int at = l; foreach (var (r, v) in Areas((x, z) => Slab[at, x, z])) h.floors.Add(new BuiltFloor { l = l, x0 = r.xMin, z0 = r.yMin, x1 = r.xMax, z1 = r.yMax, f = v - 1 });
                foreach (bool z in new[] { true, false })
                    for (int line = 0; line <= (z ? NX : NZ); line++) for (int u = 0; u < (z ? NZ : NX);)
                        {
                            var e = At(l, z, line, u); if (!e.On) { u++; continue; } int b = u + 1; while (b < (z ? NZ : NX) && Same(At(l, z, line, b), e)) b++;
                            h.walls.Add(new BuiltWall { l = l, z = z, at = line, a = u, b = b, o = e.O, p = e.P, q = e.Q }); u = b;
                        }
            }
            foreach (var g in Gaps) h.gaps.Add(g.Copy()); foreach (var s in Stairs) h.stairs.Add(s.Copy()); h.ramp = Ramp; h.garage = Garage; h.lifts = new List<BuiltLift>(); if (Lift != null) h.lifts.Add(Lift.Copy()); return h;
        }
        static bool Same(Edge a, Edge b) => a.On == b.On && a.O == b.O && a.P == b.P && a.Q == b.Q;

        /// Splits what `of` marks (not 0) into rectangles of one value.
        public List<(RectInt r, int v)> Areas(Func<int, int, int> of)
        {
            var got = new List<(RectInt, int)>(); var done = new bool[NX, NZ];
            for (int z = 0; z < NZ; z++) for (int x = 0; x < NX; x++)
                {
                    if (done[x, z]) continue; int v = of(x, z); if (v == 0) continue; int x1 = x + 1; while (x1 < NX && !done[x1, z] && of(x1, z) == v) x1++;
                    int z1 = z + 1; for (; z1 < NZ; z1++) { bool all = true; for (int i = x; i < x1 && all; i++) all = !done[i, z1] && of(i, z1) == v; if (!all) break; }
                    for (int i = x; i < x1; i++) for (int k = z; k < z1; k++) done[i, k] = true; got.Add((new RectInt(x, z, x1 - x, z1 - z), v));
                }
            return got;
        }

        // ---------- Looking things up ----------

        public bool Ok(int l, int x, int z) => l >= 0 && l < Levels && x >= 0 && z >= 0 && x < NX && z < NZ;
        public bool EdgeOk(int l, bool z, int at, int u) => l >= 0 && l < Levels && at >= 0 && u >= 0 && (z ? at <= NX && u < NZ : at <= NZ && u < NX);
        public Edge At(int l, bool z, int at, int u) => !EdgeOk(l, z, at, u) ? default : z ? EZ[l, at, u] : EX[l, u, at];
        void Put(int l, bool z, int at, int u, Edge e) { if (z) EZ[l, at, u] = e; else EX[l, u, at] = e; }
        public bool Wall(int l, bool z, int at, int u) => At(l, z, at, u).On;
        /// The half meter beside a piece of wall: side 0 low, 1 high.
        public (int x, int z) Beside(bool z, int at, int u, int side) => z ? (at - 1 + side, u) : (u, at - 1 + side);
        bool Is(bool[,,] a, int l, int x, int z) => Ok(l, x, z) && a[l, x, z];
        public bool Inside(int l, int x, int z) => Is(In, l, x, z);
        public bool HasFloor(int l, int x, int z) => Ok(l, x, z) && Slab[l, x, z] > 0 && !Hole[l, x, z];
        public bool HasHole(int l, int x, int z) => Is(Hole, l, x, z);
        public bool Covered(int l, int x, int z) => Is(Top, l, x, z);
        /// Part of the building on this level: a floor, a stairwell, or the open upper half of a tall room.
        public bool Mass(int l, int x, int z) => Ok(l, x, z) && (Slab[l, x, z] > 0 || In[l, x, z]);
        /// Where walls meet, end or turn: there a post stands. gx, gz: the corner's place on the grid.
        public bool Post(int l, int gx, int gz)
        {
            bool s = Wall(l, true, gx, gz - 1), n = Wall(l, true, gx, gz), w = Wall(l, false, gz, gx - 1), e = Wall(l, false, gz, gx); int c = (s ? 1 : 0) + (n ? 1 : 0) + (w ? 1 : 0) + (e ? 1 : 0);
            return c > 0 && !(c == 2 && (s && n || w && e));
        }
        public bool PostOn(int l, bool z, int at, int u) => z ? Post(l, at, u) : Post(l, u, at);

        /// Pieces of wall from post to post: every wall you can tap, paint or take away as one.
        public List<(bool z, int at, int a, int b)> Runs(int l)
        {
            var got = new List<(bool, int, int, int)>();
            foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? NX : NZ); at++) for (int u = 0; u < (z ? NZ : NX);)
                    { if (!Wall(l, z, at, u)) { u++; continue; } int b = u + 1; while (Wall(l, z, at, b) && !PostOn(l, z, at, b)) b++; got.Add((z, at, u, b)); u = b; }
            return got;
        }

        // ---------- What is indoors ----------

        public void Work()
        {
            Array.Clear(Hole, 0, Hole.Length); foreach (var s in Stairs) { var r = Foot(s); for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (Ok(s.l + 1, x, z)) Hole[s.l + 1, x, z] = true; }
            var stack = new Stack<(int, int)>();
            for (int l = 0; l < Levels; l++)
            {
                for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) { Closed[l, x, z] = true; Room[l, x, z] = 0; }
                void Out(int x, int z) { if (Closed[l, x, z]) { Closed[l, x, z] = false; stack.Push((x, z)); } }
                for (int x = 0; x < NX; x++) { if (!Wall(l, false, 0, x)) Out(x, 0); if (!Wall(l, false, NZ, x)) Out(x, NZ - 1); }
                for (int z = 0; z < NZ; z++) { if (!Wall(l, true, 0, z)) Out(0, z); if (!Wall(l, true, NX, z)) Out(NX - 1, z); }
                while (stack.Count > 0) { var (x, z) = stack.Pop(); if (x > 0 && !Wall(l, true, x, z)) Out(x - 1, z); if (x + 1 < NX && !Wall(l, true, x + 1, z)) Out(x + 1, z); if (z > 0 && !Wall(l, false, z, x)) Out(x, z - 1); if (z + 1 < NZ && !Wall(l, false, z + 1, x)) Out(x, z + 1); }
                for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) In[l, x, z] = Closed[l, x, z] && (Slab[l, x, z] > 0 || l > 0 && In[l - 1, x, z]);
            }
            for (int l = 0; l < Levels; l++)
            {
                for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) Top[l, x, z] = In[l, x, z] && (l + 1 == Levels || !Mass(l + 1, x, z));
                int n = 0;
                for (int x0 = 0; x0 < NX; x0++) for (int z0 = 0; z0 < NZ; z0++)
                    {
                        if (!In[l, x0, z0] || Room[l, x0, z0] != 0) continue; n++; Room[l, x0, z0] = n; stack.Push((x0, z0)); void Go(int x, int z) { if (In[l, x, z] && Room[l, x, z] == 0) { Room[l, x, z] = n; stack.Push((x, z)); } }
                        while (stack.Count > 0) { var (x, z) = stack.Pop(); if (x > 0 && !Wall(l, true, x, z)) Go(x - 1, z); if (x + 1 < NX && !Wall(l, true, x + 1, z)) Go(x + 1, z); if (z > 0 && !Wall(l, false, z, x)) Go(x, z - 1); if (z + 1 < NZ && !Wall(l, false, z + 1, x)) Go(x, z + 1); }
                    }
                Rooms[l] = n;
            }
            for (int l = 0; l < Levels; l++) LiftAt[l] = Lift != null && (l == 0 || LiftAt[l - 1]) && LiftWhy(Lift, l) == null;
        }

        /// How far the roof reaches past the walls, in half meters.
        public int Eaves => Roof == 1 ? 0 : Roof == 2 ? 2 : 1;
        /// Roof over this half meter of level l: 1 over a room, 2 the eaves, 0 none.
        public int RoofAt(int l, int x, int z)
        {
            if (!Ok(l, x, z)) return 0; if (Top[l, x, z]) return 1; if (In[l, x, z] || l + 1 < Levels && Mass(l + 1, x, z)) return 0;
            for (int i = -Eaves; i <= Eaves; i++) for (int k = -Eaves; k <= Eaves; k++) if (Is(Top, l, x + i, z + k)) return 2;
            return 0;
        }

        // ---------- What may go where ----------

        public int FrontLine => Deep ? DeepFront : Front;
        public bool OnLot(int x, int z) => x >= Side && x < NX - Side && z >= FrontLine && z < NZ - Side || InHall(x, z);
        public static RectInt Foot(BuiltStair s) => (s.t & 1) == 0 ? new RectInt(s.x, s.z, StairW, StairN) : new RectInt(s.x, s.z, StairN, StairW);
        /// The two half meters deep strip before the first step (end 0) or past the last one (end 1).
        static RectInt Landing(BuiltStair s, int end)
        {
            var r = Foot(s); bool far = (s.t < 2) == (end == 1);
            return (s.t & 1) == 0 ? new RectInt(r.xMin, far ? r.yMax : r.yMin - 2, StairW, 2) : new RectInt(far ? r.xMax : r.xMin - 2, r.yMin, 2, StairW);
        }
        static RectInt Both(RectInt a, RectInt b) { int x0 = Mathf.Min(a.xMin, b.xMin), z0 = Mathf.Min(a.yMin, b.yMin); return new RectInt(x0, z0, Mathf.Max(a.xMax, b.xMax) - x0, Mathf.Max(a.yMax, b.yMax) - z0); }
        static bool Has(RectInt r, int x, int z) => x >= r.xMin && x < r.xMax && z >= r.yMin && z < r.yMax;
        bool All(RectInt r, Func<int, int, bool> ok) { for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (!Ok(0, x, z) || !ok(x, z)) return false; return true; }
        /// Does this piece of wall cut through r?
        static bool Cuts(RectInt r, bool z, int at, int u) => z ? at > r.xMin && at < r.xMax && u >= r.yMin && u < r.yMax : at > r.yMin && at < r.yMax && u >= r.xMin && u < r.xMax;
        bool Crossed(int l, RectInt r) { for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (x > r.xMin && Wall(l, true, x, z) || z > r.yMin && Wall(l, false, z, x)) return true; return false; }
        bool KeepsOpen(int l, bool z, int at, int u) { if (Deep && Cuts(new RectInt(WayX - 3, DeepFront - 3, 6, 6), z, at, u)) return true; foreach (var s in Stairs) { if (s.l == l && Cuts(Both(Foot(s), Landing(s, 0)), z, at, u) || s.l + 1 == l && Cuts(Both(Foot(s), Landing(s, 1)), z, at, u)) return true; } return Lift != null && LiftAt[l] && Cuts(Both(Foot(Lift), Landing(Lift)), z, at, u); }
        public BuiltStair StairOver(int l, int x, int z) { foreach (var s in Stairs) if (s.l == l && Has(Foot(s), x, z)) return s; return null; }

        // ---------- The ramp and the elevator ----------

        /// How wide the ramp is with its walls, and how far back from the street nothing else can stand on the ground.
        public const int RampW = 10, RampN = 33, LiftW = 4, LiftD = 5, LiftFree = 3;
        /// The strip of the lot the ramp takes up.
        public RectInt RampCells => Ramp == 0 ? default : new RectInt(Ramp - 1 - RampW / 2, 0, RampW, RampN);
        /// Free to build on: on the lot, and on the ground also clear of the ramp.
        public bool Open(int l, int x, int z) => OnLot(x, z) && !InHall(x, z) && !(l == 0 && Ramp > 0 && Has(RampCells, x, z));
        /// Why the ramp can't go down there, or null.
        public string RampNo(int mid)
        {
            int a = mid - RampW / 2, b = mid + RampW / 2; if (a < 0 || b > NX) return "The ramp has to fit on your lot";
            for (int x = a; x < b; x++) for (int z = 0; z < RampN; z++) if (Slab[0, x, z] > 0 || x > a && Wall(0, true, x, z) || Wall(0, false, z, x)) return "The house is in the way. It needs a strip 16 ft wide from the street";
            foreach (var g in Gaps) if (g.l == 0 && Kinds[g.k].Door && Opens(g, new RectInt(a, 0, RampW, RampN))) return "A door opens onto that spot";
            return null;
        }
        /// The nearest place to this line where it does fit, or the line itself.
        public int FitRamp(int mid) { mid = Mathf.Clamp(mid, RampW / 2, NX - RampW / 2); for (int i = 0; i < 9; i++) foreach (int s in new[] { 1, -1 }) if (RampNo(mid + i * s) == null) return mid + i * s; return mid; }

        /// Which stories the elevator stops at.
        public readonly bool[] LiftAt = new bool[Levels];
        public static RectInt Foot(BuiltLift s) => (s.t & 1) == 0 ? new RectInt(s.x, s.z, LiftW, LiftD) : new RectInt(s.x, s.z, LiftD, LiftW);
        /// The floor in front of its doors.
        public static RectInt Landing(BuiltLift s) { var r = Foot(s); return s.t == 0 ? new RectInt(r.xMin, r.yMin - LiftFree, LiftW, LiftFree) : s.t == 1 ? new RectInt(r.xMin - LiftFree, r.yMin, LiftFree, LiftW) : s.t == 2 ? new RectInt(r.xMin, r.yMax, LiftW, LiftFree) : new RectInt(r.xMax, r.yMin, LiftFree, LiftW); }
        string LiftWhy(BuiltLift s, int l)
        {
            RectInt foot = Foot(s), all = Both(foot, Landing(s)); if (!All(all, OnLot)) return "Too close to the edge of the lot";
            if (!All(all, (x, z) => HasFloor(l, x, z) && StairOver(l, x, z) == null) || l == 0 && !All(all, (x, z) => In[0, x, z])) return l == 0 ? "It needs a room with space for it and for you in front" : "No floor there";
            if (Crossed(l, all)) return "There's a wall in the way"; foreach (var g in Gaps) if (g.l == l && Kinds[g.k].Door && Opens(g, foot)) return "A door opens onto that spot"; return null;
        }
        /// Why the elevator can't stand there, or null. It starts on the ground floor and stops at every story with room for it.
        public string LiftNo(BuiltLift s) => LiftWhy(s, 0);
        bool LiftTakes(int l, RectInt r) => Lift != null && LiftAt[l] && Both(Foot(Lift), Landing(Lift)).Overlaps(r);

        /// Why these stairs can't stand there, or null. `upstairs`: the floor above goes in with them.
        public string StairNo(BuiltStair s, bool upstairs, BuiltStair but = null)
        {
            if (s.l + 1 >= Levels) return "Three stories is the most"; var foot = Foot(s); RectInt low = Landing(s, 0), high = Landing(s, 1);
            if (!All(foot, OnLot) || !All(low, OnLot) || !All(high, OnLot)) return "Too close to the edge of the lot";
            bool Taken(int l, int x, int z) { foreach (var o in Stairs) if (o != but && o != s && (o.l == l && Has(Foot(o), x, z) || o.l + 1 == l && Has(Foot(o), x, z))) return true; return false; }
            if (!All(foot, (x, z) => Slab[s.l, x, z] > 0 && !Taken(s.l, x, z)) || !All(low, (x, z) => Slab[s.l, x, z] > 0 && !Taken(s.l, x, z))) return "Stairs need floor under them and before the first step";
            if (Crossed(s.l, Both(foot, low)) || Crossed(s.l + 1, Both(foot, high))) return "There's a wall in the way";
            if (!All(foot, (x, z) => !Taken(s.l + 1, x, z)) || !All(high, (x, z) => !Taken(s.l + 1, x, z))) return "There are other stairs above";
            foreach (var g in Gaps) if (Kinds[g.k].Door && (g.l == s.l && Opens(g, foot) || g.l == s.l + 1 && Opens(g, foot))) return "A door opens onto that spot";
            if (LiftTakes(s.l, foot) || LiftTakes(s.l, low) || LiftTakes(s.l + 1, foot) || LiftTakes(s.l + 1, high)) return "The elevator is in the way";
            if (!upstairs && (!All(foot, (x, z) => Slab[s.l + 1, x, z] > 0) || !All(high, (x, z) => Slab[s.l + 1, x, z] > 0))) return "There's no floor above to come out on";
            return null;
        }
        /// Is some of r right in front of this door?
        bool Opens(BuiltGap g, RectInt r) { Span(g, out float u0, out float u1); for (int u = Mathf.FloorToInt(u0 * 2 + 0.01f); u < u1 * 2 - 0.01f; u++) for (int side = 0; side < 2; side++) { var (x, z) = Beside(g.z, g.at, u, side); if (Has(r, x, z)) return true; } return false; }

        /// From where to where along its wall, in meters from the corner of the lot.
        public static void Span(BuiltGap g, out float u0, out float u1) { float w = Kinds[g.k].W; u0 = g.m * 0.25f - w / 2; u1 = u0 + w; }

        /// Why this door or window can't go there, or null.
        public string GapNo(BuiltGap g, BuiltGap but = null)
        {
            var kind = Kinds[g.k]; Span(g, out float u0, out float u1); const float jamb = 0.12f;
            for (int u = Mathf.FloorToInt((u0 - jamb) / Cell + 0.001f); u < (u1 + jamb) / Cell - 0.001f; u++) if (!Wall(g.l, g.z, g.at, u)) return "It needs a longer wall";
            for (int v = Mathf.FloorToInt((u0 - jamb - T) / Cell) + 1; v * Cell < u1 + jamb + T - 0.001f; v++) if (v * Cell > u0 - jamb - T + 0.001f && PostOn(g.l, g.z, g.at, v)) return "Another wall meets it there";
            foreach (var o in Gaps) if (o != but && o != g && o.l == g.l && o.z == g.z && o.at == g.at && Mathf.Abs(o.m - g.m) * 0.25f < (kind.W + Kinds[o.k].W) / 2 + 0.2f) return "Something is already there";
            if (Deep && g.at != Hall.yMin) for (int u = Mathf.FloorToInt(u0 / Cell + 0.01f); u < u1 / Cell - 0.01f; u++) for (int side = 0; side < 2; side++) { var (x, z) = Beside(g.z, g.at, u, side); if (!HasFloor(0, x, z)) return "There's only rock behind that wall"; if (kind.Door && FixOver(x, z) != null) return VaultUp.All[FixOver(x, z).k].Name + " is in the way"; }
            if (!kind.Door) return null;
            for (int u = Mathf.FloorToInt(u0 / Cell + 0.01f); u < u1 / Cell - 0.01f; u++) for (int side = 0; side < 2; side++)
                {
                    var (x, z) = Beside(g.z, g.at, u, side); if (HasHole(g.l, x, z) || StairOver(g.l, x, z) != null) return "The stairs are in the way"; if (Lift != null && LiftAt[g.l] && Has(Foot(Lift), x, z)) return "The elevator is in the way"; if (g.l == 0 && Ramp > 0 && Has(RampCells, x, z)) return "The ramp is in the way";
                    if (g.l > 0 && !HasFloor(g.l, x, z)) return "A door up here needs floor on both sides";
                }
            return null;
        }

        // ---------- Changing it ----------

        /// Takes out what no longer fits, until all of it does.
        public void Clean()
        {
            if (Deep) DigOut();
            for (int again = 0; again < 6; again++)
            {
                Work(); int n = Stairs.RemoveAll(s => StairNo(s, false) != null); if (n > 0) Work();
                n += Gaps.RemoveAll(g => GapNo(g) != null); if (Lift != null && LiftNo(Lift) != null) { Lift = null; n++; } if (n == 0) break;
            }
            if (Deep) foreach (var f in Fixes) if (!f.off && FixNo(f) != null) f.off = true;
        }

        public void Floor(int l, RectInt r, int finish, bool over = false) { for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (Ok(l, x, z) && Open(l, x, z) && (over || Slab[l, x, z] == 0)) Slab[l, x, z] = (byte)(finish + 1); Clean(); }
        /// A line of wall along z at x = at (or along x). Where one stands already it stays as it is.
        public int Line(int l, bool z, int at, int a, int b, Edge like)
        {
            int n = 0; if (a > b) (a, b) = (b, a);
            for (int u = a; u < b; u++) { if (!EdgeOk(l, z, at, u) || Wall(l, z, at, u) || KeepsOpen(l, z, at, u)) continue; var (x0, z0) = Beside(z, at, u, 0); var (x1, z1) = Beside(z, at, u, 1); if (!(Ok(l, x0, z0) && Open(l, x0, z0)) && !(Ok(l, x1, z1) && Open(l, x1, z1))) continue; like.On = true; Put(l, z, at, u, like); n++; }
            return n;
        }
        public void AddWall(int l, bool z, int at, int a, int b, Edge like) { Line(l, z, at, a, b, like); Clean(); }
        /// Floor and four walls.
        public void AddRoom(int l, RectInt r, int finish, Edge like)
        {
            for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (Ok(l, x, z) && Open(l, x, z) && Slab[l, x, z] == 0) Slab[l, x, z] = (byte)(finish + 1);
            Line(l, true, r.xMin, r.yMin, r.yMax, like); Line(l, true, r.xMax, r.yMin, r.yMax, like); Line(l, false, r.yMin, r.xMin, r.xMax, like); Line(l, false, r.yMax, r.xMin, r.xMax, like); Clean();
        }
        /// Stairs, and when there's nothing up there yet, a story over the room they stand in (or a roof terrace over a patio).
        public void AddStairs(BuiltStair s, int finish, Edge like)
        {
            Work(); var foot = Foot(s); RectInt high = Landing(s, 1); bool need = !All(foot, (x, z) => Slab[s.l + 1, x, z] > 0) || !All(high, (x, z) => Slab[s.l + 1, x, z] > 0);
            if (need)
            {
                int room = Room[s.l, foot.xMin, foot.yMin]; var put = new bool[NX, NZ]; bool Want(int x, int z) => room > 0 && Room[s.l, x, z] == room || Has(foot, x, z) || Has(high, x, z);
                for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) if (Want(x, z) && Slab[s.l + 1, x, z] == 0) { Slab[s.l + 1, x, z] = (byte)(finish + 1); put[x, z] = true; }
                if (room > 0) for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) if (put[x, z])
                            {
                                bool New(int i, int k) => Ok(0, i, k) && put[i, k]; bool Built(int i, int k) => Ok(0, i, k) && Slab[s.l + 1, i, k] > 0;
                                if (!New(x - 1, z) && !Built(x - 1, z)) Line(s.l + 1, true, x, z, z + 1, like); if (!New(x + 1, z) && !Built(x + 1, z)) Line(s.l + 1, true, x + 1, z, z + 1, like);
                                if (!New(x, z - 1) && !Built(x, z - 1)) Line(s.l + 1, false, z, x, x + 1, like); if (!New(x, z + 1) && !Built(x, z + 1)) Line(s.l + 1, false, z + 1, x, x + 1, like);
                            }
            }
            Stairs.Add(s); Clean();
        }
        public void TakeWall(int l, bool z, int at, int a, int b) { for (int u = a; u < b; u++) if (EdgeOk(l, z, at, u)) Put(l, z, at, u, default); Clean(); }
        /// Everything on this level inside r goes: floor, walls, what's in them.
        public void TakeAll(int l, RectInt r)
        {
            Stairs.RemoveAll(s => s.l == l && Foot(s).Overlaps(r)); for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (Ok(l, x, z)) Slab[l, x, z] = 0;
            for (int x = r.xMin; x <= r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (EdgeOk(l, true, x, z) && !Keeps(l, true, x, z, r)) Put(l, true, x, z, default);
            for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z <= r.yMax; z++) if (EdgeOk(l, false, z, x) && !Keeps(l, false, z, x, r)) Put(l, false, z, x, default);
            Clean();
        }
        /// The whole room round this half meter (or the patio round it): floor, its own walls and what's in them. A wall it shares with another room stays.
        public void TakeRoom(int l, int x0, int z0)
        {
            Work(); if (!Mass(l, x0, z0)) return; var sel = new bool[NX, NZ]; int room = Room[l, x0, z0];
            if (room > 0) { for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) sel[x, z] = Room[l, x, z] == room; }
            else { var stack = new Stack<(int, int)>(); void Go(int x, int z) { if (Ok(l, x, z) && !sel[x, z] && Slab[l, x, z] > 0 && !In[l, x, z]) { sel[x, z] = true; stack.Push((x, z)); } } Go(x0, z0); while (stack.Count > 0) { var (x, z) = stack.Pop(); if (!Wall(l, true, x, z)) Go(x - 1, z); if (!Wall(l, true, x + 1, z)) Go(x + 1, z); if (!Wall(l, false, z, x)) Go(x, z - 1); if (!Wall(l, false, z + 1, x)) Go(x, z + 1); } }
            TakeCells(l, sel); Clean(); Unheld();
        }
        void TakeCells(int l, bool[,] sel)
        {
            bool Sel(int x, int z) => Ok(l, x, z) && sel[x, z]; Stairs.RemoveAll(s => { if (s.l != l) return false; var f = Foot(s); for (int x = f.xMin; x < f.xMax; x++) for (int z = f.yMin; z < f.yMax; z++) if (Sel(x, z)) return true; return false; });
            foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? NX : NZ); at++) for (int u = 0; u < (z ? NZ : NX); u++)
                    {
                        if (!Wall(l, z, at, u)) continue; var (ax, az) = Beside(z, at, u, 0); var (bx, bz) = Beside(z, at, u, 1); bool a = Sel(ax, az), b = Sel(bx, bz); if ((a || b) && (a || !Mass(l, ax, az)) && (b || !Mass(l, bx, bz))) Put(l, z, at, u, default);
                    }
            for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) if (sel[x, z]) Slab[l, x, z] = 0;
        }
        /// Takes down what's left hanging in the air: an upstairs room or terrace that no longer rests on any room below, the same rule as for drawing one.
        public void Unheld()
        {
            for (int l = 1; l < Levels; l++)
            {
                Work(); var seen = new bool[NX, NZ]; bool gone = false;
                for (int x0 = 0; x0 < NX; x0++) for (int z0 = 0; z0 < NZ; z0++)
                    {
                        if (seen[x0, z0] || !Mass(l, x0, z0)) continue; var part = new bool[NX, NZ]; bool held = false; var stack = new Stack<(int, int)>(); void Go(int x, int z) { if (Ok(l, x, z) && !seen[x, z] && Mass(l, x, z) && Room[l, x, z] == Room[l, x0, z0]) { seen[x, z] = part[x, z] = true; stack.Push((x, z)); } } Go(x0, z0);
                        while (stack.Count > 0) { var (x, z) = stack.Pop(); held |= Inside(l - 1, x, z); Go(x - 1, z); Go(x + 1, z); Go(x, z - 1); Go(x, z + 1); } if (!held) { TakeCells(l, part); gone = true; }
                    }
                if (gone) Clean();
            }
        }
        /// A wall on the edge of what's taken away stays when there's still floor on its other side.
        bool Keeps(int l, bool z, int at, int u, RectInt r) { for (int side = 0; side < 2; side++) { var (x, k) = Beside(z, at, u, side); if (!Has(r, x, k) && Ok(l, x, k) && Slab[l, x, k] > 0) return true; } return false; }

        /// Paint on one side of a piece of wall: cladding where it's outdoors, a wall color where it's a room. side 2 is both.
        public void Paint(int l, bool z, int at, int a, int b, int side, int clad, int paint)
        {
            for (int u = a; u < b; u++)
            {
                var e = At(l, z, at, u); if (!e.On) continue;
                for (int s = 0; s < 2; s++) { if (side != 2 && side != s) continue; var (x, k) = Beside(z, at, u, s); if (!Inside(l, x, k)) { if (clad >= 0) e.O = (byte)clad; } else if (paint >= 0) { if (s == 0) e.P = (byte)paint; else e.Q = (byte)paint; } }
                Put(l, z, at, u, e);
            }
        }
        /// The floor of the room (or patio) at this spot.
        public void PaintFloor(int l, int x, int z, int finish)
        {
            if (!Ok(l, x, z) || Slab[l, x, z] == 0) return; int room = Room[l, x, z]; if (room > 0) { for (int i = 0; i < NX; i++) for (int k = 0; k < NZ; k++) if (Room[l, i, k] == room && Slab[l, i, k] > 0) Slab[l, i, k] = (byte)(finish + 1); return; }
            var seen = new HashSet<(int, int)> { (x, z) }; var go = new Stack<(int, int)>(); go.Push((x, z));
            while (go.Count > 0) { var (i, k) = go.Pop(); Slab[l, i, k] = (byte)(finish + 1); foreach (var (p, q) in new[] { (i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1) }) if (Ok(l, p, q) && Slab[l, p, q] > 0 && !In[l, p, q] && seen.Add((p, q))) go.Push((p, q)); }
        }

        // ---------- Money ----------

        /// Every piece there is, with what it costs. The same piece in the same place has the same key, so two drawings can be compared.
        public Dictionary<long, int> Pieces()
        {
            var d = new Dictionary<long, int>(); long K(int kind, int l, int a, int b, int c = 0) => ((((long)kind * 4 + l) * 256 + a) * 256 + b) * 4096 + c;
            for (int l = 0; l < Levels; l++)
            {
                for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) if (Slab[l, x, z] > 0) { d[K(0, l, x, z)] = Floor0; d[K(1, l, x, z, Slab[l, x, z])] = Paint0; if (Top[l, x, z] && !Deep) d[K(2, l, x, z)] = 20; }
                foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? NX : NZ); at++) for (int u = 0; u < (z ? NZ : NX); u++) { var e = At(l, z, at, u); if (!e.On) continue; int s = z ? 3 : 4; d[K(s, l, at, u)] = Wall0; if (!Deep) d[K(s + 2, l, at, u, e.O)] = PaintPrice; d[K(s + 4, l, at, u, e.P * 32 + e.Q)] = Paint0; }
            }
            foreach (var g in Gaps) { d[K(g.z ? 9 : 10, g.l, g.at, g.m, g.k)] = Kinds[g.k].Price; d[K(g.z ? 11 : 12, g.l, g.at, g.m, g.k * 64 + g.f * 8 + g.d)] = 40; }
            foreach (var s in Stairs) d[K(13, s.l, s.x, s.z, s.t)] = StairPrice;
            if (Deep) { d[K(17, 0, Lamp, 0)] = 2000; d[K(18, 0, Glow, 0)] = 1000; }
            if (Ramp > 0) { d[K(14, 0, Ramp, 0)] = RampPrice; d[K(15, 0, Garage, 0)] = GarageLook; }
            if (Lift != null) for (int l = 0; l < Levels; l++) if (LiftAt[l]) d[K(16, l, Lift.x, Lift.z, Lift.t)] = l == 0 ? LiftPrice : LiftStory; return d;
        }
        /// What going from one drawing to the other costs: the new pieces in full, half back for what went.
        public static int Bill(Dictionary<long, int> was, Dictionary<long, int> now)
        {
            long sum = 0; foreach (var p in now) if (!was.ContainsKey(p.Key)) sum += p.Value * 2; foreach (var p in was) if (!now.ContainsKey(p.Key) && p.Value > 40) sum -= p.Value; return (int)(sum / 2);
        }

        /// Floor area under a roof, in square feet.
        public int Feet() { int n = 0; for (int l = 0; l < Levels; l++) for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) if (In[l, x, z] && HasFloor(l, x, z)) n++; return Mathf.RoundToInt(n * Cell * Cell * 10.764f); }

        // ---------- A house to start from ----------

        /// Two modern stories: a big living room and kitchen with glass to the garden, two bedrooms and a terrace upstairs.
        public void Starter()
        {
            Array.Clear(Slab, 0, Slab.Length); Array.Clear(EZ, 0, EZ.Length); Array.Clear(EX, 0, EX.Length); Gaps.Clear(); Stairs.Clear(); Roof = 0; Ramp = 0; Lift = null; Work();
            RectInt R(int x0, int z0, int x1, int z1) => new RectInt(x0, z0, x1 - x0, z1 - z0); Edge white = new Edge { O = 0, P = 0, Q = 0 }, wood = new Edge { O = 2 }, dark = new Edge { O = 1 };
            void G(int l, bool z, int at, float u, string key, int f = 0, int d = 0) { var g = new BuiltGap { l = l, z = z, at = at, m = Mathf.RoundToInt(u * 2), k = Array.FindIndex(Kinds, k => k.Key == key), f = f, d = d }; if (GapNo(g) == null) Gaps.Add(g); else Debug.Log("[home] starter: no place for " + key + ": " + GapNo(g)); }
            // Downstairs: living room and kitchen across the back, hall in the middle, study and a bath at the front.
            AddRoom(0, R(10, 34, 42, 50), 0, white); AddRoom(0, R(20, 18, 32, 34), 0, wood); AddRoom(0, R(10, 20, 20, 34), 0, white); AddRoom(0, R(32, 24, 42, 34), 4, white);
            Floor(0, R(10, 50, 42, 58), 6);
            G(0, false, 18, 26, "front", 0, 0); G(0, false, 34, 26, "open"); G(0, true, 20, 27, "inside"); G(0, true, 32, 31, "inside");
            G(0, false, 50, 18, "slider"); G(0, false, 50, 30, "slider"); G(0, false, 50, 38.5f, "tall"); G(0, true, 10, 42, "glass"); G(0, true, 42, 42, "picture"); G(0, false, 20, 15, "picture"); G(0, true, 10, 27, "tall"); G(0, true, 42, 29, "strip"); G(0, true, 32, 21, "tall");
            // Upstairs over the back and the hall, reaching out over the front door.
            var up = R(10, 34, 32, 50); AddRoom(1, up, 0, dark); AddRoom(1, R(18, 14, 32, 34), 0, wood); Floor(1, R(32, 34, 42, 50), 6);
            AddStairs(new BuiltStair { l = 0, x = 28, z = 23, t = 0 }, 0, wood);
            G(1, false, 34, 22, "inside"); G(1, false, 14, 25, "glass"); G(1, true, 18, 24, "tall"); G(1, true, 32, 20, "tall"); G(1, true, 10, 42, "picture"); G(1, false, 50, 16, "tall"); G(1, false, 50, 25, "picture"); G(1, true, 32, 42, "slider");
            for (int l = 0; l < 2; l++) foreach (var (z, at, a, b) in Runs(l)) Paint(l, z, at, a, b, 2, -1, l == 0 ? 0 : 1);
            Clean();
        }
    }
}
