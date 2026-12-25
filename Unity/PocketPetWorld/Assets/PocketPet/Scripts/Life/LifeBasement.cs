using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The garage under your building, on foot: walk from your car into the elevator, press a floor and
    /// ride up into the tower, or press P upstairs and ride back down to your car. You see the whole ride.
    public partial class Life
    {
        bool padAsked;

        void SetUpBasements() => WireBasements(false);

        void WireBasements(bool far)
        {
            foreach (var b in Basement.All)
            {
                if (b.Far != far) continue;
                var view = BasementView.Of(b); if (view == null || far && view.GetComponentInChildren<Thing>(true) != null) continue;
                var garage = b; var go = new GameObject("Garage elevator"); go.transform.SetParent(view.transform, false); go.transform.position = b.LiftCab + Vector3.up * (b.Origin.y - b.Deep);
                var col = go.AddComponent<BoxCollider>(); col.center = Vector3.up * 1.5f; col.size = new Vector3(b.Cab.width, 3, b.Cab.height);
                var t = go.AddComponent<Thing>(); t.Id = "garagelift"; t.Title = b.Name; t.Stand = b.LiftStand; t.Face = b.LiftOut + 180;
                t.Add(new Act { Name = "Take the elevator", Dial = true, Minutes = 0, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenBasementPad(garage) });
            }
        }

        /// Stepping into the cab is enough: the floor buttons come up by themselves.
        void BasementTick()
        {
            var b = Basement.Here;
            if (b == null || InCar || garageRide) { padAsked = false; return; }
            var q = b.Local(You.transform.position.x, You.transform.position.z);
            if (!b.Cab.Contains(q) || q.y > b.Cab.yMax - 0.7f) { padAsked = false; return; }
            if (padAsked || Hud.Busy) return;
            padAsked = true; You.ResetAll(); OpenBasementPad(b);
        }

        void OpenBasementPad(Basement b)
        {
            if (garageRide || InCar) return;
            if (b.Id != Basement.FirstId) { OpenHomePad(b, null, HomeStop.Garage); return; }
            const int kind = 1; bool mine = TowerOpen(kind);
            Hud.OpenModal(TowerName(kind) + " · elevator", new Vector2(1300, 790), out var body);
            FloorPad(body, f => f == 1 ? "L" : f.ToString(), f => FloorLabel(kind, f), f => f != 1 && !mine, f =>
            {
                if (f != 1 && !mine) { Toast("That floor needs a resident's key card. The lobby is open to everyone.", true); return; }
                Hud.CloseModal(); StartCoroutine(RideSafely(RideFromGarage(b, f)));
            }, 0, () => { });
        }

        IEnumerator BasementDoors(BasementView v, float to)
        {
            v.Hold = to; float wait = 0;
            while (Mathf.Abs(v.Open - to) > 0.02f && wait < 3) { wait += Time.deltaTime; yield return null; }
        }

        /// The cab and you in it, from one height to the other.
        IEnumerator BasementCab(BasementView v, float from, float to, float seconds, bool starts)
        {
            for (float t = 0; ; t += Time.deltaTime / seconds)
            {
                t = Mathf.Min(t, 1); float y = Mathf.Lerp(from, to, starts ? t * t : 1 - (1 - t) * (1 - t));
                var lp = v.Cab.localPosition; lp.y = y; v.Cab.localPosition = lp; ParkingGarage.FootY = v.B.Origin.y + y;
                You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, v.B.LiftOut, 0), Time.deltaTime * 7);
                if (Mochi != null && !Mochi.Riding && !MochiAway && (Mochi.transform.position - You.transform.position).magnitude < 9) Mochi.transform.position = Vector3.MoveTowards(Mochi.transform.position, v.B.World(v.B.Cab.center.x + 0.8f, 0, v.B.Cab.center.y - 0.4f), Time.deltaTime * 6);
                if (t >= 1) yield break;
                yield return null;
            }
        }

        const float CabCut = -2.6f;       // where the garage's shaft ends and the tower's glass one takes over: your head is still under the street

        IEnumerator RideFromGarage(Basement b, int floor)
        {
            const int kind = 1; var v = BasementView.Of(b);
            if (garageRide || towerRide || InCar || v == null) yield break;
            garageRide = true; You.ResetAll(); You.Drive(Vector3.zero);
            yield return BasementDoors(v, 1);
            Basement.Riding = true;
            yield return WalkStraight(b.LiftCab);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.4f) { You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, b.LiftOut, 0), Time.deltaTime * 9); yield return null; }
            Sfx("ui_click_002", 0.5f);
            yield return BasementDoors(v, 0);
            Hud.SetGameUi(true); RideLabel(true, 0, true);
            yield return BasementCab(v, -b.Deep, CabCut, 2.2f, true);
            Basement.Riding = false; Basement.Here = null; ParkingGarage.FootY = 0; garageRide = false;
            var home = v.Cab.localPosition; home.y = -b.Deep; v.Cab.localPosition = home; v.Hold = null;
            // The same ride goes on in the tower's glass cab.
            towerRide = true;
            EnterTower(kind, 1); You.Place(Tower.CabStand, 0); Hud.SetGameUi(true);
            if (floor > 1) yield return TowerRun(1, floor, true);
            yield return TowerArrive(kind, floor);
        }

        /// P on the tower's buttons: down past the lobby and out beside the cars.
        IEnumerator RideToGarage(Basement b)
        {
            var v = BasementView.Of(b);
            if (garageRide || towerRide || !InTower || v == null) yield break;
            towerRide = true; float from = Tower.OnFloor;
            yield return TowerBoard();
            if (from > 1) yield return TowerRun(from, 1, false, true);
            Tower.TowerRide(false, 1);
            LeaveTower(); towerRide = false; garageRide = true;
            Basement.Riding = true; Basement.Here = b; ParkingGarage.FootY = b.Origin.y + CabCut; You.Place(b.LiftCab, b.LiftOut);
            v.Hold = 0; var lp = v.Cab.localPosition; lp.y = CabCut; v.Cab.localPosition = lp;
            Rig.ShoulderFrom(b.LiftOut); Rig.Snap(); RideLabel(true, 0, false);
            yield return BasementCab(v, CabCut, -b.Deep, 2.4f, false);
            Sfx("ui_confirmation_002", 0.35f);
            RideLabel(false, 0, false); Hud.SetGameUi(false);
            yield return BasementDoors(v, 1);
            yield return WalkStraight(b.LiftStand);
            Basement.Riding = false; garageRide = false; v.Hold = null;
            if (Save.carGarage == b.Id) Toast("Your " + CarName(Save.car) + " is in " + b.BayName(Save.carBay) + ".");
        }
    }
}
