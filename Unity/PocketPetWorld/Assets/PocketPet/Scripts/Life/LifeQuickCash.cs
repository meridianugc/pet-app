using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Co-op part 2, the money side: quick, clean cash anyone can pick up, made with Trenton's
    /// girlfriend in mind. Porchlight deliveries (food from town to a neighbor's door), pet care
    /// (groom a neighbor's dog at your backyard table, or dog-sit for the day), nails and lashes at your
    /// kitchen table, thrift flips from the weekend flea market, and bartending shifts at Club Nova.
    /// All of it lives on two new pages of the Side hustles app: "Quick cash" and "Flips & shifts".
    public partial class Life
    {
        Transform quickRoot;
        const int QuickPage = 9, FlipsPage = 10;

        void SetUpQuickCash()
        {
            quickRoot = new GameObject("Quick cash").transform;
            quickRoot.SetParent(transform, false);
            SetUpPetCare();
            SetUpNails();
            SetUpThrift();
            SetUpBartending();
            LoadTp();
        }

        void QuickTick(float minutes)
        {
            DashTick();
            PetTick(minutes);
            NailsTick();
            ThriftTick(minutes);
            PrankTick();
        }

        void QuickNewDay()
        {
            PetNewDay();
            ThriftNewDay();
        }

        // ---------- The two pages ----------

        void QuickCashPage(RectTransform body)
        {
            // Porchlight.
            string dashText = !Save.dashOn
                ? "Pick up food in town and bring it to a neighbor's door. On foot, bike or car. Faster drops earn bigger tips."
                : (dashStage == 0 ? "You're online. Orders pop up on your phone." : dashStage == 1 ? "Picking up at " + dashShop + "." : "Bring the bag to " + dashWho + ".")
                    + "\n" + Save.dashRuns + " drops  ·  $" + Save.dashTips.ToString("N0") + " in tips";
            var dashButtons = new List<(string, bool, Action)>();
            if (!Save.dashOn) dashButtons.Add(("Go online", true, () => { Save.dashOn = true; dashNext = 8; dashClock = 0; Hud.CloseModal(); Toast("Porchlight: you're online. Orders will pop up in a moment."); }));
            else
            {
                if (dashStage > 0) dashButtons.Add(("Show me the way", true, () => { Hud.CloseModal(); DashRoute(); }));
                dashButtons.Add(("Go offline", true, () => { Save.dashOn = false; if (dashStage > 0) DashCancel("You went offline. The order went to someone else."); Hud.CloseModal(); OpenHustles(); }));
            }
            HustleCard(body, 0, "Porchlight deliveries", "delivery-truck", "#FF8A3D", dashText, dashButtons);

            // Pet care.
            string petText = !Save.petOn
                ? "Neighbors drop their dogs at your backyard grooming table, or ask you to dog-sit for the day. A groom is a bath, a trim and a blow-dry."
                : PetToday() + "\n" + Save.petGrooms + " grooms  ·  " + Save.petSits + " sits";
            var petButtons = new List<(string, bool, Action)>();
            if (!Save.petOn) petButtons.Add(("Buy a grooming kit · $" + PetKit, CanBuy(Save, PetKit), () => { Spend(PetKit, "Grooming kit"); Save.petOn = true; BuildGroomStation(); PetAsks(true); Hud.CloseModal(); OpenHustles(); }));
            else
            {
                if (Save.petGroomAsk >= 0) petButtons.Add(("Go groom " + Clients[Save.petGroomAsk].dog, true, () => { Hud.CloseModal(); if (groomStation != null) GoTo(groomStation.GetComponent<Thing>(), "Groom the dog"); }));
                if (Save.petSitAsk >= 0 && sitPup == null) petButtons.Add(("Pick up " + Clients[Save.petSitAsk].dog + " to dog-sit", true, () => { Hud.CloseModal(); SetWaypoint(ClientDoor(Save.petSitAsk), "The " + Clients[Save.petSitAsk].family); }));
                if (sitPup != null) petButtons.Add(("Take " + sitPup.DogName + " home by 8 PM", true, () => { Hud.CloseModal(); SetWaypoint(ClientDoor(sitHouse), "The " + Clients[sitHouse].family); }));
            }
            HustleCard(body, 1, "Pet care", "dog-face", "#4FB5A5", petText, petButtons);

            // Nails & lashes.
            string nailText = !Save.nailsOn
                ? "Set up a nail and lash station at home. Clients book by text and come to your door. Match the color they ask for and keep a steady hand."
                : (nailClient != null ? nailWho + " is here for " + NailServices[nailService].name.ToLower() + "." : "Clients text you while you're home, 10 AM to 8 PM.")
                    + "\n" + Save.nailClients + " clients  ·  " + NailStars().ToString("0.0") + " ★" + (Save.nailKit >= 1 ? "\nGel lamp: gel sets and lash lifts." : "");
            var nailButtons = new List<(string, bool, Action)>();
            if (!Save.nailsOn) nailButtons.Add(("Set up a station · $" + NailStation, CanBuy(Save, NailStation), () => { Spend(NailStation, "Nail station"); Save.nailsOn = true; nailNext = 25; Hud.CloseModal(); Toast("Your nail station is set up on the kitchen table. Clients will text when you're home."); }));
            else
            {
                if (nailClient != null && nailThing != null) nailButtons.Add(("See " + nailWho, true, () => { Hud.CloseModal(); GoTo(nailThing, nailThing.Acts[0].Name); }));
                if (Save.nailKit == 0) nailButtons.Add((Save.nailClients < 6 ? "Gel lamp at 6 clients" : "Buy a gel lamp · $" + GelLamp, Save.nailClients >= 6 && CanBuy(Save, GelLamp), () => { Spend(GelLamp, "Gel lamp"); Save.nailKit = 1; Hud.CloseModal(); Toast("Gel lamp! Clients can book gel sets and lash lifts now. They pay a lot more."); }));
            }
            HustleCard(body, 2, "Nails & lashes", "nail-polish", "#E86FA6", nailText, nailButtons);
        }

        void FlipsCards(RectTransform body)
        {
            ThriftCard(body, 0);

            // Bartending.
            string barText = "Work the bar at Club Nova, 9 PM to 2 AM. Build each drink from the order, shake it, slide it over. Quick, right drinks earn tips."
                + "\n" + Save.barShifts + " shifts  ·  $" + Save.barTips.ToString("N0") + " in tips";
            var barButtons = new List<(string, bool, Action)>
            {
                ("Go to Club Nova", true, () => { Hud.CloseModal(); SetWaypoint(Town.ClubStand, "Club Nova"); }),
            };
            HustleCard(body, 1, "Bartending", "cocktail-glass", "#C13BFF", barText, barButtons);

            // Pranks.
            string prankText = (Linked ? "Tap " + MateName + " for the prank dial." : "Play together first (Together on your phone), then tap your partner.")
                + " Water balloons, sneaking up to scare them, a whoopee cushion, TP-ing their house after dark, or hot-wiring their parked car for a joyride."
                + "\n" + Save.pranks + " pranks pulled";
            var prankButtons = new List<(string, bool, Action)>();
            if (Linked && mate != null) prankButtons.Add(("Prank " + MateName, true, () => { Hud.CloseModal(); OpenPranks(); }));
            else prankButtons.Add(("Open Together", true, () => { Hud.CloseModal(); OpenTogether(); }));
            HustleCard(body, 2, "Pranks", "face-with-tears-of-joy", "#FF6B5A", prankText, prankButtons);
        }

        // ================= Porchlight deliveries =================

        int dashStage;                // 0 waiting for an order, 1 going to pick up, 2 bringing it over
        float dashClock, dashNext = 10;
        string dashShop = "", dashWho = "";
        Vector3 dashFrom, dashTo;
        float dashPicked;
        int dashPay, dashOrder;
        const int DashKeep = 420;     // how far from home an order can be, in meters

        /// Food places in Maple Town: pins whose names sound like food, not too far from home.
        List<(string name, Vector3 at)> DashShops()
        {
            var list = new List<(string, Vector3)>();
            string[] words = { "Bean & Bloom", "Cafe", "Café", "Coffee", "Pizza", "Burger", "Diner", "Taco", "Kitchen", "Bakery", "Deli", "Grill", "Noodle", "Sushi", "Donut", "Bagel", "Bistro", "Bolt", "Slice", "BBQ", "Market", "Basket" };
            foreach (var (at, _, label) in Town.Pins)
            {
                if (at.magnitude > DashKeep) continue;
                bool food = false;
                foreach (var w in words) if (label.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { food = true; break; }
                if (food && !list.Exists(s => s.Item1 == label)) list.Add((label, new Vector3(at.x, 0, at.y)));
            }
            if (list.Count == 0) list.Add(("Bean & Bloom", CafeAt));
            return list;
        }

        void DashTick()
        {
            if (!Save.dashOn || dashStage != 0) return;
            if (Away || AtWork || Speed == 0) return;
            dashClock += Time.deltaTime;
            if (dashClock < dashNext) return;
            dashClock = 0;
            dashNext = UnityEngine.Random.Range(16f, 34f);
            var shops = DashShops();
            var shop = shops[UnityEngine.Random.Range(0, shops.Count)];
            int house = UnityEngine.Random.Range(0, Clients.Length);
            dashShop = shop.name; dashFrom = shop.at;
            dashTo = ClientDoor(house);
            dashWho = "the " + Clients[house].family;
            float meters = (MePos - dashFrom).magnitude + (dashFrom - dashTo).magnitude;
            dashPay = Mathf.Clamp(6 + Mathf.RoundToInt(meters / 40f), 7, 26);
            int order = ++dashOrder;
            string food = DashFood(dashShop);
            Notify("dash" + order, "Porchlight", "New order: " + food + " from " + dashShop + " to " + dashWho + "' door. $" + dashPay + " + tip.", "Accept", () => DashAccept(order), 7, () => dashStage == 0 && dashOrder == order && Save.dashOn, () => { });
        }

        static string DashFood(string shop)
        {
            string s = shop.ToLowerInvariant();
            if (s.Contains("pizza") || s.Contains("slice")) return "two pizzas";
            if (s.Contains("burger") || s.Contains("bolt")) return "burgers and fries";
            if (s.Contains("taco")) return "a taco box";
            if (s.Contains("bean") || s.Contains("cafe") || s.Contains("café") || s.Contains("coffee")) return "lattes and muffins";
            if (s.Contains("bakery") || s.Contains("donut") || s.Contains("bagel")) return "a box of pastries";
            if (s.Contains("market") || s.Contains("basket")) return "a bag of groceries";
            return "dinner for two";
        }

        void DashAccept(int order)
        {
            if (order != dashOrder || dashStage != 0) return;
            dashStage = 1;
            Sfx("ui_confirmation_002", 0.5f);
            SetWaypoint(dashFrom, dashShop, DashPickUp);
        }

        void DashRoute()
        {
            if (dashStage == 1) SetWaypoint(dashFrom, dashShop, DashPickUp);
            else if (dashStage == 2) SetWaypoint(dashTo, dashWho, DashDrop);
        }

        void DashPickUp()
        {
            if (dashStage != 1) return;
            dashStage = 2;
            dashPicked = Time.time;
            Sfx("ui_click_005", 0.7f);
            Hud.Say("Got the bag! Now to " + dashWho + "' door.", Hud.Gold, 2.6f);
            SetWaypoint(dashTo, dashWho, DashDrop);
        }

        void DashDrop()
        {
            if (dashStage != 2) return;
            dashStage = 0;
            // Tips by how quick you were for the distance: walking pace counts as fine.
            float meters = (dashFrom - dashTo).magnitude;
            float took = Mathf.Max(1, Time.time - dashPicked);
            float fair = meters / 3.0f + 12;
            float quick = Mathf.Clamp01(fair / took);
            int tip = Mathf.RoundToInt(quick * quick * (4 + dashPay * 0.6f)) + UnityEngine.Random.Range(0, 3);
            HustleEarn(dashPay + tip);
            Save.dashRuns++; Save.dashTips += tip;
            Sfx("jingle_money", 0.55f);
            Burst(You.Head, Hud.Gold);
            Toast("Delivered! $" + dashPay + (tip > 0 ? " + $" + tip + " tip" : "") + (quick > 0.85f ? ". \"Still hot! You're the best.\"" : quick < 0.4f ? ". \"Bit cold, but thanks.\"" : "."));
            dashClock = 0; dashNext = UnityEngine.Random.Range(14f, 28f);
        }

        void DashCancel(string why)
        {
            dashStage = 0;
            ClearWaypoint(false, true);
            Toast(why);
        }

        // ================= Pet care =================

        const int PetKit = 120;
        Pup sitPup;
        int sitHouse = -1;
        float sitMeters;
        Vector3 sitLast;
        bool grooming;

        static readonly Vector3 GroomAt = new Vector3(11.3f, 0, 14.6f);   // the backyard, between the garden beds and the big tree
        Transform groomStation;
        Pup groomPup;
        int groomPupHouse = -1;

        string PetToday()
        {
            var parts = new List<string>();
            if (Save.petGroomAsk >= 0) parts.Add(Clients[Save.petGroomAsk].dog + " gets dropped off for a groom, 9 AM to 5 PM");
            if (sitPup != null) parts.Add("Dog-sitting " + sitPup.DogName + ", home by 8 PM");
            else if (Save.petSitAsk >= 0) parts.Add("The " + Clients[Save.petSitAsk].family + " need a dog-sitter today");
            return parts.Count == 0 ? "No bookings left today. More tomorrow." : string.Join(".\n", parts) + ".";
        }

        void SetUpPetCare()
        {
            if (Save.petOn) BuildGroomStation();
            // Dog-sitting starts and ends at the neighbors' doors (the dog-walk clients).
            for (int i = 0; i < Clients.Length; i++)
            {
                int house = i;
                var door = hustleRoot != null ? hustleRoot.Find("Door " + Clients[i].family) : null;
                var t = door != null ? door.GetComponent<Thing>() : null;
                if (t == null) continue;
                var c = Clients[i];
                t.Add(new Act { Name = "Dog-sit " + c.dog + " for the day", Minutes = 3, Anim = "pickup", Loop = false, Line = "I'll take good care of " + c.dog + ".",
                    Blocked = s => !s.petOn ? "Start pet care in the Side hustles app" : s.petSitAsk != house ? "Not booked to sit here today" : sitPup != null ? "You already have a dog with you" : s.minute >= 16 * 60 ? "Too late in the day to start" : null,
                    OnDone = l => l.StartSit(house) });
                t.Add(new Act { Name = "Bring " + c.dog + " back", Minutes = 3, Anim = "pickup", Loop = false, Line = c.dog + " had the best day.",
                    Blocked = s => sitPup == null || sitHouse != house ? "Not sitting " + c.dog : s.minute < 17 * 60 ? "They're home at 5 PM" : null,
                    OnDone = l => l.EndSit(false) });
            }
        }

        /// A grooming table, a supply cart and a wash tub in your backyard.
        void BuildGroomStation()
        {
            if (groomStation != null) return;
            groomStation = new GameObject("Grooming station").transform;
            groomStation.SetParent(quickRoot, false);
            var spot = GroomAt;
            Town.Fit.Make(groomStation, "massageTable", spot, 90, new Vector3(1.05f, 0.78f, 0.6f), 3);
            Town.Fit.Make(groomStation, "detailCart", spot + new Vector3(-1.0f, 0, -0.2f), 90, new Vector3(0.6f, 0.9f, 0.45f), 3);
            Shapes.Cylinder(groomStation, spot + new Vector3(1.25f, 0.22f, 0.0f), new Vector3(0.74f, 0.22f, 0.74f), Shapes.Mat(Shapes.Hex("#5BB9E6"), 0.6f), "Wash tub");
            Shapes.Cylinder(groomStation, spot + new Vector3(1.25f, 0.4f, 0.0f), new Vector3(0.66f, 0.02f, 0.66f), Shapes.Mat(new Color(0.85f, 0.95f, 1f), 0.95f), "Suds");
            Shapes.Cylinder(groomStation, spot + new Vector3(1.25f, 0.45f, 0.35f), new Vector3(0.05f, 0.5f, 0.05f), Shapes.Mat(Shapes.Hex("#B8BEC4"), 0.8f), "Sprayer");
            var col = groomStation.gameObject.AddComponent<BoxCollider>();
            col.center = spot + new Vector3(0, 0.5f, 0); col.size = new Vector3(1.3f, 1.0f, 0.8f);
            Home.BlockArea(spot + new Vector3(0.3f, 0, 0), 0, new Vector3(2.6f, 1, 1.0f));
            var t = groomStation.gameObject.AddComponent<Thing>();
            t.Id = "groomtable"; t.Title = "Grooming table";
            t.Stand = spot + new Vector3(0, 0, -0.85f); t.Face = 0;
            t.Add(new Act { Name = "Groom the dog", Minutes = 0, Anim = "idle", Line = "Bath time!",
                Blocked = s => grooming ? "You're mid-groom" : groomPup == null ? (s.petGroomAsk >= 0 ? "Drop-offs are 9 AM to 5 PM" : "No groom booked today") : null,
                OnDone = l => l.StartCoroutine(l.Groom()) });
            foreach (var r in groomStation.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Reach.Sort(groomStation);
        }

        void PetNewDay() { if (Save.petOn) PetAsks(false); }

        void PetAsks(bool first)
        {
            var rng = new System.Random(Save.day * 53 + 11);
            Save.petGroomAsk = rng.Next(Clients.Length);
            Save.petSitAsk = rng.NextDouble() < (first ? 1 : 0.6) ? (Save.petGroomAsk + 1 + rng.Next(Clients.Length - 1)) % Clients.Length : -1;
            if (walking.Exists(w => w.house == Save.petSitAsk)) Save.petSitAsk = -1;
            var lines = "Pet care today: the " + Clients[Save.petGroomAsk].family + " drop " + Clients[Save.petGroomAsk].dog + " off for a groom" + (Save.petSitAsk >= 0 ? ", and the " + Clients[Save.petSitAsk].family + " need someone to dog-sit " + Clients[Save.petSitAsk].dog + "." : ".");
            Notify("pets" + Save.day, "Pet care", lines, "Show me", () => SetWaypoint(GroomAt + new Vector3(0, 0, -1), "Grooming table"), 5);
        }

        /// Bath, trim, blow-dry: each a little game. The owner pays when you send the photo.
        IEnumerator Groom()
        {
            if (grooming || groomPup == null) yield break;
            grooming = true;
            int house = groomPupHouse;
            var c = Clients[house];
            var spot = GroomAt;
            var pup = groomPup;
            You.ResetAll();
            You.Place(spot + new Vector3(0, 0, -0.85f), 0);
            Rig.FollowTarget = You.transform;
            float bath = 0, trim = 0, dry = 0;
            yield return MiniMash("Bath  ·  " + c.dog, "Tap fast to scrub up the suds", 6, 28, s => bath = s);
            for (int i = 0; i < 6; i++) Burst(spot + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 1.1f, UnityEngine.Random.Range(-0.2f, 0.2f)), Color.white);
            float a = 0, b = 0;
            yield return MiniMeter("Trim  ·  the ears", "Stop in the green: careful with the scissors", 3.0f, 0.3f, v => a = MeterScore(v, 0.3f));
            yield return MiniMeter("Trim  ·  the paws", "Stop in the green", 3.6f, 0.26f, v => b = MeterScore(v, 0.26f));
            trim = (a + b) / 2;
            yield return MiniPower("Blow-dry", "Tap at the top for a fluffy finish", 1.1f, v => dry = v);
            float score = (bath + trim + Mathf.Clamp01(dry * 1.1f)) / 3;
            int pay = Mathf.Min(96, 48 + Save.petGrooms / 4 * 4);
            int tip = Mathf.RoundToInt(score * score * 30);
            HustleEarn(pay + tip);
            Save.petGrooms++;
            Save.petGroomAsk = -1;
            Sfx("jingle_money", 0.55f);
            if (pup != null) Burst(pup.transform.position + Vector3.up * 0.4f, Hud.Gold);
            Toast("The " + c.family + " picked up " + c.dog + " and paid $" + pay + (tip > 0 ? " + $" + tip + " tip" : "") + (score > 0.8f ? ". \"" + c.dog + " has never looked this good!\"" : score < 0.45f ? ". \"Um. It'll grow back.\"" : "."));
            yield return Wait(2.2f);
            ClearGroomPup();
            grooming = false;
        }

        /// The booked dog waits on the table during drop-off hours.
        void GroomPupTick()
        {
            if (groomStation == null) return;
            bool hours = Save.minute >= 9 * 60 && Save.minute < 17 * 60;
            if (Save.petGroomAsk >= 0 && hours && groomPup == null)
            {
                var c = Clients[Save.petGroomAsk];
                groomPup = Pup.Spawn(groomStation, c.breed, c.dog, Shapes.Hex(c.tint), GroomAt + new Vector3(0, 0.8f, 0), c.breed == "Husky" ? 1.0f : 0.9f);
                groomPup.Owner = null;
                groomPup.transform.rotation = Quaternion.Euler(0, 200, 0);
                groomPupHouse = Save.petGroomAsk;
            }
            else if (groomPup != null && !grooming && (!hours || Save.petGroomAsk < 0))
            {
                if (Save.petGroomAsk >= 0) { Toast("The " + Clients[groomPupHouse].family + " picked " + Clients[groomPupHouse].dog + " up, ungroomed. No pay today.", true); Save.petGroomAsk = -1; }
                ClearGroomPup();
            }
        }

        void ClearGroomPup()
        {
            if (groomPup != null) Destroy(groomPup.gameObject);
            groomPup = null; groomPupHouse = -1;
        }

        void StartSit(int house)
        {
            var c = Clients[house];
            sitPup = Pup.Spawn(quickRoot, c.breed, c.dog, Shapes.Hex(c.tint), ClientDoor(house) + new Vector3(0.8f, 0, -0.4f), c.breed == "Husky" ? 1.1f : 0.95f);
            sitPup.Owner = You.transform;
            sitPup.Side = -1;
            sitHouse = house;
            sitMeters = 0;
            sitLast = You.transform.position;
            Save.petSitAsk = -1;
            Toast(c.dog + " is with you until the " + c.family + " get home at 5 PM. Walks and playtime make a happier dog and a bigger tip. Bring them back by 8 PM.");
        }

        void EndSit(bool late)
        {
            if (sitPup == null) return;
            var c = Clients[sitHouse];
            Destroy(sitPup.gameObject);
            sitPup = null;
            if (late)
            {
                Toast("The " + c.family + " came and got " + c.dog + " themselves. \"We said 8.\" No pay this time.", true);
                sitHouse = -1;
                return;
            }
            int pay = 70 + Mathf.Min(45, Mathf.RoundToInt(sitMeters / 12f));
            int tip = sitMeters > 300 ? UnityEngine.Random.Range(8, 22) : UnityEngine.Random.Range(0, 8);
            HustleEarn(pay + tip);
            Save.petSits++;
            Sfx("jingle_money", 0.55f);
            Burst(You.Head, Hud.Gold);
            Toast("The " + c.family + " paid $" + pay + (tip > 0 ? " + $" + tip + " tip" : "") + ". " + (sitMeters > 300 ? c.dog + " is happily worn out." : c.dog + " was a bit bored, but fine."));
            sitHouse = -1;
        }

        void PetTick(float minutes)
        {
            GroomPupTick();
            if (sitPup == null) return;
            bool show = !InCar && !Inside;
            if (show && !sitPup.gameObject.activeSelf) sitPup.transform.position = You.transform.position + You.transform.right * -0.8f;
            sitPup.gameObject.SetActive(show);
            var p = You.transform.position;
            float d = (p - sitLast).magnitude;
            sitLast = p;
            if (!InCar && !Inside && d < 2) sitMeters += d;
            if (Save.minute >= 20 * 60 || Save.minute < 6 * 60) EndSit(true);
        }
    }
}
