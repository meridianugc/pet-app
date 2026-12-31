using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "story4" and up: the story out west, two missions a tour ("story4" is missions nine and ten), pictures from
    /// 2300, forty to a tour. Nobody wrote down how to play each one: the beats say in `pilot` what's asked of you, and the
    /// pilot here does just that. The first fight of every tour goes wrong on purpose. Report: story-report.txt.
    public partial class Life
    {
        IEnumerator StoryWestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            bool odd = OnlyShots.StartsWith("storyjob"); int asked = odd ? 30 + OnlyShots[OnlyShots.Length - 1] - '1' : int.Parse(OnlyShots.Substring(5)) - 4, part = Mathf.Min(asked, 23), finale = asked - part, first = odd ? StoryCount + (asked - 30) * 2 : 8 + part * 2, last = Mathf.Min(first + 2, Tales.Length), pic = 2300 + asked * 40, bad = 0; var log = new StringBuilder(); var errors = new List<string>();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "story-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0; int left = 38;
            IEnumerator Still(string name) { if (left-- <= 0) yield break; Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(30, t.Length)); }
            IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

            // The land first, all of it round you; and again wherever the pilot jumps to.
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); Vector3 rushed = default;
            void Rush(Vector3 p) { if (Flat(p - rushed).magnitude < 60) return; rushed = p; WestRush(p, 170); Rig.Bounds = Town.CamBounds; }
            void Walk(Vector3 p, Vector3 look) { Rush(p); if (InCar) { MyCar.Stop(); ExitCar(); } LeaveCover(); You.ResetAll(); var at = Spot(p, 0.4f); You.Place(at, Yaw(at, look)); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.Snap(); }
            void Car_(Vector3 p, float yaw) { Rush(p); if (!InCar) EnterCar(); if (!InCar) return; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); }
            void Park(Vector3 near) { Rush(near); var c = Curb(near); Car_(c.at, c.yaw); Rig.Snap(); }
            void Behind(Wheel w, float by) { var p = OnPath(w, Mathf.Max(0, w.S - by)); var q = OnPath(w, Mathf.Max(0, w.S - by) + 1); p.y = w.Pos.y; if (w.S < by) p = Flat(w.Pos) - Flat(w.Car.transform.forward) * by + Vector3.up * w.Pos.y; p = Footing(p); Car_(p, Yaw(p, w.S < by ? w.Pos : q)); }
            void Use(string id) { foreach (var t in UnityEngine.Object.FindObjectsByType<Thing>(FindObjectsSortMode.None)) if (t.Id == "story-" + id && t.Acts.Count > 0) { if (t.Acts[0].Blocked != null && t.Acts[0].Blocked(Save) != null) return; Check("you can stand at the " + id, WalkableHere(t.Stand), t.Stand.ToString("0.0")); t.Acts[0].OnDone(this); return; } }
            void Shoot() { var f = foes.Find(x => x.Story && x.Active); if (f != null) { lastShotFrom = MePos + Vector3.up * 1.4f; lastShotPower = 1; HitFoe(f, 500, f.Pos + Vector3.up * 1.2f); } }

            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); You.Grid = null; SetSpeed(1); storyTest = true;
            Save.day = 14; Save.minute = 13 * 60; Save.hp = 100; Save.wanted = 0; Save.dirty = 48000; Save.guns = new List<int> { 0 }; Save.gun = 0; Save.ammo = new[] { 900, 900, 300, 900 }; Save.story = new StorySave { next = odd ? 8 : first }; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); } CameraRig.ThirdPerson = true; ClearFoes(); ClearBrawls(); ClearCruisers();
            Tale.picks.AddRange(new[] { "sent tape", "vic close", "told truth" }); if (first > 8) Tale.picks.AddRange(new[] { "kai friend", "met kai" }); if (first > 10) Tale.picks.AddRange(new[] { "crates kai", "crew kai", "fear loss" }); if (first > 14) Tale.picks.AddRange(new[] { "port cleared", "dash crew", "josie crew", "dray spared", "cliff house" }); if (first > 17) Tale.picks.AddRange(new[] { part % 2 == 0 ? "pell movie" : "pell scared", "roxy crew", "theo ours", "plan quiet", "drive roxy", "reel takes" }); if (first > 28) Tale.picks.AddRange(new[] { "dot right", part % 2 == 0 ? "tully hat" : "tully paid" }); if (first > 32) Tale.picks.AddRange(new[] { "kai kept", "want gone" }); if (first > 34) Tale.picks.AddRange(new[] { "act four", "royce friend" }); if (first > 38) Tale.picks.AddRange(new[] { "boone tells", part % 2 == 0 ? "lyle ours" : "lyle quiet" }); if (first > 42) Tale.picks.AddRange(new[] { "buckle june", "paper quiet" }); if (first > 44) Tale.picks.AddRange(new[] { "act five", part % 2 == 0 ? "deeds burned" : "deeds kept" }); if (first > 50) Tale.picks.AddRange(new[] { "met bear", "hale maybe", "renn tells" }); if (first > 52) Tale.picks.Add(finale == 1 ? "end loud" : finale == 2 ? "end clever" : "end quiet");
            Walk(Known("Santa Monica Pier"), Known("Pacific Wheel")); float money = Save.money, dirty = Save.dirty; bool downed = false; int dials = part;
            yield return Wait(0.5f); if (!odd) Check("the story wants to go on", StoryReady && StoryFree, "ready " + StoryReady + ", free " + StoryFree);

            for (int m = first; m < last; m++)
            {
                var def = Tales[m]; Note("---- " + (m + 1) + ". " + def.Name); Save.minute = def.When != null && !def.When() ? 22 * 60 : 13 * 60; Walk(def.At() + new Vector3(0, 0, -120), def.At()); yield return null; yield return null; string tag = (m + 1) + "-";
                storyRun.Clear();
                if (odd)
                {
                    Walk(def.At() + new Vector3(3, 0, -4), def.At()); storyTest = false; jobLook = 0; yield return Wait(1.6f); hirers.TryGetValue(m, out var h); Check("somebody's hiring", h != null && h.Body != null); if (h?.Body != null) { Walk(h.Body.transform.position + new Vector3(2.4f, 0, -1.6f), h.Body.transform.position); yield return Wait(0.4f); yield return Still(tag + "hiring"); } OfferOdd(m, null); yield return Wait(0.6f); yield return Still(tag + "offer"); Hud.CloseModal(); storyTest = true; StartMission(m, true); yield return null;
                }
                else { storyRun.Push(Ring(m)); yield return Wait(1.5f); Check("the phone rings", call != null); answer = 1; yield return Wait(1); yield return Still(tag + "call"); }
                float began = Time.time, stepAt = Time.time, moveAt = 0, shootAt = 0, lineAt = 0, dialAt = 0, pilotAt = 0, along = 0, seenAt = 0, stuckAt = 0, picAt = Time.realtimeSinceStartup; int step = -1, fails = 0, shots = 0, tries = 0; string seen = "", chipWas = ""; var had = new HashSet<string>(); var was = Pilot.None; List<Vector3> way = null; bool moved = false; Vector3 from = default, sentTo = backAt;
                while (storyRun.Count > 0)
                {
                    // One picture of everything new on the screen, once it has settled.
                    string now = sceneOn ? "s" + (subName.text == "" ? "scene " + Tale.step + " " + Mathf.RoundToInt(eyeFov) : subName.text) : StoryOn ? "g" + chipText.text : call != null ? "" : " medals"; if (now != seen) { seen = now; seenAt = Time.time; }
                    if (now.Length > 1 && Time.time - seenAt > 0.8f && !had.Contains(now) && shots < 17) { had.Add(now); shots++; picAt = Time.realtimeSinceStartup; yield return Still(tag + Slug(now.Substring(1))); }
                    // A long drive on a slow machine: a picture every five minutes, or the tour is taken for stuck and stopped.
                    if (Time.realtimeSinceStartup - picAt > 300) { picAt = Time.realtimeSinceStartup; yield return Still(tag + "still-going-" + Slug(chipText.text)); }
                    if (!StoryOn) { if (!sceneOn && call != null && Time.time - lineAt > 1.4f) { skip = true; lineAt = Time.time; } yield return null; if (Time.time - began > 1500) break; continue; }
                    if (Tale.step != step) { if (step >= 0) Note("      part " + (step + 1) + " done in " + (Time.time - stepAt).ToString("0") + " s"); step = Tale.step; stepAt = Time.time; }
                    if (pilot != was || chipText.text != chipWas) { if (pilot != was) { pilotAt = Time.time; way = null; tries = 0; moved = false; } was = pilot; chipWas = chipText.text; stuckAt = Time.time; }
                    if (Tale.fails == fails) sentTo = backAt;      // a part that starts again may set a new checkpoint at once
                    if (Tale.fails != fails) { fails = Tale.fails; Note("      sent back (" + fails + ") in part " + (Tale.step + 1) + ", \"" + chipText.text + "\": " + failWhy); yield return null; for (float t = 0; t < 2.6f; t += Time.unscaledDeltaTime) yield return null; tourDies = false; Check("back at the checkpoint", !dying && Save.hp >= 99 && Save.wanted == 0 && Tale.step == step && Mathf.Min(Flat(MePos - backAt).magnitude, Flat(MePos - sentTo).magnitude) < 25, "hp " + Save.hp.ToString("0") + ", " + Mathf.Min(Flat(MePos - backAt).magnitude, Flat(MePos - sentTo).magnitude).ToString("0") + " m off"); way = null; moveAt = 0; }
                    if (Time.time - stepAt > (pilot == Pilot.Wheel || pilot == Pilot.Fly ? 480 : 330) || fails > 6)
                    {
                        Check("part " + (step + 1) + " can be finished", false, "goal \"" + chipText.text + "\", pilot " + pilot + ", " + BadLeft + " left, " + (goalAt == null ? "no place" : Flat(goalAt.Value - MePos).magnitude.ToString("0") + " m away") + ", car " + InCar + ", scene " + sceneOn + ", busy " + Hud.Busy);
                        Tale.fails = fails = 0; Tale.step++; Tale.bits = 0; storyRun.Clear(); CloseScene(); TidyPart(); storyRun.Push(Tale.step >= def.Parts.Length ? Passed(m) : Play(m)); stepAt = Time.time;
                    }
                    if (!tourDies) Save.hp = 100;

                    if (sceneOn && subText.text == "") lineAt = Mathf.Max(lineAt, Time.time - 0.2f);
                    if ((sceneOn || call != null) && Time.time - lineAt > 1.7f) { skip = true; lineAt = Time.time; if (call != null && answer == 0) answer = 1; }
                    if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = Time.time; if (Time.time - dialAt > 0.9f) { dialAt = 0; if (shots < 20) { shots++; yield return Still(tag + "choice"); } Hud.CloseModal(); chose = def.Name == "High Lonesome" ? finale : dials++ % 2; Note("      picked " + (chose + 1)); } yield return null; continue; } dialAt = 0;
                    if (sceneOn) { yield return null; continue; }

                    float d = goalAt == null ? 0 : Flat(goalAt.Value - MePos).magnitude, on = Time.time - pilotAt; bool tick = Time.time - moveAt > 1.1f; var tw = wheels.Count > 0 ? wheels[0] : null; string say = chipText.text;
                    if (foes.Exists(f => f.Story && f.Active && (!f.Calm || pilot == Pilot.Fight)) && pilot != Pilot.Away)
                    {
                        if (pilot == Pilot.Fight && !downed && on > 5) { downed = tourDies = true; Hurt(500, MePos + Vector3.forward * 5); }
                        else if (!tourDies && on > 4 && Time.time - shootAt > 1.1f) { shootAt = Time.time; gunOut = true; Shoot(); }
                    }
                    if (SkyFight && pilot == Pilot.Fight && pilotSpot != null && tick && FarFrom(pilotSpot.Value) > 6) { moveAt = Time.time; You.ResetAll(); You.Place(pilotSpot.Value, 0); }
                    switch (pilot)
                    {
                        case Pilot.None:
                            if (say.StartsWith("Stop the car")) { if (InCar) MyCar.Stop(); break; }
                            if (say.Contains(" car") || say.StartsWith("Drive to")) { if (tick && (!InCar || d > 12)) { moveAt = Time.time + 2; Park(goalAt == null ? MePos : say.StartsWith("Drive to") || say.Contains("to the line") ? goalAt.Value : goalAt.Value + Vector3.right * 0.1f + Quaternion.Euler(0, 90 * tries++, 0) * Vector3.forward * 34); } break; }
                            if (goalAt == null || !tick || d <= 2.5f && Time.time - stuckAt < 12) break;
                            moveAt = Time.time; Walk(goalAt.Value + Quaternion.Euler(0, 180 + 50 * (d > 70 ? 0 : tries++), 0) * Vector3.forward * (d > 70 ? 40 : 1.9f), goalAt.Value); break;
                        case Pilot.Use: if (on > 3 && tick) { moveAt = Time.time + 1; Use(pilotUse); } break;
                        case Pilot.Room: if (on > 2 && tick && !(foes.Exists(f => f.Story && f.Active && !f.Calm)) && pilotSpot != null) { moveAt = Time.time + 1; You.ResetAll(); You.Place(pilotSpot.Value, 0); Rig.Snap(); if (on > 5) Use(pilotUse); } break;
                        case Pilot.Away: if (tick) { moveAt = Time.time + 1; Vector3 best = MePos; for (int i = 0; i < 12; i++) { best = backAt + Quaternion.Euler(0, 30 * (i + tries), 0) * Vector3.forward * (pilotFar + 8); if (Town.Walkable(Flat(best))) break; } tries++; Walk(best, backAt); } break;
                        case Pilot.Wheel: if (tw != null) Behind(tw, pilotFar); break;
                        case Pilot.Chase:
                            if (tw == null) break; if (from == default || !moved && on < 0.2f) from = tw.Pos; Behind(tw, pilotFar); if (on > 14) { if (!moved) { moved = true; Check("they drive for their life", Flat(tw.Pos - from).magnitude > 90 || tw.S > 130, tw.S.ToString("0") + " m in 14 s"); } tw.Health -= 14 * Time.deltaTime; } break;
                        case Pilot.Brawl: if (on > 5 && tick) { moveAt = Time.time + 5; var b = brawls.Find(x => x.Up); if (b != null) Drop(b, You.transform.forward, 2); } break;
                        case Pilot.Listen: if (goalAt != null && tick && (d > 17 || d < 12)) { moveAt = Time.time; Walk(goalAt.Value + Quaternion.Euler(0, 225 + 40 * tries++, 0) * Vector3.forward * 15, goalAt.Value); } break;
                        case Pilot.Race: if (goalAt != null && on > 3 && Time.time - moveAt > 5) { if (!moved && tw != null) { moved = true; Check("the others race", tw.V > 6, tw.V.ToString("0.0") + " m/s"); } moveAt = Time.time; var g = Curb(goalAt.Value); Car_(g.at, g.yaw); } break;
                        case Pilot.Escort:
                            if (!InCar) { if (tick) { moveAt = Time.time; Park(MePos); } break; } if (goalAt == null) break;
                            if (way == null) { way = RoadRoute(MyCar.transform.position, goalAt.Value, null, MyCar.transform.forward); along = 0; float len = 0; for (int i = 1; i < way.Count; i++) len += Flat(way[i] - way[i - 1]).magnitude; from = new Vector3(len, 0, 0); Note("      " + len.ToString("0") + " m of road to " + goalName); if (way.Count < 2) { way = null; Park(goalAt.Value); break; } }
                            along += 19 * Time.deltaTime; if (on > 32 && along < from.x - 130) along = from.x - 130; float go = along;
                            for (int i = 1; i < way.Count; i++) { float len = Flat(way[i] - way[i - 1]).magnitude; if (go < len || i == way.Count - 1) { var p = Vector3.Lerp(way[i - 1], way[i], len < 0.01f ? 1 : go / len); p.y = MyCar.transform.position.y; Car_(Footing(p), Yaw(way[i - 1], way[i])); MyCar.Drive(MyCar.transform.position, MyCar.transform.rotation, 19, false); break; } go -= len; }      // moving, or whoever is after you thinks you've stopped
                            foreach (var h in hounds) if (!moved && !h.Out && on > 16) { moved = true; Check("they come after you", Flat(h.Pos - MePos).magnitude < 90, Flat(h.Pos - MePos).magnitude.ToString("0") + " m behind, at " + h.V.ToString("0.0")); }
                            if (along > from.x + 40 && d > 20) Park(goalAt.Value); break;
                        case Pilot.Horse:
                            if (!OnHorse || !tick) break; moveAt = Time.time; bool drove = herd.Count > 0 && herd.Exists(c => !c.In); var ride = drove && (goalAt == null || Flat(pilotPush - MePos).magnitude < 160) ? pilotPush : goalAt ?? MePos; if (drove) { var clear = Spot(ride, 0.8f); clear.y = MyCar.transform.position.y; Car_(Footing(clear), Yaw(clear, herd.Find(c => !c.In).B.transform.position)); } else if (d > 6) { Check("a horse can stand there", !Abroad.CarBlocked(new Vector2(ride.x, ride.z), false), West.S(ride.x, ride.z).ToString("0")); Car_(Footing(d > 40 && on < 20 ? Vector3.MoveTowards(MePos, ride, 17) : ride), Yaw(MePos, ride)); } break;
                        case Pilot.Boat:
                            if (goalAt == null || !InCar) break; var run = seaHounds.Find(x => x.Run != null); if (run != null) { var p = run.Car.transform.position - run.Car.transform.forward * 9; p.y = PocketPet.Town.OceanY; Car_(p, run.Car.transform.eulerAngles.y); if (on > 10 && !moved) { moved = true; Check("his boat runs", run.V > 8, run.V.ToString("0.0") + " m/s"); } }
                            else if (Time.time - moveAt > 3) { moveAt = Time.time; var p = goalAt.Value; p.y = PocketPet.Town.OceanY; Check("open water at the marker", SeaAt(p), West.S(p.x, p.z).ToString("0")); Car_(p, 0); } break;
                    }
                    yield return null;
                }
                tourDies = false; bool through = odd ? (Save.oddBest[m - StoryCount] & 8) != 0 : (Tale.medals[m] & 8) != 0 && Tale.next == m + 1; Check(def.Name + " can be played through", through, "medals " + (odd ? Save.oddBest[m - StoryCount] : Tale.medals[m]) + ", " + fails + " sent back, " + (Time.time - began).ToString("0") + " s, " + shots + " pictures"); if (odd ? StoryOn : Tale.next <= m) { StopStory(); if (!odd) Tale.next = m + 1; }
                Check("nothing of yours is touched", Save.money >= money && Save.dirty >= dirty, "$" + Save.money.ToString("0") + " and $" + Save.dirty.ToString("0")); foreach (var g in storyOld.ToArray()) Drop(g); storyOld.Clear(); ClearFoes(); ClearBrawls(); ClearCruisers(); Save.wanted = 0;
            }

            if (first == 14)
            {
                // The house you won: the door, the rooms, the garage, and your car coming when it's called.
                var h = HomeOf("west0"); Check("the cliff house is yours", OwnsHome(h) == 1 && HasUp(h, UpGarage)); HomeDoor(h, out var door, out float face); Walk(door + new Vector3(6, 0, 0), door); yield return Wait(2); yield return Still("cliff-house"); Check("you can stand at its door", Town.Walkable(Flat(door)), door.ToString("0.0"));
                var thing = FindThing("westhome0"); Check("its door is there", thing != null); EnterResidence(h); for (int i = 0; i < 400 && (ShopIn == null || ShopIn.Unfinished); i++) yield return null; yield return Wait(1.5f); yield return Still("cliff-house-inside"); LeaveResidence(); yield return Wait(1); Check("and out again on the street", !Inside && Flat(MePos - door).magnitude < 6 && Mathf.Abs(Abroad.Feet - door.y) < 1, MePos.ToString("0.0") + ", feet " + Abroad.Feet.ToString("0.0"));
                var g = RaiseGarage(h); Check("its garage stands", g != null && g.Root != null); if (g != null) { var front = g.At(0, 0, -11); Walk(front, g.Root.position); yield return Wait(2); yield return Still("cliff-garage"); Check("the way out of the garage is clear", Town.Walkable(Flat(g.At(0, 0, -6.5f))) && Town.Walkable(Flat(g.At(0, 0, -9))), g.Root.position.ToString("0.0")); }
                Walk(Known("Third Street Promenade"), Known("Santa Monica Place")); yield return Wait(0.5f); string why = CarCallBlocked(); Check("your car can be called in Santa Monica", why == null, why ?? "yes"); if (why == null) { CallCar(-1); for (float t = 0; t < 60 && Arriving(MyCar); t += Time.deltaTime) yield return null; Check("and it comes", !Arriving(MyCar) && Flat(MyCar.transform.position - MePos).magnitude < 90 && Mathf.Abs(MyCar.transform.position.y - West.TownY) < 1.5f, Flat(MyCar.transform.position - MePos).magnitude.ToString("0") + " m off, y " + MyCar.transform.position.y.ToString("0.0")); Walk(MyCar.transform.position + new Vector3(5, 0, 5), MyCar.transform.position); yield return Wait(1); yield return Still("car-called"); }
            }
            int next = Tale.next; StartMission(first, true); yield return null; yield return null; Check("a finished one can be played again", StoryOn && Tale.again); StopStory(); Check("and put down again", !StoryOn && Tale.next == next && !chip.gameObject.activeSelf); Check("no leftovers", wheels.Count == 0 && hounds.Count == 0 && seaHounds.Count == 0 && storyThings.Count == 0 && !foes.Exists(f => f.Story));
            storyTest = false; Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; Time.timeScale = 1; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
