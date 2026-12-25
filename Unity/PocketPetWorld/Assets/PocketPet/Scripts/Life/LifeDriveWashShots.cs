using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// OnlyShots "drivewash" (1600+): walks round Sudsy Car Wash, then drives a hatchback, a wide truck and a low
    /// sports car in off the street, through the wash and out to the avenue. drivewash-report.txt.
    public partial class Life
    {
        IEnumerator DriveWashShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0, shot = 1600;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "drivewash-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            void Quick(string name) => ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + (shot++) + "-" + name.Replace(" ", "") + ".png" : Path.Combine(folder, shot++ + "-" + name.Replace(" ", "") + ".png"));
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 60000; Save.wanted = 0; Rig.Bounds = Town.CamBounds;
            Save.fleet.Clear(); RefreshFleet(); Save.realty.biz.Remove("carwash");
            var r = Town.WashTunnel; float mid = r.center.x, street = r.yMax + 9.5f, lane = r.yMin - 8.6f;
            Note("tunnel " + r + ", door " + Town.ShopDoor("carwash"));

            IEnumerator Eye(string name, Vector3 from, Vector3 to, float fov = 64)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = to; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                yield return snap(shot++ + "-" + name, 1.5f);
            }
            You.Place(V(mid + 6, 0, r.yMax + 2), 180); for (float t = 0; t < 40 && (washWorks == null || !washWorks.Ready); t += Time.unscaledDeltaTime) yield return null;
            Check("the moving parts are up", washWorks != null && washWorks.Ready);
            yield return Eye("front", V(mid + 5, 1.75f, street + 5), V(mid, 2.2f, r.yMax));
            yield return Eye("mouth", V(mid + 1, 1.7f, r.yMax + 1.5f), V(mid, 1.5f, r.yMax - 10));
            yield return Eye("middle", V(mid - 1.9f, 1.7f, r.yMax - 10.4f), V(mid + 0.8f, 1.6f, r.yMax - 16));
            yield return Eye("dryers", V(mid + 2, 1.7f, r.yMin + 8), V(mid - 0.6f, 1.8f, r.yMin));
            yield return Eye("court", V(mid - 3, 1.75f, lane - 3), V(mid + 6, 1.6f, r.yMin + 6));
            yield return Eye("vacuums", V(mid + 12, 1.75f, lane + 2), V(mid + 20, 1.6f, r.yMin + 12));
            yield return Eye("vacuum-near", V(mid + 18.2f, 1.7f, r.yMin + 5), V(mid + 15, 1.6f, r.yMin + 13));
            yield return Eye("garden", V(mid - 9.4f, 1.7f, lane + 2.5f), V(mid - 4, 1.7f, r.yMin + 9));
            yield return Eye("above", V(mid - 24, 26, r.yMin - 24), V(mid + 6, 0, r.yMin + 6), 58);
            Save.minute = 21 * 60 + 30; yield return new WaitForSecondsRealtime(1); yield return Eye("night", V(mid + 5, 1.75f, street + 5), V(mid, 2.2f, r.yMax)); yield return Eye("night-court", V(mid - 3, 1.75f, lane - 3), V(mid + 6, 1.6f, r.yMin + 6)); Save.minute = 13 * 60;

            // Steers toward each spot in turn, the way a player would, letting go of the wheel in the tunnel.
            IEnumerator Drive(string who, List<Vector3> way, Dictionary<float, string> pictures)
            {
                Time.captureDeltaTime = 1 / 15f; float all = 0; int next = 0; var at = pictures != null ? new List<float>(pictures.Keys) : new List<float>();
                foreach (var to in way)
                {
                    float stuck = 0;
                    while (true)
                    {
                        var p = MyCar.transform.position; var d = to - p; d.y = 0; if (d.magnitude < 2.3f) break;
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, to); Dash.ShotGas = MyCar.Speed < (Mathf.Abs(Dash.ShotSteer) > 0.5f ? 3.4f : 5) ? 1 : 0;
                        if (next < at.Count && WashAlong >= at[next]) Quick(who + "-" + pictures[at[next++]]);
                        stuck += Time.deltaTime; all += Time.deltaTime; if (stuck > 40) { Check(who + " got to " + to + ", stuck at " + p, false); Dash.ShotGas = 0; Time.captureDeltaTime = 0; yield break; }
                        yield return null;
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; Time.captureDeltaTime = 0; Note("   " + who + " took " + all.ToString("0") + " s in all");
            }

            var spots = new Dictionary<float, string> { [0.6f] = "in", [2.6f] = "soak", [5.2f] = "foam", [8] = "felt", [11] = "brushes", [13.6f] = "roller", [16.4f] = "red-brushes", [19.8f] = "rinse", [22] = "wax", [24.8f] = "dry" };
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            foreach (var (name, out_, broke) in new[] { ("Hatch GT", -1, false), ("Hauler", 1, false), ("Chiron", -1, true) })
            {
                int index = Array.FindIndex(Car.Lineup, x => x.Name == name); if (index < 0) { Note("no car " + name); continue; }
                if (InCar) { MyCar.Stop(); ExitCar(); }
                Destroy(MyCar.gameObject); Save.car = index; Save.carGarage = 0; yield return null; Shooting = false; SpawnMyCar(); Shooting = true; yield return null;
                You.ResetAll(); EnterCar(); int bumps = 0; float hardest = 0; void Bump(float v) { bumps++; hardest = Mathf.Max(hardest, v); Note("   bump " + v.ToString("0.0") + " at " + MyCar.transform.position); }
                Save.money = broke ? 5 : 60000; int dirty = Save.dirty; if (broke) Save.dirty = 0; int before = Save.money; bool washed = false; float fun = Save.needs[(int)Need.Fun] = 40;
                MyCar.transform.SetPositionAndRotation(V(mid + 20, 0, street), Quaternion.Euler(0, 270, 0)); MyCar.Stop(); MyCar.Bumped += Bump; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                yield return new WaitForSecondsRealtime(3);
                yield return Drive(name, new List<Vector3> { V(mid + 7, 0, street), V(mid + 1.4f, 0, street - 3), V(mid, 0, r.yMax + 1) }, null); bool onIt = false;
                IEnumerator Watch() { while (InCar && WashAlong < 1) yield return null; for (float t = 0; t < 1; t += Time.deltaTime) { onIt |= Washing; yield return null; } }
                StartCoroutine(Watch());
                yield return Drive(name, new List<Vector3> { V(mid, 0, r.yMin + 1), V(mid, 0, r.yMin - 4) }, spots); washed = onIt;
                if (name == "Hatch GT") { Quick("out-shining"); yield return new WaitForSecondsRealtime(0.5f); }
                Check(name + (broke ? ": with $5 it isn't washed or charged" : ": washed for $18"), broke ? !washed && Save.money == before : washed && Save.money <= before - WashPrice && Save.money > before - 60);
                if (!broke) Check(name + ": a happier driver, " + Save.needs[(int)Need.Fun].ToString("0"), Save.needs[(int)Need.Fun] > fun + 5);
                yield return Drive(name, new List<Vector3> { V(mid + out_ * 5, 0, lane), V(out_ < 0 ? mid - 11.5f : mid + 33, 0, lane) }, null);
                Quick(name + "-street"); yield return new WaitForSecondsRealtime(0.5f);
                Check(name + ": in and out without hitting anything, " + bumps + " bumps, hardest " + hardest.ToString("0.0"), bumps == 0); MyCar.Bumped -= Bump; Dash.ShotGas = -1; Save.dirty = dirty; Save.money = 60000;
            }
            // Watching one from the court, through the glass.
            MyCar.transform.SetPositionAndRotation(V(mid, 0, r.yMax + 2), Quaternion.Euler(0, 180, 0)); MyCar.Stop(); Dash.ShotSteer = 0; Dash.ShotGas = 1; Rig.Snap(); Time.captureDeltaTime = 1 / 15f;
            float wait = 0; while (WashAlong < 15.4f && wait < 40) { wait += Time.deltaTime; if (Washing) Dash.ShotGas = 0; yield return null; }
            Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = 60; Rig.Cam.transform.SetPositionAndRotation(V(mid + 7.5f, 1.7f, r.yMax - 18), Quaternion.LookRotation(V(-7.5f, -0.1f, 1.6f))); yield return null; yield return null; Quick("through-the-glass"); yield return null;
            Rig.Cam.transform.SetPositionAndRotation(V(mid + 2.3f, 1.5f, r.yMax - 19.4f), Quaternion.LookRotation(V(-2, -0.3f, 3.4f))); yield return null; Quick("from-inside"); yield return null; Time.captureDeltaTime = 0; Dash.ShotGas = -1;
            yield return new WaitForSecondsRealtime(1); MyCar.Stop(); ExitCar();
            You.Place(V(400, 0, 200), 0); yield return new WaitForSecondsRealtime(2); Check("the moving parts are gone when you leave", washWorks == null);
            Note(bad == 0 ? "everything passed" : bad + " FAILED");
        }
    }
}
