using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The shell every walk-in room is built in, and how each one is finished: its floor, walls,
    /// ceiling, lamps, windows and the colors of its furniture.
    public partial class Workplace
    {
        public RoomSkin Skin { get; private set; }
        Rect inside;   // the part of this place that Skin closes in
        readonly List<Rect> rooms = new List<Rect>();   // its separate rooms, when it has any
        readonly List<float> roomTops = new List<float>();   // and how high each one is, when they differ
        static readonly List<Workplace> eyeLevel = new List<Workplace>();

        /// The room this spot is in, when it's one made to be seen from inside at eye level.
        public static bool RoomAt(Vector3 p, out Rect area, out float ceiling)
        {
            var lift = HomeLift.Holding(p); if (lift != null) { area = lift.Area; ceiling = 2.7f; return true; }
            foreach (var w in eyeLevel)
                if (w != null && w.Skin != null && w.Skin.isActiveAndEnabled && w.inside.Contains(new Vector2(p.x, p.z)))
                {
                    area = w.inside; ceiling = w.Skin.H;
                    for (int i = 0; i < w.rooms.Count; i++) if (w.rooms[i].Contains(new Vector2(p.x, p.z))) { area = w.rooms[i]; if (i < w.roomTops.Count) ceiling = w.roomTops[i]; }
                    return true;
                }
            var office = PocketPet.Office.Main;
            if (office != null && office.Skin.isActiveAndEnabled && office.Inside.Contains(new Vector2(p.x, p.z))) { area = office.Inside; ceiling = office.Skin.H; return true; }
            area = default; ceiling = 0; return false;
        }

        static Town.Decor Furnish(string wood, string front, string accent, string top, string seat, string leg = "#25272B", bool steel = false, int fill = 0, params string[] stock) =>
            new Town.Decor { Wood = wood, Front = front, Accent = accent, Top = top, Seat = seat, Leg = leg, Steel = steel, Fill = fill, Stock = stock.Length > 0 ? stock : null };

        /// The business this room is, in the words of Basement.Shops. Null when it's a back room or somewhere else.
        string BizKey => Id == "bowl" ? "biz:pinline" : Id != "biz" || NextBizRoom == "chop" || NextBizRoom == "yachtcabin" || NextBizId == null ? null : (NextBizRoom != null && NextBizRoom.StartsWith("row") ? "shop:" : "biz:") + NextBizId;

        /// How this room is finished. Rooms without an entry of their own go by what Shell is told.
        Town.RoomLook Finish(string floorKind, string floorA, string wallColor, string accent)
        {
            switch (Id)
            {
                case "chef": return new Town.RoomLook { Floor = "tile", FloorHex = "#B9AFA0", Wall = "plaster", WallHex = "#EFE0C6", Back = "tile", BackHex = "#F2EFE6", Dado = "boards", DadoHex = "#5B3A29", Frame = "#3B241A", Ceil = "beams", CeilHex = "#F3E8D4", Lamp = "dome", LampHex = "#8E2F22", Decor = Furnish("#7A4B2C", "#5B3A29", "#A8402F", "#E5DED0", "#8E3B2C", "#2A2220", true, 2) };
                case "mechanic": return new Town.RoomLook { Floor = "concrete", FloorHex = "#A4A5A3", Wall = "brick", WallHex = "#B9B4AB", Dado = "paint", DadoHex = "#2F4A66", DadoH = 1.2f, Trim = "#2F4A66", Frame = "#23282E", Ceil = "truss", CeilHex = "#C9CCCB", H = 4.7f, Lamp = "bay", LampHex = "#3B4046", Glow = "#F4F8FF", Light = "#EAF1FF", Power = 3.0f, Decor = Furnish("#8A6B4A", "#B3322A", "#B3322A", "#C9CBCB", "#2E3338", "#1E2024", true, 0, "#C8322B", "#2D4F7C", "#E0A32E", "#E9E7E0", "#3C6B49") };
                case "medical": return new Town.RoomLook { Floor = "terrazzo", FloorHex = "#DDE3DF", Wall = "plaster", WallHex = "#EEF3EF", Dado = "paint", DadoHex = "#8FBDB5", DadoH = 1.05f, Trim = "#F4F6F3", Frame = "#EDF0EE", Ceil = "grid", CeilHex = "#F4F5F2", Lamp = "panel", Glow = "#F6FAFF", Light = "#EEF5FF", Decor = Furnish("#C9A882", "#5FA39B", "#2F8C84", "#EDEFEB", "#4E8F92", "#9AA1A6", false, 2, "#E8ECEA", "#3FA8A0", "#4F86C6", "#F0C35A", "#FFFFFF") };
                case "police": return new Town.RoomLook { Floor = "terrazzo", FloorHex = "#B4B8BC", Wall = "plaster", WallHex = "#DCE0E2", Dado = "panel", DadoHex = "#26385A", DadoH = 1.15f, Trim = "#E9ECEE", Frame = "#1B2A4A", Ceil = "grid", CeilHex = "#EDEEEB", Lamp = "panel", Glow = "#F2F6FF", Light = "#E6EFFF", Decor = Furnish("#7A5A40", "#26385A", "#2D5BA8", "#C9C6BE", "#2E3A52", "#25272B", false, 1) };
                case "gala": return new Town.RoomLook { Floor = "marble", FloorHex = "#E6DECE", Wall = "weave", WallHex = "#B9995E", Dado = "panel", DadoHex = "#E9E0CC", DadoH = 1.05f, Trim = "#D8B866", Frame = "#3A2A1A", Ceil = "plaster", CeilHex = "#F4ECDA", H = 5.4f, Lamp = "none", Glow = "#FFE6BE", Light = "#FFE0B0", View = null, Shop = false, Decor = Furnish("#5C3E2A", "#7E1C26", "#7E1C26", "#EADFC8", "#5B2430", "#C99B3F", false, 1) };
                case "skyvault": return SkyLook.Look;
                case "siteten": return TenLook;
                case "rodeo": return RodeoLook;
                case "lodge": return LodgeLook;
                case "evidence": return new Town.RoomLook { Floor = "concrete", FloorHex = "#9EA2A4", Wall = "brick", WallHex = "#C2C6C7", Dado = "paint", DadoHex = "#2C4470", DadoH = 1.1f, Trim = "#5A6068", Frame = "#2B3036", Ceil = "grid", CeilHex = "#E4E6E4", H = 3.3f, Lamp = "panel", Glow = "#F2F6FF", Light = "#E6EFFF", View = null, Shop = false, Decor = Furnish("#7A5A40", "#26385A", "#2D5BA8", "#C9C6BE", "#2E3A52", "#25272B", false, 1) };
                case "pharmacy": return new Town.RoomLook { Floor = "tile", FloorHex = "#DDE3DE", Wall = "plaster", WallHex = "#EEF3EE", Dado = "panel", DadoHex = "#F3F4EF", Trim = "#F4F5F0", Frame = "#1F5A3E", Ceil = "grid", CeilHex = "#F4F5F2", Lamp = "panel", Glow = "#F8FBFF", Light = "#F0F6FF", Decor = Furnish("#B08A62", "#1F6E4A", "#2FA36B", "#EFEDE6", "#3C8060", "#8D949A", false, 2, "#E8574A", "#4FA3FF", "#FFD166", "#3DDC97", "#FFFFFF") };
                case "guns": return new Town.RoomLook { Floor = "planks", FloorHex = "#6E4C33", Wall = "plaster", WallHex = "#C9B898", Back = "boards", BackHex = "#7A5638", Dado = "boards", DadoHex = "#4A3324", DadoH = 1.15f, Trim = "#3B2A1E", Frame = "#241D18", Ceil = "beams", CeilHex = "#DCCDB0", Lamp = "dome", LampHex = "#33402F", Decor = Furnish("#5C4030", "#4A3324", "#C2622D", "#6B4A33", "#7A3B2A", "#22201E", false, 0, "#5B6B3A", "#C2622D", "#3B4034", "#B89B62") };
                case "residence": case "house": return resLook;
                case "villa": return new Town.RoomLook { Floor = "planks", FloorHex = "#B98F66", Wall = "plaster", WallHex = "#EDE7DB", Dado = null, Trim = "#F6F3EB", Frame = "#1F2226", Ceil = "plaster", CeilHex = "#F7F4EC", H = 3.6f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFE9C6", FrontAt = new[] { 4.4f, 10.9f, 16f }, RightAt = new[] { 3.6f, 9.2f }, LeftAt = new[] { 4.8f, 10.4f }, BackAt = new float[0], Decor = Furnish("#6B4A33", "#2F3B40", "#2E8C9A", "#EFECE4", "#D9D2C5", "#B8924A", false, 1) };
                case "cottage": return new Town.RoomLook { Floor = "planks", FloorHex = "#A57A50", Wall = "plaster", WallHex = "#F1E8D8", Dado = "boards", DadoHex = "#E9E4D3", DadoH = 1.05f, Trim = "#F5F1E4", Frame = "#F5F1E4", Ceil = "beams", CeilHex = "#F6EFE0", Lamp = "lantern", LampHex = "#3A332B", Shop = false, View = "garden", Glow = "#FFDFA8", Light = "#FFD59C", FrontAt = new[] { 3.5f, 9.6f, 16f }, RightAt = new[] { 3.6f, 10.4f }, LeftAt = new[] { 4.6f, 10.4f }, BackAt = new[] { 12.4f, 15.2f }, Decor = Furnish("#9C7148", "#8FA88C", "#C9707A", "#EFE6D6", "#9DB59A", "#3A332B", false, 1) };
                case "bowl": return new Town.RoomLook { Floor = "carpet", FloorHex = "#3A3158", Wall = "plaster", WallHex = "#27495A", Back = "boards", BackHex = "#2A3A44", Dado = "boards", DadoHex = "#6B4730", DadoH = 1.1f, Trim = "#D9A24A", Frame = "#1D2A33", Ceil = "truss", CeilHex = "#3A4048", H = 4.6f, Lamp = "globe", LampHex = "#B8924A", Decor = Furnish("#6B4730", "#1F8A8A", "#FF6F61", "#E8E2D4", "#D95548", "#C9CED2", false, 2) };
            }
            if (NextBizRoom != null && RowLook(NextBizRoom, accent) is Town.RoomLook row) return row;
            switch (NextBizRoom)
            {
                case "sparklab": return SparkLook(accent);
                case "designshop": return DesignLook(accent);
                case "boutique": return BoutiqueLook(accent);
                case "yachts": return YachtsLook(accent);
                case "seafood": return SeafoodLook(accent);
                case "charter": return CharterLook(accent);
                case "yachtcabin": return CabinLook(accent);
                case "cinema": return CinemaLook(accent);
                case "autobody": return AutoLook(accent);
                case "motel": return MotelLook(accent);
                case "chop": return ChopLook();
                case "casino": return CasinoLook(accent);
                case "field": return FieldLook(accent);
                case "food":
                    if (BizId == "coffee") return new Town.RoomLook { Floor = "planks", FloorHex = "#7C5438", Wall = "plaster", WallHex = "#EBDFC8", Back = "brick", BackHex = "#A2543C", Dado = "boards", DadoHex = "#2F4A42", Trim = "#E9DFCB", Frame = "#23302C", Ceil = "beams", CeilHex = "#F1E8D6", Lamp = "globe", Decor = Furnish("#8A5A36", "#2F4A42", accent, "#E5DED0", "#8A4B34", "#25272B", false, 2) };
                    if (BizId == "pizza") return new Town.RoomLook { Floor = "tile", FloorHex = "#C0A48A", Wall = "plaster", WallHex = "#F2E3C4", Back = "brick", BackHex = "#9C4F3A", Dado = "boards", DadoHex = "#7A2A20", Trim = "#EFE3CA", Frame = "#2A1D18", Ceil = "beams", CeilHex = "#F3E8D2", Lamp = "dome", LampHex = "#A33226", Decor = Furnish("#7A4B2C", "#7A2A20", accent, "#E8E0D0", "#A33226", "#25272B", true, 2) };
                    return new Town.RoomLook { Floor = "tile", FloorHex = "#CFCAC0", Wall = "plaster", WallHex = "#FAEBC8", Back = "tile", BackHex = "#F3F0E8", Dado = "tile", DadoHex = "#C24A3A", Trim = "#F4F1E8", Frame = "#8E2A20", Ceil = "grid", CeilHex = "#F4F1E8", Lamp = "dome", LampHex = "#B3322A", Decor = Furnish("#A8774E", "#B3322A", accent, "#EDEAE2", "#B3322A", "#C9CED2", true, 2) };
                case "office": return new Town.RoomLook { Floor = "carpet", FloorHex = BizId == "lumen" ? "#454A66" : "#667081", Wall = "plaster", WallHex = "#E6E8E9", Back = "boards", BackHex = "#A9825A", Dado = null, Trim = "#F0F1F0", Frame = "#23272C", Ceil = "grid", CeilHex = "#F3F4F2", Lamp = "panel", Glow = "#F6FAFF", Light = "#F0F5FF", Decor = Furnish("#B68B5E", "#3C4650", accent, "#EDECE8", "#3E4A5C", "#2A2D31", false, 1) };
                case "bank": return new Town.RoomLook { Floor = "marble", FloorHex = "#E3DCCD", Wall = "plaster", WallHex = "#EADFC8", Back = "marble", BackHex = "#CFC6B3", Dado = "panel", DadoHex = "#4A2F20", DadoH = 1.2f, Trim = "#C9AE78", Frame = "#2A2018", Ceil = "plaster", CeilHex = "#F4ECDA", H = 4.3f, Lamp = "globe", Decor = Furnish("#5C3A26", "#4A2F20", "#1E4D3A", "#E8E1D2", "#1E4D3A", "#B8924A", false, 1) };
                case "studio": return new Town.RoomLook { Floor = "planks", FloorHex = "#5A4232", Wall = "weave", WallHex = "#4A3E63", Back = "boards", BackHex = "#5E4230", Dado = "boards", DadoHex = "#3A2A22", Trim = "#2A2230", Frame = "#1D1A22", Ceil = "grid", CeilHex = "#4A4654", Lamp = "track", LampHex = "#1E2024", Light = "#FFD9B8", Decor = Furnish("#5E4230", "#2A2632", accent, "#3A3440", "#7A3E5E", "#1E2024", false, 1) };
                case "newsroom": return new Town.RoomLook { Floor = "carpet", FloorHex = "#2A3A66", Wall = "plaster", WallHex = "#5B6474", Back = "slabs", BackHex = "#2E3D5E", Dado = null, Trim = "#C9CED6", Frame = "#1B2230", Ceil = "truss", CeilHex = "#2E323A", H = 4.4f, Lamp = "track", LampHex = "#1A1C20", Glow = "#F4F8FF", Light = "#F0F4FF", Power = 3.0f, Decor = Furnish("#8A6A4C", "#26345A", accent, "#D9DEE6", "#26345A", "#C9CED2", false, 1) };
                case "taproom": return new Town.RoomLook { Floor = "planks", FloorHex = "#6B4830", Wall = "brick", WallHex = "#9A513C", Back = "tile", BackHex = "#E9E3D4", Dado = "boards", DadoHex = "#3E2A1E", DadoH = 1.15f, Trim = "#3E2A1E", Frame = "#1F1B18", Ceil = "truss", CeilHex = "#6E6A62", H = 4.5f, Lamp = "globe", LampHex = "#B8924A", Light = "#FFD09A", Decor = Furnish("#7A4E2E", "#3E2A1E", accent, "#8A5A36", "#8A4B2C", "#1E2024", false, 2) };
                case "gym": return new Town.RoomLook { Floor = "terrazzo", FloorHex = "#4A4D52", Wall = "plaster", WallHex = "#C9CCCB", Back = "brick", BackHex = "#6E7072", Dado = "paint", DadoHex = accent, DadoH = 1.0f, Trim = "#33373C", Frame = "#1E2126", Ceil = "truss", CeilHex = "#4A4E54", H = 4.4f, Lamp = "bay", LampHex = "#1E2126", Glow = "#F4F8FF", Light = "#F0F4FF", Power = 2.8f, Decor = Furnish("#8A6A4C", "#2B2F36", accent, "#C9CBCB", "#22252A", "#C9CED2", true, 5) };
                case "spa": return new Town.RoomLook { Floor = "planks", FloorHex = "#C2AB8C", Wall = "plaster", WallHex = "#E6EBE2", Back = "ashlar", BackHex = "#C9C2B2", Dado = "boards", DadoHex = "#B99A74", Trim = "#EFEBDF", Frame = "#8A6A4A", Ceil = "beams", CeilHex = "#F4F0E4", Lamp = "globe", LampHex = "#B8924A", Light = "#FFE2BC", Decor = Furnish("#B18A5E", "#7F9A88", accent, "#EDE8DC", "#CFE0D4", "#B8924A", false, 2, "#CFE0D4", "#F1E8D8", "#7F9A88", "#C9A27A") };
                case "storage": return new Town.RoomLook { Floor = "concrete", FloorHex = "#B2B1AB", Wall = "brick", WallHex = "#CFCBC2", Back = "corrugated", BackHex = "#C9CDCE", Dado = "paint", DadoHex = accent, DadoH = 1.0f, Trim = "#5A6068", Frame = "#2B3036", Ceil = "truss", CeilHex = "#C9CCCB", H = 4.4f, Lamp = "bay", LampHex = "#4A5058", Glow = "#F4F8FF", Light = "#EFF4FF", Power = 2.8f, Decor = Furnish("#A07A50", "#4A5560", accent, "#C9CBCB", "#4A5560", "#2B3036", true) };
                case "arena": return new Town.RoomLook { Floor = "carpet", FloorHex = "#33384A", Wall = "boards", WallHex = "#6E4C36", Dado = null, Trim = "#C9A35A", Frame = "#1A1C20", Ceil = "grid", CeilHex = "#3A3E48", Lamp = "track", LampHex = "#1A1C20", Decor = Furnish("#5E4230", "#23262E", accent, "#D9D2C4", "#2A3044", "#B8924A", false, 2) };
                case "club": return new Town.RoomLook { Floor = "planks", FloorHex = "#7A5236", Wall = "plaster", WallHex = "#E4D9BE", Back = "boards", BackHex = "#5C3E2A", Dado = "panel", DadoHex = "#5C3E2A", DadoH = 1.25f, Trim = "#5C3E2A", Frame = "#2A1D16", Ceil = "beams", CeilHex = "#EFE6CF", H = 3.8f, Lamp = "lantern", LampHex = "#2A2420", View = "garden", Decor = Furnish("#5C3E2A", "#2F4A3A", accent, "#6B4730", "#2F4A3A", "#2A2420", false, 1) };
                case "track": return new Town.RoomLook { Floor = "tile", FloorHex = "#6E7074", Wall = "corrugated", WallHex = "#D3D6D8", Dado = "paint", DadoHex = accent, DadoH = 1.1f, Trim = "#1E2126", Frame = "#1E2126", Ceil = "truss", CeilHex = "#C9CCCB", H = 4.3f, Lamp = "bay", LampHex = "#B3322A", Glow = "#F4F8FF", Light = "#F0F4FF", Power = 2.8f, Decor = Furnish("#7A5A40", "#B3322A", accent, "#C9CBCB", "#22252A", "#1E2126", true) };
                case null: case "": break;
                default:
                    if (BizId == "pawn") return new Town.RoomLook { Floor = "planks", FloorHex = "#5E4230", Wall = "plaster", WallHex = "#8A7A58", Back = "boards", BackHex = "#4A3324", Dado = "boards", DadoHex = "#3A281C", Trim = "#3A281C", Frame = "#1F1814", Ceil = "beams", CeilHex = "#C9B994", Lamp = "globe", Light = "#FFD09A", Decor = Furnish("#5C3E2A", "#3A281C", accent, "#6B4730", "#6B2F28", "#B8924A", false, 0, "#8A6A3A", "#6B2F28", "#2F4A5A", "#C9A35A", "#4A5A3A") };
                    if (BizId == "flowers") return new Town.RoomLook { Floor = "tile", FloorHex = "#D6CBB8", Wall = "plaster", WallHex = "#F4E4E4", Back = "brick", BackHex = "#E3D5C6", Dado = "boards", DadoHex = "#7F9A7E", Trim = "#F6F1E6", Frame = "#3E5A48", Ceil = "beams", CeilHex = "#F8F2E6", Lamp = "globe", Decor = Furnish("#A67C52", "#7F9A7E", accent, "#EFE8DA", "#D98CA0", "#B8924A", false, 2, "#E7A9B9", "#F1E3C8", "#9DB59A", "#C9707A") };
                    if (BizId == "greenleaf") return new Town.RoomLook { Floor = "planks", FloorHex = "#A98058", Wall = "plaster", WallHex = "#E6EBDC", Back = "boards", BackHex = "#8A6442", Dado = "boards", DadoHex = "#4F7152", Trim = "#F1F0E4", Frame = "#2F4A38", Ceil = "beams", CeilHex = "#F4F2E4", Lamp = "dome", LampHex = "#2F5A40", Decor = Furnish("#9A6E44", "#2F5A40", accent, "#E8E2D0", "#6E8F5E", "#25272B", false, 2, "#4F7F4A", "#C9A35A", "#E9E2D0", "#A8602F") };
                    return new Town.RoomLook { Floor = "planks", FloorHex = "#A67C54", Wall = "plaster", WallHex = "#E3E9E8", Back = "boards", BackHex = "#8A6442", Dado = "panel", DadoHex = "#EDEBE2", Trim = "#F2F0E8", Frame = "#26312C", Lamp = "dome", LampHex = "#2B3A44", Decor = Furnish("#96683E", "#33505A", accent, "#E8E2D6", "#4E7A80", "#25272B", false, BizId == "pets" ? 3 : 0) };
            }
            return new Town.RoomLook { Floor = floorKind == "wood" ? "planks" : floorKind, FloorHex = floorA, WallHex = wallColor, Decor = Furnish("#8A5E3A", "#33414A", accent, "#DCD5C8", "#5B6B73") };
        }

        /// The floor, the four walls with their moldings and windows, the ceiling and its lamps, what's
        /// outside, the exit door and the staff corner. RoomSkin opens the room up when you look from above.
        void Shell(string floorKind, string floorA, string floorB, string wallColor, string trimColor, string name, string signColor, float lightWarmth, bool staff = true)
        {
            var look = Finish(floorKind, floorA, wallColor, signColor);
            Town.Fit.Look = look.Decor;
            windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            var gaps = new List<Town.Gap> { new Town.Gap { Side = 2, At = 2.2f, W = 1.0f, Y1 = 2.15f } };
            if (Basement.For(HomeKey) != null) gaps.Add(new Town.Gap { Side = 3, At = HomeLift.At, W = HomeLift.Wide, Y1 = HomeLift.High });
            look.LiftLeft = Basement.For(BizKey) != null; if (look.LiftLeft) gaps.Add(new Town.Gap { Side = 2, At = HomeLift.BizAt, W = HomeLift.Wide, Y1 = HomeLift.High });
            if (staff) gaps.Add(new Town.Gap { Side = 2, At = 6.6f, W = 0.92f, Y1 = 2.1f });
            if (Id == "pharmacy") gaps.Add(new Town.Gap { Side = 3, At = 9.4f, W = 1.0f, Y1 = 2.15f });
            if (NextBizRoom == "arena" && Id == "biz") foreach (var a in new[] { 7.8f, 11.4f }) gaps.Add(new Town.Gap { Side = 0, At = a, W = 3.3f, Y0 = 0.75f, Y1 = 2.75f, Window = true });   // over the court
            void Row(int side, float[] at, float w, float y0, float y1) { if (at != null) foreach (var a in at) gaps.Add(new Town.Gap { Side = side, At = a, W = w, Y0 = y0, Y1 = y1, Window = true }); }
            if (look.View != null && look.Shop)
            {
                // Shop windows across the front.
                int n = Mathf.Max(1, Mathf.RoundToInt(W / 5.6f)); float pitch = W / n;
                if (look.FrontAt == null) { look.FrontAt = new float[n]; for (int i = 0; i < n; i++) look.FrontAt[i] = pitch * (i + 0.5f); }
                Row(1, look.FrontAt, Mathf.Min(4.3f, pitch - 1.1f), Mathf.Max(0.62f, 0), 3.0f); if (Id == "skyvault") Row(3, look.RightAt, 3.6f, 0.62f, 3.0f);
            }
            else if (look.View != null)
            {
                Row(1, look.FrontAt, 1.7f, 0.85f, 2.45f); Row(3, look.RightAt, 1.5f, 0.95f, 2.45f); Row(2, look.LeftAt, 1.3f, 0.95f, 2.45f); Row(0, look.BackAt, 1.3f, 1.0f, 2.45f);
            }
            Skin = Town.Fit.Room(root, O, W, D, look, gaps, windows, Mathf.Abs((Id + BizId).Length * 7));
            inside = new Rect(O.x, O.z, W, D); eyeLevel.RemoveAll(w => w == null); eyeLevel.Add(this);
            if (name != null)
            {
                // Over the counter on two rods where the back wall is full of equipment, else on the back wall.
                float hang = Id != "biz" ? 0 : NextBizRoom == "food" ? 7.0f : NextBizRoom == "taproom" ? 7.4f : NextBizRoom == "rowdiner" ? 7.2f : NextBizRoom == "rowcarwash" ? 5.6f : NextBizRoom == "bank" ? 11.66f : 0, y = Skin.H - (hang > 0 ? 0.62f : 0.4f);
                Town.Sign(P(W / 2, y, hang > 0 ? hang : D - 0.03f), 180, name, signColor, 3.4f, 0.5f, root);
                if (hang > 0) foreach (var x in new[] { -1.4f, 1.4f }) Shapes.Cylinder(root, P(W / 2 + x, Skin.H - 0.18f, hang), V(0.025f, 0.2f, 0.025f), Shapes.Mat(Shapes.Hex("#26282C"), 0.5f), "Sign rod");
            }

            var door = Group("Exit door", V(0, 0, 2.2f));
            Town.Fit.Door(door.transform, Vector3.zero, 270, look.Shop ? look.Frame : "#6B4A33", look.Shop, look.Shop ? "EXIT" : null, "#1F9D5C");
            Exit = MakeThing(door, "exit", "Door to Main Street", V(1.1f, 0, 2.2f), 270);
            if (look.LiftLeft)
            {
                var up = Group("Elevator", V(0, 0, HomeLift.BizAt)); Elevator = HomeLift.Build(up.transform, true); Skin.LiftLeft = true;
                MakeThing(up, "lift", "Elevator", V(1.1f, 0, HomeLift.BizAt), 270);
            }
            Rug(V(1.5f, 0.012f, 2.2f), V(1.4f, 0.01f, 1.8f), "#5A4A3C");
            if (staff) StaffCorner();
            WallThings(look, staff);
        }

        /// The wall between the front of a house and the rooms along its back, with a doorway at each gap,
        /// and the walls between those rooms. Seen from above they are cut low; inside they reach the ceiling.
        void HouseWalls(float z, Material m, Material trim, (float x0, float x1)[] solid, float[] between)
        {
            float H = Skin.H; const float low = 1.1f, mid = 2.6f, door = 2.12f;
            for (int i = 0; i < solid.Length; i++)
            {
                var (x0, x1) = solid[i];
                Shapes.Box(root, P((x0 + x1) / 2, low / 2, z), V(x1 - x0, low, 0.12f), m, "Low wall"); UpperWall(P((x0 + x1) / 2, (low + H) / 2, z), V(x1 - x0, H - low, 0.12f), m);
                Shapes.Box(root, P((x0 + x1) / 2, 0.06f, z), V(x1 - x0, 0.12f, 0.15f), trim, "Baseboard"); UpperWall(P((x0 + x1) / 2, H - 0.05f, z), V(x1 - x0, 0.1f, 0.18f), trim);
                if (i + 1 == solid.Length) continue;
                float a = x1, b = solid[i + 1].x0, c = (a + b) / 2;
                UpperWall(P(c, (door + H) / 2, z), V(b - a, H - door, 0.12f), m); UpperWall(P(c, H - 0.05f, z), V(b - a, 0.1f, 0.18f), trim); UpperWall(P(c, door + 0.02f, z), V(b - a + 0.2f, 0.12f, 0.17f), trim);
                foreach (var x in new[] { a, b }) UpperWall(P(x, door / 2, z), V(0.1f, door, 0.165f), trim);
            }
            foreach (var x in between)
            {
                float cz = (z + D) / 2, len = D - z; Shapes.Box(root, P(x, mid / 2, cz), V(0.12f, mid, len), m, "Partition"); UpperWall(P(x, (mid + H) / 2, cz), V(0.12f, H - mid, len), m);
                Shapes.Box(root, P(x, 0.06f, cz), V(0.15f, 0.12f, len), trim, "Baseboard"); UpperWall(P(x, H - 0.05f, cz), V(0.18f, 0.1f, len), trim);
            }
            // Pictures on both sides, clear of the doorways, the television and the kitchen.
            string wood = Id == "cottage" ? "#8A6440" : "#2B2622"; int kind = Id == "cottage" ? 2 : 0;
            foreach (var (x, y, w, h, back) in new[] { (0.95f, 1.75f, 0.95f, 0.7f, false), (6.5f, 1.7f, 0.5f, 0.68f, false), (14.5f, 1.7f, 0.52f, 0.7f, false), (17f, 1.75f, 1.1f, 0.78f, false), (2.1f, 1.7f, 0.6f, 0.8f, true), (3.1f, 1.7f, 0.6f, 0.8f, true), (12.2f, 1.7f, 0.9f, 0.65f, true) })
                Skin.Tall.Add(Town.Fit.Picture(root, P(x, y, z + (back ? 0.062f : -0.062f)), back ? 180 : 0, w, h, kind++, wood));
            rooms.Clear(); rooms.Add(new Rect(O.x, O.z, W, z)); float from = 0; foreach (var x in between) { rooms.Add(new Rect(O.x + from, O.z + z, x - from, D - z)); from = x; } rooms.Add(new Rect(O.x + from, O.z + z, W - from, D - z));
        }

        /// Closes a room in with real walls and a ceiling, for places that set out their own doors and
        /// lights. The room starts x meters into the place and is w wide.
        void Enclose(Town.RoomLook look, float x, float w, params Town.Gap[] gaps)
        {
            Town.Fit.Look = look.Decor;
            if (windows == null) windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            Skin = Town.Fit.Room(root, P(x, 0, 0), w, D, look, new List<Town.Gap>(gaps), windows, Id.Length * 7);
            inside = new Rect(O.x + x, O.z, w, D); eyeLevel.RemoveAll(q => q == null); eyeLevel.Add(this);
        }

        /// One closed room of a place that has several, each with its own look and height. Gaps are along this room.
        void Chamber(Town.RoomLook look, float x, float z, float w, float d, params Town.Gap[] gaps)
        {
            Town.Fit.Look = look.Decor; if (windows == null) windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5"))); const float thin = 0.1f;       // half a wall on this side, half on the next
            var list = new List<Town.Gap>(); foreach (var g in gaps) { var q = g; q.At -= thin; list.Add(q); }
            var skin = Town.Fit.Room(root, P(x + thin, 0, z + thin), w - thin * 2, d - thin * 2, look, list, windows, Mathf.RoundToInt(x * 3 + z * 7)); if (Skin == null) { Skin = skin; eyeLevel.RemoveAll(q => q == null); eyeLevel.Add(this); }
            inside = new Rect(O.x, O.z, W, D); AddRoom(x, z, w, d, look.H);
        }

        void AddRoom(float x, float z, float w, float d, float high) { rooms.Add(new Rect(O.x + x, O.z + z, w, d)); roomTops.Add(high); }

        /// Which way the camera looks when you walk in.
        public float EntryYaw = 50;

        static Town.Gap Doorway(int side, float at, float w = 1.0f, float h = 2.15f) => new Town.Gap { Side = side, At = at, W = w, Y1 = h };

        void StaffCorner()
        {
            Put(new[] { "kitchenCabinet" }, V(0.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "kitchenCabinetDrawer" }, V(1.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            var machine = Put(new[] { "kitchenCoffeeMachine" }, V(0.7f, 0.9f, 11.55f), 180, V(0.4f, 0.45f, 0.35f), false);
            Coffee = MakeThing(machine, "coffee", "Coffee machine", V(0.8f, 0, 10.4f), 0);
            for (int i = 0; i < 3; i++) Put(new[] { "mug" }, V(1.25f + i * 0.17f, 0.9f, 11.6f), i * 70, V(0.09f, 0.1f, 0.09f), false);
            Put(new[] { "toaster" }, V(1.85f, 0.9f, 11.6f), 180, V(0.3f, 0.2f, 0.2f), false);
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(2.8f, 0, 11.45f), 180, V(0.8f, 1.1f, 0.75f));
            Snacks = MakeThing(fridge, "snacks", "Staff fridge", V(2.8f, 0, 10.4f), 0);
            var rr = Group("Restroom", V(0, 0, 6.6f));
            Town.Fit.Door(rr.transform, Vector3.zero, 270, "#8A6442", false, "RESTROOM", "#2D5BA8", 0.92f, 2.1f);
            Restroom = MakeThing(rr, "restroom", "Restroom", V(1.0f, 0, 6.6f), 270);
        }

        /// What every wall collects: a clock, framed prints, light switches, a thermostat, a fire extinguisher.
        void WallThings(Town.RoomLook look, bool staff)
        {
            // Rooms with something of their own on a side wall don't get prints there too.
            if (Id == "evidence" || Id == "gala" || Id == "hold" || Id == "skyvault" || Id == "siteten" || Id == "rodeo" || Id == "lodge") return;
            string r = Id == "biz" ? NextBizRoom : null;
            look.BareRight = r == "office" || r == "studio" || r == "gym" || r == "arena" || r == "track" || r == "spa" || r != null && r.StartsWith("row"); look.BareLeft = r == "arena" || r == "taproom" || r != null && r.StartsWith("row") && r != "rowdrycleaners";
            Town.Fit.Wares(root, O, W, D, look, staff, Mathf.Abs((Id + BizId).GetHashCode()) % 50);
        }

        void Rug(Vector3 local, Vector3 size, string color) => Town.Fit.Rug(root, O + local, size.x, size.z, color, Mathf.Min(size.x, size.z) > 1.9f);

        /// A pane you can see through, in a slim metal frame with posts.
        void Glass(Vector3 local, Vector3 size) => Town.Fit.Glazing(root, O + local, size);
    }
}
