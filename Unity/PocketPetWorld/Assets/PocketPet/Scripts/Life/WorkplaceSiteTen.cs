using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Site 10, inside: the one hangar at the plant that isn't on any drawing. A black jet with no number under the lamps, the
    /// people who build it gone home for the night, and an office corner where somebody writes down who gets paid.
    public partial class Workplace
    {
        public const float TenW = 40, TenD = 30; const float TenX = 21, TenZ = 15;
        /// The pay book on the desk in the corner, and the steps up to the cockpit.
        public Thing TenBook { get; private set; }
        public Thing TenLadder { get; private set; }

        static Town.RoomLook TenLook => new Town.RoomLook { Floor = "concrete", FloorHex = "#8D9296", Wall = "corrugated", WallHex = "#AEB6BA", Dado = "paint", DadoHex = "#2F4A5E", DadoH = 1.4f, Trim = "#39424A", Frame = "#1E2327", Ceil = "truss", CeilHex = "#59626A", H = 9, Lamp = "bay", LampHex = "#2B3036", Glow = "#F4F8FF", Light = "#E6F0FF", Power = 4.4f, View = null, Shop = false, Decor = Furnish("#6B7278", "#2F4A5E", "#B3322A", "#C9CBCB", "#2F4A5E", "#25282C", false, 0) };

        IEnumerator SiteTenSteps()
        {
            Shell("concrete", "#8D9296", "#7F868A", "#AEB6BA", "#39424A", null, "#2F4A5E", 0.1f, false); yield return null;
            var steel = Surf.Get("brushed", "#8C949B", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var red = Shapes.Mat(Shapes.Hex("#B23A2E"), 0.45f); var dark = Shapes.Mat(Shapes.Hex("#1B1E22"), 0.4f); var blue = Shapes.Mat(Shapes.Hex("#2F5F8A"), 0.45f); var pale = Shapes.Mat(Shapes.Hex("#E9E6DC"), 0.15f); var tan = Surf.Get("timber", "#A98A5E", 0.7f);

            // The jet, the steps at her cockpit, and the painted box nobody crosses.
            var jet = new GameObject("The jet").transform; jet.SetParent(root, false); jet.position = P(TenX, 0, TenZ); var parts = new Dictionary<string, Transform>(); BlackJet.Make(jet, parts); foreach (var n in new[] { "BurnL", "BurnR" }) parts[n].gameObject.SetActive(false); yield return null;
            for (int x = (int)TenX - 8; x < TenX + 8; x++) for (int z = (int)TenZ - 10; z < TenZ + 10; z++) if (JetCell(x + 0.5f - TenX, z + 0.5f - TenZ)) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            var k = new Kit { Chart = true }; float sx = TenX + 2.2f, sz = TenZ + 3.4f; AirStairs(k, sx, sz); BlockArea(sx - 0.4f, sz - 0.4f, sx + 2.4f, sz + 0.4f);
            foreach (int e in new[] { -1, 1 }) { k.Box(yellow, P(TenX + e * 9, 0.006f, TenZ), V(0.14f, 0.012f, 20)); k.Box(yellow, P(TenX, 0.006f, TenZ + e * 10), V(18, 0.012f, 0.14f)); } for (int i = 0; i < 12; i++) k.Box(dark, P(TenX - 8.2f + i * 1.5f, 0.007f, TenZ + 10.5f), V(0.7f, 0.012f, 0.5f), 35);
            k.Build(root, "Steps and lines", true, true); yield return null;

            // An engine out on its stand, with its fan toward you.
            k = new Kit { Chart = true }; const float ex = 7.6f, ez = 21; k.Tube(steel, P(ex, 1.5f, ez - 2.2f), P(ex, 1.5f, ez + 1.2f), 0.72f, 28, false); k.Tube(dark, P(ex, 1.5f, ez + 1.2f), P(ex, 1.5f, ez + 2.4f), 0.62f, 28, true, 0.42f); k.Tube(dark, P(ex, 1.5f, ez - 2.0f), P(ex, 1.5f, ez - 1.95f), 0.68f, 28); k.Tube(steel, P(ex, 1.5f, ez - 2.5f), P(ex, 1.5f, ez - 1.95f), 0.02f, 14, true, 0.2f);
            for (int i = 0; i < 20; i++) { var o = Quaternion.Euler(0, 0, i * 18) * Vector3.up; k.Tube(steel, P(ex, 1.5f, ez - 2.06f) + o * 0.16f, P(ex, 1.5f, ez - 2.02f) + Quaternion.Euler(0, 0, i * 18 + 14) * Vector3.up * 0.67f, 0.035f, 4, false); } for (int i = 0; i < 9; i++) { float a = i * 0.7f; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.76f; k.Tube(i % 3 == 0 ? red : i % 3 == 1 ? yellow : steel, P(ex, 1.5f, ez - 1.6f) + o, P(ex, 1.5f, ez + 0.9f) + o, 0.03f, 6); }
            foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -1.4f, 1f }) { k.Tube(yellow, P(ex + e * 0.95f, 0.1f, ez + z), P(ex + e * 0.6f, 1.2f, ez + z), 0.05f, 8); k.Tube(dark, P(ex + e * 0.9f, 0.09f, ez + z), P(ex + e * 1.02f, 0.09f, ez + z), 0.09f, 12); } foreach (int e in new[] { -1, 1 }) k.Tube(yellow, P(ex + e * 0.95f, 0.2f, ez - 1.4f), P(ex + e * 0.95f, 0.2f, ez + 1), 0.05f, 8); BlockArea(ex - 1, ez - 2.4f, ex + 1, ez + 2.4f);
            k.Build(root, "Engine", true, true); yield return null;

            // Workbenches down the back wall: a pegboard, vises, drawers, wing ribs in a jig.
            k = new Kit { Chart = true }; for (int i = 0; i < 4; i++)
            {
                float x = 12.5f + i * 5.2f, z = TenD - 0.75f; k.Box(tan, P(x, 0.92f, z), V(4.2f, 0.07f, 0.95f)); foreach (int e in new[] { -1, 1 }) k.Box(steel, P(x + e * 1.95f, 0.45f, z), V(0.08f, 0.9f, 0.85f)); k.Box(i % 2 == 0 ? red : blue, P(x - 1.2f, 0.45f, z), V(1.0f, 0.82f, 0.8f)); for (int d = 0; d < 4; d++) k.Box(steel, P(x - 1.2f, 0.17f + d * 0.19f, z - 0.41f), V(0.7f, 0.02f, 0.03f));
                k.Box(pale, P(x, 1.75f, TenD - 0.12f), V(4.0f, 1.2f, 0.05f)); for (int t = 0; t < 11; t++) { float tx = x - 1.8f + t * 0.36f, h = 0.2f + t * 7 % 5 * 0.06f; k.Tube(t % 3 == 0 ? red : steel, P(tx, 2.1f, TenD - 0.17f), P(tx, 2.1f - h, TenD - 0.17f), 0.016f, 6); k.Box(steel, P(tx, 2.12f, TenD - 0.17f), V(0.09f, 0.05f, 0.03f)); }
                k.Box(dark, P(x + 1.5f, 1.05f, z - 0.2f), V(0.2f, 0.18f, 0.3f)); k.Tube(steel, P(x + 0.3f, 1.0f, z), P(x + 0.9f, 1.0f, z + 0.1f), 0.05f, 10); BlockArea(x - 2.1f, z - 0.5f, x + 2.1f, z + 0.5f); if (i % 2 == 1) yield return null;
            }
            for (int i = 0; i < 7; i++) { float x = 33.4f + i * 0.62f; k.Tube(steel, P(x, 0.9f, 23.2f), P(x, 1.6f, 21.4f), 0.03f, 6); k.Tube(steel, P(x, 1.6f, 21.4f), P(x, 0.9f, 19.4f), 0.03f, 6); k.Tube(steel, P(x, 0.9f, 23.2f), P(x, 0.9f, 19.4f), 0.03f, 6); } foreach (float z in new[] { 19.4f, 23.2f }) { k.Tube(yellow, P(33.1f, 0.88f, z), P(37.5f, 0.88f, z), 0.05f, 8); foreach (float x in new[] { 33.2f, 37.4f }) k.Tube(yellow, P(x, 0, z), P(x, 0.88f, z), 0.05f, 8); } BlockArea(33.2f, 19.2f, 37.6f, 23.4f);
            k.Build(root, "Benches", true, true); yield return null;

            // Crates and drums to get behind.
            k = new Kit { Chart = true }; foreach (var (x, z, s, yaw) in new[] { (9.4f, 6.4f, 1.5f, 8), (11.2f, 6.0f, 1.2f, -6), (13.6f, 24.0f, 1.5f, 4), (32.4f, 9.2f, 1.5f, -9), (34.0f, 9.6f, 1.2f, 5), (30.6f, 24.4f, 1.4f, 11), (7.2f, 13.2f, 1.4f, 0) }) { k.Box(tan, P(x, s / 2, z), V(s, s, s), yaw); foreach (int e in new[] { -1, 1 }) { k.Box(dark, P(x, s / 2 + e * s * 0.38f, z), V(s + 0.03f, 0.07f, s + 0.03f), yaw); } Block(V(x, 0, z), yaw, V(s, s, s)); }
            foreach (var (x, z, m) in new[] { (6.6f, 10.6f, blue), (7.4f, 10.4f, red), (33.6f, 13.6f, blue), (34.4f, 13.9f, blue), (34.0f, 14.6f, yellow) }) { k.Cyl(m, P(x, 0, z), 0.3f, 0.9f, 18); k.Cyl(steel, P(x, 0.9f, z), 0.27f, 0.015f, 18); Block(V(x, 0, z), 0, V(0.6f, 0.9f, 0.6f)); }
            k.Build(root, "Crates", true, true); yield return null;

            // The office corner: a glass wall, two desks, cabinets, and the pay book under a lamp.
            var glass = Surf.Water("#A9C4CE", 0.85f); k = new Kit { Chart = true }; foreach (float x in new[] { 29.6f, 32.2f, 34.8f, 39.6f }) k.Box(dark, P(x, 1.45f, 7.2f), V(0.08f, 2.9f, 0.08f)); foreach (float y in new[] { 0.05f, 1.0f, 2.86f }) k.Box(dark, P(32.2f, y, 7.2f), V(5.2f, 0.08f, 0.08f)); k.Box(blue, P(32.2f, 0.52f, 7.2f), V(5.1f, 0.9f, 0.05f)); k.Box(dark, P(37.2f, 2.86f, 7.2f), V(4.8f, 0.08f, 0.08f)); BlockArea(29.6f, 7, 34.8f, 7.4f);
            k.Build(root, "Office wall", true, true); Put(new[] { "desk" }, V(33, 0, 4.4f), 0, V(2.2f, 0.8f, 1.0f)); Put(new[] { "chairDesk" }, V(33, 0, 3.4f), 180, V(0.65f, 1.0f, 0.65f)); Put(new[] { "desk" }, V(36.6f, 0, 4.4f), 0, V(2.2f, 0.8f, 1.0f)); foreach (float x in new[] { 36.1f, 36.9f }) Put(new[] { "computerScreen" }, V(x, 0.8f, 4.5f), 180, V(0.55f, 0.42f, 0.16f), false); for (int i = 0; i < 7; i++) Put(new[] { "filing" }, V(32 + i * 0.62f, 0, 0.5f), 0, V(0.56f, 1.4f, 0.62f)); yield return null;
            var book = Group("Pay book", V(33, 0.8f, 4.5f)); Shapes.RoundedBox(book.transform, V(0, 0.02f, 0), V(0.46f, 0.035f, 0.34f), Shapes.Mat(Shapes.Hex("#31443A"), 0.4f), "Cover", false, 0.01f); foreach (int e in new[] { -1, 1 }) Shapes.Box(book.transform, V(e * 0.108f, 0.042f, 0), V(0.2f, 0.012f, 0.3f), pale, "Page"); Shapes.Cylinder(root, P(33.8f, 1.0f, 4.7f), V(0.03f, 0.2f, 0.03f), Shapes.Mat(Shapes.Hex("#B8924A"), 0.7f), "Lamp post"); Shapes.Cylinder(root, P(33.8f, 1.22f, 4.7f), V(0.26f, 0.05f, 0.26f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Lamp");
            TenBook = MakeThing(book, "story-book", "The pay book", V(33, 0, 5.6f), 180); var steps = Group("Cockpit steps", V(sx + 1.6f, 0, sz)); TenLadder = MakeThing(steps, "story-ladder", "The jet", V(sx + 3.3f, 0, sz), 270); TenLadder.Touch = P(sx + 1.6f, 1.4f, sz); Exit.Id = "story-down"; Exit.Title = "The tunnel";
            foreach (var (x, y, text, hex, w) in new[] { (TenX, 6.6f, "SITE 10", "#2F5F8A", 7f), (TenX, 5.4f, "WHAT YOU SEE HERE, STAYS HERE", "#B3261E", 8f) }) Town.Sign(P(x, y, TenD - 0.05f), 180, text, hex, w, 0.9f, root); yield return null;
        }
    }
}
