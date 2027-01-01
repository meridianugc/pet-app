using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Flying your own Skylark. Climb in at Eastgate Field, push the throttle up, pull up when the speed turns
    /// green, and go anywhere: over the city, between the towers, under the bridges, into the mountains. Land
    /// back at the field, on open grass or on a highway (the police don't love that), get out and walk around.
    /// Hit something and she's wrecked: you wake up at the clinic and the plane's in the shop till tomorrow.
    /// Four airfields to land at (LifeAirfields), and paid flights with people aboard (LifeFlyJobs).
    /// FlightModel does the flying, AirMap knows what's solid, Skylark moves the parts, LifeFlyingHud the screen.
    public partial class Life
    {
        public bool InPlane { get; private set; }
        /// In the air, not just taxiing about.
        bool PlaneUp => InPlane && flyer != null && !flyer.OnGround;
        FlightModel flyer; Skylark flySky; AirMap flyAir;
        bool flyCockpit, flyLeft, flyCrashed; float flyCrashAt, flyDeck, flySince, flyShake, flyWorst, flyBlocked, flyToldEdge, flyLook, flyLookUp, flyLooked, flyPainted, flyAloft, flyCar;
        int flyBounces, flyLookFinger = -99; bool flyOnField, flyPaved;
        Vector3 flyCam, flyHome; float flyCamYaw, flyRoll, flyGround, flyLast = 9;
        float flyFar, flyFog0, flyFog1, flyNear, flyFov; bool flyPine;
        AudioSource flyEngine, flyEngine2, flyWind, flySkid, flyIdle; float flyRpm = 700;
        /// Your plane is standing somewhere other than its own spot.
        bool planeOut; int planeOutDay; Vector3 planeAt; float planeAtYaw;
        Rect? planeSolid;
        /// Test tours fly with this instead of a thumb.
        Func<Vector2> flyStick;
        const float FlyView = 2700;

        // ---------- Climbing in ----------

        string FlyBlock(LifeSave s) => !OwnField ? "Not your plane" : fieldFlying ? "You're flying" : s.planeBackDay > s.day ? "She's in the shop until tomorrow" : null;

        /// The spot beside your plane that you climb in from, wherever it stands.
        void PlaneSpot(Vector3 at, float yaw)
        {
            if (fieldPlaneThing != null) Destroy(fieldPlaneThing.gameObject);
            var turn = Quaternion.Euler(0, yaw, 0); var stand = at + turn * Vector3.left * 2.6f + turn * Vector3.forward * 0.6f;
            fieldPlaneThing = MtnSpot("fieldplane", "Your Skylark", stand, yaw + 90, V3(2.4f, 2.4f, 2.4f));
            fieldPlaneThing.Add(new Act { Name = "Fly", Minutes = 0, Blocked = FlyBlock, OnDone = l => { if (l.planeOut) l.BoardPlane(); else l.FlyDial(); } });
            fieldPlaneThing.Add(new Act { Name = "Fill the tank", Minutes = 10, Anim = "pickup", Line = "Hundred low lead, right to the top.", Blocked = PumpBlock, OnDone = l => l.FillPlane() });
            fieldPlaneThing.Add(new Act { Name = "Look her over", Minutes = 30, Anim = "pickup", Trains = Skill.Mechanic, Xp = 30, Line = "Oil, tires, control surfaces.", Blocked = s => !OwnField ? "Not your plane" : null, Done = "Ready to fly." });
        }

        void PlaneSolid(bool on)
        {
            if (planeSolid is Rect was) { Town.Solids.Remove(was); while (Car.Solids.Remove(was)) { } fieldSolids.Remove(was); planeSolid = null; }
            if (!on || fieldPlane == null) return;
            var p = fieldPlane.position; if (p.y > 1.5f) return;
            bool along = Mathf.Abs(Mathf.Sin(fieldPlane.eulerAngles.y * Mathf.Deg2Rad)) > 0.7f; bool big = fieldPlane.TryGetComponent<Skylark>(out var sky) && sky.Big; float len = big ? 19.6f : 4, wide = big ? 1.9f : 1.2f; var half = along ? new Vector2(len, wide) : new Vector2(wide, len);
            var r = new Rect(p.x - half.x, p.z - half.y, half.x * 2, half.y * 2); planeSolid = r; FieldSolid(r);
        }

        public void BoardPlane() => Board(false);

        /// lent: the black jet, which isn't yours and doesn't care what state your own plane is in.
        void Board(bool lent)
        {
            if (InPlane || fieldFlying || fieldPlane == null || Town == null || !lent && FlyBlock(Save) != null) return;
            if (!lent) TwinGone(); Hud.Dial?.Close(); Hud.CloseModal();
            if (bizIn != null) LeaveBiz();
            if (InCar) ExitCar();
            fieldFlying = true;
            if (fieldTraffic != null) { StopCoroutine(fieldTraffic); fieldTraffic = null; }
            DropMover();
            You.ResetAll(); You.gameObject.SetActive(false);
            if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(false);
            PlaneSolid(false); fieldPlane.SetParent(transform, true);
            flySky = fieldPlane.GetComponent<Skylark>(); flySky.enabled = true;
            var at = fieldPlane.position; float yaw = fieldPlane.eulerAngles.y;
            at.y = PocketPet.Town.GroundY(at.x, at.z, at.y + 0.5f);
            flyer = flySky.Big ? FlightModel.For(flySky.Air.S) : flySky.Dark ? FlightModel.Dark() : flySky.Twin ? FlightModel.Twin() : new FlightModel(); flyer.Park(at, yaw); flyFuel = flySky.Big || flySky.Dark || flySky.Twin ? 1 : Save.planeFuel; flyLast = 9; flyGo = 0;
            flyHome = at; flyAir = new AirMap(at); StartCoroutine(flyAir.Start(Town.Roofs));
            InPlane = true; flyAuto = false; landTo = null; woundTurn = 0; wound = default; birdAt = -1; Trouble = null; airRough = 0; later.Clear(); flyCrashed = false; flyCockpit = false; flyLeft = false; flySince = flyAloft = 0; flyWorst = 0; flyBounces = 0; onWater = false; flyBlocked = 0; flyShake = 0; flyLook = flyLookUp = 0; flyOnField = true;
            flyBail = false; flyHurt = 0; heliWait = 0; underKey = 0; flyWas = at; FlyViewOn(at, yaw);
            flySky.SetMap(TownPicture());
            FlySounds(true);
            BuildFlyHud(); PapiLights(false); if (lent) return;
            if (flySky.Big) return; PlayClip(CarSound.Clip("propstart"), 0.8f);
            Hud.Say("Push the throttle up. Pull up when the speed turns green.", Hud.Mint, 4.5f);
        }

        /// The camera and the land for being up in the air, in your own plane or beside your partner.
        void FlyViewOn(Vector3 at, float yaw)
        {
            flyFar = Rig.Cam.farClipPlane; flyFog0 = RenderSettings.fogStartDistance; flyFog1 = RenderSettings.fogEndDistance; flyNear = Rig.Cam.nearClipPlane; flyFov = Rig.Cam.fieldOfView; flyPine = pineViewLock;
            pineViewLock = true; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            flyCamYaw = yaw; flyRoll = 0; flyCam = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 4.2f, -13);
            Beyond.Show(Town, true); HideRooms(true); ShapeShelf.FarView(true);
        }

        float flyRoom, flyRoomAt = -9; AirMap flyKnown; public static bool FourSlices;

        /// Flying: how far off the nearest roof, wall or hill is, looked at five times a second. 0 on the ground.
        float FlyRoom()
        {
            if (InPlane && flyAir != null && flyAir.Ready) flyKnown = flyAir; if (!InPlane || flyAir == null || flyAir != flyKnown || FourSlices) return flyRoom = 0; if (Time.time - flyRoomAt < 0.2f && Time.time >= flyRoomAt) return flyRoom;
            flyRoomAt = Time.time; var p = Rig.Cam.transform.position; float least = 200;
            for (int r = 0; r <= 90 && least > 36; r += 15) for (int a = 0, n = r == 0 ? 1 : 8 + r / 8; a < n; a++)
            {
                float t = a * Mathf.PI * 2 / n, x = p.x + Mathf.Cos(t) * r, z = p.z + Mathf.Sin(t) * r, under = p.y - Mathf.Max(flyAir.Top(x, z), FlyFloor(new Vector3(x, p.y, z)));
                least = Mathf.Min(least, under > 0 ? Mathf.Sqrt(r * r + under * under) : r);
            }
            return flyRoom = least;
        }

        void FlyViewOff()
        {
            TalkClearUp(); talkClear = false; Beyond.Show(Town, false); HideRooms(false); ShapeShelf.FarView(false); Sky.Dip = 0;
            Rig.Cam.farClipPlane = flyFar; RenderSettings.fogStartDistance = flyFog0; RenderSettings.fogEndDistance = flyFog1; Rig.Cam.nearClipPlane = flyNear; Rig.Cam.fieldOfView = flyFov; pineViewLock = flyPine; pineView = true;
        }

        /// Back on your feet beside it, or (after a crash) wherever you wake up.
        void LeavePlane(bool wreck = false)
        {
            if (!InPlane || muleOn) return; if (suitOn) { LeaveSuit(); return; } if (jetOut) { JetOver(); return; } if (onWater && !wreck && Floats && flyer != null && flyer.OnGround && !Shooting) { Toast("You're on the water. Taxi up the beach or fly to a runway to get out.", true); return; } if (skyJump) { CargoOver(); return; } crewSeat = trip != null && trip.Crew && inCabin != null ? inCabin.Seat : null; crewYaw = inCabin != null ? inCabin.Yaw : 0; if (inCabin != null) BackToControls(); if (aloft != null) EndCruise(); flyAuto = false; landTo = null; woundTurn = 0;
            InPlane = false; flyCrashed = false; bool dark = PlaneDark, big = PlaneBig, twin = PlaneTwin || dark || big; EndJob(wreck); HurtOver(wreck); flySky?.Beam(false);
            if (!twin) Save.planeFuel = wreck ? 1 : flyFuel;
            HideFlyHud(); PapiLights(false); FlyViewOff(); FlySounds(false);
            flyAir?.Close(); flyAir = null;
            fieldRoot.transform.position = Vector3.zero;
            fieldFlying = false; fieldNextTraffic = Time.time + 25;
            You.gameObject.SetActive(true);
            if (flySky != null)
            {
                flySky.Close(false); flySky.Rpm = 0; flySky.Throttle = 0; flySky.FlapDegrees = 0; flySky.RollSpeed = 0; flySky.Aileron = flySky.Elevator = flySky.Rudder = flySky.NoseTurn = 0;
                StartCoroutine(PropStops(flySky));
            }
            if (flight != null && !wreck) { FlightDone(); flyer = null; if (!Shooting) Save.Write(); return; }
            if (wreck) { planeOut = lentOut = false; keptPlane = null; if (dark) JetHome(); if (fieldPlane != null) Destroy(fieldPlane.gameObject); fieldPlane = null; ApplyField(); flyer = null; return; }
            fieldPlane.SetParent(fieldRoot.transform, true);
            var p = flyer.Pos; float yaw = flyer.Yaw;
            // Rolled up near its own spot: she's home. Anywhere else on the field the crew tows her back once you're gone.
            planeOut = !twin && !(Flat(p - fieldPark).magnitude < 14); planeOutDay = Save.day;
            if (!planeOut && !twin) { p = fieldPark; yaw = fieldParkYaw; }
            fieldPlane.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); planeAt = p; planeAtYaw = yaw;
            PlaneSolid(true); if (twin) LeaveTwin(); else PlaneSpot(p, yaw);
            var beside = p + Quaternion.Euler(0, yaw, 0) * (big ? new Vector3(-4.4f, 0, 14.2f) : dark ? new Vector3(-4.6f, 0, 4.2f) : twin ? new Vector3(-2.6f, 0, -3.6f) : Vector3.left * 2.8f); beside.y = PocketPet.Town.GroundY(beside.x, beside.z, p.y + 0.5f);
            You.Place(beside, yaw + 90); if (dark) { JetHome(); Toast("Walk away from her. The crew comes for the Nightjar before anybody asks what she is."); }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw + 90; Rig.Pitch = 30; Rig.Distance = 16; Rig.Snap();
            flyer = null;
            if (!Shooting) Save.Write();
        }

        AirCabin.Spot crewSeat; float crewYaw;
        IEnumerator PropStops(Skylark s)
        {
            float r = 520; while (s != null && r > 0 && !InPlane) { r -= Time.deltaTime * 260; s.Rpm = Mathf.Max(r, 0); yield return null; }
            if (s != null && !InPlane && !fieldFlying) s.enabled = false;
        }

        /// Called with the rest of the field: a plane left out goes home.
        void PlaneHomeTick()
        {
            SockTick(); if (twinLeft != null) { if (!fieldFlying && Flat(MePos - twinLeft.position).sqrMagnitude > 90 * 90) TwinGone(); return; }
            if (fieldPlane != null && !fieldFlying && fieldPlane.gameObject.activeSelf != Save.planeBackDay <= Save.day) { bool here = Save.planeBackDay <= Save.day; fieldPlane.gameObject.SetActive(here); PlaneSolid(here); }
            if (OwnField && !fieldFlying && fieldPlane != null && Flat(MePos - fieldPlane.position).sqrMagnitude < 60 * 60) { Beyond.Prepare(Town); PlaneReady(); }
            else if (!InPlane && !SuitNear && !flyRide && !InCabin && readyFor == null && cargoPhase == CargoStage.Ground && (fieldPlane == null || Flat(MePos - fieldPlane.position).sqrMagnitude > 130 * 130)) Beyond.Drop(Town);
            if (!planeOut || fieldFlying || fieldPlane == null) return;
            float away = Flat(MePos - fieldPlane.position).magnitude;
            bool atField = Town.FieldArea.Contains(new Vector2(planeAt.x, planeAt.z));
            if (atField ? away < 90 : away < 250 || Save.day == planeOutDay) return;
            planeOut = false; if (!atField) Save.planeFuel = 1; ApplyField();
            if (!atField) Notify("planehome" + Save.day, "Hank", "Found the Skylark where you left her and flew her home. Tank's full.", null, null, 5);
        }

        /// Walking up to her: what climbing in needs is made now, one thing at a time.
        void PlaneReady()
        {
            if (townPicture == null) { if (townPixels == null) DrawTownPicture(); else if (townPixels.IsCompleted) TownPicture(); return; }
            MakeFlyHud();
        }

        // ---------- Every frame ----------

        void FlyTick()
        {
            PlanesTick(); TradeTick(); MapleTick(); WorksTick(); VeilTick(); LaterTick(); OddCall(Time.deltaTime); ShowTick(Time.deltaTime); if (!InPlane) { if (trip != null && inCabin != null && inCabin.St == trip.St) TripSeatTick(Mathf.Min(Time.deltaTime, 0.12f)); return; } if (muleOn) { MuleTick(); return; } if (suitOn) { SuitTick(); return; }
            if (skyJump) { float q = Mathf.Min(Time.deltaTime, 0.12f); RenderSettings.fogStartDistance = 420; RenderSettings.fogEndDistance = FlyView - 150; Rig.Cam.farClipPlane = FlyView; if (q > 0) { SkyTick(q); ChuteTick(q); } return; }
            if (fieldPlane == null || flyer == null) { LeavePlane(true); return; }
            float dt = Mathf.Min(Time.deltaTime, 0.12f);
            if (dt <= 0) return;
            flySince += dt;
            RenderSettings.fogStartDistance = 420; RenderSettings.fogEndDistance = FlyView - 150; Rig.Cam.farClipPlane = FlyView; FlyMurk();
            if (oddFog > 0) { RenderSettings.fogStartDistance = 20; RenderSettings.fogEndDistance = oddFog; }
            if (jetRide) return;                 // the lift has her
            if (jetOut) { JetFlight(dt); return; }
            if (flyCrashed) { CrashCamera(dt); return; }
            if (flyBail) { ChuteTick(dt); return; }
            if (aloft != null) { CruiseTick(dt); return; }
            var f = flyer; if (veilHold) { fieldPlane.SetPositionAndRotation(f.Pos, Quaternion.Euler(-f.Pitch, f.Yaw, -f.Bank)); flyAir.Follow(f.Pos, f.Velocity); if (inCabin != null) AboardTick(); else FlyCamera(dt); FlyHudTick(dt); FlyAbroadTick(); if (trip != null) TripHudTick(dt); return; }
            var stick = flyAuto ? AutoStick(dt) : flyStick != null ? flyStick() : Hud.Busy || inCabin != null ? Vector2.zero : Hud.Stick.Value; if (!f.OnGround) stick.x = Mathf.Clamp(stick.x + woundTurn * (0.3f + f.Power), -1, 1);
            if (!flyAuto) stick.x = EdgeTurn(stick.x);
            var air = AirWind(); FuelTick(dt); HurtTick();
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.017f)); float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                var was = f.Pos; bool ground = f.OnGround;
                flyGround = FlyFloor(f.Pos); f.Wind = air;
                f.Step(h, stick, flyGround, flyPaved ? 0 : 1);
                if (f.Touched) { f.Touched = false; if (TouchDown()) return; }
                if (ground && !f.OnGround) { flyWorst = 0; flyBounces = 0; if (flyAloft == 0) Haptics.Hit(0.2f); }
                if (Struck(was)) return;
            }
            flyAloft = f.OnGround ? 0 : flyAloft + dt;
            if (f.OnGround) Grounded(dt); else flyBlocked = 0;
            flyAir.Follow(f.Pos, f.Velocity);

            // The plane itself.
            PosePlane(fieldRoot.transform.position.y, dt); var s = flySky;
            var w = Town.World; float wide = 620; s.MapWindow(new Vector2((f.Pos.x - w.xMin) / w.width, (f.Pos.z - w.yMin) / w.height), new Vector2(wide / w.width, wide * 0.72f / w.height));
            // You go where the plane goes only when somebody could see you in it.
            if (f.OnGround && f.V < 12 || Save.wanted > 0) { var y = f.Pos; You.transform.position = y; }
            flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.6f);
            if (f.Shake > 0.05f) Haptics.Rumble(f.Shake * 0.5f, f.Stalled ? 14 : 9);
            if (inCabin != null) AboardTick(); else if (flyWatch != null) flyWatch(); else FlyCamera(dt); Sky.Dip = Mathf.Clamp(Rig.Cam.transform.position.y / FlyView, 0.004f, 0.4f); FlyEngine(dt); FlyHudTick(dt); PapiTick(); BridgeTick(dt); FlyJobTick(dt); if (!InPlane || flyer == null) return; StuntTick(dt); LooseTick(dt); CheckTick(dt); if (InPlane) { if (trip != null) TripTick(dt); else TroubleTick(dt); if (InPlane) AutoTick(); FlyAbroadTick(); } if (InPlane) NightjarTick(dt); if (!InPlane || jetRide) return;
            // Seen from high up, thin paint and paving sink into the grass a few millimetres under them. Lift the
            // whole field a hand's width as the view climbs; it's back on the ground before the wheels are.
            float up = Mathf.Clamp((Rig.Cam.transform.position.y - 14) * 0.0035f, 0, 0.45f); fieldRoot.transform.position = new Vector3(0, up, 0);
        }

        /// Her body, her gauges and everything on her that moves, the way the sums say.
        void PosePlane(float lift, float dt)
        {
            var f = flyer; var t = fieldPlane;
            t.SetPositionAndRotation(f.Pos + Vector3.up * (f.Pos.y < 0.5f ? lift : 0), Quaternion.Euler(-f.Pitch, f.Yaw, -f.Bank));
            var s = flySky; float idle = 720, rpm = Mathf.Lerp(idle, 2520, Mathf.Pow(f.Power, 0.7f)) + Mathf.Clamp(f.V - 45, -20, 40) * 6 * f.Power;
            s.Rpm = rpm; s.Knots = f.V * FlightModel.ToKnots; s.Feet = f.Pos.y * 3.28f; s.Heading = f.Yaw; s.Pitch = f.Pitch; s.Bank = f.Bank; s.Oil = 0.55f; s.Fuel = flyFuel; s.Beam(FlyDark > 0.35f && !(s.Dark && !f.OnGround && f.Pos.y - flyGround > 90)); s.Legs = f.OnGround || f.FlapSetting > 0 || f.Pos.y - flyGround < (s.Big ? 120 : 45) && f.V < (s.Big ? 95 : 60);
            s.FlapDegrees = f.FlapDeg; s.Aileron = f.Aileron; s.Elevator = f.Elevator; s.Rudder = f.OnGround ? -f.SteerDeg / 34 : f.Aileron * 0.3f; s.NoseTurn = f.SteerDeg; s.Throttle = f.Lever; s.Down = f.OnGround; s.RollSpeed = f.OnGround ? f.V : Mathf.MoveTowards(s.RollSpeed, 0, dt * 12);
        }

        /// The ground under the plane, in the town and past its edges.
        float FlyFloor(Vector3 p)
        {
            if (InMine) return mine.MineFloor(p); if (jetOut) return Abroad.H(p.x, p.z);
            if (odd != null && odd.Away) return 0;
            if (p.z > -5000 && !Town.World.Contains(new Vector2(p.x, p.z)) && !Mtn.In(p.x, p.z)) return Beyond.H(p.x, p.z);
            // In the air a road deck counts only once you're over it: flying under one, it's a ceiling.
            return PocketPet.Town.GroundY(p.x, p.z, flyer == null || flyer.OnGround ? p.y : p.y - 1);
        }

        /// What's painted on the map here: water, a road, or anything else.
        int FlySurface(Vector3 p)
        {
            if (InMine || odd != null && odd.Away) return 0; var at = new Vector2(p.x, p.z); if (Abroad.Here is Abroad.Land away && p.z < -5000) return away.OnWater(at) && p.y < 1.5f + Abroad.H(p.x, p.z) ? 1 : away.OnRoad(at) ? 2 : 0;
            if (!Town.World.Contains(at)) return p.z < PocketPet.Town.SandEdge ? 1 : 0;
            if (p.y > 1.2f) return 2;             // up on a deck
            int best = int.MinValue; Color c = Color.clear;
            foreach (var m in Town.Map) if (m.layer >= best && m.area.Contains(at)) { best = m.layer; c = m.color; }
            bool Like(string hex) { var o = Shapes.Hex(hex); return Mathf.Abs(c.r - o.r) + Mathf.Abs(c.g - o.g) + Mathf.Abs(c.b - o.b) < 0.03f; }
            return Like("#58A6D6") ? 1 : Like("#E9ECF2") || Like("#E7D9B8") ? 2 : 0;
        }

        bool OnRunway(Vector3 p, float pad = 0) => FieldTier > 0 && Mathf.Abs(p.x - Town.FieldRunX) < RunHalf(FieldTier) + pad && p.z > RunZ0(FieldTier) - pad && p.z < RunZ1(FieldTier) + pad;

        /// A boat hull (the Icon A5) comes down on water as well as on a runway.
        bool Floats => flySky != null && flySky.Big && flySky.Air.S.Hull;
        bool onWater;

        /// The wheels met something. True if that was the end of it.
        bool TouchDown()
        {
            var f = flyer; flyWorst = Mathf.Max(flyWorst, f.TouchSink); flyBounces++; FirstTouch();
            int what = FlySurface(f.Pos);
            // Too hard, nose first, a wing first, in the water, or on a hillside.
            if (what == 1 && !Floats) { CrashPlane("You ditched in the water."); return true; } onWater = what == 1;
            var a = f.Forward; float ahead = FlyFloor(f.Pos + new Vector3(a.x, 0, a.z) * 5), side = Mathf.Abs(FlyFloor(f.Pos + new Vector3(a.z, 0, -a.x) * 4) - flyGround) / 4;
            float slope = Mathf.Max(Mathf.Abs(ahead - flyGround) / 5, side);
            if (f.TouchSink > 5.2f || f.TouchPitch < -9 && f.TouchSink > 2.4f) { CrashPlane("You hit the ground too hard."); return true; }
            if (Mathf.Abs(f.TouchBank) > 24) { CrashPlane("A wing tip caught the ground."); return true; }
            if (slope > 0.3f) { CrashPlane("You flew into the mountainside."); return true; }
            var on = StripAt(f.Pos, 2); flyPaved = on != null ? on.Paved : what == 2 || onWater || PocketPet.Town.Paved(f.Pos.x, f.Pos.z) || FlyPavedField(f.Pos);
            // Tires chirp, dust or smoke kicks up.
            float k = Mathf.Clamp01(f.TouchSink / 4);
            if (onWater) AirSounds.Under("splash", 0.4f + k * 0.6f); else PlayClip(CarSound.Clip(flyPaved ? "skid" : "thud_1"), flyPaved ? 0.18f + k * 0.4f : 0.35f + k * 0.5f);
            if (f.TouchSink > 2.2f) PlayClip(CarSound.Any("thud"), k);
            Haptics.Hit(0.25f + k * 0.7f); flyShake = Mathf.Max(flyShake, 0.15f + k * 0.8f);
            if (onWater) { Burst(f.Pos + a * 1.5f, Shapes.Hex("#EAF6FB")); return false; } var dust = flyPaved ? Bullets.Kind.Stone : Bullets.Kind.Soft;
            foreach (int e in new[] { -1, 1 }) Bullets.Burst(f.Pos + Quaternion.Euler(0, f.Yaw, 0) * new Vector3(e * (flySky.Big ? flySky.Air.S.GearX : 1.2f), 0.1f, -0.4f), Vector3.up, -a, dust, 1.6f + k);
            return false;
        }

        bool FlyPavedField(Vector3 p)
        {
            int t = FieldTier; if (t < 2 || !Town.FieldArea.Contains(new Vector2(p.x, p.z))) return false;
            return p.x < TaxiX(t) + 7 && p.x > 1600 || Mathf.Abs(p.z - (t >= 3 ? 900 : 920)) < 7;
        }

        void Grounded(float dt)
        {
            var f = flyer;
            flyPainted -= dt;
            if (flyPainted <= 0)
            {
                flyPainted = 0.2f; int what = FlySurface(f.Pos);
                onWater = what == 1; if (onWater && !Floats) { CrashPlane("You rolled into the water."); return; } if (onWater && f.V > 6) Burst(f.Pos - f.Forward * 2, Shapes.Hex("#EAF6FB"));
                bool field = Town.FieldArea.Contains(new Vector2(f.Pos.x, f.Pos.z));
                var on = StripAt(f.Pos, 2); flyPaved = on != null ? on.Paved : onWater || what == 2 && !field || PocketPet.Town.Paved(f.Pos.x, f.Pos.z) || field && FlyPavedField(f.Pos);
                flyOnField = field;
                // Standing in traffic: somebody calls it in.
                if (what == 2 && !field && on == null && !Mtn.In(f.Pos.x, f.Pos.z) && !PocketPet.Town.AirportArea.Contains(new Vector2(f.Pos.x, f.Pos.z)) && f.V < 4) { flyBlocked += 0.2f; if (flyBlocked > 11 && Save.wanted == 0 && !Deployed) { flyBlocked = -60; Save.wanted = 1; lostFor = 0; copClock = 4; Toast("There's a plane blocking the road. Maple Police are on the way.", true); } }
            }
            // Slowed down after a landing: how was it?
            if (flyWorst > 0 && f.V < 15)
            {
                var strip = StripAt(f.Pos, 4); int score = strip != null ? LandingScore(strip, flyBounces) : 20; float hard = flyWorst + (flyBounces - 1) * 0.35f; int touches = flyBounces; flyLast = hard; flyWorst = 0; flyBounces = 0;
                string word = hard < 0.8f ? "Butter. You barely felt the wheels." : hard < 1.5f ? "Smooth landing." : hard < 2.6f ? "Firm, but she's down." : "That was a hard one. She'll fly again.";
                Hud.Say(word, hard < 1.5f ? Hud.Mint : hard < 2.6f ? Hud.Gold : Hud.Coral, 3);
                FlyStars(hard < 0.8f ? 3 : hard < 1.6f ? 2 : hard < 2.8f ? 1 : 0);
                if (odd != null && odd.Sim) { SimLanded(score); return; }
                WornByLanding(hard); if (strip != null) { LandedAt(strip, hard); Landed(strip, touches); Save.fieldFlights++; GainXp(Skill.Driving, hard < 0.8f ? 50 : hard < 1.6f ? 35 : 20); }
                TripLanded(strip, score, hard);
            }
        }

        // ---------- Things in the way ----------

        /// Roofs and walls of your own field: it goes up while you play, so it isn't in the town's file.
        readonly List<(Rect r, float low, float high)> fieldTops = new List<(Rect, float, float)>();

        /// The map of what's in the way is made of 2 m blocks, so things are up to a block fatter there than they look.
        /// The plane is that much slimmer, or you'd crash into the air beside a bridge.
        static Vector3 Slim(Vector3 e)
        {
            float In(float v) => Mathf.Sign(v) * Mathf.Max(Mathf.Abs(v) - 0.8f, 0);
            return new Vector3(In(e.x), e.y > 1.7f ? Mathf.Max(e.y - 0.8f, 1.7f) : e.y, In(e.z));
        }

        bool Struck(Vector3 was)
        {
            var f = flyer; var q = Quaternion.Euler(-f.Pitch, f.Yaw, -f.Bank); float floor = flyGround;
            bool deck = floor > 1.2f && f.Pos.x > Mtn.East && f.Pos.y < floor + 4;
            // Slow, on the ground: you bump into things, you don't blow up.
            bool gentle = f.OnGround && f.V < 8;
            foreach (var e in flySky.Reach)
            {
                var p = f.Pos + q * e;
                if (p.y < floor - 0.15f && !f.OnGround && Mathf.Abs(f.Bank) > 20) { CrashPlane("A wing tip caught the ground."); return true; }
                if (deck && p.y < floor + 2.3f) continue;
                bool hit = flyAir.Hit(f.Pos + q * Slim(e)) || Mtn.In(p.x, p.z) && p.y < Mtn.Grid(p.x, p.z) - 1 && !deck;
                if (!hit) foreach (var (r, lo, hi) in fieldTops) if (p.y > lo && p.y < hi && r.Contains(new Vector2(p.x, p.z))) { hit = true; break; }
                if (!hit) hit = HitStood(p) || HitAbroad(p) || OddWall(p);
                if (!hit) continue;
                if (gentle) { Bump(was); return false; }
                CrashPlane(Mtn.In(p.x, p.z) && p.y < Mtn.Grid(p.x, p.z) + 6 && !StripAtMesa(f.Pos) ? "You flew into the mountain." : p.y > 60 ? "You flew into a tower." : p.y > 12 ? "You flew into a building." : "You hit something.");
                return true;
            }
            if (f.Pos.y - floor < 2.2f)
            {
                if (flySky.Big)
                {
                    // Under the wings there's room for a car; the body, the nose and the engines hit it.
                    foreach (var c in Car.All)
                    {
                        if (c == null || !c.gameObject.activeInHierarchy) continue; var o = Quaternion.Inverse(q) * (c.transform.position - f.Pos); var a = flySky.Air.S; if (Mathf.Abs(o.y) > 3 || o.z > a.NoseD + 1.4f || o.z < -a.NoseD * 0.8f) continue;
                        if (Mathf.Abs(o.x) > a.Half + 0.75f && !(Mathf.Abs(o.x) < a.EngineX + a.EngineR + 0.7f && a.EngineY - a.EngineR < 1.6f && o.z > a.Z(a.WingD + a.Root) && o.z < a.Z(a.WingD) + a.EngineAhead)) continue; if (gentle) { Bump(was); return false; } CrashPlane("You hit a car."); return true;
                    }
                    return false;
                }
                var nose = f.Pos + q * new Vector3(0, 1, 2.9f);
                foreach (var c in Car.All)
                {
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    var to = c.transform.position - f.Pos; if (Mathf.Abs(to.y) > 2.5f || to.sqrMagnitude > 64) continue;
                    var n = c.transform.position - nose; n.y = 0; float reach = c.Length * 0.4f + 0.9f;
                    if (n.sqrMagnitude > reach * reach && new Vector2(to.x, to.z).magnitude > 2.4f) continue;
                    if (gentle) { Bump(was); return false; }
                    CrashPlane("You hit a car."); return true;
                }
            }
            if (f.OnGround && f.V > 0.4f && !deck && floor < 1.2f)
            {
                var nose = f.Pos + q * new Vector3(0, 0, 2.7f); var n2 = new Vector2(nose.x, nose.z);
                // (Some of them only keep people on foot off a runway, so on one they don't count.)
                if (StripAt(f.Pos, 10) == null) foreach (var r in Town.Solids) if (r.Contains(n2) && !(r.width > 90 && r.height > 90)) { if (gentle) { Bump(was); return false; } CrashPlane("You ran into something on the ground."); return true; }
            }
            return false;
        }

        bool StripAtMesa(Vector3 p) => Mtn.Mesa.Contains(new Vector2(p.x, p.z)) && p.y < Mtn.MesaH + 3;

        void Bump(Vector3 back)
        {
            var f = flyer; if (f.V > 1.2f) { PlayClip(CarSound.Any("thud"), Mathf.Clamp01(f.V / 8)); Haptics.Hit(0.4f); flyShake = 0.3f; }
            f.Pos = back - Quaternion.Euler(0, f.Yaw, 0) * Vector3.forward * 0.25f; f.V = 0; f.Power *= 0.3f;
        }

        /// Out past the last road there's farmland, mountains or the sea, and then nothing: she comes round by herself.
        float EdgeTurn(float x)
        {
            var p = flyer.Pos; var w = Town.World; const float Out = 520; if (Abroad.Here is Abroad.Land away && p.z < -5000) { var a = away.Area; w = Rect.MinMaxRect(a.xMin - 1200, a.yMin - 200, a.xMax + 1200, a.yMax + 200); }
            if (odd != null && odd.Away) { if (odd.Stage == null) return x; w = Rect.MinMaxRect(OddO.x - 2100, OddO.z - 1700, OddO.x + 2000, OddO.z + 1900); }
            float dx = PocketPet.Num.Max(w.xMin - 380 - p.x, p.x - w.xMax - Out, 0), dz = PocketPet.Num.Max(w.yMin - 700 - p.z, p.z - w.yMax - 420, 0);
            if (dx <= 0 && dz <= 0 || flyer.OnGround) return x;
            float want = Quaternion.LookRotation(new Vector3(w.center.x - p.x, 0, w.center.y - p.z)).eulerAngles.y, off = Mathf.DeltaAngle(flyer.Yaw, want), k = Mathf.Clamp01((dx + dz) / 160);
            if (Mathf.Abs(off) < 35) return x;
            if (Time.time > flyToldEdge) { flyToldEdge = Time.time + 25; Hud.Say(p.z < w.yMin ? "Nothing but ocean out here. Turning back." : "That's the edge of the county. Turning back.", Hud.Gold, 3); }
            return Mathf.Lerp(x, Mathf.Sign(off), Mathf.Max(k, 0.35f));
        }

        // ---------- The end of a bad flight ----------

        string flyWhy;

        void CrashPlane(string why)
        {
            if (flyCrashed) return; if (odd != null && odd.Sim) { SimCrash(why); return; } if (inCabin != null) BackToControls(); if (aloft != null) EndCruise(); DropRings(); DropGate(); veilTo = 0; veilMid = null; veilHold = false; flyAuto = false; landTo = null;
            var f = flyer; flyCrashed = true; flyCrashAt = Time.time; flyWhy = why;
            bool wet = FlySurface(f.Pos) == 1 && f.Pos.y < 3; var at = f.Pos + Vector3.up;
            HideFlyHud(); flySky.Close(false); flySky.Rpm = 0;
            if (flyEngine != null) { flyEngine.Stop(); if (flyIdle != null) flyIdle.Stop(); if (flyEngine2 != null) flyEngine2.Stop(); }
            PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = 1.4f;
            if (wet) SeaSplash(at, 4, PocketPet.Town.OceanY); else PlaneBlast(at, f.Velocity);
            StartCoroutine(Wreck(f.Velocity, wet));
        }

        /// The plane goes to pieces: a wing, the wheels, the propeller, each off on its own.
        IEnumerator Wreck(Vector3 v, bool wet)
        {
            var loose = new List<(Transform t, Vector3 v, Vector3 spin)>(); var from = flySky.Model; var rng = new System.Random(7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            flySky.enabled = false;
            foreach (var n in new[] { "Prop", "Blades", "PropL", "PropR", "BladesL", "BladesR", "FlapL", "FlapR", "AileronL", "AileronR", "Elevator", "Rudder", "WheelL", "WheelR", "WheelN", "FinL", "FinR" })
            {
                var part = flySky.Take(n); if (part == null) continue;
                part.SetParent(fieldPlane.parent, true);
                loose.Add((part, v * R(0.15f, 0.55f) + new Vector3(R(-7, 7), R(4, 12), R(-7, 7)), new Vector3(R(-500, 500), R(-300, 300), R(-500, 500))));
            }
            float t = 0; var pl = fieldPlane; var slide = v * 0.35f; float roll = R(-25, 25);
            var look = pl.rotation;
            while (t < 4.2f)
            {
                float dt = Time.deltaTime; t += dt;
                for (int i = 0; i < loose.Count; i++)
                {
                    var (p, pv, spin) = loose[i]; if (p == null) continue;
                    pv += Vector3.down * 14 * dt; var q = p.position + pv * dt; float g = FlyFloor(q) + 0.12f;
                    if (q.y < g) { q.y = g; pv = new Vector3(pv.x * 0.5f, Mathf.Abs(pv.y) * 0.3f, pv.z * 0.5f); spin *= 0.45f; }
                    p.position = q; p.Rotate(spin * dt, Space.World); loose[i] = (p, pv, spin);
                }
                if (pl != null)
                {
                    slide += Vector3.down * 12 * dt; slide = Vector3.Lerp(slide, new Vector3(0, slide.y, 0), dt * 1.9f);
                    var q = pl.position + slide * dt; float g = FlyFloor(q) - (wet ? Mathf.Min(t * 0.8f, 2.4f) : 0.25f);
                    if (q.y < g) { q.y = g; slide.y = 0; look = Quaternion.Euler(4, pl.eulerAngles.y, roll); }
                    pl.SetPositionAndRotation(q, Quaternion.Slerp(pl.rotation, look, dt * 5));
                }
                yield return null;
            }
            foreach (var (p, _, _) in loose) if (p != null) Destroy(p.gameObject);
            PlaneCrashOver();
        }

        void CrashCamera(float dt)
        {
            if (fieldPlane == null) return;
            var at = fieldPlane.position + Vector3.up * 1.2f; float a = (Time.time - flyCrashAt) * 14 + flyer.Yaw + 150;
            var want = at + Quaternion.Euler(0, a, 0) * new Vector3(0, 6, -17); want.y = Mathf.Max(want.y, FlyFloor(want) + 1.6f);
            flyCam = Vector3.Lerp(flyCam, want, 1 - Mathf.Exp(-dt * Mathf.Lerp(2.2f, 7, Mathf.InverseLerp(20, 45, (flyCam - at).magnitude)))); flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.1f);
            var c = Rig.Cam.transform; c.position = flyCam + UnityEngine.Random.insideUnitSphere * flyShake * 0.35f; c.rotation = Quaternion.LookRotation(at - c.position);
            Rig.Focus = at; Rig.Cam.fieldOfView = 52; Rig.Cam.nearClipPlane = 0.3f;
        }

        void PlaneCrashOver()
        {
            if (!InPlane) return; bool twin = PlaneTwin, dark = PlaneDark, big = PlaneBig;
            if (Abroad.Here != null) LeaveLand(); LeavePlane(true);
            int repair = big ? WreckBill : dark ? 40000 : twin ? 24000 : 9500, clinic = Mathf.Min(900, 350 + 50 * ++Save.clinicVisits);
            Save.billsDue += repair + clinic; string bent = lentFree && big ? "She was theirs, and she was insured" : flight != null ? "The " + flight.S.Name + "'s back in two days" : "The 737's back in two days"; if (big) Wrecked(); else if (dark) Save.jetBackDay = Save.day + 2; else if (twin) Save.kestrelBackDay = Save.day + 2; else Save.planeBackDay = Save.day + 1; Save.knockouts++;
            AfterFight(); Save.hp = 60; Save.minute += 240;
            You.Place(new Vector3(-24, 0, -66.6f), 0); Rig.Focus = You.transform.position; Rig.Snap();
            Sfx("ui_error_004", 0.7f);
            Hud.OpenModal(flyWhy, new Vector2(920, 520), out var body);
            // What it cost, as two pictures: the plane in the shop, you at the clinic.
            void Cost(float x, string icon, Color color, int price, string note)
            {
                var top = new Vector2(0.5f, 1); var tile = Ui.Panel(icon, body, Hud.Ink, false, 30); Ui.Place(tile.rectTransform, top, top, new Vector2(x, -10), new Vector2(390, 290));
                var pic = ActIcons.Art(icon); var art = Hud.Art(tile.transform, pic != null ? pic : Icons.Get(icon), new Vector2(0, 46), 150); if (pic == null) art.color = color;
                var cost = Ui.Label("Cost", tile.transform, "$" + price.ToString("N0"), 44, Color.white, true); Ui.Place(cost.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(370, 56));
                var when = Ui.Label("Note", tile.transform, note, 24, Hud.Muted, false); Ui.Place(when.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(370, 36));
            }
            Cost(-206, "wrench", Hud.Gold, repair, big ? bent : dark ? "They build another in two days" : twin ? "The Kestrel's back in two days" : "Flying again tomorrow"); Cost(206, "hospital", Hud.Coral, clinic, "Four hours at the clinic");
            var ok = Hud.Pill(body, "Ow", Hud.Coral, Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
            if (!Shooting) Save.Write();
        }

        // ---------- The view ----------

        void FlyLooking(float dt)
        {
            // A finger on the open sky turns your head; let go and you look ahead again.
            bool any = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && t.fingerId != Hud.Stick.Finger && !Hud.OverUi(t.position) && (Thumbs.LeftHanded ? t.position.x < Screen.width * 0.76f : t.position.x > Screen.width * 0.24f)) flyLookFinger = t.fingerId;
                if (t.fingerId != flyLookFinger) continue;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { flyLookFinger = -99; continue; }
                any = true; float k = 170f / Mathf.Max(Screen.height, 1);
                flyLook = Mathf.Clamp(flyLook + t.deltaPosition.x * k, -165, 165); flyLookUp = Mathf.Clamp(flyLookUp - t.deltaPosition.y * k, -50, 60);
            }
            if (any) { flyLooked = Time.time; return; }
            if (Time.time - flyLooked < 1.2f) return;
            float e = 1 - Mathf.Exp(-dt * 3); flyLook = Mathf.Lerp(flyLook, 0, e); flyLookUp = Mathf.Lerp(flyLookUp, 0, e);
        }

        /// Test tours turn the head.
        void FlyLookAt(float side, float up) { flyLook = side; flyLookUp = up; flyLooked = Time.time + 60; }

        void FlyCamera(float dt)
        {
            if (Stunting && inCabin == null) { StuntCamera(dt); return; }
            FlyLooking(dt);
            var f = flyer; var cam = Rig.Cam; var c = cam.transform; var t = fieldPlane; float speed = Mathf.InverseLerp(20, flySky.Big ? 140 : flySky.Dark ? 105 : 65, f.V);
            float buzz = f.Shake * (f.Stalled ? 0.05f : 0.022f) + flyShake * 0.12f, tt = Time.time;
            var jig = new Vector3(Mathf.PerlinNoise(tt * 17, 0) - 0.5f, Mathf.PerlinNoise(0, tt * 19) - 0.5f, 0) * buzz * 2;
            if (flyCockpit)
            {
                // Your head stays a little more level than the plane does, and leans into the turn.
                var flat = Quaternion.Euler(0, f.Yaw, 0); var body = t.rotation; var head = Quaternion.Slerp(body, flat * Quaternion.Euler(-f.Pitch * 0.85f, 0, 0), 0.14f);
                flyRoll = Mathf.Lerp(flyRoll, f.Bank * 0.16f, 1 - Mathf.Exp(-dt * 3));
                c.position = t.TransformPoint(flySky.Eyes + jig * 0.5f + new Vector3(0, 0, -f.Load * 0.004f));
                c.rotation = head * Quaternion.Euler(7.5f + flyLookUp + jig.y * 40, flyLook + flyRoll, 0);
                cam.fieldOfView = 64; cam.nearClipPlane = 0.13f;
            }
            else
            {
                float slip = f.OnGround ? f.Yaw : f.Yaw + f.Bank * 0.10f;
                flyCamYaw = Mathf.LerpAngle(flyCamYaw, slip, 1 - Mathf.Exp(-dt * (f.OnGround ? 3.2f : 2.5f)));
                float tilt = f.OnGround ? 0 : -f.Gamma * 0.65f, back = Mathf.Lerp(12, 14.5f, speed) * flySky.Size;
                var aim = Quaternion.Euler(Mathf.Clamp(tilt + 11 + flyLookUp, -40, 80), flyCamYaw + flyLook, 0);
                var mid = t.position + Vector3.up * flySky.Middle; var want = mid - aim * Vector3.forward * back;
                want.y = Mathf.Max(want.y, FlyFloor(want) + 1.1f);
                // Distance keeps up at once, height eases, so she moves in the picture instead of being nailed to it.
                flyCam = new Vector3(want.x, Mathf.Lerp(flyCam.y, want.y, 1 - Mathf.Exp(-dt * 5)), want.z); if (Mathf.Abs(flyCam.y - want.y) > 6) flyCam.y = want.y + Mathf.Sign(flyCam.y - want.y) * 6;
                flyRoll = Mathf.Lerp(flyRoll, f.Bank * 0.32f, 1 - Mathf.Exp(-dt * 3));
                c.position = flyCam + aim * jig * 3; c.rotation = Quaternion.LookRotation(mid + Vector3.up * 0.9f + aim * Vector3.forward * 12 - flyCam) * Quaternion.Euler(0, 0, -flyRoll * Mathf.Clamp01(1 - Mathf.Abs(flyLook) / 60));
                cam.fieldOfView = Mathf.Lerp(50, 60, speed); cam.nearClipPlane = 0.5f;
            }
            Rig.Focus = f.Pos; Rig.Yaw = f.Yaw;
        }

        // ---------- What you hear ----------

        void FlySounds(bool on)
        {
            if (!on) { foreach (var a in new[] { flyEngine, flyEngine2, flyIdle, flyWind }) if (a != null) Destroy(a.gameObject); flyEngine = flyEngine2 = flyIdle = flyWind = null; return; }
            AudioSource Loop(string name, AudioClip clip)
            {
                var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.clip = clip; a.loop = true; a.spatialBlend = 0; a.volume = 0; a.playOnAwake = false;
                if (clip != null) a.Play(); return a;
            }
            if (PlaneJets) { flyEngine = Loop("Jets", AirSounds.Clip("takeoff")); if (flyEngine.clip != null) flyEngine.time = Mathf.Min(9, flyEngine.clip.length * 0.4f); flyWind = Loop("Wind", AirSounds.Clip("cabin")); return; }
            flyEngine = Loop("Propeller", CarSound.Clip("propeller")); if (PlaneTwin || PlaneBig && flySky.Air.S.Power == AirSpec.Drive.Props) { flyEngine2 = Loop("Second propeller", CarSound.Clip("propeller")); if (flyEngine2.clip != null) flyEngine2.time = flyEngine2.clip.length * 0.4f; } flyIdle = Loop("Propeller idling", CarSound.Clip("propidle")); flyWind = Loop("Wind", AirSounds.Clip("cabin"));
        }

        void FlyEngine(float dt)
        {
            if (flyEngine == null) return;
            if (PlaneJets)
            {
                // Two quiet jets: the same roar as the airliners', kept low, up with the lever. The loop skips the recording's fade in and out.
                flyRpm = Mathf.Lerp(flyRpm, flySky.Rpm, 1 - Mathf.Exp(-dt * 2)); float go = Mathf.InverseLerp(720, 2520, flyRpm), len = flyEngine.clip != null ? flyEngine.clip.length : 0; if (len > 14 && flyEngine.time > len * 0.7f) flyEngine.time = len * 0.4f;
                flyEngine.volume = Mathf.Lerp(PlaneBig ? 0.12f : 0.08f, PlaneBig ? 0.62f : 0.42f, go) * (flyCockpit ? 0.7f : 1); flyEngine.pitch = Mathf.Lerp(0.62f, 1.05f, go); if (flyWind != null) { float q = Mathf.InverseLerp(20, PlaneBig ? 140 : 100, flyer.V); flyWind.volume = q * q * (flyCockpit ? 0.42f : 0.26f); flyWind.pitch = 0.9f + q * 0.35f; }
                return;
            }
            // Two recordings of the same engine, ticking over (1,080 rpm) and at full power (2,445), each played as fast as
            // the propeller turns and blended in between. The start-up recording plays first.
            flyRpm = Mathf.Lerp(flyRpm, flySky.Rpm, 1 - Mathf.Exp(-dt * 6));
            float start = Mathf.Clamp01((flySince - 1.2f) / 2.5f), inside = flyCockpit ? 0.74f : 1, mix = Mathf.Clamp01(Mathf.InverseLerp(1150, 1950, flyRpm)) * Mathf.PI / 2;
            flyEngine.pitch = Mathf.Clamp(flyRpm / 2445, 0.45f, 1.3f); flyIdle.pitch = Mathf.Clamp(flyRpm / 1080, 0.6f, 1.9f);
            flyEngine.volume = start * inside * Mathf.Sin(mix) * Mathf.Lerp(0.42f, 0.7f, flyer.Power); flyIdle.volume = start * inside * Mathf.Cos(mix) * 0.42f;
            // Two engines never turn at quite the same speed: that slow throb.
            if (flyEngine2 != null) { flyEngine2.pitch = flyEngine.pitch * 0.985f; flyEngine2.volume = flyEngine.volume *= 0.72f; }
            if (flyWind != null) { float q = Mathf.InverseLerp(12, 70, flyer.V); flyWind.volume = q * q * (flyCockpit ? 0.42f : 0.26f); flyWind.pitch = 0.9f + q * 0.35f; }
        }

        // ---------- Odds and ends ----------

        readonly List<Renderer> flyHidden = new List<Renderer>();

        /// Rooms you walk into really stand far north of the map. From the air you'd see them there.
        void HideRooms(bool on)
        {
            if (flyHiding != null) StopCoroutine(flyHiding); flyHiding = null;
            foreach (var r in flyHidden) if (r != null) r.forceRenderingOff = false;
            flyHidden.Clear(); if (on) flyHiding = StartCoroutine(FindRooms());
        }
        Coroutine flyHiding;

        /// Goes through everything there is, a little each frame.
        IEnumerator FindRooms()
        {
            var left = new Stack<Transform>(); foreach (var g in gameObject.scene.GetRootGameObjects()) left.Push(g.transform);
            var clock = System.Diagnostics.Stopwatch.StartNew(); int n = 0;
            while (left.Count > 0)
            {
                if ((++n & 63) == 0 && clock.Elapsed.TotalMilliseconds > Mathf.Clamp(Time.unscaledDeltaTime * 90, 1.5f, 60)) { yield return null; clock.Restart(); }
                var t = left.Pop(); if (t == null || !t.gameObject.activeSelf) continue;
                for (int i = t.childCount - 1; i >= 0; i--) left.Push(t.GetChild(i));
                var p = t.position; if (!(p.z > Workplace.From && p.z < 7500 || p.x > 3800) || !t.TryGetComponent<Renderer>(out var r) || r.forceRenderingOff || Beyond.Owns(t)) continue;
                r.forceRenderingOff = true; flyHidden.Add(r);
            }
            flyHiding = null;
        }

        static Texture2D townPicture;

        static System.Threading.Tasks.Task<Color32[]> townPixels; const int PicW = 768; int PicH => Mathf.RoundToInt(PicW * Town.World.height / Town.World.width);

        /// Paints it on another core.
        void DrawTownPicture()
        {
            var w = Town.World; const int W = PicW; int H = PicH; Color32 land = Shapes.Hex("#28402F");
            var list = new List<(Rect a, Color c, int l)>(); foreach (var m in Town.Map) list.Add((m.area, m.color, m.layer));
            townPixels = System.Threading.Tasks.Task.Run(() =>
            {
                var px = new Color32[W * H]; for (int i = 0; i < px.Length; i++) px[i] = land;
                list.Sort((a, b) => a.l.CompareTo(b.l));
                int X(float x) => Mathf.RoundToInt((x - w.xMin) / w.width * W); int Y(float y) => Mathf.RoundToInt((y - w.yMin) / w.height * H);
                foreach (var (a, c, _) in list)
                {
                    // Night colors, so the screen doesn't blind you.
                    Color32 dim = new Color(c.r * 0.62f, c.g * 0.66f, c.b * 0.72f);
                    int x0 = Mathf.Clamp(X(a.xMin), 0, W), x1 = Mathf.Clamp(Mathf.Max(X(a.xMax), X(a.xMin) + 1), 0, W), y0 = Mathf.Clamp(Y(a.yMin), 0, H), y1 = Mathf.Clamp(Mathf.Max(Y(a.yMax), Y(a.yMin) + 1), 0, H);
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) px[y * W + x] = dim;
                }
                return px;
            });
        }

        /// The town from above in flat colors, for the screen in the cockpit.
        Texture2D TownPicture()
        {
            if (townPicture != null) return townPicture;
            if (townPixels == null) DrawTownPicture();
            townPicture = new Texture2D(PicW, PicH, TextureFormat.RGBA32, true) { name = "Town picture", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            townPicture.SetPixels32(townPixels.Result); townPicture.Apply(true, true); townPixels = null;
            return townPicture;
        }
    }
}
