using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Using the city parking garages: drive up the ramps and park in a bay (your car stays there
    /// until you come back for it, even after you close the game), walk in off the street, ride the
    /// glass elevator, and drive off in any of your cars that's parked there.
    public partial class Life
    {
        bool garageRide, tucking;
        CapsuleCollider myCapsule;

        void SetUpGarages()
        {
            foreach (var g in ParkingGarage.All)
            {
                var view = GarageView.Of(g);
                if (view == null) continue;
                var garage = g;
                var go = new GameObject("Garage elevator");
                go.transform.SetParent(view.transform, false);
                go.transform.position = g.LiftCab;
                var col = go.AddComponent<BoxCollider>();
                float top = g.Top + 3.2f;
                col.center = Vector3.up * (top / 2);
                col.size = new Vector3(ParkingGarage.Shaft.width, top, ParkingGarage.Shaft.height);
                var t = go.AddComponent<Thing>();
                t.Id = "garagelift"; t.Title = g.Name;
                t.Stand = g.LiftStand; t.Face = 180;
                t.Add(new Act { Name = "Take the elevator", Dial = true, Minutes = 0, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenGarageDial(garage) });
            }
        }

        /// The car you're driving is one of your own (not the Phantom, a rental, a test drive or a boat).
        bool OwnCar => MyCar != null && Save.carClaimed && !riding && !superOut && !boating && !renting && !testing && !crewRide;

        void ParkTick()
        {
            if (ParkingGarage.All.Count == 0) return;
            if (InCar)
            {
                Vessel.Here = null; Vessel.Seated = false;
                var p = MyCar.transform.position;
                Basement.Here = Basement.At(p);
                bool inside = ParkingGarage.At(p) != null || Basement.Here != null;
                ParkingGarage.OnFoot = false;
                ParkingGarage.FootY = inside ? p.y : 0;
                GarageView.Viewer = p;
                if (OwnCar && Save.carGarage > 0)
                {
                    var g = CarBays.ById(Save.carGarage);
                    if (g == null || (g.BaySpot(Save.carBay) - p).magnitude > 2.5f) Save.carGarage = 0;     // you've pulled out
                }
            }
            else
            {
                var p = You.transform.position;
                var g = ParkingGarage.At(p);
                bool down = false;
                float deck = float.NaN;
                if (HomeLift.Aboard != null) { }
                else if (garageRide || ShopIn != null && !(ShopIn == Vault && InStrong) || InTower || Rooftops.Aloft || !Vessel.Feel(p, out deck)) { if (Vessel.Here != null) { Vessel.Here = null; ParkingGarage.FootY = 0; } deck = float.NaN; }
                Vessel.Seated = Vessel.Here != null && (You.Sitting || You.Lying);
                if (!float.IsNaN(deck)) ParkingGarage.FootY = deck;
                else if (!garageRide && ShopIn == null && Basement.GroundY(p.x, p.z, Basement.Feet, out float under)) { ParkingGarage.FootY = under; down = true; }
                else if (!garageRide) ParkingGarage.FootY = g != null ? g.GroundY(p.x, p.z, ParkingGarage.FootY) : AirHouse.At(p) is AirHouse air ? air.GroundY(p.x, p.z, ParkingGarage.FootY) : Trailer.Feet(p, out float bed) ? bed : Hall.Feet(p);
                p.y = ParkingGarage.FootY;
                if (!Basement.Riding) Basement.Here = down ? Basement.At(p) : null;
                ParkingGarage.OnFoot = g != null || Basement.Here != null || Vessel.Here != null;
                GarageView.Viewer = p;
            }
            BasementTick();
            if (myCapsule == null) myCapsule = You.GetComponent<CapsuleCollider>();
            if (myCapsule != null)
            {
                float y = 0.9f + (InCar || Vessel.Seated ? 0 : Lab.GroundY(You.transform.position, out float lab) ? lab : ParkingGarage.FootY);
                if (Mathf.Abs(myCapsule.center.y - y) > 0.01f) myCapsule.center = new Vector3(0, y, 0);
            }
            ParkingGarage.OwnCars.Clear(); Basement.OwnCars.Clear();
            void Stands(Car c)
            {
                if (c != null && c.gameObject.activeInHierarchy && Basement.In(c.transform.position)) { Basement.OwnCars.Add((c.transform.position, c.transform.eulerAngles.y)); return; }
                if (c == null || !c.gameObject.activeInHierarchy || ParkingGarage.At(c.transform.position) == null) return;
                ParkingGarage.OwnCars.Add((c.transform.position, Mathf.Abs(c.transform.forward.z) > 0.7f));
            }
            Stands(MyCar);
            foreach (var c in fleetCars) Stands(c);
        }

        // ---------- Parking ----------

        /// Is one of your own cars already in this bay? (Not counting the one you're using.)
        bool BayTaken(IBays g, int bay) => Save.fleet.Exists(o => o.garage == g.Id && o.bay == bay);

        string ParkedAt(int garage, int bay)
        {
            var g = CarBays.ById(garage);
            return g == null ? "" : g.Name + "  ·  " + g.BayName(bay);
        }

        bool ParkAction(out string text, out System.Action act)
        {
            text = null; act = null;
            if (!OwnCar && !(renting && MyCar == rental) || Mathf.Abs(MyCar.Speed) > 0.6f) return false;
            var p = MyCar.transform.position;
            var g = CarBays.At(p);
            if (g == null) return false;
            int bay = g.BayAt(p);
            if (!g.Valid(bay) || BayTaken(g, bay)) return false;
            text = "Park in bay " + g.BayNumber(bay);
            act = () => StartCoroutine(TuckIn(g, bay));
            return true;
        }

        /// The car rolls the last bit so it stands straight between the lines, and you get out.
        IEnumerator TuckIn(IBays g, int bay)
        {
            if (tucking || !InCar) yield break;
            tucking = true;
            MyCar.Stop();
            var car = MyCar.transform;
            Vector3 from = car.position, to = g.BaySpot(bay);
            float yaw = g.BayYaw(bay);
            if (Mathf.Abs(Mathf.DeltaAngle(car.eulerAngles.y, yaw)) > 90) yaw += 180;      // you backed in
            Quaternion a = car.rotation, b = Quaternion.Euler(0, yaw, 0);
            float time = Mathf.Clamp((to - from).magnitude * 0.45f + Quaternion.Angle(a, b) / 90, 0.05f, 1.1f);
            for (float t = 0; t < 1; t += Time.deltaTime / time)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                car.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(a, b, k));
                yield return null;
            }
            car.SetPositionAndRotation(to, b);
            MyCar.Stop();
            tucking = false;
            ExitCar();
        }

        /// Called when you step out of your own car: if it stands in a garage bay, that's where it stays.
        /// True when the garage has dealt with it.
        bool ParkedInGarage()
        {
            if (TowParked()) return true;
            Save.carGarage = 0;
            var p = MyCar.transform.position;
            var g = CarBays.At(p);
            if (g == null) return false;
            int bay = g.BayAt(p);
            if (p.z < -5000 && !(OwnCar && g is Basement deep && deep.West)) return true;       // the rental abroad just waits where you left it
            if (g.Valid(bay) && !BayTaken(g, bay))
            {
                Save.carGarage = g.Id; Save.carBay = bay;
                Sfx("ui_confirmation_002", 0.4f);
                Toast("Parked in " + g.Name + ", " + g.BayName(bay) + ". It stays here until you come back for it."
                    + (((g as ParkingGarage)?.Side ?? 0) == 0 ? "" : bay < ParkingGarage.PerLevel ? " Follow the blue line to the terminal." : " Take the elevator down, then follow the blue line to the terminal."));
            }
            else Toast("You're not in an open bay. Pull into one and your car stays parked here.", true);
            return true;
        }

        /// Where you step out in a garage: beside the driver's door, or the other side if that's blocked.
        Vector3 GarageDoorStep(Vector3 door)
        {
            var t = MyCar.transform;
            var at = t.position;
            ParkingGarage.FootY = at.y;
            foreach (var spot in new[] { door, at + t.right * 1.25f, at - t.forward * (MyCar.Length / 2 + 0.6f), at + t.forward * (MyCar.Length / 2 + 0.6f) })
                if (!ParkingGarage.Wall(at, spot, false) && !Basement.Stops(at, spot, false)) { door = spot; break; }
            door.y = 0;
            return door;
        }

        /// Another of your cars, waiting in a garage bay: get in and go. The one you were using stays
        /// where it's parked, or goes home if you left it out on the street.
        void TakeFromGarage(int i)
        {
            if (InCar || i < 0 || i >= Save.fleet.Count) return;
            if (superOut) { Toast("Park the Phantom first.", true); return; }
            if (testing) { Toast("Finish the test drive first.", true); return; }
            var o = Save.fleet[i];
            var g = CarBays.ById(o.garage);
            if (g == null || g is Trailer on && TowLocked(on, o.bay)) return;
            SwapTo(i, false, g.BaySpot(o.bay), g.BayYaw(o.bay));
            EnterCar();
        }

        // ---------- The elevator ----------

        void OpenGarageDial(ParkingGarage g)
        {
            if (garageRide || InCar) return;
            int here = g.LevelAt(ParkingGarage.FootY);
            var items = new List<RadialDial.Item>();
            for (int l = 0; l < g.Levels; l++)
            {
                int level = l;
                var mine = new List<string>();
                OwnedCar photo = null;
                if (Save.carGarage == g.Id && Save.carBay / ParkingGarage.PerLevel == l) { mine.Add(CarName(Save.car)); photo = PackCurrent(); }
                foreach (var o in Save.fleet)
                    if (o.garage == g.Id && o.bay / ParkingGarage.PerLevel == l) { mine.Add(CarName(o.model)); photo ??= o; }
                int open = 0;
                for (int b = l * ParkingGarage.PerLevel; b < (l + 1) * ParkingGarage.PerLevel; b++) if (g.Valid(b) && !BayTaken(g, b)) open++;
                if (Save.carGarage == g.Id && Save.carBay / ParkingGarage.PerLevel == l) open--;
                var item = new RadialDial.Item
                {
                    Label = l == 0 && g.Side != 0 ? "Terminal" : g.LevelName(l),
                    Sub = (l == here ? "You're here  ·  " : "") + (mine.Count > 0 ? "Your " + string.Join(", ", mine) : open + " open bays"),
                    Tag = mine.Count > 0 ? (mine.Count == 1 ? "Your car" : mine.Count + " cars") : null,
                    Icon = l == 0 ? g.Side != 0 ? "airplane" : "motorway" : l == g.Levels - 1 ? "sunset" : "elevator",
                    Tint = Shapes.Hex(Town.LevelTint(l)),
                    Current = l == here, Enabled = l != here,
                    Pick = () => StartCoroutine(GarageRide(g, level)),
                };
                // A level with a car of yours on it shows that car.
                if (photo != null) { var o = photo; item.Icon = null; item.ModelKey = CarKey(o); item.Model = r => CarForPhoto(r, o); }
                items.Add(item);
            }
            Hud.OpenDial(g.Name, items, new RadialDial.Options { Icon = "elevator" });
        }

        /// Into the cab, the doors close, and up or down you go behind the glass. No fade, no skipping.
        IEnumerator GarageRide(ParkingGarage g, int to)
        {
            var view = GarageView.Of(g);
            if (garageRide || InCar || view == null) yield break;
            garageRide = true;
            You.ResetAll();
            You.Drive(Vector3.zero);
            int from = g.LevelAt(ParkingGarage.FootY);
            view.CabGoal = from;
            float wait = 0;
            while ((!view.CabHere(from) || view.DoorsOpen(from) < 0.8f) && wait < 6) { wait += Time.deltaTime; yield return null; }
            ParkingGarage.RideY = ParkingGarage.FootY = from * ParkingGarage.H;
            yield return WalkStraight(g.LiftCab);
            view.HoldDoors = true;
            // Turn round to face the doors.
            for (float t = 0; t < 1; t += Time.deltaTime / 0.45f) { Turn(); yield return null; }
            while (view.DoorsOpen(from) > 0.02f) { Turn(); yield return null; }
            Sfx("ui_click_002", 0.4f);
            view.CabGoal = to;
            wait = 0;
            while (!view.CabHere(to) && wait < 30) { wait += Time.deltaTime; Turn(); yield return null; }
            ParkingGarage.RideY = ParkingGarage.FootY = to * ParkingGarage.H;
            Sfx("ui_confirmation_002", 0.35f);
            view.HoldDoors = false;
            wait = 0;
            while (view.DoorsOpen(to) < 0.8f && wait < 4) { wait += Time.deltaTime; Turn(); yield return null; }
            yield return WalkStraight(g.LiftStand + Vector3.forward * 0.9f);
            ParkingGarage.RideY = -1;
            garageRide = false;

            void Turn()
            {
                ParkingGarage.RideY = ParkingGarage.FootY = view.CabY;
                You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.identity, Time.deltaTime * 7);
                Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, 0, Time.deltaTime * 4);
                RideAlong();
            }
            // Mochi stands beside you in the cab.
            void RideAlong()
            {
                if (Mochi == null || Mochi.Riding || (Mochi.transform.position - You.transform.position).magnitude > 9) return;
                Mochi.transform.position = Vector3.MoveTowards(Mochi.transform.position, g.LiftCab + new Vector3(0.75f, 0, -0.5f), Time.deltaTime * 6);
            }
        }

        IEnumerator WalkStraight(Vector3 to)
        {
            You.StepTo(to);
            float wait = 0;
            while (You.Moving && wait < 5) { wait += Time.deltaTime; yield return null; }
            to.y = 0;
            You.transform.position = to;
        }
    }
}
