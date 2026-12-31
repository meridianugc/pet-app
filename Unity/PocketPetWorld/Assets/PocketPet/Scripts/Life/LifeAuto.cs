using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cars and rooms. Ironside Auto &amp; Body in Silver Bay's port: buy it, take repair jobs on
    /// the lift and in the paint booth (clean money), and in the back room run Dez's chop shop:
    /// pick a boost order on a dial of car photos, find the car parked across town, pop the lock,
    /// drive it to the yard, then strip it part by part (each part a picture with its price) for
    /// dirty cash and heat. The Starlite Motel on the Flats: buy it, rent a room for the night,
    /// then fix it up into the Starlite Inn and rebuild it as the Starlite Hotel. The sign, the
    /// front and the rooms change with it.
    public partial class Life
    {
        // ---------- Ironside: repairs ----------

        class RepairJob { public string Name, Sub, Icon; public int Pay, Rounds; }

        static readonly RepairJob[] RepairJobs =
        {
            new RepairJob { Name = "Brake job", Sub = "Pads and rotors on a minivan. The mom's in the waiting room", Icon = "wrench", Pay = 240, Rounds = 2 },
            new RepairJob { Name = "Check engine light", Sub = "Find the fault with the scanner, then fix it", Icon = "light-bulb", Pay = 180, Rounds = 2 },
            new RepairJob { Name = "Timing belt", Sub = "A big job on an old sedan. Get the marks lined up", Icon = "gear", Pay = 520, Rounds = 3 },
            new RepairJob { Name = "Transmission", Sub = "Pull it, rebuild it, put it back", Icon = "mechanic", Pay = 900, Rounds = 4 },
            new RepairJob { Name = "Fender bender", Sub = "Pull the dent, fill, sand and blend", Icon = "automobile", Pay = 650, Rounds = 3 },
            new RepairJob { Name = "Fuel pump", Sub = "It dies on the highway. Drop the tank", Icon = "fuel-pump", Pay = 380, Rounds = 2 },
        };

        bool OwnAuto => E.Get("autobody") != null;
        bool repairing;

        void SetUpAuto()
        {
            Workplace.MotelTier = Mathf.Clamp(Save.motelTier, 0, 2);
            ApplyStarlite();
        }

        void DressAutoRoom(Workplace r, BizDef d)
        {
            if (d.Id == "autobody")
            {
                if (r.St.TryGetValue("lift", out var lift)) lift.Add(new Act { Name = "Take a repair job", Minutes = 0, Blocked = s => !OwnAuto ? "Only the owner works the lift" : repairing ? "You're on a job" : null, OnDone = l => l.RepairDial() });
                if (r.St.TryGetValue("paint", out var paint)) paint.Add(new Act { Name = "Paint a customer's car", Minutes = 90, Pay = 350, Move = "Point", Trains = Skill.Mechanic, Xp = 50, Line = "Mask up.", Blocked = s => !OwnAuto ? "Only the owner uses the booth" : null, Done = "Like glass. The customer's going to love it." });
                if (r.St.TryGetValue("buy", out var buy))
                {
                    buy.Add(new Act { Name = "Get a tune-up · $120", Minutes = 30, Cost = 120, Line = "Can you look it over?", Blocked = s => !s.carClaimed ? "You don't have a car" : null, OnDone = l => { if (l.MyCar != null) l.MyCar.Fuel = Mathf.Max(l.MyCar.Fuel, 100); l.Toast("Fresh oil, new filters, tires topped up. Runs like new."); } });
                }
                if (r.St.TryGetValue("chop", out var chop)) chop.Add(new Act { Name = "Go into the back room", Door = true, Minutes = 0, Blocked = s => !OwnAuto ? "Employees only. Dez is staring at you" : null, OnDone = l => l.EnterChop() });
            }
            else if (d.Id == "starlite") DressMotelRoom(r);
        }

        void RepairDial()
        {
            var items = new List<RadialDial.Item>();
            var rng = new System.Random(Save.day * 17 + 5);
            var picks = new List<int>();
            while (picks.Count < 4) { int k = rng.Next(RepairJobs.Length); if (!picks.Contains(k)) picks.Add(k); }
            foreach (var k in picks)
            {
                var j = RepairJobs[k];
                int pay = j.Pay + SkillLevel(Skill.Mechanic) * 15;
                items.Add(new RadialDial.Item { Label = j.Name, Sub = j.Sub + ".", Tag = "$" + pay.ToString("N0"), Icon = j.Icon, Pick = () => StartCoroutine(DoRepair(j, pay)) });
            }
            Hud.OpenDial("Work orders", items, new RadialDial.Options { Icon = "mechanic", Text = "Cars waiting on the lot. Pick one. The bigger the job, the more steps to get right.", Confirm = true });
        }

        IEnumerator DoRepair(RepairJob j, int pay)
        {
            repairing = true;
            string[] steps = { "Loosen it up", "Line it up", "Torque it down", "Test it" };
            float sum = 0;
            for (int i = 0; i < j.Rounds; i++)
            {
                float s = 0;
                yield return MiniMeter(j.Name + ": " + steps[Mathf.Min(i, steps.Length - 1)], "Tap in the green", Mathf.Max(1.6f, 3.2f - SkillLevel(Skill.Mechanic) * 0.12f), 0.28f, p => s = MeterScore(p, 0.28f));
                if (OnlyShots == "auto2") s = 1;
                sum += s;
                Sfx(s > 0.6f ? "ui_confirm" : "impactSoft_medium_000", 0.5f);
            }
            float q = sum / j.Rounds;
            int got = Mathf.RoundToInt(pay * (q > 0.8f ? 1.15f : q > 0.5f ? 1 : 0.6f));
            Earn(got, j.Name);
            Save.repairJobs++; Save.repairEarned += got;
            GainXp(Skill.Mechanic, 60 * j.Rounds);
            Toast(q > 0.8f ? "Perfect work. The customer tipped: $" + got + "." : q > 0.5f ? "Done and paid: $" + got + "." : "It came back once. You fixed it for free. $" + got + ".");
            repairing = false;
        }

        // ---------- The chop shop ----------

        class BoostOrder { public int Model; public string Paint; public int Pay; public string Want; }

        Workplace chopRoom;
        Car boostCar, boostOld;
        bool boosting, boostOpen;
        BoostOrder boostOrder;
        Thing boostThing;
        GameObject chopShow;

        void EnterChop()
        {
            if (chopRoom == null)
            {
                Workplace.NextBizId = "chop"; Workplace.NextBizRoom = "chop"; Workplace.NextBizName = "The back room"; Workplace.NextBizColor = "#B3261E";
                chopRoom = Workplace.Build(transform, "biz", new Vector3(5440, 0, 30));
                chopRoom.Exit?.Add(new Act { Name = "Back into the shop", Door = true, Minutes = 0, OnDone = l => l.EnterBiz("autobody") });
                if (chopRoom.St.TryGetValue("chop", out var floor))
                {
                    floor.Add(new Act { Name = "Strip the car", Minutes = 0, Blocked = s => s.chopCar < 0 ? "Nothing on the floor. Bring Dez a car" : null, OnDone = l => l.ChopDial() });
                    floor.Add(new Act { Name = "Take a boost order", Minutes = 0, Blocked = s => boostOrder != null ? "You're already on one" : s.chopCar >= 0 ? "Strip the one on the floor first" : null, OnDone = l => l.BoostDial() });
                }
            }
            bizIn = "autobody";
            ShopIn = chopRoom;
            You.ResetAll();
            You.Grid = chopRoom.Grid;
            You.Place(chopRoom.Entry, 90);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = chopRoom.Bounds;
            Rig.Focus = chopRoom.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20; Rig.Snap();
            Rig.EnterRoom(50);
            ShowChopCar();
            if (Save.First("chop")) Toast("Dez: \"Nobody comes back here but us. Bring me what's on the list and we take it apart.\"");
        }

        /// The car on the chop floor, missing whatever you've already pulled.
        void ShowChopCar()
        {
            if (chopShow != null) Destroy(chopShow);
            if (chopRoom == null || Save.chopCar < 0 || Save.chopCar >= Car.Lineup.Length) return;
            var c = Car.Spawn(chopRoom.transform, Car.Lineup[Save.chopCar], chopRoom.ChopSpot, 90);
            c.Running = false;
            var wheels = new List<Transform>(c.Wheels);
            var body = c.Body;
            chopShow = c.gameObject;
            Destroy(c);
            foreach (var rb in chopShow.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            if ((Save.chopParts & 1) != 0) foreach (var w in wheels) if (w != null) w.gameObject.SetActive(false);
            if ((Save.chopParts & 1) != 0 && body != null) body.localPosition += Vector3.down * 0.25f;
            // Doors and panels gone: dull the paint to bare primer.
            if ((Save.chopParts & 16) != 0) foreach (var r in chopShow.GetComponentsInChildren<Renderer>()) { var m = r.material; m.color = Color.Lerp(m.color, new Color(0.45f, 0.46f, 0.47f), 0.75f); }
        }

        BoostOrder[] BoostOrders()
        {
            var rng = new System.Random(Save.day * 7 + 101);
            var list = new List<BoostOrder>();
            string[] wants = { "A buyer in the port wants the engine", "The wheels alone are worth it", "Parts car for a guy in Pinecrest", "Somebody's ex. Don't ask" };
            int guard = 0;
            while (list.Count < 4 && guard++ < 200)
            {
                int m = rng.Next(Car.Lineup.Length);
                var spec = Car.Lineup[m];
                if (spec.Boat || spec.Bike || spec.OffRoad || IsLegend(m) || IsBrand(m) || list.Exists(o => o.Model == m)) continue;
                int pay = Mathf.Clamp(Mathf.RoundToInt(spec.Price * 0.14f / 100f) * 100, 1800, 22000);
                list.Add(new BoostOrder { Model = m, Pay = pay, Want = wants[list.Count % wants.Length] });
            }
            return list.ToArray();
        }

        void BoostDial()
        {
            var items = new List<RadialDial.Item>();
            foreach (var o in BoostOrders())
            {
                var order = o; var spec = Car.Lineup[o.Model];
                items.Add(new RadialDial.Item
                {
                    Label = spec.Name, Sub = spec.Full + ". " + o.Want + ". Strip it for about $" + o.Pay.ToString("N0") + " in parts.", Tag = "$" + o.Pay.ToString("N0"),
                    Model = r => CarForPhoto(r, new OwnedCar { model = order.Model }), ModelKey = "boost" + order.Model,
                    Pick = () => StartBoost(order),
                });
            }
            Hud.OpenDial("Dez's list", items, new RadialDial.Options { Icon = "key", Text = "Pick the car. Dez knows where it's parked tonight. Pop the lock, drive it to the yard, and nobody follows you.", Confirm = true });
        }

        void StartBoost(BoostOrder o)
        {
            if (Town == null) return;
            // Somewhere parked, far enough from the shop that it's a drive.
            Vector3 at = Vector3.zero; float yaw = 0; var rng = new System.Random(Save.day * 13 + o.Model);
            var from = Town.ChopDrop;
            for (int tries = 0; tries < 60; tries++)
            {
                if (Town.Parking.Count == 0) break;
                var r = Town.Parking[rng.Next(Town.Parking.Count)];
                var c = new Vector3(r.center.x, 0, r.center.y);
                float dist = (c - from).magnitude;
                if (dist < 180 || dist > 900) continue;
                at = c; yaw = r.width > r.height ? 90 : 0; break;
            }
            if (at == Vector3.zero) at = from + new Vector3(-220, 0, 40);
            boostOrder = o; boostOpen = false;
            var car = Car.Spawn(transform, Car.Lineup[o.Model], at, yaw);
            car.Fuel = 70; car.Running = false;
            car.Bumped += v => { Sfx("impactSoft_medium_000", 0.4f); Buzz(); };
            boostCar = car;
            var t = car.gameObject.AddComponent<Thing>();
            t.Id = "boostcar"; t.Title = "The mark: " + Car.Lineup[o.Model].Full;
            t.Stand = car.DriverDoor; t.Face = yaw + 90;
            t.Add(new Act { Name = "Pop the lock", Minutes = 0, Line = "Easy does it...", Blocked = s => InCar ? "Get out of your car first" : boostOpen ? "It's open" : null, OnDone = l => l.StartCoroutine(l.PopLock()) });
            t.Add(new Act { Name = "Get in", Minutes = 0, Blocked = s => InCar ? "Get out of your car first" : !boostOpen ? "It's locked" : null, OnDone = l => l.DriveBoost() });
            boostThing = t;
            SetWaypoint(at, "The mark");
            Toast("Dez: \"" + Car.Lineup[o.Model].Full + ", parked where the pin is. Don't scratch it.\"");
        }

        IEnumerator PopLock()
        {
            float s = 0;
            yield return MiniMeter("Pick the lock", "Tap when the pin sets in the green", 2.8f, 0.22f, p => s = MeterScore(p, 0.22f));
            if (OnlyShots == "auto2") s = 1;
            if (s < 0.45f)
            {
                Save.heat = Mathf.Min(100, Save.heat + 18);
                Sfx("ui_error_004", 0.7f); Buzz();
                Toast("The alarm went off! Heat +18. Try again before someone looks out the window.", true);
                yield break;
            }
            boostOpen = true;
            Save.heat = Mathf.Min(100, Save.heat + 6);
            Sfx("car_door", 0.7f);
            DriveBoost();
        }

        void DriveBoost()
        {
            if (boostCar == null || InCar) return;
            if (!boosting) { boostOld = MyCar; boosting = true; }
            MyCar = boostCar;
            boostCar.SetUpSound();
            EnterCar();
            SetWaypoint(Town.ChopDrop, "Ironside's yard");
            Toast("Drive it to the yard beside Ironside Auto & Body. Keep it under the limit.");
        }

        /// Out of the boosted car: in the yard, Dez's guys take it into the back. Anywhere else it
        /// waits where you left it, unlocked.
        void AfterExitBoost()
        {
            var car = boostCar;
            MyCar = boostOld; boostOld = null; boosting = false;
            if (MyCar != null) PlaceCarThing();
            if (car == null) return;
            bool there = (car.transform.position - Town.ChopDrop).magnitude < 16;
            if (!there) { Toast("You left the mark here. Get back in when you're ready."); return; }
            Save.chopCar = boostOrder != null ? boostOrder.Model : 0;
            Save.chopPay = boostOrder != null ? boostOrder.Pay : 3000;
            Save.chopParts = 0;
            Save.boosts++;
            boostOrder = null;
            ClearWaypoint(true, true);
            Destroy(car.gameObject);
            boostCar = null; boostThing = null;
            Sfx("jingle_skill", 0.5f);
            Notify("chop" + Save.day, "Dez", "Got it. It's on the floor in the back room. Come strip it.", "On my way", () => { var s = Town.Site("autobody"); if (s != null) SetWaypoint(s.Stand, "Ironside Auto & Body"); }, 6);
        }

        // Stripping: each part is a picture of the part with its price.
        static readonly (string name, string sub, float share, int bit)[] ChopParts =
        {
            ("Wheels and tires", "Four on the rack before anyone blinks", 0.2f, 1),
            ("Engine", "Pull it on the hoist. The big money", 0.32f, 2),
            ("Catalytic converter", "Small, light and worth a fortune", 0.14f, 4),
            ("Seats and stereo", "Leather, the screen, the speakers", 0.1f, 8),
            ("Doors and panels", "Unbolt them. They sell to body shops", 0.16f, 16),
            ("Crush the shell", "What's left goes to the scrap yard. The VIN goes with it", 0.08f, 32),
        };

        static GameObject PartModel(Transform p, int i)
        {
            var g = new GameObject("Part"); g.transform.SetParent(p, false);
            var t = g.transform; var dark = Shapes.Mat(Shapes.Hex("#1B1C1E"), 0.35f); var steel = Shapes.Mat(Shapes.Hex("#B8BEC4"), 0.85f); var red = Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f);
            switch (i)
            {
                case 0: for (int w = 0; w < 2; w++) { var c = Shapes.Cylinder(t, new Vector3(w * 0.9f - 0.45f, 0.45f, 0), new Vector3(0.9f, 0.14f, 0.9f), dark, "Tire"); c.transform.localRotation = Quaternion.Euler(0, 0, 90); var r = Shapes.Cylinder(t, new Vector3(w * 0.9f - 0.45f + 0.15f, 0.45f, 0), new Vector3(0.55f, 0.02f, 0.55f), steel, "Rim"); r.transform.localRotation = Quaternion.Euler(0, 0, 90); } break;
                case 1: Shapes.Box(t, new Vector3(0, 0.4f, 0), new Vector3(0.9f, 0.7f, 0.7f), Shapes.Mat(Shapes.Hex("#5A5E62"), 0.7f), "Block"); Shapes.Box(t, new Vector3(0, 0.85f, 0), new Vector3(0.7f, 0.22f, 0.5f), red, "Valve cover"); Shapes.Cylinder(t, new Vector3(-0.5f, 0.45f, 0), new Vector3(0.35f, 0.08f, 0.35f), steel, "Pulley").transform.localRotation = Quaternion.Euler(0, 0, 90); break;
                case 2: Shapes.Box(t, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.3f, 0.5f), steel, "Converter"); foreach (int e in new[] { -1, 1 }) Shapes.Cylinder(t, new Vector3(e * 0.6f, 0.3f, 0), new Vector3(0.14f, 0.2f, 0.14f), steel, "Pipe").transform.localRotation = Quaternion.Euler(0, 0, 90); break;
                case 3: Shapes.Box(t, new Vector3(0, 0.25f, 0), new Vector3(0.6f, 0.18f, 0.6f), Shapes.Mat(Shapes.Hex("#3A2A20"), 0.4f), "Seat"); Shapes.Box(t, new Vector3(0, 0.65f, 0.26f), new Vector3(0.6f, 0.7f, 0.14f), Shapes.Mat(Shapes.Hex("#3A2A20"), 0.4f), "Seat back"); Shapes.Box(t, new Vector3(0.6f, 0.4f, 0), new Vector3(0.36f, 0.24f, 0.08f), Shapes.Glow(Shapes.Hex("#3FA9F5")), "Screen"); break;
                case 4: Shapes.Box(t, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 1.0f, 0.08f), Shapes.Mat(Shapes.Hex("#2F5E8A"), 0.55f), "Door"); Shapes.Box(t, new Vector3(0, 0.82f, -0.02f), new Vector3(0.9f, 0.4f, 0.05f), Shapes.Mat(Shapes.Hex("#1E272D"), 0.85f), "Window"); break;
                default: Shapes.Box(t, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.5f, 0.8f), Shapes.Mat(Shapes.Hex("#4A4E52"), 0.3f), "Crushed shell"); Shapes.Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.1f, 0.14f, 0.7f), Shapes.Mat(Shapes.Hex("#3A3D40"), 0.3f), "Crushed roof"); break;
            }
            return g;
        }

        void ChopDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < ChopParts.Length; i++)
            {
                int k = i; var part = ChopParts[i];
                bool done = (Save.chopParts & part.bit) != 0;
                bool last = k == ChopParts.Length - 1;
                bool rest = (Save.chopParts | 32) == 63;
                int pay = Mathf.RoundToInt(Save.chopPay * part.share / 10f) * 10;
                items.Add(new RadialDial.Item
                {
                    Label = part.name, Sub = done ? "Already pulled" : last && !rest ? "Strip everything else first" : part.sub + ". About $" + pay.ToString("N0") + " dirty.", Tag = done ? "Done" : "$" + pay.ToString("N0"),
                    Model = p => PartModel(p, k), ModelKey = "chop" + k, Enabled = !done && (!last || rest), Current = done,
                    Pick = () => StartCoroutine(StripPart(k, pay)),
                });
            }
            Hud.OpenDial("Strip it", items, new RadialDial.Options { Icon = "wrench", Text = "Pull the parts one at a time. Every part is dirty cash and a little heat. Crush the shell last.", Confirm = true });
        }

        IEnumerator StripPart(int k, int pay)
        {
            float got = 1;
            if (OnlyShots != "auto2") yield return MiniMash("Pull the " + ChopParts[k].name.ToLower(), "Tap fast", 3.5f, 16 + k * 2, p => got = p);
            int cash = Mathf.RoundToInt(pay * Mathf.Lerp(0.6f, 1, got));
            DirtyEarn(cash);
            Save.chopEarned += cash;
            Save.chopParts |= ChopParts[k].bit;
            Save.heat = Mathf.Min(100, Save.heat + 2);
            GainXp(Skill.Mechanic, 30);
            Sfx("ui_confirm", 0.5f);
            if (ChopParts[k].bit == 32)
            {
                Toast("Crushed. The VIN's gone. Dez counts out the last of it: +$" + cash.ToString("N0") + " dirty.");
                Save.chopCar = -1; Save.chopParts = 0;
            }
            else Toast(ChopParts[k].name + " pulled: +$" + cash.ToString("N0") + " dirty.");
            ShowChopCar();
            yield return null;
            if (Save.chopCar >= 0 && OnlyShots != "auto2") ChopDial();
        }

        // ---------- The Starlite ----------

        static readonly (string name, string sign, string color, int price, int night, string sub)[] MotelTiers =
        {
            ("Starlite Motel", "STARL TE MOTEL", "#8E2F4A", 0, 59, "Twelve worn rooms and an ice machine"),
            ("Starlite Inn", "STARLITE INN", "#2F6A72", 160000, 99, "Fresh paint, new beds, the dead letter fixed, planters on the walkway"),
            ("Starlite Hotel", "STARLITE HOTEL", "#1E2A3A", 520000, 189, "Marble lobby, a gold canopy at the door, uplights and room service"),
        };

        readonly List<GameObject> starliteParts = new List<GameObject>();

        /// The front of the motel to match what you've done to it.
        void ApplyStarlite()
        {
            if (Town == null) return;
            int t = Mathf.Clamp(Save.motelTier, 0, 2);
            foreach (Transform c in Town.transform.GetComponentsInChildren<Transform>(true)) if (c.name == "Sign STARL TE MOTEL") c.gameObject.SetActive(t == 0);
            foreach (var g in starliteParts) if (g != null) Destroy(g);
            starliteParts.Clear();
            if (t == 0) return;
            var root = new GameObject("Starlite " + MotelTiers[t].name).transform; root.SetParent(Town.transform, false);
            starliteParts.Add(root.gameObject);
            var at = new Vector3(258, 0, -176);
            Town.Sign(at + new Vector3(9.67f, 7.9f, 7.64f), 0, MotelTiers[t].sign, MotelTiers[t].color, 4.4f, 1.2f, root);
            Town.Sign(at + new Vector3(9.67f, 7.9f, 7.40f), 180, MotelTiers[t].sign, MotelTiers[t].color, 4.4f, 1.2f, root);
            var gold = Shapes.Mat(Shapes.Hex(t == 2 ? "#C9A24A" : "#2F6A72"), 0.6f);
            // A fresh band of color along the roof edge, planters between the doors.
            Shapes.Box(root, new Vector3(258, 5.85f, -174.08f), new Vector3(21.1f, 0.22f, 0.08f), gold, "Fascia");
            for (int i = 0; i < 6; i++)
            {
                float x = 266.4f - i * 3.33f - 2.4f;
                Shapes.Box(root, new Vector3(x, 0.3f, -174.75f), new Vector3(0.55f, 0.5f, 0.45f), Shapes.Mat(Shapes.Hex("#E9E2D2"), 0.3f), "Planter");
                Shapes.Ball(root, new Vector3(x, 0.75f, -174.75f), 0.34f, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#4F8A45" : "#5E9A4A"), 0.2f), "Shrub");
                if (t == 2) Shapes.Ball(root, new Vector3(x, 0.95f, -174.6f), 0.08f, Shapes.Mat(Shapes.Hex("#E8829B"), 0.2f), "Flowers");
            }
            if (t == 2)
            {
                // The canopy over the office door, on two gold columns, lit underneath.
                Shapes.Box(root, new Vector3(266.4f, 2.75f, -172.9f), new Vector3(3.6f, 0.16f, 2.8f), Shapes.Mat(Shapes.Hex("#1E2A3A"), 0.5f), "Canopy");
                Shapes.Box(root, new Vector3(266.4f, 2.66f, -172.9f), new Vector3(3.3f, 0.02f, 2.5f), Shapes.Glow(Shapes.Hex("#FFF1D0")), "Canopy light");
                Shapes.Box(root, new Vector3(266.4f, 2.92f, -171.55f), new Vector3(3.6f, 0.2f, 0.06f), gold, "Canopy trim");
                foreach (int e in new[] { -1, 1 }) Shapes.Cylinder(root, new Vector3(266.4f + e * 1.6f, 1.35f, -171.75f), new Vector3(0.18f, 1.35f, 0.18f), gold, "Column");
                Town.Solids.Add(new Rect(264.6f, -171.95f, 0.4f, 0.4f)); Town.Solids.Add(new Rect(267.8f, -171.95f, 0.4f, 0.4f));
                for (int i = 0; i < 7; i++) Shapes.Box(root, new Vector3(248.5f + i * 3.2f, 0.06f, -173.95f), new Vector3(0.22f, 0.08f, 0.22f), Shapes.Glow(Shapes.Hex("#FFE2A6")), "Uplight");
                Town.Sign(new Vector3(266.4f, 3.25f, -171.5f), 0, "LOBBY", "#1E2A3A", 1.6f, 0.36f, root);
            }
        }

        void DressMotelRoom(Workplace r)
        {
            int t = Mathf.Clamp(Save.motelTier, 0, 2);
            var tier = MotelTiers[t];
            bool Rented(LifeSave s) => s.motelNight == s.day || s.empire.Get("starlite") != null;
            if (r.St.TryGetValue("buy", out var desk))
            {
                desk.Add(new Act { Name = "Rent a room for the night · $" + tier.night, Minutes = 2, Cost = tier.night, Line = "One room, one night.", Blocked = s => Rented(s) ? (s.empire.Get("starlite") != null ? "It's your place: any room you like" : "You have room 101 tonight") : null, OnDone = l => { l.Save.motelNight = l.Save.day; l.Toast("Room 101. The key's on a big plastic star."); } });
                desk.Add(new Act { Name = "Fix the place up", Minutes = 0, Blocked = s => s.empire.Get("starlite") == null ? "You don't own it" : s.motelTier >= 2 ? "It's already the Starlite Hotel" : null, OnDone = l => l.StarliteDial() });
            }
            if (r.St.TryGetValue("bed", out var bed))
            {
                bed.Add(new Act { Name = "Sleep here", Minutes = 480, Main = Need.Energy, Gain = t == 2 ? 18 : t == 1 ? 15 : 12, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = t == 0 ? "Don't think about the bedspread." : "Ahh, crisp sheets.", Blocked = s => !Rented(s) ? "Rent the room at the front desk" : null, Done = t == 0 ? "You slept. Mostly." : "Best sleep in weeks." });
                bed.Add(new Act { Name = "Lie down a while", Minutes = 30, Main = Need.Energy, Gain = 60, Pose = Pose.Lie, Blocked = s => !Rented(s) ? "Rent the room at the front desk" : null });
            }
            if (r.St.TryGetValue("tv", out var tv)) tv.Add(new Act { Name = "Watch TV", Minutes = 60, Main = Need.Fun, Gain = 50, Line = t == 0 ? "Four channels. Two of them static." : "Look, a movie's on.", Blocked = s => !Rented(s) ? "Rent the room at the front desk" : null });
            if (r.St.TryGetValue("ice", out var ice)) ice.Add(new Act { Name = "Get a bucket of ice", Minutes = 2, Main = Need.Fun, Gain = 30, Anim = "pickup", Loop = false, Line = "Clunk, clunk, clunk.", Done = "A bucket of ice. Very important." });
        }

        void StarliteDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 1; i < MotelTiers.Length; i++)
            {
                int k = i; var m = MotelTiers[i];
                bool have = Save.motelTier >= k, next = Save.motelTier == k - 1;
                items.Add(new RadialDial.Item
                {
                    Label = m.name, Sub = (have ? "Done. " : !next ? "Make it the Starlite Inn first. " : "") + m.sub + ". Rooms go for $" + m.night + " a night.", Tag = have ? "Yours" : "$" + m.price.ToString("N0"),
                    Icon = k == 1 ? "hotel" : "star", Current = have, Enabled = next && CanBuy(Save, m.price),
                    Pick = () =>
                    {
                        if (!CanBuy(Save, m.price)) { Toast(ShortBy(Save, m.price), true); return; }
                        PayBusiness(m.price, m.name);
                        UpgradeStarlite(k);
                    },
                });
            }
            Hud.OpenDial("The Starlite", items, new RadialDial.Options { Icon = "hotel", Text = "Fix it up and the rooms earn more. You'll see the new front from the street.", Confirm = true });
        }

        void UpgradeStarlite(int k)
        {
            Save.motelTier = k;
            Workplace.MotelTier = k;
            ApplyStarlite();
            bool inside = bizIn == "starlite";
            if (bizRooms.TryGetValue("starlite", out var room)) { if (inside) LeaveBiz(); DropBiz("starlite"); }
            var b = E.Get("starlite"); if (b != null) b.stars = Mathf.Min(5, b.stars + 0.5f);
            Sfx("jingle_skill", 0.7f);
            Toast("The contractors are done. Welcome to the " + MotelTiers[k].name + ".");
            if (inside) EnterBiz("starlite");
        }

        /// The CEO Desk's demand for the shop and the Starlite.
        float AutoLift(BizState b, BizDef d)
        {
            float k = 1;
            if (d.Id == "autobody") { if (Has(b, 0)) k *= 1.15f; if (Has(b, 2) && (Save.day % 7 == 0 || Save.day % 7 == 6)) k *= 1.2f; }
            else if (d.Id == "starlite") { k *= Save.motelTier == 2 ? 2.6f : Save.motelTier == 1 ? 1.6f : 1; if (Has(b, 1)) k *= 1.15f; if (Has(b, 2)) k *= 1.1f; }
            return k;
        }

        // ---------- The Hustles page ----------

        const int AutoPage = 14;

        void AutoCards(RectTransform body)
        {
            string a = !OwnAuto ? "Ironside Auto & Body in Silver Bay's port sells for $210,000. Repairs on the lift, a paint booth, and a back room." : Save.repairJobs + " repairs  ·  $" + Save.repairEarned.ToString("N0") + " clean";
            HustleCard(body, 0, "Auto and body", "mechanic", "#2A3C52", a, new List<(string, bool, Action)>
            {
                ("Go to Ironside", true, () => { Hud.CloseModal(); var s = Town.Site("autobody"); if (s != null) SetWaypoint(s.Stand, "Ironside Auto & Body"); }),
            });
            string b = !OwnAuto ? "Own the shop and Dez shows you the back room: boost cars off his list and strip them for parts." : Save.boosts + " cars boosted  ·  $" + Save.chopEarned.ToString("N0") + " dirty" + (Save.chopCar >= 0 ? "\nA car is waiting on the floor." : boostOrder != null ? "\nThe mark is waiting where the pin is." : "");
            HustleCard(body, 1, "Chop shop", "key", "#B3261E", b, new List<(string, bool, Action)>
            {
                (boostOrder != null && boostCar != null ? "Find the mark" : "Go to the back room", OwnAuto, () => { Hud.CloseModal(); if (boostOrder != null && boostCar != null) SetWaypoint(boostCar.transform.position, "The mark"); else { var s = Town.Site("autobody"); if (s != null) SetWaypoint(s.Stand, "Ironside Auto & Body"); } }),
            });
            var m = MotelTiers[Mathf.Clamp(Save.motelTier, 0, 2)];
            string c = (E.Get("starlite") == null ? "The Starlite Motel on the Flats sells for $95,000. Fix it up into an inn, then a hotel." : "The " + m.name + " is yours. Rooms go for $" + m.night + " a night.");
            HustleCard(body, 2, "The Starlite", "hotel", "#8E2F4A", c, new List<(string, bool, Action)>
            {
                ("Go to the Starlite", true, () => { Hud.CloseModal(); var s = Town.Site("starlite"); if (s != null) SetWaypoint(s.Stand, m.name); }),
            });
        }
    }
}
