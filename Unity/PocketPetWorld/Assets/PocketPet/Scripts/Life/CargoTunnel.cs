using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The truck tunnel into the airport's cargo yard: south off Cargo Road, down a ramp in an open
    /// cut, under the fence and the east runway, and up another ramp into the yard behind the cargo
    /// hangar. This is only its shape: where the floor is, what's a wall and how the camera fits.
    /// The looks are in TownCargo.cs. s runs from Cargo Road (0) to the yard (End), lat is meters to
    /// the right of the middle going that way. Everything here is lower than the ground, so it's the
    /// one road where the height is negative.
    public static class CargoTunnel
    {
        public const float NorthX = 770, WestZ = 1056, RoadZ = 1290, YardX = 556;
        public const float Half = 5.5f, Wall = 5.9f, Deep = 6.7f, Clear = 5.3f;
        const float R = 34, S1 = RoadZ - (WestZ + R), S2 = S1 + R * Mathf.PI / 2;
        public const float End = S2 + (NorthX - R - YardX);
        const float DownA = 12, DownB = 92, UpA = End - 80, UpB = End;
        /// The part with a roof, runway or grass over it.
        public const float RoofA = 90, RoofB = End - 78;
        public static readonly Rect Area = Rect.MinMaxRect(YardX - 2, WestZ - 9, NorthX + 9, RoadZ);
        /// The two open cuts: holes in every sheet of ground above them.
        public static readonly Rect CutN = Rect.MinMaxRect(NorthX - Wall, RoadZ - RoofA, NorthX + Wall, RoadZ - DownA);
        public static readonly Rect CutW = Rect.MinMaxRect(YardX, WestZ - Wall, YardX + End - RoofB, WestZ + Wall);
        /// The truck yard, and the bit of it the ramp comes up into.
        public static readonly Rect Yard = Rect.MinMaxRect(540, 968, 582.6f, 1049.4f), Mouth = Rect.MinMaxRect(540, 1049, YardX + 1, 1063);

        /// How high the road is at s (0 or below).
        public static float Floor(float s)
        {
            if (s <= DownA || s >= UpB) return 0;
            if (s < DownB) return -Deep * Town.WayEase((s - DownA) / (DownB - DownA));
            return s > UpA ? -Deep * (1 - Town.WayEase((s - UpA) / (UpB - UpA))) : -Deep;
        }

        public static bool Roofed(float s) => s > RoofA && s < RoofB;

        /// Where (x, z) is along the tunnel. False when it's nowhere near.
        public static bool Find(float x, float z, out float s, out float lat)
        {
            s = lat = 0;
            if (x < Area.xMin || x > Area.xMax || z < Area.yMin || z > Area.yMax) return false;
            const float cx = NorthX - R, cz = WestZ + R;
            if (z >= cz) { s = RoadZ - z; lat = NorthX - x; }
            else if (x <= cx) { s = S2 + cx - x; lat = z - WestZ; }
            else { float dx = x - cx, dz = cz - z; s = S1 + R * Mathf.Atan2(dz, dx); lat = R - Mathf.Sqrt(dx * dx + dz * dz); }
            return Mathf.Abs(lat) < 9;
        }

        public static Vector3 At(float s, float lat = 0, float up = 0)
        {
            float y = Floor(s) + up; const float cx = NorthX - R, cz = WestZ + R;
            if (s <= S1) return new Vector3(NorthX - lat, y, RoadZ - s);
            if (s >= S2) return new Vector3(cx - (s - S2), y, WestZ + lat);
            float a = (s - S1) / R; return new Vector3(cx + Mathf.Cos(a) * (R - lat), y, cz - Mathf.Sin(a) * (R - lat));
        }

        public static Vector3 Dir(float s) { var d = At(s + 0.5f) - At(s - 0.5f); d.y = 0; return d.normalized; }

        /// The tunnel's road under (x, z), for something at height fromY. False where the ground is just the ground.
        public static bool GroundY(float x, float z, float fromY, out float y)
        {
            y = 0;
            if (!Find(x, z, out float s, out float lat) || Mathf.Abs(lat) > Wall) return false;
            y = Floor(s);
            return y < -0.001f && (!Roofed(s) || fromY < -2.5f);
        }

        /// Down in it: below the ground, between its walls.
        public static bool In(Vector3 p) => p.y < -0.25f && p.y > -20 && Find(p.x, p.z, out float s, out float lat) && Mathf.Abs(lat) <= Wall && Floor(s) < -0.2f;

        /// Does one of its walls (or the railing round a cut) stop a move?
        public static bool Blocks(Vector3 from, Vector3 to)
        {
            if (!Find(to.x, to.z, out float s, out float lat)) return false;
            bool known = Find(from.x, from.z, out _, out float was);
            if (In(from)) return s > 0 && s < End && Mathf.Abs(lat) > Half - 0.4f && Mathf.Abs(lat) >= Mathf.Abs(was) - 0.01f;
            if (Roofed(s) || Floor(s) > -0.3f || Mathf.Abs(lat) > Wall + 0.5f) return false;
            return !known || Mathf.Abs(was) > Half - 0.2f;      // over the railing
        }

        /// On foot the cuts are off limits.
        public static bool StopsWalk(float x, float z) => Find(x, z, out float s, out float lat) && Mathf.Abs(lat) < Wall + 0.6f && !Roofed(s) && Floor(s) < -0.15f;

        /// The camera stays between the walls, over the road and under the roof.
        public static Vector3 CameraFit(Vector3 car, Vector3 cam)
        {
            if (!In(car) || !Find(car.x, car.z, out float sc, out _)) return cam;
            if (!Find(cam.x, cam.z, out float s, out float lat)) return cam;
            var c = At(s, Mathf.Clamp(lat, -Half + 0.7f, Half - 0.7f)); float floor = c.y;
            c.y = Mathf.Max(cam.y, floor + 0.6f);
            // Under the roof, or behind a car that is: low enough to see in past the edge of it.
            if (Roofed(s)) c.y = Mathf.Min(c.y, floor + Clear - 0.5f);
            else if (Roofed(sc)) c.y = Mathf.Min(c.y, Mathf.Max(floor + 0.6f, Floor(sc) + Clear - 0.5f));
            return c;
        }

        /// Rain and birdsong don't reach in here.
        public static bool Under(Vector3 p) => p.y < -0.5f && Find(p.x, p.z, out float s, out float lat) && Mathf.Abs(lat) < Wall && Roofed(s);

        /// What's left of a sheet of ground once the open cuts, and the jet hatch in the grass, are taken out of it.
        public static List<Rect> Around(Rect r)
        {
            var left = new List<Rect> { r };
            foreach (var c in new[] { CutN, CutW, Town.HatchCut })
            {
                var next = new List<Rect>();
                foreach (var a in left)
                {
                    if (!a.Overlaps(c)) { next.Add(a); continue; }
                    float z0 = Mathf.Max(a.yMin, c.yMin), z1 = Mathf.Min(a.yMax, c.yMax);
                    if (c.yMin > a.yMin) next.Add(Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, c.yMin));
                    if (c.yMax < a.yMax) next.Add(Rect.MinMaxRect(a.xMin, c.yMax, a.xMax, a.yMax));
                    if (c.xMin > a.xMin) next.Add(Rect.MinMaxRect(a.xMin, z0, c.xMin, z1));
                    if (c.xMax < a.xMax) next.Add(Rect.MinMaxRect(c.xMax, z0, a.xMax, z1));
                }
                left = next;
            }
            return left;
        }
    }
}
