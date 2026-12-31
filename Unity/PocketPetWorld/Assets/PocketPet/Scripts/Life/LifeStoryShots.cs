using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "story1" (missions one to three, pictures 2000-2099), "story2" (four to six, 2100-2199) and "story3"
    /// (seven and eight, 2200-2299): every mission of Act 1 is rung up, picked up and played from the first word to the
    /// medals by a pilot that goes where the goal card says. On the way it goes down once, gets arrested once and gets
    /// spotted once, and checks that you're back at the checkpoint with everything you own. Report: story-report.txt.
    public partial class Life
    {
        IEnumerator StoryShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; int part = OnlyShots == "story2" ? 1 : OnlyShots == "story3" ? 2 : 0; int first = part * 3, last = Mathf.Min(first + 3, Tales.Length); int pic = 2000 + part * 100;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "story-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); return b.ToString().Trim('-').Substring(0, Mathf.Min(30, b.ToString().Trim('-').Length)); }

            // Where the pilot goes.
            void Walk(Vector3 p, Vector3 look) { if (InCar) { MyCar.Stop(); ExitCar(); } LeaveCover(); You.ResetAll(); var at = Spot(p, 0.4f); You.Place(at, Yaw(at, look)); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.Snap(); }
            void Car_(Vector3 p, float yaw) { if (!InCar) EnterCar(); if (!InCar) return; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); }
            void Park(Vector3 near) { var c = Curb(near); Car_(c.at, c.yaw); Rig.Snap(); }
            void Behind(Wheel w, float by) { var p = OnPath(w, Mathf.Max(0, w.S - by)); var q = OnPath(w, Mathf.Max(0, w.S - by) + 1); p.y = w.Pos.y; if (w.S < by) p = Flat(w.Pos) - Flat(w.Car.transform.forward) * by + Vector3.up * w.Pos.y; p = Footing(p); Car_(p, Yaw(p, w.S < by ? w.Pos : q)); }
            void Use(string id, int act = 0) { foreach (var t in UnityEngine.Object.FindObjectsByType<Thing>(FindObjectsSortMode.None)) if (t.Id == "story-" + id) { bool can = t.Acts[act].Blocked == null || t.Acts[act].Blocked(Save) == null; Check("you can stand at the " + id, Town.Walkable(t.Stand), t.Stand.ToString("0.0")); if (can) t.Acts[act].OnDone(this); return; } }
            void Shootone(bool calm) { var f = foes.Find(x => x.Story && x.Active && (calm || !x.Calm)); if (f != null) { lastShotFrom = MePos + Vector3.up * 1.4f; lastShotPower = 1; HitFoe(f, 500, f.Pos + Vector3.up * 1.2f); } }

            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); storyTest = true;
            Save.day = 12; Save.minute = 13 * 60; Save.hp = 100; Save.wanted = 0; Save.dirty = 48000; Save.guns = new List<int> { 0 }; Save.gun = 0; Save.ammo = new[] { 900, 900, 300, 900 }; Save.story = new StorySave { next = first }; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); } CameraRig.ThirdPerson = true; ClearFoes(); ClearBrawls(); ClearCruisers();
            if (part > 0) Tale.picks.AddRange(new[] { "sent tape", "vic close", "told truth" }); float money = Save.money, dirty = Save.dirty; int homes = JsonUtility.ToJson(Save).Length;
            Check("the story wants to begin", StoryReady && StoryFree, "ready " + StoryReady + ", free " + StoryFree);

            { var gone = new List<string>(); foreach (string a in "handshake video-camera busts-in-silhouette light-bulb crossed-flags round-pushpin racing-car motorway clapper-board telephone-receiver cross-mark eyes detective stethoscope open-book saluting-face shield running-shoe glowing-star police-car-light crossed-swords boxing-glove mobile-phone compass crescent-moon television locked money-bag smiling-face-with-sunglasses automobile house joker police-officer speech-balloon waving-hand".Split(' ')) if (ActIcons.Art(a) == null) gone.Add(a); Check("every picture is there", gone.Count == 0, string.Join(", ", gone)); Check("the phone has its ring", AirSounds.Clip("under_phone_ring") != null); }

            for (int m = first; m < last; m++)
            {
                var def = Tales[m]; Note("---- " + (m + 1) + ". " + def.Name); if (m == 3) Save.minute = 22 * 60; else Save.minute = 13 * 60; Walk(def.At() + new Vector3(0, 0, -150), def.At()); yield return null; yield return null; string tag = (m + 1) + "-";
                storyRun.Clear(); storyRun.Push(Ring(m)); for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null; Check("the phone rings", call != null); yield return Still(tag + "ringing"); answer = 1; for (float t = 0; t < 1; t += Time.deltaTime) yield return null; yield return Still(tag + "call");

                float began = Time.time, stepAt = Time.time, moveAt = 0, shootAt = 0, lineAt = 0, dialAt = 0, fightAt = 0; int step = -1, fails = 0, shots = 0, stage = 0; string seen = "", now = ""; float seenAt = 0; var had = new HashSet<string>(); bool downed = false, tested = false; List<Vector3> way = null; float along = 0; Vector3 from = default; float stepLimit = 170;
                while (storyRun.Count > 0)
                {
                    // One picture of everything new on the screen, once it has settled.
                    now = sceneOn ? "s" + (subName.text == "" ? "scene " + Tale.step + " " + Mathf.RoundToInt(eyeFov) : subName.text) : StoryOn ? "g" + chipText.text : call != null ? "" : " medals"; if (now != seen) { seen = now; seenAt = Time.time; }
                    if (now.Length > 1 && Time.time - seenAt > 0.8f && !had.Contains(now) && shots < 17) { had.Add(now); shots++; yield return Still(tag + Slug(now.Substring(1).Length > 0 ? now.Substring(1) : now)); }
                    if (!StoryOn) { if (sceneOn == false && call != null && Time.time - lineAt > 1.4f) { skip = true; lineAt = Time.time; } yield return null; if (Time.time - began > 900) break; continue; }
                    if (Tale.step != step) { if (step >= 0) Note("      part " + (step + 1) + " done in " + (Time.time - stepAt).ToString("0") + " s"); step = Tale.step; stepAt = Time.time; stage = 0; tested = false; way = null; from = MePos; }
                    if (Tale.fails != fails) { fails = Tale.fails; Note("      sent back (" + fails + "), part " + (Tale.step + 1)); yield return null; for (float t = 0; t < 2.6f; t += Time.unscaledDeltaTime) yield return null; Check("back on your feet at the checkpoint", !dying && Save.hp >= 99 && Save.wanted == 0 && Tale.step == step && Flat(MePos - backAt).magnitude < 25, "hp " + Save.hp.ToString("0") + ", wanted " + Save.wanted + ", " + Flat(MePos - backAt).magnitude.ToString("0") + " m off"); stage = 0; way = null; stepAt = Time.time; downed = false; }
                    if (Time.time - stepAt > stepLimit) { Check("part " + (step + 1) + " can be finished", false, "goal \"" + chipText.text + "\", " + BadLeft + " left, " + (goalAt == null ? "no place" : Flat(goalAt.Value - MePos).magnitude.ToString("0") + " m away") + ", car " + InCar + ", scene " + sceneOn + ", busy " + Hud.Busy); Tale.step++; Tale.bits = 0; storyRun.Clear(); CloseScene(); TidyPart(); if (Tale.step >= def.Parts.Length) { storyRun.Push(Passed(m)); } else storyRun.Push(Play(m)); stepAt = Time.time; yield return null; continue; }
                    if (!downed) Save.hp = 100;

                    if (sceneOn && subText.text == "") lineAt = Mathf.Max(lineAt, Time.time - 0.2f);      // a view with nobody talking plays out
                    if ((sceneOn || call != null) && Time.time - lineAt > 1.7f) { skip = true; lineAt = Time.time; if (call != null && answer == 0) answer = 1; }
                    if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = Time.time; if (Time.time - dialAt > 0.9f) { dialAt = 0; if (shots < 20) { shots++; yield return Still(tag + "choice"); } int pick = m == 0 ? 1 : 0; Hud.CloseModal(); chose = pick; } yield return null; continue; } dialAt = 0;
                    if (sceneOn) { yield return null; continue; }

                    // The shooting, a man a second once they're on to you. Calm ones only when the job is to clear them.
                    bool clear = m == 4 && (goalName == "Harbor Avenue" || chipText.text.StartsWith("Clear")); if (foes.Exists(f => f.Story && f.Active && (clear || !f.Calm))) { if (fightAt == 0) { fightAt = Time.time; gunOut = true; } if (Time.time - fightAt > 5 && Time.time - shootAt > 1.1f) { shootAt = Time.time; Shootone(clear); } } else fightAt = 0;

                    float d = goalAt == null ? 0 : Flat(goalAt.Value - MePos).magnitude; bool tick = Time.time - moveAt > 1.1f; var tw = wheels.Count > 0 ? wheels[0] : null;
                    if (m == 0 && step == 1 && Save.wanted > 0)
                    {
                        if (!tested && fails == 0 && Time.time - stepAt > 6) { tested = true; float was = Save.money; Arrested(); Check("the police don't book you in a story", !cuffed && Save.jail == "" && Save.money == was, "jail \"" + Save.jail + "\""); }
                        else if (Time.time - moveAt > 7) { moveAt = Time.time; Walk(MePos + Quaternion.Euler(0, 70 * stage++, 0) * Vector3.forward * 190, MePos); }
                    }
                    else if (m == 1 && step == 0)
                    {
                        if (goalAt != null && tick && stage == 0) { moveAt = Time.time; Walk(goalAt.Value + Vector3.back * 44, goalAt.Value); stage = 1; }
                        else if (stage == 1 && Time.time - moveAt > 2)
                        {
                            moveAt = Time.time; if (fails == 0) { stage = 9; downed = true; tourDies = true; Hurt(500, MePos + Vector3.forward * 5); }
                            else { stage = 2; Use("fuse"); }
                        }
                        else if (stage == 2 && Time.time - moveAt > 4) { moveAt = Time.time; var g = FindThing("story-tape"); if (g != null) { Walk(g.Stand, g.transform.position); Use("tape"); if (chipText.text.StartsWith("Get clear")) stage = 3; } }
                        else if (stage == 3 || chipText.text.StartsWith("Get clear") && Time.time - moveAt > 3) { stage = 4; Walk(PortYard + Vector3.back * 62, PortYard); }
                        if (stage != 9) tourDies = false;
                    }
                    else if (m == 2 && step == 0) { if (goalAt != null && !InCar && tick) { moveAt = Time.time; Park(goalAt.Value + new Vector3(0, 0, -50)); } }
                    else if (m == 2 && step == 1) { if (tw != null) { Behind(tw, fails == 0 ? 8 : 32); if (Time.time - stepAt > 60 && stage == 0) { stage = 1; Note("      he's gone " + Flat(tw.Pos - from).magnitude.ToString("0") + " m, " + tw.Left.ToString("0") + " to go, at " + tw.V.ToString("0.0")); } } }
                    else if (m == 2 && step == 2) { if (stage == 0 && goalAt != null && tick) { stage = 1; moveAt = Time.time; Walk(goalAt.Value + new Vector3(0.7f, 0, -14.5f), goalAt.Value); } }
                    else if (m == 4 && step == 0)
                    {
                        var b = brawls.Count > 0 ? brawls[0] : null; if (b != null && b.Up) { if (Time.time - moveAt > 7) { moveAt = Time.time; Drop(b, You.transform.forward, 2); } }
                        else if (chipText.text.StartsWith("Walk away")) { if (tick) { moveAt = Time.time; Walk(CraneCorners[1].at + Vector3.back * 60, CraneCorners[1].at); } }
                        else if (goalAt != null && tick && d > 2.2f) { moveAt = Time.time; if (d > 60) Walk(goalAt.Value + Vector3.back * 30, goalAt.Value); else if (!clear) Walk(goalAt.Value + Vector3.back * 1.6f, goalAt.Value); }
                        else if (goalAt != null && FindThing("story-ledger") != null && Time.time - moveAt > 3) { moveAt = Time.time; Use("ledger"); }
                    }
                    else if (m == 5 && step == 2)
                    {
                        if (!InCar) { if (Time.time - stepAt > 5) Park(HaleBench); }
                        else if (goalAt != null || way != null)
                        {
                            if (way == null) { way = RoadRoute(MyCar.transform.position, Town.HQGate, null, MyCar.transform.forward); along = 0; from = MePos; }
                            along += 19 * Time.deltaTime; float left = along; for (int i = 1; i < way.Count; i++) { float len = Flat(way[i] - way[i - 1]).magnitude; if (left < len || i == way.Count - 1) { var p = Vector3.Lerp(way[i - 1], way[i], len < 0.01f ? 1 : left / len); p.y = MyCar.transform.position.y; Car_(Footing(p), Yaw(way[i - 1], way[i])); break; } left -= len; }
                            foreach (var h in hounds) if (!tested && !h.Out && Time.time - stepAt > 16) { tested = true; Check("they come after you", Flat(h.Pos - MePos).magnitude < 75, Flat(h.Pos - MePos).magnitude.ToString("0") + " m behind, at " + h.V.ToString("0.0")); }
                            if (Hud.Dial == null && Flat(MePos - Town.HQGate).magnitude > 26 && left > 40) Car_(Footing(Town.HQGate), MyCar.transform.eulerAngles.y);
                        }
                    }
                    else if (m == 6 && step == 0)
                    {
                        if (tw == null) { if (goalAt != null && tick) { moveAt = Time.time; Park(goalAt.Value + new Vector3(0, 0, stage++ % 2 == 0 ? 26 : -26)); } }
                        else { if (from == default || stage < 50) { stage = 50; from = tw.Pos; moveAt = Time.time; } Behind(tw, 18); if (Time.time - moveAt > 14) { if (!tested) { tested = true; Check("he drives for his life", Flat(tw.Pos - from).magnitude > 90 || tw.S > 130, tw.S.ToString("0") + " m in 14 s"); } tw.Health -= 14 * Time.deltaTime; } }
                    }
                    else if (m == 7 && step == 0)
                    {
                        if (tw == null) { if (goalAt != null && tick) { moveAt = Time.time; Car_(OnInterstate(WestStart.x + 60), 270); Rig.Snap(); } }
                        else { Behind(tw, 30); if (!tested && Time.time - stepAt > 25) { tested = true; Check("Crane gets up to speed on I-10", tw.V > 0.75f * Mathf.Max(18, MyCar.Spec.StreetSpeed), tw.V.ToString("0.0") + " m/s, " + tw.Left.ToString("0") + " m to go"); } stepLimit = 260; }
                    }
                    else if (m == 7 && step == 1) { if (goalAt != null && tick) { moveAt = Time.time; Car_(Footing(goalAt.Value + new Vector3(4, 0, -2)), 270); } }
                    else if (goalAt != null && tick && d > 2.5f) { moveAt = Time.time; Walk(d > 70 ? goalAt.Value + Vector3.back * 36 : goalAt.Value + Vector3.back * 1.9f, goalAt.Value); }
                    yield return null;
                }
                tourDies = false; Check(def.Name + " can be played through", (Tale.medals[m] & 8) != 0 && Tale.next == m + 1, "medals " + Tale.medals[m] + ", " + fails + " sent back, " + (Time.time - began).ToString("0") + " s, " + shots + " pictures"); if (Tale.next <= m) { StopStory(); Tale.next = m + 1; }
                Check("nothing of yours is touched", Save.money >= money && Save.dirty >= dirty, "$" + Save.money.ToString("0") + " and $" + Save.dirty.ToString("0")); foreach (var g in storyOld.ToArray()) Drop(g); storyOld.Clear(); ClearFoes(); ClearBrawls(); ClearCruisers(); Save.wanted = 0;
            }

            // Finished ones again, the phone page, and the flags.
            Hud.CloseModal(); OpenStoryApp(); for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) yield return null; yield return Still("story-app"); Hud.CloseModal(); OpenPhone(); for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) yield return null; yield return Still("phone-home"); Hud.CloseModal();
            if (part == 1) for (int i = 0; i < 3; i++) { Check("your flag is up at " + CraneCorners[i].name, storyFlags[i] != null); if (storyFlags[i] == null) continue; var p = storyFlags[i].transform.position; Walk(p + new Vector3(-3, 0, -9), p); for (float t = 0; t < 2; t += Time.deltaTime) yield return null; yield return Still("flag-" + (i + 1)); }
            int next = Tale.next; StartMission(first, true); yield return null; yield return null; Check("a finished one can be played again", StoryOn && Tale.again); StopStory(); Check("and put down again", !StoryOn && Tale.next == next && !chip.gameObject.activeSelf); Check("no leftovers", wheels.Count == 0 && hounds.Count == 0 && storyThings.Count == 0 && !foes.Exists(f => f.Story));

            storyTest = false; Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; Time.timeScale = 1; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }

        static Thing FindThing(string id) { foreach (var t in UnityEngine.Object.FindObjectsByType<Thing>(FindObjectsSortMode.None)) if (t.Id == id) return t; return null; }
    }
}
