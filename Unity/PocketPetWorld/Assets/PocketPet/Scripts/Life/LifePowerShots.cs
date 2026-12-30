using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Every car's numbers, stock and with every part fitted, against the real car; then some of them driven flat
    /// out on the runway to see that the road agrees with the sums. Writes power-report.txt.
    public partial class Life
    {
        IEnumerator PowerShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int wrong = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "power-report.txt"), log.ToString()); }
            void Check(bool ok, string s) { if (!ok) wrong++; Note((ok ? "ok     " : "WRONG  ") + s); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note(type + ": " + msg + "\n" + trace); };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 14 * 60; Save.money = 900000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            EnsurePerf();
            int car = Save.car, stage = Save.carStage; var parts = (int[])Save.carParts.Clone(); var was = MyCar.Spec;
            void Fit(int all, int tune) { for (int i = 0; i < Save.carParts.Length; i++) Save.carParts[i] = all; Save.carStage = tune; }
            string Say(Car.Model m) => PowerLine(m) + ", " + Sixty(m) + ", top " + Mathf.RoundToInt(m.TopSpeed * 2.237f) + " mph, quarter " + Pass(m, 1, 0, null, out float trap).ToString("0.0") + " at " + Mathf.RoundToInt(trap * 2.237f);

            for (int i = 0; i < Car.Lineup.Length; i++)
            {
                Save.car = i; Fit(0, 0); var s = MySpec(); Fit(3, 3); var f = MySpec(); var real = Car.Lineup[i];
                Check(!real.Real || Mathf.Abs(s.TopSpeed * 2.237f - real.TopMph) < 2 && Mathf.Abs(ZeroToSixty(s) - real.Sixty) < 0.15f && f.TopSpeed > s.TopSpeed * 1.1f && f.TopSpeed < s.TopSpeed * 1.45f,
                    i + " " + real.Full + " | stock " + Say(s) + " | everything " + Say(f));
                if (i % 5 == 4) yield return null;
            }
            // One part at a time on one car: each must do what it says.
            Save.car = 13; Fit(0, 0); var plain = MySpec();
            for (int p = 0; p < PerfParts.Length; p++) { Save.carParts[p] = 3; Note("Mustang with only " + PerfParts[p].name + ": " + Say(MySpec()) + ", stops " + MySpec().Stopping.ToString("0.0") + ", grip " + MySpec().Grip.ToString("0.00")); Save.carParts[p] = 0; }
            Note("Phantom: " + Say(SuperSpec));

            // On the road.
            Rig.Bounds = Town.CamBounds; You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar();
            Traffic.Paused = true; Dash.ShotGas = 0; Dash.ShotSteer = 0;
            var line = new Vector3(60, 0, Town.RunwayZ); line.y = Town.GroundY(line.x, line.z, 1);
            void Put(float speed) { MyCar.transform.SetPositionAndRotation(line, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); if (speed > 0) MyCar.Launch(speed); Rig.Snap(); }
            void Back() { var p = MyCar.transform.position; if (p.x > 460 || Mathf.Abs(p.z - Town.RunwayZ) > 14) { MyCar.transform.position = new Vector3(p.x > 460 ? line.x : p.x, p.y, Mathf.Abs(p.z - Town.RunwayZ) > 14 ? Town.RunwayZ : p.z); } }
            Put(0); yield return snap("1900-runway", 3f);
            Time.captureDeltaTime = 1 / 60f;
            foreach (int i in new[] { 13, 38, 40, 0, 1, 14, 24 })
                for (int full = 0; full < 2; full++)
                {
                    Save.car = i; Fit(full * 3, full * 3); var m = MySpec(); MyCar.Spec = m; MyCar.Fuel = 100; MyCar.NitroLeft = 0;
                    Rig.Cam.enabled = false;
                    string name = Car.Lineup[i].Name + (full == 1 ? " with everything" : " stock");
                    float t = 0; Put(0); Dash.ShotGas = 1;
                    while (MyCar.Speed < 26.82f && t < 20) { yield return null; t += Time.deltaTime; Back(); }
                    float says = ZeroToSixty(m);
                    Check(Mathf.Abs(t - says) < 0.25f + says * 0.04f, name + ": 0-60 driven in " + t.ToString("0.00") + ", worked out " + says.ToString("0.00"));
                    float top = m.TopSpeed; Put(top * 0.95f); Dash.ShotGas = 1; float from = MyCar.Speed;
                    for (int n = 0; n < 240; n++) { yield return null; Back(); }
                    float now = MyCar.Speed; Put(top * 1.03f); Dash.ShotGas = 1;
                    for (int n = 0; n < 240; n++) { yield return null; Back(); }
                    Check(now > from && now < top * 1.005f && MyCar.Speed < top * 1.028f, name + ": top " + (top * 2.237f).ToString("0") + " mph; from " + (from * 2.237f).ToString("0") + " it climbs to " + (now * 2.237f).ToString("0") + ", from " + (top * 1.03f * 2.237f).ToString("0") + " it falls to " + (MyCar.Speed * 2.237f).ToString("0"));
                    // Round a bend with the stick half over: on the gas, and off it.
                    var bend = new float[2];
                    for (int g = 0; g < 2; g++)
                    {
                        Put(17); Dash.ShotGas = 1 - g; Dash.ShotSteer = 0; for (int n = 0; n < 6; n++) yield return null;
                        Dash.ShotSteer = 0.8f; float yaw = 0, last = 90, sum = 0;
                        for (int n = 0; n < 60; n++) { yield return null; Back(); float y = MyCar.transform.eulerAngles.y; if (n >= 30) { yaw += Mathf.DeltaAngle(last, y); sum += MyCar.Speed; } last = y; }
                        bend[g] = yaw * Mathf.Deg2Rad / 0.5f * (sum / 30); Dash.ShotSteer = 0;
                    }
                    Note("       " + name + " (" + m.Drive + "): in a bend it pulls " + (bend[0] / 9.81f).ToString("0.00") + " g on the gas, " + (bend[1] / 9.81f).ToString("0.00") + " g off it");
                    // Stopping from sixty.
                    Put(26.82f); Dash.ShotGas = 0; Dash.ShotBrake = true; t = 0; float road = 0; while (MyCar.Speed > 0.3f && t < 8) { yield return null; t += Time.deltaTime; road += Mathf.Max(0, MyCar.Speed) * Time.deltaTime; Back(); }
                    Note("       " + name + ": stops from 60 in " + (road * 3.281f).ToString("0") + " ft"); Dash.ShotBrake = false;
                    Rig.Cam.enabled = true;
                }
            // How it looks on the dash, at speed.
            Save.car = 38; Fit(0, 0); MyCar.Spec = MySpec(); Rig.Mode = CameraRig.View.Chase; Put(76); Dash.ShotGas = 1;
            for (int n = 0; n < 50; n++) { yield return null; Back(); }
            Time.captureDeltaTime = 0; yield return snap("1901-countach-flat-out", 0.4f);
            Dash.ShotGas = 0; MyCar.Stop();
            Save.car = car; Save.carStage = stage; Save.carParts = parts; MyCar.Spec = was; ExitCar();
            You.Place(new Vector3(-195, 0, 441), 0); yield return new WaitForSeconds(3);
            foreach (int i in new[] { 21, 7, 23 }) { OpenLegend(i); yield return snap("1902-legend-" + i, 2.5f); Hud.CloseModal(); }
            Note("wrong: " + wrong);
            Application.logMessageReceived -= hook;
        }
    }
}
