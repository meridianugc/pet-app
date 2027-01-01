using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Maple International's great hall and the hotel next door: put together as you get near and taken
    /// down when you're gone (so they don't cost memory all day), the escalators, the valet, the
    /// flipping flight board you buy tickets on, and a night at the Summit.
    public partial class Life
    {
        Workplace airHall, summit;
        float hallAway;

        /// The terminal at home. Asking for it finishes building it if it isn't ready yet.
        Workplace airHome
        {
            get
            {
                if (airHall == null) airHall = Workplace.Build(transform, "greathall", new Vector3(5200, 0, 30));
                if (airHall.Unfinished) { airHall.FinishBuilding(); WireTerminal(airHall, ""); }
                return airHall;
            }
        }

        void HallTick()
        {
            TentRoof.SetNight(darkness);
            AirLifeTick();
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            float far = (new Vector2(me.x, me.z) - new Vector2(300, 700)).magnitude;
            bool coming = Abroad.Here == null && !Inside && far < 480 || flying && Save.ticketTo == "" && Save.abroad != "";
            if (coming)
            {
                // One piece at a time, a few frames apart, so the drive in stays smooth.
                if (airHall == null) airHall = Workplace.Build(transform, "greathall", new Vector3(5200, 0, 30));
                else if (airHall.Unfinished && Time.frameCount % 12 == 0) { airHall.BuildSome(); if (!airHall.Unfinished) WireTerminal(airHall, ""); }
            }
            hallAway = !Inside && !flying && far > 650 ? hallAway + Time.deltaTime : 0;
            if (hallAway > 15) DropHall();
            ConcourseTick();
            if (Hall.In == null || garageRide || Hall.In != airHall) return;
            var p = new Vector2(You.transform.position.x, You.transform.position.z);
            foreach (var e in airHall.Escalators)
                if (e.Up == Hall.FootY < 1 && e.Step.Contains(p)) { StartCoroutine(RideEscalator(e)); break; }
        }

        void DropHall()
        {
            TakeDown(ref airHall); TakeDown(ref summit); TakeDown(ref pier); TakeDown(ref airTrain); TakeDown(ref airBridge);
            hallAway = 0;
        }

        void HallFloor(bool up)
        {
            Hall.FootY = ParkingGarage.FootY = up ? Workplace.UpY : 0;
            You.Grid = up ? airHall.Upper : airHall.Grid;
        }

        /// Step on and it carries you: stand still, look around, step off at the other end.
        IEnumerator RideEscalator(Workplace.Escalator e)
        {
            garageRide = true;
            You.ResetAll();
            You.Drive(Vector3.zero);
            var from = Flat(You.transform.position); var on = Flat(e.From); var off = Flat(e.To);
            float yaw = e.Up ? 0 : 180, y0 = Hall.FootY, y1 = e.Up ? Workplace.UpY : 0;
            IEnumerator Slide(Vector3 a, Vector3 b, float ya, float yb, float speed)
            {
                float len = Mathf.Max((b - a).magnitude, 0.01f);
                for (float d = 0; d < len; d += Time.deltaTime * speed)
                {
                    float t = Mathf.Clamp01(d / len);
                    You.transform.position = Vector3.Lerp(a, b, t);
                    You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * 8);
                    Hall.FootY = ParkingGarage.FootY = Mathf.Lerp(ya, yb, t);
                    yield return null;
                }
                You.transform.position = b;
            }
            yield return Slide(from, on, y0, y0, 1.6f);
            yield return Slide(on, off, y0, y1, 2.6f);
            HallFloor(e.Up);
            yield return Slide(off, Flat(e.Off), y1, y1, 1.6f);
            garageRide = false;
        }

        void WireHall(Workplace w)
        {
            w.Motion.Rows = BoardRows;
            for (int i = 0; i < w.CurbExits.Count; i++)
            {
                int side = i;
                w.CurbExits[i].Add(new Act { Name = "Go outside", Minutes = 0, Blocked = s => arriving ? "Show your passport first" : null, OnDone = l => { l.terminalOut = l.curbOut[side]; l.LeaveTerminal(); } });
            }
            for (int i = 0; i < w.ValetDoors.Count; i++)
            {
                int side = i == 0 ? -1 : 1;
                w.ValetDoors[i].Add(new Act { Name = "Get your car from the valet", Door = true, Minutes = 0, Blocked = s => ValetHasCar ? null : "Your car isn't at the airport", OnDone = l => l.ValetBack(side) });
                // No car up here: the same doors take you out to the curb below.
                w.ValetDoors[i].Add(new Act { Name = "Go outside", Minutes = 0, Blocked = s => arriving ? "Show your passport first" : null, OnDone = l => { l.terminalOut = l.curbOut[side < 0 ? 0 : 1]; l.LeaveTerminal(); } });
            }
            foreach (var b in w.BagBelts)
                if (b != w.BagClaim) b.Add(new Act { Name = "Look for your bag", Minutes = 1, OnDone = l => l.Toast("Not on this one. " + (l.Save.flights > 0 ? "Yours comes out on carousel 4." : "You haven't flown anywhere yet.")) });
            w.HallCafe.Add(new Act { Name = "Coffee · $6", Minutes = 8, Cost = 6, Main = Need.Energy, Gain = 120, Prop = "mug", Line = "Big one, please." });
            w.HallCafe.Add(new Act { Name = "Cinnamon roll · $7", Minutes = 10, Cost = 7, Main = Need.Hunger, Gain = 150, Prop = "plate", Line = "Still warm." });
            w.HallGarden.Add(new Act { Name = "Toss in a coin · $1", Minutes = 1, Cost = 1, Main = Need.Fun, Gain = 200, Anim = "pickup", Loop = false, Done = "Made a wish." });
            w.HallGarden.Add(new Act { Name = "Watch the paper planes", Minutes = 12, Main = Need.Fun, Gain = 90 });
            WireUnderWays(w); hallQueue = null; HallQueue(w);
            w.BigBoard.Add(new Act { Name = "Look at the flights", Minutes = 0, OnDone = l => l.TicketMenu() });
        }

        // ---------- The valet ----------

        /// Your car is somewhere around the terminal, so the valet can bring it up.
        bool ValetHasCar => MyCar != null && Save.carClaimed && (new Vector2(MyCar.transform.position.x, MyCar.transform.position.z) - new Vector2(300, 690)).magnitude < 330;

        void ValetBack(int side)
        {
            LeaveTerminal();
            var at = side < 0 ? new Vector3(PocketPet.Town.DepartWestX + 3.4f, PocketPet.Town.DeckLevel, 684) : new Vector3(PocketPet.Town.DepartEastX - 3.4f, PocketPet.Town.DeckLevel, 716);
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, side < 0 ? 0 : 180, 0));
            EnterCar();
            Toast("The valet pulls up with your car. Follow the signs out.");
        }

        // ---------- The flight board ----------

        class BoardFlight { public int Minute; public string City, Code, Gate, Status; public string Dest; public bool Mine; }

        /// Today's flights: the ones you can take, and the ones other people are on.
        List<BoardFlight> Departing()
        {
            var list = new List<BoardFlight>();
            int now = Mathf.FloorToInt(Save.minute);
            string[] cities = { "SAN MARISOL", "PORT ALBA", "CORDERA", "LAKE HARROW", "NEW BRISTOW", "VERANO KEYS", "FORT ELLERY" };
            string[] codes = { "SK", "MA", "SK", "MA", "NV", "SK", "AU" };
            for (int i = 0; i < 5; i++)
            {
                int slot = now / 40 + i, pick = (slot * 5 + Save.day) % cities.Length, at = slot * 40 + 15;
                int left = at - now;
                list.Add(new BoardFlight { Minute = at % 1440, City = cities[pick], Code = codes[pick] + " " + (110 + slot * 37 % 800), Gate = "ABC"[slot % 3] + ((slot * 7) % 8 + 1).ToString(), Status = left < 0 ? "DEPARTED" : left < 12 ? "LAST CALL" : left < 45 ? "BOARDING" : slot % 6 == 0 ? "DELAYED" : "ON TIME" });
            }
            int seat = 0; var goes = Nations.FlightsFrom(Save.abroad);
            // The board has room for eight of yours: the one you hold a ticket for, then a few that change through the day.
            if (goes.Count > 8) { int turn = now / 30 + Save.day * 3; goes = goes.FindAll(d => { int i = goes.IndexOf(d); return d == "" || d == Save.ticketTo && Save.ticketFrom == Save.abroad || (i + turn) % goes.Count < 7; }); }
            foreach (var dest in goes)
            {
                seat++;
                bool mine = Save.ticketTo == dest && Save.ticketFrom == Save.abroad && Save.ticketClass >= 0;
                list.Add(new BoardFlight { Dest = dest, Mine = mine, Minute = (now / 30 * 30 + 45 + seat * 15) % 1440, City = (dest == "" ? "MAPLE CITY" : CityOf(dest).ToUpper()), Code = mine ? FlightCode : dest == "" ? "MA 101" : Nations.In(dest).Fly + " " + (204 + (Nations.Ports.FindIndex(p => p.Land == dest) * 114) % 700), Gate = mine && Save.checkedIn ? MyGate : Save.abroad == "" ? "" : "A", Status = mine ? (Save.checkedIn ? "BOARDING" : "CHECK IN") : "$" + Fare(Save.abroad, dest, 0) });
            }
            list.Sort((a, b) => (b.Dest != null).CompareTo(a.Dest != null));      // yours to pick come first
            return list;
        }

        static string BoardLine(BoardFlight f)
        {
            int h = f.Minute / 60, m = f.Minute % 60;
            string time = ((h + 11) % 12 + 1).ToString().PadLeft(2) + ":" + m.ToString("00") + (h < 12 ? "A" : "P");
            return time + "  " + f.City.PadRight(13) + f.Code.PadRight(8) + f.Gate.PadRight(5) + f.Status.PadRight(9);
        }

        List<string> BoardRows()
        {
            var rows = new List<string>();
            foreach (var f in Departing()) rows.Add((f.Mine ? "* " : "  ") + BoardLine(f));
            return rows;
        }

        /// The board itself, up close. Every letter is a flap; tap a lit row to fly there.
        void OpenFlightBoard()
        {
            var layer = Hud.OpenOverlay("Flight board");
            var shade = Ui.Panel("Shade", layer, new Color(0.02f, 0.03f, 0.05f, 0.55f)); shade.sprite = null; Ui.Stretch(shade.rectTransform);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(Hud.CloseModal);
            var flights = Departing();
            const float cw = 27, rh = 62; int cols = BoardLine(flights[0]).Length;
            float width = cols * cw + 60, height = flights.Count * rh + 118;
            var box = Ui.Panel("Case", layer, Shapes.Hex("#121519")); Ui.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var plane = Ui.Panel("Plane", box.transform, Shapes.Hex("#F2C230")); plane.sprite = Icons.Get("plane"); Ui.Place(plane.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -22), new Vector2(50, 50));
            var head = Ui.Label("Title", box.transform, "DEPARTURES", 38, Shapes.Hex("#F2C230"), true, TextAnchor.MiddleLeft); Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(94, -20), new Vector2(500, 54));
            var from = Ui.Label("From", box.transform, AirportName(Save.abroad).ToUpper(), 24, new Color(1, 1, 1, 0.55f), true, TextAnchor.MiddleRight); Ui.Place(from.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -20), new Vector2(560, 54));
            var anim = box.gameObject.AddComponent<FlapPanel>();
            for (int r = 0; r < flights.Count; r++)
            {
                var f = flights[r]; bool open = f.Dest != null;
                var row = Ui.Panel("Row", box.transform, open ? Shapes.Hex("#2A2412") : Shapes.Hex("#171A1F")); row.sprite = null;
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -88 - r * rh), new Vector2(width - 36, rh - 4));
                string line = BoardLine(f);
                var cells = new Text[line.Length];
                for (int c = 0; c < line.Length; c++)
                {
                    var cell = Ui.Panel("Flap", row.transform, open ? Shapes.Hex("#0C0D10") : Shapes.Hex("#101216")); cell.sprite = null; cell.raycastTarget = false;
                    Ui.Place(cell.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12 + c * cw, 0), new Vector2(cw - 3, rh - 16));
                    var t = Ui.Label("Letter", cell.transform, "", 30, f.Mine ? Shapes.Hex("#6FE3A1") : open ? Shapes.Hex("#FFD65A") : new Color(1, 1, 1, 0.45f), true); Ui.Stretch(t.rectTransform);
                    t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
                    cells[c] = t;
                }
                var hinge = Ui.Panel("Hinge", row.transform, new Color(0, 0, 0, 0.7f)); hinge.sprite = null; hinge.raycastTarget = false;
                Ui.Place(hinge.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(width - 36, 2));
                anim.Add(cells, line, r * 0.09f);
                var flight = f;
                row.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    if (flight.Dest == null) { Toast(flight.Status == "DEPARTED" ? "That one just left." : "Sold out. The gold rows have seats."); return; }
                    if (flight.Mine) { Toast(Save.checkedIn ? "You're on this one. Gate " + MyGate + ", seat " + MySeat + "." : "You have a seat on this one. Check in at a desk or a machine."); return; }
                    PickFare(flight.Dest);
                });
            }
            Sfx("ui_open_002", 0.4f);
        }

        // ---------- The Summit Hotel ----------

        const int SummitPrice = 240;
        bool SummitGuest => Save.summitDay == Save.day || Save.summitDay == Save.day - 1 && Save.minute < 13 * 60;

        void SetUpSummit()
        {
            var g = new GameObject("Summit Hotel door");
            g.transform.SetParent(Town.transform, false);
            g.transform.position = PocketPet.Town.HotelDoor;
            var t = g.AddComponent<Thing>();
            t.Id = "summitdoor"; t.Title = "The Summit Hotel"; t.Stand = PocketPet.Town.HotelStand; t.Face = 270;
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0.2f, 1.5f, 0); b.size = new Vector3(0.8f, 3, 4.4f);
            t.Add(new Act { Name = "Go inside", Minutes = 0, Blocked = s => s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterSummit() });
        }

        void EnterSummit()
        {
            if (summit == null)
            {
                summit = Ready("summit");
                WireSummit(summit);
            }
            Hud.CloseModal();
            ShopIn = summit;
            You.ResetAll(); You.Grid = summit.Grid; You.Place(summit.Entry, 0);
            MochiAway = true;
            Hall.In = summit; Hall.FootY = 0;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = summit.AirBounds; Rig.Focus = summit.Entry; Rig.Yaw = 0;
            Rig.Snap();
            Sfx("ui_open_002", 0.5f);
        }

        void LeaveSummit()
        {
            ShopIn = null; Hall.In = null;
            You.ResetAll(); You.Grid = null;
            var p = PocketPet.Town.HotelStand;
            You.Place(p, 90);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.Focus = p; Rig.Yaw = 90; Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        void WireSummit(Workplace w)
        {
            w.Exit.Add(new Act { Name = "Go outside", Minutes = 0, OnDone = l => l.LeaveSummit() });
            w.St["desk"].Add(new Act { Name = "Book a runway view room · $" + SummitPrice, Minutes = 3, Cost = SummitPrice, Line = "One night, please. High up.", Blocked = s => SummitGuest ? "You already have a room tonight" : null,
                OnDone = l => { l.Save.summitDay = l.Save.day; l.Toast("Room 914. The elevator's behind you, and the pool is on the roof."); } });
            w.St["bar"].Add(new Act { Name = "Sparkling lemonade · $9", Minutes = 12, Cost = 9, Main = Need.Fun, Gain = 90, Prop = "mug" });
            w.St["bar"].Add(new Act { Name = "Club sandwich · $18", Minutes = 18, Cost = 18, Main = Need.Hunger, Gain = 210, Prop = "plate" });
            foreach (var lift in new[] { "lift0", "lift1", "lift2" }) w.St[lift].Add(new Act { Name = "Take the elevator", Dial = true, Minutes = 0, OnDone = l => l.SummitPanel(w) });
            w.St["bed"].Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 16, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "You can see the runway lights from here.", Done = "Good morning. A jet just lifted off past the window.", Blocked = s => SummitGuest ? null : "Your booking is over" });
            w.St["window"].Add(new Act { Name = "Watch the planes", Minutes = 20, Main = Need.Fun, Gain = 110, Line = "There goes another one." });
            w.St["shower"].Add(new Act { Name = "Take a shower", Minutes = 15, Main = Need.Hygiene, Gain = 380 });
            w.St["pool"].Add(new Act { Name = "Soak in the pool", Minutes = 30, Main = Need.Fun, Gain = 150, Also = new[] { (Need.Hygiene, 60f), (Need.Energy, 40f) }, Pose = Pose.Sit, Line = "Warm water, cold air, jets overhead." });
            w.St["lounger"].Add(new Act { Name = "Lie in the sun", Minutes = 40, Main = Need.Energy, Gain = 90, Also = new[] { (Need.Fun, 50f) }, Pose = Pose.Lie });
        }

        /// The buttons in the elevator. Three floors, and a plate somebody scratched a lizard into.
        void SummitPanel(Workplace w)
        {
            int here = w.SummitZone(You.transform.position);
            LiftPanel.Button Go(int zone, string mark, string sub) => new LiftPanel.Button { Mark = mark, Sub = sub, Lit = zone == 0 || SummitGuest, Here = zone == here, Why = "Room 914 and the roof are for guests. Book at the front desk.", Pick = () => StartCoroutine(SummitRide(w, zone)) };
            LiftPanel.Open(this, "THE SUMMIT", false, new List<LiftPanel.Button> { Go(0, "L", "Lobby"), Go(1, "9", "Room 914"), Go(2, "R", "Pool") }, () => StartCoroutine(LiftDown(w)));
        }

        /// In, the doors shut, a short ride, and out on the other floor.
        IEnumerator SummitRide(Workplace w, int zone)
        {
            if (garageRide) yield break;
            garageRide = true;
            You.ResetAll(); You.Drive(Vector3.zero);
            int from = w.SummitZone(You.transform.position);
            var stand = Flat(w.St["lift" + from].Stand);
            Hud.SetGameUi(true); Sfx("ui_click_002", 0.4f); AirSounds.Under("lift_doors", 0.5f);
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { w.LiftDoors(from, t / 0.7f); yield return null; }
            You.StepTo(stand + Vector3.forward * 1.9f);
            float wait = 0; while (You.Moving && wait < 3) { wait += Time.deltaTime; yield return null; }
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { w.LiftDoors(from, 1 - t / 0.7f); You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, 180, 0), Time.deltaTime * 8); yield return null; }
            w.LiftDoors(from, 0);
            // The same cab on the other floor: you're standing in it when the doors open again.
            var to = Flat(w.St["lift" + zone].Stand);
            You.Place(to + Vector3.forward * 1.9f, 180); Rig.Yaw = 180; Rig.Snap();
            bool up = zone > from; const float ride = 2.8f;
            for (float t = 0; t < ride; t += Time.deltaTime) { RideLabel(true, Workplace.SummitFloor(t < ride / 2 ? from : zone), up); AirSounds.Ride("lift", 0.1f + 0.5f * Mathf.Sin(t / ride * Mathf.PI)); yield return null; }
            AirSounds.Ride("lift", 0); RideLabel(false, 0, up); Hud.SetGameUi(false);
            Sfx("ui_confirmation_002", 0.35f); AirSounds.Under("lift_doors", 0.5f);
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { w.LiftDoors(zone, t / 0.7f); yield return null; }
            You.StepTo(to - Vector3.forward * 0.6f);
            wait = 0; while (You.Moving && wait < 3) { wait += Time.deltaTime; yield return null; }
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { w.LiftDoors(zone, 1 - t / 0.7f); yield return null; }
            w.LiftDoors(zone, 0);
            garageRide = false;
        }
    }

    /// Flips the letters on the close-up flight board into place.
    public class FlapPanel : MonoBehaviour
    {
        readonly List<(Text[] cells, string line, float delay)> rows = new List<(Text[], string, float)>();
        float clock;
        public void Add(Text[] cells, string line, float delay) => rows.Add((cells, line, delay));
        void Update()
        {
            if (clock > 3) return;
            clock += Time.unscaledDeltaTime;
            foreach (var (cells, line, delay) in rows)
            {
                string now = clock < delay ? "" : HallMoves.Ripple("", line, clock - delay);
                for (int i = 0; i < cells.Length; i++) { string s = i < now.Length ? now[i].ToString() : ""; if (cells[i].text != s) cells[i].text = s; }
            }
        }
    }
}
