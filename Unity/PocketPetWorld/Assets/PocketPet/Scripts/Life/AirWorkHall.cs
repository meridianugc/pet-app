using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class AirYard
    {
        /// The maintenance hall, drawn round one plane that stands at the middle of it with her nose along z. Closed on every side
        /// and lit from its own roof, with a dock round the tail, stands at the engines, and what a day's work leaves on a floor.
        public static Transform WorkHall(Transform root, AirSpec s, string hex)
        {
            var y = new AirYard { Root = root }; float hx = Mathf.Max(s.Span + 8, 15), z1 = s.NoseD + 13, z0 = s.Z(s.Length) - 10, high = Mathf.Max(8.5f, s.FinTop + 4.5f), len = z1 - z0, mid = (z0 + z1) / 2; bool small = s.Span < 12; var k = y.New(true);
            var floor = M("#C8CCCE", 0.78f); var line = M("#E3B01F", 0.4f); var skin = T("corrugated", "#D9DDE0"); var lining = M("#E9ECEE", 0.25f); var steel = M("#7E8890", 0.5f); var dark = M("#2A2F35", 0.4f); var trim = M(hex, 0.4f); var red = M("#B8322A", 0.45f); var white = M("#F1F3F5", 0.5f); var lamp = Shapes.Glow(new Color(1.7f, 1.7f, 1.62f)); var rubber = M("#17181A", 0.2f); var blue = M("#2D5F8A", 0.4f);
            // The floor, sealed and polished, with a yellow lead-in line and a hatched edge nobody parks on.
            y.ground = 0; Flat(k, floor, -hx, z0, hx, z1, 0); Flat(k, line, -0.09f, z0 + 2, 0.09f, z1 - 1, 0.006f); foreach (int e in new[] { -1, 1 }) { Flat(k, line, e * (hx - 2.6f) - 0.06f, z0 + 2, e * (hx - 2.6f) + 0.06f, z1 - 2, 0.006f); for (float z = z0 + 3; z < z1 - 3; z += 2.4f) k.Face(line, V(e * (hx - 2.4f), 0.007f, z), V(e * (hx - 2.4f), 0.007f, z + 0.35f), V(e * (hx - 0.6f), 0.007f, z + 1.25f), V(e * (hx - 0.6f), 0.007f, z + 0.9f), Vector2.one); }
            { var joint = M("#A9AFB3", 0.3f); var worn = M("#B4B9BD", 0.7f); for (float x = -hx + 5; x < hx - 1; x += 5) Flat(k, joint, x - 0.012f, z0, x + 0.012f, z1, 0.003f); for (float z = z0 + 5; z < z1 - 1; z += 5) Flat(k, joint, -hx, z - 0.012f, hx, z + 0.012f, 0.003f); foreach (int e in new[] { -1, 1 }) Flat(k, worn, e * s.GearX - 0.2f, 0.4f, e * s.GearX + 0.2f, z1 - 0.5f, 0.0035f); Flat(k, worn, -0.35f, s.Z(s.NoseGear), 0.35f, z1 - 0.5f, 0.0034f); }
            { Vector3 a = V(0, 0.008f, s.Z(s.NoseGear)); k.Tube(line, a, a + V(0, 0.002f, 0), 0.9f, 28); k.Tube(floor, a + V(0, 0.001f, 0), a + V(0, 0.004f, 0), 0.76f, 28); }
            // Walls: ribbed below, smooth above, a band of the airline's color, windows high up along the sides, and the big doors ahead.
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * hx; k.Box(skin, V(x + e * 0.1f, high * 0.3f, mid), V(0.2f, high * 0.6f, len)); k.Box(lining, V(x + e * 0.1f, high * 0.8f, mid), V(0.2f, high * 0.4f, len)); k.Box(trim, V(x - e * 0.02f, high * 0.6f, mid), V(0.06f, 0.5f, len), 0, 0.5f, true, true); int n = Mathf.Max(2, Mathf.RoundToInt(len / 6)); for (int i = 0; i < n; i++) { float z = z0 + (i + 0.5f) * len / n; k.Box(lamp, V(x - e * 0.01f, high * 0.79f, z), V(0.05f, high * 0.17f, len / n - 1.6f), 0, 0.5f, true, true); foreach (int g in new[] { -1, 0, 1 }) k.Box(steel, V(x - e * 0.05f, high * 0.79f, z + g * (len / n - 1.6f) / 2), V(0.07f, high * 0.17f, 0.08f), 0, 0.5f, true, true); }
                for (int i = 0; i <= n; i++) { float z = z0 + i * len / n; k.Box(steel, V(x - e * 0.2f, high / 2, z), V(0.34f, high, 0.3f), 0, 0.5f, true, true); }
            }
            k.Box(skin, V(0, high / 2, z0 - 0.1f), V(hx * 2, high, 0.2f)); k.Box(trim, V(0, high * 0.6f, z0 + 0.02f), V(hx * 2, 0.5f, 0.06f), 0, 0.5f, true, true); { int n = Mathf.Max(4, Mathf.RoundToInt(hx * 2 / 7)); for (int i = 0; i < n; i++) { float x = -hx + (i + 0.5f) * hx * 2 / n, w = hx * 2 / n; k.Box(i % 2 == 0 ? white : lining, V(x, high * 0.44f, z1 + (i % 2) * 0.12f), V(w, high * 0.88f, 0.12f), 0, 0.5f); foreach (float h in new[] { 0.12f, 0.36f, 0.60f, 0.84f }) k.Box(steel, V(x, high * h, z1 - 0.08f + (i % 2) * 0.12f), V(w - 0.1f, 0.12f, 0.06f), 0, 0.5f, true, true); k.Box(lamp, V(x, high * 0.72f, z1 - 0.07f + (i % 2) * 0.12f), V(w - 0.9f, high * 0.10f, 0.03f), 0, 0.5f, true, true); } k.Box(trim, V(0, high * 0.94f, z1), V(hx * 2, high * 0.12f, 0.3f), 0, 0.5f, true, true); }
            // The roof: trusses across, purlins along, rows of long lamps, and the crane.
            k.Quad(lining, V(-hx, high, z0), V(hx, high, z0), V(hx, high, z1), V(-hx, high, z1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); int bays = Mathf.Max(3, Mathf.RoundToInt(len / 7)); for (int i = 0; i <= bays; i++) { float z = z0 + i * len / bays; k.Box(steel, V(0, high - 0.1f, z), V(hx * 2, 0.16f, 0.16f), 0, 0.5f, true, true); k.Box(steel, V(0, high - 1.0f, z), V(hx * 2, 0.13f, 0.13f), 0, 0.5f, true, true); int n = Mathf.RoundToInt(hx * 2 / 2.2f); for (int j = 0; j < n; j++) { float a = -hx + j * hx * 2 / n, b = -hx + (j + 1) * hx * 2 / n; k.Tube(steel, V(a, high - (j % 2 == 0 ? 1.0f : 0.1f), z), V(b, high - (j % 2 == 0 ? 0.1f : 1.0f), z), 0.035f, 4, false); } }
            int rows = Mathf.Max(2, Mathf.RoundToInt(hx * 2 / 8)); for (int r = 0; r < rows; r++) for (int i = 0; i < bays; i++) { var c = V(-hx + (r + 0.5f) * hx * 2 / rows, high - 1.25f, z0 + (i + 0.5f) * len / bays); k.Box(dark, c + V(0, 0.06f, 0), V(0.5f, 0.08f, len / bays - 1.6f), 0, 0.5f, true, true); k.Box(lamp, c, V(0.42f, 0.05f, len / bays - 1.7f), 0, 0.5f, true, true); }
            { float z = s.Z(s.Length * 0.30f); k.Box(line, V(0, high - 1.55f, z), V(hx * 2 - 0.8f, 0.42f, 0.34f), 0, 0.5f, true, true); k.Box(dark, V(-hx * 0.42f, high - 1.95f, z), V(0.8f, 0.42f, 0.7f), 0, 0.5f, true, true); k.Tube(dark, V(-hx * 0.42f, high - 2.1f, z), V(-hx * 0.42f, high - 3.4f, z), 0.018f, 5); k.Tube(line, V(-hx * 0.42f, high - 3.4f, z), V(-hx * 0.42f, high - 3.7f, z), 0.09f, 8); }
            y.Up(k, "Hall", false); k = y.New(true);

            // Along the walls: benches, tool chests, shelves of parts, spare wheels, drums, a rack of long things.
            var rng = new System.Random(s.Id.Length * 7 + 3); foreach (int e in new[] { -1, 1 }) { float x = e * (hx - 0.75f), yaw = e < 0 ? 90 : -90; int i = 0; for (float z = z0 + 2.2f; z < z1 - 3; z += 3.4f, i++) switch ((i + (e > 0 ? 2 : 0)) % 6)
            {
                case 0: y.Put(k, "toolChest", x, z, yaw, 1.4f, 1.1f, 0.6f, 0, false); break;
                case 1: Bench(k, V(x, 0, z), yaw, steel, dark, blue, red, white); break;
                case 2: for (int j = 0; j < 3; j++) { k.Cyl(j == 1 ? red : blue, V(x, 0, z - 0.8f + j * 0.75f), 0.29f, 0.88f, 18); foreach (float h in new[] { 0.28f, 0.58f }) k.Cyl(steel, V(x, h, z - 0.8f + j * 0.75f), 0.302f, 0.03f, 18); } break;
                case 3: Shelf2(k, V(x, 0, z), yaw, steel, rng); break;
                case 4: { float r = small ? 0.3f : 0.55f; for (int j = 0; j < 4; j++) { var c = V(x + e * 0.1f, r, z - 1.1f + j * 0.75f); k.Tube(rubber, c - V(0, 0, 0.2f), c + V(0, 0, 0.2f), r, 22); k.Tube(steel, c - V(0, 0, 0.21f), c + V(0, 0, 0.21f), r * 0.48f, 16); } break; }
                default: Shelf2(k, V(x, 0, z), yaw, steel, rng); break;
            } }
            // At the plane: a work stand with steps beside each engine or at the nose, one at the tail, hoses to the wall, chocks, lamps.
            float ez = s.Power == AirSpec.Drive.Nose ? s.NoseD * 0.8f : s.Power == AirSpec.Drive.Tail ? s.Z(s.EngineD) - 0.6f : s.Z(s.WingD + (s.EngineX - s.Half) * Mathf.Tan(s.Sweep * Mathf.Deg2Rad)) + s.EngineAhead - s.EngineLong * 0.4f, ex = s.Power == AirSpec.Drive.Nose ? s.Half + 0.4f : s.EngineX + s.EngineR + 0.35f, up = Mathf.Clamp((s.Power == AirSpec.Drive.Nose ? s.Belly : s.EngineY) - 0.9f, 0.35f, 4.5f);
            foreach (int e in new[] { -1, 1 }) { if (!small) { Gantry(k, V(e * (ex + 0.8f), 0, ez), e, up, line, steel, dark); y.WorkLight(k, e * (ex + 2.4f), ez + 2.6f, e * -130); } else if (e < 0) y.WorkLight(k, -ex - 3.6f, ez + 1.4f, 115); foreach (int q in new[] { -1, 1 }) k.Box(line, V(e * s.GearX, 0.09f, q * (small ? 0.5f : 1.0f)), V(0.5f, 0.18f, 0.2f), 0, 0.5f, true, true); }
            float tz = s.Z(s.Length) + 1.5f; if (!small) Gantry(k, V(2.4f, 0, tz + 2), 1, Mathf.Clamp(s.TailY - 1.2f, 1, high - 4), line, steel, dark); { var a = V(-hx + 0.6f, 1.2f, ez + 2); var p = a; for (int i = 1; i <= 12; i++) { float t = i / 12f; var b = V(Mathf.Lerp(-hx + 0.6f, -ex - 0.8f, t), t < 0.1f ? 0.6f : 0.03f, ez + 2 + Mathf.Sin(t * 7) * 0.8f); k.Tube(red, p, b, 0.022f, 6, false); p = b; } }
            y.Put(k, "toolChest", -ex - (small ? 1.9f : 2.2f), ez + (small ? 0.6f : -1.6f), 60, 1.1f, 1.0f, 0.55f, 0, false); { var c = V(ex + 2.3f, 0, ez - 1.5f); k.Box(blue, c + V(0, 0.75f, 0), V(1.3f, 0.05f, 0.7f), 20, 0.5f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(steel, c + V(a * 0.55f, 0.04f, b * 0.25f), c + V(a * 0.55f, 0.75f, b * 0.25f), 0.02f, 6); for (int i = 0; i < 7; i++) k.Tube(i % 2 == 0 ? steel : dark, c + V(-0.48f + i * 0.16f, 0.78f, (i % 3 - 1) * 0.16f), c + V(-0.48f + i * 0.16f, 0.82f + i % 3 * 0.03f, (i % 3 - 1) * 0.16f), 0.05f, 10); }
            y.Up(k, "Floor", true); return root;
        }

        static void Bench(Kit k, Vector3 at, float yaw, Material steel, Material dark, Material blue, Material red, Material white)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); k.Box(steel, P(0, 0.9f, 0), V(2.4f, 0.06f, 0.75f), yaw, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(blue, P(e * 0.85f, 0.45f, 0), V(0.6f, 0.86f, 0.66f), yaw, 0.5f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { k.Box(dark, P(e * 0.85f, 0.16f + i * 0.2f, 0.335f), V(0.54f, 0.17f, 0.012f), yaw, 0.5f); k.Box(steel, P(e * 0.85f, 0.2f + i * 0.2f, 0.35f), V(0.3f, 0.02f, 0.02f), yaw, 0.5f); }
            k.Box(white, P(0, 1.6f, -0.3f), V(2.4f, 1.0f, 0.04f), yaw, 0.5f); for (int i = 0; i < 9; i++) { float x = -1.0f + i * 0.25f, l = 0.2f + i * 0.035f; k.Tube(i % 4 == 3 ? red : steel, P(x, 1.95f, -0.26f), P(x, 1.95f - l, -0.26f), 0.014f, 6); k.Tube(i % 4 == 3 ? red : steel, P(x, 1.96f, -0.275f), P(x, 1.96f, -0.245f), 0.036f, 10); } k.Box(red, P(0.5f, 1.0f, 0.05f), V(0.5f, 0.2f, 0.25f), yaw + 8, 0.5f); k.Box(dark, P(-0.6f, 1.0f, 0.1f), V(0.2f, 0.18f, 0.3f), yaw, 0.5f); k.Tube(steel, P(-0.6f, 1.05f, 0.3f), P(-0.6f, 1.05f, 0.05f), 0.03f, 8);
        }

        static void Shelf2(Kit k, Vector3 at, float yaw, Material steel, System.Random r)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(steel, P(a * 1.2f, 1.15f, b * 0.3f), V(0.05f, 2.3f, 0.05f), yaw, 0.5f); for (int s = 0; s < 4; s++) { float y = 0.15f + s * 0.66f; k.Box(steel, P(0, y, 0), V(2.4f, 0.04f, 0.64f), yaw, 0.5f); for (float x = -1.05f; x < 1.0f;) { float w = 0.22f + (float)r.NextDouble() * 0.32f, h = 0.16f + (float)r.NextDouble() * 0.32f; if (x + w > 1.12f) break; k.Box(M(Boxes[r.Next(Boxes.Length)], 0.2f), P(x + w / 2, y + 0.02f + h / 2, 0.02f), V(w - 0.03f, h, 0.48f), yaw, 0.5f); x += w; } }
        }

        /// A rolling stand with steps up its back and a rail round the top. e: which side of her it's on.
        static void Gantry(Kit k, Vector3 at, int e, float high, Material yellow, Material steel, Material dark)
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Tube(yellow, at + V(a * 0.55f, 0.12f, b * 0.95f), at + V(a * 0.55f, high + 1.05f, b * 0.95f), 0.028f, 6); k.Tube(dark, at + V(a * 0.55f, 0.07f, b * 0.95f - 0.03f), at + V(a * 0.55f, 0.07f, b * 0.95f + 0.03f), 0.07f, 10); } k.Box(steel, at + V(0, high, 0), V(1.2f, 0.06f, 2.0f), 0, 0.5f); foreach (float h in new[] { 0.55f, 1.05f }) { k.Tube(yellow, at + V(e * 0.55f, high + h, -0.95f), at + V(e * 0.55f, high + h, 0.95f), 0.022f, 6); foreach (int b in new[] { -1, 1 }) k.Tube(yellow, at + V(-0.55f, high + h, b * 0.95f), at + V(0.55f, high + h, b * 0.95f), 0.022f, 6); }
            int n = Mathf.Max(2, Mathf.RoundToInt(high / 0.24f)); for (int i = 0; i < n; i++) k.Box(steel, at + V(0, (i + 0.5f) * high / n, -0.95f - (n - i) * 0.22f), V(0.9f, 0.04f, 0.24f), 0, 0.5f); foreach (int a in new[] { -1, 1 }) { var foot = at + V(a * 0.47f, 0.05f, -0.95f - n * 0.22f); var top = at + V(a * 0.47f, high, -0.95f); k.Tube(yellow, foot, top, 0.03f, 6); k.Tube(yellow, foot + V(0, 0.95f, 0), top + V(0, 0.95f, 0), 0.022f, 6); k.Tube(yellow, foot, foot + V(0, 0.95f, 0), 0.022f, 6); } if (high > 1.4f) foreach (int b in new[] { -1, 1 }) k.Tube(steel, at + V(-0.55f, 0.3f, b * 0.95f), at + V(0.55f, high - 0.1f, b * 0.95f), 0.016f, 5);
        }
    }
}
