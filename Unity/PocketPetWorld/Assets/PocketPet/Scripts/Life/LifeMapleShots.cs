using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "maple1" and "maple2" (shots 2400-2459), all on foot with the stick. 1: into the concourse, down a jet bridge, through
    /// the plane's door, down the side steps to the ramp and up again, the shops and the maintenance hangar. 2: renting a gate, a
    /// plane of your own at it, pushing back and parking again, a crew flight out and home, and a whole concourse in your colors.
    public partial class Life
    {
        IEnumerator MapleShots(Func<string, float, IEnumerator> snap, string folder, int part)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "maple" + part + "-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 400000000; Save.day = 23; Save.minute = 13 * 60; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); Save.airline = new AirlineSave(); stoodFor = null; Save.checkedIn = false;
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            Vector3 eyeAt = default, eyeTo = default; float eyeFov = 60; void Eye(bool on) { You.gameObject.SetActive(!on); Rig.Mode = on ? CameraRig.View.Scope : CameraRig.View.Overview; Rig.FollowTarget = on ? null : You.transform; Hud.Root.gameObject.SetActive(!on); }
            IEnumerator From(string name, Vector3 eye, Vector3 at, float fov = 65) { eyeAt = eye; eyeTo = at; eyeFov = fov; Eye(true); for (int i = 0; i < 8; i++) { Rig.Focus = eyeAt; Rig.Cam.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(eyeTo - eyeAt)); Rig.Cam.fieldOfView = eyeFov; yield return null; } yield return snap(name, 0.1f); Eye(false); Rig.Snap(); }
            bool Take(string label) { var d = Hud.Dial; var it = d != null ? d.Find(label) : null; if (it == null || !it.Enabled) { Check(false, "no choice \"" + label + "\" on " + (d != null ? d.Title : "a dial that isn't there")); return false; } d.Close(); it.Pick?.Invoke(); return true; }
            // On your feet in the hall or outside: the thumb pushed forward, the way you look.
            IEnumerator Push(float yaw, Func<bool> done, float most) { float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit; Rig.Yaw = yaw; Hud.Stick.ShotThumb = thumb; yield return null; float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) { Rig.Yaw = yaw; Hud.Stick.ShotThumb = thumb + Vector2.up * 85 * unit; yield return null; } Hud.Stick.ShotThumb = null; yield return null; }
            // In a bridge or a cabin: to a spot in the plane's own space.
            IEnumerator Go(string what, Vector3 to, Func<bool> done = null, float most = 40)
            {
                var o = inCabin; if (o == null) { Check(false, what + ": not in a plane"); yield break; } float w = Time.realtimeSinceStartup; aboardStick = () => { var d = to - o.Me; d.y = 0; o.Yaw = Mathf.MoveTowardsAngle(o.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Time.deltaTime * 260); return Mathf.Abs(Mathf.DeltaAngle(o.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)) < 25 ? Vector2.up : Vector2.zero; };
                bool There() { var d = to - o.Me; d.y = 0; return d.magnitude < 0.12f; } yield return Until(() => inCabin != o || (done != null ? done() : There()), most); aboardStick = null; Check(done != null ? done() : inCabin == o && There(), what + $" ({Time.realtimeSinceStartup - w:0} s, at {o.Me})");
            }
            IEnumerator Still() { yield return Until(() => veil <= 0 && veilTo <= 0, 40); }

            // An airline with two planes of its own.
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick(); yield return Frames(10); Save.airline.open = true; Save.airline.name = "DESERT SUN"; Save.airline.hex = "#5B2A86"; Save.airline.trim = "#E8742A"; Save.airline.purse = 900000;
            foreach (var id in new[] { "737", "787" }) { var s = AirSpec.Of(id); var p = new OwnedPlane { id = id, tail = "N" + (210 + Save.planes.Count * 37) + "DS", since = Save.day, stand = FleetFree(s), name = "DESERT SUN", fin = "#E8742A", stripe = "#5B2A86", engine = "#5B2A86", body = "#FFF6E8" }; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); }
            mapleDue = 0; yield return Frames(4); Check(MapleGates.Stands.Count > 24, "stands outside: " + MapleGates.Stands.Count); Check(MapleGates.Brand == "DESERT SUN", "the gates know your airline");

            if (part == 1)
            {
                foreach (var st in MapleGates.Stands) if (st.S != null) { var (f, _) = st.Steps; if (Town.Solids.Exists(r => r.Contains(new Vector2(f.x, f.z)))) Check(false, "the foot of the steps at " + st.Label + " is inside something"); }
                AtGate("", 0); yield return Frames(30); var w = pier; Check(w != null && !w.Unfinished && w.ConGatesOf.Count == 8, "Concourse A with eight gates"); var o0 = w.O; Vector3 C(float x, float y, float z) => o0 + V3(x, y, z);
                foreach (var g in w.ConGatesOf) Note($"  {MapleGates.Name(g.G)}: {(g.Shut ? "shut" : g.S.Name)}{(g.Near ? ", up close" : "")}"); yield return Until(() => w.ConGatesOf.FindAll(c => c.Near).Count > 1, 10); Check(w.ConGatesOf.FindAll(c => c.Near).Count > 1, "real planes behind the nearest gates");
                yield return From("2400-gate-a1", C(3.5f, 1.7f, 14), C(16, 1.5f, 0)); yield return From("2401-down-the-hall", C(6, 2.4f, 12), C(60, 1.6f, 16), 70); yield return From("2402-out-of-the-window", C(26, 1.7f, 2.2f), C(20, -2, -24), 70); yield return From("2403-middle", C(48, 2.6f, 12), C(68, 3.4f, 20), 72);
                yield return From("2404-shops-south", C(43, 1.8f, 11), C(60, 1.4f, 4.5f), 70); yield return From("2405-lounge-side", C(43, 1.8f, 19.5f), C(74, 1.6f, 25), 66); yield return From("2406-charging-table", C(42, 1.8f, 17.6f), C(36.5f, 1, 21.6f), 60);

                // Through the portal with the thumb, no tap.
                var a1 = w.ConGatesOf[0]; You.Place(V3(a1.Door.x, 0, a1.Door.z + 4), 180); yield return Until(() => readyFor != null && readyFor.Con == a1 && readyStep >= 3, 20); Check(readyFor != null && readyFor.Con == a1 && readyStep >= 3, "the plane's insides are ready before you get there"); yield return Push(180, () => InCabin, 14); Check(InCabin && inCabin.Way != null, "walked into the bridge at A1");
                if (InCabin && inCabin.Way != null)
                {
                    var way = inCabin.Way; inCabin.Yaw = 180; inCabin.Pitch = 4; yield return Frames(3); yield return snap("2410-top-of-the-bridge", 0.2f); yield return Go("down the tunnel", V3(way.X, 0, way.Turn + 0.4f)); yield return snap("2411-near-the-cab", 0.2f); yield return Go("into the cab", V3(way.X, 0, way.Door)); if (InCabin) { inCabin.Yaw = 90; inCabin.Pitch = 2; } yield return Frames(3); yield return snap("2412-her-door", 0.2f);
                    yield return Go("through her door", V3(-0.2f, 0, way.Door)); Check(InCabin && inCabin.Aboard, "you're aboard"); if (InCabin) { inCabin.Yaw = 180; inCabin.Pitch = 0; } yield return Frames(3); yield return snap("2413-aboard", 0.2f); if (InCabin) { inCabin.Yaw = -90; } yield return Frames(3); yield return snap("2414-back-at-the-bridge", 0.2f); Check(FlyBlockMine(inCabin.St) != null, "she isn't yours to fly: " + FlyBlockMine(inCabin.St));
                    yield return Go("back to the cab", V3(way.X, 0, way.Door)); yield return Go("out of the side door", way.Side); if (InCabin) { inCabin.Yaw = 0; inCabin.Pitch = 18; } yield return Frames(3); yield return snap("2415-top-of-the-steps", 0.2f); yield return Go("down the steps to the ramp", way.Foot + V3(0, 0, 1.2f), () => !InCabin); yield return Still(); yield return Frames(4);
                    Check(!InCabin && ShopIn == null && You.gameObject.activeInHierarchy, "standing on the ramp at " + You.transform.position); var st = MapleGates.Of(0); Check(st.Near != null && Flat(You.transform.position - st.Steps.at).magnitude < 4, "the real stand is there"); yield return snap("2416-on-the-ramp", 0.6f);
                    { var q = Quaternion.Euler(0, st.Yaw, 0); Vector3 S(float x, float y, float z) => st.Wall + q * V3(x, y, z); yield return From("2417-ramp-from-behind", S(-20, 5, -58), S(0, 3, -22), 62); yield return From("2418-loaders", S(22, 1.8f, -26), S(4, 2.2f, -16), 66); yield return From("2419-under-the-bridge", S(-13, 1.7f, -16), S(-4, 3.6f, -7), 70); yield return From("2420-the-row", st.Wall + q * V3(-30, 26, -90), st.Wall + q * V3(-60, 0, -10), 66); }
                    // Walk out and in again: the steps take you up by themselves.
                    float back = Quaternion.LookRotation(-st.Steps.up).eulerAngles.y; You.Place(st.Steps.at - st.Steps.up * 6, back + 180); yield return Frames(10); yield return Until(() => nearStands.Exists(n => n.St == st && n.Up != null), 10); doorScan = 0; yield return Frames(6); yield return Push(back + 180, () => veilTo > 0 || InCabin, 12); Check(veilTo > 0 || InCabin, "walking to the steps takes you up"); yield return Until(() => InCabin, 40); yield return Still();
                    Check(InCabin && inCabin.Way != null && inCabin.Me.y < 0.5f, "at the bottom of the bridge's steps"); if (InCabin && inCabin.Way != null) { way = inCabin.Way; yield return Go("up the steps", V3(way.Side.x, 0, way.Door)); yield return Go("through the side door", V3(way.X, 0, way.Door)); yield return Go("up the tunnel into the hall", V3(way.X, 0, way.Wall + 2.4f), () => !InCabin); Check(ShopIn == pier && Hall.In == pier && You.gameObject.activeInHierarchy, "back in the concourse at " + (You.transform.position - pier.O)); yield return snap("2421-back-in-the-hall", 0.5f); }
                }
                if (InCabin) OffPlane();
                // Every other gate that's open lets you in too, on both sides of the hall and in every concourse.
                for (int g = 1; g < 24; g++)
                {
                    AtGate("", g); yield return Frames(6); var c = pier.ConGatesOf[g % 8]; if (c.Shut) { You.Place(V3(c.Door.x, 0, c.Door.z - c.Dir * 1.5f), 0); yield return Push(c.Dir > 0 ? 0 : 180, () => InCabin, 2); Check(!InCabin, MapleGates.Name(g) + " is shut"); if (InCabin) OffPlane(); continue; }
                    You.Place(V3(c.Door.x, 0, c.Door.z - c.Dir * 2.5f), c.Dir > 0 ? 0 : 180); yield return Push(c.Dir > 0 ? 0 : 180, () => InCabin, 12); bool ok = InCabin && inCabin.Way != null; Check(ok, MapleGates.Name(g) + ": into the bridge"); if (!ok) { if (InCabin) OffPlane(); continue; } var way = inCabin.Way; yield return Go("  down it", V3(way.X, 0, way.Door)); yield return Go("  aboard the " + c.S.Name, V3(-0.2f, 0, way.Door)); if (g == 17 || g == 23) { inCabin.Yaw = 180; yield return Frames(3); yield return snap("242" + (g == 17 ? 4 : 5) + "-" + c.S.Id, 0.2f); } OffPlane(); Check(ShopIn == pier && You.gameObject.activeInHierarchy, "  and off again");
                }
                LeaveTheHalls(); var b = PocketPet.Town.MapleBay; You.Place(V3(b.xMax + 12, 0, b.center.y - 6), 270); yield return Until(() => fieldParts.Exists(p => p.Name == "Maple hangar" && p.Root != null), 20); Check(fieldParts.Exists(p => p.Name == "Maple hangar" && p.Root != null), "the maintenance hangar has its insides"); yield return Frames(60); yield return From("2430-hangar-front", V3(b.xMax + 30, 5, b.center.y - 24), V3(b.center.x, 5, b.center.y), 62); yield return From("2431-hangar-inside", V3(b.xMax - 5, 1.8f, b.yMin + 8), V3(b.xMin + 14, 3, b.center.y + 4), 72); yield return From("2432-engine-open", V3(b.center.x + 6, 1.8f, b.center.y - 14), V3(b.center.x + 1, 2.4f, b.center.y - 4), 62);
                yield return Push(270, () => You.transform.position.x < b.xMax - 6, 12); Check(You.transform.position.x < b.xMax - 5, "you walk straight in"); yield return snap("2433-standing-in-it", 0.4f);
            }
            else
            {
                // A gate of your own, with a plane at it.
                AtGate("", 10); yield return Frames(20); var pod = pier.GatePods[2]; Check(pod.Acts.Exists(a => a.Name == "This gate for your airline" && a.Blocked?.Invoke(Save) == null), "the desk at B3 rents you the gate"); yield return snap("2440-before", 0.3f); GateDial(10); yield return Frames(4); yield return snap("2441-rent-dial", 0.8f); int most = Air.MostRoutes; Take("Rent Gate B3"); yield return Frames(4); Check(MapleGates.Mine[10] && Air.MostRoutes == most + 2, "B3 is yours, and there's room for two more routes"); yield return Until(() => pier.ConGatesOf[2].Key == pier.GateKeyIn(10), 10); yield return Frames(20); Check(pier.ConGatesOf[2].Shut, "nothing stands there yet"); yield return snap("2442-your-colors", 0.4f);
                var p = Save.planes[0]; GateDial(10); yield return Frames(4); yield return snap("2443-which-plane", 0.8f); Take(p.Spec.Name); yield return Frames(6); Check(DockOf(p) != null, "the 737 lives at B3"); yield return Until(() => !pier.ConGatesOf[2].Shut && pier.ConGatesOf[2].Near, 15); Check(!pier.ConGatesOf[2].Shut, "and stands behind the glass"); var o = pier.O; yield return From("2444-your-gate", o + V3(36, 1.8f, 13), o + V3(49, 2, 0), 66); yield return From("2445-your-plane", o + V3(58, 1.7f, 2.2f), o + V3(56, -2, -24), 72);
                Check(MapleGates.NoFit(Save.planes[1].Spec, 10) != null && MapleGates.NoFit(Save.planes[1].Spec, 23) == null, "the 787 only fits the long stands");
                // Down your bridge, into her seat, and out onto the field.
                var c = pier.ConGatesOf[2]; You.Place(V3(c.Door.x, 0, c.Door.z - c.Dir * 2.5f), 180); yield return Push(180, () => InCabin, 12); Check(InCabin && inCabin.St.Own == p, "aboard your own plane"); if (InCabin) { yield return Go("down your bridge", V3(inCabin.Way.X, 0, inCabin.Way.Door)); yield return Go("aboard", V3(-0.2f, 0, inCabin.Way.Door)); Buckle(); Check(CabinAct().Say == "Start up", "the button starts her up"); StartUp(); yield return Until(() => Hud.Dial != null, 40); yield return Still(); }
                Check(InCabin && inCabin.St.Con == null && ShopIn == null, "now it's the real one outside"); yield return snap("2446-in-the-seat-at-the-gate", 0.4f); Take("Push back"); yield return Until(() => InPlane, 40); yield return Still(); Check(InPlane, "pushed back, engines running"); if (InPlane) { Note($"  on the lane at {flyer.Pos}, heading {flyer.Yaw:0}"); Check(!HitStood(flyer.Pos + Vector3.up * 3), "clear of everything"); yield return snap("2447-pushed-back", 0.8f); FlightDone(); yield return Frames(3); yield return Still(); Check(DockOf(p) != null, "shut down by the gate: the tug puts her back at it"); }
                if (InCabin) OffPlane(); yield return Frames(10); Check(ShopIn == null && You.gameObject.activeInHierarchy, "on the ramp beside her at " + You.transform.position); var s = MapleGates.Of(10); yield return Until(() => s.Near != null && stood.Exists(x => x.Own == p && x.Up), 20); { var q = Quaternion.Euler(0, s.Yaw, 0); yield return From("2448-your-stand", s.Wall + q * V3(-26, 9, -52), s.Wall + q * V3(0, 4, -14), 62); yield return From("2449-nose-to-the-glass", s.Wall + q * V3(9, 1.7f, -9), s.Wall + q * V3(-2, 4, -4), 72); }

                // The crew takes her out and brings her home.
                var r = Air.Open(AirWorld.Of("MPL"), AirWorld.Of("LAX"), Save.day); Air.Add(p, r); airRunBusy = 0; airMoving.Clear(); Transform T() { foreach (Transform x in transform) if (x.name == p.Spec.Name && x.GetComponent<AudioSource>() != null) return x; return null; } var trip = new AirTrip { route = r.id, left = Air.A.clock, go = 9000, turn = 60, back = 9000 }; p.trip = trip; float t0 = Time.time; AirLeft(p, trip); yield return Until(() => T() != null, 30); int shot = 0;
                foreach (float wait in new[] { 6f, 16f, 40f, 75f, 110f }) { yield return Until(() => Time.time - t0 > wait || T() == null, 200); var t = T(); if (t == null) break; Note($"  leaving {Time.time - t0:0} s: {t.position}, heading {t.eulerAngles.y:0}"); if (shot < 3) yield return From((2450 + shot) + "-leaving", t.position + V3(-34, 16, -46), t.position + V3(0, 3, 0), 60); shot++; }
                yield return Until(() => T() == null, 300); Check(T() == null && !airMoving.Contains(p.tail), $"gone after {Time.time - t0:0} s"); mapleDue = 0; yield return Frames(20); Check(MapleGates.Home[10] == null, "her gate is empty"); p.trip = null; airMoving.Clear(); t0 = Time.time; AirHome(p, trip); yield return Until(() => T() != null, 30); Check(T() != null, "on her way in"); shot = 0;
                foreach (float wait in new[] { 30f, 80f, 130f }) { yield return Until(() => Time.time - t0 > wait || T() == null, 260); var t = T(); if (t == null) break; Note($"  coming {Time.time - t0:0} s: {t.position}, heading {t.eulerAngles.y:0}"); yield return From((2453 + shot++) + "-coming", t.position + V3(-34, 16, -46), t.position + V3(0, 3, 0), 60); }
                yield return Until(() => T() == null, 300); yield return Until(() => stood.Exists(x => x.Own == p && x.Up), 30); Check(stood.Exists(x => x.Own == p && x.Up) && DockOf(p) != null, $"back at B3 after {Time.time - t0:0} s");

                // The whole concourse, and a day the purse can't pay for.
                for (int g = 8; g < 16; g++) if (!Save.airline.gates.Contains(g)) Save.airline.gates.Add(g); GatesFromSave(); Check(MapleGates.AllOf(1), "all of Concourse B"); AtGate("", 0); yield return Frames(6); AtGate("", 12); yield return Frames(30); Check(pier.ConBrand != "", "the hall wears your colors"); o = pier.O; yield return From("2456-your-concourse", o + V3(5, 3, 15), o + V3(60, 3, 15), 72); yield return From("2457-your-end-wall", o + V3(20, 3, 17), o + V3(0, 6, 15), 66);
                Save.airline.purse = 30000; airQuiet = true; Air.Run(1441); airQuiet = false; Check(Save.airline.gates.Count < 8 && Save.airline.purse >= 0, "short of money, the airport takes gates back: " + Save.airline.gates.Count + " left, purse " + Save.airline.purse);
            }
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
