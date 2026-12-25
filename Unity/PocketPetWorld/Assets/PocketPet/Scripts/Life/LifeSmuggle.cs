using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One bulk order from a crew somewhere on the map, and the run that carries it there.
    [Serializable]
    public class BulkOrder
    {
        public int id, market, good, qty, pay, until;
        public int route = -1;       // -1 not shipped yet, 0 you drive it, 1+ a run in transit
        public float left, risk;     // real seconds until a run lands, and its odds of getting lost
    }

    /// The kingpin tier of the after-dark arc: crews all over the map order big packs, and you
    /// pick how each load crosses the city (your own car, a crew courier, your businesses' vans,
    /// Los Halcones air freight, a boat run). Kingpin mode turns off the one-bag buyers so you
    /// only move bulk, and the plane becomes your supplier. All in-game fiction.
    public partial class Life
    {
        public class Market
        {
            public string Crew, Place, City = "Maple";
            public Vector3 At;
            public float Premium = 0.85f;   // share of street price they pay per bag
            public int Likes = -1;          // a product they pay extra for
            public bool Coast;              // a boat can reach them
            public bool FarCity;            // another city: only planes and boats get there
        }

        /// Buyers by city. New cities (Silver Bay, Palm Shores) add theirs with AddMarket,
        /// marked FarCity so the load has to fly or go by boat.
        public static readonly List<Market> Markets = new List<Market>
        {
            new Market { Crew = "Southside crew", Place = "the Flats", At = new Vector3(250, 0, -150), Premium = 0.84f, Likes = Crystal },
            new Market { Crew = "Route 9 truckers", Place = "the Route 9 rest stop", At = new Vector3(182, 0, -96), Premium = 0.82f, Likes = 4 },
            new Market { Crew = "Willow Heights money", Place = "Willow Green", At = new Vector3(76, 0, -183), Premium = 0.94f, Likes = Velvet },
            new Market { Crew = "Harbor Avenue boys", Place = "Maple City", At = new Vector3(560, 0, -143.5f), Premium = 0.88f, Likes = 5, Coast = true },
            new Market { Crew = "Skyline bankers", Place = "Skyline Downtown", At = new Vector3(470, 0, 330), Premium = 0.98f, Likes = Halo },
            new Market { Crew = "Dune rats", Place = "Sandline Dunes", At = new Vector3(Dunes.Area.center.x, 0, Dunes.Area.center.y), Premium = 0.86f, Likes = 2 },
        };
        public static void AddMarket(Market m) { if (!Markets.Exists(x => x.Crew == m.Crew)) Markets.Add(m); }

        /// Who owns a marina. The marina comes with the coastal cities; until then boat runs stay locked.
        public static Func<LifeSave, bool> HasMarina = s => false;

        static readonly (string name, string how, float cut, float minS, float maxS, string color)[] RunWays =
        {
            ("Drive it yourself", "Load your car and drive it over. Full pay. If a cruiser tails you, lose it before the hand-off.", 0f, 0, 0, "#3DDC97"),
            ("Crew courier", "One of your runners takes it in a beat-up sedan.", 0.10f, 150, 240, "#5E4B8B"),
            ("Business vans", "Hidden under linens, suds and takeout bags in your businesses' vans.", 0.04f, 120, 200, "#2EC5FF"),
            ("Air freight", "Los Halcones fly it to the buyer's spot. Reaches any city.", 0.15f, 90, 150, "#C9822B"),
            ("Boat run", "Down the coast after dark. Huge loads, few patrols.", 0.06f, 160, 260, "#2D6CDF"),
            ("Snowmobile run", "Over the back side of Pinecrest Pass by snowmobile. Skips the trooper checkpoint. Pinecrest buyers only.", 0.03f, 140, 220, "#F28C28"),
        };
        const int CompartmentPrice = 25000, CourierCap = 300, BoatCap = 2000, AirCap = 1000, SledCap = 500;

        bool BulkOnly(int g) => g >= Velvet;
        bool BulkOpen => Save.dealOn && Save.stash;
        bool CanKingpin => Save.dealOn && Save.stash && Save.cartel;

        int SelfCap => MyCar == null ? 0 : (CrewSeats(MyCar.Spec) + 1) * 60 * (Save.compartment ? 2 : 1);

        int VanCap()
        {
            int n = 0;
            foreach (var id in new[] { "laundromat", "drycleaners", "carwash", "diner" }) if (OwnsShop(id)) n++;
            if (Save.standLevel >= 3) n++;   // the food truck
            if (Save.club) n++;              // Club Nova's supply van
            return n * 120;
        }

        BulkOrder Loaded => Save.bulk.Find(o => o.route == 0);

        string RunWhy(int r, BulkOrder o)
        {
            var m = Markets[o.market];
            if (Save.dealStock[o.good] < o.qty && !(r == 0 && o.route == 0)) return "Only " + Save.dealStock[o.good] + " in the stash";
            switch (r)
            {
                case 0:
                    if (m.FarCity) return "Too far to drive. Fly it or boat it";
                    if (MyCar == null) return "You need a car";
                    if (Loaded != null) return "You're already carrying a load";
                    if (o.qty > SelfCap) return "Your " + MyCar.Spec.Name + " holds " + SelfCap + (Save.compartment ? "" : ". Get a hidden compartment");
                    return null;
                case 1:
                    if (m.FarCity) return "Too far for a courier";
                    if (Save.runners == 0 && Save.dealerNames.Count == 0) return "Hire a runner first";
                    if (o.qty > CourierCap) return "A courier car holds " + CourierCap;
                    return null;
                case 2:
                    if (m.FarCity) return "Your vans stay in town";
                    int cap = VanCap();
                    if (cap == 0) return "Own a laundromat, dry cleaner, car wash, diner or food truck";
                    if (o.qty > cap) return "Your vans hold " + cap + " (own more businesses)";
                    return null;
                case 3:
                    if (!Save.cartel) return "Connect with Los Halcones first";
                    if (o.qty > AirCap) return "A plane holds " + AirCap;
                    return null;
                case 5:
                    if (m.City != "Pinecrest") return "Only reaches Pinecrest";
                    if (!Save.sledOwned) return "Buy a snowmobile at Ridge Run Sleds";
                    if (o.qty > SledCap) return "A snowmobile sled holds " + SledCap;
                    return null;
                default:
                    if (!HasMarina(Save)) return "Needs a marina (comes with the coast cities)";
                    if (!m.Coast) return "No water near " + m.Place;
                    if (o.qty > BoatCap) return "A boat holds " + BoatCap;
                    return null;
            }
        }

        float RunRisk(int r, BulkOrder o = null)
        {
            float k = r switch
            {
                0 => (0.05f + Save.heat / 400f) * (Save.compartment ? 0.5f : 1f) + PassCheckpoint(o),
                5 => 0.03f + Save.probe / 900f,
                1 => 0.06f + Save.heat / 300f + Save.probe / 500f,
                2 => 0.025f + Save.probe / 800f,
                3 => DropRisk * 0.6f,
                _ => 0.04f + Save.probe / 600f,
            };
            return Mathf.Clamp(k * (r == 3 ? 1f : CopRisk), 0.01f, 0.6f);
        }

        int RunPay(int r, BulkOrder o) => Mathf.RoundToInt(o.pay * (1 - RunWays[r].cut));

        // ---------- Orders ----------

        void SmuggleNewDay()
        {
            if (!Save.dealOn) return;
            if (Save.kingpinMode) Save.heat = Mathf.Max(0, Save.heat - 10);   // no corner sales: the street forgets you
            for (int i = Save.bulk.Count - 1; i >= 0; i--)
            {
                var o = Save.bulk[i];
                if (o.route > 0 || Save.day <= o.until) continue;
                if (o.route == 0) { ClearHandoff(); Notify("bulkgone" + o.id, Markets[o.market].Crew, "\"We waited two days. Bought from someone else.\" The load is still in your stash.", null, null, 5); }
                Save.bulk.RemoveAt(i);
            }
            if (BulkOpen) NewOrders();
        }

        void NewOrders()
        {
            if (Save.bulkDay == Save.day) return;
            Save.bulkDay = Save.day;
            var have = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (!GoodLocked(g)) have.Add(g);
            if (have.Count == 0) return;
            int open = Save.bulk.FindAll(o => o.route < 0).Count;
            int want = (Save.kingpinMode ? 4 : 2) + (DealRank >= 3 ? 1 : 0) - open;
            int[] sizes = Save.kingpinMode ? new[] { 100, 250, 500, 1000 } : new[] { 50, 100, 150, 250 };
            var home = new Vector3(7, 0, 5);
            int made = 0;
            for (int n = 0; n < want; n++)
            {
                int mi = UnityEngine.Random.Range(0, Markets.Count);
                var m = Markets[mi];
                int g = m.Likes >= 0 && !GoodLocked(m.Likes) && UnityEngine.Random.value < 0.45f ? m.Likes : have[Mathf.Min(have.Count - 1, Mathf.FloorToInt(Mathf.Sqrt(UnityEngine.Random.value) * have.Count))];   // leans to the pricey stuff
                int qty = sizes[UnityEngine.Random.Range(0, sizes.Length)];
                if (g == Halo) qty = Mathf.Max(25, qty / 4 / 25 * 25);
                else if (g == Velvet) qty = Mathf.Max(25, qty / 2 / 25 * 25);
                float dist = Flat(m.At - home).magnitude;
                float per = m.Premium + Mathf.Clamp01(dist / 700f) * 0.1f + (Save.kingpinMode ? 0.08f : 0) + (g == m.Likes ? 0.06f : 0) + (m.FarCity ? 0.12f : 0) + UnityEngine.Random.Range(-0.03f, 0.05f);
                Save.bulk.Add(new BulkOrder { id = ++Save.bulkSeq, market = mi, good = g, qty = qty, pay = Mathf.RoundToInt(qty * StreetPrice(g, Markets[mi].At) * per), until = Save.day + 2 });
                made++;
            }
            if (made > 0 && !Shooting)
                Notify("bulk" + Save.day, "Bulk buyers", made + (made == 1 ? " new order" : " new orders") + " came in from crews around the city. The biggest pays $" + BestOrderPay().ToString("N0") + ".", "See orders", OpenOrders, 6);
        }

        int BestOrderPay() { int b = 0; foreach (var o in Save.bulk) if (o.route < 0) b = Mathf.Max(b, o.pay); return b; }

        string OrderTitle(BulkOrder o) => o.qty.ToString("N0") + " " + Goods[o.good].name.ToLower();

        void OpenOrders()
        {
            Hud.CloseModal();
            NewOrders();
            var items = new List<(string, string, bool, Action)>();
            foreach (var o_ in Save.bulk)
            {
                var o = o_;
                if (o.route >= 0) continue;
                var m = Markets[o.market];
                int days = o.until - Save.day;
                bool short_ = Save.dealStock[o.good] < o.qty;
                items.Add((OrderTitle(o) + " · $" + Short(o.pay), m.Crew + (m.FarCity ? " (" + m.City + ")" : "") + "\n" + (short_ ? "You have " + Save.dealStock[o.good] + "  ·  " : "") + (days <= 0 ? "Last day" : days + " days left"), true, () => OpenRoutes(o)));
            }
            if (items.Count == 0) { Toast("No bulk orders right now. Crews call in new ones every morning."); hustlePage = 8; OpenHustles(); return; }
            Tiles("Bulk orders  ·  pick one, then pick how it gets there", items, 3);
        }

        static string Short(int v) => v >= 1000000 ? (v / 1000000f).ToString("0.##") + "M" : v >= 10000 ? (v / 1000f).ToString("0.#") + "k" : v.ToString("N0");

        void OpenRoutes(BulkOrder o)
        {
            Hud.CloseModal();
            var m = Markets[o.market];
            var items = new List<(string, string, bool, Action)>();
            for (int r = 0; r < RunWays.Length; r++)
            {
                int k = r;
                string why = RunWhy(r, o);
                string sub = why ?? ("You keep $" + Short(RunPay(r, o)) + "  ·  " + Mathf.RoundToInt(RunRisk(r, o) * 100) + "% " + (r == 0 ? "tail risk" : "lost") + (r == 0 ? "" : "  ·  ~" + Mathf.RoundToInt((RunWays[r].minS + RunWays[r].maxS) / 120f) + " min"));
                items.Add((RunWays[r].name, sub, why == null, () => Ship(o, k)));
            }
            Tiles(OrderTitle(o) + " to " + m.Crew + "  ·  how does it get there?", items, 3);
        }

        // ---------- Shipping ----------

        void Ship(BulkOrder o, int r)
        {
            if (RunWhy(r, o) != null) return;
            var m = Markets[o.market];
            if (r == 0)
            {
                o.route = 0;
                o.risk = RunRisk(0, o);
                tailAt = UnityEngine.Random.value < o.risk ? Time.time + UnityEngine.Random.Range(20f, 50f) : -1;
                Sfx("impactTin_medium_001", 0.5f);
                Toast("Loaded " + OrderTitle(o) + (Save.compartment ? " into the hidden compartment" : " into the trunk") + ". Drive it to " + m.Crew + " at " + m.Place + ".");
                GoToDrop();
            }
            else
            {
                Save.dealStock[o.good] -= o.qty;
                o.route = r;
                o.risk = RunRisk(r, o);
                o.left = UnityEngine.Random.Range(RunWays[r].minS, RunWays[r].maxS);
                Sfx("ui_confirmation_002", 0.5f);
                Toast(RunWays[r].name + ": " + OrderTitle(o) + " is on the way to " + m.Crew + ". Pays on delivery.");
            }
            if (!Shooting) Save.Write();
        }

        float tailAt = -1;
        Avatar[] handoff;
        Thing handoffThing;

        void GoToDrop()
        {
            var o = Loaded;
            if (o == null) return;
            var m = Markets[o.market];
            Hud.CloseModal();
            SetWaypoint(m.At, m.Crew, () => ArriveDrop(o.id));
        }

        void ArriveDrop(int id)
        {
            var o = Save.bulk.Find(x => x.id == id && x.route == 0);
            if (o == null) return;
            var m = Markets[o.market];
            if (Save.wanted > 0)
            {
                Notify("bulkhot" + id, m.Crew, "\"You brought cops here? Lose them, then come back.\"", "Go to the drop", GoToDrop, 6);
                return;
            }
            SpawnHandoff(o);
        }

        void SpawnHandoff(BulkOrder o)
        {
            ClearHandoff();
            var m = Markets[o.market];
            Transform anchor = InCar && MyCar != null ? MyCar.transform : You.transform;
            Vector3 side = anchor.right, at = anchor.position + side * 3.4f;
            at.y = You.transform.position.y;
            handoff = new Avatar[2];
            for (int i = 0; i < 2; i++)
            {
                var a = Avatar.Spawn(Town.transform, Avatar.Bodies[(o.id + i * 3) % Avatar.Bodies.Length].model, (o.id + i) % 6, (o.id * 3 + i) % 8, 1, 0, i == 0 ? m.Crew : "Muscle");
                a.Mirror = i == 1;
                a.transform.position = at + anchor.forward * (i == 0 ? 0 : 1.4f) + side * (i == 0 ? 0 : 0.8f);
                a.transform.rotation = Quaternion.LookRotation(Flat(anchor.position - a.transform.position).normalized + Vector3.forward * 0.001f);
                a.Play("idle", false, true);
                handoff[i] = a;
            }
            var lead = handoff[0];
            var col = lead.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            handoffThing = lead.gameObject.AddComponent<Thing>();
            handoffThing.Id = "handoff"; handoffThing.Title = m.Crew;
            handoffThing.Stand = lead.transform.position + Flat(anchor.position - lead.transform.position).normalized * 1.1f;
            handoffThing.Face = Quaternion.LookRotation(Flat(lead.transform.position - handoffThing.Stand).normalized + Vector3.forward * 0.001f).eulerAngles.y;
            int id = o.id;
            handoffThing.Add(new Act
            {
                Name = "Hand over " + OrderTitle(o) + " · $" + o.pay.ToString("N0"), Minutes = 10, Anim = "pickup", Loop = false, Line = "It's all there. Count it.", Sound = "impactTin_medium_001",
                Blocked = s => s.wanted > 0 ? "Not with the police after you" : null,
                OnDone = l => l.FinishHandoff(id)
            });
            NpcLine(lead, "You're the one with the load? Let's see it.");
            Burst(lead.transform.position + Vector3.up * 2.2f, Shapes.Hex(Goods[o.good].color));
            Notify("bulkhere" + id, m.Crew, "\"We're here. Pop the trunk.\"", "Hand it over", () =>
            {
                if (InCar) ExitCar();
                if (InCar || handoffThing == null) return;
                You.Enqueue(handoffThing, handoffThing.Acts[0]);
            }, 8, () => handoffThing != null);
        }

        void FinishHandoff(int id)
        {
            var o = Save.bulk.Find(x => x.id == id && x.route == 0);
            if (o == null) { ClearHandoff(); return; }
            var m = Markets[o.market];
            if (Save.dealStock[o.good] < o.qty)
            {
                Toast("You're short: only " + Save.dealStock[o.good] + " " + Goods[o.good].name.ToLower() + " on you. They walked.", true);
                Save.bulk.Remove(o);
                ClearHandoff();
                return;
            }
            Save.dealStock[o.good] -= o.qty;
            Save.bulk.Remove(o);
            HideNotice("bulkhere" + id);
            BulkPaid(o, o.pay, "You handed " + m.Crew + " " + OrderTitle(o) + ".");
            if (handoff != null && handoff[0] != null) NpcLine(handoff[0], "Pleasure doing business. Call us again.");
            StartCoroutine(HandoffLeave());
        }

        IEnumerator HandoffLeave()
        {
            var bodies = handoff;
            handoff = null;
            if (handoffThing != null) Destroy(handoffThing);
            handoffThing = null;
            float t = 0;
            while (t < 3.5f && bodies != null)
            {
                t += Time.deltaTime;
                foreach (var a in bodies) if (a != null && t > 1.2f) { a.Play("walk", false, true); a.transform.position += a.transform.forward * -1.4f * Time.deltaTime; }
                yield return null;
            }
            if (bodies != null) foreach (var a in bodies) if (a != null) Destroy(a.gameObject);
        }

        void ClearHandoff()
        {
            if (handoff != null) foreach (var a in handoff) if (a != null) Destroy(a.gameObject);
            handoff = null; handoffThing = null;
        }

        void BulkPaid(BulkOrder o, int pay, string what)
        {
            int bonus = Mathf.RoundToInt(pay * (BrandMult - 1));
            pay += bonus;
            DirtyEarn(pay);
            BrandSold(o.good, o.qty, 0.5f);
            if (bonus > 0) Toast(Save.brandName + " brand bonus on that load: +$" + bonus.ToString("N0"));
            Save.dealSales += o.qty;
            Save.bulkDone++; Save.bulkTotal += pay;
            Save.heat = Mathf.Min(100, Save.heat + Mathf.Min(8, o.qty / 60f));
            Save.probe = Mathf.Min(100, Save.probe + 2);
            Sfx("jingle_money", 0.7f);
            Burst(You.transform.position + Vector3.up * 2.2f, Hud.Gold);
            Toast(what + " +$" + pay.ToString("N0") + " dirty.");
            if (!Shooting) Save.Write();
        }

        /// Runs every frame from NightTick: counts down the runs in transit and the cruiser tail.
        void SmuggleTick()
        {
            if (!Save.dealOn) return;
            if (BulkOpen && Save.bulkDay != Save.day) NewOrders();
            var o0 = Loaded;
            if (o0 != null && tailAt > 0 && InCar && Time.time > tailAt)
            {
                tailAt = -1;
                Save.wanted = Mathf.Max(Save.wanted, 2);
                Notify("bulktail" + o0.id, "Police scanner", "A cruiser's been tailing you since you loaded up. Lose them before the hand-off, or they'll take the whole load.", null, null, 6);
            }
            for (int i = Save.bulk.Count - 1; i >= 0; i--)
            {
                var o = Save.bulk[i];
                if (o.route <= 0) continue;
                o.left -= Time.deltaTime;
                if (o.left > 0) continue;
                Save.bulk.RemoveAt(i);
                var m = Markets[o.market];
                var route = RunWays[o.route];
                if (!Shooting && UnityEngine.Random.value < o.risk)
                {
                    Save.bulkLost++;
                    Save.probe = Mathf.Min(100, Save.probe + 10);
                    string story = o.route == 1 ? "Maple Police pulled the courier over on the way. The car's impounded, the load is gone, and your runner kept quiet."
                        : o.route == 2 ? "An inspector opened the back of the van. The load is gone. The business is fine, but the probe went up."
                        : o.route == 3 ? "A patrol plane shadowed the drop. Los Halcones dumped the load over the water."
                        : o.route == 5 ? "A sheriff's snowcat caught the sled on the back trail. The load went into a snowbank and stayed there."
                        : "The coast guard boarded the boat. The load went over the side.";
                    Notify("bulklost" + o.id, route.name, story + " (" + OrderTitle(o) + " for " + m.Crew + ")", "Smuggling", () => { hustlePage = 8; OpenHustles(); }, 7);
                    if (!Shooting) Save.Write();
                    continue;
                }
                int pay = RunPay(o.route, o);
                BulkPaid(o, pay, route.name + " delivered " + OrderTitle(o) + " to " + m.Crew + ".");
            }
        }

        void SetKingpinMode(bool on)
        {
            Save.kingpinMode = on;
            if (on)
            {
                Save.openShop = false;
                ClearBuyer();
                Save.bulkDay = -1;   // a fresh round of big orders
                NewOrders();
                Sfx("jingle_skill", 0.7f);
            }
            Toast(on ? "Kingpin mode: no more one-bag buyers. Crews order big packs, Los Halcones supply you, and the street forgets your face." : "Kingpin mode off. Buyers can text you again.");
            if (!Shooting) Save.Write();
        }

        // ---------- The Smuggling tab ----------

        void SmugglePage(RectTransform body)
        {
            // Kingpin mode.
            var kButtons = new List<(string, bool, Action)>();
            string kLines;
            if (!Save.dealOn) kLines = "Get Vic's number first.";
            else if (!CanKingpin) kLines = "Run your own stash house (Empire > Kingpin) and make the Los Halcones connection (Network). Then you can stop selling bag by bag: big packs only, straight off the plane.";
            else
            {
                kLines = Save.kingpinMode ? "ON. No corner buyers or door knocks. Crews order up to 1,000 a load and pay 8% more. Heat cools faster. Planes drop up to 5,000 bags."
                    : "Off: you still sell bag by bag. Go kingpin to move only big packs: up to 1,000 a load, 8% more pay, planes up to 5,000.";
                kButtons.Add((Save.kingpinMode ? "Turn kingpin mode off" : "Go kingpin: bulk only", true, () => { SetKingpinMode(!Save.kingpinMode); Hud.CloseModal(); OpenHustles(); }));
                kButtons.Add((Save.dropGood >= 0 ? "Plane's on the way" : Save.dropCrate >= 0 ? "Unload the last drop first" : "Order a plane drop", Save.dropGood < 0 && Save.dropCrate < 0, OpenDrops));
            }
            HustleCard(body, 0, "Kingpin mode", "heart", "#C9A227", kLines, kButtons);

            // Bulk orders.
            var bButtons = new List<(string, bool, Action)>();
            string bLines;
            if (!BulkOpen) bLines = "Crews across the city buy 50 to 1,000 bags at a time once you run your own stash house (Empire > Kingpin).";
            else
            {
                var open = Save.bulk.FindAll(o => o.route < 0);
                var best = open.Count == 0 ? null : open.Find(o => o.pay == BestOrderPay());
                bLines = open.Count + (open.Count == 1 ? " open order" : " open orders") + (best != null ? ". Biggest: " + OrderTitle(best) + " for " + Markets[best.market].Crew + ", $" + best.pay.ToString("N0") + "." : ". New ones come in every morning.")
                    + "\n" + Save.bulkDone + " delivered, $" + Short(Save.bulkTotal) + " all time" + (Save.bulkLost > 0 ? ", " + Save.bulkLost + " lost" : "") + "."
                    + "\nBuyers in " + MarketCities() + ".";
                bButtons.Add(("See orders (" + open.Count + ")", open.Count > 0, OpenOrders));
            }
            HustleCard(body, 1, "Bulk orders", "map", "#2BB3A3", bLines, bButtons);

            // Runs in transit and the ways across town.
            var rButtons = new List<(string, bool, Action)>();
            var lines = new List<string>();
            var loaded = Loaded;
            if (loaded != null) lines.Add("In your car: " + OrderTitle(loaded) + " for " + Markets[loaded.market].Crew + ".");
            foreach (var o in Save.bulk)
                if (o.route > 0) lines.Add(RunWays[o.route].name + ": " + OrderTitle(o) + " to " + Markets[o.market].Crew + ", " + Mathf.CeilToInt(Mathf.Max(0, o.left) / 60f) + " min.");
            if (lines.Count == 0) lines.Add("Nothing on the road.");
            if (lines.Count > 4) { int more = lines.Count - 3; lines.RemoveRange(3, lines.Count - 3); lines.Add("+" + more + " more."); }
            lines.Add("Your car carries " + (MyCar == null ? "nothing (no car)" : SelfCap + " bags") + ". Vans " + VanCap() + ". Courier " + CourierCap + ". Plane " + AirCap + ".");
            if (loaded != null) rButtons.Add(("Go to the drop", true, GoToDrop));
            if (!Save.compartment && Save.dealOn) rButtons.Add(("Hidden compartment · $" + CompartmentPrice.ToString("N0"), Save.money + Save.dirty >= CompartmentPrice, () =>
            {
                PayMixed(CompartmentPrice);
                Save.compartment = true;
                Sfx("jingle_skill", 0.6f);
                Toast("A guy on Auto Row built a hidden compartment into your cars. Twice the load, half the tail risk.");
                Hud.CloseModal(); OpenHustles();
            }));
            if (rButtons.Count > 2) rButtons.RemoveRange(2, rButtons.Count - 2);
            HustleCard(body, 2, "On the road", "car", "#3B4A63", string.Join("\n", lines), rButtons);
        }

        string MarketCities()
        {
            var cities = new List<string>();
            foreach (var m in Markets) if (!cities.Contains(m.City)) cities.Add(m.City);
            return string.Join(", ", cities) + (cities.Count == 1 ? " (Silver Bay and Palm Shores open more)" : "");
        }

        // ---------- Screenshot tour ----------

        IEnumerator SmuggleShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 12; Save.minute = 21 * 60;
            Save.money = 80000; Save.dirty = 400000; Save.dealOn = true; Save.dealSales = 900; Save.heat = 20;
            Save.stash = true; Save.cartel = true; Save.runners = 3;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 80, 40, 60, 50, 120, 90, 300, 200, 100 };
            NightTick(0);
            OpenVic();
            yield return snap("410-vic-new-drugs", 1.2f);
            Hud.CloseModal();
            Save.bulk.Clear(); Save.bulkDay = -1;
            SetKingpinMode(true);
            hustlePage = 8; OpenHustles();
            yield return snap("411-smuggling-tab", 1.2f);
            OpenOrders();
            yield return snap("412-bulk-orders", 1.2f);
            var o = Save.bulk.Find(x => x.route < 0);
            if (o == null) yield break;
            o.market = 0; o.good = Crystal; o.qty = 250; o.pay = Mathf.RoundToInt(250 * Goods[Crystal].sell * 0.92f);
            OpenRoutes(o);
            yield return snap("413-routes", 1.2f);
            Hud.CloseModal();
            OpenDrops();
            yield return snap("414-plane-drops", 1.2f);
            Hud.CloseModal();
            // Drive it yourself: the crew meets you at the Flats.
            Ship(o, 0);
            You.Place(Markets[0].At, 90);
            SpawnHandoff(o);
            Cam(Markets[0].At + Vector3.up + Vector3.right * 1.7f, 200, 18, 7f);
            yield return snap("415-handoff", 2.5f);
            FinishHandoff(o.id);
            yield return snap("416-paid", 1.0f);
            var o2 = Save.bulk.Find(x => x.route < 0);
            if (o2 != null) { o2.qty = Mathf.Min(o2.qty, 200); Save.dealStock[o2.good] = Mathf.Max(Save.dealStock[o2.good], o2.qty); Ship(o2, 3); }
            hustlePage = 8; OpenHustles();
            yield return snap("417-on-the-road", 1.2f);
            Hud.CloseModal();
            Save.bulk.Clear(); Save.kingpinMode = false; Save.dealOn = false; Save.stash = false; Save.cartel = false;
            Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6]; Save.runners = 0; Save.dealSales = 0;
            hustlePage = 0;
        }
    }
}
