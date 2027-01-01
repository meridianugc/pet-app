using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The long low boat with a glass roof that shows visitors round a river city, tied up at the quay: down the steps, tables along
    /// the windows, a bar, and the wheel in the bow. Bow toward +z, waterline at y 0; the quay lies on side `e`.
    public partial class Town
    {
        const float TourL = 22, TourB = 2.35f, TourDeck = 0.85f, TourFloor = 0.15f, TourRoof = 2.98f; public const float TourGate = -8.5f, TourHalfBeam = TourB;
        static readonly Rect TourSaloon = Rect.MinMaxRect(-1.85f, -6.4f, 1.85f, 6.5f);
        static readonly string[] TourNames = { "WATER LILY", "GREY HERON", "LITTLE OTTER", "KINGFISHER", "MERRY WIDOW", "MAYFLY", "OLD FAITHFUL", "SWALLOW", "MOONRAKER", "SUNDAY BEST", "MARGUERITE", "BLUE DANCER" };
        static float TourHalf(float z) => HullAt(z, TourL, TourB, 0.86f);

        /// How far the boat's middle lies from the quay's edge: room for the steps down. `over`: there's a rail on the quay to climb over.
        public static float TourGap(float quay, bool over) => 2.1f + Mathf.Max(0.9f, (quay + (over ? 1.1f : 0) - TourDeck) * 1.15f);

        /// `gap` from her middle to the quay's edge, `shore` how high the quay is (world).
        public static void MoorTour(Transform root, string id, Vector3 at, float yaw, string hull, int seed, int e, float gap, float shore, bool over)
        {
            string name = TourNames[seed % TourNames.Length]; var s = Moor(root, new Vessel(id, name, at, yaw, shore), y => TourShell(y, hull, seed, e, gap, over, name), y => TourThings(y, e, seed), y => TourRooms(y, seed), 20); s.NearAt = 50;
        }

        static void TourShell(ShipYard y, string paint, int seed, int e, float gap, bool over, string name)
        {
            var side = Pt(paint, 0.55f); var white = Pt("#F4F2EC", 0.5f); var teak = Sf("planks", "#B98F62"); var wood = Sf("boards", "#8A5A34"); var steel = y.Steel; const float D = TourDeck, F = TourFloor; var r = TourSaloon; float Top(float z) => D + 0.1f + 0.5f * Mathf.Pow(Mathf.Clamp01((z - 5) / 6), 2);
            y.Hull(Pt("#7A2E28", 0.3f), white, side, wood, -TourL / 2, TourL / 2, TourHalf, z => TourHalf(z) * 0.95f, Top, 1.1f, 0.5f, white, z => D, 28);
            y.Deck(teak, null, Rect.MinMaxRect(-TourB, -TourL / 2 + 0.05f, TourB, r.yMin), D, z => TourHalf(z) - 0.05f); y.Deck(teak, null, Rect.MinMaxRect(-TourB, r.yMin, TourB, TourL / 2 - 0.5f), D, z => TourHalf(z) - 0.05f, new[] { r }, false);
            // The saloon: glass all round and over your head, in white ribs.
            y.Deck(Sf("planks", "#8C6844"), null, r, F); var panes = new Notch[6]; for (int i = 0; i < 6; i++) panes[i] = Pan(-5.3f + i * 2.13f, 1.94f, 0.95f, 2.45f); y.House(white, wood, r, F, TourRoof - 0.1f, new[] { new Notch { At = 0, W = 1.05f, Y0 = D - F - 0.02f, Y1 = TourRoof - F - 0.12f }, Pan(-1.2f, 0.8f, 0.95f, 2.45f), Pan(1.2f, 0.8f, 0.95f, 2.45f) }, new[] { Pan(-0.9f, 1.55f, 0.95f, 2.45f), Pan(0.9f, 1.55f, 0.95f, 2.45f) }, panes, panes);
            foreach (int s in new[] { -1, 1 }) { y.Box(white, s * 1.78f, s * 1.98f, TourRoof - 0.1f, TourRoof + 0.04f, r.yMin - 0.15f, r.yMax + 0.25f); y.Box(white, s * 0.05f, s * 0.62f, TourRoof - 0.02f, TourRoof + 0.06f, r.yMin - 0.15f, r.yMax + 0.25f); } for (int i = 0; i <= 6; i++) { float z = Mathf.Lerp(r.yMin, r.yMax, i / 6f); y.Box(white, -1.95f, 1.95f, TourRoof - 0.1f, TourRoof + 0.02f, z - 0.06f, z + 0.06f); }
            foreach (int s in new[] { -1, 1 }) y.Glass.Box(Fit.HouseGlass, V(s * 1.2f, TourRoof - 0.02f, (r.yMin + r.yMax) / 2), V(1.16f, 0.03f, r.height), Quaternion.identity, Vector2.one, true, true); y.V.Roofs.Add(new Vessel.Block { R = r, Y0 = TourRoof - 0.1f, Y1 = TourRoof });
            y.Stair(Rect.MinMaxRect(-0.48f, r.yMin, 0.48f, r.yMin + 1.15f), true, D, F, wood, false); foreach (int s in new[] { -1, 1 }) y.Rail(steel, V(s * 0.55f, F, r.yMin + 0.05f), V(s * 0.55f, F, r.yMin + 1.1f), 0.95f);
            for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) { float z = -9.4f + i * 3.4f, x = s * (TourHalf(z) + 0.1f); y.K.Cyl(Pt("#26282B", 0.2f), V(x, 0.2f, z), 0.13f, 0.62f, 12); y.K.Tube(Pt("#D8C9A4", 0.1f), V(x, 0.82f, z), V(x - s * 0.1f, D + 0.14f, z), 0.014f, 4, false); }
            foreach (int s in new[] { -1, 1 }) y.Say(name, s * (TourHalf(8.2f) * 0.985f + 0.02f), 0.62f, 7.7f, s < 0 ? 98 : 262, 2.2f, 0.26f, "#F4F1E8"); y.Say(name, 0, 0.6f, -TourL / 2 - 0.04f, 0, 2.4f, 0.3f, "#F4F1E8");
            // The way aboard: steps over the quay's rail if it has one, then down to the deck.
            QuaySteps(y, e, gap, over, 1.95f, TourGate, D);
        }
        /// From the quay (over its rail, if it has one) down to a boat's deck. `gap`: from her middle to the quay's edge; `in0`: where the steps end on her deck.
        static void QuaySteps(ShipYard y, int e, float gap, bool over, float in0, float gate, float D)
        {
            var teak = Sf("planks", "#C6A577"); var steel = y.Steel;
            float q = y.V.Shore - y.V.Origin.y, land = gap + (over ? 1.9f : 0.5f), top = over ? q + 1.1f : q, lip = gap - 0.15f, z0 = gate - 0.55f, z1 = gate + 0.55f; Rect Across(float a, float b) => Rect.MinMaxRect(Mathf.Min(e * a, e * b), z0, Mathf.Max(e * a, e * b), z1);
            if (over) { var u = Across(gap + 0.8f, land); y.Stair(u, false, e > 0 ? top : q, e > 0 ? q : top, teak, true, true); } var flat = Across(lip, over ? gap + 0.8f : land); y.Deck(teak, null, flat, top, null, null, true, 0.08f); foreach (float z in new[] { z0 + 0.03f, z1 - 0.03f }) { y.Rail(steel, V(flat.xMin, top, z), V(flat.xMax, top, z), 0.95f); if (over) foreach (float x in new[] { gap + 0.7f }) y.Tube(steel, V(e * x, q, z), V(e * x, top, z), 0.04f); }
            var down = Across(in0, lip); y.Stair(down, false, e > 0 ? D : top, e > 0 ? top : D, teak); float foot = e * land; y.V.Gates.Add(Rect.MinMaxRect(Mathf.Min(foot - e * (over ? 0.9f : 0.45f), foot + e * 1.1f), z0 - 0.1f, Mathf.Max(foot - e * (over ? 0.9f : 0.45f), foot + e * 1.1f), z1 + 0.1f));
        }

        static IEnumerator TourThings(ShipYard y, int e, int seed)
        {
            const float D = TourDeck; var steel = y.Steel; var teak = Sf("planks", "#A9805A"); var rope = Sf("weave", "#D8C9A4"); var dark = Pt("#26282B", 0.4f); var red = Pt("#C4392E", 0.4f); var white = Pt("#F4F2EC", 0.5f); float Edge(float z) => TourHalf(z) - 0.12f;
            foreach (int s in new[] { -1, 1 }) if (s == e) { y.SideRail(steel, Edge, z => D, -10.7f, TourGate - 0.62f, s, 1); y.SideRail(steel, Edge, z => D, TourGate + 0.62f, -6.45f, s, 1); } else y.SideRail(steel, Edge, z => D, -10.7f, -6.45f, s, 1); float a = Edge(-10.7f); y.Rail(steel, V(-a, D, -10.75f), V(a, D, -10.75f), 1);
            // A bench across the stern, a lifebuoy, mooring posts with the lines on them, a flag.
            for (int i = 0; i < 4; i++) y.Box(teak, -1.3f, 1.3f, D + 0.42f, D + 0.46f, -10.5f + i * 0.11f, -10.41f + i * 0.11f); foreach (float x in new[] { -1.1f, 0, 1.1f }) y.Box(white, x - 0.03f, x + 0.03f, D, D + 0.42f, -10.48f, -10.1f); y.Stop(-1.3f, 1.3f, D, D + 0.48f, -10.5f, -10.06f); yield return null;
            var c = V(-e * 1.45f, D + 1.2f, -6.52f); for (int i = 0; i < 12; i++) { float p = i * Mathf.PI / 6, q = p + Mathf.PI / 6; y.K.Tube(i % 3 == 0 ? white : red, c + V(Mathf.Cos(p), Mathf.Sin(p), 0) * 0.27f, c + V(Mathf.Cos(q), Mathf.Sin(q), 0) * 0.27f, 0.055f, 7, false); }
            foreach (float z in new[] { 8.9f, -9.9f }) { float x = e * (TourHalf(z) - 0.35f); y.K.Cyl(dark, V(x, D, z), 0.09f, 0.34f, 12); y.K.Cyl(dark, V(x, D + 0.34f, z), 0.13f, 0.05f, 12); for (int i = 0; i < 3; i++) y.K.Ring(rope, V(x, D + 0.05f + i * 0.07f, z), 0.12f, 0.06f, 12); } y.K.Disc(rope, V(0, D + 0.02f, 8.2f), 0.38f, 18); for (int i = 0; i < 3; i++) y.K.Ring(rope, V(0, D + 0.02f, 8.2f), 0.36f - i * 0.1f, 0.06f, 16);
            y.Tube(white, V(0, D, 9.6f), V(0, D + 1.7f, 10.0f), 0.025f); var f0 = Pt(new[] { "#1F5C99", "#B8322E", "#2E7A4E", "#E0B330" }[seed % 4], 0.1f); for (int i = 0; i < 5; i++) { float p = i / 5f, q = (i + 1) / 5f; Vector3 F(float u, float h) => V(Mathf.Sin(u * 6) * 0.06f, D + 1.1f + h - u * 0.1f, 9.9f - u * 0.9f); y.K.Quad(f0, F(p, 0), F(p, 0.5f), F(q, 0.5f), F(q, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); y.K.Quad(f0, F(q, 0), F(q, 0.5f), F(p, 0.5f), F(p, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            yield return y.Up("Tour boat deck");
        }

        static IEnumerator TourRooms(ShipYard y, int seed)
        {
            const float F = TourFloor; var wood = Sf("boards", "#7A4A2A"); var trim = Pt("#C9A24E", 0.7f); var seat = Sf("leather", new[] { "#8E2F2F", "#24506B", "#2F5A42", "#6A4A2E" }[seed % 4]); var top = Sf("boards", "#A9744A"); var glow = Shapes.Glow(Shapes.Hex("#FFDFA0"));
            y.Panel(wood, trim, Rect.MinMaxRect(-1.8f, -6.35f, 1.8f, 6.45f), F, TourRoof - 0.12f, 0.86f, (0, -0.56f, 0.56f)); yield return null;
            // A table and two seats at every window, a little lamp on each.
            void Booth(int s, float z) { float x0 = s * 0.62f, x1 = s * 1.78f; foreach (int t in new[] { -1, 1 }) { float b = z + t * 0.74f; y.Bulk(wood, x0, x1, F, F + 0.34f, b - 0.21f, b + 0.21f); y.Box(seat, x0, x1, F + 0.34f, F + 0.45f, b - 0.21f, b + 0.21f); y.Bulk(seat, x0, x1, F + 0.45f, F + 0.95f, b + t * 0.16f, b + t * 0.25f); y.Box(wood, x0, x1, F + 0.95f, F + 0.99f, b + t * 0.14f, b + t * 0.27f); } y.Bulk(top, x0, x1, F + 0.7f, F + 0.74f, z - 0.27f, z + 0.27f); y.Tube(trim, V(s * 1.2f, F, z), V(s * 1.2f, F + 0.7f, z), 0.035f, 10); y.K.Cyl(trim, V(s * 1.62f, F + 0.74f, z), 0.035f, 0.15f, 10); y.K.Cyl(glow, V(s * 1.62f, F + 0.88f, z), 0.08f, 0.1f, 12, true, 0.5f, 0.05f); y.K.Cyl(Pt("#F4F1E8", 0.6f), V(s * 1.05f, F + 0.74f, z - 0.1f), 0.04f, 0.08f, 12); y.K.Cyl(Pt("#F4F1E8", 0.6f), V(s * 0.92f, F + 0.74f, z + 0.12f), 0.1f, 0.012f, 14); }
            for (int i = 0; i < 4; i++) { Booth(-1, -2.15f + i * 2.05f); if (i > 0) Booth(1, -2.15f + i * 2.05f); yield return null; }
            // The bar on the right as you come down.
            y.Bulk(wood, 0.75f, 1.2f, F, F + 1.0f, -4.4f, -1.5f); y.Box(Sf("marble", "#E9E4DA"), 0.7f, 1.25f, F + 1.0f, F + 1.05f, -4.45f, -1.45f); y.Put("kitchenCoffeeMachine", 1.0f, F + 1.05f, -3.9f, 270, 0.35f, 0.4f, 0.35f, false); for (int i = 0; i < 9; i++) y.K.Cyl(Pt(BoxPaint[(i * 3 + seed) % 8], 0.7f), V(1.72f, F + 0.9f, -4.1f + i * 0.27f), 0.04f, 0.26f, 10); y.Box(trim, 1.6f, 1.8f, F + 0.87f, F + 0.9f, -4.4f, -1.5f); y.Hand("Casual2_Female", seed + 2, 1.5f, F, -2.9f, 270);
            var bar = y.Use("bar", "The boat's bar", V(0.97f, F + 1, -2.9f), V(0.6f, 0.8f, 2.2f), V(0.25f, F, -2.9f), 90); bar.Add(new Act { Name = "Coffee and a slice of cake", Minutes = 10, Main = Need.Hunger, Gain = 220, Also = new[] { (Need.Energy, 90f) }, Prop = "mug", Line = "The cake slides a little when a barge goes by." }); bar.Add(new Act { Name = "A glass of the local", Minutes = 10, Main = Need.Fun, Gain = 170, Prop = "mug", Line = "Cheers to whoever's steering.", OnDone = l => l.ShipSip() });
            var sit = y.Use("window", "Window table", V(-1.2f, F + 0.7f, 1.95f), V(1.1f, 1.1f, 1.9f), V(-0.2f, F, 1.95f), 270, F + 0.45f, V(-1.2f, 0, 1.24f), 0); sit.Add(new Act { Name = "Watch the city go by", Minutes = 20, Pose = Pose.Sit, Main = Need.Fun, Gain = 110, Line = "She's tied up, so it's the city that has to do the going." }); y.Hand("Casual_Male", seed + 4, 1.2f, F, 1.24f, 0, true, Gesture.Kind.None, null, 0.45f); y.Hand("Casual_Female", seed + 1, 1.2f, F, 2.66f, 180, true, Gesture.Kind.None, null, 0.45f); yield return y.Up("Saloon");
            // The wheel, in the bow.
            y.Bulk(wood, -1.0f, 1.0f, F, F + 0.9f, 5.85f, 6.4f); y.K.Box(Pt("#1C2024", 0.6f), V(0, F + 0.95f, 6.1f), V(1.9f, 0.05f, 0.5f), Quaternion.Euler(-12, 0, 0), Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) y.K.Box(Shapes.Glow(Shapes.Hex(s < 0 ? "#1F6E5C" : "#1E4E7A")), V(s * 0.6f, F + 0.985f, 6.12f), V(0.5f, 0.012f, 0.3f), Quaternion.Euler(-12, 0, 0), Vector2.one, true, true); BoatWheel(y, V(0, F + 0.95f, 5.72f), 0.33f, wood, trim);
            y.Lamp(0, TourRoof - 0.1f, -3, 6, 1.5f, "#FFE4BC"); y.Lamp(0, TourRoof - 0.1f, 2.5f, 6, 1.5f, "#FFE4BC"); var w = y.Use("helm", "The wheel", V(0, F + 1, 5.85f), V(0.9f, 0.9f, 0.6f), V(0, F, 5.15f), 0); w.Add(new Act { Name = "Play captain", Minutes = 8, Main = Need.Fun, Gain = 240, Line = "On your left, something old. On your right, something older." }); yield return y.Up("Wheel");
        }
    }
}
