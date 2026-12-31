using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The salt road through the hills of Varos, at night: 168 meters of canyon that joins on to itself (Tools/blender/mine/road.py),
    /// so a convoy can drive it for as long as somebody is talking. Level and open to walk where the convoy is stopped.
    public partial class Workplace
    {
        public const float RoadW = 40, RoadD = 168;
        /// The road's own zero, in the middle of the place.
        public Vector3 RoadO => O + new Vector3(20, 0, 0);
        readonly List<Transform> roadLaps = new List<Transform>();

        void Road()
        {
            BaseName = "The salt road"; TownName = "Varos"; War = WarGround.Put(root, "road", RoadO); var lo = new Dictionary<int, float>(); var hi = new Dictionary<int, float>();
            foreach (var s in War.Spots) (s.name == "left" ? lo : hi)[Mathf.RoundToInt(s.at.z)] = s.at.x + 20;
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++) { bool open = lo.TryGetValue(z, out float a) && hi.TryGetValue(z, out float b) && x + 0.5f > a && x + 0.5f < b; if (!open) Grid.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), false); }
            // The same lap of road again, twice: the three of them take turns being the one ahead.
            roadLaps.Add(War.transform); for (int i = 0; i < 2; i++) { var g = Instantiate(War.gameObject, War.transform.parent, true); g.name = "Ground again"; roadLaps.Add(g.transform); }
            RoadAround(118); entryAt = RoadO + new Vector3(RoadWay(118).x, 0, 118); centerAt = entryAt;
        }

        /// The laps that are under you, ahead of you and behind you. z: along the road, from its zero.
        public void RoadAround(float z)
        {
            int lap = Mathf.FloorToInt((z - 50) / RoadD); for (int i = 0; i < 3; i++) { int at = lap + i, k = ((at % 3) + 3) % 3; var p = RoadO + new Vector3(0, 0, at * RoadD); if (roadLaps[k].position != p) roadLaps[k].position = p; }
        }

        /// The middle of the road: how far to the side, and how high (road.py's way()).
        public static Vector2 RoadWay(float z)
        {
            float q = Mathf.Repeat(z, RoadD), a = q * 2 * Mathf.PI / RoadD, flat = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Abs(q - 118) - 26) / 22));
            return new Vector2(6.5f * Mathf.Sin(a) + 1.9f * Mathf.Sin(2 * a + 0.8f) - 1.9f * Mathf.Sin(0.8f), flat * (0.8f * Mathf.Sin(a + 1) + 0.35f * Mathf.Sin(3 * a) - 0.8f * Mathf.Sin(1)));
        }
        public Vector3 RoadAt(float z) { var w = RoadWay(z); return RoadO + new Vector3(w.x, w.y, z); }

        /// The wrecks: nobody walks through them.
        public void RoadBlocks(List<Rect> solids)
        {
            foreach (var r in solids) for (int x = Mathf.FloorToInt(r.xMin); x <= r.xMax; x++) for (int z = Mathf.FloorToInt(r.yMin); z <= r.yMax; z++) if (r.Contains(new Vector2(x + 0.5f, z + 0.5f))) Grid.Block(new Vector2Int(x, z));
            Grid.SetEdges(solids); FightMap.Exact = new List<Rect>(solids);
        }
    }
}
