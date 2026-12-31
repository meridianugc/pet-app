using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "brakes": every car stopped on the runway with the gas still held down, stock and with every part, and
    /// one of them the old way to compare. Report: brakes-report.txt.
    public partial class Life
    {
        IEnumerator BrakeShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "brakes-report.txt"), log.ToString()); }
            void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + s); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note(type + ": " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); Save.minute = 14 * 60; Save.day = 9; Save.wanted = 0; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            EnsurePerf(); Rig.Bounds = Town.CamBounds; You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Hud.CloseModal(); Traffic.Paused = true; Rig.Mode = CameraRig.View.Chase; Dash.ShotSteer = 0;
            int car = Save.car, stage = Save.carStage; var parts = (int[])Save.carParts.Clone(); var was = MyCar.Spec;
            void Fit(int all) { for (int i = 0; i < Save.carParts.Length; i++) Save.carParts[i] = all; Save.carStage = all; MyCar.Spec = MySpec(); MyCar.Fuel = 100; MyCar.NitroLeft = 0; }
            var line = new Vector3(60, 0, Town.RunwayZ); line.y = Town.GroundY(line.x, line.z, 1); float feet = 0, took = 0, turned = 0;
            IEnumerator Stop(float mph, bool gas, float steer = 0)
            {
                MyCar.transform.SetPositionAndRotation(line, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); Dash.ShotBrake = false; Dash.ShotGas = 1; Dash.ShotSteer = steer; reverseGear = false;
                for (int i = 0; i < 24; i++) { MyCar.Launch(mph / 2.237f); yield return null; }        // the foot is really down on the gas
                var from = MyCar.transform.position; float yaw = MyCar.transform.eulerAngles.y; Dash.ShotGas = gas ? 1 : 0; Dash.ShotBrake = true; feet = took = 0;
                while (MyCar.Speed > 0.5f && took < 12) { yield return null; took += Time.deltaTime; feet += (MyCar.transform.position - from).magnitude * 3.281f; from = MyCar.transform.position; }
                turned = Mathf.DeltaAngle(yaw, MyCar.transform.eulerAngles.y); Dash.ShotBrake = false; Dash.ShotGas = 0; Dash.ShotSteer = 0; MyCar.Stop();
            }
            Time.captureDeltaTime = 1 / 60f; Rig.Cam.enabled = false;
            int mc = System.Array.FindIndex(Car.Lineup, x => x.Name == "720S"); Save.car = mc;
            for (int all = 0; all <= 3; all += 3)
                foreach (float mph in new[] { 60f, 120f, 180f })
                {
                    Fit(all); BothPedals = true; yield return Stop(mph, true); float before = feet, t = took; BothPedals = false; yield return Stop(mph, true); float now = feet; float nt = took; yield return Stop(mph, false);
                    Check(now < before * 0.75f && Mathf.Abs(now - feet) < feet * 0.12f, "720S " + (all == 0 ? "stock" : "with everything") + " from " + mph + " mph, gas still held: " + before.ToString("0") + " ft in " + t.ToString("0.0") + " s before, " + now.ToString("0") + " ft in " + nt.ToString("0.0") + " s now; brake alone " + feet.ToString("0") + " ft");
                }
            // Only the brake kit, the way the shop sells it: it has to be worth buying.
            Fit(0); yield return Stop(120, true); float plain = feet; Save.carParts[System.Array.FindIndex(PerfParts, p => p.name == "Brakes")] = 3; MyCar.Spec = MySpec(); yield return Stop(120, true); Check(feet < plain * 0.9f, "the best brakes alone take a 720S from " + plain.ToString("0") + " to " + feet.ToString("0") + " ft from 120 mph");
            Fit(3); yield return Stop(90, true, 0.5f); Check(took < 4 && Mathf.Abs(turned) > 5 && Mathf.Abs(turned) < 100, "braking hard in a bend from 90 mph: stops in " + took.ToString("0.0") + " s and " + feet.ToString("0") + " ft, turned " + turned.ToString("0") + " degrees");
            for (int i = 0; i < Car.Lineup.Length; i++)
            {
                Save.car = i; Fit(0); yield return Stop(60, true); float stock = feet; Fit(3); yield return Stop(60, true); float all = feet; float far = 0; if (MyCar.Spec.TopSpeed * 2.237f > 125) { yield return Stop(120, true); far = feet; }
                float goal = Car.Lineup[i].Figures.Stop60 * 0.8f; Check(Mathf.Abs(stock - goal) < goal * 0.08f && all < 75 && all < stock * 0.85f && far < 260, Car.Lineup[i].Full + ": from 60 in " + stock.ToString("0") + " ft stock (the real one " + Car.Lineup[i].Figures.Stop60 + "), " + all.ToString("0") + " with everything" + (far > 0 ? ", " + far.ToString("0") + " from 120" : ""));
            }
            // Letting go of the brake gives the gas back, and holding the brake at a standstill still backs up.
            Fit(0); MyCar.transform.SetPositionAndRotation(line, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); Dash.ShotGas = 1; Dash.ShotBrake = true; for (int i = 0; i < 20; i++) yield return null; float held = MyCar.Speed; Dash.ShotBrake = false; for (int i = 0; i < 60; i++) yield return null;
            Check(held < 0.5f && MyCar.Speed > 3, "gas comes back when the brake lets go (" + held.ToString("0.0") + " then " + MyCar.Speed.ToString("0.0") + " m/s)"); MyCar.Stop(); Dash.ShotGas = 0; Dash.ShotBrake = true; for (int i = 0; i < 120; i++) yield return null; Check(MyCar.Speed < -0.5f, "holding the brake at a standstill backs up (" + MyCar.Speed.ToString("0.0") + " m/s)");
            Time.captureDeltaTime = 0; Rig.Cam.enabled = true; Dash.ShotBrake = false; reverseGear = false; MyCar.Stop(); Rig.Snap(); yield return snap("1930-stopped", 0.5f);
            Save.car = car; Save.carStage = stage; Save.carParts = parts; MyCar.Spec = was; Dash.ShotGas = -1; ExitCar(); Traffic.Paused = false;
            Note(bad == 0 ? "ALL GOOD" : bad + " FAILED"); Application.logMessageReceived -= hook;
        }
    }
}
