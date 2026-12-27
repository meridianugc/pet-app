using UnityEngine;

namespace PocketPet
{
    /// Eastgate Field: open prairie north of the old city edge, between the F1 circuit and the
    /// beltway's east side, reached by Eastgate Boulevard running on north past the I-25 stack.
    /// Town lays out what never changes (the road in, the fence, the ground, the map); the
    /// buildings, runway and planes for each stage (an overgrown strip for sale, your own grass
    /// strip, Eastgate Regional, Eastgate International) are built by Life.ApplyField.
    public partial class Town
    {
        /// The fenced field and the line the runway runs along (north-south). The south fence stands
        /// between Airfield Road (z 650) and the buildings (z 672): the road must stay outside it.
        public const float FieldX0 = 1578, FieldX1 = 1784, FieldZ0 = 662, FieldZ1 = 2190, FieldRunX = 1728, FieldRoadZ = 650;
        /// The door every stage's front building opens at, on the south side facing the road.
        public static readonly Vector3 FieldDoor = new Vector3(1640, 0, 672), FieldStand = new Vector3(1640, 0, 670.6f);
        /// The bite out of its west side where the railroad's tunnel is.
        const float FieldBiteX = 1648, FieldBite0 = 1262, FieldBite1 = 1336;
        public static Rect FieldArea => Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldZ1);

        public static bool NearField(float x, float z, float pad) =>
            (x > FieldX0 - pad && x < FieldX1 + pad && z > FieldZ0 - 60 - pad && z < FieldZ1 + pad) ||
            (Mathf.Abs(x - EastgateX) < 10 + pad && z > NorthZ - 20 && z < FieldRoadZ + 10 + pad) ||
            (x > FieldX1 - pad && x < EastgateX + pad && Mathf.Abs(z - FieldRoadZ) < 10 + pad);

        public const float FieldGasX = 1820;

        void FieldRoads()
        {
            // Eastgate Boulevard carries on north past the I-25 stack and turns west into the field.
            var eg = Roads.Find(r => r.Name == "Eastgate Boulevard");
            // Each is one road all the way, past the field to Exit 84 and to Circuit Road: a road in two
            // pieces gets no lane lines, and the GPS can't cross the seam.
            if (eg != null) eg.To = Exit84Z;
            Roads.Add(new Road { Name = "Airfield Road", Horizontal = true, At = FieldRoadZ, From = CircuitRdX, To = EastgateX, Width = 10 });
        }

        /// The no-go land north of the old edge east of the circuit, with the field and its road cut out of it.
        void FieldSolids(float z0, float xMax, float zMax)
        {
            float rw = 7.5f;
            Limit(Rect.MinMaxRect(1398, z0, FieldX0, zMax));                                   // between the circuit and the field
            Limit(Rect.MinMaxRect(FieldX0, z0, FieldGasX - 14, FieldRoadZ - rw));             // south of the road, west of the boulevard...
            Limit(Rect.MinMaxRect(FieldGasX - 14, z0, FieldGasX + 14, FieldRoadZ - 23));      // ...with room for the gas station on the way in
            Limit(Rect.MinMaxRect(FieldGasX + 14, z0, EastgateX - rw, FieldRoadZ - rw - 8));      // room to cut the corner
            Limit(Rect.MinMaxRect(EastgateX + rw, z0, xMax, zMax));                             // east of the boulevard
            Limit(Rect.MinMaxRect(FieldX1, FieldRoadZ + rw, EastgateX + rw, zMax));            // under the beltway, north of the road (OpenBeltRoads cuts the boulevard through it)
            Limit(Rect.MinMaxRect(FieldX0, FieldBite0, FieldBiteX, FieldBite1));                  // over the railroad tunnel
            Limit(Rect.MinMaxRect(FieldX0, FieldZ1, FieldX1, zMax));                           // north of the fence
        }

        void EastgateField()
        {
            var g = new GameObject("Eastgate Field grounds").transform; g.SetParent(root, false);
            var k = new Kit();
            // Prairie grass inside the fence, and a gravel verge along the road in.
            foreach (var r in new[] { Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldBite0), Rect.MinMaxRect(FieldBiteX, FieldBite0, FieldX1, FieldBite1), Rect.MinMaxRect(FieldX0, FieldBite1, FieldX1, FieldZ1) }) k.Ground(Look.Lawn(0.3f), r, 0.004f);
            k.Ground(Sf("gravel", "#A79D8C"), Rect.MinMaxRect(FieldX0, FieldRoadZ + 5, FieldX1, FieldZ0), 0.006f);
            // Chain-link fence round the field: posts, rails and wire you can see through, in lengths
            // so what's behind you isn't drawn.
            var post = Pt("#8E9396", 0.6f); var wire = Pt("#A9AFB2", 0.5f);
            void Fence(float ax, float az, float bx, float bz)
            {
                var a = V(ax, 0, az); var b = V(bx, 0, bz); var d = b - a; float len = d.magnitude; var n = d / len;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                for (float t0 = 0; t0 < len - 0.01f; t0 += 96)
                {
                    float t1 = Mathf.Min(t0 + 96, len), l = t1 - t0; var c = a + n * ((t0 + t1) / 2); var f = new Kit();
                    foreach (float h in new[] { 0.12f, 0.6f, 1.08f, 1.56f, 2.04f }) f.Box(wire, c + V(0, h, 0), V(0.02f, 0.02f, l), yaw, 0.5f, false);
                    foreach (float h in new[] { 2.4f, 2.62f }) f.Box(post, c + V(0, h, 0), V(0.05f, 0.05f, l), yaw, 0.5f, false);
                    for (float t = t0; t <= t1 + 0.01f; t += 3.2f) f.Cyl(post, a + n * t, 0.045f, 2.7f, 6);
                    for (float t = t0; t < t1; t += 0.8f) f.Box(wire, a + n * t + V(0, 1.25f, 0), V(0.018f, 2.3f, 0.018f), yaw, 0.5f, false);
                    f.Build(g, "Field fence", false, true);
                }
                Solids.Add(Rect.MinMaxRect(Mathf.Min(ax, bx) - 0.2f, Mathf.Min(az, bz) - 0.2f, Mathf.Max(ax, bx) + 0.2f, Mathf.Max(az, bz) + 0.2f));
            }
            Fence(FieldX0, FieldZ0, FieldX0, FieldBite0); Fence(FieldX0, FieldBite0, FieldBiteX, FieldBite0); Fence(FieldBiteX, FieldBite0, FieldBiteX, FieldBite1); Fence(FieldX0, FieldBite1, FieldBiteX, FieldBite1); Fence(FieldX0, FieldBite1, FieldX0, FieldZ1); Fence(FieldX0, FieldZ1, FieldX1, FieldZ1); Fence(FieldX1, FieldZ0, FieldX1, FieldZ1);
            // The south fence has two openings: the front of the buildings (x 1600-1680) and the service gate by the runway.
            Fence(FieldX0, FieldZ0, 1598, FieldZ0); Fence(1682, FieldZ0, 1752, FieldZ0); Fence(1766, FieldZ0, FieldX1, FieldZ0);
            // A forecourt in front of the buildings, between the road and the fence.
            k.Ground(Look.Concrete(0.4f), Rect.MinMaxRect(1598, FieldRoadZ + 5, 1682, FieldZ0 + 14), 0.012f);
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(1752, FieldRoadZ + 5, 1766, FieldZ0 + 14), 0.011f);
            FieldGate(k, g);
            k.Build(g, "Field gate and ground", true, true);
            Parking.Add(Rect.MinMaxRect(1600, FieldRoadZ + 6, 1624, FieldRoadZ + 18));
            Sign(V(1760, 2.2f, FieldZ0 - 0.3f), 180, "AIRSIDE  ·  AUTHORIZED ONLY", "#B3261E", 4.4f, 0.5f, g);
            Map.Add((Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldZ1), Shapes.Hex("#9DB98A"), 1));
            Map.Add((Rect.MinMaxRect(FieldRunX - 12, FieldZ0 + 38, FieldRunX + 12, FieldZ1 - 24), Shapes.Hex("#6E7486"), 2));
            Pins.Add((new Vector2(1660, 720), Shapes.Hex("#2D6CDF"), "Eastgate Field"));
        }

        /// The way in: brick gateposts with lamps either side of the forecourt, a low name wall by
        /// the road and signs on the boulevard, so you know what the hangars belong to.
        void FieldGate(Kit k, Transform g)
        {
            var brick = Sf("brick", "#9A5B45"); var cap = Sf("concrete", "#D8D3C8"); var steel = Pt("#2E3640", 0.5f); var lamp = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            foreach (float x in new[] { 1598f, 1682f })
            {
                var at = V(x, 0, FieldZ0); k.Box(brick, at + V(0, 1.45f, 0), V(1.1f, 2.9f, 1.1f)); k.Box(cap, at + V(0, 3.0f, 0), V(1.4f, 0.2f, 1.4f), 0, 0.5f, true, true);
                k.Cyl(steel, at + V(0, 3.1f, 0), 0.12f, 0.2f, 8); k.Dome(lamp, at + V(0, 3.3f, 0), 0.26f, 0.42f, 12, 4); Solids.Add(new Rect(x - 0.6f, FieldZ0 - 0.6f, 1.2f, 1.2f));
            }
            // The name wall, facing the road on the grass between the gate and the runway.
            var w = V(1700, 0, FieldZ0 - 2.6f); k.Box(brick, w + V(0, 0.75f, 0), V(13, 1.5f, 0.6f)); k.Box(cap, w + V(0, 1.55f, 0), V(13.4f, 0.14f, 0.9f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { k.Box(brick, w + V(e * 6.8f, 1.05f, 0), V(0.9f, 2.1f, 0.9f)); k.Box(cap, w + V(e * 6.8f, 2.18f, 0), V(1.15f, 0.16f, 1.15f), 0, 0.5f, true, true); }
            Sign(w + V(0, 0.8f, -0.36f), 180, "EASTGATE FIELD", "#1F4FA3", 9, 0.95f, g); Solids.Add(new Rect(w.x - 7.3f, w.z - 0.5f, 14.6f, 1));
            // At the corner of the boulevard.
            GroundSign(V(EastgateX - 9, 0, FieldRoadZ - 30), 180, "EASTGATE FIELD\nTURN LEFT"); GroundSign(V(EastgateX - 9, 0, FieldRoadZ + 30), 0, "EASTGATE FIELD\nTURN RIGHT");
        }
    }
}
