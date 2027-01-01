using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Coasters, the log flume and the drop tower out West (WestRides.cs): walk in at the gate and you're in the front row, seen from
    /// your own eyes. When it's back in the station you step off beside it.
    public partial class Life
    {
        float westRideWait; bool westRideArmed = true, westRideHold; WestRide westRiding;
        static Vector3 RideSpot(WestRide r, Vector3 at) => r.Root.TransformPoint(at);

        void WestRideTick(bool there, Vector3 me)
        {
            if (!there) { westRideWait = 0; westRideArmed = true; return; } if (palmBusy || InCar || Inside || !You.gameObject.activeInHierarchy) { westRideWait = 0; return; }
            WestRide at = null; for (int i = PocketPet.Town.Rides.Count - 1; i >= 0; i--) { var r = PocketPet.Town.Rides[i]; if (r.Root == null) { PocketPet.Town.Rides.RemoveAt(i); continue; } var g = RideSpot(r, r.Gate); float dx = g.x - me.x, dz = g.z - me.z; if (dx * dx + dz * dz < 1.1f * 1.1f && Mathf.Abs(Abroad.Feet - g.y) < 1.5f) at = r; }
            if (at == null) { westRideArmed = true; westRideWait = 0; return; } if (!westRideArmed) return; westRideWait += Time.deltaTime; if (westRideWait < 0.35f) return; westRideArmed = false; westRideWait = 0; if (!CanBuy(Save, at.Price)) { Hud.Say("$" + at.Price, Hud.Coral, 1.5f); return; } StartCoroutine(WestRideGo(at));
        }

        /// Everything at one spot of the ride: the train, you in its front row, and your eyes.
        void WestRideFrame(WestRide r, float run)
        {
            r.Run = run; r.Place(run); var car = r.Cars[0]; var seat = car.TransformPoint(r.Seat); SitHere(seat, car.rotation); Abroad.Feet = seat.y; float fast = r.Speed(run), air = run > r.Top ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(9, 15, fast)) : 0;
            if (You.Hands != null) You.Hands.At = car.TransformPoint(r.Seat + new Vector3(0, Mathf.Lerp(0.3f, 0.98f, air), Mathf.Lerp(0.62f, 0.72f, air))); var cam = Rig.Cam; Vector3 eye, look, head;
            if (r.Swing > 0) { eye = car.TransformPoint(r.Seat + new Vector3(0, 0.78f, 0.2f)); look = eye + car.forward * 10 + Vector3.down * 1.6f; head = Vector3.Slerp(Vector3.up, car.up, 0.6f); } else if (r.Tower > 0) { eye = car.TransformPoint(r.Seat + new Vector3(0, 0.78f, 0.28f)); look = eye + car.forward * 10 + Vector3.down * 3.2f; head = Vector3.up; } else { r.Rail.Eye(run, out eye, out look, out head, -r.Ahead, r.Eye); eye = r.Root.TransformPoint(eye); look = r.Root.TransformPoint(look); head = r.Root.TransformDirection(head); }
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, head)); cam.fieldOfView = 66 + Mathf.InverseLerp(5, 26, fast) * 12; Rig.Focus = car.position;
        }

        IEnumerator WestRideGo(WestRide r)
        {
            if (palmBusy || r.Root == null || r.Cars.Count == 0) yield break; BeginPalmGame(); Spend(r.Price, r.Name); Sfx("jingle_money", 0.4f); westRiding = r; r.Ridden = true; You.Drive(Vector3.zero); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; float near = Rig.Cam.nearClipPlane; Rig.Cam.nearClipPlane = 0.25f; float run = 0, end = r.Length; bool over = false;
            if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Rail, r.Cars[0].position + Vector3.up, false);
            while (run < end - 0.1f && r.Root != null)
            {
                if (westRideHold) { WestRideFrame(r, run); yield return null; continue; }
                // A hitch pauses the ride for a moment instead of throwing you down the track.
                run = r.Advance(run, Mathf.Min(Time.deltaTime, Shooting ? 0.3f : 0.07f)); WestRideFrame(r, run); if (!over && run > r.Top + (r.Timed ? 0.3f : 12)) { over = true; Buzz(); }
                if (r.Wet && skiSpray != null && run > r.Top && r.Speed(run) > 8 && r.Cars[0].localPosition.y < 1.6f) { skiSpray.transform.position = r.Cars[0].position + r.Cars[0].forward * 1.6f; skiSpray.transform.rotation = Quaternion.LookRotation(Vector3.up + r.Cars[0].forward * 0.4f); skiSpray.Emit(8); }
                yield return null;
            }
            Rig.Cam.nearClipPlane = near; westRiding = null; if (You.Hands != null) You.Hands.Clear(); Save.coasterRides++; Save[Need.Fun] += 45; if (r.Root != null) { var g = RideSpot(r, r.Gate); var p = RideSpot(r, r.Exit); r.Rest(8); Abroad.Feet = p.y; float yaw = Yaw(g, p); EndPalmGame(Footing(p), yaw); Rig.Yaw = yaw; } else EndPalmGame(Footing(You.transform.position), 0); Rig.Snap(); Sfx("jingle_skill", 0.4f);
        }
    }
}
