using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots and test drives of the I-410 beltway. OnlyShots "belt" (960-985) drives every ramp
    /// of both east stacks and Exit 75 and takes the pictures; "beltloop" (986-989) drives all the way
    /// round both ways and tries the GPS. belt-report.txt / beltloop-report.txt list each road's
    /// length, steepest grade and tightest curve, plus where the car bumped, got stuck or left its road.
    public partial class Life
    {
        IEnumerator BeltShots(Func<string, float, IEnumerator> snap, string folder, bool loop)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            bool exitsOnly = OnlyShots == "beltexits", west = OnlyShots == "i10w", us = OnlyShots == "us287";
            string report = loop ? "beltloop-report.txt" : exitsOnly ? "beltexits-report.txt" : west ? "i10w-report.txt" : us ? "us287-report.txt" : "belt-report.txt";
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, report), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }

            var T = Town;
            var R = T.BeltRamps;   // per stack: to I-410 North, to I-410 South, I-410 to west (left), I-410 to west (right); then Exit 75 x4
            var all = new List<Way> { T.BeltIn1, T.BeltIn2, T.BeltOut1, T.BeltOut2 };
            all.AddRange(R);
            if (west) all = new List<Way> { T.I10W4a, T.I10W4b, T.I10E0b, T.I10E0a, T.I10W3, T.BeltOut2 };
            var X = T.I10WRamps;   // Exit 7 off, Exit 7 on, I-410 to I-10 West, I-10 to I-410 South
            if (west) all.AddRange(X);
            if (us) { all = new List<Way>(T.US287N); all.AddRange(T.US287S); all.Add(R[R.Count - 2]); all.Add(R[R.Count - 1]); }
            if (!loop)
                foreach (var w in all)
                {
                    float grade = 0, gAt = 0, turn = 9999, tAt = 0;
                    for (int i = 1; i < w.P.Count; i++)
                    {
                        var a = w.P[i - 1]; var b = w.P[i]; float run = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                        if (run > 0.5f && Mathf.Abs(b.y - a.y) / run > grade) { grade = Mathf.Abs(b.y - a.y) / run; gAt = w.S[i]; }
                        if (i + 1 < w.P.Count)
                        {
                            var c = w.P[i + 1]; var d1 = b - a; var d2 = c - b; d1.y = d2.y = 0;
                            float ang = Vector3.Angle(d1, d2) * Mathf.Deg2Rad;
                            if (ang > 0.002f) { float r = (d1.magnitude + d2.magnitude) / 2 / ang; if (r < turn) { turn = r; tAt = w.S[i]; } }
                        }
                    }
                    Note(w.Name + " #" + w.Id + ": " + w.Len.ToString("0") + " m from " + w.P[0] + " to " + w.P[w.P.Count - 1] + ", steepest " + (grade * 100).ToString("0.0") + "% at " + gAt.ToString("0") + ", tightest " + turn.ToString("0") + " m at " + tAt.ToString("0"));
                }

            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Rig.MaxDistanceOverride = 2600;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(float far, float f0, float f1) { Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1; }
            You.Place(new Vector3(20, 0, -60), 0);
            float N(Way w, float x, float z) => w.Near(x, z);

            if (west)
            {
                // I-10 West: from above, the beltway crossing, both tunnel mouths, inside, Exit 7 and the end in Pinecrest.
                Far(3000, 1500, 2900);
                Cam(new Vector3(-700, 0, -60), 0, 80, 820);
                yield return snap("930-i10-west-from-above", 4f);
                Far(1600, 700, 1500);
                Cam(new Vector3(-520, 10, -20), 0, 84, 360);
                yield return snap("931-exit-76-above", 3f);
                Cam(new Vector3(-540, 14, -30), 110, 16, 200);
                yield return snap("932-exit-76", 3f);
                Cam(new Vector3(Town.TunnelEastX, 18, Town.I10WZ), 90, 12, 90);
                yield return snap("933-east-portal", 3f);
                Cam(new Vector3(Town.TunnelWestX, 4, Town.I10WEndZ), 80, 12, 90);
                yield return snap("934-west-portal", 3f);
                Cam(new Vector3(Town.Exit7X, 4, Town.I10WZ), 150, 18, 220);
                yield return snap("935-exit-7", 3f);
                Cam(new Vector3(-1180, 4, Town.I10WEndZ), 290, 14, 200);
                yield return snap("936-end-in-pinecrest", 3f);
                Cam(new Vector3(-250, 8, -60), 240, 16, 260);
                yield return snap("937-over-the-dunes", 3f);
                Cam(new Vector3(-120, 6, -100), 300, 22, 200);
                yield return snap("938-loop-1-west", 3f);
                Far(farWas, fogA, fogB);
                yield return Drive("west-to-pinecrest", T.I10W4a.Near(-150, -97), new[] { T.I10W4a, T.I10W4b }, T.I10W4b.Len, 400);
                yield return Drive("east-from-pinecrest", 3, new[] { T.I10E0b, T.I10E0a }, T.I10E0a.Len, 400);
                yield return Drive("exit-7-off", T.I10W4a.Near(-150, -97), new[] { T.I10W4a, X[0] }, X[0].Len, 200);
                yield return Drive("exit-7-on", 2, new[] { X[1], T.I10E0a }, T.I10E0a.Len, 200);
                yield return Drive("belt-to-i10-west", N(T.BeltOut2, -497 - Town.DiagOff, 300), new[] { T.BeltOut2, X[2], T.I10W4b }, N(T.I10W4b, -900, -90), 240);
                yield return Drive("i10-to-belt-south", N(T.I10E0b, -900, -100), new[] { T.I10E0b, X[3], T.BeltOut2 }, T.BeltOut2.Len - 3, 240);
                yield return Drive("loop-1-to-i10-west", N(T.I10W2, 200, Town.I10Z), new[] { T.I10W2, T.I10W3, T.I10W4a }, T.I10W4a.Len, 240);
                yield return Drive("loop-1-on-to-i10-east", T.I10E1.Near(-156, -280), new[] { T.I10E1, T.I10E2 }, N(T.I10E2, 200, Town.I10Z), 240);
                // The GPS sign for the exits ahead.
                foreach (var (name, at, yaw, to, label) in new[] {
                    ("939-gps-exit-7", T.I10W4a.At(T.I10W4a.Near(-150, -97)), 270f, new Vector3(Town.Exit7X + 6, 0, -70), "Sandline Dunes"),
                    ("939b-gps-exit-76", T.BeltOut2.At(N(T.BeltOut2, -497 - Town.DiagOff, 600)), 180f, new Vector3(-1240, 0, 0), "Pinecrest") })
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    MyCar.Stop();
                    MyCar.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
                    Rig.Bounds = Town.CamBounds;
                    Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    SetWaypoint(to, label);
                    yield return snap(name, 3f);
                    Note(name + ": sign " + (exitShown ?? "none") + ", route corners " + routeRaw.Count);
                    ClearWaypoint(false);
                }
            }
            else if (us)
            {
                // US 287 and the high valleys (Prairie Ranch, Pine Lake, Willow Creek): 940-948, then the drives.
                Far(3000, 1500, 2900);
                Cam(new Vector3(-1000, 0, 930), 0, 80, 760);
                yield return snap("940-valleys-from-above", 4f);
                Far(1800, 800, 1700);
                Cam(new Vector3(-700, 60, 300), 330, 14, 300);
                yield return snap("941-front-peaks-from-the-pass", 3f);
                Cam(new Vector3(400, 40, 900), 270, 6, 200);
                yield return snap("942-mountains-from-the-airport", 3f);
                Cam(new Vector3(Town.US287X, 6, 490), 0, 12, 90);
                yield return snap("943-elk-ridge-south-portal", 3f);
                Cam(new Vector3(Town.US287X, 8, 760), 180, 14, 110);
                yield return snap("944-elk-ridge-north-portal", 3f);
                Cam(new Vector3(-1400, 10, 900), 120, 18, 260);
                yield return snap("945-prairie-valley", 3f);
                Cam(new Vector3(Town.PineLakeC.x, 6, Town.PineLakeC.y), 20, 20, 280);
                yield return snap("946-pine-lake-basin", 3f);
                Cam(new Vector3(-880, 8, 1000), 90, 16, 260);
                yield return snap("947-willow-creek-basin", 3f);
                Cam(new Vector3(-500, 8, Town.Exit74Z), 250, 16, 200);
                yield return snap("948-eagle-gap-and-exit-74", 3f);
                Far(farWas, fogA, fogB);
                var off74 = R[R.Count - 2]; var on74 = R[R.Count - 1];
                yield return Drive("pinecrest-to-belt", 2, T.US287N.ToArray(), T.US287N[T.US287N.Count - 1].Len, 300);
                yield return Drive("belt-to-pinecrest", 2, T.US287S.ToArray(), T.US287S[T.US287S.Count - 1].Len, 300);
                yield return Drive("exit-74-off", N(T.BeltOut2, -460 - Town.DiagOff, Town.Exit74Z + 330), new[] { T.BeltOut2, off74 }, off74.Len, 200);
                yield return Drive("exit-74-on", 2, new[] { on74, T.BeltOut2 }, N(T.BeltOut2, -460 - Town.DiagOff, Town.Exit74Z - 260), 200);
                foreach (var (name, at, yaw, to, label) in new[] {
                    ("949-gps-exit-74", T.BeltOut2.At(N(T.BeltOut2, -460 - Town.DiagOff, Town.Exit74Z + 500)), 180f, new Vector3(Town.PineJctX, 0, 1030), "Pine Lake") })
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    MyCar.Stop();
                    MyCar.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
                    Rig.Bounds = Town.CamBounds;
                    Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    SetWaypoint(to, label);
                    yield return snap(name, 3f);
                    Note(name + ": sign " + (exitShown ?? "none") + ", route corners " + routeRaw.Count);
                    ClearWaypoint(false);
                }
                // Pine Lake State Park loads by place: the same view with its near half down (460 m) and up (440 m),
                // then out past 550 m and back, then close-ups. 950-956.
                var lake = T.Places.Find(p => p.Id == "Pine Lake State Park");
                if (lake != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    void Park(float away) { var at = new Vector3(lake.Area.xMax + away, 0, lake.Area.center.y); at.y = Mtn.Grid(at.x, at.z) + 0.4f; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 270, 0)); }
                    IEnumerator Settle(float most) { float t = 0; while (t < most && !(lake.Up)) { t += Time.unscaledDeltaTime; yield return null; } yield return new WaitForSecondsRealtime(1f); }
                    Far(2400, 900, 2200);
                    Park(460); yield return new WaitForSecondsRealtime(2f);
                    Cam(new Vector3(Town.PineLakeC.x, 2, Town.PineLakeC.y), 270, 6, 470);
                    yield return snap("950-pine-lake-from-460m", 3f);
                    Note("pine lake at 460 m: near " + (lake.Up ? "up" : "down"));
                    Park(440); yield return Settle(20);
                    Cam(new Vector3(Town.PineLakeC.x, 2, Town.PineLakeC.y), 270, 6, 470);
                    yield return snap("951-pine-lake-from-440m", 3f);
                    Note("pine lake at 440 m: near " + (lake.Up ? "up" : "down"));
                    Park(700); yield return new WaitForSecondsRealtime(2f);
                    Note("pine lake at 700 m: near " + (lake.Up ? "up" : "down"));
                    Park(40); yield return Settle(20);
                    Note("pine lake back at 40 m: near " + (lake.Up ? "up" : "down"));
                    Far(farWas, fogA, fogB);
                    Cam(new Vector3(-1100, 2, 1070), 200, 22, 70);
                    yield return snap("952-pine-lake-boathouse-and-dock", 3f);
                    Cam(new Vector3(-1125, 1, Town.PineLakeOpenZ + 12), 160, 18, 60);
                    yield return snap("953-pine-lake-ice-huts", 3f);
                    Cam(new Vector3(-1029, 1, 1100), 250, 24, 60);
                    yield return snap("954-pine-lake-campground", 3f);
                    Cam(Town.PineLakeRanger + new Vector3(0, 2, 0), 250, 14, 40);
                    yield return snap("955-pine-lake-ranger-station", 3f);
                    Cam(new Vector3(-1222, 3, 1100), 100, 16, 70);
                    yield return snap("956-pine-lake-a-frames", 3f);
                }
                var ranch = T.Places.Find(p => p.Id == "Prairie Ranch");
                if (ranch != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    var at = new Vector3(-1440, 0, 860); at.y = Mtn.Grid(at.x, at.z) + 0.4f; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.identity);
                    float t = 0; while (t < 20 && !ranch.Up) { t += Time.unscaledDeltaTime; yield return null; }
                    Note("prairie ranch near " + (ranch.Up ? "up" : "down") + " after " + t.ToString("0.0") + " s");
                    Cam(new Vector3(-1440, 3, 885), 210, 20, 80);
                    yield return snap("957-prairie-ranch-yard", 3f);
                    Cam(new Vector3(-1400, 1, 975), 160, 12, 50);
                    yield return snap("958-prairie-ranch-horses", 3f);
                    Cam(new Vector3(-1425, 40, Town.RanchTurbineZ), 180, 10, 260);
                    yield return snap("959-prairie-wind-farm", 3f);
                    Cam(new Vector3(-1440, 20, 950), 180, 35, 420);
                    yield return snap("960-prairie-ranch-from-above", 3f);
                }
                var willow = T.Places.Find(p => p.Id == "Willow Creek");
                if (willow != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    var at = new Vector3(Town.WillowJctX, 0, Town.CreekLaneZ - 20); at.y = 0.4f; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.identity);
                    float t = 0; while (t < 20 && !willow.Up) { t += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(4f);
                    Note("willow creek near " + (willow.Up ? "up" : "down") + " after " + t.ToString("0.0") + " s");
                    Cam(new Vector3(-850, 2, Town.CreekLaneZ), 250, 16, 60);
                    yield return snap("961-willow-creek-lane", 3f);
                    Cam(new Vector3(Town.WillowJctX, 1, 1108), 170, 18, 45);
                    yield return snap("962-willow-creek-park", 3f);
                    Cam(new Vector3(-890, 10, 1060), 180, 40, 300);
                    yield return snap("963-willow-creek-from-above", 3f);
                }
                var mesa = T.Places.Find(p => p.Id == "Red Mesa");
                if (mesa != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    var at = new Vector3(-930, 0.4f, Town.SR6Z - 3); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0));
                    float t = 0; while (t < 20 && !mesa.Up) { t += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(3f);
                    Note("red mesa near " + (mesa.Up ? "up" : "down") + " after " + t.ToString("0.0") + " s");
                    Cam(new Vector3(-935, 3, Town.SR6Z), 250, 14, 70);
                    yield return snap("964-red-mesa-main-street", 3f);
                    Cam(Town.RedMesaTruckStop + new Vector3(0, 3, -10), 210, 20, 60);
                    yield return snap("965-red-mesa-truck-stop", 3f);
                    Cam(new Vector3(-900, 15, -380), 200, 38, 330);
                    yield return snap("966-red-mesa-from-above", 3f);
                    Cam(new Vector3(Town.SR6X, 4, -300), 180, 12, 120);
                    yield return snap("967-sr-6-canyon", 3f);
                    // GPS from Pinecrest's south end to Red Mesa should go down SR 6.
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(-1250 + 2, 0.4f, 0), Quaternion.Euler(0, 180, 0));
                    Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    SetWaypoint(new Vector3(-900, 0, Town.SR6Z), "Red Mesa");
                    yield return snap("968-gps-red-mesa", 3f);
                    var sr6 = new StringBuilder(); foreach (var q in routeRaw) sr6.Append(q.x.ToString("0") + "," + q.z.ToString("0") + " ");
                    Note("968-gps-red-mesa: route corners " + routeRaw.Count + ": " + sr6);
                    ClearWaypoint(false);
                }
                var bay = T.Places.Find(p => p.Id == "Bayview Heights");
                if (bay != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(Town.BayviewX + 2, 0.4f, 260), Quaternion.identity);
                    float t = 0; while (t < 20 && !bay.Up) { t += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(4f);
                    Note("bayview heights near " + (bay.Up ? "up" : "down") + " after " + t.ToString("0.0") + " s");
                    Cam(new Vector3(1700, 2, Town.HarborViewZ), 250, 16, 60);
                    yield return snap("969-bayview-harbor-view-lane", 3f);
                    Cam(new Vector3(Town.BayviewX, 2, Town.BayviewTop + 6), 180, 14, 40);
                    yield return snap("970-bayview-overlook", 3f);
                    Cam(new Vector3(1670, 10, 270), 200, 40, 280);
                    yield return snap("971-bayview-from-above", 3f);
                }
                var salt = T.Places.Find(p => p.Id == "Saltwater Junction");
                if (salt != null)
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(1330, 0.4f, Town.SaltwaterZ - 2), Quaternion.Euler(0, 90, 0));
                    float t = 0; while (t < 20 && !salt.Up) { t += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(3f);
                    Note("saltwater junction near " + (salt.Up ? "up" : "down") + " after " + t.ToString("0.0") + " s");
                    Cam(Town.SaltwaterDiner + new Vector3(0, 2, -4), 200, 12, 40);
                    yield return snap("972-saltwater-diner", 3f);
                    Cam(new Vector3(1400, 3, Town.SaltwaterZ), 160, 22, 110);
                    yield return snap("973-saltwater-junction", 3f);
                    Save.minute = 21 * 60; yield return new WaitForSecondsRealtime(2f);
                    yield return snap("974-saltwater-junction-night", 3f);
                    Save.minute = 13 * 60;
                }
            }
            else if (exitsOnly)
            {
                // Exits 72 (Cargo Road, north side) and 84 (Circuit Road, east side): 976-979, then all eight ramps.
                Far(1600, 700, 1500);
                Cam(new Vector3(Town.Exit72X, 0, Town.BeltNorthZ - 10), 0, 84, 420);
                yield return snap("976-exit-72-above", 3f);
                Cam(new Vector3(Town.Exit72X, 4, Town.CargoZ + 20), 150, 14, 200);
                yield return snap("977-exit-72", 3f);
                Cam(new Vector3(Town.BeltGapX, 0, Town.Exit84Z), 0, 84, 420);
                yield return snap("978-exit-84-above", 3f);
                Cam(new Vector3(1830, 4, Town.Exit84Z - 20), 30, 14, 160);
                yield return snap("979-exit-84", 3f);
                Cam(new Vector3(Town.Exit80X, 4, Town.SeasideZ + 10), 200, 14, 220);
                yield return snap("980-exit-80", 3f);
                Far(farWas, fogA, fogB);
                yield return Drive("exit-72-off-east", N(T.BeltIn1, 300, Town.BeltNorthZ), new[] { T.BeltIn1, T.BeltIn2, R[12] }, R[12].Len, 200);
                yield return Drive("exit-72-on-east", 2, new[] { R[13], T.BeltIn2 }, N(T.BeltIn2, 1450, Town.BeltNorthZ), 200);
                yield return Drive("exit-72-off-west", N(T.BeltOut1, 1500, Town.BeltNorthZ), new[] { T.BeltOut1, R[14] }, R[14].Len, 200);
                yield return Drive("exit-72-on-west", 2, new[] { R[15], T.BeltOut1 }, N(T.BeltOut1, 650, Town.BeltNorthZ), 200);
                yield return Drive("exit-84-off-north", N(T.BeltOut1, Town.BeltNB, 420), new[] { T.BeltOut1, R[16] }, R[16].Len, 200);
                yield return Drive("exit-84-on-north", 2, new[] { R[17], T.BeltOut1 }, N(T.BeltOut1, 1400, Town.BeltNorthZ), 200);
                yield return Drive("exit-80-off-west", N(T.BeltIn2, Town.BeltSB, -420), new[] { T.BeltIn2, R[18] }, R[18].Len, 200);
                yield return Drive("exit-80-on-west", 2, new[] { R[19], T.BeltIn2 }, N(T.BeltIn2, 700, -600), 200);
            }
            else if (!loop)
            {
                Far(4200, 2000, 4000);
                Cam(new Vector3(100, 0, 240), 0, 82, 2500);
                yield return snap("960-beltway-from-above", 4f);
                Far(1600, 700, 1500);
                Cam(new Vector3(1790, 0, -140), 0, 84, 330);
                yield return snap("961-i10-stack-above", 3f);
                Cam(new Vector3(1790, 0, 380), 0, 84, 330);
                yield return snap("962-i25-stack-above", 3f);
                Cam(new Vector3(1790, 12, -140), 235, 18, 230);
                yield return snap("963-i10-stack", 3f);
                Cam(new Vector3(1790, 12, -140), 40, 12, 170);
                yield return snap("964-i10-stack-north-east", 3f);
                Cam(new Vector3(1800, 2, -150), 300, -6, 60);
                yield return snap("965-i10-stack-from-below", 3f);
                Cam(new Vector3(1790, 12, 380), 220, 16, 230);
                yield return snap("966-i25-stack", 3f);
                Cam(new Vector3(300, 6, -440), 30, 16, 200);
                yield return snap("967-exit-75", 3f);
                Cam(new Vector3(870, 12, -560), 300, 14, 220);
                yield return snap("968-over-the-river", 3f);
                Cam(new Vector3(1100, 12, -600), 200, 12, 220);
                yield return snap("969-cliffs", 3f);
                Cam(new Vector3(-390, 12, 1240), 120, 14, 260);
                yield return snap("970-north-west-curve", 3f);
                Cam(new Vector3(-497, 12, 0), 60, 14, 240);
                yield return snap("971-mountain-foot", 3f);
                Cam(new Vector3(-470, 12, 420), 150, 14, 200);
                yield return snap("972-over-the-pass", 3f);
                Cam(new Vector3(1600, 12, 1340), 230, 14, 300);
                yield return snap("973-north-east-corner", 3f);
                Far(farWas, fogA, fogB);

                yield return Drive("i10-to-north", N(T.I10E2, 1420, Town.I10BayZ), new[] { T.I10E2, T.I10E3, R[0], T.BeltOut1 }, N(T.BeltOut1, Town.BeltNB, 330), 240);
                yield return Drive("i10-to-south", N(T.I10E2, 1420, Town.I10BayZ), new[] { T.I10E2, T.I10E3, R[0], R[1], T.BeltIn2 }, N(T.BeltIn2, 1400, -600), 240);
                yield return Drive("north-to-i10", N(T.BeltOut1, Town.BeltNB, -500), new[] { T.BeltOut1, R[2], T.I10W1, T.I10W2 }, N(T.I10W2, 1400, Town.I10BayZ), 240);
                yield return Drive("south-to-i10", N(T.BeltIn2, Town.BeltSB, 300), new[] { T.BeltIn2, R[3], R[2], T.I10W1, T.I10W2 }, N(T.I10W2, 1400, Town.I10BayZ), 240);
                yield return Drive("i25-to-north", N(T.I25N, 1420, Town.I25EastZ - Town.DiagOff), new[] { T.I25N, R[4], T.BeltOut1 }, N(T.BeltOut1, 1700, Town.BeltNorthZ), 240);
                yield return Drive("i25-to-south", N(T.I25N, 1420, Town.I25EastZ - Town.DiagOff), new[] { T.I25N, R[4], R[5], T.BeltIn2 }, N(T.BeltIn2, Town.BeltSB, -360), 240);
                yield return Drive("north-to-i25", N(T.BeltOut1, Town.BeltNB, 0), new[] { T.BeltOut1, R[6], T.I25S }, N(T.I25S, 1400, Town.I25EastZ + Town.DiagOff), 240);
                yield return Drive("south-to-i25", N(T.BeltIn2, Town.BeltSB, 900), new[] { T.BeltIn2, R[7], R[6], T.I25S }, N(T.I25S, 1400, Town.I25EastZ + Town.DiagOff), 240);
                yield return Drive("exit-75-off-west", N(T.BeltIn2, 1000, -600), new[] { T.BeltIn2, R[8] }, R[8].Len, 200);
                yield return Drive("exit-75-on-west", 2, new[] { R[9], T.BeltIn2 }, N(T.BeltIn2, -300, Town.BeltSouthZ), 200);
                yield return Drive("exit-75-off-east", N(T.BeltOut1, -400, -200), new[] { T.BeltOut1, R[10] }, R[10].Len, 200);
                yield return Drive("exit-75-on-east", 2, new[] { R[11], T.BeltOut1 }, N(T.BeltOut1, 1100, -600), 200);
            }
            else
            {
                yield return Drive("inner-loop", 4, new[] { T.BeltIn1, T.BeltIn2 }, T.BeltIn2.Len, 900);
                yield return Drive("outer-loop", 4, new[] { T.BeltOut1, T.BeltOut2 }, T.BeltOut2.Len, 900);

                // GPS: from I-10 heading east at Silver Bay to Palm Freeway, and from Palm Shores to the I-25 stack.
                foreach (var (name, at, yaw, to, label) in new[] {
                    ("986-gps-to-palm", T.I10E2.At(N(T.I10E2, 1500, Town.I10BayZ)), 90f, new Vector3(Town.FreewayX, 0, -430), "Palm Freeway"),
                    ("987-gps-to-eastgate", new Vector3(Town.FreewayX - 4, 0, -405), 180f, new Vector3(Town.EastgateX, 0, 300), "Eastgate") })
                {
                    if (!InCar) { You.ResetAll(); EnterCar(); }
                    MyCar.Stop();
                    MyCar.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
                    Rig.Bounds = Town.CamBounds;
                    Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    SetWaypoint(to, label);
                    yield return snap(name, 3f);
                    var hits = new List<Town.WayHit>(); int onBelt = 0;
                    var names = new HashSet<string>();
                    foreach (var p in routeRaw) foreach (var h in T.WaysAt(p.x, p.z, 0, hits)) { names.Add(h.W.Name); if (h.W.Name.StartsWith("I-410")) onBelt++; }
                    Note(name + ": route corners " + routeRaw.Count + ", on I-410 " + onBelt + ", ways: " + string.Join(", ", names));
                    OpenMap();
                    yield return snap(name + "-map", 2.5f);
                    Hud.CloseModal();
                }
                Dash.ShotGas = -1;
                ExitCar();
                Save.minute = 21 * 60 + 30;
                Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
                Far(1600, 700, 1500);
                Cam(new Vector3(1790, 12, -140), 235, 18, 230);
                yield return snap("989-night-stack", 4f);
                Far(farWas, fogA, fogB);
            }
            Rig.MaxDistanceOverride = 0;

            IEnumerator Drive(string name, float from, Way[] ways, float to, float limit)
            {
                if (!InCar) { You.ResetAll(); EnterCar(); }
                Hud.CloseModal();
                var a = ways[0].At(from); var d0 = ways[0].Dir(from);
                MyCar.Fuel = 100;
                MyCar.Stop();
                MyCar.transform.SetPositionAndRotation(a + Vector3.up * 0.05f, Quaternion.LookRotation(d0));
                Rig.Bounds = Town.CamBounds;
                Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                int bumps = 0; float worst = 0, lowGap = 0, clock = 0, nextShot = 0; int shot = 0;
                void Bump(float v) { bumps++; Note("  bump " + v.ToString("0.0") + " at " + MyCar.transform.position); }
                MyCar.Bumped += Bump;
                Note(name);
                bool stuckOut = false;
                for (int i = 0; i < ways.Length && !stuckOut; i++)
                {
                    var w = ways[i]; bool last = i == ways.Length - 1;
                    float still = 0;
                    Note("  on " + w.Name + " #" + w.Id + " at " + MyCar.transform.position + " after " + clock.ToString("0") + " s");
                    while (true)
                    {
                        var p = MyCar.transform.position; float s = w.Near(p.x, p.z);
                        if (last ? s >= to - 6 : s >= w.Len - 9 || (i + 1 < ways.Length && s > 3 && Joined(ways[i + 1], p, w.Dir(s)))) break;
                        var aim = w.At(Mathf.Min(s + 9 + Mathf.Abs(MyCar.Speed) * 0.45f, w.Len));
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                        float top = Mathf.Abs(Dash.ShotSteer) > 0.6f ? 9 : last && to - s < 40 ? 7 : 24;
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0;
                        var on = w.At(s); float off = new Vector2(on.x - p.x, on.z - p.z).magnitude;
                        if (off > worst) worst = off;
                        lowGap = Mathf.Max(lowGap, Mathf.Abs(on.y - p.y));
                        still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                        if (still > 8 || clock > limit) { Note("  STUCK on " + w.Name + " at " + p + " s " + s.ToString("0")); stuckOut = true; break; }
                        if (clock > nextShot && shot < 4)
                        {
                            nextShot = clock + (loop ? 60 : 9); shot++;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, (loop ? "988-" : "975-") + name + "-" + shot + ".png"));
                        }
                        yield return null;
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0;
                float w8 = 0;
                while (Mathf.Abs(MyCar.Speed) > 0.3f && w8 < 6) { w8 += Time.deltaTime; yield return null; }
                MyCar.Stop();
                MyCar.Bumped -= Bump;
                Note("  done " + !stuckOut + " in " + clock.ToString("0") + " s, bumps " + bumps + ", furthest from the middle " + worst.ToString("0.0") + ", height gap " + lowGap.ToString("0.0") + ", at " + MyCar.transform.position);
            }
            bool Joined(Way n, Vector3 p, Vector3 dir)
            {
                float s = n.Near(p.x, p.z); var q = n.At(s);
                return s > 3 && s < 60 && Mathf.Abs(q.y - p.y) < 0.6f && new Vector2(q.x - p.x, q.z - p.z).magnitude < 9 && Vector3.Dot(n.Dir(s), dir) > 0.9f;
            }
        }
    }
}
