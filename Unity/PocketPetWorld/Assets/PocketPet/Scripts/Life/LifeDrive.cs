using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Town and car: your first car (a gift in the driveway), getting in and out,
    /// driving with the dashboard, filling up at Pump &amp; Go, parking tickets, a tow
    /// when the tank runs dry, and trading up at Row Motors.
    public partial class Life
    {
        public Town Town { get; private set; }
        public Traffic Traffic { get; private set; }
        public Car MyCar { get; private set; }
        public DriveHud Dash { get; private set; }
        public bool InCar { get; private set; }

        Thing carThing;
        GameObject bow;
        bool reverseGear, filling;
        float reverseHold, darkness, carSaveClock;
        readonly List<Vector2Int> carCells = new List<Vector2Int>();

        void SetUpTown()
        {
            Town = Town.Build(transform);
            // The LED boards over the highways put out an alert while the police are after you.
            PocketPet.Town.AlertText = () => Save.wanted <= 0 ? null : Save.wanted >= 3 ? "POLICE ACTIVITY\nROADBLOCKS AHEAD" : "WANTED VEHICLE\nREPORT SIGHTINGS";
            Car.Solids.Clear();
            foreach (var r in Town.Solids) if (!Town.MedianRects.Contains(r)) Car.Solids.Add(r);   // center barriers: Town.MedianKeep
            Car.Solids.AddRange(Town.CarOnly);
            // Our house, yard, the side neighbors and the trees out front.
            Car.Solids.Add(new Rect(-0.6f, -0.6f, 15.2f, 18.4f));
            Car.Solids.Add(new Rect(-13f, 0.5f, 7f, 7f));
            Car.Solids.Add(new Rect(21f, 0.5f, 7f, 7f));
            foreach (var x in new[] { 1.5f, 11.0f, 20.5f }) Car.Solids.Add(new Rect(x - 0.4f, -8f, 0.8f, 0.8f));
            Launch.Did("town, the rest");
            TrailersOut();
            Traffic = Traffic.Build(transform, Town, 52);
            Launch.Did("traffic");
            Dash = DriveHud.Build(Hud, Town);
            Dash.PinsAbroad = l => AwayPlaces(l).ConvertAll(p => (Flat2(p.At), p.Color, p.Mine));
            Dash.Paddle = by => { if (MyCar != null) MyCar.Shift(by); };
            Dash.Honk += () => { if (MyCar != null) MyCar.Honk(); };
            Dash.GetOut += ExitCar;
            Dash.RadioTap += RadioNext; Dash.RadioHold += RadioDial;
            Rig.Bounds = Town.CamBounds;
            Rig.Cam.farClipPlane = Reach.Far;
            RenderSettings.fogStartDistance = Reach.FogNear; RenderSettings.fogEndDistance = Reach.FogFar;
            Launch.Did("driving screen");
            SpawnMyCar();
            Launch.Did("your car");
            SetUpDealer();
        }

        // ---------- Your car ----------

        /// keepSpot: spawn right where Save says (a new car on the dealer lot, a rebuild in the bay)
        /// instead of sending it home.
        void SpawnMyCar(bool keepSpot = false)
        {
            if (!superOut) PhantomLookOut();
            // Every time you come back to the game, your car is home in the driveway
            // (unless it's parked down in your vault).
            // Parked in a city garage, it's still in its bay.
            if (keepSpot) Save.carBelow = false;
            var garage = Save.carBelow ? null : CarBays.ById(Save.carGarage);
            if (garage == null || !garage.Valid(Save.carBay) || garage is Basement deep && deep.West && Save.abroad != "west") { garage = null; Save.carGarage = 0; }
            if (garage != null && !keepSpot)
            {
                var bay = garage.BaySpot(Save.carBay);
                Save.carX = bay.x; Save.carZ = bay.z; Save.carYaw = garage.BayYaw(Save.carBay); Save.parkedOnStreetAt = -1;
            }
            else if (!Save.carBelow && !Shooting && !keepSpot)
            {
                if (Save.carHome == 1 && Save.villa == 0) Save.carHome = 0;
                var (spot, yaw) = CarHomeSpot(Save.carHome);
                Save.carX = spot.x; Save.carZ = spot.z; Save.carYaw = yaw; Save.parkedOnStreetAt = -1;
            }
            if (Save.carBelow && Vault != null) { Save.carX = Vault.VaultSpot.x; Save.carZ = Vault.VaultSpot.z; Save.carYaw = 0; }
            var spec = Car.Lineup[Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1)];
            MyCar = Car.Spawn(transform, spec, new Vector3(Save.carX, garage != null ? garage.BaySpot(Save.carBay).y : keepSpot ? spawnY : 0, Save.carZ), Save.carYaw);
            MyCar.Fuel = Save.carFuel;
            MyCar.SetUpSound();
            MyCar.Running = false;
            MyCar.Bumped += v => Crash(MyCar, v); MyCar.Nudged += (c, v) => { if (IsPolice(c)) HitPolice(c, MyCar.HitMine); };
            carThing = MyCar.gameObject.AddComponent<Thing>();
            carThing.Id = "car";
            carThing.Title = spec.Full;
            RefreshCarActs();
            PlaceCarThing();
            if (!Save.carClaimed) bow = Bow(MyCar);
            ApplyMods(MyCar);
            MyCar.Spec = MySpec();
            TowMind(MyCar, Save.carGarage, Save.carBay);
        }

        float spawnY;       // SpawnMyCar(true) up on a garage deck: how high

        /// You hit something: the crunch, the knock in your hands and the camera.
        void Crash(Car car, float v)
        {
            if (car.OnlyRubbed) return;       // that has its own sound and rumble
            if (car == MyCar && IsPolice(car.BumpedInto)) HitPolice(car.BumpedInto, car.HitMine);
            Car.Crunch(car.transform.position, v);
            Haptics.Hit(v / 22);
            Rig.Knock(v);
            if (car == MyCar && car.Tow != null && v > 7) Breakaway();
            if (car == MyCar && v > 7 && Abroad.Here != null) Stir(car.transform.position, 12 + v, Mathf.Clamp01(v / 30));
        }

        /// What the road tells your thumbs: rubbing along something, and tires at their limit.
        static void RoadFeel(Car car)
        {
            if (car.Rubbing > 0.05f) Haptics.Rumble(0.25f + car.Rubbing * 0.45f, 14);
            else if (Mathf.Abs(car.Slip) > 10 && Mathf.Abs(car.Speed) > 5) Haptics.Rumble(0.22f, 9);
            else if (car.GripUse > 1 && car.Speed > 10) Haptics.Rumble(0.14f, 7);
        }

        public static void Buzz()
        {
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }

        void RefreshCarActs()
        {
            carThing.Acts.Clear();
            if (!Save.carClaimed)
            {
                carThing.Add(new Act { Name = "Open your gift", Minutes = 4, Anim = "pickup", Loop = false, Line = "A bow? For me?", OnDone = l => l.ClaimCar() });
                return;
            }
            carThing.Add(new Act { Name = "Drive", Minutes = 0.5f, Anim = "idle", Blocked = s => s.repo ? "Repossessed. Pay your bills to get it back" : null, OnDone = l => { if (l.Save.carBelow) l.StartCoroutine(l.LiftUp(true)); else l.EnterCar(); } });
            carThing.Add(new Act
            {
                Name = "Park here every time", Minutes = 0.5f, Anim = "idle",
                Blocked = s => { int at = CarSpotHere(); return at < 0 ? "Only in your driveway or at your villa" : at == s.carHome ? "It already waits here" : null; },
                OnDone = l => { int at = l.CarSpotHere(); if (at < 0) return; l.Save.carHome = at; l.Toast("Your car will wait " + (at == 1 ? "at the Willow villa" : "in your driveway") + " every time you come back."); }
            });
            carThing.Add(new Act { Name = "Switch cars", Minutes = 0, Blocked = s => s.fleet.Count == 0 ? "This is the only car you own" : liftBusy ? "The elevator is moving" : null, OnDone = l => l.OpenCarPicker(false) });
            carThing.Add(new Act { Name = "Honk the horn", Minutes = 1, Anim = "punch", Loop = false, Main = Need.Fun, Gain = 20, OnDone = l => l.MyCar.Honk() });
            carThing.Add(new Act { Name = "Wash the car", Minutes = 40, Anim = "pickup", Main = Need.Fun, Gain = 6, Also = new[] { (Need.Hygiene, -6f) }, Trains = Skill.Mechanic, Xp = 30, Done = "Sparkling clean!" });
            carThing.Add(new Act { Name = "Tinker with the engine", Minutes = 60, Anim = "punch", Also = new[] { (Need.Hygiene, -10f), (Need.Fun, 4f) }, Trains = Skill.Mechanic, Xp = 45, Line = "Let's see what's under here." });
        }

        static (Vector3 at, float yaw) CarHomeSpot(int home) => home == 1 ? (new Vector3(70f, 0, -210.6f), 0f) : (new Vector3(16.6f, 0, -3.5f), 180f);

        /// Which home parking spot the car is sitting in right now (-1 if neither).
        int CarSpotHere()
        {
            if (MyCar == null) return -1;
            var p = MyCar.transform.position;
            for (int h = 0; h < 2; h++)
            {
                if (h == 1 && Save.villa == 0) continue;
                var (at, _) = CarHomeSpot(h);
                if (new Vector2(p.x - at.x, p.z - at.z).magnitude < 7f) return h;
            }
            return -1;
        }

        void PlaceCarThing()
        {
            carThing.Stand = MyCar.DriverDoor;
            carThing.Face = MyCar.transform.eulerAngles.y + 90;
            carThing.Title = MyCar.Spec.Full;
            UnblockCar();
            // Block the car's cells so you walk around it at home.
            var t = MyCar.transform;
            for (float a = -MyCar.Length / 2; a <= MyCar.Length / 2; a += 0.5f)
                for (float b = -MyCar.Width / 2; b <= MyCar.Width / 2; b += 0.5f)
                {
                    var c = HouseGrid.ToCell(t.position + t.forward * a + t.right * b);
                    if (!carCells.Contains(c) && Home.Grid.InBounds(c)) { carCells.Add(c); Home.Grid.Block(c); }
                }
        }

        void UnblockCar()
        {
            foreach (var c in carCells) Home.Grid.Block(c, false);
            carCells.Clear();
        }

        /// A big red ribbon and bow on a gift car.
        static GameObject Bow(Car car)
        {
            var g = new GameObject("Bow").transform;
            g.SetParent(car.transform, false);
            var b = Catalog.LocalBounds(car.transform, car.Body);
            float top = b.max.y;
            var red = Shapes.Mat(Shapes.Hex("#E0303E"), 0.6f);
            Shapes.RoundedBox(g, new Vector3(0, top / 2 + 0.02f, 0), new Vector3(b.size.x + 0.05f, top + 0.04f, 0.18f), red, "Ribbon", false, 0.03f);
            Shapes.RoundedBox(g, new Vector3(0, top + 0.02f, 0), new Vector3(0.18f, 0.03f, Mathf.Min(1.5f, b.size.z * 0.3f)), red, "Ribbon", false, 0.03f);
            var l = Shapes.Pill(g, new Vector3(-0.32f, top + 0.25f, 0), new Vector3(0.36f, 0.5f, 0.2f), red, "Loop");
            l.transform.localRotation = Quaternion.Euler(0, 0, 55);
            var r = Shapes.Pill(g, new Vector3(0.32f, top + 0.25f, 0), new Vector3(0.36f, 0.5f, 0.2f), red, "Loop");
            r.transform.localRotation = Quaternion.Euler(0, 0, -55);
            Shapes.Ball(g, new Vector3(0, top + 0.18f, 0), 0.28f, red, "Knot");
            return g.gameObject;
        }

        public void ClaimCar()
        {
            Save.carClaimed = true;
            if (bow != null) Destroy(bow);
            Sfx("jingle_skill", 0.7f);
            Burst(MyCar.transform.position + Vector3.up * 2, Hud.Gold);
            RefreshCarActs();
            Save.First("car");
            Hud.OpenStory("automobile", "Your first car!", new Vector2(900, 520), out var body);
            var text = Ui.Label("Note", body, "Aunt June finally retired her trusty " + MyCar.Spec.Full + " and left it in your driveway with a big red bow.\n\nTank's about two-thirds full. Main Street, Downtown and Auto Row are waiting.", 26, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 96);
            var go = Hud.Pill(body, "Let's drive", Hud.Mint, Hud.Ink, 28, () => { Hud.CloseModal(); You.Use(carThing, carThing.Get("Drive")); });
            Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(280, 74));
        }

        public void EnterCar()
        {
            if (InCar || MyCar == null || MyCar.Riding != null && TowLocked(MyCar.Riding, 0)) return;
            if (MyCar.Riding != null) { Save.carGarage = 0; MyCar.Riding.LetOff(MyCar); }
            CutArrival(MyCar);
            InCar = true;
            SetSpeed(1);
            You.ResetAll();
            You.gameObject.SetActive(false);
            Home.Watch = null;
            MyCar.Player = true;
            MyCar.Running = true;
            MyCar.Reverse = reverseGear = false;
            Save.parkedOnStreetAt = -1;
            UnblockCar();
            Rig.FollowTarget = null;
            Rig.Walker = MyCar.transform;
            Rig.Mode = CameraRig.View.Chase;
            Rig.CloseChase = MyCar.Spec.Bike;
            Dash.Bike(MyCar.Spec.Bike);
            Mochi.Ride(MyCar.transform, OnMoto ? moto.GetComponent<DirtBike>().Perch : null);   // Mochi hops in the passenger side and rides along
            CrewBoardOnEnter();            // and the crew, on a hit
            Rig.Yaw = 0; Rig.LookPitch = 14;
            Rig.Snap();
            Hud.CloseMenu();
            Hud.SetDriving(true);
            Dash.Show(true);
            RenderSettings.fogStartDistance = Reach.FogNearCar; RenderSettings.fogEndDistance = Reach.FogFarCar;
            if (!MyCar.Spec.Bike) Sfx("car_door", 0.7f);
            if (Save.First("drive")) Toast("Hold GAS to go and BRAKE to stop. Keep holding BRAKE to back up.");
        }

        public void ExitCar()
        {
            if (!InCar) return;
            if (Mathf.Abs(MyCar.Speed) > 1.2f) { Toast("Come to a stop first.", true); return; }
            if (MyCar.OnDeck != null && !MyCar.OnDeck.WheelsOn(MyCar)) { Toast("You're on the ramp. Pull all the way on, or back down.", true); return; }
            if (ValetAtDepartures()) return;
            WindowIn(); ducked = false;
            if (Town != null && Town.HighUp(MyCar.transform.position)) { Toast("No getting out on the overpass. Drive off it first.", true); return; }
            if (CargoTunnel.In(MyCar.transform.position)) { Toast("No getting out in the tunnel. Drive on to the yard first.", true); return; }
            InCar = false;
            MyCar.Player = false;
            MyCar.Running = false;
            MyCar.Throttle = MyCar.Brake = MyCar.Steer = 0;
            MyCar.Reverse = false;
            MyCar.Stop();
            MyCar.SetLights(false);
            var t = MyCar.transform;
            var door = MyCar.DriverDoor;
            if (!Town.Walkable(door)) door = t.position + t.right * 1.25f;
            if (CarBays.At(t.position) != null) door = GarageDoorStep(MyCar.DriverDoor);
            if (boating) door = BoatLanding(); else if (CarBays.At(t.position) == null) door = SafeDoor(door);
            if (MyCar.OnDeck != null) door = StepOffDeck(MyCar.OnDeck);
            Abroad.Feet = t.position.y;
            You.gameObject.SetActive(true);
            // Step out from beside the seat instead of popping up on the sidewalk.
            var outDir = door - t.position; outDir.y = 0; outDir = outDir.sqrMagnitude > 0.01f ? outDir.normalized : t.right;
            You.Place(door - outDir * 0.35f, Quaternion.LookRotation(outDir).eulerAngles.y);
            You.WalkTo(door);
            Mochi.HopDown(door + t.forward * 0.9f);
            if (raidStage == 2 && (raidAt - t.position).magnitude < 40) CrewOut();
            else if ((raidStage == 3 || raidStage == 4) && (raidAt - t.position).magnitude < 60) UnloadCrew();
            Rig.Mode = CameraRig.View.Overview;
            Rig.Yaw = t.eulerAngles.y; Rig.Pitch = 46; Rig.Distance = 13;
            Rig.Focus = door;
            Rig.FollowTarget = You.transform;
            // In a garage: start beside the car and look past it, not over its roof.
            if (CarBays.At(t.position) != null) { ParkingGarage.OnFoot = true; Rig.ShoulderFrom(t.eulerAngles.y + (Vector3.Dot(door - t.position, t.right) < 0 ? 28 : -28)); }
            Rig.Snap();
            Hud.SetDriving(false);
            Dash.Show(false);
            Dash.SetAction(null, null);
            RenderSettings.fogStartDistance = Reach.FogNear; RenderSettings.fogEndDistance = Reach.FogFar;
            if (boating) { EndBoat(); Sfx("ui_close_002", 0.5f); return; }
            if (riding) { EndRide(); Sfx("ui_close_002", 0.5f); return; }
            if (superOut) { AfterExitSuper(); Sfx("car_door", 0.7f); return; }
            if (boosting) { AfterExitBoost(); Sfx("car_door", 0.7f); return; }
            SaveCar();
            PlaceCarThing();
            Sfx("car_door", 0.7f);
            if (testing) { AfterExitCar(); return; }
            if (crewRide) { GetawayOver(); return; }
            if (OwnCar && ParkedInGarage()) return;
            var p = t.position;
            if (Town.OnRoad(p) && !Town.Parked(p) && raidStage == 0)
            {
                Save.parkedOnStreetAt = Now;
                Toast("Parked in the street. Move it within an hour or it's a $40 ticket.", true);
            }
        }

        void SaveCar()
        {
            if (MyCar == null || riding || superOut || boating || renting || boosting || crewRide) return;
            var t = MyCar.transform;
            Save.carX = t.position.x; Save.carZ = t.position.z; Save.carYaw = t.eulerAngles.y;
            Save.carFuel = MyCar.Fuel;
        }

        // ---------- Every frame ----------

        void TownTick()
        {
            RoadsideTick(Time.deltaTime);
            if (InCar) DriveTick();
            else if (Save.parkedOnStreetAt > 0 && Now - Save.parkedOnStreetAt > 60)
            {
                Save.parkedOnStreetAt = -1;
                Save.billsDue += 40;
                Save.tickets++;
                Toast("Parking ticket! $40 was added to your bills.", true);
                Sfx("ui_error_004", 0.6f);
            }
        }

        /// Tests: how it was, with the engine pushing against the brakes.
        public static bool BothPedals;

        void DriveTick()
        {
            if (liftBusy || tucking) { MyCar.Throttle = MyCar.Brake = MyCar.Steer = 0; return; }
            // Out in an F1 car: yours stays parked in the paddock.
            if (GpOn) { MyCar.Throttle = MyCar.Steer = 0; MyCar.Brake = 1; MyCar.Handbrake = MyCar.Nitro = false; MyCar.Running = false; Rig.IgnoreFinger = Dash.Wheel.Finger; You.transform.position = MyCar.transform.position; return; }
            float g = Dash.Gas, b = Dash.Brake;
            if (StripOn) { }
            else if (!reverseGear)
            {
                if (b > 0 && MyCar.Speed < 0.3f) { reverseHold += Time.deltaTime; if (reverseHold > 0.45f) { reverseGear = true; reverseHold = 0; } }
                else reverseHold = 0;
                // Brakes win: with a thumb on both pedals the engine used to push against them. (Drifting wants both.)
                if (b > 0.05f && !MyCar.Park && !BothPedals) { g = 0; Dash.StopNitro(); }
                MyCar.Throttle = g; MyCar.Brake = b;
            }
            else
            {
                if (g > 0 && MyCar.Speed > -0.3f) reverseGear = false;
                MyCar.Throttle = b; MyCar.Brake = g;
            }
            MyCar.Reverse = reverseGear;
            MyCar.Handbrake = Dash.Drift;
            MyCar.NitroCap = Save.nitrous == 2 ? 7f : Save.nitrous == 1 ? 4f : 0;
            if (MyCar.NitroLeft > MyCar.NitroCap) MyCar.NitroLeft = MyCar.NitroCap;
            if (OnMoto) { MyCar.NitroCap = motoOf != null && Motorcycles.Has(motoOf, Motorcycles.Slot.Nitro) > 0 ? 5 : 0; MyCar.NitroLeft = Mathf.Min(MyCar.NitroLeft, MyCar.NitroCap); MyCar.Fuel = 100; }      // a bike's bottle is its own, and it never runs dry
            Dash.ShowNitro(MyCar.NitroCap > 0);
            MyCar.Nitro = Dash.Nitro;
            Dash.NitroFill = MyCar.NitroCap > 0 ? MyCar.NitroLeft / MyCar.NitroCap : 0;
            MyCar.Steer = Dash.ShotGas >= 0 ? Dash.ShotSteer : TipsySteer(Dash.Steer);
            HurtDriving();
            if (StripOn) StripControls(g, b);
            if (crewRide) { MyCar.Throttle = MyCar.Steer = MyCar.Brake = 0; MyCar.Handbrake = MyCar.Nitro = MyCar.Reverse = false; }
            if (NightHeld || raceBot != null || LapHeld || lapBot != null || TougeHeld || tougeBot != null) { MyCar.Throttle = MyCar.Steer = 0; MyCar.Brake = raceBot != null || lapBot != null || tougeBot != null ? 0 : 1; MyCar.Handbrake = MyCar.Nitro = MyCar.Reverse = false; }
            if (SlideOn) SlideControls();
            WashDrive();
            TowDrive();
            MyCar.SetLights(Dash.LightsOn || darkness > 0.5f);
            Rig.IgnoreFinger = Dash.Wheel.Finger;
            Rig.ChaseSpeed = MyCar.Speed;
            RoadFeel(MyCar);
            var p = MyCar.transform.position;
            You.transform.position = p;
            if (Mathf.Abs(MyCar.Speed) > 3) GainXp(Skill.Driving, Time.deltaTime * 0.5f);
            if (MyCar.OpenRoad && !StripOn && Save.First("open road")) Toast(MyCar.Spec.Real ? "Open road! This one tops out at " + Mathf.RoundToInt(MyCar.Spec.TopSpeed * 2.237f) + " mph." : "Open road! Top speed is 25% higher on the highways.");
            Dash.Refresh(MyCar, Town.District(p), p, MyCar.transform.eulerAngles.y);

            var q = new Vector2(p.x, p.z);
            if (filling) { }
            else if (StripOn || SlideOn || NightRacing || LapOn || TougeOn || crewRide) Dash.SetAction(null, null);
            else if (NightAction(out var nightText, out var nightAct)) Dash.SetAction(nightText, nightAct);
            else if (OnMoto) Dash.SetAction(MotoShopAction(out var text, out var act) || FavorAction(out text, out act) || HeistAction(out text, out act) || RaidAction(out text, out act) ? text : null, act);
            else if (RoadsideAction(out var helpText, out var helpAct)) Dash.SetAction(helpText, helpAct);
            else if (TowAction(out var towText, out var towAct)) Dash.SetAction(towText, towAct);
            else if (MyCar.Tow != null) Dash.SetAction(Town.AtPump(q) && Mathf.Abs(MyCar.Speed) < 0.6f && MyCar.Fuel < 99 ? "Fill up  ·  $" + FuelCost() : null, FillUp);      // no garages or races with a trailer on
            else if (Save.garage >= 2 && OnHatch(p) && Mathf.Abs(MyCar.Speed) < 0.6f && superOut) Dash.SetAction("Park the Phantom in the vault", () => StartCoroutine(SuperDown()));
            else if (Save.garage >= 2 && OnHatch(p) && Mathf.Abs(MyCar.Speed) < 0.6f) Dash.SetAction("Elevator down to the vault", () => StartCoroutine(HatchDown()));
            else if (Save.garage >= 2 && Home.GarageInside.Contains(q) && Mathf.Abs(MyCar.Speed) < 0.6f && superOut) Dash.SetAction("Pull onto the lawn hatch to park the Phantom", null);
            else if (Save.garage >= 2 && Home.GarageInside.Contains(q) && Mathf.Abs(MyCar.Speed) < 0.6f) Dash.SetAction("Elevator down to the vault", () => StartCoroutine(LiftDown(true)));
            else if (HomeGarageAction(out var garageText, out var garageAct)) Dash.SetAction(garageText, garageAct);
            else if (!testing && (CarInBay || (MyCar.transform.position - BayAt).magnitude < 16) && Mathf.Abs(MyCar.Speed) < 0.6f) Dash.SetAction("Customize your " + MyCar.Spec.Name, OpenBay);
            else if (Town.AtPump(q) && Mathf.Abs(MyCar.Speed) < 0.6f && MyCar.Fuel < 99) Dash.SetAction("Fill up  ·  $" + FuelCost(), FillUp);
            else if (ParkAction(out var parkText, out var parkAct)) Dash.SetAction(parkText, parkAct);
            else if (StripAction(out var stripText, out var stripAct)) Dash.SetAction(stripText, stripAct);
            else if (SlideAction(out var slideText, out var slideAct)) Dash.SetAction(slideText, slideAct);
            else if (CircuitAction(out var gpText, out var gpAct)) Dash.SetAction(gpText, gpAct);
            else if (LapAction(out var lapText, out var lapAct)) Dash.SetAction(lapText, lapAct);
            else if (TougeAction(out var tougeText, out var tougeAct)) Dash.SetAction(tougeText, tougeAct);
            else if (CabAction(out var cabText, out var cabAct)) Dash.SetAction(cabText, cabAct);
            else if (FavorAction(out var favText, out var favAct)) Dash.SetAction(favText, favAct);
            else if (HeistAction(out var heistText, out var heistAct)) Dash.SetAction(heistText, heistAct);
            else if (RaidAction(out var raidText, out var raidAct)) Dash.SetAction(raidText, raidAct);
            else if (RepairAction(out var fixText, out var fixAct)) Dash.SetAction(fixText, fixAct);
            else if (RideAction(out var rideText, out var rideAct)) Dash.SetAction(rideText, rideAct);
            else Dash.SetAction(null, null);

            if (MyCar.Fuel > 25) lowGasTold = false;
            else if (MyCar.Fuel < 10 && !lowGasTold && !boating && !OnMoto) { lowGasTold = true; Toast("Low on gas. If you run dry, a fuel truck can come to you."); }

            carSaveClock += Time.unscaledDeltaTime;
            if (carSaveClock > 5) { carSaveClock = 0; SaveCar(); }
        }

        bool lowGasTold;
        int FuelCost() => Mathf.Max(1, Mathf.CeilToInt((100 - MyCar.Fuel) * 0.42f));

        void FillUp()
        {
            if (filling) return;
            int cost = FuelCost();
            if (!CanBuy(Save, cost)) { Toast("Not enough money to fill up ($" + cost + ").", true); return; }
            Spend(cost, "Gas");
            StartCoroutine(Fill(cost));
        }

        void Tow()
        {
            if (!CanBuy(Save, TowPrice)) { Toast("A tow costs $" + TowPrice + ". A fuel truck can put it on your bills.", true); return; }
            Spend(TowPrice, "Tow");
            var (at, yaw) = Town.NearestGas(MyCar.transform.position);
            MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            MyCar.Stop();
            MyCar.Fuel = Mathf.Max(MyCar.Fuel, 5);
            Rig.Snap();
            Toast("The tow truck dropped you at the nearest Pump & Go.");
        }

        void GainXp(Skill skill, float xp)
        {
            int i = (int)skill;
            int before = Skills.Level(Save.skills[i]);
            Save.skills[i] += xp;
            int after = Skills.Level(Save.skills[i]);
            if (after > before)
            {
                Toast(Skills.Names[i] + " skill is now level " + after + "!");
                Sfx("jingle_skill", 0.6f);
            }
        }

        int glowsSet = -1; bool glowsOn; float glowsDue;

        void TownLights(float lamps)
        {
            darkness = lamps; float power = dimTown ? 0 : lamps;
            if (Town == null) return;
            bool on = power > 0.3f;
            Town.MainNight(power);
            Traffic.Night = lamps > 0.5f;
            // Every glowing lamp in every city: only when they go on or off, or some were added, and once a second to be sure.
            if (Town.LampGlows.Count != glowsSet || on != glowsOn || Time.unscaledTime >= glowsDue)
            {
                for (int i = Town.LampGlows.Count - 1; i >= 0; i--)
                {
                    var g = Town.LampGlows[i];
                    if (g == null) { Town.LampGlows.RemoveAt(i); continue; }
                    if (g.enabled != on) g.enabled = on;
                }
                glowsSet = Town.LampGlows.Count; glowsOn = on; glowsDue = Time.unscaledTime + 1;
            }
            for (int i = Town.StreetLights.Count - 1; i >= 0; i--)
            {
                var l = Town.StreetLights[i];
                if (l == null) { Town.StreetLights.RemoveAt(i); continue; }
                l.enabled = power > 0.05f; l.intensity = Mathf.Lerp(0, 2.2f, power);
            }
        }

        // ---------- Overpasses and looking up ----------

        IEnumerator OverpassShots(System.Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void PutCar(Vector3 at, float yaw) { at.y = PocketPet.Town.GroundY(at.x, at.z, 99); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); Rig.Snap(); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 15 * 60 + 30;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            var stack = PocketPet.Town.StackCenter;
            // From above and from the ground: the raised I-5 sweeping up over the avenues.
            Cam(new Vector3(470, 8, 150), 200, 30, 120f);
            yield return snap("290-i5-above", 3f);
            Cam(new Vector3(470, 7, 118), 180, 6, 42f);
            yield return snap("291-i5-from-below", 2f);
            // The five-level stack.
            Cam(stack + new Vector3(0, 12, 0), 215, 30, 125f);
            yield return snap("292-stack-above", 3f);
            Cam(stack + new Vector3(0, 13, 0), 140, 10, 80f);
            yield return snap("293-stack-side", 2f);
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            Dash.ShotSteer = 0;
            // On the I-5 deck, high up.
            PutCar(new Vector3(450, 0, Town.RingS - 7), 90);
            Dash.ShotGas = 1;
            yield return snap("294-on-the-i5", 2.0f);
            // On top of the stack (I-20, 28 m up).
            PutCar(new Vector3(stack.x - 40, 0, PocketPet.Town.I20Z - 4), 90);
            yield return snap("295-top-level", 2.0f);
            // On SR 75, the second level, driving into the stack.
            PutCar(new Vector3(PocketPet.Town.SR75X + 4, 0, 222), 0);
            yield return snap("296-into-the-stack", 1.6f);
            Dash.ShotGas = 0;
            MyCar.Stop();
            Rig.LookPitch = -28;
            yield return snap("297-look-up-in-the-stack", 0.4f);
            Rig.LookPitch = 0;
            // Down on the street under all of it.
            PutCar(new Vector3(stack.x - 45, 0, PocketPet.Town.ParkwayZ - 2.2f), 90);
            Dash.ShotGas = 1;
            yield return snap("298-street-under-the-stack", 1.8f);
            Dash.ShotGas = 0;
            MyCar.Stop();
            Save.minute = 21 * 60 + 30;
            Cam(stack + new Vector3(0, 13, 0), 140, 12, 85f);
            yield return snap("299-stack-night", 3f);
            Save.minute = 13 * 60;
            Rig.Pitch = 46;
            yield return HighwayShots(snap);
        }

        IEnumerator HighwayShots(System.Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void PutCar(Vector3 at, float yaw) { at.y = PocketPet.Town.GroundY(at.x, at.z, 99); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); Rig.Snap(); }
            Save.minute = 14 * 60;
            Rig.Bounds = Town.CamBounds;
            // The hills on Loop 1 south and the service road beside them.
            Cam(new Vector3(-40, 0, -385), 20, 26, 85f);
            yield return snap("300-loop-hills", 3f);
            // Flying off a roller on the I-5.
            if (!InCar) { You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); }
            PutCar(new Vector3(200, 0, Town.LoopS + 4), 90);
            MyCar.Launch(32);
            Dash.ShotGas = 1; Dash.ShotSteer = 0;
            yield return snap("301-jump", 1.45f);
            PutCar(new Vector3(-170 + 4, 0, -180), 0);
            MyCar.Launch(30);
            yield return snap("302-big-hill", 3.4f);
            Dash.ShotGas = 0;
            MyCar.Stop();
            // The LED board over Loop 1 and a billboard.
            Cam(new Vector3(-140, 5.6f, -394), 90, 6, 20f);
            yield return snap("303-led-board", 2f);
            Cam(new Vector3(10, 10, -403), 180, 4, 24f);
            yield return snap("304-billboard", 2f);
            Cam(new Vector3(430, 0, Town.ServiceZ), 35, 38, 45f);
            yield return snap("305-service-road", 2.5f);
            Cam(new Vector3(260, 2, 106), 300, 24, 55f);
            yield return snap("306-connector", 2.5f);
            // The edge of the map: wall, trees, far hills.
            Cam(new Vector3(120, 3, -398), 180, 10, 30f);
            yield return snap("307-map-edge", 2.5f);
            Cam(new Vector3(-470, 3, 120), 270, 10, 30f);
            yield return snap("308-map-edge-west", 2.5f);
            // Wanted: the boards flash a police alert.
            Save.wanted = 2;
            Cam(new Vector3(-140, 5.6f, -394), 90, 6, 20f);
            yield return snap("309-led-alert", 0.6f);
            Save.wanted = 0;
        }

        // ---------- Downtown driving check (Mochi inside, no interiors in the streets) ----------

        IEnumerator DowntownShots(System.Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void PutCar(Vector3 at, float yaw) { MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); Rig.Snap(); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 16 * 60 + 20;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            // Heading north up the avenue where the job interiors used to stand.
            PutCar(new Vector3(470 + Town.Lane, 0, 196), 0);
            yield return snap("260-downtown-drive", 3f);
            // Same spot, looking back: the camera used to end up inside the clinic wall here.
            PutCar(new Vector3(410 + Town.Lane, 0, 232), 0);
            yield return snap("261-downtown-avenue", 2.5f);
            // Camera swung toward the buildings: it should slide in front of the wall, not into it.
            PutCar(new Vector3(500, 0, 290 - Town.Lane), 90);
            Rig.Yaw = 80;
            yield return snap("262-camera-by-wall", 0.4f);
            // From above: the streets where the open interiors used to sit.
            Rig.Yaw = 0;
            PutCar(new Vector3(470 + Town.Lane, 0, 196), 0);
            ExitCar();
            Cam(MyCar.transform.position, 200, 34, 12f);
            yield return snap("263-mochi-hops-out", 0.35f);
            yield return snap("264-mochi-out", 1.5f);
            Cam(new Vector3(470, 0, 240), 200, 55, 110f);
            yield return snap("265-downtown-above", 2.5f);
        }

        // ---------- Screenshot tour ----------

        IEnumerator TownShots(System.Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void PutCar(Vector3 at, float yaw) { MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); Rig.Snap(); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60;
            // 18 The gift in the driveway.
            You.Place(new Vector3(18.6f, 0, -6.2f), 300);
            Cam(new Vector3(16.6f, 0, -3.5f), 215, 30, 10f);
            yield return snap("18-car-gift", 3f);
            // 19 The gift opened.
            ClaimCar();
            yield return snap("19-first-car", 1.5f);
            Hud.CloseModal();
            // 20 Town from above.
            Cam(new Vector3(40, 0, -58), 25, 52, 30f);
            yield return snap("20-town", 3f);
            // 21 Driving down Main Street.
            EnterCar();
            PutCar(new Vector3(-28, 0, -62 - Town.Lane), 90);
            Dash.ShotGas = 1; Dash.ShotSteer = 0;
            yield return snap("21-driving", 3.2f);
            // 22 At the pump.
            Dash.ShotGas = 0;
            MyCar.Fuel = 22;
            PutCar(new Vector3(54f, 0, -51.5f), 90);
            yield return snap("22-gas-station", 2.5f);
            // 23 Night drive downtown.
            Save.minute = 21 * 60 + 15;
            PutCar(new Vector3(-20, 0, -112 - Town.Lane), 90);
            Dash.ShotGas = 1;
            yield return snap("23-night-drive", 3.5f);
            Dash.ShotGas = 0;
            Save.minute = 13 * 60;
            // 24 Parked at Row Motors.
            PutCar(new Vector3(121, 0, -45), 180);
            ExitCar();
            Cam(new Vector3(127, 0, -44), 110, 40, 20f);
            yield return snap("24-auto-row", 3f);
            // 25 The crossing at Main and Oak.
            Cam(new Vector3(40, 0, -62), 35, 56, 24f);
            yield return snap("25-crossing", 2.5f);
            // 26 Maple Park.
            Cam(new Vector3(-74, 0, -56), 230, 40, 30f);
            yield return snap("26-park", 2.5f);
            Dash.ShotGas = -1;
        }

        // ---------- Row Motors ----------

        void SetUpDealer()
        {
            for (int i = 0; i < Car.Lineup.Length && i < Town.Showroom.Count; i++)
            {
                int index = i;
                var spec = Car.Lineup[i];
                var spot = Town.Showroom[i];
                var c = Car.Spawn(Town.transform, spec, spot.position, spot.eulerAngles.y);
                var t = c.gameObject.AddComponent<Thing>();
                t.Id = "dealer" + i;
                t.Title = spec.Full + "  ·  $" + spec.Price.ToString("N0");
                t.Stand = c.DriverDoor;
                t.Face = spot.eulerAngles.y + 90;
                Town.Sign(spot.position + spot.forward * (c.Length / 2 + 0.9f) + Vector3.up * 0.55f, spot.eulerAngles.y, "$" + spec.Price.ToString("N0"), "#1B2133", 1.6f, 0.5f);
                t.Add(new Act { Name = "Look it over", Minutes = 6, Anim = "idle", Line = "Ooh, look at this one.", OnDone = l => l.Toast(spec.Full + ": tops out near " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph, " + (ZeroToSixty(spec) < 4.5f ? "very quick" : ZeroToSixty(spec) < 7.5f ? "lively" : "easygoing") + " off the line.") });
                t.Add(new Act
                {
                    Name = "Buy it",
                    Minutes = 15,
                    Anim = "pickup",
                    Loop = false,
                    Blocked = s => s.car == index && s.carClaimed ? "You already drive one" : !CanBuy(s, NetPrice(index)) ? ShortBy(s, NetPrice(index)) : null,
                    OnDone = l => l.BuyCar(index)
                });
            }
        }

        int NetPrice(int index) => Car.Lineup[index].Price - TradeIn();
        int TradeIn() => 0;   // you keep your old car now (it goes to the vault), so no trade-in

        public void BuyCar(int index)
        {
            if (superOut) { Toast("Park the Phantom first.", true); return; }
            int net = NetPrice(index);
            if (!CanBuy(Save, net)) return;
            int trade = TradeIn();
            Spend(net, "Car");
            UnblockCar();
            if (bow != null) Destroy(bow);
            Destroy(MyCar.gameObject);
            KeepOldCar();
            Save.car = index;
            Save.carClaimed = true;
            Save.carFuel = 100;
            Save.carPaint = ""; Save.carGlow = ""; Save.carSpoiler = false; Save.carStage = 0; Save.carParts = new int[PerfParts.Length]; Save.carRim = Save.carCaliper = Save.carTint = 0; Save.kit = new int[10]; Save.kitFinish = 0; Save.nitrous = 0; Save.carLook = new CarLook();
            Save.carX = Town.DealerExit.x; Save.carZ = Town.DealerExit.z; Save.carYaw = Town.DealerExitYaw;
            Save.parkedOnStreetAt = -1;
            SpawnMyCar(true);   // the new car waits on the lot, ready to drive off
            RefreshFleet();
            Sfx("jingle_money", 0.7f);
            Burst(MyCar.transform.position + Vector3.up * 2, Hud.Gold);
            Toast("You bought the " + MyCar.Spec.Full + "!" + (trade > 0 ? " Trade-in gave you $" + trade.ToString("N0") + "." : ""));
        }
    }
}
