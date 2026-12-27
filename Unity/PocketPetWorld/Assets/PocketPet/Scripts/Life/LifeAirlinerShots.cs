using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "airliner" (shots 1435-1469): the 737 on Eastgate's runway from all round, its cockpit, a takeoff, the
    /// wheels coming up, and landings at Eastgate and Maple International, by day and by night.
    public partial class Life
    {
        IEnumerator AirlinerShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "airliner-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick(); for (int i = 0; i < 5; i++) yield return null; SockTick();
            You.Place(fieldPark + new Vector3(-6, 0, -6), 0); FlyDial(); yield return snap("1435-dial", 1.5f); Hud.Dial?.Close();
            Vector2 hand = Vector2.zero; flyStick = () => hand; FlyLiner(); Note($"in plane {InPlane}, big {PlaneBig}, at {flyer?.Pos}, lifts off at {flyer?.LiftSpeed * FlightModel.ToKnots:0} knots, block {LinerBlock() ?? "none"}"); if (!InPlane || !PlaneBig) { flyStick = null; Note("FAIL: not in the airliner"); yield break; }
            { int n = 0, t = 0; foreach (var m in fieldPlane.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null) { n++; for (int i = 0; i < m.sharedMesh.subMeshCount; i++) t += (int)m.sharedMesh.GetIndexCount(i) / 3; } Note($"the plane: {n} shapes, {t} triangles"); }

            // Looks at it from a spot of its own.
            IEnumerator Watch(string name, Vector3 eye, Vector3 at, float fov = 55)
            {
                var ui = flyUi.gameObject.activeSelf; flyUi.gameObject.SetActive(false); float scale = Time.timeScale; if (!flyer.OnGround) Time.timeScale = 0.01f; flyWatch = () => { var c = Rig.Cam.transform; c.position = fieldPlane.TransformPoint(eye); c.LookAt(fieldPlane.TransformPoint(at)); Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.2f; };
                for (int i = 0; i < 3; i++) yield return null; yield return snap(name, flyer.OnGround ? 0.6f : 0); flyWatch = null; Time.timeScale = scale; flyUi.gameObject.SetActive(ui);
            }
            yield return snap("1436-ready", 2);
            yield return Watch("1437-front", new Vector3(15, 2.2f, 34), new Vector3(0, 3.6f, 8)); yield return Watch("1438-side", new Vector3(-46, 5, 1), new Vector3(0, 4.5f, 0), 48); yield return Watch("1439-tail", new Vector3(-20, 8, -34), new Vector3(0, 5, -8)); yield return Watch("1440-nose", new Vector3(-6, 3.2f, 23.5f), new Vector3(0, 3.6f, 16.5f)); yield return Watch("1441-engine", new Vector3(9.5f, 1.8f, 11.5f), new Vector3(4.8f, 1.7f, 4)); yield return Watch("1442-wheels", new Vector3(-7, 1.2f, -8), new Vector3(0, 1.6f, 0)); yield return Watch("1443-above", new Vector3(16, 30, 18), new Vector3(0, 2, 0));
            FlyView1(true); yield return snap("1444-cockpit", 1); FlyLookAt(32, 18); yield return snap("1445-cockpit-right", 0.3f); FlyLookAt(-60, 4); yield return snap("1446-cockpit-left", 0.3f); FlyLookAt(8, -42); yield return snap("1447-cockpit-overhead", 0.3f); FlyLookAt(0, 0); FlyView1(false); flyLooked = 0;

            void Hold(float yaw, float high) { float turn = Mathf.DeltaAngle(flyer.Yaw, yaw); hand.x = Mathf.Clamp(turn / 25, -1, 1); hand.y = Mathf.Clamp((high - flyer.Pos.y) / 60, -0.6f, 0.6f); }
            IEnumerator Ready() { float until = Time.realtimeSinceStartup + 60; var stay = flyer.Pos; while (InPlane && (!flyAir.Ready || until - Time.realtimeSinceStartup > 58) && Time.realtimeSinceStartup < until) { flyer.Pos = stay; yield return null; } }
            yield return Ready();
            {
                float z0 = flyer.Pos.z, c = 0, off = -1; bool roll = false; flyer.FlapSetting = 1; flyer.Lever = 1;
                while (InPlane && !flyCrashed && c < 90 && (flyer.OnGround || flyer.Pos.y < 140)) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.x = 0; hand.y = flyer.OnGround ? (flyer.V > flyer.LiftSpeed ? 0.8f : 0) : 0.6f; if (off < 0 && !flyer.OnGround) { off = flyer.Pos.z - z0; Note($"off the ground after {off:0} m, {flyer.V * FlightModel.ToKnots:0} knots, {c:0} s"); yield return snap("1449-lifting-off", 0); } if (!roll && flyer.V > 40) { roll = true; yield return snap("1448-rolling", 0); } yield return null; }
                Note($"climbing: {flyer?.Pos}, {flyer?.V * FlightModel.ToKnots:0} knots, crashed {flyCrashed} {flyWhy}"); if (InPlane && !flyCrashed) { flyer.FlapSetting = 0; flyer.Lever = 0.45f; float w = 0; while (InPlane && !flyCrashed && w < 1.7f) { w += Mathf.Min(Time.deltaTime, 0.12f); Hold(0, 200); yield return null; } yield return Watch("1450-wheels-up", new Vector3(-26, -4, 26), new Vector3(0, 3, 0)); }
                float k = 0; while (InPlane && !flyCrashed && k < 7) { k += Mathf.Min(Time.deltaTime, 0.12f); hand = new Vector2(-1, flyer.Pos.y < 200 ? 0.3f : 0); yield return null; } if (InPlane && !flyCrashed) { yield return snap("1451-turning", 0); FlyView1(true); yield return snap("1452-turning-cockpit", 0); FlyLookAt(-110, 14); yield return snap("1453-over-the-wing", 0); FlyLookAt(0, 0); flyLooked = 0; FlyView1(false); Note($"turning at {flyer.Bank:0} deg, {flyer.V * FlightModel.ToKnots:0} knots, legs {flySky.Legs}"); }
            }

            // Down the approach lights and stopped before the end.
            IEnumerator Land(Strip s, int end, string name, float from)
            {
                if (!InPlane || flyCrashed) { Note($"FAIL {name}: not flying"); yield break; }
                var d = s.Way(end); var aim = s.Aim(end); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad); float clear = 0; for (float back = 40; back <= from; back += 10) { float top = 0; for (int e = -1; e <= 1; e++) { var q = aim - d * back + over * (e * 18); q.y = 400; top = Mathf.Max(top, FlyFloor(q)); } if (s.A.y + back * glide < top + 7 && back > 130) break; clear = back - 10; }
                var at = aim - d * clear + Vector3.up * clear * glide; flyer.Pos = at; flyer.Yaw = s.Yaw(end); flyer.V = 66; flyer.Lever = flyer.Power = 0.35f; flyer.Gamma = -s.Glide[end]; flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyer.FlapSetting = 3; flyer.FlapDeg = 30; flyAloft = 30; flyCamYaw = flyer.Yaw; flyWorst = 0; flyBounces = 0; flyAir.Follow(at, flyer.Velocity); yield return Ready();
                Note($"{name}: from {clear:0} m out at {s.Glide[end]:0.0} deg, runway {s.Long:0} m, stall {flyer.StallSpeed * FlightModel.ToKnots:0} knots"); float clock = 0; bool mid = false, near = false, down = false; Vector3 touch = default;
                while (InPlane && !flyCrashed && clock < 110)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.12f); clock += dt; var r = aim - flyer.Pos; float away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), high = s.A.y + Mathf.Max(0, away) * glide - flyer.Pos.y;
                    hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, s.Yaw(end) + Mathf.Clamp(-side * 0.8f - Vector3.Dot(flyer.Drift, over) * 0.9f, -12, 12)) / 25, -1, 1);
                    if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; if (flyer.V < 0.1f) break; } else if (flyer.Pos.y - s.A.y < 9 && away < 160) { flyer.Lever = 0; hand.y = 0.6f; } else { flyer.Lever = Mathf.Clamp(0.33f + (flyer.StallSpeed * 1.18f - flyer.V) * 0.05f + high * 0.01f, 0, 1); hand.y = Mathf.Clamp((-s.Glide[end] + high * 0.35f) / 15, -0.95f, 0.4f); }
                    if (!mid && away < clear * 0.55f) { mid = true; yield return snap(name + "-approach", 0); } if (!near && away < 220) { near = true; yield return Watch(name + "-short-final", new Vector3(-30, 2, 34), new Vector3(0, 3, 0)); }
                    if (!down && flyer != null && flyer.OnGround) { down = true; touch = flyer.Pos; Note($"  down at {flyer.Pos}, {-away:0} m past the mark, {side:0.0} m off the middle, {flyer.V * FlightModel.ToKnots:0} knots, sinking {flyer.TouchSink:0.0}, nose {flyer.TouchPitch:0.0}"); yield return snap(name + "-down", 0); if (flyer != null && flyer.V > 40) yield return Watch(name + "-spoilers", new Vector3(-22, 12, -24), new Vector3(0, 2, 2)); }
                    yield return null;
                }
                if (flyer == null) { Note($"FAIL {name}: no plane"); yield break; } var end2 = flyer.Pos - s.A; float along = end == 0 ? Vector3.Dot(end2, d) : s.Long - Vector3.Dot(end2, -d); Note($"{(flyCrashed || !down || along > s.Long ? "FAIL" : "PASS")} {name}: {(flyCrashed ? "CRASHED " + flyWhy : "stopped")} {(flyer.Pos - touch).magnitude:0} m after touching, {along:0} of {s.Long:0} m used, {clock:0} s, on {StripAt(flyer.Pos, 4)?.Name ?? "nothing"}"); yield return snap(name + "-stopped", 0);
            }
            yield return Land(Strips()[0], 0, "1455-eastgate", 1500); yield return Land(Strips()[1], 0, "1458-maple", 1500);
            Save.minute = 21 * 60 + 40; for (int i = 0; i < 6; i++) yield return null; yield return Land(Strips()[1], 1, "1461-maple-night", 1500);
            if (InPlane && !flyCrashed) { FlyView1(true); yield return snap("1464-cockpit-night", 0.5f); FlyView1(false); LeavePlane(); yield return snap("1465-out", 2); Note($"left standing {twinLeft != null}"); You.Place(You.transform.position + new Vector3(0, 0, -130), 0); PlaneHomeTick(); Note($"walked off: gone {twinLeft == null}, own plane back {fieldPlane != null && fieldPlane.gameObject.activeSelf && !fieldPlane.GetComponent<Skylark>().Big}"); }
            float x = Time.realtimeSinceStartup; while (InPlane && flyCrashed && Time.realtimeSinceStartup - x < 60) yield return null; if (InPlane) LeavePlane(); flyStick = null; Note("done");
        }
    }
}
