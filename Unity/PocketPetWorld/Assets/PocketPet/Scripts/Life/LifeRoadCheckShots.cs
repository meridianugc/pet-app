using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Is any road blocked? OnlyShots "roadcheck" (960-975): every lane of every road and ramp in the
    /// home world is tried against what cars bump into, the GPS is asked for the way to Eastgate Field
    /// from around it, and the way in is driven from both ends. roadcheck-report.txt.
    public partial class Life
    {
        /// Everything solid that a car keeping to its lane would hit, as "road, from, to, what".
        List<string> BlockedRoads()
        {
            var found = new List<string>(); const float Car0 = 0.95f;
            Rect Hit(float x, float z)
            {
                foreach (var r in Car.Solids) if (x > r.xMin - Car0 && x < r.xMax + Car0 && z > r.yMin - Car0 && z < r.yMax + Car0) return r;
                return default;
            }
            void Lane(string name, float len, Func<float, Vector3> at)
            {
                float from = -1; Rect by = default; Vector3 a = default, b = default, last = at(0); string whyNote = null;
                for (float s = 0; s <= len; s += 1)
                {
                    var p = at(s); var hit = p.y > 0.6f || p.y < -1 ? default : Hit(p.x, p.z);
                    // Highway decks, ramp sides and rails aren't in Car.Solids: the car asks DeckWall for those.
                    string why = null;
                    if (hit.width <= 0 && s > 0 && p.y < 0.6f && p.y > -1 && Town.I.DeckWall(last, p)) { hit = new Rect(p.x - 0.5f, p.z - 0.5f, 1, 1); why = Town.I.DeckWallWhy(last, p); }
                    if (why != null && from < 0) whyNote = why;
                    last = p;
                    if (hit.width > 0 && from < 0) { from = s; by = hit; a = p; }
                    if (hit.width > 0) b = p;
                    if (from >= 0 && (hit.width <= 0 || s + 1 > len)) { found.Add(name + ": " + a.ToString("0") + " to " + b.ToString("0") + ", by " + (whyNote ?? "x " + by.xMin.ToString("0.0") + ".." + by.xMax.ToString("0.0") + " z " + by.yMin.ToString("0.0") + ".." + by.yMax.ToString("0.0"))); from = -1; whyNote = null; }
                }
            }
            foreach (var r in Town.Roads)
                foreach (int e in new[] { -1, 1 })
                {
                    float o = r.At + e * Mathf.Min(r.Width / 4, 3);
                    Lane(r.Name + (e < 0 ? " (low side)" : " (high side)"), r.To - r.From, s => { float x = r.Horizontal ? r.From + s : o, z = r.Horizontal ? o : r.From + s; return new Vector3(x, r.Sky || r.Mountain ? 9 : r.Highway ? Town.I.OwnHeight(r, x, z) : Town.GroundY(x, z, 0), z); });
                }
            foreach (var w in Town.Ways) Lane("way " + w.Name, w.Len, s => w.At(s));
            return found;
        }

        /// Roads the GPS can't get to from Main Street, whichever way round.
        List<string> CutOffRoads()
        {
            if (rNodes == null) BuildRoadGraph();
            var next = new List<int>[rNodes.Count]; for (int i = 0; i < next.Length; i++) next[i] = new List<int>();
            foreach (var e in rEdges) { next[e.A].Add(e.B); next[e.B].Add(e.A); }
            var seen = new HashSet<int>(); var todo = new Stack<int>(); int first = rEdges.Find(e => e.Road.Name == "Main Street").A; seen.Add(first); todo.Push(first);
            while (todo.Count > 0) foreach (int n in next[todo.Pop()]) if (seen.Add(n)) todo.Push(n);
            var cut = new List<string>();
            foreach (var e in rEdges) if (!seen.Contains(e.A)) { string name = e.Road.Name + " at " + rNodes[e.A].P.ToString("0"); if (!cut.Exists(c => c.StartsWith(e.Road.Name + " at "))) cut.Add(name); }
            return cut;
        }

        IEnumerator RoadCheckShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "roadcheck-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Note((ok ? "ok    " : "FAILED ") + what);
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 15 * 60; Save.money = Mathf.Max(Save.money, 12000000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            var bad = BlockedRoads(); Note(bad.Count + " blocked stretches on " + Town.Roads.Count + " roads and " + Town.Ways.Count + " curved ones"); foreach (var b in bad) Note("  " + b);
            var cut = CutOffRoads(); Check("the GPS can reach every road" + (cut.Count > 0 ? ", but not: " + string.Join(", ", cut) : ""), cut.Count == 0);
            yield return null;

            var door = Town.FieldStand;
            foreach (var from in new[] { new Vector3(1845, 0, 614), new Vector3(1850, 0, 530), new Vector3(1865, 0, 784), new Vector3(1797, 0, 645), new Vector3(1850, 0, 300), new Vector3(1571, 0, 1000), new Vector3(1000, 0, 1290) })
            {
                var path = RoadRoute(from, door); float len = PathLength(path), direct = (door - from).magnitude;
                Check("GPS from " + from.ToString("0") + ": " + len.ToString("0") + " m (" + direct.ToString("0") + " m as the crow flies)", len < direct * 2 + 120);
                if (len >= direct * 2 + 120) for (int i = 0; i < path.Count && i < 14; i++) Note("    " + path[i].ToString("0"));
            }

            // The strip as bought, from where it couldn't be reached.
            BuyBiz("eastgate"); Hud.CloseModal(); FieldTick();
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Put(new Vector3(1845, 0.05f, 614), 285); yield return snap("960-from-the-boulevard", 4f);
            Cam(new Vector3(1690, 0, 680), 330, 32, 150); yield return snap("961-field-from-above", 3f);
            Cam(new Vector3(1640, 1, 662), 0, 14, 42); yield return snap("962-gate", 2f);
            Cam(new Vector3(1700, 1, 660), 0, 10, 18); yield return snap("963-name-wall", 2f);
            Cam(new Vector3(1622, 2.5f, 712), 270, 10, 26); yield return snap("964-hangar", 2f);
            Cam(new Vector3(1606, 1.6f, 712), 270, 12, 11); yield return snap("965-hangar-bench", 2f);
            Cam(new Vector3(1592, 1, 664), 215, 30, 60); yield return snap("974-circuit-corner", 2f); Cam(new Vector3(1850, 1, 656), 215, 32, 70); yield return snap("975-boulevard-corner", 2f);
            Cam(new Vector3(Town.FieldGasX, 1, 636), 180, 18, 34); yield return snap("966-gas-station", 2f);

            SetWaypoint(door, "Eastgate Field");
            yield return Go("in from Exit 84", new[] { new Vector3(1853, 0, 780), new Vector3(1847, 0, 760), new Vector3(1847, 0, 662), new Vector3(1836, 0, 652.5f), new Vector3(1690, 0, 652.5f), new Vector3(1674, 0, 656), new Vector3(1670, 0, 665) }, "967-driven-in");
            MyCar.Stop(); ExitCar(); yield return new WaitForSeconds(1); Check("got out at the airstrip", !InCar); Check("the office door can be walked to", Town.Walkable(door)); EnterCar(); yield return null; ClearWaypoint(false);
            yield return Go("in from the boulevard", new[] { new Vector3(1853, 0, 520), new Vector3(1853, 0, 640), new Vector3(1848, 0, 650), new Vector3(1836, 0, 652.5f), new Vector3(1690, 0, 652.5f), new Vector3(1670, 0, 663) }, null);   // round the traffic light, not over it
            yield return Go("onto the strip", new[] { new Vector3(1700, 0, 652.5f), new Vector3(1677, 0, 655), new Vector3(1692, 0, 668), new Vector3(1694, 0, 702), new Vector3(1716, 0, 716), new Vector3(1728, 0, 760), new Vector3(1728, 0, 960) }, "968-on-the-strip");
            yield return Go("out by the service gate", new[] { new Vector3(1732, 0, 740), new Vector3(1756, 0, 700), new Vector3(1759, 0, 668), new Vector3(1757, 0, 654), new Vector3(1700, 0, 652.5f) }, null);
            yield return Go("on to Circuit Road and Cargo Road", new[] { new Vector3(1690, 0, 652.5f), new Vector3(1584, 0, 652.5f), new Vector3(1573, 0, 664), new Vector3(1573, 0, 1276), new Vector3(1560, 0, 1292), new Vector3(1200, 0, 1292) }, "969-circuit-road");
            yield return Go("to the pumps", new[] { new Vector3(1700, 0, 647.5f), new Vector3(1798, 0, 647.5f), new Vector3(1814, 0, 641), new Vector3(1822, 0, 638) }, "970-pumps");

            // Drive through the spots the deck test flags, to see which a car really hits.
            yield return Go("Loop 1 north, under the stack ramps", new[] { new Vector3(-40, 0, 67), new Vector3(330, 0, 67) }, null);
            yield return Go("Loop 1 north, the other way", new[] { new Vector3(330, 0, 73), new Vector3(-40, 0, 73) }, null);
            yield return Go("Loop 1 west", new[] { new Vector3(-173, 0, -140), new Vector3(-173, 0, -60) }, null);
            yield return Go("Loop 1 east, low side", new[] { new Vector3(737, 0, -80), new Vector3(737, 0, -400) }, null);
            yield return Go("Loop 1 east, high side", new[] { new Vector3(743, 0, -400), new Vector3(743, 0, -80) }, null);
            yield return Go("Harbor Boulevard to its end", new[] { new Vector3(360, 0, -333), new Vector3(309, 0, -333) }, null);
            Cam(new Vector3(297, 1, -333), 90, 15, 40); yield return snap("976-harbor-end", 2f);
            yield return Go("Bay Loop west, low side", new[] { new Vector3(899, 0, -100), new Vector3(899, 0, -170) }, null);
            yield return Go("Bay Loop east, high side", new[] { new Vector3(1549, 0, -170), new Vector3(1549, 0, -100) }, null);
            yield return Go("Loop 1 south at x 334", new[] { new Vector3(300, 0, -387), new Vector3(370, 0, -387) }, null);
            yield return Go("Loop 1 Service Road, east piece", new[] { new Vector3(330, 0, -364), new Vector3(400, 0, -364) }, null);
            yield return Go("Palm Freeway", new[] { new Vector3(297, 0, -470), new Vector3(297, 0, -400) }, null);
            // Every later stage: nothing may stand on the road.
            for (int t = 2; t <= 3; t++)
            {
                Save.fieldTier = t; ApplyField(); yield return null;
                var now = BlockedRoads(); Check("stage " + t + ": " + now.Count + " blocked stretches", now.Count <= bad.Count);
                Cam(new Vector3(1690, 0, 690), 330, 30, 170); yield return snap((969 + t) + "-stage-" + t, 3f);
                yield return Go("in, stage " + t, new[] { new Vector3(1847, 0, 700), new Vector3(1847, 0, 662), new Vector3(1836, 0, 652.5f), new Vector3(1690, 0, 652.5f), new Vector3(1670, 0, 663) }, null);
            }
            Save.minute = 21 * 60; MyCar.SetLights(true); Cam(new Vector3(1640, 1, 668), 340, 12, 60); yield return snap("973-gate-at-night", 4f);
            Note("done");

            void Put(Vector3 at, float yaw)
            {
                if (!InCar) { You.ResetAll(); EnterCar(); }
                Hud.CloseModal(); MyCar.Fuel = 100; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
            }

            IEnumerator Go(string name, Vector3[] way, string pic)
            {
                Put(way[0] + Vector3.up * 0.05f, Quaternion.LookRotation(way[1] - way[0]).eulerAngles.y);
                int at = 1, bumps = 0; float clock = 0, still = 0; bool stuck = false;
                // Traffic running into you is no fault of the road.
                void Bump(float v) { if (MyCar.BumpedInto != null) { Note("  another car, " + v.ToString("0.0") + " at " + MyCar.transform.position.ToString("0.0")); return; } bumps++; if (bumps < 5) Note("  bump " + v.ToString("0.0") + " at " + MyCar.transform.position.ToString("0.0")); }
                MyCar.Bumped += Bump;
                while (at < way.Length)
                {
                    var p = MyCar.transform.position; p.y = 0; float d = (way[at] - p).magnitude; if (d < (at == way.Length - 1 ? 3.5f : 7)) { at++; continue; }
                    // Aim a little way down the line, not at its far end.
                    var a = way[at - 1]; var ab = way[at] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude); var aim = Vector3.MoveTowards(a + ab * t, way[at], 9);
                    Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                    Dash.ShotGas = MyCar.Speed < (d < 30 || Mathf.Abs(Dash.ShotSteer) > 0.5f ? 6 : 16) ? 1 : 0;
                    still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                    if (still > 8 || clock > 150) { stuck = true; Note("  STUCK at " + p.ToString("0.0")); break; }
                    yield return null;
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; MyCar.Stop(); Dash.ShotGas = -1; MyCar.Bumped -= Bump;
                Check(name + ": " + clock.ToString("0") + " s, bumps " + bumps, !stuck && bumps == 0);
                if (pic != null) yield return snap(pic, 1.5f);
            }
        }
    }
}
