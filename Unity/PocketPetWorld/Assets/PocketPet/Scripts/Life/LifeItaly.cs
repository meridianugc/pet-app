using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 4, life in Italia: six Italian businesses (walk in, or buy and run them from home
    /// in the Empire app), six homes (Realty app, Italia tab: live in them, host, rent them to
    /// vacationers) with a hidden stair down to your one shared vault, café counters around
    /// town, and jobs: grape harvest, lemon picking, Arena tour guide and gondolier.
    public partial class Life
    {
        public static readonly string[] ItalyBiz = { "trattoria", "gelato", "cantina", "gondole", "hotelf", "moda" };
        static int ItalyNightly(int i) => Aurelia.HomePrice[i] / 180;
        Vector3? vaultReturn;   // where the vault stairs come out (a home abroad), null = the garage at home

        /// Hooks up Italia's doors, counters and jobs once the country is built.
        void WireItaly(Abroad.Land land)
        {
            Thing Make(string id, string title, Aurelia.DoorSpot d, Vector3 size)
            {
                var go = new GameObject(title);
                go.transform.SetParent(land.Root, false);
                go.transform.position = d.Door;
                go.transform.rotation = Quaternion.Euler(0, d.Face + 180, 0);
                var t = go.AddComponent<Thing>();
                t.Id = id; t.Title = title; t.Stand = d.Stand; t.Face = d.Face;
                var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0.3f); box.size = size;
                return t;
            }

            // The businesses use the same doors as every other business.
            foreach (var id in ItalyBiz)
            {
                var site = Town.Site(id);
                if (site == null || !Aurelia.Doors.TryGetValue(id, out var d) || !d.Ok) continue;
                site.Door = d.Door; site.Stand = d.Stand; site.Face = d.Face;
                MakeBizDoor(site, land.Root);
            }

            // The homes.
            for (int i = 0; i < Aurelia.HomeNames.Length; i++)
            {
                if (!Aurelia.Doors.TryGetValue("home" + i, out var d) || !d.Ok) continue;
                int k = i;
                string name = Aurelia.HomeNames[i];
                var t = Make("italyhome" + i, name, d, new Vector3(2.2f, 2.6f, 1.2f));
                var stand = d.Stand; float face = d.Face;
                t.Add(new Act { Name = "About this home", Minutes = 0, OnDone = l => l.Toast(l.ItalyHomeAbout(k)) });
                t.Add(new Act { Name = "Buy " + name + " · $" + Aurelia.HomePrice[i].ToString("N0"), Minutes = 5, Line = "Lo compro! I'll take it.", Blocked = s => s.italyHomes[k] > 0 ? "It's yours" : !CanBuy(s, Aurelia.HomePrice[k]) ? ShortBy(s, Aurelia.HomePrice[k]) : null, OnDone = l => l.BuyItalyHome(k) });
                t.Add(new Act { Name = "Sleep here tonight", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Buonanotte...", Done = "Buongiorno! Coffee on the terrace.", Blocked = s => ItalyHomeUse(s, k) });
                t.Add(new Act { Name = "Cook dinner on the terrace", Minutes = 60, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 15f) }, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", Line = "Fresh pasta, a little basil, done.", Blocked = s => ItalyHomeUse(s, k) });
                t.Add(new Act { Name = "Host friends for a long lunch · $300", Minutes = 150, Cost = 300, Main = Need.Social, Gain = 75, Also = new[] { (Need.Fun, 45f), (Need.Hunger, 40f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Salute! To long lunches.", Blocked = s => ItalyHomeUse(s, k) });
                t.Add(new Act { Name = "Shower and freshen up", Minutes = 20, Main = Need.Hygiene, Gain = 70, Also = new[] { (Need.Bladder, 60f) }, Anim = "idle", Line = "Much better.", Blocked = s => ItalyHomeUse(s, k) });
                t.Add(new Act { Name = "Rent it to vacationers", Minutes = 1, Blocked = s => s.italyHomes[k] == 0 ? "You don't own it" : s.italyHomes[k] == 2 ? "Already rented out" : null, OnDone = l => { l.Save.italyHomes[k] = 2; l.Toast(name + " is listed: about $" + ItalyNightly(k).ToString("N0") + " a night, paid every morning."); } });
                t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => s.italyHomes[k] != 2 ? "It isn't rented out" : null, OnDone = l => { l.Save.italyHomes[k] = 1; l.Toast(name + " is all yours again."); } });
                t.Add(new Act { Name = "Go down to the vault", Minutes = 0, Blocked = s => s.italyHomes[k] == 0 ? "You don't own it" : s.wanted > 0 ? "Not with the police watching" : null, OnDone = l => l.StartCoroutine(l.VaultFrom(stand)) });
            }

            // Counters around town.
            foreach (var (kind, d) in Aurelia.Counters)
            {
                if (!d.Ok) continue;
                var t = Make("counter" + kind + d.Door.x, CounterTitle(kind), d, new Vector3(2.2f, 2.4f, 1.2f));
                foreach (var a in CounterActs(kind)) t.Add(a);
            }

            // Jobs.
            if (Aurelia.Jobs.TryGetValue("harvest", out var hv))
            {
                var t = Make("harvest", "Val d'Oro vineyard", hv, new Vector3(2.4f, 2, 1.2f));
                t.Add(new Act { Name = "Pick grapes for the harvest · $160", Minutes = 240, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -25f), (Need.Hygiene, -20f) }, Trains = Skill.Fitness, Xp = 80, Anim = "pickup", Line = "Every bunch into the basket.",
                    Blocked = s => s.minute < 7 * 60 || s.minute > 15 * 60 ? "The pickers start between 7 AM and 3 PM" : s.harvestDay == s.day ? "One farm shift a day" : null,
                    OnDone = l => { l.Save.harvestDay = l.Save.day; l.Earn(160, "Grape harvest"); l.Toast("Giulia pays you $160 and hands you a bottle of last year's rosso. \"Brava! Come back tomorrow.\""); } });
                t.Add(new Act { Name = "Taste the new wine · $12", Minutes = 20, Cost = 12, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Social, 10f) }, Anim = "idle", Line = "Mm. That's the good stuff." });
            }
            if (Aurelia.Jobs.TryGetValue("lemons", out var lm))
            {
                var t = Make("lemons", "Lemon terraces", lm, new Vector3(2.4f, 2, 1.2f));
                t.Add(new Act { Name = "Pick lemons on the terraces · $120", Minutes = 180, Main = Need.Fun, Gain = 15, Also = new[] { (Need.Energy, -18f) }, Trains = Skill.Fitness, Xp = 60, Anim = "pickup", Line = "Biggest lemons I've ever seen.",
                    Blocked = s => s.minute < 7 * 60 || s.minute > 16 * 60 ? "Picking runs from 7 AM to 4 PM" : s.harvestDay == s.day ? "One farm shift a day" : null,
                    OnDone = l => { l.Save.harvestDay = l.Save.day; l.Earn(120, "Lemon picking"); l.Toast("Twelve crates of lemons. +$120, and a bottle of limoncello from the farmer."); } });
            }
            if (Aurelia.Jobs.TryGetValue("guide", out var gd))
            {
                var t = Make("guide", "Arena tours", gd, new Vector3(2.4f, 2, 1.2f));
                t.Add(new Act { Name = "Lead a tour of the Arena · $90 + tips", Minutes = 120, Main = Need.Social, Gain = 30, Also = new[] { (Need.Energy, -10f) }, Trains = Skill.Charisma, Xp = 90, Anim = "idle", Line = "Fifty thousand people sat right here...",
                    Blocked = s => s.minute < 9 * 60 || s.minute > 17 * 60 ? "Tours leave between 9 AM and 5 PM" : s.guideDay == s.day ? "One tour a day" : null,
                    OnDone = l => { l.Save.guideDay = l.Save.day; int tips = 20 + Mathf.RoundToInt(UnityEngine.Random.value * 40 * (1 + l.Save.skills[(int)Skill.Charisma] / 4f)); l.Earn(90 + tips, "Arena tour"); l.Toast("Your group loved it. $90 plus $" + tips + " in tips. Grazie mille!"); } });
            }
            if (Aurelia.Doors.TryGetValue("gondole", out var gn) && gn.Ok)
            {
                // The gondola office is also where the gondoliers sign on.
                var t = Make("gondolier", "Gondoliers' bench", new Aurelia.DoorSpot { Door = gn.Door + new Vector3(2.6f, 0, 0), Stand = gn.Stand + new Vector3(2.6f, 0, 0), Face = gn.Face, Ok = true }, new Vector3(1.6f, 2, 1));
                t.Add(new Act { Name = "Row a shift as a gondolier · $140 + tips", Minutes = 240, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, -22f) }, Trains = Skill.Fitness, Xp = 80, Anim = "idle", Line = "O sole mio...",
                    Blocked = s => s.minute < 9 * 60 || s.minute > 19 * 60 ? "Shifts start between 9 AM and 7 PM" : s.guideDay == s.day ? "One shift a day (you already worked today)" : null,
                    OnDone = l => { l.Save.guideDay = l.Save.day; int tips = 30 + Mathf.RoundToInt(UnityEngine.Random.value * 90); l.Save.gondolaTips += tips; l.Earn(140 + tips, "Gondola shift"); l.Toast("Six rides and a proposal on the grand canal. $140 plus $" + tips + " in tips."); } });
            }
        }

        static string CounterTitle(string kind) => kind == "espresso" ? "Espresso bar" : kind == "pizza" ? "Pizza al taglio" : kind == "spritz" ? "Spritz bar" : kind == "gelato" ? "Gelato counter" : "Granita stand";

        static IEnumerable<Act> CounterActs(string kind)
        {
            switch (kind)
            {
                case "espresso":
                    yield return new Act { Name = "Espresso at the bar · $2", Minutes = 5, Cost = 2, Main = Need.Energy, Gain = 14, Also = new[] { (Need.Fun, 4f) }, Anim = "idle", Line = "Un caffè, per favore.", Done = "Standing up at the bar, like a local." };
                    yield return new Act { Name = "Cappuccino and a cornetto · $5", Minutes = 15, Cost = 5, Main = Need.Hunger, Gain = 18, Also = new[] { (Need.Energy, 8f) }, Pose = Pose.Sit, Line = "Breakfast, the Italian way.", Blocked = s => s.minute > 11 * 60 ? "Nobody orders a cappuccino after 11. Try an espresso" : null };
                    break;
                case "pizza":
                    yield return new Act { Name = "Slice of pizza al taglio · $4", Minutes = 5, Cost = 4, Main = Need.Hunger, Gain = 30, Anim = "idle", Line = "Potato and rosemary. Trust me.", Done = "Crispy. Perfect." };
                    yield return new Act { Name = "Supplì and a soda · $5", Minutes = 5, Cost = 5, Main = Need.Hunger, Gain = 24, Also = new[] { (Need.Fun, 6f) }, Anim = "idle", Line = "The cheese pulls like a phone cord." };
                    break;
                case "spritz":
                    yield return new Act { Name = "Aperitivo spritz · $9", Minutes = 30, Cost = 9, Main = Need.Fun, Gain = 22, Also = new[] { (Need.Social, 14f), (Need.Hunger, 8f) }, Pose = Pose.Sit, Line = "Cin cin!", Blocked = s => s.minute < 16 * 60 ? "Aperitivo hour starts at 4 PM" : null };
                    yield return new Act { Name = "Chat with the locals", Minutes = 20, Main = Need.Social, Gain = 22, Trains = Skill.Charisma, Xp = 30, Anim = "idle", Line = "Ciao! Di dove sei?" };
                    break;
                case "gelato":
                    yield return new Act { Name = "Two scoops of gelato · $5", Minutes = 5, Cost = 5, Main = Need.Fun, Gain = 16, Also = new[] { (Need.Hunger, 10f) }, Anim = "idle", Line = "Pistachio and stracciatella.", Done = "Best gelato in the world." };
                    break;
                default:
                    yield return new Act { Name = "Lemon granita · $4", Minutes = 5, Cost = 4, Main = Need.Fun, Gain = 12, Also = new[] { (Need.Energy, 6f) }, Anim = "idle", Line = "Ice cold and so sour.", Done = "Tastes like the coast." };
                    yield return new Act { Name = "A little limoncello · $6", Minutes = 10, Cost = 6, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Social, 6f) }, Anim = "idle", Line = "Salute!" };
                    break;
            }
        }

        string ItalyHomeUse(LifeSave s, int k) => s.italyHomes[k] == 0 ? "You don't own it" : s.italyHomes[k] == 2 ? "Vacationers are staying here (take it off the rental site first)" : null;

        string ItalyHomeAbout(int k)
        {
            int st = Save.italyHomes[k];
            return Aurelia.HomeNames[k] + ": " + Aurelia.HomeAbout[k] + " "
                + (st == 0 ? "$" + Aurelia.HomePrice[k].ToString("N0") + ". Live in it, or rent it out for about $" + ItalyNightly(k).ToString("N0") + " a night."
                : st == 1 ? "Yours. A hidden stair goes down to your vault."
                : "Yours, rented to vacationers: about $" + ItalyNightly(k).ToString("N0") + " a night.");
        }

        void BuyItalyHome(int k)
        {
            if (Save.italyHomes[k] > 0 || !CanBuy(Save, Aurelia.HomePrice[k])) return;
            PayBusiness(Aurelia.HomePrice[k], Aurelia.HomeNames[k]);
            Save.italyHomes[k] = 1;
            Dash.PinsChanged();
            Sfx("jingle_skill", 0.7f);
            if (You != null) Burst(You.Head, Shapes.Hex("#E9C46A"));
            Toast(Aurelia.HomeNames[k] + " is yours! Sleep, cook and host there, or rent it to vacationers. There's a hidden stair down to your vault.");
        }

        /// Every morning at 9: rent from the Italian homes you've listed.
        void ItalyHomesPayout()
        {
            Save.italyPaidDay = Save.day;
            int total = 0, nights = 0;
            for (int i = 0; i < Save.italyHomes.Length; i++)
            {
                if (Save.italyHomes[i] != 2) continue;
                bool summer = Save.day % 7 == 0 || Save.day % 7 >= 5;   // weekends book up
                if (UnityEngine.Random.value > (summer ? 0.95f : 0.7f)) continue;
                total += Mathf.RoundToInt(ItalyNightly(i) * (summer ? 1.3f : 1f)); nights++;
            }
            if (total <= 0) return;
            Save.money += total;
            Save.italyTotal += total;
            Toast("Italian vacation rentals: " + nights + (nights == 1 ? " home" : " homes") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        void ItalyTick()
        {
            if (Save.italyHomes != null && Save.minute >= 9 * 60 && Save.italyPaidDay != Save.day) ItalyHomesPayout();
            SwedenTick();
        }

        /// Down the hidden stair to the vault: the same vault (and stash) as home.
        IEnumerator VaultFrom(Vector3 stand)
        {
            if (InCar) yield break;
            yield return Curtain(1, 0.35f);
            vaultReturn = stand;
            EnterVault(false);
            Toast("The same vault as home, the same stash. Take the stairs up to come back out here.");
            yield return Curtain(0, 0.35f);
        }

        /// Where the vault stairs come out.
        Vector3 VaultExit()
        {
            var at = vaultReturn ?? Home.GaragePanelStand;
            vaultReturn = null;
            return at;
        }

        /// The Realty app's Italia tab.
        void ItalyHomesTab(RectTransform body)
        {
            for (int i = 0; i < Aurelia.HomeNames.Length; i++)
            {
                int k = i, col = i % 3, row = i / 3;
                int st = Save.italyHomes[i];
                var card = Hud.Card("Home", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 418, -40 - row * 262), new Vector2(406, 250));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex(k == 2 ? "#5FA9C9" : k == 4 ? "#9FA05A" : k == 5 ? "#3F7E7C" : "#D9A55B"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(382, 56));
                var house = Ui.Panel("House", band.transform, Shapes.Hex(k == 2 ? "#F6F2EA" : "#E3B98A"), false, 1f);
                Ui.Place(house.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 8), new Vector2(k == 3 ? 40 : 110, k == 3 ? 46 : 34));
                var top = Ui.Panel("Roof", band.transform, Shapes.Hex("#B8664A"), false, 1f);
                Ui.Place(top.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(146, k == 3 ? 54 : 40), new Vector2(k == 3 ? 48 : 118, 8));
                var n = Ui.Label("Name", card.transform, Aurelia.HomeNames[i], 23, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -76), new Vector2(380, 30));
                string where = new[] { "Aurelia, by the Rotonda", "Aurelia, across the river", "Positina, Costa Limone", "Montecielo", "Val d'Oro", "Laguna Serena" }[i];
                string info = where + "\n" + (st == 0 ? "$" + Aurelia.HomePrice[i].ToString("N0") : st == 1 ? "Yours  ·  vault stair inside" : "Yours  ·  rented to vacationers")
                    + "\nAbout $" + ItalyNightly(i).ToString("N0") + " a night as a vacation rental";
                var d = Ui.Label("Info", card.transform, info, 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -108), new Vector2(380, 72));
                string label = st == 0 ? "Buy" : st == 1 ? "Rent it out" : "Stop renting";
                bool ok = st > 0 || CanBuy(Save, Aurelia.HomePrice[i]);
                var b = Hud.Pill(card.transform, label, ok ? Hud.Mint : new Color(1, 1, 1, 0.1f), ok ? Hud.Ink : Hud.Muted, 19, () =>
                {
                    if (Save.italyHomes[k] == 0) { if (CanBuy(Save, Aurelia.HomePrice[k])) BuyItalyHome(k); else { Toast(ShortBy(Save, Aurelia.HomePrice[k]), true); return; } }
                    else Save.italyHomes[k] = Save.italyHomes[k] == 1 ? 2 : 1;
                    OpenRealtyApp(4);
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(186, 50));
                var go = Hud.Pill(card.transform, "Go there", new Color(1, 1, 1, 0.12f), Color.white, 19, () =>
                {
                    Hud.CloseModal();
                    if (Abroad.Here == null || Abroad.Here.Id != "italy") { Toast("It's in Italia. Fly there from Maple International (Travel app).", false); return; }
                    if (Aurelia.Doors.TryGetValue("home" + k, out var dd) && dd.Ok) SetWaypoint(dd.Stand, Aurelia.HomeNames[k]);
                });
                Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(206, 12), new Vector2(186, 50));
            }
        }

        /// "Go there" for a business: a waypoint, or a nudge to fly if it's in another country.
        void GoToSite(string id)
        {
            var s = Town.Site(id);
            var d = Ceo.Def(id);
            if (s == null || d == null) return;
            string where = Array.IndexOf(ItalyBiz, id) >= 0 ? "italy" : Array.IndexOf(SwedenBiz, id) >= 0 ? "sweden" : "";
            string here = Abroad.Here != null ? Abroad.Here.Id : "";
            if (where != "" && (where != here || s.Door == Vector3.zero)) { Toast(d.Name + " is in " + CountryOf(where) + ". Fly to " + CityOf(where) + " from Maple International (Travel app).", false); return; }
            if (where == "" && here != "") { Toast(d.Name + " is back home. Fly home from the airport first.", false); return; }
            SetWaypoint(s.Stand, d.Name);
        }
    }
}
