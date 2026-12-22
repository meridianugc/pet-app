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
            var was = MyCar.Spec;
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

            IEnumerator Go(string name, Car.Model spec, int who, float bot, float want, bool shots)
            {
                MyCar.Spec = spec;
                OpenSlide(); Save.driftDay = -1; Save.driftBeat = 31; slidePick = who;
                slider = who == 0 ? null : sliders[who - 1]; StartSlide();
                slideBot = bot; slideBotWant = want; botErr = 0; botSteer = 0; botGas = 1; botThink = 0; botHand = false;
                float peak = 0, give = Time.realtimeSinceStartup + 130; int next = 0;
                var at = new[] { 125, 190, 258, 352, 470, 640, 725 };
                while (SlideOn && !slideCard && Time.realtimeSinceStartup < give)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(MyCar.Slip) < 120 ? Mathf.Abs(MyCar.Slip) : 0);
                    if (shots && next < at.Length && slideI >= at[next]) { Shoot(name + "-" + (char)('a' + next)); next++; }
                    yield return null;
                }
                slideBot = -1;
                var marks = new StringBuilder(); foreach (var g in markGot) marks.Append(g.ToString("0.0") + " ");
                Note(name + " " + spec.Name + " " + Horsepower(spec) + " hp drift " + spec.Drift + " wild " + Car.WildOf(spec).ToString("0.00") + " | bot " + bot + " want " + want + " | score " + SlideScore.ToString("0.0") + (slideFailed ? " OFF COURSE at " + slideI : "")
                    + " angle " + AngleScore.ToString("0") + " line " + lineScore.ToString("0") + " style " + StyleScore.ToString("0") + " chase " + ChaseScore.ToString("0.0") + " spins " + spinLoss / 10 + " touch " + touchLoss + " peak " + peak.ToString("0") + " marks " + marks
                    + (slider != null ? "| " + slider.Name + " " + slideFoeScore.ToString("0.0") + " won " + slideWon + " pay " + slidePay : ""));
            }
            var z = Car.Lineup[15]; var mustang = Car.Lineup[13];
            yield return Go("760-z-battle", z, 4, 1, 50, true);
            yield return snap("761-judges", 0.8f);
            yield return Go("762-z-clumsy", z, 1, 0.5f, 44, false);
            yield return Go("763-built-z", Built(15, 3.15f, 2.08f), 6, 1, 48, false);
            Save.minute = 21 * 60;
            yield return Go("764-built-mustang-night", Built(13, 3.15f, 2.08f), 6, 1, 50, true);
            yield return snap("765-mustang-card", 0.8f);
            Save.minute = 14 * 60;
            yield return Go("766-mustang", mustang, 5, 1, 50, false);
            yield return Go("767-sti", Car.Lineup[14], 3, 0.75f, 48, false);
            yield return Go("768-wagon", Car.Lineup[0], 1, 1, 48, false);
            SlideQuit(true);
            MyCar.Spec = was;
            // The regulars out on their own.
            for (float t = 0; t < 3; t += Time.deltaTime) yield return null;
            var pair = sliders[lapPair[1]].Ride.transform;
            Cam(pair.position + pair.forward * 6, pair.eulerAngles.y + 150, 12, 22);
            yield return snap("769-regulars", 0.05f);
            Rig.MaxDistanceOverride = 0;
        }
    }
}
