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
            void Shoot(string n) { Rig.Cam.enabled = true; ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + n + ".png" : Path.Combine(folder, n + ".png")); }
            PutCar(new Vector3(-326, 0, 446), 120);
            Cam(new Vector3(-290, 1, 426), 160, 14, 30);
            yield return snap("720-gas-station", 4f);
            // On the pumps the dash offers to fill up; anywhere else in here it offers a race.
            var pump = Town.GasZones[0]; foreach (var z in Town.GasZones) if (Town.StripArea.Contains(z.center)) pump = z;
            MyCar.Fuel = 40;
            PutCar(new Vector3(pump.xMin + 2.5f, 0, pump.center.y), 0);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
            Note("pump at " + pump + " at pump: " + Town.AtPump(new Vector2(MyCar.transform.position.x, MyCar.transform.position.z)));
            yield return snap("721-fill-up", 1.5f);
            MyCar.Fuel = 90;
            var was = MyCar.Spec;
            Car.Model Built(int car, float power, float speed) { var b = Car.Lineup[car]; return new Car.Model { Brand = b.Brand, Name = b.Name, Kit = b.Kit, Accel = b.Accel * power, TopSpeed = b.TopSpeed * speed, Grip = 1.88f, Drag = b.Drag, Drift = b.Drift, Paint = b.Paint }; }

            // A driver with thumbs: sees the needle and the lights a beat late and works the real pedal and pads.
            // -1 is paying attention, -2 never lifts off the gas on the line, -3 never taps a thing.
            var seen = new System.Collections.Generic.Queue<(float at, float revs, float heat)>();
            float tapAt = 99; bool tapped = false; int gearSeen = 0;
            Vector2 At(RectTransform r) => RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
            void Human(float who)
            {
                float now = Time.time;
                seen.Enqueue((now, stripRevs, stripHeat));
                while (seen.Count > 1 && seen.Peek().at < now - 0.18f) seen.Dequeue();
                var (_, revs, heat) = seen.Peek();
                stripTap = null;
                if (strip == StripPhase.Burnout) Dash.ShotGas = heat < 0.8f ? 1 : 0;
                else if (strip == StripPhase.Stage || strip == StripPhase.Tree)
                {
                    Dash.ShotGas = who == -2 ? 1 : who == -3 ? 0 : revs < RevMid ? 1 : 0;
                    if (who > -3 && !tapped && strip == StripPhase.Tree && stripClock > Green + 0.27f) { tapped = true; stripTap = At(launchPad); }
                }
                else if (strip == StripPhase.Run && who > -3 && stripGear < GearEnds.Length - 1)
                {
                    if (gearSeen != stripGear || tapAt > 90) { gearSeen = stripGear; tapAt = 0.09f + Random.Range(-0.12f, 0.12f); }
                    if (ToRedline < tapAt) { stripTap = At(shiftPad); tapAt = -99; }
                }
            }

            IEnumerator Drive(string name, float bot, bool shots)
            {
                stripBot = Mathf.Max(bot, -1); seen.Clear(); tapAt = 99; tapped = false; gearSeen = 0;
                // Every frame counts as a 60th of a second, however slowly this machine draws, so the timing is the phone's.
                Time.captureDeltaTime = 1 / 60f;
                float give = Time.realtimeSinceStartup + 420; bool a = !shots, b = !shots, c = !shots, d = !shots;
                while (!stripSlipUp && StripOn && Time.realtimeSinceStartup < give)
                {
                    Rig.Cam.enabled = false;        // nothing to see between pictures
                    if (!a && strip == StripPhase.Burnout && stripHeat > 0.8f) { a = true; Shoot(name + "-a-burnout"); }
                    if (!b && strip == StripPhase.Tree) { b = true; Shoot(name + "-b-tree"); }
                    if (!c && strip == StripPhase.Run && stripGear == 1) { c = true; Shoot(name + "-c-gears"); }
                    if (!d && strip == StripPhase.Run && stripGear >= 3 && ToRedline < ShiftWindow + 0.2f) { d = true; Shoot(name + "-d-shift"); }
                    if (bot < 0) Human(bot);
                    yield return null;
                }
                Rig.Cam.enabled = true; Time.captureDeltaTime = 0;
                stripBot = -1; stripTap = null; Dash.ShotGas = 0;
                Note(name + " (" + ClassName[stripClass] + ", bot " + bot + "): rt " + runReact.ToString("0.000") + " et " + runEt.ToString("0.000") + " best possible " + stripBestCar.ToString("0.000") + " mph " + runMph.ToString("0") + " clean " + shiftsPerfect + "/" + shiftsDone
                    + " heat " + stripHeat.ToString("0.00") + " launch '" + launchSaid + "' red " + stripRed + " crossed " + stripCrossed + " won " + stripWon + " pay " + stripPay + " x " + MyCar.transform.position.x.ToString("0.0")
                    + (foe != null ? " | " + foe.Name + " rt " + foeReact.ToString("0.000") + " et " + foe.Et.ToString("0.000") : ""));
            }
            IEnumerator Race(string name, int who, float bot, bool shots) { OpenPits(); Save.stripDay = -1; stripPick = who; ShowPit(true); PickRace(); yield return Drive(name, bot, shots); }

            // How each kind of car stacks up: what it could run, and who shows up against it.
            foreach (var (label, spec, nos) in new[] { ("stock Wagon", Car.Lineup[0], 0f), ("stock STI", Car.Lineup[14], 0f), ("stock 370Z", Car.Lineup[15], 0f), ("stock Mustang", Car.Lineup[13], 0f),
                ("built Mustang", Built(13, 2.2f, 1.53f), 0f), ("full Mustang", Built(13, 3.15f, 2.08f), 0f), ("full Mustang + NOS", Built(13, 3.15f, 2.08f), 7f), ("full 370Z", Built(15, 3.15f, 2.08f), 0f) })
            {
                MeetTheCar(spec, nos);
                var line = new StringBuilder(label + " " + Horsepower(spec) + " hp, best " + stripBestCar.ToString("0.00") + " " + ClassName[stripClass] + ":");
                foreach (var r in rivals) line.Append("  " + r.Name + " " + r.Spec.Name + " " + r.Et.ToString("0.00") + (r.Et < stripBestCar ? " (needs a faster car)" : ""));
                Note(line.ToString());
            }
            Save.money = 900000;
            Save.stripBeat = Save.stripBeatPro = Save.stripBeatOutlaw = 127;
            MyCar.Spec = Built(13, 3.15f, 2.08f);
            OpenPits();
            stripPick = 6; ShowPit(true);
            yield return snap("726-pits-ace", 2f);
            stripPick = 0; ShowPit(false);
            yield return snap("728-pits-solo", 1.6f);
            yield return Race("730-earl-messy", 1, 1, false);
            yield return Race("731-ghost-messy", 7, 1, false);
            yield return Race("732-earl-human", 1, -1, false);
            yield return Race("732-mama-human", 4, -1, false);
            yield return Race("733-ace-human", 6, -1, true);
            yield return Race("734-earl-floored", 1, -2, false);
            yield return Race("734-earl-asleep", 1, -3, false);
            Save.minute = 21 * 60;
            yield return Race("735-rita-clean", 8, 0, true);
            yield return snap("736-slip", 0.8f);
            Save.minute = 14 * 60;
            MyCar.Spec = Car.Lineup[14];
            yield return Race("740-street-kat", 5, 0, true);
            yield return snap("741-slip-street", 0.8f);
            // Nobody at the wheel but the gas: the wander should pull it off line, not into a wall straight away.
            StripQuit(true);
            MyCar.Spec = was;
            Rig.MaxDistanceOverride = 0;
        }
    }
}
