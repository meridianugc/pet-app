using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The top of the Library Tower: Crane's office, forty floors over Los Angeles, with a round vault door in its back wall.
    /// Behind it: gold, money, and a cabinet for everybody he owns.
    public partial class Workplace
    {
        public const float SkyW = 28;
        /// The vault door from outside, and the table with the flight book on it.
        public Thing SkyDoor { get; private set; }
        public Thing SkyFiles { get; private set; }
        public Vector3 SkyDeskAt => P(21.5f, 0, 5.2f);

        IEnumerator SkyVaultSteps()
        {
            Shell("marble", "#2F3136", "#26282C", "#3A3F48", "#C9A24E", null, "#C9A24E", 0.4f, false); yield return null;
            var brass = Shapes.Mat(Shapes.Hex("#C9A24E"), 0.75f); var black = Shapes.Mat(Shapes.Hex("#15171B"), 0.5f); var stone = PocketPet.Surf.Get("marble", "#E4DED2"); var leaf = Shapes.Mat(Shapes.Hex("#EFE9DC"), 0.15f); var walnut = PocketPet.Surf.Get("planks", "#4A2F20", 1);

            // Two marble columns to stand behind, and a guard's desk facing the lift.
            var k = new Kit { Chart = true };
            foreach (float x in new[] { 5.5f, 13.5f, 19.5f }) { k.Box(stone, P(x, Skin.H / 2, 8.5f), V(0.8f, Skin.H, 0.8f)); k.Box(brass, P(x, 0.1f, 8.5f), V(0.86f, 0.2f, 0.86f)); k.Box(brass, P(x, Skin.H - 0.1f, 8.5f), V(0.86f, 0.2f, 0.86f)); Block(V(x, 0, 8.5f), 0, V(0.8f, 3, 0.8f)); }
            k.Build(root, "Columns", true, true);
            Put(new[] { "desk" }, V(8.35f, 0, 7.9f), 180, V(2.2f, 1.0f, 0.8f)); Put(new[] { "chairDesk" }, V(8.35f, 0, 8.9f), 0, V(0.65f, 1.0f, 0.65f)); foreach (float x in new[] { -0.55f, 0.05f }) Put(new[] { "computerScreen" }, V(8.35f + x, 1.0f, 7.95f), 0, V(0.52f, 0.4f, 0.15f), false); yield return null;

            // Where people wait to see him: a rug, two long sofas, a low table.
            Rug(V(12.5f, 0.012f, 4.2f), V(5.4f, 0.01f, 4.2f), "#7A1F2B"); Put(new[] { "loungeSofaLong", "loungeSofa" }, V(12.5f, 0, 6.1f), 180, V(3.0f, 0.85f, 0.95f)); Put(new[] { "loungeSofaLong", "loungeSofa" }, V(12.5f, 0, 2.3f), 0, V(3.0f, 0.85f, 0.95f)); Put(new[] { "tableCoffeeGlass", "tableCoffee" }, V(12.5f, 0, 4.2f), 0, V(1.6f, 0.42f, 0.8f)); yield return null;

            // His own desk, in front of the best window, and the wall of books behind the bar.
            Rug(V(21.5f, 0.012f, 4.6f), V(6, 0.01f, 5), "#23304A"); Put(new[] { "desk" }, V(21.5f, 0, 5.2f), 0, V(3.0f, 0.8f, 1.2f)); Put(new[] { "chairDesk" }, V(21.5f, 0, 3.8f), 180, V(0.8f, 1.2f, 0.8f)); Put(new[] { "laptop" }, V(21.2f, 0.8f, 5.0f), 180, V(0.4f, 0.26f, 0.3f), false); foreach (float x in new[] { -0.9f, 0.9f }) Put(new[] { "loungeDesignChair", "loungeChair" }, V(21.5f + x, 0, 7.1f), 180, V(0.85f, 0.85f, 0.85f)); yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "bookcaseClosedDoors", "bookcaseOpen" }, V(15.6f + i * 1.3f, 0, 11.45f), 180, V(1.25f, 2.3f, 0.45f)); yield return null;
            Put(new[] { "kitchenBar" }, V(23.6f, 0, 10.3f), 180, V(2.6f, 1.05f, 0.6f)); for (int i = 0; i < 3; i++) Put(new[] { "stoolBar" }, V(22.8f + i * 0.8f, 0, 9.4f), 0, V(0.42f, 0.8f, 0.42f)); foreach (var (x, z) in new[] { (4.6f, 0.8f), (16.4f, 0.8f), (27.1f, 0.9f), (27.1f, 11f) }) Put(new[] { "palmPot", "pottedPlant" }, V(x, 0, z), 0, V(0.8f, 2.0f, 0.8f)); yield return null;

            // The vault, the same make as Maple Trust's.
            var vault = BankVaultSteps(); while (vault.MoveNext()) yield return null;

            // What the bank doesn't have: his cabinets. One drawer for everybody he owns, and a lamp over the book on the table.
            for (int i = 0; i < 9; i++) Put(new[] { "filing" }, V(15.2f + i * 0.62f, 0, 18.4f), 180, V(0.56f, 1.4f, 0.62f)); yield return null;
            k = new Kit { Chart = true }; k.Box(walnut, P(18.6f, 0.84f, 15.4f), V(2.2f, 0.07f, 1.0f)); foreach (float x in new[] { -1.0f, 1.0f }) foreach (float z in new[] { -0.4f, 0.4f }) k.Box(black, P(18.6f + x, 0.4f, 15.4f + z), V(0.07f, 0.81f, 0.07f)); Block(V(18.6f, 0, 15.4f), 0, V(2.2f, 0.9f, 1.0f));
            k.Tube(brass, P(19.4f, 0.87f, 15.6f), P(19.4f, 1.3f, 15.6f), 0.015f, 8); k.Tube(brass, P(19.4f, 1.3f, 15.6f), P(19.0f, 1.36f, 15.45f), 0.012f, 8); k.Tube(Shapes.Mat(Shapes.Hex("#1E4D3A"), 0.6f), P(19.0f, 1.38f, 15.45f), P(19.0f, 1.28f, 15.45f), 0.05f, 16, false, 0.12f);
            foreach (var (x, h, hex) in new[] { (17.9f, 0.05f, "#7A1F2B"), (17.95f, 0.1f, "#23304A"), (17.9f, 0.15f, "#4A5A3A") }) k.Box(Shapes.Mat(Shapes.Hex(hex), 0.3f), P(x, 0.85f + h, 15.4f), V(0.3f, 0.045f, 0.42f), x * 40 % 9); k.Build(root, "Vault table", true, true);
            var book = Group("Flight book", V(18.6f, 0.88f, 15.3f)); Shapes.RoundedBox(book.transform, V(0, 0.02f, 0), V(0.5f, 0.035f, 0.36f), Shapes.Mat(Shapes.Hex("#2A2320"), 0.4f), "Cover", false, 0.01f); foreach (int e in new[] { -1, 1 }) Shapes.Box(book.transform, V(e * 0.118f, 0.042f, 0), V(0.22f, 0.012f, 0.32f), leaf, "Page");
            SkyFiles = MakeThing(book, "story-files", "His files", V(18.6f, 0, 14.3f), 0); var lockSpot = Group("Vault lock", V(TimeLockAt.x - O.x, 0, 11.7f)); SkyDoor = MakeThing(lockSpot, "story-lock", "The vault", V(11.4f, 0, 10.9f), 20); Exit.Id = "story-down"; Exit.Title = "The lift"; yield return null;
        }

        public static partial class SkyLook
        {
            public static Town.RoomLook Look => new Town.RoomLook { Floor = "marble", FloorHex = "#3A3C42", Wall = "boards", WallHex = "#5A3A26", Dado = null, Trim = "#C9A24E", Frame = "#1B1D21", Ceil = "plaster", CeilHex = "#EFE9DC", H = 4.3f, Lamp = "globe", LampHex = "#C9A24E", View = "sky", Shop = true, RightAt = new[] { 3.0f, 7.6f }, Decor = Furnish("#4A2F20", "#2A1D16", "#C9A24E", "#E4DED2", "#2A2D33", "#C9A24E", false, 1) };
        }
    }

    public partial class Town
    {
        public static partial class Fit
        {
            /// Out of a window forty floors up: roofs below, the towers next door, streets to the hills.
            static void HighUp(Pen p, float len, int seed)
            {
                const float down = -96; float mid = len / 2; var haze = Pt("#8E9AA6", 0.1f); var road = Pt("#5B5F66", 0.1f);
                Face4(p.K, road, p.P(mid - 700, down, 0.3f), p.P(mid - 700, down, 900), p.P(mid + 700, down, 900), p.P(mid + 700, down, 0.3f), Vector3.up);
                p.Box(Sf("concrete", "#A29E94"), mid, -0.25f, 0.55f, len + 1, 0.3f, 0.6f);      // the ledge
                // The city, block after block, lower the further it is.
                string[] roof = { "#B9B2A4", "#A8A196", "#C7BFB0", "#9A948A", "#8C6F5E" };
                for (int a = 0; a < 26; a++) for (int b = 0; b < 15; b++)
                    {
                        int i = Mathf.Abs(a * 31 + b * 17 + seed * 7); float x = mid + (a - 12.5f) * 34, z = 52 + b * 36; if (i % 11 == 0) { p.Box(Pt("#6F8A5E", 0.1f), x, down + 0.3f, z, 28, 0.6f, 28); continue; }
                        float h = Mathf.Lerp(26, 5, b / 9f) * (0.6f + i % 7 * 0.13f); var m = Pt(roof[i % 5], 0.1f); p.Box(m, x - 7, down + h / 2, z, 13, h, 27); p.Box(Pt(roof[(i + 2) % 5], 0.1f), x + 7.5f, down + h * 0.36f, z + 2, 13, h * 0.72f, 23); if (b < 5) { p.Box(Pt("#6E7378", 0.3f), x - 7, down + h + 0.7f, z + 4, 4, 1.4f, 3); p.Box(haze, x + 6, down + h * 0.72f + 0.5f, z, 3, 1, 3); }
                    }
                // The towers next door, floor by floor, some of them still working.
                var glassy = new[] { Pt("#3E5566", 0.85f), Pt("#5B7280", 0.85f), Pt("#2F3E4C", 0.85f) }; string[] rib = { "#C9C2B4", "#A9ADB2", "#8E8378", "#D9D2C2" };
                for (int t = 0; t < 7; t++)
                {
                    int i = t * 13 + seed * 5; float x = mid + (t - 3) * 31 + i % 9 - 4, z = 44 + (i * 7 % 5) * 13, top = -34 + (i * 11 % 6) * 11, w = 15 + i % 4 * 2.5f; if (t == 3) { z = 92; top = -14; }
                    p.Box(glassy[t % 3], x, (down + top) / 2, z, w, top - down, w); var r = Pt(rib[t % 4], 0.25f); for (float y = Mathf.Max(down + 30, top - 58); y < top; y += 3.9f) { p.Box(r, x, y, z, w + 0.3f, 0.9f, w + 0.3f); if (((int)y + t) % 3 == 0) p.Box(LateRoom, x + ((int)y * 5 % 7 - 3) * w * 0.12f, y + 2.1f, z - w / 2 - 0.05f, 2.2f, 1.9f, 0.1f); }
                    for (int q = -2; q <= 2; q++) p.Box(r, x + q * w * 0.245f, (Mathf.Max(down, top - 60) + top) / 2, z - w / 2 - 0.12f, 0.5f, Mathf.Min(60, top - down), 0.25f); p.Box(r, x, top + 1.2f, z, w * 0.6f, 2.4f, w * 0.6f); if (t % 2 == 0) p.Tube(r, V(x, top + 2, z), V(x, top + 13, z), 0.2f, 6);
                }
                // The hills at the end of every street.
                for (int i = 0; i < 26; i++) p.K.Dome(Pt(i % 2 == 0 ? "#7C8A78" : "#8A9684", 0.1f), p.P(mid + (i - 12.5f) * 52, down, 690 + i % 3 * 22), 66, 62 + (i * 7 + seed) % 5 * 13, 12, 4);
            }
        }
    }
}
