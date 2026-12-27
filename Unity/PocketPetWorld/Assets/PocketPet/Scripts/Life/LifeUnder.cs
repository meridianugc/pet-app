using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The airport under the airport: the ways down and back up, and how the levels come and go. One level is
    /// in memory at a time. A ride goes through a short stretch that looks the same however long you're in it
    /// (a shaft, winding stairs, a tunnel); that's where the last place is taken down and the next one is put
    /// together, a piece at a time, so there's never a screen to wait at.
    public partial class Life
    {
        Workplace under, underWay;
        bool wantHall, wantSummit;
        Light torch;

        /// True from the moment the ride down is out of sight of the airport until a ride back up starts.
        /// The town can be let go while this is true: every way back up takes at least 4 seconds without showing it.
        public bool Underground { get; private set; }

        const float UnderRideLeast = 5;
        static readonly string[] UnderNames = { "", "Bag Works", "The Lost Machine", "The Back Rooms", "The Commission", "The Buried Block", "The Ark", "Hangar Zero", "The Nest" };
        const int UnderDeepest = 8;

        bool FoundWay(int way) => (Save.underWays & way) != 0;
        bool BeenTo(int level) => (Save.underLevels >> level & 1) != 0;

        void FindWay(int way) { if (FoundWay(way)) return; Save.underWays |= way; Sfx("jingle_skill", 0.5f); PinUnder(); }

        // ---------- Loading ----------

        void PlanUnder(int level)
        {
            if (under != null && under.UnderLevel == level) return;
            LeaveOffices(); TakeDown(ref under); ClearArk(); if (level == 4 || level == 5) Workplace.DoorName = DoorNameNow; if (level == 6) ArkNow(); if (level == 7) Workplace.JetGone = JetAway; if (level == 4) Workplace.CrownGone = Save.kingCrown > 0; if (level == 8) NestNow();
            if (under == null) under = Workplace.Build(transform, "under" + level, new Vector3(8000 + level * 200, 0, 30), true);
            // The rest of the airport past security isn't needed down here.
            TakeDown(ref pier); TakeDown(ref airTrain); TakeDown(ref airBridge);
        }

        bool UnderReady => under != null && !under.Unfinished;

        /// The stretch between, built while the doors are still shutting behind you.
        IEnumerator BuildWay(string id)
        {
            TakeDown(ref underWay);
            underWay = Workplace.Build(transform, id, new Vector3(7800, 0, 30), true);
            while (underWay.Unfinished) { underWay.BuildSome(); yield return null; }
        }

        void UnderTick()
        {
            StonyTick(); StatueTick(); SkyTick(); DeepTick(); HangarWaysTick();
            if (under != null && under.Unfinished)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew(); double room = Shooting ? 12 : 2;
                do under.BuildSome(); while (under.Unfinished && clock.Elapsed.TotalMilliseconds < room);
                if (!under.Unfinished) WireUnder(under);
            }
            if (wantHall)
            {
                if (airHall == null) airHall = Workplace.Build(transform, "greathall", new Vector3(5200, 0, 30));
                else if (airHall.Unfinished) { airHall.BuildSome(); if (!airHall.Unfinished) WireTerminal(airHall, ""); }
                else wantHall = false;
            }
            if (wantSummit)
            {
                if (summit == null && warm != null && warmKey == "summit") { summit = warm; warm = null; warmKey = null; if (!summit.Unfinished) WireSummit(summit); }
                else if (summit == null) summit = Workplace.Build(transform, "airhotel", new Vector3(5290, 0, 30), true);
                else if (summit.Unfinished) { summit.BuildSome(); if (!summit.Unfinished) WireSummit(summit); }
                else wantSummit = false;
            }
            bool down = ShopIn != null && ShopIn.IsUnder;
            if (!garageRide && !down && (under != null || underWay != null || Underground)) LeftUnder();
            if (down) { UnderLight(); if (!garageRide) UnderPlayTick(Time.deltaTime); }
            else if (torch != null) torch.enabled = false;
        }

        /// You're back up (or something took you somewhere else): nothing of it stays behind.
        void LeftUnder()
        {
            Underground = false; wantHall = wantSummit = false;
            HangUpVest(); LeaveOffices(); ClearArk(); tugRun = null; ClearDockMark();
            TakeDown(ref under); TakeDown(ref underWay);
        }

        /// No sky down here: each level has its own light, whatever the hour is up top.
        void UnderLight()
        {
            var w = ShopIn; int level = w.UnderLevel; float dark = level == 2 ? Mathf.Lerp(0.3f, 1.3f, wakeNow) : level == 1 ? 1 : level == 3 ? lightsOut ? 0.05f : 1.15f : level == 4 ? 1.3f : level == 5 ? 0.9f : level == 6 ? 1.15f : level == 7 ? 1.25f : level == 8 ? 1.25f : 0.8f;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.62f, 0.66f) * dark; RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.52f) * dark; RenderSettings.ambientGroundColor = new Color(0.36f, 0.35f, 0.34f) * dark;
            if (level == 8) { RenderSettings.ambientSkyColor *= new Color(1.08f, 0.94f, 0.84f); RenderSettings.ambientEquatorColor *= new Color(1.1f, 0.94f, 0.82f); RenderSettings.ambientGroundColor *= new Color(0.95f, 1, 0.98f); }
            if (lockedDown) { float red = 0.55f + 0.25f * Mathf.Sin(Time.time * 5); RenderSettings.ambientSkyColor *= new Color(1, red, red); RenderSettings.ambientEquatorColor *= new Color(1, red, red); }
            if (Lighting.Sun != null) Lighting.Sun.intensity *= level == 1 ? 0.5f : 0;
            if (Lighting.Grade != null) Lighting.Grade.postExposure.value = 0.6f;
            if (w.StairLamp != null && w == underWay) StairLight(w);
            bool need = level == 2 && wakeNow < 0.7f && !cartRiding;
            if (torch == null && need)
            {
                torch = new GameObject("Phone light").AddComponent<Light>(); torch.transform.SetParent(Rig.Cam.transform, false); torch.transform.localPosition = new Vector3(0.18f, -0.15f, 0.1f);
                torch.type = LightType.Spot; torch.range = 26; torch.spotAngle = 62; torch.innerSpotAngle = 20; torch.intensity = 34; torch.color = new Color(1, 0.96f, 0.88f); torch.shadows = LightShadows.None;
            }
            if (torch != null) torch.enabled = need;
        }

        // ---------- Moving you ----------

        void BeginUnderRide()
        {
            garageRide = true; letGoSay = null; Hud.CloseModal(); You.ResetAll(); You.Drive(Vector3.zero); You.Run = false;
        }

        /// From one place to the same spot in another that looks just like it: the view and your pose carry on.
        void Hop(Workplace to, Vector3 at, float turn, float feet)
        {
            NowIn(to); MochiAway = true;
            at.y = You.Sitting ? at.y : 0; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, You.transform.eulerAngles.y + turn, 0));
            Rig.Yaw += turn; Hall.FootY = ParkingGarage.FootY = feet; Rig.FollowTarget = You.transform; Rig.Focus = at; Rig.Snap();
        }

        IEnumerator Walk(Vector3 to, float most = 4) => WalkTo(to, most, false);

        /// For something you do in a room: round by the door if there's a wall in between.
        IEnumerator WalkRound(Vector3 to, float most) => WalkTo(to, most, true);

        IEnumerator WalkTo(Vector3 to, float most, bool round)
        {
            // Into a train, a lift or a gap is straight there, through a door that has just opened for you.
            if (!round || ShopIn == null || !WallTo(to)) You.StepTo(to); else most += You.StepRound(to) / 1.2f;
            float t = 0; while (You.OnPath && t < most) { t += Time.deltaTime; yield return null; }
            if (You.OnPath) You.Place(Flat(to), You.transform.eulerAngles.y);
        }

        IEnumerator Over(float seconds, Action<float> at)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { at(t / seconds); yield return null; }
            at(1);
        }

        void UnderTurn(float yaw) => You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-Time.deltaTime * 8));

        void Arrived(int level)
        {
            if (BeenTo(level)) return;
            Save.underLevels |= 1 << level; Sfx("jingle_skill", 0.6f); Save[Need.Fun] += 20;
            Toast(level == 8 ? "The Nest. The bottom of everything: hot pools, warm eggs, and somebody on a throne who's been expecting you." : level == 7 ? "Hangar Zero. One black jet, one saucer that isn't on any list, and a lift that comes up through the grass by the runway. She only goes out after 8 PM." : level == 6 ? "The Ark. A shelter for the richest people alive, behind thirty tons of door. One suite is still for sale." : level == 5 ? "The Buried Block. A whole street, five buildings, and no sky. Something is wrong with every one of them: see if you can spot it." : level == 3 ? "The Back Rooms. The halls move when you look away. Somebody scratched lizards on the walls: go where the noses point." : level == 4 ? "The Commission. Nine people, one round table. There are robes in the first room on the right." : level == 1 ? "Bag Works. Real people work down here, and you don't look like one of them." : "The Lost Machine. Nobody has been down here in a very long time.");
        }

        // ---------- The elevator ----------

        (Vector3 stand, Action<float> doors) CabAt(Workplace w, int zone)
        {
            if (w == summit) return (Flat(w.St["lift" + zone].Stand), o => w.LiftDoors(zone, o));
            return (Flat(w.LiftStand), o => w.CabOpen(o));
        }

        /// Two buttons held down in the hotel's elevator. The first time it takes you straight down; after that it shows you the other buttons.
        IEnumerator LiftDown(Workplace hotel)
        {
            if (garageRide) yield break;
            if (FoundWay(4)) { yield return null; UnderPanel(hotel, hotel.SummitZone(You.transform.position)); yield break; }
            Hud.Say("It's going down. It isn't supposed to go down.", Hud.Gold, 3);
            yield return CabRide(hotel, hotel.SummitZone(You.transform.position), 1);
        }

        void UnderPanel(Workplace w, int zone = 0)
        {
            var list = new List<LiftPanel.Button> { new LiftPanel.Button { Mark = "L", Lit = true, Here = w == summit && zone == 0, Pick = () => StartCoroutine(w == summit ? SummitRide(summit, 0) : CabRide(w, 0, 0)) } };
            for (int i = 1; i <= 8; i++)
            {
                int level = i; bool open = i == 1 || i == 2 && (Save.underKey || BeenTo(2)) || i >= 3 && i <= UnderDeepest && BeenTo(i);
                list.Add(new LiftPanel.Button { Mark = i.ToString(), Lit = open, Dead = !open, Here = w.UnderLevel == i, Why = i == 2 ? "There's a little keyhole next to it, with a green tag scratched beside it." : i >= 3 && i <= UnderDeepest ? "Click. Nothing. You'd have to walk in the other way first." : "Click. Nothing. Not yet.", Pick = () => StartCoroutine(CabRide(w, zone, level)) });
            }
            LiftPanel.Open(this, "", true, list);
        }

        /// From any elevator to any other: level 0 is the hotel's lobby.
        IEnumerator CabRide(Workplace from, int zone, int level)
        {
            if (garageRide) yield break;
            BeginUnderRide(); if (from.UnderLevel == 4) Calmed();
            var (stand, doors) = CabAt(from, zone); float sign = level == 0 || from.UnderLevel > level ? -1 : 1;
            Sfx("ui_click_002", 0.4f); AirSounds.Under("lift_doors", 0.6f);
            yield return Over(0.7f, doors);
            yield return Walk(stand + Vector3.forward * 1.9f);
            yield return Over(0.8f, t => { doors(1 - t); UnderTurn(180); });
            yield return BuildWay("undercab");
            Hop(underWay, Flat(underWay.LiftStand) + (Flat(You.transform.position) - stand), 0, 0);
            if (level > 0) FindWay(4);
            Underground = level > 0;
            if (level > 0) PlanUnder(level); else { wantSummit = true; TakeDown(ref under); }
            // The doors slide back on the folding gate, and the rock starts to go by.
            float v = 0, gone = 0, open = 0; bool stop = false;
            while (!stop || v > 0.02f)
            {
                gone += Time.deltaTime; stop = gone > UnderRideLeast && (level > 0 ? UnderReady : !wantSummit && summit != null);
                v = Mathf.MoveTowards(v, stop ? 0 : 3.2f, Time.deltaTime * (stop ? 3 : 1.6f)); open = Mathf.MoveTowards(open, stop && v < 1 ? 0 : 1, Time.deltaTime * 1.4f);
                underWay.CabOpen(open); underWay.SlideShaft(v * sign * Time.deltaTime); AirSounds.Ride("lift", v / 3.2f); UnderTurn(180);
                yield return null;
            }
            AirSounds.Ride("lift", 0);
            float shut = open; yield return Over(0.4f, t => underWay.CabOpen(shut * (1 - t)));
            var to = level > 0 ? under : summit; var (on, last) = CabAt(to, 0);
            Hop(to, on + (Flat(You.transform.position) - Flat(underWay.LiftStand)), 0, 0); if (level == 0) airIn = null;
            Sfx("ui_confirmation_002", 0.35f); AirSounds.Under("lift_doors", 0.6f);
            yield return Over(0.7f, last);
            if (level > 0) Arrived(level);
            yield return Walk(on - Vector3.forward * 0.6f);
            yield return Over(0.7f, t => last(1 - t));
            garageRide = false; TakeDown(ref underWay); if (level == 0) LeftUnder();
        }

        // ---------- The stairs under the stone ----------

        void WireUnderWays(Workplace w)
        {
            w.Stone.Add(new Act { Name = "Press the raised dots", Minutes = 0, Blocked = s => w.StoneOpen || stoneBusy ? "It's already open" : null, OnDone = l => { if (l.FoundWay(1)) l.StartCoroutine(l.StoneOpens(w)); else StonePanel.Open(l, () => l.StartCoroutine(l.StoneOpens(w))); } });
            w.Stone.Add(new Act { Name = "Read the stone", Minutes = 0, OnDone = l => l.Toast("\"Look below. Sealed for the people of 2121.\" The five tiles have raised dots, like Braille.") });
            w.StoneStairs.Add(new Act { Name = "Go down the stairs", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.StairsDown(w)) });
            w.BeltDown.Add(new Act { Name = "Climb on the bag belt", Minutes = 0, OnDone = l => l.StartCoroutine(l.BeltDown(w)) });
            WireStony(w);
        }

        bool stoneBusy;

        IEnumerator StoneOpens(Workplace hall)
        {
            if (stoneBusy || hall.StoneOpen) yield break;
            stoneBusy = true; AirSounds.Under("stone", 0.9f); Buzz();
            yield return Over(2.6f, t => { if (hall != null) hall.OpenStone(t); });
            if (!FoundWay(1)) Hud.Say("There are stairs under the floor.", Hud.Gold, 3);
            stoneBusy = false; doorScan = 0;
        }

        IEnumerator StoneShuts()
        {
            if (stoneBusy || airHall == null || !airHall.StoneOpen) yield break;
            stoneBusy = true; if (Hall.In == airHall) AirSounds.Under("stone", 0.6f);
            var hall = airHall; yield return Over(2.2f, t => { if (hall != null) hall.OpenStone(1 - t); });
            stoneBusy = false;
        }

        /// How far down corner n and part of the flight below it are.
        void OnFlight(Workplace w, int n) => Hall.FootY = ParkingGarage.FootY = -(n + w.FlightPart(n, You.transform.position)) * Workplace.FlightDrop;

        IEnumerator StairsDown(Workplace hall)
        {
            if (garageRide || stoneBusy || !hall.StoneOpen) yield break;
            BeginUnderRide(); FindWay(1);
            StartCoroutine(BuildWay("understairs"));
            yield return Walk(hall.Corner(0));
            yield return Leg(hall, 0, 1);
            while (underWay == null || underWay.Unfinished) yield return null;
            Hop(underWay, underWay.Corner(1), 0, -Workplace.FlightDrop);
            Underground = true; PlanUnder(1); StartCoroutine(StoneShuts());
            int door = -1; float gone = 0;
            for (int n = 1; ; n++)
            {
                if (n == 4) { n = 0; if (door > 0) door -= 4; OnFlight(underWay, 0); Rig.Snap(); }
                // Once the level is there, its door is on the wall round the next corner.
                if (door < 0 && UnderReady && gone > 1.5f) { door = n + 2; underWay.DoorAt(door); }
                float t0 = Time.time; yield return Leg(underWay, n, n + 1, door == n + 1 ? 0 : 1); gone += Time.time - t0;
                if (door == n + 1) break;
            }
            WalkInto(under, under.St["stairs"]); Arrived(1); AirSounds.Under("door", 0.7f);
            garageRide = false; TakeDown(ref underWay);
        }

        /// The stairwell is lit from one flight to the next as you go: its one lamp keeps a little ahead of you.
        void StairLight(Workplace w)
        {
            var p = You.transform.position + You.transform.forward * 1.1f; p.y = Hall.FootY + 2.5f;
            var t = w.StairLamp.transform; t.position = (t.position - p).sqrMagnitude > 25 ? p : Vector3.Lerp(t.position, p, 1 - Mathf.Exp(-Time.deltaTime * 5));
        }

        /// One flight, between corner n and the next one down (either way round). more: keep walking round the corner after it.
        IEnumerator Leg(Workplace w, int from, int to, int more = 1)
        {
            int n = Mathf.Min(from, to), dir = to - from; var end = Flat(w.Corner(to));
            You.StepTo(end); if (more > 0) You.StepOn(w.Corner(to + dir));
            float t = 0;
            while ((Flat(You.transform.position) - end).sqrMagnitude > 0.0025f && t < 9) { t += Time.deltaTime; OnFlight(w, n); yield return null; }
            if (t >= 9) You.Place(end, You.transform.eulerAngles.y);
            OnFlight(w, n);
        }

        IEnumerator StairsUp()
        {
            if (garageRide) yield break;
            BeginUnderRide(); yield return BuildWay("understairs"); FindWay(1);
            underWay.DoorAt(3); AirSounds.Under("door", 0.7f);
            var d = underWay.Corner(2) - underWay.Corner(3); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Hop(underWay, underWay.Corner(3), Mathf.DeltaAngle(You.transform.eulerAngles.y, yaw), -Workplace.FlightDrop * 3); Rig.Yaw = yaw; Rig.Snap();
            Underground = false; wantHall = true; TakeDown(ref under);
            for (int n = 3; ; n--)
            {
                bool ready = airHall != null && !airHall.Unfinished;
                if (n == 1 && ready) break;
                if (n == 1) { n = 5; OnFlight(underWay, 5); Rig.Snap(); underWay.StairDoor.position += Vector3.down * 80; }
                yield return Leg(underWay, n, n - 1);
            }
            airHall.OpenStone(1);
            Hop(airHall, airHall.Corner(1), 0, -Workplace.FlightDrop);
            yield return Leg(airHall, 1, 0, 0);
            Hall.FootY = ParkingGarage.FootY = 0;
            yield return Walk(airHall.Corner(0) + new Vector3(0, 0, 0.45f));
            garageRide = false; doorArmed.Remove(airHall.StoneStairs); LeftUnder();
            yield return new WaitForSeconds(1.5f);
            // Not under your feet if you turned right round again.
            if (!garageRide) yield return StoneShuts();
        }

        // ---------- The bag belt ----------

        /// Sitting among the suitcases, watched from just behind.
        void BeltFrame(Vector3 seat, Quaternion rot)
        {
            SitHere(seat, rot);
            var cam = Rig.Cam.transform; cam.SetPositionAndRotation(seat + rot * new Vector3(0, 1.22f, -1.9f), Quaternion.LookRotation(rot * new Vector3(0, -0.12f, 1), Vector3.up)); Rig.Cam.fieldOfView = 62; Rig.Focus = seat;
        }

        void BeltSeat(bool on)
        {
            if (on) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.nearClipPlane = 0.1f; Hall.FootY = ParkingGarage.FootY = 0; return; }
            You.Sitting = false; You.Look.Body.localRotation = Quaternion.identity; You.Look.Body.localPosition = Vector3.zero; You.Look.Play("idle");
            if (You.Hands != null) You.Hands.Clear();
        }

        void UnderStand(Workplace w, Vector3 at, float yaw)
        {
            BeltSeat(false); NowIn(w); You.Place(Flat(at), yaw); Hall.FootY = ParkingGarage.FootY = 0;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = w.AirBounds; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = 10; Rig.Distance = 5; Rig.Snap();
        }

        /// The dark part of the belt. ready: whether the far end is there yet.
        IEnumerator Tunnel(bool down, Func<bool> ready, string sound = "belt")
        {
            var tilt = underWay.ChuteTilt; float v = 1.5f, lean = 0, gone = 0; bool stop = false;
            while (!stop || v > 1.6f)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += dt; stop = gone > UnderRideLeast && ready();
                v = Mathf.MoveTowards(v, stop ? 1.5f : down ? 8.5f : 5.5f, dt * (stop ? 7 : 3)); lean = Mathf.MoveTowards(lean, stop ? 0 : down ? 21 : -14, dt * 16);
                tilt.rotation = Quaternion.Euler(lean, 0, Mathf.Sin(gone * 1.3f) * v * 0.45f); underWay.SlideShaft(v * dt); AirSounds.Ride(sound, v / 8.5f);
                BeltFrame(tilt.position + tilt.up * 0.02f, tilt.rotation);
                yield return null;
            }
            tilt.rotation = Quaternion.identity;
        }

        IEnumerator BeltDown(Workplace hall)
        {
            if (garageRide) yield break;
            BeginUnderRide(); BeltSeat(true); StartCoroutine(BuildWay("underbelt")); Hud.Say("This is a bad idea.", Hud.Gold, 2.5f);
            AirSounds.Under("flaps", 0.5f);
            for (float t = 0.25f; t < 1; t += Time.deltaTime * 0.27f) { AirSounds.Ride("belt", 0.2f); BeltFrame(hall.MouthAt(t), Quaternion.Euler(0, 90, 0)); yield return null; }
            while (underWay == null || underWay.Unfinished) yield return null;
            NowIn(underWay); FindWay(2); Underground = true; PlanUnder(1);
            yield return Tunnel(true, () => UnderReady);
            NowIn(under); AirSounds.Under("flaps", 0.6f);
            for (float t = 0; t < 1; t += Time.deltaTime * 0.24f) { AirSounds.Ride("belt", 0.2f); BeltFrame(under.WallBeltAt(true, t), Quaternion.Euler(Mathf.Lerp(9, 0, t * 3 - 2), 0, 0)); yield return null; }
            AirSounds.Ride("belt", 0);
            UnderStand(under, under.WallBeltAt(true, 1) + new Vector3(0, 0, 1.5f), 0); Arrived(1);
            garageRide = false; TakeDown(ref underWay);
        }

        IEnumerator BeltUp()
        {
            if (garageRide) yield break;
            BeginUnderRide(); BeltSeat(true); StartCoroutine(BuildWay("underbelt"));
            for (float t = 1; t > 0; t -= Time.deltaTime * 0.24f) { AirSounds.Ride("belt", 0.2f); BeltFrame(under.WallBeltAt(false, t), Quaternion.Euler(Mathf.Lerp(-9, 0, t * 3 - 2), 180, 0)); yield return null; }
            while (underWay == null || underWay.Unfinished) yield return null;
            NowIn(underWay); FindWay(2); Underground = false; wantHall = true; TakeDown(ref under);
            yield return Tunnel(false, () => airHall != null && !airHall.Unfinished);
            NowIn(airHall); AirSounds.Under("flaps", 0.6f);
            for (float t = 1; t > 0.55f; t -= Time.deltaTime * 0.27f) { AirSounds.Ride("belt", 0.2f); BeltFrame(airHall.MouthAt(t), Quaternion.Euler(0, 270, 0)); yield return null; }
            AirSounds.Ride("belt", 0);
            UnderStand(airHall, airHall.BeltDown.Stand, 0); Hud.Say("Did anybody see that?", Hud.Gold, 2.5f);
            garageRide = false; LeftUnder();
        }

        // ---------- The blue capybara ----------

        Thing statue; float statueOpen;

        bool ThreeAM => Save.minute >= 180 && Save.minute < 240;

        void SetUpUnder()
        {
            // Went home in the vest once: it's back on its hook.
            HangUpVest(); PinUnder(); PinDeep();
            var g = new GameObject("Under the capybara"); g.transform.SetParent(Town.transform, false); g.transform.position = PocketPet.Town.CapyAt + new Vector3(3.7f, 0, 0);
            statue = g.AddComponent<Thing>(); statue.Id = "capybase"; statue.Title = "The Blue Capybara"; statue.Stand = PocketPet.Town.CapyAt + new Vector3(5.1f, 0, 0); statue.Face = 270;
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1.4f, 0); b.size = new Vector3(0.6f, 2.8f, 1.9f);
            statue.Add(new Act { Name = "Step inside the statue", Door = true, Dial = true, Minutes = 0, Blocked = s => s.wanted > 0 ? "Lose the police first" : FoundWay(8) || ThreeAM ? null : "Something hums behind the stone. It sounds asleep.", OnDone = l => l.StartCoroutine(l.StatueDown()) });
        }

        /// The eyes glow all day. At three in the morning they blink, and the stone in the back slides open.
        void StatueTick()
        {
            if (statue == null || PocketPet.Town.CapyDoor == null) return;
            var me = You.transform.position; bool near = !Inside && (me - PocketPet.Town.CapyAt).sqrMagnitude < 90 * 90; if (!near && statueOpen <= 0) return;
            bool awake = ThreeAM; float blink = awake && Mathf.Repeat(Time.time, 2.4f) < 0.22f ? 0.08f : 1; foreach (var e in PocketPet.Town.CapyEyes) if (e != null) e.localScale = new Vector3(0.42f, 0.42f * blink, 0.42f) * (awake ? 1.25f : 1);
            if (garageRide) return;
            bool want = near && (awake || FoundWay(8)) && (Flat(me) - Flat(statue.Stand)).sqrMagnitude < 49 && !InCar;
            if (want && statueOpen <= 0) AirSounds.Under("stone", 0.5f);
            OpenStatue(Mathf.MoveTowards(statueOpen, want ? 1 : 0, Time.deltaTime * 0.8f));
        }

        void OpenStatue(float t) { statueOpen = t; PocketPet.Town.CapyDoor.localPosition = PocketPet.Town.CapyDoorHome + Vector3.down * 2.62f * Mathf.SmoothStep(0, 1, t); }

        /// The round door closes behind you on the plate, and opens again somewhere else.
        static void SinkDoor(Transform door, Vector3 home, float t) => door.position = home + Vector3.down * 3.05f * Mathf.SmoothStep(0, 1, t);

        IEnumerator StatueDown()
        {
            if (garageRide || PocketPet.Town.CapyInner == null) yield break;
            BeginUnderRide(); var at = PocketPet.Town.CapyAt; var inner = PocketPet.Town.CapyInner; float was = statueOpen;
            if (was < 1) AirSounds.Under("stone", 0.5f);
            yield return Over(Mathf.Max(0.05f, (1 - was) * 0.9f), t => { OpenStatue(Mathf.Lerp(was, 1, t)); SinkDoor(inner, at, Mathf.Lerp(was, 1, t)); });
            StartCoroutine(BuildWay("underplate"));
            yield return Walk(at, 6);
            AirSounds.Under("stone", 0.5f); yield return Over(1.3f, t => { SinkDoor(inner, at, 1 - t); OpenStatue(1 - t); UnderTurn(90); });
            while (underWay == null || underWay.Unfinished) yield return null;
            // The door you came in by faces east; the one below faces south.
            Hop(underWay, underWay.Entry, 90, 0); Underground = true; PlanUnder(2); FindWay(8);
            yield return Drum(1, () => UnderReady);
            var spot = under.PlateSpot; Hop(under, spot, 0, 0); AirSounds.Under("stone", 0.6f);
            yield return Over(1.4f, t => SinkDoor(under.PlateSlab, spot, t));
            Arrived(2); yield return Walk(under.St["plate"].Stand + Vector3.back * 0.6f, 6);
            AirSounds.Under("stone", 0.4f); yield return Over(1.2f, t => SinkDoor(under.PlateSlab, spot, 1 - t));
            garageRide = false; TakeDown(ref underWay);
        }

        IEnumerator Drum(float sign, Func<bool> ready)
        {
            float v = 0, gone = 0; bool stop = false;
            while (!stop || v > 0.02f)
            {
                gone += Time.deltaTime; stop = gone > UnderRideLeast && ready(); v = Mathf.MoveTowards(v, stop ? 0 : 4, Time.deltaTime * (stop ? 4 : 2));
                underWay.SlideShaft(v * sign * Time.deltaTime); AirSounds.Ride("lift", v / 4); yield return null;
            }
            AirSounds.Ride("lift", 0);
        }

        IEnumerator StatueUp()
        {
            if (garageRide) yield break;
            BeginUnderRide(); var from = under; var spot = from.PlateSpot; StartCoroutine(BuildWay("underplate"));
            AirSounds.Under("stone", 0.6f); yield return Over(1.2f, t => SinkDoor(from.PlateSlab, spot, t));
            yield return Walk(spot, 6);
            AirSounds.Under("stone", 0.5f); yield return Over(1.3f, t => { SinkDoor(from.PlateSlab, spot, 1 - t); UnderTurn(180); });
            while (underWay == null || underWay.Unfinished) yield return null;
            Hop(underWay, underWay.Entry, 0, 0); FindWay(8); Underground = false; TakeDown(ref under);
            yield return Drum(-1, () => true);
            var at = PocketPet.Town.CapyAt; var inner = PocketPet.Town.CapyInner;
            ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.Grid = null; MochiAway = false; OpenStatue(1);
            You.Place(at, You.transform.eulerAngles.y - 90); Rig.Yaw -= 90; Rig.Bounds = Town.CamBounds; Rig.Focus = at; Rig.FollowTarget = You.transform; Rig.Snap();
            AirSounds.Under("stone", 0.6f); yield return Over(1.3f, t => SinkDoor(inner, at, t));
            yield return Walk(statue.Stand + Vector3.right * 0.8f, 7);
            yield return Over(1.2f, t => { SinkDoor(inner, at, 1 - t); });
            garageRide = false; doorArmed.Remove(statue); LeftUnder();
        }

        /// Only the ways you've used are on the map.
        void PinUnder()
        {
            Town.Pins.RemoveAll(p => p.label == "Under the capybara" || p.label == "Under the airport");
            if (FoundWay(8)) Town.Pins.Add((new Vector2(PocketPet.Town.CapyAt.x + 6, PocketPet.Town.CapyAt.z), Shapes.Hex("#5B3FA8"), "Under the capybara"));
            if ((Save.underWays & 7) != 0) Town.Pins.Add((new Vector2(300, 640), Shapes.Hex("#5B3FA8"), "Under the airport"));
        }
    }
}
