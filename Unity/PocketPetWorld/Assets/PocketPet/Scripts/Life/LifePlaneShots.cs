using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for the planes you can own. "planes" (shots 1600-1699): Summit Aircraft at Maple International from outside and in, up the
    /// steps into every plane, a seat, the cockpit and out again, then buying, leasing, painting, sending one to Eastgate and missing payments.
    /// "planes2" and "planes3" walk into the other 24 as they are brought out. "planesfly1" to "planesfly6" (shots 1700-1879): six planes each, flown off Maple's long runway from the pilot's seat and landed again.
    public partial class Life
    {
        IEnumerator PlaneShots(Func<string, float, IEnumerator> snap, string folder, int part)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "planes-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 500000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); stoodFor = null;
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            // From a spot of its own, with you beside it.
            IEnumerator From(string name, Vector3 eye, Vector3 at, float fov = 62)
            {
                var stand = new Vector3(eye.x, 0, eye.z); You.Place(stand, 0); You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.Root.gameObject.SetActive(false);
                void Look() { Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); Rig.Cam.fieldOfView = fov; Rig.Focus = eye; } Look(); yield return Frames(10); Look(); yield return snap(name, 0.8f); Hud.Root.gameObject.SetActive(true); You.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview;
            }

            You.Place(new Vector3(1490, 0, 1690), 0); var lot = stood; yield return Until(() => (lot = stood.FindAll(s => s.Lost == null)).Count > 0 && lot.TrueForAll(s => s.Up), 90); Check(lot.Count == PocketPet.Town.SummitSets.Length && lot.TrueForAll(s => s.Up), $"{lot.Count} planes standing on the lot of {PocketPet.Town.SummitSets.Length}");
            foreach (var st in lot) { long tris = 0; int n = 0; foreach (var f in st.T.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) { tris += f.sharedMesh.GetIndexCount(0) / 3; n++; } Note($"  {st.S.Id}: {n} shapes, {tris} triangles, at {st.At}"); }
            if (part == 1)
            {
            yield return From("1600-lot-from-the-air", new Vector3(1600, 85, 1570), new Vector3(1450, 0, 1705)); yield return From("1601-hall-from-the-road", new Vector3(1580, 2.6f, 1612), new Vector3(1540, 4, 1665)); yield return From("1602-front-door", new Vector3(1558.5f, 1.65f, 1652), new Vector3(1530, 2.4f, 1652), 70);
            yield return From("1603-lounge", new Vector3(1547, 1.65f, 1650), new Vector3(1514, 2.2f, 1661), 74); yield return From("1604-two-indoors", new Vector3(1506, 1.65f, 1653), new Vector3(1530, 2.2f, 1652), 80); yield return From("1605-the-row", new Vector3(1492, 1.7f, 1690), new Vector3(1400, 6, 1735), 66);
            yield return From("1606-small-ones", new Vector3(1440, 1.7f, 1672), new Vector3(1476, 2, 1644), 66); yield return From("1607-the-747", new Vector3(1258, 1.7f, 1700), new Vector3(1276, 9, 1745), 74); yield return From("1608-price-board", new Vector3(1396 - 3.6f, 1.7f, 1712), new Vector3(1396 - 3.6f, 1.6f, 1722), 60); Save.minute = 21 * 60 + 30; yield return Frames(6); yield return From("1609-hall-at-night", new Vector3(1490, 3, 1612), new Vector3(1528, 4, 1655)); yield return From("1610-lot-at-night", new Vector3(1492, 2.4f, 1690), new Vector3(1400, 6, 1735), 66); Save.minute = 14 * 60; yield return Frames(6);

            }
            // Every one: walk up to the steps, look round, sit in the back, sit up front, and walk out by the door.
            int shot = part == 1 ? 1620 : 2600 + (part - 2) * 12; int first = PocketPet.Town.SummitSets.Length * (part - 1);
            for (int at = first; at < Mathf.Min(first + PocketPet.Town.SummitSets.Length, AirSpec.Fleet.Length); at++)
            {
                var s = AirSpec.Fleet[at]; SummitBring(s.Id); yield return Until(() => stood.Exists(x => x.Lost == null && x.S == s && x.Up), 60);
                string id = s.Id, n = (shot++).ToString(); var st = stood.Find(x => x.Lost == null && x.S == s); if (st == null) { Check(false, id + ": not standing"); continue; } var turn = Quaternion.Euler(0, st.Yaw, 0); var foot = DoorAt(st);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; var from = foot + turn * new Vector3(-5, 0, 0); You.Place(from, st.Yaw + 90); yield return Until(() => readyFor == st && readyStep >= 3, 20); bool ready = readyStep >= 3; Check(st.Up && ready, $"{id}: ready as you walk up"); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = foot; Rig.Yaw = st.Yaw + 60; Rig.Pitch = 14; Rig.Distance = 17; Rig.Snap(); yield return snap(n + "-" + id + "-steps", 0.3f);
                // The stick, pushed: a door only opens to somebody walking.
                if (!s.SitOnly) { Rig.Yaw = st.Yaw + 90; Rig.Snap(); float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit; Hud.Stick.ShotThumb = thumb; yield return null; for (float w = Time.realtimeSinceStartup; !InCabin && Time.realtimeSinceStartup - w < 14;) { var go = Flat(foot + turn * new Vector3(0.8f, 0, 0) - You.transform.position); go = Quaternion.Euler(0, -Rig.Cam.transform.eulerAngles.y, 0) * go; Hud.Stick.ShotThumb = thumb + new Vector2(go.x, go.z).normalized * 85 * unit; yield return null; } Hud.Stick.ShotThumb = null; yield return null; }
                if (s.SitOnly && !InCabin) StepAboard(st); else Check(InCabin, id + ": walked in by the steps"); if (!InCabin) StepAboard(st); if (!InCabin) { Check(false, id + ": can't get in at all"); continue; } var o = inCabin;
                if (!s.SitOnly)
                {
                    yield return snap(n + "-" + id + "-cabin", 0.3f); AirCabin.Spot seat = null; foreach (var p in o.C.Spots) if (p.Kind == "seat" && (seat == null || Mathf.Abs(p.At.z - s.Z(s.Length * 0.5f)) < Mathf.Abs(seat.At.z - s.Z(s.Length * 0.5f)))) seat = p;
                    if (seat != null) { o.Seat = seat; var l = SeatLook(seat); o.Yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg + (seat.At.x > 0 ? 58 : -58); o.Pitch = 2; yield return snap(n + "-" + id + "-seat", 0.3f); GetUp(); Check(o.C.Floor(o.Me.x, o.Me.z, o.Me.y, out _), id + ": stands up onto the floor"); }
                    Check(o.C.Spots.Exists(p => p.Kind == "pit"), id + ": has a way to the pilot's seat"); Buckle();
                }
                yield return snap(n + "-" + id + "-cockpit", 0.3f); Check(CabinAct().Say == "Start up", id + ": the button starts her up");
                if (s.SitOnly) { OffPlane(); }
                else
                {
                    GetUp(); var door = o.C.Spots.Find(p => p.Kind == "out"); Check(door != null, id + ": has a door"); if (door == null) { OffPlane(); continue; } var way = Quaternion.Euler(0, door.Yaw, 0) * Vector3.forward; o.Me = OnTheAisle(o.C, door.At - way * 1.5f); o.Yaw = door.Yaw; o.Away = true; aboardStick = () => Vector2.up; yield return Until(() => !InCabin, 12); aboardStick = null; Check(!InCabin, id + ": walked out by the door"); if (InCabin) OffPlane();
                }
                yield return Frames(4); var me = You.transform.position; bool stuck = Town.Solids.Exists(r => r.Contains(new Vector2(me.x, me.z))); Check(!stuck && !InCabin, $"{id}: back on the ground at {me}{(stuck ? ", inside something solid" : "")}");
            }

            if (part != 1) { Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); yield break; }
            // The board, then the money.
            var cheap = stood.Find(x => x.Lost == null && x.S.Id == "sr22"); You.Place(new Vector3(1508, 0, 1653), 180); yield return Frames(4); PlaneDial(cheap); yield return snap("1650-dial-for-sale", 0.8f); Hud.Dial?.Close(); yield return null;
            int cash = Save.money; TakePlane(cheap, false); yield return Until(() => stood.Exists(x => x.Own != null && x.Up), 20); var mine = stood.Find(x => x.Own != null && x.S.Id == "sr22"); Check(mine != null && cash - Save.money == cheap.S.Card.price, $"bought the SR22 for {cash - Save.money}, {Save.planes.Count} owned"); if (mine == null) { Note(bad + " FAILED"); yield break; }
            PlaneDial(mine); yield return snap("1651-dial-yours", 0.8f); Hud.Dial?.Close(); yield return null; PaintDial(mine); yield return snap("1652-dial-paint", 0.8f); Hud.Dial?.Close(); yield return null; ColorDial(mine, "Tail", mine.Own.fin, h => { }); yield return snap("1653-dial-colors", 0.8f); Hud.Dial?.Close(); Hud.CloseModal(); yield return null;
            mine.Own.body = "#7CC4F0"; mine.Own.fin = "#F06EA9"; mine.Own.stripe = "#F2C230"; mine.Own.engine = "#5E3FA8"; mine.Own.name = "BLUEBIRD"; Repaint(mine); yield return From("1654-painted", new Vector3(1504, 1.8f, 1634), new Vector3(1514, 1.4f, 1641), 58);
            var big = stood.Find(x => x.Lost == null && x.S.Id == "747"); cash = Save.money; TakePlane(big, true); yield return Until(() => stood.Exists(x => x.Own != null && x.S.Id == "747" && x.Up), 20); var jumbo = Owned("747"); Check(jumbo != null && jumbo.leased && cash - Save.money == big.S.Down, $"leased the 747: {cash - Save.money} down, {jumbo?.daily} a day");
            if (jumbo != null)
            {
                cash = Save.money; PlanesNewDay(); Check(cash - Save.money == jumbo.daily, $"a day's payment: {cash - Save.money}"); Save.money = 100; PlanesNewDay(); PlanesNewDay(); Check(jumbo.missed == 2 && FlyBlockMine(stood.Find(x => x.Own == jumbo)) != null, $"missed {jumbo.missed}, locked"); PlanesNewDay(); Check(Owned("747") == null, "three missed: she's gone back"); Save.money = 500000000; yield return Until(() => stood.Exists(x => x.Lost == null && x.Own == null && x.S.Id == "747" && x.Up), 20); Check(stood.Exists(x => x.Lost == null && x.Own == null && x.S.Id == "747"), "the lot has a 747 again");
            }
            // Eastgate, at every size, with yours on it.
            foreach (var id in new[] { "caravan", "737" }) { var st = stood.Find(x => x.Lost == null && x.S.Id == id && x.Own == null); if (st != null) { TakePlane(st, false); yield return Until(() => stood.Exists(x => x.Own != null && x.S.Id == id), 20); } }
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal();
            for (int tier = 1; tier <= 3; tier++)
            {
                Save.fieldTier = tier; ApplyField(); FieldTick(); foreach (var p in Save.planes) if (!Town.FieldArea.Contains(new Vector2(p.x, p.z)) && FieldSpot(p) is (Vector3, float) spot) { var st = stood.Find(x => x.Own == p); if (st != null) Unstand(st); p.At = spot.at; p.yaw = spot.yaw; if (st != null) { st.At = spot.at; st.Yaw = spot.yaw; } } stoodFor = null;
                var here = Save.planes.FindAll(p => Town.FieldArea.Contains(new Vector2(p.x, p.z))); You.Place(new Vector3(1690, 0, tier == 1 ? 800 : tier == 2 ? 900 : 1560), 0); yield return Until(() => here.TrueForAll(p => stood.Exists(x => x.Own == p && x.Up)), 30); Check(here.Count > 0 && here.TrueForAll(p => stood.Exists(x => x.Own == p && x.Up)), $"stage {tier}: {string.Join(", ", here.ConvertAll(p => p.id + " " + p.At))}"); if (here.Count == 0) continue;
                foreach (var p in here) { var st = stood.Find(x => x.Own == p); if (st != null) Check(!NeedsHome(st), $"stage {tier}: the {p.id} may stay there"); }
                var a = here[here.Count - 1]; var s = a.Spec; var f = Quaternion.Euler(0, a.yaw, 0) * new Vector3(s.Span * 0.9f + 6, 0, s.NoseD + s.Length * 0.7f); yield return From("166" + tier + "-eastgate-stage-" + tier, a.At + f + Vector3.up * 3.4f, a.At + Vector3.up * 2, 62);
            }
            cash = Save.money; var sell = stood.Find(x => x.Own != null && x.S.Id == "caravan"); if (sell != null) { LetGoOf(sell, 1000); Check(Owned("caravan") == null && Save.money == cash + 1000, "sold the Caravan"); } Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }

        IEnumerator PlaneFlyShots(Func<string, float, IEnumerator> snap, string folder, int half)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "planesfly-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 500000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); stoodFor = null; Vector2 hand = Vector2.zero;
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            IEnumerator Watch(string name, Vector3 eye, Vector3 at, float fov = 55)
            {
                if (!InPlane || flyer == null) yield break; var ui = flyUi.gameObject.activeSelf; flyUi.gameObject.SetActive(false); float scale = Time.timeScale; if (!flyer.OnGround) Time.timeScale = 0.01f; flyWatch = () => { var c = Rig.Cam.transform; c.position = fieldPlane.TransformPoint(eye); c.LookAt(fieldPlane.TransformPoint(at)); Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.2f; };
                for (int i = 0; i < 3; i++) yield return null; yield return snap(name, flyer.OnGround ? 0.6f : 0); flyWatch = null; Time.timeScale = scale; flyUi.gameObject.SetActive(ui);
            }
            for (int n = (half - 1) * 6; n < Mathf.Min(half * 6, AirSpec.Fleet.Length); n++)
            {
                var s = AirSpec.Fleet[n]; string id = s.Id, shot = (1700 + n * 5).ToString(); SummitBring(id); var home = SummitSpot(id); You.Place(home.at + Quaternion.Euler(0, home.yaw, 0) * (s.Foot + Vector3.left * 3), 0); yield return Until(() => stood.Exists(x => x.Lost == null && x.S == s && x.Up), 60); var st = stood.Find(x => x.Lost == null && x.S == s && x.Up); if (st == null) { Check(false, id + ": not on the lot"); continue; }
                StepAboard(st); if (!InCabin) { Check(false, id + ": can't get in"); continue; } Buckle(); yield return null; flyStick = () => hand; hand = Vector2.zero; TakeControls(); if (!InPlane || flyer == null) { Check(false, id + ": didn't start"); if (InCabin) OffPlane(); continue; }
                yield return snap(shot + "-" + id + "-started", 1); FlyView1(false); yield return Watch(shot + "-" + id + "-on-the-lot", new Vector3(s.Span + 6, 2.6f, s.NoseD + s.Length * 0.6f), new Vector3(0, s.Belly + 1, 0));
                // She has to be able to roll off her stand by herself.
                { var a = flyer.Pos; float c = 0; flyer.Lever = 0.6f; while (InPlane && !flyCrashed && c < 14 && (flyer.Pos - a).magnitude < 12) { c += Mathf.Min(Time.deltaTime, 0.12f); yield return null; } Check(InPlane && !flyCrashed && (flyer.Pos - a).magnitude >= 12, $"{id}: rolls off her stand, {(flyer != null ? (flyer.Pos - a).magnitude : 0):0} m in {c:0} s {flyWhy}"); if (!InPlane || flyCrashed) { yield return Until(() => !InPlane, 40); continue; } }
                // From the start of the long runway.
                var strip = Strips()[1]; var d = strip.Way(0); var start = strip.A + d * (s.Length * 0.8f + 4); flyer.Pos = start; flyer.Yaw = strip.Yaw(0); flyer.V = 0; flyer.Lever = flyer.Power = 0; flyer.OnGround = true; flyCamYaw = flyer.Yaw; flyAir.Follow(start, Vector3.zero); { float until = Time.realtimeSinceStartup + 40; while (InPlane && !flyAir.Ready && Time.realtimeSinceStartup < until) { flyer.Pos = start; yield return null; } }
                {
                    float c = 0, off = -1; flyer.FlapSetting = 1; flyer.Lever = 1;
                    while (InPlane && !flyCrashed && c < 80 && (flyer.OnGround || flyer.Pos.y < 70)) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, strip.Yaw(0)) / 25, -1, 1); hand.y = flyer.OnGround ? (flyer.V > flyer.LiftSpeed ? 0.8f : 0) : 0.5f; if (off < 0 && !flyer.OnGround) { off = (flyer.Pos - start).magnitude; yield return snap(shot + "-" + id + "-lifting-off", 0); } yield return null; }
                    Check(InPlane && !flyCrashed && off > 0 && off < s.Card.need, $"{id}: off the ground after {off:0} m of {s.Card.need:0}, {(flyer != null ? flyer.V * FlightModel.ToKnots : 0):0} knots {flyWhy}"); if (!InPlane || flyCrashed) { yield return Until(() => !InPlane, 40); continue; }
                    // Level, wide open, to see how fast she really is.
                    flyer.FlapSetting = 0; c = 0; float top = 0; while (InPlane && !flyCrashed && c < 9) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.y = Mathf.Clamp((180 - flyer.Pos.y) / 60, -0.5f, 0.5f); hand.x = 0; top = Mathf.Max(top, flyer.V * FlightModel.ToKnots); yield return null; } Note($"  {id}: {top:0} knots after 9 s level, the card says {s.Card.knots}"); yield return Watch(shot + "-" + id + "-in-the-air", new Vector3(-s.Span - 5, -1, s.Length * 0.7f), new Vector3(0, s.Belly, 0));
                    if (!InPlane || flyCrashed) { Check(false, id + ": crashed while flying level " + flyWhy); yield return Until(() => !InPlane, 40); continue; }
                }
                // Down the approach and stopped.
                {
                    var aim = strip.Aim(0); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(strip.Glide[0] * Mathf.Deg2Rad), slow = flyer.StallSpeed, clear = Mathf.Min(620, slow * 11); var at = aim - d * clear + Vector3.up * clear * glide;
                    flyer.FlapSetting = 3; flyer.FlapDeg = 30; slow = flyer.StallSpeed; flyer.Pos = at; flyer.Yaw = strip.Yaw(0); flyer.V = slow * 1.25f; flyer.Lever = flyer.Power = 0.35f; flyer.Gamma = -strip.Glide[0]; flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyAloft = 30; flyCamYaw = flyer.Yaw; flyWorst = 0; flyBounces = 0; flyAir.Follow(at, flyer.Velocity); { float until = Time.realtimeSinceStartup + 40; while (InPlane && !flyAir.Ready && Time.realtimeSinceStartup < until) { flyer.Pos = at; yield return null; } }
                    float c = 0, reach = Mathf.Clamp(slow * 2.8f, 60, 170); bool down = false; Vector3 touch = default;
                    while (InPlane && !flyCrashed && c < 90)
                    {
                        float dt = Mathf.Min(Time.deltaTime, 0.12f); c += dt; var r = aim - flyer.Pos; float away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), high = strip.A.y + Mathf.Max(0, away) * glide - flyer.Pos.y;
                        hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, strip.Yaw(0) + Mathf.Clamp(-side * 0.8f - Vector3.Dot(flyer.Drift, over) * 0.9f, -12, 12)) / 25, -1, 1);
                        if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; if (flyer.V < 0.1f) break; } else if (flyer.Pos.y - strip.A.y < 8 && away < reach) { flyer.Lever = 0; hand.y = 0.6f; } else { flyer.Lever = Mathf.Clamp(0.33f + (slow * 1.2f - flyer.V) * 0.05f + high * 0.01f, 0, 1); hand.y = Mathf.Clamp((-strip.Glide[0] + high * 0.35f) / 15, -0.95f, 0.4f); }
                        if (!down && flyer.OnGround) { down = true; touch = flyer.Pos; yield return snap(shot + "-" + id + "-down", 0); } yield return null;
                    }
                    if (!InPlane || flyer == null) { Check(false, id + ": no plane on landing"); continue; } float along = Vector3.Dot(flyer.Pos - strip.A, d); Check(!flyCrashed && down && along < strip.Long, $"{id}: {(flyCrashed ? "CRASHED " + flyWhy : "stopped")} {(flyer.Pos - touch).magnitude:0} m after touching, {along:0} of {strip.Long:0} m used"); if (flyCrashed) { yield return Until(() => !InPlane, 40); continue; }
                }
                // The one with a boat hull comes down on the sea as well, and takes off from it.
                if (s.Hull)
                {
                    var back = flyer.Pos; float yaw = flyer.Yaw, c = 0; var sea = new Vector3(900, 14, PocketPet.Town.SandEdge - 260); flyer.Pos = sea; flyer.Yaw = 90; flyer.V = flyer.StallSpeed * 1.2f; flyer.Lever = 0.2f; flyer.Gamma = -3; flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyAloft = 30; flyCamYaw = 90; flyWorst = 0; flyBounces = 0; flyAir.Follow(sea, flyer.Velocity); yield return null;
                    while (InPlane && !flyCrashed && c < 40 && !(flyer.OnGround && flyer.V < 2)) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.x = 0; if (flyer.OnGround || flyer.Pos.y < 3) flyer.Lever = 0; hand.y = flyer.OnGround ? 0 : flyer.Pos.y < 3 ? 0.4f : -0.15f; yield return null; }
                    Check(InPlane && !flyCrashed && onWater, $"{id}: sits on the water {flyWhy}"); if (!InPlane || flyCrashed) { yield return Until(() => !InPlane, 40); continue; } yield return Watch(shot + "-" + id + "-on-the-water", new Vector3(8, 2.4f, 9), new Vector3(0, 1, 0));
                    c = 0; flyer.FlapSetting = 1; flyer.Lever = 1; while (InPlane && !flyCrashed && c < 60 && (flyer.OnGround || flyer.Pos.y < 20)) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.y = flyer.OnGround ? flyer.V > flyer.LiftSpeed ? 0.8f : 0 : 0.5f; yield return null; } Check(InPlane && !flyCrashed && !flyer.OnGround, $"{id}: off the water again {flyWhy}"); if (!InPlane || flyCrashed) { yield return Until(() => !InPlane, 40); continue; }
                    flyer.Pos = back; flyer.Yaw = yaw; flyer.V = 0; flyer.Lever = flyer.Power = 0; flyer.Gamma = flyer.Pitch = flyer.Bank = 0; flyer.OnGround = true; onWater = false; hand = Vector2.zero; flyAir.Follow(back, Vector3.zero); yield return null;
                }
                LeavePlane(); yield return null; yield return null; Check(!InPlane && (InCabin || s.SitOnly), id + ": engines off, still in the seat"); if (s.SitOnly) yield return Until(() => !InCabin, 10); else { yield return snap(shot + "-" + id + "-shut-down", 0.4f); OffPlane(); } yield return null; Check(!InCabin && st.Up, id + ": out beside her on the runway"); yield return snap(shot + "-" + id + "-beside-her", 0.5f);
                You.Place(st.At + new Vector3(0, 0, -170), 0); yield return Until(() => Flat(st.At - st.BaseAt).magnitude < 1, 15); Check(Flat(st.At - st.BaseAt).magnitude < 1, id + ": back on the lot once you've gone");
            }
            flyStick = null; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
