using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The "back" tour: the second half of Act 3 played from the lab to the border by a pilot of its own. The snow, the trucks with nobody
    /// in them, the drop, nine levels down and everybody out, and then out again the quick way. Pictures 3500 and up, back-report.txt.
    public partial class Life
    {
        IEnumerator BackShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 3500; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "back-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook; ThumbWatch = true;
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(34, t.Length)); }
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { if (pic > 3599) yield break; Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"    picture {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            IEnumerator Both(string name) { yield return Still(name); SuitView(true); yield return null; yield return null; yield return Still(name + "-helmet"); SuitView(false); }
            void Blind(bool on) { blind = on; Rig.Cam.cullingMask = on ? 0 : drawn; Time.captureDeltaTime = on ? 1 / 30f : 0; } IEnumerator Go(float s, Func<bool> until = null) { while (s > 0 && (until == null || !until())) { s -= Time.deltaTime; yield return null; } }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 11 * 60; Save.hounds = 0; Save.beachHomes[ManorHome] = 0; Save.mine = new MineSave { next = PitMissions, picks = new List<string> { "goback" } }; Save.suits = new SuitSave { next = 19, flown = true }; Save.suits.built.Add(2); Save.suits.built.Add(3); suitMade = false; SuitAway(); Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 60;
            { var none = Wings.Select(w => w.Icon).Concat("snowflake fire package door delivery-truck parachute bomb elevator stopwatch boxing-glove shield house warning busts-in-silhouette crescent-moon speech-balloon".Split(' ')).Where(a => ActIcons.Art(a) == null).ToList(); Check("every picture is there", none.Count == 0, string.Join(", ", none)); }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; Rig.Snap(); yield return Go(1); float before = PerfLog.UsedGb, top = before; Check("a place in the snow for the plane", FindWreckSpot(Town.Solids), $"{wreckSpot:0}, {wreckYaw:0}");

            Blind(true); var hand = new SuitFlight.Hands(); suitHands = () => hand; var seen = new HashSet<string>(); float began = Time.time, punched = 0; List<Vector2Int> path = null; float pathAt = 0; void Tap() { if (Time.time < punched + 0.55f) return; punched = Time.time; PressStrike(true); PressStrike(false); }
            foreach (var (m, end, pick) in new[] { (19, 19, 0), (20, 20, 0), (21, 22, 0), (22, 22, 1) })
            {
                if (m == 20 && !Save.suits.built.Contains(4)) Save.suits.built.Add(4); if (m > 20 && !Save.suits.built.Contains(5)) Save.suits.built.Add(5); int lost = 0, falls = 0, moved = 0; bool walkedIn = false, down = false; string goal = ""; float goalSince = Time.time, sayAt = 0, dialAt = 0, from = Time.time, fightFor = 0, hounded = 0, stillFor = 0, overBy = 0, upTill = 0; var stillAt = Vector3.zero; bool ok = true;
                Note($"---- mission {m}, {WingOf(m).Name}, at {from - began:0} s, {PerfLog.UsedGb:0.00} GB"); StartWing(m);
                while (WingsOn && Time.time - from < 1500)
                {
                    yield return null; float now = Time.time, dt = Time.deltaTime; top = Mathf.Max(top, PerfLog.UsedGb); string g = chip != null && chip.gameObject.activeSelf ? chipText.text : ""; if (g.StartsWith("Get back into the suit")) g = "Get into the suit"; hand = new SuitFlight.Hands { Yaw = suitYaw, Pitch = 0 }; if (suitFell && !down) falls++; down = suitFell;
                    if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = now; if (now - dialAt > 0.9f) { yield return Still("choice"); Hud.CloseModal(); chose = goal.StartsWith("Get") || !InMine || mine.Id != "mine" ? 0 : pick; dialAt = 0; } continue; } dialAt = 0; if (now - sayAt > 2.2f) { sayAt = now; skip = true; }
                    string key = g.StartsWith("Out.  ") ? "Out" : g; if (key != goal) { goal = key; goalSince = now; fightFor = hounded = overBy = 0; path = null; if (g == "Once more, from the start") { lost++; Note($"  lost it at {now - from:0} s"); } if (g != "" && seen.Add(m + pick + key)) { yield return Go(1.3f); Note($"  {now - from:0} s: {g}" + (InMine ? $" ({mine.Id}, {falls} falls)" : "")); yield return Still(Slug(key)); } continue; }
                    if (now - goalSince > 170) { ok = false; Check("\"" + g + "\" can be done", false, $"suit {suitOn} {SuitIs} at {(suitOn ? suitFly.Pos - (InMine ? mine.O : Vector3.zero) : You.transform.position):0.0}, goal {(goalAt - (InMine ? mine.O : Vector3.zero)):0.0}, {suitFly.Now}, {Lab.At}, foes {foes.Count(x => x.Active)}, trucks {trucks.Count(t => !t.Out)}"); yield return Both("stuck"); break; }

                    if (!suitOn)
                    {
                        if (InMine) continue; if (LabBusy) { goalSince = now; continue; } if (g.StartsWith("Get into") || g.StartsWith("Take ")) { int which = g.StartsWith("Take") ? Enumerable.Range(0, 8).First(k => k == 7 || g.StartsWith("Take " + SuitKind.Of(k).Name)) : 1; if (Lab.Down && labRoom != null && labRoom.Ready) { if (which != SuitIs) LabTake(which); else if (labDoes == LabDoes.Nothing) LabSuitUp(); } else if (suitComing < 0) { if (suitThing != null && SuitIs == which && Flat(suit.transform.position - You.transform.position).magnitude < 20) WearSuit(); else walkedIn = false; } }
                        if (!Lab.Down && !walkedIn && suitComing < 0) { walkedIn = true; var t = Manor.At(14.6f, -93.5f); You.Place(new Vector3(t.x, 0, t.z), 180); Rig.Snap(); float w = Time.realtimeSinceStartup; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - w < 90) yield return null; var d = Manor.At(4, -94.6f); Lab.Put(Lab.Level.Below, d); You.Place(new Vector3(d.x, 0, d.z), 180); Rig.Snap(); yield return Go(1.5f); continue; }
                        if (workOn) { if (Flat(workAt - You.transform.position).magnitude < workReach * 0.9f) { if (now > workedAt + 0.45f) { if (seen.Add("work" + workWord)) { ThumbWork(); if (workSee != null) { float at_ = Yaw(workSee.Value - You.transform.position); You.ResetAll(); You.transform.rotation = Quaternion.Euler(0, at_, 0); Rig.ShoulderFrom(at_); Rig.Snap(); } yield return Go(0.55f); ThumbWork(); yield return Go(0.15f); yield return Still(Slug(workWord)); continue; } ThumbWork(); } } else if (Mathf.Repeat(now, 1.5f) < 0.04f) You.WalkTo(workAt); } else if (goalAt != null && Mathf.Repeat(now, 1.5f) < 0.04f) { var way = goalAt.Value; way.y = 0; You.WalkTo(way); }
                        if (now - goalSince > 20 && Lab.Down && (goalAt != null || workOn)) { var way = LabNear(workOn ? workAt : goalAt.Value); way.y = 0; You.Place(way, 0); } continue;
                    }
                    var f = suitFly; if (LabBusy) { goalSince = now; continue; } if (falls > 3) suitHull = Mathf.Max(suitHull, 60);
                    if (!InMine && Lab.Down) { int need = m == 20 || m == 21 ? 5 : m == 19 ? 4 : 1; if (g.StartsWith("Ines ") || g.StartsWith("Talk") || g.StartsWith("Take ") && SuitIs != need || g.StartsWith("Not the")) LeaveSuit(); else hand.Up = Mathf.Repeat(now, 1) < 0.5f; continue; }
                    if (!InMine && (g.StartsWith("Ines is at the bench") || g.StartsWith("Take ") && !suitPinned && SuitIs != (m == 20 || m == 21 ? 5 : m == 19 ? 4 : 1) || g.StartsWith("Not the"))) { LeaveSuitNow(f.Pos, f.Yaw); SuitAway(); suitMade = false; walkedIn = false; yield return Go(0.5f); continue; }

                    // Hounds, wherever they are.
                    if (hound != null && houndNow != HoundIs.Sleep && houndNow != HoundIs.Dead && (g == "Stop it" || g == "The other one" || g == "Keep it off them"))
                    {
                        hounded += dt; hand.Yaw = Yaw(houndAt - f.Pos); float d = Flat(houndAt - f.Pos).magnitude; if (d < 6) Tap(); else if (d > 30) hand.Stick = Vector2.up; if (hounded > 3 && hounded < 9 && seen.Add("hound" + m + pick + Save.hounds + (int)(hounded / 3))) yield return Both("the-hound"); if (hounded > 9) houndHp = Mathf.Min(houndHp, HoundFull * 0.5f); if (hounded > 17) HoundDies(hound.Middle); else suitHull = Mathf.Max(suitHull, 40); continue;
                    }
                    if (g.StartsWith("Hold the arrow and lift") || g.StartsWith("Keep it up")) { hand.Up = f.Heat < 0.93f; if (bar > 0.5f && seen.Add("lift" + m + g)) yield return Both("lifting"); continue; }
                    if (g.StartsWith("Hold the arrow. One")) { hand.Yaw = 60; hand.Up = now - goalSince > 1.4f && now - goalSince < 3.2f; hand.Stick = Vector2.up * 0.4f; if (f.Pos.y - FlyFloor(f.Pos) > 10 && seen.Add("jump")) yield return Both("the-jump"); continue; }
                    if (g.StartsWith("Hold the arrow")) { hand.Up = true; continue; }
                    if (g.StartsWith("Green")) { if (seen.Add("green")) yield return Both("green-light"); hand.Yaw = 180; hand.Stick = Vector2.up; continue; }
                    if (g.StartsWith("Steer")) { if (goalAt != null) hand.Yaw = Yaw(goalAt.Value - f.Pos); hand.Stick = Vector2.up; float high = f.Pos.y - FlyFloor(f.Pos); if (high < 240 && seen.Add("fall1")) yield return Both("falling"); if (high < 60 && seen.Add("fall2")) yield return Both("nearly-down"); continue; }
                    if (g.StartsWith("Four trucks"))
                    {
                        var t = trucks.Where(x => !x.Out && x.H.T != null && hefted != x.H && !thrown.Contains(x.H)).OrderBy(x => now < x.Stun ? 0 : 1).ThenBy(x => (x.H.T.position - f.Pos).sqrMagnitude).FirstOrDefault(); if (t == null) continue; var way = t.H.T.position - f.Pos; float d = Flat(way).magnitude; hand.Yaw = Yaw(way); if (seen.Add("trucks")) { yield return Go(3); yield return Both("the-trucks"); }
                        if (hefted != null) { if (seen.Add("heft")) { yield return Go(0.8f); yield return Both("holding-a-truck"); } if (now - carryAt > 1.4f) Tap(); } else if (now < t.Stun) { if (d > 4.4f) hand.Stick = Vector2.up; else Tap(); } else if (t.Charging && d < 11) Tap(); suitHull = Mathf.Max(suitHull, 35); if ((fightFor += dt) > 95) { fightFor = 60; Note("  helped with a truck"); HurtTruck(t, 999); } continue;
                    }
                    if (g.StartsWith("Hold the fist") && goalAt != null) { hand.Yaw = Yaw(goalAt.Value - f.Pos); if (!strikeHeld) PressStrike(true); if (bar > 0.4f && seen.Add("burn")) yield return Both("burning-the-hold"); continue; } if (strikeHeld) PressStrike(false);

                    if (InMine || g.StartsWith("Get under") || g.StartsWith("Get back") || g.StartsWith("Ines is at the store"))
                    {
                        // On foot, along whatever way the floor is open.
                        if (f.Now != SuitFlight.Way.Stand) hand.Down = true; var foe = InMine ? NearestFoe() : null; bool fight = foe != null && (foe.Value - f.Pos).magnitude < 26 && mine.MineClear(f.Pos + Vector3.up * 1.3f, foe.Value); Vector3? to = fight ? foe : goalAt; if (to == null) continue; float d = Flat(to.Value - f.Pos).magnitude;
                        if (fight) { fightFor += dt; if (fightFor > 1.2f && seen.Add("fight" + mine.Id + (mine.Id == "climb" ? climbAt / 2 : 0) + m + pick)) yield return Both("fight-" + mine.Id); if (d < 3) Tap(); if (fightFor > 40) { fightFor = 34; var one = foes.Where(x => x.Active).OrderBy(x => (x.Pos - f.Pos).sqrMagnitude).First(); moved++; HitFoe(one, 999, one.Pos + Vector3.up); } }
                        else if (d < 2.6f && (g.StartsWith("Through the gate") || g.StartsWith("Break the chain"))) { hand.Yaw = Yaw(to.Value - f.Pos); if (g.StartsWith("Through") && mine.PitGateOpen(climbAt - 1)) { hand.Yaw = Yaw(-mine.PitGateAhead(climbAt - 1)); hand.Stick = Vector2.up; } else { if (d > 1.3f && g.StartsWith("Through")) hand.Stick = new Vector2(0, 0.4f); if (g.StartsWith("Through")) hand.Yaw = Yaw(-mine.PitGateAhead(climbAt - 1)); Tap(); } if (seen.Add("gate" + climbAt)) yield return Still("at-the-gate"); continue; }
                        else if (g.StartsWith("Through the gate") && mine.PitGateOpen(climbAt - 1)) to = mine.PitGateAt(climbAt - 1) - mine.PitGateAhead(climbAt - 1) * 3;
                        if (d < (g.StartsWith("Hold") ? 0.6f : 1.4f)) { if (g.StartsWith("Stand still") && bar > 0.3f && seen.Add("charge" + g)) yield return Still("a-charge"); continue; }
                        var next = to.Value; if (InMine && d > 2.5f) { if (path == null || now > pathAt) { pathAt = now + 0.6f; Vector2Int c0 = HouseGrid.ToCell(f.Pos), c1 = HouseGrid.ToCell(to.Value); if (!mine.Grid.Walkable(c0)) c0 = mine.Grid.NearestWalkable(c0, c1); if (!mine.Grid.Walkable(c1)) c1 = mine.Grid.NearestWalkable(c1, c0); path = mine.Grid.FindPath(c0, c1, true); } if (path != null && path.Count > 1) { int k = 0; float least = 1e9f; for (int i = 0; i < path.Count; i++) { float q = Flat(HouseGrid.ToWorld(path[i]) - f.Pos).sqrMagnitude; if (q < least) { least = q; k = i; } } next = HouseGrid.ToWorld(path[Mathf.Min(k + 1, path.Count - 1)]); } }
                        hand.Yaw = Yaw(next - f.Pos); hand.Stick = stillFor < 0.7f ? Vector2.up : new Vector2(Mathf.Repeat(stillFor, 2) < 1 ? 1 : -1, 0.5f); if (Flat(f.Pos - stillAt).magnitude > 0.8f) { stillAt = f.Pos; stillFor = 0; } else if ((stillFor += dt) > 4) { stillFor = 0; moved++; if (moved < 12) Note($"  stood still at {f.Pos - (InMine ? mine.O : Vector3.zero):0.0} in \"{g}\", put forward"); var p = path != null && path.Count > 1 && InMine ? HouseGrid.ToWorld(path[Mathf.Min(3, path.Count - 1)]) : next; p.y = FlyFloor(p); f.Stand(p, hand.Yaw); }
                        if (g.StartsWith("Lead them") && freed.Count > 4 && now - goalSince > 5 && seen.Add("column" + climbAt)) yield return Still("the-column"); if (key == "Out" && now - goalSince > 12 && seen.Add("running")) yield return Both("running"); continue;
                    }

                    // In the air: most of the way at once, and the last of it properly.
                    if (goalAt == null) { hand.Up = g.StartsWith("Hold the arrow"); continue; } { var to = goalAt.Value; var gap = to - f.Pos; float flat = Flat(gap).magnitude; if (flat > 420) { f.Throw(to + new Vector3(260, 70, 160), new Vector3(-40, 0, -24)); suitYaw = Yaw(-new Vector3(260, 0, 160)); continue; } if (f.Now == SuitFlight.Way.Stand && flat > 7) { hand.Up = true; continue; } hand.Yaw = flat > 1.2f ? Yaw(gap) : suitYaw; if (flat > 46) { if ((f.Pos - stillAt).magnitude > 8) { stillAt = f.Pos; stillFor = 0; } else if ((stillFor += dt) > 2.5f) { stillFor = 0; overBy += 60; upTill = now + 3; } if (now < upTill) { hand.Up = true; hand.Stick = Vector2.zero; continue; } hand.Rim = f.Heat < 0.93f; hand.Stick = Vector2.up; hand.Pitch = Mathf.Clamp((to.y + 20 + overBy - f.Pos.y) * 1.2f, -40, 50); if (flat < 160 && seen.Add("near" + g)) yield return Both("coming-in"); continue; } hand.Stick = new Vector2(0, Mathf.Clamp(flat / 12, 0, 1)); hand.Down = flat < 7 || f.Pos.y > to.y + 28; if (flat < 1) hand.Stick = Vector2.zero; }
                }
                if (strikeHeld) PressStrike(false); Check($"{WingOf(m).Name}{(pick > 0 ? ", the quick way" : "")} finished", ok && !WingsOn && Save.suits.next > end, $"next {Save.suits.next}, {Time.time - from:0} s"); Check("  without help", lost == 0 && moved < 6, $"{lost} lost, {falls} falls, {moved} times helped along"); if (m >= 21) Note($"  {Save.mine.saved} people out, mine {(Save.mine.blown ? "gone" : "still there")}"); if (WingsOn) StopWing(); yield return Go(2.5f); Save.suits.next = Mathf.Max(Save.suits.next, end + 1); Check("  everything's put away after it", !InMine && mine == null && wingRoot == null && !suitPinned && houndTown == null && trucks.Count == 0 && freed.Count == 0 && foes.Count == 0 && (CameraRig.Cave == null || CameraRig.Cave == Lab.Fit) && !WarLight.On, $"mine {mine != null}, trucks {trucks.Count}, foes {foes.Count}"); yield return Still("after-" + m); if (suitOn) { suitHull = 100; suitFly.Heat = 0.2f; }
            }
            Blind(false); suitHands = null; Note($"memory {before:0.00} GB before, {top:0.00} at most, {PerfLog.UsedGb:0.00} now"); Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}
