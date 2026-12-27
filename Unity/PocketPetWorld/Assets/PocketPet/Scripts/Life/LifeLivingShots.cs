using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "living" (pictures 1600-1649): the sidewalks as a net, rush hour, 2 AM, rain, people stopping for
    /// this and that, crossing with the lights, one neighbor's whole day, leaving home by the front door, and saying
    /// hi. Report: living-report.txt.
    public partial class Life
    {
        IEnumerator LivingShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "living-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 20f;
            float hold = -1;        // keeps the clock where a scene needs it
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) { if (hold >= 0) Save.minute = hold; Save.wanted = 0; yield return null; } }
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; yield return Play(seconds); Rig.Cam.enabled = true; yield return null; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Hold(Vector3 eye, Vector3 to, float fov = 50) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye)); }
            IEnumerator Stand(Vector3 at, float yaw, float pitch = 4)
            {
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = pitch; Rig.Snap();
                yield return Fast(0.6f); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.2f);
            }
            var crowd = Traffic.Crowd; float Flat2D(Vector3 v) { v.y = 0; return v.magnitude; }
            // Beside somebody, a little ahead of them, looking back at them.
            IEnumerator Close(StreetCrowd.Passer p, string name, float ahead = 2.6f, float side = 1.0f, float aim = 0.95f)
            {
                var t = crowd.BodyOf(p); if (t == null) { Note("INFO  " + name + ": gone before the picture"); yield break; }
                for (int i = 0; i < 3; i++) { Hold(t.position + t.forward * ahead + t.right * side + Vector3.up * 1.5f, t.position + Vector3.up * aim); yield return null; if (t == null) yield break; }
                Hold(t.position + t.forward * ahead + t.right * side + Vector3.up * 1.5f, t.position + Vector3.up * aim);
                yield return Still(name);
            }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Weather.Force = 0; Save.money = 50000; Save.wanted = 0;
            Save.day = 8; while (!Careers.IsWorkday(Save.day)) Save.day++; int workday = Save.day;
            hold = 8 * 60 + 5; yield return Stand(new Vector3(-22, 0, -57), 90);
            Rig.Cam.enabled = false; for (int wait = 0; !crowd.MovedIn && wait < 6000; wait++) yield return Play(0.05f); Rig.Cam.enabled = true;

            // ---- The net and who lives on it.
            var net = Town.Net; int walks = net.Edges.Count(e => !e.Crossing), blocked = net.Edges.Count(e => !e.Crossing && e.Bad), lights = net.Edges.Count(e => e.Crossing && e.Light != null);
            Check("the sidewalks are joined up", net.Ready && walks > 150, walks + " stretches, " + blocked + " blocked, " + lights + " crosswalks with lights, " + net.Corners.Count + " corners");
            foreach (var e in net.Edges.Where(e => !e.Crossing && e.Bad).Take(25)) Note("INFO  blocked: " + net.Corners[e.A].P.ToString("0") + " to " + net.Corners[e.B].P.ToString("0"));
            foreach (WalkNet.Kind k in Enum.GetValues(typeof(WalkNet.Kind))) { var all = net.Places.Where(p => p.K == k).ToList(); Check("doors people can reach: " + k, all.Count(p => p.Ok) > (k == WalkNet.Kind.Stop ? 2 : 10), all.Count(p => p.Ok) + " of " + all.Count); }
            Check("sixty people live here", crowd.MovedIn && Locals.All.Count >= 55, Locals.All.Count + " locals");
            Check("everybody has a name of their own", Locals.All.Select(l => l.Name).Distinct().Count() == Locals.All.Count);
            foreach (var l in Locals.All) Note($"INFO  {l.Name,-20} {l.Trait,-10} home ({l.Home.Door.x:0}, {l.Home.Door.z:0})  {l.Job()} {(int)l.Starts / 60}:{l.Starts % 60:00}-{l.Ends / 60}:{l.Ends % 60:00}, {Flat2D(l.Home.Door - l.Work.Door):0} m away, up {l.Up / 60}:{l.Up % 60:00}, bed {l.Bed / 60}:{l.Bed % 60:00}");

            // ---- Rush hour on Main Street.
            yield return Fast(45); int rush = crowd.Strangers;
            Check("rush hour is busy", rush >= 18, rush + " strangers, " + crowd.Bodies + " bodies out of " + crowd.Made);
            int stuck = 0, looked = 0; string where = ""; for (int i = 0; i < 12; i++) { yield return Fast(1); stuck += crowd.Stuck(out var w); looked += crowd.Strangers; if (where.Length < 200) where += w; }
            Check("nobody walks through things", stuck <= looked / 40, stuck + " of " + looked + where);
            foreach (var (yaw, name) in new[] { (90f, "1600-rush-east"), (270f, "1601-rush-west") }) { yield return Stand(new Vector3(-22, 0, -60.5f), yaw); yield return Still(name); }
            Hold(new Vector3(-30, 7, -66), new Vector3(8, 0, -60), 60); yield return Still("1602-rush-from-above");

            // ---- Crossing with the lights, and cars letting people over.
            yield return Stand(new Vector3(34, 0, -56.8f), 100); float nearest = 99; int crossed = 0; bool shot = false; int onRed = 0;
            for (float t = 0; t < 75; t += Time.deltaTime)
            {
                Rig.Cam.enabled = false; Save.minute = hold; yield return null;
                foreach (var p in crowd.OnRoad)
                {
                    crossed++;
                    foreach (var c in Car.All) { if (c == null || !c.isActiveAndEnabled || Mathf.Abs(c.Speed) < 1) continue; var d = c.transform.InverseTransformPoint(p); if (Mathf.Abs(d.y) > 2) continue; float gap = Mathf.Max(Mathf.Abs(d.x) - 1.0f, Mathf.Abs(d.z) - c.Length / 2); nearest = Mathf.Min(nearest, gap); if (gap < 0) onRed++; }
                }
                if (!shot) { var on = crowd.Find(p => p.Now == StreetCrowd.Doing.Wait && Flat2D(p.P - new Vector3(40, 0, -62)) < 14); if (on != null) { shot = true; Rig.Cam.enabled = true; yield return Close(on, "1603-waiting-for-the-light", 4, 1.6f); } }
            }
            Rig.Cam.enabled = true; Check("people cross the road", crossed > 0, crossed + " looks"); Check("no moving car goes through anybody crossing", onRed <= crossed / 100, onRed + " of " + crossed + ", nearest " + nearest.ToString("0.0") + " m");
            Check("somebody waited for the light", shot);

            // ---- Pairs, prams, dogs, bags, and reasons to stop.
            yield return Stand(new Vector3(-22, 0, -57), 90);
            hold = 12 * 60 + 30; yield return Fast(20);
            foreach (var (sort, name) in new[] { (StreetCrowd.Sort.Couple, "1604-couple"), (StreetCrowd.Sort.Friend, "1605-friends"), (StreetCrowd.Sort.Parent, "1606-pram"), (StreetCrowd.Sort.DogWalker, "1607-dog"), (StreetCrowd.Sort.Jogger, "1608-jogger") })
            {
                StreetCrowd.Passer got = null;
                bool Good(StreetCrowd.Passer p) => p.Sort == sort && crowd.Alone(p) && p.Now == StreetCrowd.Doing.Walk && crowd.BodyOf(p) != null && Flat2D(p.P - You.transform.position) < 70 && (sort != StreetCrowd.Sort.Couple && sort != StreetCrowd.Sort.Friend || crowd.Company(p) > 0);
                for (int i = 0; i < 90 && got == null; i++) { got = crowd.Find(Good); if (got == null) yield return Fast(2); }
                Check("out walking: " + sort, got != null); if (got == null) continue;
                yield return Play(1.5f); yield return Close(got, name, 3.0f, -1.1f, 0.8f);
            }
            foreach (var (what, name) in new[] { ("tie", "1609-tying-a-shoe"), ("watch", "1610-checking-the-time"), ("call", "1611-on-the-phone") })
            {
                StreetCrowd.Passer got = null; for (int i = 0; i < 40 && got == null; i++) { got = crowd.Find(p => p.Sort == StreetCrowd.Sort.Shopper && crowd.Alone(p) && p.Now == StreetCrowd.Doing.Walk && crowd.BodyOf(p) != null && Flat2D(p.P - You.transform.position) < 70); if (got == null) yield return Fast(2); }
                if (got == null) { Check("somebody to " + what, false); continue; }
                StreetCrowd.ShowDoing(got, what); yield return Play(what == "tie" ? 2.4f : 1.2f); yield return Close(got, name, 2.2f, 0.9f, what == "tie" ? 0.5f : 1.1f);
            }
            { StreetCrowd.Passer got = null; for (int i = 0; i < 120 && got == null; i++) { got = crowd.Find(p => p.Bagged && p.Now == StreetCrowd.Doing.Walk && crowd.BodyOf(p) != null); if (got == null) yield return Fast(2); } Check("somebody came out of a shop with a bag", got != null); if (got != null) yield return Close(got, "1612-shopping-bag", 2.4f, -0.9f, 0.85f); }

            // ---- A city: benches, lobbies, shelters.
            hold = 13 * 60; var bench = net.Places.Where(p => p.Ok && p.K == WalkNet.Kind.Bench).OrderBy(p => Flat2D(p.Door - new Vector3(500, 0, -200))).First();
            yield return Stand(bench.Walk + new Vector3(3, 0, 0), 90); yield return Fast(60); yield return Still("1613-city-noon");
            { StreetCrowd.Passer got = null; for (int i = 0; i < 80 && got == null; i++) { got = crowd.Find(p => p.Now == StreetCrowd.Doing.Sit && p.Here != null && p.Here.K == WalkNet.Kind.Bench && crowd.BodyOf(p) != null); if (got == null) yield return Fast(2); } Check("somebody sits on a bench", got != null); if (got != null) { yield return Play(0.6f); yield return Close(got, "1614-on-a-bench", 2.6f, 1.2f, 0.4f); } }
            int noon = crowd.Strangers;
            hold = 2 * 60; yield return Stand(bench.Walk + new Vector3(3, 0, 0), 90); yield return Fast(70); int late = crowd.Strangers;
            Check("two in the morning is nearly empty", late <= 6 && late < noon, late + " strangers, " + noon + " at one in the afternoon"); yield return Still("1615-two-am");

            // ---- Rain.
            hold = 17 * 60 + 30; Weather.Force = 0.6f; yield return Stand(new Vector3(-22, 0, -60.5f), 90); yield return Fast(40); int inRain = crowd.Strangers; Check("fewer people out in the rain", inRain < rush, inRain + " against " + rush); yield return Still("1616-rain"); Weather.Force = 0;

            // ---- Weekend morning.
            int sunday = workday; while (Careers.IsWorkday(sunday)) sunday++; Save.day = sunday; hold = 8 * 60; yield return Stand(new Vector3(-22, 0, -57), 90); yield return Fast(40); Check("a weekend at eight is slower than a weekday", crowd.Strangers < rush, crowd.Strangers + " against " + rush); Save.day = workday;

            // ---- The same day, hour by hour, for one neighbor.
            var who = Locals.All.First(l => l.Work.K == WalkNet.Kind.Office && l.Working(workday) || l.Working(workday)); var day = new StringBuilder(); int home = 0, atWork = 0;
            hold = -1; yield return Stand(who.Front + new Vector3(0, 0, 0), 0);
            for (int h = 0; h < 24; h++) { Save.minute = h * 60 + 10; yield return Fast(0.4f); var at = who.Walk.Here ?? who.Walk.Goal; if (at == who.Home) home++; if (at == who.Work) atWork++; day.Append(h).Append(at == who.Home ? " home, " : at == who.Work ? " work, " : " " + at?.Name + ", "); }
            Check(who.Name + " sleeps at home and goes to work", home >= 8 && atWork >= 5, day.ToString());

            // ---- Leaving home by the front door.
            var early = Locals.All.Where(l => l.Home.Step != null && l.On == Local.Duty.None && l.Working(workday)).OrderBy(l => Flat2D(l.Home.Door - new Vector3(0, 0, -12))).ToList(); bool left = false;
            foreach (var l in early.Take(9))
            {
                Save.day = workday; Save.minute = l.Starts - 14; var f = l.Home.Step.Value - l.Home.Into * 6;
                yield return Stand(f, Quaternion.LookRotation(l.Home.Into).eulerAngles.y); yield return Fast(1.5f); if (!l.AtHome) { Note("INFO  " + l.Name + " is out early: " + l.Walk.Now); continue; }
                Save.minute = l.Starts - 0.05f; float end = Time.time + 25; Rig.Cam.enabled = false; while (Time.time < end && !(crowd.BodyOf(l.Walk) != null && l.Walk.Now == StreetCrowd.Doing.Walk && l.Walk.At >= 1)) yield return null; Rig.Cam.enabled = true;
                var body = crowd.BodyOf(l.Walk); if (body == null) { Note($"INFO  {l.Name} starts {l.Starts}, now {Save.minute:0.0}: {l.Walk.Now}, leg {l.Walk.At} of {l.Walk.Way.Count}, at {l.Walk.P}, you {You.transform.position}, {crowd.Bodies} bodies"); Rig.Cam.enabled = true; continue; }
                left = true; Note("INFO  " + l.Name + " came out at " + body.position.ToString("0.00") + ", door " + l.Home.Door.ToString("0.00"));
                Hold(f + Vector3.up * 1.7f, l.Home.Door + Vector3.up * 0.8f); yield return Still("1617-leaving-home"); yield return Play(1.2f); yield return Still("1618-down-the-steps"); yield return Fast(5); yield return Close(l.Walk, "1619-neighbor");
                // Say hi.
                You.Place(l.Walk.P + body.forward * 1.6f, body.eulerAngles.y + 180); Check("a neighbor you haven't met is a passer-by", StreetName(body.GetComponent<Avatar>()) == "Passer-by" || l.Memo.met);
                Check("it's them in that body", Locals.Of(body.GetComponent<Avatar>()) == l); SaidHi(body.GetComponent<Avatar>()); yield return Play(1.2f); Check("now you know their name", StreetName(body.GetComponent<Avatar>()) == l.Name, l.Name + ", " + l.Job());
                yield return Close(l.Walk, "1620-says-hi", 1.9f, 0.5f, 1.35f);
                float like = l.Memo.like; Locals.Did(body.GetComponent<Avatar>(), Deed.Hit); Check("hitting them is remembered", l.Memo.like < like - 20 && Save.locals.Contains(l.Memo) && l.Memo.lastDeed == (int)Deed.Hit);
                float before = Time.time; var walked = l.Walk.P; yield return Fast(25); Check("and then they carry on to work", l.Walk.Now != StreetCrowd.Doing.Inside ? Flat2D(l.Walk.P - walked) > 8 : l.Walk.Here == l.Work, Flat2D(l.Walk.P - walked).ToString("0") + " m further");
                break;
            }
            Check("somebody leaves for work by their own front door", left);

            // ---- Somebody taken over by something else is left alone, and carries on afterward.
            { hold = 12 * 60; yield return Stand(new Vector3(-22, 0, -57), 90); yield return Fast(15); var p = crowd.Find(x => x.Now == StreetCrowd.Doing.Walk && x.Who == null && crowd.BodyOf(x) != null && Flat2D(x.P - You.transform.position) < 60); if (p != null) { var a = crowd.BodyOf(p).GetComponent<Avatar>(); Scared.Start(a, Scared.Doing.Run, a.transform.position + Vector3.right, Vector3.zero, 3); yield return Fast(2); Check("somebody frightened runs", Scared.On(a)); yield return Fast(25); var was = a.transform.position; yield return Fast(4); Check("and carries on with their day later", !Scared.On(a), "moved " + Flat2D(a.transform.position - was).ToString("0.0") + " m"); } }

            // ---- Everywhere else.
            hold = 17 * 60 + 15; int k2 = 1630;
            foreach (var (name, near) in new[] { ("maple-lane", new Vector3(-20, 0, -7.6f)), ("willow-heights", new Vector3(60, 0, -164)), ("the-flats", new Vector3(200, 0, -160)), ("silver-bay", new Vector3(1200, 0, -60)), ("palm-shores", new Vector3(250, 0, -500)), ("boardwalk", new Vector3(230, 0, -648)), ("pinecrest", new Vector3(-1200, 0, 300)) })
            {
                int e = net.Nearest(near, 90, out float at); if (e < 0) { Check("sidewalks in " + name, false); continue; }
                var spot = net.On(e, at); var way = net.Corners[net.Edges[e].B].P - spot; if (way.magnitude < 12) way = net.Corners[net.Edges[e].A].P - spot; way.y = 0;
                yield return Stand(spot, Quaternion.LookRotation(way).eulerAngles.y); yield return Fast(35); Check("people about in " + name, crowd.Strangers >= 2, crowd.Strangers + " strangers, " + crowd.Bodies + " bodies, stuck " + crowd.Stuck(out var w2) + w2); yield return Still(k2++ + "-" + name);
            }

            Time.captureDeltaTime = 0; Weather.Force = -1; Application.logMessageReceived -= hook;
            Note($"INFO  longest it took to make or change one person: {crowd.Worst:0.0} ms, {crowd.Made} made");
            Check("no errors", errors.Count == 0, errors.Count + " errors"); foreach (var e in errors) Note(e);
            Note(bad == 0 ? "ALL GOOD" : bad + " to look at");
        }
    }
}
