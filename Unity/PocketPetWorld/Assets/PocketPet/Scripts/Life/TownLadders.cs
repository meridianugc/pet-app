using UnityEngine;

namespace PocketPet
{
    /// Which roofs and fire escapes you can get up on, filed as the buildings go up. The shapes themselves are made
    /// where they always were (WallParts, BuildMainShop, AddPerch); this only says where your feet go.
    public partial class Town
    {
        /// A flat roof made by RoofTop, with the same machines and tank standing on it.
        static Rooftops.Deck RoofDeck(TowerStyle s, Rect r, float y, float wall, int seed, bool things)
        {
            var d = Rooftops.Add(Inset(r, 0.62f), y, wall);
            if (!things || r.width < 7 || r.height < 7) return d;
            var c = r.center; float sx = seed % 2 == 0 ? 1 : -1;
            Rooftops.Block(d, c.x - sx * r.width * 0.2f, c.y + r.height * 0.12f, 4.5f, 3.7f);
            for (int i = 0; i < 2; i++) Rooftops.Block(d, c.x + sx * r.width * 0.2f, c.y - r.height * 0.2f + i * 2.9f, 2.6f, 1.7f);
            Rooftops.Block(d, c.x, c.y - r.height * 0.2f, r.width * 0.34f, 0.4f);
            Rooftops.Block(d, c.x, c.y + r.height * 0.34f, 3.6f, 0.4f);
            if (s.Masonry && seed % 3 != 0) Rooftops.Block(d, c.x + sx * r.width * 0.22f, c.y + r.height * 0.3f, 2.1f, 2.1f);
            else if (!s.Masonry) Rooftops.Block(d, c.x - sx * r.width * 0.32f, c.y - r.height * 0.3f, 1.2f, 1.2f);
            return d;
        }

        const float EscapeReach = 1.15f;
        /// At the end of the wall, clear of the front door and the canopy over it.
        const int EscapeBay = 0;
        /// Does this side of a building have a fire escape, and between where and where along the wall?
        static bool EscapeAt(TowerStyle s, Side e, int seed, out float a0, out float a1)
        {
            Bays(s, e.Wide, out int n, out float pier);
            a0 = pier + EscapeBay * s.Cell.x + 0.15f; a1 = pier + (EscapeBay + 2) * s.Cell.x - 0.15f;
            return s.Set == "brick" && Mathf.Abs(seed) % 2 == 0 && n >= 5;
        }
        static float LandingY(TowerStyle s, int floor) => ShopTall + floor * s.Cell.y + s.Win.y - 0.35f;

        /// The ways up a fire escape: the ladder from the sidewalk, the stairs from landing to landing, and a last
        /// ladder onto the roof if the escape goes all the way up.
        static void FileEscape(TowerStyle s, Side e, int floors, int seed, Rooftops.Deck roof)
        {
            if (!EscapeAt(s, e, seed, out float a0, out float a1)) return;
            float yaw = Quaternion.LookRotation(-e.Out).eulerAngles.y;
            Rooftops.Deck last = null;
            for (int f = 0; f < floors; f++)
            {
                float y = LandingY(s, f) + 0.04f;
                var p = e.P(a0 + 0.25f, 0, 0.3f); var q = e.P(a1 - 0.25f, 0, EscapeReach - 0.25f);
                var deck = Rooftops.Add(Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z)), y, 0.95f);
                if (f == 0)
                    Rooftops.Climbs.Add(new Rooftops.Climb { A = e.P(a0 + 0.51f, 0, EscapeReach + 0.37f), B = e.P(a0 + 0.51f, y + 0.1f, EscapeReach + 0.37f), Foot = e.P(a0 + 0.51f, 0, EscapeReach + 0.85f), Land = e.P(a0 + 0.51f, y, 0.72f), Yaw = yaw, High = deck });
                else
                {
                    bool right = (f - 1) % 2 == 0; float s0 = right ? a0 + 0.7f : a1 - 0.7f, s1 = right ? a1 - 0.9f : a0 + 0.9f;
                    Rooftops.Climbs.Add(new Rooftops.Climb { A = e.P(s0, last.Y, 0.71f), B = e.P(s1, y, 0.71f), Foot = e.P(s0, last.Y, 0.71f), Land = e.P(s1, y, 0.71f), Yaw = Quaternion.LookRotation(e.Right * (s1 - s0)).eulerAngles.y, Low = last, High = deck, Stairs = true });
                }
                last = deck;
            }
            if (roof == null || last == null) return;
            // Up past the cornice, then in over the wall.
            Rooftops.Climbs.Add(new Rooftops.Climb { A = e.P(a1 - 0.4f, last.Y, 1.12f), B = e.P(a1 - 0.4f, roof.Y + roof.Wall - 0.1f, 1.12f), Foot = e.P(a1 - 0.4f, last.Y, 0.6f), Land = e.P(a1 - 0.4f, roof.Y, -0.95f), Yaw = yaw, Low = last, High = roof });
        }

        /// The ladder up the back of a Main Street shop, by the alley. `half` and `top` are the shop's own.
        static void BackLadder(Kit k, Transform g, float half, float top, bool nest, float para, int seed)
        {
            var iron = Pt("#2E3138", 0.45f); float x = -half + 1.75f, z = MainDeep + 0.2f;
            foreach (float s in new[] { -0.24f, 0.24f })
            {
                k.Tube(iron, V(x + s, 0.25f, z), V(x + s, top + 1.0f, z), 0.025f, 6);
                k.Tube(iron, V(x + s, top + 1.0f, z), V(x + s, top + 1.0f, MainDeep - 0.45f), 0.025f, 6);
                k.Tube(iron, V(x + s, top + 1.0f, MainDeep - 0.45f), V(x + s, top, MainDeep - 0.45f), 0.025f, 6);
                for (float y = 1.2f; y < top; y += 2.2f) k.Tube(iron, V(x + s, y, z), V(x + s, y, MainDeep), 0.015f, 4, false);
            }
            for (float y = 0.4f; y < top + 0.1f; y += 0.32f) k.Tube(iron, V(x - 0.24f, y, z), V(x + 0.24f, y, z), 0.015f, 5, false);

            Vector3 W(float lx, float y, float lz) { var p = g.TransformPoint(V(lx, 0, lz)); p.y = y; return p; }
            Rect R(float x0, float x1, float z0, float z1) { var a = W(x0, 0, z0); var b = W(x1, 0, z1); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }
            var deck = Rooftops.Add(R(-half + 0.55f, half - 0.55f, 0.6f, MainDeep - 0.3f), top, nest ? 0.2f : 0.55f);
            if (!nest)
            {
                float m = (seed % 2 == 0 ? -1 : 1) * half * 0.4f; Vector3 c;
                void Thing(float lx, float lz, float w, float d) { c = W(lx, 0, lz); Rooftops.Block(deck, c.x, c.z, w, d); }
                Thing(m, 5.5f, 1.9f, 1.3f); Thing(m * 0.1f, 5.5f, Mathf.Abs(m) * 1.1f, 0.35f); Thing(-m + 0.6f, 7.4f, 1.4f, 0.28f);
                if (seed % 3 == 0) Thing(-m, 3.55f, 1, 0.8f);
                if (seed % 4 == 1) Thing(-m, 4.2f, 1.7f, 1.7f);
            }
            Rooftops.Climbs.Add(new Rooftops.Climb { A = W(x, 0, z + 0.32f), B = W(x, top - 0.05f, z + 0.32f), Foot = W(x, 0, z + 0.8f), Land = W(x, top, MainDeep - 0.85f), Yaw = g.eulerAngles.y + 180, High = deck });
        }
    }
}
