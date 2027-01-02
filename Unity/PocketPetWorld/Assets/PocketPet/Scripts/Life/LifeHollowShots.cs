using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The "hollow" tour: Act 4 played by a pilot of its own. The suit over the tower, Teo in the lab, the quay with one glove, the way down
    /// under the ice and through the wreck, and Teo over the sea. Pictures 3600 and up, hollow-report.txt.
    public partial class Life
    {
        IEnumerator HollowShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 3600; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "hollow-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook; ThumbWatch = true;
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(34, t.Length)); }
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { if (pic > 3699) yield break; Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"    picture {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            IEnumerator Both(string name) { yield return Still(name); SuitView(true); yield return null; yield return null; yield return Still(name + "-helmet"); SuitView(false); }
            void Blind(bool on) { blind = on; Rig.Cam.cullingMask = on ? 0 : drawn; Time.captureDeltaTime = on ? 1 / 30f : 0; } IEnumerator Go(float s, Func<bool> until = null) { while (s > 0 && (until == null || !until())) { s -= Time.deltaTime; yield return null; } }

            // A way through the water, in steps of three quarters of a meter, round whatever's in it.
            List<Vector3> Through(Vector3 a, Vector3 b)
            {
                const float D = 0.75f; Vector3Int C(Vector3 p) => Vector3Int.RoundToInt((p - a) / D); Vector3 W(Vector3Int c) => a + (Vector3)c * D; var goal = C(b); var open = new SortedSet<(float f, int id)>(); var at = new List<Vector3Int> { Vector3Int.zero }; var cost = new Dictionary<Vector3Int, float> { [Vector3Int.zero] = 0 }; var via = new Dictionary<Vector3Int, Vector3Int>(); open.Add((0, 0)); var end = Vector3Int.zero; float best = 1e9f; int tries = 0;
                while (open.Count > 0 && ++tries < 90000)
                {
                    var top_ = open.Min; open.Remove(top_); var c = at[top_.id]; float h = ((Vector3)(goal - c)).magnitude; if (h < best) { best = h; end = c; } if (h < 1.8f) break;
                    for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) { if (x == 0 && y == 0 && z == 0) continue; var n = c + new Vector3Int(x, y, z); float g = cost[c] + Mathf.Sqrt(x * x + y * y + z * z); if (cost.TryGetValue(n, out float old) && old <= g) continue; var w = W(n) + Vector3.up * 1.35f; if (!mine.IceRoom(w, 0.5f)) continue; cost[n] = g; via[n] = c; at.Add(n); open.Add((g + ((Vector3)(goal - n)).magnitude * 1.3f, at.Count - 1)); }
                }
                var way = new List<Vector3>(); for (var c = end; ;) { way.Add(W(c)); if (!via.TryGetValue(c, out var p)) break; c = p; } way.Reverse(); if (best > 3) Note($"  no way through to {b - mine.O:0.0} from {a - mine.O:0.0}: {best * D:0.0} m short after {tries} tries"); return way;
            }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 11 * 60; Save.hounds = 5; Save.beachHomes[ManorHome] = 0; Save.mine = new MineSave { next = PitMissions, picks = new List<string> { "goback", "teo", "everybody" } }; Save.suits = new SuitSave { next = 23, flown = true }; foreach (int k in new[] { 2, 3, 4, 5 }) Save.suits.built.Add(k); suitMade = false; SuitAway(); Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 60;
            { var none = Wings.Select(w => w.Icon).Concat("eyes crossed-swords warning ear factory house speech-balloon wrench fire ladder high-voltage handshake broken-heart bullseye door ship package boxing-glove zipper-mouth-face gear person-swimming clipboard magnifying-glass-tilted-left anchor sun shield locked dove".Split(' ')).Where(a => ActIcons.Art(a) == null).ToList(); Check("every picture is there", none.Count == 0, string.Join(", ", none)); }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; Rig.Snap(); yield return Go(1); float before = PerfLog.UsedGb, top = before;

            Blind(true); var hand = new SuitFlight.Hands(); suitHands = () => hand; var seen = new HashSet<string>(); float began = Time.time, punched = 0, sent = 0; void Tap() { if (Time.time < punched + 0.55f) return; punched = Time.time; PressStrike(true); PressStrike(false); }
            for (int m = 23; m <= 28; m++)
            {
                if (m > 26 && !Save.suits.built.Contains(6)) Save.suits.built.Add(6); int lost = 0, falls = 0, moved = 0; bool walkedIn = false, down = false; string goal = ""; float goalSince = Time.time, sayAt = 0, dialAt = 0, from = Time.time, fightFor = 0, stillFor = 0, pathAt = 0; var stillAt = Vector3.zero; bool ok = true; List<Vector3> path = null; int step = 0;
                Note($"---- mission {m}, {WingOf(m).Name}, at {from - began:0} s, {PerfLog.UsedGb:0.00} GB"); StartWing(m);
                while (WingsOn && Time.time - from < 1300)
                {
                    yield return null; float now = Time.time, dt = Time.deltaTime; top = Mathf.Max(top, PerfLog.UsedGb); string g = chip != null && chip.gameObject.activeSelf ? chipText.text : ""; if (g.StartsWith("Get back into the suit")) g = "Get into the suit"; hand = new SuitFlight.Hands { Yaw = suitYaw, Pitch = 0 }; if (suitFell && !down) falls++; down = suitFell; Save.hp = Mathf.Max(Save.hp, 60);
                    if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = now; if (now - dialAt > 0.9f) { yield return Still("choice"); Hud.CloseModal(); chose = 0; dialAt = 0; } continue; } dialAt = 0; if (now - sayAt > 2.2f) { sayAt = now; skip = true; }
                    if (g != goal) { goal = g; goalSince = now; fightFor = 0; path = null; if (g == "Once more, from the start") { lost++; Note($"  lost it at {now - from:0} s"); } if (g != "" && seen.Add(m + g)) { yield return Go(1.1f); Note($"  {now - from:0} s: {g}" + (InMine ? $" ({mine.Id}, {falls} falls)" : "")); yield return UnderSea || g.StartsWith("It's looking") || g.StartsWith("It has you") ? Both(Slug(g)) : Still(Slug(g)); } continue; }
                    if (now - goalSince > 200) { ok = false; Check("\"" + g + "\" can be done", false, $"suit {suitOn} {SuitIs} at {(suitOn ? suitFly.Pos - (InMine ? mine.O : Vector3.zero) : You.transform.position):0.0}, goal {(goalAt - (InMine ? mine.O : Vector3.zero)):0.0}, {suitFly.Now}, {Lab.At}, bad {BadLeft}, it {(hollow != null ? hollow.Now + " " + hollow.Hp : "gone")}"); yield return Both("stuck"); break; }

                    if (!suitOn)
                    {
                        if (InMine) continue; if (LabBusy) { goalSince = now; continue; }
                        if (g.StartsWith("Get into") || g.StartsWith("Take ") && !g.StartsWith("Take the")) { int which = g.StartsWith("Take") ? Enumerable.Range(0, 8).First(k => k == 7 || g.StartsWith("Take " + SuitKind.Of(k).Name)) : 1; if (Lab.Down && labRoom != null && labRoom.Ready) { if (which != SuitIs) LabTake(which); else if (labDoes == LabDoes.Nothing) LabSuitUp(); } else if (suitComing < 0) { if (suitThing != null && SuitIs == which && Flat(suit.transform.position - You.transform.position).magnitude < 20) WearSuit(); else walkedIn = false; } }
                        // The quay: one glove, and the pilot's no brawler, so after a while the rest of them are helped down.
                        if (m == 25)
                        {
                            if (g.StartsWith("The Port")) { if (seen.Add("glove")) { yield return Go(0.5f); yield return Still("one-glove"); } You.Place(new Vector3(PortGate.x, 0, PortGate.z + 6), 0); Rig.Snap(); continue; }
                            Foe bad = null; float close = 1e9f; foreach (var f_ in foes) if (f_.Active) { float d_ = (f_.Pos - YouAt).sqrMagnitude; if (d_ < close) { close = d_; bad = f_; } } close = Mathf.Sqrt(close);
                            if (bad != null && close < 26) { fightFor += dt; goalSince = Mathf.Max(goalSince, now - 120); var to_ = Flat(bad.Pos - YouAt); if (close > 1.9f) { if (Mathf.Repeat(now, 0.7f) < 0.04f) You.WalkTo(new Vector3(bad.Pos.x, 0, bad.Pos.z)); } else { You.transform.rotation = Quaternion.LookRotation(to_); if (HandFull >= 1 && Mathf.Repeat(now, 0.8f) < 0.04f) { PressPunch(true); PressPunch(false); if (seen.Add("swing")) { yield return Go(0.25f); yield return Still("the-glove-lands"); } } } if (fightFor > 1.5f && seen.Add("quayfight" + g)) yield return Still("fight-on-the-quay"); if (fightFor > 22) { fightFor = 14; moved++; HitFoe(bad, 999, bad.Pos + Vector3.up); } continue; }
                        }
                        else if (!Lab.Down && !walkedIn && suitComing < 0 && goalAt != null) { walkedIn = true; var t = Manor.At(14.6f, -93.5f); You.Place(new Vector3(t.x, 0, t.z), 180); Rig.Snap(); float w = Time.realtimeSinceStartup; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - w < 90) yield return null; var d = Manor.At(4, -94.6f); Lab.Put(Lab.Level.Below, d); You.Place(new Vector3(d.x, 0, d.z), 180); Rig.Snap(); yield return Go(1.5f); continue; }
                        if (hollow != null && Lab.Down) { if (seen.Add("inlab")) { yield return Go(3); yield return Still("it-is-in-the-lab"); } if (hollow.Turn != null && seen.Add("breaks" + (int)((now - from) / 14))) yield return Still("at-the-cases"); }
                        if (workOn) { if (Flat(workAt - You.transform.position).magnitude < workReach * 0.9f) { if (now > workedAt + 0.45f) { if (seen.Add("work" + m + workWord)) { ThumbWork(); if (workSee != null) { float at_ = Yaw(workSee.Value - You.transform.position); You.ResetAll(); You.transform.rotation = Quaternion.Euler(0, at_, 0); Rig.ShoulderFrom(at_); Rig.Snap(); } yield return Go(0.55f); ThumbWork(); yield return Go(0.15f); yield return Still(Slug(workWord)); CameraRig.Touring = false; Rig.SetFirstPerson(true); Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.ShoulderPitch = 12; Rig.Snap(); yield return Go(0.5f); ThumbWork(); yield return Go(0.12f); yield return Still(Slug(workWord) + "-eyes"); Rig.SetFirstPerson(false); CameraRig.Touring = true; Rig.Snap(); continue; } ThumbWork(); } } else if (Mathf.Repeat(now, 1.5f) < 0.04f) You.WalkTo(new Vector3(workAt.x, 0, workAt.z)); } else if (goalAt != null && Mathf.Repeat(now, 1.5f) < 0.04f) { var way = goalAt.Value; way.y = 0; You.WalkTo(way); }
                        if (now - goalSince > (hollow != null ? 45 : 22) && (Lab.Down || m == 25) && (goalAt != null || workOn)) { goalSince = now - 8; moved++; Note($"  put at \"{g}\" from {MePos:0.0}, wanted {(workOn ? workAt : goalAt.Value):0.0}"); var way = workOn ? workAt : goalAt.Value; if (Lab.Down) way = LabNear(way); way.y = 0; You.Place(way, 0); if (moved > 14) goalSince = now - 300; } continue;
                    }
                    var f = suitFly; if (LabBusy) { goalSince = now; continue; } if (falls > 3) suitHull = Mathf.Max(suitHull, 60);
                    if (!InMine && Lab.Down) { if (g.StartsWith("Ines ") || g.StartsWith("Talk") || g.StartsWith("Take ") && !g.Contains(SuitNow.Name) || g.StartsWith("Step out")) LeaveSuit(); else hand.Up = Mathf.Repeat(now, 1) < 0.5f; continue; }
                    if (!InMine && (g.StartsWith("Ines is") || g.StartsWith("Take ") || g.StartsWith("Step out"))) { LeaveSuitNow(f.Pos, f.Yaw); SuitAway(); suitMade = false; walkedIn = false; yield return Go(0.5f); continue; }

                    // Under the ice.
                    if (UnderSea)
                    {
                        if (g.StartsWith("Hold the fist") && goalAt != null && (goalAt.Value - SuitChest).magnitude < 4.5f) { var to_ = goalAt.Value - SuitChest; hand.Yaw = Yaw(to_); hand.Pitch = Mathf.Asin(Mathf.Clamp(to_.normalized.y, -1, 1)) * Mathf.Rad2Deg; if (to_.magnitude > 2) hand.Stick = new Vector2(0, 0.3f); if (!strikeHeld) PressStrike(true); if (bar > 0.4f && seen.Add("burnplate")) yield return Both("burning-the-weld"); continue; } if (strikeHeld) PressStrike(false);
                        if (goalAt == null) continue; var aim = goalAt.Value; var gap_ = aim - SuitChest; hand.Yaw = Yaw(gap_); hand.Pitch = Mathf.Asin(Mathf.Clamp(gap_.normalized.y, -1, 1)) * Mathf.Rad2Deg;
                        if (g.StartsWith("Torpedoes")) { if (gap_.magnitude > 34) hand.Stick = Vector2.up; else if (!suitAiming && now > sent + 2.5f) { PressSplinters(true); sent = now; } else if (suitAiming && now > sent + 0.9f) { PressSplinters(false); if (seen.Add("tubes")) { yield return Go(0.5f); yield return Both("torpedoes-away"); } } if (now - goalSince > 70 && now > sent + 2) { sent = now; var one = suitGoals.FirstOrDefault(x => x.Alive); if (one != null) { moved++; Note("  helped with a float"); one.Hit(one.At); } } continue; }
                        if (g == "Stop them") { fightFor += dt; if (gap_.magnitude < 3.4f) Tap(); else if (gap_.magnitude > 16) hand.Stick = Vector2.up; if (fightFor > 2 && seen.Add("sea" + DogsLeft)) yield return Both("sea-hounds-" + DogsLeft); suitHull = Mathf.Max(suitHull, 35); if (fightFor > 40) { fightFor = 26; var one = seaDogs.FirstOrDefault(x => x.Now != DogDoes.Dead); if (one != null) { moved++; Note("  helped with a sea Hound"); HurtSeaDog(one, one.At, 9999, Vector3.up); } } continue; }
                        if (path == null) { path = Through(f.Pos, aim - Vector3.up * 1.35f); step = 0; pathAt = now; } if (path.Count == 0) continue; while (step < path.Count - 1 && (path[step] - f.Pos).magnitude < 1) step++; var next_ = step >= path.Count - 1 ? aim - Vector3.up * 1.35f : path[step]; var go = next_ - f.Pos; hand.Yaw = Flat(go).magnitude > 0.3f ? Yaw(go) : suitYaw; hand.Pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(go.normalized.y, -1, 1)) * Mathf.Rad2Deg, -80, 80); hand.Stick = new Vector2(0, Mathf.Clamp(go.magnitude, 0.25f, 0.9f)); bool wide = mine.IceRoom(SuitChest, 3); hand.Rim = wide && go.magnitude > 0.5f && step < path.Count - 8; if (wide && f.Now == SuitFlight.Way.Cruise && f.Speed > 9 && seen.Add("swimming" + m + step / 20)) yield return Both("swimming");
                        if ((f.Pos - stillAt).magnitude > 0.7f) { stillAt = f.Pos; stillFor = 0; } else if ((stillFor += dt) > 4) { stillFor = 0; moved++; Note($"  stuck in the water at {SuitChest - mine.O:0.0}, step {step} of {path.Count}, put forward"); step = Mathf.Min(step + 3, path.Count - 1); f.Pos = path[step]; f.Vel = Vector3.zero; if (moved % 4 == 0) path = null; } if (now - pathAt > 50) path = null; continue;
                    }
                    if (InMine) continue;

                    // The other suit.
                    if (hollow != null && (RivalUp || g.StartsWith("Fight it") || g.StartsWith("Stop him")))
                    {
                        fightFor += dt; var to_ = RivalChest - SuitChest; hand.Yaw = Yaw(to_); hand.Pitch = Mathf.Asin(Mathf.Clamp(to_.normalized.y, -1, 1)) * Mathf.Rad2Deg; float d = to_.magnitude; if (f.Now == SuitFlight.Way.Stand) { hand.Up = true; continue; } hand.Up = f.Pos.y - FlyFloor(f.Pos) < 60; if (d < 4.5f) Tap(); else if (d > 40) { hand.Stick = Vector2.up; hand.Rim = d > 80 && f.Heat < 0.9f; } else if (!suitAiming && now > sent + 4) { PressSplinters(true); sent = now; } if (suitAiming && now > sent + 1.1f) PressSplinters(false); PressGuard(hollow.Now == RivalDoes.Send && d > 5);
                        if (d < 34 && fightFor > 2 && seen.Add("duel" + m + (int)hollow.Now)) { yield return Both("duel-" + hollow.Now.ToString().ToLowerInvariant()); } if (m == 28) { suitHull = Mathf.Max(suitHull, 45); if (fightFor > 70) { fightFor = 58; Note("  helped with the other suit"); HurtRival(RivalChest, 120); } } continue;
                    }
                    if (guardHeld) PressGuard(false); if (suitAiming) PressSplinters(false);
                    if (hollow != null && g.StartsWith("Catch")) { goalSince = Mathf.Max(goalSince, now - 100); var to_ = RivalChest - SuitChest; if (now - goalSince < 3.5f) { if (seen.Add("falling")) { yield return Go(0.8f); yield return Both("he-is-falling"); } hand.Yaw = Yaw(to_); continue; } f.Throw(hollow.Pos + Vector3.down * 3 + Vector3.right * 2, hollow.V); hand.Yaw = suitYaw = Yaw(RivalChest - SuitChest); continue; }
                    if (hollow != null && hollow.Held && seen.Add("carried")) { yield return Go(0.7f); yield return Both("carrying-him"); }
                    if (g.StartsWith("Your left jets")) { hand.Down = true; if (f.Pos.y - FlyFloor(f.Pos) < 60 && seen.Add("onewing")) yield return Both("down-on-one-wing"); continue; }

                    // In the air: most of the way at once, and the last of it properly.
                    if (goalAt == null) { hand.Up = g.StartsWith("Hold the arrow"); continue; } { var to = goalAt.Value; var gap = to - f.Pos; float flat = Flat(gap).magnitude; if (flat > 420) { f.Throw(to + new Vector3(260, 70, 160), new Vector3(-40, 0, -24)); suitYaw = Yaw(-new Vector3(260, 0, 160)); continue; } if (f.Now == SuitFlight.Way.Stand && flat > 7) { hand.Up = true; continue; } hand.Yaw = flat > 1.2f ? Yaw(gap) : suitYaw; bool sky = g.StartsWith("Something is") || g.StartsWith("He's out"); if (sky && f.Pos.y < to.y - 6) { hand.Up = true; if (flat < 120) continue; } if (flat > 46) { hand.Rim = f.Heat < 0.93f; hand.Stick = Vector2.up; hand.Pitch = Mathf.Clamp((to.y + (sky ? 4 : 20) - f.Pos.y) * 1.2f, -40, 50); if (flat < 160 && seen.Add("near" + g)) yield return Both("coming-in"); continue; } hand.Stick = new Vector2(0, Mathf.Clamp(flat / 12, 0, 1)); hand.Down = !sky && (flat < 7 || f.Pos.y > to.y + 28) || sky && f.Pos.y > to.y + 12; if (flat < 1) hand.Stick = Vector2.zero; }
                }
                if (strikeHeld) PressStrike(false); if (guardHeld) PressGuard(false); Check($"{WingOf(m).Name} finished", ok && !WingsOn && Save.suits.next == m + 1, $"next {Save.suits.next}, {Time.time - from:0} s"); Check("  without help", lost == 0 && moved < 8, $"{lost} lost, {falls} falls, {moved} times helped along"); if (WingsOn) StopWing(); yield return Go(2.5f); Save.suits.next = m + 1; Check("  everything's put away after it", !InMine && mine == null && wingRoot == null && !suitPinned && hollow == null && !handOn && foes.Count(x => x.Active) == 0 && (CameraRig.Cave == null || CameraRig.Cave == Lab.Fit) && !WarLight.On && Rig.Cam.GetComponent<AudioLowPassFilter>() == null, $"mine {mine != null}, foes {foes.Count}, glove {handOn}, it {hollow != null}"); yield return Still("after-" + m); if (suitOn) { suitHull = 100; suitFly.Heat = 0.2f; }
            }
            // He's down in the lab, once he's come home.
            if (suitOn) { LeaveSuitNow(suitFly.Pos, suitFly.Yaw); yield return Go(0.5f); } { var d = Manor.At(4, -92.4f); You.Place(new Vector3(d.x, 0, d.z), 180); Rig.Snap(); float w = Time.realtimeSinceStartup; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - w < 90) yield return null; Lab.Put(Lab.Level.Below, d); SuitAway(); suitMade = false; yield return Go(2); Check("Teo's in the lab", LabTeo != null && LabTeo.Look != null, string.Join(", ", Pit.picks)); yield return Still("teo-at-the-bench"); }
            Blind(false); suitHands = null; Note($"memory {before:0.00} GB before, {top:0.00} at most, {PerfLog.UsedGb:0.00} now"); Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}
