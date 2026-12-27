using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "living3" (pictures 1680-1699): photo mode in the middle of a drive, a story going around town and
    /// changing on the way, neighbors who greet you or don't, a fan, and somebody's brother.
    /// Report: living3-report.txt.
    public partial class Life
    {
        IEnumerator Living3Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "living3-report.txt"), log.ToString()); }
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

            // ---- Photo mode on foot, then in the middle of a drive.
            StartPhoto(); Check("photo mode opens and the world stops", PhotoUp && Time.timeScale == 0); if (PhotoUp)
            {
                yield return snap("1680-photo-mode", 0.4f); var was = photoAt; photoFly = new Vector2(0.6f, 1); photoRise = 0.4f; for (int i = 0; i < 25; i++) yield return null; photoFly = Vector3.zero; photoRise = 0;
                Check("the camera flies", (photoAt - was).magnitude > 0.5f, (photoAt - was).magnitude.ToString("0.0") + " m"); photoFov = 24; photoTilt = 8; ApplyFilter(Mathf.Min(2, Filters.Length - 1)); yield return null; yield return snap("1681-photo-zoom-filter", 0.4f);
                LastPhoto = null; yield return TakePhoto(); bool got = LastPhoto != null && File.Exists(LastPhoto); Check("a picture is taken", got, got ? new FileInfo(LastPhoto).Length / 1024 + " KB" : "no file"); if (got) File.Copy(LastPhoto, Path.Combine(folder, "1682-the-photo.jpg"), true);
                ApplyFilter(0); EndPhoto(); yield return Play(0.5f); Check("and the world goes on", !PhotoUp && Time.timeScale == 1 && !Frozen);
            }
            yield return Stand(MyCar.DriverDoor, 0); if (!InCar) EnterCar(); yield return Play(0.5f); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(20, MyCar.transform.position.y, -62), Quaternion.Euler(0, 90, 0)); MyCar.Launch(14); yield return Play(0.6f);
            { var at = MyCar.transform.position; StartPhoto(); for (int i = 0; i < 20; i++) yield return null; Check("it stops a moving car", PhotoUp && (MyCar.transform.position - at).magnitude < 0.05f); if (PhotoUp) { yield return snap("1683-photo-driving", 0.4f); EndPhoto(); } yield return Play(0.6f); Check("the car rolls on after", (MyCar.transform.position - at).magnitude > 1, (MyCar.transform.position - at).magnitude.ToString("0.0") + " m"); }
            MyCar.Stop(); ExitCar(); yield return Play(1); yield return Stand(main, 90); yield return Fast(10);

            // ---- A story goes around.
            foreach (var l in Locals.All) { l.Memo.heard = -1; l.Memo.heardDay = -99; l.Memo.garble = 0; l.Memo.told = false; l.Memo.like = 0; }
            Save.grudges.Clear(); var victim = Locals.All[0]; victim.Memo.lastDeed = (int)Deed.Hit; victim.Memo.deedDay = Save.day; victim.Memo.like = -70; Seen(victim, null, Deed.Hit, 1);
            Check("hurting a neighbor makes a grudge", Save.grudges.Count == 1, Save.grudges.Count > 0 ? "due day " + Save.grudges[0].due + ", today " + Save.day : "");
            for (int d = 0; d < 4; d++) { Save.day++; GossipNewDay(); Note("  morning " + (d + 1) + ": " + Locals.All.Count(l => l.Memo.heard >= 0) + " have heard, " + string.Join(" / ", Enumerable.Range(0, 5).Select(g => Locals.All.Count(l => l.Memo.heard >= 0 && l.Memo.garble == g)))); }
            int knew = Locals.All.Count(l => l.Memo.heard >= 0); Check("the story gets around", knew >= 10, knew + " of " + Locals.All.Count);
            for (int g = 0; g < 4; g++) { var l = Locals.All.FirstOrDefault(x => x.Memo.heard >= 0 && x.Memo.garble == g); if (l != null) Note("  told " + g + " times: \"" + Rumor(l) + "\""); }
            while (!Careers.IsWorkday(Save.day)) Save.day++;

            // ---- Neighbors on the street.
            Save.minute = 17 * 60 + 5;      // on the way home from work
            foreach (bool friend in new[] { true, false })
            {
                yield return Stand(main, 90); foreach (var l in Locals.All) { l.Memo.like = friend ? 70 : -80; l.Memo.met = true; } greeted.Clear(); StreetCrowd.Passer p = null;
                // Somebody coming out of their own front door on the way to work.
                var early = Locals.All.Where(l => l.Home.Step != null && l.On == Local.Duty.None && l.Working(Save.day)).OrderBy(l => Flat(l.Home.Door - main).sqrMagnitude).ToList();
                for (int n = friend ? 0 : 1; n < 18 && n < early.Count && p == null; n += 2)
                {
                    var l = early[n]; hold = l.Starts - 14; yield return Stand(l.Home.Step.Value - l.Home.Into * 6, Quaternion.LookRotation(l.Home.Into).eulerAngles.y); yield return Fast(1.5f); if (!l.AtHome) continue;
                    hold = -1; Save.minute = l.Starts - 0.05f; for (int i = 0; i < 50 && p == null; i++) { yield return Fast(0.5f); if (l.Walk != null && crowd.BodyOf(l.Walk) != null && l.Walk.In == null && crowd.Free(l.Walk) && l.Walk.Now == StreetCrowd.Doing.Walk && l.Walk.At >= 1 && !l.Walk.OnRoad) p = l.Walk; }
                }
                if (p == null) { Check(friend ? "a friend to meet" : "an enemy to meet", false, crowd.Out.Count() + " out, " + crowd.Out.Count(q => q.Who != null) + " neighbors: " + string.Join(", ", crowd.Out.Where(q => q.Who != null).Take(8).Select(q => q.Now + (q.In != null ? " in" : "") + (q.OnRoad ? " road" : "") + (crowd.Free(q) ? "" : " busy")))); continue; }
                greeted.Clear(); var body = crowd.BodyOf(p); You.Place(p.P + body.forward * 3.5f, body.eulerAngles.y + 180); for (int i = 0; i < 30 && greeted.Count == 0; i++) yield return Play(0.1f);
                Check(friend ? "a neighbor who likes you says hello" : "a neighbor who can't stand you gets away", greeted.Count > 0 && (friend || p.Rush > 0 || p.EyeFor > 0), p.Now + ", rush " + p.Rush); yield return Play(0.6f); yield return Side(p.P, You.transform.position, friend ? "1684-hello" : "1685-cold-shoulder", 3.4f);
            }
            foreach (var l in Locals.All) l.Memo.like = 0; Save.minute = 12 * 60 + 30; hold = Save.minute;

            // ---- A fan.
            yield return Stand(main, 90); yield return Fast(10); drama?.End(); Save.grudges.Clear(); Save.glimOn = true; Save.glimFollowers = 50000;
            for (int i = 0; i < 150 && (drama == null || drama.Kind != StreetCrowd.Drama.Fan); i++) { fameAt = 0; if (drama != null) drama.End(); yield return Fast(1); if (i % 25 == 24) You.Place(main + Vector3.right * (i % 50 == 24 ? 45 : 0), 90); }
            Check("a fan comes up to you", drama != null && drama.Kind == StreetCrowd.Drama.Fan);
            if (drama != null) { var m = drama; int had = Save.glimFollowers; for (int i = 0; i < 260 && !m.Over && m.Step == 0; i++) yield return Play(0.1f); Check("and reaches you", m.Step >= 1); yield return Play(2.4f); if (!m.Over && m.A != null) yield return Side(m.A.P, You.transform.position, "1686-fan-photo", 2.6f); yield return Play(3); Check("gets the picture", m.Won && Save.glimFollowers > had, had + " to " + Save.glimFollowers); yield return Fast(5); Check("and goes on", m.Over); }
            Save.glimFollowers = 0;

            // ---- Somebody's brother.
            yield return Stand(main, 90); yield return Fast(8); drama?.End(); NextGrudge = new Grudge { who = victim.Id, due = Save.day, deed = (int)Deed.Hit };
            for (int i = 0; i < 150 && (drama == null || drama.Kind != StreetCrowd.Drama.Grudge); i++) { grudgeAt = 0; yield return Fast(1); if (i % 25 == 24) You.Place(main + Vector3.right * (i % 50 == 24 ? 45 : 0), 90); }
            Check("family comes looking", drama != null && drama.Kind == StreetCrowd.Drama.Grudge);
            if (drama != null) { var m = drama; for (int i = 0; i < 400 && !m.Over && m.Step == 0; i++) yield return Play(0.1f); Check("and finds you", m.Step >= 1, m.Last ?? ""); yield return Play(1.4f); if (!m.Over && m.A != null) yield return Side(m.A.P, You.transform.position, "1687-brother", 2.6f); yield return Play(2.6f); yield return Still("1688-brother-dial"); Check("you choose how it goes", Brawl != null || Hud.Busy); Hud.CloseModal(); Hud.CloseMenu(); yield return Play(1); m.End(); }

            Time.captureDeltaTime = 0; Weather.Force = -1; Application.logMessageReceived -= hook;
            Check("no errors", errors.Count == 0, errors.Count + " errors"); foreach (var e in errors) Note(e);
            Note(bad == 0 ? "ALL GOOD" : bad + " to look at");
        }
    }
}
