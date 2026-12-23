using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of the F1 circuit, with a licence lap and a Rookie Cup driven start to finish.
    public partial class Life
    {
        IEnumerator CircuitShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "f1-report.txt"), log.ToString()); }
            void Now(string name) => ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + ".png" : Path.Combine(folder, name + ".png"));
            void Eye(Vector3 at, Vector3 look, float fov) { Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); }
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 14 * 60; Save.money = 200000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            // Signs in town: long and short ones, near and far.
            var rigMode = Rig.Mode; Rig.Mode = CameraRig.View.Scope;
            Eye(new Vector3(8, 3, -12), new Vector3(30, 3.5f, -30), 62); yield return snap("798-main-street", 1.5f);
            Eye(new Vector3(1230, 4, 330), new Vector3(1230, 7, 380), 66); yield return snap("799-silver-bay", 2f);
            Rig.Mode = rigMode;
            EnterCar();
            Dash.ShotGas = 0; Dash.ShotSteer = 0;
            MyCar.transform.SetPositionAndRotation(new Vector3(1230, 0, 486), Quaternion.identity); MyCar.Stop(); Rig.Snap();
            yield return snap("800-gate", 3f);
            MyCar.transform.SetPositionAndRotation(new Vector3(1230, 0, 530), Quaternion.identity); MyCar.Stop(); Rig.Snap();
            yield return snap("801-paddock", 2f);
            Note("action: " + CircuitAction(out var txt, out _) + " " + txt + " place " + Town.District(MyCar.transform.position));
            OpenGarages();
            yield return snap("802-garage", 2f);
            gpTeam = 1; ShowGarage(false);
            yield return snap("803-garage-locked", 2f);
            // Looking round the place.
            gpNoCam = true; gpUi.gameObject.SetActive(false);
            Eye(new Vector3(1080, 60, 540), new Vector3(1220, 0, 660), 60); yield return snap("804-overview", 1f);
            Eye(new Vector3(1150, 3, 627), new Vector3(1215, 6, 636), 60); yield return snap("805-start-gantry", 1f);
            Eye(new Vector3(1112, 3, 618), new Vector3(1180, 3, 606), 62); yield return snap("806-pit-lane", 1f);
            Eye(new Vector3(1230, 330, 640), new Vector3(1230, 0, 880), 72); yield return snap("807-from-above", 1f);
            Eye(new Vector3(1540, 14, 900), new Vector3(1420, 0, 800), 60); yield return snap("808-corners", 1f);
            gpNoCam = false; gpUi.gameObject.SetActive(true);

            // The licence lap, driven by the test driver.
            gpTier = 0; gpTeam = 0; GpEnter(); gpAuto = 0.93f;
            float until = Time.realtimeSinceStartup + 150; float next = 0; int shot = 0;
            float[] marks = { 60, 420, 900, 1500, 2300, 2700 };
            while (gp == GpPhase.Lap && Time.realtimeSinceStartup < until && shot < 3)   // the first corners; the whole lap was checked before
            {
                if (shot < marks.Length && race1.Me.Lap == 0 && sim1.S > marks[shot]) { if (shot == 3) gpTcam = true; Now("81" + shot + "-lap"); shot++; if (shot == 5) gpTcam = false; }
                if (Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 5; Note("lap s " + sim1.S.ToString("0") + " off " + sim1.Off.ToString("0.0") + " mph " + (sim1.V * 2.237f).ToString("0") + " wear " + sim1.Wear.ToString("0.00") + " dmg " + sim1.Damage.ToString("0.00") + " fps " + (1 / Time.smoothDeltaTime).ToString("0")); }
                yield return null;
            }
            if (gp == GpPhase.Lap) GpClean();
            Note("licence " + Save.f1Licence + " last " + (race1 != null ? race1.Me.Last : 0) + " phase " + gp);
            until = Time.realtimeSinceStartup + 15; while (gp == GpPhase.Done && Time.realtimeSinceStartup < until) yield return null;
            

            // The World Final under lights, from the middle of the grid, with a stop.
            Save.f1Licence = true; Save.f1Podium = 6; Save.minute = 21 * 60; gpTier = 3; gpTeam = 0; gpTire = 0; gpField = null;
            OpenGarages(); yield return snap("821-garage-night", 1.5f);
            gpTier = 3; gpTire = 0; gpAuto = -1; GpGrid(5); race1.Laps = 2;   // a short one, so the tour fits its time
            yield return new WaitForSeconds(4.4f); Now("830-lights");
            until = Time.realtimeSinceStartup + 20; while (gp == GpPhase.Grid && Time.realtimeSinceStartup < until) yield return null;
            gpAuto = 0.95f; yield return new WaitForSeconds(1.6f); Now("831-launch");
            yield return new WaitForSeconds(4); Now("832-first-corner");
            bool asked = false, box = false, lane = false; int laps = -1; until = Time.realtimeSinceStartup + 600; int wheel = 0; float wheelAt = 0;
            while (gp == GpPhase.Race && Time.realtimeSinceStartup < until)
            {
                var me = race1.Me;
                if (me.Lap != laps) { laps = me.Lap; Note("race lap " + laps + " P" + race1.Place(me) + " last " + me.Last.ToString("0.00") + " wear " + sim1.Wear.ToString("0.00") + " dmg " + sim1.Damage.ToString("0.00") + " fps " + (1 / Time.smoothDeltaTime).ToString("0")); }
                if (!asked && me.Lap >= 0 && race1.Clock > 10) { asked = true; PitCall(); }
                if (me.Pitting && !lane && Circuit.Point(me.S, 0).x > 1070) { lane = true; Now("835-pit-lane"); }
                if (me.BoxLeft > 0 && !box) { box = true; Now("836-tires"); }
                if (wheel < 3 && race1.Clock > 12 && Time.time > wheelAt) foreach (var r in race1.Cars) { float d = Circuit.Ahead(me.S, r.S); if (!r.Me && d > 5 && d < 22) { Now("84" + wheel + "-battle"); wheel++; wheelAt = Time.time + 9; break; } }
                yield return null;
            }
            Note("finish P" + (gpPlace + 1) + " pay " + gpPay + " money " + Save.money + " stops " + race1.Me.Stops + " best " + race1.Me.Best.ToString("0.00"));
            foreach (var r in race1.Order) Note("  " + r.Code + " done " + r.Done.ToString("0.0") + " +" + r.Penalty + " best " + r.Best.ToString("0.0") + " stops " + r.Stops);
            until = Time.realtimeSinceStartup + 15; while (gp == GpPhase.Done && Time.realtimeSinceStartup < until) yield return null;
            yield return snap("850-podium", 2f);
            GpQuit(); gpAuto = -1;
            yield return snap("851-back-in-the-paddock", 1.5f);
            Note("after: " + gp + " mode " + Rig.Mode + " fps " + (1 / Time.smoothDeltaTime).ToString("0"));
        }
    }
}
