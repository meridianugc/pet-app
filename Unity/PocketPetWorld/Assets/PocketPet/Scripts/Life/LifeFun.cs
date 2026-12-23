using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Entertainment you own. Pinline Lanes can be bought: run it from the CEO Desk and add
    /// things you can see and play (racing sims, a dance game, cosmic bowling lights).
    /// Silver Screen Cinema on Pinecrest's Main Street: watch a movie in the velvet seats, and
    /// once it's yours, pick what's showing each week (a dial of posters) for a bigger house.
    /// A food truck fleet: buy step vans, pick the spot, the menu and the wrap on dials, then
    /// work the window yourself or let the crew earn while you're away. All clean money.
    public partial class Life
    {
        // ---------- Pinline Lanes ----------

        class BowlUp { public string Name, Sub, Icon; public int Price, Day; }

        static readonly BowlUp[] BowlUps =
        {
            new BowlUp { Name = "Racing sims", Sub = "Two full-motion racing pods by the front door. Kids line up for them", Icon = "racing-car", Price = 24000, Day = 260 },
            new BowlUp { Name = "Dance game", Sub = "A light-up dance floor game beside the arcade", Icon = "party-popper", Price = 14000, Day = 150 },
            new BowlUp { Name = "Cosmic bowling", Sub = "Black-light neon and glowing stars over the lanes for Friday and Saturday nights", Icon = "sparkles", Price = 30000, Day = 320 },
        };

        bool OwnBowl => E.Get("pinline") != null;

        void SetUpFun()
        {
            if (Town == null) return;
            // Pinline Lanes keeps its own door; the Empire app needs to know where it is.
            var site = Town.Site("pinline");
            if (site != null) { site.Door = Town.BowlDoor; site.Stand = Town.BowlStand; site.Face = 180; }
            Thing door = null;
            foreach (var t in Town.transform.GetComponentsInChildren<Thing>(true)) if (t.Id == "bowldoor") { door = t; break; }
            if (door != null)
            {
                var d = Ceo.Def("pinline");
                door.Add(new Act { Name = "Run the business", Minutes = 0, Blocked = s => !OwnBowl ? "You don't own it yet" : null, OnDone = l => l.OpenCeo("pinline") });
                door.Add(new Act { Name = "Buy Pinline Lanes · $" + d.Price.ToString("N0"), Minutes = 5, Line = "Benny, how much for the whole place?", Blocked = s => OwnBowl ? "It's yours" : !CanBuy(s, d.Price) ? ShortBy(s, d.Price) : null, OnDone = l => l.BuyBiz("pinline") });
            }
            if (Bowl != null)
            {
                Bowl.ShoeDesk.Add(new Act { Name = "Add something new", Minutes = 0, Blocked = s => !OwnBowl ? "Only the owner can" : null, OnDone = l => l.BowlUpDial() });
                Bowl.ShoeDesk.Add(new Act { Name = "Run the business", Minutes = 0, Blocked = s => !OwnBowl ? "You don't own it yet" : null, OnDone = l => l.OpenCeo("pinline") });
                for (int k = 0; k < BowlUps.Length; k++) if ((Save.bowlUps & (1 << k)) != 0) PlaceBowlUp(k);
            }
            SetUpTrucks();
        }

        void BowlUpDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < BowlUps.Length; i++)
            {
                int k = i; var u = BowlUps[i];
                bool have = (Save.bowlUps & (1 << k)) != 0;
                items.Add(new RadialDial.Item
                {
                    Label = u.Name, Sub = u.Sub + ". Adds about $" + u.Day + " a day.", Tag = have ? "Yours" : "$" + u.Price.ToString("N0"), Icon = u.Icon,
                    Current = have, Enabled = !have && CanBuy(Save, u.Price),
                    Pick = () =>
                    {
                        if (!CanBuy(Save, u.Price)) { Toast(ShortBy(Save, u.Price), true); return; }
                        PayBusiness(u.Price, u.Name);
                        Save.bowlUps |= 1 << k;
                        var t = PlaceBowlUp(k);
                        Sfx("jingle_skill", 0.6f);
                        Toast(u.Name + " is in. " + (k == 2 ? "The lights come on at night." : "Customers are already lining up."));
                        if (t != null) Burst(t.transform.position + Vector3.up, Shapes.Hex("#3FD0C9"));
                    },
                });
            }
            Hud.OpenDial("Pinline Lanes", items, new RadialDial.Options { Icon = "bowling", Text = "What goes in next? Each one draws more people and you'll see it in the alley.", Confirm = true });
        }

        Thing PlaceBowlUp(int k)
        {
            var t = Bowl.BowlExtra(k);
            if (t == null) return null;
            if (k == 0) t.Add(new Act { Name = "Race on the sims · $6", Minutes = 20, Cost = 6, Main = Need.Fun, Gain = 160, Trains = Skill.Driving, Xp = 30, Pose = Pose.Sit, Line = "Lights out and away we go.", Done = "New lap record!" });
            if (k == 1) t.Add(new Act { Name = "Play the dance game · $3", Minutes = 10, Cost = 3, Main = Need.Fun, Gain = 200, Trains = Skill.Fitness, Xp = 30, Anim = "victory", Also = new[] { (Need.Energy, -20f) }, Line = "Hit it!", Done = "AAA rank!" });
            return t;
        }

        // ---------- Silver Screen Cinema ----------

        class Film { public string Title, Genre, Icon, Color; public float Draw; }

        static readonly Film[] Films =
        {
            new Film { Title = "Midnight Heist", Genre = "Action", Icon = "dollar-banknote", Color = "#B3261E", Draw = 1.25f },
            new Film { Title = "Love in Lisbon", Genre = "Romance", Icon = "wine-glass", Color = "#E8829B", Draw = 1.1f },
            new Film { Title = "Starfall", Genre = "Sci-fi", Icon = "star", Color = "#2D6CDF", Draw = 1.2f },
            new Film { Title = "The Quiet House", Genre = "Horror", Icon = "spiral-calendar", Color = "#2A2A2A", Draw = 1.15f },
            new Film { Title = "Capybara Kingdom", Genre = "Family", Icon = "beaming-face-with-smiling-eyes", Color = "#C28B4E", Draw = 1.3f },
            new Film { Title = "Fast Lane 9", Genre = "Racing", Icon = "racing-car", Color = "#F2B705", Draw = 1.22f },
            new Film { Title = "Deep Blue", Genre = "Adventure", Icon = "ship", Color = "#1E5A8A", Draw = 1.12f },
            new Film { Title = "The Last Laugh", Genre = "Comedy", Icon = "party-popper", Color = "#5E7A5A", Draw = 1.08f },
        };

        /// How many people a film draws this week: every film has a fresh week and a tired one.
        float FilmDraw(int f)
        {
            if (f < 0 || f >= Films.Length) return 1;
            int week = Save.day / 7;
            float fresh = ((week * 7 + f * 13) % 5) / 10f;   // 0 to 0.4
            float tired = Save.cinemaFilm == f ? Mathf.Clamp(Save.day - Save.cinemaSince, 0, 21) / 60f : 0;
            return Films[f].Draw + fresh - 0.2f - tired;
        }

        Film Showing => Save.cinemaFilm >= 0 && Save.cinemaFilm < Films.Length ? Films[Save.cinemaFilm] : Films[(Save.day / 7) % Films.Length];

        void DressFunRoom(Workplace r, BizDef d)
        {
            if (d.Id != "cinema") return;
            if (r.St.TryGetValue("seats", out var seats))
            {
                seats.Add(new Act { Name = "Watch a movie · $14", Minutes = 110, Cost = 14, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Energy, 8f) }, Pose = Pose.Sit, Line = "Shh, it's starting.", OnDone = l => l.FilmDone() });
                seats.Add(new Act { Name = "Watch with popcorn · $23", Minutes = 110, Cost = 23, Main = Need.Fun, Gain = 50, Also = new[] { (Need.Hunger, 20f), (Need.Energy, 8f) }, Pose = Pose.Sit, Prop = "plate", Line = "Extra butter.", OnDone = l => l.FilmDone() });
            }
            if (r.St.TryGetValue("buy", out var buy))
            {
                buy.Add(new Act { Name = "Popcorn and a soda · $9", Minutes = 6, Cost = 9, Main = Need.Hunger, Gain = 200, Prop = "plate", Line = "Large, please." });
                buy.Add(new Act { Name = "Pick what's showing", Minutes = 0, Blocked = s => s.empire.Get("cinema") == null ? "Only the owner picks the films" : null, OnDone = l => l.FilmDial() });
                buy.Add(new Act { Name = "Book a private screening · $450", Minutes = 120, Cost = 450, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 40f) }, Line = "The whole theater, just for us.", Blocked = s => s.empire.Get("cinema") != null ? "It's your theater: just sit down" : null });
            }
            cinemaRoom = r;
            TintScreen();
        }

        Workplace cinemaRoom;
        float screenT;

        void TintScreen()
        {
            if (cinemaRoom == null || cinemaRoom.CinemaScreen == null) return;
            var c = Shapes.Hex(Showing.Color);
            cinemaRoom.CinemaScreen.material.color = Color.Lerp(c, Color.white, 0.55f);
        }

        /// While you're in the cinema the picture on the screen flickers and shifts like a film.
        void FunTick()
        {
            if (cinemaRoom != null && ShopIn == cinemaRoom && cinemaRoom.CinemaScreen != null)
            {
                screenT += Time.deltaTime;
                var c = Shapes.Hex(Showing.Color);
                float k = 0.45f + 0.25f * Mathf.Sin(screenT * 0.7f) + 0.08f * Mathf.Sin(screenT * 5.3f);
                var shot = Color.Lerp(c, new Color(0.95f, 0.9f, 0.8f), k);
                cinemaRoom.CinemaScreen.material.color = shot;
                cinemaRoom.CinemaScreen.material.SetColor("_EmissionColor", shot * 1.4f);
            }
            TruckTick();
        }

        void FilmDone()
        {
            Save.cinemaWatched++;
            var f = Showing;
            string[] lines = { "What a ride.", "I did not see that ending coming.", "Best movie this year.", "I need to see it again.", "That was so good." };
            Toast(f.Title + ": " + lines[Save.cinemaWatched % lines.Length]);
        }

        void FilmDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Films.Length; i++)
            {
                int k = i; var f = Films[i];
                float draw = FilmDraw(k);
                int stars = Mathf.Clamp(Mathf.RoundToInt((draw - 0.8f) * 10), 1, 5);
                items.Add(new RadialDial.Item
                {
                    Label = f.Title, Sub = f.Genre + ". " + (draw >= 1.2f ? "Huge buzz this week" : draw >= 1.05f ? "Good buzz this week" : "Quiet this week") + ": " + Mathf.RoundToInt((draw - 1) * 100).ToString("+0;-0") + "% crowd.",
                    Tag = new string('★', stars), Icon = f.Icon, Tint = Shapes.Hex(f.Color), Current = Save.cinemaFilm == k,
                    Pick = () =>
                    {
                        if (Save.cinemaFilm != k) { Save.cinemaFilm = k; Save.cinemaSince = Save.day; }
                        TintScreen();
                        Sfx("ui_confirm", 0.5f);
                        Toast("Now showing: " + f.Title + ". The marquee guy is up the ladder.");
                    },
                });
            }
            Hud.OpenDial("Now showing", items, new RadialDial.Options { Icon = "clapper-board", Text = "Pick this week's film. Fresh films with buzz pack the house; an old one gets quieter every day it runs.", Confirm = true });
        }

        /// The CEO Desk's demand for the alley and the theater.
        float FunLift(BizState b, BizDef d)
        {
            float k = 1;
            if (d.Id == "pinline")
            {
                bool night = Save.minute >= 18 * 60 || Save.minute < 2 * 60;
                if (Has(b, 0) && night) k *= 1.2f;
                if (Has(b, 2)) k *= 1.15f;
                for (int i = 0; i < BowlUps.Length; i++) if ((Save.bowlUps & (1 << i)) != 0) k *= 1.06f;
            }
            else if (d.Id == "cinema")
            {
                k *= Mathf.Max(0.6f, FilmDraw(Save.cinemaFilm >= 0 ? Save.cinemaFilm : (Save.day / 7) % Films.Length));
                if (Has(b, 1)) k *= 1.15f;
                if (Has(b, 2) && (Save.day % 7 == 0 || Save.day % 7 == 6)) k *= 1.2f;
            }
            return k;
        }

        void FunNewDay()
        {
            // The sims and the dance game take their own coins.
            if (OwnBowl && Save.bowlUps != 0)
            {
                int sum = 0;
                for (int i = 0; i < BowlUps.Length; i++) if ((Save.bowlUps & (1 << i)) != 0) sum += Mathf.RoundToInt(BowlUps[i].Day * UnityEngine.Random.Range(0.8f, 1.2f));
                if (sum > 0) { Earn(sum, "Pinline extras"); Save.bowlUpEarned += sum; }
            }
            TruckNewDay();
        }

        // ---------- The food truck fleet ----------

        public const int TruckPrice = 38000;

        class TruckMenu { public string Name, Icon, Sign; public int Day; }
        class TruckSpot { public string Name, Sub, Icon; public Vector3 Near; public float Traffic; }
        class TruckWrap { public string Name, Body, Stripe; }

        static readonly TruckMenu[] TruckMenus =
        {
            new TruckMenu { Name = "Street tacos", Icon = "taco", Sign = "TACO LOCO", Day = 380 },
            new TruckMenu { Name = "Smash burgers", Icon = "hamburger", Sign = "SMASH BROS", Day = 420 },
            new TruckMenu { Name = "Barbecue", Icon = "cut-of-meat", Sign = "SMOKE RING BBQ", Day = 450 },
            new TruckMenu { Name = "Hot dogs", Icon = "hot-dog", Sign = "TOP DOG", Day = 300 },
            new TruckMenu { Name = "Ice cream", Icon = "ice-cream", Sign = "SCOOP THERE IT IS", Day = 280 },
            new TruckMenu { Name = "Coffee", Icon = "hot-beverage", Sign = "ROLLING BEAN", Day = 260 },
            new TruckMenu { Name = "Wood-fired pizza", Icon = "pizza", Sign = "PIZZA WHEELS", Day = 400 },
        };

        static readonly TruckWrap[] TruckWraps =
        {
            new TruckWrap { Name = "Cherry", Body = "#D6332B", Stripe = "#FFE3A3" },
            new TruckWrap { Name = "Teal", Body = "#2FA7A0", Stripe = "#F7E9C8" },
            new TruckWrap { Name = "Sunshine", Body = "#F2B705", Stripe = "#2B2B2B" },
            new TruckWrap { Name = "Midnight", Body = "#1E2A3A", Stripe = "#F2A0B5" },
            new TruckWrap { Name = "Mint", Body = "#9ED9B8", Stripe = "#E8694F" },
            new TruckWrap { Name = "Chrome", Body = "#C4CACF", Stripe = "#2D6CDF" },
        };

        TruckSpot[] truckSpots;

        TruckSpot[] Spots()
        {
            if (truckSpots != null) return truckSpots;
            var list = new List<TruckSpot>
            {
                new TruckSpot { Name = "Palm Shores boardwalk", Sub = "Beach crowds all day, busiest on weekends", Icon = "beach-with-umbrella", Near = new Vector3(500, 0, -660), Traffic = 1.3f },
                new TruckSpot { Name = "Maple Park", Sub = "Joggers, families and the lunch crowd", Icon = "tent", Near = new Vector3(-70, 0, -32), Traffic = 1.0f },
                new TruckSpot { Name = "Nightlife strip", Sub = "Club Nova and Pinline Lanes let out hungry people late", Icon = "bottle-with-popping-cork", Near = Town != null ? Town.BowlStand : Vector3.zero, Traffic = 1.15f },
            };
            var bay = Town.Site("nestnook");
            if (bay != null) list.Add(new TruckSpot { Name = "Main Street", Sub = "Shoppers and office workers", Icon = "couch-and-lamp", Near = bay.Stand, Traffic = 1.1f });
            truckSpots = list.ToArray();
            return truckSpots;
        }

        readonly List<GameObject> truckObjects = new List<GameObject>();
        readonly List<Vector3> truckStands = new List<Vector3>();
        int windowTruck = -1;

        void SetUpTrucks()
        {
            for (int i = 0; i < Save.trucks.Count; i++) PlaceTruck(i);
        }

        static (int spot, int menu, int wrap) TruckOf(string s)
        {
            var p = s.Split(',');
            return (int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
        }

        /// A clear patch next to the spot: off the road, nothing in the way of a 7 x 3 m truck.
        Vector3 TruckPlace(Vector3 near, out float yaw)
        {
            yaw = 0;
            for (float r = 6; r <= 40; r += 2.5f)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8 + r;
                    var at = near + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                    bool ok = true;
                    for (float x = -3.6f; x <= 3.6f && ok; x += 1.2f)
                        for (float z = -1.6f; z <= 2.6f && ok; z += 1.05f)
                        {
                            var q = at + new Vector3(x, 0, z);
                            if (!Town.Walkable(q) || Town.OnRoad(q)) ok = false;
                        }
                    if (!ok) continue;
                    foreach (var o in truckStands) if ((o - at).sqrMagnitude < 100) { ok = false; break; }
                    if (ok) return at;
                }
            return near;
        }

        void PlaceTruck(int i)
        {
            var (spot, menu, wrap) = TruckOf(Save.trucks[i]);
            var sp = Spots()[Mathf.Clamp(spot, 0, Spots().Length - 1)];
            var m = TruckMenus[Mathf.Clamp(menu, 0, TruckMenus.Length - 1)];
            var w = TruckWraps[Mathf.Clamp(wrap, 0, TruckWraps.Length - 1)];
            var at = TruckPlace(sp.Near, out float yaw);
            ClearTrees(at, 5);
            var go = Town.TruckModel(Town.transform, w.Body, w.Stripe, m.Sign);
            go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Town.Solids.Add(new Rect(at.x - 3.3f, at.z - 0.1f, 6.6f, 2.4f));
            var t = go.AddComponent<Thing>();
            t.Id = "mytruck" + i; t.Title = m.Sign + "  ·  your truck";
            t.Stand = at + new Vector3(-0.8f, 0, -1.4f); t.Face = 0;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.6f, 1.05f); box.size = new Vector3(6.4f, 3.2f, 2.2f);
            int k = i;
            t.Add(new Act { Name = "Work the window", Minutes = 0, Line = "Who's next?", Blocked = s => windowTruck >= 0 ? "You're already serving" : null, OnDone = l => l.StartCoroutine(l.WorkWindow(k)) });
            t.Add(new Act { Name = "Change the menu", Minutes = 0, OnDone = l => l.TruckMenuDial(k, true) });
            t.Add(new Act { Name = "Count today's take", Minutes = 5, Move = "Count", Done = "The crew's doing fine without you." });
            while (truckObjects.Count <= i) { truckObjects.Add(null); truckStands.Add(Vector3.zero); }
            if (truckObjects[i] != null) Destroy(truckObjects[i]);
            truckObjects[i] = go; truckStands[i] = at;
            // A cook in the window.
            var cook = Avatar.Spawn(go.transform, i % 2 == 0 ? "Casual_Male" : "Casual2_Female", 1 + i % 4, i % 6, (i * 3) % 8, i % 5, "Truck cook");
            if (cook != null) { cook.transform.position = at + new Vector3(-0.8f, 0.55f, 0.9f); cook.transform.rotation = Quaternion.Euler(0, 180 + yaw, 0); }
        }

        // Buying: spot, then menu, then wrap.
        void OpenTruckBuy()
        {
            if (Save.trucks.Count >= Spots().Length) { Toast("Every spot already has one of your trucks."); return; }
            if (!CanBuy(Save, TruckPrice)) { Toast(ShortBy(Save, TruckPrice), true); return; }
            var items = new List<RadialDial.Item>();
            var spots = Spots();
            for (int i = 0; i < spots.Length; i++)
            {
                int k = i; var sp = spots[i];
                bool taken = Save.trucks.Exists(x => TruckOf(x).spot == k);
                items.Add(new RadialDial.Item { Label = sp.Name, Sub = taken ? "You already have a truck here" : sp.Sub + ". " + Mathf.RoundToInt((sp.Traffic - 1) * 100).ToString("+0;-0;0") + "% sales.", Icon = sp.Icon, Enabled = !taken, Pick = () => TruckMenuPick(k) });
            }
            Hud.OpenDial("Where does it park?", items, new RadialDial.Options { Icon = "delivery-truck", Text = "A step van kitchen, $" + TruckPrice.ToString("N0") + ". Pick its spot first." });
        }

        int pickSpot, pickMenu;

        void TruckMenuPick(int spot) { pickSpot = spot; TruckMenuDial(-1, false); }

        void TruckMenuDial(int truck, bool change)
        {
            var items = new List<RadialDial.Item>();
            float traffic = truck >= 0 ? Spots()[TruckOf(Save.trucks[truck]).spot].Traffic : Spots()[pickSpot].Traffic;
            int now = truck >= 0 ? TruckOf(Save.trucks[truck]).menu : -1;
            for (int i = 0; i < TruckMenus.Length; i++)
            {
                int k = i; var m = TruckMenus[i];
                items.Add(new RadialDial.Item
                {
                    Label = m.Name, Sub = "\"" + m.Sign + "\". About $" + Mathf.RoundToInt(m.Day * traffic / 10f) * 10 + " a day here.", Icon = m.Icon, Current = now == k,
                    Pick = () =>
                    {
                        if (change)
                        {
                            var (s, _, w) = TruckOf(Save.trucks[truck]);
                            Save.trucks[truck] = s + "," + k + "," + w;
                            PlaceTruck(truck);
                            Toast("New menu, new sign: " + m.Sign + ".");
                        }
                        else { pickMenu = k; TruckWrapDial(); }
                    },
                });
            }
            Hud.OpenDial(change ? "New menu" : "What does it sell?", items, new RadialDial.Options { Icon = "taco", Text = change ? "Swap the menu. The sign over the window changes with it." : "Pick the menu. Some sell more, but every spot gets hungry." });
        }

        void TruckWrapDial()
        {
            var m = TruckMenus[pickMenu];
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < TruckWraps.Length; i++)
            {
                int k = i; var w = TruckWraps[i];
                items.Add(new RadialDial.Item
                {
                    Label = w.Name, Tag = "$" + TruckPrice.ToString("N0"), Sub = m.Sign + " in " + w.Name.ToLower() + ".",
                    Model = p => Town.TruckModel(p, w.Body, w.Stripe, null), ModelKey = "truck" + k,
                    Pick = () =>
                    {
                        if (!CanBuy(Save, TruckPrice)) { Toast(ShortBy(Save, TruckPrice), true); return; }
                        PayBusiness(TruckPrice, "Food truck");
                        Save.trucks.Add(pickSpot + "," + pickMenu + "," + k);
                        int idx = Save.trucks.Count - 1;
                        PlaceTruck(idx);
                        Sfx("jingle_skill", 0.6f);
                        var sp = Spots()[pickSpot];
                        Toast(m.Sign + " is parked at " + sp.Name + ". The crew opens tomorrow morning.");
                        SetWaypoint(truckStands[idx], m.Sign);
                    },
                });
            }
            Hud.OpenDial("Pick the wrap", items, new RadialDial.Options { Icon = "delivery-truck", Text = "The paint and the stripe. You'll see it parked on the street.", Confirm = true });
        }

        /// You at the window: a short rush, one order per meter, tips for good timing.
        IEnumerator WorkWindow(int i)
        {
            if (i < 0 || i >= Save.trucks.Count) yield break;
            windowTruck = i;
            var m = TruckMenus[TruckOf(Save.trucks[i]).menu];
            int orders = 5, pay = 0, tips = 0;
            Hud.Say("Lunch rush!", Hud.Gold, 1.4f);
            for (int o = 0; o < orders; o++)
            {
                float s = 0;
                yield return MiniMeter("Order " + (o + 1) + " of " + orders, "Tap in the green to plate it right", 2.6f + o * 0.25f, 0.28f, p => s = MeterScore(p, 0.28f));
                if (OnlyShots == "fun2") s = 1;
                int price = Mathf.RoundToInt(m.Day / 30f);
                pay += price;
                int tip = s > 0.9f ? 4 : s > 0.6f ? 2 : 0;
                tips += tip;
                Sfx(tip > 0 ? "ui_confirm" : "ui_select_003", 0.5f);
                if (s < 0.35f) Toast("A little messy. They ate it anyway.");
            }
            int total = pay + tips;
            Earn(total, "Food truck window");
            Save.truckEarned += total;
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 12);
            GainXp(Skill.Cooking, 40);
            Toast("Rush done: $" + pay + " in sales, $" + tips + " in tips.");
            windowTruck = -1;
        }

        float truckChat;

        void TruckTick()
        {
            if (Save.trucks.Count == 0 || You == null) return;
            if ((truckChat -= Time.deltaTime) > 0) return;
            truckChat = 3;
            // Walk past one of your trucks around lunch and the crew waves you over.
            float h = Save.minute / 60f;
            if (h < 11 || h > 14) return;
            for (int i = 0; i < truckStands.Count; i++)
                if ((truckStands[i] - You.transform.position).sqrMagnitude < 144 && windowTruck < 0)
                {
                    int k = i;
                    Notify("truckrush" + Save.day + "-" + i, "Your truck crew", "There's a line at the window. Jump in for the rush?", "Help out", () => StartCoroutine(WorkWindow(k)), 6);
                    break;
                }
        }

        void TruckNewDay()
        {
            if (Save.trucks.Count == 0) return;
            int sum = 0;
            var spots = Spots();
            foreach (var s in Save.trucks)
            {
                var (spot, menu, _) = TruckOf(s);
                float traffic = spots[Mathf.Clamp(spot, 0, spots.Length - 1)].Traffic;
                bool weekend = Save.day % 7 == 0 || Save.day % 7 == 6;
                float k = traffic * (weekend ? 1.2f : 1) * UnityEngine.Random.Range(0.8f, 1.15f);
                sum += Mathf.RoundToInt(TruckMenus[Mathf.Clamp(menu, 0, TruckMenus.Length - 1)].Day * k) - 90;   // less gas, food and the crew
            }
            if (sum <= 0) return;
            Earn(sum, "Food trucks");
            Save.truckEarned += sum;
            Notify("trucks" + Save.day, "Your truck crews", "Yesterday the " + (Save.trucks.Count == 1 ? "truck" : Save.trucks.Count + " trucks") + " cleared $" + sum.ToString("N0") + " after food, gas and wages.", "Nice", () => { }, 5);
        }

        // ---------- The Hustles page ----------

        const int FunPage = 13;

        void FunCards(RectTransform body)
        {
            string a = !OwnBowl ? "Buy Pinline Lanes, the bowling alley next to Club Nova, for $380,000. Add racing sims, a dance game and cosmic bowling." :
                "Pinline Lanes is yours." + (Save.bowlUps != 0 ? "\nExtras have earned $" + Save.bowlUpEarned.ToString("N0") + "." : "\nAdd something new at the shoe desk.");
            HustleCard(body, 0, "Bowling and arcade", "bowling", "#1F8A8A", a, new List<(string, bool, Action)>
            {
                ("Go to Pinline Lanes", true, () => { Hud.CloseModal(); SetWaypoint(Town.BowlStand, "Pinline Lanes"); }),
            });
            bool cinema = E.Get("cinema") != null;
            string b = (cinema ? "Silver Screen is yours. Now showing: " + Showing.Title + "." : "The old Silver Screen Cinema on Pinecrest's Main Street sells for $260,000. Now showing: " + Showing.Title + ".") + "\n" + Save.cinemaWatched + " movies watched.";
            HustleCard(body, 1, "Movie theater", "clapper-board", "#8E2A2A", b, new List<(string, bool, Action)>
            {
                ("Go to the cinema", true, () => { Hud.CloseModal(); var s = Town.Site("cinema"); if (s != null) SetWaypoint(s.Stand, "Silver Screen Cinema"); }),
            });
            string c = Save.trucks.Count == 0 ? "Buy a step van kitchen for $38,000. Pick the spot, the menu and the wrap; the crew earns every day and you can work the window yourself." :
                Save.trucks.Count + " truck" + (Save.trucks.Count == 1 ? "" : "s") + " on the street. Earned $" + Save.truckEarned.ToString("N0") + ".";
            HustleCard(body, 2, "Food trucks", "delivery-truck", "#D6332B", c, new List<(string, bool, Action)>
            {
                (Save.trucks.Count >= Spots().Length ? "Every spot is full" : "Buy a truck · $38,000", Save.trucks.Count < Spots().Length, () => { Hud.CloseModal(); OpenTruckBuy(); }),
            });
        }
    }
}
