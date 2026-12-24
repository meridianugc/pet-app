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
        /// The fenced field and the line the runway runs along (north-south).
        public const float FieldX0 = 1578, FieldX1 = 1784, FieldZ0 = 608, FieldZ1 = 1236, FieldRunX = 1728, FieldRoadZ = 650;
        /// The door every stage's front building opens at, on the south side facing the road.
        public static readonly Vector3 FieldDoor = new Vector3(1640, 0, 672), FieldStand = new Vector3(1640, 0, 670.6f);
        public static Rect FieldArea => Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldZ1);

        public static bool NearField(float x, float z, float pad) =>
            (x > FieldX0 - pad && x < FieldX1 + pad && z > FieldZ0 - 60 - pad && z < FieldZ1 + pad) ||
            (Mathf.Abs(x - EastgateX) < 10 + pad && z > NorthZ - 20 && z < FieldRoadZ + 10 + pad) ||
            (x > FieldX1 - pad && x < EastgateX + pad && Mathf.Abs(z - FieldRoadZ) < 10 + pad);

        void FieldRoads()
        {
            // Eastgate Boulevard carries on north past the I-25 stack and turns west into the field.
            var eg = Roads.Find(r => r.Name == "Eastgate Boulevard");
            if (eg != null) eg.To = FieldRoadZ;
            Roads.Add(new Road { Name = "Airfield Road", Horizontal = true, At = FieldRoadZ, From = 1600, To = EastgateX, Width = 10 });
        }

        /// The no-go land north of the old edge east of the circuit, with the field and its road cut out of it.
        void FieldSolids(float z0, float xMax, float zMax)
        {
            float rw = 7.5f;
            Solids.Add(Rect.MinMaxRect(1398, z0, FieldX0, zMax));                                   // between the circuit and the field
            Solids.Add(Rect.MinMaxRect(FieldX0, z0, EastgateX - rw, FieldRoadZ - rw));             // south of the field, west of the boulevard
            Solids.Add(Rect.MinMaxRect(EastgateX + rw, z0, xMax, zMax));                             // east of the boulevard
            Solids.Add(Rect.MinMaxRect(FieldX1, FieldRoadZ + rw, EastgateX + rw, zMax));            // under the beltway, north of the road
            Solids.Add(Rect.MinMaxRect(FieldX0, FieldZ1, FieldX1, zMax));                           // north of the fence
            Solids.Add(Rect.MinMaxRect(FieldX0, FieldRoadZ - rw, 1600 - 5, FieldZ0));               // the west end of the road
        }

        void EastgateField()
        {
            var g = new GameObject("Eastgate Field grounds").transform; g.SetParent(root, false);
            var k = new Kit();
            // Prairie grass inside the fence, and a gravel verge along the road in.
            k.Ground(Look.Lawn(0.3f), Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldZ1), 0.004f);
            k.Ground(Sf("gravel", "#A79D8C"), Rect.MinMaxRect(FieldX0, FieldRoadZ + 5, FieldX1, FieldZ0), 0.006f);
            // Chain-link fence round the field with a gate where the road comes in.
            var post = Pt("#8E9396", 0.6f); var mesh = Shapes.Mat(new Color(0.55f, 0.58f, 0.6f, 0.45f), 0.6f);
            void Fence(float ax, float az, float bx, float bz)
            {
                var a = V(ax, 0, az); var b = V(bx, 0, bz); var d = b - a; float len = d.magnitude; var n = d / len;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                k.Box(mesh, (a + b) / 2 + V(0, 1.1f, 0), V(0.03f, 2.2f, len), yaw, 0.5f, false);
                k.Tube(post, a + V(0, 2.2f, 0), b + V(0, 2.2f, 0), 0.03f, 5, false);
                for (float t = 0; t <= len + 0.01f; t += 3.2f) k.Cyl(post, a + n * t, 0.045f, 2.4f, 6);
                Solids.Add(Rect.MinMaxRect(Mathf.Min(ax, bx) - 0.2f, Mathf.Min(az, bz) - 0.2f, Mathf.Max(ax, bx) + 0.2f, Mathf.Max(az, bz) + 0.2f));
            }
            Fence(FieldX0, FieldZ0, FieldX0, FieldZ1); Fence(FieldX0, FieldZ1, FieldX1, FieldZ1); Fence(FieldX1, FieldZ0, FieldX1, FieldZ1);
            // The south fence has two openings: the front of the buildings (x 1600-1680) and the service gate by the runway.
            Fence(FieldX0, FieldZ0, 1598, FieldZ0); Fence(1682, FieldZ0, 1752, FieldZ0); Fence(1766, FieldZ0, FieldX1, FieldZ0);
            // A forecourt in front of the buildings, between the road and the fence.
            k.Ground(Look.Concrete(0.4f), Rect.MinMaxRect(1598, FieldRoadZ + 5, 1682, FieldZ0 + 70), 0.012f);
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(1752, FieldRoadZ + 5, 1766, FieldZ0 + 6), 0.011f);
            k.Build(g, "Field fence and ground");
            Parking.Add(Rect.MinMaxRect(1600, FieldRoadZ + 6, 1624, FieldRoadZ + 18));
            Sign(V(1760, 2.2f, FieldZ0 - 0.3f), 180, "AIRSIDE  ·  AUTHORIZED ONLY", "#B3261E", 4.4f, 0.5f, g);
            Map.Add((Rect.MinMaxRect(FieldX0, FieldZ0, FieldX1, FieldZ1), Shapes.Hex("#9DB98A"), 1));
            Map.Add((Rect.MinMaxRect(FieldRunX - 12, FieldZ0 + 40, FieldRunX + 12, FieldZ1 - 24), Shapes.Hex("#6E7486"), 2));
            Pins.Add((new Vector2(1660, 720), Shapes.Hex("#2D6CDF"), "Eastgate Field"));
        }
    }
}
