using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "bikeshop" (1300-1339: Iron Horse Cycles inside and out, buying, every kind of part on the lift) and
    /// "bikes" (1340-1379: riding all four, wheelies, knee down, lane splitting, falls, sidecar, cost of a bike).
    public partial class Life
    {
        IEnumerator BikeShots(Func<string, float, IEnumerator> snap, string folder, bool shop)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, (shop ? "bikeshop" : "bikes") + "-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            void Cam(Vector3 eye, Vector3 target, float fov = 50) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            void Stand(Vector3 at, float yaw) { You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap(); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) { MyCar.Stop(); ExitCar(); }
            SetSpeed(1); Save.wanted = 0; Save.minute = 11 * 60; Save.money = 900000; Save.carClaimed = true; Save.motos.Clear(); Rig.Bounds = Town.CamBounds;
            float dx = Town.IronDoorX;
            Stand(new Vector3(dx, 0, 380), 180);

            if (shop)
            {
                yield return null; for (float t = 0; t < 30 && (motoShow[3] == null || motoWallAt < Hung.Length); t += Time.unscaledDeltaTime) yield return null;
                Check("four bikes out", Array.TrueForAll(motoShow, c => c != null)); Check("parts on the wall", motoWall != null && motoWall.transform.childCount >= Hung.Length - 1, (motoWall != null ? motoWall.transform.childCount : 0) + " of " + Hung.Length);
                for (int i = 0; i < 4; i++) { var b = motoShow[i].Body; int n = b.GetComponentsInChildren<Renderer>().Length, m = 0; foreach (var r in b.GetComponentsInChildren<Renderer>()) m += r.sharedMaterials.Length; Note(motoShow[i].Spec.Full + ": " + n + " pieces, " + m + " draws, faces pointing nowhere " + Nowhere(b)); }
                Cam(new Vector3(dx - 9, 3.2f, 404), new Vector3(dx, 2.6f, 374)); yield return snap("1300-front", 2);
                Cam(new Vector3(dx + 14, 2.0f, 389), new Vector3(dx + 1, 2.8f, 374)); yield return snap("1301-front-side", 1);
                Cam(new Vector3(-150, 9, 398), new Vector3(-172, 2, 368)); yield return snap("1302-corner", 1);
                Cam(new Vector3(dx, 1.65f, 378), new Vector3(dx, 1.9f, 356), 62); yield return snap("1303-walk-up", 1);
                Cam(new Vector3(dx, 1.65f, 371.5f), new Vector3(-181, 1.1f, 364), 66); yield return snap("1304-bikes", 1);
                Cam(new Vector3(dx, 1.65f, 361), new Vector3(dx, 2.4f, 352), 66); yield return snap("1305-parts-wall", 1);
                Cam(new Vector3(-176.5f, 1.65f, 361), new Vector3(-163, 1.2f, 366), 66); yield return snap("1306-workshop", 1);
                Cam(new Vector3(-179, 1.65f, 358), new Vector3(-162, 1.8f, 373.5f), 66); yield return snap("1307-lounge", 1);
                Cam(new Vector3(-162, 1.7f, 357), new Vector3(-185, 2.6f, 366), 66); yield return snap("1308-neon", 1);
                // In and out through the door, on foot.
                var walk = true; for (float z = 379; z > 359; z -= 0.4f) walk &= Town.Walkable(new Vector3(dx, 0, z)); Check("walk straight in", walk);
                Stand(new Vector3(dx, 0, 366), 180); yield return snap("1309-your-eyes", 1.5f);
                for (int i = 0; i < 4; i++) { if (i == 0) OpenMotoStand(0); else ShowMoto(i); standHeld = true; yield return snap("131" + i + "-" + Motorcycles.All[i].Id, 1); }
                Hud.CloseModal(); yield return null;
                for (int i = 0; i < 4; i++) { int had = Save.money; BuyMoto(i, i == 1 ? "#1B4FC4" : null); yield return null; Check("bought " + Motorcycles.All[i].Name, Save.motos.Count == i + 1 && Save.money < had && moto != null && motoOf == Save.motos[i]); }
                Stand(new Vector3(dx, 0, 366), 180);
                for (int b = 0; b < 4; b++)
                {
                    if (b == 0) OpenMotoShop(0); else MotoOnLift(b);
                    for (int s = 0; s < motoRow.Count; s++)
                    {
                        MotoPick(s); int last = MotoCardList().Count - 1; motoCards.Show(MotoCardList(), last, MSlot.Name); MotoFocus(last);
                        for (float t = 0; t < 12 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null;
                        yield return snap("132" + b + (char)('a' + s) + "-" + MSlot.Name.ToLowerInvariant(), 0.4f);
                    }
                    // Fit everything: it all has to stay on together.
                    for (int s = 0; s < motoRow.Count; s++) { MotoPick(s); int had = Save.money, last = MotoCardList().Count - 1; MotoPress(last); Check("fitted " + MSlot.Name + " to " + Motorcycles.All[b].Name, MotoOf(Save.motos[b], MSlot) == last && Save.money <= had); }
                    MotoPick(0); Rig.Distance = 5; yield return snap("133" + b + "-everything-on", 0.8f);
                }
                int m0 = Save.money; MotoPick(2); MotoPress(0); Check("money back for a part", Save.money > m0, (Save.money - m0).ToString());
                Hud.CloseModal(); yield return null; yield return null;
                Check("bike waiting out front", moto != null && moto.gameObject.activeSelf && (moto.transform.position - Town.IronOut).magnitude < 1);
                OpenRides(); for (float t = 0; t < 30 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null; yield return snap("1338-rides-dial", 0.5f); Hud.CloseModal();
            }
            else
            {
                var fits = new[] { new[] { 3, 0, 2, 1, 1, 1, 2, 1, 1, 2, 0, 0 }, new[] { 2, 2, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0 }, new int[12], new[] { 1, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0 } };
                for (int i = 0; i < 4; i++) Save.motos.Add(new OwnedMoto { model = i, fit = fits[i], glow = i == 0 ? "#5CC8FF" : "" });
                Save.motos.Add(new OwnedMoto { model = 1, fit = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0 } });
                var road = new Vector3(Town.StripReturnX, 0, 1000); road.y = Town.GroundY(road.x, road.z, 0);
                void Put(OwnedMoto o, Vector3 at, float yaw) { if (InCar) { MyCar.Stop(); ExitCar(); } Stand(at + new Vector3(1.5f, 0, 0), yaw); BringMoto(o, at, yaw, false); RideMoto(); }
                void Hands(float gas, float steer, bool up) { Dash.ShotGas = gas; Dash.ShotSteer = steer; Dash.ShotDrift = up; }
                for (int i = 0; i < 5; i++)
                {
                    var o = Save.motos[i]; string n = i == 4 ? "sidecar" : Motorcycles.All[i].Id; Put(o, road, 180); yield return null; yield return null; yield return null;
                    var t = moto.transform; var pose = moto.GetComponent<DirtBike>();
                    Check(n + ": riding it", OnMoto); Check(n + ": hands on the grips", pose.Off.x < 0.05f && pose.Off.y < 0.05f, pose.Off.ToString("0.000"));
                    Cam(t.position + t.right * 3 + t.forward * 0.8f + Vector3.up * 1.15f, t.position + Vector3.up * 0.75f, 45); yield return snap("134" + i + "a-" + n + "-right", 1);
                    Cam(t.position - t.right * 1.7f + t.forward * 2.9f + Vector3.up * 1.3f, t.position + Vector3.up * 0.75f, 45); yield return snap("134" + i + "b-" + n + "-front", 0.6f);
                    Cam(t.position - t.right * 1.6f - t.forward * 2.9f + Vector3.up * 1.7f, t.position + Vector3.up * 0.75f, 45); yield return snap("134" + i + "c-" + n + "-back", 0.6f);
                    Rig.Mode = CameraRig.View.Chase; Rig.Walker = t; Rig.Snap(); Hands(1, 0, false); float clock = 0, sixty = 0, top = 0;
                    while (clock < 9) { clock += Time.deltaTime; top = Mathf.Max(top, moto.Speed); if (sixty == 0 && moto.Speed > 26.8f) sixty = clock; yield return null; }
                    yield return snap("134" + i + "d-" + n + "-flat-out", 0.05f); Note(n + ": 0-60 in " + (sixty > 0 ? sixty.ToString("0.0") + " s" : "never") + ", " + (top * 2.237f).ToString("0") + " mph after 9 s, at " + t.position); Hands(-1, 0, false); moto.Stop();
                }

                // A wheelie held at its balance point, then one that goes too far.
                foreach (int i in new[] { 0, 1, 3 })
                {
                    Put(Save.motos[i], road, 180); yield return null; moto.Launch(9); Rig.Mode = CameraRig.View.Chase; float clock = 0, most = 0, upFor = 0; bool shot = false; float bal = moto.Spec.Balance; Save.bestWheelie = 0;
                    while (clock < 7 && OnMoto) { clock += Time.deltaTime; Hands(moto.Wheelie > bal - 2 ? 0 : 1, 0, true); most = Mathf.Max(most, moto.Wheelie); if (moto.Wheelie > 15) upFor += Time.deltaTime; if (!shot && clock > 4) { shot = true; yield return snap("135" + i + "a-wheelie", 0); } yield return null; }
                    Hands(0, 0, false); for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null;
                    Check(Motorcycles.All[i].Name + ": holds a wheelie", OnMoto && upFor > 3, "up " + upFor.ToString("0.0") + " s, highest " + most.ToString("0") + " degrees, " + (Save.bestWheelie * 3.28f).ToString("0") + " ft"); moto.Stop();
                }
                Put(Save.motos[3], road, 180); yield return null; moto.Launch(12); { float clock = 0; while (clock < 8 && OnMoto) { clock += Time.deltaTime; Hands(1, 0, true); yield return null; } }
                Hands(-1, 0, false); Check("flat out, it loops over backwards", !InCar && dying); yield return snap("1354-looped-out", 0.5f); for (float t = 0; t < 4 && dying; t += Time.deltaTime) yield return null; yield return null; Check("back on your feet", !dying && !You.Look.Limp, "hp " + Save.hp.ToString("0")); yield return snap("1355-back-up", 1);

                // Knee down, floorboards and the chair in the air, in the open middle of the drift park.
                foreach (int i in new[] { 0, 1, 2, 3, 4 })
                {
                    var pad = new Vector3(Town.DriftArea.center.x, 0, Town.DriftArea.center.y); Put(Save.motos[i], pad, 0); yield return null; moto.Launch(i == 0 ? 19 : 14); Rig.Mode = CameraRig.View.Chase; var pose = moto.GetComponent<DirtBike>(); float lean = 0, knee = 0;
                    for (float t = 0; t < 2.4f; t += Time.deltaTime) { Hands(0.55f, i == 4 ? 1 : 0.8f, false); lean = Mathf.Max(lean, Mathf.Abs(pose.LeanNow)); if (pose.KneeDown) knee += Time.deltaTime; yield return null; }
                    var b = moto.transform; Cam(b.position + b.forward * 3.4f + b.right * 1.4f + Vector3.up * 0.7f, b.position + Vector3.up * 0.6f, 48); Time.timeScale = 0; yield return snap("136" + i + "-lean", 0); Time.timeScale = 1; Rig.Mode = CameraRig.View.Chase; Rig.Snap();
                    Note(moto.Spec.Full + (i == 4 ? " with sidecar" : "") + ": leaned " + lean.ToString("0") + " degrees, knee down " + knee.ToString("0.0") + " s"); if (i == 0) Check("knee on the road", knee > 0.4f); Hands(-1, 0, false); moto.Stop();
                }

                // Between two cars, then into the back of one.
                Put(Save.motos[0], road, 180); yield return null; int split = Save.splits;
                var cars = new Car[3]; for (int i = 0; i < 3; i++) { cars[i] = Car.Spawn(transform, Car.Lineup[i == 2 ? 0 : i + 1], road + new Vector3(i == 2 ? 0 : i == 0 ? -1.95f : 1.95f, 0, i == 2 ? -170 : -70), 180); cars[i].Running = false; }
                moto.Launch(24); Rig.Mode = CameraRig.View.Chase; bool took = false; float left = 8; while (left > 0 && OnMoto) { left -= Time.deltaTime; Hands(0.6f, 0, false); if (!took && moto.transform.position.z < road.z - 62) { took = true; yield return snap("1370-between", 0); } yield return null; }
                Hands(-1, 0, false); Check("splitting counted", Save.splits == split + 1, Save.splits.ToString()); Check("hitting a car throws you", !InCar); yield return snap("1371-thrown", 0.7f);
                for (float t = 0; t < 4 && dying; t += Time.deltaTime) yield return null; yield return snap("1372-after", 1); foreach (var c in cars) { Car.All.Remove(c); Destroy(c.gameObject); }

                // What a bike costs next to a car: same road, same speed, same camera.
                yield return null; var times = new float[2]; var draws = new float[2];
                for (int k = 0; k < 2; k++)
                {
                    if (k == 0) Put(Save.motos[0], road, 180); else { if (InCar) { MyCar.Stop(); ExitCar(); } DropMoto(); MyCar.transform.SetPositionAndRotation(road, Quaternion.Euler(0, 180, 0)); MyCar.Fuel = 100; EnterCar(); }
                    MyCar.Launch(20); Rig.Mode = CameraRig.View.Chase; Rig.Snap(); for (float t = 0; t < 2; t += Time.deltaTime) { Hands(0.5f, 0, false); yield return null; }
                    int n = 0; float sum = 0; var ms = new System.Diagnostics.Stopwatch(); ms.Start(); while (sum < 8) { sum += Time.unscaledDeltaTime; n++; Hands(0.5f, 0, false); yield return null; }
                    times[k] = sum / n * 1000; int d = 0; foreach (var r in MyCar.GetComponentsInChildren<Renderer>()) if (r.enabled) d += r.sharedMaterials.Length; draws[k] = d; Hands(-1, 0, false); MyCar.Stop();
                }
                Note("cost: bike " + times[0].ToString("0.0") + " ms a frame and " + draws[0] + " draws, car " + times[1].ToString("0.0") + " ms and " + draws[1] + " draws (this machine has no graphics chip, compare only)");
            }
            Application.logMessageReceived -= hook;
            Note(bad == 0 ? "ALL GOOD" : bad + " THINGS WRONG"); Note("done");
        }
    }
}
