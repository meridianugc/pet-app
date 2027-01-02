using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// What stands on the square in front of a station: the clock everybody meets under in its ring of flowers, long beds with
    /// trees, the country's flags either side of the arches, a coffee bar, flowers, a newsstand, the bus and taxi signs,
    /// bicycles by the wall, pigeons, and people with suitcases. The way from the street to the doors stays open.
    public abstract partial class EuroCity
    {
        /// False where something of the city's own already stands in the middle of the station square.
        protected virtual bool StationClock => true;

        IEnumerator Forecourt()
        {
            var up = Vector3.up; var petals = Petals; var flag = FlagCloth(); Vector3 S(float x, float y, float z) => P(SX + x, y, SZ + z);
            // Streets run into some of these squares; nothing stands on them, and not on what the city itself put here.
            bool Free(float x, float z, float rx, float rz) { for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) { var w = S(x + rx * i, 0, z + rz * j); if (L.OnRoad(new Vector2(w.x, w.z)) || Blocked(w)) return false; } return true; }
            bool Blocked(Vector3 w) { foreach (var r in L.Solids) if (r.Contains(new Vector2(w.x, w.z))) return true; return false; }

            // ---------- The clock in its ring of flowers ----------
            if (StationClock && Free(0, -90, 3.6f, 3.6f))
            {
                SolidPoly(SX, SZ - 90, 3.1f, 12, 0);
                Town.EuroThing(L, S(0, 0, -90), 3.6f, 6.4f, (k, p) =>
                {
                    k.Cyl(stone, p, 3.1f, 0.5f, 28, false); k.Cyl(soil, p, 2.86f, 0.44f, 28); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; k.Tube(stone, p + new Vector3(Mathf.Cos(a) * 3, 0.5f, Mathf.Sin(a) * 3), p + new Vector3(Mathf.Cos(b) * 3, 0.5f, Mathf.Sin(b) * 3), 0.17f, 6, false); }
                    k.Cyl(stone, p + up * 0.4f, 0.5f, 0.5f, 8); k.Cyl(iron, p + up * 0.9f, 0.16f, 0.5f, 10, true, 0.5f, 0.1f); k.Cyl(iron, p + up * 1.4f, 0.085f, 3.2f, 10, false); foreach (float y in new[] { 1.5f, 2.9f, 4.3f }) k.Cyl(gold, p + up * y, 0.13f, 0.09f, 10); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 5; j++) { float a = j * 0.314f, b = a + 0.314f; k.Tube(iron, p + new Vector3(e * Mathf.Sin(a) * 0.42f, 4.05f + (1 - Mathf.Cos(a)) * 0.42f, 0), p + new Vector3(e * Mathf.Sin(b) * 0.42f, 4.05f + (1 - Mathf.Cos(b)) * 0.42f, 0), 0.03f, 5); }
                    k.Box(iron, p + up * 5.15f, new Vector3(1.25f, 1.25f, 0.42f), Quaternion.identity, Vector2.one, true, true); k.Box(gold, p + up * 5.82f, new Vector3(1.4f, 0.09f, 0.56f), Quaternion.identity, Vector2.one, true, true); k.Dome(iron, p + up * 5.86f, 0.4f, 0.34f, 10, 4); k.Dome(gold, p + up * 6.18f, 0.09f, 0.18f, 8, 4);
                    foreach (int f in new[] { -1, 1 })
                    {
                        float z = f * 0.21f; k.Tube(gold, p + new Vector3(0, 5.15f, z), p + new Vector3(0, 5.15f, z + f * 0.03f), 0.57f, 24); k.Tube(warm, p + new Vector3(0, 5.15f, z), p + new Vector3(0, 5.15f, z + f * 0.05f), 0.52f, 24); var face = p + new Vector3(0, 5.15f, z + f * 0.065f);
                        for (int h = 0; h < 12; h++) { float a = h * Mathf.PI / 6; var d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0); k.Tube(dark, face + d * (h % 3 == 0 ? 0.36f : 0.41f), face + d * 0.47f, h % 3 == 0 ? 0.018f : 0.01f, 4); } void Hand(float a, float len, float thick) => k.Tube(dark, face, face + new Vector3(-f * Mathf.Sin(a), Mathf.Cos(a), 0) * len, thick, 4); Hand(5.24f, 0.26f, 0.024f); Hand(1.05f, 0.4f, 0.016f);
                    }
                }, (k, p) => { for (int ring = 0; ring < 3; ring++) { float r = 1.05f + ring * 0.66f; int n = 10 + ring * 7; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var c = p + new Vector3(Mathf.Cos(a) * r, 0.42f, Mathf.Sin(a) * r); k.Dome(green, c, 0.33f, 0.44f - ring * 0.08f, 6, 3); k.Dome(petals[(ring * 2 + i / 3 % 2) % petals.Length], c + up * (0.36f - ring * 0.08f), 0.17f, 0.17f, 6, 2); } } });
            }
            yield return null;

            // ---------- Two long beds beside the way in, with trees standing in them ----------
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * 15, z = -84; if (!Free(x, z, 2, 8.5f)) continue; Solid(SX + x - 1.7f, SZ + z - 8, SX + x + 1.7f, SZ + z + 8); int seed = e + 4;
                Town.EuroThing(L, S(x, 0, z), 8.3f, 1.2f, (k, p) => { foreach (int a in new[] { -1, 1 }) { k.Block(stone, p + new Vector3(a * 1.55f, 0, 0), new Vector3(0.3f, 0.5f, 16), 0, 0.5f); k.Block(stone, p + new Vector3(0, 0, a * 7.85f), new Vector3(2.8f, 0.5f, 0.3f), 0, 0.5f); } k.Block(soil, p, new Vector3(2.8f, 0.42f, 15.4f), 0, 0.5f); }, (k, p) => Bed(k, p, 2.6f, 15, seed, 0.4f));
                foreach (float t in new[] { -5f, 0, 5 }) Town.EuroTree(L, S(x, 0.4f, z + t), YardTree, YardTree == Town.EuroPlant.Olive ? 3.4f : 5.2f); Benches(SX + x - e * 2.5f, SZ + z - 5, SX + x - e * 2.5f, SZ + z + 5, 2, e > 0 ? -90 : 90);
            }
            yield return null;

            // ---------- Flags either side of the arches ----------
            foreach (float x in new[] { -24f, -20.5f, 20.5f, 24 })
            {
                if (!Free(x, -50, 0.4f, 0.4f)) continue; Solid(SX + x - 0.2f, SZ - 50.2f, SX + x + 0.2f, SZ - 49.8f); bool own = Mathf.Abs(x) < 22; float seed = x;
                Town.EuroThing(L, S(x, 0, -50), 3, 8.4f, (k, p) => { k.Cyl(stone, p, 0.3f, 0.32f, 10); k.Cyl(white, p, 0.07f, 8, 8, true, 0.5f, 0.045f); k.Dome(gold, p + up * 8, 0.1f, 0.18f, 8, 4); Waving(k, own ? flag : band, p + new Vector3(0.06f, 7.8f, 0), 0, 2.4f, 1.6f, seed); });
            }

            // ---------- Coffee, flowers, papers, and the signs ----------
            if (Free(-13, -58, 2.2f, 1.8f)) CoffeeBar(L, S(-13, 0.02f, -58)); if (Free(13.5f, -58, 2.2f, 1.6f)) FlowerStand(L, S(13.5f, 0.02f, -58)); yield return null;
            if (Free(34, -57, 2, 2)) Papers(S(34, 0.02f, -57)); if (Free(-38, -62.6f, 0.3f, 0.3f)) TaxiSign(L, S(-38, 0.02f, -62.6f)); if (Free(33, -109, 3.4f, 1.4f)) BusStop(L, S(33, 0.02f, -109)); yield return null;
            if (!Wild) { if (Free(42, -48.3f, 3, 0.6f)) Bicycles(SX + 42, SZ - 48.3f, 90, 9, 3); }

            // ---------- People on their way, and the pigeons ----------
            int who = 0; foreach (var (x, z, yaw, n) in new[] { (-4.5f, -56f, 200f, 1), (-3.3f, -56.8f, 40, 0), (5.2f, -63, 0, 2), (6.5f, -77, 170, 1), (-7, -95, 30, 1), (9, -98, -20, 0), (-20, -73, -90, 2), (21, -70, 80, 1), (28, -60, 60, 0), (-32, -60.5f, 180, 2) }) if (Free(x, z, 0.5f, 0.5f)) Traveler(L, S(x, 0.02f, z), yaw, n, who++);
            if (Free(7, -69, 1, 1)) Town.EuroThing(L, S(7, 0.02f, -69), 2.4f, 0.4f, null, (k, p) =>
            {
                Material grey = M("#8A8F98", 0.2f), neck = M("#4F6E6A", 0.6f), bill = M("#C98A5A"); for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = 0.45f + i * 0.16f; var o = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); var q = Quaternion.Euler(0, i * 137, 0); bool pecks = i % 3 == 0; Vector3 V(float y, float f) => o + q * new Vector3(0, y, f); k.Tube(grey, V(0.13f, -0.1f), V(0.14f, 0.05f), 0.062f, 7); k.Tube(dark, V(0.13f, -0.1f), V(0.1f, -0.22f), 0.03f, 5); var head = pecks ? V(0.06f, 0.14f) : V(0.25f, 0.09f); k.Tube(neck, V(0.15f, 0.04f), head, 0.032f, 6); k.Dome(grey, head - up * 0.02f, 0.033f, 0.05f, 6, 3); k.Tube(bill, head, head + q * new Vector3(0, -0.01f, 0.055f), 0.008f, 4); foreach (int e in new[] { -1, 1 }) k.Tube(bill, o + q * new Vector3(e * 0.025f, 0, 0), o + q * new Vector3(e * 0.025f, 0.09f, 0), 0.006f, 3); }
            });
        }

        /// A round newsstand with a small green dome: papers in racks, postcards, and somebody behind the counter.
        void Papers(Vector3 at)
        {
            var up = Vector3.up; L.Solid(Span(at.x - 1.35f, at.z - 1.35f, at.x + 1.35f, at.z + 1.35f)); Vector3 V(Vector3 p, float a, float r, float y) => p + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            Town.EuroThing(L, at, 2.2f, 4, (k, p) =>
            {
                k.Cyl(stone, p, 1.45f, 0.14f, 8); k.Cyl(band, p + up * 0.14f, 1.25f, 0.95f, 8, false); k.Cyl(oakD, p + up * 1.09f, 1.42f, 0.07f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(dark, V(p, a, 1.24f, 1.1f), 0.045f, 1.35f, 6, false); if (i != 4 && i != 3) k.Quad(glass, V(p, a, 1.2f, 1.16f), V(p, a, 1.2f, 2.4f), V(p, a + Mathf.PI / 4, 1.2f, 2.4f), V(p, a + Mathf.PI / 4, 1.2f, 1.16f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                k.Cyl(band, p + up * 2.42f, 1.55f, 0.3f, 8); k.Cyl(gold, p + up * 2.72f, 1.62f, 0.07f, 8); k.Dome(M("#3E6A58", 0.3f), p + up * 2.78f, 1.45f, 0.95f, 8, 5); k.Cyl(gold, p + up * 3.7f, 0.05f, 0.35f, 6, true, 0.5f, 0.01f);
            }, (k, p) =>
            {
                string[] sheets = { "#F4F1E8", "#F2C230", "#E8ECEE", "#D8324A", "#8EC3D6", "#F4D5C0" }; k.Dome(lamp, p + up * 2.28f, 0.12f, 0.12f, 8, 3);
                for (int i = 0; i < 8; i++) { if (i == 4 || i == 3) continue; float a = i * Mathf.PI / 4 + Mathf.PI / 8; var q = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); for (int r = 0; r < 3; r++) for (int j = -1; j < 2; j++) { var c = p + q * new Vector3(j * 0.27f, 1.38f + r * 0.36f, 1.17f); var m = M(sheets[(i * 3 + r * 2 + j + 7) % 6], 0.2f); k.Box(m, c, new Vector3(0.23f, 0.31f, 0.02f), q, Vector2.one); k.Box(M(bags[(i + r + j + 7) % 6], 0.2f), c + q * new Vector3(0, 0.03f, 0.014f), new Vector3(0.17f, 0.13f, 0.01f), q, Vector2.one); k.Box(dark, c + q * new Vector3(0, 0.125f, 0.014f), new Vector3(0.19f, 0.035f, 0.01f), q, Vector2.one); } for (int j = -1; j < 2; j++) { var c = p + q * new Vector3(j * 0.26f, 0.6f, 1.2f); k.Box(M(sheets[(i + j + 7) % 6], 0.1f), c, new Vector3(0.22f, 0.5f, 0.04f), q, Vector2.one); k.Box(dark, c + q * new Vector3(0, 0.17f, 0.024f), new Vector3(0.18f, 0.06f, 0.01f), q, Vector2.one); } }
                for (int i = 0; i < 4; i++) k.Box(M(sheets[i], 0.1f), V(p, Mathf.PI, 1.18f, 1.17f) + new Vector3(-0.6f + i * 0.4f, 0.03f * (i % 2), 0), new Vector3(0.3f, 0.06f + 0.06f * (i % 2), 0.22f), Quaternion.identity, Vector2.one);
            });
            Folk(at.x, at.y + 0.14f, at.z - 0.3f, 180); Folk(at.x + 0.5f, at.y, at.z - 2.3f, 0);
        }
    }
}
