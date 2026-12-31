using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "realcars": every car stopped, cornered and slid on the runway and held up against the real one, then the
    /// gears, the paddles and the help dial. Report: realcars-report.txt.
    public partial class Life
    {
        IEnumerator RealCarShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "realcars-report.txt"), log.ToString()); }
            void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + s); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note(type + ": " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); Save.minute = 14 * 60; Save.day = 9; Save.wanted = 0; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Check(Save.driveHelp == 1 && Car.Help == 1 && !Car.Paddles, "a save starts on Normal and shifts for you");
            Check(((LifeSave)JsonUtility.FromJson("{}", Save.GetType())).driveHelp == 1, "and so does one from before the help dial");
            EnsurePerf(); Rig.Bounds = Town.CamBounds; You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Hud.CloseModal(); Traffic.Paused = true; Rig.Mode = CameraRig.View.Chase; Dash.ShotGas = 0; Dash.ShotSteer = 0;
            int car = Save.car, stage = Save.carStage; var parts = (int[])Save.carParts.Clone(); var was = MyCar.Spec;
            void Fit(int i, int all) { Save.car = i; for (int p = 0; p < Save.carParts.Length; p++) Save.carParts[p] = all; Save.carStage = all; MyCar.Spec = MySpec(); MyCar.Fuel = 100; MyCar.NitroLeft = 0; }
            int Named(string n) => System.Array.FindIndex(Car.Lineup, x => x.Name == n);
            var line = new Vector3(60, 0, Town.RunwayZ); line.y = Town.GroundY(line.x, line.z, 1);
            void Put(float v) { MyCar.transform.SetPositionAndRotation(line, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); Dash.ShotBrake = false; Dash.ShotSteer = 0; Dash.ShotGas = 0; reverseGear = false; if (v > 0) MyCar.Launch(v); }
            float feet = 0, pull = 0, tail = 0, left = 0;
            IEnumerator Stop()
            {
                Put(26.82f); Dash.ShotBrake = true; feet = 0; float t = 0; var from = MyCar.transform.position;
                while (MyCar.Speed > 0.4f && t < 8) { yield return null; t += Time.deltaTime; feet += (MyCar.transform.position - from).magnitude * 3.281f; from = MyCar.transform.position; }
                Put(0);
            }
            // Full stick from this speed: how hard the path bends once it's settled.
            IEnumerator Bend(float v)
            {
                Put(v); for (int i = 0; i < 4; i++) yield return null; Dash.ShotSteer = 1; Dash.ShotGas = 0; float sum = 0; int n = 0; var a = MyCar.transform.position; Vector3 d = Vector3.zero;
                for (int i = 0; i < 60; i++) { yield return null; var b = MyCar.transform.position; var now = b - a; now.y = 0; a = b; if (i >= 36 && d.sqrMagnitude > 0) { sum += Mathf.Abs(Vector3.SignedAngle(d, now, Vector3.up)) * Mathf.Deg2Rad / Time.deltaTime * (now.magnitude / Time.deltaTime); n++; } d = now; }
                pull = sum / Mathf.Max(n, 1) / 9.81f; Put(0);
            }
            // Floored in a bend, then let go with the stick back in the middle: how far the tail comes out, and what's left of it.
            IEnumerator Tail(float v)
            {
                Put(v); for (int i = 0; i < 4; i++) yield return null; Dash.ShotSteer = 0.9f; Dash.ShotGas = 1; tail = 0;
                for (int i = 0; i < 80; i++) { yield return null; tail = Mathf.Max(tail, Mathf.Abs(MyCar.Kicked)); }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; for (int i = 0; i < 60; i++) yield return null; left = Mathf.Abs(MyCar.Slip); Put(0);
            }
            Time.captureDeltaTime = 1 / 60f; Rig.Cam.enabled = false;
            var g = new float[Car.Lineup.Length]; var out0 = new float[Car.Lineup.Length];
            for (int i = 0; i < Car.Lineup.Length; i++)
            {
                Fit(i, 0); var f = MyCar.Spec.Figures; yield return Stop(); float stop = feet; yield return Bend(22); g[i] = pull; yield return Tail(11); out0[i] = tail; float back = left;
                Put(MyCar.Spec.TopSpeed * 0.97f); Dash.ShotGas = 1; for (int n = 0; n < 40; n++) yield return null; int gear = MyCar.Gear; Put(0);
                Fit(i, 3); yield return Stop(); float built = feet; yield return Bend(22); float builtG = pull; yield return Tail(11);
                float want = f.Stop60 * 0.8f;
                Check(Mathf.Abs(stop - want) < want * 0.06f && built < stop * 0.9f && g[i] > f.Skid * 0.95f && g[i] < f.Skid * 1.75f && builtG > g[i] && gear == f.Gears && back < 4 && left < 4,
                    Car.Lineup[i].Full + " | from 60 in " + stop.ToString("0") + " ft (real " + f.Stop60 + "), built " + built.ToString("0") + " | corners " + g[i].ToString("0.00") + " g (real " + f.Skid + "), built " + builtG.ToString("0.00")
                    + " | tail out " + out0[i].ToString("0.0") + ", built " + tail.ToString("0.0") + " degrees, " + Mathf.Max(back, left).ToString("0.0") + " left after letting go | gear " + gear + " of " + f.Gears);
            }
            int mus = Named("Mustang Dark Horse"), rs = Named("911 GT3 RS"), hatch = Named("Hatch GT"), sti = Named("WRX STI"), truck = Named("Hauler"), mc = Named("720S");
            Check(out0[mus] > 3 && out0[hatch] < 0.5f && out0[sti] < out0[mus] * 0.5f && out0[rs] < out0[mus], "a Mustang kicks its tail, a 911 less, front and four-wheel drive hardly");
            Check(g[truck] < g[mus] * 0.8f && g[rs] >= g[mus], "a truck corners worse than a Mustang, a GT3 RS better");
            Fit(rs, 0); yield return Bend(22); float slow = pull; yield return Bend(60); Check(pull > slow * 1.12f, "GT3 RS corners " + slow.ToString("0.00") + " g slow and " + pull.ToString("0.00") + " g at 134 mph");
            Fit(hatch, 0); yield return Bend(22); slow = pull; yield return Bend(60); Note("      Hatch GT: " + slow.ToString("0.00") + " g slow, " + pull.ToString("0.00") + " g fast");
            // The help dial.
            var tails = new float[3]; var bends = new float[3]; Fit(mus, 0);
            for (int h = 0; h < 3; h++) { SetHelp(h); yield return Tail(11); tails[h] = tail; Check(left < 5, HelpNames[h] + ": it comes back by itself, " + left.ToString("0.0") + " degrees left"); yield return Bend(22); bends[h] = pull; }
            Check(tails[0] < tails[1] && tails[1] < tails[2] && bends[0] > bends[1] && bends[1] > bends[2], "help: tail out " + tails[0].ToString("0.0") + " / " + tails[1].ToString("0.0") + " / " + tails[2].ToString("0.0") + " degrees, corners " + bends[0].ToString("0.00") + " / " + bends[1].ToString("0.00") + " / " + bends[2].ToString("0.00") + " g"); SetHelp(1);
            // Shifting for yourself.
            SetPaddles(true); Put(0); Dash.ShotGas = 1; for (int i = 0; i < 360; i++) yield return null; float first = MyCar.Spec.GearEdge(1); Check(MyCar.Gear == 1 && MyCar.Speed < first * 1.03f && MyCar.Speed > first * 0.9f, "left in first it stops pulling at " + (MyCar.Speed * 2.237f).ToString("0") + " mph");
            Check(Dash.PaddlesUp, "the paddles are up"); Dash.Paddle(1); for (int i = 0; i < 40; i++) yield return null; Check(MyCar.Gear == 2 && MyCar.Speed > first * 1.03f, "second pulls on"); for (int i = 0; i < 90; i++) yield return null; Dash.Paddle(-1); Check(MyCar.Gear == 2, "it won't take first too fast");
            Time.captureDeltaTime = 0; Rig.Cam.enabled = true; Rig.Snap(); yield return snap("1940-paddles", 0.2f); SetPaddles(false); Put(0);
            CarDial(); yield return snap("1941-horn-dial", 0.6f); Hud.CloseModal(); HandlingDial(); yield return snap("1942-handling-dial", 0.6f); Hud.CloseModal(); yield return null;
            Rig.Cam.enabled = true; Fit(mus, 0); SetHelp(2); Put(11); Rig.Snap(); Time.captureDeltaTime = 1 / 30f; Dash.ShotSteer = 0.9f; Dash.ShotGas = 1; for (int i = 0; i < 40; i++) yield return null; int puffs = 0; foreach (var ps in MyCar.GetComponentsInChildren<ParticleSystem>()) if (ps.name == "Tire smoke") puffs += ps.particleCount; Check(puffs > 10, "tire smoke: " + puffs + " puffs, spin " + MyCar.Spin.ToString("0.00") + ", tail " + MyCar.Kicked.ToString("0.0")); yield return snap("1943-tail-out", 0.05f); Put(0); Dash.ShotGas = 1; for (int i = 0; i < 25; i++) yield return null; yield return snap("1945-launch", 0.05f);
            Time.captureDeltaTime = 0; SetHelp(1); Put(0); Fit(truck, 0); Put(20); Dash.ShotSteer = 1; Rig.Snap(); yield return new WaitForSeconds(0.5f); yield return snap("1944-truck-leans", 0.05f); Put(0);
            Save.car = car; Save.carStage = stage; Save.carParts = parts; MyCar.Spec = was; Dash.ShotGas = -1; ExitCar(); Traffic.Paused = false;
            Note(bad == 0 ? "ALL GOOD" : bad + " FAILED"); Application.logMessageReceived -= hook;
        }
    }
}
