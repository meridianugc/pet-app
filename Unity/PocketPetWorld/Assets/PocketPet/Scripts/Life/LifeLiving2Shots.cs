using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "living2" (pictures 1640-1679): the people who are always out, up close; heads that turn for a car, a
    /// gun and Mochi; jumping clear of the car; running from the rain; and each small drama played to its end.
    /// Report: living2-report.txt.
    public partial class Life
    {
        IEnumerator Living2Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "living2-report.txt"), log.ToString()); }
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
            // A look at two people (or one and a thing) from the side.
            IEnumerator Side(Vector3 a, Vector3 b, string name, float back = 3.2f, float up = 1.5f) { var mid = (a + b) / 2; var d = Flat(b - a); var side = d.magnitude > 0.2f ? new Vector3(d.z, 0, -d.x).normalized : Vector3.right; if (!Town.Walkable(mid + side * back)) side = -side; Hold(mid + side * back + Vector3.up * up, mid + Vector3.up * 0.95f); yield return Still(name); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Weather.Force = 0; Save.money = 50000; Save.wanted = 0; Save.heat = 0; Save.day = 8; while (!Careers.IsWorkday(Save.day)) Save.day++;
            var main = new Vector3(-22, 0, -57); yield return Stand(main, 90);
            Rig.Cam.enabled = false; for (int wait = 0; !crowd.MovedIn && wait < 6000; wait++) yield return Play(0.05f); Rig.Cam.enabled = true; yield return Fast(20);

            // ---- The regulars.
            for (int i = 0; i < 60 && (folk == null || !folk.TrueForAll(f => f.Tried)); i++) yield return Play(0.3f);
            int k = 1640;
            foreach (var f in folk)
            {
                hold = Mathf.Clamp(11.5f, f.From + 0.5f, f.To - 0.5f) * 60; Check("there's room for: " + f.Title, f.Placed, f.At.ToString("0.0") + " facing " + f.Out.ToString("0.0")); if (!f.Placed) { k++; continue; }
                yield return Stand(f.At + f.Out * 2.6f, Quaternion.LookRotation(-f.Out).eulerAngles.y); for (int i = 0; i < 30 && (f.Root == null || !f.Root.activeSelf); i++) yield return Play(0.3f);
                Check("is out: " + f.Title, f.Root != null && f.Root.activeSelf && f.Who != null); if (f.Root == null) { k++; continue; }
                yield return Fast(6); var side = Vector3.Cross(Vector3.up, f.Out);
                { float big = 0; string what = ""; foreach (var r in f.Root.GetComponentsInChildren<MeshRenderer>()) { float m = r.bounds.size.magnitude; if (m > big) { big = m; what = r.name + " on " + r.transform.parent.name; } } Check("nothing giant on: " + f.Title, big < 4.5f, what + " " + big.ToString("0.0") + " m"); }
                Hold(f.At + f.Out * 2.7f + side * 1.1f + Vector3.up * 1.55f, f.At + Vector3.up * 0.95f); yield return Still(k++ + "-" + f.Id);
                Hold(f.At + f.Out * 1.35f - side * 0.7f + Vector3.up * 1.5f, f.At + Vector3.up * 1.1f, 46); yield return Still(k++ + "-" + f.Id + "-close");
                int cash = Save.money; var act = f.Acts[0]; You.Place(f.Tap.Stand, f.Tap.Face); You.Enqueue(f.Tap, act, true); yield return Fast(9); Check("you can: " + act.Name, act.Cost == 0 || Save.money == cash - act.Cost || f.Id == "chess", "$" + cash + " to $" + Save.money);
            }
            { var b = folk.Find(f => f.Id == "busker"); if (b.Root != null) { hold = 12.5f * 60; yield return Stand(b.At + b.Out * 4 + Vector3.Cross(Vector3.up, b.Out) * 3, 0); int most = 0; for (int i = 0; i < 30; i++) { yield return Fast(2); most = Mathf.Max(most, crowd.Within(b.At, 6).Count(p => p.Now == StreetCrowd.Doing.Stop)); } Check("people stop to listen", most > 0, most + " at once"); Check("the guitar plays", b.Sound != null && b.Sound.clip != null && b.Sound.isPlaying); } }

            // ---- What turns heads.
            hold = 12.5f * 60; yield return Stand(main, 90); yield return Fast(25);
            // In front of somebody walking your way, so it isn't up to chance who is about.
            var corner = main; { var toward = crowd.Within(main, 60).Find(p => p.Now == StreetCrowd.Doing.Walk && p.In == null && !p.OnRoad); if (toward != null) { main = toward.P + Quaternion.Euler(0, toward.Yaw, 0) * Vector3.forward * 7; yield return Stand(main, toward.Yaw + 180); } }
            gunOut = true; lastShotAt = Time.time; for (int i = 0; i < 12; i++) { gunOut = true; lastShotAt = Time.time; yield return Play(0.3f); }
            int looks = crowd.Within(main, 18).Count(p => p.EyeFor > 0), ran = crowd.Within(main, 40).Count(p => p.Rush > 0); Check("a gun in your hand turns heads", looks + ran > 0 || crowd.Within(main, 16).Count == 0, looks + " looking, " + ran + " hurrying off"); yield return Still("1655-gun-out"); gunOut = false; yield return Fast(20); main = corner;

            { StreetCrowd.Passer p = null; for (int i = 0; i < 40 && p == null; i++) { p = crowd.Find(q => crowd.Free(q) && q.Now == StreetCrowd.Doing.Walk && q.Sort == StreetCrowd.Sort.Shopper && Flat(q.P - main).magnitude < 60 && !q.OnRoad); if (p == null) yield return Fast(2); }
              if (p != null) { var body = crowd.BodyOf(p); Mochi.transform.position = p.P + body.forward * 1.6f; You.Place(p.P + body.forward * 3.4f, body.eulerAngles.y + 180); Check("somebody kneels to pet Mochi", crowd.Stops(p, StreetCrowd.Why.Pet, 6, Mochi.transform, 0.4f)); yield return Play(2.6f); yield return Side(p.P, Mochi.transform.position, "1656-petting-mochi", 2.4f, 1.1f); } else Check("somebody to pet Mochi", false); }

            // ---- Out of the way of the car.
            {
                int dodged = 0, hit = 0; var was = StreetCrowd.Dodged; StreetCrowd.Dodged = (a, c) => { dodged++; was?.Invoke(a, c); }; bool shot = false;
                yield return Stand(MyCar.DriverDoor, 0); if (!InCar) EnterCar(); yield return Play(0.5f);
                for (int n = 0; n < 6; n++)
                {
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(20, MyCar.transform.position.y, -62), Quaternion.Euler(0, 90, 0)); Rig.Snap(); yield return Fast(12);
                    var p = crowd.Find(q => crowd.Free(q) && q.Now == StreetCrowd.Doing.Walk && q.P.z > -69 && q.P.z < -55 && q.P.x > -40 && q.P.x < 100 && q.At < q.Way.Count); if (p == null) continue;
                    var body = crowd.BodyOf(p); var at = p.P - body.forward * 13; at.y = MyCar.transform.position.y; MyCar.transform.SetPositionAndRotation(at, Quaternion.LookRotation(body.forward)); MyCar.Launch(12); int before = dodged;
                    for (float t = 0; t < 1.6f; t += Time.deltaTime)
                    {
                        yield return null; if (body == null) break; var d = MyCar.transform.InverseTransformPoint(body.position); if (Mathf.Abs(d.x) < 0.85f && Mathf.Abs(d.z) < MyCar.Length / 2 - 0.1f && body.TryGetComponent<Avatar>(out var who) && !who.Limp && !who.Floored && Acting.Of(who) == null) hit++;
                        if (!shot && p.FleeFor > 0 && p.FleeFor < 0.65f) { shot = true; Hold(body.position + MyCar.transform.right * 5 + MyCar.transform.forward * 3 + Vector3.up * 2, body.position + Vector3.up * 0.7f); yield return Still("1657-jumping-clear"); }
                    }
                    if (dodged > before && n == 0) { yield return Play(0.4f); Rig.Mode = CameraRig.View.Chase; }
                }
                Check("people jump clear of your car", dodged > 0, dodged + " jumped"); Check("and the car doesn't go through them", hit < 6, hit + " frames touching"); StreetCrowd.Dodged = was; MyCar.Stop(); MyCar.transform.position = new Vector3(20, MyCar.transform.position.y, -62); ExitCar(); yield return Play(1);
            }

            // ---- Filmed.
            { yield return Stand(main, 90); yield return Fast(12); Save.glimOn = true; int had = Save.glimFollowers = 5000; filmedAt = -999; bool up = false; for (int i = 0; i < 40 && Save.glimFollowers == had; i++) { Wild("drift"); yield return Play(0.4f); if (!up && filming.Count > 0 && filmFor > 1.2f) { up = true; var f = filming[0]; yield return Side(f.P, You.transform.position, "1658-filming-you", 3); } } Check("people film you and it lands on Glimmer", up && Save.glimFollowers > had, had + " to " + Save.glimFollowers); }

            // ---- The sky opens.
            { hold = 17 * 60 + 20; yield return Stand(main, 90); yield return Fast(25); Weather.Force = 0.7f; int run = 0; for (int i = 0; i < 24; i++) { yield return Play(0.25f); run = Mathf.Max(run, crowd.Within(main, 100).Count(p => p.Rush > 0)); if (run > 0 && i == 12) yield return Still("1659-running-from-the-rain"); } Check("people run for a door when it pours", run > 0, run + " running"); Weather.Force = 0; yield return Fast(10); }

            // ---- Small dramas, each to its end.
            hold = 12.5f * 60;
            IEnumerator Begin(StreetCrowd.Drama kind) { yield return Stand(main, 90); drama?.End(); inPocket = null; yield return Fast(8); NextDrama = kind; for (int i = 0; i < 150 && (drama == null || drama.Kind != kind); i++) { yield return Fast(1); if (i % 25 == 24) You.Place(main + Vector3.right * (i % 50 == 24 ? 45 : 0), i % 50 == 24 ? 270 : 90); } NextDrama = null; Check("it happens: " + kind, drama != null && drama.Kind == kind); }

            yield return Begin(StreetCrowd.Drama.Snatch);
            if (drama != null)
            {
                var m = drama; float end = Time.time + 18; while (!m.Over && m.Step == 0 && Time.time < end) yield return Play(0.1f); Check("the thief gets the bag", m.Step == 1);
                if (m.Step == 1)
                {
                    yield return Play(0.7f); yield return Side(m.A.P, m.B.P, "1660-purse-snatcher", 4); var from = m.A.P; yield return Fast(3); Check("and runs", m.A != null && Flat(m.A.P - from).magnitude > 6, m.A == null ? "gone" : Flat(m.A.P - from).magnitude.ToString("0.0") + " m in 3 s");
                    if (!m.Over && m.A != null) { You.Place(m.A.P + Vector3.right * 0.9f, 270); yield return Play(0.4f); Check("you catch him", m.Step >= 2 && inPocket != null); if (m.A != null) yield return Side(m.A.P, You.transform.position, "1661-caught", 2.6f); int cash = Save.money; yield return Fast(3); if (m.B != null) { You.Place(m.B.P + Vector3.right * 1.2f, 270); yield return Play(0.8f); yield return Side(m.B.P, You.transform.position, "1662-purse-back", 2.6f); } Check("she thanks you", inPocket == null && Save.money > cash, "$" + (Save.money - cash)); }
                }
            }
            yield return Begin(StreetCrowd.Drama.Proposal);
            if (drama != null) { var m = drama; yield return Play(4.4f); if (!m.Over) yield return Side(m.A.P, m.B.P, "1663-proposal", 2.6f, 1.2f); yield return Play(2.6f); if (!m.Over) yield return Side(m.A.P, m.B.P, "1664-she-said-yes", 4); var pair = m.A; yield return Fast(8); Check("they said yes and walk on together", m.Over && m.Won && (pair.Gone || pair.With.Count == 1)); }
            yield return Begin(StreetCrowd.Drama.Breakup);
            if (drama != null) { var m = drama; yield return Play(5.2f); if (!m.Over) yield return Side(m.A.P, m.B.P, "1665-breakup", 2.6f); yield return Play(8); if (!m.Over) yield return Side(m.B.P, m.A.P, "1666-left-standing", 3); var a = m.A; yield return Fast(12); Check("one of them walks away", m.Over && a.With.Count == 0); }
            int purse = Save.money; yield return Begin(StreetCrowd.Drama.Wallet);
            if (drama != null) { var m = drama; Hold(m.At + new Vector3(0.7f, 0.9f, 0.5f), m.At); yield return Still("1667-wallet"); var whose = m.A; int before = Save.money; bool lying = !m.Over; You.Place(m.At, 90); yield return Play(0.5f); Check("you pick it up", inPocket != null || Save.money > purse, "wallet " + m.At.ToString("0.0") + ", still lying " + lying + ", " + m.T.ToString("0") + " s, you " + You.transform.position.ToString("0.0") + ", over " + m.Over); int cash = before; if (!whose.Gone) { You.Place(whose.P + Vector3.right * 1.1f, 270); yield return Play(0.6f); } Check("and give it back", inPocket == null && Save.money > purse, "$" + (Save.money - purse)); }
            yield return Begin(StreetCrowd.Drama.LostDog);
            if (drama != null) { var m = drama; yield return Play(1.5f); Hold(m.Dog.transform.position + new Vector3(1.6f, 1.2f, 1.6f), m.Dog.transform.position + Vector3.up * 0.3f); yield return Still("1668-lost-dog"); var own = m.A; You.Place(m.Dog.transform.position + Vector3.right, 270); yield return Play(0.6f); Check("the dog comes with you", m.Dog.Owner == You.transform); int cash = Save.money; You.Place(own.P + Vector3.right * 1.6f, 270); yield return Play(1.4f); yield return Side(own.P, You.transform.position, "1669-dog-home", 3); Check("home again", m.Over && own.Dog != null && Save.money > cash); }

            Time.captureDeltaTime = 0; Weather.Force = -1; Application.logMessageReceived -= hook;
            Check("no errors", errors.Count == 0, errors.Count + " errors"); foreach (var e in errors) Note(e);
            Note(bad == 0 ? "ALL GOOD" : bad + " to look at");
        }
    }
}
