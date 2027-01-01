using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Flying. Buy a ticket in the Travel app or at the desks, check in, go through security
    /// (with a stash in your bag that's a gamble), find your gate, board, walk down the aisle
    /// to your own seat and sit. Then the flight plays out: the takeoff roll on the real
    /// runway, the climb, the cruise over a sea of clouds (sleep, eat, a movie), and the
    /// landing on the runway abroad. The country builds itself while you're in the air. You
    /// step off at the gate, show your passport, grab your bag and walk out into the city.
    /// The way home is the same in reverse. Mochi stays home with the neighbor.
    public partial class Life
    {
        public static readonly int[] Fares = { 640, 2200, 5800 };
        static readonly string[] FareNames = { "Economy", "Business", "First" };
        public const bool SwedenOpen = true;

        Workplace cabin;
        readonly Dictionary<string, Workplace> airAbroad = new Dictionary<string, Workplace>();
        Workplace airIn;              // the terminal you're standing in
        bool flying, boarded, arriving, renting, skipFlight;
        Car rentHome, rental;
        Jet showJet; float showJetClock = 20, showJetT;
        RectTransform flightUi; Text flightInfo;
        Transform clouds;

        Abroad.Land LandOf(string id) => string.IsNullOrEmpty(id) ? null : Abroad.Lands.Find(l => l.Id == id);
        string AirportName(string id) => string.IsNullOrEmpty(id) ? "Maple International" : LandOf(id).Airport;
        static string CityOf(string id) => EuroCity.Of(id) != null ? EuroCity.Of(id).Name : id == "italy" ? "Rome" : id == "sweden" ? "Stockholm" : id == "norrland" ? "Kiruna" : id == "west" ? "Santa Monica" : "Maple City";
        static string CountryOf(string id) => Nations.In(id)?.Own ?? (id == "west" ? "California" : "home");

        /// Every door that's been given a purpose in a country abroad.
        static Dictionary<string, Aurelia.DoorSpot> DoorsOf(string land) => EuroCity.Of(land)?.Doors ?? (land == "sweden" ? Norrhamn.Doors : land == "norrland" ? Norrland.Doors : Aurelia.Doors);

        static float FlightHours(string a, string b)
        {
            if (a == b) return 0;
            bool hasHome = a == "" || b == "";
            float km = Nations.Km(a, b);
            return hasHome ? km / 980 + 0.7f : km / 850 + 0.5f;
        }

        static string HoursText(float h) { int m = Mathf.RoundToInt(h * 60); return (m / 60) + "h " + (m % 60).ToString("00") + "m"; }
        static int Fare(string a, string b, int cls) => (a != "" && b != "") ? Mathf.RoundToInt(Fares[cls] / 3f * Mathf.Clamp(Nations.Km(a, b) / 1980, 0.35f, 1.4f)) : Fares[cls];

        string MySeat
        {
            get
            {
                int f = Save.ticketFlight;
                if (Save.ticketClass == 2) return "2C";
                if (Save.ticketClass == 1) return "3D";
                return (8 + f % 16) + (f % 2 == 0 ? "C" : "D");
            }
        }

        string FlightCode => (Nations.In(Save.ticketFrom)?.Fly ?? "MA") + " " + Save.ticketFlight;

        // ---------- Setting up ----------

        void SetUpAirport()
        {
            Workplace.NextAir = null;
            cabin = Workplace.Build(transform, "cabin", new Vector3(5700, 0, 30));
            WireCabin();

            SetUpSummit(); SetUpUnder();
            SetUpCityTrain();
            // Every door you can see from the street is a door: the three on the plaza, and the
            // numbered ones along both Arrivals curbs (0 west, 1 east). You walk in through the doors
            // on that side of the hall, and come back out of the one you used.
            foreach (var x in new[] { 0f, -9f, 9f })
            {
                var stand = PocketPet.Town.TerminalStand + new Vector3(x, 0, 0);
                TerminalDoorway(PocketPet.Town.TerminalDoor + new Vector3(x, 0, 0), stand, 0, "Maple International", l =>
                {
                    l.plazaOut = stand; l.curbOut[0] = PocketPet.Town.CurbDoors[0].stand; l.curbOut[1] = PocketPet.Town.CurbDoors[1].stand;
                    l.EnterTerminal(l.airHome, l.airHome.Entry, 0);
                });
            }
            foreach (var (at, stand, face, number) in PocketPet.Town.CurbDoors)
            {
                int side = face == 90 ? 0 : 1;
                TerminalDoorway(at, stand, face, "Maple International · Door " + number, l =>
                {
                    l.plazaOut = null; l.curbOut[side] = stand; l.curbOut[1 - side] = PocketPet.Town.CurbDoors[1 - side].stand;
                    var into = l.airHome.CurbExits[side];
                    l.EnterTerminal(l.airHome, Flat(into.Stand), into.Face + 180);
                });
            }

            if (!string.IsNullOrEmpty(Save.abroad)) StartCoroutine(ResumeAbroad());
        }

        void TerminalDoorway(Vector3 at, Vector3 stand, float face, string title, Action<Life> enter)
        {
            var g = new GameObject("Terminal door");
            g.transform.SetParent(Town.transform, false);
            g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, face, 0));
            var t = g.AddComponent<Thing>();
            t.Id = "terminaldoor"; t.Title = title; t.Stand = stand; t.Face = face;
            var box = g.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.4f, 0.1f); box.size = new Vector3(4.4f, 2.8f, 0.8f);
            t.Add(new Act { Name = "Go inside", Minutes = 0, Blocked = s => s.wanted > 0 ? "Lose the police first" : null, OnDone = enter });
            t.Add(new Act { Name = "Buy a plane ticket", Minutes = 0, OnDone = l => l.TicketMenu() });
        }

        Workplace.AirStyle StyleFor(string id) => (Nations.PortOf(id) ?? Nations.Ports[0]).Style;

        Workplace TerminalFor(string id)
        {
            if (id == "") return airHome;
            if (airAbroad.TryGetValue(id, out var w)) return w;
            WarmTerminal(id, false); w = airComing; airComing = null;
            w.FinishBuilding(); WireTerminal(w, id);
            return airAbroad[id] = w;
        }

        /// The terminal abroad you're about to need, going up a piece at a time while you're still in the air.
        Workplace airComing; string airComingTo;

        void WarmTerminal(string id, bool some = true)
        {
            if (id == "" || airAbroad.ContainsKey(id)) return;
            if (airComing != null && airComingTo == id) { if (some) airComing.BuildSome(); return; }
            if (airComing != null) Destroy(airComing.gameObject);
            // Only the terminal you left from and the one you're going to stand.
            if (airAbroad.Count > 1) foreach (var old in new List<string>(airAbroad.Keys)) if (old != Save.abroad && airAbroad[old] != airIn) { Destroy(airAbroad[old].gameObject); airAbroad.Remove(old); }
            Workplace.NextAir = StyleFor(id);
            int i = Mathf.Max(0, Nations.Ports.FindIndex(p => p.Land == id));
            airComingTo = id; airComing = Workplace.Build(transform, "airport", new Vector3(i < 2 ? 5350 + i * 150 : 10000 + i * 150, 0, 30));
            Workplace.NextAir = null;
        }

        void WireTerminal(Workplace w, string where)
        {
            w.AirExit.Add(new Act { Name = "Go outside", Minutes = 0, Blocked = s => arriving ? "Show your passport first" : null, OnDone = l => { l.terminalOut = l.plazaOut; l.LeaveTerminal(); } });
            if (w.Upper == null) w.ArriveDoor.Add(new Act { Name = "Go outside", Minutes = 0, Blocked = s => arriving ? "Show your passport first" : null, OnDone = l => l.LeaveTerminal() });
            if (w.Upper != null) WireHall(w);
            var desks = new List<Thing> { w.Kiosk }; if (w.Desks.Count > 0) desks.AddRange(w.Desks); else desks.Add(w.CheckIn);
            foreach (var desk in desks)
            {
                desk.Add(new Act { Name = "Check in", Minutes = 2, Line = desk == w.Kiosk ? null : "Here's my passport.",
                    Blocked = s => s.ticketTo == s.ticketFrom ? "Buy a ticket first" : s.ticketFrom != s.abroad ? "That ticket leaves from " + AirportName(s.ticketFrom) : s.checkedIn ? "You're checked in. Gate " + MyGate : null,
                    OnDone = l => l.CheckInNow() });
                desk.Add(new Act { Name = "Buy a ticket", Minutes = 0, OnDone = l => l.TicketMenu() });
            }
            w.Security.Add(new Act { Name = "Go through security", Minutes = 3, Line = "Shoes off, laptop out.", Anim = "pickup", Loop = false,
                Blocked = s => arriving ? "Head to passport control" : !s.checkedIn && where != "" ? "Check in at the desks first" : gunOut ? "Holster your gun first. Your guns go in your checked bag." : null,
                OnDone = l => l.ScreenBags(w) });
            w.BackToCheckIn.Add(new Act { Name = "Leave", Minutes = 0, Blocked = s => arriving ? "Show your passport first" : null, OnDone = l => { l.Save.cleared = false; l.You.ResetAll(); l.You.Place(w.LandsideIn, 180); } });
            w.Passport.Add(new Act { Name = "Show your passport", Minutes = 1, Line = "Here you go.", Blocked = s => arriving ? null : "This line is for arriving passengers", OnDone = l => l.PassportDone(w, where) });
            w.BagClaim.Add(new Act { Name = "Grab your bag", Minutes = 2, Anim = "pickup", Loop = false, Line = "That's mine!", Done = "Got your bag. The exit's on your left." });
            WireShops(w); FillBoards(w, where);
            if (w.BridgeDoorA != null) w.BridgeDoorA.Add(new Act { Name = "Walk over the bridge to Gates A", Door = true, Minutes = 0, OnDone = l => l.WalkInto(l.Footbridge, l.Footbridge.BridgeDoorA) });
            if (w == airHall) return;      // home's gates and shops are out in the concourses
            WireGates(w, where, 0);
        }

        void WireCabin()
        {
            foreach (var seat in cabin.Seats)
            {
                string label = seat.Title.Substring(5);
                seat.Add(new Act { Name = "Sit down", Minutes = 1, Pose = Pose.Sit,
                    Blocked = s => flying ? "Fasten your seatbelt" : !boarded ? "Board the flight first" : label != MySeat ? "That's seat " + label + ". Yours is " + MySeat : null,
                    OnDone = l => l.TakeOff() });
            }
            cabin.Galley.Add(new Act { Name = "Ask for a snack", Minutes = 5, Main = Need.Hunger, Gain = 300, Line = "Pretzels, please?" });
            cabin.Lav.Add(new Act { Name = "Use the restroom", Minutes = 5, Main = Need.Bladder, Gain = 1100, Line = "Tiny sink." });
            cabin.CabinDoor.Add(new Act { Name = "Leave", Minutes = 0, Blocked = s => flying ? "We're in the air!" : null, OnDone = l => l.GetOff() });
        }

        // ---------- Inside and out ----------

        void EnterTerminal(Workplace w, Vector3 at, float yaw)
        {
            if (InCar) { MyCar.Drive(MyCar.transform.position, MyCar.transform.rotation, 0, false); ExitCar(); }
            Hud.CloseModal();
            airIn = w; ShopIn = w;
            You.ResetAll();
            You.Grid = w.Grid;
            You.Place(at, yaw);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = You.transform;
            Rig.Bounds = w.AirBounds;
            Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 15;
            Hall.In = w.EyeLevel ? w : null; Hall.FootY = ParkingGarage.FootY = 0;
            if (w.EyeLevel) { Rig.Yaw = yaw; Rig.Pitch = 10; Rig.Distance = 5; }
            Rig.Snap();
            Sfx("ui_open_002", 0.5f);
            if (w == airHall && Save.First("airport"))
                Toast(!HasTicket ? "Maple International! Buy a ticket at the desks, check in, then security and your gate." : "Check in at the desks, then security is straight ahead.");
        }

        /// Where the door you're walking out of comes out (null: the middle doors on the plaza).
        Vector3? terminalOut;
        /// The doors you last came in by, so you come back out of the same ones: on the plaza, and on
        /// the west and east curbs.
        Vector3? plazaOut;
        readonly Vector3[] curbOut = { PocketPet.Town.CurbDoors[0].stand, PocketPet.Town.CurbDoors[1].stand };

        /// Stopped up at the Departures curb: a valet takes the car down to the lower level and you
        /// walk straight in.
        bool ValetAtDepartures()
        {
            if (!PocketPet.Town.AtDepartures(MyCar.transform.position, out int side)) return false;
            if (Save.wanted > 0) { Toast("Lose the police first.", true); return true; }
            var (at, yaw) = PocketPet.Town.ValetSpot(side);
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            ExitCar();
            if (InCar) return true;
            // In through the upper doors: you start out on the Departures level.
            EnterTerminal(airHome, airHome.Entry, 0);
            HallFloor(true);
            var door = airHome.ValetDoors[side < 0 ? 0 : 1];
            You.Place(Flat(door.Stand), door.Face + 180);
            Rig.Snap();
            curbOut[side < 0 ? 0 : 1] = PocketPet.Town.CurbDoors[side < 0 ? 0 : 1].stand;
            Toast("The valet takes your car down to Arrivals. It'll be right outside the doors.");
            return true;
        }

        int boardSlot = -1;

        /// The flights on a terminal's boards: yours and the ones you can take first, then the rest.
        void FillBoards(Workplace w, string where)
        {
            boardSlot = Mathf.FloorToInt(Save.minute / 5); string was = Save.abroad;
            try
            {
                Save.abroad = where; var flights = Departing(); flights.Sort((a, b) => (a.Dest != null ? 0 : 1) != (b.Dest != null ? 0 : 1) ? (a.Dest != null ? -1 : 1) : 0);
                var outgoing = new List<string>(); var incoming = new List<string>();
                foreach (var f in flights)
                {
                    if (outgoing.Count == 5) break;
                    outgoing.Add((f.Mine ? "* " : "  ") + BoardLine(f)); int i = incoming.Count, back = (f.Minute + 1440 - 55) % 1440;
                    incoming.Add("  " + BoardLine(new BoardFlight { Minute = back, City = f.City, Code = f.Code, Gate = f.Gate, Status = i < 2 ? "BELT " + (i + 1) : i == 2 ? "LANDED" : "ON TIME" }));
                }
                foreach (var b in w.Boards) b.text = string.Join("\n", b.transform.parent.parent.name == "Board " + w.Air.Arrivals ? incoming : outgoing);
            }
            finally { Save.abroad = was; }
        }

        void LeaveTerminal()
        {
            var land = Abroad.Here;
            airIn = null; ShopIn = null; Hall.In = null; Hall.FootY = 0;
            You.ResetAll();
            You.Grid = null;
            var curb = land == null ? terminalOut : null;
            terminalOut = null;
            var p = land == null ? curb ?? PocketPet.Town.TerminalStand : land.DoorStand + new Vector3(2.4f, 0, 6.5f);   // out from under the roof and beside its column, the doors behind you
            if (p.z < PocketPet.Town.TermS) curb = null;       // the plaza, not a curb
            You.Place(p, curb != null ? (curb.Value.x < 300 ? 270 : 90) : land == null ? 180 : 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = p; Rig.Yaw = 0; bool low = curb != null || land != null; Rig.Pitch = low ? 8 : 30; Rig.Distance = low ? 6 : 20;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            if (land != null) Abroad.Stream(p, true);
        }

        void TicketMenu()
        {
            Hud.CloseModal();
            if (Save.abroad == "west") { Toast("Fly from Maple International: the I-10 tunnel takes you back."); return; }
            if (EuroNet.RailOnly(Save.abroad)) { Toast("There's no airport in " + CityOf(Save.abroad) + ". Take the train to " + CityOf(EuroNet.Hub(Save.abroad)) + " and fly from there."); return; }
            OpenFlightBoard();
        }

        void PickFare(string dest)
        {
            var items = new List<(string, string, bool, Action)>();
            string[] perks = { "Window or aisle, a meal", "Lounge, a bigger seat", "Lounge, a suite up front" };
            for (int c = 0; c < 3; c++)
            {
                int cls = c, fare = Fare(Save.abroad, dest, c);
                items.Add((FareNames[c] + " · $" + fare.ToString("N0"), perks[c], CanBuy(Save, fare), () => BuyTicket(dest, cls)));
            }
            Tiles("To " + CityOf(dest), items, 3);
        }

        /// Home is "" too, so a ticket home and no ticket differ only in where it leaves from.
        public bool HasTicket => Save.ticketTo != Save.ticketFrom;

        void BuyTicket(string dest, int cls)
        {
            int fare = Fare(Save.abroad, dest, cls);
            Spend(fare, "Flight to " + CityOf(dest));
            Save.ticketTo = dest; Save.ticketFrom = Save.abroad; Save.ticketClass = cls;
            Save.ticketFlight = UnityEngine.Random.Range(100, 990);
            Save.checkedIn = false; Save.cleared &= airIn != null && ShopIn == airIn; Save.ticketGate = -1;
            Hud.CloseModal();
            Sfx("ui_select_003", 0.6f);
            Toast("Booked! Flight " + FlightCode + " to " + CityOf(dest) + ", " + FareNames[cls] + ". Check in at " + AirportName(Save.abroad) + ".");
            Save.Write();
            // From the phone: the way to the airport lights up, and a trip carries on.
            if (Trip != null && NextHop(Save.abroad, Trip.Land) == dest) TripNext();
            else if (airIn == null && Flat(GateOf(Save.abroad, false) - MePos).magnitude > 60) SetWaypoint(GateOf(Save.abroad, false), AirportName(Save.abroad));
        }

        void OpenTravel()
        {
            Hud.CloseModal();
            TicketMenu();
        }

        void CheckInNow()
        {
            Save.checkedIn = true;
            Save.ticketGate = Save.abroad == "" ? SomeGate() : UnityEngine.Random.Range(0, 6);
            Sfx("ui_select_003", 0.5f);
            gunOut = false;
            Toast("Checked in! " + FareNames[Save.ticketClass] + ", seat " + MySeat + ", Gate " + MyGate + ". Security is straight ahead."
                + (Save.guns.Count > 0 ? " Your guns are declared and locked in your checked bag; you'll have them when you land." : ""));
        }

        void ScreenBags(Workplace w)
        {
            int stash = Stock(); TradeXray();
            if (stash > 0 && Knows(Save.abroad)) Toast("They see your name and wave your bag past the x-ray.");
            else if (stash > 0 && UnityEngine.Random.value < 0.4f)
            {
                for (int i = 0; i < Save.dealStock.Length; i++) Save.dealStock[i] = 0;
                int fine = Mathf.Min(Save.money, 1500);
                if (fine > 0) Spend(fine, "Airport fine");
                Save.heat = Mathf.Min(100, Save.heat + 20);
                Toast("The x-ray caught your stash. They took all " + stash + " and fined you $" + fine + ".", true);
                Buzz();
            }
            else if (stash > 0) Toast("The x-ray guy yawned. Your bag slid right through.");
            else Toast(Save.checkedIn ? "All clear. Have a nice flight!" + (Save.abroad == "" ? " Gate " + MyGate + ": follow the signs to the train." : "") : "Visitor pass clipped on. Look around all you like.");
            Save.cleared = true;
            You.ResetAll();
            You.Place(w.AirsideIn, 0);
        }

        void PassportDone(Workplace w, string where)
        {
            arriving = false;
            Stamp(where);
            var land = LandOf(where);
            Say(land == null ? "Good to be home." : land.Thanks);
            You.ResetAll();
            You.Place(w.BagIn, 180);
            if (land != null) Toast((Nations.In(where)?.Hello ?? "Welcome!") + " " + "Grab your bag, then the exit's on the left. Taxis and rental cars are outside.");
            else Toast("Welcome home! Grab your bag and head out. Your car is where you parked it.");
        }

        /// A stamp in your passport the first time you come into a country, by plane or by rail.
        bool Stamp(string land)
        {
            string nation = Nation(land); if (nation == "" || nation == "west" || Save.stamps.Contains(nation)) return false;
            Save.stamps.Add(nation); int left = PassportLeft; Toast("New passport stamp: " + CountryOf(land) + "!" + (left == 0 ? " That was the last empty page." : left <= 10 ? " " + left + " empty page" + (left == 1 ? "" : "s") + " left." : "")); return true;
        }

        void Board()
        {
            boarded = true;
            airIn = null; Hall.In = null; Hall.FootY = 0;
            ShopIn = cabin;
            You.ResetAll();
            You.Grid = cabin.Grid;
            You.Place(cabin.CabinIn, 180);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = You.transform;
            Rig.Bounds = new Rect(cabin.O.x - 2, cabin.O.z - 2, Workplace.CabinW + 4, Workplace.CabinD + 4);
            Rig.Focus = cabin.CabinIn; Rig.Yaw = 180; Rig.Pitch = 55; Rig.Distance = 8;
            Rig.Snap();
            Sfx("ui_open_002", 0.5f);
            Toast("Welcome aboard! You're in seat " + MySeat + ". Find it and sit down.");
        }

        /// Standing at a gate, just off the plane (or just turned back from it).
        void AtGate(string airport, int gate)
        {
            var w = airport == "" ? Concourse(gate / 8 % 3) : TerminalFor(airport);
            var (at, yaw) = w.GateStand(airport == "" ? gate : gate % 6);
            EnterTerminal(w, at, yaw);
        }

        void GetOff()
        {
            boarded = false;
            AtGate(Save.abroad, Mathf.Max(0, Save.ticketGate));
        }

        void TakeOff()
        {
            if (flying || !boarded) return;
            if (Save.abroad == "") DropHall();      // free its memory for the country you're flying to
            StartCoroutine(Flight());
        }

        void AddMinutes(float m)
        {
            Save.minute += m;
            while (Save.minute >= 1440) { Save.minute -= 1440; Save.day++; NewDay(); }
        }

        // ---------- The flight ----------

        static Jet.Livery LiveryFrom(string id) => Nations.In(id)?.Paint ?? Jet.MapleAir;

        void Runway(string id, out Vector3 a, out Vector3 b)
        {
            var land = LandOf(id);
            // Home is the long runway: you land to the west and take off to the east, over the fields, never at the mountains.
            if (land == null) { a = new Vector3(PocketPet.Town.LongW1 - 40, 0, PocketPet.Town.LongZ); b = new Vector3(PocketPet.Town.LongW0 + 60, 0, PocketPet.Town.LongZ); return; }
            a = land.RunwayA; b = land.RunwayB;
        }

        IEnumerator Flight()
        {
            flying = true; boarded = false; skipFlight = false;
            string from = Save.abroad, to = Save.ticketTo;
            Abroad.Crumb("takeoff " + (from == "" ? "home" : from) + " to " + (to == "" ? "home" : to));
            var land = LandOf(to);
            float hours = FlightHours(from, to);
            Hud.CloseModal();
            Hud.Safe.gameObject.SetActive(false);
            float far0 = Rig.Cam.farClipPlane, fs0 = RenderSettings.fogStartDistance, fe0 = RenderSettings.fogEndDistance;
            Rig.Mode = CameraRig.View.Scope;
            Rig.Cam.farClipPlane = 2600;
            RenderSettings.fogStartDistance = 400; RenderSettings.fogEndDistance = 2400;
            bool built = land == null || land.Built;
            ShowFlightUi(true, "Flight " + FlightCode + " · " + AirportName(from) + " to " + AirportName(to) + " · " + HoursText(hours));
            var cam = Rig.Cam.transform;
            var livery = LiveryFrom(from);

            // 1. The takeoff roll, the other way down the runway you'd land on.
            Runway(from, out var ra, out var rb);
            var a = rb; var dir = (ra - rb).normalized;
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            var jet = Jet.Build(transform, livery, a, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            jet.GearDown(true); jet.LandingLight(true);
            float s = 0, v = 0, y = 0, pitch = 0, t = 0;
            var stand = a + dir * 260 + side * 48 + Vector3.up * 3;
            AirSounds.Takeoff();
            if (Abroad.Here != null) { Abroad.Sight = 1000; Abroad.Stream(stand, true); }
            while (t < 16 && !skipFlight)
            {
                float dt = Time.deltaTime; t += dt;
                if (Abroad.Here != null) Abroad.Stream(Vector3.Lerp(cam.position, jet.transform.position, 0.5f));
                v = Mathf.Min(v + 4.8f * dt, 82);
                s += v * dt;
                if (v > 62) { pitch = Mathf.MoveTowards(pitch, 12, 5 * dt); y += v * Mathf.Sin(pitch * Mathf.Deg2Rad) * dt; }
                if (y > 25) jet.GearDown(false);
                var jp = a + dir * s + Vector3.up * y;
                jet.transform.SetPositionAndRotation(jp, Quaternion.LookRotation(dir) * Quaternion.Euler(-pitch, 0, 0));
                if (t < 7.5f) cam.position = a + dir * 40 - side * 30 + Vector3.up * 6 + dir * (s * 0.8f);
                else cam.position = Vector3.Lerp(cam.position, stand + dir * (s - 260) * 0.3f, dt * 0.6f);
                cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(jp + Vector3.up * 3 - cam.position), t < 0.1f ? 1 : dt * 4);
                yield return null;
            }

            // 2. Cruise over the clouds while the country builds (and the hours go by). The build
            // waits until you're up, so the takeoff stays smooth.
            Abroad.Crumb("cruise");
            if (!built) StartCoroutine(BuildLand(land, () => { built = true; Abroad.Crumb("built " + land.Id); }));
            var cruise = new Vector3(0, 1600, -15000);
            BuildClouds(cruise);
            clouds.gameObject.SetActive(true);
            AirSounds.StopJet(); AirSounds.Cabin(true);
            jet.GearDown(false); jet.LandingLight(false);
            float spent = 0; t = 0;
            bool menuShown = false;
            int homeGate = UnityEngine.Random.Range(0, 24);
            if (to == "") PlanConcourse(homeGate / 8);
            while ((t < 14 && !skipFlight) || !built || Hud.Busy)
            {
                float dt = Time.deltaTime; t += dt;
                var jp = cruise + Vector3.right * (t * 80);
                jet.transform.SetPositionAndRotation(jp, Quaternion.Euler(0, 90, Mathf.Sin(t * 0.4f) * 2));
                float orbit = t * 7 + 200;
                cam.position = jp + Quaternion.Euler(0, orbit, 0) * new Vector3(0, 9, -60);
                cam.rotation = Quaternion.LookRotation(jp + Vector3.up * 2 - cam.position);
                clouds.position = new Vector3(jp.x - (jp.x % 1500), 0, 0);
                float progress = Mathf.Clamp01(t / 14f);
                flightInfo.text = "Flight " + FlightCode + " to " + CityOf(to) + " · " + HoursText(hours * (1 - progress)) + " left" + (built ? "" : " · " + CityOf(to) + " coming into view...");
                if (!menuShown && t > 2.5f && !skipFlight) { menuShown = true; InFlightMenu(); }
                spent = progress;
                yield return null;
            }
            clouds.gameObject.SetActive(false);
            AirSounds.Cabin(false);
            AddMinutes(hours * 60);
            Save.needs[(int)Need.Energy] = Mathf.Min(100, Save.needs[(int)Need.Energy] + 10);

            // 3. Landing: down the glide slope onto the runway at the other end.
            Abroad.Here = land;
            Abroad.Crumb("landing");
            Abroad.UnloadAllBut(land);
            Runway(to, out var la, out var lb);
            // The whole field is on show for the landing, and what's switched on follows the plane down the runway.
            Abroad.Sight = 1000;
            Abroad.Stream(la, true);
            dir = (lb - la).normalized; side = Vector3.Cross(Vector3.up, dir).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            jet.GearDown(true); jet.LandingLight(true);
            Destroy(jet.gameObject);
            jet = Jet.Build(transform, livery, la, yaw);
            jet.GearDown(true); jet.LandingLight(true);
            var spot = la + dir * 60 + side * 55 + Vector3.up * 4;
            t = 0;
            const float Approach = 11f;
            while (t < Approach + 9)
            {
                float dt = Time.deltaTime; t += dt; if (Time.frameCount % 6 == 0) WarmTerminal(to);
                Vector3 jp; float p;
                if (t < Approach)
                {
                    float k = t / Approach;
                    jp = la - dir * (900 * (1 - k)) + Vector3.up * Mathf.Max(48 * (1 - k), to == "" ? 110 * (1 - k) - 12 : 0);   // over the beltway on the way in
                    p = Mathf.Lerp(3, 5, k);
                    if (k > 0.92f) p = Mathf.Lerp(5, 0, (k - 0.92f) / 0.08f);
                }
                else
                {
                    float r = t - Approach;
                    float dist = 82 * r - 4.2f * r * r;   // braking from 82 m/s
                    jp = la + dir * dist; p = 0;
                }
                jet.transform.SetPositionAndRotation(jp, Quaternion.LookRotation(dir) * Quaternion.Euler(-p, 0, 0));
                cam.position = Vector3.Lerp(spot, jp - dir * 50 + side * 20 + Vector3.up * 9, Mathf.Clamp01((t - Approach - 1) / 6));
                cam.rotation = Quaternion.LookRotation(jp + Vector3.up * 3 - cam.position);
                if (t > Approach && t < Approach + 0.1f) Sfx("ui_error_004", 0.2f);
                if (land != null) Abroad.Stream(Vector3.Lerp(cam.position, jp, 0.6f));
                yield return null;
            }
            Destroy(jet.gameObject);
            Abroad.Sight = Abroad.ShowRadius;

            // 4. Off the plane at the gate.
            Save.flights++;
            Save.abroad = to;
            int gate = to == "" ? homeGate : UnityEngine.Random.Range(0, 6);
            Save.ticketTo = ""; Save.ticketFrom = ""; Save.checkedIn = false; Save.cleared = false; Save.ticketGate = -1;
            Rig.Cam.farClipPlane = far0;
            RenderSettings.fogStartDistance = fs0; RenderSettings.fogEndDistance = fe0;
            ShowFlightUi(false, "");
            Hud.Safe.gameObject.SetActive(true);
            flying = false;
            Abroad.Crumb(null);
            arriving = true;
            if (to == "" && renting) ReturnRental();
            AtGate(to, gate);
            Toast(to == "" ? "Welcome back to Maple International! Take the train to the terminal for passport control." : (land.Hello + " Welcome to " + land.Airport + ". Passport control is beside security, on the right."));
            MochiAway = true;
            Save.Write();
        }

        /// If the game died mid-flight last time, say where (for a screenshot to send us).
        IEnumerator TellLastFlightCrash()
        {
            string path = Abroad.CrumbPath, text = null;
            try { if (System.IO.File.Exists(path)) { var lines = System.IO.File.ReadAllLines(path); text = lines.Length > 0 ? lines[lines.Length - 1] : null; System.IO.File.Delete(path); } }
            catch { }
            if (string.IsNullOrEmpty(text)) yield break;
            yield return new WaitForSecondsRealtime(4f);
            Toast("The game closed during your last flight. Last step: " + text, true);
        }

        void InFlightMenu() => Tiles("In flight", InFlightItems(), 2);

        List<(string, string, bool, Action)> InFlightItems()
        {
            return new List<(string, string, bool, Action)>
            {
                ("Sleep", "Recline and nap the hours away", true, () => { Save.needs[(int)Need.Energy] = 100; Toast("You slept like a baby."); }),
                ("Eat the meal", Save.ticketClass >= 1 ? "Three courses, real plates" : "Chicken or pasta?", true, () => { Save.needs[(int)Need.Hunger] = Mathf.Min(100, Save.needs[(int)Need.Hunger] + 60); Toast(Save.ticketClass >= 1 ? "Steak, a salad and a little cake. Fancy." : "Pasta. Not bad for 35,000 feet."); }),
                ("Watch a movie", "A comedy on the seat screen", true, () => { Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 45); Toast("Two movies and a show. Time flew."); }),
                ("Look out the window", "Clouds all the way down", true, () => { Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 15); }),
                ("Skip to landing", "We're almost there", true, () => skipFlight = true),
            };
        }

        void ShowFlightUi(bool on, string text)
        {
            if (flightUi != null) flightUi.localScale = Vector3.one;
            if (flightUi == null)
            {
                var panel = Ui.Panel("Flight", Hud.Root, new Color(0.05f, 0.08f, 0.14f, 0.72f), false, 2.5f);
                flightUi = panel.rectTransform;
                Ui.Place(flightUi, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(980, 84));
                flightInfo = Ui.Label("Info", flightUi, "", 26, Color.white, true, TextAnchor.MiddleCenter);
                Ui.Place(flightInfo.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(760, 70));
                var skip = Hud.Pill(flightUi, "Skip", new Color(1, 1, 1, 0.18f), Color.white, 24, () => skipFlight = true);
                Ui.Place((RectTransform)skip.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(150, 58));
            }
            flightUi.gameObject.SetActive(on);
            flightInfo.text = text;
            if (on) flightUi.SetAsLastSibling();
        }

        /// A sea of clouds to fly over: a soft white deck far below and puffy heaps on it.
        void BuildClouds(Vector3 around)
        {
            if (clouds != null) return;
            var k = new Kit();
            var white = Shapes.Mat(Shapes.Hex("#F4F6F9"), 0.05f);
            var shade = Shapes.Mat(Shapes.Hex("#DDE3EC"), 0.05f);
            float deck = around.y - 260;
            k.Ground(shade, new Rect(around.x - 4000, around.z - 4000, 8000, 8000), deck, 0.01f);
            var rnd = new System.Random(7);
            for (int i = 0; i < 260; i++)
            {
                float x = around.x - 2400 + (float)rnd.NextDouble() * 4800;
                float z = around.z - 2400 + (float)rnd.NextDouble() * 4800;
                float r = 40 + (float)rnd.NextDouble() * 140;
                k.Dome(i % 3 == 0 ? shade : white, new Vector3(x, deck - r * 0.2f, z), r, r * (0.35f + (float)rnd.NextDouble() * 0.3f), 12, 4);
            }
            // A few wisps at our height drifting past.
            for (int i = 0; i < 30; i++)
            {
                float x = around.x - 1500 + (float)rnd.NextDouble() * 3000;
                float z = around.z + ((float)rnd.NextDouble() - 0.5f) * 900;
                k.Dome(white, new Vector3(x, around.y - 40 + (float)rnd.NextDouble() * 60, z), 30 + (float)rnd.NextDouble() * 40, 12, 10, 3);
            }
            clouds = k.Build(transform, "Clouds", false).transform;
            clouds.gameObject.SetActive(false);
        }

        // ---------- Abroad ----------

        IEnumerator BuildLand(Abroad.Land land, Action done)
        {
            if (land.Built) { done?.Invoke(); yield break; }
            if (land.Root == null)
            {
                land.Root = new GameObject("Abroad " + land.Id).transform;
                land.Root.SetParent(transform, false);
            }
            if (land.Id == "italy") yield return Aurelia.Build(land);
            else if (land.Id == "sweden") yield return Norrhamn.Build(land);
            else if (land.Id == "norrland") yield return Norrland.Build(land);
            else if (land.Id == "west") { yield return BuildWest(land); done?.Invoke(); yield break; }
            else if (EuroCity.Of(land.Id) is EuroCity city) yield return city.Build(land);
            WireLand(land);
            Town.LandBasements(land); WireBasements(true);
            land.Built = true;
            land.Root.gameObject.SetActive(Abroad.Here == land);
            done?.Invoke();
        }

        void WireLand(Abroad.Land land)
        {
            Thing Make(string id, string title, Vector3 at, Vector3 stand, float face, Vector3 size)
            {
                var go = new GameObject(title);
                go.transform.SetParent(land.Root, false);
                go.transform.position = at;
                var t = go.AddComponent<Thing>();
                t.Id = id; t.Title = title; t.Stand = stand; t.Face = face;
                var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0); box.size = size;
                return t;
            }
            if (!EuroNet.RailOnly(land.Id))
            {
                var door = Make("abroaddoor" + land.Id, land.Airport, land.Door, land.DoorStand, 180, new Vector3(6, 2.8f, 0.8f));
                door.Add(new Act { Name = "Go inside", Minutes = 0, OnDone = l => { var w = l.TerminalFor(land.Id); l.EnterTerminal(w, w.Entry, 0); } });
                door.Add(new Act { Name = "Buy a plane ticket", Minutes = 0, OnDone = l => l.TicketMenu() });
            }
            var taxi = Make("taxi" + land.Id, "Taxi", land.Taxi, land.Taxi + new Vector3(0, 0, -2.2f), 0, new Vector3(4.6f, 1.6f, 2.2f));
            taxi.Add(new Act { Name = "Take a taxi", Minutes = 0, OnDone = l => l.TaxiMenu(land) });
            if (land.StationTaxi != Vector3.zero) { var second = Make("taxi2" + land.Id, "Taxi", land.StationTaxi, land.StationTaxi + new Vector3(0, 0, -2.2f), 0, new Vector3(4.6f, 1.6f, 2.2f)); second.Add(new Act { Name = "Take a taxi", Minutes = 0, OnDone = l => l.TaxiMenu(land) }); }
            if (land.Id == "italy" && Aurelia.GondolaDock != Vector3.zero)
            {
                var gon = Make("gondola", "Gondola", Aurelia.GondolaDock + new Vector3(0, 0, -1.2f), Aurelia.GondolaDock, 180, new Vector3(4, 1.4f, 1.4f));
                gon.Add(new Act { Name = "Row a gondola · $80", Minutes = 1, Cost = 80, Line = "Una gondola, per favore!", Blocked = s => boating ? "You're already out on the water" : null, OnDone = l => l.StartGondola() });
            }
            if (land.Id == "italy" || EuroCity.Of(land.Id) != null && Nation(land.Id) == "italy") WireItaly(land); else if (Nation(land.Id) == "sweden" || Nation(land.Id) == "denmark") { if (EuroCity.Of(land.Id) is EuroCity north) WireNorthCity(land, north); }
            if (EuroCity.Of(land.Id) is EuroCity town) { WireFarHomes(land, town); WireEuroBiz(land, town); } if (land.Id == "paris") WireMuseum(land); if (land.Id == "riviera") WireMonaco(land); if (land.Id == "vegas") WireVegas(land); if (land.Id == "bangkok") WireBangkok(land); if (land.Id == "zurich") WireVault(land); if (land.Id == "vienna") WireOpera(land); if (land.Id == "salzburg") WireMine(land); if (land.Id == "prague") WirePrague(land); if (land.Id == "budapest") WireBudapest(land); if (land.Id == "warsaw") WireWarsaw(land); if (land.Id == "krakow") WireKrakow(land); if (land.Id == "newyork") WireNewYork(land); if (land.Id == "dubai") WireDubai(land); if (land.Id == "barcelona") WireBarcelona(land); if (land.Id == "madrid") WireMadrid(land); if (land.Id == "seville") WireSeville(land); if (land.Id == "ibiza") WireIbiza(land); if (land.Id == "lisbon") WireLisbon(land); if (land.Id == "porto") WirePorto(land); if (land.Id == "oslo") WireOslo(land); if (land.Id == "bergen") WireBergen(land); if (land.Id == "helsinki") WireHelsinki(land); if (land.Id == "reykjavik") WireReykjavik(land); if (land.Id == "athens") WireAthens(land); if (land.Id == "santorini") WireSantorini(land); if (land.Id == "dubrovnik") WireDubrovnik(land); if (land.Id == "belgrade") WireBelgrade(land); if (land.Id == "bucharest") WireBucharest(land); if (land.Id == "istanbul") WireIstanbul(land); if (land.Id == "vesuvius") WireVesuvius(land); if (land.Id == "modena") WireModena(land); if (EuroCity.Of(land.Id) is Capital capital) WireCapital(land, capital); if (land.Id == "hakone") WireTouge(land); if (land.Id == "garmisch") WireForest(land); if (land.Id == "london") WireLondon(land);
            if (land.Id == "sweden") WireSweden(land);
            if (land.Id == "norrland") WireNorrlandLife(land);
            foreach (var desk in new[] { land.Rental, land.StationRental })
            {
            if (desk == Vector3.zero) continue; var from = desk; var rent = Make((desk == land.Rental ? "rental" : "rental2") + land.Id, "Car rental", desk, desk + new Vector3(0, 0, 1.4f), 180, new Vector3(3, 2.4f, 1.2f));
            rent.Add(new Act { Name = "Rent a car · $90", Minutes = 1, Cost = 90, Line = "Something small and fast?", Blocked = s => renting ? "You already have a rental" : null, OnDone = l => l.StartRental(from) });
            }
        }

        void StartRental(Abroad.Land land) => StartRental(land.Rental);
        void StartRental(Vector3 desk)
        {
            if (InCar || renting) return;
            var spec = Array.Find(Car.Lineup, m => m.Name == "Hatch GT") ?? Car.Lineup[0];
            rentHome = MyCar;
            rental = Car.Spawn(transform, spec, desk + new Vector3(8, 0, 11.5f), 90);
            rental.Fuel = 100;
            rental.SetUpSound();
            rental.Running = false;
            rental.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); };
            MyCar = rental;
            renting = true;
            EnterCar();
            Toast("A little " + spec.Name + " for the trip. Drop it at the airport when you fly home.");
        }

        Car gondola;

        void StartGondola()
        {
            if (InCar || boating) return;
            if (gondola == null)
            {
                var spec = new Car.Model { Brand = "Laguna", Name = "Gondola", Kit = "built", Price = 80, TopSpeed = 4.5f, Accel = 1.6f, Grip = 1.3f, Paint = "#15161A", Boat = true, Build = BuildGondola };
                gondola = Car.Spawn(transform, spec, Aurelia.GondolaAt, Aurelia.GondolaYaw);
                gondola.SetUpSound();
            }
            gondola.transform.SetPositionAndRotation(Aurelia.GondolaAt, Quaternion.Euler(0, Aurelia.GondolaYaw, 0));
            gondola.Stop();
            boatOld = MyCar;
            MyCar = gondola;
            boating = true;
            gondola.Fuel = 100;
            EnterCar();
            Toast("Row along the grand canal and under the bridges. Step off at any quay.");
        }

        static void BuildGondola(Car c)
        {
            var b = c.Body; var black = Shapes.Mat(Shapes.Hex("#15161A"), 0.7f); var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f); var red = Shapes.Mat(Shapes.Hex("#8E2A2A"), 0.3f);
            Shapes.RoundedBox(b, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.55f, 10.5f), black, "Hull", false, 0.25f);
            Shapes.RoundedBox(b, new Vector3(0, 0.75f, 5.0f), new Vector3(0.25f, 1.2f, 0.8f), black, "Prow", false, 0.08f);
            Shapes.Box(b, new Vector3(0, 1.3f, 5.3f), new Vector3(0.5f, 0.4f, 0.08f), gold, "Ferro");
            Shapes.RoundedBox(b, new Vector3(0, 0.62f, 0.4f), new Vector3(1.1f, 0.3f, 1.8f), red, "Seat", false, 0.1f);
            Rider(b, new Vector3(0, 1.4f, -4.2f), true, true);
            c.Length = 10.5f; c.Width = 1.5f;
        }

        void ReturnRental()
        {
            LapEnd(); TougeEnd(); PassEnd(); if (!renting) return;
            if (InCar) { MyCar.Drive(MyCar.transform.position, MyCar.transform.rotation, 0, false); ExitCar(); }
            renting = false;
            if (rental != null) Destroy(rental.gameObject);
            rental = null;
            MyCar = rentHome; rentHome = null;
            if (MyCar != null) PlaceCarThing();
        }

        bool opensAbroad;       // the loading screen waits for the land
        IEnumerator ResumeAbroad()
        {
            yield return null;
            var land = LandOf(Save.abroad);
            if (land == null) { Save.abroad = ""; yield break; }
            float held = PerfLog.UsedGb; int put = ShapeShelf.EmptyNow(); opensAbroad = ShapeShelf.Hold = true; yield return null; ShapeShelf.Hold = false;
            Perf?.Write($"opens abroad: {put} town shapes put away first, {held:0.00} to {PerfLog.UsedGb:0.00} GB");
            var e = BuildLand(land, null);
            Stack<IEnumerator> stack = new Stack<IEnumerator>(); stack.Push(e);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) stack.Push(inner);
            }
            Abroad.Here = land; opensAbroad = false;
            if (InCar) { MyCar.Drive(MyCar.transform.position, MyCar.transform.rotation, 0, false); ExitCar(); }
            You.ResetAll(); You.Grid = null;
            You.Place(land.Arrive, land.ArriveYaw);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.Focus = land.Arrive; Rig.Snap();
            bool back = comeBack; if (back) { You.Place(LeftSpot, Save.leftYaw); if (land.Id == "west") WestRush(MePos, 160); }
            Abroad.Stream(back ? LeftSpot : land.Arrive, true);
            if (back)
            {
                string how; try { how = ComeBack(); } catch (Exception x) { how = "it broke: " + x.Message; Debug.LogException(x); }
                Perf?.Write("BACK WHERE YOU WERE: " + how); if (cameBackAt != null) yield break;
                You.Place(land.Arrive, land.ArriveYaw); Rig.Focus = land.Arrive; Rig.Snap(); Abroad.Stream(land.Arrive, true);
            }
            if (land.Id == "west") ParkInWest();
            Toast("You're in " + CityOf(land.Id) + ". " + land.Hello);
        }

        // ---------- Every frame ----------

        void AirportTick()
        {
            HallTick(); UnderTick();
            if (airIn != null && ShopIn == airIn && airIn.Boards.Count > 0 && boardSlot != Mathf.FloorToInt(Save.minute / 5)) FillBoards(airIn, Save.abroad);
            AwayTrafficTick();
            if (flying) return;
            var mePos = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (suitOn && !InMine) { mePos = Flat(suitFly.Pos); WestDrive(mePos); } else if (WestDrive(mePos)) mePos = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            // Came home another way (the vault's car lift or tunnels from a home abroad).
            if (Abroad.Here != null && !Inside && mePos.z > -5000)
            {
                Abroad.Here = null; Save.abroad = "";
                if (renting) ReturnRental();
                Abroad.UnloadAllBut(null);
                Rig.Bounds = Town.CamBounds;
            }
            if (Abroad.Here != null) Abroad.Stream(mePos);
            ItalyTick();
            NorrlandTick();
            if (airIn != null && ShopIn == airIn && airIn.Security != null && !garageRide && You.Current == null)
            {
                float z = Hall.FootY > 1 ? Workplace.AirSecZ - 5 : You.transform.position.z - airIn.S.z;      // upstairs is all before security
                if (!arriving && !Save.cleared && z > Workplace.AirSecZ + 0.8f)
                {
                    You.ResetAll(); You.Place(airIn.LandsideIn, 180);
                    Toast(Save.checkedIn || airIn == airHall ? "Go through security first." : "Check in at the desks first, then security.");
                }
                else if (arriving && z < Workplace.AirSecZ - 0.8f)
                {
                    You.ResetAll(); You.Place(airIn.Passport.Stand, 180);
                    Toast("Show your passport first.");
                }
            }
            ShowJetTick();
        }

        /// Now and then a jet takes off from Maple International while you're near it.
        void ShowJetTick()
        {
            if (Abroad.Here != null || Inside) { if (showJet != null) { Destroy(showJet.gameObject); showJet = null; } return; }
            var me = You.transform.position;
            bool near = Mathf.Abs(me.x - 300) < 700 && me.z > 300 && me.z < 2000;
            if (showJet == null)
            {
                if (!near) return;
                showJetClock -= Time.deltaTime;
                if (showJetClock > 0) return;
                showJetClock = 50;
                showJetT = 0;
                var lv = new[] { Jet.MapleAir, Jet.AureliaAir, Jet.Nordvind, Jet.Skyline }[UnityEngine.Random.Range(0, 4)];
                showJet = Jet.Build(transform, lv, new Vector3(PocketPet.Town.LongW0 + 40, 0, PocketPet.Town.LongZ), 90);
                showJet.GearDown(true); showJet.LandingLight(true);
                return;
            }
            showJetT += Time.deltaTime;
            float t = showJetT;
            float v = Mathf.Min(4.2f * t, 80);
            float s = t < 19 ? 2.1f * t * t : 2.1f * 19 * 19 + 80 * (t - 19);
            float lift = Mathf.Max(0, s - 900);
            float y = lift * 0.2f;
            float pitch = Mathf.Clamp(lift * 0.05f, 0, 11);
            if (y > 20) showJet.GearDown(false);
            showJet.transform.SetPositionAndRotation(new Vector3(PocketPet.Town.LongW0 + 40 + s, y, PocketPet.Town.LongZ), Quaternion.Euler(-pitch, 90, 0));
            if (t > 45) { Destroy(showJet.gameObject); showJet = null; }
        }
    }
}
