using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inside somebody else's house: a living room open to the kitchen, and a bedroom, a bath and a study along the
    /// back. Two ways round, six ways of living, and what stands in it goes by how much money they have. It says where
    /// the bed, the sofa, the dog, the alarm and everything worth taking are; Life puts those there.
    public partial class Workplace
    {
        public const float HouseW = 17, HouseD = 12;
        public static int NextHouse; public static float NextWealth; public static bool NextDark;

        /// Something worth taking and where it goes, or a drawer worth opening.
        public struct Prize { public string Key; public Vector3 At; public float Yaw; }
        public readonly List<Prize> Goods = new List<Prize>(), Drawers = new List<Prize>();
        public Vector3 LieAt, RiseAt, SitAt, DogAt, PanelAt, SafeAt; public float SitYaw; public bool HasSafe;

        class Household { public string Floor, FloorHex, Wall, WallHex, Dado, DadoHex, Trim, Ceil, Sofa, Chair, Bed, Wood, Front, Rug, Rug2, Inner; }
        static readonly Household[] Lives =
        {
            new Household { Floor = "planks", FloorHex = "#9A7048", Wall = "plaster", WallHex = "#E6DFD0", Dado = "panel", DadoHex = "#F3EFE4", Trim = "#F7F4EA", Ceil = "plaster", Sofa = "#5E7A8C", Chair = "#B5613A", Bed = "#3F5870", Wood = "#7A5233", Front = "#EDE7DA", Rug = "#A2452F", Rug2 = "#D9C7A8", Inner = "#E9E2D2" },
            new Household { Floor = "planks", FloorHex = "#6E4C33", Wall = "plaster", WallHex = "#8FA39A", Dado = "boards", DadoHex = "#EDEBE2", Trim = "#F4F2EA", Ceil = "beams", Sofa = "#7A3B2E", Chair = "#5B4634", Bed = "#8C3A2E", Wood = "#5B3C26", Front = "#3E5148", Rug = "#4A5D3E", Rug2 = "#B98A5E", Inner = "#B8C4BC" },
            new Household { Floor = "planks", FloorHex = "#C9AE86", Wall = "plaster", WallHex = "#F1EEE6", Dado = null, DadoHex = "#F1EEE6", Trim = "#22282C", Ceil = "plaster", Sofa = "#3A3F46", Chair = "#D9A441", Bed = "#2F3A44", Wood = "#8A6442", Front = "#2B3036", Rug = "#C9C4B8", Rug2 = "#5B6B73", Inner = "#F4F2EC" },
            new Household { Floor = "carpet", FloorHex = "#A39480", Wall = "plaster", WallHex = "#E3CFA8", Dado = "boards", DadoHex = "#8A5E3A", Trim = "#8A5E3A", Ceil = "plaster", Sofa = "#8A6B3A", Chair = "#6B4A2A", Bed = "#6E7B4A", Wood = "#7A4A2A", Front = "#A9774C", Rug = "#7A2F28", Rug2 = "#C08A3E", Inner = "#DDC79C" },
            new Household { Floor = "planks", FloorHex = "#B98F66", Wall = "plaster", WallHex = "#D5DFE6", Dado = "panel", DadoHex = "#FBFAF5", Trim = "#FBFAF5", Ceil = "plaster", Sofa = "#D8D2C4", Chair = "#2E5E8C", Bed = "#9DB4C4", Wood = "#C9A679", Front = "#FBFAF5", Rug = "#2E5E8C", Rug2 = "#DDE3E4", Inner = "#E4EBEF" },
            new Household { Floor = "tile", FloorHex = "#CDBFA8", Wall = "stucco", WallHex = "#EBD3B0", Dado = null, DadoHex = "#EBD3B0", Trim = "#F3E6CC", Ceil = "beams", Sofa = "#B5613A", Chair = "#4F7F92", Bed = "#C9764A", Wood = "#7A4A2A", Front = "#5D7A6E", Rug = "#3E6E8C", Rug2 = "#C96B3E", Inner = "#F0DDB8" },
        };

        IEnumerator HouseSteps()
        {
            int k = NextHouse; float rich = NextWealth; bool dark = NextDark, other = k / 6 % 2 == 1; var s = Lives[k % 6];
            resLook = new Town.RoomLook { Floor = s.Floor, FloorHex = s.FloorHex, Wall = s.Wall, WallHex = s.WallHex, Dado = s.Dado, DadoHex = s.DadoHex, DadoH = 1.0f, Trim = s.Trim, Frame = "#F4F2EA", Ceil = s.Ceil, CeilHex = "#F1ECE0", H = 2.9f, Lamp = "dome", LampHex = "#3A332B", Shop = false, View = "garden",
                FrontAt = new[] { 3.6f, 9.2f, 13.6f }, BackAt = new[] { 3.0f, 13.4f }, RightAt = new[] { 3.2f }, LeftAt = new[] { 5.0f }, Power = 2.2f, Decor = Furnish(s.Wood, s.Front, s.Chair, "#DCD5C8", s.Chair) };
            Shell("wood", s.FloorHex, s.FloorHex, s.WallHex, s.Trim, null, s.Chair, 0.8f, false); Exit.Title = "Front door"; EntryYaw = 60; yield return null;
            var wood = Shapes.Hex(s.Wood); float bed0 = other ? 10 : 0, bed1 = other ? 17 : 7, study0 = other ? 0 : 10, study1 = other ? 7 : 17;
            Look.Ground(root, new Rect(O.x + 7, O.z + 7, 3, 5), 0.004f, Look.Tile("#E4E8E6", "#8FA9AE", 1.8f), "Bath tile"); Look.Ground(root, new Rect(O.x + 10, O.z + 3.6f, 7, 3.4f), 0.004f, Look.Tile("#DAD3C4", "#A99F8C", 1.4f), "Kitchen tile");
            WallX(7, 0, 17, 4, 8, 12); WallZ(7, 7, 12); WallZ(10, 7, 12); HouseWalls(7, Look.Paint(s.Inner), Look.Paint(s.Trim), new[] { (0f, 4f), (5f, 8f), (9f, 12f), (13f, 17f) }, new[] { 7f, 10f }); yield return null;

            // ----- Living room -----
            Rug(V(6.2f, 0.012f, 3.4f), V(3.8f, 0.01f, 2.6f), s.Rug); var couch = Put(new[] { "loungeSofaLong", "loungeSofa" }, V(6.2f, 0, 1.2f), 0, V(2.5f, 0.95f, 0.95f)); Tint(couch, Shapes.Hex(s.Sofa)); SitAt = P(5.7f, 0.45f, 1.28f); SitYaw = 0; yield return null;
            Put(new[] { rich > 0.6f ? "tableCoffeeGlass" : "tableCoffee" }, V(6.2f, 0, 3.0f), 0, V(1.3f, 0.42f, 0.65f)); Put(new[] { "books" }, V(5.9f, 0.42f, 3.0f), 20, V(0.3f, 0.12f, 0.22f), false);
            Put(new[] { "cabinetTelevisionDoors", "cabinetTelevision" }, V(6.2f, 0, 6.5f), 180, V(1.9f, 0.52f, 0.46f)); Goods.Add(new Prize { Key = "tv", At = P(6.2f, 0.52f, 6.5f), Yaw = 180 }); if (rich > 0.3f || k % 3 == 0) Goods.Add(new Prize { Key = "console", At = P(7.0f, 0.52f, 6.42f), Yaw = 180 }); yield return null;
            var arm = Put(new[] { "loungeChair", "loungeDesignChair" }, V(8.5f, 0, 2.9f), 270, V(0.9f, 0.9f, 0.9f)); Tint(arm, Shapes.Hex(s.Chair)); Put(new[] { "lampRoundFloor" }, V(8.6f, 0, 1.0f), 0, V(0.4f, 1.6f, 0.4f)); Put(new[] { "pottedPlant" }, V(4.2f, 0, 0.7f), 0, V(0.65f, 1.3f, 0.65f)); yield return null;
            Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, V(2.0f, 0, 6.68f), 180, V(1.7f, 2.0f, 0.42f)); Put(new[] { "sideTableDrawers", "sideTable" }, V(0.42f, 0, 4.0f), 90, V(0.6f, 0.75f, 0.42f)); Drawers.Add(new Prize { Key = "hall", At = P(0.45f, 0.75f, 4.0f), Yaw = 90 });
            PanelAt = P(0.1f, 1.22f, 3.2f); DogAt = P(9.7f, 0, 6.3f); yield return null;
            if (rich > 0.35f) Goods.Add(new Prize { Key = "painting", At = P(10.9f, 1.32f, 0.12f), Yaw = 0 }); HasSafe = rich > 0.55f; SafeAt = P(10.9f, 1.68f, 0.05f);

            // ----- Kitchen and the table -----
            foreach (var (name, x, size) in new[] { ("kitchenFridge", 10.55f, V(0.85f, 1.9f, 0.72f)), ("kitchenCabinetDrawer", 13.6f, V(1.0f, 0.95f, 0.66f)), ("kitchenStoveElectric", 14.55f, V(0.9f, 0.95f, 0.68f)), ("kitchenSink", 15.5f, V(1.0f, 0.95f, 0.66f)) }) { Put(new[] { name, "kitchenCabinet" }, V(x, 0, 6.58f), 180, size); yield return null; }
            Put(new[] { "kitchenCoffeeMachine" }, V(13.45f, 0.95f, 6.62f), 180, V(0.36f, 0.4f, 0.32f), false); Drawers.Add(new Prize { Key = "kitchen", At = P(13.6f, 0.95f, 6.4f), Yaw = 180 }); if (rich > 0.25f) Goods.Add(new Prize { Key = "silver", At = P(16.55f, 0.95f, 4.4f), Yaw = 270 });
            Put(new[] { "cabinetBedDrawer", "kitchenCabinetDrawer" }, V(16.6f, 0, 4.4f), 270, V(1.1f, 0.95f, 0.5f)); yield return null;
            Put(new[] { "table" }, V(13.3f, 0, 2.5f), 0, V(1.7f, 0.75f, 0.95f)); foreach (var (cx, cz, y) in new[] { (12.9f, 1.7f, 0f), (13.7f, 1.7f, 0f), (12.9f, 3.3f, 180f), (13.7f, 3.3f, 180f) }) Put(new[] { "chairCushion", "chair" }, V(cx, 0, cz), y, V(0.46f, 0.9f, 0.46f)); Put(new[] { "bouquet" }, V(13.3f, 0.75f, 2.5f), 0, V(0.3f, 0.4f, 0.3f), false); yield return null;

            // ----- Bedroom -----
            float bx = bed0 + 3.6f, doorSide = other ? 12.5f : 4.5f; Rug(V(bx, 0.012f, 8.9f), V(3.0f, 0.01f, 1.6f), s.Rug2); var bed = Put(new[] { "bedDouble" }, V(bx, 0, 10.8f), 180, V(1.9f, 1.05f, 2.25f)); Tint(bed, Shapes.Hex(s.Bed), wood); LieAt = P(bx - 0.4f, 0.87f, 10.1f); RiseAt = P(bx - 1.6f, 0, 9.4f); yield return null;
            foreach (int e in new[] { -1, 1 }) { Put(new[] { "sideTableDrawers", "sideTable" }, V(bx + e * 1.35f, 0, 11.6f), 180, V(0.5f, 0.55f, 0.42f)); Put(new[] { "lampRoundTable" }, V(bx + e * 1.5f, 0.55f, 11.65f), 0, V(0.26f, 0.4f, 0.26f), false); }
            Drawers.Add(new Prize { Key = "night", At = P(bx + 1.35f, 0.55f, 11.55f), Yaw = 180 }); Goods.Add(new Prize { Key = "phone", At = P(bx - 1.22f, 0.556f, 11.52f), Yaw = 200 }); yield return null;
            Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, V(bed0 + 0.42f, 0, 8.7f), 90, V(1.1f, 0.95f, 0.5f)); Put(new[] { "bathroomMirror" }, V(bed0 + 0.1f, 1.4f, 8.7f), 90, V(0.7f, 0.85f, 0.06f), false); if (rich > 0.3f) Goods.Add(new Prize { Key = "jewelry", At = P(bed0 + 0.42f, 0.95f, 8.95f), Yaw = 90 }); else Goods.Add(new Prize { Key = "necklace", At = P(bed0 + 0.42f, 0.95f, 8.95f), Yaw = 90 });
            Drawers.Add(new Prize { Key = "dresser", At = P(bed0 + 0.45f, 0.95f, 8.35f), Yaw = 90 }); Put(new[] { "bookcaseClosedDoors", "bookcaseClosedWide" }, V(bed1 - 0.32f, 0, 9.7f), 270, V(1.6f, 2.05f, 0.52f)); yield return null;

            // ----- Bath -----
            Put(new[] { "bathtub" }, V(9.55f, 0, 10.9f), 270, V(1.7f, 0.58f, 0.78f), false); Block(V(9.5f, 0, 10.9f), 0, V(0.8f, 1, 1.7f)); Put(new[] { "toilet", "toiletSquare" }, V(7.6f, 0, 11.4f), 180, V(0.48f, 0.82f, 0.68f)); Put(new[] { "bathroomSink", "bathroomSinkSquare" }, V(7.36f, 0, 9.4f), 90, V(0.7f, 0.92f, 0.48f)); Put(new[] { "bathroomMirror" }, V(7.1f, 1.3f, 9.4f), 90, V(0.55f, 0.72f, 0.06f), false); yield return null;

            // ----- Study -----
            float sx = study0 + 3.4f; Rug(V(sx, 0.012f, 9.4f), V(2.4f, 0.01f, 1.7f), s.Rug); Put(new[] { "desk" }, V(sx, 0, 11.5f), 180, V(1.6f, 0.75f, 0.68f)); var chair = Put(new[] { "chairDesk" }, V(sx, 0, 10.7f), 0, V(0.55f, 1.0f, 0.55f), false); Goods.Add(new Prize { Key = "laptop", At = P(sx - 0.1f, 0.75f, 11.45f), Yaw = 180 }); Drawers.Add(new Prize { Key = "desk", At = P(sx + 0.6f, 0.75f, 11.4f), Yaw = 180 }); yield return null;
            Put(new[] { "bookcaseOpen", "bookcaseClosedWide" }, V(study1 - 0.3f, 0, 10.4f), 270, V(1.5f, 2.0f, 0.42f)); if (k % 2 == 0 || rich < 0.35f) Goods.Add(new Prize { Key = "tools", At = P(study0 + 0.7f, 0, 8.0f), Yaw = 60 }); Put(new[] { "cardboardBoxClosed" }, V(study0 + 0.55f, 0, 11.4f), 8, V(0.5f, 0.42f, 0.5f)); if (rich > 0.45f) Goods.Add(new Prize { Key = "watch", At = P(sx - 0.62f, 0.75f, 11.4f), Yaw = 150 }); yield return null;
            HouseLamps(!dark);
        }

        /// Every lamp in the place, on or off. Off isn't black: the street and the moon come through the windows.
        public void HouseLamps(bool on)
        {
            foreach (var l in GetComponentsInChildren<Light>(true)) if (l.name == "Lamp light") { l.intensity = on ? 2.2f : 0.34f; l.color = Shapes.Hex(on ? "#FFDDAE" : "#7F9AD6"); }
        }
    }
}
