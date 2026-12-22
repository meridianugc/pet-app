using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Redline Dragway, with a few real passes driven start to finish.
    public partial class Life
    {
        IEnumerator StripShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "strip-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            Rig.MaxDistanceOverride = 260;
            void PutCar(Vector3 at, float yaw) { MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); Rig.Snap(); }
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            Dash.ShotGas = 0; Dash.ShotSteer = 0;
            PutCar(new Vector3(-336, 0, 440), 0);
            yield return new WaitForSecondsRealtime(3);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
            OpenPits();
            yield return snap("726-pits-earl", 2f);
            stripPick = 5; ShowPit(false);
            yield return snap("727-pits-locked", 1.6f);
            stripPick = 0; ShowPit(false);
            yield return snap("728-pits-solo", 1.6f);

            // Drives a pass: burnout, stage, launch on the green.
            IEnumerator Pass(string name, float launchAt, bool shots)
            {
                Dash.ShotGas = 0;
                yield return new WaitForSecondsRealtime(0.6f);
                Dash.ShotGas = 1;
                if (shots) { yield return new WaitForSecondsRealtime(0.6f); ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + "-a-burnout.png" : Path.Combine(folder, name + "-a-burnout.png")); }
                float give = Time.realtimeSinceStartup + 40;
                while (strip == StripPhase.Burnout && Time.realtimeSinceStartup < give) yield return null;
                Dash.ShotGas = 0;
                while (strip == StripPhase.Stage && Time.realtimeSinceStartup < give) yield return null;
                bool shot = !shots;
                while (strip == StripPhase.Tree && stripClock < Green + launchAt && Time.realtimeSinceStartup < give + 20)
                {
                    if (!shot && stripClock > 0.55f) { shot = true; ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + "-b-tree.png" : Path.Combine(folder, name + "-b-tree.png")); }
                    yield return null;
                }
                Dash.ShotGas = 1;
                shot = !shots; bool shot2 = !shots;
                give = Time.realtimeSinceStartup + 120;
                while (strip != StripPhase.Done && strip != StripPhase.Off && Time.realtimeSinceStartup < give)
                {
                    float run = stripClock - stripMoved;
                    if (!shot && strip == StripPhase.Run && run > 0.7f) { shot = true; ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + "-c-launch.png" : Path.Combine(folder, name + "-c-launch.png")); }
                    if (!shot2 && strip == StripPhase.Run && MyCar.transform.position.z > Town.StripStart + 200) { shot2 = true; ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + "-d-run.png" : Path.Combine(folder, name + "-d-run.png")); }
                    yield return null;
                }
                Dash.ShotGas = 0;
                if (shots && chute != null)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    raceUi.gameObject.SetActive(false); Rig.Yaw = 130;
                    ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + "-e-chute.png" : Path.Combine(folder, name + "-e-chute.png"));
                    yield return null; yield return null;
                    raceUi.gameObject.SetActive(true);
                }
                while (!stripSlipUp && Time.realtimeSinceStartup < give) yield return null;
                Note(name + ": rt " + runReact.ToString("0.000") + " 60ft " + runSixty.ToString("0.00") + " eighth " + runEighth.ToString("0.00") + " et " + runEt.ToString("0.000") + " mph " + runMph.ToString("0.0")
                    + " heat " + stripHeat.ToString("0.00") + " red " + stripRed + " won " + stripWon + " pay " + stripPay + " x " + MyCar.transform.position.x.ToString("0.0") + " money " + Save.money + " beat " + Save.stripBeat
                    + (foe != null ? " rival " + foe.Name + " rt " + foeReact.ToString("0.000") + " et " + foe.Et.ToString("0.000") : ""));
            }
            var was = MyCar.Spec;
            var quick = Car.Lineup[13];
            MyCar.Spec = new Car.Model { Brand = was.Brand, Name = was.Name, Kit = was.Kit, Accel = quick.Accel, TopSpeed = quick.TopSpeed, Paint = was.Paint };
            stripPick = 1; ShowPit(false); PickRace();
            yield return Pass("730-earl", 0.12f, true);
            yield return snap("731-slip-win", 0.8f);
            float slowed = Time.realtimeSinceStartup + 25;
            while (MyCar.Speed > 0.5f && Time.realtimeSinceStartup < slowed) yield return null;
            Note("stopped at z " + MyCar.transform.position.z.ToString("0") + " (turnoff 1164, wall 1211)");
            // A very fast car at night, for the parachute.
            MyCar.Spec = new Car.Model { Brand = was.Brand, Name = was.Name, Kit = was.Kit, Accel = 38, TopSpeed = 78, Paint = was.Paint };
            Save.stripBeat = 127; Save.stripDay = -1; Save.minute = 21 * 60;
            OpenPits();
            yield return snap("734-pits-rita-night", 2f);
            PickRace();
            yield return Pass("735-rita-night", 0.08f, true);
            yield return snap("736-slip-crown", 0.8f);
            slowed = Time.realtimeSinceStartup + 25;
            while (MyCar.Speed > 0.5f && Time.realtimeSinceStartup < slowed) yield return null;
            Note("fast car stopped at z " + MyCar.transform.position.z.ToString("0"));
            StripQuit(true);
            MyCar.Spec = was;
            Note("after leaving: phase " + strip + " mode " + Rig.Mode + " car " + MyCar.transform.position);
            // The regulars racing on their own.
            Save.minute = 14 * 60;
            float until = Time.realtimeSinceStartup + 60;
            while (cruiseStage < 2 && Time.realtimeSinceStartup < until) yield return null;
            Cam(new Vector3(-310, 1, 550), 20, 12, 26);
            while (cruiseStage == 2 && cruiseClock < 3.2f) yield return null;
            yield return snap("737-regulars", 0.1f);
            Note("regulars stage " + cruiseStage);
            until = Time.realtimeSinceStartup + 110;
            while (cruiseStage != 0 && Time.realtimeSinceStartup < until) yield return null;
            Note("regulars back home: " + (cruiseStage == 0));
            Rig.MaxDistanceOverride = 0;
        }
    }
}
