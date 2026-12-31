using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your airline's flights with you aboard. Sit down in the pilot's seat, pick a flight, wait while they board, and fly the
    /// whole of it: taxi, take off, up through the clouds, the aloft (or the autopilot and a walk through the cabin), and the
    /// landing. Or let your crew fly and take a seat in the back. Places in your own valley, Italy and Sweden you land at
    /// yourself and get out; at the far cities your first officer lands and turns her round, and the way home is yours.
    public partial class Life
    {
        class MyTrip
        {
            public Stood St; public OwnedPlane P; public AirRoute R; public AirTrip T; public bool Crew, Boarding, Up, Free; public float Clock, Mood = 1, Told; public int On, Seed, Said; public Strip From, To; public int End; public Vector3 Gate;
            /// The far end, or home again.
            public bool Back => T.there; public AirWorld.Port Goal => Back ? R.A : R.B; public AirWorld.Port Start => Back ? R.B : R.A; public bool Boxes => Airline.Freight(P.Spec); public int People => Boxes ? 0 : Back ? T.paxBack : T.paxOut;
        }
        MyTrip trip;

        /// A long way over the clouds: how much of it is done, and what's waiting at the end of it.
        class OverClouds { public float T, Long, Hit = -1; public bool Built = true, Ending, Quick; public Vector3 At = new Vector3(0, 1600, -15000); public Action Over; }
        OverClouds aloft;

        // ---------- Where things are ----------

        static string LandOfPort(string code) => code == "FCO" ? "italy" : code == "ARN" ? "sweden" : null;
        /// A runway you land on yourself, at home. Null for the cities only your crews go to.
        Strip StripOf(string code) { int i = code == "EAS" ? 0 : code == "MPL" ? 1 : code == "MSA" ? 2 : code == "PBC" ? 3 : -1; return i < 0 || Abroad.Here != null ? null : Strips()[i]; }
        /// The airport this spot belongs to, or nothing.
        string PortAt(Vector3 p)
        {
            if (Abroad.Here != null) { foreach (var o in AirWorld.Ports) if (LandOfPort(o.Code) == Abroad.Here.Id) return o.Code; return ""; }
            if (Town.FieldArea.Contains(new Vector2(p.x, p.z))) return "EAS"; var s = StripAt(p, 260); int i = s == null ? -1 : Strips().IndexOf(s); return i switch { 0 => "EAS", 1 => "MPL", 2 => "MSA", 3 => "PBC", _ => "" };
        }

        // ---------- In the pilot's seat ----------

        /// The key's in your hand: just take her up, or fly one of the airline's flights.
        void StartUp()
        {
            var o = inCabin; if (o == null) return; var st = o.St; if (st.Con != null) { OutToFly(); return; } var p = st.Own; string here = PortAt(st.At); if (p == null || !AirOn || here == "") { TakeControls(); return; }
            if (trip != null && trip.St == st) { if (trip.Boarding) { trip.Crew = false; ShutDoors(); } else TakeControls(); return; }
            if (p.trip != null && p.trip.mine && p.trip.there) { var r = Air.Route(p.trip.route); if (r != null) { SetTrip(new MyTrip { St = st, P = p, R = r, T = p.trip, Boarding = true, Seed = UnityEngine.Random.Range(1, 9999) }); return; } p.trip = null; }
            var can = new List<AirRoute>(); foreach (var r in Air.A.routes) if (r.from == here && Air.Cannot(st.S, r) == null) can.Add(r); if (can.Count == 0 || checkNext >= 0) { TakeControls(); return; }
            // The ones on her own wheel first, then whatever pays best.
            int Next(AirRoute r) { int low = 9999; foreach (var s in p.slots) if (s.route == r.id) low = Mathf.Min(low, (s.at - Air.Minute + 1440) % 1440); return low; }
            can.Sort((a, b) => { int x = Next(a), y = Next(b); return x != y ? x.CompareTo(y) : Air.Guess(st.S, b, Air.Minute, Air.Daily(b.id)).CompareTo(Air.Guess(st.S, a, Air.Minute, Air.Daily(a.id))); });
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Just fly", Sub = "Nobody in the back and nowhere to be.", Icon = "airplane", Pick = TakeControls } };
            for (int i = 0; i < Mathf.Min(7, can.Count); i++)
            {
                var r = can[i]; int full = Mathf.RoundToInt(Air.Fill(st.S, r, Air.Minute, Mathf.Max(1, Air.Daily(r.id)))), guess = Air.Guess(st.S, r, Air.Minute, Mathf.Max(1, Air.Daily(r.id))), due = Next(r); string land = LandOfPort(r.to);
                items.Add(new RadialDial.Item { Label = r.B.Name, Icon = PortIcon(r.B), Tag = (guess < 0 ? "-$" : "$") + Mathf.Abs(guess).ToString("N0"), Sub = "About " + full + " of " + Airline.Seats(st.S) + (Airline.Freight(st.S) ? " tons booked" : " seats sold") + (due < 1440 ? ", on her wheel at " + Clock(Mathf.RoundToInt(Air.Minute + due)) : "") + ". " + (r.B.Near ? "You land there and bring them back." : land != null ? "You land there yourself. Get out and stay a while." : "Your first officer turns her round there. The way home's yours."), Pick = () => WhoFlies(st, r) });
            }
            Hud.OpenDial("Where to?", items, new RadialDial.Options { Icon = "airplane-departure", Confirm = true });
        }

        static string PortIcon(AirWorld.Port p) => p.Code switch { "EAS" => "airplane", "MPL" => "airplane-arrival", "MSA" => "desert", "LAS" => "joker", "LAX" => "clapper-board", "DFW" => "cut-of-meat", "JFK" => "cityscape", "LHR" => "teacup-without-handle", "CDG" => "croissant", "BER" => "beer-mug", "FCO" => "classical-building", "DXB" => "office-building", "HND" => "fish", "SYD" => "person-surfing", "GIG" => "party-popper", "BKK" => "taxi", _ => p.Ski ? "snowflake" : p.Beach ? "beach-with-umbrella" : "world-map" };

        /// The captain's seat is yours. If she has a crew, they can have it.
        void WhoFlies(Stood st, AirRoute r)
        {
            var pilot = Air.Crew(st.Own, 0).Find(c => c.off <= Air.A.clock && c.course == 0); if (pilot == null || st.S.SitOnly) { Book(st, r, false); return; }
            Hud.OpenDial(r.B.Name, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Captain's seat", Sub = "You fly it, from here to the last yard.", Icon = "pilot", Pick = () => Book(st, r, false) },
                new RadialDial.Item { Label = "First class", Sub = pilot.First + " flies. You sit back, look out of the window and see how they treat people.", Icon = "wine-glass", Pick = () => Book(st, r, true) },
            }, new RadialDial.Options { Icon = PortIcon(r.B), Confirm = true });
        }

        void Book(Stood st, AirRoute r, bool crew)
        {
            if (inCabin == null || inCabin.St != st) return; var t = Air.Mine(st.Own, r); SetTrip(new MyTrip { St = st, P = st.Own, R = r, T = t, Crew = crew, Boarding = true, Seed = UnityEngine.Random.Range(1, 9999) });
            Hud.Say(crew ? "They're boarding. Pick any seat you like." : "They're boarding. Walk back and say hello, or close the doors when you're ready.", Hud.Mint, 4.5f); if (crew) { inCabin.Pit = false; GetUp(); }
        }

        void SetTrip(MyTrip t) { trip = t; t.On = 0; t.Clock = 0; TripHud(true); AirSounds.Chime(); offerScan = 0; }

        /// Whoever isn't aboard by now watches her leave.
        void ShutDoors()
        {
            var t = trip; if (t == null || !t.Boarding) return; int left = t.People - t.On; t.Boarding = false; if (left > 0) { if (t.Back) t.T.paxBack = t.On; else t.T.paxOut = t.On; t.T.rate -= Mathf.Min(0.9f, 0.15f + left / (float)Mathf.Max(1, Airline.Seats(t.St.S))); Hud.Say("You left " + left + " of them standing at the gate.", Hud.Coral, 3.5f); }
            Sfx("impactPlate_heavy_001", 0.4f); FolkSeats(); if (!t.Crew) TakeControls(); else CrewTakesHer();
        }

        /// Called when you walk off her or the day changes: nobody waits in a plane without a pilot.
        void TripLeft(Stood st)
        {
            var t = trip; if (t == null || t.St != st) return; DropSeats(); if (!t.T.there) { t.P.trip = null; Air.News("The " + t.St.S.Name + " to " + t.R.B.Name + " never left. The captain went for a walk."); Toast("You called the flight off. They're all getting off again."); } else if (t.Up) return; trip = null; TripHud(false);
        }

        // ---------- Every frame, wherever you are in it ----------

        void TripSeatTick(float dt)
        {
            var t = trip; if (t == null) return; t.Clock += dt;
            if (t.Boarding)
            {
                float all = Mathf.Clamp(5 + t.People * 0.06f, 5, 13); int was = t.On; t.On = Mathf.Min(t.People, Mathf.FloorToInt(t.People * Mathf.Clamp01(t.Clock / all) + 0.001f)); if (t.On != was && t.On % 4 == 0) Sfx("footstep_carpet_00" + UnityEngine.Random.Range(0, 5), 0.12f);
                if (t.On >= t.People && was < t.People) { AirSounds.Chime(); Hud.Say(t.Crew ? "Everybody's aboard. Sit down and we'll go." : "Everybody's aboard, captain.", Hud.Mint, 3); if (t.Crew && inCabin != null && inCabin.Seat != null) ShutDoors(); }
                else if (t.Crew && t.On >= t.People && inCabin != null && inCabin.Seat != null) ShutDoors();
            }
            SeatsTick(); TripHudTick(dt);
        }

        /// Engines running, in the air or on the ground, out in the real world.
        void TripTick(float dt)
        {
            var t = trip; if (t == null || flyer == null) return; var f = flyer; TripSeatTick(dt); if (trip == null) return;
            // How it feels in the back.
            float rough = Mathf.InverseLerp(36, 52, Mathf.Abs(f.Bank)) * 0.06f + Mathf.InverseLerp(1.5f, 2.3f, f.Load) * 0.12f + (f.OnGround ? 0 : Mathf.InverseLerp(0.55f, 0, f.Load) * 0.12f) + (f.Stalled ? 0.25f : 0); t.Mood = Mathf.Clamp01(t.Mood - rough * dt + (rough <= 0 && !f.OnGround ? 0.004f * dt : 0));
            if (rough > 0.09f && Time.time > t.Told) { t.Told = Time.time + 16; Hud.Say(Pick("Somebody back there just screamed.", "\"Captain, they're holding hands back here.\"", "A tray of drinks went down the aisle.", "\"Everything all right up front?\""), Hud.Coral, 2.6f); }
            if (!f.OnGround && !t.Up) { t.Up = true; t.Clock = 0; if (!t.Free) AirSounds.Chime(); }
            if (t.Up && t.To == null && !t.Free && !f.OnGround && veil <= 0 && Trouble == null)
            {
                // Through the ring in the sky, or high and far enough that it doesn't matter.
                var to = t.Gate - f.Pos; bool there = new Vector2(to.x, to.z).magnitude < 200 && Mathf.Abs(to.y) < 170 || t.From != null && Flat(f.Pos - t.From.Mid).magnitude > 1500 && f.Pos.y > flyGround + 210; if (there) { Sfx("ui_confirmation_002", 0.5f); LeaveTheValley(); }
            }
            GateTick(); RingsTick(); TroubleTick(dt);
        }

        /// The controls are yours and there are people behind you: where this leg starts and where it's going.
        void TripStart()
        {
            var t = trip; if (t == null || flyer == null) return; t.Up = false; t.To = null; t.Free = false; t.From = null; float low = 1e9f; foreach (var s in Strips()) { float d = Flat(s.Mid - flyer.Pos).magnitude; if (d < low) { low = d; t.From = s; } }
            var goal = Abroad.Here == null ? StripOf(t.Goal.Code) : null; if (goal != null && goal != t.From && !t.Crew) { t.To = goal; t.End = EasyEnd(goal); flyGo = Strips().IndexOf(goal); }
            else
            {
                // The gate stands off the end of the runway, up where the clouds start, on the side the place is.
                var way = t.From.Way(0); bool east = Mathf.DeltaAngle(0, t.Goal.Lon - t.Start.Lon) > 0; var mid = t.From.Mid + way * 1250 + new Vector3(way.z, 0, -way.x) * (east == (way.x > 0.5f || way.z > 0.5f) ? 260 : -260); if (Abroad.Here == null) { var w = Town.World; mid.x = Mathf.Clamp(mid.x, w.xMin, w.xMax + 380); mid.z = Mathf.Clamp(mid.z, w.yMin, w.yMax + 260); } t.Gate = mid + Vector3.up * 330; PutGate(t.Gate, way);
            }
            TripHud(true); Hud.Say(t.To != null ? t.Goal.Name + ", " + (t.Boxes ? (t.Back ? t.T.paxBack : t.T.paxOut) + " tons" : t.People.ToString()) + " aboard. It's a short one." : "Climb out and through the ring. " + t.Goal.Name + " is " + Hours(Air_(t)) + " away.", Hud.Mint, 5);
        }
        static int Air_(MyTrip t) => t.Back ? t.T.back : t.T.go;
        static string Hours(int minutes) => minutes < 60 ? minutes + " minutes" : minutes % 60 < 8 ? minutes / 60 + (minutes / 60 == 1 ? " hour" : " hours") : (minutes / 60f).ToString("0.0") + " hours";

        /// The end of a runway with less in front of it.
        int EasyEnd(Strip s)
        {
            float best = 1e9f; int end = s.Easy; for (int e = 0; e < 2; e++) { var d = s.Way(e); float need = 0; for (float back = 60, far = s.Long > 1000 ? 3200 : 1500; back <= far; back += 40) { var p = s.Aim(e) - d * back; p.y = 900; need = Mathf.Max(need, Mathf.Atan2(FlyFloor(p) + 24 - s.A.y, back) * Mathf.Rad2Deg * Mathf.InverseLerp(0, 260, back)); } if (e != s.Easy) need += 0.6f; if (need < best) { best = need; end = e; } } return end;
        }

        // ---------- Clouds, and what's on the other side ----------

        float veil, veilTo; Action veilMid; Func<bool> veilReady; Image veilArt; Text veilText; bool veilHold; float veilAt; string veilSay = "";

        /// Into white, something changes, and out again once it's ready.
        void Through(Action mid, Func<bool> ready = null, string say = "") { veilTo = 1; veilMid = mid; veilReady = ready; veilSay = say; veilAt = 0; }

        void VeilTick()
        {
            if (veil <= 0 && veilTo <= 0) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (veilArt == null) { veilArt = Ui.Panel("Cloud", Hud.Root, Color.white, false); veilArt.sprite = null; veilArt.raycastTarget = false; Ui.Stretch(veilArt.rectTransform); veilArt.rectTransform.SetAsFirstSibling(); veilText = Ui.Label("Where", veilArt.transform, "", 64, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(veilText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 260)); }
            veil = Mathf.MoveTowards(veil, veilTo, dt * (veilTo > veil ? 1.9f : 0.8f)); float night = FlyDark; var white = Color.Lerp(Shapes.Hex("#DCE4EC"), Shapes.Hex("#141B28"), night); veilArt.color = new Color(white.r, white.g, white.b, Mathf.SmoothStep(0, 1, veil)); veilText.text = veilSay; veilText.color = Color.Lerp(new Color(0.12f, 0.2f, 0.32f, veil), new Color(1, 1, 1, veil), night); On(veilArt.gameObject, veil > 0);
            if (veil >= 1 && veilTo >= 1) { if (veilMid != null) { var m = veilMid; veilMid = null; veilHold = true; veilAt = Time.unscaledTime; m(); } else if (Time.unscaledTime - veilAt > (veilSay == "" ? 0.35f : 1.9f) && (veilReady == null || veilReady() || Time.unscaledTime - veilAt > 14)) { veilTo = 0; veilHold = false; } }
        }

        /// Up through the clouds: the valley's gone, and it's a long blue afternoon.
        void LeaveTheValley()
        {
            var t = trip; if (t == null || aloft != null) return; string land = LandOfPort(t.Goal.Code); var to = LandOf(land); var c = new OverClouds { Long = Mathf.Clamp(34 + Air_(t) * 0.07f, 38, 84) * (t.R.B.Near ? 0.4f : 1), Quick = t.R.B.Near }; if (!t.R.B.Near) c.Hit = TroubleDue(); c.Over = t.Back || StripOf(t.R.B.Code) != null ? (Action)(() => ComeDown(t.Goal.Code)) : to != null ? (Action)(() => ComeAbroad(to)) : (Action)TurnedRound;
            Through(() =>
            {
                DropGate(); DropRings(); if (Abroad.Here != null) LeaveLand(); BeginCruise(c);
                if (to != null && !to.Built) { c.Built = false; DropHall(); StartCoroutine(BuildLand(to, () => c.Built = true)); }
            });
        }

        void BeginCruise(OverClouds c)
        {
            aloft = c; var f = flyer; f.Pos = c.At; f.Yaw = 90; f.Pitch = 2; f.Bank = 0; f.Gamma = 0; f.OnGround = false; f.Stalled = false; f.Shake = 0; f.FlapSetting = 0; f.FlapDeg = 0; f.V = Mathf.Min(f.TooFast * 0.86f, 150); f.Power = f.Lever = 0.62f; f.Load = 1; flyAuto = true; flyCamYaw = 90; flyLook = flyLookUp = 0; flyWorst = 0; flyBounces = 0; SkyOn(true); AirSounds.Cabin(true);
        }

        void EndCruise() { aloft = null; SkyOn(false); if (inCabin == null) AirSounds.Cabin(false); }

        /// Above it all. The plane stands still up here and the sky goes by.
        void CruiseTick(float dt)
        {
            var c = aloft; var f = flyer; float tt = Time.time; bool wait = Trouble != null || Hud.Busy; if (!wait) c.T += dt * (skipping ? 26 : 1); if (skipping && c.Hit >= 0 && c.T > c.Hit) { c.T = c.Hit; skipping = false; } if (c.T > c.Long) { c.T = c.Long; skipping = false; }
            float rough = airRough; f.Bank = Mathf.Sin(tt * 0.31f) * 1.6f + (Mathf.PerlinNoise(tt * 1.7f, 2) - 0.5f) * 26 * rough; f.Pitch = 2 + Mathf.Sin(tt * 0.23f) * 0.4f + (Mathf.PerlinNoise(3, tt * 1.9f) - 0.5f) * 13 * rough; f.Yaw = 90 + Mathf.Sin(tt * 0.12f) * 1.2f; f.Pos = c.At + Vector3.up * (Mathf.Sin(tt * 0.5f) * 0.5f + (Mathf.PerlinNoise(tt * 1.3f, 7) - 0.5f) * 9 * rough); flyShake = Mathf.MoveTowards(flyShake, rough * 0.8f, dt); f.Shake = rough;
            var t = fieldPlane; t.SetPositionAndRotation(f.Pos, Quaternion.Euler(-f.Pitch, f.Yaw, -f.Bank)); var s = flySky; s.Rpm = 2250 * (Trouble != null && Trouble.Dead ? 0.6f : 1); s.Knots = Airline.Legs(s.Air.S.Id).kmh * 0.54f; s.Feet = 3500; s.Heading = f.Yaw; s.Pitch = f.Pitch; s.Bank = f.Bank; s.Fuel = flyFuel; s.FlapDegrees = 0; s.Legs = false; s.Down = false; s.Throttle = f.Lever; s.Aileron = s.Elevator = s.Rudder = 0; s.Beam(false);
            SkyScroll(dt * Mathf.Lerp(90, 170, Mathf.InverseLerp(300, 900, Airline.Legs(s.Air.S.Id).kmh)) * (skipping ? 5 : 1)); Sky.Dip = 0.12f;
            if (inCabin != null) AboardTick(); else if (flyWatch != null) flyWatch(); else FlyCamera(dt); FlyEngine(dt); FlyHudTick(dt); if (trip != null) TripSeatTick(dt); TroubleTick(dt); if (!InPlane || aloft != c) return;
            if (c.Hit >= 0 && c.T >= c.Hit && Trouble == null && veilTo == 0 && !Hud.Busy) { c.Hit = -1; TroubleNow(); }
            if (c.T >= c.Long && c.Built && Trouble == null && !c.Ending && veil <= 0) { c.Ending = true; c.Over?.Invoke(); }
        }
        bool skipping; float airRough;

        /// Somewhere far off your first officer puts her down, they all change places, and you're over the clouds again.
        void TurnedRound()
        {
            var t = trip; Through(() =>
            {
                EndCruise(); AwayHours(t.T.go + t.T.turn); t.T.there = true; t.On = t.T.paxBack; FolkSeats(); var c = new OverClouds { Long = Mathf.Clamp(34 + t.T.back * 0.07f, 38, 84) * 0.8f, Hit = TroubleDue(), Over = () => ComeDown(t.R.from) }; BeginCruise(c); TripHud(true); Hud.Say(Pick("Wheels up again. " + t.T.paxBack + " aboard, and home's next.", "A quick turn. " + t.T.paxBack + " new faces in the back.", "Fueled, cleaned and " + t.T.paxBack + " aboard. Take us home, captain."), Hud.Mint, 4.5f);
            }, null, t.R.B.Name.ToUpper() + "\n<size=34>" + Hours(t.T.turn) + " on the ground</size>");
        }

        /// The airline's clock moves on while you're away, and a bit of your own day goes with it.
        void AwayHours(int minutes) { airQuiet = true; Air.Run(minutes); airQuiet = false; if (!Shooting) AddMinutes(minutes * 0.35f); }

        /// Out of the clouds over your own valley, lined up, the runway a mile ahead.
        void ComeDown(string code)
        {
            var t = trip; var s = StripOf(code); if (s == null && Abroad.Here == null) s = Strips()[1]; if (t != null) AwayHours(t.R.B.Near ? 5 : Air_(t)); bool small = t != null && t.Crew && s.Long < 1000;
            Through(() => { EndCruise(); if (t != null) { t.To = s; t.End = EasyEnd(s); } if (small) { SetDownAt(s); return; } LineUp(s, EasyEnd(s)); }, () => flyAir.Ready);
        }

        /// Placed on the way in: a mile out, gear down, first flaps, slow enough to land.
        void LineUp(Strip s, int end, float back = 1500)
        {
            var f = flyer; var d = s.Way(end); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad), high = back * glide; for (float b = 100; b <= back; b += 60) { var q = s.Aim(end) - d * b; q.y = 900; high = Mathf.Max(high, FlyFloor(q) + 45 - s.A.y); } var at = s.Aim(end) - d * back + Vector3.up * high;
            f.FlapSetting = 2; f.FlapDeg = 20; f.Pos = at; f.Yaw = s.Yaw(end); f.V = f.StallSpeed * 1.45f; f.Lever = f.Power = 0.42f; f.Gamma = 0; f.Pitch = 2; f.Bank = 0; f.OnGround = false; f.Stalled = false; f.Shake = 0; flyAloft = 30; flyCamYaw = f.Yaw; flyCam = at - d * 30 + Vector3.up * 8; flyWorst = 0; flyBounces = 0; flyGo = Mathf.Max(0, Strips().IndexOf(s)); flyAir.Follow(at, f.Velocity);
            bool crew = trip != null && trip.Crew; flyAuto = crew; landEnd = end; landTo = crew ? s : null; if (trip != null) { trip.Up = true; trip.To = s; trip.End = end; } PutRings(s, end); TripHud(trip != null); Wound(); if (!crew) { if (inCabin != null) BackToControls(); Hud.Say(Pick("Your airplane, captain. The runway's straight ahead.", "Autopilot's off. She's yours.", "There it is. Take us down."), Hud.Mint, 4); }
        }

        /// Too short a strip for a first landing with you in the back: they've done it by the time the cloud's gone.
        void SetDownAt(Strip s) { var f = flyer; f.Pos = s.Mid; f.Yaw = s.Yaw(0); f.V = 0; f.Lever = f.Power = 0; f.OnGround = true; f.Pitch = f.Bank = f.Gamma = 0; f.FlapSetting = 0; flyCamYaw = f.Yaw; flyAuto = false; if (trip != null) { trip.Up = true; trip.To = s; } LeavePlane(); }

        // ---------- Abroad ----------

        void ComeAbroad(Abroad.Land land)
        {
            var t = trip; if (t != null) AwayHours(Air_(t)); Through(() =>
            {
                EndCruise(); Abroad.Here = land; Save.abroad = land.Id; Abroad.UnloadAllBut(land); land.Root.gameObject.SetActive(true); Abroad.Sight = 1000; var s = Strips()[0]; int end = EasyEnd(s); var over = s.Aim(end) - s.Way(end) * 900; You.transform.position = over; Abroad.Stream(over, true); if (t != null) t.To = s; LineUp(s, end); Hud.Say(land.Hello + " " + land.Airport + " is dead ahead.", Hud.Mint, 5);
            }, null, CityOf(land.Id).ToUpper());
        }

        /// Out of a country again, up through its clouds.
        void LeaveLand() { Abroad.Here = null; Save.abroad = ""; Abroad.Sight = Abroad.ShowRadius; You.transform.position = Town.FieldStand; if (renting) ReturnRental(); Abroad.UnloadAllBut(null); Rig.Bounds = Town.CamBounds; }

        /// While you fly in another country its streets follow the plane.
        void FlyAbroadTick() { if (Abroad.Here == null || flyer == null || aloft != null) return; You.transform.position = flyer.Pos; }

        /// Walls and roofs there: what stops you on foot, about as tall as a house where nobody wrote down how tall.
        bool HitAbroad(Vector3 p)
        {
            var l = Abroad.Here; if (l == null) return false; var q = new Vector2(p.x, p.z); if (!l.hash.TryGetValue(Abroad.CellKey(q), out var list)) return false; float g = Abroad.H(p.x, p.z);
            foreach (var i in list) { var r = l.Solids[i]; if (!r.Contains(q) || r.width > 90 && r.height > 90) continue; float top = i < l.Tall.Count && l.Tall[i].y < 1e5f ? l.Tall[i].y : g + Mathf.Clamp(Mathf.Min(r.width, r.height) * 1.1f, 1.2f, 13), low = i < l.Tall.Count ? l.Tall[i].x : -1e6f; if (p.y > low && p.y < top) return true; } return false;
        }

        // ---------- Down ----------

        /// Slowed to a walk after touching down: they noticed how you did it.
        void TripLanded(Strip s, int score, float hard)
        {
            var t = trip; if (t == null || t.Free) return; DropRings(); float feel = Mathf.Clamp((score - 62) / 100f, -0.6f, 0.4f) + (t.Mood - 0.8f) * 0.8f - (hard > 2.6f ? 0.5f : 0); if (t.Crew) feel *= 0.3f; t.T.rate += feel * 0.6f; if (t.Crew) { Hud.Say(Pick("Welcome to " + t.Goal.Name + ".", "A few people clap. Your captain waves without turning round."), Hud.Mint, 3); return; }
            if (score >= 85) { int tip = Mathf.Max(20, t.People * UnityEngine.Random.Range(2, 7) + UnityEngine.Random.Range(0, 60)); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.35f); Earn(tip, Pick("They clapped, and passed a hat", "Tips from the cabin", "Somebody left this for the captain")); }
            else if (hard > 2.6f) Hud.Say(Pick("Three overhead bins came open. Nobody's clapping.", "\"Did we land, or were we shot down?\"", "That one's going to need a mechanic."), Hud.Coral, 3.5f);
        }

        /// Engines off. If this is where they were going, they get off; if it's home, that was the flight.
        void TripParked()
        {
            var t = trip; if (t == null) return; DropRings(); DropGate(); flyAuto = false; if (!t.Up) { t.Boarding = false; TripHud(true); return; }
            string here = PortAt(t.St.At); t.Up = false; bool right = here == t.Goal.Code;
            if (right && !t.Back)
            {
                t.T.there = true; if (t.P.hid > 0) StampCome(t.St); Air.There(t.P, t.T); if (Abroad.Here != null) { t.P.land = Abroad.Here.Id; t.P.landDay = Save.day; } t.Boarding = true; t.On = 0; t.Clock = -2.5f; t.Mood = 1; t.Seed++; FolkSeats(); TripHud(true); Sfx("ui_confirmation_002", 0.5f);
                Hud.Say(Pick(t.Goal.Name + ". They're getting off. The ones going home are at the gate.", "\"Thank you, captain.\" \"Thank you.\" \"Thank you, captain.\"") + (Abroad.Here != null ? " Stay as long as you like, she'll wait." : ""), Hud.Mint, 5); if (!Shooting) Save.Write(); return;
            }
            FinishTrip(right ? null : here);
        }

        /// The money and what they thought of it. where: somewhere they didn't buy a ticket to.
        void FinishTrip(string where)
        {
            var t = trip; if (t == null) return; trip = null; DropSeats(); TripHud(false); int purse = Air.A.purse; float stars = t.T.rate;
            if (where != null) { t.T.rate -= where == "" ? 1.3f : t.Free ? 0.1f : 0.8f; if (!t.T.there) { t.T.paxBack = 0; if (!t.Free) t.T.paxOut /= 2; } Hud.Say(where == "" ? "There's no gate out here. Buses are coming for them." : "Not where they were going. The airline puts them all on a bus and says sorry.", Hud.Gold, 5); }
            t.P.trip = null; t.P.fuel = 1; Air.Finish(t.P, t.T); int took = Air.A.purse - purse; Toast(t.R.B.Name + " and back  ·  " + (took < 0 ? "-$" : "+$") + Mathf.Abs(took).ToString("N0") + " for " + AirName + "  ·  " + t.T.rate.ToString("0.0") + " stars"); Log(t.P, "You flew her to " + (t.T.there ? t.R.B.Name + " and back." : t.R.B.Name + ", nearly.")); Sfx("jingle_money", 0.5f); GainXp(Skill.Driving, 60); if (!Shooting) Save.Write();
        }

        /// She went down with people aboard.
        void TripWrecked()
        {
            var t = trip; if (t == null) return; trip = null; DropSeats(); TripHud(false); DropRings(); DropGate(); t.P.trip = null; t.P.land = ""; Air.A.stars = Mathf.Max(1, Air.A.stars - 0.9f); Air.A.fame *= 0.6f; Air.A.purse = Mathf.Max(0, Air.A.purse - 200 * t.People); Air.News("The " + t.St.S.Name + " to " + t.R.B.Name + " went down. Everybody got out."); foreach (var c in Air.A.crew) if (c.plane == t.P.tail) c.mood = Mathf.Max(0, c.mood - 25);
        }

        /// Left out there while you went home some other way: after a night your crew brings her back.
        void PlanesFromAbroad()
        {
            foreach (var p in Save.planes)
            {
                if (p.trip == null && p.land == "" || flight != null && flight.Own == p || inCabin != null && inCabin.St.Own == p) continue; bool mine = p.trip != null && p.trip.mine && p.trip.there; if (p.land == "" && !mine || p.land != "" && (Abroad.Here != null && Abroad.Here.Id == p.land || p.landDay >= Save.day)) continue; if (p.land == "" && trip != null && trip.P == p && Flat(p.At - You.transform.position).magnitude < 600) continue;
                p.land = ""; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; p.fuel = 1; var st = stood.Find(x => x.Own == p); if (st != null) { Unstand(st); st.At = p.At; st.Yaw = p.yaw; } stoodFor = null; if (trip != null && trip.P == p) { trip = null; TripHud(false); } if (mine) { var t = p.trip; p.trip = null; t.rate -= 0.3f; Air.Finish(p, t); } Notify("fromabroad" + p.tail + Save.day, "Hank", "Sent a crew out for the " + p.Spec.Name + " you left behind. She's on Fleet Row again.", null, null, 6);
            }
        }

        // ---------- The crew van ----------

        Transform vanHere, vanThere; Thing vanBack; string vanFor;
        /// Between a plane you landed abroad and the front of the terminal.
        void VanTo(Vector3 at, float yaw) => Through(() => { You.ResetAll(); at.y = PocketPet.Town.GroundY(at.x, at.z, 50); You.Place(at, yaw); Rig.Focus = at; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(at, true); PlayClip(CarSound.Any("door"), 0.5f); });

        float vanDue;
        void VanTick(Vector3 me)
        {
            if (Time.unscaledTime < vanDue) return; vanDue = Time.unscaledTime + 0.5f; Stood mine = null; var l = Abroad.Here; if (l != null && !InPlane) foreach (var st in stood) if (st.Own != null && st.Own.land == l.Id) mine = st; string key = mine == null ? null : l.Id + mine.Own.tail; if (key == vanFor) return; vanFor = key; if (vanHere != null) Destroy(vanHere.gameObject); if (vanThere != null) Destroy(vanThere.gameObject); if (vanBack != null) Destroy(vanBack.gameObject); vanHere = vanThere = null; vanBack = null; if (mine == null) return;
            Transform Van(Vector3 at, float yaw) { var g = new GameObject("Crew van").transform; g.SetParent(transform, false); at.y = PocketPet.Town.GroundY(at.x, at.z, 50); g.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Catalog.Spawn(g, new[] { "van" }, at, yaw, new Vector3(0, 0, 5)); return g; }
            var q = Quaternion.Euler(0, mine.Yaw, 0); vanHere = Van(mine.At + q * new Vector3(mine.S.Half + 7, 0, mine.S.NoseD + 4), mine.Yaw + 30); var a = Quaternion.Euler(0, l.ArriveYaw, 0); var by = l.Arrive + a * new Vector3(6, 0, 3); vanThere = Van(by, l.ArriveYaw + 90); var back = mine;
            vanBack = MtnSpot("crewvan", "Crew van", l.Arrive + a * new Vector3(3.6f, 0, 2), l.ArriveYaw + 60, V3(2.4f, 2.2f, 2.4f)); vanBack.Add(new Act { Name = "Back to your plane", Minutes = 0, Dial = true, OnDone = x => { if (renting) ReturnRental(); x.VanTo(back.At + Quaternion.Euler(0, back.Yaw, 0) * (back.S.Foot + new Vector3(-3, 0, 1)), back.Yaw + 90); } });
        }

        // ---------- Your crew flies ----------

        void CrewTakesHer()
        {
            var t = trip; var o = inCabin; if (o == null) return; var seat = o.Seat; float yaw = o.Yaw; Through(() =>
            {
                if (trip != t || inCabin == null) return; if (seat == null) seat = inCabin.C.Spots.Find(x => x.Kind == "seat"); TakeControls(); if (!InPlane) return; ToTheRunway(); flyAuto = true; WalkCabin(); if (inCabin != null && seat != null) { inCabin.Pit = false; inCabin.Seat = seat; inCabin.Yaw = yaw; } PlayClip(AirSounds.Clip("cabin_takeoff"), 0.5f);
            }, () => flyAir != null && flyAir.Ready);
        }

        /// The tug and the taxi done for you: standing at the end of the runway, ready to go.
        void ToTheRunway()
        {
            var f = flyer; if (f == null) return; Strip s = trip != null && trip.From != null ? trip.From : null; if (s == null) { float low = 1e9f; foreach (var x in Strips()) { float d0 = Flat(x.Mid - f.Pos).magnitude; if (d0 < low) { low = d0; s = x; } } } var d = s.Way(0); var at = s.A + d * (flySky.Big ? flySky.Air.S.Length * 0.8f + 4 : 10); f.Pos = at; f.Yaw = s.Yaw(0); f.V = 0; f.Lever = f.Power = 0; f.OnGround = true; f.Pitch = f.Bank = f.Gamma = 0; f.FlapSetting = 1; flyCamYaw = f.Yaw; flyCam = at - d * 30 + Vector3.up * 6; flyPaved = s.Paved; flyAir.Follow(at, Vector3.zero);
        }

        // ---------- Out of the seat with the engines running ----------

        bool flyAuto; Strip landTo; int landEnd;
        bool CanWalk => InPlane && flight != null && flightCabin != null && !flight.S.SitOnly && flyAuto && !flyCrashed && inCabin == null && !flyer.OnGround;

        void WalkCabin()
        {
            if (!InPlane || flight == null || flightCabin == null || flight.S.SitOnly || inCabin != null) return; if (flyUi != null) flyUi.gameObject.SetActive(false); GoInside(flight, flySky, flightCabin); inCabin.Air = true; Buckle(); GetUp(); if (aloft == null) AirSounds.Cabin(true); offerScan = 0;
        }

        void BackToControls()
        {
            if (inCabin == null || !InPlane) return; CabinOver(); Hud.SetFight(true); Rig.Mode = CameraRig.View.Scope; Rig.Cam.farClipPlane = FlyView; if (flyUi != null) flyUi.gameObject.SetActive(true); flySky.Close(true); FlyView1(true); if (aloft != null) AirSounds.Cabin(true);
        }

        /// The autopilot: it can roll, climb, hold a height and a heading, and (for your crew) land. The stick and the lever are its answer.
        Vector2 AutoStick(float dt)
        {
            var f = flyer; Vector2 hand = Vector2.zero; float Turn(float yaw) => Mathf.Clamp(Mathf.DeltaAngle(f.Yaw, yaw) / 25, -1, 1);
            if (landTo != null)
            {
                var s = landTo; int e = landEnd; var d = s.Way(e); var over = new Vector3(d.z, 0, -d.x); var r = s.Aim(e) - f.Pos; float slow = f.StallSpeed, glide = Mathf.Tan(s.Glide[e] * Mathf.Deg2Rad), away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), high = s.A.y + Mathf.Max(0, away) * glide - f.Pos.y, reach = Mathf.Clamp(slow * 2.8f, 60, 170); if (LandsHerself && !(trip != null && trip.Crew) && !f.OnGround && away < 760 && away > 0 && (high < -110 || Mathf.Abs(side) > 30 + away * 0.08f || away < 320 && (f.V > slow * 2.1f || high < -45))) { landTo = null; Hud.Say(Pick("Too high, too fast. She's going round.", "She didn't like that one. Going round."), Hud.Gold, 3); f.FlapSetting = 1; f.Lever = 1; hand.y = 0.4f; return hand; } if (away < 900) f.FlapSetting = 3; else if (LandsHerself && away < 2200 && f.V < slow * 1.6f) f.FlapSetting = 2; else if (away > 1500) f.FlapSetting = 1; float lean = 12, pull = 0.8f; if (LandsHerself && away > 900 && !f.OnGround) { lean = Mathf.Acos(Mathf.Clamp(1 - Mathf.Abs(side) / (Bend(f.V) * 1.5f), 0.55f, 1)) * Mathf.Rad2Deg; pull = 0.25f; float floor = -9999; var turn = Quaternion.Euler(0, s.Yaw(e) + Mathf.Clamp(-side * pull, -lean, lean), 0) * Vector3.forward; for (float a = 130; a <= 1170; a += 130) foreach (var way in new[] { Flat(f.Forward), turn }) { var p = f.Pos + way * a; var q = s.Aim(e) - p; float left = q.x * d.x + q.z * d.z; if (left > 700) floor = Mathf.Max(floor, FlyFloor(p) + Over(left)); } if (floor - f.Pos.y > high) { high = floor - f.Pos.y; if (high > 0) { f.FlapSetting = 1; hand.x = Turn(turn.x == 0 && turn.z == 0 ? f.Yaw : Quaternion.LookRotation(turn).eulerAngles.y); f.Lever = Mathf.Clamp(0.75f + (slow * 1.45f - f.V) * 0.06f, 0.1f, 1); hand.y = Mathf.Clamp(high / 60, 0, 0.65f); return hand; } } }
                hand.x = Turn(s.Yaw(e) + Mathf.Clamp(-side * pull - Vector3.Dot(f.Drift, over) * 0.9f, -lean, lean)); if (f.OnGround) { f.Lever = 0; hand.y = 0; } else if (f.Pos.y - s.A.y < 8 && away < reach) { f.Lever = 0; hand.y = 0.6f; } else { f.Lever = Mathf.Clamp(0.33f + (slow * 1.2f - f.V) * 0.05f + Mathf.Clamp(high, -60, 60) * 0.01f, 0, 1); hand.y = Mathf.Clamp((-s.Glide[e] + high * 0.35f) / 15, -0.95f, 0.4f); } return hand;
            }
            if (f.OnGround)
            {
                var s = trip?.From ?? StripAt(f.Pos, 60); if (s == null) { flyAuto = false; return hand; } int e = Mathf.Abs(Mathf.DeltaAngle(f.Yaw, s.Yaw(0))) < 90 ? 0 : 1; var d = s.Way(e); var over = new Vector3(d.z, 0, -d.x); var r = f.Pos - s.A; float side = r.x * over.x + r.z * over.z; f.FlapSetting = 1; f.Lever = 1; hand.x = Turn(s.Yaw(e) + Mathf.Clamp(-side * 0.9f, -7, 7)); hand.y = f.V > f.LiftSpeed ? 0.8f : 0; return hand;
            }
            // Level and straight for where you're going, over whatever's in the way.
            Vector3 to = trip != null && trip.To == null && !trip.Free ? trip.Gate : trip != null && trip.To != null ? trip.To.Aim(trip.End) - trip.To.Way(trip.End) * 1300 : GoStrip.Mid; bool herself = AutoGoal(out var goalStrip, out int goalEnd), nearIt = false; var flat = Flat(to - f.Pos); float goal = Mathf.Max(300, flyGround + 170), yaw = flat.magnitude > 60 ? Quaternion.LookRotation(flat).eulerAngles.y : f.Yaw; if (herself) yaw = AutoYaw(goalStrip, goalEnd, out nearIt); for (float a = 200; a < 1000; a += 200) goal = Mathf.Max(goal, FlyFloor(f.Pos + Flat(f.Forward) * a) + 150);
            float up = f.Pos.y - flyGround; if (up > 60) f.FlapSetting = nearIt && f.V < f.StallSpeed * 2.3f ? 1 : 0; hand.x = up < 90 ? 0 : Turn(yaw) * (nearIt ? 1 : 0.8f); hand.y = Mathf.Clamp((goal - f.Pos.y) / 60, -0.5f, up < 120 ? 0.6f : 0.5f); f.Lever = f.Pos.y < goal - 40 && (!nearIt || f.V < f.StallSpeed * 1.6f) ? 1 : Mathf.Clamp(0.55f + ((nearIt ? f.StallSpeed * 1.45f : f.TooFast * 0.68f) - f.V) * 0.04f, nearIt ? 0 : 0.1f, 1); return hand;
        }

        void AutoOn(bool on)
        {
            if (flyer == null || trip != null && trip.Crew) return; if (on && (flyer.OnGround || flyer.Pos.y - flyGround < 60)) { Toast("Get her up to 200 feet first.", true); return; } if (!on && aloft != null) return; flyAuto = on; landTo = null; Sfx("ui_click_002", 0.5f); Hud.Say(on ? "Autopilot's got her." : "She's yours.", Hud.Mint, 1.8f);
        }

        /// Called every frame she's flown for real: when the autopilot hands her over, and when your crew has her down.
        void AutoTick()
        {
            if (!flyAuto || flyer == null) return; var f = flyer; var t = trip;
            if (t != null && t.Crew) { if (landTo != null && f.OnGround && f.V < 0.4f && t.Up) { landTo = null; flyAuto = false; var to = t.To; var st = t.St; Through(() => { if (!InPlane || trip != t) return; if (Abroad.Here == null && t.Back) { var home = HomeOf(t.P); if (BaseOf(t.P) == "EAS" && FieldSpot(t.P) is (Vector3, float) spot) home = spot; if (PortAt(home.at) == PortAt(f.Pos)) { f.Pos = home.at; f.Yaw = home.yaw; } } LeavePlane(); }); } return; }
            if (AutoLands()) return; if (f.OnGround) { flyAuto = false; return; } if (inCabin == null && Mathf.Abs((flyStick != null ? flyStick() : Hud.Stick.Value).magnitude) > 0.6f) { AutoOn(false); return; }
            var s = t != null ? t.To : GoStrip; if (s != null && Flat(s.Mid - f.Pos).magnitude < s.Long / 2 + 900) { flyAuto = false; if (inCabin != null) BackToControls(); Hud.Say(Pick("Runway's close. Your airplane.", "Autopilot's off. She's yours."), Hud.Gold, 3); Haptics.Hit(0.4f); }
        }
    }
}
