using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Pinecrest part 2, the things you do on the mountain: lift tickets and rentals at
    /// Summit Ski Resort, the Summit Express chairlift, skiing or snowboarding three runs
    /// (hold an arrow to steer, hit the gates, launch the Bear Den kickers and rail),
    /// snowmobiles to rent or buy with a timed trail lap, the hike to Bridal Veil Falls and
    /// the Eagle Peak fire lookout, a night at Pine Hollow Campground, and wildlife photos.
    public partial class Life
    {
        public const int SkiDayPrice = 110, LiftPrice = 85, PassPrice = 900, GearPrice = 40, SkisPrice = 650, SnowboardPrice = 550;
        public const int SledRentPrice = 75, SledPrice = 12500, CampPrice = 25, ScenicPrice = 25;

        class SkiRun
        {
            public Mtn.Run run; public int index;
            public float s, lat, latV, v, time, score, airT, airDur, airH, spin, trickQ, railLeft, crashT;
            public bool board, paused, crashed, done, powderSaid;
            public int gatesHit, gatesTotal, tricks, nextGate, nextFeature;
            public string trickName;
            public readonly List<(float s, float lat, Transform a, Transform b)> gates = new List<(float, float, Transform, Transform)>();
            public Transform gear;
            public float steer;
        }

        class Critter
        {
            public string kind, title; public int bit;
            public Transform t; public Transform[] legs; public Thing thing;
            public Rect area; public Vector3 target; public float speed, wait, fleeT, phase;
        }

        SkiRun ski;
        float liftT;
        SteerPad steerPad;
        bool steerL, steerR, shieldTapped, shotHands;   // shotHands: a test tour is pressing the real arrows
        ParticleSystem skiSpray, fallsMist;
        readonly List<Car> sleds = new List<Car>();
        int sledLapCp = -1; float sledLapT;
        readonly List<Critter> critters = new List<Critter>();
        bool campFireLit, hiking;

        static readonly Car.Model[] SledModels =
        {
            new Car.Model { Brand = "Arctic", Name = "Polar Viper", Kit = "built", Price = SledRentPrice, TopSpeed = 24, Accel = 9f, Grip = 1.1f, Paint = "#E2463F", OffRoad = true, Sled = true, Build = Rides.Sled },
            new Car.Model { Brand = "Arctic", Name = "Polar Viper", Kit = "built", Price = SledRentPrice, TopSpeed = 24, Accel = 9f, Grip = 1.1f, Paint = "#2D6CDF", OffRoad = true, Sled = true, Build = Rides.Sled },
            new Car.Model { Brand = "Arctic", Name = "Ridgeback", Kit = "built", Price = SledRentPrice, TopSpeed = 21, Accel = 8f, Grip = 1.2f, Paint = "#3E9E5C", OffRoad = true, Sled = true, Build = Rides.Sled },
            new Car.Model { Brand = "Arctic", Name = "Ridgeback", Kit = "built", Price = SledRentPrice, TopSpeed = 21, Accel = 8f, Grip = 1.2f, Paint = "#F2C230", OffRoad = true, Sled = true, Build = Rides.Sled },
        };

        bool HasLift(LifeSave s) => s.skiPass || s.skiDay == s.day;
        bool HasGear(LifeSave s) => s.ownSkis || s.ownBoard || s.skiGearDay == s.day;
        string Gear(LifeSave s) => s.boardOn ? "Snowboard" : "Ski";

        void SetUpPinecrestSki()
        {
            // Lift tickets at the lodge.
            Spot("skitickets", "Summit Ski Resort  ·  lift tickets", Town.SkiLodgeDoor, 270,
                new Act { Name = "Day ticket + rentals · $" + SkiDayPrice, Minutes = 1, Anim = "pickup", Blocked = s => HasLift(s) && HasGear(s) ? "You're all set for today" : !CanBuy(s, SkiDayPrice) ? "Needs $" + SkiDayPrice : null, OnDone = l => l.BuySkiDay(true) },
                new Act { Name = "Lift ticket only · $" + LiftPrice, Minutes = 1, Anim = "pickup", Blocked = s => HasLift(s) ? "Your ticket's good all day" : !CanBuy(s, LiftPrice) ? "Needs $" + LiftPrice : null, OnDone = l => l.BuySkiDay(false) },
                new Act { Name = "Season pass · $" + PassPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.skiPass ? "You have one" : !CanBuy(s, PassPrice) ? "Needs $" + PassPrice : null, OnDone = l => l.BuyPass() },
                new Act { Name = "Hot cocoa by the fire · $5", Minutes = 5, Cost = 5, Main = Need.Fun, Gain = 140, Also = new[] { (Need.Hunger, 30f) }, Prop = "mug", Line = "Nothing beats this after a run." },
                new Act { Name = "Ski lodge chili · $14", Minutes = 30, Cost = 14, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Fun, 20f) }, Prop = "plate", Line = "Extra cheese, please." });
            Spot("skirentals", "Summit Rentals", Town.SkiRentalDoor, 270,
                new Act { Name = "Rent skis · $" + GearPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.skiGearDay == s.day && !s.boardOn ? "Already rented today" : !CanBuy(s, GearPrice) ? "Needs $" + GearPrice : null, OnDone = l => l.RentGear(false) },
                new Act { Name = "Rent a snowboard · $" + GearPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.skiGearDay == s.day && s.boardOn ? "Already rented today" : !CanBuy(s, GearPrice) ? "Needs $" + GearPrice : null, OnDone = l => l.RentGear(true) },
                new Act { Name = "Buy skis · $" + SkisPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.ownSkis ? "You own a pair" : !CanBuy(s, SkisPrice) ? "Needs $" + SkisPrice : null, OnDone = l => l.BuyGear(false) },
                new Act { Name = "Buy a snowboard · $" + SnowboardPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.ownBoard ? "You own one" : !CanBuy(s, SnowboardPrice) ? "Needs $" + SnowboardPrice : null, OnDone = l => l.BuyGear(true) },
                new Act { Name = "Switch skis / snowboard", Minutes = 1, Anim = "pickup", Blocked = s => !((s.ownSkis && s.ownBoard) || s.skiGearDay == s.day || (s.ownSkis && s.boardOn) || (s.ownBoard && !s.boardOn)) ? "Rent or buy the other one first" : null, OnDone = l => { l.Save.boardOn = !l.Save.boardOn; l.Toast(l.Save.boardOn ? "Snowboard it is." : "Skis it is."); } });
            Spot("skilift", "Summit Express chairlift", Town.LiftLoad, 270,
                new Act { Name = "Ride the chairlift", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (!HasLift(s) ? "Needs a lift ticket from the lodge" : !HasGear(s) ? "Needs skis or a board from Summit Rentals" : null), OnDone = l => l.StartCoroutine(l.LiftRide(false)) },
                new Act { Name = "Scenic ride · $" + ScenicPrice, Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (!CanBuy(s, ScenicPrice) && !HasLift(s) ? "Needs $" + ScenicPrice : null), OnDone = l => { if (!l.HasLift(l.Save)) l.Spend(ScenicPrice, "Summit Express"); l.StartCoroutine(l.LiftRide(true)); } });
            // The summit: pick a run.
            var sum = new GameObject("Summit");
            sum.transform.SetParent(transform, false);
            sum.transform.position = new Vector3(-1693, Mtn.Top, 316);
            var box = sum.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.8f, 0); box.size = new Vector3(1.2f, 3.6f, 6);
            var st = sum.AddComponent<Thing>();
            st.Id = "summit"; st.Title = "Summit  ·  7,412 ft"; st.Stand = Town.SummitStand; st.Face = 90;
            for (int i = 0; i < Mtn.Runs.Count; i++)
            {
                int ri = i;
                var r = Mtn.Runs[i];
                st.Add(new Act { Name = r.Name + " (" + r.Grade.ToLower() + ")", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (!HasGear(s) ? "No skis or board today" : null), OnDone = l => l.StartCoroutine(l.SkiDown(ri)) });
            }
            st.Add(new Act { Name = "Ride the chairlift down", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.StartCoroutine(l.LiftDown()) });

            // Snow spray behind your skis.
            var sp = new GameObject("Ski spray");
            sp.transform.SetParent(transform, false);
            skiSpray = sp.AddComponent<ParticleSystem>();
            skiSpray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = skiSpray.main; m.startLifetime = 0.7f; m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            m.startColor = new Color(1, 1, 1, 0.85f); m.gravityModifier = 0.6f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600;
            var em = skiSpray.emission; em.rateOverTime = 0;
            var shp = skiSpray.shape; shp.shapeType = ParticleSystemShapeType.Cone; shp.angle = 35; shp.radius = 0.2f;
            sp.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            skiSpray.Play();
            // Mist at the foot of the falls.
            if (Town.FallsWater != null)
            {
                var mg = new GameObject("Falls mist");
                mg.transform.SetParent(transform, false);
                mg.transform.position = Town.FallsWater.position - Town.FallsWater.up * 6.5f;
                fallsMist = mg.AddComponent<ParticleSystem>();
                fallsMist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var fm = fallsMist.main; fm.loop = true; fm.startLifetime = 2.6f; fm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); fm.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                fm.startColor = new Color(1, 1, 1, 0.35f); fm.maxParticles = 300; fm.simulationSpace = ParticleSystemSimulationSpace.World;
                var fe = fallsMist.emission; fe.rateOverTime = 40;
                var fs = fallsMist.shape; fs.shapeType = ParticleSystemShapeType.Sphere; fs.radius = 1.6f;
                mg.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
                fallsMist.Play();
            }

            // Snowmobiles at Ridge Run Sleds.
            for (int i = 0; i < SledModels.Length && i < Town.SledSpots.Count; i++)
            {
                var spec = SledModels[i];
                var (at, yaw) = Town.SledSpots[i];
                var car = Car.Spawn(transform, spec, at, yaw, null, 1.2f);
                car.Fuel = 100;
                car.SetUpSound();
                car.Running = false;
                car.Bumped += v => { Sfx("ui_error_004", 0.4f); Buzz(); };
                car.Landed += Landed;
                int index = sleds.Count;
                sleds.Add(car);
                var t = car.gameObject.AddComponent<Thing>();
                t.Id = "sled" + index;
                t.Add(new Act
                {
                    Name = "Ride it",
                    Minutes = 0.5f,
                    Anim = "idle",
                    Blocked = s => InCar ? "Get out of your car first" : !s.sledOwned && s.sledRentDay != s.day && !CanBuy(s, SledRentPrice) ? "Needs $" + SledRentPrice + " for the day" : null,
                    OnDone = l => l.StartSled(index),
                });
                t.Add(new Act { Name = "Buy a snowmobile · $12,500", Minutes = 1, Anim = "pickup", Blocked = s => s.sledOwned ? "You own one" : !CanBuy(s, SledPrice) ? ShortBy(s, SledPrice) : null, OnDone = l => l.BuySled() });
                t.Add(new Act { Name = "Check it out", Minutes = 2, Anim = "idle", Line = "Look at this thing.", OnDone = l => l.Toast(spec.Full + ": tops out near " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph on snow and grips like it's on rails. $" + SledRentPrice + " for the day. Ride the Ridge Run trail for a lap time!") });
                PlaceSledThing(index);
            }

            // The trail.
            Spot("trailhead", "Bridal Veil Falls trailhead", Town.Trailhead + new Vector3(4, 0, 0.6f), 0,
                new Act { Name = "Hike to Bridal Veil Falls", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (s[Need.Energy] < 12 ? "Too tired to hike" : null), OnDone = l => l.StartCoroutine(l.Hike(false)) },
                new Act { Name = "Hike to the Eagle Peak lookout", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (s[Need.Energy] < 20 ? "Too tired for the big hike" : null), OnDone = l => l.StartCoroutine(l.Hike(true)) },
                new Act { Name = "Read the trail map", Minutes = 2, Anim = "idle", Line = "Falls first, then the lookout.", OnDone = l => l.Toast("Bridal Veil Falls is 1.2 miles up the canyon. Keep climbing and the trail tops out at the Eagle Peak fire lookout, with a view of the whole valley.") });

            // Your campsite.
            var camp = new GameObject("Your campsite");
            camp.transform.SetParent(transform, false);
            camp.transform.position = Town.CampSite;
            var cb = camp.AddComponent<BoxCollider>(); cb.center = new Vector3(0, 0.8f, 0); cb.size = new Vector3(5, 1.6f, 5);
            var ct = camp.AddComponent<Thing>();
            ct.Id = "campsite"; ct.Title = "Site 1  ·  Pine Hollow Campground";
            ct.Stand = Town.CampSite + new Vector3(2.6f, 0, -2.6f); ct.Face = 315;
            ct.Seat = Town.CampSite + new Vector3(0, 0.12f, 0); ct.SeatYaw = 0;
            ct.Add(new Act { Name = "Pitch your tent · $" + CampPrice, Minutes = 1, Anim = "pickup", Blocked = s => s.campDay == s.day ? "Your tent's up" : !CanBuy(s, CampPrice) ? "Needs $" + CampPrice : null, OnDone = l => l.PitchTent() });
            ct.Add(new Act { Name = "Light the campfire", Minutes = 1, Anim = "pickup", Blocked = s => s.campDay != s.day ? "Pitch your tent first" : campFireLit ? "It's going" : null, OnDone = l => l.LightFire() });
            ct.Add(new Act { Name = "Roast marshmallows", Minutes = 15, Main = Need.Fun, Gain = 160, Also = new[] { (Need.Hunger, 80f) }, Prop = "plate", Line = "Golden brown, not on fire.", Blocked = s => !campFireLit ? "Light the fire first" : null, OnDone = l => l.Toast(UnityEngine.Random.value < 0.3f ? "Oops, that one caught fire. Still good." : "Perfectly toasted.") });
            ct.Add(new Act { Name = "Stargaze", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked() ?? (s.minute > 5 * 60 && s.minute < 19 * 60 + 30 ? "Wait until it's dark" : null), OnDone = l => l.StartCoroutine(l.Stargaze()) });
            ct.Add(new Act { Name = "Sleep in the tent", Minutes = 480, Main = Need.Energy, Gain = 15, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Listen to those pines...", Done = "Fresh mountain morning!", Blocked = s => s.campDay != s.day && !(s.campDay == s.day - 1 && s.minute < 11 * 60) ? "Pitch your tent first" : null, OnDone = l => { l.Save.campNights++; if (l.Save.First("campnight")) l.Toast("Your first night under the stars. The fresh air did you good."); } });

            SetUpCritters();
        }

        // ---------- Tickets and gear ----------

        void BuySkiDay(bool rentals)
        {
            int price = rentals ? SkiDayPrice : LiftPrice;
            if (!CanBuy(Save, price)) return;
            Spend(price, "Summit Ski Resort");
            Save.skiDay = Save.day;
            if (rentals) { Save.skiGearDay = Save.day; if (!Save.ownBoard && !Save.ownSkis) Save.boardOn = false; }
            Sfx("jingle_money", 0.5f);
            Toast(rentals ? "Lift ticket and rentals for the day! Grab the Summit Express up top. (Swap to a snowboard any time at Summit Rentals.)" : "Lift ticket's good until close. The Summit Express is right out the door.");
        }

        void BuyPass()
        {
            if (Save.skiPass || !CanBuy(Save, PassPrice)) return;
            Spend(PassPrice, "Summit season pass");
            Save.skiPass = true;
            Sfx("jingle_skill", 0.6f);
            Toast("Season pass! Ride the Summit Express free all winter.");
        }

        void RentGear(bool board)
        {
            if (!CanBuy(Save, GearPrice)) return;
            Spend(GearPrice, "Summit Rentals");
            Save.skiGearDay = Save.day; Save.boardOn = board;
            Toast(board ? "Snowboard, boots and a helmet, all yours for the day." : "Skis, boots, poles and a helmet, all yours for the day.");
        }

        void BuyGear(bool board)
        {
            int price = board ? SnowboardPrice : SkisPrice;
            if (!CanBuy(Save, price)) return;
            Spend(price, "Summit Rentals");
            if (board) Save.ownBoard = true; else Save.ownSkis = true;
            Save.boardOn = board;
            Sfx("jingle_skill", 0.6f);
            Toast(board ? "Your own snowboard! No more rentals." : "Your own skis! No more rentals.");
        }

        // ---------- The chairlift ----------

        IEnumerator LiftRide(bool scenic)
        {
            BeginPalmGame();
            var chair = Town.Chair(transform, Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.35f));
            float L = Town.LiftLength, t = 0, speed = L / 14f;
            Hud.Say(scenic ? "Sit back and enjoy the view." : "Bar down. Enjoy the ride!", Hud.Gold, 2.5f);
            Sfx("ui_open_002", 0.4f);
            while (t < L - 4)
            {
                float dt = Time.deltaTime;
                t += speed * dt * Mathf.Clamp01(0.25f + t / 10f) * Mathf.Clamp01(0.3f + (L - t) / 12f);
                var p = Town.LiftCable(t, out var d);
                Town.PlaceChair(chair, p, d);
                var seat = chair.TransformPoint(new Vector3(0, -Town.ChairDrop + 0.08f, 0.1f));
                SitHere(seat, chair.rotation);
                float k = t / L;
                PalmCam(seat + Vector3.up * 0.9f, Mathf.Lerp(235, 120, Mathf.SmoothStep(0, 1, k)), Mathf.Lerp(12, 18, k), Mathf.Lerp(8, 13, k));
                if (k > 0.5f && k - speed * dt / L <= 0.5f) Hud.Say("You can see all of Pinecrest from up here!", Hud.Gold, 2.5f);
                yield return null;
            }
            Destroy(chair.gameObject);
            EndPalmGame(Town.SummitStand, 90);
            Rig.Yaw = 90; Rig.Pitch = 30; Rig.Distance = 16;
            Rig.Snap();
            if (Save.First("summit")) Toast("The summit, 7,412 feet. Green Cub Run winds down gently, blue Timberline runs through the Bear Den terrain park, and the Widowmaker drops the steepest.");
            if (scenic) Toast("Tap the summit sign to ride back down.");
            else SummitMenu();
        }

        void SummitMenu()
        {
            var list = new List<Hud.Choice>();
            for (int i = 0; i < Mtn.Runs.Count; i++)
            {
                int ri = i;
                var r = Mtn.Runs[i];
                float best = Save.skiCourse >= 2 && Save.skiBest != null && ri < Save.skiBest.Length ? Save.skiBest[ri] : 0;
                list.Add(new Hud.Choice
                {
                    Title = Gear(Save) + " " + r.Name,
                    Sub = r.Grade + (ri == 1 ? "  ·  terrain park" : "") + (best > 0 ? "  ·  best " + best.ToString("0.0") + " s" : ""),
                    Enabled = HasGear(Save),
                    Tint = Shapes.Hex(r.Color),
                    Pick = () => { Hud.CloseMenu(); StartCoroutine(SkiDown(ri)); },
                });
            }
            list.Add(new Hud.Choice { Title = "Ride the chairlift down", Sub = "Back to the base", Pick = () => { Hud.CloseMenu(); StartCoroutine(LiftDown()); } });
            Hud.OpenMenu("Summit  ·  7,412 ft", new Vector2(Screen.width / 2f, Screen.height / 2f), list);
        }

        IEnumerator LiftDown()
        {
            BeginPalmGame();
            var chair = Town.Chair(transform, Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.35f));
            float L = Town.LiftLength, arc = Mathf.PI * Town.LiftR;
            float t = L + arc + 2, end = 2 * L + arc - 4, speed = L / 14f;
            while (t < end)
            {
                t += speed * Time.deltaTime;
                var p = Town.LiftCable(t, out var d);
                Town.PlaceChair(chair, p, d);
                var seat = chair.TransformPoint(new Vector3(0, -Town.ChairDrop + 0.08f, 0.1f));
                SitHere(seat, chair.rotation);
                PalmCam(seat + Vector3.up * 0.9f, 250, 16, 11);
                yield return null;
            }
            Destroy(chair.gameObject);
            EndPalmGame(Town.LiftLoad + new Vector3(3, 0, -3), 90);
        }

        // ---------- Skiing ----------

        IEnumerator SkiDown(int ri)
        {
            if (palmBusy && ski != null) yield break;
            BeginPalmGame();
            bool alps = ri >= AlpsRun; var r = alps ? AlpsRunOf(ri - AlpsRun) : Mtn.Runs[ri];
            var k = ski = new SkiRun { run = r, index = ri, s = 4, v = 3, board = Save.boardOn };
            // Gates down the run (not through the park).
            var red = Shapes.Mat(Shapes.Hex("#E2463F"), 0.4f); var blue = Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f);
            int n = 0;
            for (float s = 34; s < r.Total - 30; s += ri == 2 ? 30 : 36, n++)
            {
                if (ri == 1 && s > r.Total * 0.44f && s < r.Total * 0.86f) continue;
                float lat = (n % 2 == 0 ? 1 : -1) * r.Half * (ri == 2 ? 0.42f : 0.36f);
                var c = Mtn.PointAt(r, s, out var d);
                var side = new Vector2(d.y, -d.x);
                Transform Flag(float o, Material mat)
                {
                    var q = c + side * (lat + o);
                    var f = new GameObject("Gate flag").transform; f.SetParent(transform, false);
                    f.position = new Vector3(q.x, SkiGround(k, q.x, q.y), q.y);
                    Shapes.Cylinder(f, new Vector3(0, 0.9f, 0), new Vector3(0.05f, 0.9f, 0.05f), mat, "Pole");
                    var flag = Shapes.Box(f, new Vector3(o > 0 ? -0.3f : 0.3f, 1.45f, 0), new Vector3(0.6f, 0.55f, 0.03f), mat, "Flag");
                    flag.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                    return f;
                }
                var mt = n % 2 == 0 ? red : blue;
                k.gates.Add((s, lat, Flag(-2.3f, mt), Flag(2.3f, mt)));
            }
            k.gatesTotal = k.gates.Count;
            // Your skis or board.
            k.gear = new GameObject(k.board ? "Snowboard" : "Skis").transform; k.gear.SetParent(transform, false);
            if (k.board) Shapes.RoundedBox(k.gear, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.04f, 1.55f), Shapes.Mat(Shapes.Hex("#1C1D22"), 0.6f), "Board", false, 0.12f);
            else foreach (var x in new[] { -0.13f, 0.13f })
                {
                    Shapes.Box(k.gear, new Vector3(x, 0.03f, 0.1f), new Vector3(0.09f, 0.03f, 1.75f), Shapes.Mat(Shapes.Hex("#E2463F"), 0.6f), "Ski");
                    Shapes.Box(k.gear, new Vector3(x, 0.07f, 0.95f), new Vector3(0.09f, 0.03f, 0.2f), Shapes.Mat(Shapes.Hex("#E2463F"), 0.6f), "Ski tip").transform.localRotation = Quaternion.Euler(-25, 0, 0);
                }
            if (k.board) Shapes.Box(k.gear, new Vector3(0, 0.07f, 0), new Vector3(0.26f, 0.05f, 1.3f), Shapes.Mat(Shapes.Hex("#F2C230"), 0.4f), "Topsheet stripe");
            ShowSteer(true);
            Hud.Say("Hold an arrow to carve. Gates give you speed!", Hud.Gold, 3);
            Sfx("ui_open_002", 0.4f);
            while (!k.done) yield return null;
            // Results.
            ShowSteer(false);
            float time = k.time;
            int score = Mathf.Clamp(Mathf.RoundToInt(k.score), 0, 999);
            Save.skiRuns++; Save.skiGates += k.gatesHit; Save.skiTricks += k.tricks;
            // The Widowmaker was reshaped, so times from the old course don't count.
            if (Save.skiBest == null || Save.skiBest.Length < 3 || Save.skiCourse < 2) { Save.skiBest = new float[3]; Save.skiCourse = 2; }
            if (Save.alpsBest == null || Save.alpsBest.Length < 4) { var had = Save.alpsBest; Save.alpsBest = new float[4]; if (had != null) System.Array.Copy(had, Save.alpsBest, had.Length); } var table = alps ? Save.alpsBest : Save.skiBest; int row = alps ? ri - AlpsRun : ri;
            bool best = table[row] <= 0 || time < table[row];
            if (best) table[row] = time;
            Save[Need.Fun] += 25 + score * 0.25f;
            Save[Need.Energy] -= 6;
            Save.skills[(int)Skill.Fitness] += 3 + score * 0.04f;
            string msg = r.Name + ": " + time.ToString("0.0") + " s" + (best ? " (new best!)" : "") + "  ·  gates " + k.gatesHit + "/" + k.gatesTotal + (k.tricks > 0 ? "  ·  tricks " + k.tricks : "") + "  ·  score " + score;
            if (ri == 2 && Save.First("widowmaker")) msg += ". You survived the Widowmaker!";
            Toast(msg);
            if (skiRacing) SkiRaceDone(ri, time, k.gatesHit, k.gatesTotal);
            Sfx(best ? "jingle_skill" : "ui_close_002", 0.5f);
            foreach (var g in k.gates) { Destroy(g.a.gameObject); Destroy(g.b.gameObject); }
            Destroy(k.gear.gameObject);
            var end = Mtn.PointAt(r, r.Total, out var de);
            ski = null;
            EndPalmGame(new Vector3(end.x + (alps ? 0 : 4), 0, end.y), alps ? 0 : 90);
            if (!alps && Save.First("skirun")) Toast("Nice run! Ride the Summit Express again, or swap to a snowboard at Summit Rentals.");
        }

        void SkiTick(float dt)
        {
            var k = ski;
            if (k == null || k.done) return;
            var r = k.run;
            // Your thumbs: hold left or right (or the arrow keys).
            float steer = (steerL ? -1 : 0) + (steerR ? 1 : 0);
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) steer -= 1;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) steer += 1;
            if (Shooting && !shotHands) steer = AutoSteer(k);
            k.steer = Mathf.Clamp(steer, -1, 1);
            if (!k.paused)
            {
                k.time += dt;
                if (k.crashed)
                {
                    k.crashT += dt;
                    k.v = Mathf.MoveTowards(k.v, 0, 10 * dt);
                    if (k.crashT > 1.5f) { k.crashed = false; k.v = 3; Hud.Say("Back up. Keep going!", Hud.Gold, 1.4f); }
                }
                else if (k.railLeft > 0)
                {
                    k.railLeft -= k.v * dt;
                    k.latV = 0;
                }
                else
                {
                    float grade = (Mtn.ProfAt(r, k.s) - Mtn.ProfAt(r, k.s + 3)) / 3f;
                    float a = 9.8f * grade * 0.82f - 0.016f * k.v * k.v - 0.35f - Mathf.Abs(k.steer) * 1.1f;
                    bool powder = Mathf.Abs(k.lat) > r.Half - 1.2f;
                    // Keep gliding through the flat stretches, so a run lasts 20 to 30 seconds.
                    if (k.v < r.Glide * (powder ? 0.6f : 1)) a = Mathf.Max(a, 4);
                    if (k.airT > 0) a = 0;
                    k.v = Mathf.Clamp(k.v + a * dt, 2.6f, r.Cap);
                    k.latV = Mathf.Lerp(k.latV, k.steer * (k.board ? 6f : 6.6f), dt * 5);
                    k.lat += k.latV * dt;
                    float edge = Mathf.Abs(k.lat) - (r.Half - 1.2f);
                    if (edge > 0)
                    {
                        if (k.v > r.Glide * 0.6f) k.v -= k.v * 0.8f * dt;
                        if (!k.powderSaid) { k.powderSaid = true; Hud.Say("Deep powder! Steer back on the groomer.", Hud.Coral, 1.8f); }
                    }
                    k.lat = Mathf.Clamp(k.lat, -(r.Half + 0.6f), r.Half + 0.6f);
                }
                k.s += k.v * dt;
                // Gates.
                while (k.nextGate < k.gates.Count && k.gates[k.nextGate].s <= k.s)
                {
                    var g = k.gates[k.nextGate++];
                    if (Mathf.Abs(k.lat - g.lat) < 2.4f && !k.crashed)
                    {
                        k.gatesHit++; k.score += 6; k.v = Mathf.Min(r.Cap, k.v + 1.2f);
                        Sfx("ui_select_003", 0.35f);
                        Hud.Say("Gate " + k.gatesHit + "/" + k.gatesTotal, Hud.Mint, 0.8f);
                    }
                    else Hud.Say("Missed a gate", Hud.Coral, 0.8f);
                }
                // The park on Timberline: kickers and the rail.
                if (k.index == 1)
                    while (k.nextFeature < Town.ParkFeatures.Count && Town.ParkFeatures[k.nextFeature].s - (Town.ParkFeatures[k.nextFeature].kind == 1 ? 5 : 0) <= k.s)
                    {
                        var f = Town.ParkFeatures[k.nextFeature++];
                        if (k.crashed || k.airT > 0 || k.railLeft > 0) continue;
                        if (Mathf.Abs(k.lat - f.lat) < 2.4f) StartCoroutine(SkiTrick(f.kind, f.lat));
                    }
                // In the air.
                if (k.airT > 0)
                {
                    k.airT += dt;
                    if (k.airT >= k.airDur)
                    {
                        k.airT = 0;
                        if (k.trickQ >= 0.3f)
                        {
                            int pts = Mathf.RoundToInt(10 + k.trickQ * 30);
                            k.score += pts; k.tricks++;
                            Hud.Say(k.trickName + "  ·  +" + pts, k.trickQ > 0.85f ? Hud.Gold : Hud.Mint, 1.6f);
                            Sfx("ui_close_002", 0.6f); Buzz();
                        }
                        else Crash();
                    }
                }
                if (k.s >= r.Total - 2) k.done = true;
            }
            PoseSkier(k, dt);
        }

        float AutoSteer(SkiRun k)
        {
            float want = 0;
            if (k.index == 1 && k.nextFeature < Town.ParkFeatures.Count && Town.ParkFeatures[k.nextFeature].s - k.s < 40) want = Town.ParkFeatures[k.nextFeature].lat;
            else if (k.nextGate < k.gates.Count) want = k.gates[k.nextGate].lat;
            return Mathf.Clamp((want - k.lat) * 0.6f - k.latV * 0.15f, -1, 1);
        }

        void Crash()
        {
            var k = ski;
            if (k == null) return;
            k.crashed = true; k.crashT = 0; k.airT = 0; k.railLeft = 0;
            Hud.Say("Yard sale! Wipeout.", Hud.Coral, 1.6f);
            Buzz(); Sfx("ui_error_004", 0.5f);
        }

        IEnumerator SkiTrick(int kind, float lat)
        {
            var k = ski;
            k.paused = true;
            float zone = kind == 0 ? 0.3f : 0.26f, q = 0;
            string title = kind == 1 ? "Lock onto the rail!" : k.board ? "Spin it!" : "Grab it!";
            if (Shooting) StartCoroutine(ShotTap(0.35f));
            yield return MiniMeter(title, "Tap in the green", kind == 0 ? 3.0f : 3.4f, zone, p => q = MeterScore(p, zone));
            if (ski != k) yield break;
            k.paused = false;
            k.trickQ = q;
            if (kind == 0)
            {
                k.airT = 0.001f;
                k.airDur = Mathf.Clamp(k.v * 0.1f, 1.0f, 1.7f);
                k.airH = 1.6f + k.v * 0.16f;
                k.spin = q > 0.9f ? 720 : q > 0.6f ? 360 : q > 0.3f ? 180 : 0;
                k.trickName = k.board ? (k.spin >= 720 ? "Frontside 720!" : k.spin >= 360 ? "Backside 360" : "Indy grab") : (k.spin >= 720 ? "Cork 720!" : k.spin >= 360 ? "Three-sixty" : "Mute grab");
            }
            else
            {
                if (q < 0.3f) { Crash(); yield break; }
                k.lat = lat; k.railLeft = 10;
                int pts = Mathf.RoundToInt(12 + q * 28);
                k.score += pts; k.tricks++;
                Hud.Say((k.board ? "Boardslide" : "Fifty-fifty") + "  ·  +" + pts, Hud.Mint, 1.6f);
                Sfx("ui_select_003", 0.5f);
            }
        }

        IEnumerator ShotTap(float after)
        {
            yield return Wait(after);
            miniTapped = true;
        }

        static float SkiGround(SkiRun k, float x, float z) => k.index >= AlpsRun ? Abroad.H(x, z) + 0.14f : Mtn.Grid(x, z);

        void PoseSkier(SkiRun k, float dt)
        {
            var r = k.run;
            var c = Mtn.PointAt(r, k.s, out var d);
            var side = new Vector2(d.y, -d.x);
            var q = c + side * k.lat;
            float ground = SkiGround(k, q.x, q.y);
            float y = ground + 0.05f;
            if (k.airT > 0) y += Mathf.Sin(Mathf.Clamp01(k.airT / k.airDur) * Mathf.PI) * k.airH;
            if (k.railLeft > 0) y += 0.8f;
            // Face along the bend, not the short straight piece underfoot, so the turn is smooth.
            var bend = Mtn.PointAt(r, k.s + 4, out _) - Mtn.PointAt(r, k.s - 4, out _);
            float heading = Mathf.Atan2(bend.x, bend.y) * Mathf.Rad2Deg;
            float carve = Mathf.Clamp(k.latV * 5, -40, 40);
            float yaw = heading + carve;
            float spin = k.airT > 0 ? k.spin * Mathf.Clamp01(k.airT / k.airDur) : 0;
            var body = You.Look.Body;
            You.Sitting = true;
            Vector3 at = new Vector3(q.x, y, q.y);
            float gearYaw = yaw + spin;
            if (k.crashed)
            {
                // Tumbling down the hill, gear flying.
                body.localRotation = Quaternion.Euler(70 + Mathf.Sin(k.crashT * 7) * 50, 0, k.crashT * 260);
                if (You.Look.Current != "run") You.Look.Play("run", false, true);
                You.Look.SetRate(1.5f);
                at.y = ground + 0.3f;
                gearYaw += k.crashT * 400;
            }
            else
            {
                if (You.Look.Current != "idle") You.Look.Play("idle");
                float lean = -k.latV * 2.8f;
                if (k.board) body.localRotation = Quaternion.Euler(10, 0, lean * 0.6f);
                else body.localRotation = Quaternion.Euler(16, 0, lean);
                if (k.railLeft > 0) gearYaw = heading + 90;
            }
            You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, (k.board && !k.crashed ? gearYaw + 80 : gearYaw), 0));
            float pitch = k.airT > 0 || k.railLeft > 0 ? 0 : Mathf.Atan2(Mtn.ProfAt(r, k.s) - Mtn.ProfAt(r, k.s + 2), 2) * Mathf.Rad2Deg;
            k.gear.SetPositionAndRotation(new Vector3(q.x, y - 0.02f, q.y), Quaternion.Euler(0, gearYaw, 0) * Quaternion.Euler(pitch, 0, 0));
            if (k.crashed) k.gear.position = at + new Vector3(Mathf.Sin(k.crashT * 3) * 1.5f, 0.2f, 0);
            // Snow spray when you carve hard.
            skiSpray.transform.position = at + Vector3.up * 0.1f;
            skiSpray.transform.rotation = Quaternion.LookRotation(-new Vector3(d.x, 0, d.y) + Vector3.up * 0.6f);
            if (k.airT <= 0 && !k.paused) skiSpray.Emit(Mathf.RoundToInt(Mathf.Abs(k.latV) * 1.5f + (k.crashed ? 4 : 0)));
            // The camera rides behind and above.
            float grade = (Mtn.ProfAt(r, k.s) - Mtn.ProfAt(r, k.s + 6)) / 6f;
            PalmCam(at + Vector3.up * 1.2f, heading, 14 + grade * 26, 8.5f + k.v * 0.12f);
        }

        /// Hold the left or right half of the screen to steer (it also stops taps reaching the world).
        /// The two arrow buttons show where your thumbs go and light up while you hold them.
        void ShowSteer(bool on, bool arrows = true)
        {
            steerL = steerR = false;
            if (!on) { if (steerPad != null) { Destroy(steerPad.gameObject); Hud.ShowCorner(true); } steerPad = null; return; }
            if (steerPad != null) return;
            var shield = Ui.Panel("Steer", Hud.Root, new Color(1, 1, 1, 0.004f));
            shield.sprite = null;
            Ui.Stretch(shield.rectTransform);
            steerPad = shield.gameObject.AddComponent<SteerPad>();
            steerPad.Pressed = () => shieldTapped = true;
            steerPad.Changed = (l, r) => { steerL = l; steerR = r; };
            if (!arrows) return;
            Hud.ShowCorner(false);
            var safe = Hud.SafeArea(shield.rectTransform);
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                var disc = Ui.Panel(left ? "Left" : "Right", safe, SteerPad.Idle, true);
                disc.type = Image.Type.Simple; disc.raycastTarget = false;
                Ui.Shadow(disc, 0.25f, 5);
                Ui.Place(disc.rectTransform, new Vector2(side, 0), new Vector2(0.5f, 0.5f), new Vector2(left ? 150 : -150, 170), new Vector2(190, 190));
                var arrow = Ui.Rect("Arrow", disc.transform).gameObject.AddComponent<Image>();
                arrow.sprite = Icons.Get("play1"); arrow.color = Color.white; arrow.raycastTarget = false;
                Ui.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(left ? -6 : 6, 0), new Vector2(110, 110));
                if (left) arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                if (left) steerPad.Left = disc; else steerPad.Right = disc;
            }
        }

        // ---------- Snowmobiles ----------

        void PlaceSledThing(int i)
        {
            var car = sleds[i];
            var t = car.GetComponent<Thing>();
            t.Stand = car.DriverDoor;
            t.Face = car.transform.eulerAngles.y + 90;
            bool mine = Save.sledOwned && i == 0;
            t.Title = (mine ? "Your " : "") + car.Spec.Full + (Save.sledOwned ? "  ·  ride free" : Save.sledRentDay == Save.day ? "  ·  rented today" : "  ·  $" + SledRentPrice + " a day");
        }

        void StartSled(int i)
        {
            if (InCar || riding) return;
            var car = sleds[i];
            if (Save.sledRentDay != Save.day && !Save.sledOwned)
            {
                Spend(SledRentPrice, "Ridge Run Sleds");
                Save.sledRentDay = Save.day;
                Toast("Rented for the day! Ride any sled on the lot. The orange poles mark the Ridge Run trail: ride through the start arch for a lap time.");
            }
            rentOld = MyCar;
            MyCar = car;
            riding = true;
            car.Fuel = 100;
            EnterCar();
            sledLapCp = -1;
            if (Save.First("sled")) Hud.Say("Hold on tight!", Hud.Gold, 2.5f);
        }

        void BuySled()
        {
            if (Save.sledOwned || !CanBuy(Save, SledPrice)) return;
            PayBusiness(SledPrice, "Arctic snowmobile");
            Save.sledOwned = true;
            Sfx("jingle_skill", 0.7f);
            Toast("You own a snowmobile! It lives at Ridge Run Sleds, and you ride the whole lot free from now on.");
            for (int i = 0; i < sleds.Count; i++) PlaceSledThing(i);
        }

        /// Called from EndRide when you step off one of the sleds.
        void SledEnded(Car car)
        {
            int i = sleds.IndexOf(car);
            if (i >= 0) PlaceSledThing(i);
            sledLapCp = -1;
        }

        void SledTick(float dt)
        {
            // Sleds left out on the trail are back on the lot in the morning.
            if (!riding && Save.minute < 2)
                for (int i = 0; i < sleds.Count; i++)
                {
                    var (home, hy) = Town.SledSpots[i];
                    if ((sleds[i].transform.position - home).sqrMagnitude < 1) continue;
                    sleds[i].transform.SetPositionAndRotation(home, Quaternion.Euler(0, hy, 0));
                    sleds[i].Stop();
                    PlaceSledThing(i);
                }
            if (!riding || MyCar == null || sleds.IndexOf(MyCar) < 0) return;
            var p = MyCar.transform.position;
            var r = Mtn.Sled;
            Vector2 Cp(int i) => Mtn.PointAt(r, i == 0 ? 4 : r.Total * (0.22f + 0.2f * i), out _);
            var me = new Vector2(p.x, p.z);
            if (sledLapCp >= 0) sledLapT += dt;
            if (sledLapCp < 0)
            {
                if ((me - Cp(0)).magnitude < 7 && MyCar.Speed > 3) { sledLapCp = 1; sledLapT = 0; Hud.Say("Lap started! Follow the orange poles.", Hud.Gold, 2); Sfx("ui_select_003", 0.5f); }
            }
            else if (sledLapCp <= 3)
            {
                if ((me - Cp(sledLapCp)).magnitude < 12) { Hud.Say("Checkpoint " + sledLapCp + "/3  ·  " + sledLapT.ToString("0.0") + " s", Hud.Mint, 1.4f); Sfx("ui_select_003", 0.4f); sledLapCp++; }
            }
            else if ((me - Cp(0)).magnitude < 8)
            {
                bool best = Save.sledBestLap <= 0 || sledLapT < Save.sledBestLap;
                if (best) Save.sledBestLap = sledLapT;
                Save[Need.Fun] += 25;
                Hud.Say("Lap: " + sledLapT.ToString("0.0") + " s" + (best ? "  ·  new best!" : "  ·  best " + Save.sledBestLap.ToString("0.0") + " s"), Hud.Gold, 3);
                Sfx(best ? "jingle_skill" : "ui_close_002", 0.5f);
                sledLapCp = -1;
            }
            if (sledLapCp >= 0 && sledLapT > 240) sledLapCp = -1;
        }

        // ---------- The hike ----------

        IEnumerator Hike(bool lookout)
        {
            BeginPalmGame();
            hiking = true;
            ShowSteer(true, false);
            shieldTapped = false;
            var path = Town.HikePath;
            int end = lookout ? Town.LookoutIndex : Town.FallsIndex;
            float dist = 0, speed = 7f;
            int i = 0;
            bool sawFalls = false;
            Hud.Say("Hitting the trail. Tap to skip ahead.", Hud.Gold, 2.5f);
            You.Look.Play("walk");
            while (i < end)
            {
                float dt = Time.deltaTime;
                if (shieldTapped) { shieldTapped = false; i = sawFalls || !lookout ? end : Town.FallsIndex; dist = 0; }
                dist += speed * dt;
                while (i < end && dist > (path[i + 1] - path[i]).magnitude) { dist -= (path[i + 1] - path[i]).magnitude; i++; }
                if (i >= end) break;
                var a = path[i]; var b = path[i + 1];
                var at = Vector3.Lerp(a, b, dist / Mathf.Max(0.01f, (b - a).magnitude));
                at.y = Mtn.Grid(at.x, at.z);
                var dir = b - a; dir.y = 0;
                float yaw = Quaternion.LookRotation(dir.normalized).eulerAngles.y;
                You.Sitting = true;
                You.Look.Body.localRotation = Quaternion.identity;
                You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                if (You.Look.Current != "walk") You.Look.Play("walk");
                You.Look.SetRate(1.7f);
                PalmCam(at + Vector3.up * 1.2f, yaw + 30 * Mathf.Sin(Time.time * 0.3f), 20, 10);
                if (!sawFalls && i >= Town.FallsIndex - 1)
                {
                    sawFalls = true;
                    yield return AtFalls(at, yaw);
                    if (!lookout) break;
                    You.Look.Play("walk");
                }
                yield return null;
            }
            if (!sawFalls) yield return AtFalls(path[Town.FallsIndex], 0);
            if (lookout) yield return AtLookout();
            Save.hikes++;
            Save[Need.Energy] -= lookout ? 18 : 10;
            Save[Need.Fun] += lookout ? 40 : 25;
            Save.skills[(int)Skill.Fitness] += lookout ? 8 : 5;
            ShowSteer(false);
            hiking = false;
            You.Look.SetRate(1);
            EndPalmGame(Town.Trailhead + new Vector3(2, 0, 3), 0);
            Toast(lookout ? "Back at the trailhead. 2.1 miles up and back. Your legs know it." : "Back at the trailhead. What a waterfall.");
        }

        IEnumerator AtFalls(Vector3 at, float yaw)
        {
            You.Look.Play("idle");
            You.Look.SetRate(1);
            var view = Town.FallsView;
            var look = Town.FallsTop - view; look.y = 0;
            float fy = Quaternion.LookRotation(look.normalized).eulerAngles.y;
            You.transform.SetPositionAndRotation(new Vector3(view.x, Mtn.Grid(view.x, view.z), view.z), Quaternion.Euler(0, fy, 0));
            Hud.Say("Bridal Veil Falls!", Hud.Gold, 2.5f);
            Sfx("ui_select_003", 0.5f);
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                PalmCam(Vector3.Lerp(view + Vector3.up * 2, Town.FallsTop - Vector3.up * 6, 0.7f), fy + 20, 24, 30);
                yield return null;
            }
            if (Save.First("falls")) { Toast("Bridal Veil Falls: 50 feet of water spilling off the rocks, frozen into icicles at the edges."); Save[Need.Fun] += 15; }
        }

        IEnumerator AtLookout()
        {
            var top = Town.LookoutTop;
            You.transform.SetPositionAndRotation(top, Quaternion.Euler(0, 45, 0));
            You.Look.Play("idle");
            Save.lookouts++;
            Hud.Say("The Eagle Peak fire lookout.", Hud.Gold, 2.5f);
            bool smoke = Shooting || UnityEngine.Random.value < 0.35f;
            GameObject puff = null;
            if (smoke)
            {
                // A wisp of smoke on a far ridge.
                var at = top + new Vector3(-170, 0, -60); at.y = Mtn.Grid(at.x, at.z);
                puff = new GameObject("Smoke");
                puff.transform.SetParent(transform, false);
                for (int k = 0; k < 6; k++) Shapes.Ball(puff.transform, at + new Vector3(k * 1.5f, 3 + k * 4, k * 0.8f), 5 + k * 2.2f, Shapes.Mat(new Color(0.7f, 0.7f, 0.72f, 0.6f), 0.1f), "Smoke puff");
            }
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                if (shieldTapped) { shieldTapped = false; break; }
                PalmCam(top + Vector3.up * 1.4f, 20 + t * 24, 12, 30 + t * 4);
                yield return null;
            }
            if (Save.First("lookout")) Toast("From up here you can see the whole valley: Pinecrest, Crystal Lake, the ski hill and the pass.");
            if (smoke)
            {
                Hud.Say("Smoke on the far ridge!", Hud.Coral, 2.5f);
                float q = 0;
                if (Shooting) StartCoroutine(ShotTap(0.4f));
                yield return MiniMeter("Call it in", "Line up the fire finder and tap in the green", 2.6f, 0.3f, p => q = MeterScore(p, 0.3f));
                if (q >= 0.4f)
                {
                    Save.smokeCalls++;
                    Save.money += 250;
                    Sfx("jingle_money", 0.6f);
                    Toast("You called in the bearing. The Forest Service caught it early and sends you $250 for the tip.");
                }
                else Toast("You couldn't get a good bearing. Somebody else called it in.");
                if (puff != null) Destroy(puff);
            }
        }

        // ---------- Camping ----------

        void PitchTent()
        {
            if (Save.campDay == Save.day || !CanBuy(Save, CampPrice)) return;
            Spend(CampPrice, "Pine Hollow Campground");
            Save.campDay = Save.day;
            if (Town.CampTent != null) Town.CampTent.SetActive(true);
            Sfx("ui_select_003", 0.5f);
            Toast("Tent's up at site 1. Light the fire, roast some marshmallows, and stay up for the stars.");
        }

        void LightFire()
        {
            campFireLit = true;
            if (Town.CampFire != null) Town.CampFire.SetActive(true);
            Sfx("ui_open_002", 0.4f);
            Save[Need.Fun] += 8;
        }

        IEnumerator Stargaze()
        {
            BeginPalmGame();
            You.Place(Town.CampSite + new Vector3(2, 0, -2), 0);
            You.Look.Play("idle");
            string[] seen = { "the Big Dipper", "Orion's belt", "a shooting star!", "the Milky Way, right across the sky", "Cassiopeia's W" };
            var pick = seen[UnityEngine.Random.Range(0, seen.Length)];
            for (float t = 0; t < 5.5f; t += Time.deltaTime)
            {
                PalmCam(Town.CampSite + Vector3.up * 1.5f, 200 + t * 6, -12 - t * 2, 6);
                yield return null;
            }
            Save[Need.Fun] += 30;
            Save[Need.Social] += 5;
            EndPalmGame(Town.CampSite + new Vector3(2.6f, 0, -2.6f), 315);
            Toast("You lie back by the fire and spot " + pick + " No city lights out here.");
        }

        // ---------- Wildlife ----------

        void SetUpCritters()
        {
            var tan = Shapes.Mat(Shapes.Hex("#9C7350"), 0.2f);
            var fox = Shapes.Mat(Shapes.Hex("#D2692E"), 0.2f);
            var bear = Shapes.Mat(Shapes.Hex("#2A2420"), 0.15f);
            for (int i = 0; i < 3; i++)
                AddCritter("deer", i == 0 ? "Mule deer buck" : "Mule deer", 1, Town.DeerMeadow, tan, i == 0, 1.0f);
            AddCritter("fox", "Red fox", 2, new Rect(Town.FoxDen.x - 22, Town.FoxDen.z - 30, 30, 60), fox, false, 0.5f);
            AddCritter("bear", "Black bear", 4, Town.BearWoods, bear, false, 1.3f);
        }

        void AddCritter(string kind, string title, int bit, Rect area, Material m, bool antlers, float size)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            var c = new Critter { kind = kind, title = title, bit = bit, t = go.transform, area = area, speed = kind == "bear" ? 1.1f : kind == "fox" ? 1.6f : 1.2f };
            var at = new Vector3(UnityEngine.Random.Range(area.xMin, area.xMax), 0, UnityEngine.Random.Range(area.yMin, area.yMax));
            go.transform.position = at;
            c.target = at;
            var light = Shapes.Mat(Shapes.Hex(kind == "fox" ? "#F4EDE4" : "#E8DCC8"), 0.2f);
            var dark = Shapes.Mat(Shapes.Hex("#1C1D22"), 0.2f);
            var b = go.transform;
            float s = size;
            float legH = kind == "deer" ? 0.85f : kind == "fox" ? 0.3f : 0.55f;
            float bodyL = kind == "deer" ? 1.3f : kind == "fox" ? 0.75f : 1.6f, bodyW = kind == "deer" ? 0.45f : kind == "fox" ? 0.28f : 0.85f, bodyH = kind == "deer" ? 0.55f : kind == "fox" ? 0.3f : 0.85f;
            Shapes.Pill(b, new Vector3(0, (legH + bodyH / 2) * s, 0), new Vector3(bodyW, bodyL / 2, bodyH) * s, m, "Body").transform.localRotation = Quaternion.Euler(90, 0, 0);
            var neck = Shapes.Pill(b, new Vector3(0, (legH + bodyH * 0.9f) * s, bodyL * 0.42f * s), new Vector3(bodyW * 0.45f, bodyH * (kind == "deer" ? 0.6f : 0.35f), bodyW * 0.45f) * s, m, "Neck");
            neck.transform.localRotation = Quaternion.Euler(kind == "deer" ? 30 : 60, 0, 0);
            var headAt = new Vector3(0, (legH + bodyH * (kind == "deer" ? 1.5f : 1.05f)) * s, bodyL * (kind == "deer" ? 0.58f : 0.55f) * s);
            Shapes.Pill(b, headAt, new Vector3(bodyW * 0.55f, bodyW * (kind == "fox" ? 0.62f : 0.55f), bodyW * 0.5f) * s, m, "Head").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.Ball(b, headAt + new Vector3(0, -0.02f, bodyW * 0.5f) * s, bodyW * 0.16f * s, dark, "Nose");
            foreach (int k in new[] { -1, 1 })
            {
                Shapes.Ball(b, headAt + new Vector3(k * bodyW * 0.2f, bodyW * 0.08f, bodyW * 0.28f) * s, bodyW * 0.08f * s, dark, "Eye");
                var ear = Shapes.Box(b, headAt + new Vector3(k * bodyW * 0.22f, bodyW * 0.3f, -bodyW * 0.05f) * s, new Vector3(bodyW * (kind == "bear" ? 0.18f : 0.12f), bodyW * (kind == "bear" ? 0.18f : 0.32f), 0.04f) * s, m, "Ear");
                ear.transform.localRotation = Quaternion.Euler(0, 0, k * (kind == "deer" ? 40 : 12));
                if (antlers)
                {
                    var an = Shapes.Box(b, headAt + new Vector3(k * 0.12f, 0.32f, -0.02f) * s, new Vector3(0.04f, 0.42f, 0.04f) * s, light, "Antler");
                    an.transform.localRotation = Quaternion.Euler(-10, 0, k * 25);
                    var tine = Shapes.Box(b, headAt + new Vector3(k * 0.2f, 0.42f, 0.08f) * s, new Vector3(0.035f, 0.22f, 0.035f) * s, light, "Tine");
                    tine.transform.localRotation = Quaternion.Euler(30, 0, k * 10);
                }
            }
            // Tail: the fox's is big and bushy with a white tip.
            if (kind == "fox")
            {
                var tail = Shapes.Pill(b, new Vector3(0, (legH + bodyH * 0.4f) * s, -bodyL * 0.75f * s), new Vector3(0.2f, 0.3f, 0.2f) * s, m, "Tail");
                tail.transform.localRotation = Quaternion.Euler(-65, 0, 0);
                Shapes.Ball(b, new Vector3(0, (legH + bodyH * 0.1f) * s, -bodyL * 1.0f * s), 0.16f * s, light, "Tail tip");
            }
            else Shapes.Ball(b, new Vector3(0, (legH + bodyH * 0.75f) * s, -bodyL * 0.5f * s), bodyW * 0.3f * s, kind == "deer" ? light : m, "Tail");
            c.legs = new Transform[4];
            int li = 0;
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { 1, -1 })
                {
                    var hip = new GameObject("Leg").transform; hip.SetParent(b, false);
                    hip.localPosition = new Vector3(x * bodyW * 0.3f, legH * s, z * bodyL * 0.36f * s);
                    Shapes.Box(hip, new Vector3(0, -legH * s / 2, 0), new Vector3(bodyW * 0.24f, legH, bodyW * 0.24f) * s, m, "Leg");
                    Shapes.Box(hip, new Vector3(0, -legH * s + 0.03f, 0.02f), new Vector3(bodyW * 0.2f, 0.06f, bodyW * 0.25f) * s, dark, "Hoof");
                    c.legs[li++] = hip;
                }
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, (legH + bodyH / 2) * s, 0); box.size = new Vector3(bodyW + 0.6f, legH + bodyH + 0.6f, bodyL + 0.6f) * s;
            go.AddComponent<SandFeet>();
            var t = go.AddComponent<Thing>();
            t.Id = "critter" + critters.Count; t.Title = title;
            t.Add(new Act { Name = "Take a photo", Minutes = 0.5f, Anim = "idle", Prop = "phone", Line = "Hold still...", OnDone = l => l.PhotoOf(c) });
            t.Add(new Act { Name = "Watch quietly", Minutes = 15, Main = Need.Fun, Gain = 90, Anim = "idle", Line = kind == "bear" ? "Not too close..." : "So peaceful." });
            c.thing = t;
            critters.Add(c);
        }

        void PhotoOf(Critter c)
        {
            Sfx("ui_select_003", 0.6f);
            Burst(You.Head, Color.white);
            bool first = (Save.wildPhotos & c.bit) == 0;
            Save.wildPhotos |= c.bit;
            Save.wildPhotoCount++;
            Save[Need.Fun] += first ? 20 : 6;
            Save.skills[(int)Skill.Creativity] += 1.5f;
            if (first) Toast("Great shot of the " + c.title.ToLower() + "! " + (c.kind == "bear" ? "From a safe distance, of course." : c.kind == "fox" ? "Foxes almost never sit still for a photo." : "It looked right at the camera."));
            else Hud.Say("Snap!", Hud.Gold, 1);
            if (Save.wildPhotos == 7 && !Save.photoSetPaid)
            {
                Save.photoSetPaid = true;
                Save.money += 600;
                Sfx("jingle_money", 0.6f);
                Toast("Deer, fox and bear! The Pinecrest Gazette buys your wildlife set for its winter issue: +$600.");
            }
        }

        void CritterTick(float dt)
        {
            var me = You.transform.position;
            bool near = (Rig.Focus - new Vector3(-1300, 0, -60)).sqrMagnitude < 500 * 500;
            bool night = Save.minute < 6 * 60 || Save.minute > 20 * 60;
            foreach (var c in critters)
            {
                var p = c.t.position;
                c.t.gameObject.SetActive(near);
                if (!near) continue;
                var toMe = me - p; toMe.y = 0;
                float d = toMe.magnitude;
                float scare = c.kind == "deer" ? 6 : c.kind == "fox" ? 5 : 4.5f;
                if (d < scare && !palmBusy && !InCar) { c.fleeT = 2.5f; c.target = p - toMe.normalized * 14; if (c.kind == "bear" && Save.First("bearclose")) Toast("That's close enough to a bear. Back away slowly!"); }
                // A bear at night wanders over to sniff round the campground.
                var area = c.area;
                if (c.kind == "bear" && night && Save.campDay == Save.day) area = Town.Campground;
                float speed = c.fleeT > 0 ? c.speed * 4.5f : c.speed;
                c.fleeT -= dt;
                if (c.wait > 0) { c.wait -= dt; speed = 0; }
                else
                {
                    var to = c.target - p; to.y = 0;
                    if (to.magnitude < 0.6f)
                    {
                        c.wait = UnityEngine.Random.Range(2f, 7f);
                        c.target = new Vector3(UnityEngine.Random.Range(area.xMin, area.xMax), 0, UnityEngine.Random.Range(area.yMin, area.yMax));
                        speed = 0;
                    }
                    else
                    {
                        var step = to.normalized * Mathf.Min(speed * dt, to.magnitude);
                        p += step;
                        p.x = Mathf.Clamp(p.x, Mtn.Valley.xMin - 40, Mtn.Valley.xMax);
                        p.z = Mathf.Clamp(p.z, Mtn.Valley.yMin, Mtn.Valley.yMax);
                        c.t.SetPositionAndRotation(new Vector3(p.x, 0, p.z), Quaternion.Slerp(c.t.rotation, Quaternion.LookRotation(to.normalized), dt * 4));
                    }
                }
                // Legs swing as it walks; grazing heads dip.
                c.phase += speed * dt * 4.5f;
                for (int i = 0; i < c.legs.Length; i++)
                    c.legs[i].localRotation = Quaternion.Euler(speed > 0 ? Mathf.Sin(c.phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 28 : 0, 0, 0);
                // You take the photo from a few metres off.
                var stand = c.t.position + (d > 0.1f ? toMe.normalized : -c.t.forward) * 7f;
                c.thing.Stand = new Vector3(stand.x, 0, stand.z);
                c.thing.Face = Quaternion.LookRotation(-(d > 0.1f ? toMe.normalized : -c.t.forward)).eulerAngles.y;
            }
        }

        // ---------- Every frame ----------

        void PinecrestSkiTick(float dt)
        {
            // The chairs go round whenever anyone could see them.
            if (Rig.Focus.x < -1250 && Town.LiftChairs.Count > 0)
            {
                liftT += 2.6f * dt;
                float loop = Town.LiftLoop;
                int n = Town.LiftChairs.Count;
                for (int i = 0; i < n; i++)
                {
                    var p = Town.LiftCable(liftT + i * loop / n, out var d);
                    Town.PlaceChair(Town.LiftChairs[i], p, d);
                }
            }
            if (ski != null && ski.index < AlpsRun) SkiTick(dt);
            SledTick(dt);
            CritterTick(dt);
            // Your tent stays up through the next morning; the fire dies out when you leave.
            if (Town.CampTent != null)
            {
                bool up = Save.campDay == Save.day || (Save.campDay == Save.day - 1 && Save.minute < 11 * 60);
                if (Town.CampTent.activeSelf != up) Town.CampTent.SetActive(up);
                if (campFireLit && (!up || (You.transform.position - Town.CampFireAt).sqrMagnitude > 160 * 160)) { campFireLit = false; Town.CampFire.SetActive(false); }
            }
            var me = You.transform.position;
            if (!palmBusy && !InCar && me.x < -1440 && me.z > 200 && me.z < 400 && me.x > -1505 && Save.First("skibase"))
                Toast("Summit Ski Resort! Lift tickets and food in the lodge, skis and boards at Summit Rentals, and the Summit Express goes to the top.");
            if (!palmBusy && !InCar && (me - Town.Trailhead).sqrMagnitude < 15 * 15 && Save.First("trailhead"))
                Toast("The Bridal Veil Falls trailhead. Tap the kiosk to hike up to the falls or all the way to the fire lookout.");
            if (!palmBusy && !InCar && Town.Campground.Contains(new Vector2(me.x, me.z)) && Save.First("campground"))
                Toast("Pine Hollow Campground. Site 1 is open: pitch a tent for $25 and stay the night.");
        }
    }

    /// The whole screen as two steering buttons: a thumb on the left half steers left, on the
    /// right half steers right. Slide across the middle to switch without lifting.
    public class SteerPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        public static readonly Color Idle = new Color(0.07f, 0.085f, 0.14f, 0.55f);
        public Image Left, Right;
        public Action Pressed;
        public Action<bool, bool> Changed;
        readonly Dictionary<int, bool> thumbs = new Dictionary<int, bool>();   // finger -> on the left half?

        public void OnPointerDown(PointerEventData e) { Set(e); Pressed?.Invoke(); }
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnDrag(PointerEventData e) { if (thumbs.ContainsKey(e.pointerId)) Set(e); }
        public void OnPointerUp(PointerEventData e) { thumbs.Remove(e.pointerId); Tell(); }
        void OnApplicationFocus(bool focus) { if (!focus) { thumbs.Clear(); Tell(); } }

        void Set(PointerEventData e) { thumbs[e.pointerId] = e.position.x < Screen.width * 0.5f; Tell(); }

        void Tell()
        {
            bool l = false, r = false;
            foreach (bool left in thumbs.Values) if (left) l = true; else r = true;
            Changed?.Invoke(l, r);
            Show(Left, l); Show(Right, r);
        }

        static void Show(Image disc, bool on)
        {
            if (disc == null) return;
            disc.color = on ? Hud.Mint : Idle;
            disc.rectTransform.localScale = Vector3.one * (on ? 1.1f : 1);
        }
    }
}
