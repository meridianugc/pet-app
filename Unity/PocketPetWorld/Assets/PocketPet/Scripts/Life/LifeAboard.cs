using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Being inside a plane that's standing: up the stairs and in, along the aisle, into any seat, coffee from the galley, up the
    /// stair of the big one, and through the cockpit door into the pilot's seat, where you can start up and fly it.
    /// The plane, its cabin and its cockpit are made while you walk up to it and are gone again once you've left.
    public partial class Life
    {
        class CabinVisit
        {
            public Stood St; public Skylark Ship; public AirCabin C; public Vector3 Me; public float Yaw, Pitch, Eye, Steps; public AirCabin.Spot Seat; public bool Pit, Away, Air;
            public JetWay Way; public bool Aboard, Met;      // came down a jet bridge (LifeMaple.cs)
            public float Far, Near, Fov, Pushing; public int Finger = -99;
        }
        CabinVisit inCabin;
        /// Inside a plane, on your feet or in a seat, and not flying it.
        public bool InCabin => inCabin != null;
        /// Test tours walk with this instead of a thumb.
        Func<Vector2> aboardStick;

        // ---------- Made as you walk up ----------

        Skylark readyShip; AirCabin readyCabin; Stood readyFor; int readyStep; float readyDue;

        /// The full plane, a piece at a time: the outside, the cockpit, the cabin.
        void ReadyTick(Stood st)
        {
            if (readyFor != st) { DropReady(); readyFor = st; }
            if (st == null || readyStep >= 3 || Time.unscaledTime < readyDue) return; readyDue = Time.unscaledTime + 0.12f; Beyond.Prepare(Town); Airframe.DoorOpen = st.Con != null;
            if (readyStep == 0) { readyShip = Skylark.Build(transform, st.At, st.Yaw, st.Own == null && st.Lost == null ? AirSpec.Fitted(st.S.Id, new AirFit()) : st.S, st.Paint); readyShip.enabled = false; readyShip.gameObject.SetActive(false); }
            else if (readyStep == 1) { readyShip.SetMap(TownPicture()); readyShip.Close(true); }
            else readyCabin = readyShip.Air.Cabin(readyShip.transform);
            Airframe.DoorOpen = false; readyStep++;
        }

        void DropReady() { if (readyShip != null) FreePlane(readyShip.transform); readyShip = null; readyCabin = null; readyFor = null; readyStep = 0; }

        /// Gone, and its shapes with it.
        static void FreePlane(Transform t)
        {
            if (t == null) return; foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(t.gameObject);
        }

        // ---------- In and out ----------

        void StepAboard(Stood st)
        {
            if (inCabin != null || InPlane || fieldFlying || InCar || st == null) return;
            for (int i = 0; i < 4 && (readyFor != st || readyStep < 3); i++) { readyDue = 0; ReadyTick(st); }
            var ship = readyShip; var cabin = readyCabin; readyShip = null; readyCabin = null; readyFor = null; readyStep = 0;
            Hud.Dial?.Close(); You.ResetAll(); GoInside(st, ship, cabin); Sfx("ui_click_002", 0.3f);
            if (st.S.SitOnly) Buckle();
        }

        void GoInside(Stood st, Skylark ship, AirCabin c)
        {
            var o = inCabin = new CabinVisit { St = st, Ship = ship, C = c, Me = c.Start, Yaw = c.StartYaw, Eye = c.Start.y + c.Tall, Far = Rig.Cam.farClipPlane, Near = Rig.Cam.nearClipPlane, Fov = Rig.Cam.fieldOfView };
            if (st.T != null) st.T.gameObject.SetActive(false); ship.gameObject.SetActive(true); ship.enabled = true; ship.Close(true); c.T.gameObject.SetActive(true);
            AirSounds.Cabin(true); garageRide = true; You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.SetFight(true); Hud.Stick.Unlock(); offerShown = null; Greeter(st, c);
        }

        /// Somebody from your own cabin crew, across from the door, in your colors.
        void Greeter(Stood st, AirCabin c)
        {
            if (st.Own == null || !AirOn || st.S.SitOnly || Airline.Small(st.S)) return; var hands = Air.Crew(st.Own, 1); if (hands.Count == 0) return; float x = c.Start.x, side = c.Start.x <= 0 ? 1 : -1; foreach (var s in c.Strips) if (c.Start.z > s.Z0 - 0.05f && c.Start.z < s.Z1 + 0.05f && Mathf.Abs(s.Y1 - c.Start.y) < 0.3f) { float to = side > 0 ? s.X1 - 0.12f : s.X0 + 0.12f; if (Mathf.Abs(to - c.Start.x) > Mathf.Abs(x - c.Start.x)) x = to; }
            if (Mathf.Abs(x - c.Start.x) < 1.1f) return; var h = hands[UnityEngine.Random.Range(0, hands.Count)]; var who = Avatar.Spawn(c.T, h.look % 2 == 0 ? "Suit_Male" : "Suit_Female", h.look % 5, h.look / 7 % 6, Avatar.Dyed(Save.airline.hex), 1, h.name); who.transform.localPosition = new Vector3(x, c.Start.y, c.Start.z); who.transform.localRotation = Quaternion.Euler(0, -90 * side, 0); who.Play("idle"); if (UnityEngine.Random.value < 0.6f) NpcLine(who, h.mood < 40 ? Pick("Oh. It's you.", "Welcome aboard. I guess.") : Pick("Welcome aboard. Watch your head.", "She's all ready for you.", "Coffee's fresh. Don't ask how fresh.", "Morning, boss. Or evening. I've lost track.", "I saved you a window."), 3.5f);
        }

        /// The outside again: your feet on the ground at the bottom of the steps.
        void OffPlane()
        {
            var o = inCabin; if (o == null || o.Air) return; if (o.Way != null) { BackToTheHall(); return; } TripLeft(o.St); DropSeats(); CabinOver(); FreePlane(o.Ship.transform); var st = o.St; if (st.T != null) st.T.gameObject.SetActive(true);
            var foot = DockOf(st.Own) is MapleGates.Stand dock ? dock.Steps.at - dock.Steps.up * 0.8f : st.At + Quaternion.Euler(0, st.Yaw, 0) * (st.S.Foot + Vector3.left * 0.5f); if (st.S.SitOnly)
            {
                // Down off the wing, to the nearest ground clear of her.
                bool Clear(Vector3 p) => !Town.Solids.Exists(r => p.x > r.xMin - 0.3f && p.x < r.xMax + 0.3f && p.z > r.yMin - 0.3f && p.z < r.yMax + 0.3f); var from = foot; for (int i = 0; i < 96 && !Clear(foot); i++) foot = from + Quaternion.Euler(0, st.Yaw - 90 + (i % 2 == 0 ? 1 : -1) * (i % 12) * 15, 0) * Vector3.forward * (0.5f + i / 12 * 0.6f);
            }
            foot.y = PocketPet.Town.GroundY(foot.x, foot.z, st.At.y + 0.5f);
            You.gameObject.SetActive(true); You.Place(foot, st.Yaw - 90); doorLastPos = foot; if (st.Door != null) doorArmed.Remove(st.Door);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = foot; Rig.Yaw = st.Yaw - 90; Rig.Pitch = 20; Rig.Distance = 12; Rig.ShoulderFrom(st.Yaw - 90); Rig.Snap();
            if (!Shooting) Save.Write();
        }

        void CabinOver()
        {
            var o = inCabin; if (o == null) return; inCabin = null; AirSounds.Cabin(false); garageRide = false; Hud.SetFight(false); Rig.Cam.farClipPlane = o.Far; Rig.Cam.nearClipPlane = o.Near; Rig.Cam.fieldOfView = o.Fov; offer = null; offerShown = null;
        }

        // ---------- Every frame inside ----------

        void AboardTick()
        {
            var o = inCabin; if (o == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); if (o.Ship == null) { CabinOver(); You.gameObject.SetActive(true); return; } if (dt <= 0) return;
            Hud.SetFight(true); LookInside(o); var v = Hud.Busy ? Vector2.zero : aboardStick != null ? aboardStick() : Hud.Stick.Value; Rig.IgnoreFinger = Hud.Stick.Finger;
            // Push the stick for a moment and you're out of the seat.
            if (o.Seat != null || o.Pit) { o.Pushing = v.magnitude > 0.35f ? o.Pushing + dt : 0; if (o.Pushing > 0.25f && !o.St.S.SitOnly) GetUp(); }
            else if (v.sqrMagnitude > 0.004f)
            {
                var was = o.Me; o.Me = RoundThem(was, o.C.Step(o.Me, Quaternion.Euler(0, o.Yaw, 0) * new Vector3(v.x, 0, v.y) * dt * 1.9f)); float gone = (o.Me - was).magnitude; float beat = Mathf.Floor(o.Steps / 0.72f); o.Steps += gone; if (Mathf.Floor(o.Steps / 0.72f) != beat) Sfx("footstep_carpet_00" + (int)(beat % 5), 0.22f);
                WalkedOut(o, Quaternion.Euler(0, o.Yaw, 0) * new Vector3(v.x, 0, v.y)); if (inCabin == null) return;
            }
            o.C.Tick(dt, o.Seat != null || o.Pit ? new Vector3(0, -99, 0) : o.Me);
            // Your head: over your feet, or where the seat puts it.
            var t = o.Ship.transform; Vector3 head; float side = 0;
            if (o.Pit) { head = o.Ship.Eyes; o.Eye = head.y; }
            else if (o.Seat != null) { head = o.Seat.At + new Vector3(0, 1.17f, 0) + SeatLook(o.Seat) * 0.06f; o.Eye = head.y; }
            else { float up = o.Me.y + o.C.Tall + Mathf.Abs(Mathf.Sin(o.Steps / 0.72f * Mathf.PI)) * 0.022f; o.Eye = Mathf.Lerp(o.Eye, up, 1 - Mathf.Exp(-dt * 11)); head = new Vector3(o.Me.x, o.Eye, o.Me.z); side = Mathf.Sin(o.Steps / 0.72f * Mathf.PI) * 0.25f; }
            var cam = Rig.Cam; cam.transform.SetPositionAndRotation(t.TransformPoint(head), t.rotation * Quaternion.Euler(o.Pitch, o.Yaw, side)); cam.nearClipPlane = 0.05f; cam.fieldOfView = 64; Rig.Focus = t.TransformPoint(head); Rig.Yaw = t.eulerAngles.y + o.Yaw;
            BridgeTick(o); if (o.Way == null || o.Aboard) CabinHint(o);
        }

        /// A finger anywhere but on the stick or a button turns your head.
        void LookInside(CabinVisit o)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began && t.fingerId != Hud.Stick.Finger && !Hud.OverUi(t.position)) o.Finger = t.fingerId;
                if (t.fingerId != o.Finger) continue; if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { o.Finger = -99; continue; }
                float k = 130f / Mathf.Max(Screen.height, 1); o.Yaw = Mathf.Repeat(o.Yaw + t.deltaPosition.x * k + 180, 360) - 180; o.Pitch = Mathf.Clamp(o.Pitch - t.deltaPosition.y * k, -70, 70);
            }
        }

        /// Walking on through the door you came in by takes you down the steps.
        void WalkedOut(CabinVisit o, Vector3 way)
        {
            if (o.Air || veil > 0 || veilTo > 0) return; foreach (var s in o.C.Spots)
            {
                if (s.Kind != "out" && s.Kind != "hall" && s.Kind != "ramp") continue; var to = s.At - o.Me; if (Mathf.Abs(to.y) > 1) continue; to.y = 0; float far = to.magnitude; if (far > 1.7f) { o.Away = true; continue; }
                var door = Quaternion.Euler(0, s.Yaw, 0) * Vector3.forward; if (Vector3.Dot(way.normalized, door) < 0.75f) { o.Away = o.Away || far > 0.9f; continue; }
                if (o.Away && far < Mathf.Max(0.62f, s.Near - 0.35f)) { if (s.Kind == "ramp") ToTheRamp(); else OffPlane(); return; }
            }
        }

        static Vector3 SeatLook(AirCabin.Spot s) => s.Look.sqrMagnitude > 0.01f ? Flat(s.Look).normalized : Vector3.forward;

        /// The first time inside each kind of plane, a word about it.
        void CabinHint(CabinVisit o)
        {
            if (Save.planesSeen.Contains(o.St.S.Id)) return; Save.planesSeen.Add(o.St.S.Id); var c = o.St.S.Card; Hud.Say(o.St.S.SitOnly ? o.St.S.Name + ". Drag to look round, and start her up when you like." : o.St.S.Name + ", " + o.C.Seats + " seats. Walk about, sit down anywhere. The cockpit's up front.", Hud.Mint, 5);
        }

        void GetUp()
        {
            var o = inCabin; if (o == null) return;
            if (o.Pit) { foreach (var s in o.C.Spots) if (s.Kind == "pit") { o.Me = s.At; o.Me.y = s.At.y; } o.Yaw = 180; o.Pitch = 0; o.Away = true; }
            o.Me = OnTheAisle(o.C, o.Me); o.Pit = false; o.Seat = null; o.Pushing = 0; AirSounds.Under("cloth", 0.5f);
        }

        /// The nearest place to stand.
        static Vector3 OnTheAisle(AirCabin c, Vector3 at)
        {
            if (c.Floor(at.x, at.z, at.y, out float y)) return new Vector3(at.x, y, at.z); var best = c.Start; float low = 1e9f;
            foreach (var s in c.Strips) { float x = Mathf.Clamp(at.x, s.X0 + 0.01f, s.X1 - 0.01f), z = Mathf.Clamp(at.z, s.Z0 + 0.01f, s.Z1 - 0.01f), h = s.Y(z), far = (new Vector3(x, h, z) - at).sqrMagnitude; if (far < low) { low = far; best = new Vector3(x, h, z); } } return best;
        }

        /// Into the pilot's seat.
        void Buckle() { var o = inCabin; o.Pit = true; o.Seat = null; o.Yaw = 0; o.Pitch = 8; o.Pushing = 0; AirSounds.Under("cloth", 0.5f); }

        // ---------- The big button ----------

        MainAct CabinAct()
        {
            var o = inCabin; var st = o.St; if (veil > 0.5f) return new MainAct { Say = "", Off = true }; if (TroubleAct(o) is MainAct help) return help; bool board = trip != null && trip.St == st && trip.Boarding && !o.Air;
            if (o.Pit) { string no = FlyBlockMine(st); return new MainAct { Say = no == null ? board ? "Close the doors" : "Start up" : st.S.SitOnly ? "Climb out" : "Get up", Icon = no == null ? "airplane-departure" : "stop", Tap = () => { if (no == null) StartUp(); else { Toast(no, true); if (st.S.SitOnly) OffPlane(); else GetUp(); } } }; }
            if (o.Seat != null) return new MainAct { Say = "Get up", Icon = "stop", Tap = GetUp };
            var s = o.C.Best(o.Me, Quaternion.Euler(0, o.Yaw, 0) * Vector3.forward); if (s == null) return new MainAct { Say = "", Off = true };
            switch (s.Kind)
            {
                case "seat": case "bed": if (SitterAt(s) is Sitter mate) return new MainAct { Say = "Say hello", Icon = "waving-hand", Tap = () => TalkTo(mate) }; return new MainAct { Say = "Sit", Icon = "chair", Tap = () => { o.Seat = s; o.Pushing = 0; var l = SeatLook(s); o.Yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; o.Pitch = 2; AirSounds.Under("cloth", 0.5f); } };
                case "pit": if (o.Air) return new MainAct { Say = trip != null && trip.Crew ? "Take over" : "Take the controls", Icon = "pilot", Tap = TakeOver }; return new MainAct { Say = "Pilot's seat", Icon = "airplane", Tap = Buckle };
                case "out": if (o.Air) return new MainAct { Say = "", Off = true }; return new MainAct { Say = "Get off", Icon = "door", Tap = OffPlane };
                case "hall": return new MainAct { Say = "To the gate", Icon = "door", Tap = OffPlane };
                case "ramp": return new MainAct { Say = "To the ramp", Icon = "door", Tap = ToTheRamp };
                case "galley": return new MainAct { Say = "Coffee", Icon = "hot-beverage", Tap = () => CabinTreat("hot-beverage", Need.Hunger, 22, Need.Energy, 12, "Hot coffee, and a cookie from the drawer.") };
                case "bar": return new MainAct { Say = "Drink", Icon = "cocktail-glass", Tap = () => CabinTreat("cocktail-glass", Need.Fun, 24, Need.Social, 6, "Ice, lime, and a view over the wing.") };
                default: return new MainAct { Say = "Restroom", Icon = "toilet", Tap = () => CabinTreat("toilet", Need.Bladder, 100, Need.Hygiene, 8, "Smaller than home, but it works.") };
            }
        }

        float treatDue;
        void CabinTreat(string icon, Need a, float up, Need b, float more, string say)
        {
            if (Time.time < treatDue) return; treatDue = Time.time + 2.2f; Save.needs[(int)a] = Mathf.Min(100, Save.needs[(int)a] + up); Save.needs[(int)b] = Mathf.Min(100, Save.needs[(int)b] + more); if (icon == "toilet") AirSounds.Under("cloth", 0.5f); else Sfx("impactGlass_light_001", 0.35f); Hud.Say(say, Hud.Mint, 3);
        }

        // ---------- Flying her ----------

        /// The plane you're flying that's yours, leased, or out on a test flight; and its cabin.
        Stood flight; AirCabin flightCabin;

        string FlyBlockMine(Stood st) => st.Con != null && st.Own == null ? "She belongs to " + st.Paint.Name + ". They'd notice" : st.Own != null && AirAway(st.Own) ? "Your crew has her out on a trip" : fieldFlying ? "Something's already flying" : st.Own != null && st.Own.shopDay > Save.day ? "She's in the shop until day " + st.Own.shopDay : st.Own != null && st.Own.missed >= 2 ? "The bank has her locked until you catch up" : null;

        void TakeControls()
        {
            var o = inCabin; if (o == null || InPlane || fieldFlying) return; var st = o.St; if (st.Con != null) { OutToFly(); return; } if (FromTheGate(st)) return; var ship = o.Ship; var cabin = o.C; CabinOver();
            lentFree = false; TwinGone(); lentPlaneOut = planeOut; lentOut = true; planeOut = false; PlaneSolid(false); keptPlane = fieldPlane; if (keptPlane != null) keptPlane.gameObject.SetActive(false); if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(false);
            Unstand(st); flight = st; flightCabin = cabin; fieldPlane = ship.transform; Board(true); if (!InPlane) { flight = null; return; }
            OwnWays(); CheckStart(); if (st.S.Power != AirSpec.Drive.Tail && st.S.Power != AirSpec.Drive.Wing) PlayClip(CarSound.Clip("propstart"), 0.6f); flyFuel = st.Own != null ? st.Own.fuel : 1; FlyView1(true); if (st.Own != null) st.Own.land = ""; if (trip != null && trip.St == st) { TripStart(); return; } if (st.Own == null) Hud.Say("Twenty minutes, she says. Bring her back in one piece.", Hud.Mint, 4);
            Hud.Say("Pull up at " + Mathf.RoundToInt(flyer.LiftSpeed * FlightModel.ToKnots / 5) * 5 + " knots. She wants " + (st.S.Card.need * 1.094f).ToString("N0") + " yards of runway.", Hud.Mint, 6);
        }

        /// The cabin is only drawn when you look back into it.
        void FlightCabinTick() { if (inCabin != null || flightCabin == null || flightCabin.T == null) return; On(flightCabin.T.gameObject, flyCockpit && Mathf.Abs(flyLook) > 48); }

        /// Engines off. You're still in the pilot's seat: walk back through the cabin and off.
        void FlightDone()
        {
            CheckEnd(false, null); var st = flight; flight = null; var ship = flySky; var cabin = flightCabin; flightCabin = null; var p = flyer.Pos; float yaw = flyer.Yaw; ship.transform.SetParent(transform, true); ship.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            // The field's own plane stands where it stood.
            fieldPlane = null; PutKestrelAway(); if (fieldPlane != null) { PlaneSolid(true); if (planeOut) PlaneSpot(planeAt, planeAtYaw); else PlaneSpot(fieldPark, fieldParkYaw); } flySky = fieldPlane != null ? fieldPlane.GetComponent<Skylark>() : null;
            st.At = p; st.Yaw = yaw; if (st.Own != null) { st.Own.At = p; st.Own.yaw = yaw; st.Own.land = Abroad.Here != null ? Abroad.Here.Id : ""; st.Own.landDay = Save.day; st.Own.fuel = flyFuel; st.Own.flights++; st.Own.hours += flySince / 60; WornByFlying(st.Own); PlaneFlown(st.Own); }
            Stand(st); GoInside(st, ship, cabin); Buckle(); if (crewSeat != null) { inCabin.Pit = false; inCabin.Seat = crewSeat; inCabin.Yaw = crewYaw; crewSeat = null; } TripParked(); if (st.S.SitOnly && trip == null) StartCoroutine(OutWhenStopped(ship)); else ToTheGate(st);
        }

        /// Back in the pilot's seat with her in the air. If your crew had her, they slide over.
        void TakeOver() { if (trip != null && trip.Crew) { trip.Crew = false; landTo = null; Hud.Say("Your airplane, captain.", Hud.Mint, 2.5f); } BackToControls(); }

        IEnumerator OutWhenStopped(Skylark ship) { float t = 0; while (t < 1.6f && inCabin != null && inCabin.Ship == ship) { t += Time.deltaTime; yield return null; } if (inCabin != null && inCabin.Ship == ship && !InPlane) OffPlane(); }

        int WreckBill => lentFree ? 0 : flight != null ? 6000 + Mathf.RoundToInt(flight.S.Card.price * 0.0012f / 100) * 100 : 65000;
        /// She's wrecked: the shop has her for two days, and she comes home to her own stand.
        void Wrecked()
        {
            if (lentFree) return; if (flight == null) { Save.linerBackDay = Save.day + 2; return; }
            TripWrecked(); var st = flight; flight = null; flightCabin = null; if (st.Own != null) { st.Own.land = ""; st.Own.shopDay = Save.day + 2; st.Own.fuel = 1; st.Own.dents += 2; Log(st.Own, "Wrecked, and put back together."); } CheckEnd(false, null); st.Back = true;
        }
    }
}
