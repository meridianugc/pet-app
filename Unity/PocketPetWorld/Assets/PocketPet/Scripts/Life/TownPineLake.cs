using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pine Lake State Park, in the high valley north of Pinecrest off US 287 (Lakeshore Road): the lake with a
    /// frozen bay of ice-fishing huts, the ranger station and lot, the boathouse and dock, rental A-frames on
    /// the west shore, the campground on the east shore and the loop trail round it all.
    /// It's a Place: Far is every building, the lake and the trail; Near is the small stuff round them.
    public partial class Town
    {
        // The open water ends here; north of it the bay is frozen and you can walk out to the huts.
        public const float PineLakeOpenZ = 1118;
        static readonly Vector2 PineLakeDock = new Vector2(-1100, 1056);
        const float PineLakeDockEnd = 1080;
        static readonly Rect PineLakeCamp = Rect.MinMaxRect(-1046, 1060, -1012, 1150);
        static readonly Rect PineLakeLot = Rect.MinMaxRect(-1125, 1014, -1100, 1040);
        public static readonly Vector3 PineLakeRanger = new Vector3(-1139, 0, 1028);
        static readonly Vector3 PineLakeBoathouse = new Vector3(-1080, 0, 1052);
        static readonly float[] PineLakeAFrameZ = { 1075, 1100, 1125 };
        static readonly float[] PineLakeHutX = { -1166, -1146, -1124, -1102, -1082 };

        /// Places in the valleys that firs keep off (filled while the roads are laid, before the forest grows).
        public static readonly List<Rect> ValleyClear = new List<Rect>();
        static bool InValleyClear(float x, float z) { var q = new Vector2(x, z); foreach (var r in ValleyClear) if (r.Contains(q)) return true; return false; }

        static Vector3 LakeAt(float a, float k, float y) => new Vector3(PineLakeC.x + Mathf.Cos(a) * PineLakeR.x * k, y, PineLakeC.y + Mathf.Sin(a) * PineLakeR.y * k);

        /// Roads step: what firs keep off, and the place itself.
        void PineLakeRoads()
        {
            var c = PineLakeC; var r = PineLakeR;
            for (float x = -r.x * 1.25f; x < r.x * 1.25f; x += 8)
            {
                float hz = r.y * 1.25f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((x + 4) / (r.x * 1.25f), 2)));
                ValleyClear.Add(Rect.MinMaxRect(c.x + x, c.y - hz - 4, c.x + x + 8, c.y + hz + 4));
            }
            ValleyClear.Add(Grow(PineLakeCamp, 6)); ValleyClear.Add(Grow(PineLakeLot, 6));
            ValleyClear.Add(Rect.MinMaxRect(PineLakeRanger.x - 16, PineLakeRanger.z - 12, PineLakeRanger.x + 4, PineLakeRanger.z + 12));
            ValleyClear.Add(Rect.MinMaxRect(PineLakeBoathouse.x - 12, PineLakeBoathouse.z - 14, PineLakeBoathouse.x + 12, PineLakeBoathouse.z + 4));
            ValleyClear.Add(Rect.MinMaxRect(-1240, 1062, -1212, 1138));
            Places.Add(new PocketPet.Place { Id = "Pine Lake State Park", Area = Rect.MinMaxRect(-1240, 1010, -1008, 1160), Far = PineLakeFar, Near = PineLakeNear });
        }

        static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        IEnumerator PineLakeFar(Transform holder)
        {
            var keep = pineRoot; pineRoot = holder;
            var c = PineLakeC; var rr = PineLakeR;
            // The water, a rim of shore ice, and the frozen bay to the north.
            var water = new MB(); var rim = new MB(); var bay = new MB();
            const int Seg = 72;
            Vector3 Cl(Vector3 p, float lo, float hi) { p.z = Mathf.Clamp(p.z, lo, hi); return p; }
            for (int i = 0; i < Seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / Seg, a1 = (i + 1) * Mathf.PI * 2 / Seg;
                water.Quad(Cl(LakeAt(a0, 0, 0.05f), -1e9f, PineLakeOpenZ), Cl(LakeAt(a0, 0.9f, 0.05f), -1e9f, PineLakeOpenZ), Cl(LakeAt(a1, 0.9f, 0.05f), -1e9f, PineLakeOpenZ), Cl(LakeAt(a1, 0, 0.05f), -1e9f, PineLakeOpenZ));
                rim.Quad(LakeAt(a0, 0.88f, 0.07f), LakeAt(a0, 0.99f, 0.07f), LakeAt(a1, 0.99f, 0.07f), LakeAt(a1, 0.88f, 0.07f));
                bay.Quad(Cl(LakeAt(a0, 0, 0.09f), PineLakeOpenZ - 1.5f, 1e9f), Cl(LakeAt(a0, 0.9f, 0.09f), PineLakeOpenZ - 1.5f, 1e9f), Cl(LakeAt(a1, 0.9f, 0.09f), PineLakeOpenZ - 1.5f, 1e9f), Cl(LakeAt(a1, 0, 0.09f), PineLakeOpenZ - 1.5f, 1e9f));
            }
            Emit(water, Surf.Water("#1F5468", 0.5f), "Pine Lake water", false, holder);
            Emit(rim, Shapes.Mat(Shapes.Hex("#DDEBF3"), 0.7f), "Pine Lake shore ice", false, holder);
            Emit(bay, Shapes.Mat(Shapes.Hex("#E6F0F6"), 0.75f), "Pine Lake frozen bay", false, holder);
            yield return null;
            // You can't walk or drive into open water, except out along the dock.
            for (float x = c.x - rr.x; x < c.x + rr.x; x += 4)
            {
                float xm = Mathf.Clamp(x + 2, c.x - rr.x + 0.1f, c.x + rr.x - 0.1f);
                float hz = rr.y * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((xm - c.x) / rr.x, 2))) - 1.0f;
                if (hz <= 0) continue;
                float x1 = Mathf.Min(x + 4, c.x + rr.x), z0 = c.y - hz, z1 = Mathf.Min(c.y + hz, PineLakeOpenZ);
                if (z1 <= z0) continue;
                float dx0 = PineLakeDock.x - 1.4f, dx1 = PineLakeDock.x + 1.4f;
                if (x1 <= dx0 || x >= dx1) { Solids.Add(Rect.MinMaxRect(x, z0, x1, z1)); }
                else
                {
                    if (x < dx0) Solids.Add(Rect.MinMaxRect(x, z0, dx0, z1));
                    if (x1 > dx1) Solids.Add(Rect.MinMaxRect(dx1, z0, x1, z1));
                    Solids.Add(Rect.MinMaxRect(Mathf.Max(x, dx0), PineLakeDockEnd - 0.3f, Mathf.Min(x1, dx1), z1));
                }
                Map.Add((Rect.MinMaxRect(x, c.y - hz, x1, c.y + hz), Shapes.Hex(c.y + hz > PineLakeOpenZ ? "#5C9FC4" : "#4F93C0"), 2));
            }
            yield return null;
            // The loop trail round the shore, packed snow and gravel.
            var trail = new Kit { Chart = true }; var grit = Surf.Get("gravel", "#B9B2A6");
            const int T = 120; const float Tk = 1.12f;
            for (int i = 0; i < T; i++)
            {
                float a0 = i * Mathf.PI * 2 / T, a1 = (i + 1) * Mathf.PI * 2 / T;
                Vector3 P(float a, float d) { var p = LakeAt(a, Tk, 0.03f); var o = new Vector3(Mathf.Cos(a) / rr.x, 0, Mathf.Sin(a) / rr.y).normalized; return p + o * d; }
                trail.Quad(grit, P(a0, -0.8f), P(a0, 0.8f), P(a1, 0.8f), P(a1, -0.8f), new Vector2(0, i * 0.6f), new Vector2(0.5f, i * 0.6f), new Vector2(0.5f, (i + 1) * 0.6f), new Vector2(0, (i + 1) * 0.6f));
            }
            trail.Build(holder, "Pine Lake Loop Trail", false, true);
            yield return null;
            // The ranger station by the road, and its lot.
            Look.Ground(holder, PineLakeLot, 0.008f, Surf.Get("gravel", "#A39A8C"), "Ranger station lot");
            LogBuilding(PineLakeRanger, 90, 12, 8, 3.6f, "#6B4A33", "#2F4F3E", 0, "Pine Lake Ranger Station", "#3E6B4F");
            Sign(PineLakeRanger + V(5.5f, 2.2f, -12), 90, "PINE LAKE STATE PARK", "#3E6B4F", 5.2f, 1.0f, holder);
            foreach (var dz in new[] { -14.4f, -9.6f }) Shapes.Box(holder, PineLakeRanger + V(5.5f, 1.1f, dz), V(0.24f, 2.2f, 0.24f), PineTrim, "Sign post");
            yield return null;
            // The boathouse and its dock out over the water.
            Cabin(PineLakeBoathouse, 0, 13, 9, 3.8f, "#7A5236", "#8B2E2A", "Pine Lake Boathouse", "#5A3E2B");
            float dHalf = (PineLakeDockEnd - PineLakeDock.y) / 2; var dm = V(PineLakeDock.x, 0, (PineLakeDockEnd + PineLakeDock.y) / 2);
            Place(dm, dHalf + 6, "Pine Lake dock", (k, snow, lit) =>
            {
                var plank = Surf.Get("timber", "#94744F", 0.8f); for (float z = -dHalf; z < dHalf; z += 0.24f) k.Box(plank, V(0, 0.27f, z + 0.12f), V(2.8f, 0.07f, 0.215f), 0, 0.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(PineTrim, V(s * 1.25f, 0.16f, 0), V(0.14f, 0.18f, dHalf * 2)); int i = 0;
                    for (float z = -dHalf + 0.3f; z < dHalf; z += 2.6f, i++) { k.Tube(Hewn, V(s * 1.45f, -1.6f, z), V(s * 1.45f, i % 3 == 0 ? 1.25f : 0.75f, z), 0.12f, 9); snow.Heap(V(s * 1.45f, i % 3 == 0 ? 1.24f : 0.74f, z), 0.15f, 0.12f, 1, 0, 8, 4, 0); }
                }
                k.Box(plank, V(4.2f, 0.27f, dHalf - 3), V(5.6f, 0.07f, 2.4f), 0, 0.5f);
                PineLamp(k, snow, lit, V(1.2f, 0.3f, -dHalf + 0.8f), V(-1, 0, 0));
                PineLamp(k, snow, lit, V(-1.2f, 0.3f, dHalf - 0.8f), V(1, 0, 0));
            }, n =>
            {
                Canoe(n, V(-2.6f, 0.15f, -dHalf + 7), 0, "#2E6B8C", false); Canoe(n, V(2.6f, 0.15f, -dHalf + 11), 0, "#B3342B", false);
                var ring = V(1.45f, 0.75f, 0.3f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; n.Tube(Pt(i % 3 == 0 ? "#C8322E" : "#F4F1EA", 0.5f), ring + V(0.12f, Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.3f), ring + V(0.12f, Mathf.Sin(b) * 0.3f, Mathf.Cos(b) * 0.3f), 0.055f, 7, false); }
            });
            Place(PineLakeBoathouse + V(-12, 0, 6), 8, "Pine Lake canoe rack", (k, snow, lit) =>
            {
                foreach (var z in new[] { -1.5f, 1.5f }) { foreach (var x in new[] { -0.7f, 0.7f }) k.Tube(Hewn, V(x, 0, z), V(x, 1.9f, z), 0.08f, 8); foreach (var y in new[] { 0.45f, 1.1f, 1.75f }) k.Tube(Hewn, V(-0.9f, y, z), V(0.9f, y, z), 0.06f, 7); }
                string[] hex = { "#B3342B", "#2E6B8C", "#2F7A4B" }; for (int i = 0; i < 3; i++) Canoe(k, V(0, 0.52f + i * 0.65f, 0), 0, hex[i], true); snow.Heap(V(0, 2.2f, 0), 0.4f, 0.12f, 5, 0, 14, 4);
            });
            Solids.Add(new Rect(PineLakeBoathouse.x - 13, PineLakeBoathouse.z + 4, 2, 4.6f));
            yield return null;
            // Rental A-frames on the west shore, facing the water.
            string[] walls = { "#8A5A36", "#6E4A30", "#9E3B2F" };
            for (int i = 0; i < PineLakeAFrameZ.Length; i++) { AFrame(V(-1222, 0, PineLakeAFrameZ[i]), 90, walls[i]); yield return null; }
            // The ice-fishing huts out on the frozen bay.
            string[] huts = { "#B3342B", "#2E6B8C", "#D9A441", "#3E6B4F", "#5A3E2B" };
            for (int i = 0; i < PineLakeHutX.Length; i++)
            {
                var at = V(PineLakeHutX[i], 0.09f, PineLakeOpenZ + 9 + (i % 2) * 6); string hex = huts[i]; int seed = i;
                Place(at, 4, "Ice-fishing hut", (k, snow, lit) =>
                {
                    var board = Surf.Get("boards", hex); var trim = Surf.Get("timber", "#3A2A1E");
                    k.Box(board, V(0, 1.05f, 0), V(2.0f, 2.1f, 2.4f), 0, 0.5f, false, false);
                    foreach (int e in new[] { -1, 1 }) k.Box(trim, V(e * 1.02f, 1.05f, 0), V(0.08f, 2.14f, 2.44f), 0, 0.5f, false, false);
                    k.Box(Surf.Get("corrugated", "#8E949A"), V(0, 2.22f, 0), V(2.3f, 0.12f, 2.7f), 0, 0.5f);
                    k.Box(Pt("#2B2A28", 0.6f), V(0, 1.45f, -1.21f), V(0.6f, 0.5f, 0.04f));
                    k.Box(trim, V(0.6f, 0.95f, -1.22f), V(0.7f, 1.8f, 0.05f));
                    k.Tube(PineIron, V(-0.6f, 2.2f, 0.6f), V(-0.6f, 2.9f, 0.6f), 0.06f, 8);
                    snow.Heap(V(0, 2.3f, 0), 1.1f, 0.18f, 1.2f, 0, 12, 4);
                    for (int s = 0; s < 4; s++) snow.Heap(V(Mathf.Cos(s * 1.57f + seed) * 1.5f, 0, Mathf.Sin(s * 1.57f + seed) * 1.7f), 0.7f, 0.25f, 1.4f, s * 90, 10, 4);
                });
                Solids.Add(new Rect(at.x - 1.1f, at.z - 1.3f, 2.2f, 2.6f));
                PineSmokes.Add(at + V(-0.6f, 3.0f, 0.6f));
            }
            yield return null;
            // The campground: a gravel loop and eight sites up the east shore.
            var camp = PineLakeCamp;
            Look.Ground(holder, Rect.MinMaxRect(camp.center.x - 2.5f, camp.yMin, camp.center.x + 2.5f, camp.yMax), 0.008f, Surf.Get("gravel", "#A39A8C"), "Camp road");
            Look.Ground(holder, Rect.MinMaxRect(camp.center.x - 2.5f, camp.yMin - 4, camp.xMax + 6, camp.yMin + 1), 0.008f, Surf.Get("gravel", "#A39A8C"), "Camp road in");
            Sign(V(camp.xMax + 3, 2.0f, camp.yMin - 5), 180, "PINE LAKE CAMPGROUND", "#3E6B4F", 4.6f, 0.9f, holder);
            int site = 0;
            foreach (int row in new[] { -1, 1 })
                for (float z = camp.yMin + 12; z < camp.yMax - 6; z += 22, site++)
                {
                    var pad = V(camp.center.x + row * 10, 0, z);
                    CampSiteLook(pad, row, 40 + site);
                    if (site % 3 != 2) Tent(holder, pad + V(0, 0, 1), row < 0 ? 90 : 270, site % 3 == 0 ? "#E2463F" : "#3E9E5C");
                    yield return null;
                }
            Pins.Add((new Vector2(PineLakeC.x, PineLakeC.y), Shapes.Hex("#3E9AC8"), "Pine Lake State Park"));
            Pins.Add((camp.center, Shapes.Hex("#3E7A5A"), "Pine Lake Campground"));
            pineRoot = keep;
        }

        /// The small things: picnic tables by the lot, augers, buckets and stools by the huts, kayaks on the
        /// beach, coolers at the sites, trail posts. All of it is gone from view well before Range anyway.
        IEnumerator PineLakeNear(Transform holder)
        {
            var n = new Kit { Chart = true }; var wood = Surf.Get("timber", "#94744F", 0.8f); var rng = new System.Random(287);
            // Picnic tables on the grass by the ranger station.
            for (int i = 0; i < 3; i++)
            {
                var t = PineLakeRanger + V(-4 - i * 4.5f, 0, 16);
                for (int p = 0; p < 5; p++) n.Box(wood, t + V(-0.4f + p * 0.2f, 0.76f, 0), V(0.18f, 0.05f, 2.0f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { n.Box(wood, t + V(e * 0.85f, 0.45f, 0), V(0.3f, 0.05f, 2.0f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) n.Tube(Hewn, t + V(e * 0.65f, 0, f * 0.75f), t + V(e * 0.25f, 0.74f, f * 0.75f), 0.045f, 6); }
                n.Box(PineSnow, t + V(0.1f, 0.81f, 0.3f), V(0.7f, 0.06f, 1.1f));
            }
            yield return null;
            // By each hut: the hole, an auger, a bucket, a stool and a rod.
            for (int i = 0; i < PineLakeHutX.Length; i++)
            {
                var at = V(PineLakeHutX[i], 0.1f, PineLakeOpenZ + 9 + (i % 2) * 6) + V(0.4f, 0, -2.4f);
                n.Disc(Pt("#14303C", 0.9f), at + V(0, 0.005f, 0), 0.22f, 14);
                n.Dome(PineSnow, at + V(0.5f, 0, 0.2f), 0.4f, 0.12f, 10, 3);
                n.Cyl(Pt(i % 2 == 0 ? "#E8E4DC" : "#E2463F", 0.4f), at + V(-0.6f, 0, 0.1f), 0.17f, 0.38f, 12);
                n.Cyl(Pt("#3A3A3A", 0.5f), at + V(0.6f, 0, -0.5f), 0.18f, 0.42f, 10, true, 0.5f, 0.2f);
                n.Tube(Pt("#2B2A28", 0.4f), at + V(0.1f, 0.3f, 0), at + V(0.9f, 1.0f, 0.4f), 0.012f, 5, false);
                n.Tube(PineIron, at + V(-1.0f, 0, 0.6f), at + V(-1.05f, 1.2f, 0.65f), 0.03f, 6); n.Tube(Pt("#C8322E", 0.5f), at + V(-1.25f, 1.1f, 0.65f), at + V(-0.85f, 1.1f, 0.65f), 0.025f, 6);
                if (i % 2 == 1) yield return null;
            }
            // Kayaks pulled up on the beach by the boathouse.
            string[] kay = { "#F2C230", "#E2463F", "#2D9C8A", "#2D6CDF" };
            for (int i = 0; i < 4; i++)
            {
                var a = PineLakeBoathouse + V(6 + i * 1.3f, 0.18f, 5.5f);
                n.Tube(Pt(kay[i], 0.6f), a + V(0, 0, -1.6f), a + V(0, 0, 1.6f), 0.3f, 10, true, 0.3f);
                n.Box(Pt("#1B1B1B", 0.5f), a + V(0, 0.2f, 0.2f), V(0.36f, 0.06f, 0.7f));
            }
            yield return null;
            // A cooler, two camp chairs and a lantern at the sites.
            var camp = PineLakeCamp; int site = 0;
            foreach (int row in new[] { -1, 1 })
                for (float z = camp.yMin + 12; z < camp.yMax - 6; z += 22, site++)
                {
                    var pad = V(camp.center.x + row * 10, 0, z);
                    n.Box(Pt(site % 2 == 0 ? "#2D6CDF" : "#C8322E", 0.4f), pad + V(row * 2.0f, 0.22f, -2.2f), V(0.7f, 0.44f, 0.42f));
                    n.Box(Pt("#F4F1EA", 0.4f), pad + V(row * 2.0f, 0.47f, -2.2f), V(0.72f, 0.07f, 0.44f));
                    foreach (int e in new[] { -1, 1 })
                    {
                        var ch = pad + V(row * 3.4f + e * 0.8f, 0, 1.8f);
                        n.Box(Sf("weave", site % 2 == 0 ? "#3E6B4F" : "#5A3E2B", 1.5f), ch + V(0, 0.45f, 0), V(0.5f, 0.05f, 0.45f));
                        n.Box(Sf("weave", site % 2 == 0 ? "#3E6B4F" : "#5A3E2B", 1.5f), ch + V(0, 0.75f, 0.24f), V(0.5f, 0.55f, 0.05f));
                        foreach (int f in new[] { -1, 1 }) n.Tube(PineIron, ch + V(f * 0.24f, 0, -0.2f), ch + V(-f * 0.24f, 0.45f, 0.2f), 0.015f, 5);
                    }
                    n.Cyl(PineIron, pad + V(row * 2.0f, 0.5f, -2.2f), 0.08f, 0.22f, 8);
                    n.Dome(Shapes.Glow(Shapes.Hex("#FFD27A")), pad + V(row * 2.0f, 0.56f, -2.2f), 0.06f, 0.1f, 8, 3);
                }
            yield return null;
            // Trail posts with a blue blaze every 40 m or so.
            const int T = 18;
            for (int i = 0; i < T; i++)
            {
                float a = i * Mathf.PI * 2 / T + 0.1f; var p = LakeAt(a, 1.12f, 0); var o = new Vector3(Mathf.Cos(a) / PineLakeR.x, 0, Mathf.Sin(a) / PineLakeR.y).normalized; p += o * 1.4f;
                if (InPineLakeBuilding(p)) continue;
                n.Tube(Hewn, p, p + V(0, 1.2f, 0), 0.07f, 7);
                n.Box(Pt("#2D6CDF", 0.4f), p + V(0, 1.0f, 0) - o * 0.075f, V(0.1f, 0.18f, 0.02f), Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg);
                n.Dome(PineSnow, p + V(0, 1.2f, 0), 0.08f, 0.05f, 7, 2);
                if (rng.Next(3) == 0) n.Dome(PineSnow, p + V(0.3f, 0, 0.2f), 0.5f, 0.2f, 8, 3);
            }
            n.Build(holder, "Pine Lake bits", true, true);
        }

        static bool InPineLakeBuilding(Vector3 p)
        {
            if (Grow(PineLakeLot, 2).Contains(new Vector2(p.x, p.z))) return true;
            if (Mathf.Abs(p.x - PineLakeBoathouse.x) < 9 && p.z < PineLakeBoathouse.z + 3 && p.z > PineLakeBoathouse.z - 11) return true;
            if (Mathf.Abs(p.x - PineLakeDock.x) < 3 && p.z < PineLakeDockEnd) return true;
            return false;
        }
    }
}
