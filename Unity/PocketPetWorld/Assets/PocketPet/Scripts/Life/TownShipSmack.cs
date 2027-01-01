using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The wooden fishing smack of the old harbors, one mast and a brown sail, that you can walk onto: steps down from the quay,
    /// the open deck with nets, crates and the fish hatch, and the little wheelhouse aft with its stove. Bow +z, waterline 0.
    public partial class Town
    {
        const float SmackL = 15, SmackB = 2.15f, SmackDeck = 0.6f; public const float SmackGate = 1.1f;
        static readonly string[] SmackNames = { "ANNA SOFIE", "HAVØRN", "MARGIT", "STELLA", "TWO BROTHERS", "NORDLYS", "ROSALIE", "FREYA", "SANTA CLARA", "JOHANNA", "PETREL", "OLD THOMAS" };
        static float SmackHalf(float z) => HullAt(z, SmackL, SmackB, 0.72f);
        static float SmackTop(float z) { float t = z / SmackL + 0.5f; return SmackDeck + 0.46f + 0.16f * (1 - t) * (1 - t) + 0.62f * t * t * t; }
        public static float SmackGap(float quay, bool over) => 1.55f + Mathf.Max(0.95f, (quay + (over ? 1.1f : 0) - SmackDeck) * 1.15f);

        public static void MoorSmack(Transform root, string id, Vector3 at, float yaw, string hull, string trim, int seed, int e, float gap, float shore, bool over)
        {
            string name = SmackNames[seed % SmackNames.Length]; var s = Moor(root, new Vessel(id, name, at, yaw, shore), y => SmackShell(y, hull, trim ?? "#F2EFE6", e, gap, over, name), y => SmackThings(y, e, seed), y => SmackRooms(y, seed), 14); s.NearAt = 48;
        }

        static void SmackShell(ShipYard y, string paint, string trim, int e, float gap, bool over, string name)
        {
            const float D = SmackDeck, L = SmackL; var side = Pt(paint, 0.45f); var band = Pt(trim, 0.4f); var plank = Sf("planks", "#B08A5E"); var spar = Wood("#B98A50"); var wood = Wood("#8A6242"); var rope = Pt("#3A342C", 0.1f); var dark = Pt("#26282B", 0.4f); var tan = Sf("weave", "#A8462F"); var steel = y.Steel;
            y.Hull(Pt("#5A2A24", 0.3f), band, side, wood, -L / 2, L / 2, SmackHalf, z => SmackHalf(z) * 0.86f, SmackTop, 0.9f, 0.6f, null, null, 26);
            // The hull narrows toward the water, so the deck is as wide as it is at that height.
            float In(float z) { float u = D / SmackTop(z), t = z / L + 0.5f, s = Mathf.Min(L / 2, z + 0.9f * t * t * t * (1 - u)), h = SmackHalf(s); return Mathf.Max(0.05f, Mathf.Lerp(h * 0.86f, h, Mathf.Pow(u, 0.8f)) - 0.07f); } y.Deck(plank, null, Rect.MinMaxRect(-SmackB, -L / 2 + 0.2f, SmackB, L * 0.4f), D, In); y.Deck(plank, null, Rect.MinMaxRect(-SmackB, L * 0.4f, SmackB, L * 0.465f), D, z => In(z) - 0.05f, null, false, 0.02f);
            // The bulwark's inner side, leaning out with the hull.
            for (int i = 0; i < 26; i++) foreach (int s in new[] { -1, 1 }) { float a = Mathf.Lerp(-L / 2 + 0.1f, L / 2 - 0.25f, i / 26f), b = Mathf.Lerp(-L / 2 + 0.1f, L / 2 - 0.25f, (i + 1) / 26f); Vector3 Lo(float z) => V(s * (In(z) + 0.03f), D - 0.03f, z); Vector3 Hi(float z) => V(s * Mathf.Max(0.02f, SmackHalf(z) - 0.05f), SmackTop(z), z); if (s < 0) y.K.Quad(band, Lo(a), Hi(a), Hi(b), Lo(b), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else y.K.Quad(band, Lo(b), Hi(b), Hi(a), Lo(a), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            { float z = -L / 2 + 0.1f, w = SmackHalf(z), t = SmackTop(z); y.K.Quad(band, V(w, D - 0.03f, z), V(w, t, z), V(-w, t, z), V(-w, D - 0.03f, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            // The wheelhouse: its door looks over the deck, with a window beside it for whoever steers and ports in the sides.
            var r = Rect.MinMaxRect(-1.12f, -5.5f, 1.12f, -2.3f); const float H = D + 2.22f; var cream = Pt(trim, 0.35f); y.House(cream, Sf("boards", "#B98A5A"), r, D, H, new[] { Pan(0, 0.8f, 1.1f, 1.75f) }, new[] { Pan(-0.52f, 0.72f, 1.1f, 1.75f), DoorCut(0.5f, 0.95f, 2.0f) }, new[] { Pan(-4.7f, 0.55f, 1.1f, 1.7f), Pan(-3.2f, 0.75f, 1.1f, 1.7f) }, new[] { Pan(-4.7f, 0.55f, 1.1f, 1.7f), Pan(-3.2f, 0.75f, 1.1f, 1.7f) });
            y.Box(wood, r.xMin - 0.14f, r.xMax + 0.14f, H, H + 0.09f, r.yMin - 0.14f, r.yMax + 0.3f); y.V.Roofs.Add(new Vessel.Block { R = r, Y0 = H, Y1 = H + 0.09f }); y.K.Cyl(dark, V(-0.7f, H + 0.09f, -4.9f), 0.07f, 0.75f, 10); y.K.Cyl(dark, V(-0.7f, H + 0.84f, -4.9f), 0.12f, 0.06f, 10);
            foreach (int s in new[] { -1, 1 }) { y.Box(s < 0 ? Shapes.Glow(Shapes.Hex("#E0402E")) : Shapes.Glow(Shapes.Hex("#3FC46B")), s * 1.14f, s * 1.22f, H - 0.35f, H - 0.2f, -2.7f, -2.55f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; y.K.Tube(i % 3 == 0 ? Pt("#C8322E", 0.4f) : Pt("#F4F1E8", 0.4f), V(s * 1.17f, H + 0.0f - 1.75f + Mathf.Sin(a) * 0.24f, -4.0f + Mathf.Cos(a) * 0.24f), V(s * 1.17f, H - 1.75f + Mathf.Sin(b) * 0.24f, -4.0f + Mathf.Cos(b) * 0.24f), 0.045f, 6, false); } }
            // Mast, boom with the sail rolled on it, gaff, bowsprit, and the lines that hold it all up.
            const float mz = 3.3f, top = 13.4f; y.Tube(spar, V(0, D, mz), V(0, top, mz - 0.3f), 0.14f, 9); y.Stop(-0.16f, 0.16f, D, 5, mz - 0.16f, mz + 0.16f); y.Tube(spar, V(0, H + 0.75f, mz - 0.25f), V(0, H + 1.0f, -5.9f), 0.085f, 7); y.Tube(spar, V(0, H + 1.12f, mz - 0.25f), V(0, H + 1.38f, -5.2f), 0.06f, 6);
            Loft(y.K, tan, u => V(0, H + 0.98f + u * 0.22f, Mathf.Lerp(mz - 0.35f, -5.6f, u)), u => new Vector2(0.2f, 0.24f) * (1 - u * 0.4f), Quaternion.identity, 8, 12); for (int i = 0; i < 9; i++) { float u = (i + 0.5f) / 9; y.K.Ring(rope, V(0, H + 0.98f + u * 0.22f, Mathf.Lerp(mz - 0.35f, -5.6f, u)), 0.02f, 0.02f, 4); }
            float nose = L / 2; y.Tube(spar, V(0, SmackTop(nose) - 0.1f, nose - 1.5f), V(0, SmackTop(nose) + 0.75f, nose + 2.6f), 0.085f, 7); void Line(Vector3 a, Vector3 b) => y.K.Tube(rope, a, b, 0.016f, 4, false); Line(V(0, top - 0.2f, mz - 0.3f), V(0, SmackTop(nose) + 0.73f, nose + 2.5f)); Line(V(0, top * 0.72f, mz - 0.2f), V(0, SmackTop(nose) + 0.1f, nose)); Line(V(0, top - 0.2f, mz - 0.3f), V(0, H + 1.0f, -5.8f));
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) Line(V(0, top * 0.82f, mz - 0.2f), V(s * SmackHalf(mz - 0.5f + i * 0.5f), SmackTop(mz), mz - 0.5f + i * 0.5f)); for (int j = 1; j < 7; j++) { float u = j / 9f; Vector3 R(int i) => Vector3.Lerp(V(s * SmackHalf(mz - 0.5f + i * 0.5f), SmackTop(mz), mz - 0.5f + i * 0.5f), V(0, top * 0.82f, mz - 0.2f), u); y.K.Tube(rope, R(0), R(2), 0.012f, 4, false); } }
            // Old tires over the side.
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { float z = -5 + i * 2.9f, x = s * (SmackHalf(z) + 0.1f); if (s == e && Mathf.Abs(z - SmackGate) < 0.8f) continue; y.K.Tube(Pt("#26282B", 0.1f), V(x - 0.07f, 0.55f, z), V(x + 0.07f, 0.55f, z), 0.27f, 14); y.K.Tube(rope, V(x, 0.8f, z), V(x - s * 0.1f, SmackTop(z), z), 0.014f, 4, false); }
            foreach (int s in new[] { -1, 1 }) y.Say(name, s * (SmackHalf(4.3f) + 0.02f), 0.98f, 4.3f, s < 0 ? 103 : 257, 1.7f, 0.22f, "#F4F1E8"); y.Say(name, 0, 0.85f, -L / 2 - 0.05f, 0, 1.7f, 0.22f, "#F4F1E8");
            QuaySteps(y, e, gap, over, 1.4f, SmackGate, D);
        }

        /// What's lying about on deck: the hatch over the fish, crates with the catch, nets with their corks, a winch, coils, an anchor.
        static IEnumerator SmackThings(ShipYard y, int e, int seed)
        {
            const float D = SmackDeck; var wood = Wood("#8A6242"); var dark = Pt("#26282B", 0.4f); var rope = Sf("weave", "#D8C9A4"); var net = Sf("weave", seed % 2 == 0 ? "#2F6F62" : "#8A5A34"); var silver = Pt("#B9C6CC", 0.75f); var iron = Pt("#4A5157", 0.5f);
            y.Bulk(wood, -0.55f, 0.55f, D, D + 0.34f, -1.05f, 0.0f); for (int i = 0; i < 5; i++) y.Box(Wood("#A57A50"), -0.6f, 0.6f, D + 0.34f, D + 0.39f, -1.08f + i * 0.223f, -1.08f + (i + 0.92f) * 0.223f);
            for (int i = 0; i < 3; i++) { float x = -e * 1.35f, z = 2.2f - i * 0.86f, h = D + (i == 1 ? 0.3f : 0); if (i == 1) y.Box(Pt("#2F6FB5", 0.4f), x - 0.27f, x + 0.27f, D, D + 0.28f, z - 0.38f, z + 0.38f); y.Box(i == 2 ? Pt("#D98A2E", 0.4f) : Pt("#2F6FB5", 0.4f), x - 0.27f, x + 0.27f, h, h + 0.24f, z - 0.38f, z + 0.38f); y.Stop(x - 0.27f, x + 0.27f, D, h + 0.24f, z - 0.38f, z + 0.38f); for (int j = 0; j < 7; j++) y.K.Tube(silver, V(x - 0.17f + j % 2 * 0.2f, h + 0.26f, z - 0.3f + j * 0.09f), V(x + 0.03f + j % 2 * 0.17f, h + 0.28f, z - 0.27f + j * 0.09f), 0.035f, 6, true, 0.012f); } yield return null;
            // The winch and the anchor up forward.
            y.Bulk(iron, -0.5f, 0.5f, D, D + 0.12f, 4.15f, 4.65f); foreach (int s in new[] { -1, 1 }) y.Box(iron, s * 0.42f - 0.04f, s * 0.42f + 0.04f, D + 0.12f, D + 0.6f, 4.25f, 4.55f); y.Tube(rope, V(-0.3f, D + 0.45f, 4.4f), V(0.3f, D + 0.45f, 4.4f), 0.17f, 14); y.Tube(dark, V(-0.62f, D + 0.45f, 4.4f), V(0.62f, D + 0.45f, 4.4f), 0.05f, 8); y.Stop(-0.5f, 0.5f, D, D + 0.62f, 4.15f, 4.65f);
            y.Tube(dark, V(0.1f, D + 0.06f, 5.0f), V(0.1f, D + 0.1f, 5.9f), 0.035f, 6); y.Tube(dark, V(-0.25f, D + 0.12f, 5.85f), V(0.1f, D + 0.06f, 5.98f), 0.04f, 6); y.Tube(dark, V(0.45f, D + 0.12f, 5.85f), V(0.1f, D + 0.06f, 5.98f), 0.04f, 6);
            // Nets heaped aft of the house, with their corks; coils of rope.
            for (int i = 0; i < 6; i++) y.K.Dome(net, V(-0.75f + i * 0.3f, D, -6.35f + i % 2 * 0.22f), 0.36f, 0.3f + i % 3 * 0.08f, 10, 4); y.Stop(-1.0f, 1.0f, D, D + 0.45f, -6.75f, -5.95f); for (int i = 0; i < 9; i++) y.K.Dome(Pt("#E06A2B", 0.3f), V(-0.85f + i * 0.21f, D + 0.3f + i % 3 * 0.05f, -6.05f - i % 2 * 0.1f), 0.065f, 0.1f, 8, 3); foreach (float z in new[] { 5.2f, -1.7f }) for (int i = 0; i < 4; i++) y.K.Tube(rope, V(z > 0 ? -0.55f : -e * 1.4f, D + 0.03f + i * 0.05f, z), V(z > 0 ? -0.55f : -e * 1.4f, D + 0.08f + i * 0.05f, z), 0.26f - i * 0.02f, 16);
            yield return y.Up("Deck gear");
        }

        static IEnumerator SmackRooms(ShipYard y, int seed)
        {
            const float D = SmackDeck; var wood = Wood("#6E4630"); var dark = Pt("#26282B", 0.5f); var brass = Pt("#C9A24E", 0.8f); var paper = Pt("#DDE8E4", 0.2f);
            // The wheel under the front window; the stove aft to port, a bench with a cushion across the back.
            y.Bulk(wood, -0.72f, -0.32f, D, D + 0.85f, -2.62f, -2.42f); BoatWheel(y, V(-0.52f, D + 0.98f, -2.74f), 0.27f, wood, brass); y.K.Dome(brass, V(-0.52f, D + 0.85f, -2.52f), 0.1f, 0.11f, 12, 4);
            y.Bulk(dark, -1.02f, -0.5f, D, D + 0.55f, -5.1f, -4.65f); y.K.Cyl(dark, V(-0.7f, D + 0.55f, -4.9f), 0.07f, 1.65f, 10); y.Box(Shapes.Glow(Shapes.Hex("#FF8A3C")), -0.5f, -0.49f, D + 0.18f, D + 0.34f, -4.97f, -4.78f); y.K.Cyl(Pt("#2F5F7A", 0.6f), V(-0.88f, D + 0.55f, -4.76f), 0.08f, 0.15f, 12);
            y.Bulk(wood, -0.3f, 1.04f, D, D + 0.42f, -5.42f, -4.95f); y.Box(Sf("weave", "#2F5F9A"), -0.29f, 1.03f, D + 0.42f, D + 0.5f, -5.41f, -4.93f); y.Box(wood, -1.05f, -0.75f, D + 0.95f, D + 0.98f, -4.4f, -3.3f); y.Box(paper, -1.02f, -0.78f, D + 0.98f, D + 0.985f, -4.1f, -3.5f); y.K.Cyl(Pt("#F2EFE6", 0.5f), V(-0.9f, D + 0.98f, -4.25f), 0.04f, 0.1f, 10); yield return null;
            y.Lamp(0, D + 2.2f, -3.7f, 4, 1.6f, "#FFD9A0", false); y.K.Tube(brass, V(0, D + 2.2f, -3.7f), V(0, D + 2.0f, -3.7f), 0.012f, 4); y.K.Dome(Shapes.Glow(Shapes.Hex("#FFD58A")), V(0, D + 1.86f, -3.7f), 0.08f, 0.14f, 10, 4);
            var wh = y.Use("smackwheel", "The wheel", V(-0.52f, D + 1, -2.7f), V(0.7f, 0.8f, 0.4f), V(-0.45f, D, -3.3f), 0); wh.Add(new Act { Name = "Hold her steady", Minutes = 8, Main = Need.Fun, Gain = 260, Line = "Steady as she goes. She's tied to a wall." }); var b = y.Use("smackbench", "Bench by the stove", V(0.4f, D + 0.5f, -5.2f), V(1.3f, 0.6f, 0.5f), V(0.4f, D, -4.55f), 180, D + 0.48f, V(0.4f, D, -5.15f), 0); b.Add(new Act { Name = "Warm up by the stove", Minutes = 20, Pose = Pose.Sit, Main = Need.Energy, Gain = 60, Also = new[] { (Need.Fun, 30f) }, Line = "Coffee, tar and yesterday's herring." });
            yield return y.Up("Wheelhouse");
        }
    }
}
