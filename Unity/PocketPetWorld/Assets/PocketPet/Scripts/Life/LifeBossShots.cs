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
                    var under = b.targetGraphic as Image ?? b.GetComponent<Image>(); if (under != null && ThumbBlocked(under) is string over) Check("a finger reaches \"" + w + "\", but it lands on " + over, false);
                    try { b.onClick.Invoke(); } catch (Exception e) { Check(w + ": " + e, false); }
                    yield return null; yield return null;
                }
            }
            bool On(string title) => Hud.Covered && phoneTitle == title && Hud.Root.GetComponentsInChildren<Button>().Count(b => b.name.StartsWith("Phone ")) >= 6;

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.minute = 15 * 60; Save.money = 48250; Save.dealOn = false;
            OpenPhone(); yield return snap("1140-phone-new", 2); yield return Tap("Phone Business"); Check("a new game: Business says what to buy", On("My Businesses")); yield return snap("1141-businesses-new", 2);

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
            Check("the choices are right there", Find("Choice") != null);
            yield return Tap("Choice"); yield return snap("1144-decide-next", 2); yield return Tap("Choice", "Choice"); Check("three taps and nothing is waiting, still on Now", EmpireBadge() == 0 && On("Now")); yield return snap("1145-all-done", 2);

            // One business, every part, and out again.
            yield return Tap("Phone Business"); yield return snap("1145b-businesses", 2); bolt.evt = 3; E.Get("bank").report = 0; yield return Tap("Business tiki"); yield return snap("1145c-picked", 2); yield return Tap("Business bolt"); yield return snap("1145d-picked-decide", 2); yield return Tap("Choice"); Check("decided beside the photos, and the next one came up", bolt.evt < 0 && bossPick == "bank"); yield return Tap("Choice"); Check("that one too", EmpireBadge() == 0);
            bolt.evt = 3; yield return Tap("Business bolt", "Part Today"); Check("its own page opens", On(Ceo.Def("bolt").Name)); yield return snap("1146-business", 2);
            yield return Tap("Choice"); Check("decided on its own page", bolt.evt < 0 && On(Ceo.Def("bolt").Name)); yield return snap("1147-business-quiet", 2);
            int staff = bolt.staff.Count; yield return Tap("Hire the best"); Check("hired somebody in one tap", bolt.staff.Count == staff + 1); yield return Tap("Fair raises"); Check("everyone gets what they ask for", bolt.staff.All(w => w.wage >= w.ask)); yield return Tap("Train the team"); Check("workshop done", bolt.workshopDay == Save.day);
            foreach (var part in new[] { "Team", "Prices", "Supply", "Rival", "Grow" }) { yield return Tap(part); Check(part + " opens", ceoTab == Array.IndexOf(CeoTabs, part)); yield return snap("1148-" + part.ToLower(), 2); }
            string was = ceoId; yield return Tap("Next"); Check("the arrow goes to the next business", ceoId != was && ceoTab == 5);
            yield return Tap("Phone Go"); Check("Go in one tap", On("My Places")); yield return snap("1149-places", 2);
            yield return Tap("Phone Business", "Business bank", "Part Special"); yield return snap("1150-bank-own-page", 2);
            yield return Tap("Back"); Check("the arrow goes back to Business", On("My Businesses"));

            // The crew.
            Save.heat = 0; Save.runners = 3; SetSpeed(0);   // nobody gets picked up in the middle of the test
            OpenPhone(); yield return snap("1151a-phone-crew", 9); yield return Tap("Phone Street"); Check("Street opens", On("Street")); yield return snap("1151b-street", 2); yield return Tap("Crew"); Check("Crew opens", On("Crew")); Check("Lex and Mo are there", Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == "Lex") && Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == "Mo")); yield return snap("1151-crew", 9);
            yield return Tap("More bags"); Check("one tap and they carry 100", Save.runnerPacks == 100);
            yield return Tap("Corners"); Check("Corners", On("Street")); yield return snap("1152-runners", 2);
            yield return Tap("Kingpin"); Check("Kingpin", On("Kingpin")); yield return snap("1153-kingpin-early", 2);
            Save.stash = Save.cartel = true; for (int i = 0; i < Save.turf.Length; i++) Save.turf[i] = 1; NewOrders(); Save.cartelTrust = 55;
            yield return Tap("Stash"); Check("Stash", On("Stash")); yield return snap("1154-stash", 2);
            yield return Tap("Kingpin"); yield return snap("1155-kingpin", 2); yield return Tap("Crew"); Check("back on Crew", On("Crew"));
            Save.runners = 1; OpenCrewApp(); yield return snap("1156-crew-hire", 9); string next = RunnerName(1); yield return Tap("Hire " + next); Check(next + " is hired in one tap", Save.runners == 2);

            // Empty dealer spots: each says what it needs, and tapping it does that.
            bool Reads(string words) => Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text.Contains(words));
            bool Wheel(string title) => Hud.Dial != null && !Hud.Dial.Closing && Hud.Dial.Title == title;
            IEnumerator Press(string wedge) { yield return new WaitForSecondsRealtime(0.4f); Check("press \"" + wedge + "\" on the wheel", Hud.Dial != null && Hud.Dial.Press(wedge)); yield return null; yield return null; }
            IEnumerator Arrow() { yield return new WaitForSecondsRealtime(0.4f); Check("the arrow on the wheel", Hud.Dial != null && Hud.Dial.PressBack()); yield return null; yield return null; }
            Hud.CloseModal(); Save.runners = 3; Save.dealerNames.Clear(); Save.dirty = 160000; for (int i = 0; i < Save.turf.Length; i++) Save.turf[i] = i < 2 ? 1 : 0;
            OpenCrewApp(); yield return snap("1157-dealer-spots", 9); Check("the third spot asks for a block", Reads("Claim a block"));
            string star = RunnerName(1); yield return Tap("Add a dealer"); Check("the spot asks who", Wheel("Who moves up to dealer?")); yield return snap("1158-pick-dealer", 6);
            yield return Arrow(); Check("changing your mind goes back to Crew", On("Crew") && Save.dealerNames.Count == 0);
            int cash = Save.dirty; yield return Tap("Add a dealer"); yield return Press(star); Check(star + " is a dealer, for $15,000", Save.dealerNames.Contains(star) && Save.dirty == cash - PromotePrice); yield return Tap("Let's go");
            Check("back on Crew", On("Crew")); yield return snap("1159-one-dealer", 9);
            Save.runners = 0; Save.dirty = 0; Save.money = 100; OpenCrewApp(); yield return new WaitForSecondsRealtime(4); yield return Tap("Hire a runner"); yield return new WaitForSecondsRealtime(0.6f);
            var said = Hud.Root.Find("Toast"); Check("the reason shows over the page", said != null && said.gameObject.activeInHierarchy && said.GetSiblingIndex() > Hud.PageUp.GetSiblingIndex() && Reads("You need $600")); yield return snap("1160-says-why", 0.1f);
            Save.money = 9000000; Save.runners = 2; OpenCrewApp(); yield return null; yield return null; yield return Tap("Claim a block"); Check("a third block: the page closes and the line is on", !Hud.Covered && waypoint.HasValue);

            // Crew, Runners, a city, a spot, send somebody, and straight back to the page with Crew and Kingpin on it.
            Save.dirty = 160000; var spot = Markets.Find(m => m.City == "Palm Shores"); string place = SpotName(spot); int sent = CornerOf(spot) == null ? 0 : CornerWorkers(CornerOf(spot));
            OpenCrewApp(); yield return null; yield return Tap("Corners", "Palm Shores", "Spot " + place); Check("the wheel for " + place, Wheel(place)); yield return snap("1161-spot-wheel", 2);
            yield return Press(CornerOf(spot) == null ? "Claim it" : "Send a runner"); Check("one more runner there", CornerOf(spot) != null && CornerWorkers(CornerOf(spot)) == sent + 1 && Wheel(place)); yield return snap("1162-spot-wheel-after", 2);
            yield return Press("Back to the corners"); Check("one tap and it's the Runners page, still on Palm Shores", On("Street") && runnerCity == "Palm Shores"); yield return snap("1163-back-on-runners", 2);
            yield return Tap("Spot " + place); yield return Arrow(); Check("the arrow goes there too", On("Street") && runnerCity == "Palm Shores"); yield return Tap("Crew"); Check("and Crew is one tap from it", On("Crew"));
            yield return Tap("Kingpin"); CityDial("Palm Shores"); yield return snap("1164-city-wheel", 2); yield return Press("Runners"); Check("Runners from the Kingpin map", On("Street") && runnerCity == "Palm Shores");
            yield return Tap("Kingpin"); CityDial("Palm Shores"); yield return Arrow(); Check("and back to Kingpin", On("Kingpin"));

            // Every button from every main page, and every tab.
            SetSpeed(1); var pages = new[] { ("Now", "Now"), ("Go", "My Places"), ("Business", "My Businesses"), ("Street", "Street"), ("People", "People"), ("Me", "Me") };
            Save.italyHomes[0] = 1; Save.sportOwned = true; if (!Save.yachtsOwned.Contains(3)) Save.yachtsOwned.Add(3); Save.yachtSlip = 3; Save.carClaimed = true; OpenPhone(); yield return null; yield return null;
            foreach (var (a, _) in pages) foreach (var (b, want) in pages) { if (a == b) continue; yield return Tap("Phone " + a, "Phone " + b); if (!On(want)) Check(b + " from " + a, false); } Check("every button works from every page", true);
            for (int i = 1; i < 6; i++) foreach (var t in TabsOf(i))
            {
                yield return Tap("Phone " + pages[i].Item1); if (phoneTitle != t.Page) yield return Tap("Tab " + t.Name); yield return null; bool older = t.Page == "Skills" || t.Page == "Together"; Check("tab " + t.Name, Hud.Covered && Find("Phone Now") != null && (older || On(t.Page))); yield return snap("1170-" + pages[i].Item1.ToLower() + "-" + t.Page.ToLower().Replace(' ', '-'), t.Page is "People" or "Me" or "Rides" or "Crew" ? 7 : 2);
            }
            // Older screens keep the six buttons, and their arrow goes back where they were opened.
            yield return Tap("Phone Business", "Tab Money", "Bank"); Check("the bank keeps the six buttons", Hud.Covered && Find("Phone Go") != null && phoneSec == 2); yield return snap("1171-bank", 2);
            yield return Tap("Phone Go"); Check("and Go is one tap from it", On("My Places")); yield return Tap("Kind Boats"); Check("my boats", On("My Places") && Find("Place yacht3") != null); yield return snap("1172-boats", 2); yield return Tap("Kind All");

            // The taps Trenton was promised. Each starts from the phone being closed.
            IEnumerator Fresh() { Hud.CloseModal(); ClearWaypoint(false); Save.trip = ""; yield return null; yield return null; OpenPhone(); yield return null; yield return null; }
            You.Place(GateOf("", false), 0); yield return Fresh(); yield return snap("1173-now", 7); yield return Tap("Shortcut 0"); Check("home: phone, Take me home", !Hud.Covered && waypoint.HasValue);
            yield return Fresh(); yield return Tap("Phone Go", "Go yacht3"); Check("a yacht: phone, Go, its green button", !Hud.Covered && waypoint.HasValue);
            yield return Fresh(); string noCar = MyCarWhy; yield return Tap("Shortcut 1"); if (noCar == null) Check("the car: phone, Bring my car", !Hud.Covered && Arriving(MyCar)); else Check("the car can't come (" + noCar + "): Rides says why", On("Rides"));
            yield return Fresh(); yield return Tap("Phone Street", "Palm Shores", "Spot " + place); Check("a corner: phone, Street, the city, the spot", Wheel(place)); Hud.CloseMenu();
            yield return Fresh(); yield return Tap("Phone Business"); yield return Tap("Phone Street"); Check("from a business to the street in one tap", On("Street"));

            // Holding the phone: the quick wheel.
            bolt.evt = 0; Hud.CloseModal(); yield return null; yield return null; QuickDial(); yield return snap("1174-quick-wheel", 2); Check("the quick wheel", Wheel("Phone")); yield return Press("Decide"); Check("Decide goes straight to the choices", On("Now") && Find("Choice") != null);
            Hud.CloseModal(); ClearWaypoint(false); yield return null; yield return null; QuickDial(); yield return Press("Home"); Check("Home from the wheel", waypoint.HasValue);

            // The same pages on a phone with a camera cutout.
            Hud.TestNotch = 122; yield return Fresh(); yield return snap("1180-notch-now", 2); yield return Tap("Phone Go"); yield return snap("1181-notch-go", 2); yield return Tap("Tab Map"); yield return snap("1182-notch-map", 2); yield return Tap("Phone Business"); yield return snap("1183-notch-business", 2); yield return Tap("Tab Money", "Bank"); yield return snap("1184-notch-bank", 2); yield return Tap("Phone Street"); yield return snap("1185-notch-street", 2); Hud.TestNotch = 0;

            // Not dealing: no Street button, Together is there instead.
            Save.dealOn = false; yield return Fresh(); Check("no Street button when you don't deal", Find("Phone Street") == null && Find("Phone Together") != null); yield return snap("1175-now-no-deals", 7); yield return Tap("Phone Together"); yield return snap("1176-together", 2); yield return Tap("Phone Me"); Check("and out of it in one tap", On("Me"));
            Hud.CloseModal(); log.AppendLine("done"); File.WriteAllText(Path.Combine(folder, "boss-report.txt"), log.ToString());
        }
    }
}
