using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cedar Cottage on Cedar Lane, across Loop 1 north of town: a sage-shingled Washington
    /// cottage with a garden. Make it your home for free, grow things in the raised beds
    /// (plant, water once a day, harvest), and dress it up: string lights, a porch swing, a
    /// greenhouse. In two-player, house plans with the cottage's owner happen here.
    public partial class Life
    {
        static readonly (string name, int cost, int days, int sell, string color)[] GardenCrops =
        {
            ("Strawberries", 6, 2, 34, "#E0384A"),
            ("Tomatoes", 5, 3, 44, "#E5533B"),
            ("Lavender", 8, 3, 58, "#A58BDB"),
            ("Sunflowers", 6, 4, 66, "#F4C430"),
            ("Pumpkins", 10, 5, 110, "#E8822E"),
        };
        static readonly (string name, int cost, string what)[] CottageUps =
        {
            ("String lights", 400, "Warm bulbs over the garden that glow at night"),
            ("Porch swing", 600, "A white swing on the porch with cushions"),
            ("Greenhouse", 1500, "A glass greenhouse for orchids and herbs, all year"),
        };

        static readonly Vector3 CottageAt = new Vector3(800, 0, 30);
        Workplace cottageRoom;
        Workplace Cottage => cottageRoom != null ? cottageRoom : BuildCottage();
        bool InCottage => cottageRoom != null && ShopIn == cottageRoom;
        readonly GameObject[] cropShows = new GameObject[4];
        int cropShown = -2;
        bool cottagePinned;
        string cottagePlan = ""; int cottagePlanSeat;   // a plan together waiting for you at the cottage

        public bool OwnsCottage => Save.cottage > 0;
        bool CottageUp(int i) => (Save.cottageUp & (1 << i)) != 0;

        Workplace BuildCottage()
        {
            cottageRoom = Ready("cottage");
            cottageRoom.Exit.Add(new Act { Name = "Go outside", Minutes = 1, OnDone = l => l.LeaveCottage() });
            WireHome(cottageRoom, HomeOf("cottage"));
            return cottageRoom;
        }

        void SetUpCottage()
        {
            // The Dutch door.
            var door = new GameObject("Cottage door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = Town.CottageDoor;
            var t = door.AddComponent<Thing>();
            t.Id = "cottage"; t.Title = "Cedar Cottage";
            t.Stand = Town.CottageStand; t.Face = 0;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.2f, 0); box.size = new Vector3(1.6f, 2.4f, 0.8f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = s => !OwnsCottage && !MateOwnsCottage ? "Make it your home first (free), or take a tour" : s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterCottage(false) });
            t.Add(new Act { Name = "Make it my home", Minutes = 2, Line = "It's perfect.", Blocked = s => s.cottage > 0 ? "It's already yours" : null, OnDone = l => l.ClaimCottage() });
            t.Add(new Act { Name = "Take a tour", Door = true, Minutes = 1, Line = "Let's peek inside.", Blocked = s => s.cottage > 0 ? "It's already yours" : s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterCottage(true) });
            t.Add(new Act { Name = "Cottage upgrades", Minutes = 0, Loop = false, Blocked = s => s.cottage == 0 ? "Make it your home first" : null, OnDone = l => l.OpenCottageUps() });

            // Raised garden beds.
            for (int i = 0; i < Town.CottageBeds.Length; i++)
            {
                int bed = i;
                var go = new GameObject("Garden bed " + i);
                go.transform.SetParent(Town.transform, false);
                go.transform.position = Town.CottageBeds[i];
                var b = go.AddComponent<Thing>();
                b.Id = "cbed" + i; b.Title = "Raised bed";
                b.Stand = Town.CottageBeds[i] + new Vector3(i < 2 ? 1.6f : -1.6f, 0, 0); b.Face = i < 2 ? 270 : 90;
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.3f, 0); bc.size = new Vector3(1.4f, 0.6f, 3.0f);
                b.Menu = () => BedMenu(b, bed);
            }

            // Porch swing.
            var sw = new GameObject("Porch swing spot");
            sw.transform.SetParent(Town.transform, false);
            sw.transform.position = Town.CottageSwing;
            var ts = sw.AddComponent<Thing>();
            ts.Id = "cswing"; ts.Title = "Porch swing";
            ts.Seat = Town.CottageSwing + new Vector3(0, 0, 0.1f); ts.SeatYaw = 180; ts.SeatHeight = 0.5f;
            ts.Stand = Town.CottageSwing + new Vector3(0, 0, -1.0f); ts.Face = 0;
            var sbc = sw.AddComponent<BoxCollider>(); sbc.center = new Vector3(0, 0.8f, 0); sbc.size = new Vector3(1.6f, 1.2f, 0.7f);
            Func<LifeSave, string> swing = s => !CottageUp(1) ? (s.cottage > 0 ? "Add the porch swing in Cottage upgrades" : "Not yours yet") : null;
            ts.Add(new Act { Name = "Swing with an iced tea", Minutes = 30, Main = Need.Fun, Gain = 26, Also = new[] { (Need.Energy, 6f) }, Pose = Pose.Sit, Prop = "mug", Line = "Listen to the birds.", Blocked = swing });
            ts.Add(new Act { Name = "Watch the sunset", Minutes = 40, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 6f) }, Pose = Pose.Sit, Line = "Pink sky tonight.", Blocked = swing });

            // Lily pond.
            var pond = new GameObject("Lily pond spot");
            pond.transform.SetParent(Town.transform, false);
            pond.transform.position = Town.CottagePond;
            var tp = pond.AddComponent<Thing>();
            tp.Id = "cpond"; tp.Title = "Lily pond";
            tp.Stand = Town.CottagePond + new Vector3(-2.6f, 0, -1.2f); tp.Face = 60;
            var pbc = pond.AddComponent<BoxCollider>(); pbc.center = new Vector3(0, 0.2f, 0); pbc.size = new Vector3(4, 0.4f, 3);
            tp.Add(new Act { Name = "Feed the koi", Minutes = 15, Main = Need.Fun, Gain = 22, Anim = "pickup", Line = "Here fishy fishy.", Done = "Orange and white, so pretty." });
            tp.Add(new Act { Name = "Sit by the water", Minutes = 30, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, 8f) }, Line = "Frogs are singing." });

            // Greenhouse.
            var gh = new GameObject("Greenhouse spot");
            gh.transform.SetParent(Town.transform, false);
            gh.transform.position = Town.CottageGreenhouse;
            var tg = gh.AddComponent<Thing>();
            tg.Id = "cgreen"; tg.Title = "Greenhouse";
            tg.Stand = Town.CottageGreenhouse + new Vector3(2.8f, 0, -1.6f); tg.Face = 270;
            var gbc = gh.AddComponent<BoxCollider>(); gbc.center = new Vector3(0, 1.2f, 0); gbc.size = new Vector3(4, 2.4f, 3);
            Func<LifeSave, string> green = s => !CottageUp(2) ? (s.cottage > 0 ? "Build the greenhouse in Cottage upgrades" : "Not yours yet") : null;
            tg.Add(new Act { Name = "Tend the orchids", Minutes = 40, Main = Need.Fun, Gain = 24, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Line = "You need a little mist.", Blocked = green });
            tg.Add(new Act { Name = "Pick fresh herbs", Minutes = 20, Main = Need.Hunger, Gain = 30, Trains = Skill.Cooking, Xp = 30, Anim = "pickup", Line = "Basil, mint, rosemary.", Blocked = green });
            tg.Add(new Act { Name = "Sell a potted orchid", Minutes = 30, Anim = "pickup", Line = "Someone's going to love this.", Blocked = green, OnDone = l => l.Earn(45 + 6 * Skills.Level(l.Save.skills[(int)Skill.Creativity]), "orchid sold") });

            // Plans together inside the cottage.
            var o = CottageAt + new Vector3(0, 0, Workplace.Lift);   // the room itself is only there while you are
            CottageSeat("dinner", 0, o + new Vector3(16f, 0, 2.78f), 0, o + new Vector3(16.9f, 0, 2.1f), 0, 0.45f, Pose.Sit,
                new Act { Name = "Dinner together", Minutes = 40, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Social, 40f), (Need.Fun, 10f) }, Pose = Pose.Sit, Prop = "plate", Line = "Candlelight at the cottage.", Sound = "impactPlate_light_000" });
            CottageSeat("dinner", 1, o + new Vector3(16f, 0, 4.42f), 180, o + new Vector3(16.9f, 0, 5.1f), 180, 0.45f, Pose.Sit, null);
            CottageSeat("movie", 0, o + new Vector3(3.25f, 0, 1.4f), 0, o + new Vector3(3.25f, 0, 2.3f), 180, 0.45f, Pose.Sit,
                new Act { Name = "Movie night", Minutes = 120, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 22f), (Need.Energy, 2f) }, Pose = Pose.Sit, Line = "Blanket and popcorn." });
            CottageSeat("movie", 1, o + new Vector3(3.75f, 0, 1.4f), 0, o + new Vector3(3.75f, 0, 2.3f), 180, 0.45f, Pose.Sit, null);
            CottageSeat("sleepover", 0, o + new Vector3(3.28f, 0.6f, 10.1f), 180, o + new Vector3(4.85f, 0, 10.1f), 270, 0, Pose.Lie,
                new Act { Name = "Sleepover", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Also = new[] { (Need.Social, 4f) }, Pose = Pose.Lie, Asleep = true, Line = "Night night.", Done = "Morning at the cottage." });
            CottageSeat("sleepover", 1, o + new Vector3(3.72f, 0.6f, 10.1f), 180, o + new Vector3(4.85f, 0, 10.1f), 270, 0, Pose.Lie, null);
        }

        void CottageSeat(string kind, int i, Vector3 seat, float seatYaw, Vector3 stand, float face, float height, Pose pose, Act act)
        {
            Seat("c:" + kind, i, seat, seatYaw, stand, face, height, pose, act);
            seats["c:" + kind][i].Title = KindTitle(kind);
        }

        // ---------- Every frame and every morning ----------

        bool greenStops;

        void CottageTick()
        {
            Town.CottageNight(darkness, CottageUp(0));
            if (Town.CottageSwingSet != null && Town.CottageSwingSet.activeSelf != CottageUp(1)) Town.CottageSwingSet.SetActive(CottageUp(1));
            if (Town.CottageGreen != null && Town.CottageGreen.activeSelf != CottageUp(2)) Town.CottageGreen.SetActive(CottageUp(2));
            if (greenStops != CottageUp(2))
            {
                greenStops = !greenStops; var foot = PocketPet.Town.GreenhouseFoot;
                if (greenStops) { Town.Solids.Add(foot); Car.Solids.Add(foot); } else { Town.Solids.Remove(foot); while (Car.Solids.Remove(foot)) { } }
            }
            bool pin = OwnsCottage;
            if (pin != cottagePinned)
            {
                cottagePinned = pin;
                Town.Pins.RemoveAll(p => p.label == "Cedar Cottage" || p.label == "Your cottage");
                Town.Pins.Add((new Vector2(Town.CedarX, 196), Shapes.Hex("#E98BB0"), pin ? "Your cottage" : "Cedar Cottage"));
            }
            int sig = 0;
            for (int i = 0; i < 4; i++) sig = sig * 31 + Save.crop[i] * 7 + Mathf.Min(Save.cropDays[i], 9);
            if (sig != cropShown) { cropShown = sig; ShowCrops(); }
        }

        void CottageNewDay()
        {
            for (int i = 0; i < 4; i++)
                if (Save.crop[i] >= 0 && Save.cropWater[i] >= Save.day - 1) Save.cropDays[i]++;
            if (OwnsCottage && Save.day % 7 == 0 && !Save.billsOff) Save.billsDue += 40;
        }

        /// Little plants that grow in each bed: sprouts, leafy bushes, then fruit or flowers.
        void ShowCrops()
        {
            var leaf = Shapes.Mat(Shapes.Hex("#4F8F45"), 0.25f);
            for (int i = 0; i < 4; i++)
            {
                if (cropShows[i] != null) Destroy(cropShows[i]);
                if (Save.crop[i] < 0) continue;
                var c = GardenCrops[Mathf.Clamp(Save.crop[i], 0, GardenCrops.Length - 1)];
                float k = Mathf.Clamp01((Save.cropDays[i] + 1f) / (c.days + 1f));
                bool ripe = Save.cropDays[i] >= c.days;
                var g = new GameObject("Crop " + i).transform;
                g.SetParent(Town.transform, false);
                cropShows[i] = g.gameObject;
                var fruit = Shapes.Mat(Shapes.Hex(c.color), 0.35f);
                for (int r = 0; r < 4; r++)
                    for (int s = 0; s < 2; s++)
                    {
                        var at = Town.CottageBeds[i] + new Vector3(s == 0 ? -0.3f : 0.3f, 0.55f, -1.05f + r * 0.7f);
                        bool tall = Save.crop[i] == 3;
                        float h = (tall ? 1.4f : 0.45f) * k;
                        Shapes.Cylinder(g, at + Vector3.up * h * 0.5f, new Vector3(0.04f, h * 0.5f, 0.04f), leaf, "Stem");
                        var bush = Shapes.Ball(g, at + Vector3.up * h * (tall ? 0.6f : 0.8f), 0.32f * Mathf.Max(0.35f, k), leaf, "Leaves");
                        if (!ripe) continue;
                        if (tall) Shapes.Cylinder(g, at + Vector3.up * (h + 0.05f), new Vector3(0.3f, 0.03f, 0.3f), fruit, "Sunflower");
                        else if (Save.crop[i] == 4) Shapes.Ball(g, at + new Vector3(0.12f, 0.12f, 0), 0.22f, fruit, "Pumpkin");
                        else for (int f = 0; f < 3; f++) Shapes.Ball(g, at + Vector3.up * h * 0.8f + new Vector3(Mathf.Cos(f * 2.1f) * 0.14f, 0.05f, Mathf.Sin(f * 2.1f) * 0.14f), Save.crop[i] == 2 ? 0.05f : 0.07f, fruit, "Fruit");
                    }
            }
        }

        List<Hud.Choice> BedMenu(Thing t, int bed)
        {
            t.Acts.Clear();
            foreach (var a in BedActs(bed)) t.Add(a);
            var list = new List<Hud.Choice>();
            foreach (var a in t.Acts)
            {
                string why = a.Blocked?.Invoke(Save);
                if (why == null && a.Cost > 0 && !CanBuy(Save, a.Cost)) why = "Not enough money";
                string name = a.Name;
                list.Add(new Hud.Choice { Title = name, Sub = why, Enabled = why == null, Pick = () => GoTo(t, name) });
            }
            return list;
        }

        List<Act> BedActs(int bed)
        {
            var list = new List<Act>();
            Func<LifeSave, string> mine = s => s.cottage == 0 ? "Make the cottage your home first" : null;
            if (Save.crop[bed] < 0)
            {
                for (int c = 0; c < GardenCrops.Length; c++)
                {
                    int crop = c; var cr = GardenCrops[c];
                    list.Add(new Act { Name = "Plant " + cr.name.ToLower() + " ($" + cr.cost + ")", Minutes = 30, Cost = cr.cost, Trains = Skill.Creativity, Xp = 15, Anim = "pickup", Line = "Seeds in, gently.", Blocked = mine, OnDone = l => l.PlantBed(bed, crop) });
                }
                return list;
            }
            var cp = GardenCrops[Save.crop[bed]];
            bool ripe = Save.cropDays[bed] >= cp.days;
            if (ripe)
            {
                list.Add(new Act { Name = "Harvest " + cp.name.ToLower() + " (sell $" + cp.sell + ")", Minutes = 30, Anim = "pickup", Line = "Look at these!", OnDone = l => l.HarvestBed(bed, true) });
                list.Add(new Act { Name = "Harvest and eat some", Minutes = 30, Main = Need.Hunger, Gain = 120, Also = new[] { (Need.Fun, 10f) }, Anim = "pickup", Line = "Fresh from the garden.", OnDone = l => l.HarvestBed(bed, false) });
            }
            else
            {
                int left = cp.days - Save.cropDays[bed];
                bool wet = Save.cropWater[bed] >= Save.day;
                list.Add(new Act { Name = wet ? "Watered today · " + left + (left == 1 ? " day" : " days") + " to go" : "Water the " + cp.name.ToLower(), Minutes = 10, Anim = "pickup", Line = "Drink up.", Blocked = s => s.cropWater[bed] >= s.day ? "Already watered today. Come back tomorrow." : null, OnDone = l => { l.Save.cropWater[bed] = l.Save.day; l.Toast(GardenCrops[l.Save.crop[bed]].name + " watered. They grow overnight."); } });
                list.Add(new Act { Name = "Pull weeds", Minutes = 20, Main = Need.Fun, Gain = 10, Trains = Skill.Fitness, Xp = 10, Anim = "pickup", Line = "Out you go." });
            }
            list.Add(new Act { Name = "Clear the bed", Minutes = 10, Anim = "pickup", OnDone = l => { l.Save.crop[bed] = -1; l.Save.cropDays[bed] = 0; } });
            return list;
        }

        void PlantBed(int bed, int crop)
        {
            Save.crop[bed] = crop; Save.cropDays[bed] = 0; Save.cropWater[bed] = -1;
            Toast(GardenCrops[crop].name + " planted. Water them every day and they'll be ready in " + GardenCrops[crop].days + " days.");
        }

        void HarvestBed(int bed, bool sell)
        {
            var cp = GardenCrops[Save.crop[bed]];
            Save.crop[bed] = -1; Save.cropDays[bed] = 0;
            if (sell) Earn(cp.sell + 4 * Skills.Level(Save.skills[(int)Skill.Creativity]), cp.name.ToLower() + " sold");
            Burst(Town.CottageBeds[bed] + Vector3.up, Shapes.Hex(cp.color));
            if (Save.First("harvest")) Toast("Your first harvest! Replant the bed to grow more.");
        }

        // ---------- Owning and visiting ----------

        void ClaimCottage()
        {
            if (Save.cottage > 0) return;
            Save.cottage = 1;
            Save.cottageUp |= 1;   // it comes with the string lights
            Burst(Town.CottageDoor + Vector3.up * 2.5f, Shapes.Hex("#E98BB0"));
            Sfx("jingle_skill", 0.6f);
            Toast("Cedar Cottage is yours! Plant the garden beds, make a latte, light the fire.");
            if (!Shooting) Save.Write();
        }

        void OpenCottageUps()
        {
            Hud.CloseModal();
            Hud.OpenModal("Cottage upgrades", new Vector2(860, 560), out var body);
            for (int i = 0; i < CottageUps.Length; i++)
            {
                int up = i; var u = CottageUps[i];
                bool have = CottageUp(i);
                PicCard(body, i * 268, 0, 256, 430, ActIcons.Art(new[] { "light-bulb", "chair", "potted-plant" }[i]), u.name, u.what, have ? "Yours" : "$" + u.cost.ToString("N0"), !have && CanBuy(Save, u.cost), have, () =>
                {
                    if (CottageUp(up) || !CanBuy(Save, CottageUps[up].cost)) return;
                    Spend(CottageUps[up].cost, CottageUps[up].name);
                    Save.cottageUp |= 1 << up;
                    Sfx("jingle_skill", 0.5f);
                    Burst(Town.CottageDoor + Vector3.up * 2f, Hud.Gold);
                    Toast(CottageUps[up].name + " added at the cottage.");
                    OpenCottageUps();
                });
            }
        }

        void EnterCottage(bool tour)
        {
            touring = tour;
            ShopIn = Cottage;
            You.ResetAll();
            You.Grid = Cottage.Grid;
            You.Place(Cottage.Entry, 90);
            ShopCamera();
            Sfx("ui_open_002", 0.5f);
            if (tour) Toast("Take a look around. It's free: \"Make it my home\" at the front door.");
            else if (Save.First("cottage") && OwnsCottage) Toast("Welcome home. The espresso machine is already warm.");
            if (cottagePlan != "")
            {
                string kind = cottagePlan; cottagePlan = "";
                if (kind == "cook") { together = "cook"; CookTogether(cottagePlanSeat); }
                else if (seats.TryGetValue("c:" + kind, out var pair))
                {
                    together = kind;
                    var t = pair[cottagePlanSeat];
                    GoTo(t, t.Acts[0].Name);
                }
            }
        }

        void LeaveCottage()
        {
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(Town.CottageStand, 180);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Town.CottageStand; Rig.Yaw = 0; Rig.Pitch = 40; Rig.Distance = 20;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            if (touring && !OwnsCottage) Toast("Like it? \"Make it my home\" at the front door. It's free.");
            touring = false;
        }

        /// A house plan whose host lives at the cottage: both of you meet there.
        void CottagePlan(string kind, int seat, bool hostIsMate)
        {
            string whose = hostIsMate ? MateName + "'s cottage" : "your cottage";
            if (InCottage)
            {
                cottagePlan = kind; cottagePlanSeat = seat;
                EnterCottage(false);
                return;
            }
            Hud.CloseModal();
            Hud.OpenStory("red-heart", KindTitle(kind), new Vector2(820, 420), out var body);
            var text = Ui.Label("Text", body, KindTitle(kind) + " is at " + whose + " on Cedar Lane, across Loop 1 north of town.", 27, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 100);
            var drive = Hud.Pill(body, "Drive there", Pink, Color.white, 24, () =>
            {
                Hud.CloseModal();
                cottagePlan = kind; cottagePlanSeat = seat;
                SetWaypoint(Town.CottageStand, whose, null);
                Toast("Follow the route to Cedar Lane. Walk in the front door when you get there.");
            });
            Ui.Place((RectTransform)drive.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(360, 74));
            var skip = Hud.Pill(body, "Skip the drive", new Color(1, 1, 1, 0.14f), Color.white, 24, () =>
            {
                Hud.CloseModal();
                cottagePlan = kind; cottagePlanSeat = seat;
                Hop(Town.CottageStand, 0);
                EnterCottage(false);
            });
            Ui.Place((RectTransform)skip.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(300, 74));
        }

        /// On the Together page: a quick way to the cottage (yours, or your partner's).
        void CottageRow(RectTransform page, float y)
        {
            bool mine = OwnsCottage, theirs = MateOwnsCottage;
            string label = mine ? "Go to my cottage" : theirs ? "Go to " + MateName + "'s cottage" : "See Cedar Cottage";
            var b = Hud.Pill(page, label, Shapes.Hex("#E98BB0"), Color.white, 21, () =>
            {
                Hud.CloseModal();
                if (InCottage) return;
                if (ShopIn != null) { if (InBowl) LeaveBowl(); else LeaveShop(); }
                Hop(Town.CottageStand, 0);
                if (mine || theirs) EnterCottage(false);
                else Toast("Cedar Cottage, on Cedar Lane north of Loop 1. Tap the pink door and pick \"Make it my home\". It's free.");
            });
            Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y), new Vector2(252, 58));
            var route = Hud.Pill(page, "Route there", new Color(1, 1, 1, 0.14f), Color.white, 21, () => { Hud.CloseModal(); SetWaypoint(Town.CottageStand, "Cedar Cottage"); });
            Ui.Place((RectTransform)route.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(264, y), new Vector2(252, 58));
        }

        System.Collections.IEnumerator CottageShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.cottage = 1; Save.cottageUp = 7;
            for (int i = 0; i < 4; i++) { Save.crop[i] = new[] { 0, 1, 3, 2 }[i]; Save.cropDays[i] = 9; }
            Save.minute = 15 * 60;
            You.Place(Town.CottageStand + new Vector3(1.2f, 0, -3f), 0);
            Cam(new Vector3(Town.CedarX, 2.5f, 196), 0, 22, 24f);
            yield return snap("240-cottage-front", 4f);
            Cam(new Vector3(Town.CedarX, 2f, 196), 200, 30, 30f);
            yield return snap("241-cottage-back", 1.5f);
            Cam(Town.CottageBeds[2] + new Vector3(0, 0.6f, 0), 300, 24, 7f);
            yield return snap("242-cottage-garden", 1.5f);
            Save.minute = 20.6f * 60;
            Cam(new Vector3(Town.CedarX, 2.5f, 194), 10, 16, 18f);
            yield return snap("243-cottage-dusk", 3f);
            Save.minute = 19 * 60;
            EnterCottage(false);
            Cam(Cottage.O + new Vector3(4, 0.5f, 3.5f), 0, 40, 9f);
            yield return snap("244-cottage-living", 2f);
            Cam(Cottage.O + new Vector3(13.5f, 0.6f, 4.5f), 0, 36, 8f);
            yield return snap("245-cottage-kitchen", 1.5f);
            Cam(Cottage.O + new Vector3(9, 0.5f, 9.5f), 0, 52, 11f);
            yield return snap("246-cottage-back-rooms", 1.5f);
            LeaveCottage();
            Save.cottage = 0; Save.cottageUp = 0;
            for (int i = 0; i < 4; i++) Save.crop[i] = -1;
        }
    }
}
