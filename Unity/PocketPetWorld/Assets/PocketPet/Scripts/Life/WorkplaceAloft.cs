using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Equinox (Tools/blender/mine/aloft.py): two gasbags as long as a street with a deck hung between them, a hall on the
    /// deck, a bridge on the hall, eight engines and four guns, over a sea of storm cloud. What's solid is kept as half-meter
    /// blocks, the way the wreck's is; everything else is air, all the way down. Heights are from the deck, which is zero.
    public partial class Workplace
    {
        public const float ShipW = 120, ShipD = 196; const int ShipX = 240, ShipZ = 392, ShipY = 136, ShipLow = 24, ShipNose = 14; byte[] shipBlocks;
        /// The middle of the deck, over its stern.
        public Vector3 ShipO => O + new Vector3(60, 0, ShipNose);
        public Vector3 ShipSpot(string name, int which = 0) => ShipO + War.Spot(name, which);
        public const float CloudTop = -64; public CloudSea Under { get; private set; }
        readonly List<Transform> shipProps = new List<Transform>(); readonly List<float> shipTurns = new List<float>(); readonly List<Object> shipOwn = new List<Object>();
        /// How hard each engine is running: 1 is all it has.
        public readonly float[] Engines = { 1, 1, 1, 1, 1, 1, 1, 1 };

        void Equinox()
        {
            BaseName = "The Equinox"; TownName = "Above the weather"; War = WarGround.Put(root, "aloft", ShipO); shipBlocks = new byte[ShipX * ShipZ * ShipY / 8];
            var f = Resources.Load<TextAsset>("PocketPet/War/aloft/vox"); if (f == null) Debug.LogError("[PocketPet] The ship's blocks are missing.");
            else
            {
                var raw = f.bytes; Resources.UnloadAsset(f);
                using (var on = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(raw, 14, raw.Length - 14), System.IO.Compression.CompressionMode.Decompress)) { int at = 0, n; while (at < shipBlocks.Length && (n = on.Read(shipBlocks, at, shipBlocks.Length - at)) > 0) at += n; }
            }
            Under = CloudSea.Put(root, ShipO + new Vector3(0, CloudTop, 84), 190); Props();
            // Where somebody can walk: on the deck and in the hall, with room for their head, and not where there's something in the way.
            mineWalls = new List<Rect>(); for (int x = 0; x < W; x++) for (int z = 0; z < D; z++)
            {
                var c = new Vector2Int((int)O.x + x, (int)O.z + z); var p = O + new Vector3(x + 0.5f, 0, z + 0.5f); float floor = ShipFloor(p + Vector3.up * 1.2f); bool good = Mathf.Abs(p.x - ShipO.x) < 14 && floor > O.y - 0.3f && floor < O.y + 1.3f;
                if (good) for (float a = 0.25f; a < 1 && good; a += 0.5f) for (float b = 0.25f; b < 1 && good; b += 0.5f) for (float up = 0.8f; up < 2.2f; up += 0.5f) if (Ship(new Vector3(O.x + x + a, floor + up, O.z + z + b))) { good = false; break; }
                if (!good) { Grid.SetFloor(c, false); if (Mathf.Abs(p.x - ShipO.x) < 16) mineWalls.Add(new Rect(c.x, c.y, 1, 1)); }
            }
            Grid.SetEdges(mineWalls); FightMap.Exact = mineWalls; FightMap.ExactTops = null; entryAt = centerAt = ShipSpot("bow");
        }

        void Props()
        {
            Material Own(Color c, float shine) { var m = new Material(Shapes.Mat(c, shine)); shipOwn.Add(m); return m; } var dark = Own(Shapes.Hex("#20242C"), 0.55f); var copper = Own(Shapes.Hex("#B07A4E"), 0.6f); int i = 0;
            foreach (var s in War.Spots)
            {
                if (s.name != "prop") continue; var t = new GameObject("Propeller").transform; t.SetParent(root, false); t.position = ShipO + s.at; var k = new Kit();
                k.Tube(copper, new Vector3(0, 0, -0.5f), new Vector3(0, 0, 0.25f), 0.62f, 18, true, 0.44f); k.Tube(copper, new Vector3(0, 0, 0.25f), new Vector3(0, 0, 0.8f), 0.44f, 18, true, 0.05f);
                // Five blades, each twisted from the root to the tip.
                for (int b = 0; b < 5; b++)
                {
                    var turn = Quaternion.Euler(0, 0, b * 72); const int N = 7; Vector3 E(int j, int side, float back) { float u = j / (float)N, r = Mathf.Lerp(0.45f, 4.02f, u), w = (0.20f + 0.42f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.62f) * 0.94f)), pitch = Mathf.Lerp(62, 20, u) * Mathf.Deg2Rad; return turn * new Vector3(side * w * Mathf.Cos(pitch), r, side * w * Mathf.Sin(pitch) + back); }
                    for (int j = 0; j < N; j++) { Vector2 a = Vector2.zero, c = Vector2.right; k.Quad(j == N - 1 ? copper : dark, E(j, -1, 0.03f), E(j + 1, -1, 0.03f), E(j + 1, 1, 0.03f), E(j, 1, 0.03f), a, c, c, a); k.Quad(j == N - 1 ? copper : dark, E(j, 1, -0.03f), E(j + 1, 1, -0.03f), E(j + 1, -1, -0.03f), E(j, -1, -0.03f), a, c, c, a); }
                }
                k.Build(t, "Blades", true, false); shipProps.Add(t); shipTurns.Add(i % 2 == 0 ? 1 : -1); i++;
            }
        }
        /// The blades, and how the light is where you are.
        public void ShipTick(float dt) { for (int i = 0; i < shipProps.Count && i < Engines.Length; i++) shipProps[i].Rotate(0, 0, shipTurns[i] * Engines[i] * 1130 * dt, Space.Self); }
        public Vector3 PropAt(int i) => shipProps[i].position;
        void ShipAway() { foreach (var o in shipOwn) if (o != null) Destroy(o); shipOwn.Clear(); }

        /// In the hall it's as warm as a hall, and out on the deck there are lamps along the rail. Nothing of that gets far.
        public float ShipWarm(Vector3 p)
        {
            var q = p - ShipO; if (Mathf.Abs(q.x) < 13 && q.z > 17 && q.z < 64 && q.y > -1 && q.y < 13) return Mathf.Lerp(1, 0.35f, Mathf.InverseLerp(56, 64, q.z)); float out_ = Mathf.Max(Mathf.Max(Mathf.Abs(q.x) - 15, 0), Mathf.Max(PocketPet.Num.Max(0 - q.z, q.z - 150, 0), PocketPet.Num.Max(-6 - q.y, q.y - 14, 0))); return 0.30f * Mathf.Clamp01(1 - out_ / 30);
        }

        /// Is this block solid? Past the edges there's only air.
        public bool Ship(Vector3 p)
        {
            var q = p - ShipO; int x = Mathf.FloorToInt((q.x + 60) * 2), z = Mathf.FloorToInt((q.z + ShipNose) * 2), y = Mathf.FloorToInt((q.y + ShipLow) * 2); if (x < 0 || z < 0 || y < 0 || x >= ShipX || z >= ShipZ || y >= ShipY) return false;
            int i = (x * ShipZ + z) * ShipY + y; return (shipBlocks[i >> 3] & (0x80 >> (i & 7))) != 0;
        }
        /// What's under this, or a long way down.
        float ShipFloor(Vector3 p) { p.y = Mathf.Min(p.y + 0.4f, ShipO.y + 44); for (; p.y > ShipO.y - ShipLow; p.y -= 0.5f) if (Ship(p)) return Mathf.Ceil((p.y - ShipO.y) * 2) / 2 + ShipO.y; return ShipO.y - 420; }
        float ShipRoof(Vector3 p) { for (; p.y < ShipO.y + 44; p.y += 0.5f) if (Ship(p)) return Mathf.Floor((p.y - ShipO.y) * 2) / 2 + ShipO.y; return p.y + 400; }
        public bool ShipClear(Vector3 a, Vector3 b) { float len = Vector3.Distance(a, b); for (float d = 0.4f; d < len - 0.4f; d += 0.4f) if (Ship(Vector3.Lerp(a, b, d / len))) return false; return true; }
        Vector3 ShipCamera(Vector3 look, Vector3 cam, float len)
        {
            float ok = 0.12f; for (float d = 0.3f; d <= len; d += 0.15f) { var p = Vector3.Lerp(look, cam, d / len); if (Ship(p) || Ship(p + Vector3.up * 0.25f) || Ship(p + Vector3.down * 0.25f) || Ship(p + Vector3.right * 0.25f) || Ship(p + Vector3.left * 0.25f)) break; ok = d; } return Vector3.Lerp(look, cam, ok / len);
        }
        /// Room for something round this big, here?
        public bool ShipRoom(Vector3 p, float r) { if (Ship(p)) return false; for (int i = 0; i < 26; i++) { float a = i * 2.4f, y = 1 - (i + 0.5f) / 13, s = Mathf.Sqrt(1 - y * y); if (Ship(p + new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s) * r)) return false; } return true; }
    }
}
