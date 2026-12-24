using UnityEngine;

namespace PocketPet
{
    /// The Golden Ace Casino &amp; Resort by Hawks Arena: a cream stone podium with gold bands, a hotel
    /// tower behind it, a gold porte-cochere over the drive with its ceiling lit, a marquee with
    /// chasing bulbs and a giant glowing ace of spades on the roof, a fountain on the forecourt,
    /// palms, a red carpet, the valet stand and two black cars waiting.
    public partial class Town
    {
        void BayCasino(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 16) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); const float half = 22, deep = 22;
            var st = Tailored(8, "#E9DFC9", "#C9A24A", "#B9C7CC", 4.2f); var foot = b.R(-half, half, 0, deep);
            var gold = Sf("brushed", "#C9A24A", 0.8f); var dark = Pt("#14161A", 0.4f); var red = Pt("#9E1E2A", 0.25f);
            Material glow(string h) => Shapes.Glow(Shapes.Hex(h));
            var gaps = new[] { (-14f, 3.0f), (0f, 4.8f), (14f, 3.0f) }; BayGround(b, st, foot, half * 2, gaps, "#1E1A14"); BayBack(b, st, foot, seed);
            for (int i = 0; i < 3; i++) { int sd = seed + i; BayShop(b, new MainShop { Name = i == 1 ? "Golden Ace" : i == 0 ? "Ace Steakhouse" : "Lucky Bar", Color = s.Color, Kind = i == 1 ? "none" : i == 0 ? "diner" : "tap", Frame = "#1E1A14" }, gaps[i].Item1, gaps[i].Item2, 0, sd, 0, (q, glass, inside, w) => BayFit(i == 1 ? "none" : i == 0 ? "diner" : "tap", q, glass, inside, w, sd, s.Color)); }
            BayName(b, -14, 3.62f, -0.09f, "ACE STEAKHOUSE", "#F2DDB0", 5.6f, 0.46f); BayName(b, 14, 3.62f, -0.09f, "LUCKY BAR", "#F2DDB0", 5.6f, 0.46f);
            // Two floors of podium over the street rooms, gold bands, the cornice.
            Shaft(k, st, foot, ShopTall, 2, seed); float top = ShopTall + 2 * 4.2f;
            Belt(k, gold, foot, ShopTall - 0.1f, ShopTall + 0.12f, 0.16f); Belt(k, gold, foot, top - 0.3f, top - 0.1f, 0.18f);
            BayCornice(b, st, foot, top, seed);
            // The hotel tower, set back on the podium.
            var tower = b.R(-13, 13, 6, deep - 2); var tst = Tailored(8, "#EFE7D6", "#C9A24A", "#9FB4BE", 3.4f);
            Shaft(k, tst, tower, top, 11, seed + 3); float ttop = top + 11 * 3.4f; BayCornice(b, tst, tower, ttop, seed + 3, false, 1.4f);
            Belt(k, gold, tower, ttop - 0.4f, ttop - 0.1f, 0.2f);
            BayFile(foot, top + 1.2f); Solid(tower, ttop + 1.5f, MapBlock);
            // The giant ace on the roof of the tower, lit from inside.
            var ace = b.Pen(k, 0, 10, 0, ttop + 1.0f);
            ace.Box(Pt("#F6F1E4", 0.4f), 0, 4.4f, 0, 6.2f, 8.8f, 0.3f); ace.Box(gold, 0, 4.4f, -0.18f, 6.5f, 9.1f, 0.06f);
            ace.Box(glow("#FFF6E0"), 0, 4.4f, -0.22f, 5.9f, 8.5f, 0.02f);
            var ace2 = b.Pen(k, 0, 9.76f, 0, ttop + 5.2f);
            ace2.Ball(dark, -0.75f, 0, 0, 1.15f, 14); ace2.Ball(dark, 0.75f, 0, 0, 1.15f, 14); ace2.Box(dark, 0, 0.9f, 0, 1.6f, 1.6f, 0.2f); ace2.Box(dark, 0, -1.4f, 0, 0.5f, 1.6f, 0.2f);
            foreach (int e in new[] { -1, 1 }) { ace.Box(Pt("#9E1E2A", 0.3f), e * 2.2f, 7.6f, -0.24f, 0.7f, 0.9f, 0.02f); ace.Box(Pt("#9E1E2A", 0.3f), -e * 2.2f, 1.2f, -0.24f, 0.7f, 0.9f, 0.02f); }
            for (int i = 0; i < 4; i++) ace.Tube(Pt("#33373C", 0.5f), V(-2.6f + i * 1.75f, -1.0f, 0.3f), V(-2.6f + i * 1.75f, 2, 0.3f), 0.08f, 6);
            // The porte-cochere over the drive: a gold-edged slab on four columns, its ceiling glowing.
            var cano = b.Pen(k, 0, -6.4f, 0, 0);
            cano.Box(Pt("#EFE7D6", 0.4f), 0, 5.2f, 0, 18, 0.7f, 10.8f); cano.Box(gold, 0, 5.62f, 0, 18.2f, 0.16f, 11.0f); cano.Box(gold, 0, 4.82f, 0, 18.1f, 0.08f, 10.9f);
            cano.Box(glow("#FFF1D0"), 0, 4.82f, 0, 17.0f, 0.02f, 9.8f);
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) { cano.Cyl(gold, ex * 7.8f, 0, ez * 4.4f, 0.34f, 4.85f, 16); cano.Cyl(st.Stone, ex * 7.8f, 0, ez * 4.4f, 0.48f, 0.5f, 16); var at = cano.P(ex * 7.8f, 0, ez * 4.4f); Solids.Add(new Rect(at.x - 0.5f, at.z - 0.5f, 1, 1)); }
            BayName(b, 0, 6.3f, -11.9f, "GOLDEN ACE", "#FFE7A0", 10, 1.3f);
            // The marquee over the entrance: GOLDEN ACE CASINO in lights, chasing bulbs round it.
            var mq = b.Pen(k, 0, -0.5f, 0, ShopTall + 2.2f);
            mq.Box(dark, 0, 0, 0, 16, 3.2f, 0.6f); mq.Box(gold, 0, 0, -0.32f, 16.3f, 3.5f, 0.06f); mq.Box(Pt("#9E1E2A", 0.4f), 0, 0, -0.36f, 15.4f, 2.6f, 0.02f);
            BayName(b, 0, ShopTall + 2.5f, -0.9f, "GOLDEN ACE CASINO", "#FFE7A0", 14, 1.4f);
            BayName(b, 0, ShopTall + 1.45f, -0.9f, "SLOTS · BLACKJACK · ROULETTE · HIGH LIMIT", "#F6F1E4", 13, 0.42f);
            b.F.Details.Add(d =>
            {
                var bulb = glow("#FFE2A6");
                for (int i = 0; i < 46; i++) { float x = -7.9f + i * 0.35f; d.Dome(bulb, b.W(x, ShopTall + 2.2f + 1.62f, -0.88f), 0.07f, 0.07f, 6, 3); d.Dome(bulb, b.W(x, ShopTall + 2.2f - 1.62f, -0.88f), 0.07f, 0.07f, 6, 3); }
                for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) d.Dome(bulb, b.W(e * 7.95f, ShopTall + 2.2f - 1.4f + i * 0.35f, -0.88f), 0.07f, 0.07f, 6, 3);
                // A red carpet from the curb to the doors, brass posts and ropes.
                var q = b.Pen(d); q.Box(red, 0, 0.045f, -6, 3.2f, 0.01f, 12); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { q.Cyl(gold, e * 1.9f, 0, -1.5f - i * 1.9f, 0.05f, 0.95f, 8); q.Ball(gold, e * 1.9f, 1.0f, -1.5f - i * 1.9f, 0.08f, 8); if (i < 5) q.Tube(red, V(e * 1.9f, 0.85f, -1.5f - i * 1.9f), V(e * 1.9f, 0.85f, -3.4f - i * 1.9f), 0.03f, 5); }
                // The valet podium and two black cars at the curb.
                q.Box(Pt("#3A2A20", 0.4f), 4.2f, 0.55f, -3.0f, 0.7f, 1.1f, 0.5f); q.Box(gold, 4.2f, 1.12f, -3.0f, 0.76f, 0.04f, 0.56f);
                BayVan(d, b.W(-5.5f, 0.036f, -8.4f), b.Yaw + 90, "#121416", "#C9A24A"); BayVan(d, b.W(5.5f, 0.036f, -8.4f), b.Yaw + 90, "#121416", "#C9A24A");
            });
            // The forecourt: pale stone, a round fountain off to the side, palms down the drive.
            var g = new Kit(); g.Ground(Sf("slabs", "#D9D0BE"), b.R(b.X0 + 2, b.X1 - 2, -15.5f, 0), 0.034f); g.Build(root, "Casino forecourt", false, true);
            var fc = b.W(-16, 0, -8.5f);
            var fk = new Kit { Chart = true }; var stone = Sf("ashlar", "#E2D8C4");
            fk.Ring(stone, fc + Vector3.up * 0.04f, 3.4f, 0.6f, 32); fk.Ring(stone, fc + Vector3.up * 0.04f, 3.05f, 0.6f, 32, 0, 360, true);
            fk.Disc(Shapes.Mat(Shapes.Hex("#3E8FA8"), 0.95f), fc + Vector3.up * 0.5f, 3.1f, 32);
            fk.Cyl(stone, fc, 0.5f, 1.3f, 16, true, 0.5f, 0.3f); fk.Cyl(gold, fc + Vector3.up * 1.3f, 0.7f, 0.12f, 18, true, 0.5f, 0.7f);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; fk.Cyl(glow("#E8F6FF"), fc + new Vector3(Mathf.Cos(a) * 2.2f, 0.5f, Mathf.Sin(a) * 2.2f), 0.06f, 1.6f + (i % 2) * 0.8f, 6); }
            fk.Cyl(glow("#E8F6FF"), fc + Vector3.up * 1.4f, 0.12f, 3.2f, 8);
            fk.Build(root, "Casino fountain", true, true);
            Solids.Add(new Rect(fc.x - 3.5f, fc.z - 3.5f, 7, 7));
            foreach (float x in new[] { -21f, -11f, 11f, 21f }) Palm(b.W(x, 0, -13.5f), 9 + Mathf.Abs(x) % 3);
            BayDoor(s, b, 0, 0, foot);
            CloseFronts(b.F, k, s.Name);
        }
    }
}
