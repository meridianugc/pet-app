using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour of the phone's Rides app (shots 980-999 and rides-report.txt): the phone, the dial, both
    /// bikes close up and moving, and cars driving over in different parts of town.
    public partial class Life
    {
        /// Faces without a direction, which would shine blinding white.
        static int Nowhere(Transform t)
        {
            int n = 0;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null && mf.sharedMesh.isReadable) foreach (var v in mf.sharedMesh.normals) if (!(v.sqrMagnitude > 0.5f)) n++;
            return n;
        }

        IEnumerator RideCallShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) log.AppendLine("ERROR " + msg + "\n" + trace); };
            Application.logMessageReceived += hook;
            void Cam(Vector3 eye, Vector3 target, float fov)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            void Stand(Vector3 at, float yaw)
            {
                You.ResetAll(); You.Place(at, yaw);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap();
            }
            Hud.CloseModal(); You.ResetAll();
            if (InCar) { MyCar.Stop(); ExitCar(); }
            SetSpeed(1);
            Save.wanted = 0; Save.minute = 11 * 60; Save.carClaimed = true; Save.garage = Mathf.Max(Save.garage, 2);
            Save.fleet.Clear();
            foreach (var name in new[] { "720S", "Skyline GT-R R34", "Trail" }) Save.fleet.Add(new OwnedCar { model = Array.FindIndex(Car.Lineup, x => x.Name == name) });
            RefreshFleet();
            Rig.Bounds = Town.CamBounds;
            var street = new Vector3(20, 0, -53.5f);      // the Main Street sidewalk
            if (!Town.Walkable(street)) { for (int i = 0; i < 40 && !Town.Walkable(street); i++) street.x += 1; }
            log.AppendLine("standing at " + street + ", " + Town.District(street) + ", walkable " + Town.Walkable(street));

            // The phone and the dial.
            Stand(street, 90);
            yield return snap("980-street", 2);
            OpenPhone();
            yield return snap("981-phone", 1);
            OpenRides();
            for (float t = 0; t < 40 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null;
            yield return snap("982-rides-dial", 0.5f);
            Hud.CloseModal();

            // The mountain bike: under you at once, then ridden for a while.
            CallBike();
            log.AppendLine("mountain bike: riding " + (You.Bike != null && You.Bike == myBike) + ", faces pointing nowhere " + Nowhere(myBike.transform));
            yield return snap("983-mountain-bike", 1);
            myBike.Held = true;
            var side = myBike.transform;
            Cam(side.position + side.right * 2.6f + side.forward * 0.9f + Vector3.up * 1.2f, side.position + Vector3.up * 0.85f, 45);
            yield return snap("984-mountain-bike-side", 1);
            Cam(side.position + side.forward * 2.6f - side.right * 1.1f + Vector3.up * 1.3f, side.position + Vector3.up * 0.9f, 45);
            yield return snap("985-mountain-bike-front", 1);
            log.AppendLine("mountain bike: hands off their mark by " + myBike.Off.x.ToString("0.000") + " and " + myBike.Off.y.ToString("0.000") + " m");
            Vector3 from = You.transform.position; float top = 0;
            for (float t = 0; t < 6; t += 1 / 60f) { myBike.Ride(Vector3.right, true, 1 / 60f); top = Mathf.Max(top, myBike.Speed); }
            log.AppendLine("mountain bike: 6 s flat out covers " + (You.transform.position - from).magnitude.ToString("0") + " m, top speed " + top.ToString("0.0") + " m/s");
            You.Bike.Dismount();
            // Up a trail in the mountains, and across the dunes.
            foreach (var (name, spot) in new[] { ("986-bike-mountain", new Vector3(Mtn.East - 60, 0, 0)), ("987-bike-dunes", new Vector3(Dunes.Area.center.x, 0, Dunes.Area.center.y)) })
            {
                var p = spot;
                for (int i = 0; i < 60 && !Town.Walkable(p); i++) p += new Vector3(-2, 0, 3);
                Stand(p, 0); CallBike(); yield return null; myBike.Held = true;
                from = You.transform.position;
                for (float t = 0; t < 4; t += 1 / 60f) myBike.Ride(Vector3.forward, false, 1 / 60f);
                yield return null; yield return null;
                float g = SandFeet.Ground(You.transform.position);
                log.AppendLine(name + ": at " + You.transform.position + " moved " + (You.transform.position - from).magnitude.ToString("0.0") + " m, ground " + g.ToString("0.00") + ", bike height " + myBike.transform.position.y.ToString("0.00"));
                var b = myBike.transform;
                Cam(b.position + b.right * 3.4f + b.forward * 1.5f + Vector3.up * 1.6f, b.position + Vector3.up * 0.8f, 48);
                yield return snap(name, 1);
                if (You.Bike != null) You.Bike.Dismount();
            }

            // The dirt bike.
            Stand(street, 90);
            CallMoto();
            log.AppendLine("dirt bike: riding " + OnMoto + ", width " + moto.Width + ", Mochi on it " + Mochi.Riding + ", faces pointing nowhere " + Nowhere(moto.transform));
            yield return snap("988-dirt-bike", 2);
            log.AppendLine("camera in a shop: " + Town.RoomAt(Rig.Cam.transform.position, out _, out _));
            var m = moto.transform;
            // The close-ups are out in the open, on the dunes.
            var open = new Vector3(Dunes.Area.center.x, 0, Dunes.Area.center.y);
            open.y = Town.GroundY(open.x, open.z, 0);
            m.SetPositionAndRotation(open, Quaternion.identity); moto.Stop();
            yield return null; yield return null;
            foreach (var (name, off) in new[] { ("989-dirt-bike-side", new Vector3(2.7f, 1.2f, 0.6f)), ("990-dirt-bike-front", new Vector3(-1.4f, 1.3f, 2.8f)), ("991-dirt-bike-back", new Vector3(1.3f, 1.8f, -2.9f)) })
            {
                Cam(m.position + m.rotation * off, m.position + Vector3.up * 0.85f, 45);
                yield return snap(name, 1);
            }
            var pose = moto.GetComponent<DirtBike>();
            log.AppendLine("dirt bike: hands off their mark by " + pose.Off.x.ToString("0.000") + " and " + pose.Off.y.ToString("0.000") + " m");
            // Room to turn: lean, speed and turning circle.
            m.SetPositionAndRotation(open, Quaternion.identity); moto.Stop(); moto.Launch(14);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = m; Rig.Snap();
            Dash.ShotGas = 1; Dash.ShotSteer = 0.7f;
            float topMoto = 0; for (float t = 0; t < 3; t += Time.deltaTime) { topMoto = Mathf.Max(topMoto, moto.Speed); yield return null; }
            yield return snap("992-dirt-bike-turn", 0.1f);
            log.AppendLine("dirt bike on the dunes: at " + m.position + ", fastest " + topMoto.ToString("0.0") + " m/s, tilt " + Mathf.DeltaAngle(0, moto.Body.localEulerAngles.z).ToString("0") + " degrees");
            Dash.ShotSteer = 0; Dash.ShotGas = -1;
            moto.Stop(); ExitCar();
            log.AppendLine("stepped off: in car " + InCar + ", your own car back " + (MyCar != moto) + ", riding " + riding);
            yield return snap("993-dirt-bike-parked", 1.5f);

            // Cars driving over: Main Street, home, and a few other places.
            var places = new (string name, Vector3 at)[] { ("main", street), ("home", new Vector3(8, 0, -6.5f)), ("park", street + new Vector3(60, 0, 0)), ("palm", new Vector3(Town.PierX - 40, 0, -630)) };
            for (int k = 0; k < places.Length; k++)
            {
                var (name, at) = places[k];
                for (int i = 0; i < 40 && !Town.Walkable(at); i++) at.z += 1;
                Stand(at, 0);
                yield return null;
                string why = CarCallBlocked();
                if (why != null) { log.AppendLine("car to " + name + " " + at + ": blocked, " + why); continue; }
                if (k == 1) CallPhantom(); else CallCar(k == 0 ? 0 : k == 2 ? -1 : 1);
                if (coming == null) { log.AppendLine("car to " + name + ": no route"); continue; }
                var c = coming; var start = c.Path[0]; float len = (c.Path.Count - 1) * PathStep, off = 0, took = 0, fast = 0;
                var view = Rig.Cam.WorldToViewportPoint(start + Vector3.up); bool seen = view.z > 0 && view.z < 170 && view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1;
                foreach (var q in c.Path) if (!Town.OnRoad(q)) off += PathStep;
                // Stepped at 30 frames a second, so the slow test machine drives it like a phone does.
                bool shot = false;
                while (coming == c && took < 60)
                {
                    ArriveTick(1 / 30f); took += 1 / 30f; fast = Mathf.Max(fast, c.V);
                    if (!shot && c.S > len - 14)
                    {
                        shot = true;
                        var ct = c.Car.transform;
                        Cam(ct.position + ct.forward * 7 + ct.right * 3.5f + Vector3.up * 1.7f, ct.position + Vector3.up * 0.7f, 50);
                        Time.timeScale = 0; yield return snap("99" + (4 + k) + "-car-arrives-" + name, 0.1f); Time.timeScale = 1;
                    }
                }
                var car = c.Car.transform;
                log.AppendLine("car to " + name + ": " + c.Car.Spec.Full + ", " + len.ToString("0") + " m of road (" + off.ToString("0") + " m off it), start in view " + seen + ", took " + took.ToString("0.0") + " s, fastest " + fast.ToString("0.0") + " m/s, stopped " + (car.position - at).magnitude.ToString("0.0") + " m from you, on the road " + Town.OnRoad(car.position) + ", finished " + (coming == null));
                if (k == 0)
                {
                    Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = Quaternion.LookRotation(Flat(car.position - at)).eulerAngles.y; Rig.Snap();
                    yield return snap("998-car-here", 1.5f);
                    EnterCar(); yield return null;
                    log.AppendLine("got in: " + InCar + ", car drives itself " + MyCar.Ai);
                    MyCar.Stop(); ExitCar();
                }
            }
            Application.logMessageReceived -= hook;
            File.WriteAllText(Path.Combine(folder, "rides-report.txt"), log.ToString());
        }
    }
}
