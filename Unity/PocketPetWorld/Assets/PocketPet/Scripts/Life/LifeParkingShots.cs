using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The way a car takes through a garage, for the test drive.
    public static class GarageTour
    {
        /// From the street through the west gate up to a level (local meters: x east, z north).
        public static List<Vector2> Up(int level)
        {
            var way = new List<Vector2> { new Vector2(4.6f, -4), new Vector2(4.6f, 2), new Vector2(4.6f, 26) };
            for (int l = 0; l < level; l++)
            {
                way.Add(new Vector2(5.6f, 32)); way.Add(new Vector2(9.5f, 35.4f)); way.Add(new Vector2(33, 35.5f)); way.Add(new Vector2(37.4f, 34.6f));
                way.Add(new Vector2(39, 31)); way.Add(new Vector2(36.5f, 27.4f)); way.Add(new Vector2(12, 27.2f)); way.Add(new Vector2(7, 28.4f));
            }
            return way;
        }

        /// From the west end of a level's back aisle down to the street and out of the east gate.
        public static List<Vector2> Down(int level)
        {
            var way = new List<Vector2>();
            for (int l = level; l > 0; l--)
            {
                way.Add(new Vector2(12, 26.8f)); way.Add(new Vector2(35, 26.8f)); way.Add(new Vector2(38.6f, 30)); way.Add(new Vector2(37.4f, 34.6f)); way.Add(new Vector2(33, 35.5f));
                way.Add(new Vector2(10, 35.5f)); way.Add(new Vector2(6, 34.2f)); way.Add(new Vector2(5.2f, 30.5f)); way.Add(new Vector2(7.5f, 27.4f));
            }
            way.Add(new Vector2(12, 26.8f)); way.Add(new Vector2(35, 26.8f)); way.Add(new Vector2(39, 23)); way.Add(new Vector2(39.4f, 4)); way.Add(new Vector2(39.4f, -6));
            return way;
        }

        /// From where Up ends (west end of the back aisle) once round the level by the front aisle to the
        /// top of the ramp, down to the street and out of the east gate. No U-turn, no reversing.
        public static List<Vector2> RoundAndDown(int level)
        {
            var way = new List<Vector2> { new Vector2(4.6f, 23), new Vector2(4.6f, 13), new Vector2(8, 9.2f), new Vector2(33, 9.2f), new Vector2(38.4f, 12), new Vector2(39.4f, 22) };
            var down = Down(level);
            if (level > 0) down.RemoveRange(0, 2);     // already on the far side
            else down.RemoveRange(0, 3);
            way.AddRange(down);
            way.RemoveAt(way.Count - 1); way.Add(new Vector2(39.4f, -3));   // stop on the driveway, short of the street
            return way;
        }

        /// Steering (-1..1) toward a point.
        public static float Steer(Vector3 at, float yaw, Vector3 to)
        {
            var d = to - at;
            return Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) / 24f, -1, 1);
        }
    }

    /// Screenshot tour of the parking garages, with a test drive from the street to the roof and back.
    public partial class Life
    {
        IEnumerator ParkingShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "parking-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            Rig.MaxDistanceOverride = 260;
            int z370 = System.Array.FindIndex(Car.Lineup, x => x.Name == "370Z"), must = System.Array.FindIndex(Car.Lineup, x => x.Name == "Mustang Dark Horse");
            Save.fleet.Clear();
            Save.fleet.Add(new OwnedCar { model = must, garage = 1, bay = FirstBay(1, 1) });
            Save.fleet.Add(new OwnedCar { model = 5, paint = "#C8322B" });
            RefreshFleet();
            int FirstBay(int id, int level) { var gg = ParkingGarage.ById(id); int b = level * ParkingGarage.PerLevel + 8; while (!gg.Valid(b)) b++; return b; }

            foreach (var g in ParkingGarage.All.FindAll(x => x.Id <= 2))
            {
                string tag = g.Id == 1 ? "sky" : "maple";
                Note(g.Name + " foot " + g.Foot + " levels " + g.Levels);
                You.Place(g.World(22, 0, -5), 0);
                yield return new WaitForSecondsRealtime(1.5f);
                Cam(g.World(22, 7, 0), 12, 9, 30);
                yield return snap("800-" + tag + "-front", 2.5f);
                Cam(g.World(22, g.Top, 18), 215, 38, 70);
                yield return snap("801-" + tag + "-above", 2f);
            }

            // Drive it: in off the street, up every ramp, park on the roof.
            foreach (var g in ParkingGarage.All.FindAll(x => x.Id <= 2))
            {
                string tag = g.Id == 1 ? "sky" : "maple";
                if (InCar) { MyCar.Stop(); ExitCar(); }
                You.ResetAll();
                EnterCar();
                int bumps = 0;
                void Bump(float v) { bumps++; Note("  bump " + v.ToString("0.0") + " at " + At(g)); }
                MyCar.Bumped += Bump;
                Dash.ShotGas = 0; Dash.ShotSteer = 0;
                var start = g.World(4.6f, 0, -7);
                MyCar.transform.SetPositionAndRotation(start, Quaternion.identity); MyCar.Stop();
                Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                yield return snap("802-" + tag + "-gate", 2.5f);
                int shot = 0, top = g.Id == 1 ? g.Levels - 1 : 1;   // all the way up in one, a single ramp in the other (same shape)
                yield return Follow(g, GarageTour.Up(top), l => { if (l != shot) { shot = l; Shot("803-" + tag + "-level" + (l + 1)); } });
                Note("  up: " + At(g) + " bumps " + bumps);
                yield return snap("804-" + tag + "-roof", 1f);
                yield return Follow(g, GarageTour.Down(top), null);
                Note("  down: " + At(g) + " bumps " + bumps);
                // Into a bay on the second level.
                int bay = ParkingGarage.PerLevel * 2 + 15; while (!g.Valid(bay)) bay++;
                var spot = g.BaySpot(bay);
                MyCar.transform.SetPositionAndRotation(spot + new Vector3(0.4f, 0, 1.0f), Quaternion.Euler(0, 172, 0)); MyCar.Stop(); Rig.Snap();
                yield return snap("805-" + tag + "-bay", 2f);
                for (int i = 0; i < 40 && Mathf.Abs(MyCar.Speed) > 0.3f; i++) yield return null;
                bool ok = ParkAction(out var text, out var act);
                Note("  bay " + bay + " action: " + ok + " " + text);
                act?.Invoke();
                yield return new WaitForSecondsRealtime(3);
                Note("  parked: garage " + Save.carGarage + " bay " + Save.carBay + " inCar " + InCar + " feet " + ParkingGarage.FootY.ToString("0.00") + " me " + You.transform.position + " body y " + You.Look.Body.position.y.ToString("0.00"));
                yield return snap("806-" + tag + "-out", 0.5f);
                MyCar.Bumped -= Bump;
                Dash.ShotGas = -1;

                // On foot: to the elevator, up to the roof, down to the street.
                You.WalkTo(g.LiftStand);
                float wait = 0;
                while (You.Moving && wait < 40) { wait += Time.deltaTime; yield return null; }
                Note("  walked to the elevator in " + wait.ToString("0.0") + " s, " + You.transform.position);
                yield return snap("807-" + tag + "-lobby", 1.5f);
                OpenGarageDial(g);
                yield return snap("808-" + tag + "-dial", 2f);
                Hud.CloseModal(); Hud.CloseMenu();
                StartCoroutine(GarageRide(g, g.Levels - 1));
                yield return snap("809-" + tag + "-ride", 3.2f);
                wait = 0;
                while (garageRide && wait < 30) { wait += Time.deltaTime; yield return null; }
                Note("  ride done " + !garageRide + " feet " + ParkingGarage.FootY.ToString("0.00"));
                yield return snap("810-" + tag + "-roof-foot", 1.5f);
                yield return GarageRide(g, 0);
                yield return snap("811-" + tag + "-ground", 1f);
                You.WalkTo(g.World(19, 0, -3));
                wait = 0;
                while (You.Moving && wait < 20) { wait += Time.deltaTime; yield return null; }
                Note("  outside: " + You.transform.position + " feet " + ParkingGarage.FootY);
                yield return snap("812-" + tag + "-doorway", 1f);

                // Closing and opening the game: the car is still in its bay.
                if (InCar) { MyCar.Stop(); ExitCar(); }
                Destroy(MyCar.gameObject);
                yield return null;
                Shooting = false; SpawnMyCar(); Shooting = true;
                Note("  after a restart: " + MyCar.transform.position + " bay spot " + g.BaySpot(Save.carBay));
            }

            // Take the Mustang out of its bay; the 370Z stays put.
            var sky = ParkingGarage.ById(1);
            int before = Save.carGarage;
            TakeFromGarage(0);
            Note("take: now " + CarName(Save.car) + " at " + MyCar.transform.position + ", other in garage " + Save.fleet[0].garage + " (was " + before + ")");
            yield return snap("813-take-mustang", 2f);
            ExitCar();
            Save.minute = 21 * 60 + 30;
            Cam(sky.World(22, 7, 0), -12, 9, 30);
            yield return snap("814-night", 3f);

            string At(ParkingGarage g) { var p = MyCar.transform.position; return "(" + (p.x - g.Foot.xMin).ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + (p.z - g.Foot.yMin).ToString("0.0") + ")"; }
            void Shot(string name) => ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + ".png" : Path.Combine(folder, name + ".png"));
            IEnumerator Follow(ParkingGarage g, List<Vector2> way, System.Action<int> level)
            {
                float give = 0, began = Time.realtimeSinceStartup; int frames = Time.frameCount;
                Time.captureDeltaTime = 1 / 12f;      // the cloud Mac draws only a few frames a second; keep the driving steps small
                foreach (var w in way)
                {
                    var to = g.World(w.x, 0, w.y);
                    float stuck = 0;
                    while (true)
                    {
                        var p = MyCar.transform.position; var d = to - p; d.y = 0;
                        if (d.magnitude < 2.2f) break;
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, to);
                        Dash.ShotGas = MyCar.Speed < (Mathf.Abs(Dash.ShotSteer) > 0.5f ? 3.6f : 6.5f) ? 1 : 0;
                        level?.Invoke(g.LevelAt(p.y));
                        stuck += Time.deltaTime; give += Time.deltaTime;
                        if (stuck > 15 || give > 200) { Note("  STUCK at " + At(g) + " going to " + w); Dash.ShotGas = 0; Time.captureDeltaTime = 0; MyCar.Stop(); yield break; }
                        yield return null;
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0;
                while (Mathf.Abs(MyCar.Speed) > 0.3f) yield return null;
                Time.captureDeltaTime = 0;
                Note("  " + ((Time.frameCount - frames) / (Time.realtimeSinceStartup - began)).ToString("0.0") + " frames a second");
            }
        }

        /// Test drive of one garage with very different cars, slow and at a good pace: street to roof, round
        /// the roof, back down and out, then a nose-first bump into a wall and backing out of it.
        /// Pictures 820-829 and ramps-report.txt (tours "ramps1" and "ramps2").
        IEnumerator RampShots(int id, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "ramps" + id + "-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Save.fleet.Clear(); RefreshFleet();
            var g = ParkingGarage.ById(id);
            int mask = Rig.Cam.cullingMask;
            Note(g.Name + ", " + g.Levels + " levels");
            bool first = true;
            foreach (var name in new[] { "Wagon", "Hauler", "Charger R/T 1969", "Chiron" })
            {
                int index = System.Array.FindIndex(Car.Lineup, x => x.Name == name);
                if (index < 0) { Note("no car " + name); continue; }
                if (InCar) { MyCar.Stop(); ExitCar(); }
                Destroy(MyCar.gameObject);
                Save.car = index; Save.carGarage = 0;
                yield return null;
                Shooting = false; SpawnMyCar(); Shooting = true;
                yield return null;
                You.ResetAll(); EnterCar();
                foreach (bool quick in new[] { false, true })
                {
                    int bumps = 0; float hardest = 0, rub = 0, air = 0, time = 0, slowest = 99; string where = "";
                    void Bump(float v) { bumps++; hardest = Mathf.Max(hardest, v); if (bumps < 5) where += "  " + v.ToString("0.0") + " at " + At(); }
                    MyCar.Bumped += Bump;
                    Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false;
                    MyCar.transform.SetPositionAndRotation(g.World(4.6f, 0, -3), Quaternion.identity); MyCar.Stop(); MyCar.Fuel = 100;
                    Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    bool up = false, down = false; string stuck = "";
                    var climb = GarageTour.Up(g.Levels - 1); var back = GarageTour.RoundAndDown(g.Levels - 1);
                    var pics = first ? new Dictionary<int, string> { { 5, "820-ramp-up" }, { climb.Count - 1, "821-roof" } } : null;
                    yield return Go(climb, pics, ok => up = ok);
                    float upTime = time; float topY = MyCar.transform.position.y;
                    if (up) yield return Go(back, first ? new Dictionary<int, string> { { 3, "822-roof-round" }, { 9, "823-ramp-down" }, { back.Count - 1, "824-out" } } : null, ok => down = ok);
                    MyCar.Bumped -= Bump;
                    Note(name + (quick ? ", quick" : ", easy") + ": up " + (up ? "yes " + upTime.ToString("0") + " s, roof height " + topY.ToString("0.0") : "NO") + ", down " + (down ? "yes " + (time - upTime).ToString("0") + " s" : "NO")
                        + ", bumps " + bumps + " (hardest " + hardest.ToString("0.0") + ")" + where + ", rubbing " + rub.ToString("0.0") + " s, off the ground " + air.ToString("0.0") + " s, slowest uphill " + slowest.ToString("0.0") + stuck);
                    first = false;

                    IEnumerator Go(List<Vector2> way, Dictionary<int, string> pictures, System.Action<bool> done)
                    {
                        Time.captureDeltaTime = 1 / 15f;
                        Rig.Cam.cullingMask = 0;            // nothing to look at between pictures: much faster on the test machine
                        for (int i = 0; i < way.Count; i++)
                        {
                            var to = g.World(way[i].x, 0, way[i].y); float t = 0;
                            // How sharp is the bend at this point? Slow down for it before getting there.
                            float bend = i + 1 < way.Count && i > 0 ? Vector2.Angle(way[i] - way[i - 1], way[i + 1] - way[i]) : 0;
                            bool snap = pictures != null && pictures.ContainsKey(i), shot = false;
                            while (true)
                            {
                                var p = MyCar.transform.position; var d = to - p; d.y = 0;
                                if (snap && !shot && d.magnitude < 9)
                                {
                                    shot = true; Rig.Cam.cullingMask = mask; yield return null; yield return null;
                                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, pictures[i] + ".png")); yield return null; yield return null;
                                    Rig.Cam.cullingMask = 0; continue;
                                }
                                if (d.magnitude < 2.2f) break;
                                Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, to);
                                float turn = Mathf.Abs(Dash.ShotSteer), fast = quick ? 11 : 6.5f, slow = quick ? 5 : 3.6f;
                                float want = turn > 0.5f || (bend > 25 && d.magnitude < (quick ? 9 : 5)) || (i == way.Count - 1 && d.magnitude < 8) ? slow : fast;
                                Dash.ShotGas = MyCar.Speed < want ? 1 : 0; Dash.ShotBrake = MyCar.Speed > want + 1.5f;
                                float step = Time.deltaTime; t += step; time += step;
                                if (MyCar.Touching) rub += step;
                                if (MyCar.Airborne) air += step;
                                if (way[i].y > 35 && i > 3 && way == climb && p.x > g.Foot.xMin + 14 && p.x < g.Foot.xMin + 32) slowest = Mathf.Min(slowest, MyCar.Speed);
                                if (t > 25) { stuck = "  STUCK at " + At() + " facing " + MyCar.transform.eulerAngles.y.ToString("0") + " going to " + way[i]; Halt(); done(false); yield break; }
                                yield return null;
                            }
                        }
                        // Brake to a stop, like anyone would before a wall.
                        for (int i = 0; i < 60 && MyCar.Speed > 0.4f; i++) { Dash.ShotGas = 0; Dash.ShotBrake = true; yield return null; }
                        Halt(); done(true);
                    }
                }

                // Nose into the west wall on level 2, then back out of it with the brake pedal.
                MyCar.transform.SetPositionAndRotation(g.World(8, ParkingGarage.H, 27), Quaternion.Euler(0, 270, 0)); MyCar.Stop();
                Time.captureDeltaTime = 1 / 15f; Rig.Cam.cullingMask = 0;
                for (int i = 0; i < 40; i++) { Dash.ShotGas = 1; Dash.ShotSteer = 0; Dash.ShotBrake = false; yield return null; }
                float wall = MyCar.transform.position.x - g.Foot.xMin;
                for (int i = 0; i < 45; i++) { Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = true; yield return null; }
                float off = MyCar.transform.position.x - g.Foot.xMin;
                Dash.ShotBrake = false; Dash.ShotGas = 1;
                for (int i = 0; i < 12; i++) yield return null;
                Note("  nose to the wall at x " + wall.ToString("0.0") + ", backed out to x " + off.ToString("0.0") + (off > wall + 2 ? "" : "  STUCK ON THE WALL"));
                Halt(); MyCar.Stop();
            }
            Dash.ShotGas = -1; Dash.ShotBrake = false;

            void Halt() { Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false; Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask; }
            string At() { var p = MyCar.transform.position; return "(" + (p.x - g.Foot.xMin).ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + (p.z - g.Foot.yMin).ToString("0.0") + ")"; }
        }
    }
}
