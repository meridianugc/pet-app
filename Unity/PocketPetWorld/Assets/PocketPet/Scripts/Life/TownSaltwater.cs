using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Saltwater Junction, where I-45 ends at the Coast Highway: Saltwater Road east past a chrome diner,
    /// the Saltwater Motor Inn, a bait and tackle shop and a truck stop with rigs parked out back.
    /// A Place: Far is the buildings, signs and rigs; Near is the small things round them.
    public partial class Town
    {
        public const float SaltwaterZ = -445, SaltwaterEnd = 1500;
        public static readonly Vector3 SaltwaterDiner = new Vector3(1300, 0, SaltwaterZ + 13);
        static readonly Vector3 SaltwaterTrucks = new Vector3(1445, 0, SaltwaterZ - 10);

        void SaltwaterRoads()
        {
            Roads.Add(new Road { Name = "Saltwater Road", Horizontal = true, At = SaltwaterZ, From = 1250, To = SaltwaterEnd, Width = 9 });
            Places.Add(new PocketPet.Place { Id = "Saltwater Junction", Area = Rect.MinMaxRect(1262, SaltwaterZ - 52, SaltwaterEnd + 4, SaltwaterZ + 34), Far = SaltwaterFar, Near = SaltwaterNear });
        }

        /// A flat-roofed shop: walls, parapet, a lit shop window either side of the door, an awning and a sign.
        /// 'front' is the middle of the front wall; it faces along yaw.
        void FlatShop(Transform holder, Vector3 front, float yaw, float w, float d, float h, string wallHex, string name, string signHex)
        {
            var g = new GameObject(name ?? "Shop").transform; g.SetParent(holder, false); g.SetPositionAndRotation(front, Quaternion.Euler(0, yaw, 0));
            var k = new Kit { Chart = true }; var lit = new Kit();
            var wall = Surf.Get("stucco", wallHex, 0.7f); var trim = Pt("#F4F1EA", 0.4f); var glass = Pt("#22303A", 0.9f); float hw = w / 2;
            k.Box(wall, V(0, h / 2, -d / 2), V(w, h, d), 0, 0.5f, true, false);
            k.Box(trim, V(0, h + 0.35f, -d / 2), V(w + 0.3f, 0.7f, d + 0.3f), 0, 0.5f, true, false);
            k.Box(Pt("#8A939C", 0.5f), V(0, 0.15f, 0.9f), V(w + 0.4f, 0.3f, 1.8f));
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(glass, V(e * hw * 0.5f, 1.55f, 0.03f), V(hw * 0.8f, 2.1f, 0.06f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE2A8")), V(e * hw * 0.5f, 1.55f, -0.04f), V(hw * 0.76f, 2.0f, 0.02f));
                k.Box(trim, V(e * hw * 0.5f, 0.45f, 0.06f), V(hw * 0.84f, 0.12f, 0.08f)); k.Box(trim, V(e * hw * 0.5f, 2.65f, 0.06f), V(hw * 0.84f, 0.12f, 0.08f));
            }
            k.Box(Pt("#2B2D30", 0.6f), V(0, 1.15f, 0.04f), V(1.3f, 2.3f, 0.06f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE2A8")), V(0, 1.5f, 0.0f), V(1.0f, 1.3f, 0.02f));
            k.Box(Pt(signHex, 0.4f), V(0, 3.05f, 0.9f), V(w - 0.6f, 0.12f, 1.9f), Quaternion.Euler(-12, 0, 0), Vector2.one * 0.5f);
            k.Box(Pt(signHex, 0.4f), V(0, h - 0.5f, 0.08f), V(Mathf.Min(w - 1.5f, 9), 0.9f, 0.1f));
            k.Build(g, "Shop", true, true); var l = lit.Build(g, "Shop light", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            if (name != null) Sign(g.TransformPoint(V(0, h - 0.5f, 0.16f)), yaw, name.ToUpperInvariant(), "#F4F1EA", Mathf.Min(w - 2, 8.5f), 0.7f, g);
            var c0 = g.TransformPoint(V(-hw, 0, -d)); var c1 = g.TransformPoint(V(hw, 0, 0));
            var r0 = Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z));
            Solids.Add(r0); Map.Add((r0, MapBlock, 3)); Roofs.Add((r0, h)); Sightline.Add(g.gameObject);
        }

        IEnumerator SaltwaterFar(Transform holder)
        {
            // The diner: a chrome car with a barrel roof, a red band, a long lit window and a neon sign on top.
            {
                var g = new GameObject("Saltwater Diner").transform; g.SetParent(holder, false); g.position = SaltwaterDiner;
                var k = new Kit { Chart = true }; var lit = new Kit(); var chrome = Shapes.Mat(Shapes.Hex("#D9DEE3"), 0.92f); var red = Pt("#C8322E", 0.5f); var cream = Pt("#F4EEDC", 0.4f);
                const float W = 20, D = 7, H = 3.6f;
                k.Box(chrome, V(0, H / 2, 0), V(W, H, D), 0, 0.5f, false, false);
                k.Tube(cream, V(-W / 2, H, 0), V(W / 2, H, 0), D / 2 + 0.05f, 24, true);
                k.Box(chrome, V(0, H, 0), V(W + 0.02f, 0.02f, D + 0.12f));
                foreach (var z in new[] { -D / 2 - 0.04f, D / 2 + 0.04f }) { k.Box(red, V(0, 0.8f, z), V(W, 0.35f, 0.04f)); k.Box(red, V(0, 3.0f, z), V(W, 0.2f, 0.04f)); }
                for (float x = -W / 2 + 1.1f; x < W / 2 - 0.8f; x += 1.6f) { k.Box(Pt("#1E2A33", 0.9f), V(x, 2.0f, -D / 2 - 0.05f), V(1.35f, 1.2f, 0.04f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE6B0")), V(x, 2.0f, -D / 2 + 0.02f), V(1.3f, 1.15f, 0.02f)); }
                k.Box(chrome, V(-3, 1.5f, -D / 2 - 1.2f), V(3.2f, 3.0f, 2.4f)); k.Box(Pt("#1E2A33", 0.9f), V(-3, 1.25f, -D / 2 - 2.42f), V(1.4f, 2.3f, 0.04f));
                k.Box(Pt("#2B2D30", 0.5f), V(0, 0.2f, 0), V(W + 0.4f, 0.4f, D + 0.4f));
                k.Box(Pt("#2B2D30", 0.5f), V(0, H + 4.2f, 0), V(9.5f, 2.0f, 0.4f)); foreach (int e in new[] { -1, 1 }) k.Box(Pt("#8A939C", 0.6f), V(e * 3.5f, H + 2.6f, 0), V(0.2f, 1.6f, 0.2f));
                lit.Box(Shapes.Glow(Shapes.Hex("#FF3B6B")), V(0, H + 4.2f, -0.22f), V(9.1f, 0.08f, 0.02f)); lit.Box(Shapes.Glow(Shapes.Hex("#FF3B6B")), V(0, H + 5.15f, -0.22f), V(9.1f, 0.08f, 0.02f));
                k.Build(g, "Diner", true, true); var l = lit.Build(g, "Diner light", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
                Sign(g.TransformPoint(V(0, H + 4.2f, -0.25f)), 180, "SALTWATER DINER", "#2B2D30", 8.8f, 1.4f, g);
                var r0 = Rect.MinMaxRect(SaltwaterDiner.x - W / 2, SaltwaterDiner.z - D / 2 - 2.5f, SaltwaterDiner.x + W / 2, SaltwaterDiner.z + D / 2);
                Solids.Add(r0); Map.Add((r0, MapBlock, 3)); Roofs.Add((r0, H)); Sightline.Add(g.gameObject);
                Look.Ground(holder, Rect.MinMaxRect(SaltwaterDiner.x - 16, SaltwaterZ + 6, SaltwaterDiner.x + 16, SaltwaterDiner.z - D / 2 - 2.6f), 0.008f, Surf.Get("asphalt", "#3A3C3F"), "Diner lot");
            }
            yield return null;
            // The motor inn: a long single-storey row of rooms round a lot, and its sign on a pole.
            {
                var g = new GameObject("Saltwater Motor Inn").transform; g.SetParent(holder, false); g.position = V(1370, 0, SaltwaterZ + 22);
                var k = new Kit { Chart = true }; var lit = new Kit(); var wall = Surf.Get("stucco", "#E8D3AC", 0.7f); var trim = Pt("#F4F1EA", 0.4f);
                const float W = 34, D = 9, H = 3.4f;
                k.Box(wall, V(0, H / 2, D / 2), V(W, H, D), 0, 0.5f, true, false); k.Box(trim, V(0, H + 0.25f, D / 2), V(W + 0.3f, 0.5f, D + 0.3f), 0, 0.5f, true, false);
                k.Box(Pt("#2F7A8C", 0.4f), V(0, H - 0.1f, -1.0f), V(W, 0.15f, 2.2f));
                for (float x = -W / 2 + 0.2f; x <= W / 2; x += 3.4f) k.Box(trim, V(x, (H - 0.2f) / 2, -2.0f), V(0.14f, H - 0.2f, 0.14f));
                int room = 1;
                for (float x = -W / 2 + 1.7f; x < W / 2 - 1; x += 3.4f, room++)
                {
                    k.Box(Pt(room % 2 == 0 ? "#2F7A8C" : "#C8322E", 0.4f), V(x - 0.7f, 1.05f, -0.04f), V(0.95f, 2.1f, 0.06f));
                    k.Box(Pt("#22303A", 0.9f), V(x + 0.7f, 1.55f, -0.04f), V(1.1f, 1.0f, 0.05f)); if (room % 3 != 0) lit.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), V(x + 0.7f, 1.55f, -0.0f), V(1.0f, 0.9f, 0.02f));
                }
                k.Build(g, "Motel", true, true); var l = lit.Build(g, "Motel light", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
                var p = new Kit(); var lp = new Kit();
                p.Tube(Pt("#8A939C", 0.6f), V(-W / 2 - 4, 0, -14), V(-W / 2 - 4, 8, -14), 0.18f, 10); p.Box(Pt("#2F7A8C", 0.5f), V(-W / 2 - 4, 8.6f, -14), V(0.5f, 3.2f, 5.0f));
                lp.Box(Shapes.Glow(Shapes.Hex("#FF4A3A")), V(-W / 2 - 3.73f, 6.8f, -14), V(0.02f, 0.5f, 3.2f));
                p.Build(g, "Motel sign", true, true); var ls = lp.Build(g, "Vacancy", false, true); if (ls != null) foreach (var r in ls.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
                Sign(g.TransformPoint(V(-W / 2 - 3.73f, 8.8f, -14)), 90, "MOTOR INN", "#2F7A8C", 4.6f, 1.6f, g);
                Sign(g.TransformPoint(V(-W / 2 - 3.72f, 6.8f, -14)), 90, "VACANCY", "#FF4A3A", 3.0f, 0.5f, g);
                var r0 = Rect.MinMaxRect(1370 - W / 2, SaltwaterZ + 22, 1370 + W / 2, SaltwaterZ + 22 + D); Solids.Add(r0); Map.Add((r0, MapBlock, 3)); Roofs.Add((r0, H)); Sightline.Add(g.gameObject);
                Solids.Add(new Rect(1370 - W / 2 - 4.3f, SaltwaterZ + 7.7f, 0.6f, 0.6f));
                Look.Ground(holder, Rect.MinMaxRect(1370 - W / 2, SaltwaterZ + 6, 1370 + W / 2, SaltwaterZ + 20), 0.008f, Surf.Get("asphalt", "#3A3C3F"), "Motel lot");
            }
            yield return null;
            FlatShop(holder, V(1325, 0, SaltwaterZ - 7.5f), 0, 12, 9, 4.2f, "#8FA0A6", "Salty's Bait & Tackle", "#24457A");
            FlatShop(holder, V(1345, 0, SaltwaterZ - 7.5f), 0, 10, 9, 4.2f, "#F0E6D2", "Shell Gift Shop", "#2D9C8A");
            yield return null;
            TruckStop(holder, SaltwaterTrucks, "Saltwater Truck Stop", false);
            yield return null;
            // The big roadside sign at the Coast Highway.
            {
                var k = new Kit(); var lit = new Kit(); var g = new GameObject("Saltwater sign").transform; g.SetParent(holder, false); g.position = V(1268, 0, SaltwaterZ + 9);
                foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#8A939C", 0.6f), V(e * 2.2f, 0, 0), V(e * 2.2f, 7.5f, 0), 0.16f, 10);
                k.Box(Pt("#24457A", 0.5f), V(0, 8.4f, 0), V(6.6f, 2.4f, 0.4f)); lit.Box(Shapes.Glow(Shapes.Hex("#F7F3E8")), V(0, 7.0f, 0.22f), V(6.0f, 0.06f, 0.02f));
                k.Build(g, "Sign", true, true); lit.Build(g, "Sign light", false, true);
                Sign(V(1268, 8.4f, SaltwaterZ + 9.22f), 0, "SALTWATER JUNCTION", "#24457A", 6.2f, 1.6f, g);
                Solids.Add(new Rect(1265.5f, SaltwaterZ + 8.6f, 5, 0.8f));
            }
            Pins.Add((new Vector2(1360, SaltwaterZ), Shapes.Hex("#24457A"), "Saltwater Junction"));
            Pins.Add((new Vector2(SaltwaterDiner.x, SaltwaterDiner.z), Shapes.Hex("#C8322E"), "Saltwater Diner"));
        }

        IEnumerator SaltwaterNear(Transform holder)
        {
            var n = new Kit { Chart = true };
            // Picnic tables beside the diner, newspaper boxes by its door, an ice chest outside the bait shop.
            var wood = Surf.Get("timber", "#94744F", 0.8f);
            for (int i = 0; i < 3; i++)
            {
                var t = SaltwaterDiner + V(12.5f, 0, -1 + i * 3);
                for (int p = 0; p < 5; p++) n.Box(wood, t + V(-0.4f + p * 0.2f, 0.76f, 0), V(0.18f, 0.05f, 2.0f), 90, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) n.Box(wood, t + V(0, 0.45f, e * 0.85f), V(2.0f, 0.05f, 0.3f), 0, 0.5f, true, true);
                n.Cyl(Pt("#C8322E", 0.4f), t + V(0, 0.79f, 0), 0.03f, 2.0f, 6); n.Dome(Pt(i % 2 == 0 ? "#F4F1EA" : "#C8322E", 0.4f), t + V(0, 2.4f, 0), 1.3f, 0.5f, 10, 2);
            }
            foreach (var (dx, hex) in new[] { (-5.2f, "#2D6CDF"), (-4.4f, "#F2C230"), (-1.0f, "#C8322E") }) { var b = SaltwaterDiner + V(dx, 0, -6.4f); n.Box(Pt(hex, 0.4f), b + V(0, 0.55f, 0), V(0.5f, 1.1f, 0.45f)); n.Box(Pt("#1E2A33", 0.8f), b + V(0, 0.85f, -0.23f), V(0.38f, 0.28f, 0.02f)); }
            var ice = V(1325 + 4.6f, 0, SaltwaterZ - 6.4f); n.Box(Pt("#F4F1EA", 0.5f), ice + V(0, 0.65f, 0), V(1.6f, 1.3f, 0.8f)); n.Box(Pt("#2D6CDF", 0.5f), ice + V(0, 1.0f, 0.41f), V(1.2f, 0.32f, 0.02f));
            yield return null;
            // Gulls' perches: bollards along the lots, and a phone booth by the motel office.
            for (float x = 1280; x < 1490; x += 6) if (x < 1395 || x > 1415) n.Cyl(Pt("#F2C230", 0.5f), V(x, 0, SaltwaterZ + 5.4f), 0.11f, 0.8f, 8);
            var ph = V(1370 - 17 - 6, 0, SaltwaterZ + 12); n.Box(Pt("#8A939C", 0.6f), ph + V(0, 1.15f, 0), V(0.9f, 2.3f, 0.9f)); n.Box(Pt("#1E2A33", 0.9f), ph + V(0, 1.2f, -0.46f), V(0.7f, 1.6f, 0.02f));
            n.Build(holder, "Saltwater bits", true, true);
        }
    }
}
