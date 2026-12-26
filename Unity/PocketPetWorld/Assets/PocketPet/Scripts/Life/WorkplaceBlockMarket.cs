using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The black market in the yard across from the elevator, and the people who live down here.
    public partial class Workplace
    {
        /// Where the fire is, and the stall that can be yours.
        public Vector3 MarketFire => P(40, 0, 17.5f);
        public GameObject YourStall { get; private set; }
        public GameObject YourStallEmpty { get; private set; }

        /// A market stall: posts, a striped awning, a counter with a cloth on it. It faces along yaw.
        void Stall(Kit k, Vector3 at, float yaw, string a, string b, float w = 2.8f)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => O + at + q * V(x, y, z); var wood = Surf.Get("timber", "#7A5A3C", 1); var plank = Surf.Get("planks", "#8A6844", 1); var c0 = Surf.Get("weave", a, 1); var c1 = Surf.Get("weave", b, 1); var iron = Shapes.Mat(Shapes.Hex("#3A3632"), 0.5f);
            foreach (var x in new[] { -w / 2, w / 2 }) { k.Box(wood, A(x, 1.2f, 0.42f), V(0.09f, 2.4f, 0.09f), yaw, 0.5f, true, true); k.Box(wood, A(x, 1.4f, -1.5f), V(0.09f, 2.8f, 0.09f), yaw, 0.5f, true, true); k.Box(wood, A(x, 2.5f, -0.54f), V(0.07f, 0.07f, 2.2f), q * Quaternion.Euler(11, 0, 0), Vector2.one, true, true); }
            k.Box(plank, A(0, 0.92f, 0), V(w, 0.05f, 0.78f), yaw, 0.5f, true, true); k.Box(c0, A(0, 0.5f, 0.4f), V(w - 0.04f, 0.82f, 0.02f), yaw, 0.5f, true, true); foreach (var x in new[] { -w / 2 + 0.03f, w / 2 - 0.03f }) k.Box(plank, A(x, 0.45f, 0), V(0.05f, 0.9f, 0.7f), yaw, 0.5f, true, true);
            // The awning, stripe by stripe, with a scalloped edge.
            int n = Mathf.RoundToInt(w / 0.35f); float s = (w + 0.3f) / n; for (int i = 0; i < n; i++) { float x = -(w + 0.3f) / 2 + (i + 0.5f) * s; var m = i % 2 == 0 ? c0 : c1; k.Box(m, A(x, 2.56f, -0.42f), V(s, 0.025f, 2.62f), q * Quaternion.Euler(11, 0, 0), Vector2.one * 0.5f, true, true); k.Box(m, A(x, 2.2f, 0.87f), V(s, 0.2f, 0.02f), yaw, 0.5f, true, true); k.Tube(m, A(x, 2.1f, 0.86f), A(x, 2.1f, 0.88f), s / 2, 10); }
            k.Box(Surf.Get("planks", "#5E4630", 1), A(0, 1.35f, -1.56f), V(w, 2.7f, 0.05f), yaw, 0.5f, true, true); foreach (var y in new[] { 1.35f, 1.8f }) k.Box(plank, A(0, y, -1.4f), V(w - 0.1f, 0.035f, 0.3f), yaw, 0.5f, true, true);
            k.Tube(iron, A(0, 2.5f, 0.1f), A(0, 2.12f, 0.1f), 0.01f, 5); k.Cyl(iron, A(0, 2.02f, 0.1f), 0.13f, 0.1f, 12, true, 0.5f, 0.03f); k.Dome(Shapes.Glow(Shapes.Hex("#FFDFA0")), A(0, 2.03f, 0.1f), 0.06f, -0.07f, 10, 4); Block(at + q * V(0, 0, -0.55f), yaw, V(w + 0.1f, 1, 2.0f));
        }

        IEnumerator BlockMarket()
        {
            var brick = Surf.Get("brick", "#6B4C3C", 1); var iron = Shapes.Mat(Shapes.Hex("#33302D"), 0.45f); var crate = Surf.Get("planks", "#957348", 1); var brown = Shapes.Mat(Shapes.Hex("#8C6A43"), 0.1f); var white = Shapes.Mat(Shapes.Hex("#E9E4D8"), 0.3f); var steel = Surf.Get("brushed", "#9BA1A6", 1); var k = new Kit();
            // Two blind walls with bricked-up windows, and pipes on them.
            foreach (var (x, s) in new[] { (29.8f, 1), (50.2f, -1) })
            {
                k.Box(brick, P(x, 5, 16), V(0.4f, 10, 24.4f), 0, 0.5f); for (int i = 0; i < 4; i++) { float z = 7 + i * 5.6f; k.Box(Surf.Get("concrete", "#7E766A", 1), P(x + s * 0.21f, 4.9f, z), V(0.06f, 1.9f, 1.5f), 0, 0.5f, true, true); k.Box(Surf.Get("brick", "#7B6152", 1), P(x + s * 0.225f, 4.9f, z), V(0.06f, 1.6f, 1.2f), 0, 0.5f, true, true); }
                k.Tube(iron, P(x + s * 0.3f, 0, 9.6f), P(x + s * 0.3f, 8.6f, 9.6f), 0.07f, 8); k.Tube(iron, P(x + s * 0.32f, 3.3f, 4), P(x + s * 0.32f, 3.3f, 28), 0.05f, 8);
            }
            yield return null;
            Stall(k, V(33.0f, 0, 21.5f), 90, "#8E2F2A", "#D9CDB0"); Stall(k, V(33.0f, 0, 12.5f), 90, "#3B4B3A", "#8C8664"); Stall(k, V(47.0f, 0, 12.5f), 270, "#C9852E", "#EADFC0"); Stall(k, V(47.0f, 0, 20.8f), 270, "#2F4C6B", "#D9D4C2"); yield return null; Stall(k, V(35.6f, 0, 7.0f), 0, "#4B2E5A", "#B9A9C9"); Stall(k, V(44.4f, 0, 7.0f), 0, "#1F5F55", "#E3D9BC"); yield return null;
            // What's on them. The scale and the bags; the long crates; the pots; the stamps; the bales.
            Vector3 On(float x, float z, float yaw, float dx, float y, float dz) => P(x, 0, z) + Quaternion.Euler(0, yaw, 0) * V(dx, y, dz);
            for (int i = 0; i < 8; i++) k.Box(i % 3 == 0 ? white : brown, On(33.0f, 21.5f, 90, -1.1f + i % 4 * 0.24f, 1.0f + i / 4 * 0.11f, -0.1f), V(0.2f, 0.1f, 0.3f), 90 + i * 5, 0.5f, true, true); k.Box(steel, On(33.0f, 21.5f, 90, 0.55f, 1.0f, 0), V(0.34f, 0.1f, 0.3f), 90, 0.5f, true, true); k.Cyl(steel, On(33.0f, 21.5f, 90, 0.55f, 1.06f, 0), 0.15f, 0.02f, 18); for (int i = 0; i < 5; i++) k.Box(Shapes.Mat(Shapes.Hex("#6E8F62"), 0.1f), On(33.0f, 21.5f, 90, 1.0f + i % 2 * 0.16f, 0.965f + i / 2 * 0.04f, 0.1f), V(0.14f, 0.035f, 0.3f), 90, 0.5f, true, true);
            for (int i = 0; i < 3; i++) { k.Box(crate, On(33.0f, 12.5f, 90, -0.8f + i * 0.8f, 1.05f, 0), V(0.7f, 0.2f, 0.42f), 90, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#C9B26A"), 0.05f), On(33.0f, 12.5f, 90, -0.8f + i * 0.8f, 1.155f, 0), V(0.62f, 0.02f, 0.34f), 90, 0.5f, true, true); k.Tube(iron, On(33.0f, 12.5f, 90, -1.05f + i * 0.8f, 1.2f, 0.02f), On(33.0f, 12.5f, 90, -0.6f + i * 0.8f, 1.2f, 0.02f), 0.022f, 8); k.Box(iron, On(33.0f, 12.5f, 90, -0.68f + i * 0.8f, 1.17f, 0.05f), V(0.09f, 0.06f, 0.2f), 90, 0.5f, true, true); }
            foreach (var (dx, r, h) in new[] { (-0.85f, 0.26f, 0.36f), (-0.2f, 0.22f, 0.3f) }) { k.Cyl(steel, On(47, 12.5f, 270, dx, 0.95f, -0.05f), r, h, 20); k.Ring(iron, On(47, 12.5f, 270, dx, 0.95f + h, -0.05f), r + 0.01f, 0.02f, 20); k.Cyl(Shapes.Mat(Shapes.Hex("#B9782F"), 0.8f), On(47, 12.5f, 270, dx, 0.95f + h - 0.06f, -0.05f), r - 0.02f, 0.062f, 20); }
            for (int i = 0; i < 6; i++) { var p = On(47, 12.5f, 270, 0.35f + i % 3 * 0.3f, 0.95f + i / 3 * 0.075f, 0.05f); k.Cyl(white, p, 0.07f, 0.07f, 16, false, 0.5f, 0.12f); k.Cyl(Shapes.Mat(Shapes.Hex("#E3B75A"), 0.4f), p, 0.085f, 0.06f, 14, true, 0.5f, 0.105f); }
            for (int i = 0; i < 9; i++) k.Box(Shapes.Mat(Shapes.Hex(new[] { "#1F3C5E", "#6B1F2A", "#2F5B3A" }[i % 3]), 0.3f), On(47, 20.8f, 270, -1.1f + i % 3 * 0.22f, 0.96f + i / 3 * 0.02f, 0), V(0.14f, 0.018f, 0.2f), 270 + i * 7, 0.5f, true, true); k.Box(iron, On(47, 20.8f, 270, 0.1f, 1.03f, -0.05f), V(0.42f, 0.16f, 0.34f), 270, 0.5f, true, true); k.Tube(iron, On(47, 20.8f, 270, -0.12f, 1.14f, -0.14f), On(47, 20.8f, 270, 0.32f, 1.14f, -0.14f), 0.035f, 10); k.Box(white, On(47, 20.8f, 270, 0.1f, 1.24f, -0.15f), V(0.26f, 0.2f, 0.004f), 270, 0.5f, true, true); for (int i = 0; i < 4; i++) { k.Cyl(crate, On(47, 20.8f, 270, 0.6f + i * 0.16f, 0.95f, 0), 0.035f, 0.05f, 10); k.Dome(iron, On(47, 20.8f, 270, 0.6f + i * 0.16f, 1.02f, 0), 0.03f, 0.05f, 10, 4); }
            yield return null;
            for (int i = 0; i < 12; i++) k.Box(i % 4 == 0 ? white : brown, P(34.55f + i % 4 * 0.5f, 1.08f + i / 4 * 0.23f, 7.0f), V(0.46f, 0.22f, 0.36f), i * 3 - 12, 0.5f, true, true); foreach (var (x, z, n) in new[] { (31.2f, 25.6f, 3), (31.4f, 17f, 2), (48.8f, 16.6f, 3), (40.2f, 5.0f, 4), (31.3f, 5.4f, 3) }) { for (int i = 0; i < n; i++) k.Box(crate, P(x + i % 2 * 0.12f, 0.3f + i * 0.6f, z), V(0.9f, 0.58f, 0.8f), i * 11, 0.5f, true, true); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
            // A barrel fire in the middle, with things to sit on.
            k.Cyl(iron, MarketFire, 0.32f, 0.86f, 18, false); k.Ring(iron, MarketFire + V(0, 0.28f, 0), 0.34f, 0.04f, 18); k.Ring(iron, MarketFire + V(0, 0.6f, 0), 0.34f, 0.04f, 18); k.Cyl(Shapes.Glow(Shapes.Hex("#FF8A33")), MarketFire, 0.29f, 0.78f, 14); for (int i = 0; i < 6; i++) k.Tube(Surf.Get("timber", "#3A281B", 1), MarketFire + V(-0.18f + i * 0.07f, 0.7f, -0.1f), MarketFire + V(0.16f - i * 0.05f, 1.0f, 0.12f - i * 0.03f), 0.03f, 6); Grid.Block(HouseGrid.ToCell(MarketFire));
            for (int i = 0; i < 7; i++) { float a = i * 0.9f; k.Cyl(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFC24A" : "#FF7A2A")), MarketFire + V(Mathf.Cos(a) * 0.13f, 0.8f, Mathf.Sin(a) * 0.13f), 0.09f, 0.34f + i % 3 * 0.12f, 6, false, 0.5f, 0.005f); }
            foreach (var (x, z) in new[] { (38.3f, 17.8f), (41.6f, 18.7f) }) { k.Box(crate, P(x, 0.22f, z), V(0.6f, 0.44f, 0.5f), 20, 0.5f, true, true); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
            yield return null; var b = Built(k, "Market"); while (b.MoveNext()) yield return null;
            Sign(P(40, 5.0f, 4.15f), 0, "NIGHT MARKET  ·  IT'S ALWAYS NIGHT", "#5A2B2B", 6.4f, 0.6f);
            // Who's selling.
            void Seller(string id, string title, string model, int n, float x, float z, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0); var at = V(x, 0, z); Person(id, title, model, n % 4, n % 5, 100 + n % 7, n % 4, at + q * V(0, 0, -0.85f), yaw, false); var s = Station(BoxAt(title, at + V(0, 1.3f, 0), q.eulerAngles.y % 180 == 0 ? V(2.8f, 2.4f, 0.9f) : V(0.9f, 2.4f, 2.8f)), id, title, at + q * V(0, 0, 1.4f), yaw + 180);
            }
            Seller("fence", "The buyer", "Casual_Bald", 1, 33.0f, 21.5f, 90); yield return null; Seller("arms", "Long crates", "Casual2_Male", 2, 33.0f, 12.5f, 90); yield return null; Seller("noodles", "Noodles", "Chef_Female", 3, 47.0f, 12.5f, 270); yield return null; Seller("papers", "Papers", "OldClassy_Female", 5, 47.0f, 20.8f, 270); yield return null; Seller("bulk", "By the bale", "Casual3_Male", 6, 35.6f, 7.0f, 0); yield return null;
            // The last one stands empty until you own a building down here.
            YourStallEmpty = Group("Empty stall", Vector3.zero); var was = root; root = YourStallEmpty.transform; Sign(P(44.4f, 1.35f, 7.45f), 0, "THIS PITCH FOR OWNERS ONLY", "#1F5F55", 2.2f, 0.4f); root = was;
            YourStall = Group("Your stall", Vector3.zero); root = YourStall.transform; k = new Kit(); for (int i = 0; i < 14; i++) k.Box(i % 3 == 0 ? white : i % 3 == 1 ? brown : Shapes.Mat(Shapes.Hex("#4C7A6E"), 0.3f), P(43.4f + i % 5 * 0.42f, 1.02f + i / 5 * 0.15f, 7.0f), V(0.34f, 0.14f, 0.26f), i * 4 - 20, 0.5f, true, true); k.Build(root, "Stock", false); Person("helper", "Your seller", "Casual3_Female", 2, 3, 104, 1, V(44.4f, 0, 6.15f), 0, false); root = was; YourStall.SetActive(false); Station(BoxAt("Your stall", V(44.4f, 1.3f, 7.0f), V(2.8f, 2.4f, 0.9f)), "stall", "Your stall", V(44.4f, 0, 8.4f), 180); yield return null;
            UnderLamp(40, 1.7f, 17.5f, "#FF9A4A", 9, 7); UnderLamp(34, 2.3f, 17, "#FFD9A0", 9, 5); UnderLamp(46, 2.3f, 16.8f, "#FFD9A0", 9, 5); UnderLamp(40, 2.6f, 8.6f, "#FFD9A0", 9, 5); UnderLamp(40, 4.4f, 24.5f, "#FFD9A0", 10, 6);
        }

        /// The people of Lost Avenue, on their way to things they've done every day for thirty years.
        IEnumerator StreetLife()
        {
            string[] who = { "OldClassy_Female", "Suit_Male", "Casual3_Female", "Casual_Male", "Suit_Female", "Casual2_Female" }; int n = 0;
            foreach (var (x0, z0, x1, z1, t) in new[] { (7.5f, 38.5f, 48.5f, 38.5f, 0.2f), (57.5f, 38.5f, 8.5f, 38.5f, 0.55f), (8.5f, 29.5f, 48.5f, 29.5f, 0.7f), (83.5f, 29.5f, 52.5f, 29.5f, 0.3f), (39.5f, 9.5f, 39.5f, 15.5f, 0.4f), (42.5f, 27.5f, 42.5f, 11.5f, 0.8f) }) { Motion.Walker(P(x0, 0, z0), P(x1, 0, z1), who[n], 3 + n * 5, t, n % 3 == 1); n++; yield return null; }
            // Three who like to talk.
            foreach (var (id, x, z, yaw, m, i) in new[] { ("talk0", 27.5f, 38.5f, 200f, "Suit_Male", 2), ("talk1", 63.5f, 29.5f, 20f, "OldClassy_Female", 4), ("talk2", 41.5f, 14.5f, 315f, "Casual_Male", 7) }) { Person(id, "A neighbor", m, i % 4, i % 5, 100 + i, i % 4, V(x, 0, z), yaw, false); var q = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.3f; var c = V(Mathf.Floor(x + q.x) + 0.5f, 0, Mathf.Floor(z + q.z) + 0.5f); MakeStation(id, "A neighbor", V(x, 0.9f, z), c, yaw + 180); yield return null; }
        }

        void MakeStation(string id, string title, Vector3 at, Vector3 stand, float face) => Station(BoxAt(title, at, V(0.9f, 1.8f, 0.9f)), id, title, stand, face);
    }
}
