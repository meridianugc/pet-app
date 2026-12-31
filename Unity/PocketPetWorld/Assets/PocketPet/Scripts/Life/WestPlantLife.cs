using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The apron of Plant 42: what is parked before each hangar, the lines it was towed along, and the carts, trucks and lights of the
    /// people who look after it.
    public partial class Town
    {
        /// A flying wing: one dark sheet with a saw-tooth back edge, a hump in the middle, two slots for its engines. Nose along +x.
        static void FlyingWing(Kit k, Vector3 at)
        {
            var skin = Pt("#33373D", 0.35f); var edge = Pt("#23262B", 0.3f); var glass = Pt("#0E1216", 0.95f); var steel = Pt("#C4C9CC", 0.6f); var tire = Pt("#1B1C1E", 0.25f); Vector3 P(float x, float y, float z) => at + V(x, y, z); foreach (int e in new[] { -1, 1 })
            {
                Vector3 W(float x, float z, float y) => P(x, y, e * z); void Leaf(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Sheet(k, skin, a, b, c, d); const float Y = 2.9f; foreach (float s in new[] { 0.28f, -0.22f }) { Leaf(W(8.6f, 0, Y), W(-7.2f, 23.6f, Y + 0.5f), W(-9.6f, 21.8f, Y + 0.5f), W(-3.2f, 13, Y + s * 2)); Leaf(W(8.6f, 0, Y), W(-3.2f, 13, Y + s * 2), W(-7.8f, 6.6f, Y + s), W(-1, 0, Y + s * 4)); Leaf(W(-1, 0, Y + s * 4), W(-7.8f, 6.6f, Y + s), W(-3.6f, 0, Y + s * 3), W(-3.6f, 0, Y + s * 3)); }
                k.Tube(edge, W(8.6f, 0, Y), W(-7.2f, 23.6f, Y + 0.5f), 0.12f, 6, true, 0.05f); k.Box(edge, W(1.6f, 4.4f, Y + 0.95f), V(1.2f, 0.5f, 2.6f), 0, 0.5f, true, true); k.Box(skin, W(-1.2f, 4.4f, Y + 0.85f), V(5, 0.6f, 2.7f), 0, 0.5f, true, true); k.Tube(steel, W(-1.6f, 5.2f, 0.4f), W(-1.6f, 5.2f, Y), 0.13f, 8); foreach (float o in new[] { -0.55f, 0.55f }) foreach (float z in new[] { 4.95f, 5.45f }) k.Tube(tire, W(-1.6f + o, z - 0.16f, 0.45f), W(-1.6f + o, z + 0.16f, 0.45f), 0.45f, 14);
            }
            k.Tube(skin, P(6.4f, 3.3f, 0), P(-2.6f, 3.6f, 0), 1.25f, 16, true, 0.7f); for (int i = -1; i <= 2; i++) { float z = (i - 0.5f) * 0.62f; k.Box(glass, P(6.3f, 4.05f, z), V(0.9f, 0.3f, 0.54f), 0, 0.5f, true, true); } k.Tube(steel, P(5.4f, 0.35f, 0), P(5.2f, 2.7f, 0), 0.1f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(tire, P(5.4f, 0.34f, e * 0.22f - 0.1f), P(5.4f, 0.34f, e * 0.22f + 0.1f), 0.34f, 12);
        }

        /// A slim white jet that flies beside the others and watches. Nose along +x.
        static void ChaseJet(Kit k, Vector3 at, string stripe)
        {
            var white = Pt("#F1F2F0", 0.6f); var band = Pt(stripe, 0.5f); var glass = Pt("#16212A", 0.95f); var steel = Pt("#9AA1A6", 0.6f); var tire = Pt("#1B1C1E", 0.25f); const float Y = 1.55f; Vector3 P(float x, float y, float z) => at + V(x, y, z); k.Tube(white, P(-5.4f, Y, 0), P(1.5f, Y, 0), 0.62f, 16); k.Tube(white, P(1.5f, Y, 0), P(6.6f, Y - 0.05f, 0), 0.62f, 16, true, 0.06f); k.Tube(steel, P(-6, Y, 0), P(-5.4f, Y, 0), 0.5f, 14); k.Box(band, P(-1.6f, Y + 0.02f, 0), V(7.4f, 0.16f, 1.27f), 0, 0.5f, true, true); k.Dome(glass, P(2.2f, Y + 0.42f, 0), 0.42f, 0.55f, 12, 4); k.Dome(glass, P(3.1f, Y + 0.3f, 0), 0.38f, 0.5f, 12, 4);
            foreach (int e in new[] { -1, 1 }) { Vector3 W(float x, float z, float y) => P(x, Y - 0.25f + y, e * z); Sheet(k, white, W(0.3f, 0.5f, 0), W(-1.8f, 3.9f, -0.06f), W(-3, 3.9f, -0.06f), W(-3.3f, 0.5f, 0)); Sheet(k, white, W(-3.9f, 0.4f, 0.05f), W(-5.2f, 2, 0), W(-6, 2, 0), W(-5.7f, 0.4f, 0.05f)); k.Tube(white, P(0.8f, Y - 0.1f, e * 0.72f), P(-2.4f, Y - 0.1f, e * 0.66f), 0.3f, 10, true, 0.2f); k.Tube(steel, P(-1.9f, 0.3f, e * 1.4f), P(-1.8f, Y - 0.3f, e * 1.1f), 0.06f, 7); k.Tube(tire, P(-1.9f, 0.3f, e * 1.4f - 0.09f), P(-1.9f, 0.3f, e * 1.4f + 0.09f), 0.3f, 12); }
            Sheet(k, band, P(-3.6f, Y + 0.5f, 0), P(-5.4f, Y + 2.5f, 0), P(-6.2f, Y + 2.5f, 0), P(-5.6f, Y + 0.5f, 0)); k.Tube(steel, P(4, 0.24f, 0), P(3.9f, Y - 0.4f, 0), 0.05f, 7); k.Tube(tire, P(4, 0.24f, -0.07f), P(4, 0.24f, 0.07f), 0.24f, 12);
        }

        IEnumerator PlantLifeSteps(Rect plant, int n)
        {
            float u = plant.height / 5, z = plant.yMin + (n + 0.5f) * u, x0 = plant.xMin + 113, x1 = plant.xMax - 113, mx = (x0 + x1) / 2; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, z - u / 2, x1, z + u / 2)); var yellow = Pt("#E8B92E", 0.25f); var red = Pt("#C8322E", 0.3f); var steel = Pt("#A9B0B4", 0.6f); var dark = Pt("#26292E", 0.35f); var warm = Shapes.Glow(Shapes.Hex("#FFF1CE"));
            // Tow lines from the doors to the runway, a red box nobody may step over.
            k.Ground(yellow, Rect.MinMaxRect(x0 + 2, z - 0.15f, x1, z + 0.15f), 0.03f); k.Ground(yellow, Rect.MinMaxRect(x1 - 6.15f, z - u / 2, x1 - 5.85f, z + u / 2), 0.031f); foreach (int e in new[] { -1, 1 }) { k.Ground(yellow, Rect.MinMaxRect(mx - 16, z + e * 62 - 0.15f, x1, z + e * 62 + 0.15f), 0.03f); for (float x = mx - 24; x < mx + 22; x += 4) k.Ground(red, Rect.MinMaxRect(x, z + e * 32 - 0.12f, x + 2.4f, z + e * 32 + 0.12f), 0.03f); for (float q = -32; q < 31; q += 4) k.Ground(red, Rect.MinMaxRect(mx + e * 24 - 0.12f, z + q, mx + e * 24 + 0.12f, z + q + 2.4f), 0.03f); } yield return null;
            var at = V(mx, 0, z); if (n % 2 == 0) { FlyingWing(k, at); Solids.Add(new Rect(at.x - 4, at.z - 6, 11, 12)); } else { for (int i = -1; i <= 1; i++) { var q = at + V(0, 0, i * 15); ChaseJet(k, q, i == 0 ? "#2F5F8A" : "#C8322E"); Solids.Add(new Rect(q.x - 5.6f, q.z - 0.7f, 11.8f, 1.4f)); Solids.Add(new Rect(q.x - 3, q.z - 3.6f, 2.6f, 7.2f)); } } yield return null;
            foreach (int e in new[] { -1, 1 }) { var q = at + V(-4, 0, e * 62); if (n == 2) { FlyingWing(k, q); Solids.Add(new Rect(q.x - 4, q.z - 6, 11, 12)); } else { ChaseJet(k, q, e > 0 ? "#E0A93B" : "#2F5F8A"); Solids.Add(new Rect(q.x - 5.6f, q.z - 0.7f, 11.8f, 1.4f)); ChaseJet(k, q + V(2, 0, e * 14), "#C8322E"); Solids.Add(new Rect(q.x - 3.6f, q.z + e * 14 - 0.7f, 11.8f, 1.4f)); } yield return null; }
            // Tall light masts along the hangar line, with a ladder of cage rings.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { var p = V(x0 + 6, 0, z + e * (38 + i * 72)); k.Cyl(steel, p, 0.32f, 24, 10, true, 0.5f, 0.16f); k.Box(steel, p + V(0.4f, 23.6f, 0), V(0.3f, 0.3f, 5), 0, 0.5f, true, true); for (int j = 0; j < 5; j++) { k.Box(dark, p + V(0.6f, 23.8f, -2 + j), V(0.5f, 0.6f, 0.7f), 0, 0.5f, true, true); lit.Box(warm, p + V(0.86f, 23.7f, -2 + j), V(0.04f, 0.46f, 0.56f), 0, 0.5f, true, true); } k.Cyl(yellow, p, 0.6f, 0.9f, 12); Spot(p, 0.6f); }
            // Fuel trucks, tugs, stairs, crates on pallets, blast fences.
            { var p = V(x0 + 10, 0.02f, z - 48); ParkedCars.Put("bl-hauler", p, 0, "#F1F2F0"); Solids.Add(new Rect(p.x - 1.1f, p.z - 2.9f, 2.2f, 5.8f)); p = V(x0 + 10, 0.02f, z + 48); ParkedCars.Put("bl-van", p, 180, "#2F5F8A"); Solids.Add(new Rect(p.x - 1.1f, p.z - 2.6f, 2.2f, 5.2f)); }
            for (int i = 0; i < 3; i++) { var p = V(mx + 12 + i * 3, 0, z + 25 - i * 26); k.Box(yellow, p + V(0, 0.55f, 0), V(1.7f, 0.6f, 3.2f), 0, 0.5f, true, true); k.Box(dark, p + V(0, 0.95f, -0.5f), V(1.3f, 0.3f, 0.6f), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(dark, p + V(a * 0.65f, 0.35f, b), p + V(a * 0.92f, 0.35f, b), 0.35f, 12); k.Tube(steel, p + V(0, 0.4f, 1.6f), p + V(0, 0.35f, 4.2f), 0.06f, 6); Solids.Add(new Rect(p.x - 0.9f, p.z - 1.6f, 1.8f, 3.2f)); }
            foreach (int e in new[] { -1, 1 }) { var p = V(x1 - 14, 0, z + e * 102); for (int i = 0; i < 9; i++) { k.Box(steel, p + V(0, 1.6f, -12 + i * 3), V(0.12f, 3.4f, 2.8f), 0, 0.5f, true, true); k.Tube(red, p + V(0, 3.2f, -12 + i * 3), p + V(-2, 0, -12 + i * 3), 0.07f, 6); } Solids.Add(new Rect(p.x - 1, p.z - 13.5f, 1.2f, 27)); }
            yield return null; for (int i = 0; i < 10; i++) { var p = V(x0 + 5 + i % 3 * 2.1f, 0, z + (i < 5 ? -92 : 88) + i % 5 * 2.3f); k.Box(Sf("timber", "#A98A64"), p + V(0, 0.08f, 0), V(1.5f, 0.16f, 1.5f), 0, 0.5f, true, true); k.Box(Pt(i % 3 == 0 ? "#5C6B4A" : i % 3 == 1 ? "#8E969E" : "#2F5F8A", 0.3f), p + V(0, 0.16f + (0.5f + i % 2 * 0.3f), 0), V(1.3f, 1 + i % 2 * 0.6f, 1.3f), i * 3, 0.5f, true, true); Spot(p, 0.75f); }
            for (int i = 0; i < 7; i++) { float a = i * 51; SeatAt(at + Quaternion.Euler(0, a, 0) * V(0, 0, 9 + i % 3 * 3), a + 180, Rest.Stand); }
            fronts.Details.Add(d => { for (int i = 0; i < 14; i++) { var p = at + Quaternion.Euler(0, i * 25.7f, 0) * V(0, 0, 17); d.Cyl(Pt("#F0702A", 0.3f), p, 0.17f, 0.7f, 10, false, 0.5f, 0.03f); d.Box(Pt("#F0702A", 0.3f), p + V(0, 0.02f, 0), V(0.42f, 0.04f, 0.42f)); d.Cyl(Pt("#F4F1E8", 0.4f), p + V(0, 0.32f, 0), 0.115f, 0.14f, 10, false, 0.5f, 0.08f); } for (int i = 0; i < 6; i++) { var p = at + V(-9 + i * 3.4f, 0, i % 2 == 0 ? 19 : -19); d.Box(Pt("#C8322E", 0.4f), p + V(0, 0.55f, 0), V(0.7f, 0.9f, 0.5f), 0, 0.5f, true, true); for (int j = 0; j < 4; j++) d.Box(steel, p + V(0, 0.25f + j * 0.2f, 0.255f), V(0.6f, 0.02f, 0.02f)); foreach (int e in new[] { -1, 1 }) d.Tube(dark, p + V(e * 0.28f, 0.06f, -0.03f), p + V(e * 0.28f, 0.06f, 0.03f), 0.06f, 8); } });
            var done = Done(k, lit, fronts, "Plant apron"); while (done.MoveNext()) yield return null;
        }
    }
}
