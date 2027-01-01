using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside your homes at the beach, up in Pinecrest, in Italia and in Sverige: one generous house plan,
    /// finished the way that place builds. Living room, kitchen, dining, a den by the fire, a bedroom, a
    /// bath, a studio and a gym, so whatever you do at Maple Lane you can do here.
    public partial class Workplace
    {
        public const float ResW = 26, ResD = 12;
        public static HomePlace NextHome;
        string resKind = "beach"; int resNo;

        class ResStyle
        {
            public Town.RoomLook Look; public string Sofa, Chair, Bed, Wood, Rug, Rug2, Inner, Trim, Bath, BathDark, Kitchen, KitchenDark, Sign, Art;
        }

        static ResStyle StyleOf(string kind, int k)
        {
            string Pick(params string[] a) => a[k % a.Length];
            float[] front = { 4.4f, 10.7f, 17.4f, 22.4f }, right = { 9.4f }, left = { 4.8f, 10.4f }, back = { 13.4f, 23.6f };
            switch (kind)
            {
                case "paris": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = "#B98A58", Wall = "plaster", WallHex = Pick("#F3F0E8", "#E9E4DA", "#DDE4E6"), Dado = "boards", DadoHex = "#F8F6F0", DadoH = 1.1f, Trim = "#FBFAF5", Frame = "#F4F2EA", Ceil = "plaster", CeilHex = "#FBFAF6", H = 4.0f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFEFD2", Light = "#FFE3B8", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3A24", "#4A6B5C", "#7E2F3A", "#EFE6D2", "#C9A227", "#2E241C", false, 1) },
                    Sofa = Pick("#34506B", "#8E3A46", "#4A6B5C"), Chair = "#C9A227", Bed = "#EFEBE2", Wood = "#5A3A24", Rug = "#7E2F3A", Rug2 = "#2F4058", Inner = "#F6F3EB", Trim = "#FBFAF5", Bath = "#F4F2EE", BathDark = "#23262B", Kitchen = "#F1EEE6", KitchenDark = "#2B2F36", Sign = "#1B2F63", Art = "Chez nous"
                };
                case "london": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = "#8E6240", Wall = k == 1 ? "brick" : "plaster", WallHex = Pick("#DCE3DC", "#A4553C", "#E6DDCB"), Dado = k == 1 ? null : "boards", DadoHex = Pick("#F4F2EA", "#2B2F36", "#2F4A3E"), DadoH = 1.1f, Trim = "#F8F6F0", Frame = k == 1 ? "#1C1E22" : "#F6F4EE", Ceil = k == 1 ? "beams" : "plaster", CeilHex = k == 1 ? "#3A3D42" : "#FAF9F4", H = 3.9f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFE9C8", Light = "#FFDFB4", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3622", "#2F4A3E", "#7E2F3A", "#EFE6D2", "#C9A227", "#2A1E16", false, 1) },
                    Sofa = Pick("#7A4A2C", "#5C3A26", "#2F4A3E"), Chair = Pick("#2F4A3E", "#8E3A2C", "#7E2F3A"), Bed = "#F1EDE2", Wood = "#5A3622", Rug = "#7E2F3A", Rug2 = "#22344A", Inner = "#EFEBE0", Trim = "#F8F6F0", Bath = "#F4F4F0", BathDark = "#1F3A34", Kitchen = Pick("#2F4A3E", "#2B2F36", "#1F3A5F"), KitchenDark = "#E9E3D5", Sign = "#1F2A44", Art = "Home sweet home"
                };
                case "dutch": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = Pick("#6E4A30", "#A87C52", "#7E5A3C"), Wall = k == 2 ? "brick" : "plaster", WallHex = Pick("#E9E2D0", "#DCE6EA", "#8E5A46"), Dado = k == 2 ? null : "boards", DadoHex = Pick("#2F4A44", "#F4F2EA", "#2F4A44"), DadoH = 1.05f, Trim = "#F6F3EA", Frame = Pick("#F4F1E6", "#F4F1E6", "#1C1E22"), Ceil = "beams", CeilHex = Pick("#6E4A30", "#F2EEE2", "#5A3C26"), H = 3.7f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFE7C2", Light = "#FFDDB0", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3A24", "#2F5DA8", "#C9643A", "#EFE8D8", "#C9A227", "#241A12", false, 1) },
                    Sofa = Pick("#2F4A5E", "#C9643A", "#5C4A3A"), Chair = "#E0A030", Bed = "#F1EDE2", Wood = "#5A3A24", Rug = "#8E3A2A", Rug2 = "#2F5DA8", Inner = "#EFE9DA", Trim = "#F6F3EA", Bath = "#F2F4F4", BathDark = "#2F5DA8", Kitchen = Pick("#2F4A44", "#E6EBEC", "#2B2F36"), KitchenDark = "#D9CFB6", Sign = "#1F3A5E", Art = "Gezellig"
                };
                case "belgian": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = k == 0 ? "mosaic" : k == 2 ? "slabs" : "planks", FloorHex = Pick("#D9C9A0", "#A87C52", "#8E857A", "#7E5A3C", "#5E3E28", "#9A7450"), Wall = k == 1 || k == 2 || k == 5 ? "brick" : "plaster", WallHex = Pick("#E9DDBE", "#A85E44", "#9A5A44", "#E2E6DE", "#C9B58C", "#8E5A46"), Dado = k == 0 || k == 3 || k == 4 ? "boards" : null, DadoHex = Pick("#5E7A5A", "#23262B", "#4A3020", "#F1EDE0", "#4A2E1E", "#23262B"), DadoH = 1.2f, Trim = k == 4 ? "#C9A24A" : "#F3EDDF", Frame = k == 1 || k == 5 ? "#1C1E22" : k == 0 ? "#6E4A2A" : "#F1ECDE", Ceil = k == 0 || k == 4 ? "plaster" : "beams", CeilHex = Pick("#F7F0DC", "#3A3D42", "#4A3020", "#F2EEE2", "#F4E9CE", "#5A3C26"), H = 3.9f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFE3B8", Light = "#FFD9A6", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3622", "#3E6B5A", "#B5562E", "#EFE4CC", "#C9A24A", "#24180F", false, 1) },
                    Sofa = Pick("#5E7A5A", "#7A4A2C", "#6E2A24", "#3E5A6E", "#6E1F2E", "#3A3D42"), Chair = Pick("#C98A2E", "#C8322E", "#8A6B4A", "#E0A030", "#C9A24A", "#D9642E"), Bed = "#F3EDE0", Wood = Pick("#7A4A2A", "#4A3424", "#4A2E1E", "#6E4A2E", "#3E2416", "#5A3C28"), Rug = Pick("#B5562E", "#23262B", "#6E1F24", "#2F5D7A", "#7E1F2A", "#C9643A"), Rug2 = Pick("#3E6B5A", "#C9A24A", "#C9A24A", "#E9DFC6", "#17263F", "#3A4A5A"), Inner = "#EFE7D4", Trim = "#F3EDDF", Bath = "#F2F2EC", BathDark = Pick("#3E6B5A", "#23262B", "#5A5F64", "#2F5D7A", "#17263F", "#3A3D42"), Kitchen = Pick("#5E7A5A", "#2B2F36", "#6E4A32", "#DCE4E2", "#3E2416", "#23262B"), KitchenDark = "#D9CDB0", Sign = "#1F4E3C", Art = "Thuis · Chez nous"
                };
                case "swiss": { var r = StyleOf("german", new[] { 4, 3, 6, 7 }[k % 4]); r.Sofa = Pick("#3E5A56", "#D9D3C4", "#8E2F2A", "#5E4A3A"); r.Chair = Pick("#C8202E", "#2F3A4E", "#C98A2E", "#C8202E"); r.Sign = "#C8202E"; r.Art = "Dihei"; return r; }
                case "czech": { var r = StyleOf("german", new[] { 2, 1, 5, 4 }[k % 4]); r.Sofa = Pick("#2F3A4E", "#7A3A2A", "#5B1E1E", "#4E6A5A"); r.Chair = Pick("#C8322E", "#C9A24A", "#8E6A3A", "#2F4A3A"); r.Rug = Pick("#3E5A7A", "#7A1F2B", "#7A1220", "#2F5D7A"); r.Sign = "#1F4E9A"; r.Art = "Na zdraví"; return r; }
                case "norwegian": { var r = StyleOf("german", new[] { 2, 7, 1, 5, 0, 6 }[k % 6]); r.Sofa = Pick("#5A6A72", "#E4E0D8", "#3E5A6E", "#8E1F2A", "#C9C2B4", "#2E4A3A"); r.Chair = Pick("#8E1F2A", "#1F3F6E", "#C98A4A", "#E8E2D4", "#5E7A6A", "#D9B25A"); r.Rug = Pick("#8E1F2A", "#C9CFD2", "#1F3F6E", "#D9D2C2", "#5A6A72", "#9A3226"); r.Sign = "#1F3F6E"; r.Art = "Koselig"; return r; }
                case "croatian": { var r = StyleOf("spanish", new[] { 4, 1, 0 }[k % 3]); r.Sofa = Pick("#F4F1E8", "#C8322E", "#4E6E52"); r.Chair = Pick("#4E6E52", "#E0702A", "#8E5A34"); r.Rug = Pick("#C8322E", "#E8E2D4", "#2B6FB4"); r.Sign = "#C8322E"; r.Art = "Libertas"; return r; }
                case "serbian": { var r = StyleOf(k % 3 == 1 ? "polish" : "austrian", new[] { 1, 2, 3 }[k % 3]); r.Sofa = Pick("#8E1F24", "#D9702A", "#F4F1E8"); r.Chair = Pick("#5A3A24", "#4E6E7A", "#A8283A"); r.Rug = Pick("#A8283A", "#C89A3A", "#1F2F5E"); r.Sign = "#A8283A"; r.Art = "Tišina"; return r; }
                case "romanian": { var r = StyleOf(k % 3 == 2 ? "cabin" : "austrian", new[] { 4, 5, 8 }[k % 3]); r.Sofa = Pick("#4E3A7A", "#D9AE4E", "#5A3A24"); r.Chair = Pick("#8E1F24", "#2E5E5A", "#A8382A"); r.Rug = Pick("#8E1F24", "#1F3F8E", "#A8283A"); r.Sign = "#1F3F8E"; r.Art = "Carpați"; return r; }
                case "turkish": { var r = StyleOf("austrian", new[] { 5, 4, 2 }[k % 3]); r.Sofa = Pick("#1F5E6E", "#8E1F2A", "#C8486A"); r.Chair = Pick("#C89A3A", "#D9AE4E", "#2E6E7A"); r.Rug = Pick("#8E1F2A", "#1F3A5E", "#A8283A"); r.Sign = "#C8202E"; r.Art = "Boğaziçi"; return r; }
                // The capitals nobody else has a country for: No runs through them in the order of EuroHome.All.
                case "capital": { var (way, no) = new[] { ("cabin", 1), ("austrian", 3), ("german", 1), ("german", 5), ("german", 6), ("austrian", 4), ("polish", 1) , ("spanish", 1), ("austrian", 2), ("german", 0), ("spanish", 4) }[k % 11]; var r = StyleOf(way, no); r.Sofa = Pick("#3E6E8E", "#8E1F2E", "#F2ECDE", "#2E3A4E", "#C8322E", "#4E6E52", "#D9B25A", "#7A3A2A"); r.Chair = Pick("#D9AE4E", "#2E5E5A", "#E0702A", "#C8A24A", "#8E979C", "#C8322E", "#5A3A24"); r.Rug = Pick("#1F3F8E", "#A8283A", "#D9C49A", "#3E5A4A", "#8E2A2E", "#22262C"); r.Sign = Pick("#0072CE", "#9E3039", "#006A44", "#00A3E0", "#C8322E", "#1F3F8E"); r.Art = Pick("Kodu", "Mājas", "Namai", "Doheem"); return r; }
                case "greek": { var r = StyleOf("spanish", new[] { 1, 4, 0 }[k % 3]); r.Sofa = Pick("#F4F1E8", "#2B6FB4", "#E9DEC6"); r.Chair = Pick("#1F5FA8", "#F2C230", "#8E5A34"); r.Rug = Pick("#8EB8D9", "#E8E2D4", "#D9A24A"); r.Sign = "#1F5FA8"; r.Art = "Σιγά σιγά"; return r; }
                case "icelandic": { var r = StyleOf("german", new[] { 2, 6, 1 }[k % 3]); r.Sofa = Pick("#8E979C", "#D9D3C4", "#5A4A3E"); r.Chair = Pick("#C8322E", "#F2C230", "#8EB4C8"); r.Rug = Pick("#E8E2D4", "#4A5258", "#D9C7A0"); r.Sign = "#02529C"; r.Art = "Þetta reddast"; return r; }
                case "finnish": { var r = StyleOf("german", new[] { 1, 6, 2 }[k % 3]); r.Sofa = Pick("#D9D3C4", "#3E5A6E", "#8E2F2A"); r.Chair = Pick("#C98A4A", "#F2C230", "#D9B98A"); r.Rug = Pick("#5A6A72", "#C9CFD2", "#8E1F2A"); r.Sign = "#0B3C8C"; r.Art = "Sisu"; return r; }
                case "portuguese": { var r = StyleOf("german", new[] { 6, 1, 5, 0, 2, 7 }[k % 6]); r.Sofa = Pick("#2E5E8E", "#F0E4CC", "#3E7A8E", "#8E2F2A", "#E4DCCB", "#6E1F2E"); r.Chair = Pick("#F2C230", "#2E6E4E", "#C8322E", "#C9A24A", "#2E5EA8", "#C98A4A"); r.Rug = Pick("#2E5EA8", "#8E1F24", "#D9C49A", "#1F4A3E", "#3E5A7A", "#6E1F2E"); r.Sign = "#2E6E4E"; r.Art = "Saudade"; return r; }
                case "spanish": { var r = StyleOf("german", new[] { 1, 6, 0, 2, 5 }[k % 5]); r.Sofa = Pick("#C9A24A", "#2E6E5A", "#F0E4CC", "#8E2F2A", "#E4DCCB", "#4E6A7A"); r.Chair = Pick("#2E7AC8", "#E8703A", "#2E6E8A", "#C9A24A", "#C8322E", "#8E4E9E"); r.Rug = Pick("#8E3A2A", "#2E5E8E", "#D9C49A", "#7A1F2B", "#3E5A4A", "#C98A3E"); r.Sign = "#C8202E"; r.Art = "Olé"; return r; }
                case "dubai": { var r = StyleOf("german", new[] { 5, 0, 2, 4 }[k % 4]); r.Sofa = Pick("#F0E8D8", "#E4DCCB", "#F4F1E8", "#8E1F2A"); r.Chair = Pick("#C8A24A", "#2E9AA0", "#C98A4A", "#C8A24A"); r.Rug = Pick("#7A1220", "#D8C9A8", "#2E6E7A", "#8E3A2A"); r.Sign = "#C8A24A"; r.Art = "Yalla"; return r; }
                case "newyork": { var r = StyleOf("german", new[] { 5, 0, 2 }[k % 3]); r.Sofa = Pick("#E4E0D8", "#6E3A2E", "#2F3A44", "#8A7A5E"); r.Chair = Pick("#C9A24A", "#1F4E9E", "#E0702A", "#2E5E4A"); r.Rug = Pick("#22262C", "#8E2A2E", "#C9BFAC", "#1F2F4E"); r.Sign = "#F2B21E"; r.Art = "Still up"; return r; }
                case "polish": { var r = StyleOf("german", new[] { 0, 5, 2, 6 }[k % 4]); r.Sofa = Pick("#2F4A5E", "#E4E0D8", "#6E3A2E", "#5E6E4E"); r.Chair = Pick("#D9902E", "#C8102E", "#C9A24A", "#2F5FA8"); r.Rug = Pick("#8E2A2E", "#22262C", "#C8322E", "#3E5A4A"); r.Sign = "#C8102E"; r.Art = "Na zdrowie"; return r; }
                case "hungarian": { var r = StyleOf("german", new[] { 3, 4, 1, 5 }[k % 4]); r.Sofa = Pick("#7A1F2B", "#3E5A4A", "#E4DCCB", "#4E3A5A"); r.Chair = Pick("#C9A24A", "#8E3A2A", "#C8202E", "#2F4A3A"); r.Rug = Pick("#8E1F24", "#5B2A1E", "#D8B48A", "#7A1220"); r.Sign = "#477050"; r.Art = "Egészségedre"; return r; }
                case "austrian": { var r = StyleOf("german", new[] { 1, 3, 4, 7 }[k % 4]); r.Sofa = Pick("#7A1F2B", "#4E6A4A", "#3E4E6E", "#4E6A5A"); r.Chair = Pick("#C9A24A", "#C98A2E", "#C8322E", "#2F4A3A"); r.Rug = Pick("#7A1F2B", "#3E5A3A", "#8E2F3A", "#2F5D7A"); r.Sign = "#6E1F24"; r.Art = "Servus"; return r; }
                case "german": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = k == 1 ? "planks" : k == 0 ? "concrete" : "planks", FloorHex = Pick("#9A9A96", "#A87C52", "#7E5A3C", "#6E4A30", "#C29A6A", "#A8743C", "#8E6A48", "#B58A58"), Wall = k == 0 || k == 2 ? "brick" : k >= 6 ? "boards" : "plaster", WallHex = Pick("#A85E44", "#E9E2CE", "#8E4E3C", "#DDE4E6", "#EFE6CC", "#E3E9E4", "#C9A070", "#B88A5A"), Dado = k == 1 || k == 3 || k == 5 ? "boards" : null, DadoHex = Pick("#23262B", "#F1EDE0", "#23262B", "#F4F2EA", "#6E4A2A", "#5E7A6A", "#8E6A48", "#8E6A48"), DadoH = 1.1f, Trim = k >= 6 ? "#8E6238" : "#F3EFE4", Frame = k == 0 || k == 2 ? "#1C1E22" : k >= 6 ? "#6E4A2A" : "#F2EEE2", Ceil = k == 1 || k == 3 || k == 4 ? "plaster" : "beams", CeilHex = Pick("#3A3D42", "#F6F2E6", "#4A3020", "#F4F3EE", "#F6F0E0", "#E9DFC8", "#8E6238", "#A87C4A"), H = k == 1 ? 4.2f : 3.8f, Lamp = "globe", Shop = false, View = "garden", Glow = "#FFE3B8", Light = "#FFDCAE", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3A24", "#2F4A3A", "#C8322E", "#EFE8D8", "#E8B93A", "#241A12", false, 1) },
                    Sofa = Pick("#3A3D42", "#2F4A3A", "#7A4A2C", "#24405E", "#7A1F2B", "#4E6A5A", "#8E2F2A", "#3E5A46"), Chair = Pick("#E8B93A", "#C8322E", "#C98A2E", "#E8E4DA", "#C9A24A", "#C9643A", "#2F4A3A", "#C8322E"), Bed = "#F3EFE4", Wood = Pick("#4A3424", "#6E4A2A", "#5A3A24", "#A87C52", "#4A2E1E", "#8E6238", "#A8743C", "#8E6238"), Rug = Pick("#23262B", "#8E3A2A", "#C9643A", "#2F5D7A", "#1F4E8C", "#5E7A5A", "#C8322E", "#2F4A3A"), Rug2 = Pick("#E8B93A", "#E9DFC6", "#23262B", "#E9E4D8", "#E8E4DA", "#E9DFC6", "#E9DFC6", "#C8322E"), Inner = "#EFE9DA", Trim = "#F3EFE4", Bath = "#F2F4F4", BathDark = Pick("#23262B", "#2F4A3A", "#3A3D42", "#24405E", "#1F4E8C", "#5E7A6A", "#6E8A7A", "#4E5A52"), Kitchen = Pick("#2B2F36", "#DCE4DE", "#23262B", "#E6EBEC", "#6E4A32", "#C9D2C4", "#A87C52", "#8E6238"), KitchenDark = "#D9CFB6", Sign = "#17261F", Art = k >= 6 ? "Griaß di" : "Zuhause"
                };
                case "japan": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = k % 2 == 0 ? "planks" : "weave", FloorHex = k % 2 == 0 ? "#4A3828" : "#C9BE8A", Wall = "plaster", WallHex = Pick("#E4E2DC", "#EFE6D0", "#E9DFC6", "#DDE0DE"), Dado = k % 2 == 0 ? null : "boards", DadoHex = "#6E4E34", DadoH = 0.9f, Trim = k % 2 == 0 ? "#2B2D31" : "#5A3C26", Frame = k % 2 == 0 ? "#1C1E22" : "#4A3020", Ceil = k % 2 == 0 ? "plaster" : "beams", CeilHex = k % 2 == 0 ? "#F4F3EF" : "#B08A5E", H = 3.6f, Lamp = "lantern", LampHex = "#2B2520", Shop = false, View = "garden", Glow = "#FFE7BE", Light = "#FFE0B0", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#5A3C26", "#3E5A46", "#B5322A", "#EFE8D6", "#C9A46A", "#2A1E16", false, 1) },
                    Sofa = Pick("#4A4E56", "#E4DCC6", "#5C6A5A"), Chair = "#B5322A", Bed = "#F4F0E4", Wood = "#5A3C26", Rug = "#2F3E5A", Rug2 = "#B5322A", Inner = "#EFE8D6", Trim = "#4A3020", Bath = "#D8CDB4", BathDark = "#4A4E50", Kitchen = "#D9D4C6", KitchenDark = "#3A3D42", Sign = "#2A1E16", Art = "ただいま"
                };
                case "cabin": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = "#7A5233", Wall = "timber", WallHex = Pick("#A9774C", "#9C6B42", "#B5855A", "#8E6240", "#A06F45", "#94663F"), Dado = null, Trim = "#5B3C26", Frame = "#3A281C", Ceil = "beams", CeilHex = "#C79B6E", H = 3.8f, Lamp = "lantern", LampHex = "#2B2520", Shop = false, View = "snow", Glow = "#FFD9A0", Light = "#FFCF94", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#6B4527", "#4A3526", "#9C3B2C", "#C9B79C", "#7A2F28", "#2A211B", false, 1) },
                    Sofa = Pick("#7A2F28", "#3F5A46", "#5C4634"), Chair = "#8A6B4A", Bed = "#9C3B2C", Wood = "#6B4527", Rug = "#8C3A2E", Rug2 = "#3F5A46", Inner = "#B98A5E", Trim = "#5B3C26", Bath = "#8F8A80", BathDark = "#6E6A62", Kitchen = "#A79C8A", KitchenDark = "#7F7565", Sign = "#5B3C26", Art = "Cabin sweet cabin"
                };
                case "italy": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "tile", FloorHex = "#B8693F", Wall = "stucco", WallHex = Pick("#EBCB92", "#EFD9B4", "#E6BE86", "#E8D2A8", "#DDB57A", "#F0DEC2"), Dado = "paint", DadoHex = Pick("#B5613A", "#7E8C5A", "#C08A3E"), DadoH = 0.5f, Trim = "#F3E6CC", Frame = "#4A5D3E", Ceil = "beams", CeilHex = "#F2E4C8", H = 3.8f, Lamp = "lantern", LampHex = "#2E2A24", Shop = false, View = "garden", Glow = "#FFE2B0", Light = "#FFD9A2", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#7A4A2A", "#5D6E48", "#B5432E", "#E9DCC3", "#C9A46A", "#2E241C", false, 1) },
                    Sofa = Pick("#E4D3B0", "#7E8C5A", "#B5613A"), Chair = "#5D6E48", Bed = "#F1E6D0", Wood = "#7A4A2A", Rug = "#A2452F", Rug2 = "#C9A46A", Inner = "#F0DDB8", Trim = "#F3E6CC", Bath = "#E9E2D2", BathDark = "#4F7F92", Kitchen = "#EFE6D2", KitchenDark = "#3E6E8C", Sign = "#A2452F", Art = "Dolce far niente"
                };
                case "west" when k > 0: return WestRooms(WestEstate.Home(k), front, right, left, back);
                case "west": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = "#A9835A", Wall = "plaster", WallHex = "#EFEBE2", Dado = null, DadoHex = "#EFEBE2", DadoH = 1.0f, Trim = "#2F2E2C", Frame = "#1F2123", Ceil = "beams", CeilHex = "#B9814F", H = 4.1f, Lamp = "globe", Shop = false, View = "sea", Glow = "#FFE9CC", Light = "#FFE3BE", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#8A5A36", "#2F2E2C", "#C9743A", "#E9DFCB", "#2F6F86") },
                    Sofa = "#D9CDB8", Chair = "#C9743A", Bed = "#F3EEE4", Wood = "#8A5A36", Rug = "#E6DCC8", Rug2 = "#2F6F86", Inner = "#F1ECE2", Trim = "#2F2E2C", Bath = "#D8D4CB", BathDark = "#5E6B6E", Kitchen = "#E4DFD4", KitchenDark = "#3A4144", Sign = "#C9743A", Art = "High tide"
                };
                case "sweden": return new ResStyle
                {
                    Look = new Town.RoomLook { Floor = "planks", FloorHex = "#D9C4A3", Wall = "plaster", WallHex = Pick("#F0F1EC", "#DFE7E6", "#EEE8DC", "#F2EFE6", "#DCE4EA", "#EFE9E0"), Dado = "boards", DadoHex = Pick("#C9D4D2", "#F4F2EA", "#B9C8CF"), DadoH = 1.05f, Trim = "#FBFAF5", Frame = "#F7F6F0", Ceil = k == 5 ? "beams" : "plaster", CeilHex = "#F8F7F1", H = 3.6f, Lamp = "globe", Shop = false, View = k == 5 ? "snow" : "garden", Glow = "#FFF0D6", Light = "#FFEBCB", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#C9A679", "#E9E6DC", "#2E5E8C", "#F3F0E8", "#8FA3AD", "#C9A679", false, 1) },
                    Sofa = Pick("#8FA3AD", "#D8D2C4", "#5F7C8A"), Chair = "#E0B040", Bed = "#F4F2EA", Wood = "#C9A679", Rug = "#DDE3E4", Rug2 = "#2E5E8C", Inner = "#F4F3EE", Trim = "#FBFAF5", Bath = "#F2F4F2", BathDark = "#A9B9BD", Kitchen = "#EDEFEA", KitchenDark = "#B9C3C2", Sign = "#2E5E8C", Art = "Borta bra men hemma bäst"
                };
            }
            return new ResStyle
            {
                Look = new Town.RoomLook { Floor = "planks", FloorHex = "#CBB08A", Wall = "plaster", WallHex = Pick("#F4F1E9", "#E3EFEE", "#F6EBDD", "#EAF0F2", "#F3E9DA"), Dado = k % 2 == 1 ? "boards" : null, DadoHex = "#F7F5EE", DadoH = 1.0f, Trim = "#FBFAF4", Frame = "#22282C", Ceil = k % 2 == 0 ? "plaster" : "beams", CeilHex = "#FAF8F1", H = 3.9f, Lamp = "globe", Shop = false, View = "sea", Glow = "#FFF1DA", Light = "#FFEED2", FrontAt = front, RightAt = right, LeftAt = left, BackAt = back, Decor = Furnish("#B58E62", "#F0EDE4", "#1F8FB2", "#F4F1E8", "#7FA9B5", "#B8924A", false, 1) },
                Sofa = Pick("#F0EBDF", "#6FA3B5", "#D9C7A8"), Chair = "#1F8FB2", Bed = "#F6F3EA", Wood = "#B58E62", Rug = "#DCE8E6", Rug2 = "#E8B98C", Inner = "#F7F4EC", Trim = "#FBFAF4", Bath = "#E8F1F0", BathDark = "#6FB0B8", Kitchen = "#F2F1EB", KitchenDark = "#A9CBCF", Sign = "#1F8FB2", Art = "Salt in the air"
            };
        }

        /// Each city out west lives its own way: glass and walnut, white stucco and tile, brass and velvet, clay and cactus, a ranch, a lodge.
        static ResStyle WestRooms(WestEstate.House h, float[] front, float[] right, float[] left, float[] back)
        {
            Town.RoomLook Look(string floor, string floorHex, string wall, string wallHex, string dado, string dadoHex, string trim, string frame, string ceil, string ceilHex, float high, string lamp, string view, string light, System.Action<Town.RoomLook> also, Town.RoomLook l = null)
            { l = new Town.RoomLook { Floor = floor, FloorHex = floorHex, Wall = wall, WallHex = wallHex, Dado = dado, DadoHex = dadoHex, DadoH = 1.0f, Trim = trim, Frame = frame, Ceil = ceil, CeilHex = ceilHex, H = high, Lamp = lamp, LampHex = "#2B2824", Shop = false, View = view, Glow = "#FFE9CC", Light = light, FrontAt = front, RightAt = right, LeftAt = left, BackAt = back }; also(l); return l; }
            switch (h.Look)
            {
                case "spanish": return new ResStyle { Look = Look("tile", "#B5623C", "stucco", "#F4EAD6", "paint", h.K == 17 ? "#A8432F" : "#2F6E8C", "#EADCC0", "#4A3222", "beams", "#8A5A36", 4.0f, "lantern", "garden", "#FFDDAE", l => l.Decor = Furnish("#6B4228", "#3E2C20", "#2F6E8C", "#F0E4CC", "#C8643A", "#2E241C")), Sofa = h.K == 17 ? "#3E6E5A" : "#E9DCC2", Chair = "#C8643A", Bed = "#F4ECDC", Wood = "#6B4228", Rug = "#A8432F", Rug2 = "#2F6E8C", Inner = "#F6EEDD", Trim = "#EADCC0", Bath = "#F0E8D6", BathDark = "#2F6E8C", Kitchen = "#F1E7D2", KitchenDark = "#3E7F92", Sign = "#C8643A", Art = h.K == 17 ? "Jacaranda season, Glendale" : "Casa Albright" };
                case "glam": return new ResStyle { Look = Look("marble", "#ECE7DD", "plaster", h.K == 5 ? "#E6E2DA" : "#F3EDE2", null, "#F3EDE2", "#C8B27A", "#1D1E21", "plaster", "#FBF8F1", 4.2f, "globe", "garden", "#FFEBCB", l => l.Decor = Furnish(h.K == 5 ? "#4A3526" : "#2A2624", "#C8B27A", h.K == 5 ? "#6E3B4A" : "#1F5A4C", "#F2EBDD", "#C8B27A", "#1D1E21")), Sofa = h.K == 5 ? "#6E3B4A" : h.K == 19 ? "#2F4F7A" : "#1F5A4C", Chair = "#D9B8A4", Bed = "#F6F1E8", Wood = h.K == 5 ? "#4A3526" : "#2A2624", Rug = "#E9E0D0", Rug2 = "#C8B27A", Inner = "#F7F2E8", Trim = "#C8B27A", Bath = "#F2EEE6", BathDark = "#2B2C30", Kitchen = "#F0EBE1", KitchenDark = "#26282C", Sign = "#C8B27A", Art = h.K == 19 ? "City lights from the foothills" : h.K == 5 ? "Stone Canyon, 9 PM" : "Good evening, darling" };
                case "beach": return new ResStyle { Look = Look("planks", "#D3BE9C", "boards", "#F6F5EF", null, "#F6F5EF", "#FBFAF4", "#5E7F8C", "beams", "#F1EEE4", 4.1f, "globe", "sea", "#FFF0D8", l => l.Decor = Furnish("#C2A072", "#F0EDE4", "#2C7F9E", "#F7F4EB", "#E0A85E", "#B8924A")), Sofa = "#F2EEE4", Chair = "#2C7F9E", Bed = "#F8F6EE", Wood = "#C2A072", Rug = "#D6E4E4", Rug2 = "#E0A85E", Inner = "#F8F6EF", Trim = "#FBFAF4", Bath = "#E6F1F1", BathDark = "#5FA6B4", Kitchen = "#F4F3EC", KitchenDark = "#8FBCC4", Sign = "#2C7F9E", Art = "Low tide, Carbon Beach" };
                case "cottage": return new ResStyle { Look = Look("planks", "#A47B50", "paper", h.K == 16 ? "#F0DDB8" : "#D9E0CE", "boards", "#F4F1E6", "#F6F3E9", "#40604F", "beams", "#F2EDDF", 3.7f, "lantern", "garden", "#FFE6BE", l => l.Decor = Furnish("#8A5F3A", "#40604F", "#C9764E", "#EFE8D6", "#E0B85A", "#3A2C20", false, 1)), Sofa = h.K == 16 ? "#4F7F8C" : "#C9764E", Chair = h.K == 16 ? "#C8452F" : "#40604F", Bed = "#F1EAD9", Wood = "#8A5F3A", Rug = "#C98F5E", Rug2 = "#40604F", Inner = "#EEF0E4", Trim = "#F6F3E9", Bath = "#EDF1E8", BathDark = "#7FA08A", Kitchen = "#F3EFE2", KitchenDark = "#6E927C", Sign = "#40604F", Art = h.K == 16 ? "Ink and paint, 1937" : "City of stars" };
                case "desert": return new ResStyle { Look = Look(h.K == 8 ? "planks" : "concrete", h.K == 8 ? "#B08558" : "#B9A98F", "stucco", h.K == 8 ? "#F0E2C6" : "#E9D5B6", null, "#E9D5B6", "#6B4C34", "#3A2C22", "beams", "#A9774C", 3.8f, "globe", "garden", "#FFDDB0", l => l.Decor = Furnish("#9A683C", "#3E3A34", h.K == 8 ? "#E0762B" : "#4F7F78", "#EFE0C4", "#C9572F", "#2E2A24")), Sofa = h.K == 8 ? "#6F8F8A" : "#C9A77A", Chair = h.K == 8 ? "#E0762B" : "#C9572F", Bed = "#F2E6CF", Wood = "#9A683C", Rug = "#C9572F", Rug2 = h.K == 8 ? "#E0A22B" : "#4F7F78", Inner = "#F3E7CF", Trim = "#6B4C34", Bath = "#E9DCC4", BathDark = "#B5673F", Kitchen = "#EADDC2", KitchenDark = "#4F7F78", Sign = "#C9572F", Art = h.K == 8 ? "Poppy season" : "Mach one, 7 AM" };
                case "ranch": return new ResStyle { Look = Look("planks", h.K == 10 ? "#B9966A" : "#8A6040", h.K == 10 ? "boards" : "plaster", h.K == 10 ? "#F5F3EC" : h.K == 11 ? "#DDE3DC" : h.K == 15 ? "#E3EBDD" : "#EEE2CB", h.K == 10 ? null : "boards", h.K == 11 ? "#F4F2EA" : "#B08A5E", h.K == 9 ? "#6B4630" : "#F6F4EC", "#1F2123", "beams", "#A67A4E", 4.0f, "lantern", "garden", "#FFE0B4", l => l.Decor = Furnish("#7A4E30", "#26282B", "#8A2E22", "#EFE6D2", "#2F4F7A", "#1F2123", false, 1)), Sofa = h.K == 10 ? "#D9D3C4" : h.K == 11 ? "#3E5C7A" : h.K == 15 ? "#3F7A6E" : "#7A4A2E", Chair = "#8A2E22", Bed = "#F2EBDB", Wood = "#7A4E30", Rug = "#8A2E22", Rug2 = "#2F4F7A", Inner = "#F2ECDD", Trim = h.K == 9 ? "#6B4630" : "#F6F4EC", Bath = "#EEE9DC", BathDark = "#6E7F86", Kitchen = "#F0EBDD", KitchenDark = "#33424E", Sign = "#8A2E22", Art = h.K == 15 ? "Van Nuys Boulevard, Wednesday night" : h.K == 18 ? "Dust on Foothill" : h.K == 9 ? "Cowtown" : h.K == 11 ? "Swiss Avenue, 1911" : "Big sky, small town" };
                case "lodge": return new ResStyle { Look = Look("planks", "#7A5233", "timber", h.K == 13 ? "#8E6240" : "#A9774C", null, "#8E6240", "#4A3020", "#2E2019", "beams", "#B9875A", 4.3f, "lantern", "snow", "#FFCF94", l => l.Decor = Furnish("#6B4527", "#3A2A20", h.K == 13 ? "#2F4F3E" : "#9C3B2C", "#CDBEA4", "#C98A3A", "#2A211B", false, 1)), Sofa = h.K == 13 ? "#5C4634" : "#3F5A46", Chair = h.K == 13 ? "#9C3B2C" : "#C98A3A", Bed = h.K == 13 ? "#2F4F3E" : "#9C3B2C", Wood = "#6B4527", Rug = h.K == 13 ? "#2F4F3E" : "#8C3A2E", Rug2 = "#C98A3A", Inner = "#B98A5E", Trim = "#4A3020", Bath = "#8F8A80", BathDark = "#5E6A6C", Kitchen = "#A79C8A", KitchenDark = "#5E5A50", Sign = "#4A3020", Art = h.K == 13 ? "Ten Mile Range" : "Champagne powder" };
            }
            return new ResStyle { Look = Look("concrete", "#C4BEB2", "plaster", "#F3F0E8", null, "#F3F0E8", "#26282B", "#17181A", "beams", "#B07A48", 4.2f, "globe", h.K == 1 ? "sea" : "garden", "#FFEBCB", l => l.Decor = Furnish("#7A4E30", "#26282B", "#D0642E", "#EFEAE0", "#2F6F86", "#17181A")), Sofa = h.K == 14 ? "#8A6A2E" : "#3E4A50", Chair = h.K == 14 ? "#2F6F86" : "#D0642E", Bed = "#F4F1E9", Wood = "#7A4E30", Rug = "#E2DBCB", Rug2 = "#2F6F86", Inner = "#F5F2EA", Trim = "#26282B", Bath = "#E4E2DB", BathDark = "#3F4C50", Kitchen = "#ECE8DE", KitchenDark = "#2B3236", Sign = "#D0642E", Art = h.K == 14 ? "The Valley at night" : "Six blocks to the sea" };
        }

        IEnumerator ResidenceSteps()
        {
            if (NextHome != null) { (resKind, resNo) = EuroHome.StyleOf(NextHome); }
            string name = NextHome != null ? NextHome.Name : "Home"; var st = StyleOf(resKind, resNo); resLook = st.Look;
            Shell("wood", st.Look.FloorHex, st.Look.FloorHex, st.Look.WallHex, st.Look.Trim, null, st.Sign, 0.8f, false);
            Exit.Title = "Front door"; EntryYaw = 60;
            yield return null;
            var wood = Shapes.Hex(st.Wood);
            Look.Ground(root, new Rect(O.x + 7, O.z + 7, 4, 5), 0.004f, Look.Tile(st.Bath, st.BathDark, 2.2f), "Bath tile");
            Look.Ground(root, new Rect(O.x + 8.2f, O.z + 3.4f, 6.4f, 3.6f), 0.004f, Look.Tile(st.Kitchen, st.KitchenDark, 1.4f), "Kitchen tile");
            Look.Ground(root, new Rect(O.x + 18, O.z + 7, 8, 5), 0.004f, Shapes.Mat(Shapes.Hex("#3A3F46"), 0.25f), "Gym floor");
            yield return null;
            WallX(7, 0, 26, 5, 8, 13, 20); WallZ(7, 7, 12); WallZ(11, 7, 12); WallZ(18, 7, 12);
            HouseWalls(7, resKind == "cabin" || st.Look.Wall == "timber" ? Surf.Get("timber", st.Inner, 1) : Look.Paint(st.Inner), Look.Paint(st.Trim), new[] { (0f, 5f), (6f, 8f), (9f, 13f), (14f, 20f), (21f, 26f) }, new[] { 7f, 11f, 18f });
            yield return null;

            // ----- Living room -----
            Rug(V(4.5f, 0.012f, 3.3f), V(4.2f, 0.01f, 3.0f), st.Rug);
            var couch = Put(new[] { "loungeSofaLong" }, V(4.5f, 0, 1.3f), 0, V(2.8f, 1.0f, 0.95f)); Tint(couch, Shapes.Hex(st.Sofa));
            var tSofa = MakeThing(couch, "sofa", "Sofa", V(4.5f, 0, 2.3f), 180); tSofa.Seat = P(4.5f, 0, 1.38f); tSofa.SeatYaw = 0; tSofa.SeatHeight = 0.45f;
            yield return null;
            Put(new[] { resKind == "beach" ? "tableCoffeeGlass" : "tableCoffee" }, V(4.5f, 0, 3.1f), 0, V(1.4f, 0.45f, 0.7f));
            var tv = Put(new[] { "cabinetTelevisionDoors", "cabinetTelevision" }, V(4.5f, 0, 6.5f), 180, V(2.2f, 0.55f, 0.5f));
            Put(new[] { "televisionModern" }, V(4.5f, 0.55f, 6.5f), 180, V(1.9f, 1.15f, 0.3f), false);
            var tTv = MakeThing(tv, "tv", "TV", V(4.5f, 0, 2.3f), 0); tTv.Seat = tSofa.Seat; tTv.SeatYaw = 0; tTv.SeatHeight = 0.45f;
            yield return null;
            var chair = Put(new[] { "loungeDesignChair", "loungeChair" }, V(7.2f, 0, 3.4f), 270, V(0.95f, 0.9f, 0.95f)); Tint(chair, Shapes.Hex(st.Chair));
            var tChair = MakeThing(chair, "armchair", "Armchair", V(6.3f, 0, 3.4f), 90); tChair.Seat = P(7.2f, 0, 3.4f); tChair.SeatYaw = 270; tChair.SeatHeight = 0.42f;
            var spk = Put(new[] { "speaker" }, V(6.6f, 0, 6.5f), 180, V(0.45f, 1.1f, 0.4f)); MakeThing(spk, "radio", "Sound system", V(6.6f, 0, 5.6f), 0)
                .Add(new Act { Name = "Throw a house party · $120", Minutes = 120, Cost = 120, Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 26f), (Need.Energy, -4f) }, Trains = Skill.Charisma, Xp = 45, Anim = "victory", Line = "Everybody's here!", Done = "They'll talk about that one all year." });
            Put(new[] { "lampRoundFloor" }, V(1.0f, 0, 6.4f), 0, V(0.4f, 1.6f, 0.4f)); foreach (var x in new[] { 0.7f, 7.7f }) Put(new[] { "pottedPlant" }, V(x, 0, 0.7f), 0, V(0.7f, 1.5f, 0.7f));
            yield return null;

            // ----- Kitchen and the island -----
            var fridge = Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(9.4f, 0, 6.5f), 180, V(0.9f, 2.0f, 0.75f)); MakeThing(fridge, "fridge", "Fridge", V(9.4f, 0, 5.4f), 0);
            var stove = Put(new[] { "kitchenStoveElectric", "kitchenStove" }, V(10.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f)); MakeThing(stove, "stove", "Stove", V(10.4f, 0, 5.5f), 0);
            Put(new[] { "hoodModern" }, V(10.4f, 1.75f, 6.66f), 180, V(0.95f, 0.75f, 0.5f), false);
            yield return null;
            var sink = Put(new[] { "kitchenSink" }, V(11.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f)); MakeThing(sink, "sink", "Sink", V(11.4f, 0, 5.5f), 0);
            Put(new[] { "kitchenCabinetDrawer" }, V(12.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f)); var machine = Put(new[] { "kitchenCoffeeMachine" }, V(12.3f, 0.95f, 6.6f), 180, V(0.4f, 0.45f, 0.35f), false); MakeThing(machine, "coffee", "Coffee machine", V(12.4f, 0, 5.5f), 0);
            yield return null;
            foreach (var x in new[] { 10.1f, 11.1f, 12.1f }) { Put(new[] { "kitchenBar" }, V(x, 0, 3.8f), 180, V(1.0f, 1.0f, 0.7f)); Put(new[] { "stoolBarSquare", "stoolBar" }, V(x, 0, 2.9f), 0, V(0.45f, 0.8f, 0.45f)); }
            Put(new[] { "chopBoard" }, V(11.6f, 1.0f, 3.8f), 180, V(0.5f, 0.08f, 0.34f), false); Put(new[] { "plateStack" }, V(10.0f, 1.0f, 3.85f), 0, V(0.25f, 0.14f, 0.25f), false);
            yield return null;

            // ----- Dining -----
            var table = Put(new[] { resKind == "beach" ? "tableGlass" : "table" }, V(16.6f, 0, 3.7f), 0, V(2.0f, 0.75f, 1.0f));
            foreach (var (x, z, y) in new[] { (16.1f, 2.85f, 0f), (17.1f, 2.85f, 0f), (16.1f, 4.55f, 180f), (17.1f, 4.55f, 180f) }) Put(new[] { "chairModernCushion", "chairCushion" }, V(x, 0, z), y, V(0.5f, 0.9f, 0.5f));
            var tTable = MakeThing(table, "table", "Dining table", V(16.1f, 0, 1.9f), 0); tTable.Seat = P(16.1f, 0, 2.85f); tTable.SeatYaw = 0; tTable.SeatHeight = 0.46f;
            Put(new[] { "bouquet" }, V(16.6f, 0.75f, 3.7f), 0, V(0.35f, 0.45f, 0.35f), false); Put(new[] { "chandelier" }, V(16.6f, st.Look.H - 1.25f, 3.7f), 0, V(1.1f, 1.2f, 1.1f), false);
            yield return null;

            // ----- The den: a fire, two chairs and a guitar -----
            Rug(V(22.6f, 0.012f, 3.0f), V(4.0f, 0.01f, 2.8f), st.Rug2);
            var fire = Put(new[] { "fireplace" }, V(25.66f, 0, 3.0f), 270, V(2.2f, st.Look.H - 0.1f, 0.62f)); var tFire = MakeThing(fire, "fireplace", "Fireplace", V(24.2f, 0, 3.0f), 90);
            tFire.Add(new Act { Name = "Light the fire", Minutes = 20, Main = Need.Fun, Gain = 34, Also = new[] { (Need.Energy, 4f) }, Anim = "pickup", Line = "There we go.", Done = "Crackling and warm." });
            tFire.Add(new Act { Name = "Roast marshmallows", Minutes = 20, Main = Need.Hunger, Gain = 40, Also = new[] { (Need.Fun, 25f) }, Anim = "pickup", Line = "Golden, not burnt." });
            var glow = new GameObject("Fire light").AddComponent<Light>(); glow.transform.SetParent(root, false); glow.transform.position = P(24.6f, 0.8f, 3.0f); glow.type = LightType.Point; glow.range = 6; glow.intensity = 1.5f; glow.color = Shapes.Hex("#FFA552"); glow.shadows = LightShadows.None;
            yield return null;
            foreach (var (z, y) in new[] { (1.5f, 45f), (4.5f, 135f) }) { var c = Put(new[] { "loungeChairRelax", "loungeChair" }, V(22.0f, 0, z), y, V(0.95f, 0.95f, 0.95f)); Tint(c, Shapes.Hex(st.Sofa)); }
            var gs = Group("Guitar spot", V(19.0f, 0, 6.6f));
            Put(new[] { "acoustic" }, V(19.0f, 0, 6.62f), 180, V(0.5f, 1.1f, 0.35f), false);
            MakeThing(gs, "guitar", "Guitar", V(19.0f, 0, 5.6f), 0).Add(new Act { Name = "Play by the fire", Minutes = 40, Main = Need.Fun, Gain = 38, Trains = Skill.Creativity, Xp = 45, Anim = "idle", Line = "This one goes out to Mochi." });
            Put(new[] { resKind == "cabin" ? "trophyFish" : "pottedPlant" }, resKind == "cabin" ? V(23.6f, 1.7f, 6.9f) : V(24.6f, 0, 0.8f), resKind == "cabin" ? 180 : 0, resKind == "cabin" ? V(0.9f, 0.5f, 0.12f) : V(0.8f, 1.7f, 0.8f), resKind != "cabin");
            yield return null;

            // ----- Bedroom -----
            Rug(V(3.5f, 0.012f, 8.6f), V(3.2f, 0.01f, 1.7f), st.Rug);
            var bed = Put(new[] { "bedDouble" }, V(3.5f, 0, 10.8f), 180, V(2.0f, 1.1f, 2.3f)); Tint(bed, Shapes.Hex(st.Bed), wood);
            var tBed = MakeThing(bed, "bed", "King bed", V(4.85f, 0, 10.1f), 270); tBed.Seat = P(3.5f, 0.6f, 10.1f); tBed.SeatYaw = 180;
            yield return null;
            foreach (var x in new[] { 1.9f, 5.1f }) { Put(new[] { "sideTableDrawers", "sideTable" }, V(x, 0, 11.55f), 180, V(0.5f, 0.55f, 0.45f)); Put(new[] { "lampRoundTable" }, V(x, 0.55f, 11.55f), 0, V(0.3f, 0.45f, 0.3f), false); }
            var dresser = Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, V(0.45f, 0, 8.6f), 90, V(1.0f, 1.0f, 0.5f)); MakeThing(dresser, "dresser", "Dresser", V(1.4f, 0, 8.6f), 270); Put(new[] { "bathroomMirror" }, V(0.1f, 1.45f, 8.6f), 90, V(0.7f, 0.85f, 0.06f), false);
            Put(new[] { "bookcaseClosedDoors", "bookcaseClosedWide" }, V(6.68f, 0, 10.2f), 270, V(1.6f, 2.0f, 0.5f)); Town.Sign(P(3.5f, 2.35f, 11.9f), 180, st.Art, st.Sign, 2.6f, 0.36f, root);
            yield return null;

            // ----- Bath: a tub and a glass shower -----
            var tub = Put(new[] { "bathtub" }, V(9.0f, 0, 11.4f), 180, V(1.8f, 0.6f, 0.85f)); var tTub = MakeThing(tub, "tub", "Bathtub", V(9.0f, 0, 10.3f), 0); tTub.Seat = P(9.0f, 0, 11.35f); tTub.SeatYaw = 180; tTub.SeatHeight = 0.2f;
            tTub.Add(new Act { Name = "Take a bubble bath", Minutes = 40, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 14f), (Need.Energy, 6f) }, Pose = Pose.Sit, Line = "So. Many. Bubbles.", Done = "Fresh and relaxed." });
            var toilet = Put(new[] { "toiletSquare", "toilet" }, V(10.55f, 0, 8.0f), 270, V(0.5f, 0.85f, 0.7f)); var tToilet = MakeThing(toilet, "toilet", "Toilet", V(9.8f, 0, 8.0f), 90); tToilet.Seat = P(10.5f, 0, 8.0f); tToilet.SeatYaw = 270; tToilet.SeatHeight = 0.42f;
            yield return null;
            var bsink = Put(new[] { "bathroomSinkSquare", "bathroomSink" }, V(7.4f, 0, 9.3f), 90, V(0.7f, 0.95f, 0.5f)); Put(new[] { "bathroomMirror" }, V(7.1f, 1.3f, 9.3f), 90, V(0.6f, 0.75f, 0.06f), false); MakeThing(bsink, "bsink", "Sink and mirror", V(8.15f, 0, 9.3f), 270);
            Put(new[] { "plantSmall2" }, V(10.6f, 0, 10.0f), 0, V(0.35f, 0.5f, 0.35f));
            yield return null;

            // ----- Studio: the computer, an easel, Mochi's corner -----
            var desk = Put(new[] { "desk" }, V(16.4f, 0, 11.5f), 180, V(1.7f, 0.75f, 0.7f)); Put(new[] { "computerScreen" }, V(16.4f, 0.75f, 11.65f), 180, V(0.6f, 0.45f, 0.15f), false); Put(new[] { "computerKeyboard" }, V(16.35f, 0.75f, 11.35f), 180, V(0.42f, 0.04f, 0.16f), false); Put(new[] { "chairDesk" }, V(16.4f, 0, 10.75f), 0, V(0.55f, 1.0f, 0.55f), false);
            var tDesk = MakeThing(desk, "computer", "Computer", V(16.4f, 0, 10.0f), 0); tDesk.Seat = P(16.4f, 0, 10.75f); tDesk.SeatYaw = 0; tDesk.SeatHeight = 0.48f;
            yield return null;
            Put(new[] { "easel" }, V(17.2f, 0, 8.2f), 270, V(0.95f, 1.85f, 0.8f), false); Block(V(17.2f, 0, 8.2f), 0, V(0.8f, 1, 0.8f)); var es = Group("Easel spot", V(17.2f, 0, 8.2f)); var tEasel = MakeThing(es, "easel", "Easel", V(16.0f, 0, 8.2f), 90);
            tEasel.Add(new Act { Name = "Paint the view", Minutes = 90, Main = Need.Fun, Gain = 22, Trains = Skill.Creativity, Xp = 60, Anim = "pickup", Prop = "brush", Line = "A little more light, right there." });
            tEasel.Add(new Act { Name = "Sketch", Minutes = 30, Main = Need.Fun, Gain = 18, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Line = "Quick lines, no thinking." });
            Town.Fit.Look.Accent = st.Sign; Put(new[] { "petBed" }, V(12.1f, 0, 11.1f), 180, V(1.3f, 0.3f, 1.0f), false); Block(V(12.1f, 0, 11.1f), 0, V(1.3f, 0.3f, 1.0f)); Put(new[] { "bowls" }, V(13.4f, 0, 11.6f), 180, V(0.72f, 0.16f, 0.36f), false); Put(new[] { "toyBasket" }, V(11.6f, 0, 7.6f), 180, V(0.5f, 0.45f, 0.5f), false);
            var ds = Group("Dog bed", V(12.1f, 0, 11.1f)); MakeThing(ds, "dogbed", "Mochi's bed", V(12.1f, 0, 9.9f), 0).Add(new Act { Name = "Cuddle with Mochi", Minutes = 30, Main = Need.Social, Gain = 80, Also = new[] { (Need.Fun, 20f) }, Anim = "pickup", Line = "Who's the best girl?", Blocked = s => Life.MochiAway ? "Mochi isn't here" : null, OnDone = l => l.PetMochiHere() });
            Rug(V(13.6f, 0.012f, 9.2f), V(2.6f, 0.01f, 1.8f), st.Rug2);
            yield return null;

            // ----- Gym -----
            Put(new[] { "treadmill" }, V(24.4f, 0, 10.6f), 180, V(0.9f, 1.45f, 1.9f)); var tm = Group("Treadmill spot", V(24.4f, 0, 10.6f)); var tTm = MakeThing(tm, "treadmill", "Treadmill", V(24.4f, 0, 9.0f), 0);
            tTm.Add(new Act { Name = "Run on the treadmill", Minutes = 40, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -10f), (Need.Hygiene, -14f) }, Trains = Skill.Fitness, Xp = 85, Anim = "run", Line = "One more mile." });
            Put(new[] { "benchPress" }, V(21.6f, 0, 10.6f), 180, V(1.5f, 1.3f, 1.9f)); var bp = Group("Bench spot", V(21.6f, 0, 10.6f)); MakeThing(bp, "weights", "Weights", V(21.6f, 0, 9.0f), 0).Add(new Act { Name = "Lift weights", Minutes = 40, Main = Need.Fun, Gain = 8, Also = new[] { (Need.Energy, -10f), (Need.Hygiene, -12f) }, Trains = Skill.Fitness, Xp = 90, Anim = "punch", Line = "Last rep. Okay, last one." });
            yield return null;
            Put(new[] { "dumbbells" }, V(18.6f, 0, 11.5f), 180, V(1.1f, 0.8f, 0.45f)); Put(new[] { "punchBag" }, V(18.8f, 0, 9.0f), 180, V(0.42f, st.Look.H - 0.1f, 0.42f), false); Block(V(18.8f, 0, 9.0f), 0, V(0.5f, 1, 0.5f));
            var pb = Group("Bag spot", V(18.8f, 0, 9.0f)); MakeThing(pb, "bag", "Punching bag", V(19.8f, 0, 9.0f), 270).Add(new Act { Name = "Hit the bag", Minutes = 30, Main = Need.Fun, Gain = 24, Also = new[] { (Need.Energy, -9f), (Need.Hygiene, -12f) }, Trains = Skill.Fitness, Xp = 75, Anim = "punch", Line = "Left, left, right." });
            Put(new[] { "yogaMat" }, V(22.6f, 0, 7.9f), 90, V(0.8f, 0, 1.8f), false); var ym = Group("Mat spot", V(22.6f, 0, 7.9f)); MakeThing(ym, "mat", "Workout mat", V(22.6f, 0, 7.9f), 0); Put(new[] { "mirrorWall" }, V(18.08f, 0.4f, 10.4f), 90, V(1.8f, 1.9f, 0.03f), false);
            yield return null;
            Exit.Title = name;
        }
        Town.RoomLook resLook;

        // ---------- Stairs and bookcase, for every home you walk into ----------

        /// Two pockets of letters, a row of key hooks and a brass plate, on the wall or on a slim console. Its back is at z 0.
        public static void MailRack(Transform parent, Vector3 at, float yaw, bool console)
        {
            var k = new Kit(); var oak = Surf.Get("timber", "#9A7048"); var brass = Shapes.Mat(Shapes.Hex("#B8935A"), 0.85f);
            string[] paper = { "#F6F1E4", "#DCE8F2", "#F2D9C6", "#FFFFFF", "#E4EBD8" };
            k.Box(oak, V(0, 1.4f, -0.012f), V(0.5f, 0.62f, 0.024f));
            foreach (float y in new[] { 1.26f, 1.5f })
            {
                k.Box(oak, V(0, y - 0.09f, -0.06f), V(0.46f, 0.016f, 0.1f)); k.Box(oak, V(0, y - 0.03f, -0.108f), V(0.46f, 0.13f, 0.014f)); foreach (int e in new[] { -1, 1 }) k.Box(oak, V(e * 0.223f, y - 0.03f, -0.06f), V(0.014f, 0.13f, 0.1f));
                for (int i = 0; i < 5; i++) k.Box(Shapes.Mat(Shapes.Hex(paper[(i + (y > 1.4f ? 2 : 0)) % 5]), 0.2f), V(-0.08f + i * 0.037f, y + 0.005f + i % 3 * 0.018f, -0.032f - i * 0.014f), V(0.22f, 0.15f, 0.003f), i * 2 - 4);
            }
            k.Box(brass, V(0, 1.47f, -0.117f), V(0.1f, 0.035f, 0.004f));
            for (int i = 0; i < 4; i++) { float x = -0.165f + i * 0.11f; k.Tube(brass, V(x, 1.125f, -0.024f), V(x, 1.115f, -0.055f), 0.006f, 8); k.Tube(brass, V(x, 1.115f, -0.055f), V(x, 1.135f, -0.06f), 0.006f, 8); if (i % 2 == 0) { k.Cyl(brass, V(x, 1.06f, -0.055f), 0.018f, 0.006f, 14); k.Box(brass, V(x, 1.03f, -0.052f), V(0.007f, 0.06f, 0.004f)); } }
            if (console)
            {
                k.Box(oak, V(0, 0.84f, -0.16f), V(0.72f, 0.04f, 0.32f)); k.Box(oak, V(0, 0.75f, -0.16f), V(0.66f, 0.14f, 0.28f)); k.Cyl(brass, V(0, 0.735f, -0.315f), 0.014f, 0.03f, 12);
                foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -0.04f, -0.28f }) k.Box(oak, V(e * 0.31f, 0.34f, z), V(0.04f, 0.68f, 0.04f)); k.Box(oak, V(e * 0.2f, 0.985f, -0.012f), V(0.04f, 0.25f, 0.024f)); }
                k.Box(oak, V(0, 0.18f, -0.16f), V(0.62f, 0.025f, 0.26f));
            }
            k.Build(parent, "Mail rack", true, true).transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        }

        /// Which home this room is, in the words of LifeHomes.cs. Null when it's somewhere else.
        string HomeKey => Id == "villa" || Id == "cottage" ? Id : Id == "residence" ? resKind + resNo : null;
        public HomeLift Elevator { get; private set; }

        /// The door to the basement stairs and the bookcase with the red book, where each home has room for them.
        public void HomeStairs(string kind)
        {
            bool tower = kind == "tower"; var room = tower && FloorRoot != null ? FloorRoot : root; Vector3 door = tower ? V(10.4f, 0, 17.16f) : V(W, 0, 5.9f), book = tower ? V(11.68f, 0, 16.5f) : V(13.4f, 0, 0.27f);
            var keep = Town.Fit.Look; if (resLook != null) Town.Fit.Look = resLook.Decor;
            if (tower)
            {
                var k = new Kit(); var wall = Look.Paint("#E9E4DA"); k.Box(wall, V(10.45f, 1.5f, 17.32f), V(1.9f, 3.0f, 0.3f), 0, 0.5f, true, true); k.Box(wall, V(11.34f, 1.5f, 16.55f), V(0.14f, 3.0f, 1.8f), 0, 0.5f, true, true); k.Build(room, "Stair wall", true, true).transform.position = O;
            }
            var d = new GameObject("Basement door"); d.transform.SetParent(room, false); d.transform.position = O + door;
            if (!tower && Basement.For(HomeKey) != null) { Elevator = HomeLift.Build(d.transform); if (Skin != null) Skin.Lift = true; }
            else Town.Fit.Door(d.transform, Vector3.zero, tower ? 0 : 90, resKind == "cabin" ? "#5B3C26" : kind == "italy" ? "#4A5D3E" : "#3A3F4C", false, "GARAGE", "#3A3F4C");
            var t = MakeThing(d, "basement", Elevator != null ? "Elevator" : "Stairs to the garage and vault", door + (tower ? V(0, 0, -1.2f) : V(-1.1f, 0, 0)), tower ? 0 : 90);
            var b = Town.Fit.Make(room, "bookcaseClosedWide", O + book, tower ? 270 : 180, V(1.5f, 2.1f, 0.42f), 7); Block(book, 0, tower ? V(0.7f, 1, 1.8f) : V(1.5f, 1, 0.42f));
            var red = new Kit(); red.Box(Shapes.Mat(Shapes.Hex("#C8322B"), 0.35f), V(0, 0, 0), tower ? V(0.18f, 0.25f, 0.05f) : V(0.05f, 0.25f, 0.18f)); var rg = red.Build(b.transform, "Red book", false, true); rg.transform.position = O + book + (tower ? V(0.14f, 1.32f, 0.22f) : V(0.22f, 1.32f, 0.14f));
            // The mail, by the way in, and a bowl for Mochi where he sleeps.
            var mailAt = tower ? V(8.75f, 0, 17.4f) : V(0.02f, 0, 3.15f); MailRack(room, O + mailAt, tower ? 0 : 270, tower);
            var mail = Group("Mail", mailAt); mail.transform.SetParent(room, true); if (tower) Block(mailAt, 0, V(0.6f, 1, 0.4f));
            MakeThing(mail, "mail", "Mail", tower ? V(8.75f, 0, 16.3f) : V(1.3f, 0, 2.8f), tower ? 0 : 290);
            if (!tower)
            {
                var bowlAt = kind == "villa" ? V(11.6f, 0, 11.5f) : kind == "cottage" ? V(13.4f, 0, 6.6f) : V(13.4f, 0, 11.6f);
                if (kind == "cottage") Put(new[] { "bowls" }, bowlAt, 180, V(0.72f, 0.16f, 0.36f), false);
                var bowl = Group("Mochi's bowl", bowlAt); MakeThing(bowl, "bowl", "Mochi's bowl", bowlAt + V(0, 0, -1.1f), 0);
            }
            MakeThing(b, "hidebook", "Bookcase", book + (tower ? V(1.3f, 0, 0) : V(0, 0, 1.2f)), tower ? 270 : 180);
            Town.Fit.Look = keep;
        }
    }
}
