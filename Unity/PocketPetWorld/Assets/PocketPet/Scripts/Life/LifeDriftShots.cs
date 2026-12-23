using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Sidewinder Drift Park (750-779), with real judged runs in different cars.
    public partial class Life
    {
        IEnumerator SlideShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "drift-report.txt"), log.ToString()); }
            void Shoot(string n) => ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + n + ".png" : Path.Combine(folder, n + ".png"));
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60; Save.money = 200000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            Rig.MaxDistanceOverride = 420;
            // Anything that was already standing on this land shows up here.
            foreach (var r in Town.Solids)
            {
                if (!r.Overlaps(Town.DriftArea) || r.width > 20 || r.height > 20) continue;
                int i = Town.DriftNear(new Vector3(r.center.x, 0, r.center.y), -1, out float right);
                if (Mathf.Abs(right) < Town.DriftHalf + 0.5f) Note("ON THE TRACK: " + r + " at " + i);
            }
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            int wasCar = Save.car;
            // The real car, body and all, optionally with an engine build.
            void Take(int car, Car.Model spec)
            {
                MyCar.Stop();        // still rolling from the last run, it would refuse to let you out
                if (InCar) ExitCar();
                UnblockCar(); Destroy(MyCar.gameObject);
                Save.car = car; Save.carBelow = false; SpawnMyCar(false);
                if (spec != null) MyCar.Spec = spec;
                MyCar.transform.SetPositionAndRotation(new Vector3(-290, 0, 362), Quaternion.Euler(0, 160, 0)); MyCar.Stop(); MyCar.Fuel = 100;
                You.Place(MyCar.DriverDoor, 0);
                EnterCar();
            }
            Take(15, null);
            yield return null;
            Car.Model Built(int car, float power, float speed) { var b = Car.Lineup[car]; return new Car.Model { Brand = b.Brand, Name = b.Name, Kit = b.Kit, Accel = b.Accel * power, TopSpeed = b.TopSpeed * speed, Grip = b.Grip, Drag = b.Drag, Drift = b.Drift, Paint = b.Paint }; }
            MyCar.transform.SetPositionAndRotation(new Vector3(Town.DriftGateX, 0, 392), Quaternion.Euler(0, 180, 0)); MyCar.Stop();
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
            yield return snap("750-gate", 4f);
            Cam(new Vector3(-337, 0, 236), 0, 58, 330);
            yield return snap("751-from-above", 1.5f);
            Cam(new Vector3(-222, 1, 190), 200, 16, 46);
            yield return snap("752-first-corner", 1.5f);
            Cam(new Vector3(-336, 1, 214), 200, 18, 44);
            yield return snap("753-hairpin", 1.5f);
            OpenSlide(); slidePick = 0; ShowSlider(true);
            yield return snap("754-pits-solo", 1.2f);
            Save.driftBeat = 31; OpenSlide(); slidePick = 6; ShowSlider(true);
            yield return snap("755-pits-top-rival", 1.2f);

            IEnumerator Go(string name, int car, Car.Model spec, int who, float bot, float want, bool shots)
            {
                Take(car, spec); spec = MyCar.Spec;
                yield return null;
                if (!InCar) { Note(name + " could not get in the car"); yield break; }
                // A steady 30 frames for every second of driving however slow this machine draws, and it only
                // draws the frames we keep.
                int mask = Rig.Cam.cullingMask, frames = 0;
                Time.captureFramerate = 30;
                if (!shots) Rig.Cam.cullingMask = 0;
                OpenSlide(); Save.driftDay = -1; Save.driftBeat = 31; slidePick = who;
                slider = who == 0 ? null : sliders[who - 1]; StartSlide();
                slideBot = bot; slideBotWant = want; botErr = 0; botSteer = 0; botGas = 1; botThink = 0; botHand = false;
                float peak = 0, began = Time.realtimeSinceStartup, give = began + 130; int next = 0;
                var at = new[] { 125, 190, 258, 352, 470, 640, 725 };
                while (SlideOn && !slideCard && Time.realtimeSinceStartup < give)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(MyCar.Slip) < 120 ? Mathf.Abs(MyCar.Slip) : 0);
                    if (shots && next < at.Length && slideI >= at[next]) 
                    {
                        Rig.Cam.cullingMask = mask; yield return null; yield return null;
                        Shoot(name + "-" + (char)('a' + next)); next++;
                        yield return null; yield return null;
                    }
                    if (shots) Rig.Cam.cullingMask = 0;
                    frames++;
                    yield return null;
                }
                Rig.Cam.cullingMask = mask; Time.captureFramerate = 0;
                bool cut = !slideCard;
                slideBot = -1;
                var marks = new StringBuilder(); foreach (var g in markGot) marks.Append(g.ToString("0.0") + " ");
                Note(name + (cut ? " CUT SHORT at " + slideI : "") + " " + frames + " frames in " + (Time.realtimeSinceStartup - began).ToString("0") + " s " + spec.Name + " " + Horsepower(spec) + " hp drift " + spec.Drift + " wild " + Car.WildOf(spec).ToString("0.00") + " | bot " + bot + " want " + want + " | score " + SlideScore.ToString("0.0") + (slideFailed ? " OFF COURSE at " + slideI : "")
                    + " angle " + AngleScore.ToString("0") + " line " + lineScore.ToString("0") + " style " + StyleScore.ToString("0") + " chase " + ChaseScore.ToString("0.0") + " spins " + spinLoss / 10 + " touch " + touchLoss + " peak " + peak.ToString("0") + " marks " + marks
                    + (slider != null ? "| " + slider.Name + " " + slideFoeScore.ToString("0.0") + " won " + slideWon + " pay " + slidePay : ""));
            }
            yield return Go("760-z-battle", 15, null, 4, 1, 50, true);
            yield return snap("761-judges", 0.8f);
            yield return Go("762-z-clumsy", 15, null, 1, 0.5f, 44, false);
            yield return Go("763-built-z", 15, Built(15, 3.15f, 2.08f), 6, 1, 48, false);
            Save.minute = 21 * 60;
            yield return Go("764-built-mustang-night", 13, Built(13, 3.15f, 2.08f), 6, 1, 50, true);
            yield return snap("765-mustang-card", 0.8f);
            Save.minute = 14 * 60;
            yield return Go("766-mustang", 13, null, 5, 1, 50, false);
            yield return Go("767-sti", 14, null, 3, 0.75f, 48, false);
            yield return Go("768-wagon", 0, null, 1, 1, 48, false);
            SlideQuit(true);
            Take(wasCar, null); Rig.Mode = CameraRig.View.Overview;
            // The regulars out on their own.
            for (float t = 0; t < 3; t += Time.deltaTime) yield return null;
            var pair = sliders[lapPair[1]].Ride.transform;
            Cam(pair.position + pair.forward * 6, pair.eulerAngles.y + 150, 12, 22);
            yield return snap("769-regulars", 0.05f);
            Rig.MaxDistanceOverride = 0;
        }
    }
}
