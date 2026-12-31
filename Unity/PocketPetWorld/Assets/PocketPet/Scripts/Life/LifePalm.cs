using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Palm Shores part 2, the fun: swim at Main Beach, surf at Swell Surf, ride the Ferris
    /// wheel and the Pacific Plunge coaster, ring toss and fishing on Sunset Pier, and the
    /// marina at the Harbor (jet skis, kayaks, paddle boards, your own speedboat).
    public partial class Life
    {
        bool palmBusy;          // on a ride or in a beach mini-game
        bool boating;           // driving something from the marina
        Car boatOld;
        readonly List<Car> crafts = new List<Car>();
        readonly List<(Vector3 at, float yaw, Vector3 stand)> craftHome = new List<(Vector3, float, Vector3)>();
        Transform[] train;
        float swimClock;

        public const int SurfPrice = 25, BoardPrice = 350, WheelPrice = 8, CoasterPrice = 12, TossPrice = 5, RodPrice = 40, SpeedboatPrice = 45000;

        static readonly Car.Model[] MarinaCrafts =
        {
            new Car.Model { Brand = "Palm Marina", Name = "Jet Ski", Kit = "built", Price = 45, TopSpeed = 21, Accel = 10f, Grip = 1.2f, Paint = "#E2463F", Boat = true, Build = c => BuildJetSki(c) },
            new Car.Model { Brand = "Palm Marina", Name = "Jet Ski", Kit = "built", Price = 45, TopSpeed = 21, Accel = 10f, Grip = 1.2f, Paint = "#FFD166", Boat = true, Build = c => BuildJetSki(c) },
            new Car.Model { Brand = "Palm Marina", Name = "Kayak", Kit = "built", Price = 20, TopSpeed = 3.6f, Accel = 2.2f, Grip = 1.4f, Paint = "#F2803A", Boat = true, Build = c => BuildKayak(c) },
            new Car.Model { Brand = "Palm Marina", Name = "Paddle Board", Kit = "built", Price = 20, TopSpeed = 2.8f, Accel = 1.8f, Grip = 1.4f, Paint = "#2EC4B6", Boat = true, Build = c => BuildPaddleBoard(c) },
            new Car.Model { Brand = "Coastline", Name = "Speedboat", Kit = "built", Price = SpeedboatPrice, TopSpeed = 26, Accel = 7f, Grip = 0.9f, Paint = "#F4F1EA", Boat = true, Build = c => BuildSpeedboat(c) },
        };

        static readonly (string name, float kgMin, float kgMax, int perKg, float reach)[] Fish =
        {
            ("Pacific sardine", 0.1f, 0.3f, 18, 0), ("Mackerel", 0.5f, 1.6f, 11, 0), ("Calico bass", 1, 3, 10, 0.2f),
            ("California halibut", 3, 12, 9, 0.45f), ("Yellowtail", 5, 15, 9, 0.6f), ("White seabass", 8, 25, 8, 0.75f), ("Giant sea bass", 40, 120, 9, 0.9f),
        };

        void SetUpPalm()
        {
            if (Town == null) return;
            HasMarina = s => s.boatOwned;
            var sf = You.gameObject.AddComponent<SwimFeet>(); sf.Who = You; You.Swim = sf;
            Mochi.gameObject.AddComponent<SwimFeet>().Pet = Mochi;

            // Swell Surf.
            var shack = PalmSpot("surfshack", "Swell Surf", Town.SurfShack + new Vector3(0, 0, -0.3f), new Vector3(6.2f, 1.2f, 0.8f), Town.SurfShack + new Vector3(0, 0, 1.3f), 180);
            shack.Add(new Act { Name = "Go surfing", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!s.surfBoard && !CanBuy(s, SurfPrice) ? "Needs $" + SurfPrice + " for a board" : null), OnDone = l => l.StartCoroutine(l.Surf()) });
            shack.Add(new Act { Name = "Buy your own board · $" + BoardPrice, Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.surfBoard ? "You have one" : !CanBuy(s, BoardPrice) ? "Needs $" + BoardPrice : null, OnDone = l => { l.Spend(BoardPrice, "Swell Surf"); l.Save.surfBoard = true; l.Toast("Your own board! Surf free any time."); } });
            shack.Add(new Act { Name = "Ask about the break", Minutes = 2, Anim = "idle", Line = "How's the surf?", OnDone = l => l.Toast("\"Clean sets all day out past the buoys. Pop up, then nail your bottom turn, a cutback and an air. Saturday contest: score 70 or better for $1,500.\"" + (l.Save.surfBest > 0 ? "  Your best wave: " + l.Save.surfBest + "." : "")) });

            // Sunset Pier rides and games.
            var wheelBooth = PalmSpot("ferris", "Ferris wheel · Sunset Pier", Town.WheelStand + new Vector3(0, 0, -1.2f), new Vector3(3, 1.4f, 0.8f), Town.WheelStand, 180);
            wheelBooth.Add(new Act { Name = "Ride the Ferris wheel · $" + WheelPrice, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!CanBuy(s, WheelPrice) ? "Needs $" + WheelPrice : null), OnDone = l => l.StartCoroutine(l.WheelRide()) });
            var st = Town.CoasterStop;
            var coasterGate = PalmSpot("coaster", "Pacific Plunge", new Vector3(st.x + 2.6f, 0, st.z), new Vector3(0.6f, 1.4f, 3), new Vector3(st.x + 3.6f, 0, st.z), 270);
            coasterGate.Add(new Act { Name = "Ride the Pacific Plunge · $" + CoasterPrice, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!CanBuy(s, CoasterPrice) ? "Needs $" + CoasterPrice : null), OnDone = l => l.StartCoroutine(l.CoasterRide()) });
            BuildTrain();
            PierBikes();
            var toss = PalmSpot("ringtoss", "Ring Toss · Sunset Pier", new Vector3(Town.PierX - 3.6f, 0, -672), new Vector3(0.6f, 1.4f, 3.2f), new Vector3(Town.PierX - 2.4f, 0, -672), 270);
            toss.Add(new Act { Name = "Ring toss · $" + TossPrice, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!CanBuy(s, TossPrice) ? "Needs $" + TossPrice : null), OnDone = l => l.StartCoroutine(l.RingToss()) });
            var tackle = PalmSpot("tackle", "Pier Bait & Tackle", new Vector3(Town.PierX + 3.6f, 0, -690), new Vector3(0.6f, 1.4f, 3.2f), new Vector3(Town.PierX + 2.4f, 0, -690), 90);
            tackle.Add(new Act { Name = "Buy a fishing rod · $" + RodPrice, Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.fishRod ? "You have one" : !CanBuy(s, RodPrice) ? "Needs $" + RodPrice : null, OnDone = l => { l.Spend(RodPrice, "Bait & Tackle"); l.Save.fishRod = true; l.Toast("Rod and a bucket of bait. Fish off the far end of the pier: cast long for the big ones."); } });
            tackle.Add(new Act { Name = "Sell your catch", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.fishCooler <= 0 ? "Your cooler is empty" : null, OnDone = l => { int v = l.Save.fishCooler; l.Save.fishCooler = 0; l.Earn(v, "for your catch"); } });
            var fishing = PalmSpot("fishspot", "End of Sunset Pier", Town.FishSpot + new Vector3(0, 0, -1.2f), new Vector3(3, 1.2f, 0.3f), Town.FishSpot, 180);
            fishing.Add(new Act { Name = "Cast a line", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!s.fishRod ? "Buy a rod at Bait & Tackle (on the pier)" : null), OnDone = l => l.StartCoroutine(l.FishOnce()) });
            fishing.Add(new Act { Name = "Take in the view", Minutes = 10, Main = Need.Fun, Gain = 25, Anim = "idle", Line = "Look at that sunset." });

            // The marina.
            var desk = PalmSpot("marina", "Palm Shores Marina", Town.MarinaDesk + new Vector3(-3.2f, 0, -0.4f), new Vector3(3, 1.4f, 0.6f), Town.MarinaDesk + new Vector3(-3.2f, 0, -1.9f), 0);
            desk.Add(new Act { Name = "Ask about rentals", Minutes = 2, Anim = "idle", Line = "What've you got?", OnDone = l => l.Toast("\"Jet skis $" + MarinaCrafts[0].Price + ", kayaks and paddle boards $" + MarinaCrafts[2].Price + ", all day. Stay past the buoys, the beach is for swimmers. The white Coastline speedboat is for sale: $45,000, and a boat opens the night runs up the coast.\"") });
            desk.Add(new Act { Name = "Buy the speedboat · $45,000", Minutes = 20, Anim = "pickup", Loop = false, Blocked = s => s.boatOwned ? "She's yours" : !CanBuy(s, SpeedboatPrice) ? ShortBy(s, SpeedboatPrice) : null, OnDone = l => l.BuySpeedboat() });
            float[] zs = { -694, -706, -718, -730, -712 };
            for (int i = 0; i < MarinaCrafts.Length; i++)
            {
                var spec = MarinaCrafts[i];
                bool east = i == 4;
                float side = east ? 1 : -1;
                var at = new Vector3(Town.MarinaDockX + side * (east ? 3.6f : 2.4f), Town.OceanY, zs[i]);
                var car = Car.Spawn(transform, spec, at, 180);
                car.Fuel = 100; car.SetUpSound(); car.Running = false;
                car.Bumped += v => { Sfx("impactSoft_medium_000", 0.4f); Buzz(); };
                int index = crafts.Count;
                crafts.Add(car);
                var stand = new Vector3(Town.MarinaDockX + side * 0.9f, 0, zs[i]);
                craftHome.Add((at, 180, stand));
                var t = car.gameObject.AddComponent<Thing>();
                t.Id = "craft" + index;
                t.Stand = stand; t.Face = east ? 90 : 270;
                t.Add(new Act { Name = "Take it out", Minutes = 0.5f, Anim = "idle", Blocked = s => InCar ? "Get out of your car first" : PalmBlocked() ?? (index == 4 ? (!s.boatOwned ? "Buy her at the marina desk ($45,000)" : null) : s.boatRentDay != s.day && !CanBuy(s, spec.Price) ? "Needs $" + spec.Price + " for the day" : null), OnDone = l => l.StartBoat(index) });
                PlaceCraftThing(index);
            }
        }

        string PalmBlocked() => palmBusy ? "One thing at a time" : InCar ? "Get out of your car first" : null;

        Thing PalmSpot(string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0); box.size = size;
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title; t.Stand = stand; t.Face = face;
            return t;
        }

        void PlaceCraftThing(int i)
        {
            if (i >= MarinaCrafts.Length || crafts[i] == null) return;   // your yacht and sportfisher keep their own titles
            var t = crafts[i].GetComponent<Thing>();
            var spec = crafts[i].Spec;
            t.Title = spec.Full + (i == 4 ? (Save.boatOwned ? "  ·  yours" : "  ·  for sale, $45,000") : Save.boatRentDay == Save.day ? "  ·  rented today" : "  ·  $" + spec.Price + " a day");
        }

        void BuySpeedboat()
        {
            if (Save.boatOwned || !CanBuy(Save, SpeedboatPrice)) return;
            PayBusiness(SpeedboatPrice, "Coastline speedboat");
            Save.boatOwned = true;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#1F6FB2"));
            Toast("The speedboat is yours! Take her out any time from the marina dock." + (Save.dealOn ? " A boat also opens the night boat runs in your smuggling routes." : ""));
            PlaceCraftThing(4);
        }

        // ---------- The marina ----------

        void StartBoat(int i)
        {
            if (InCar || boating || palmBusy) return;
            var craft = crafts[i];
            if (i != 4 && i < MarinaCrafts.Length && Save.boatRentDay != Save.day)
            {
                Spend(craft.Spec.Price, "Palm Shores Marina");
                Save.boatRentDay = Save.day;
                Toast("Rented for the day! Take anything on the dock until midnight. Stay out past the buoys.");
                for (int k = 0; k < crafts.Count; k++) PlaceCraftThing(k);
            }
            boatOld = MyCar;
            MyCar = craft;
            boating = true;
            craft.Fuel = 100;
            EnterCar();
            if (Save.First("boat")) Hud.Say("Out on the water!", Hud.Gold, 3);
        }

        /// Where you step off: the dock next to the craft's slip.
        Vector3 BoatLanding()
        {
            if (MyCar != null && MyCar == gondola) return Aurelia.GondolaDock;
            if (MyCar != null && MyCar == steed) return SteedSide();
            if (MyCar != null && (MyCar == skBoat || MyCar == storyBoat)) return ShoreNear(MyCar.transform.position);
            int i = crafts.IndexOf(MyCar);
            return i >= 0 ? craftHome[i].stand : Town.MarinaDesk + new Vector3(0, 0, -3);
        }

        /// Called from ExitCar: you're back on the dock and the craft goes back in its slip.
        void EndBoat()
        {
            var c = MyCar;
            MyCar = boatOld; boatOld = null;
            boating = false;
            if (c != null && c == skBoat) ParkSkBoat(You.transform.position);
            int i = crafts.IndexOf(c);
            if (i >= 0)
            {
                c.transform.SetPositionAndRotation(craftHome[i].at, Quaternion.Euler(0, craftHome[i].yaw, 0));
                c.Stop();
                PlaceCraftThing(i);
            }
            if (MyCar != null) PlaceCarThing();
            CharterLanded(c);
        }

        // ---------- Craft models ----------

        static Material PM(string hex, float gloss = 0.5f) => Shapes.Mat(Shapes.Hex(hex), gloss);

        /// A rider in a wetsuit, shown only while you're driving that craft.
        static void Rider(Transform parent, Vector3 hips, bool standing, bool paddle)
        {
            var r = new GameObject("Rider").transform; r.SetParent(parent, false); r.localPosition = hips;
            var suit = PM("#1E2A3A", 0.4f); var skin = PM("#C99A7A", 0.3f);
            if (standing)
            {
                foreach (var x in new[] { -0.12f, 0.12f }) Shapes.Pill(r, new Vector3(x, -0.45f, 0), new Vector3(0.15f, 0.45f, 0.15f), suit, "Leg");
                Shapes.Pill(r, new Vector3(0, 0.3f, 0), new Vector3(0.4f, 0.38f, 0.24f), suit, "Torso");
                Shapes.Ball(r, new Vector3(0, 0.82f, 0), 0.23f, skin, "Head");
            }
            else
            {
                foreach (var x in new[] { -0.13f, 0.13f }) Shapes.Pill(r, new Vector3(x, -0.05f, 0.28f), new Vector3(0.15f, 0.3f, 0.15f), suit, "Leg").transform.localRotation = Quaternion.Euler(70, 0, 0);
                Shapes.Pill(r, new Vector3(0, 0.32f, 0), new Vector3(0.4f, 0.36f, 0.24f), suit, "Torso");
                Shapes.Ball(r, new Vector3(0, 0.82f, 0.02f), 0.23f, skin, "Head");
            }
            foreach (var x in new[] { -0.26f, 0.26f })
                Shapes.Pill(r, new Vector3(x, 0.32f, 0.22f), new Vector3(0.11f, 0.26f, 0.11f), suit, "Arm").transform.localRotation = Quaternion.Euler(70, 0, 0);
            if (paddle)
            {
                var p = Shapes.Cylinder(r, new Vector3(0, 0.3f, 0.42f), new Vector3(0.04f, 1.1f, 0.04f), PM("#2A2D35"), "Paddle");
                p.transform.localRotation = Quaternion.Euler(0, 0, standing ? 15 : 90);
                foreach (var e in new[] { -1f, 1f }) Shapes.Box(r, new Vector3(standing ? 0 : e * 1.05f, standing ? 0.3f + e * 1.0f : 0.3f, 0.42f), new Vector3(0.18f, 0.32f, 0.03f), PM("#F2803A"), "Blade");
            }
            r.gameObject.SetActive(false);
        }

        static void BuildJetSki(Car c)
        {
            var b = c.Body; var paint = PM(c.Spec.Paint, 0.7f); var dark = PM("#1C1D22", 0.4f); var white = PM("#F4F1EA", 0.5f);
            Shapes.RoundedBox(b, new Vector3(0, 0.22f, 0), new Vector3(1.05f, 0.42f, 3.0f), white, "Hull", false, 0.18f);
            Shapes.RoundedBox(b, new Vector3(0, 0.46f, 0.5f), new Vector3(0.95f, 0.28f, 1.3f), paint, "Hood", false, 0.14f);
            Shapes.RoundedBox(b, new Vector3(0, 0.55f, -0.55f), new Vector3(0.5f, 0.22f, 1.2f), dark, "Seat", false, 0.1f);
            Shapes.Box(b, new Vector3(0, 0.82f, 0.4f), new Vector3(0.8f, 0.05f, 0.05f), dark, "Handlebar");
            Shapes.Box(b, new Vector3(0, 0.66f, 0.45f), new Vector3(0.08f, 0.32f, 0.08f), dark, "Steering post");
            Shapes.Box(b, new Vector3(0, 0.3f, 1.2f), new Vector3(1.07f, 0.05f, 0.5f), paint, "Stripe");
            Rider(b, new Vector3(0, 0.72f, -0.45f), false, false);
            c.Length = 3.0f; c.Width = 1.1f;
        }

        static void BuildKayak(Car c)
        {
            var b = c.Body; var paint = PM(c.Spec.Paint, 0.6f); var dark = PM("#1C1D22", 0.3f);
            Shapes.RoundedBox(b, new Vector3(0, 0.15f, 0), new Vector3(0.72f, 0.3f, 3.9f), paint, "Hull", false, 0.14f);
            Shapes.RoundedBox(b, new Vector3(0, 0.31f, -0.1f), new Vector3(0.5f, 0.04f, 0.9f), dark, "Cockpit", false, 0.05f);
            Rider(b, new Vector3(0, 0.3f, -0.1f), false, true);
            c.Length = 3.9f; c.Width = 0.8f;
        }

        static void BuildPaddleBoard(Car c)
        {
            var b = c.Body; var paint = PM(c.Spec.Paint, 0.6f);
            Shapes.RoundedBox(b, new Vector3(0, 0.06f, 0), new Vector3(0.8f, 0.12f, 3.2f), paint, "Board", false, 0.05f);
            Shapes.Box(b, new Vector3(0, 0.125f, -0.1f), new Vector3(0.6f, 0.01f, 1.0f), PM("#1C1D22", 0.1f), "Deck pad");
            Rider(b, new Vector3(0, 1.0f, -0.1f), true, true);
            c.Length = 3.2f; c.Width = 0.8f;
        }

        static void BuildSpeedboat(Car c)
        {
            var b = c.Body; var hull = PM(c.Spec.Paint, 0.7f); var navy = PM("#1F3A5F", 0.6f); var seat = PM("#D9CBB0", 0.3f);
            Shapes.RoundedBox(b, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.9f, 7.0f), hull, "Hull", false, 0.35f);
            Shapes.RoundedBox(b, new Vector3(0, 0.3f, 0), new Vector3(2.44f, 0.18f, 7.04f), navy, "Boot stripe", false, 0.1f);
            Shapes.RoundedBox(b, new Vector3(0, 0.92f, 2.4f), new Vector3(2.1f, 0.12f, 2.0f), hull, "Foredeck", false, 0.2f);
            var glass = Shapes.Box(b, new Vector3(0, 1.25f, 1.25f), new Vector3(2.0f, 0.55f, 0.06f), Shapes.Mat(new Color(0.6f, 0.8f, 0.9f, 0.5f), 0.95f), "Windshield");
            glass.transform.localRotation = Quaternion.Euler(-25, 0, 0);
            foreach (var x in new[] { -0.55f, 0.55f }) Shapes.RoundedBox(b, new Vector3(x, 0.98f, 0.2f), new Vector3(0.75f, 0.35f, 0.8f), seat, "Seat", false, 0.1f);
            Shapes.RoundedBox(b, new Vector3(0, 0.98f, -2.2f), new Vector3(2.0f, 0.35f, 1.1f), seat, "Rear bench", false, 0.1f);
            Shapes.RoundedBox(b, new Vector3(0, 0.9f, -3.65f), new Vector3(0.6f, 1.1f, 0.5f), PM("#2A2D35", 0.6f), "Outboard", false, 0.12f);
            Shapes.Box(b, new Vector3(-0.55f, 1.3f, 0.75f), new Vector3(0.4f, 0.3f, 0.08f), PM("#1C1D22"), "Helm");
            Rider(b, new Vector3(-0.55f, 1.05f, 0.2f), false, false);
            c.Length = 7.0f; c.Width = 2.4f;
        }

        // ---------- Every frame ----------

        readonly Transform[] wake = new Transform[26];
        readonly float[] wakeAge = new float[26];
        int wakeNext;
        float wakeClock;

        void PalmTick()
        {
            if (crafts.Count == 0) return;
            float dt = Time.deltaTime;
            BikesTick(dt); YourBoatsTick();
            // The wetsuit rider on whatever you're driving from the marina.
            foreach (var c in crafts)
            {
                if (c == null) continue;
                var r = c.Body.Find("Rider");
                if (r != null) r.gameObject.SetActive(boating && InCar && MyCar == c);
            }
            // A white wake behind boats under way.
            if (boating && InCar && MyCar != null && MyCar != steed && Mathf.Abs(MyCar.Speed) > 2)
            {
                wakeClock -= dt;
                if (wakeClock <= 0)
                {
                    wakeClock = 0.09f;
                    var w = wake[wakeNext];
                    if (w == null) { w = wake[wakeNext] = Shapes.Box(transform, Vector3.zero, Vector3.one, Shapes.Mat(new Color(1, 1, 1, 0.7f), 0.3f), "Wake").transform; }
                    var t = MyCar.transform;
                    w.gameObject.SetActive(true);
                    w.position = new Vector3(t.position.x, Town.OceanY + 0.04f, t.position.z) - t.forward * MyCar.Length * 0.5f;
                    w.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0);
                    wakeAge[wakeNext] = 0;
                    wakeNext = (wakeNext + 1) % wake.Length;
                }
            }
            for (int i = 0; i < wake.Length; i++)
            {
                if (wake[i] == null || !wake[i].gameObject.activeSelf) continue;
                wakeAge[i] += dt;
                float a = wakeAge[i];
                if (a > 2.4f) { wake[i].gameObject.SetActive(false); continue; }
                wake[i].localScale = new Vector3(0.35f + a * 1.3f, 0.01f, 0.6f + a * 0.3f) * Mathf.Lerp(1, 0.6f, a / 2.4f);
            }
            // Swimming is fun (and good exercise).
            if (You.Swim != null && You.Swim.Swimming)
            {
                swimClock += dt;
                Save[Need.Fun] += dt * 0.9f;
                Save[Need.Energy] -= dt * 0.15f;
                Save.skills[(int)Skill.Fitness] += dt * 0.6f;
                if (swimClock > 1.5f && Save.First("swim")) Toast("You're swimming! Go out as far as the buoys. Rent a board at Swell Surf to ride the waves.");
            }
            if (surf != null) SurfTick(dt);
            if (fishBob != null) FishTick();
            // Rentals go back in their slips overnight.
            if (!boating && Save.minute < 2)
                for (int i = 0; i < crafts.Count; i++)
                {
                    var c = crafts[i];
                    if ((c.transform.position - craftHome[i].at).sqrMagnitude < 1) continue;
                    c.transform.SetPositionAndRotation(craftHome[i].at, Quaternion.Euler(0, craftHome[i].yaw, 0));
                    c.Stop();
                    PlaceCraftThing(i);
                }
        }

        void PalmCam(Vector3 focus, float yaw, float pitch, float dist)
        {
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist;
        }

        void BeginPalmGame()
        {
            palmBusy = true;
            Hud.CloseMenu();
            Hud.SetGameUi(true);
            You.ResetAll();
        }

        void EndPalmGame(Vector3 standAt, float yaw)
        {
            You.Sitting = false;
            You.ResetAll();
            You.Place(standAt, yaw);
            You.Look.Body.localRotation = Quaternion.identity;
            You.Look.Body.localPosition = Vector3.zero;
            You.Look.Play("idle");
            palmBusy = false;
            Hud.SetGameUi(false);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = You.transform;
            Rig.Distance = 13; Rig.Pitch = 46;
        }

        void SitHere(Vector3 seatTop, Quaternion rot)
        {
            You.Sitting = true;
            if (You.Look.Current != "sitdown") { You.Look.Play("sitdown"); You.Look.Freeze("sitdown"); }
            You.transform.SetPositionAndRotation(seatTop + Vector3.up * Sim.SitLift, rot);
        }

        // ---------- The Ferris wheel ----------

        IEnumerator WheelRide()
        {
            BeginPalmGame();
            Spend(WheelPrice, "Ferris wheel");
            var g = Town.Gondolas;
            Transform seat = null;
            foreach (var gd in g) if (seat == null || gd.position.y < seat.position.y) seat = gd;
            float was = Town.WheelSpeed;
            Town.WheelSpeed = 16;
            float turned = 0, t = 0;
            Hud.Say("Here we go up!", Hud.Gold, 2);
            while (turned < 350 && seat != null)
            {
                float dt = Time.deltaTime;
                turned += Town.WheelSpeed * dt; t += dt;
                var at = seat.position + new Vector3(0, -1.175f, 0);
                SitHere(at, Quaternion.Euler(0, 180, 0));
                // A wide look over the beach and the city as you go over the top.
                PalmCam(at + Vector3.up * 1.0f, 200 + Mathf.Sin(t * 0.25f) * 25, 14, 9);
                if (turned > 160 && turned - Town.WheelSpeed * dt <= 160) Hud.Say("You can see the whole coast from up here!", Hud.Gold, 2.5f);
                yield return null;
            }
            Town.WheelSpeed = was;
            Save.wheelRides++;
            Save[Need.Fun] += 30;
            EndPalmGame(Town.WheelStand, 0);
            if (Save.First("wheel")) Toast("What a view. The Pacific Plunge coaster is right next door.");
        }

        // ---------- The Pacific Plunge ----------

        void BuildTrain()
        {
            var red = PM("#E2463F", 0.6f); var dark = PM("#1C1D22", 0.4f); var chrome = PM("#C9CCD2", 0.8f);
            train = new Transform[3];
            for (int k = 0; k < 3; k++)
            {
                var c = new GameObject("Coaster car " + k).transform; c.SetParent(transform, false);
                Shapes.RoundedBox(c, new Vector3(0, 0.35f, 0), new Vector3(1.4f, 0.55f, 2.2f), red, "Car body", false, 0.15f);
                Shapes.RoundedBox(c, new Vector3(0, 0.65f, -0.2f), new Vector3(1.1f, 0.15f, 0.9f), dark, "Seat", false, 0.05f);
                Shapes.RoundedBox(c, new Vector3(0, 0.95f, -0.6f), new Vector3(1.1f, 0.6f, 0.15f), dark, "Seat back", false, 0.05f);
                Shapes.Box(c, new Vector3(0, 0.95f, 0.25f), new Vector3(1.0f, 0.06f, 0.06f), chrome, "Lap bar");
                if (k == 0) Shapes.RoundedBox(c, new Vector3(0, 0.45f, 1.05f), new Vector3(1.3f, 0.5f, 0.4f), chrome, "Nose", false, 0.18f);
                train[k] = c;
            }
            PlaceTrain(0);
        }

        void PlaceTrain(float s)
        {
            for (int k = 0; k < train.Length; k++)
            {
                CoasterTrack.Pose(s - k * 2.5f, out var at, out var fwd, out var up);
                train[k].SetPositionAndRotation(at + up * 0.06f, Quaternion.LookRotation(fwd, up));
            }
        }

        bool onCoaster;

        /// Everything on the coaster at one spot: the train, you in the front car and the camera
        /// on the rails behind you. Nothing here trails or eases, so it can't shake.
        void CoasterFrame(float run)
        {
            PlaceTrain(run);
            var head = train[0];
            SitHere(head.position + head.up * 0.72f - head.forward * 0.2f, head.rotation);
            // Hands on the lap bar up the hill, up in the air when it gets fast.
            if (You.Hands != null)
            {
                float air = run > CoasterTrack.Lift ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, 15, CoasterTrack.Speed(run))) : 0;
                You.Hands.At = head.position + head.up * Mathf.Lerp(1.0f, 2.1f, air) + head.forward * Mathf.Lerp(0.22f, 0.12f, air);
            }
            CoasterTrack.Eye(run, out var eye, out var look, out var upright);
            var cam = Rig.Cam;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, upright));
            cam.fieldOfView = 58 + Mathf.InverseLerp(5, 22, CoasterTrack.Speed(run)) * 14;
            Rig.Focus = head.position;
        }

        IEnumerator CoasterRide()
        {
            BeginPalmGame();
            Spend(CoasterPrice, "Pacific Plunge");
            onCoaster = true;
            You.Drive(Vector3.zero);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            Rig.Cam.nearClipPlane = 0.1f;
            if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Rail, train[0].position + Vector3.up, false);
            float run = 0;
            bool screamed = false;
            Hud.Say("Click, click, click...", Hud.Gold, 2.5f);
            while (run < CoasterTrack.Length - 0.1f)
            {
                // A hitch pauses the ride for a moment instead of throwing you down the track.
                run = CoasterTrack.Advance(run, Mathf.Min(Time.deltaTime, Shooting ? 0.3f : 0.07f));
                CoasterFrame(run);
                if (!screamed && run > CoasterTrack.Lift + 14) { screamed = true; Hud.Say("AAAAHHH!", Hud.Coral, 2); Buzz(); }
                yield return null;
            }
            PlaceTrain(0);
            onCoaster = false;
            if (You.Hands != null) You.Hands.Clear();
            Save.coasterRides++;
            Save[Need.Fun] += 45;
            var st = Town.CoasterStop;
            EndPalmGame(new Vector3(st.x + 3.6f, 0, st.z), 90);
            Rig.Yaw = 90; Rig.Snap();
            Hud.Say(Save.coasterRides == 1 ? "My legs are shaking. Again!" : "Best ride on the coast.", Hud.Gold, 2.5f);
        }

        // ---------- Pier bikes ----------

        readonly List<BeachBike> bikes = new List<BeachBike>();
        float shoulderWas = -1;

        /// Three free cruisers at the start of the pier. Tap one and you're riding.
        void PierBikes()
        {
            foreach (var (at, paint) in Town.BikeSpots)
            {
                var b = BeachBike.Spawn(transform, at, 180, paint);
                var t = b.gameObject.AddComponent<Thing>();
                t.Id = "pierbike" + bikes.Count; t.Title = "Beach cruiser";
                t.Add(new Act { Name = "Ride the bike", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.HopOn(b) });
                b.Spot = t;
                bikes.Add(b);
                BikeStandSpot(b);
            }
            Hud.BikePressed += () => { if (OnTug) { StopTug(); Sfx("ui_close_002", 0.4f); return; } if (You.Bike != null) { You.Bike.Dismount(); Sfx("ui_close_002", 0.4f); } };
        }

        static void BikeStandSpot(BeachBike b)
        {
            var t = b.transform;
            b.Spot.Stand = new Vector3(t.position.x, 0, t.position.z) - t.forward * 1.25f;
            b.Spot.Face = t.eulerAngles.y;
        }

        void HopOn(BeachBike b)
        {
            if (InCar || palmBusy || You.Bike != null) return;
            b.Mount(You);
            Rig.FollowTarget = You.transform;
            if (CameraRig.ThirdPerson || CameraRig.FirstPerson) { shoulderWas = Rig.ShoulderDistance; Rig.ShoulderDistance = 4.6f; }
            Rig.Yaw = b.transform.eulerAngles.y;
            if (Save.First("pierbike")) Toast("Push the stick to pedal, all the way past its edge to go faster. The big button hops off.");
        }

        void BikesTick(float dt)
        {
            RidesTick(dt);
            bool riding = You.Bike != null;
            Hud.ShowBike(riding || OnTug);
            if (riding)
            {
                float v = You.Bike.Speed;
                Save[Need.Fun] += dt * 0.12f * v;
                Save.skills[(int)Skill.Fitness] += dt * 0.08f * v;
                return;
            }
            if (shoulderWas > 0) { Rig.ShoulderDistance = shoulderWas; shoulderWas = -1; }
            foreach (var b in bikes)
            {
                // Left somewhere far off: it's back on the stand by the time you return.
                if ((b.transform.position - b.Home).sqrMagnitude > 1 && (You.transform.position - b.transform.position).sqrMagnitude > 140 * 140) b.GoHome();
                BikeStandSpot(b);
            }
        }

        // ---------- Ring toss ----------

        IEnumerator RingToss()
        {
            BeginPalmGame();
            Spend(TossPrice, "Ring toss");
            You.Place(new Vector3(Town.PierX - 2.4f, 0, -672), 270);
            PalmCam(new Vector3(Town.PierX - 3.2f, 1.2f, -672), 120, 16, 6);
            int ringers = 0;
            for (int n = 1; n <= 3; n++)
            {
                float score = 0;
                yield return MiniMeter("Ring toss · " + n + " of 3", "Tap when the marker's over the bottle", 2.9f + n * 0.3f, 0.2f, p => score = MeterScore(p, 0.2f));
                You.Look.Play("pickup", true);
                if (score > 0.8f) { ringers++; Sfx("ui_select_003", 0.6f); Hud.Say("Ringer!", Hud.Mint, 1.2f); }
                else Hud.Say("Clink... off the rim", Hud.Gold, 1.2f);
                yield return Wait(0.6f);
            }
            if (ringers >= 2)
            {
                Save.plush++;
                Sfx("jingle_skill", 0.6f);
                Burst(You.Head, Hud.Gold);
                Toast(ringers == 3 ? "Three for three! You win the giant capybara plush." : "Two ringers! You win a capybara plush.");
            }
            else Toast(ringers == 1 ? "One ringer. So close! $5 to try again." : "No ringers. The bottles are tighter than they look.");
            Save[Need.Fun] += 12;
            EndPalmGame(new Vector3(Town.PierX - 2.4f, 0, -672), 270);
        }

        // ---------- Fishing ----------

        Transform fishBob, fishLine, fishRodT;
        float fishDip;

        IEnumerator FishOnce()
        {
            BeginPalmGame();
            You.Place(Town.FishSpot, 180);
            // The rod.
            var rod = new GameObject("Fishing rod").transform;
            rod.SetParent(You.Look.Hand != null ? You.Look.Hand : You.transform, false);
            var ls = rod.parent.lossyScale;
            rod.localScale = new Vector3(1 / Mathf.Max(ls.x, 1e-3f), 1 / Mathf.Max(ls.y, 1e-3f), 1 / Mathf.Max(ls.z, 1e-3f));
            var pole = Shapes.Cylinder(rod, new Vector3(0, 0, 0.9f), new Vector3(0.03f, 1.1f, 0.03f), PM("#2A2D35", 0.7f), "Rod");
            pole.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var tip = new GameObject("Tip").transform; tip.SetParent(rod, false); tip.localPosition = new Vector3(0, 0, 2.0f);
            fishRodT = tip;
            PalmCam(Town.FishSpot + new Vector3(0, 1.2f, -3), 200, 16, 9);
            float power = 0.5f;
            yield return MiniPower("Cast", "Tap at the top for a long cast", 1.25f, p => power = p);
            You.Look.Play("pickup", true);
            Sfx("ui_close_002", 0.5f);
            fishBob = Shapes.Ball(transform, Vector3.zero, 0.22f, PM("#E2463F", 0.4f), "Bobber").transform;
            fishLine = Shapes.Box(transform, Vector3.zero, Vector3.one, PM("#F4F1EA", 0.2f), "Line").transform;
            var land = Town.FishSpot + new Vector3((UnityEngine.Random.value - 0.5f) * 4, 0, -(6 + power * 24));
            fishBob.position = new Vector3(land.x, Town.OceanY + 0.06f, land.z);
            fishDip = 0;
            PalmCam(Vector3.Lerp(Town.FishSpot, land, 0.5f) + Vector3.up * 0.5f, 180, 20, 14);
            yield return Wait(UnityEngine.Random.Range(1.6f, 3.6f));
            fishDip = 1;
            Sfx("impactSoft_medium_000", 0.6f); Buzz();
            Hud.Say("Bite!", Hud.Coral, 1.2f);
            float hook = 0;
            yield return MiniMeter("Set the hook!", "Tap in the green", 3.5f, 0.3f, p => hook = MeterScore(p, 0.3f));
            string result;
            if (hook < 0.35f) result = "It got away. Set the hook faster next time.";
            else
            {
                // Long casts reach the big fish.
                var pool = new List<int>();
                for (int i = 0; i < Fish.Length; i++) if (Fish[i].reach <= power + 0.15f) pool.Add(i);
                int pick = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (pool.Count > 1 && UnityEngine.Random.value < 0.4f) pick = pool[UnityEngine.Random.Range(0, Mathf.Max(1, pool.Count / 2))];
                var f = Fish[pick];
                float kg = Mathf.Round(UnityEngine.Random.Range(f.kgMin, f.kgMax) * 10) / 10f;
                int goal = Mathf.Clamp(Mathf.RoundToInt(10 + kg * 0.7f), 10, 42);
                float reel = 0;
                yield return MiniMash("Reel it in! " + f.name, "Tap fast", 4.5f, goal, p => reel = p);
                if (reel < 0.6f) result = "The line snapped! That " + f.name.ToLower() + " was strong.";
                else
                {
                    int value = Mathf.Max(2, Mathf.RoundToInt(kg * f.perKg));
                    Save.fishCaught++;
                    Save.fishCooler += value;
                    bool best = kg > Save.fishBestKg;
                    if (best) Save.fishBestKg = kg;
                    Save[Need.Fun] += 15;
                    Save.skills[(int)Skill.Fitness] += 3;
                    // Hold the catch up for a look.
                    var fish = Shapes.Ball(transform, You.transform.position + You.transform.forward * 0.6f + Vector3.up * 1.5f, 0.3f, PM(pick >= 4 ? "#C9CCD2" : "#7FA7B8", 0.7f), "Catch").transform;
                    fish.localScale = new Vector3(0.18f, 0.22f, 0.5f) * Mathf.Clamp(0.6f + Mathf.Sqrt(kg) * 0.35f, 0.6f, 3.2f);
                    You.Look.Play("victory", true);
                    Sfx("jingle_skill", 0.5f);
                    result = "Caught a " + kg.ToString("0.0") + " kg " + f.name.ToLower() + "! Worth $" + value + " at Bait & Tackle." + (best ? "  ·  new personal best!" : "");
                    yield return Wait(1.6f);
                    Destroy(fish.gameObject);
                }
            }
            if (fishBob != null) Destroy(fishBob.gameObject);
            if (fishLine != null) Destroy(fishLine.gameObject);
            fishBob = fishLine = null;
            Destroy(rod.gameObject);
            Toast(result);
            EndPalmGame(Town.FishSpot, 180);
        }

        void FishTick()
        {
            if (fishBob == null || fishLine == null || fishRodT == null) return;
            var b = fishBob.position;
            b.y = Town.OceanY + 0.06f + Mathf.Sin(Time.time * 2.2f) * 0.04f - fishDip * (0.18f + Mathf.Sin(Time.time * 14) * 0.08f);
            fishBob.position = b;
            var a = fishRodT.position;
            var d = b - a;
            fishLine.position = (a + b) / 2;
            fishLine.rotation = Quaternion.LookRotation(d);
            fishLine.localScale = new Vector3(0.012f, 0.012f, d.magnitude);
        }

        // ---------- Surfing ----------

        class SurfRun
        {
            public Transform board, wave, lip, white;
            public float waveZ, x, t, air, carve, wipe;
            public int phase;          // 0 paddling, 1 riding, 2 wiped out, 3 kicked out
            public string move = "";
        }
        SurfRun surf;

        IEnumerator Surf()
        {
            BeginPalmGame();
            if (!Save.surfBoard) Spend(SurfPrice, "Swell Surf");
            var r = surf = new SurfRun();
            var bp = Town.SurfBreak;
            r.x = bp.x;
            r.board = new GameObject("Surfboard").transform; r.board.SetParent(transform, false);
            Shapes.RoundedBox(r.board, Vector3.zero, new Vector3(0.55f, 0.09f, 2.3f), PM("#FFD166", 0.7f), "Board", false, 0.04f);
            Shapes.Box(r.board, new Vector3(0, 0.05f, 0), new Vector3(0.06f, 0.01f, 2.2f), PM("#E2463F", 0.5f), "Stringer");
            r.wave = new GameObject("Surf wave").transform; r.wave.SetParent(transform, false);
            var face = Shapes.Box(r.wave, new Vector3(0, 0, 0), new Vector3(70, 1, 1), PM("#3E9AC8", 0.92f), "Wave face");
            face.transform.localRotation = Quaternion.Euler(-38, 0, 0);
            face.transform.localScale = new Vector3(70, 3.2f, 0.8f);
            r.lip = Shapes.Box(r.wave, new Vector3(0, 1.2f, 0.6f), new Vector3(70, 0.35f, 0.9f), Shapes.Mat(new Color(1, 1, 1, 0.9f), 0.35f), "Lip").transform;
            r.white = Shapes.Box(r.wave, new Vector3(0, 0.2f, -1.6f), new Vector3(70, 0.3f, 3.2f), Shapes.Mat(new Color(1, 1, 1, 0.8f), 0.3f), "Whitewater").transform;
            r.waveZ = bp.z - 26;
            r.phase = 0;
            Hud.Say("Paddle out... here comes a set!", Hud.Gold, 2.5f);
            while (r.waveZ < bp.z - 1.5f) yield return null;
            float pop = 0;
            yield return MiniMeter("Pop up!", "Tap in the green to jump to your feet", 2.6f, 0.32f, p => pop = MeterScore(p, 0.32f));
            int score = 0;
            if (pop < 0.35f) r.phase = 2;
            else
            {
                r.phase = 1;
                score += Mathf.RoundToInt(pop * 10);
                var moves = new[] { ("Bottom turn", 2.8f, 0.3f, 20), ("Cutback", 3.3f, 0.26f, 30), ("Air!", 3.9f, 0.2f, 40) };
                foreach (var (name, speed, zone, pts) in moves)
                {
                    yield return Wait(0.7f);
                    float q = 0;
                    r.move = "";
                    yield return MiniMeter(name, "Tap in the green", speed, zone, p => q = MeterScore(p, zone));
                    if (q < 0.3f) { r.phase = 2; break; }
                    r.move = name; r.t = 0;
                    score += Mathf.RoundToInt(q * pts);
                    Hud.Say(q > 0.95f ? name + "  ·  perfect!" : name + "  ·  +" + Mathf.RoundToInt(q * pts), q > 0.7f ? Hud.Mint : Hud.Gold, 1.4f);
                    if (name == "Air!") r.air = 0.01f;
                }
                if (r.phase == 1) { yield return Wait(1.4f); r.phase = 3; }
            }
            if (r.phase == 2) { Hud.Say("Wipeout!", Hud.Coral, 1.6f); Buzz(); Sfx("ui_error_004", 0.5f); }
            yield return Wait(2.2f);
            score = Mathf.Clamp(score, 0, 100);
            Save.surfSessions++;
            bool best = score > Save.surfBest;
            if (best) Save.surfBest = score;
            Save[Need.Fun] += 20 + score * 0.3f;
            Save.skills[(int)Skill.Fitness] += 4 + score * 0.08f;
            string msg = "Wave score: " + score + (best && score > 0 ? "  ·  new best!" : "");
            if (DayName(Save.day) == "Saturday" && score >= 70 && Save.surfContestDay != Save.day)
            {
                Save.surfContestDay = Save.day;
                Save.money += 1500;
                msg += "  You won the Saturday contest at Swell Surf: +$1,500!";
                Sfx("jingle_money", 0.6f);
            }
            Toast(msg);
            Destroy(r.board.gameObject); Destroy(r.wave.gameObject);
            surf = null;
            EndPalmGame(Town.SurfShack + new Vector3(0, 0, 1.6f), 180);
        }

        void SurfTick(float dt)
        {
            var r = surf;
            var bp = Town.SurfBreak;
            float waveSpeed = r.phase == 0 ? 6f : 4.2f;
            r.waveZ += waveSpeed * dt;
            r.t += dt;
            float waveH = Mathf.Lerp(2.0f, 3.2f, Mathf.InverseLerp(bp.z - 26, bp.z, r.waveZ));
            if (r.waveZ > Town.SandEdge - 14) waveH = Mathf.Max(0.5f, waveH - (r.waveZ - (Town.SandEdge - 14)) * 0.6f);
            r.wave.position = new Vector3(bp.x, Town.OceanY + waveH * 0.3f - 0.5f, r.waveZ);
            r.wave.localScale = new Vector3(1, waveH / 3.2f, 1);
            Vector3 boardAt; Quaternion boardRot; Vector3 youAt; Quaternion youRot = Quaternion.Euler(0, 0, 0);
            var body = You.Look.Body;
            You.Sitting = true;   // keeps the swim pose out of the way; we pose you here
            switch (r.phase)
            {
                case 0:
                    // Lying on the board, paddling, as the wave comes up behind.
                    boardAt = new Vector3(bp.x, Town.OceanY + 0.05f + Mathf.Sin(Time.time * 2) * 0.05f, bp.z);
                    boardRot = Quaternion.Euler(-2, 0, 0);
                    youAt = boardAt + new Vector3(0, 0.05f, -0.9f);
                    body.localRotation = Quaternion.Euler(84, 0, 0);
                    if (You.Look.Current != "run") You.Look.Play("run", false, true);
                    You.Look.SetRate(0.35f);
                    break;
                case 1:
                case 3:
                {
                    // Up and riding across the face, carving.
                    r.carve += dt * (r.move == "Cutback" ? 2.6f : 1.6f);
                    float side = Mathf.Sin(r.carve) * 5;
                    r.x = Mathf.Lerp(r.x, bp.x + side + r.t * 1.5f, dt * 2);
                    float y = Town.OceanY + waveH * 0.55f;
                    float hop = 0;
                    if (r.air > 0) { r.air += dt; hop = Mathf.Max(0, Mathf.Sin(Mathf.Min(r.air, 1.1f) / 1.1f * Mathf.PI)) * 2.4f; }
                    if (r.phase == 3) { y = Mathf.Lerp(y, Town.OceanY + 0.05f, Mathf.Clamp01(r.t * 0.6f)); }
                    boardAt = new Vector3(r.x, y + hop, r.waveZ + 1.4f);
                    float yaw = 90 + Mathf.Cos(r.carve) * 40 + (r.move == "Cutback" ? Mathf.Sin(r.t * 3) * 50 : 0);
                    boardRot = Quaternion.Euler(-12 + hop * 6, yaw, Mathf.Cos(r.carve) * 14 + (r.air > 0 && r.air < 1.1f ? r.air * 330 : 0));
                    youAt = boardAt + Vector3.up * 0.06f;
                    youRot = Quaternion.Euler(0, yaw, 0);
                    body.localRotation = Quaternion.Euler(0, -30, Mathf.Cos(r.carve) * 12);
                    if (You.Look.Current != "idle") You.Look.Play("idle");
                    break;
                }
                default:
                    // Wiped out: tumbling in the whitewater, the board flipping away.
                    r.wipe += dt;
                    boardAt = new Vector3(r.x + r.wipe * 2, Town.OceanY + 0.1f + Mathf.Max(0, 1.4f - r.wipe * 2), r.waveZ - 1 + r.wipe);
                    boardRot = Quaternion.Euler(r.wipe * 400, r.wipe * 120, 0);
                    youAt = new Vector3(r.x, Town.OceanY - 0.35f, r.waveZ - 0.5f);
                    body.localRotation = Quaternion.Euler(70 + Mathf.Sin(r.wipe * 6) * 60, 0, r.wipe * 200);
                    if (You.Look.Current != "run") You.Look.Play("run", false, true);
                    You.Look.SetRate(1.4f);
                    break;
            }
            r.board.SetPositionAndRotation(boardAt, boardRot);
            You.transform.SetPositionAndRotation(youAt, youRot);
            PalmCam(boardAt + Vector3.up * 0.8f, 168, 12, r.phase == 0 ? 12 : 10);
        }
    }
}
