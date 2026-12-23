using UnityEngine;

namespace PocketPet
{
    /// The hotel across the terminal's south plaza: a long slab of blue glass standing on two legs, so
    /// you walk under it to the doors, with a roof that swoops down in the middle and a pool up there.
    public partial class Town
    {
        public const float HotelW0 = 258, HotelW1 = 332, HotelS = 587, HotelN = 603, HotelLift = 9;
        public static readonly Vector3 HotelDoor = new Vector3(272.2f, 0, 595), HotelStand = new Vector3(273.8f, 0, 595);

        /// The roof line: high at both ends, low in the middle.
        static float HotelTop(float x)
        {
            float t = (x - (HotelW0 + HotelW1) / 2) / ((HotelW1 - HotelW0) / 2);
            return 30 + 11 * t * t;
        }

        void AirHotel(Kit k)
        {
            var glass = Shapes.Mat(Shapes.Hex("#5E88A8"), 0.95f);
            var deep = Shapes.Mat(Shapes.Hex("#3F6480"), 0.95f);
            var slab = Shapes.Mat(Shapes.Hex("#D5DADF"), 0.5f);
            var fin = Shapes.Mat(Shapes.Hex("#AEB6BF"), 0.7f);
            var stone = EuroTex.Stone("#B9AD9A");
            var warm = Shapes.Glow(Shapes.Hex("#FFD9A0")); var soft = Shapes.Glow(Shapes.Hex("#FFEFD2"));
            var lit = new Kit();
            var rng = new System.Random(303);
            float mid = (HotelW0 + HotelW1) / 2, cz = (HotelS + HotelN) / 2, deepZ = HotelN - HotelS;
            const int bays = 20; const float floor = 3.2f;
            float bw = (HotelW1 - HotelW0) / bays;

            for (int i = 0; i < bays; i++)
            {
                float xa = HotelW0 + i * bw, xb = xa + bw, xm = (xa + xb) / 2, ta = HotelTop(xa), tb = HotelTop(xb);
                foreach (var (z, s) in new[] { (HotelS, -1), (HotelN, 1) })
                {
                    // One bay of glass from the underside up to the sloping roof line.
                    var m = i % 2 == 0 ? glass : deep;
                    if (s < 0) k.Face(m, V(xa, HotelLift, z), V(xa, ta, z), V(xb, tb, z), V(xb, HotelLift, z), Vector2.one * 0.2f);
                    else k.Face(m, V(xb, HotelLift, z), V(xb, tb, z), V(xa, ta, z), V(xa, HotelLift, z), Vector2.one * 0.2f);
                    k.Box(fin, V(xa, (HotelLift + ta) / 2, z + s * 0.18f), V(0.12f, ta - HotelLift, 0.36f), 0, 0.5f);
                    for (int f = 0; HotelLift + (f + 1) * floor < Mathf.Min(ta, tb); f++)
                    {
                        float y = HotelLift + f * floor;
                        k.Box(slab, V(xm, y, z + s * 0.1f), V(bw, 0.34f, 0.3f), 0, 0.5f);
                        // Someone's home: a lit window with its curtain half drawn (they come on at night).
                        if (rng.NextDouble() < 0.42)
                            lit.Box(rng.Next(2) == 0 ? warm : soft, V(xm + (float)(rng.NextDouble() - 0.5) * 0.8f, y + 1.65f, z + s * 0.05f), V(bw * (0.45f + (float)rng.NextDouble() * 0.35f), 2.2f, 0.08f), 0, 0.5f);
                    }
                }
                // Roof and underside.
                k.Face(slab, V(xa, ta, HotelS), V(xa, ta, HotelN), V(xb, tb, HotelN), V(xb, tb, HotelS), Vector2.one * 0.3f);
                foreach (var z in new[] { HotelS - 0.1f, HotelN + 0.1f }) k.Tube(fin, V(xa, ta + 0.35f, z), V(xb, tb + 0.35f, z), 0.32f, 8, false);
                k.Box(stone, V(xm, HotelLift - 0.2f, cz), V(bw, 0.4f, deepZ), 0, 0.5f, false, true);
                k.Box(soft, V(xm, HotelLift - 0.43f, cz), V(0.3f, 0.05f, deepZ - 3), 0, 0.5f, false, true);
            }
            foreach (var x in new[] { HotelW0, HotelW1 })
            {
                float top = HotelTop(x);
                k.Box(stone, V(x, (HotelLift + top) / 2, cz), V(0.5f, top - HotelLift, deepZ), 0, 0.5f);
            }
            // The two legs: the lobby in the west one, the station stairs in the east.
            foreach (var (a, b) in new[] { (HotelW0, 272f), (321f, HotelW1) })
            {
                float w = b - a, c = (a + b) / 2;
                k.Block(deep, V(c, 0, cz), V(w, HotelLift, deepZ - 0.6f), 0, 0.2f);
                k.Box(stone, V(c, 0.4f, cz), V(w + 0.3f, 0.8f, deepZ - 0.3f), 0, 0.5f);
                for (float x = a; x <= b + 0.05f; x += w / 5) foreach (var z in new[] { HotelS + 0.2f, HotelN - 0.2f }) k.Box(fin, V(x, HotelLift / 2, z), V(0.16f, HotelLift, 0.3f), 0, 0.5f);
                for (float z = HotelS + 0.3f; z < HotelN; z += 3) foreach (var x in new[] { a, b }) k.Box(fin, V(x, HotelLift / 2, z), V(0.3f, HotelLift, 0.16f), 0, 0.5f);
                Solids.Add(Rect.MinMaxRect(a - 0.2f, HotelS, b + 0.2f, HotelN));
                lit.Box(warm, V(c, 2.6f, HotelS + 0.24f), V(w - 1.2f, 3.4f, 0.06f), 0, 0.5f);
            }
            // The lobby doors under a brass canopy, on the plaza side of the west leg.
            var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f);
            k.Box(Shapes.Mat(Shapes.Hex("#1E2A34"), 0.95f), HotelDoor + V(0.02f, 1.5f, 0), V(0.1f, 3, 4.2f), 0, 0.5f);
            foreach (var dz in new[] { -2.1f, 0, 2.1f }) k.Box(brass, HotelDoor + V(0.08f, 1.5f, dz), V(0.12f, 3, 0.1f), 0, 0.5f);
            k.Box(brass, HotelDoor + V(1.3f, 3.2f, 0), V(2.8f, 0.14f, 5.4f), 0, 0.5f, true, true);
            Sign(HotelDoor + V(0.45f, 4.2f, 0), 90, "THE SUMMIT HOTEL", "#1C2A44", 6, 0.9f, AirRoot);
            // Palms in pots either side, and the name in big letters across the south front.
            foreach (var dz in new[] { -3.6f, 3.6f }) { k.Cyl(brass, HotelDoor + V(1.1f, 0, dz), 0.42f, 0.7f, 12); k.Dome(Shapes.Mat(Shapes.Hex("#4F7F45"), 0.1f), HotelDoor + V(1.1f, 0.7f, dz), 0.6f, 1.5f, 9, 4); Solids.Add(new Rect(HotelDoor.x + 0.7f, HotelDoor.z + dz - 0.4f, 0.8f, 0.8f)); }
            Jet.Letters(AirRoot, V(mid, HotelLift + 2.0f, HotelS - 0.55f), 180, "MAPLE INTERNATIONAL", "#FFFFFF", 60, 3.4f);

            // The pool terrace in the dip of the roof: glass rails, parasols, and the water lit from below.
            float ty = HotelTop(mid) + 0.9f;
            k.Box(slab, V(mid, ty - 0.45f, cz), V(26, 0.9f, deepZ - 1), 0, 0.5f);
            foreach (var z in new[] { HotelS + 0.7f, HotelN - 0.7f }) k.Box(AirGlass, V(mid, ty + 0.55f, z), V(26, 1.1f, 0.06f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#3FB4C9"), 0.95f), V(mid, ty + 0.03f, cz - 2), V(15, 0.06f, 5.4f), 0, 0.5f);
            lit.Box(Shapes.Glow(Shapes.Hex("#5FE3F0")), V(mid, ty + 0.08f, cz - 2), V(15, 0.04f, 5.4f), 0, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                var p = V(mid - 9 + i * 4.5f, ty, cz + 4);
                k.Cyl(fin, p, 0.05f, 2.3f, 6); k.Cyl(i % 2 == 0 ? Shapes.Mat(Shapes.Hex("#D9534F"), 0.2f) : Shapes.Mat(Shapes.Hex("#F2EFE6"), 0.2f), p + V(0, 2.0f, 0), 1.3f, 0.5f, 10, false, 0.5f, 0.08f);
            }
            foreach (var r in lit.Build(AirRoot, "Hotel windows", false).GetComponentsInChildren<Renderer>()) { r.enabled = false; LampGlows.Add(r); }
            Roofs.Add((Rect.MinMaxRect(HotelW0, HotelS, 272, HotelN), 40));
            Roofs.Add((Rect.MinMaxRect(321, HotelS, HotelW1, HotelN), 40));
            Map.Add((Rect.MinMaxRect(HotelW0, HotelS, HotelW1, HotelN), Shapes.Hex("#7FA0B8"), 3));
            Pins.Add((new Vector2(265, 595), Shapes.Hex("#2B5D8A"), "The Summit Hotel"));
        }
    }
}
