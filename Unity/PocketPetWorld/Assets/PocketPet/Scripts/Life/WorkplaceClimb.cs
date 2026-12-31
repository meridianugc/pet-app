using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The way up out of the mine: from level eight, where the cage sticks, through eight levels that climb sixteen meters to
    /// the mouth (Tools/blender/mine/climb.py). A steel gate shuts each level off from the next. And outside, at night, the salt
    /// flat with the border at its far end (saltflat.py). Both use the mine's own walls, roof and camera.
    public partial class Workplace
    {
        public const float ClimbW = 116, ClimbD = 120, FlatW = 60, FlatD = 204;
        byte[] mineRise; readonly List<float> climbTops = new List<float>();
        /// The salt flat's own zero, at the mouth of the mine.
        public Vector3 FlatO => O + new Vector3(30, 0, 12);

        /// How high the ground is here.
        public float MineFloor(Vector3 p)
        {
            if (Id == "ice") return IceFloor(p); if (Id == "aloft") return ShipFloor(p); if (mineRise == null) return O.y; int w = System.BitConverter.ToInt32(mineRise, 0), d = System.BitConverter.ToInt32(mineRise, 4); float x = Mathf.Clamp((p.x - O.x) * 2, 0, w - 1.001f), z = Mathf.Clamp((p.z - O.z) * 2, 0, d - 1.001f); int i = (int)x, j = (int)z; x -= i; z -= j;
            float At(int a, int b) => System.BitConverter.ToInt16(mineRise, 8 + (b * w + a) * 2) * 0.01f; return O.y + Mathf.Lerp(Mathf.Lerp(At(i, j), At(i + 1, j), x), Mathf.Lerp(At(i, j + 1), At(i + 1, j + 1), x), z);
        }

        // ---------- The levels ----------

        /// A gate between two levels: two leaves of plate that bend at every hit and then go.
        class PitGate { public Transform Root; public readonly Transform[] Leaf = new Transform[2]; public Rect Way; public Vector3 At, Ahead; public bool Open; public float Bend, Shown, Flew = -1; public Material Hot; }
        readonly List<PitGate> climbGates = new List<PitGate>(); static readonly Vector3[] GateWays = { Vector3.right, Vector3.forward, Vector3.left, Vector3.forward, Vector3.right, Vector3.right, Vector3.forward };
        Transform lastGate, lastWheel; bool lastShut = true; float lastHigh; static readonly Rect LastWay = Rect.MinMaxRect(61.75f, 111.9f, 62.25f, 115.7f);
        public int PitGates => climbGates.Count; public Vector3 PitGateAt(int i) => climbGates[i].At; public Vector3 PitGateAhead(int i) => climbGates[i].Ahead; public bool PitGateOpen(int i) => climbGates[i].Open;
        public Vector3 WheelAt => P(63.6f, 0, 115.2f);

        void Climb()
        {
            BaseName = "The way up"; TownName = "Varos"; War = WarGround.Put(root, "climb", O); mineWalls = War.Solids.ConvertAll(r => new Rect(r.x + O.x, r.y + O.z, r.width, r.height));
            byte[] File(string name) { var f = Resources.Load<TextAsset>("PocketPet/War/climb/" + name); if (f == null) { Debug.LogError("[PocketPet] The climb's " + name + " is missing."); return null; } var b = f.bytes; Resources.UnloadAsset(f); return b; } mineRoof = File("roof"); mineRise = File("rise"); var tall = File("tops"); for (int i = 0; i < mineWalls.Count; i++) { var m = mineWalls[i].center; climbTops.Add(MineFloor(new Vector3(m.x, 0, m.y)) + (tall != null && i < tall.Length && tall[i] > 0 ? tall[i] * 0.1f : FightMap.Tall)); }
            // Rock nobody dug isn't floor, and a square with its middle in a wall isn't one to walk through.
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++) { var c = new Vector2Int((int)O.x + x, (int)O.z + z); bool open = false; for (int i = 0; i < 4 && !open; i++) open = MineRoof(P(x + 0.25f + (i & 1) * 0.5f, 0, z + 0.25f + (i >> 1) * 0.5f)) > -50; if (!open) Grid.SetFloor(c, false); }
            foreach (var r in mineWalls) for (int x = Mathf.CeilToInt(r.xMin - 0.5f); x + 0.5f <= r.xMax; x++) for (int z = Mathf.CeilToInt(r.yMin - 0.5f); z + 0.5f <= r.yMax; z++) Grid.Block(new Vector2Int(x, z));
            int n = 0; foreach (var s in War.Spots) if (s.name == "gates" && n < GateWays.Length) { BuildGate(s.at, GateWays[n], n == 3 ? 3.1f : 3.2f); n++; } BuildLastGate(); var cage = P(9.4f, 0, 15.9f); cage.y = MineFloor(cage); entryAt = centerAt = cage; ClimbEdges();
        }

        void BuildGate(Vector3 at, Vector3 ahead, float high)
        {
            var g = new PitGate { Ahead = ahead, At = P(at.x, 0, at.z) }; g.At.y = MineFloor(g.At); bool x = Mathf.Abs(ahead.x) > 0.5f; g.Way = x ? new Rect(at.x - 0.12f, at.z - 1.75f, 0.24f, 3.5f) : new Rect(at.x - 1.75f, at.z - 0.12f, 3.5f, 0.24f);
            var steel = Shapes.Mat(Shapes.Hex("#5A554E"), 0.5f); var rib = Shapes.Mat(Shapes.Hex("#6E4A34"), 0.35f); var bolt = Shapes.Mat(Shapes.Hex("#38332E"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#A87F2A"), 0.35f); g.Hot = new Material(Shapes.Glow(Color.black));
            g.Root = new GameObject("Gate").transform; g.Root.SetParent(root, false); g.Root.SetPositionAndRotation(g.At, Quaternion.LookRotation(ahead)); float y0 = 0.02f, h = high - 0.06f;
            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? -1 : 1; var leaf = g.Leaf[e] = new GameObject("Leaf").transform; leaf.SetParent(g.Root, false); leaf.localPosition = new Vector3(s * 1.66f, y0, 0); var k = new Kit(); float m = -s * 0.82f;       // hung on the side, so it bends in the middle
                k.Box(steel, V(m, h / 2, 0), V(1.62f, h, 0.07f), 0, 0.5f, true, true); foreach (float y in new[] { 0.16f, h * 0.36f, h * 0.68f, h - 0.14f }) k.Box(rib, V(m, y, -0.07f), V(1.56f, 0.12f, 0.08f), 0, 0.5f, true, true); foreach (float u in new[] { 0.08f, 1.56f }) k.Box(rib, V(-s * u, h / 2, -0.055f), V(0.12f, h - 0.04f, 0.06f), 0, 0.5f, true, true);
                for (int i = 0; i < 9; i++) foreach (float u in new[] { 0.08f, 1.56f }) k.Tube(bolt, V(-s * u, 0.2f + i * (h - 0.4f) / 8, -0.085f), V(-s * u, 0.2f + i * (h - 0.4f) / 8, -0.115f), 0.022f, 6);
                for (int i = 0; i < 5; i++) k.Box(yellow, V(-s * (0.3f + i * 0.27f), h * 0.52f, -0.037f), V(0.12f, 0.3f, 0.012f), 0, 0.5f, true, true); k.Tube(bolt, V(-s * 1.36f, h * 0.43f, -0.16f), V(-s * 1.36f, h * 0.60f, -0.16f), 0.02f, 8); foreach (float y in new[] { h * 0.43f, h * 0.60f }) k.Tube(bolt, V(-s * 1.36f, y, -0.16f), V(-s * 1.36f, y, -0.04f), 0.02f, 8);
                k.Box(g.Hot, V(-s * 1.632f, h / 2, 0), V(0.02f, h - 0.1f, 0.05f), 0, 0.5f, true, true); k.Build(leaf, "Plate", true, true);
            }
            climbGates.Add(g);
        }

        void BuildLastGate()
        {
            lastGate = new GameObject("The last gate").transform; lastGate.SetParent(root, false); var c = P(62, 0, 113.8f); c.y = MineFloor(c); lastGate.position = c; var k = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#4C4844"), 0.5f); var rib = Shapes.Mat(Shapes.Hex("#5E3E2C"), 0.35f); var bolt = Shapes.Mat(Shapes.Hex("#302C28"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#A87F2A"), 0.35f);
            k.Box(steel, V(0, 1.72f, 0), V(0.26f, 3.44f, 3.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++) k.Box(rib, V(e * 0.17f, 0.3f + i * 0.72f, 0), V(0.1f, 0.16f, 3.5f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(rib, V(e * 0.165f, 1.72f, -1.5f + i), V(0.07f, 3.3f, 0.14f), 0, 0.5f, true, true);
                for (int i = 0; i < 5; i++) for (int j = 0; j < 12; j++) k.Tube(bolt, V(e * 0.21f, 0.3f + i * 0.72f, -1.65f + j * 0.3f), V(e * 0.25f, 0.3f + i * 0.72f, -1.65f + j * 0.3f), 0.026f, 6); for (int i = 0; i < 12; i++) k.Box(yellow, V(e * 0.135f, 0.09f, -1.65f + i * 0.3f), V(0.01f, 0.16f, 0.15f), 0, 0.5f, true, true);
            }
            for (int i = 0; i < 12; i++) k.Box(steel, V(0, -0.03f, -1.65f + i * 0.3f), V(0.2f, 0.12f, 0.16f), 0, 0.5f, true, true); k.Build(lastGate, "Slab", true, true);
            // The wheel that lifts it, on a box of gears by the wall.
            var w = new GameObject("Wheel").transform; w.SetParent(root, false); var at = P(63.6f, 0, 116.0f); at.y = MineFloor(at); w.position = at; var q = new Kit(); q.Box(rib, V(0, 0.55f, 0.12f), V(0.62f, 1.1f, 0.44f), 0, 0.5f, true, true); q.Box(steel, V(0, 1.14f, 0.12f), V(0.5f, 0.1f, 0.36f), 0, 0.5f, true, true); q.Tube(bolt, V(-0.12f, 1.1f, 0.2f), V(-0.12f, 3.6f, 0.24f), 0.035f, 8); q.Tube(bolt, V(0, 1.0f, -0.1f), V(0, 1.0f, -0.2f), 0.05f, 10); q.Build(w, "Gears", true, true);
            lastWheel = new GameObject("Hand wheel").transform; lastWheel.SetParent(w, false); lastWheel.localPosition = V(0, 1.0f, -0.2f); var r = new Kit(); for (int i = 0; i < 20; i++) { Vector3 On(int a) => new Vector3(Mathf.Cos(a * Mathf.PI / 10), Mathf.Sin(a * Mathf.PI / 10), 0) * 0.36f; r.Tube(yellow, On(i), On(i + 1), 0.024f, 6); } for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; r.Tube(yellow, Vector3.zero, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.36f, 0.016f, 6); } r.Tube(bolt, V(0.34f, 0, 0), V(0.34f, 0, -0.14f), 0.022f, 8); r.Build(lastWheel, "Rim", true, true);
            mineWalls.Add(Rect.MinMaxRect(O.x + 63.25f, O.z + 115.85f, O.x + 63.95f, O.z + 116.6f)); climbTops.Add(lastGate.position.y + 1.2f);
        }

        /// 0 whole, 1 about to give. The seam glows where it was cut.
        public void GateBend(int i, float bend, float hot) { var g = climbGates[i]; g.Bend = bend; g.Hot.color = Color.Lerp(new Color(0.03f, 0.02f, 0.015f), new Color(1, 0.62f, 0.25f), hot); }
        public void GateBreaks(int i, bool now = false) { var g = climbGates[i]; if (g.Open) return; g.Open = true; g.Flew = now ? 1 : 0; Leaves(g); ClimbEdges(); }
        /// Hung to be broken from the far side.
        public void GateFlips(int i) { var g = climbGates[i]; g.Root.rotation = Quaternion.LookRotation(-g.Ahead); }
        public void LastGate(float high, float turn) { lastHigh = high; lastGate.position = new Vector3(lastGate.position.x, MineFloor(P(62, 0, 113.8f)) + high, lastGate.position.z); lastWheel.localRotation = Quaternion.Euler(0, 0, turn); bool shut = high < 2.3f; if (shut != lastShut) { lastShut = shut; ClimbEdges(); } }
        public float LastHigh => lastHigh;
        /// The steel nearest you, to be lit like people are: gate i, or the last one.
        public Renderer[] GateSkin(int i) { gateSkin ??= new Renderer[climbGates.Count + 1][]; return gateSkin[i] ??= (i < climbGates.Count ? climbGates[i].Root : lastGate).GetComponentsInChildren<Renderer>(true); }
        Renderer[][] gateSkin;

        void ClimbTick(float dt)
        {
            foreach (var g in climbGates) { if (g.Open) { if (g.Flew < 1) { g.Flew = Mathf.Min(1, g.Flew + dt / 0.55f); Leaves(g); } } else if (g.Shown != g.Bend) { g.Shown = Mathf.MoveTowards(g.Shown, g.Bend, dt * 5); Leaves(g); } }
        }
        static void Leaves(PitGate g)
        {
            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? -1 : 1; var t = g.Leaf[e]; if (g.Flew < 0) { t.localRotation = Quaternion.Euler(-3 * g.Shown, s * 26 * g.Shown, 0); continue; }
                // Off its hinges, turning over once, and flat on the floor to one side.
                float k = g.Flew, up = Mathf.Sin(k * Mathf.PI) * 0.7f; t.localPosition = new Vector3(Mathf.Lerp(s * 1.66f, s * 2.0f, k), Mathf.Lerp(0.02f, 0.10f + e * 0.05f, k) + up, Mathf.Lerp(0, 0.9f + e * 0.8f, k)); t.localRotation = Quaternion.Euler(Mathf.Lerp(0, 90, k), s * Mathf.Lerp(26, 9, k), 0);
            }
        }

        void ClimbEdges()
        {
            var all = new List<Rect>(mineWalls); void Add(Rect r) => all.Add(new Rect(r.x + O.x, r.y + O.z, r.width, r.height)); foreach (var g in climbGates) if (!g.Open) Add(g.Way); if (lastShut) Add(LastWay); Grid.SetEdges(all);
            void Bar(Rect r, bool shut) { for (int x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax); x++) for (int z = Mathf.FloorToInt(r.yMin); z <= Mathf.FloorToInt(r.yMax); z++) { var c = new Vector2Int((int)O.x + x, (int)O.z + z); if (r.width < r.height) Grid.SetWall(c, c + Vector2Int.right, shut); else Grid.SetWall(c, c + Vector2Int.up, shut); if (r.width < r.height) Grid.SetWall(c - Vector2Int.right, c, shut); else Grid.SetWall(c - Vector2Int.up, c, shut); } }
            foreach (var g in climbGates) Bar(g.Way, !g.Open); Bar(LastWay, lastShut); var tops = new List<float>(climbTops); while (tops.Count < all.Count) tops.Add(FightMap.Tall); FightMap.Exact = all; FightMap.ExactTops = tops;
        }

        /// A shut gate stops the camera and the eye the same as rock does.
        bool GateInWay(Vector3 p)
        {
            foreach (var g in climbGates) if (!g.Open && g.Way.Contains(new Vector2(p.x - O.x, p.z - O.z))) return true; return climbGates.Count > 0 && lastHigh < 3 && p.y > MineFloor(p) + lastHigh && LastWay.Contains(new Vector2(p.x - O.x, p.z - O.z));
        }

        // ---------- Outside ----------

        void SaltFlat()
        {
            BaseName = "The salt flat"; TownName = "Varos"; War = WarGround.Put(root, "saltflat", FlatO); var lo = new Dictionary<int, float>(); var hi = new Dictionary<int, float>(); var solids = War.Solids.ConvertAll(r => new Rect(r.x + FlatO.x, r.y + FlatO.z, r.width, r.height));
            foreach (var s in War.Spots) if (s.name == "heap") solids.Add(new Rect(FlatO.x + s.at.x - 0.8f, FlatO.z + s.at.z - 0.8f, 1.6f, 1.6f)); else (s.name == "left" ? lo : hi)[Mathf.RoundToInt(s.at.z)] = s.at.x;
            // The hard salt, and nothing past its edges: the brine has no bottom anybody ever found.
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++) { int at = z - 12; float mid = x + 0.5f - 30; if (!(lo.TryGetValue(at, out float a) && hi.TryGetValue(at, out float b) && mid > a + 0.4f && mid < b - 0.4f)) Grid.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), false); }
            foreach (var r in solids) for (int x = Mathf.FloorToInt(r.xMin); x <= r.xMax; x++) for (int z = Mathf.FloorToInt(r.yMin); z <= r.yMax; z++) if (r.Contains(new Vector2(x + 0.5f, z + 0.5f))) Grid.Block(new Vector2Int(x, z));
            mineWalls = solids; Grid.SetEdges(solids); entryAt = FlatO + new Vector3(0, 0, -3); centerAt = entryAt;
        }

        /// The middle of the hard salt, this far from the mine (saltflat.py's way()).
        public Vector3 FlatAt(float z, float side = 0) => FlatO + new Vector3(5.2f * Mathf.Sin(z / 33) + 1.6f * Mathf.Sin(z / 12 + 1) - 1.6f * Mathf.Sin(1) + side, 0, z);
    }
}
