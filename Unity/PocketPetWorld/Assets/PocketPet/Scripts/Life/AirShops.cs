using UnityEngine;

namespace PocketPet
{
    /// The rooms you can put on your pier yourself, beyond the twelve it opens with: pizza, a lounge, a spa, flowers, an arcade,
    /// and a space nobody has taken yet. Also the people who stand in line, and what a closed or a fast lane looks like.
    public partial class AirYard
    {
        /// Where a slot starts on the floor of the pier.
        void ShopNew(Kit k, Plan p, int slot, int kind)
        {
            float y = ground, x0 = p.PierX0 + 0.3f, x1 = p.PierX0 + 7.5f, zc = ShopZ(p, slot), za = zc - ShopLong / 2, zb = zc + ShopLong / 2; const float Top = 3.0f; var dark = M("#22272D", 0.4f); var steel = M("#C9CED3", 0.75f); var brass = M("#C9A227", 0.75f); var oak = T("timber", "#B98A5A");
            switch (kind)
            {
                case 12:
                    {
                        // Slice of Sky: a brick oven with a fire in it, pies under glass, a counter to eat at in the window.
                        Town.Fit.Look = Style("#8A5E3A", "#C8452F", "#F2C230", "#F4F1EA", "#C8452F", 2); Set(k, "brickOven", x0 + 1.0f, zc - 3.6f, 90, 2.2f, 2.3f, 1.8f); for (int n = 0; n < 3; n++) Set(k, n == 1 ? "kitchenSink" : "kitchenCabinet", x0 + 0.42f, zc - 1.6f + n, 90, 1, 0.93f, 0.65f); Set(k, "chopBoard", x0 + 0.45f, zc - 1.6f, 90, 0.5f, 0.05f, 0.4f, false, 0.94f); Set(k, "menuBoard", x0 + 0.06f, zc + 0.6f, 90, 4.4f, 0.85f, 0.05f, false, 1.95f); Set(k, "potRack", x0 + 0.4f, zc + 2.6f, 90, 1.4f, 0.7f, 0.3f, false, 1.6f);
                        for (int n = 0; n < 4; n++) Set(k, "kitchenBar", x0 + 2.6f, zc - 2.7f + n * 1.6f, 90, 1.6f, 1.02f, 0.7f); Set(k, "pieCase", x0 + 2.6f, zc - 0.3f, 90, 1.5f, 0.42f, 0.46f, false, 1.02f); for (int n = 0; n < 4; n++) Drop(k, x0 + 2.6f, zc - 2.7f + n * 1.6f, y + Top, y + 2.0f, "#C8452F", 0.22f);
                        // Pies on the counter: crust, sauce, and what's on them.
                        for (int n = 0; n < 3; n++) { var at = V(x0 + 2.6f, y + 1.05f, zc + 0.95f + n * 0.52f); k.Cyl(steel, at, 0.24f, 0.012f, 18); k.Cyl(M("#D9A05A", 0.15f), at + V(0, 0.012f, 0), 0.215f, 0.022f, 18); k.Cyl(M(n == 1 ? "#F0DFA8" : "#C8452F", 0.2f), at + V(0, 0.03f, 0), 0.185f, 0.008f, 18); for (int o = 0; o < 9; o++) { var q = Quaternion.Euler(0, o * 137, 0) * V(0, 0, 0.05f + o * 0.013f); k.Cyl(M(n == 0 ? "#8E2A1E" : n == 1 ? "#4C8F4A" : o % 2 == 0 ? "#F4EFDC" : "#2F5E33", 0.2f), at + q + V(0, 0.036f, 0), 0.026f, 0.007f, 8); } }
                        foreach (int e in new[] { -1, 1 }) for (int n = 0; n < 2; n++) { float x = x0 + 4.0f + n * 1.9f, z = zc + e * 5.4f; Set(k, "tableCloth", x, z, 0, 0.8f, 0.76f, 0.8f); foreach (int s in new[] { -1, 1 }) Set(k, "chair", x, z + s * 0.72f, s > 0 ? 180 : 0, 0.42f, 0.88f, 0.42f, false); k.Cyl(M("#C8452F", 0.6f), V(x, y + 0.77f, z), 0.045f, 0.13f, 10); }
                        Set(k, "ropeLine", x0 + 4.4f, zc + 0.2f, 90, 3.0f, 0.95f, 0.3f, false); Set(k, "kitchenFridgeLarge", x0 + 0.45f, zb - 0.9f, 90, 1.2f, 2.0f, 0.75f); Set(k, "trashcan", x1 - 0.5f, zb - 0.5f, 0, 0.4f, 0.8f, 0.4f); for (int n = 0; n < 3; n++) Poster(k, V(x0 + 2.6f + n * 1.5f, y + 2.15f, za + 0.12f), 0, 1.1f, 0.9f, new[] { "#F2C230", "#C8452F", "#3F6A55" }[n], "#3A2418", n + 7);
                        Somebody(x0 + 1.75f, zc - 1.2f, 90, Gesture.Kind.Type, "Worker_Female"); Somebody(x0 + 2.25f, zc - 3.8f, 270, Gesture.Kind.Box, "Worker_Male"); Somebody(x0 + 4.0f, zb - 1.6f + 0.72f, 180, Gesture.Kind.Sip, "Casual2_Male", 0.45f);
                        break;
                    }
                case 13:
                    {
                        // Golden Hour: walnut, leather, low lamps, a fire, and a desk where they ask for your card.
                        Town.Fit.Look = Style("#5A3A24", "#3A2A18", "#C9A227", "#2A211A", "#7A5230", 1); Mat(k, x0 + 0.6f, zc - 6.3f, x0 + 5.6f, zc - 1.0f, "#5A2E22", "#C9A227"); Mat(k, x0 + 0.6f, zc + 1.0f, x0 + 5.6f, zc + 6.3f, "#2E3A34", "#C9A227"); Set(k, "fireplace", x0 + 0.35f, zc - 3.6f, 90, 2.2f, 1.3f, 0.6f); Set(k, "goldRecord", x0 + 0.07f, zc - 3.6f, 90, 1.3f, 0.9f, 0.05f, false, 1.7f);
                        foreach (int e in new[] { -1, 1 }) { float z = zc - 3.6f + e * 1.7f; Set(k, "loungeSofa", x0 + 2.4f, z, e < 0 ? 0 : 180, 2.0f, 0.82f, 0.9f); Set(k, "sideTable", x0 + 0.95f, z, 0, 0.45f, 0.5f, 0.45f); Set(k, "lampRoundTable", x0 + 0.95f, z, 0, 0.28f, 0.45f, 0.28f, false, 0.5f); } Set(k, "tableCoffeeGlass", x0 + 2.4f, zc - 3.6f, 90, 0.7f, 0.42f, 1.2f);
                        Set(k, "backBar", x0 + 0.3f, zc + 3.6f, 90, 4.0f, 2.4f, 0.45f); Set(k, "longBar", x0 + 1.9f, zc + 3.6f, 90, 4.0f, 1.1f, 0.7f); for (int n = 0; n < 4; n++) Set(k, "stoolBar", x0 + 2.8f, zc + 2.2f + n * 0.95f, 270, 0.42f, 0.76f, 0.42f, false); foreach (int e in new[] { -1, 1 }) Set(k, "loungeChair", x0 + 5.0f, zc + 3.6f + e * 1.2f, e < 0 ? 330 : 210, 0.85f, 0.85f, 0.85f); Set(k, "sideTable", x0 + 5.5f, zc + 3.6f, 0, 0.45f, 0.5f, 0.45f);
                        Set(k, "lectern", x1 - 1.0f, zc - 2.3f, 90, 0.7f, 1.12f, 0.5f); Set(k, "candles", x0 + 2.4f, zc - 3.6f, 0, 0.3f, 0.2f, 0.3f, false, 0.43f); Rope(k, x1 - 1.5f, zc - 1.7f, x1 - 1.5f, zc + 1.4f - 3.0f + 0.4f, "#7A2E2A"); foreach (float z in new[] { zc - 3.6f, zc + 3.6f }) { k.Tube(brass, V(x0 + 3.4f, y + 2.35f, z), V(x0 + 3.4f, y + Top, z), 0.012f, 5, false); for (int n = 0; n < 8; n++) { var o = Quaternion.Euler(0, n * 45, 0) * V(0, 0, 0.42f); k.Cyl(G("#FFE2B0"), V(x0 + 3.4f, y + 2.35f, z) + o, 0.035f, 0.12f, 8); k.Tube(brass, V(x0 + 3.4f, y + 2.35f, z), V(x0 + 3.4f, y + 2.35f, z) + o, 0.01f, 5, false); } }
                        for (int n = 0; n < 24; n++) k.Box(T("timber", "#5A3A24"), V(x0 + 0.03f, y + 2.0f, za + 0.35f + n * 0.58f), V(0.05f, 1.9f, 0.09f), 0, 0.5f, true, true); Tree(k, x1 - 0.8f, zb - 0.8f, 2.4f); Set(k, "bouquet", x0 + 1.9f, zc + 5.2f, 0, 0.3f, 0.5f, 0.3f, false, 1.1f);
                        Somebody(x1 - 1.6f, zc - 2.3f, 90, Gesture.Kind.Clipboard, "Suit_Female"); Somebody(x0 + 1.1f, zc + 3.2f, 90, Gesture.Kind.Wipe, "Suit_Male"); Somebody(x0 + 2.1f, zc - 5.2f, 0, Gesture.Kind.Text, "OldClassy_Male", 0.44f); Somebody(x0 + 2.9f, zc - 2.0f, 180, Gesture.Kind.Sip, "OldClassy_Female", 0.44f);
                        break;
                    }
                case 14:
                    {
                        // Sky Spa: three beds behind curtains, warm stone, water over slate, towels in rows.
                        Town.Fit.Look = Style("#C49A66", "#3F7F7A", "#9CC9C2", "#EDE8DC", "#DCE8E6"); for (int n = 0; n < 3; n++) { float z = zc + 1.0f + n * 2.3f - (n == 2 ? 0.2f : 0); if (n < 3 && z + 1 > zb) z = zb - 1.0f; Set(k, "massageTable", x0 + 1.5f, z, 0, 0.8f, 0.75f, 2.0f - 0.2f); }
                        foreach (float z in new[] { zc + 2.15f, zc + 4.4f }) { k.Tube(steel, V(x0, y + 2.4f, z), V(x0 + 3.0f, y + 2.4f, z), 0.018f, 6); for (int n = 0; n < 13; n++) k.Box(M(n % 2 == 0 ? "#CFE3DE" : "#BCD6D0", 0.1f), V(x0 + 0.15f + n * 0.22f, y + 1.35f, z + (n % 2 == 0 ? 0.025f : -0.025f)), V(0.2f, 2.05f, 0.03f), 0, 0.5f, true, true); }
                        // The wall of water: slate in courses, a lit trough, streaks running down.
                        { var slate = T("tile", "#4A5658"); k.Box(slate, V(x0 + 0.12f, y + 1.3f, zc - 3.6f), V(0.2f, 2.5f, 3.4f)); for (int n = 0; n < 22; n++) k.Box(M(n % 3 == 0 ? "#DDF1F4" : "#A9D3DA", 0.9f), V(x0 + 0.235f, y + 1.3f, zc - 5.2f + n * 0.152f), V(0.012f, 2.3f, 0.03f + n * 7 % 4 * 0.012f), 0, 0.5f, true, true); k.Box(M("#5B6668", 0.4f), V(x0 + 0.4f, y + 0.16f, zc - 3.6f), V(0.7f, 0.32f, 3.6f)); k.Box(M("#8FD0DA", 0.95f), V(x0 + 0.4f, y + 0.325f, zc - 3.6f), V(0.56f, 0.012f, 3.4f)); k.Box(G("#BFF2F0"), V(x0 + 0.24f, y + 2.6f, zc - 3.6f), V(0.05f, 0.04f, 3.4f)); Stop(x0, zc - 5.4f, x0 + 0.78f, zc - 1.8f, 1); for (int n = 0; n < 9; n++) k.Dome(M(n % 2 == 0 ? "#8A9494" : "#C9CFCB", 0.35f), V(x0 + 0.95f + n % 3 * 0.12f, y, zc - 5.1f + n * 0.38f), 0.09f + n % 3 * 0.03f, 0.07f, 9, 3); }
                        Set(k, "spaDesk", x0 + 5.2f, zc - 3.0f, 90, 2.0f, 1.05f, 0.7f); Set(k, "towelShelf", x0 + 2.9f, za + 0.3f, 0, 1.6f, 1.9f, 0.4f); Set(k, "robeHooks", x0 + 5.0f, za + 0.14f, 0, 1.4f, 1.3f, 0.2f, false, 0.7f); Set(k, "loungeChairRelax", x0 + 2.6f, zc - 3.6f, 90, 0.85f, 0.95f, 0.95f); Set(k, "loungeChairRelax", x0 + 2.6f, zc - 1.9f, 90, 0.85f, 0.95f, 0.95f); Set(k, "candles", x0 + 5.2f, zc - 2.3f, 0, 0.3f, 0.2f, 0.3f, false, 1.06f); Set(k, "bouquet", x0 + 5.2f, zc - 3.7f, 0, 0.28f, 0.45f, 0.28f, false, 1.06f);
                        Set(k, "medCart", x0 + 3.0f, zc + 1.4f, 0, 0.5f, 0.9f, 0.45f); for (int n = 0; n < 5; n++) k.Cyl(M(new[] { "#C9A66B", "#7FA08A", "#D9C7E2", "#E3B7A0", "#8FB7C9" }[n], 0.7f), V(x0 + 2.85f + n * 0.075f, y + 0.92f, zc + 1.4f), 0.026f, 0.13f, 8); foreach (int e in new[] { -1, 1 }) Tree(k, x1 - 0.7f, zc + e * 6.2f, 2.3f); Mat(k, x0 + 3.5f, zc + 1.2f, x0 + 5.6f, zc + 6.0f, "#CFE3DE", "#3F7F7A"); Set(k, "bench", x0 + 4.6f, zc + 3.6f, 90, 2.0f, 0.45f, 0.5f);
                        Somebody(x0 + 4.4f, zc - 3.0f, 90, Gesture.Kind.Talk, "Suit_Female"); Somebody(x0 + 2.3f, zc + 3.3f, 270, Gesture.Kind.Wipe, "Worker_Female"); Somebody(x0 + 2.6f, zc - 1.9f, 90, Gesture.Kind.Rest, "Casual_Female", 0.44f);
                        break;
                    }
                case 15:
                    {
                        // Petals & Stem: buckets on steps, a cold case, a bench where they tie them, an arch in the middle.
                        Town.Fit.Look = Style("#B98A5A", "#D86A8A", "#4C8F4A", "#EFE9DE", "#7FA08A"); string[] c = { "#D8324A", "#F2C230", "#F4F1EA", "#E87AA4", "#8E5CC4", "#E8742A", "#5B8FD8" }; var leaf = M("#4C8F4A", 0.15f); var tin = M("#AEB8BC", 0.7f);
                        void Bucket(float x, float h, float z, int n) { k.Cyl(tin, V(x, h, z), 0.13f, 0.27f, 10, true, 0.5f, 0.155f); for (int s = 0; s < 7; s++) { var o = Quaternion.Euler(0, s * 137.5f + n * 20, 0) * V(0, 0, 0.03f + s * 0.019f); var top = V(x, h + 0.52f - s * 0.012f, z) + o * 1.25f; k.Tube(leaf, V(x, h + 0.2f, z) + o * 0.6f, top, 0.008f, 3, false); k.Dome(M(c[(n + (s % 4 == 0 ? 1 : 0)) % c.Length], 0.2f), top, 0.05f, 0.05f, 6, 2); if (s % 3 == 0) k.Cyl(leaf, top - V(0, 0.09f, 0), 0.055f, 0.01f, 6); } }
                        foreach (int e in new[] { -1, 1 }) for (int row = 0; row < 3; row++) { float x = x0 + 0.45f + row * 0.5f, h = 0.75f - row * 0.28f, z = zc + e * 3.9f; k.Box(oak, V(x, y + h / 2, z), V(0.48f, h, 4.2f)); for (int n = 0; n < 9; n++) Bucket(x, y + h, z - 1.88f + n * 0.47f, row * 3 + n / 2 + (e > 0 ? 2 : 0)); } foreach (int e in new[] { -1, 1 }) Stop(x0, zc + e * 3.9f - 2.1f, x0 + 1.7f, zc + e * 3.9f + 2.1f);
                        Set(k, "workbench", x0 + 2.4f, zc, 90, 2.4f, 0.95f, 0.8f); for (int n = 0; n < 3; n++) Set(k, "bouquet", x0 + 2.4f, zc - 0.8f + n * 0.7f, n * 40, 0.3f, 0.45f, 0.3f, false, 0.96f); Set(k, "flowerArch", x1 - 0.9f, zc, 90, 3.0f, 2.6f, 0.5f, false); Set(k, "glassCounter", x0 + 4.6f, za + 1.3f, 0, 2.0f, 1.0f, 0.6f); Set(k, "computerScreen", x0 + 4.2f, za + 1.3f, 180, 0.4f, 0.34f, 0.16f, false, 1.0f); for (int n = 0; n < 5; n++) Set(k, "hangingPlant", x0 + 1.4f + n * 1.05f, zc - 5.6f + n * 2.8f, 0, 0.5f, 0.8f, 0.5f, false, 2.1f);
                        for (int n = 0; n < 5; n++) { k.Tube(M(c[n], 0.3f), V(x0 + 0.25f, y + 2.0f, zc - 0.9f + n * 0.4f), V(x0 + 0.25f, y + 2.0f, zc - 0.62f + n * 0.4f), 0.09f, 14); } k.Tube(steel, V(x0 + 0.25f, y + 2.0f, zc - 1.1f), V(x0 + 0.25f, y + 2.0f, zc + 1.2f), 0.02f, 6); Set(k, "planterBox", x0 + 4.6f, zb - 0.6f, 0, 2.6f, 0.9f, 0.5f); foreach (int e in new[] { -1, 1 }) Set(k, "pottedPlant", x0 + 4.4f, zc + e * 2.4f, e * 40, 0.6f, 1.1f, 0.6f);
                        Somebody(x0 + 1.75f, zc, 90, Gesture.Kind.Box, "Worker_Female"); Somebody(x0 + 4.4f, zc - 4.6f, 180, Gesture.Kind.Call, "Casual3_Male");
                        break;
                    }
                case 16:
                    {
                        // Free Play: cabinets along the back, two claw machines, a wheel to drive with, stars on the carpet.
                        Town.Fit.Look = Style("#2A2440", "#3A2A6B", "#5FE0C8", "#1D1A2E", "#8E5CC4"); for (int n = 0; n < 5; n++) Set(k, "arcade", x0 + 0.55f, za + 1.3f + n * 1.45f, 90, 0.75f, 1.8f, 0.85f, true, 0, n); foreach (int e in new[] { 0, 1 }) Set(k, "clawGame", x0 + 0.8f, zb - 1.0f - e * 1.7f, 90, 1.1f, 2.1f, 1.1f, true, 0, e); for (int n = 0; n < 3; n++) Set(k, "arcade", x0 + 3.5f, zc - 3.3f + n * 1.15f, 270, 0.75f, 1.8f, 0.85f, true, 0, n + 9);
                        for (int n = 0; n < 40; n++) { float x = x0 + 0.6f + n * 37 % 60 * 0.1f, z = za + 0.5f + n * 23 % 130 * 0.1f; k.Box(G(new[] { "#5FE0C8", "#E85CB4", "#F2C230" }[n % 3]), V(x, y + 0.016f, z), V(0.07f + n % 3 * 0.03f, 0.004f, 0.03f), n * 31, 0.5f, true, true); } foreach (var (h, hex) in new[] { (2.55f, "#E85CB4"), (2.7f, "#5FE0C8") }) { k.Box(G(hex), V(x0 + 0.06f, y + h, zc), V(0.03f, 0.04f, ShopLong - 0.4f), 0, 0.5f, true, true); foreach (float z in new[] { za + 0.12f, zb - 0.12f }) k.Box(G(hex), V((x0 + x1) / 2, y + h, z), V(x1 - x0 - 0.4f, 0.04f, 0.03f), 0, 0.5f, true, true); }
                        Set(k, "goKart", x0 + 4.9f, zc + 4.4f, 200, 1.1f, 0.8f, 1.7f); k.Cyl(M("#5FE0C8", 0.5f), V(x0 + 4.9f, y, zc + 4.4f), 1.2f, 0.06f, 28); Set(k, "kitchenBar", x0 + 4.6f, za + 1.0f, 0, 1.8f, 1.02f, 0.6f); for (int n = 0; n < 10; n++) k.Cyl(M(new[] { "#E8483A", "#F2C230", "#2D6CDF", "#8E5CC4" }[n % 4], 0.4f), V(x0 + 3.9f + n * 0.15f, y + 1.03f, za + 0.95f), 0.05f, 0.1f + n % 3 * 0.05f, 9); Set(k, "neonHeart", x0 + 4.6f, za + 0.13f, 0, 1.2f, 0.9f, 0.08f, false, 1.7f); Set(k, "vending", x1 - 0.8f, zb - 0.6f, 180, 1.0f, 1.9f, 0.8f);
                        Somebody(x0 + 4.6f, za + 0.5f, 0, Gesture.Kind.Rest, "Worker_Male"); Somebody(x0 + 1.45f, za + 2.75f, 270, Gesture.Kind.Type, "Casual2_Male"); Somebody(x0 + 1.45f, za + 5.65f, 270, Gesture.Kind.Type, "Casual_Female"); Somebody(x0 + 1.75f, zb - 1.0f, 270, Gesture.Kind.Type, "Casual3_Female");
                        break;
                    }
                default:
                    {
                        // Nobody's: bare floor, a ladder, paint, boxes, a work lamp; brown paper over the glass with a number to call.
                        var paper = M("#B99A6E", 0.05f); foreach (int e in new[] { -1, 1 }) { float a = zc + e * 3.2f, b = e < 0 ? za : zb; for (int n = 0; n < 3; n++) { float z = Mathf.Lerp(a, b, (n + 0.5f) / 3); k.Box(n % 2 == 0 ? paper : M("#AD8E62", 0.05f), V(x1 - 0.06f, y + 1.68f, z), V(0.012f, 2.5f, Mathf.Abs(b - a) / 3 - 0.02f), 0, 0.5f, true, true); k.Box(M("#D9CBA4", 0.1f), V(x1 - 0.07f, y + 1.68f, z + Mathf.Abs(b - a) / 6), V(0.012f, 2.5f, 0.07f), 0, 0.5f, true, true); } Sign(V(x1 + 0.09f, y + 1.7f, zc + e * 5.1f), 90, "FOR LEASE", "#C8372D", 2.4f, 0.5f); }
                        // A board across the way in, waist high: you can look, there's nothing to do in there.
                        foreach (float h in new[] { 0.55f, 1.05f }) k.Box(M("#F0C531", 0.3f), V(x1, y + h, zc), V(0.05f, 0.16f, 6.3f)); for (int n = 0; n < 10; n++) k.Box(dark, V(x1 + 0.028f, y + (n % 2 == 0 ? 0.55f : 1.05f), zc - 2.8f + n * 0.62f), V(0.006f, 0.16f, 0.26f), 0, 0.5f, true, true); foreach (float z in new[] { zc - 3.0f, zc, zc + 3.0f }) k.Box(dark, V(x1 - 0.05f, y + 0.6f, z), V(0.07f, 1.2f, 0.09f)); Stop(x1 - 0.1f, zc - 3.2f, x1 + 0.1f, zc + 3.2f, 1.2f);
                        foreach (int e in new[] { -1, 1 }) { foreach (int s in new[] { -1, 1 }) k.Tube(M("#D9A441", 0.4f), V(x0 + 2.2f + e * 0.5f, y, zc - 2 + s * 0.28f), V(x0 + 2.2f + e * 0.06f, y + 2.0f, zc - 2 + s * 0.18f), 0.028f, 6); for (int n = 0; n < 5; n++) { float t = (n + 1) / 6f; if (e > 0) k.Box(M("#D9A441", 0.4f), V(x0 + 2.2f + e * Mathf.Lerp(0.5f, 0.06f, t), y + t * 2, zc - 2), V(0.09f, 0.03f, 0.5f)); } } Stop(x0 + 1.6f, zc - 2.4f, x0 + 2.8f, zc - 1.6f);
                        for (int n = 0; n < 6; n++) Set(k, "cardboardBoxClosed", x0 + 0.8f + n % 2 * 0.75f, zc + 3 + n / 2 * 0.8f, n * 13, 0.6f, 0.45f + n % 3 * 0.1f, 0.55f); for (int n = 0; n < 4; n++) { k.Cyl(steel, V(x0 + 3.4f + n % 2 * 0.36f, y, zc - 1.2f + n / 2 * 0.4f), 0.14f, 0.3f, 14); k.Cyl(M(new[] { "#E8742A", "#F4F1EA", p.Hex, p.Trim }[n], 0.6f), V(x0 + 3.4f + n % 2 * 0.36f, y + 0.3f, zc - 1.2f + n / 2 * 0.4f), 0.125f, 0.006f, 14); }
                        k.Box(M("#DCD5C8", 0.05f), V(x0 + 2.6f, y + 0.018f, zc - 1.2f), V(3.4f, 0.006f, 2.8f), 8, 0.5f, true, true); k.Tube(dark, V(x0 + 4.6f, y, zc + 3.4f), V(x0 + 4.6f, y + 1.7f, zc + 3.4f), 0.03f, 6); k.Box(M("#F0C531", 0.4f), V(x0 + 4.55f, y + 1.7f, zc + 3.4f), V(0.16f, 0.26f, 0.4f)); k.Box(G("#FFF1D6"), V(x0 + 4.465f, y + 1.7f, zc + 3.4f), V(0.012f, 0.2f, 0.34f)); for (int n = 0; n < 3; n++) k.Tube(M("#C9CED3", 0.6f), V(x0 + 0.1f, y + 2.7f, za + 1 + n * 0.12f), V(x0 + 0.1f, y + 2.7f, zb - 1 - n * 0.5f), 0.03f, 8);
                        break;
                    }
            }
        }

        public static readonly string[] RivalHex = { "#5E3FA8", "#1D3F8A", "#C8372D" }, RivalNames = { "SKYLINE", "NORDVIND", "MAPLE AIR" };

        /// No gate at all: chairs in rows at the glass, telescopes, a step for small people, and the whole field in front of you.
        void ViewDeck(Kit k, Plan p, float x1, float door)
        {
            float y = ground; Town.Fit.Look = Stock; Mat(k, x1 - 5.6f, door + 1.9f, x1 - 0.5f, door + 6.6f, "#3F5A66", p.Trim); for (int n = 0; n < 3; n++) Set(k, "loungeChairRelax", x1 - 3.0f, door + 2.7f + n * 1.5f, 90, 0.9f, 0.95f, 0.95f); foreach (float dz in new[] { 2.4f, 5.9f }) Set(k, "viewScope", x1 - 1.0f, door + dz, 90, 0.4f, 1.45f, 0.4f); k.Box(T("timber", "#B98A5A"), V(x1 - 0.8f, y + 0.14f, door + 4.15f), V(0.7f, 0.28f, 1.8f)); Set(k, "sideTable", x1 - 3.0f, door + 1.95f, 0, 0.42f, 0.5f, 0.42f, false);
            k.Box(M("#C8372D", 0.3f), V(x1 - 0.42f, y + 1.0f, door), V(0.05f, 0.14f, 2.3f)); Sign(V(x1 - 0.46f, y + 1.55f, door), 270, "NOT A DOOR TODAY", p.Hex, 1.9f, 0.3f); Tree(k, x1 - 5.2f, door + 6.2f, 2.3f); Somebody(x1 - 1.5f, door + 5.9f, 90, Gesture.Kind.Watch, "Casual_Male"); Somebody(x1 - 1.4f, door + 4.1f, 90, Gesture.Kind.Point, "Casual2_Female"); Somebody(x1 - 3.0f, door + 4.2f, 90, Gesture.Kind.Rest, "OldClassy_Male", 0.44f);
        }

        /// What stands on an island in the hall in place of the kiosks: 1 a coffee cart, 2 benches round a tree, 3 a wall to have your picture taken at.
        void HallIsle(Kit k, Plan p, float x, float z, int kind)
        {
            float y = ground; var brass = M("#C9A227", 0.75f); if (kind == 1)
            {
                var cart = M("#2E5E4E", 0.5f); k.Box(cart, V(x, y + 0.62f, z), V(2.4f, 0.8f, 1.0f)); k.Box(T("timber", "#B98A5A"), V(x, y + 1.05f, z), V(2.6f, 0.06f, 1.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (int s = 0; s < 6; s++) { var q = Quaternion.Euler(0, 0, s * 30); k.Box(brass, V(x + e * 0.8f, y + 0.36f, z - 0.56f), V(0.03f, 0.66f, 0.03f), q, Vector2.one * 0.5f, true, true); } k.Tube(M("#22272D", 0.3f), V(x + e * 0.8f, y + 0.36f, z - 0.6f), V(x + e * 0.8f, y + 0.36f, z - 0.53f), 0.1f, 12); foreach (int f in new[] { -1, 1 }) k.Tube(brass, V(x + e * 1.15f, y + 1.05f, z + f * 0.5f), V(x + e * 1.15f, y + 2.3f, z + f * 0.5f), 0.02f, 6); }
                for (int n = 0; n < 8; n++) k.Box(M(n % 2 == 0 ? "#F4F1EA" : "#2E5E4E", 0.1f), V(x - 1.22f + n * 0.35f, y + 2.36f, z), V(0.35f, 0.05f, 1.5f), 0, 0.5f, true, true); Set(k, "kitchenCoffeeMachine", x - 0.5f, z, 180, 0.7f, 0.5f, 0.45f, false, 1.08f); Set(k, "paperBags", x + 0.6f, z, 180, 0.6f, 0.3f, 0.3f, false, 1.08f); for (int n = 0; n < 6; n++) k.Cyl(M("#F4F1EA", 0.2f), V(x + 0.1f + n % 3 * 0.09f, y + 1.08f, z - 0.3f + n / 3 * 0.1f), 0.03f, 0.1f, 9, true, 0.5f, 0.04f); Stop(x - 1.3f, z - 0.65f, x + 1.3f, z + 0.6f, 2.3f);
                Sign(V(x, y + 2.62f, z - 0.72f), 180, "COFFEE FOR THE LINE", "#2E5E4E", 2.6f, 0.36f); Somebody(x - 0.3f, z + 0.95f, 180, Gesture.Kind.Pour, "Worker_Female"); Somebody(x + 0.3f, z - 1.2f, 0, Gesture.Kind.Sip, "Casual2_Male");
            }
            else if (kind == 2)
            {
                k.Cyl(T("stucco", "#D9D2C4"), V(x, y, z), 1.0f, 0.5f, 24); k.Cyl(M("#4A3A2C", 0.05f), V(x, y + 0.5f, z), 0.88f, 0.02f, 24); Set(k, "palmPot", x, z, 20, 2.2f, 4.2f, 2.2f, false, 0.3f); Stop(x - 1, z - 1, x + 1, z + 1); for (int n = 0; n < 4; n++) { var o = Quaternion.Euler(0, n * 90 + 45, 0) * V(0, 0, 1.75f); Set(k, "bench", x + o.x, z + o.z, n * 90 + 45, 1.9f, 0.46f, 0.5f); } for (int n = 0; n < 7; n++) { var o = Quaternion.Euler(0, n * 51, 0) * V(0, 0, 0.7f); k.Dome(M(n % 2 == 0 ? "#4C8F4A" : "#6FA35A", 0.1f), V(x + o.x, y + 0.5f, z + o.z), 0.18f, 0.2f, 9, 3); }
                foreach (int n in new[] { 1, 2 }) { var o = Quaternion.Euler(0, n * 90 + 45, 0) * V(0, 0, 1.75f); Somebody(x + o.x, z + o.z, n * 90 + 45, n == 1 ? Gesture.Kind.Text : Gesture.Kind.Rest, n == 1 ? "Casual3_Female" : "OldClassy_Male", 0.46f); }
            }
            else
            {
                // Two big wings in your colors with a gap in the middle just wide enough for one person.
                k.Box(M(p.Hex, 0.35f), V(x, y + 1.45f, z + 0.3f), V(5.0f, 2.9f, 0.16f)); foreach (int e in new[] { -1, 1 }) for (int n = 0; n < 7; n++) k.Box(M(n % 2 == 0 ? p.Trim : "#F4F5F7", 0.4f), V(x + e * (0.62f + 0.62f * (1 - n * 0.06f)), y + 2.15f - n * 0.17f, z + 0.2f), V(1.35f - n * 0.13f, 0.12f, 0.03f), Quaternion.Euler(0, 0, e * (18 - n * 5)), Vector2.one * 0.5f, true, true); Sign(V(x, y + 2.68f, z + 0.2f), 180, p.Name, p.Hex, 4.4f, 0.34f);
                k.Cyl(M(p.Trim, 0.4f), V(x, y, z - 0.4f), 0.55f, 0.03f, 28); foreach (int e in new[] { -1, 1 }) { k.Tube(M("#2A2F35", 0.5f), V(x + e * 2.1f, y, z - 1.0f), V(x + e * 2.1f, y + 1.9f, z - 1.0f), 0.025f, 6); k.Box(G("#FFF6E2"), V(x + e * 2.08f, y + 2.0f, z - 0.96f), V(0.4f, 0.4f, 0.04f), e * 35, 0.5f, true, true); } Stop(x - 2.5f, z + 0.2f, x + 2.5f, z + 0.4f, 2.9f);
                Somebody(x, z - 0.4f, 180, Gesture.Kind.Wave, "Casual_Female"); Somebody(x + 0.3f, z - 2.9f, 0, Gesture.Kind.Film, "Casual_Male");
            }
        }

        static readonly string[] Waiters = { "Casual_Male", "Casual2_Female", "OldClassy_Male", "Casual3_Female", "Suit_Male", "Casual_Female", "Casual3_Male", "OldClassy_Female", "Casual2_Male", "Suit_Female" };
        static readonly Gesture.Kind[] Waits = { Gesture.Kind.Text, Gesture.Kind.Rest, Gesture.Kind.Arms, Gesture.Kind.Call, Gesture.Kind.Watch, Gesture.Kind.Rest, Gesture.Kind.Text };
        /// People in line, one behind the other, never quite in step: from the front of it, backwards along the way it goes, folding round after a few.
        void InLine(int n, float x, float z, float backX, float backZ, int seed, int row = 7)
        {
            float yaw = Mathf.Atan2(-backX, -backZ) * Mathf.Rad2Deg; var side = V(-backZ, 0, backX); for (int i = 0; i < n; i++)
            {
                int r = i / row, c = i % row; if (r % 2 == 1) c = row - 1 - c; float off = Mathf.Sin(i * 12.9f + seed * 4.1f) * 0.11f, gap = c * 0.86f + Mathf.Sin(i * 7.3f + seed) * 0.1f; Somebody(x + backX * gap + side.x * (r * 0.95f + off), z + backZ * gap + side.z * (r * 0.95f + off), yaw + (r % 2 == 1 ? 180 : 0) + Mathf.Sin(i * 5.1f + seed) * 16, Waits[(i * 3 + seed) % Waits.Length], Waiters[(i * 7 + seed) % Waiters.Length]);
            }
        }
    }
}
