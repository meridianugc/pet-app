using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots of the action dial and the picture shops (OnlyShots "dial", 630-659).
    public partial class Life
    {
        IEnumerator DialShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            Save.day = 3; Save.minute = 10 * 60; Save.money = 64000;
            foreach (var t in townies) PlaceForNow(t, true);
            var center = new Vector2(Screen.width / 2f, Screen.height / 2f);

            // Around the house.
            You.Place(new Vector3(3, 0, 2), 30);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = new Vector3(3, 0, 2); Rig.Yaw = 30; Rig.Pitch = 50; Rig.Distance = 10;
            OpenSelfMenu(center);
            yield return snap("630-dial-you", 1.5f);
            Hud.CloseMenu();
            var fridge = Home.Things.Find(x => x.Id == "fridge") ?? Home.Things[0];
            OpenThingMenu(fridge, center);
            Hud.Dial.Preview(1);
            yield return snap("631-dial-fridge", 1.2f);
            Hud.CloseMenu();
            OpenThingMenu(Mochi.Spot, center);
            Hud.Dial.Preview(0);
            yield return snap("632-dial-mochi", 1.2f);
            Hud.CloseMenu();

            // People.
            var maya = townies.Find(x => x.P.Id == "maya");
            maya.B.met = true; maya.B.friend = 62; maya.B.romance = 60; maya.B.dating = true; maya.B.likes = 1 << 1; maya.B.facts = 2;
            OpenThingMenu(maya.Spot, center);
            Hud.Dial.Preview(4);
            yield return snap("633-dial-person", 1.2f);
            Hud.CloseMenu();
            OpenRomance(maya);
            yield return snap("634-dial-romance", 1.2f);
            OpenTopics(maya);
            yield return snap("635-dial-topics", 1.2f);
            AskDate(maya);
            Hud.Dial.Preview(2);
            yield return snap("636-dial-date", 1.2f);
            Hud.CloseMenu();
            Decide(Careers.Emails[0], s => { });
            Hud.Dial.Preview(0);
            yield return snap("637-dial-decision", 1.2f);
            Hud.CloseMenu();
            ResumeAfterDecision();

            // Business and the night side.
            Save.dealOn = true; Save.cartel = true; Save.dealSales = 400;
            OpenDrops();
            yield return snap("638-dial-drops", 1.2f);
            TicketMenu();
            yield return snap("639-dial-travel", 1.2f);
            Hud.CloseMenu();

            // Shops, apps and shelves.
            OpenVic();
            yield return snap("640-vic", 1.2f);
            OpenStash();
            yield return snap("641-stash", 1.2f);
            OpenPhone();
            yield return snap("642-phone", 1.2f);
            hustlePage = 0; OpenHustles();
            yield return snap("643-hustles", 1.2f);
            hustlePage = 2; OpenHustles();
            yield return snap("644-hustles-night", 1.2f);
            Save.permit = true;
            OpenOutfitters(0);
            yield return snap("645-guns", 2f);
            OpenOutfitters(2);
            yield return snap("646-ammo", 1.2f);
            OpenJobs();
            yield return snap("647-jobs", 1.2f);
            OpenUpgrades();
            yield return snap("648-builders", 1.2f);
            Hud.ShowSkills();
            yield return snap("649-skills", 1.2f);
            OpenPeople();
            yield return snap("650-people", 1.2f);
            Hud.CloseModal();

            // Your cars, photographed, and the floor buttons.
            Save.fleet.Add(new OwnedCar { model = 1, paint = "#2D6CDF", parts = new int[PerfParts.Length], kit = new int[10] });
            Save.fleet.Add(new OwnedCar { model = 4, paint = "#E2463A", parts = new int[PerfParts.Length], kit = new int[10] });
            if (InCar) ExitCar();
            OpenCarPicker(false);
            Hud.Dial?.Preview(1);
            yield return snap("651-your-cars", 3f);
            Hud.CloseMenu();
            EnterTower(2, 1);
            yield return new WaitForSecondsRealtime(3);
            OpenStairPicker();
            yield return snap("652-floors", 1.2f);
            Hud.CloseModal();
            LeaveTower();
            yield return new WaitForSecondsRealtime(2);

            // The second round: map, gun room, Realty, texts and the bank.
            mapFilter = "All"; OpenMap();
            yield return snap("653-map", 2f);
            mapFilter = "Fun"; PaintChips(); FillMapList(); ShowPicked(mapPlaces.Find(p => p.Name == "Maple Park"));
            yield return snap("654-map-fun", 1.5f);
            mapFilter = "All"; Hud.CloseModal(); mapPad = null;
            Save.guns.Clear(); for (int i = 0; i < 6; i++) { Save.guns.Add(i); } Save.gun = 2; Save.ammo[0] = 96;
            OpenGunWall();
            yield return snap("655-gun-wall", 2.5f);
            Save.dirty = 48000; Save.safeCash = 120000;
            for (int g = 0; g < Goods.Length; g++) { Save.dealStock[g] = 20 + g * 7; Save.safeStock[g] = g * 40; }
            OpenSafe();
            yield return snap("656-safe", 1.2f);
            OpenRealtyApp(0);
            yield return snap("657-realty-towers", 1.2f);
            R.office = true; R.officeLoan = 900000; R.officePay = 9000; R.lastOffice = 11200; R.paidDay = 2; R.total = 84000; R.lastNet = 2200; R.lastBiz = 1030;
            R.biz.Add("carwash"); R.biz.Add("laundromat");
            R.leases.Clear();
            for (int i = 0; i < 8; i++) R.leases.Add(new OfficeLease { floor = OfficeFloors[i], co = i * 2, rent = 1300 + i * 40, days = 12 + i * 5, term = 60, rel = 65, owed = i == 3 ? 2600 : 0 });
            OpenRealtyApp(0);
            yield return snap("658-realty-owned", 1.2f);
            OpenRealtyApp(1);
            yield return snap("659-realty-shops", 1.2f);
            OpenRealtyApp(2);
            yield return snap("660-realty-portfolio", 1.2f);
            OpenOfficeBooks();
            yield return snap("661-office-floors", 1.2f);
            var looking = Prospects();
            OpenProspects();
            yield return snap("662-prospects", 1.2f);
            if (looking.Count > 0) { OpenDeal(looking[0], -1); yield return snap("663-deal", 1.2f); }
            Hud.CloseModal();
            OpenRenegotiate(OfficeFloors[0]);
            Hud.Dial?.Preview(0);
            yield return snap("664-lease-dial", 1.2f);
            Hud.CloseMenu();
            Notify("shota", "Los Halcones", "\"Plane is up. Drop lands by the dunes tonight.\"", "Take me there", () => { }, 6, () => true, () => { });
            Notify("shotb", maya.P.Name, "\"Dinner at mine? I'm cooking.\"", "Head over", () => { }, 6, () => true, () => { });
            HideNotice(null);
            OpenMessages();
            yield return snap("665-messages", 2f);
            Save.billsDue = 420;
            OpenBank();
            yield return snap("666-bank", 1.2f);

            // Running a business.
            Save.money = 400000;
            foreach (var id in new[] { "bolt", "coffee" }) if (E.Get(id) == null) BuyBiz(id);
            var bolt = E.Get("bolt"); bolt.lastProfit = 3150; bolt.lastCustomers = 214; bolt.lastLost = 18; bolt.weekRev = 17400; bolt.report = 0;
            OpenEmpire();
            yield return snap("667-empire", 1.5f);
            OpenBizAbout("golf");
            yield return snap("668-business-about", 1.2f);
            string[] shot = { "669-ceo-overview", "670-ceo-staff", "671-ceo-prices", "672-ceo-supply", "673-ceo-rival", "674-ceo-growth" };
            for (int i = 0; i < shot.Length; i++) { OpenCeo("bolt", i); yield return snap(shot[i], 1.2f); }
            // Scrolled down the staff list, a redraw has to stay where it was.
            for (int i = 0; i < 8; i++) bolt.staff.Add(NewWorker(Ceo.Def("bolt"), new System.Random(40 + i), i % 3, 3, 9));
            OpenCeo("bolt", 1);
            yield return null;
            scrolls["CeoStaff"].content.anchoredPosition = new Vector2(0, 260);
            yield return snap("679-staff-scrolled", 2.5f);
            float was = scrolls["CeoStaff"].content.anchoredPosition.y;
            bolt.staff[6].wage += 10; Refresh();
            yield return snap("680-staff-after-raise", 1.5f);
            Debug.Log("PocketPet staff scroll before " + was + " after " + scrolls["CeoStaff"].content.anchoredPosition.y);
            // The special tabs of the six flagships.
            Save.money = 5000000; Save.dealOn = true;
            foreach (var id in new[] { "bank", "logistics", "lumen", "hawks", "keystone" }) if (E.Get(id) == null) BuyBiz(id);
            var bk = E.Get("bank");
            for (int i = 0; i < 2; i++) { var l = LoanApps(bk)[0]; bk.loans.Add(l); E.loanApps.Remove(l); }
            var ship = E.Get("logistics"); ship.trucks = 4;
            var first = ShipOffers(ship)[0]; ship.offers.Remove(first); ship.jobs.Add(first);
            var key = E.Get("keystone"); var won = Bids(key)[0]; key.offers.Remove(won); won.pay = won.cost * 5 / 4; key.jobs.Add(won);
            var lum = E.Get("lumen"); if (!Has(lum, 2)) lum.upgrades |= 4;
            foreach (var (id, name) in new[] { ("bank", "681-bank-loans"), ("logistics", "682-freight"), ("lumen", "683-lumen"), ("hawks", "684-hawks"), ("bolt", "685-franchise"), ("keystone", "686-bids") })
            {
                OpenCeo(id, 6);
                yield return snap(name, 3f);
            }
            OpenCeo("hawks", 6);
            yield return null;
            scrolls["HawksTab"].content.anchoredPosition = new Vector2(0, 400);
            yield return snap("687-hawks-agents", 2f);
            OpenCottageUps();
            yield return snap("675-cottage", 1.2f);
            R.apts = true; if (R.units.Count == 0) SeedUnits();
            OpenAptBooks();
            yield return snap("676-units", 1.2f);
            OpenDeal(2);
            yield return snap("677-buy-car", 1.5f);
            Save.flipModel = 1; Save.flipPaid = 4200; Save.flipCondition = 71;
            SellProject();
            yield return snap("678-car-offers", 1.2f);
            Hud.CloseModal();
        }
    }
}
