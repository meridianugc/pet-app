using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours of the sniper in every city (pictures 1500-1579): "nests" (home: every marked nest, plus any roof),
    /// "nestsitaly", "nestssweden", "nestswest". For each nest: stand at it on its roof, tap Prone, look at the street
    /// (people there?), take a contract, get up again and check you're still on that roof. Writes nests-report.txt.
    public partial class Life
    {
        IEnumerator NestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception) Note("ERROR " + msg + "\n" + stack.Split('\n')[0]); };
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1);
            Save.day = 9; Save.minute = 13 * 60; Save.money = 30000; Save.wanted = 0; Save.heat = 0; Save.hp = 100; Save.dealOn = true;
            Save.guns = new List<int> { 0, Arms.Hawkeye }; Save.gun = 0; Save.ammo = new[] { 48, 0, 0, 80 }; Save.scope = 2;
            CameraRig.ThirdPerson = true;
            string land = OnlyShots == "nests" ? null : OnlyShots.Substring(5);
            int pic = land == null ? 1500 : land == "italy" ? 1530 : land == "sweden" ? 1545 : 1560;
            string P(string n) => (pic++) + "-" + n;

            if (land == "west")
            {
                var l = Abroad.Coast; Save.abroad = "west";
                // The coast lets go of itself while you aren't there: build it in one go, and be there.
                Rig.Cam.enabled = false; yield return ResumeAbroad(); Rig.Cam.enabled = true;
                Abroad.Here = l; Save.abroad = "west"; l.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
                // Straight there, before anything sees you still at home and puts the coast away again.
                foreach (var d in l.Districts) if (d.name == "Santa Monica") { var c = d.r.center; WestRush(new Vector3(c.x, Abroad.Level(c.x, c.y, 60), c.y)); break; }
            }
            else if (land != null)
            {
                var l = Abroad.Lands.Find(x => x.Id == land); Rig.Cam.enabled = false; yield return BuildLand(l, null); Rig.Cam.enabled = true;
                Abroad.Here = l; Save.abroad = l.Id; l.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            }

            // Abroad the roofs come with the blocks around you: go to each nest's districts until it finds one.
            var all = cityNests.FindAll(x => x.Land == land);
            if (land == null) all.AddRange(perches.FindAll(p => !p.Window && (p.Id == "mainst" || p.Id == "city")).ConvertAll(p => new CityNest { Id = p.Id, Name = p.Name, P = p, Checked = true }));
            var homeOf = Abroad.Lands.Find(x => x.Id == land);
            foreach (var n in all)
            {
                var tries = new List<Vector3>();
                if (homeOf != null)
                {
                    foreach (var d in homeOf.Districts) if (n.In(d.name)) tries.Add(new Vector3(d.r.center.x, 0, d.r.center.y));
                    if (land == "west") foreach (var s in Town.I.WestParcels) { var c = s.Box.center; var p3 = new Vector3(c.x, 0, c.y); if (s.Name.StartsWith("Santa Monica ") || s.Name.Contains("home")) if (n.In(homeOf.DistrictAt(p3) ?? "")) tries.Add(p3); }
                }
                IEnumerator Go(Vector3 at)
                {
                    if (land == "west") { at.y = Abroad.Level(at.x, at.z, 60); WestRush(at); for (int j = 0; j < 10; j++) yield return null; }
                    else yield return GoSee(new Vector3(at.x, 0, at.z));
                }
                // Find it a roof, walk up to it on the ground, and let it look at the real roof; again if that roof was wrong.
                for (int round = 0; round < 4 && !n.Checked; round++)
                {
                    for (int i = 0; i < tries.Count && n.P == null && i < 8; i++) { yield return Go(tries[i]); n.NextTry = 0; PlaceCityNest(n); }
                    if (n.P == null) break;
                    var below = n.P.Roof; yield return Go(below);
                    You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 60 && n.P != null && !n.Checked;) { CheckNestRoof(n); yield return null; }
                    if (n.P == null) { n.NextTry = 0; PlaceCityNest(n); }
                }
                Check(n.Id + " placed on a real roof", n.P != null && n.Checked, n.P != null ? At(n.P.Roof) + (n.Checked ? "" : " (not checked)") : tries.Count + " places tried");
                if (n.P == null) continue;
                var p = n.P;
                // Stand on its roof, just behind the sandbags.
                var stand = p.Roof - Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward * 1.5f;
                if (land == "west") WestRush(stand); else yield return GoSee(new Vector3(stand.x, 0, stand.z));
                You.ResetAll(); You.Place(stand, p.Yaw);
                Rooftops.Found.Y = stand.y; Rooftops.On = Rooftops.Found; Rooftops.Aloft = true; RoofMap.Look(stand, true);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = p.Yaw; Rig.Snap();
                for (int i = 0; i < 30; i++) yield return null;
                yield return snap(P(n.Id + "-roof"), 0.5f);
                Check(n.Id + ": Prone shows", proneImg.gameObject.activeSelf);
                GoProne();
                for (int i = 0; i < 20; i++) yield return null;
                Check(n.Id + ": set up at the nest", Sniping && perch != null && perch.Id == p.Id, perch == null ? "not sniping" : perch.Id);
                if (!Sniping) continue;
                Check(n.Id + ": people on the street", crowd.Count >= 10 && lanes.Count >= 1, crowd.Count + " people, " + lanes.Count + " pavements: " + string.Join(", ", lanes.ConvertAll(x => x.street)));
                float off = 0; foreach (var w in crowd) if (w.Body != null) off = Mathf.Max(off, Mathf.Abs(w.Pos.y - Town.GroundY(w.Pos.x, w.Pos.z, w.Pos.y + 0.6f)));
                Check(n.Id + ": people on the ground", off < 0.3f, off.ToString("0.00") + " m off");
                yield return snap(P(n.Id + "-wide"), 1.5f);
                contractCool = 0; TakeContract();
                if (contract != null) { AimAt(zoneAt); aimPitch = Mathf.Max(aimPitch, 3); }
                yield return snap(P(n.Id + "-hit"), 1.5f);
                Check(n.Id + ": contract", contract != null);
                if (n == all[0])
                {
                    ZoomSlideTo(1); for (int i = 0; i < 5; i++) yield return null;
                    Check("zoom slider: top = most power", scoped && Mathf.Abs(Zoom - ZoomHi) < 0.05f, Zoom.ToString("0.0") + "x of " + ZoomHi);
                    ZoomSlideTo(0.5f); for (int i = 0; i < 5; i++) yield return null;
                    Check("zoom slider: middle is between steps", scoped && Zoom > ZoomLo + 0.2f && Zoom < ZoomHi - 0.2f, Zoom.ToString("0.0") + "x");
                    yield return snap(P("zoomslider"), 1.0f);
                    ZoomSlideTo(0.02f); for (int i = 0; i < 5; i++) yield return null;
                    Check("zoom slider: bottom = wide view", !scoped);
                    yield return snap(P("zoomwide"), 0.5f);
                }
                LeaveNest(false);
                for (int i = 0; i < 10; i++) yield return null;
                var me = You.transform.position;
                Check(n.Id + ": back on the roof", Rooftops.On != null && Mathf.Abs(me.y - stand.y) < 0.8f, At(me));
            }

            // Any roof: the middle of a roof that isn't a nest, nearest edge.
            if (land == null)
            {
                (Rect foot, float top) any = default;
                foreach (var r in Town.Roofs) if (r.top > 9 && r.top < 30 && r.foot.width > 12 && r.foot.height > 12 && Town.CityArea.Contains(r.foot.center)) { any = r; break; }
                if (any.top > 0)
                {
                    var mid = new Vector3(any.foot.center.x, any.top, any.foot.center.y);
                    yield return GoSee(new Vector3(mid.x, 0, mid.z));
                    You.ResetAll(); You.Place(mid, 0);
                    Rooftops.Found.Y = mid.y; Rooftops.On = Rooftops.Found; Rooftops.Aloft = true;
                    for (int i = 0; i < 40; i++) { RoofMap.Look(mid, true); yield return null; }
                    GoProne();
                    for (int i = 0; i < 20; i++) yield return null;
                    Check("any roof: set up", Sniping, perch != null ? perch.Name + " at " + At(perch.Roof) + " yaw " + perch.Yaw : "");
                    if (Sniping) { yield return snap(P("anyroof-wide"), 1.5f); LeaveNest(false); }
                }
            }
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            yield return snap(P("end"), 0.1f);
        }
    }
}
