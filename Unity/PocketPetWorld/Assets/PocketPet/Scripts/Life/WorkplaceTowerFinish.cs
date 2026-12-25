using UnityEngine;

namespace PocketPet
{
    /// The finish on the office floors of the towers: baseboards, door frames, fabric cubicle panels, restroom
    /// stalls and the walls that stand free in the lobbies.
    public partial class Workplace
    {
        /// A baseboard on both sides of a wall.
        void Baseboard(float x0, float z0, float x1, float z1)
        {
            var m = Look.Paint("#F1EFE9"); bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = alongX ? x1 - x0 : z1 - z0, half = (alongX ? Mathf.Max(0.12f, z1 - z0) : Mathf.Max(0.12f, x1 - x0)) / 2 + 0.007f; var c = P((x0 + x1) / 2, 0.055f, (z0 + z1) / 2); if (len < 0.1f) return;
            foreach (int e in new[] { -1, 1 }) lowWalls.Box(m, c + (alongX ? V(0, 0, e * half) : V(e * half, 0, 0)), alongX ? V(len, 0.11f, 0.014f) : V(0.014f, 0.11f, len));
        }

        /// The frame round an opening in a wall that runs along x, and the piece of wall above it.
        void DoorFrame(float x0, float x1, float z, Material wall)
        {
            var m = Look.Paint("#F1EFE9"); const float h = 2.15f; float mid = (x0 + x1) / 2, w = x1 - x0; UpperWall(P(mid, (h + Skin.H) / 2, z), V(w, Skin.H - h, 0.12f), wall);
            foreach (int e in new[] { -1, 1 }) tallWalls.Box(m, P(mid + e * (w / 2 + 0.01f), h / 2, z), V(0.09f, h, 0.17f)); tallWalls.Box(m, P(mid, h + 0.03f, z), V(w + 0.2f, 0.09f, 0.17f), 0, 0.5f, true, true);
        }

        /// A fabric office panel in an aluminum frame, with a few notes pinned to it.
        void CubePanel(float x0, float z0, float x1, float z1, float h)
        {
            bool alongX = x1 - x0 > z1 - z0; float len = alongX ? x1 - x0 : z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; int seed = Mathf.RoundToInt(cx * 7 + cz * 13); var cloth = Surf.Get("weave", "#8E98A3"); var lower = Surf.Get("weave", "#66717E"); var alu = Shapes.Mat(Shapes.Hex("#B4B9BE"), 0.65f);
            void B(Material m, float t, float y, float off, float along, float tall, float deep) => lowWalls.Box(m, alongX ? P(cx + t, y, cz + off) : P(cx + off, y, cz + t), alongX ? V(along, tall, deep) : V(deep, tall, along), 0, 0.5f, true, true);
            B(lower, 0, h * 0.31f, 0, len - 0.06f, h * 0.5f, 0.05f); B(cloth, 0, h * 0.77f, 0, len - 0.06f, h * 0.42f, 0.05f); B(alu, 0, h - 0.012f, 0, len, 0.03f, 0.066f); B(alu, 0, 0.045f, 0, len, 0.09f, 0.06f); B(alu, 0, h * 0.56f, 0, len - 0.06f, 0.014f, 0.058f);
            foreach (int e in new[] { -1, 1 }) B(alu, e * (len / 2 - 0.02f), h / 2, 0, 0.04f, h, 0.066f); if (len > 2) B(alu, 0, h / 2, 0, 0.02f, h, 0.056f);
            string[] notes = { "#F7F4EA", "#F6E27A", "#F2B8B0", "#BFE0D2", "#FFFFFF" }; for (int i = 0; i < 5; i++) { int k = Mathf.Abs(seed + i * 5); B(Shapes.Mat(Shapes.Hex(notes[k % 5]), 0.1f), (i - 2) * len * 0.17f + k % 3 * 0.03f, h * (0.72f + k % 4 * 0.035f), (k % 2 == 0 ? -1 : 1) * 0.027f, k % 5 == 0 || k % 5 == 4 ? 0.17f : 0.08f, k % 5 == 0 || k % 5 == 4 ? 0.22f : 0.08f, 0.003f); }
        }

        /// The wall behind a lobby's front desk: stone or timber with brass lines, and pictures on the side the elevators see.
        void LobbyWall(float cx, float z, float w, float h, Material m, int seed)
        {
            var k = new Kit { Chart = true }; var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.85f); var dark = Surf.Get("timber", "#3E2B20"); k.Box(m, P(cx, h / 2, z), V(w, h, 0.2f)); k.Box(brass, P(cx, h + 0.012f, z), V(w + 0.02f, 0.025f, 0.22f)); k.Box(brass, P(cx, 0.05f, z), V(w + 0.02f, 0.1f, 0.22f));
            foreach (int e in new[] { -1, 1 }) for (float x = w / 2 - 0.05f; x > w / 2 - 1.0f; x -= 0.09f) foreach (int s in new[] { -1, 1 }) k.Box(dark, P(cx + e * x, h / 2, z + s * 0.12f), V(0.045f, h - 0.1f, 0.05f));
            k.Build(root, "Lobby wall", true, true); BlockRect(cx - w / 2, z - 0.12f, cx + w / 2, z + 0.12f);
            foreach (int e in new[] { -1, 0, 1 }) Town.Fit.Picture(root, P(cx + e * (w - 2.2f) * 0.32f, 1.6f, z + 0.115f), 180, (w - 2.2f) * 0.27f, 1.25f, seed + e + 1, "#2A1D14");
            Put(new[] { "bench" }, V(cx, 0, z + 0.5f), 0, V(2.0f, 0.46f, 0.45f));
        }

        /// A restroom from x0 to x1 behind the corridor wall: tiled, two stalls at the back, sinks and a mirror on one side.
        void RestroomFittings(float x0, float x1, bool sinkLeft, string hex)
        {
            const float z0 = 12, z1 = 17.8f; var tile = Surf.Get("tile", hex, 1.4f); var panel = Shapes.Mat(Shapes.Hex("#6F7F88"), 0.5f); var steel = Shapes.Mat(Shapes.Hex("#C2C7CB"), 0.8f); float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            Look.Ground(root, new Rect(O.x + x0 + 0.06f, O.z + z0 + 0.06f, x1 - x0 - 0.12f, z1 - z0), 0.01f, Surf.Get("tile", "#AEB4B4", 0.8f), "Restroom floor");
            tallWalls.Box(tile, P(cx, 1.1f, z1 - 0.01f), V(x1 - x0 - 0.12f, 2.2f, 0.02f)); foreach (int e in new[] { -1, 1 }) tallWalls.Box(tile, P(cx + e * ((x1 - x0) / 2 - 0.07f), 0.75f, cz), V(0.018f, 1.5f, z1 - z0 - 0.14f));
            var k = new Kit { Chart = true }; float w = (x1 - x0 - 0.12f) / 2; for (int s = 0; s <= 2; s++) { float x = x0 + 0.06f + s * w; if (s == 1) k.Box(panel, P(x, 1.12f, 16.7f), V(0.03f, 1.75f, 2.0f), 0, 0.5f, true, true); k.Box(panel, P(x + (s == 0 ? 0.1f : s == 2 ? -0.1f : 0), 1.0f, 15.7f), V(0.2f, 2.0f, 0.035f)); }
            k.Tube(steel, P(x0 + 0.08f, 2.02f, 15.7f), P(x1 - 0.08f, 2.02f, 15.7f), 0.016f, 8);
            for (int s = 0; s < 2; s++) { float x = x0 + 0.06f + s * w + 0.22f; k.Box(panel, P(x, 1.12f, 16.0f), V(0.03f, 1.75f, 0.6f), 0, 0.5f, true, true); k.Tube(steel, P(x + 0.02f, 1.1f, 16.22f), P(x + 0.05f, 1.1f, 16.22f), 0.018f, 10); Put(new[] { "toilet" }, V(x0 + 0.06f + (s + 0.5f) * w, 0, 17.38f), 180, V(0.42f, 0.78f, 0.68f)); }
            k.Build(root, "Stalls", true, true); int f = sinkLeft ? 90 : 270; float wall = sinkLeft ? x0 + 0.09f : x1 - 0.09f, d = sinkLeft ? 1 : -1;
            foreach (float z in new[] { 13.7f, 14.6f }) { Put(new[] { "bathroomSink" }, V(wall + d * 0.24f, 0, z), f, V(0.85f, 0.88f, 0.44f), false); Skin.Tall.Add(Put(new[] { "bathroomMirror" }, V(wall, 1.2f, z), f, V(0.7f, 0.85f, 0.05f), false)); }
            Put(new[] { "trashcan" }, V(wall + d * 0.2f, 0, 13.0f), f, V(0.3f, 0.5f, 0.3f), false);
        }
    }
}
