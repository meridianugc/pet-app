using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The far side of Maple International: Concourses A, B and C, three long glass halls under barrel
    /// roofs standing apart on the apron, the glass footbridge that jets pass under, and jets at the gates.
    public partial class Town
    {
        /// Each concourse: its middle (z), its west and east ends, its color.
        static readonly (float z, float x0, float x1, string color)[] Concourses = { (864, 110, 490, "#B4573A"), (1010, 70, 530, "#2B5D8A"), (1156, 150, 450, "#3F6B4A") };
        const float ConHalf = 12, BridgeX = 274, BridgeY = 13;

        void DrawConcourses(Kit k)
        {
            Gates.Clear(); FreeStands.Clear();
            var white = Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.3f); var roof = Shapes.Mat(Shapes.Hex("#E4E3DD"), 0.25f); var sky = Shapes.Mat(Shapes.Hex("#9CC3DA"), 0.95f);
            var panel = Shapes.Mat(Shapes.Hex("#CFD2D6"), 0.35f); var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f); var rng = new System.Random(77);
            var liveries = new[] { Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.MapleAir, Jet.Nordvind };
            const float floorY = 4.6f, wallY = 10; int real = 0;
            for (int c = 0; c < Concourses.Length; c++)
            {
                var (cz, x0, x1, hex) = Concourses[c]; float mid = (x0 + x1) / 2, len = x1 - x0; var color = Shapes.Mat(Shapes.Hex(hex), 0.4f);
                k.Block(panel, V(mid, 0, cz), V(len, floorY, ConHalf * 2 - 3), 0, 0.3f); k.Box(white, V(mid, floorY - 0.2f, cz), V(len + 1, 0.6f, ConHalf * 2 + 0.6f), 0, 0.3f, true, true);
                k.Box(AirGlass, V(mid, (floorY + wallY) / 2, cz), V(len, wallY - floorY, ConHalf * 2), 0, 0.05f);
                k.Box(color, V(mid, floorY + 0.3f, cz), V(len + 0.1f, 0.4f, ConHalf * 2 + 0.2f), 0, 0.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(white, V(mid, wallY, cz + s * ConHalf), V(len + 2, 0.5f, 0.9f), 0, 0.5f, true, true);
                    for (float x = x0; x <= x1 + 0.1f; x += 5) k.Box(white, V(x, (floorY + wallY) / 2, cz + s * (ConHalf + 0.1f)), V(0.28f, wallY - floorY, 0.3f), 0, 0.5f);
                    for (float x = x0 + 8; x < x1; x += 16) k.Box(DarkSteel, V(x, 1.7f, cz + s * (ConHalf - 1.45f)), V(5, 3.4f, 0.1f), 0, 0.5f);     // baggage doors at ground level
                }
                // The barrel roof: ribs over it, a strip of skylight along the top.
                const int seg = 10; Vector3 R(float x, float a, float lift = 0) => V(x, wallY + Mathf.Sin(a) * (4.4f + lift), cz - Mathf.Cos(a) * (ConHalf + 0.6f + lift));
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI / seg, b = (i + 1) * Mathf.PI / seg;
                    k.Face(i == 4 || i == 5 ? sky : roof, R(x0 - 1, a), R(x0 - 1, b), R(x1 + 1, b), R(x1 + 1, a), Vector2.one * 0.15f);
                    for (float x = x0 - 1; x <= x1 + 1.1f; x += (len + 2) / Mathf.Round(len / 14)) k.Box(white, (R(x, a) + R(x, b)) / 2, V(0.5f, 0.3f, (R(x, a) - R(x, b)).magnitude + 0.1f), Quaternion.LookRotation(R(x, b) - R(x, a)), Vector2.one, true, true);
                    foreach (var (x, f) in new[] { (x0 - 0.9f, -1), (x1 + 0.9f, 1) }) { var m = V(x, wallY, cz); if (f < 0) k.Tri(AirGlass, m, R(x, b), R(x, a), Vector2.zero, Vector2.up, Vector2.one); else k.Tri(AirGlass, m, R(x, a), R(x, b), Vector2.zero, Vector2.up, Vector2.one); }
                }
                string letter = "ABC"[c].ToString();
                foreach (var (x, f) in new[] { (x0 - 1.3f, 270f), (x1 + 1.3f, 90f) }) Sign(V(x, wallY + 1.2f, cz), f, letter, hex, 3.4f, 3.4f, AirRoot);
                Roofs.Add((Rect.MinMaxRect(x0, cz - ConHalf, x1, cz + ConHalf), wallY + 5));
                Map.Add((Rect.MinMaxRect(x0, cz - ConHalf, x1, cz + ConHalf), Shapes.Hex(hex), 3));

                // Gates every 46 m: a bridge arm, a painted stand and a jet, a few of them empty. The lane
                // south of A and the taxiway north of C are kept clear for jets on the move.
                int n = 0;
                for (float x = x0 + 26; x < x1 - 14; x += 46)
                    foreach (int s in new[] { -1, 1 })
                    {
                        if (c == 0 && s < 0 || c == 2 && s > 0) continue;
                        n++; float wall = cz + s * ConHalf, yaw = s < 0 ? 0 : 180;
                        var at = V(x, 0, wall + s * 24); var turn = Quaternion.Euler(0, yaw, 0);
                        var door = at + turn * V(-2.3f, 0, 12.6f); var from = V(door.x - s * -4.5f, 0, wall); var d = door - from; float reach = new Vector2(d.x, d.z).magnitude, by = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var mid2 = (door + from) / 2;
                        k.Box(white, mid2 + V(0, floorY + 0.9f, 0), V(2.7f, 2.7f, reach), by, 0.5f, true, true); k.Box(AirGlass, mid2 + V(0, floorY + 1.2f, 0), V(2.78f, 0.8f, Mathf.Max(1, reach - 1)), by, 0.05f);
                        k.Box(color, door + V(0, floorY + 0.9f, s * -0.4f), V(3.2f, 3.1f, 1.6f), 0, 0.5f, true, true); k.Block(DarkSteel, Vector3.Lerp(from, door, 0.75f), V(0.6f, floorY - 0.4f, 0.6f), 0, 0.5f);
                        k.Box(yellow, V(x, 0.13f, wall + s * 24), V(0.3f, 0.01f, 40), 0, 0.5f); k.Box(yellow, V(x, 0.13f, wall + s * 5), V(5, 0.01f, 0.3f), 0, 0.5f);
                        Sign(V(x + 6, wallY - 1.1f, wall + s * 0.35f), s < 0 ? 180 : 0, letter + n, hex, 2.4f, 1.3f, AirRoot);
                        if (n % 6 == 4) { FreeStands.Add((at, yaw, letter + n)); continue; }
                        Gates.Add((at, yaw, letter + n));
                        // The nearest ones are the full plane; the rest are a lighter build that looks the same from the road.
                        if (c == 0 && real < 5) { real++; ParkedJets.Add(Jet.Build(AirRoot, liveries[n % liveries.Length], at, yaw)); }
                        else FarJet(k, at, yaw, liveries[(n + c) % liveries.Length]);
                        if (n % 2 == 0) BagCart(k, at + turn * V(6.5f, 0, 8), yaw + 90, rng); if (n % 3 == 0) FuelTruck(k, at + turn * V(-13, 0, -4), yaw);
                        Cone(k, at + turn * V(3, 0, 20)); Cone(k, at + turn * V(-17, 0, -3)); Cone(k, at + turn * V(17, 0, -3));
                    }
            }
            Footbridge(k, white);
        }

        /// The glass footbridge from the terminal to Concourse A, high enough for a jet's tail.
        void Footbridge(Kit k, Material white)
        {
            float z0 = TermN - 1, z1 = Concourses[0].z - ConHalf + 2, cz = (z0 + z1) / 2, L = z1 - z0; var color = Shapes.Mat(Shapes.Hex(Concourses[0].color), 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            k.Box(white, V(BridgeX, BridgeY - 0.5f, cz), V(12.6f, 1.1f, L), 0, 0.5f, true, true);
            k.Box(AirGlass, V(BridgeX, BridgeY + 2, cz), V(11.6f, 4, L), 0, 0.05f);
            for (float z = z0 + 1; z <= z1; z += 4)
                for (int s = 0; s < 8; s++) { float a = s * Mathf.PI / 8, b = (s + 1) * Mathf.PI / 8; Vector3 H(float t) => V(BridgeX - Mathf.Cos(t) * 6.2f, BridgeY + Mathf.Sin(t) * 5.4f, z); k.Tube(white, H(a), H(b), 0.18f, 6, false); }
            k.Box(AirGlass, V(BridgeX, BridgeY + 4.6f, cz), V(7, 1.3f, L), 0, 0.05f); foreach (var dx in new[] { -5f, 5f }) k.Box(glow, V(BridgeX + dx, BridgeY - 1.08f, cz), V(0.2f, 0.05f, L - 2), 0, 0.5f, false, true);
            // Its landing at the concourse: a glass tower the escalators run down through.
            k.Box(AirGlass, V(BridgeX, 9.4f, z1 + 4), V(16, 18.8f, 11), 0, 0.05f); k.Box(color, V(BridgeX, 19, z1 + 4), V(17, 0.6f, 12), 0, 0.5f, true, true);
            for (int i = 0; i <= 4; i++) foreach (var z in new[] { z1 - 1.5f, z1 + 9.5f }) k.Box(white, V(BridgeX - 8 + i * 4, 9.4f, z), V(0.3f, 18.8f, 0.3f), 0, 0.5f);
            foreach (var z in new[] { z0 + 8, z1 - 5 }) { k.Cyl(white, V(BridgeX, 0, z), 0.9f, BridgeY - 3, 12, false); k.Cyl(white, V(BridgeX, BridgeY - 3.2f, z), 0.9f, 2.4f, 12, false, 0.5f, 4.6f); }
            Sign(V(BridgeX - 6.6f, BridgeY - 0.4f, cz), 270, "MAPLE INTERNATIONAL", Concourses[0].color, 22, 0.95f, AirRoot); Sign(V(BridgeX + 6.6f, BridgeY - 0.4f, cz), 90, "MAPLE INTERNATIONAL", Concourses[0].color, 22, 0.95f, AirRoot);
        }

        /// A jet for the far gates: the same size and colors as Jet, drawn into the airport's own mesh.
        internal static void FarJet(Kit k, Vector3 at, float yaw, Jet.Livery l)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z);
            var body = Shapes.Mat(Shapes.Hex(l.Body), 0.6f); var belly = Shapes.Mat(Shapes.Hex(l.Belly), 0.5f); var tail = Shapes.Mat(Shapes.Hex(l.Tail), 0.5f); var stripe = Shapes.Mat(Shapes.Hex(l.Stripe), 0.5f); var engine = Shapes.Mat(Shapes.Hex(l.Engine), 0.5f); var dark = Shapes.Mat(Shapes.Hex("#1B2430"), 0.8f);
            const float y = 4.0f, r = 1.95f;
            k.Tube(body, P(0, y, -9), P(0, y, 13), r, 12, false); k.Tube(body, P(0, y, 13), P(0, y - 0.15f, 16.4f), r, 12, false, r * 0.72f); k.Tube(body, P(0, y - 0.15f, 16.4f), P(0, y - 0.45f, 18.3f), r * 0.72f, 12, true, 0.3f); k.Tube(body, P(0, y, -9), P(0, y + 1.2f, -19), r, 12, true, 0.35f);
            k.Box(belly, P(0, y - 1.5f, 1), V(2.6f, 1.0f, 9), yaw, 0.5f, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(dark, P(s * 1.93f, y + 0.5f, 2), V(0.06f, 0.42f, 21), yaw, 0.5f); k.Box(stripe, P(s * 1.92f, y - 0.35f, 1), V(0.08f, 0.3f, 24), yaw, 0.5f);
                foreach (var up in new[] { true, false })
                {
                    float h = y - 1.0f + (up ? 0.18f : -0.12f); Vector3 a = P(s * 1.5f, h, 5), b = P(s * 17, h + 1.3f, -4.2f), c = P(s * 17, h + 1.3f, -6), d = P(s * 1.5f, h, -2.2f);
                    if (up == s > 0) k.Face(belly, a, d, c, b, Vector2.one * 0.3f); else k.Face(belly, a, b, c, d, Vector2.one * 0.3f);
                    float g = y + 1.0f + (up ? 0.08f : -0.06f); a = P(s * 0.6f, g, -14.5f); b = P(s * 6.3f, g + 0.5f, -17.8f); c = P(s * 6.3f, g + 0.5f, -19); d = P(s * 0.6f, g, -18);
                    if (up == s > 0) k.Face(belly, a, d, c, b, Vector2.one * 0.3f); else k.Face(belly, a, b, c, d, Vector2.one * 0.3f);
                }
                k.Box(tail, P(s * 17, y + 1.2f, -5.2f), V(0.12f, 1.7f, 1.4f), yaw, 0.5f);
                k.Tube(engine, P(s * 5.6f, y - 1.75f, 5.4f), P(s * 5.6f, y - 1.75f, 1.4f), 1.05f, 12, false, 0.7f); k.Tube(dark, P(s * 5.6f, y - 1.75f, 5.3f), P(s * 5.6f, y - 1.75f, 5.2f), 0.9f, 12);
                k.Tube(dark, P(s * 2.6f - 0.25f, 0.55f, -1.2f), P(s * 2.6f + 0.25f, 0.55f, -1.2f), 0.55f, 10); k.Box(DarkSteel, P(s * 2.6f, 1.6f, -1.2f), V(0.22f, 2.2f, 0.22f), yaw, 0.5f);
                Vector3 f0 = P(s * 0.16f, y + 1.6f, -12.6f), f1 = P(s * 0.1f, y + 8, -17.6f), f2 = P(s * 0.1f, y + 8, -20), f3 = P(s * 0.16f, y + 1.6f, -18.6f); if (s > 0) k.Face(tail, f0, f1, f2, f3, Vector2.one * 0.3f); else k.Face(tail, f0, f3, f2, f1, Vector2.one * 0.3f);
            }
            k.Box(dark, P(0, y + 0.75f, 16.2f), V(2.3f, 0.55f, 0.9f), yaw, 0.5f); k.Tube(dark, P(-0.3f, 0.4f, 13.6f), P(0.3f, 0.4f, 13.6f), 0.4f, 10); k.Box(DarkSteel, P(0, 1.4f, 13.6f), V(0.2f, 2, 0.2f), yaw, 0.5f);
        }
    }
}
