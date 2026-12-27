using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Behind the tellers at Maple Trust: a thick wall, a round door on one big hinge, and the vault itself with its
    /// deposit boxes, a steel table and the money on its shelves.
    public partial class Workplace
    {
        public const float BankD = 19, VaultZ = 12, VaultX = 9.5f;
        /// Something in here worth carrying out: where it is, what it's worth, and the thing itself.
        public class Loot { public Vector3 At, From; public int Worth; public GameObject Thing; public bool Gone, Drawer; }
        public readonly List<Loot> Loots = new List<Loot>();
        public Transform VaultDoorway { get; private set; }
        public Transform VaultWheel { get; private set; }
        public Renderer TimeLock { get; private set; }
        public Vector3 VaultFront => P(VaultX, 0, 10.9f);
        public Vector3 TimeLockAt => P(12.1f, 1.55f, VaultZ - 0.3f);
        public Vector3 ButtonAt => P(8.35f, 0.9f, 7.74f);
        bool vaultClosed;

        System.Collections.IEnumerator BankVaultSteps()
        {
            var wall = PocketPet.Surf.Get("ashlar", "#CFC6B3"); var steel = Shapes.Mat(Shapes.Hex("#A3AAB2"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#4A5058"), 0.65f); var brass = Shapes.Mat(Shapes.Hex("#C9A24E"), 0.75f); var black = Shapes.Mat(Shapes.Hex("#15171B"), 0.4f);
            float H = Skin.H; const float R = 1.18f, cy = 1.22f, half = 1.45f, front = VaultZ - 0.25f, back = VaultZ + 0.25f, top = 2.75f;
            // The wall, solid either side of the door and over it.
            foreach (var (a, b) in new[] { (0f, VaultX - half), (VaultX + half, W) }) { Shapes.Box(root, P((a + b) / 2, 0.55f, VaultZ), V(b - a, 1.1f, 0.5f), wall, "Vault wall"); UpperWall(P((a + b) / 2, (1.1f + H) / 2, VaultZ), V(b - a, H - 1.1f, 0.5f), wall); }
            UpperWall(P(VaultX, (top + H) / 2, VaultZ), V(half * 2, H - top, 0.5f), wall); WallX((int)VaultZ, 0, (int)W, (int)VaultX);
            yield return null;
            // A steel plate with a round hole in it, a brass lip, and the short tunnel through the wall.
            var k = new Kit { Chart = true }; const int n = 48; Vector3 On(int i, float r, float z) { float a = i * Mathf.PI * 2 / n; return P(VaultX + Mathf.Cos(a) * r, Mathf.Max(0.012f, cy + Mathf.Sin(a) * r), z); }
            Vector3 Edge(int i, float z) { float a = i * Mathf.PI * 2 / n, c = Mathf.Cos(a), s = Mathf.Sin(a); float t = Mathf.Min(Mathf.Abs(c) < 1e-4f ? 99 : half / Mathf.Abs(c), Mathf.Abs(s) < 1e-4f ? 99 : (s > 0 ? top - cy : cy) / Mathf.Abs(s)); return P(VaultX + c * t, cy + s * t, z); }
            for (int i = 0; i < n; i++)
            {
                k.Face(steel, On(i, R, front - 0.02f), Edge(i, front - 0.02f), Edge(i + 1, front - 0.02f), On(i + 1, R, front - 0.02f), Vector2.one * 0.5f); k.Face(steel, On(i + 1, R, back + 0.02f), Edge(i + 1, back + 0.02f), Edge(i, back + 0.02f), On(i, R, back + 0.02f), Vector2.one * 0.5f);
                k.Face(dark, On(i, R, front - 0.02f), On(i + 1, R, front - 0.02f), On(i + 1, R, back + 0.02f), On(i, R, back + 0.02f), Vector2.one * 0.5f); if (cy + Mathf.Sin(i * Mathf.PI * 2 / n) * R > 0.05f) k.Tube(brass, On(i, R + 0.02f, front - 0.03f), On(i + 1, R + 0.02f, front - 0.03f), 0.028f, 8, false);
                if (i % 4 == 2 && i < 26) k.Dome(brass, On(i, R + 0.16f, front - 0.03f), 0.028f, 0.028f, 10, 3);
            }
            k.Build(root, "Vault frame", true, true); yield return null;
            // The door: a plug as thick as your arm is long, with its bolts, spokes and wheel, hanging on the left.
            var hinge = Group("Vault door", V(VaultX - R - 0.14f, 0, front - 0.03f)).transform; VaultDoorway = hinge; k = new Kit { Chart = true }; float hx = R + 0.14f; Vector3 L(float x, float y, float z) => V(hx + x, cy + y, z);
            void Round(Material m, float r, float z0, float z1, float r1 = -1) => k.Tube(m, L(0, 0, z0), L(0, 0, z1), r, 56, true, r1 < 0 ? r : r1);
            Round(steel, R + 0.09f, 0.0f, -0.16f); Round(dark, R - 0.02f, 0.36f, 0.0f); Round(brass, R * 0.72f, -0.16f, -0.185f); Round(steel, R * 0.68f, -0.185f, -0.2f); Round(dark, 0.2f, -0.2f, -0.3f, 0.15f);
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; var c = V(Mathf.Cos(a), Mathf.Sin(a), 0); k.Tube(brass, L(c.x * (R - 0.04f), c.y * (R - 0.04f), 0.2f), L(c.x * (R + 0.05f), c.y * (R + 0.05f), 0.2f), 0.045f, 12); k.Dome(brass, L(c.x * (R + 0.0f), c.y * (R + 0.0f), -0.17f), 0.018f, 0.015f, 8, 3); }
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; k.Tube(dark, L(Mathf.Cos(a) * 0.24f, Mathf.Sin(a) * 0.24f, -0.215f), L(Mathf.Cos(a) * R * 0.64f, Mathf.Sin(a) * R * 0.64f, -0.215f), 0.02f, 8); }
            foreach (float y in new[] { -0.62f, 0.62f }) { k.Tube(dark, V(0, cy + y - 0.2f, -0.06f), V(0, cy + y + 0.2f, -0.06f), 0.075f, 18); k.Box(steel, V(0.24f, cy + y, -0.09f), V(0.5f, 0.17f, 0.1f)); }
            k.Build(hinge, "Door"); yield return null;
            VaultWheel = new GameObject("Wheel").transform; VaultWheel.SetParent(hinge, false); VaultWheel.localPosition = L(0, 0, -0.33f); k = new Kit { Chart = true };
            for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16; k.Tube(brass, V(Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.34f, 0), V(Mathf.Cos(b) * 0.34f, Mathf.Sin(b) * 0.34f, 0), 0.022f, 10, false); }
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f + 0.3f; k.Tube(brass, Vector3.zero, V(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, 0), 0.017f, 10); k.Tube(black, V(Mathf.Cos(a) * 0.41f, Mathf.Sin(a) * 0.41f, 0), V(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0), 0.026f, 12); }
            k.Tube(brass, V(0, 0, 0.06f), V(0, 0, -0.05f), 0.07f, 20); k.Build(VaultWheel, "Wheel"); SetVault(0);
            yield return null;
            // The time lock beside it, and the button nobody is supposed to know about.
            k = new Kit { Chart = true }; var t = TimeLockAt; k.Box(dark, t, V(0.46f, 0.62f, 0.1f)); k.Box(steel, t + V(0, -0.19f, -0.052f), V(0.36f, 0.16f, 0.008f)); for (int i = 0; i < 12; i++) k.Box(black, t + V(-0.13f + i % 4 * 0.087f, -0.14f - i / 4 * 0.05f, -0.06f), V(0.06f, 0.034f, 0.01f)); for (int i = 0; i < 3; i++) k.Dome(brass, t + V(-0.13f + i * 0.13f, 0.25f, -0.06f), 0.012f, 0.012f, 8, 3); k.Tube(dark, t + V(0, 0.31f, 0), t + V(0, 1.0f, 0), 0.02f, 8);
            var b0 = ButtonAt; k.Box(black, b0 + V(0, 0.03f, 0), V(0.1f, 0.03f, 0.07f)); k.Tube(Shapes.Mat(Shapes.Hex("#D8342C"), 0.6f), b0 + V(0, 0.018f, 0), b0 + V(0, -0.012f, 0), 0.024f, 16); k.Build(root, "Time lock", false, true);
            TimeLock = Shapes.Box(root, t + V(0, 0.09f, -0.055f), V(0.36f, 0.2f, 0.012f), Shapes.Glow(Shapes.Hex("#FF5A3C")), "Time lock screen").GetComponent<Renderer>(); yield return null;

            // Inside: deposit boxes on both sides, floor to shoulder and over.
            k = new Kit { Chart = true }; var box = Shapes.Mat(Shapes.Hex("#B7A97F"), 0.6f); var box2 = Shapes.Mat(Shapes.Hex("#A8996C"), 0.6f); const float z0 = VaultZ + 1.0f, z1 = BankD - 0.5f;
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? 4.4f : W - 3.4f; k.Box(dark, P(x + e * 0.3f, 1.25f, (z0 + z1) / 2), V(0.6f, 2.5f, z1 - z0)); int cols = 20; float w = (z1 - z0 - 0.1f) / cols; for (int r = 0; r < 12; r++) { float y = 0.2f + r * 0.19f, h = 0.175f; for (int c = 0; c < cols; c++) { if (r > 9 && c % 2 == 1) continue; float cw = r > 9 ? w * 2 : w; var at = P(x - e * 0.012f, y, z0 + 0.05f + (c + (r > 9 ? 1 : 0.5f)) * w); k.Box((r * 7 + c * 3) % 5 == 0 ? box2 : box, at, V(0.024f, h - 0.015f, cw - 0.015f)); k.Dome(dark, at + V(-e * 0.012f, 0, cw * 0.28f), 0.012f, 0.012f, 6, 2); } }
                yield return null;
                // The corners behind the boxes are walled off.
                float wx = e < 0 ? 1.85f : W - 1.4f; Shapes.Box(root, P(e < 0 ? 2.05f : W - 1.4f, 0.55f, (VaultZ + BankD) / 2), V(e < 0 ? 4.1f : 2.8f, 1.1f, BankD - VaultZ - 0.1f), wall, "Vault side"); UpperWall(P(e < 0 ? 2.05f : W - 1.4f, (1.1f + H) / 2, (VaultZ + BankD) / 2), V(e < 0 ? 4.1f : 2.8f, H - 1.1f, BankD - VaultZ - 0.1f), wall);
            }
            for (int x = 0; x < (int)W; x++) for (int z = (int)VaultZ; z < (int)BankD; z++) if (x < 5 || x >= (int)W - 4) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            // Steel shelves along the back, a table in the middle, a rolling ladder's rail and a small camera.
            for (int i = 0; i < 4; i++) { float x = 5.9f + i * 2.1f; foreach (float px in new[] { -0.92f, 0.92f }) foreach (float pz in new[] { 18.2f, 18.7f }) k.Box(steel, P(x + px, 1.05f, pz), V(0.05f, 2.1f, 0.05f)); foreach (float y in new[] { 0.35f, 0.95f, 1.55f, 2.08f }) k.Box(steel, P(x, y, 18.45f), V(1.88f, 0.03f, 0.55f)); Block(V(x, 0, 18.45f), 0, V(1.9f, 2, 0.5f)); }
            k.Box(steel, P(9.5f, 0.88f, 15.4f), V(2.6f, 0.05f, 1.1f)); k.Box(steel, P(9.5f, 0.3f, 15.4f), V(2.5f, 0.03f, 1.0f)); foreach (float x in new[] { -1.22f, 1.22f }) foreach (float z in new[] { -0.48f, 0.48f }) k.Box(dark, P(9.5f + x, 0.44f, 15.4f + z), V(0.06f, 0.88f, 0.06f)); Block(V(9.5f, 0, 15.4f), 0, V(2.6f, 0.9f, 1.1f));
            k.Build(root, "Vault", true, true); yield return null;

            // The money. One shape for a shelf of banded bricks, one for gold; every pile is its own thing, so it can go in a bag.
            var brick = new Kit { Chart = true }; var note = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var paper = Shapes.Mat(Shapes.Hex("#E2E6D6"), 0.1f); var band = Shapes.Mat(Shapes.Hex("#D9B65A"), 0.2f);
            for (int i = 0; i < 40; i++) { var at = V(-0.68f + i % 5 * 0.34f, 0.032f + i / 10 * 0.062f, i / 5 % 2 * 0.17f - 0.085f); if (i / 10 == 3 && i % 3 == 0) continue; float yaw = (i * 37 % 7) - 3; brick.Box(paper, at, V(0.31f, 0.056f, 0.145f), yaw); brick.Box(note, at + V(0, 0.0285f, 0), V(0.31f, 0.0012f, 0.145f), yaw); brick.Box(band, at, V(0.04f, 0.059f, 0.148f), yaw); }
            var pile = brick.Build(root, "Money"); yield return null;
            var bars = new Kit { Chart = true }; var gold = Shapes.Mat(Shapes.Hex("#E9BE4F"), 0.85f); for (int i = 0; i < 14; i++) { int row = i < 8 ? 0 : 1; bars.Box(gold, V(-0.42f + (i - row * 8) % 4 * 0.28f + row * 0.05f, 0.03f + row * 0.055f, (i - row * 8) / 4 * 0.12f - 0.06f), V(0.25f, 0.05f, 0.085f)); } var ingots = bars.Build(root, "Gold");
            for (int i = 0; i < 4; i++) for (int r = 0; r < 2; r++) Take(i + r == 0 ? pile : Object.Instantiate(pile, root), P(5.9f + i * 2.1f, r == 0 ? 0.965f : 1.565f, 18.42f), P(5.9f + i * 2.1f, 0, 17.4f), 26000 + (i * 7 + r * 3) % 5 * 2500);
            Take(ingots, P(9.5f, 0.905f, 15.4f), P(9.5f, 0, 14.4f), 78000);
            void Take(GameObject g, Vector3 at, Vector3 from, int worth) { g.transform.position = at; Loots.Add(new Loot { At = at, From = from, Worth = worth, Thing = g }); }
            for (int i = 0; i < 4; i++) Loots.Add(new Loot { At = P(6 + i * 2.3f, 1.0f, 7.7f), From = P(6 + i * 2.3f, 0, 8.4f), Worth = 5200 + i * 700, Drawer = true });
        }

        /// 0 shut, 1 standing wide open.
        public void SetVault(float open)
        {
            if (VaultDoorway == null) return; VaultDoorway.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 1, open)) * 112, 0); if (VaultWheel != null) VaultWheel.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp01(open / 0.25f) * -270);
            bool shut = open < 0.7f; if (shut == vaultClosed) return; vaultClosed = shut; Grid.SetWall(new Vector2Int((int)O.x + (int)VaultX, (int)O.z + (int)VaultZ - 1), new Vector2Int((int)O.x + (int)VaultX, (int)O.z + (int)VaultZ), shut);
        }
    }
}
