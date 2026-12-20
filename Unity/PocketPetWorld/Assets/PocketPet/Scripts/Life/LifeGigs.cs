using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Three more side hustles: Hopp ride share in your own car, a Stitchly online shop
    /// run from your computer, and a backyard garden whose harvest you sell at the
    /// weekend market in Maple Park.
    public partial class Life
    {
        int hustlePage;

        void SetUpGigs()
        {
            SetUpRides();
            SetUpShop();
            SetUpGarden();
            SetUpNight();
            SetUpCrew();
            SetUpEmpire();
        }

        void GigsTick(float minutes)
        {
            RideTick(minutes);
            ShopTick(minutes);
            MarketTick();
            NightTick(minutes);
        }

        void GigsNewDay()
        {
            ShopNewDay();
            GardenNewDay();
            NightNewDay();
            BlogNewDay();
            BillsNewDay();
        }

        // ================= Hopp ride share =================

        static readonly (string name, Vector3 at)[] RideSpots =
        {
            ("Bean & Bloom", new Vector3(-35, 0, -56.7f)),
            ("Main Street", new Vector3(22, 0, -56.9f)),
            ("Hearth Kitchen", new Vector3(78, 0, -56.7f)),
            ("Maple Clinic", new Vector3(-24, 0, -67.3f)),
            ("Corner Deli", new Vector3(-13, 0, -67.3f)),
            ("Brightside Co.", new Vector3(2, 0, -106.8f)),
            ("Downtown Avenue", new Vector3(58, 0, -106.8f)),
            ("Maple Park", new Vector3(-50.5f, 0, -64f)),
            ("Maple Lane", new Vector3(-6, 0, -16.6f)),
            ("Row Motors", new Vector3(122, 0, -30)),
        };
        static readonly string[] RiderNames = { "Alex", "Priya", "Sam", "Ruby", "Omar", "Lena", "Diego", "Hana", "Felix", "Tara", "Kofi", "Mina", "Iris", "Noah" };

        int rideStage;            // 0 waiting, 1 offered, 2 heading to pickup, 3 rider on board
        float rideClock, rideNext = 12, offerUntil, rideStart;
        int ridePick, rideDrop, rideFare, rideBumps;
        string riderName;
        Avatar rider;
        GameObject beacon;
        Car bumpCar;

        void SetUpRides()
        {
            beacon = new GameObject("Ride beacon");
            beacon.transform.SetParent(Town.transform, false);
            var glow = Shapes.Glow(Shapes.Hex("#FFC93C"));
            Shapes.Cylinder(beacon.transform, new Vector3(0, 4, 0), new Vector3(0.22f, 4, 0.22f), glow, "Pillar");
            Shapes.Cylinder(beacon.transform, new Vector3(0, 0.03f, 0), new Vector3(2.6f, 0.02f, 2.6f), Shapes.Mat(Shapes.Hex("#FFC93C"), 0.2f), "Ring");
            Shapes.Cylinder(beacon.transform, new Vector3(0, 0.04f, 0), new Vector3(2.2f, 0.02f, 2.2f), Shapes.Mat(Shapes.Hex("#2B3A55"), 0.2f), "Ring inner");
            Shapes.Ball(beacon.transform, new Vector3(0, 8.3f, 0), 0.5f, glow, "Top");
            beacon.SetActive(false);
        }

        float RideRating => Save.rides == 0 ? 5 : Save.rideStars / Save.rides;

        void RideTick(float minutes)
        {
            if (beacon != null && beacon.activeSelf) beacon.transform.Rotate(0, minutes * 20, 0);
            if (!Save.rideOnline) return;
            if (rideStage == 1 && Now > offerUntil) { rideStage = 0; Toast("Hopp: the ride request went to another driver."); }
            if (rideStage != 0 || !InCar || testing) return;
            rideClock += minutes;
            if (rideClock >= rideNext) MakeOffer();
        }

        void MakeOffer()
        {
            rideClock = 0;
            var car = MyCar.transform.position;
            var near = new List<int>();
            for (int i = 0; i < RideSpots.Length; i++) { float d = (RideSpots[i].at - car).magnitude; if (d > 25 && d < 170) near.Add(i); }
            if (near.Count == 0) { rideNext = 8; return; }
            ridePick = near[UnityEngine.Random.Range(0, near.Count)];
            do rideDrop = UnityEngine.Random.Range(0, RideSpots.Length); while ((RideSpots[rideDrop].at - RideSpots[ridePick].at).magnitude < 60);
            riderName = RiderNames[UnityEngine.Random.Range(0, RiderNames.Length)];
            float dist = (RideSpots[rideDrop].at - RideSpots[ridePick].at).magnitude * 1.3f;
            rideFare = Mathf.RoundToInt((6 + dist * 0.11f) * (Save.ridePlus ? 1.5f : 1));
            rideStage = 1;
            offerUntil = Now + 25;
            Sfx("ui_confirmation_002", 0.5f);
            Buzz();
        }

        void AcceptRide()
        {
            rideStage = 2;
            var at = RideSpots[ridePick].at;
            rider = Avatar.Spawn(Town.transform, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 12), UnityEngine.Random.Range(0, 8), riderName);
            rider.transform.position = at;
            rider.Play("idle", false, true);
            ShowGoal(at);
            Toast("Pick up " + riderName + " at " + RideSpots[ridePick].name + ". Follow the gold dot on your map.");
            Sfx("ui_click_002", 0.5f);
        }

        void ShowGoal(Vector3? at)
        {
            beacon.SetActive(at != null);
            if (at != null) beacon.transform.position = at.Value;
            Dash.SetTarget(at, Shapes.Hex("#FFC93C"));
        }

        void PickUpRider()
        {
            if (rider != null) Destroy(rider.gameObject);
            rideStage = 3;
            rideStart = Now;
            rideBumps = 0;
            bumpCar = MyCar;
            bumpCar.Bumped += RideBump;
            ShowGoal(RideSpots[rideDrop].at);
            Toast(riderName + ": \"Hi! " + RideSpots[rideDrop].name + ", please.\"");
            Sfx("ui_open_002", 0.5f);
        }

        void RideBump(float speed)
        {
            if (rideStage != 3) return;
            rideBumps++;
            Toast(riderName + ": \"Whoa! Careful!\"", true);
        }

        void DropOffRider()
        {
            if (bumpCar != null) bumpCar.Bumped -= RideBump;
            bumpCar = null;
            float dist = (RideSpots[rideDrop].at - RideSpots[ridePick].at).magnitude * 1.3f;
            float took = Now - rideStart, expected = dist / 8f + 25;
            int stars = Mathf.Clamp(5 - rideBumps - (took > expected * 1.6f ? 1 : 0), 1, 5);
            int tip = stars >= 5 ? Mathf.RoundToInt(rideFare * 0.25f) : stars == 4 ? Mathf.RoundToInt(rideFare * 0.1f) : 0;
            HustleEarn(rideFare + tip);
            Save.rides++;
            Save.rideStars += stars;
            GainXp(Skill.Driving, 25);
            ShowGoal(null);
            var at = RideSpots[rideDrop].at;
            var bye = Avatar.Spawn(Town.transform, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, 1, 2, 3, 0, riderName);
            bye.transform.position = at;
            bye.Play("victory", true);
            Destroy(bye.gameObject, 5);
            Toast(new string('★', stars) + new string('☆', 5 - stars) + "  " + riderName + " paid $" + rideFare + (tip > 0 ? " + $" + tip + " tip" : "") + ".");
            Sfx(stars >= 4 ? "jingle_skill" : "ui_confirmation_002", 0.6f);
            rideStage = 0;
            rideNext = UnityEngine.Random.Range(12f, 35f);
            if (!Save.ridePlus && Save.rides >= 20 && RideRating >= 4.5f)
            {
                Save.ridePlus = true;
                Toast("You made Hopp Plus! Fares are 50% higher now.");
            }
        }

        void GoOffline()
        {
            Save.rideOnline = false;
            if (rideStage >= 2) Toast("Hopp: you went offline and the ride was canceled.");
            if (rider != null) Destroy(rider.gameObject);
            if (bumpCar != null) bumpCar.Bumped -= RideBump;
            bumpCar = null;
            rideStage = 0;
            ShowGoal(null);
        }

        /// The ride share's button on the dashboard: accept, pick up or drop off.
        bool RideAction(out string text, out Action act)
        {
            text = null; act = null;
            if (!Save.rideOnline || rideStage == 0) return false;
            var p = MyCar.transform.position;
            bool slow = Mathf.Abs(MyCar.Speed) < 1.5f;
            if (rideStage == 1)
            {
                text = "Hopp: " + riderName + " · " + RideSpots[ridePick].name + " → " + RideSpots[rideDrop].name + " · $" + rideFare + "  ·  Accept";
                act = AcceptRide;
                return true;
            }
            if (rideStage == 2)
            {
                var at = RideSpots[ridePick].at;
                if (rider != null)
                {
                    var look = p - rider.transform.position; look.y = 0;
                    if (look.sqrMagnitude > 0.1f) rider.transform.rotation = Quaternion.Slerp(rider.transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4);
                }
                if ((at - p).magnitude < 9 && slow) { text = "Pick up " + riderName; act = PickUpRider; return true; }
                return false;
            }
            var drop = RideSpots[rideDrop].at;
            if ((drop - p).magnitude < 9 && slow) { text = "Drop off " + riderName + "  ·  $" + rideFare; act = DropOffRider; return true; }
            return false;
        }

        // ================= Stitchly online shop =================

        static readonly (string name, string plural, int cost, int price, int minutes, int skill)[] Crafts =
        {
            ("Sticker pack", "sticker packs", 2, 9, 30, 0),
            ("Candle", "candles", 6, 22, 45, 2),
            ("Knit scarf", "knit scarves", 10, 45, 60, 4),
            ("Framed print", "framed prints", 18, 90, 60, 6),
        };
        Thing computer;
        int ShopPrice(int i) => Mathf.RoundToInt(Crafts[i].price * (Save.shopLevel >= 2 ? 1.2f : 1));

        void SetUpShop()
        {
            computer = Home.Things.Find(t => t.Id == "computer");
            if (computer == null) return;
            computer.Add(new Act { Name = "Run my Stitchly shop", Minutes = 2, Pose = Pose.Sit, Blocked = s => s.shopLevel == 0 ? "Open a shop in the Side hustles app first" : null, OnDone = l => l.OpenShop() });
            for (int i = 0; i < Crafts.Length; i++)
            {
                int k = i;
                computer.Add(new Act { Name = "Make: " + Crafts[i].name, Minutes = Crafts[i].minutes, Pose = Pose.Sit, Hidden = true, Trains = Skill.Creativity, Xp = 40, Also = new[] { (Need.Fun, 10f) }, OnDone = l => l.Crafted(k) });
            }
            computer.Add(new Act { Name = "Pack the orders", Minutes = 15, Pose = Pose.Sit, Hidden = true, OnDone = l => { l.Save.shopPacked = l.Save.shopOrders.Count; l.Toast(l.Save.shopPacked + " package" + (l.Save.shopPacked == 1 ? "" : "s") + " ready. Drop them in your mailbox."); } });
            Home.Mailbox.Add(new Act { Name = "Mail Stitchly packages", Minutes = 3, Anim = "pickup", Loop = false, Prop = "book", Blocked = s => s.shopPacked <= 0 ? "No packages to mail" : null, OnDone = l => l.ShipOrders() });
        }

        void Crafted(int i)
        {
            Save.shopStock[i]++;
            Toast("You made a " + Crafts[i].name.ToLower() + ". It's listed on Stitchly for $" + ShopPrice(i) + ".");
            Sfx("ui_confirmation_002", 0.5f);
        }

        void ShopTick(float minutes)
        {
            if (Save.shopLevel == 0) return;
            for (int i = 0; i < Crafts.Length; i++)
            {
                if (Save.shopStock[i] <= 0) continue;
                float p = minutes / 60f * 0.11f * (Save.shopRating / 4.5f) * (Save.shopLevel >= 2 ? 1.6f : 1);
                if (UnityEngine.Random.value >= p) continue;
                Save.shopStock[i]--;
                Save.shopOrders.Add(i + ":" + Save.day);
                Toast("Stitchly: someone bought your " + Crafts[i].name.ToLower() + "! Pack it at your computer.");
                Sfx("ui_confirmation_002", 0.4f);
            }
        }

        void ShipOrders()
        {
            int n = Mathf.Min(Save.shopPacked, Save.shopOrders.Count), total = 0;
            for (int k = 0; k < n; k++)
            {
                var parts = Save.shopOrders[0].Split(':');
                int item = int.Parse(parts[0]), day = int.Parse(parts[1]);
                total += ShopPrice(item);
                Save.shopRating = Mathf.Clamp(Save.shopRating + (Save.day - day <= 1 ? 0.06f : -0.12f), 1, 5);
                Save.shopOrders.RemoveAt(0);
            }
            Save.shopPacked = 0;
            Save.shopSales += n;
            HustleEarn(total);
            Toast("Mailed " + n + " package" + (n == 1 ? "" : "s") + ". Stitchly paid you $" + total + ".");
            Sfx("jingle_skill", 0.5f);
        }

        void ShopNewDay()
        {
            int late = Save.shopOrders.RemoveAll(o => Save.day - int.Parse(o.Split(':')[1]) >= 3);
            if (late > 0)
            {
                Save.shopPacked = Mathf.Min(Save.shopPacked, Save.shopOrders.Count);
                Save.shopRating = Mathf.Clamp(Save.shopRating - 0.3f * late, 1, 5);
                Toast("Stitchly: " + late + " order" + (late == 1 ? " was" : "s were") + " canceled because they never shipped.", true);
            }
        }

        void OpenShop()
        {
            Hud.OpenModal("Stitchly  ·  " + Save.name + "'s shop", new Vector2(1200, 700), out var body);
            var head = Ui.Label("Head", body, Save.shopRating.ToString("0.0") + " ★  ·  " + Save.shopSales + " sold" + (Save.shopLevel >= 2 ? "  ·  Pro shop" : ""), 24, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 32));
            int creativity = SkillLevel(Skill.Creativity);
            for (int i = 0; i < Crafts.Length; i++)
            {
                var c = Crafts[i];
                float w = 274, x = i * (w + 12);
                var card = Hud.Card(c.name, body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -46), new Vector2(w, 400));
                var art = Ui.Panel("Art", card.transform, Shapes.Hex(new[] { "#8E6CDE", "#F2A23A", "#E86BA0", "#3FA8A0" }[i]), false, 1.6f);
                Ui.Place(art.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(w - 24, 110));
                var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                ic.transform.SetParent(art.transform, false);
                ic.sprite = Icons.Get(new[] { "heart", "lights", "shirt", "home" }[i]); ic.raycastTarget = false;
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 60);
                var name = Ui.Label("Name", card.transform, c.name, 27, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -134), new Vector2(w - 28, 36));
                var info = Ui.Label("Info", card.transform, "Sells for $" + ShopPrice(i) + "\nIn stock: " + Save.shopStock[i] + "\nCosts $" + c.cost + " · " + c.minutes + " min to make", 20, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -176), new Vector2(w - 28, 110));
                bool skillOk = creativity >= c.skill, money = CanBuy(Save, c.cost);
                int k = i;
                string label = !skillOk ? "Creativity " + c.skill + " needed" : !money ? "Need $" + c.cost : "Make one";
                var b = Hud.Pill(card.transform, label, skillOk && money ? Hud.Mint : new Color(1, 1, 1, 0.08f), skillOk && money ? Hud.Ink : Hud.Muted, 21, () =>
                {
                    if (!skillOk || !money) { Sfx("ui_error_004", 0.4f); return; }
                    Hud.CloseModal();
                    Spend(c.cost, "Craft supplies");
                    You.Enqueue(computer, computer.Get("Make: " + c.name));
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(w - 28, 60));
            }
            int waiting = Save.shopOrders.Count;
            var orders = Ui.Label("Orders", body, waiting == 0 ? "No orders yet. Keep things in stock and buyers will find you." : waiting + " order" + (waiting == 1 ? "" : "s") + " waiting" + (Save.shopPacked > 0 ? ", " + Save.shopPacked + " packed. Mail them at your mailbox." : ". Pack them, then mail them at your mailbox. Ship within a day to keep your rating up."), 22, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(orders.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 20), new Vector2(820, 70));
            bool canPack = waiting > Save.shopPacked;
            var pack = Hud.Pill(body, "Pack orders · 15 min", canPack ? Hud.Mint : new Color(1, 1, 1, 0.08f), canPack ? Hud.Ink : Hud.Muted, 22, () =>
            {
                if (!canPack) return;
                Hud.CloseModal();
                You.Enqueue(computer, computer.Get("Pack the orders"));
            });
            Ui.Place((RectTransform)pack.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 16), new Vector2(300, 66));
        }

        // ================= Backyard garden and the weekend market =================

        static readonly (string name, int seed, int days, int yield, int price, string model, string color)[] Crops =
        {
            ("Carrots", 3, 2, 4, 4, "carrot", "#E8862A"),
            ("Strawberries", 5, 3, 6, 5, "strawberry", "#D8352A"),
            ("Corn", 4, 3, 4, 6, "corn", "#F2C14E"),
            ("Watermelons", 8, 5, 2, 22, "watermelon", "#3E9E5C"),
        };
        static Vector3 BedAt(int i) => new Vector3(4.6f + i * 1.55f, 0, 13.4f);
        static readonly Vector3 MarketAt = new Vector3(-57.5f, 0, -71f);
        readonly Transform[] bedCrops = new Transform[4];
        readonly Renderer[] bedSoil = new Renderer[4];
        readonly List<Avatar> marketShoppers = new List<Avatar>();
        GameObject marketCrates;

        bool BedReady(int i) => Save.bedCrop[i] >= 0 && Save.bedGrowth[i] >= Crops[Save.bedCrop[i]].days;
        static bool MarketDay(int day) => day % 7 == 6 || day % 7 == 0;
        bool MarketOpen => MarketDay(Save.day) && Save.minute >= 8 * 60 && Save.minute < 14 * 60;

        void SetUpGarden()
        {
            if (Save.gardenOn) BuildBeds();
            BuildMarket();
        }

        void BuildBeds()
        {
            var wood = Look.Wood("#8C6646", 1);
            for (int i = 0; i < 4; i++)
            {
                var at = BedAt(i);
                var bed = new GameObject("Garden bed " + (i + 1));
                bed.transform.SetParent(Home.transform, false);
                bed.transform.position = at;
                Shapes.RoundedBox(bed.transform, new Vector3(0, 0.16f, 0), new Vector3(1.15f, 0.32f, 2.0f), wood, "Frame", false, 0.03f);
                var soil = Shapes.Box(bed.transform, new Vector3(0, 0.31f, 0), new Vector3(1.0f, 0.04f, 1.85f), new Material(Shapes.Mat(Shapes.Hex("#5A3E2B"), 0.1f)), "Soil");
                bedSoil[i] = soil.GetComponent<Renderer>();
                var crops = new GameObject("Crops").transform;
                crops.SetParent(bed.transform, false);
                bedCrops[i] = crops;
                Home.BlockArea(at, 0, new Vector3(1.15f, 1, 2.0f));
                var t = bed.AddComponent<Thing>();
                t.Id = "bed" + i; t.Title = "Garden bed";
                t.Stand = at + new Vector3(0, 0, -1.55f); t.Face = 0;
                var box = bed.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.3f, 0); box.size = new Vector3(1.2f, 0.7f, 2.05f);
                int b = i;
                for (int c = 0; c < Crops.Length; c++)
                {
                    int k = c;
                    t.Add(new Act { Name = "Plant " + Crops[c].name.ToLower() + " · $" + Crops[c].seed, Minutes = 20, Anim = "pickup", Cost = Crops[c].seed, Trains = Skill.Fitness, Xp = 10,
                        Blocked = s => s.bedCrop[b] >= 0 ? "Growing " + Crops[s.bedCrop[b]].name.ToLower() : null, OnDone = l => l.Plant(b, k) });
                }
                t.Add(new Act { Name = "Water the bed", Minutes = 8, Anim = "pickup",
                    Blocked = s => s.bedCrop[b] < 0 ? "Nothing planted" : BedReady(b) ? "Ready to harvest!" : s.bedWatered[b] == s.day ? "Already watered today" : null,
                    OnDone = l => { l.Save.bedWatered[b] = l.Save.day; l.RefreshBed(b); l.Toast("Watered. Water it every day and it'll grow overnight."); } });
                t.Add(new Act { Name = "Harvest", Minutes = 15, Anim = "pickup", Trains = Skill.Fitness, Xp = 10, Blocked = s => BedReady(b) ? null : s.bedCrop[b] < 0 ? "Nothing planted" : "Not ripe yet", OnDone = l => l.Harvest(b) });
                RefreshBed(i);
            }
        }

        void Plant(int bed, int crop)
        {
            Save.bedCrop[bed] = crop;
            Save.bedGrowth[bed] = 0;
            Save.bedWatered[bed] = Save.day;
            RefreshBed(bed);
            Toast(Crops[crop].name + " planted and watered. Ready in " + Crops[crop].days + " days if you water every day.");
        }

        void Harvest(int bed)
        {
            int c = Save.bedCrop[bed];
            Save.produce[c] += Crops[c].yield;
            Save.bedCrop[bed] = -1;
            Save.bedGrowth[bed] = 0;
            RefreshBed(bed);
            Burst(BedAt(bed) + Vector3.up, Shapes.Hex(Crops[c].color));
            Sfx("jingle_skill", 0.5f);
            Toast("You picked " + Crops[c].yield + " " + Crops[c].name.ToLower() + ". Sell them at the Saturday Market in Maple Park.");
        }

        void GardenNewDay()
        {
            if (!Save.gardenOn) return;
            int prev = Save.day - 1;
            for (int i = 0; i < 4; i++)
            {
                if (Save.bedCrop[i] < 0 || BedReady(i)) { RefreshBed(i); continue; }
                if (Save.bedWatered[i] == prev)
                {
                    Save.bedGrowth[i] += 1;
                    if (BedReady(i)) Toast("Your " + Crops[Save.bedCrop[i]].name.ToLower() + " are ready to harvest!");
                }
                RefreshBed(i);
            }
            if (MarketDay(Save.day)) Toast("It's market day! The Saturday Market in Maple Park is open 8 AM to 2 PM.");
        }

        void RefreshBed(int i)
        {
            if (bedCrops[i] == null) return;
            foreach (Transform t in bedCrops[i]) Destroy(t.gameObject);
            bool wet = Save.bedWatered[i] == Save.day;
            if (bedSoil[i] != null) Shapes.SetColor(bedSoil[i].sharedMaterial, Shapes.Hex(wet ? "#3E2A1D" : "#5A3E2B"));
            int c = Save.bedCrop[i];
            if (c < 0) return;
            float f = Mathf.Clamp01((Save.bedGrowth[i] + 0.35f) / Crops[c].days);
            bool ready = BedReady(i);
            var leaf = Shapes.Mat(Shapes.Hex(c == 2 ? "#7FAF4A" : "#5BAA6E"), 0.3f);
            for (int r = 0; r < 2; r++)
                for (int k = 0; k < 4; k++)
                {
                    var p = new Vector3(-0.25f + r * 0.5f, 0.33f, -0.66f + k * 0.44f);
                    float h = (c == 2 ? 0.9f : c == 3 ? 0.2f : 0.3f) * f;
                    if (c == 2) Shapes.Cylinder(bedCrops[i], p + Vector3.up * h / 2, new Vector3(0.06f, h / 2, 0.06f), leaf, "Stalk");
                    Shapes.Ball(bedCrops[i], p + Vector3.up * (c == 2 ? h : h * 0.5f), 0.1f + 0.14f * f, leaf, "Leaves");
                    if (ready && (k + r) % (c == 3 ? 3 : 1) == 0)
                    {
                        float s = c == 3 ? 0.42f : c == 2 ? 0.28f : 0.16f;
                        var m = Catalog.Spawn(bedCrops[i], new[] { Crops[c].model }, p + new Vector3(0.08f, c == 2 ? h * 0.6f : 0.02f, 0.05f), k * 70, new Vector3(s, s, s), true, Crops[c].name);
                        if (c == 2) m.transform.localRotation = Quaternion.Euler(0, k * 70, 20);
                    }
                }
        }

        void BuildMarket()
        {
            ClearTrees(MarketAt, 6.5f);
            var root = new GameObject("Saturday Market").transform;
            root.SetParent(Town.transform, false);
            root.position = MarketAt;
            root.rotation = Quaternion.Euler(0, 90, 0);    // the counter faces east, toward Park Road
            var wood = Look.Wood("#B98A5E", 1);
            Shapes.RoundedBox(root, new Vector3(0, 0.5f, 0), new Vector3(3.2f, 1.0f, 0.9f), wood, "Counter", false, 0.04f);
            Shapes.RoundedBox(root, new Vector3(0, 1.02f, 0), new Vector3(3.3f, 0.06f, 1.0f), Look.Wood("#8C6646", 1), "Top", false, 0.02f);
            foreach (var x in new[] { -1.55f, 1.55f })
            {
                Shapes.Box(root, new Vector3(x, 1.3f, -0.4f), new Vector3(0.08f, 2.6f, 0.08f), wood, "Post");
                Shapes.Box(root, new Vector3(x, 1.2f, 0.45f), new Vector3(0.08f, 2.4f, 0.08f), wood, "Post");
            }
            for (int s = 0; s < 6; s++)
            {
                var stripe = Shapes.Box(root, new Vector3(-1.4f + s * 0.56f, 2.55f, 0.05f), new Vector3(0.56f, 0.05f, 1.3f), Shapes.Mat(Shapes.Hex(s % 2 == 0 ? "#3E9E5C" : "#F4EFE6"), 0.3f), "Awning");
                stripe.transform.localRotation = Quaternion.Euler(-10, 0, 0);
            }
            Town.Sign(root.TransformPoint(new Vector3(0, 2.95f, 0.56f)), 90, "Saturday Market", "#3E7B4F", 2.8f, 0.42f, root);
            Town.Sign(root.TransformPoint(new Vector3(0, 2.95f, 0.44f)), 270, "Saturday Market", "#3E7B4F", 2.8f, 0.42f, root);
            marketCrates = new GameObject("Crates");
            marketCrates.transform.SetParent(root, false);
            for (int c = 0; c < 4; c++)
            {
                var at = new Vector3(-1.2f + c * 0.8f, 1.05f, 0.1f);
                Shapes.RoundedBox(marketCrates.transform, at + new Vector3(0, 0.1f, 0), new Vector3(0.65f, 0.2f, 0.5f), Look.Wood("#D8B07A", 1), "Crate", false, 0.02f);
                for (int k = 0; k < 3; k++)
                {
                    float s = c == 3 ? 0.3f : c == 2 ? 0.22f : 0.13f;
                    Catalog.Spawn(marketCrates.transform, new[] { Crops[c].model }, at + new Vector3(-0.18f + k * 0.18f, 0.2f, (k % 2) * 0.08f), k * 50, new Vector3(s, s, s), true, Crops[c].name);
                }
            }
            Town.Solids.Add(new Rect(MarketAt.x - 0.5f, MarketAt.z - 1.65f, 1.0f, 3.3f));
            var thing = root.gameObject.AddComponent<Thing>();
            thing.Id = "market"; thing.Title = "Saturday Market";
            thing.Stand = MarketAt + new Vector3(-1.25f, 0, 0); thing.Face = 90;
            var box = root.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.2f, 0); box.size = new Vector3(3.4f, 2.6f, 1.2f);
            thing.Add(new Act { Name = "Sell your harvest", Minutes = 60, Main = Need.Social, Gain = 40, Trains = Skill.Charisma, Xp = 30, Line = "Fresh from my garden!",
                Blocked = s => !MarketDay(s.day) ? "Open Saturday and Sunday, 8 AM to 2 PM" : s.minute < 8 * 60 ? "Opens at 8 AM" : s.minute >= 14 * 60 ? "Closed at 2 PM. Back next weekend" : Produce() == 0 ? "Nothing to sell. Grow some in your backyard" : null,
                OnDone = l => l.SellHarvest() });
            // Weekend shoppers browsing the stall.
            var looks = new[] { ("Casual2_Female", 2, 3, 5, 0), ("OldClassy_Female", 1, 5, 4, 6), ("Casual3_Male", 3, 1, 8, 3) };
            for (int i = 0; i < looks.Length; i++)
            {
                var (m, sk, h, top, bot) = looks[i];
                var a = Avatar.Spawn(Town.transform, m, sk, h, top, bot, "Shopper");
                a.transform.position = MarketAt + new Vector3(1.4f + (i % 2) * 0.5f, 0, -1.1f + i * 1.1f);
                a.transform.rotation = Quaternion.Euler(0, 270 + (i - 1) * 20, 0);
                a.Play("idle", false, true);
                a.gameObject.SetActive(false);
                marketShoppers.Add(a);
            }
        }

        int Produce() { int n = 0; foreach (var p in Save.produce) n += p; return n; }

        void MarketTick()
        {
            bool open = MarketOpen;
            foreach (var a in marketShoppers) if (a.gameObject.activeSelf != open) a.gameObject.SetActive(open);
        }

        void SellHarvest()
        {
            int charisma = SkillLevel(Skill.Charisma);
            int room = 8 + 2 * charisma, sold = 0, total = 0;
            for (int c = Crops.Length - 1; c >= 0 && room > 0; c--)
            {
                int n = Mathf.Min(room, Save.produce[c]);
                Save.produce[c] -= n; room -= n; sold += n;
                total += Mathf.RoundToInt(n * Crops[c].price * (1 + 0.05f * charisma));
            }
            Save.marketSales += sold;
            HustleEarn(total);
            Toast("You sold " + sold + " things at the market for $" + total + "." + (Produce() > 0 ? " " + Produce() + " left." : ""));
            Sfx("jingle_skill", 0.5f);
        }

        // ================= The second page of the Side hustles app =================

        void HustlePager(RectTransform body)
        {
            // A tab per kind of hustle down the left side.
            (string name, string sub, string icon, string color)[] tabs =
            {
                ("Around town", "Lemonade, dog walks, car flips", "cup", "#E0A21A"),
                ("Gigs & online", "Rides, online shop, garden", "car", "#FF6B5A"),
                ("After dark", "Vic, your crew, turf", "lights", "#5E4B8B"),
                ("Empire", "Kingpin, college, pharmacy", "heart", "#2FA36B"),
                ("Nightlife", "Club Nova", "lights", "#C13BFF"),
                ("Network", "Dealers, planes, cops", "map", "#C9822B"),
                ("Hit jobs", "Sniper contracts, $10k+", "run", "#B23A30"),
                ("Crew war", "Roll on rival crews", "run", "#FF6B6B"),
                ("Smuggling", "Bulk orders, kingpin", "map", "#2BB3A3"),
            };
            float step = tabs.Length > 8 ? 70 : tabs.Length > 7 ? 78 : tabs.Length > 6 ? 84 : tabs.Length > 5 ? 92 : 104, tall = step - 6;
            for (int i = 0; i < tabs.Length; i++)
            {
                int page = i;
                bool on = hustlePage == i;
                var tab = Hud.Card("Tab", body, on ? new Color(1, 1, 1, 0.16f) : new Color(1, 1, 1, 0.05f));
                Ui.Place(tab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44 - i * step), new Vector2(250, tall));
                var dot = Ui.Panel("Color", tab.transform, Shapes.Hex(tabs[i].color), false, 1.4f);
                Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, tall < 70 ? -9 : tall < 76 ? -6 : -10), new Vector2(46, 46));
                var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                ic.transform.SetParent(dot.transform, false);
                ic.sprite = Icons.Get(tabs[i].icon); ic.raycastTarget = false;
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 30);
                var tn = Ui.Label("Name", tab.transform, tabs[i].name, 24, on ? Color.white : new Color(1, 1, 1, 0.8f), true, TextAnchor.MiddleLeft);
                bool tight = tall < 76;   // eight tabs: tuck the subtitle up a little
                bool tiny = tall < 70;    // nine tabs: tighter still
                Ui.Place(tn.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(72, tiny ? -2 : tight ? -6 : -10), new Vector2(172, tiny ? 40 : 46));
                var ts = Ui.Label("Sub", tab.transform, tabs[i].sub, tight ? 16 : 17, Hud.Muted, false, TextAnchor.UpperLeft);
                float sy = tiny ? 40 : tight ? 50 : 56;
                Ui.Place(ts.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(tiny ? 72 : 16, -sy), new Vector2(tiny ? 172 : 226, Mathf.Max(20, tall - sy)));
                if (on)
                {
                    var bar = Ui.Panel("On", tab.transform, Shapes.Hex(tabs[i].color), false, 1f);
                    bar.sprite = null;
                    Ui.Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -6), new Vector2(5, tall - 12));
                }
                var btn = tab.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { if (hustlePage == page) return; Sfx("ui_select_003", 0.5f); hustlePage = page; Hud.CloseModal(); OpenHustles(); });
            }
        }

        void OpenGigs(RectTransform body)
        {
            // Hopp.
            string rideLines = (Save.rideOnline ? "You're online. Get in your car and ride requests will pop up on your dashboard." : "Drive people around town in your own car. Fares grow with the distance, and smooth rides earn tips.")
                + "\n" + Save.rides + " rides" + (Save.rides > 0 ? "  ·  " + RideRating.ToString("0.0") + " ★" : "") + (Save.ridePlus ? "\nHopp Plus: fares +50%." : "\nHopp Plus at 20 rides with 4.5 ★.");
            var rideButtons = new List<(string, bool, Action)>
            {
                (Save.rideOnline ? "Go offline" : "Go online", true, () => { if (Save.rideOnline) GoOffline(); else { Save.rideOnline = true; rideClock = 0; rideNext = 6; Toast("Hopp: you're online. Get in your car to get rides."); } Hud.CloseModal(); OpenHustles(); }),
            };
            HustleCard(body, 0, "Hopp rides", "car", "#FF6B5A", rideLines, rideButtons);

            // Stitchly.
            string shopLines = Save.shopLevel == 0
                ? "Make stickers, candles, scarves and prints at your computer and sell them online. Pack orders and mail them from your mailbox."
                : Save.shopRating.ToString("0.0") + " ★  ·  " + Save.shopSales + " sold\n" + Save.shopOrders.Count + " orders waiting." + (Save.shopLevel >= 2 ? "\nPro shop: more buyers, +20% prices." : "");
            var shopButtons = new List<(string, bool, Action)>();
            if (Save.shopLevel == 0) shopButtons.Add(("Open a shop · $50", CanBuy(Save, 50), () => { Spend(50, "Stitchly shop"); Save.shopLevel = 1; Hud.CloseModal(); Toast("Your Stitchly shop is open! Make things at your computer."); Sfx("jingle_skill", 0.6f); }));
            else
            {
                shopButtons.Add(("Go to my computer", true, () => { Hud.CloseModal(); GoTo(computer, "Run my Stitchly shop"); }));
                if (Save.shopLevel == 1) shopButtons.Add((Save.shopSales < 20 ? "Pro shop at 20 sales" : "Go Pro · $400", Save.shopSales >= 20 && CanBuy(Save, 400), () => { Spend(400, "Stitchly Pro"); Save.shopLevel = 2; Hud.CloseModal(); Toast("Stitchly Pro! More buyers, and everything sells for 20% more."); }));
            }
            HustleCard(body, 1, "Stitchly shop", "mail", "#8E6CDE", shopLines, shopButtons);

            // Garden.
            string gardenLines = !Save.gardenOn
                ? "Build 4 raised beds in your backyard. Plant, water every day, harvest, and sell at the Saturday Market in Maple Park."
                : "Growing: " + GardenSummary() + "\nIn your basket: " + Produce() + "\nMarket: Sat & Sun, 8 AM to 2 PM.";
            var gardenButtons = new List<(string, bool, Action)>();
            if (!Save.gardenOn) gardenButtons.Add(("Build the beds · $120", CanBuy(Save, 120), () => { Spend(120, "Garden beds"); Save.gardenOn = true; Hud.CloseModal(); BuildBeds(); Burst(BedAt(1) + Vector3.up, Hud.Mint); Toast("Four garden beds are ready in your backyard!"); }));
            HustleCard(body, 2, "Garden market", "leaf", "#3E9E5C", gardenLines, gardenButtons);
        }

        string GardenSummary()
        {
            var parts = new List<string>();
            for (int i = 0; i < 4; i++) if (Save.bedCrop[i] >= 0) parts.Add(Crops[Save.bedCrop[i]].name.ToLower() + (BedReady(i) ? " (ready)" : ""));
            return parts.Count == 0 ? "nothing yet" : string.Join(", ", parts);
        }

        // ================= Screenshot tour =================

        IEnumerator GigShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 6; Save.minute = 10 * 60;
            Save.money = 30000;
            // The second page of hustles.
            Save.rideOnline = true; Save.rides = 7; Save.rideStars = 33;
            Save.shopLevel = 1; Save.shopSales = 4; Save.shopStock = new[] { 3, 2, 0, 0 };
            Save.shopOrders = new List<string> { "1:6", "0:6" };
            Save.gardenOn = true;
            Save.bedCrop = new[] { 0, 1, 2, 3 }; Save.bedGrowth = new[] { 2f, 1f, 3f, 2f }; Save.bedWatered = new[] { 6, 6, -1, 6 };
            Save.produce = new[] { 6, 8, 4, 2 };
            BuildBeds();
            hustlePage = 1;
            OpenHustles();
            yield return snap("70-hustles-more", 1.2f);
            Hud.CloseModal();
            hustlePage = 0;
            // A ride request, then heading to the pickup.
            EnterCar();
            MyCar.transform.SetPositionAndRotation(new Vector3(-10, 0, -62 + Town.Lane), Quaternion.Euler(0, 270, 0));
            MyCar.Stop();
            Rig.Snap();
            ridePick = 0; rideDrop = 6; riderName = "Ruby"; rideFare = 26; rideStage = 1; offerUntil = Now + 100;
            yield return snap("71-ride-offer", 2f);
            AcceptRide();
            MyCar.transform.SetPositionAndRotation(new Vector3(-29, 0, -62 + Town.Lane), Quaternion.Euler(0, 270, 0));
            MyCar.Stop();
            Rig.Snap();
            yield return snap("72-ride-pickup", 2.5f);
            GoOffline();
            ExitCar();
            // Stitchly at the computer.
            You.Place(computer.Stand, computer.Face);
            OpenShop();
            yield return snap("73-stitchly", 1.2f);
            Hud.CloseModal();
            // The garden.
            You.Place(BedAt(1) + new Vector3(0, 0, -1.55f), 0);
            Cam(BedAt(1) + new Vector3(0.8f, 0.4f, 0), 200, 34, 8.5f);
            yield return snap("74-garden", 2.5f);
            // Market day in Maple Park.
            Save.minute = 10 * 60;
            MarketTick();
            You.Place(MarketAt + new Vector3(-1.25f, 0, 0), 90);
            Cam(MarketAt + new Vector3(0, 1, 0), 250, 26, 9f);
            yield return snap("75-market", 2.5f);
            yield return NightShots(snap);
            Save.rideOnline = false;
        }
    }
}
