using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The land north of both airports, inside the beltway: Maple International's long runway (09/27, 1,700 m) with the
    /// taxiway that serves it, and the fields and woods round it. The long taxiway leaves the old runway's west end and
    /// goes round the railroad's west tunnel, so planes never cross the track.
    public partial class Town
    {
        public const float LongZ = 1560, LongW0 = -200, LongW1 = 1500, LongWidth = 50, LongTaxiZ = 1482, LongTaxiX = -188, LongTaxiHalf = 12;

        /// Where wheels go out here, so no hill, tree or pole stands on it.
        static readonly Rect[] LongPaving =
        {
            Rect.MinMaxRect(LongW0, LongZ - LongWidth / 2, LongW1, LongZ + LongWidth / 2),
            Rect.MinMaxRect(LongTaxiX - LongTaxiHalf, LongTaxiZ - LongTaxiHalf, LongW1, LongTaxiZ + LongTaxiHalf),
            Rect.MinMaxRect(LongTaxiX - LongTaxiHalf, RunwayZ - LongTaxiHalf, LongTaxiX + LongTaxiHalf, LongZ),
            Rect.MinMaxRect(LongTaxiX - LongTaxiHalf, RunwayZ - LongTaxiHalf, RunwayW0, RunwayZ + LongTaxiHalf),
        };

        /// The old fire school's ground, off North Field Road's far corner: one of the lost planes lies on it.
        static readonly Rect FireField = Rect.MinMaxRect(1185, 2208, 1248, 2262);

        /// Where you can walk and drive out here: the runway and its taxiways, so you can climb out of a plane anywhere on them, and Summit's lot up to the road.
        static readonly Rect[] NorthfieldOpen =
        {
            Rect.MinMaxRect(LongW0 - 60, LongTaxiZ - 26, LongW1 + 66, LongZ + 46), Rect.MinMaxRect(LongTaxiX - 19, RunwayZ - 19, LongTaxiX + 19, LongTaxiZ), Rect.MinMaxRect(LongTaxiX - 19, RunwayZ - 19, RunwayW0 + 4, RunwayZ + 19), Rect.MinMaxRect(1069, 1600, 1568, 1803), Rect.MinMaxRect(764, 1600, 1069.5f, 1803), FireField,
        };

        /// On or beside the long runway and its taxiways, or under the way in at either end of it or of Eastgate's.
        static bool NearLongRunway(float x, float z, float pad)
        {
            if (x > FireField.xMin - pad && x < FireField.xMax + pad && z > FireField.yMin - pad && z < FireField.yMax + pad) return true;
            foreach (var r in LongPaving) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            foreach (var r in SummitPaving) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            return Mathf.Abs(z - LongZ) < 60 + pad && x > LongW0 - 260 && x < LongW1 + 330 || Mathf.Abs(x - FieldRunX) < 50 + pad && z > FieldZ1 && z < World0N;
        }
        const float World0N = BeltNorthZ + 220;

        /// Opens the corners of North Field Road, so a car can cut them. Before the ground is laid.
        void PlanNorthfield()
        {
            const float w = 15;
            beltRoadAreas.Add(Rect.MinMaxRect(CargoN - 5, NorthFieldS - w, CargoN + w, NorthFieldS + 5)); beltRoadAreas.Add(Rect.MinMaxRect(CircuitRdX - w, NorthFieldS - 5, CircuitRdX + 5, NorthFieldS + w));
            beltRoadAreas.Add(Rect.MinMaxRect(CircuitRdX - w, NorthFieldN - w, CircuitRdX + 5, NorthFieldN + 5)); beltRoadAreas.Add(Rect.MinMaxRect(Exit72X - 5, NorthFieldN - 5, Exit72X + w, NorthFieldN + w));
        }

        void Northfield()
        {
            var on = new GameObject("Northfield").transform; on.SetParent(root, false);
            LongRunway(on); SummitLot(on);
            NorthfieldLand(on);
        }

        void LongRunway(Transform on)
        {
            var tarmac = Look.Asphalt(); var shoulder = Sf("asphalt", "#6C6E70"); var paint = Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f); var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f); var rubber = Shapes.Mat(Shapes.Hex("#26272A"), 0.15f);
            var white = Shapes.Glow(Shapes.Hex("#FFF1C9")); var blue = Shapes.Glow(Shapes.Hex("#3D7BFF")); var green = Shapes.Glow(Shapes.Hex("#3DDC97")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D"));
            float half = LongWidth / 2, z0 = LongZ - half, z1 = LongZ + half; const float Bit = 240, Y = 0.13f;
            // In lengths, so what's behind you isn't drawn.
            for (float a = LongW0; a < LongW1; a += Bit)
            {
                float b = Mathf.Min(a + Bit, LongW1), mid = (a + b) / 2, len = b - a; var k = new Kit();
                k.Ground(shoulder, Rect.MinMaxRect(a, z0 - 7, b, z1 + 7), 0.05f, 0.25f); k.Ground(tarmac, Rect.MinMaxRect(a, z0, b, z1), 0.085f, 0.25f);
                foreach (int s in new[] { -1, 1 }) k.Box(paint, V(mid, Y, LongZ + s * (half - 1.2f)), V(len, 0.01f, 0.9f));
                for (float x = a; x < b; x += 10) if (x > LongW0 + 85 && x < LongW1 - 85 && Mathf.RoundToInt((x - LongW0) / 10) % 5 < 3) k.Box(paint, V(x + 5, Y, LongZ), V(10, 0.01f, 0.9f));
                // The taxiway beside it.
                float ta = a <= LongW0 ? LongTaxiX - LongTaxiHalf : a; k.Ground(tarmac, Rect.MinMaxRect(ta, LongTaxiZ - LongTaxiHalf, b, LongTaxiZ + LongTaxiHalf), 0.08f, 0.25f); k.Box(yellow, V((Mathf.Max(ta, LongTaxiX) + b) / 2, Y, LongTaxiZ), V(b - Mathf.Max(ta, LongTaxiX), 0.01f, 0.35f));
                for (float x = a; x < b; x += 30)
                {
                    foreach (int s in new[] { -1, 1 }) k.Box(white, V(x, 0.25f, LongZ + s * (half + 1.2f)), V(0.25f, 0.35f, 0.25f));
                    foreach (int s in new[] { -1, 1 }) if (s < 0 || !LongLink(x, 16)) k.Box(blue, V(x, 0.2f, LongTaxiZ + s * (LongTaxiHalf + 0.7f)), V(0.2f, 0.3f, 0.2f));
                    k.Box(green, V(x + 15, 0.12f, LongTaxiZ), V(0.3f, 0.04f, 0.3f));
                }
                // Links between the two, with the bars you hold at.
                foreach (float x in LongLinks) if (x >= a && x < b)
                {
                    k.Ground(tarmac, Rect.MinMaxRect(x - LongTaxiHalf, LongTaxiZ + LongTaxiHalf, x + LongTaxiHalf, z0), 0.09f, 0.25f); k.Box(yellow, V(x, Y, (LongTaxiZ + z0) / 2), V(0.35f, 0.01f, z0 - LongTaxiZ));
                    for (int i = 0; i < 4; i++) k.Box(yellow, V(x, Y, z0 - 12 - i * 0.6f), V(LongTaxiHalf * 2 - 2, 0.01f, 0.25f));
                    foreach (int s in new[] { -1, 1 }) for (float z = LongTaxiZ + LongTaxiHalf + 5; z < z0 - 8; z += 9) k.Box(blue, V(x + s * (LongTaxiHalf + 0.7f), 0.2f, z), V(0.2f, 0.3f, 0.2f));
                    AirBoard(k, on, V(x - LongTaxiHalf - 4, 0, z0 - 12), 180, "09-27", "#B3261E");
                }
                k.Build(on, "Long runway", false, true);
            }

            foreach (var (end, d, text, yaw) in new[] { (LongW0, 1f, "09", 90f), (LongW1, -1f, "27", 270f) })
            {
                var k = new Kit();
                for (int i = 0; i < 14; i++) if (i != 6 && i != 7) k.Box(paint, V(end + d * 20, Y, z0 + 2.25f + i * 3.5f), V(30, 0.01f, 1.8f));
                RunwayNumbers(end + d * 52, yaw, text, LongZ);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(paint, V(end + d * 300, Y, LongZ + s * 10), V(50, 0.01f, 8));                         // the big blocks you aim at
                    foreach (var (at, n) in new[] { (150f, 3), (450f, 2), (600f, 1) }) for (int i = 0; i < n; i++) k.Box(paint, V(end + d * at, Y, LongZ + s * (8 + i * 3.2f)), V(22, 0.01f, 1.8f));
                }
                for (int s = 0; s < 16; s++) k.Box(rubber, V(end + d * (290 + s * 31 % 190), 0.127f, LongZ + (s % 2 == 0 ? -1 : 1) * (2.6f + s % 5 * 0.6f)), V(44 + s * 13 % 34, 0.004f, 0.36f));
                for (float z = -half + 1; z <= half - 1; z += 3) { k.Box(green, V(end - d, 0.25f, LongZ + z), V(0.2f, 0.3f, 0.35f)); k.Box(red, V(end - d * 0.7f, 0.25f, LongZ + z), V(0.2f, 0.3f, 0.35f)); }
                // Chevrons on the paved end, and the lights that lead you in.
                k.Ground(shoulder, Rect.MinMaxRect(Mathf.Min(end, end - d * 45), z0, Mathf.Max(end, end - d * 45), z1), 0.05f, 0.25f);
                for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) k.Box(yellow, V(end - d * (12 + i * 12), 0.07f, LongZ + s * 9), V(1.0f, 0.01f, 23), d * s * 40);
                for (int i = 1; i < 9; i++) { var p = V(end - d * (45 + i * 7), 0, LongZ); if (NearBeltRoad(p.x, p.z, 3)) break; k.Block(DarkSteel, p, V(0.2f, 0.9f, 0.2f)); k.Box(white, p + V(0, 0.95f, 0), V(0.3f, 0.12f, i == 4 ? 16 : 6)); }
                k.Build(on, "Runway end", false, true);
            }
            // How much is left, on black boards down the north side: a number every 300 m, for each way.
            {
                var k = new Kit(); for (int n = 1; n < 6; n++) foreach (int s in new[] { -1, 1 }) AirBoard(k, on, V(s > 0 ? LongW1 - n * 300 : LongW0 + n * 300, 0, z1 + 11), s > 0 ? 270 : 90, n.ToString(), "#15171A", 1.5f);
                k.Build(on, "Distance boards", false, true);
            }

            // The way out to it: west off the end of the old runway, then north past the railroad tunnel.
            {
                var k = new Kit(); const float h = LongTaxiHalf;
                k.Ground(tarmac, Rect.MinMaxRect(LongTaxiX - h, RunwayZ - h, RunwayW0, RunwayZ + h), 0.083f, 0.25f); k.Ground(tarmac, Rect.MinMaxRect(LongTaxiX - h, RunwayZ + h, LongTaxiX + h, LongTaxiZ - h), 0.082f, 0.25f);
                k.Box(yellow, V((LongTaxiX + RunwayW0) / 2, Y, RunwayZ), V(RunwayW0 - LongTaxiX, 0.01f, 0.35f)); k.Box(yellow, V(LongTaxiX, Y, (RunwayZ + LongTaxiZ) / 2), V(0.35f, 0.01f, LongTaxiZ - RunwayZ));
                for (int i = 0; i < 4; i++) k.Box(yellow, V(RunwayW0 - 8 - i * 0.6f, Y, RunwayZ), V(0.25f, 0.01f, h * 2 - 2));
                for (float z = RunwayZ + h + 6; z < LongTaxiZ - h - 4; z += 22) foreach (int s in new[] { -1, 1 }) k.Box(blue, V(LongTaxiX + s * (h + 0.7f), 0.2f, z), V(0.2f, 0.3f, 0.2f));
                for (float x = LongTaxiX + h + 6; x < RunwayW0; x += 18) foreach (int s in new[] { -1, 1 }) k.Box(blue, V(x, 0.2f, RunwayZ + s * (h + 0.7f)), V(0.2f, 0.3f, 0.2f));
                AirBoard(k, on, V(LongTaxiX + h + 4, 0, LongTaxiZ - h - 5), 180, "N", "#15171A"); AirBoard(k, on, V(LongTaxiX - h - 4, 0, RunwayZ + h + 5), 0, "08-26", "#B3261E");
                k.Build(on, "Taxiway November", false, true);
            }

            foreach (var r in LongPaving) Map.Add((r, Shapes.Hex(r.height > 40 && r.width > 1000 ? "#555A63" : "#7E828A"), 2));
            Pins.Add((new Vector2(650, LongZ), Shapes.Hex("#2D6CDF"), "Maple International, long runway"));
        }
        static readonly float[] LongLinks = { LongTaxiX, 240, 640, 1060, LongW1 - 14 };
        static bool LongLink(float x, float reach) { foreach (float l in LongLinks) if (Mathf.Abs(l - x) < reach) return true; return false; }

        /// A low lit airfield sign on two legs.
        internal void AirBoard(Kit k, Transform on, Vector3 at, float yaw, string text, string hex, float tall = 1.0f)
        {
            float w = Mathf.Max(tall, text.Length * tall * 0.62f + 0.3f); var q = Quaternion.Euler(0, yaw, 0);
            foreach (int s in new[] { -1, 1 }) k.Block(DarkSteel, at + q * V(s * w * 0.35f, 0, 0), V(0.08f, 0.35f, 0.08f), yaw);
            k.Box(DarkSteel, at + V(0, 0.32f + tall / 2, 0), V(w + 0.12f, tall + 0.12f, 0.26f), yaw, 0.5f, true, true);
            foreach (int s in new[] { 0, 180 }) Sign(at + V(0, 0.32f + tall / 2, 0) + Quaternion.Euler(0, yaw + s, 0) * V(0, 0, -0.16f), yaw + s, text, hex, w, tall, on);
        }

        /// Pasture, hay and woods between the runways and the beltway.
        void NorthfieldLand(Transform on)
        {
            bool Clear(float x, float z, float pad) => !NearLongRunway(x, z, pad) && !NearBelt(x, z, pad) && !NearBeltRoad(x, z, pad) && !NearField(x, z, pad) && !NearStrip(x, z, pad) && !NearCircuit(x, z, pad) && !(x > AirW - pad && x < AirE + pad && z < AirN + pad);
            // Fields: a patchwork laid on the lawn, each with its own grass.
            string[] tones = { "#6B8842", "#879450", "#A9A35C", "#7C9A4C", "#5F7F3A" }; var rng = new System.Random(77); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var row in new[] { (1612f, 1800f), (1806f, 1994f), (2000f, 2170f), (2176f, 2250f) })
            {
                var k = new Kit(); float x = -300; while (x < 1500)
                {
                    float w = Mathf.Min(R(170, 330), 1555 - x); if (w < 60) break; k.Ground(Surf.Get("grass", tones[rng.Next(tones.Length)], 1, true), Rect.MinMaxRect(x, row.Item1, x + w - 5, row.Item2), -0.004f, 0.5f); x += w;
                }
                k.Build(on, "Pasture", false, true);
            }
            if (Trees.Material == null) return; var sets = Groves(); int stood = 0;
            void Grove(float x, float z, float pad) { if (!Clear(x, z, pad)) return; Trees.Stand(on, sets[rng.Next(5) == 0 ? 6 : rng.Next(3)], V(x, -0.05f, z), R(0, 360), R(0.85f, 1.25f), "Grove", 0.42f, 0.16f); stood++; }
            // Hedgerows between the fields, a wood in each corner, and a belt of trees out past the beltway.
            foreach (float z in new[] { 1803f, 1997f, 2173f }) for (float x = -290; x < 1540; x += R(26, 74)) Grove(x, z + R(-2, 2), 12);
            for (int i = 0; i < 46; i++) { Grove(R(-310, -120), R(2010, 2340), 14); Grove(R(180, 620), R(2010, 2330), 14); }
            for (float x = -470; x < 1880; x += R(24, 58)) Grove(x, R(BeltNorthZ + 36, BeltNorthZ + 72), 16);
            for (float z = 1450; z < BeltNorthZ; z += R(22, 48)) { Grove(R(-476, -410), z, 14); Grove(R(1886, 1922), z, 14); }
            // Low hills behind them, so the land doesn't stop at a line.
            for (float x = -440; x < 1900; x += 62) Hill(x + R(-12, 12), BeltNorthZ + R(110, 150), R(44, 62), R(9, 17), R(24, 34), rng.Next(1000));
            for (float z = 1640; z < BeltNorthZ + 60; z += 60) Hill(-462 + R(-6, 6), z, R(24, 30), R(8, 14), R(36, 48), rng.Next(1000));
            Debug.Log("[PocketPet] Northfield: " + stood + " groves");
        }
    }
}
