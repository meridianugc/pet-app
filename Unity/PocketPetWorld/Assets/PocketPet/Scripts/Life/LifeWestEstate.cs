using System;
using UnityEngine;

namespace PocketPet
{
    /// Buying, living in and renting out the homes of the West, and the front doors of the businesses there (WestEstate.cs has
    /// what and where they are).
    public partial class Life
    {
        static bool WestBiz(string id) => WestEstate.Biz(id) != null;
        static int WestNightly(int k) => Mathf.RoundToInt(WestEstate.Home(k).Price / 170f / 10) * 10;
        static bool WestStar(BizState b, BizDef d) => WestBiz(d.Id) && Has(b, 2);
        static float WestLift(BizState b, BizDef d) => !WestBiz(d.Id) ? 1 : (Has(b, 0) ? 1.15f : 1) * (Has(b, 1) ? 1.15f : 1);

        /// The doors, as soon as the land is laid out: they're there before the houses are drawn.
        void WireWestEstate(Abroad.Land land)
        {
            foreach (var site in Town.WestSites) { var t = MakeBizDoor(site, land.Root); if (t != null) t.Stand.y = 0; }
            foreach (var h in WestEstate.Homes)
            {
                int k = h.K; var d = new Aurelia.DoorSpot { Door = h.Door, Stand = h.Stand, Face = h.Face, Ok = true }; d.Stand.y = 0;
                var t = SpotThing(land.Root, "westhome" + k, h.Name, d, new Vector3(2.0f, 2.6f, 0.9f));
                t.Add(new Act { Name = "About this home", Minutes = 0, OnDone = l => l.Toast(l.WestHomeAbout(k)) });
                t.Add(new Act { Name = "Buy " + h.Name + " · $" + h.Price.ToString("N0"), Minutes = 5, Line = "I'll take it.", Blocked = s => s.westHomes[k] > 0 ? "It's yours" : !CanBuy(s, h.Price) ? ShortBy(s, h.Price) : null, OnDone = l => l.BuyWestHome(k) });
                t.Add(new Act { Name = "Sleep here tonight", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Lights out...", Done = "Good morning, " + h.City + ".", Blocked = s => WestHomeUse(s, k) });
                t.Add(new Act { Name = "Cook dinner", Minutes = 60, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 15f) }, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", Line = h.State == WestEstate.TX ? "Low and slow." : h.State == WestEstate.CO ? "Chili for a cold night." : "Fish tacos, extra lime.", Blocked = s => WestHomeUse(s, k) });
                t.Add(new Act { Name = "Have friends over · $300", Minutes = 150, Cost = 300, Main = Need.Social, Gain = 75, Also = new[] { (Need.Fun, 45f), (Need.Hunger, 40f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Come on in!", Blocked = s => WestHomeUse(s, k) });
                t.Add(new Act { Name = "Shower and freshen up", Minutes = 20, Main = Need.Hygiene, Gain = 70, Also = new[] { (Need.Bladder, 60f) }, Anim = "idle", Line = "Much better.", Blocked = s => WestHomeUse(s, k) });
                t.Add(new Act { Name = "Rent it to vacationers", Minutes = 1, Blocked = s => s.westHomes[k] == 0 ? "You don't own it" : s.westHomes[k] == 2 ? "Already rented out" : null, OnDone = l => l.LetWestHome(k, true) });
                t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => s.westHomes[k] != 2 ? "It isn't rented out" : null, OnDone = l => l.LetWestHome(k, false) });
                HomeDoorActs(t, h.Key);
            }
        }

        static string WestHomeUse(LifeSave s, int k) => s.westHomes[k] == 0 ? "You don't own it" : s.westHomes[k] == 2 ? "Vacationers are staying here (take it off the rental site first)" : null;

        string WestHomeAbout(int k)
        {
            var h = WestEstate.Home(k); int st = Save.westHomes[k]; string rent = "about $" + WestNightly(k).ToString("N0") + " a night.";
            return h.Name + ", " + h.City + ": " + h.About + " " + (st == 0 ? "$" + h.Price.ToString("N0") + ". Live in it, or rent it out for " + rent : st == 1 ? "Yours. A hidden stair goes down to your vault." : "Yours, rented to vacationers: " + rent);
        }

        void BuyWestHome(int k)
        {
            var h = WestEstate.Home(k); if (h == null || Save.westHomes[k] > 0 || !CanBuy(Save, h.Price)) return;
            PayBusiness(h.Price, h.Name); Save.westHomes[k] = 1; homeGaragesDirty = true;
            JustBought(h.Key); Dash.PinsChanged(); Sfx("jingle_skill", 0.7f); if (You != null) Burst(You.Head, Shapes.Hex("#E9C46A"));
            Toast(h.Name + " in " + h.City + " is yours! Sleep, cook and host there, or rent it to vacationers. There's a hidden stair down to your vault.");
        }

        void LetWestHome(int k, bool let)
        {
            if (Save.westHomes[k] == 0) return; Save.westHomes[k] = let ? 2 : 1; string name = WestEstate.Home(k).Name;
            Toast(let ? name + " is listed: about $" + WestNightly(k).ToString("N0") + " a night, paid every morning." : name + " is all yours again.");
        }

        /// Every morning at 9: rent from the western homes you've listed.
        void WestHomesTick()
        {
            if (Save.westHomes == null || Save.minute < 9 * 60 + 4 || Save.westPaidDay == Save.day) return;
            Save.westPaidDay = Save.day; int total = 0, nights = 0; bool weekend = Save.day % 7 == 0 || Save.day % 7 >= 5;
            for (int k = 1; k < Save.westHomes.Length; k++)
            {
                if (Save.westHomes[k] != 2 || UnityEngine.Random.value > (weekend ? 0.95f : 0.7f)) continue;
                total += Mathf.RoundToInt(WestNightly(k) * (weekend ? 1.3f : 1f)); nights++;
            }
            if (total <= 0) return; Save.money += total; Save.westTotal += total;
            Toast("Rentals out west: " + nights + (nights == 1 ? " home" : " homes") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        /// The state a place out west is in, for its own chip and flag in the phone; every other country goes by its own name.
        static string RegionOf(OwnPlace p) => p.Land != "west" ? Nation(p.Land) : p.Home != null ? WestEstate.Home(p.Home.K)?.State ?? WestEstate.CA : WestEstate.Biz(p.Key)?.State ?? WestEstate.CA;
        static string RegionName(string region) => region == WestEstate.CA ? "California" : region == WestEstate.TX ? "Texas" : region == WestEstate.CO ? "Colorado" : LandName(region);
        string RegionHere => Save.abroad == "west" ? StateAt("west", Flat2(You.transform.position)).ToLowerInvariant() : Nation(Save.abroad);
        static string WestCity(OwnPlace p) => p.Home != null ? WestEstate.Home(p.Home.K)?.City ?? "Point Dume, Malibu" : WestEstate.Biz(p.Key)?.City;

        static Color32 LoneStar(int x, int top, Color32 white, Color32 red, Color32 blue)
        {
            if (x >= 20) return top < 20 ? white : red; float dx = x - 10, dy = 20 - top, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg + 36, 72) - 36;
            return r < 8 * 0.31f / Mathf.Cos((36 - Mathf.Abs(a)) * Mathf.Deg2Rad) / Mathf.Max(0.31f, 0.31f + 0.69f * Mathf.Abs(a) / 36) ? white : blue;
        }
        static Color32 ColoradoFlag(int x, int top, Color32 white, Color32 red, Color32 blue, Color32 gold)
        {
            float dx = x - 25, dy = top - 19.5f, r = Mathf.Sqrt(dx * dx + dy * dy); if (r < 6.5f) return gold; if (r < 13 && !(dx > 0 && Mathf.Abs(dy) < dx * 0.62f)) return red; return top < 13 || top > 26 ? blue : white;
        }
    }
}
