using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The street doesn't stop when you close the app. Up to 12 real hours while you're away,
    /// your corner dealers, Maple dealers and runners keep selling from your stash, and your
    /// businesses keep washing dirty cash. When you come back, a picture recap shows who sold
    /// what and how far your stock went down. The game clock itself doesn't jump.
    public partial class Life
    {
        const float AwayCapHours = 12f, AwayMinMinutes = 10f;
        long awayFrom = -1, awayCounted;

        static long UnixNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// Called once the world is built, and when the app comes back from the background.
        IEnumerator AwayCheck(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            long from = awayFrom > 0 ? awayFrom : Save.lastSeen;
            awayFrom = -1;
            if (from <= 0 || Shooting || from <= awayCounted) yield break;
            awayCounted = UnixNow;   // never count the same time away twice
            float hours = (UnixNow - from) / 3600f;
            if (hours * 60 < AwayMinMinutes) yield break;
            AwayCatchUp(Mathf.Min(hours, AwayCapHours), hours > AwayCapHours);
        }

        class AwaySeller { public string Name, Where; public int Bags, Cash, Seed; }

        void AwayCatchUp(float hours, bool capped)
        {
            if (!Save.dealOn || Save.kingpinMode && Save.corners.Count == 0) { AwayLaunder(hours, null); return; }
            var before = (int[])Save.dealStock.Clone();
            var sellers = new List<AwaySeller>();
            int dirtyIn = 0;
            float days = hours / 4f;   // 12 hours away = 3 days of street business

            // Everyone who sells while you're away, and how much of each product they'd move.
            // When the stash can't cover it all, each product is shared out fairly between them.
            var jobs = new List<(AwaySeller s, int[] want, float[] price, CityCorner corner)>();
            foreach (var c in Save.corners)
            {
                int w = CornerWorkers(c);
                if (w == 0) continue;
                var m = Markets.Find(x => x.Crew == c.crew);
                if (m == null) continue;
                var want = new int[Goods.Length]; var price = new float[Goods.Length];
                foreach (int g in CornerLanes()) { want[g] = Mathf.RoundToInt(CornerQty(m) * w * (g == m.Likes ? 1.5f : 1f) * days); price[g] = StreetPrice(g, m.At) * DealerShare; }
                string who = c.dealer != "" ? c.dealer : CornerDealerPool[m.Crew.Length % CornerDealerPool.Length];
                if (w > 1) who += " +" + (w - 1);
                jobs.Add((new AwaySeller { Name = who, Where = m.Place, Seed = who.Length * 13 + who[0] }, want, price, c));
            }
            // Maple dealers and runners work the blocks.
            var maple = new List<string>(Save.dealerNames);
            for (int i = 0; i < Save.runners; i++) maple.Add(RunnerName(i));
            foreach (var who in maple)
            {
                bool dealer = Save.dealerNames.Contains(who);
                var want = new int[Goods.Length]; var price = new float[Goods.Length];
                foreach (int g in StreetLanes()) { want[g] = Mathf.RoundToInt((dealer ? 24 : 10) * days); price[g] = Goods[g].sell * (dealer ? DealerShare : 0.5f) * BrandMult; }
                jobs.Add((new AwaySeller { Name = who, Where = dealer ? "Maple block" : "Runner", Seed = who.Length * 13 + who[0] }, want, price, null));
            }
            for (int g = 0; g < Goods.Length; g++)
            {
                int total = 0; foreach (var j in jobs) total += j.want[g];
                if (total == 0) continue;
                float share = Mathf.Min(1f, Save.dealStock[g] / (float)total);
                BrandSold(g, Mathf.RoundToInt(total * share));
                foreach (var j in jobs)
                {
                    int n = Mathf.Min(Save.dealStock[g], Mathf.FloorToInt(j.want[g] * share));
                    Save.dealStock[g] -= n;
                    int cash = Mathf.RoundToInt(n * j.price[g]);
                    j.s.Bags += n; j.s.Cash += cash;
                    if (j.corner != null) { j.corner.today += n; j.corner.todayPay += cash; }
                }
            }
            foreach (var j in jobs) if (j.s.Bags > 0) { sellers.Add(j.s); dirtyIn += j.s.Cash; }
            if (dirtyIn > 0) DirtyEarn(dirtyIn);
            int sold = 0; foreach (var s in sellers) sold += s.Bags;
            Save.dealSales += sold;
            Save.heat = Mathf.Min(100, Save.heat + sellers.Count * 0.5f * days);
            AwayLaunder(hours, null);
            if (!Shooting) Save.Write();
            if (sellers.Count > 0 || washedAway > 0) ShowAwayRecap(hours, capped, before, sellers, dirtyIn);
        }

        int washedAway;
        void AwayLaunder(float hours, object _)
        {
            washedAway = 0;
            int wash = Mathf.Min(Save.dirty, Mathf.RoundToInt(CleanPerNight * hours / 12f));
            if (wash <= 0) return;
            Save.dirty -= wash; Save.money += wash; Save.laundered += wash;
            washedAway = wash;
        }

        void ShowAwayRecap(float hours, bool capped, int[] before, List<AwaySeller> sellers, int dirtyIn)
        {
            Hud.CloseModal();
            int h = Mathf.FloorToInt(hours), mins = Mathf.RoundToInt((hours - h) * 60);
            var card = Hud.OpenModal("While you were away", new Vector2(1240, 800), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            // Totals across the top.
            string away = (h > 0 ? h + " h " : "") + mins + " min" + (capped ? " (12 h max)" : "");
            PicStatBig(body, 0, "crescent-moon", away, "away");
            PicStatBig(body, 310, "money-bag", "+$" + dirtyIn.ToString("N0"), "dirty cash in");
            int sold = 0; foreach (var s in sellers) sold += s.Bags;
            PicStatBig(body, 620, "package", sold.ToString("N0"), "bags sold");
            PicStatBig(body, 930, "soap", "$" + washedAway.ToString("N0"), "laundered");

            // Who sold: face cards.
            for (int i = 0; i < sellers.Count && i < 10; i++)
            {
                var s = sellers[i];
                float x = i % 5 * 244, y = 126 + i / 5 * 128;
                var c = Hud.Card(s.Name, body, new Color(1, 1, 1, 0.08f));
                Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(232, 118));
                NameFace(c.transform, new Vector2(8, -12), 64, s.Name, s.Seed, "#5E4B8B");
                var n = Ui.Label("Name", c.transform, s.Name, 18, Color.white, true, TextAnchor.UpperLeft);
                Hud.Fit(n, 12);
                Ui.Place(n.rectTransform, TopLeft, TopLeft, new Vector2(80, -8), new Vector2(146, 24));
                var w = Ui.Label("Where", c.transform, s.Where, 13, Hud.Muted, false, TextAnchor.UpperLeft);
                Hud.Fit(w, 10);
                Ui.Place(w.rectTransform, TopLeft, TopLeft, new Vector2(80, -32), new Vector2(146, 20));
                var b = Ui.Label("Bags", c.transform, s.Bags + " bags", 17, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(b.rectTransform, TopLeft, TopLeft, new Vector2(80, -54), new Vector2(146, 22));
                var m = Ui.Label("Cash", c.transform, "+$" + s.Cash.ToString("N0"), 18, Hud.Mint, true, TextAnchor.UpperLeft);
                Ui.Place(m.rectTransform, TopLeft, TopLeft, new Vector2(80, -80), new Vector2(146, 24));
            }
            if (sellers.Count == 0) PicLine(body, new Vector2(0, -140), 1180, "sleeping-face", "Nobody was out selling. Put dealers on corners to earn while you're away.", 18, Hud.Muted);

            // Stock: product cards with how far each one went down.
            float sy = 400;
            int shown = 0, count = 0;
            for (int g = 0; g < Goods.Length; g++) if (before[g] > 0 || Save.dealStock[g] > 0) count++;
            float step = Mathf.Min(136, 1180f / Mathf.Max(1, count));
            for (int g = 0; g < Goods.Length; g++)
            {
                if (before[g] == 0 && Save.dealStock[g] == 0) continue;
                float x = shown * step;
                var c = Hud.Card(Goods[g].name, body, new Color(1, 1, 1, Save.dealStock[g] == 0 ? 0.04f : 0.08f));
                Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, -sy), new Vector2(step - 8, 196));
                Hud.Art(c.transform, ActIcons.Card(Goods[g].name, "stash"), new Vector2(0, 50), 70);
                var nm = Ui.Label("Name", c.transform, Goods[g].name, 15, Color.white, true);
                Hud.Fit(nm, 11);
                Ui.Place(nm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(120, 20));
                int lost = before[g] - Save.dealStock[g];
                var d = Ui.Label("Delta", c.transform, lost > 0 ? "-" + lost : "0", 22, lost > 0 ? Hud.Coral : Hud.Muted, true);
                Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(120, 28));
                // A bar of what's left out of what you had.
                var track = Ui.Panel("Track", c.transform, new Color(1, 1, 1, 0.12f), false, 0f);
                Ui.Place(track.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(step - 30, 10));
                var fill = Ui.Panel("Fill", track.transform, Save.dealStock[g] == 0 ? Hud.Coral : Hud.Mint, false, 0f);
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(before[g] == 0 ? 0 : Mathf.Clamp01(Save.dealStock[g] / (float)before[g]), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                var left = Ui.Label("Left", c.transform, Save.dealStock[g] == 0 ? "Out!" : Save.dealStock[g] + " left", 14, Save.dealStock[g] == 0 ? Hud.Coral : Hud.Muted, true);
                Ui.Place(left.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(120, 20));
                shown++;
            }
            var ok = Hud.Pill(body, "Restock", Hud.Mint, Hud.Ink, 22, () => { Hud.CloseModal(); OrderStock(); });
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(220, 64));
            var close = Hud.Pill(body, "Nice", new Color(1, 1, 1, 0.14f), Color.white, 22, Hud.CloseModal);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-236, 0), new Vector2(180, 64));
            Sfx("jingle_money", 0.6f);
        }

        void PicStatBig(RectTransform body, float x, string icon, string value, string label)
        {
            var c = Hud.Card(label, body, new Color(1, 1, 1, 0.08f));
            Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, 0), new Vector2(296, 110));
            Hud.Art(c.transform, ActIcons.Art(icon) ?? ActIcons.Art("money-bag"), new Vector2(-104, 0), 70);
            var v = Ui.Label("Value", c.transform, value, 28, Hud.Gold, true, TextAnchor.UpperLeft);
            Hud.Fit(v, 14);
            Ui.Place(v.rectTransform, TopLeft, TopLeft, new Vector2(96, -18), new Vector2(194, 40));
            var l = Ui.Label("Label", c.transform, label, 16, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, TopLeft, TopLeft, new Vector2(96, -62), new Vector2(194, 24));
        }

        // ---------- Screenshot tour ----------

        IEnumerator AwayShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.dealOn = true; Save.stash = true; Save.cartel = true; Save.dealSales = 2000; Save.dirty = 80000;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.runners = 2; Save.dealerNames.Clear(); Save.dealerNames.Add("Nova");
            Save.dealStock = new[] { 80, 40, 120, 60, 200, 150, 400, 100, 50 };
            Save.corners.Clear();
            foreach (var m in Markets) if (m.City != "Maple" && Save.corners.Count < 4) Save.corners.Add(new CityCorner { crew = m.Crew, dealer = CornerDealerPool[Save.corners.Count] });
            AwayCatchUp(9.5f, false);
            yield return snap("744-while-away", 4.0f);
            Hud.CloseModal();
            Save.corners.Clear(); Save.dealerNames.Clear(); Save.runners = 0;
            Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
