using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The salt mine in Varos, nine levels down: a hall where wrecked tanks are cut up, tunnels cut through banded rock salt, bunks
    /// behind bars, a mess, the furnace, and an old working behind a steel door that nobody has opened in years. Its shapes and
    /// its light are made ahead of time (Tools/blender/mine, WarGround); here are its walls, the gate and the door.
    public partial class Workplace
    {
        public const float MineW = 104, MineD = 92;
        List<Rect> mineWalls; byte[] mineRoof; Transform mineLeaf, minePlug; bool mineGateOpen; float mineGateAt; Material mineEdge; readonly List<Transform> mineRim = new List<Transform>();
        static readonly Rect MineGateWay = Rect.MinMaxRect(27.05f, 43.5f, 28.95f, 43.7f);
        /// The door is a hand thick. Once it's burned through you go in by the hole: only its sides are left in the way.
        static readonly Rect MineDoorAll = Rect.MinMaxRect(66.42f, 77.8f, 66.78f, 80.2f), MineDoorSideA = Rect.MinMaxRect(66.42f, 77.8f, 66.78f, 78.22f), MineDoorSideB = Rect.MinMaxRect(66.42f, 79.78f, 66.78f, 80.2f);
        public bool MineDoorOpen { get; private set; }
        /// The top of the hole, and its middle.
        public Vector3 MineDoorAt => P(66.42f, 1.05f, 79);

        void Mine()
        {
            BaseName = "Level nine"; TownName = "Varos";
            War = WarGround.Put(root, "mine", O); mineWalls = War.Solids.ConvertAll(r => new Rect(r.x + O.x, r.y + O.z, r.width, r.height));
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++)
            {
                var c = new Vector2Int((int)O.x + x, (int)O.z + z); var mid = new Vector2(c.x + 0.5f, c.y + 0.5f); if (z < 10 || z > 89 || x < 2 || x > 98) { Grid.SetFloor(c, false); continue; }
                foreach (var r in mineWalls) if (r.Contains(mid)) { Grid.Block(c); break; }
            }
            var roof = Resources.Load<TextAsset>("PocketPet/War/mine/roof"); if (roof != null) { mineRoof = roof.bytes; Resources.UnloadAsset(roof); }
            entryAt = P(28, 0, 34); centerAt = P(60, 0, 49); BuildMineGate(); BuildMineDoor(); MineEdges();
        }

        void BuildMineGate()
        {
            var g = Group("Bunk gate", V(28, 0, 43.6f)); var k = new Kit(); var m = Shapes.Mat(Shapes.Hex("#4A4038"), 0.45f);
            Bars(k, V(-0.94f, 0, 0), V(0.94f, 0, 0), 0.04f, 2.42f, m); foreach (int e in new[] { -1, 1 }) k.Box(m, V(e * 0.93f, 1.22f, 0), V(0.05f, 2.4f, 0.05f), 0, 0.5f, true, true);
            k.Box(Shapes.Mat(Shapes.Hex("#6A5A48"), 0.55f), V(-0.78f, 1.08f, 0), V(0.2f, 0.28f, 0.1f), 0, 0.5f, true, true); k.Build(g.transform, "Bars", true, true); mineLeaf = g.transform;
        }

        void BuildMineDoor()
        {
            var g = Group("Steel door", V(66.6f, 0, 79)); var k = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#55504A"), 0.5f); var rib = Shapes.Mat(Shapes.Hex("#6B4A36"), 0.35f); var bolt = Shapes.Mat(Shapes.Hex("#3A342F"), 0.5f);
            // Everything but the piece that will fall out.
            foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(0, 1.3f, e * 0.99f), V(0.14f, 2.6f, 0.42f), 0, 0.5f, true, true); k.Box(rib, V(-0.09f, 1.3f, e * 1.08f), V(0.06f, 2.5f, 0.09f), 0, 0.5f, true, true); }
            k.Box(steel, V(0, 2.32f, 0), V(0.14f, 0.56f, 1.56f), 0, 0.5f, true, true); foreach (float y in new[] { 0.12f, 2.46f }) k.Box(rib, V(-0.09f, y, 0), V(0.06f, 0.1f, 2.3f), 0, 0.5f, true, true);
            for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) k.Tube(bolt, V(-0.10f, 0.25f + i * 0.27f, e * 1.17f), V(-0.07f, 0.25f + i * 0.27f, e * 1.17f), 0.024f, 6);
            foreach (float y in new[] { 0.5f, 1.3f, 2.1f }) k.Tube(bolt, V(-0.08f, y - 0.14f, 1.2f), V(-0.08f, y + 0.14f, 1.2f), 0.05f, 10); k.Build(g.transform, "Frame", true, true);
            var plug = new GameObject("The piece that falls").transform; plug.SetParent(g.transform, false); var q = new Kit(); q.Box(steel, V(0, 1.02f, 0), V(0.139f, 2.04f, 1.56f), 0, 0.5f, true, true); foreach (float y in new[] { 0.45f, 1.6f }) q.Box(rib, V(-0.09f, y, 0), V(0.06f, 0.12f, 1.5f), 0, 0.5f, true, true);
            q.Tube(bolt, V(-0.2f, 0.95f, -0.5f), V(-0.2f, 1.25f, -0.5f), 0.022f, 8); foreach (float y in new[] { 0.95f, 1.25f }) q.Tube(bolt, V(-0.2f, y, -0.5f), V(-0.06f, y, -0.5f), 0.022f, 8);
            q.Build(plug, "Plate", true, true); minePlug = plug;
            mineEdge = new Material(Shapes.Glow(new Color(1, 0.55f, 0.2f))); void Rim(Vector3 at, Vector3 size) { var r = Shapes.Box(g.transform, at, size, mineEdge, "Hot edge").transform; r.gameObject.SetActive(false); mineRim.Add(r); }
            // The way the heat goes round: up one side, across, down the other, in short pieces.
            for (int i = 0; i < 6; i++) Rim(V(0, 0.17f + i * 0.34f, -0.78f), V(0.17f, 0.35f, 0.03f)); for (int i = 0; i < 5; i++) Rim(V(0, 2.04f, -0.62f + i * 0.312f), V(0.17f, 0.03f, 0.32f)); for (int i = 0; i < 6; i++) Rim(V(0, 1.87f - i * 0.34f, 0.78f), V(0.17f, 0.35f, 0.03f));
        }

        /// How far round the white line has burned, and how hot it still is.
        public void MineBurn(float round, float heat)
        {
            for (int i = 0; i < mineRim.Count; i++) { bool on = heat > 0.03f && i < Mathf.RoundToInt(round * mineRim.Count); if (mineRim[i].gameObject.activeSelf != on) mineRim[i].gameObject.SetActive(on); }
            mineEdge.color = Color.Lerp(new Color(0.35f, 0.04f, 0.01f), new Color(1, 0.86f, 0.6f), heat);
        }
        public Vector3 MineBurnAt(float round) => mineRim[Mathf.Clamp(Mathf.FloorToInt(round * mineRim.Count), 0, mineRim.Count - 1)].position;

        /// The piece tips inward and lies on the floor behind the door. t: 0 standing, 1 down.
        public void MineDoorFalls(float t)
        {
            minePlug.localRotation = Quaternion.Euler(0, 0, -90 * t); minePlug.localPosition = V(0.05f * t, 0.075f * t, 0); if (t >= 1 != MineDoorOpen) { MineDoorOpen = t >= 1; MineEdges(); }
        }

        /// The Mule goes through the rest of it: the frame tips over into the hall and there's only a hole in the rock.
        public void MineDoorGone(float t)
        {
            var g = minePlug.parent; g.localRotation = Quaternion.Euler(0, 0, 90 * t); g.localPosition = V(66.6f - 0.4f * t, 0.09f * t, 79); minePlug.gameObject.SetActive(false); foreach (var r in mineRim) r.gameObject.SetActive(false); if (t >= 1 && !mineDoorGone) { mineDoorGone = true; MineDoorOpen = true; MineEdges(); }
        }
        bool mineDoorGone;

        public void MineGate(bool open, bool now = false) { if (mineGateOpen == open && !now) return; mineGateOpen = open; if (now) mineGateAt = open ? 1 : 0; MineEdges(); }
        public bool MineGateOpen => mineGateOpen;
        public void MineTick(float dt) { ClimbTick(dt); if (Id == "aloft") { ShipTick(dt); return; } if (mineLeaf == null) return; mineGateAt = Mathf.MoveTowards(mineGateAt, mineGateOpen ? 1 : 0, dt * 0.7f); mineLeaf.position = P(28 + 1.9f * Mathf.SmoothStep(0, 1, mineGateAt), 0, 43.6f + 0.14f * Mathf.Min(1, mineGateAt * 9)); }

        void MineEdges()
        {
            var all = new List<Rect>(mineWalls); void Add(Rect r) => all.Add(new Rect(r.x + O.x, r.y + O.z, r.width, r.height)); if (!mineGateOpen) Add(MineGateWay); if (mineDoorGone) { } else if (MineDoorOpen) { Add(MineDoorSideA); Add(MineDoorSideB); } else Add(MineDoorAll);
            Grid.SetEdges(all); FightMap.Exact = all; FightMap.ExactTops = null; int ox = (int)O.x, oz = (int)O.z;
            for (int x = 26; x <= 29; x++) Grid.SetWall(new Vector2Int(ox + x, oz + 43), new Vector2Int(ox + x, oz + 44), !mineGateOpen); for (int x = 26; x <= 29; x++) Grid.SetWall(new Vector2Int(ox + x, oz + 42), new Vector2Int(ox + x, oz + 43), !mineGateOpen);
            for (int z = 77; z <= 80; z++) { bool shut = !MineDoorOpen || z == 77 || z == 80; Grid.SetWall(new Vector2Int(ox + 65, oz + z), new Vector2Int(ox + 66, oz + z), shut); Grid.SetWall(new Vector2Int(ox + 66, oz + z), new Vector2Int(ox + 67, oz + z), shut); }
        }

        /// How high the rock is over here. Far below everything inside the rock.
        public float MineRoof(Vector3 p)
        {
            if (Id == "ice") return IceRoof(p); if (Id == "aloft") return ShipRoof(p); if (mineRoof == null) return 4; int w = System.BitConverter.ToInt32(mineRoof, 0), d = System.BitConverter.ToInt32(mineRoof, 4), x = Mathf.FloorToInt((p.x - O.x) * 2), z = Mathf.FloorToInt((p.z - O.z) * 2); return x < 0 || z < 0 || x >= w || z >= d || mineRoof[8 + z * w + x] == 0 ? -99 : mineRoof[8 + z * w + x] * 0.1f + MineFloor(p);
        }

        /// The camera behind you stays out of the rock, the door and the gate.
        public Vector3 MineCamera(Vector3 look, Vector3 cam)
        {
            float len = (cam - look).magnitude; if (len < 0.05f) return cam; float ok = 0.12f; if (Id == "ice") return IceCamera(look, cam, len); if (Id == "aloft") return ShipCamera(look, cam, len);
            for (float d = 0.12f; d <= len; d += 0.08f) { var p = Vector3.Lerp(look, cam, d / len); if (MineRoof(p) < p.y + 0.22f || MineRoof(p + Vector3.right * 0.22f) < p.y || MineRoof(p - Vector3.right * 0.22f) < p.y || MineRoof(p + Vector3.forward * 0.22f) < p.y || MineRoof(p - Vector3.forward * 0.22f) < p.y || p.y < MineFloor(p) + 0.12f || GateInWay(p) || minePlug != null && !MineDoorOpen && Mathf.Abs(p.x - O.x - 66.6f) < 0.3f && Mathf.Abs(p.z - O.z - 79) < 1.4f) break; ok = d; }
            return Vector3.Lerp(look, cam, ok / len);
        }

        /// Nothing solid between two people, at the height of their eyes.
        public bool MineClear(Vector3 a, Vector3 b)
        {
            float len = Vector3.Distance(a, b); if (Id == "ice") return IceClear(a, b); if (Id == "aloft") return ShipClear(a + Vector3.up * 1.3f, b + Vector3.up * 1.3f); for (float d = 0.6f; d < len - 0.6f; d += 0.22f) { var p = Vector3.Lerp(a, b, d / len); if (!Grid.Stand(p)) return false; } return true;
        }

        /// The nearest place to somewhere that somebody can stand.
        public Vector3 MineNear(float x, float z, float room = 0.3f)
        {
            if (Id == "ice") return Floored(P(x, 0, z)); var p = P(x, 0, z); if (Grid.Stand(p, room)) return Floored(p); for (float r = 0.2f; r < 5; r += 0.2f) for (int i = 0; i < 20; i++) { var q = p + Quaternion.Euler(0, i * 18, 0) * Vector3.forward * r; if (Grid.Stand(q, room)) return Floored(q); } return Floored(p);
        }
        readonly Dictionary<int, List<int>> wallsBy = new Dictionary<int, List<int>>(); static readonly List<int> noWalls = new List<int>(); float[] wallTop;
        /// The walls and the things standing about near here, and how high each goes.
        List<int> WallsNear(Vector3 p)
        {
            if (mineWalls == null) return noWalls; if (wallTop == null)
            {
                wallTop = new float[mineWalls.Count]; TextAsset f = Id == "mine" ? Resources.Load<TextAsset>("PocketPet/War/mine/tops") : null; var b = f != null ? f.bytes : null; if (f != null) Resources.UnloadAsset(f);
                for (int i = 0; i < wallTop.Length; i++)
                {
                    var r = mineWalls[i]; wallTop[i] = i < climbTops.Count ? climbTops[i] : Id == "saltflat" ? O.y + 1.3f : O.y + (b != null && i < b.Length && b[i] > 0 ? b[i] * 0.1f : 99);
                    for (int x = Mathf.FloorToInt(r.xMin / 4); x <= Mathf.FloorToInt(r.xMax / 4); x++) for (int z = Mathf.FloorToInt(r.yMin / 4); z <= Mathf.FloorToInt(r.yMax / 4); z++) { int k = x * 10007 + z; if (!wallsBy.TryGetValue(k, out var l)) wallsBy[k] = l = new List<int>(); l.Add(i); }
                }
            }
            return wallsBy.TryGetValue(Mathf.FloorToInt(p.x / 4) * 10007 + Mathf.FloorToInt(p.z / 4), out var got) ? got : noWalls;
        }
        /// Is this inside something solid: the rock, a shut gate, a pillar, a dead tank?
        public bool RockAt(Vector3 p)
        {
            if (Id == "ice") return Ice(p); if (Id == "aloft") return Ship(p); if (Id == "saltflat") { var q = p - FlatO; if (q.z < -6.5f && Mathf.Abs(q.x) < 46 && q.y < 14 && !(Mathf.Abs(q.x) < 2.3f && q.y < 3.9f && q.z > -10)) return true; }
            else if (MineRoof(p) < p.y || GateInWay(p) || minePlug != null && ShutHere(p)) return true;
            foreach (int i in WallsNear(p)) if (p.y < wallTop[i] && mineWalls[i].Contains(new Vector2(p.x, p.z))) return true; return false;
        }
        bool ShutHere(Vector3 p) { var q = new Vector2(p.x - O.x, p.z - O.z); return p.y < 2.5f && !mineGateOpen && MineGateWay.Contains(q) || !mineDoorGone && (MineDoorOpen ? MineDoorSideA.Contains(q) || MineDoorSideB.Contains(q) || p.y > 2.05f && MineDoorAll.Contains(q) : MineDoorAll.Contains(q)); }
        /// The top of whatever you could stand on here, no higher than this. Far below when there's only the floor.
        public float TopUnder(Vector3 p, float most) { float best = -99; foreach (int i in WallsNear(p)) if (wallTop[i] <= most && wallTop[i] > best && mineWalls[i].Contains(new Vector2(p.x, p.z))) best = wallTop[i]; return best; }

        public Vector3 Floored(Vector3 p) { p.y = MineFloor(p); return p; }

        void OnDisable() { IceAway(); ShipAway(); if (mineEdge != null) Destroy(mineEdge); foreach (var g in climbGates) if (g.Hot != null) Destroy(g.Hot); }
    }
}
