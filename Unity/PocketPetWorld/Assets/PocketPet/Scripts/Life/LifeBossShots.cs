using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Test tour "boss": gets to every business and crew page the way a thumb does, by pressing the buttons that
    /// are on the screen, and counts the taps. Nothing here opens a page directly except the phone itself.
    public partial class Life
    {
        IEnumerator BossShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Check(string what, bool ok) { log.AppendLine((ok ? "ok    " : "WRONG ") + what); File.WriteAllText(Path.Combine(folder, "boss-report.txt"), log.ToString()); }
            // The button a word or a named thing belongs to, on the page that's open now.
            Button Find(string word)
            {
                var page = Hud.Root.Find("Modal") == null ? Hud.Root : Hud.Root.Cast<Transform>().Last(t => t.name == "Modal");
                foreach (var b in page.GetComponentsInChildren<Button>()) if (b.name == word) return b;
                foreach (var t in page.GetComponentsInChildren<Text>()) if (t.text == word || t.text.StartsWith(word + " ·")) { var b = t.GetComponentInParent<Button>(); if (b != null && b.transform.name != "Card" && b.transform.name != "Modal") return b; }
                return null;
            }
            IEnumerator Tap(params string[] words)
            {
                foreach (var w in words)
                {
                    var b = Find(w); Check("tap \"" + w + "\"", b != null); if (b == null) yield break;
                    try { b.onClick.Invoke(); } catch (Exception e) { Check(w + ": " + e, false); }
                    yield return null; yield return null;
                }
            }
            bool On(string title) => Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == title && t.fontSize >= 36);

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.minute = 15 * 60; Save.money = 48250; Save.dealOn = false;
            OpenPhone(); yield return snap("1140-phone-new", 2); yield return Tap("Businesses"); Check("a new game: My Businesses says what to buy", On("My Businesses")); yield return snap("1141-businesses-new", 2);

            Save.money = 9000000; Save.dirty = 160000; Save.day = 12;
            foreach (var id in new[] { "hotelf", "bolt", "coffee", "tiki", SwedenBiz[0], "bank" }) { if (E.Get(id) == null) BuyBiz(id); Hud.CloseModal(); }
            var rng = new System.Random(5);
            foreach (var b in E.owned)
            {
                b.evt = b.report = -1; b.lastProfit = 1200 + rng.Next(9000); b.weekRev = b.lastProfit * 6; b.lastCustomers = 180 + rng.Next(200); b.history.Clear();
                for (int i = 0; i < 14; i++) b.history.Add(b.lastProfit * (0.5f + (float)rng.NextDouble() * 0.7f) * (i == 5 ? -0.4f : 1));
            }
            var bolt = E.Get("bolt"); bolt.evt = 0; bolt.evtDay = 11; bolt.lastLost = 18; E.Get("hotelf").evt = 1; E.Get("hotelf").evtDay = 10; E.Get("bank").report = 0; foreach (var w in bolt.staff) w.wage = w.ask - 10;
            Save.dealOn = true; Save.dealSales = 60; Save.runners = 3; Save.runnerPacks = 75; Save.runBags = 86; Save.runCash = 9400; Save.dealerNames.Clear(); Save.dealerNames.Add("Tiny");
            for (int i = 0; i < 2; i++) Save.turf[i] = 1; for (int i = 0; i < 6; i++) Save.dealStock[i] = 20 + i * 7; Save.heat = 24;
            yield return null;

            // Decisions: phone, Decide, then every choice in a row without going anywhere.
            OpenPhone(); yield return snap("1142-phone", 2); Check("three decisions are waiting", EmpireBadge() == 3);
            yield return Tap("Decide"); yield return snap("1143-decide", 2);
            yield return Tap("Choice"); yield return snap("1144-decide-next", 2); yield return Tap("Choice", "Choice"); Check("three more taps and nothing is waiting", EmpireBadge() == 0 && On("My Businesses")); yield return snap("1145-all-done", 2);

            // One business, every part, and out again.
            bolt.evt = 3; yield return Tap(Ceo.Def("bolt").Name); Check("its own page opens", On(Ceo.Def("bolt").Name)); yield return snap("1146-business", 2);
            yield return Tap("Choice"); Check("decided on its own page", bolt.evt < 0 && On(Ceo.Def("bolt").Name)); yield return snap("1147-business-quiet", 2);
            int staff = bolt.staff.Count; yield return Tap("Hire the best"); Check("hired somebody in one tap", bolt.staff.Count == staff + 1); yield return Tap("Fair raises"); Check("everyone gets what they ask for", bolt.staff.All(w => w.wage >= w.ask)); yield return Tap("Train the team"); Check("workshop done", bolt.workshopDay == Save.day);
            foreach (var part in new[] { "Team", "Prices", "Supply", "Rival", "Grow" }) { yield return Tap(part); Check(part + " opens", ceoTab == Array.IndexOf(CeoTabs, part)); yield return snap("1148-" + part.ToLower(), 2); }
            string was = ceoId; yield return Tap("Next"); Check("the arrow goes to the next business", ceoId != was && ceoTab == 5);
            yield return Tap("My Places"); Check("My Places in one tap", On("My Places")); yield return snap("1149-places", 2);
            yield return Tap("Businesses", "Maple Trust Bank"); yield return Tap(Ceo.Def("bank").Special); yield return snap("1150-bank-own-page", 2);
            yield return Tap("My Businesses"); Check("and back to My Businesses", On("My Businesses"));

            // The crew.
            Save.heat = 0; Save.runners = 3; SetSpeed(0);   // nobody gets picked up in the middle of the test
            OpenPhone(); yield return snap("1151a-phone-crew", 9); yield return Tap("Crew"); Check("Crew opens", On("Crew")); Check("Lex and Mo are there", Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == "Lex") && Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == "Mo")); yield return snap("1151-crew", 9);
            yield return Tap("More bags"); Check("one tap and they carry 100", Save.runnerPacks == 100);
            yield return Tap("Runners"); Check("Runners", On("Runners")); yield return snap("1152-runners", 2);
            yield return Tap("Kingpin"); Check("Kingpin", On("Kingpin")); yield return snap("1153-kingpin-early", 2);
            Save.stash = Save.cartel = true; for (int i = 0; i < Save.turf.Length; i++) Save.turf[i] = 1; NewOrders(); Save.cartelTrust = 55;
            yield return Tap("Stash"); Check("Stash", On("Stash")); yield return snap("1154-stash", 2);
            yield return Tap("Kingpin"); yield return snap("1155-kingpin", 2); yield return Tap("Crew"); Check("back on Crew", On("Crew"));
            Save.runners = 1; OpenCrewApp(); yield return snap("1156-crew-hire", 9); string next = RunnerName(1); yield return Tap("Hire " + next); Check(next + " is hired in one tap", Save.runners == 2);
            Hud.CloseModal(); log.AppendLine("done"); File.WriteAllText(Path.Combine(folder, "boss-report.txt"), log.ToString());
        }
    }
}
