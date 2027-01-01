using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Back to the game within half an hour, and the phone has closed it in the meantime (it does that to big games when another app
    /// needs the room): you're standing or sitting in your car right where you were, not at home.
    /// Where that isn't somewhere a fresh start could put you (a room, a job, a flight), it's the last place it could: the door you went in by.
    public partial class Life
    {
        const long BackWithin = 30 * 60;
        class LeftOff { public string Land; public bool Car, Parked; public int Model; public Vector3 At, CarAt; public float Yaw, CarYaw, Feet; }
        LeftOff leftOff; float leftLook; Vector3? cameBackAt;

        /// Somewhere out in the open with nothing going on that holds on to you.
        bool SpotToKeep()
        {
            if (Town == null || You == null || creator != null || Inside || InTower || Underground || OnContract || DeepAway || Deployed || InBootCamp || armyScript || InPlane || InTank || InHeli || InShip || InJet || bullOn || lakeRide
                || flying || boarded || EuroAboard || You.Mover != null && You.Mover != CoverMove /* that one is on whenever you walk */ || You.InAir || baseRun != null || garageRide || onCoaster || towerRide || liftBusy || LabBusy || Lab.Down || Basement.Here != null || Aloft || Sniping || dying || testing || boosting || carStolen || Save.jail != "" || StripOn || SlideOn || GpOn || ScoreOn || UnderFight) return false;
            var me = MePos; if (CargoTunnel.In(me) || ParkingGarage.At(me) != null || CarBays.At(me) != null || AirHouse.At(me) != null || Vessel.Here != null || WestDive.InTube(me.x, me.z, out _) && me.y < -0.5f || Abroad.Here != null && Abroad.TunnelAt(me) != null) return false;
            if (InCar) return OwnCar && MyCar != null && !MyCar.Upset;
            return You.gameObject.activeSelf && !You.Lying && Mathf.Abs(YouAt.y - SandFeet.Ground(You.transform.position)) < 0.7f;
        }

        void KeepSpot()
        {
            if (!SpotToKeep()) return;
            bool own = OwnCar && !Save.carBelow && Save.carGarage == 0 && MyCar.gameObject.activeSelf; var l = leftOff ??= new LeftOff();
            l.Land = Abroad.Here != null ? Abroad.Here.Id : ""; l.Car = InCar; l.Model = Save.car; l.Feet = Abroad.Feet;
            l.At = InCar ? MyCar.transform.position : You.transform.position; l.Yaw = (InCar ? MyCar.transform : You.transform).eulerAngles.y;
            l.Parked = own && !InCar; if (l.Parked) { l.CarAt = MyCar.transform.position; l.CarYaw = MyCar.transform.eulerAngles.y; }
        }

        void ReturnTick()
        {
            if (Shooting || Time.unscaledTime < leftLook) return;
            leftLook = Time.unscaledTime + 1; KeepSpot();
        }

        /// Another app is coming to the front: it's written into the save, and only then, so a crash still starts you at home.
        void LeavingNow()
        {
            KeepSpot(); Save.leftAt = 0; if (leftOff == null) return;
            // Brought back here and gone again without getting anywhere: maybe you're stuck. Next time it's home.
            if (cameBackAt != null && Flat(leftOff.At - cameBackAt.Value).magnitude < 3) return;
            var l = leftOff; Save.leftAt = UnixNow; Save.leftLand = l.Land; Save.leftCar = l.Car; Save.leftParked = l.Parked; Save.leftModel = l.Model; Save.leftFeet = l.Feet;
            Save.leftX = l.At.x; Save.leftY = l.At.y; Save.leftZ = l.At.z; Save.leftYaw = l.Yaw; Save.leftCarX = l.CarAt.x; Save.leftCarY = l.CarAt.y; Save.leftCarZ = l.CarAt.z; Save.leftCarYaw = l.CarYaw;
        }

        /// This launch goes back to where you were (asked once, at the start: whatever goes wrong, the next one starts at home).
        bool comeBack;
        void AskComeBack() { long gone = UnixNow - Save.leftAt; comeBack = Save.leftAt > 0 && gone >= 0 && gone < BackWithin && Save.leftLand == Save.abroad && Save.created; Save.leftAt = 0; }

        Vector3 LeftSpot => new Vector3(Save.leftX, Save.leftY, Save.leftZ);

        /// At home; abroad it comes after the land is there (ResumeAbroad).
        IEnumerator ComeBackHome()
        {
            if (!comeBack || Save.leftLand != "") yield break;
            yield return null;
            string how; try { how = ComeBack(); } catch (System.Exception e) { how = "it broke: " + e.Message; Debug.LogException(e); }
            Perf?.Write("BACK WHERE YOU WERE: " + how);
        }

        string ComeBack()
        {
            comeBack = false; if (Inside || InTower || InCar || Save.jail != "" || You == null) return "no, somewhere else already";
            var at = LeftSpot; bool same = MyCar != null && Save.carClaimed && !Save.repo && Save.leftModel == Save.car && !Save.carBelow;
            if (Save.leftCar && !same) return "no, not the same car";
            if (Save.leftParked && same && Save.carGarage == 0) PutOwnCar(new Vector3(Save.leftCarX, Save.leftCarY, Save.leftCarZ), Save.leftCarYaw);
            if (Save.leftCar)
            {
                PutOwnCar(at, Save.leftYaw); You.ResetAll(); You.Grid = null; You.Place(new Vector3(at.x, 0, at.z), Save.leftYaw); Abroad.Feet = at.y; EnterCar(); if (!InCar) return "no, the car didn't open";
            }
            else
            {
                You.ResetAll(); if (Save.leftLand != "") You.Grid = null;
                bool Open(Vector3 p) => You.InTown(p) ? Town.Walkable(p) : You.Grid != null && You.Grid.Walkable(HouseGrid.ToCell(p));
                // Something stands there by now, or you stood in a doorway: right beside it, then.
                var was = at; for (float far = 0.5f; far <= 4 && !Open(at); far += 0.5f) for (int a = 0; a < 16; a++) { var p = was + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * far; if (Open(p)) { at = p; break; } }
                if (!Open(at)) return $"no, something stands at {at:0}";
                You.Place(at, Save.leftYaw); Abroad.Feet = Save.leftFeet; Mochi.transform.position = at - Quaternion.Euler(0, Save.leftYaw, 0) * Vector3.forward * 1.2f;
                Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Overview; Rig.Focus = at; Rig.Yaw = Save.leftYaw; Rig.FollowTarget = You.transform; Rig.Snap();
            }
            cameBackAt = at; Physics.SyncTransforms(); if (Abroad.Here != null) Abroad.Stream(at, true);
            return (Save.leftCar ? "in your car at " : "on foot at ") + at.ToString("0");
        }

        void PutOwnCar(Vector3 at, float yaw) { MyCar.gameObject.SetActive(true); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); SaveCar(); PlaceCarThing(); }
    }
}
