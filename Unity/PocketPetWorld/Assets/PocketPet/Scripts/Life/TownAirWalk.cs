using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The ways into the terminal on foot. Each airport garage has a wide doorway in the side facing
    /// the terminal, and from it a covered walkway runs under the Departures deck and over the Arrivals
    /// lanes, straight to doors 400 and 401. A second path brings people in from the economy lots, past
    /// the back of the garages, to doors 404 and 405.
    public partial class Town
    {
        /// Where the two walks cross the terminal's sides (each in line with a door on both of them).
        public const float GarageWalkZ = 666, EconomyWalkZ = 706;
        /// The zebra crossings on the airport's roads: traffic waits while you're on one (WayTraffic).
        public static readonly List<Rect> Crossings = new List<Rect>();
        static readonly Rect EconomyWalkW = Rect.MinMaxRect(112, EconomyWalkZ - 1.6f, 249, EconomyWalkZ + 1.6f), EconomyWalkE = Rect.MinMaxRect(351, EconomyWalkZ - 1.6f, 480, EconomyWalkZ + 1.6f);
        const string WalkBlue = "#2D6CDF";

        /// No bridge piers in the middle of a walk. Before the roads are drawn.
        void KeepWalksClear()
        {
            Crossings.Clear();
            foreach (var z in new[] { GarageWalkZ, EconomyWalkZ }) PierKeepOut.Add(Rect.MinMaxRect(100, z - 3.6f, 500, z + 3.6f));
        }

        void AirWalks(Kit k)
        {
            var slabs = EuroTex.Slabs("#CFCBC2");
            var blue = Shapes.Mat(Shapes.Hex(WalkBlue), 0.35f);
            var glow = Shapes.Glow(Shapes.Hex("#FFF1D0"));
            foreach (int s in new[] { -1, 1 })
            {
                // d = meters out from the middle of the terminal: its wall is at 38, the Arrivals lanes
                // 43 to 51, the Departures deck overhead 54 to 66, the garage's wall at 78.
                Vector3 At(float d, float y, float z) => V(300 + s * d, y, z);
                float outward = s < 0 ? 270 : 90, inward = 360 - outward;
                string side = s < 0 ? "WEST" : "EAST";
                Walk(43, 78, GarageWalkZ, 2.2f); Walk(43, s < 0 ? 188 : 180, EconomyWalkZ, 1.6f);

                // ----- The garage walk: a glass roof on slim posts, lit underneath, as far as the deck.
                foreach (var dz in new[] { -2.35f, 2.35f })
                {
                    for (float d = 67.4f; d < 78; d += 3.4f) { k.Cyl(DarkSteel, At(d, 0, GarageWalkZ + dz), 0.09f, 3.1f, 10); Solids.Add(new Rect(300 + s * d - 0.15f, GarageWalkZ + dz - 0.15f, 0.3f, 0.3f)); }
                    k.Tube(DarkSteel, At(66.8f, 3.1f, GarageWalkZ + dz), At(77.9f, 3.1f, GarageWalkZ + dz), 0.1f, 8);
                    k.Box(blue, At(72.35f, 3.32f, GarageWalkZ + dz * 1.1f), V(11.1f, 0.3f, 0.08f), 0, 0.5f, true, true);
                    // Low lights along the part under the deck.
                    for (float d = 52.4f; d < 67; d += 3.4f) { k.Cyl(DarkSteel, At(d, 0, GarageWalkZ + dz), 0.11f, 0.8f, 10); k.Cyl(glow, At(d, 0.8f, GarageWalkZ + dz), 0.1f, 0.14f, 10); }
                }
                k.Box(AirGlass, At(72.35f, 3.27f, GarageWalkZ), V(11.1f, 0.08f, 5.1f), 0, 0.2f, true, true);
                for (float d = 67.4f; d < 78; d += 3.4f)
                {
                    k.Tube(DarkSteel, At(d, 3.15f, GarageWalkZ - 2.35f), At(d, 3.15f, GarageWalkZ + 2.35f), 0.07f, 6);
                    if (d + 1.7f < 78) k.Box(glow, At(d + 1.7f, 3.18f, GarageWalkZ), V(0.22f, 0.06f, 2.6f), 0, 0.5f, false, true);
                }
                // The blue line carries on from the garage floor to the doors.
                k.Ground(blue, Span(51, 78, GarageWalkZ, 0.18f), 0.052f, 0.5f);
                k.Ground(blue, Span(38.8f, 43, GarageWalkZ, 0.18f), 0.052f, 0.5f);

                // From the front of the garage, along its side, for anyone who came out that way.
                k.Ground(slabs, Rect.MinMaxRect(Mathf.Min(300 + s * 70.4f, 300 + s * 73.4f), 640, Mathf.Max(300 + s * 70.4f, 300 + s * 73.4f), GarageWalkZ - 2.2f), 0.038f, 0.5f);

                // ----- Signs. Toward the terminal, then back to the cars.
                Board(At(66.9f, 4.35f, GarageWalkZ), outward, "TERMINAL " + side + "  ·  ALL DOORS", "#1C2A44", 7.2f);
                Board(At(53.6f, 4.7f, GarageWalkZ), inward, side + " GARAGE", s < 0 ? "#C8372D" : "#0F6E66", 5.2f);
                PostSign(At(74.2f, 0, 641), 180, "TERMINAL\nUP THIS PATH", WalkBlue, 3.0f);
                float lot = s < 0 ? 186.5f : 178.5f;
                PostSign(At(lot, 0, EconomyWalkZ - 2.6f), outward, "WALK TO\nTERMINAL " + side, WalkBlue, 3.2f);
                PostSign(At(81, 0, EconomyWalkZ - 2.6f), outward, "TERMINAL " + side + "\nSTRAIGHT ON", WalkBlue, 3.2f);
                PostSign(At(56, 0, EconomyWalkZ - 2.6f), inward, "ECONOMY " + side, "#1F4FA3", 3.2f);
                for (float d = 64; d < lot; d += 12)
                {
                    var foot = At(d, 0, EconomyWalkZ + 2.1f);
                    if (NearWay(foot.x, foot.z, 0.6f)) continue;
                    k.Cyl(DarkSteel, foot, 0.11f, 0.95f, 10); k.Cyl(glow, foot + V(0, 0.95f, 0), 0.1f, 0.16f, 10);
                }

                Rect Span(float a, float b, float z, float half) => Rect.MinMaxRect(Mathf.Min(300 + s * a, 300 + s * b), z - half, Mathf.Max(300 + s * a, 300 + s * b), z + half);

                // Paving from d0 out to d1, and a zebra wherever a road runs across at street level.
                void Walk(float d0, float d1, float z, float half)
                {
                    float from = d0; bool road = Road(d0 + 0.25f);
                    for (float d = d0 + 0.5f; d <= d1 + 0.01f; d += 0.5f)
                    {
                        bool next = d < d1 && Road(d + 0.25f);
                        if (d < d1 && next == road) continue;
                        if (road)
                        {
                            Crossings.Add(Span(from, d, z, half + 0.8f));
                            for (float q = from + 0.45f; q < d - 0.2f; q += 1.1f) k.Ground(WayPaint, Span(q, q + 0.55f, z, half), 0.078f, 0.5f);
                        }
                        else k.Ground(slabs, Span(from, d, z, half), 0.04f, 0.5f);
                        from = d; road = next;
                    }
                    bool Road(float d) { foreach (var h in WaysAt(300 + s * d, z, 0, hitsA)) if (h.H < 0.3f) return true; return false; }
                }
            }

            // A lit board hung across the way, white letters, with a rail over it.
            void Board(Vector3 at, float yaw, string text, string color, float w)
            {
                Sign(at, yaw, text, color, w, 0.95f, AirRoot);
                foreach (var e in new[] { -1, 1 }) k.Cyl(DarkSteel, V(at.x, 0, at.z + e * (w / 2 + 0.15f)), 0.09f, at.y + 0.6f, 8);
                k.Tube(DarkSteel, V(at.x, at.y + 0.55f, at.z - w / 2 - 0.15f), V(at.x, at.y + 0.55f, at.z + w / 2 + 0.15f), 0.07f, 8);
            }
            void PostSign(Vector3 at, float yaw, string text, string color, float w)
            {
                Sign(at + V(0, 2.5f, 0), yaw, text, color, w, 1.15f, AirRoot);
                k.Cyl(Pole, at, 0.08f, 2.0f, 8);
                Solids.Add(new Rect(at.x - 0.2f, at.z - 0.2f, 0.4f, 0.4f));
            }
        }

        /// The airport garages, inside: a blue line on every floor to the elevator, on the street floor
        /// from the elevator to the doorway toward the terminal, and signs over it all the way.
        void GarageToTerminal(Kit k, Transform parent, ParkingGarage g)
        {
            const float H = ParkingGarage.H, W = ParkingGarage.W;
            int s = g.Side; float door = (ParkingGarage.SideDoor.x + ParkingGarage.SideDoor.y) / 2, wide = ParkingGarage.SideDoor.y - ParkingGarage.SideDoor.x;
            float wall = s > 0 ? W : 0, lane = s > 0 ? W - 4.4f : 4.4f, line = 6.75f;
            float toward = s > 0 ? 90 : 270, back = 360 - toward;
            var blue = Shapes.Mat(Shapes.Hex(WalkBlue), 0.4f); var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.3f);
            var glow = Shapes.Glow(Shapes.Hex("#CFE2FF"));
            void Strip(float x0, float z0, float x1, float z1, float y) => k.Face(blue, g.World(x0, y, z0), g.World(x0, y, z1), g.World(x1, y, z1), g.World(x1, y, z0), Vector2.one * 0.5f);
            void Chevron(float x, float z, Vector2 dir, float y)
            {
                Vector3 L(float along, float across) { var q = new Vector2(x, z) + dir * along + new Vector2(dir.y, -dir.x) * across; return g.World(q.x, y, q.y); }
                k.Tri(white, L(-0.3f, -0.36f), L(0.42f, 0), L(-0.3f, 0.36f), Vector2.zero, Vector2.up, Vector2.right);
            }
            for (int l = 0; l < g.Levels; l++)
            {
                float y = l * H + (l == 0 ? 0.052f : 0.018f);
                Strip(21.5f, ParkingGarage.Shaft.yMax + 0.1f, 22.5f, line + 0.5f, y);
                if (l > 0)
                {
                    Strip(5, line - 0.5f, 39, line + 0.5f, y);
                    for (float x = 7; x < 38; x += 5) if (Mathf.Abs(x - 22) > 1) Chevron(x, line, x < 22 ? Vector2.right : Vector2.left, y + 0.006f);
                    Sign(g.World(22, l * H + 3.12f, ParkingGarage.Shaft.yMax + 0.16f), 0, "TERMINAL: DOWN TO STREET", WalkBlue, 3.6f, 0.44f, parent);
                    if (l < g.Levels - 1)
                        foreach (var (x, yaw) in new[] { (11f, 270f), (33f, 90f) }) Sign(g.World(x, l * H + 3.1f, line), yaw, "ELEVATOR  ·  TERMINAL", WalkBlue, 3.0f, 0.55f, parent);
                    continue;
                }
                Strip(Mathf.Min(22, lane) - 0.5f, line - 0.5f, Mathf.Max(22, lane) + 0.5f, line + 0.5f, y);
                Strip(lane - 0.5f, line + 0.5f, lane + 0.5f, door + 0.5f, y);
                Strip(Mathf.Min(lane, wall), door - 0.5f, Mathf.Max(lane, wall), door + 0.5f, y);
                for (float d = 3; d < Mathf.Abs(lane - 22) - 1; d += 4) Chevron(22 + s * d, line, new Vector2(s, 0), y + 0.006f);
                Chevron(lane, 10.4f, Vector2.up, y + 0.006f); Chevron(wall - s * 2, door, new Vector2(s, 0), y + 0.006f);
                Sign(g.World(22, 3.05f, 9.4f), 180, s > 0 ? "TERMINAL  >>" : "<<  TERMINAL", WalkBlue, 3.6f, 0.7f, parent);
                Sign(g.World(22 + s * 9, 3.05f, line), back, "TERMINAL", WalkBlue, 2.6f, 0.6f, parent);
                Sign(g.World(lane, 3.05f, line + 1.4f), 180, s > 0 ? "TERMINAL  >>" : "<<  TERMINAL", WalkBlue, 3.0f, 0.6f, parent);
            }
            // The doorway: a deep blue frame, lit round the inside, no door to open.
            foreach (var z in new[] { ParkingGarage.SideDoor.x, ParkingGarage.SideDoor.y })
            {
                float o = z < door ? -0.2f : 0.2f;
                k.Block(blue, g.World(wall, 0, z + o), V(0.9f, 3.3f, 0.4f), 0, 0.4f);
                k.Block(glow, g.World(wall, 0.1f, z - o * 0.05f), V(0.5f, 2.75f, 0.04f), 0, 0.4f);
            }
            k.Box(blue, g.World(wall, 3.1f, door), V(0.9f, 0.5f, wide + 0.8f), 0, 0.4f, true, true);
            k.Box(glow, g.World(wall, 2.84f, door), V(0.5f, 0.04f, wide - 0.1f), 0, 0.4f, false, true);
            Sign(g.World(wall - s * 0.52f, 3.1f, door), back, "TO THE TERMINAL", WalkBlue, 2.9f, 0.44f, parent);
            Sign(g.World(wall + s * 0.52f, 3.1f, door), toward, "PARKING  ·  ELEVATOR", "#2A2E36", 2.9f, 0.44f, parent);
        }
    }
}
