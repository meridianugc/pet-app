using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// SR 6 and Red Mesa. SR 6 leaves the Old Logging Road's corner at the south end of Pinecrest, runs down a
    /// canyon south, then east past the foot of the Mesa Airstrip into Red Mesa: a red-rock valley with a
    /// roadside main street (diner, general store, trading post, saloon, motel, post office), a truck stop at
    /// the east end and a farm on the north side, with snow-capped buttes all round. A Place: Far is the
    /// buildings, buttes, trucks and fields; Near is the fences, pumps' small parts, signs and clutter.
    public partial class Town
    {
        public const float SR6X = -1250, SR6Z = -420, SR6Top = -160, SR6East = -800;
        public static readonly Rect RedMesaBasin = Rect.MinMaxRect(-1000, -470, -800, -292);
        static readonly Vector2[] RedMesaButtes = { new Vector2(-985, -312), new Vector2(-822, -318) };
        static readonly (string name, float w, string wall, string roof, string sign)[] RedMesaNorth =
            { ("Red Mesa Diner", 16, "#C9452F", "#3C434E", "#F2C230"), ("Mesa General Store", 15, "#A8764A", "#2F4F3E", "#5A3E2B"), ("Canyon Trading Post", 16, "#8C5E3C", "#8B2E2A", "#3E6B4F"), ("Red Mesa Post Office", 12, "#D8CBB0", "#3C434E", "#24457A") };
        static readonly (string name, float w, string wall, string roof, string sign)[] RedMesaSouth =
            { ("Red Rock Saloon", 16, "#6E4A30", "#4A3A2E", "#7A1F2B"), ("Canyon Motel", 24, "#E8D3AC", "#B5633F", "#C9452F"), ("County Sheriff", 14, "#D9DCD6", "#35383B", "#2F3F4F") };
        public static readonly Vector3 RedMesaTruckStop = new Vector3(-842, 0, SR6Z - 20);

        void RedMesaRoads()
        {
            // The canyon down from Pinecrest, the run east and the valley itself.
            Mtn.AddBasin("SR 6 canyon", Rect.MinMaxRect(SR6X - 14, SR6Z - 12, SR6X + 14, SR6Top - 30), 0, 75);
            Mtn.AddBasin("SR 6 east", Rect.MinMaxRect(SR6X - 14, SR6Z - 14, RedMesaBasin.xMin + 10, SR6Z + 14), 0, 75);
            Mtn.AddBasin("Red Mesa", RedMesaBasin, 0, 120);
            Roads.Add(new Road { Name = "SR 6", Horizontal = false, At = SR6X, From = SR6Z, To = SR6Top, Width = 9 });
            Roads.Add(new Road { Name = "SR 6", Horizontal = true, At = SR6Z, From = SR6X, To = SR6East, Width = 9 });
            Roads.Add(new Road { Name = "Mesa Farm Road", Horizontal = false, At = -930, From = SR6Z, To = -330, Width = 7 });
            ValleyClear.Add(Rect.MinMaxRect(RedMesaBasin.xMin, SR6Z - 40, RedMesaBasin.xMax, -320));
            ValleyClear.Add(Rect.MinMaxRect(SR6X - 12, SR6Z - 12, SR6X + 12, SR6Top)); ValleyClear.Add(Rect.MinMaxRect(SR6X - 12, SR6Z - 12, RedMesaBasin.xMin, SR6Z + 12));
            foreach (var b in RedMesaButtes) ValleyClear.Add(new Rect(b.x - 34, b.y - 34, 68, 68));
            Places.Add(new PocketPet.Place { Id = "Red Mesa", Area = RedMesaBasin, Far = RedMesaFar, Near = RedMesaNear });
        }

        IEnumerator RedMesaFar(Transform holder)
        {
            var keep = pineRoot; pineRoot = holder;
            // Main street, both sides of SR 6.
            float x = -985;
            foreach (var s in RedMesaNorth) { x += s.w / 2; if (Mathf.Abs(x + 930) < s.w / 2 + 6) x = -930 + s.w / 2 + 7; Cabin(V(x, 0, SR6Z + 12.5f), 180, s.w, 11, 4.0f, s.wall, s.roof, s.name, s.sign); x += s.w / 2 + 4; yield return null; }
            x = -985;
            foreach (var s in RedMesaSouth) { x += s.w / 2; Cabin(V(x, 0, SR6Z - 12.5f), 0, s.w, 11, 4.0f, s.wall, s.roof, s.name, s.sign); x += s.w / 2 + 4; yield return null; }
            Sign(V(SR6X + 8, 2.2f, SR6Top - 14), 0, "SR 6 SOUTH  ·  RED MESA", "#1F6B3A", 4.8f, 1.0f, holder);
            Sign(V(RedMesaBasin.xMin + 4, 2.4f, SR6Z + 8), 90, "RED MESA  ·  POP. 412", "#1F6B3A", 4.2f, 1.0f, holder);
            // The truck stop: a big canopy over diesel lanes, the store, and rigs parked out back.
            TruckStop(holder, RedMesaTruckStop); yield return null;
            // The farm up Mesa Farm Road: barn, silo and winter fields in rows.
            Barn(holder, V(-952, 0, -352), 13, 22); Silo(holder, V(-938, 0, -330), 3.0f, 15); LogBuilding(V(-910, 0, -372), 270, 13, 10, 3.8f, "#E8D3AC", "#8B2E2A", 0, null, null);
            var soil = Surf.Get("gravel", "#6E5A48"); var rows = new Kit { Chart = true };
            foreach (var f in new[] { Rect.MinMaxRect(-990, -395, -962, -340), Rect.MinMaxRect(-920, -398, -862, -350) })
                for (float rx = f.xMin; rx < f.xMax; rx += 2.2f) rows.Box(soil, V(rx + 0.5f, 0.06f, f.center.y), V(0.9f, 0.12f, f.height), 0, 0.5f);
            rows.Build(holder, "Mesa farm fields", false, true);
            yield return null;
            // Red buttes with snow on their tops.
            for (int i = 0; i < RedMesaButtes.Length; i++) { Butte(holder, RedMesaButtes[i], 26 + i * 6, 18 + i * 5, i); yield return null; }
            Pins.Add((new Vector2(-920, SR6Z), Shapes.Hex("#B5503A"), "Red Mesa"));
            Pins.Add((new Vector2(RedMesaTruckStop.x, RedMesaTruckStop.z), Shapes.Hex("#2F3F4F"), "Red Mesa Truck Stop"));
            Map.Add((new Rect(RedMesaBasin.xMin + 10, -400, RedMesaBasin.width - 20, 70), Shapes.Hex("#E4D6C6"), 1));
            pineRoot = keep;
        }

        void Butte(Transform holder, Vector2 at, float h, float r, int seed)
        {
            var g = new GameObject("Butte").transform; g.SetParent(holder, false); g.position = V(at.x, Mtn.Grid(at.x, at.y) - 2, at.y);
            var k = new Kit(); var rock = Surf.Get("concrete", "#A5583C", 0.6f, false, 1.5f); var band = Surf.Get("concrete", "#C98A5A", 0.6f, false, 1.5f);
            const int Sides = 28, Bands = 9;
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / Sides, t = j / (float)Bands, y = t * h;
                // Steep walls with a talus skirt at the foot and ledges every few metres.
                float rr = r * (1.35f - 0.35f * Mathf.SmoothStep(0, 1, t * 3)) * (0.85f + 0.3f * Mathf.PerlinNoise(Mathf.Cos(a) * 2 + seed, Mathf.Sin(a) * 2 + j * 0.3f)) - (j % 2) * 0.8f;
                return V(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
            }
            for (int j = 0; j < Bands; j++)
                for (int i = 0; i < Sides; i++)
                    k.Face(j % 3 == 1 ? band : rock, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), Vector2.one * 0.12f);
            var top = new MB();
            for (int i = 0; i < Sides; i++) top.Quad(V(0, h + 0.3f, 0), P(i + 1, Bands) + V(0, 0.3f, 0), P(i, Bands) + V(0, 0.3f, 0), V(0, h + 0.3f, 0));
            k.Build(g, "Butte rock", true, true); Emit(top, PineSnow, "Butte snow", true, g);
            Sightline.Add(g.gameObject);
            Solids.Add(new Rect(at.x - r * 1.2f, at.y - r * 1.2f, r * 2.4f, r * 2.4f));
            Map.Add((new Rect(at.x - r, at.y - r, r * 2, r * 2), Shapes.Hex("#B5674A"), 2));
        }

        void TruckStop(Transform holder, Vector3 c, string name = "Red Mesa Truck Stop", bool snow = true)
        {
            var g = new GameObject(name).transform; g.SetParent(holder, false); g.position = c;
            var k = new Kit { Chart = true }; var lit = new Kit();
            var steel = Shapes.Mat(Shapes.Hex("#E9ECEF"), 0.5f); var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.45f); var post = Shapes.Mat(Shapes.Hex("#8A939C"), 0.5f);
            Look.Ground(holder, Rect.MinMaxRect(c.x - 34, c.z - 40, c.x + 30, c.z + 5), 0.008f, Surf.Get("asphalt", "#3A3C3F"), "Truck stop lot");
            // Canopy: 30 x 16, 6.2 m clear for rigs.
            k.Box(steel, V(0, 6.6f, -6), V(30, 0.8f, 16), 0, 0.5f, true, true); k.Box(red, V(0, 6.6f, 2.05f), V(30.1f, 0.85f, 0.1f)); k.Box(red, V(0, 6.6f, -14.05f), V(30.1f, 0.85f, 0.1f));
            for (int i = 0; i < 4; i++)
            {
                float px = -11.25f + i * 7.5f;
                foreach (var z in new[] { -2f, -10f }) k.Box(post, V(px, 3.1f, z), V(0.5f, 6.2f, 0.5f));
                k.Box(Pt("#C9C2B6", 0.4f), V(px, 0.12f, -6), V(1.4f, 0.24f, 10));
                foreach (var z in new[] { -3.6f, -8.4f }) { k.Box(Pt("#F4F1EA", 0.4f), V(px, 1.0f, z), V(0.7f, 1.8f, 0.5f)); lit.Box(Shapes.Glow(Shapes.Hex("#8FD0FF")), V(px, 1.35f, z + 0.26f), V(0.4f, 0.3f, 0.02f)); }
                lit.Box(Shapes.Glow(Shapes.Hex("#F7F3E8")), V(px + 3.75f, 6.18f, -6), V(1.2f, 0.04f, 12));
            }
            k.Build(g, "Truck stop canopy", true, true); var l = lit.Build(g, "Truck stop lights", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            foreach (var z in new[] { -2f, -10f }) for (int i = 0; i < 4; i++) Solids.Add(new Rect(c.x - 11.25f + i * 7.5f - 0.7f, c.z - 6 - 5, 1.4f, 10));
            if (snow) Cabin(c + V(-22, 0, -26), 90, 20, 12, 4.4f, "#D8CBB0", "#8B2E2A", name, "#C8322E"); else FlatShop(holder, c + V(-22, 0, -26), 90, 20, 12, 4.6f, "#D8CBB0", name, "#C8322E");
            // A tall price sign by the road.
            var sg = new Kit(); sg.Box(post, V(14, 6, 3), V(0.6f, 12, 0.6f)); sg.Box(red, V(14, 12.5f, 3), V(4.6f, 2.4f, 0.5f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE9B8")), V(14, 10.6f, 3.26f), V(4.0f, 1.2f, 0.02f));
            sg.Build(g, "Price sign", true, true); Sign(c + V(14, 12.5f, 3.3f), 0, "TRUCK STOP  ·  DIESEL", "#C8322E", 4.2f, 1.4f, g);
            // Rigs parked out back.
            string[] cabs = { "#2D6CDF", "#C8322E", "#F4F1EA", "#2F7A4B" };
            for (int i = 0; i < 4; i++) Semi(g, V(-6 + i * 6.5f, 0, -30), 0, cabs[i], i);
        }

        /// A parked semi: cab with sleeper, a long box trailer, wheels.
        static void Semi(Transform g, Vector3 at, float yaw, string hex, int seed)
        {
            var t = new GameObject("Semi").transform; t.SetParent(g, false); t.localPosition = at; t.localRotation = Quaternion.Euler(0, yaw, 0);
            var k = new Kit(); var paint = Shapes.Mat(Shapes.Hex(hex), 0.7f); var box = Shapes.Mat(Shapes.Hex(seed % 2 == 0 ? "#E9ECEF" : "#C9CDD0"), 0.4f); var tyre = Shapes.Mat(Shapes.Hex("#1B1B1B"), 0.2f); var chrome = Shapes.Mat(Shapes.Hex("#D9DEE3"), 0.9f); var glass = Shapes.Mat(Shapes.Hex("#1E2A33"), 0.9f);
            k.Box(paint, V(0, 1.9f, 6.6f), V(2.5f, 2.2f, 2.4f)); k.Box(paint, V(0, 2.3f, 4.4f), V(2.5f, 3.0f, 2.2f)); k.Box(paint, V(0, 1.25f, 8.3f), V(2.4f, 1.1f, 1.2f));
            k.Box(glass, V(0, 2.6f, 7.82f), V(2.2f, 0.9f, 0.04f)); k.Box(chrome, V(0, 1.2f, 8.92f), V(1.4f, 0.9f, 0.04f));
            foreach (int e in new[] { -1, 1 }) k.Tube(chrome, V(e * 1.15f, 1.4f, 5.6f), V(e * 1.15f, 4.4f, 5.6f), 0.09f, 8);
            k.Box(box, V(0, 2.4f, -3.2f), V(2.55f, 2.9f, 13.6f), 0, 0.5f, true, true);
            k.Box(Shapes.Mat(Shapes.Hex("#2B2D30"), 0.4f), V(0, 0.8f, 1.5f), V(1.0f, 0.3f, 14));
            foreach (var z in new[] { 7.4f, 4.2f, 3.0f, -7.8f, -9.0f }) foreach (int e in new[] { -1, 1 }) k.Tube(tyre, V(e * 1.0f, 0.52f, z), V(e * 1.3f, 0.52f, z), 0.52f, 12);
            k.Build(t, "Semi", true, true);
            Solids.Add(new Rect(g.position.x + at.x - 1.4f, g.position.z + at.z - 10.2f, 2.8f, 19.4f));
        }

        IEnumerator RedMesaNear(Transform holder)
        {
            var n = new Kit { Chart = true }; var post = Surf.Get("timber", "#6B4830", 0.7f); var wire = Shapes.Mat(Shapes.Hex("#8A939C"), 0.6f);
            // Barbed-wire fences round the fields.
            foreach (var f in new[] { Rect.MinMaxRect(-992, -397, -960, -338), Rect.MinMaxRect(-922, -400, -860, -348) })
            {
                Vector3[] c = { V(f.xMin, 0, f.yMin), V(f.xMax, 0, f.yMin), V(f.xMax, 0, f.yMax), V(f.xMin, 0, f.yMax) };
                for (int s = 0; s < 4; s++)
                {
                    var a = c[s]; var b = c[(s + 1) % 4]; int posts = Mathf.CeilToInt((b - a).magnitude / 4);
                    for (int i = 0; i <= posts; i++) n.Tube(post, Vector3.Lerp(a, b, i / (float)posts), Vector3.Lerp(a, b, i / (float)posts) + V(0, 1.2f, 0), 0.06f, 5);
                    foreach (var y in new[] { 0.5f, 0.85f, 1.15f }) n.Tube(wire, a + V(0, y, 0), b + V(0, y, 0), 0.01f, 3, false);
                }
                yield return null;
            }
            // Benches, planters, a hitching rail and barrels along main street.
            for (float x = -980; x < -870; x += 14)
                foreach (int s in new[] { -1, 1 })
                {
                    var p = V(x, 0, SR6Z + s * 6.9f);
                    n.Cyl(Surf.Get("timber", "#7A5236", 0.7f), p + V(4, 0, 0), 0.32f, 0.9f, 10); n.Dome(PineSnow, p + V(4, 0.9f, 0), 0.3f, 0.1f, 10, 2);
                    if ((int)(x / 14) % 2 == 0) { n.Box(Surf.Get("timber", "#94744F", 0.8f), p + V(0, 0.45f, 0), V(1.8f, 0.06f, 0.45f)); foreach (int e in new[] { -1, 1 }) n.Box(PineIron, p + V(e * 0.8f, 0.22f, 0), V(0.06f, 0.45f, 0.4f)); }
                }
            // Little things at the truck stop: squeegee buckets, a tyre stack, oil drums.
            var c0 = RedMesaTruckStop;
            for (int i = 0; i < 4; i++) { var p = c0 + V(-11.25f + i * 7.5f + 0.6f, 0.24f, -6); n.Cyl(Pt("#2D6CDF", 0.4f), p, 0.18f, 0.4f, 10); }
            for (int i = 0; i < 5; i++) n.Tube(Shapes.Mat(Shapes.Hex("#1B1B1B"), 0.2f), c0 + V(-30, 0.2f + i * 0.4f, -36), c0 + V(-30, 0.55f + i * 0.4f, -36), 0.5f, 12);
            for (int i = 0; i < 3; i++) n.Cyl(Pt(i == 1 ? "#2F7A4B" : "#C8322E", 0.5f), c0 + V(-27 + i * 0.7f, 0, -37), 0.3f, 0.9f, 12);
            n.Build(holder, "Red Mesa bits", true, true);
        }
    }
}
