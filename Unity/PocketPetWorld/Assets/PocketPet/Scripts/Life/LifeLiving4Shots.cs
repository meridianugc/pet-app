using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "living4" (pictures 1690-1717): the road crew and the cars going round it, moving day, a fender bender
    /// to its end, the mail carriers and beat cops on their rounds, and the friends in the other cities.
    /// Report: living4-report.txt.
    public partial class Life
    {
        IEnumerator Living4Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "living4-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 20f; float hold = 12 * 60 + 30; var crowd = Traffic.Crowd;
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) { if (hold >= 0) Save.minute = hold; Save.wanted = 0; yield return null; } }
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; yield return Play(seconds); Rig.Cam.enabled = true; yield return null; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Hold(Vector3 eye, Vector3 to, float fov = 50) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye)); }
            IEnumerator Stand(Vector3 at, float yaw)
            {
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 4; Rig.Snap();
                yield return Fast(0.6f); Rig.Yaw = yaw; Rig.Snap(); yield return Play(0.2f);
            }
            IEnumerator Side(Vector3 a, Vector3 b, string name, float back = 3.2f, float up = 1.5f) { var mid = (a + b) / 2; var d = Flat(b - a); var side = d.magnitude > 0.2f ? new Vector3(d.z, 0, -d.x).normalized : Vector3.right; if (!Town.Walkable(mid + side * back)) side = -side; Hold(mid + side * back + Vector3.up * up, mid + Vector3.up * 0.95f); yield return Still(name); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Weather.Force = 0; Save.money = 50000; Save.wanted = 0; Save.heat = 0; Save.kingpinMode = false; Save.glimFollowers = 0; Save.day = 8; while (!Careers.IsWorkday(Save.day)) Save.day++;
            var main = new Vector3(-22, 0, -57); yield return Stand(main, 90);
            Rig.Cam.enabled = false; for (int wait = 0; !crowd.MovedIn && wait < 6000; wait++) yield return Play(0.05f); Rig.Cam.enabled = true; yield return Fast(20);

            Save.wanted = 0; Hud.CloseModal(); void Look(Vector3 at, Vector3 dir, float back, float up, float side) { var r = new Vector3(dir.z, 0, -dir.x); Hold(at - dir * back + r * side + Vector3.up * up, at + dir * 4 + Vector3.up * 0.6f); }

            // ---- The road crew, and the cars going round it.
            hold = 11 * 60; WorksNear = 45; roadCrew.Found = false; roadCrew.Day = -1; for (int i = 0; i < 40 && roadCrew.Root == null; i++) { yield return Play(0.5f); if (roadCrew.Found && Flat(roadCrew.At - You.transform.position).magnitude > 160) break; }
            Check("a road crew sets up", roadCrew.Root != null, roadCrew.Found ? roadCrew.At.ToString("0") : "no spot");
            if (roadCrew.Root != null)
            {
                var w = roadCrew; yield return Stand(w.In(3.4f, 0, -14), Quaternion.LookRotation(w.Dir).eulerAngles.y); yield return Fast(4); Look(w.At, w.Dir, 9, 2.6f, 3.4f); yield return Still("1690-road-crew"); Hold(w.In(-1.6f, 1.6f, 1.6f), w.In(0.15f, 1.0f, 3.9f)); yield return Still("1691-jackhammer"); Hold(w.In(1.2f, 1.6f, -13f), w.In(2.0f, 1.3f, -9.6f), 40); yield return Still("1692-flagger");
                int through = 0, inside = 0; var was = new Dictionary<Car, float>(); bool shot = false; int[] turns = new int[2];
                Rig.Cam.enabled = false; var truck = w.Root.GetComponentInChildren<Car>();
                for (float t = 0; t < 240; t += Time.deltaTime)
                {
                    Save.minute = hold; Save.wanted = 0; turns[w.Block.Turn]++; yield return null;
                    foreach (var c in Car.All)
                    {
                        if (c == null || c == truck || c.Player || !c.isActiveAndEnabled) continue; var q = w.Root.transform.InverseTransformPoint(c.transform.position); if (Mathf.Abs(q.y) > 2) continue;
                        if (q.z > 1 && q.z < w.Long - 1 && Mathf.Abs(q.x) < 2) inside++; if (q.z > -30 && q.z < w.Long + 30 && Mathf.Abs(q.x) < 6) { if (was.TryGetValue(c, out float z) && (z < 5) != (q.z < 5) && Mathf.Abs(z - q.z) < 5) through++; was[c] = q.z; if (!shot && c.transform.forward.x * w.Dir.x + c.transform.forward.z * w.Dir.z > 0.8f && q.z > 2 && q.z < 9 && q.x < -2) { shot = true; Rig.Cam.enabled = true; Look(w.At, w.Dir, 12, 4.5f, 3.4f); yield return Still("1693-round-the-cones"); Rig.Cam.enabled = false; } }
                    }
                }
                Rig.Cam.enabled = true; Check("cars get past", through > 0, Traffic.NearNow + " cars near, " + through + " went by, turns " + turns[0] + "/" + turns[1]); Check("nobody drives through the works", inside == 0, inside + " frames in the hole");
                yield return Stand(MyCar.DriverDoor, 0); if (!InCar) EnterCar(); MyCar.Stop(); var yaw = Quaternion.LookRotation(w.Dir); MyCar.transform.SetPositionAndRotation(w.In(-0.5f, 0, -14), yaw); MyCar.Launch(9); yield return Play(1.1f); int flew = cones.Count(c => c.Away); Check("cones fly when you hit them", flew > 0, flew + " cones"); Look(w.At, w.Dir, 10, 3, 4); yield return Still("1694-cones"); MyCar.Stop(); MyCar.transform.position = new Vector3(20, MyCar.transform.position.y, -62); ExitCar(); yield return Play(0.5f);
            }

            // ---- Moving day.
            yield return Stand(new Vector3(-20, 0, -7.6f), 90); while (Save.day % 3 != 1) Save.day++; movers.Found = false; movers.Day = -1; WorksNear = 40; worksClock = 0; for (int i = 0; i < 40 && movers.Root == null; i++) { yield return Play(0.5f); if (i % 5 == 4) Rig.Yaw += 100; }
            Check("a family moves in", movers.Root != null, movers.Found ? movers.House.Name + " " + movers.At.ToString("0") : "no spot");
            if (movers.Root != null) { var w = movers; yield return Stand(w.In(5, 0, -5), Quaternion.LookRotation(w.Dir).eulerAngles.y); yield return Fast(7); Look(w.At, w.Dir, 6, 2.2f, 4.5f); yield return Still("1695-moving-day"); int had = w.Boxes; yield return Fast(60); Check("the boxes go in", w.Boxes > had, w.Boxes + " boxes"); Hold(w.House.Walk - w.House.Into * 5 + Vector3.up * 1.7f, w.House.Door + Vector3.up); yield return Still("1696-their-things"); }

            // ---- A fender bender.
            hold = 12.5f * 60; row = null; bool got = false;
            for (int go = 0; go < 6 && !got; go++) { yield return Stand(main + Vector3.right * (go * 26), 90); NextBump = true; for (int i = 0; i < 40 && (row == null || !row.C.Hit); i++) yield return Fast(1); got = row != null && row.C.Hit; }
            Check("two cars meet", got, Traffic.NearNow + " cars near"); NextBump = false;
            if (got)
            {
                var r = row; var f = r.C.Front; for (int i = 0; i < 80 && row == r && r.Stage < 3; i++) yield return Play(0.2f); Check("both get out and face each other", r.Stage == 3 && Flat(r.Who[0].A.transform.position - r.Who[1].A.transform.position).magnitude < 2.2f, "stage " + r.Stage); yield return Play(4);
                if (row == r) { var m = (r.Who[0].A.transform.position + r.Who[1].A.transform.position) / 2; Hold(m + f.transform.right * 3.4f + Vector3.up * 1.6f, m + Vector3.up * 0.9f); yield return Still("1697-fender-bender"); Hold(m + f.transform.right * 7 - f.transform.forward * 5 + Vector3.up * 3, m); yield return Still("1698-fender-bender-wide"); }
                for (int i = 0; i < 90 && row == r; i++) yield return Fast(1); Check("they settle it and drive off", row == null && !f.InTheWay); yield return Fast(6); Check("and the front car is moving", Mathf.Abs(f.Speed) > 0.5f || f.transform.position.magnitude > 0, f.Speed.ToString("0.0") + " m/s");
            }

            // ---- The mail, and the beat.
            foreach (var l in Locals.All.Where(l => l.On != Local.Duty.None))
            {
                while (!l.Working(Save.day)) Save.day++; hold = l.Starts + 60; Save.minute = hold; var stop = l.Plan(Save.day, hold, false); yield return Stand(stop.Walk - stop.Into * 3, Quaternion.LookRotation(stop.Into).eulerAngles.y);
                for (int i = 0; i < 40 && l.Walk.Body == null; i++) yield return Play(0.5f); bool there = l.Walk.Body != null; Check(l.On + " is out: " + l.Name, there, l.Rounds.Count + " stops, " + l.Walk.Now); if (!there) continue;
                var a = l.Walk.Body.A; var at = a.transform; Hold(at.position + at.forward * 2.4f + at.right * 0.9f + Vector3.up * 1.6f, at.position + Vector3.up * 1.05f); yield return Still("170" + (int)l.On + "-" + l.On.ToString().ToLowerInvariant() + "-" + l.Index);
                var from = l.Walk.P; for (int i = 0; i < 8; i++) { hold += l.Each * 1.01f; yield return Fast(6); } Check("  and keeps going", l.Walk != null && Flat(l.Walk.P - from).magnitude > 4, Flat(l.Walk.P - from).magnitude.ToString("0") + " m in 48 s");
                if (l.On == Local.Duty.OnTheTake && l.Walk.Body != null) { Save.heat = 60; l.Memo.met = false; SaidHi(l.Walk.Body.A); yield return Play(0.6f); yield return snap("1708-on-the-take", 0.4f); Check("  has a price", Hud.Busy); Hud.CloseMenu(); Hud.CloseModal(); Save.heat = 0; yield return Play(0.5f); }
            }

            // ---- Friends in the other cities.
            hold = 13 * 60; Check("thirty people to know", townies.Count == 30, townies.Count + ""); for (int i = 0; i < 40 && !cornersFound; i++) yield return Play(0.3f);
            Note("  bodies made while in Maple: " + townies.Count(t => t.Made)); int shown = 0;
            for (int c = People.FirstCorner; c < People.Spots.Length; c++)
            {
                var s = People.Spots[c]; if (s.at == Vector3.zero) { Check("a corner in " + s.place, false); continue; }
                var who = townies.Where(t => t.P.Spots[1] == c && t.Index >= 9).ToList(); if (who.Count == 0) continue; var face = Quaternion.Euler(0, s.yaw, 0) * Vector3.forward;
                yield return Stand(s.at + face * 3, s.yaw + 180); scheduleClock = 0; for (int i = 0; i < 12 && !who.All(t => t.Out); i++) { Rig.Yaw = s.yaw; yield return Play(0.5f); }
                Check(string.Join(" and ", who.Select(t => t.P.Name)) + " in " + s.place, who.All(t => t.Out), s.at.ToString("0")); if (who.All(t => t.Out) && shown < 6) { Hold(s.at + face * 3 + Vector3.up * 1.6f, s.at + Vector3.up); yield return Still("171" + shown++ + "-" + who[0].P.Id); }
            }
            yield return Stand(main, 90); foreach (var t in townies.Take(14)) t.B.met = true; OpenPeopleApp(); yield return Play(1); yield return snap("1716-people-1", 1.2f); personPage = 1; OpenPeopleApp(); yield return Play(1); yield return snap("1717-people-2", 1.2f); Hud.CloseModal(); yield return Play(2); Note("  bodies kept back in Maple: " + townies.Count(t => t.Made));

            Time.captureDeltaTime = 0; Weather.Force = -1; Application.logMessageReceived -= hook;
            Check("no errors", errors.Count == 0, errors.Count + " errors"); foreach (var e in errors) Note(e);
            Note(bad == 0 ? "ALL GOOD" : bad + " to look at");
        }
    }
}
