using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for flying your own airline's flights. "trips1" (shots 2200-2239): the simulator, a flight to a far city and back, one to
    /// Rome where you get out, and one your crew flies. "trips2" (2240-2279): everything that can go wrong up there, each way out of it.
    /// "trips3" (2280-2319): the nine jobs somebody rings you up for, from the call to the money.
    public partial class Life
    {
        IEnumerator TripShots(Func<string, float, IEnumerator> snap, string folder, int part)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "trips-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            string at = ""; var said = new HashSet<string>(); void Hear(string text, string trace, LogType type) { if (type == LogType.Exception && said.Add(at + text)) Check(false, at + " broke: " + text + " " + trace.Split('\n')[0]); } Application.logMessageReceived += Hear;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 400000000; Save.day = 23; Save.minute = 14 * 60; Save.landings = 30; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); Save.airline = new AirlineSave(); stoodFor = null; float hold = 0;
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            IEnumerator Until(Func<bool> done, float most) => TourWait(done, most);
            // The hands on the stick: land her where landTo says, or keep her level at a height.
            flyStick = () => flyer == null ? Vector2.zero : landTo != null ? AutoStick(Time.deltaTime) : flyer.OnGround ? Vector2.zero : new Vector2(Mathf.Clamp(flyer.Bank * -0.05f, -0.6f, 0.6f), hold > 0 ? Mathf.Clamp((hold - flyer.Pos.y) / 50, -0.5f, 0.5f) : 0);
            IEnumerator Clear() { yield return Until(() => veil <= 0 && veilTo <= 0, 60); }
            IEnumerator Outside(string name, Vector3 eye, Vector3 look, float fov = 55)
            {
                if (!InPlane || flyer == null) yield break; bool ui = flyUi.gameObject.activeSelf; flyUi.gameObject.SetActive(false); float was = Time.captureDeltaTime; Time.captureDeltaTime = 0; Time.timeScale = 0.01f; flyWatch = () => { var c = Rig.Cam.transform; c.position = fieldPlane.TransformPoint(eye); c.LookAt(fieldPlane.TransformPoint(look)); Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.2f; };
                for (int i = 0; i < 3; i++) yield return null; yield return snap(name, 0); flyWatch = null; Time.timeScale = 1; Time.captureDeltaTime = was; if (flyUi != null) flyUi.gameObject.SetActive(ui);
            }
            IEnumerator Shot(string name) { float was = Time.captureDeltaTime; Time.captureDeltaTime = 0; Time.timeScale = 0.01f; yield return null; yield return snap(name, 0); Time.timeScale = 1; Time.captureDeltaTime = was; }
            bool Take(string label) { var d = Hud.Dial; var it = d != null ? d.Find(label) : null; if (it == null) { Check(false, at + ": no choice \"" + label + "\" on " + (d != null ? d.Title : "a dial that isn't there")); return false; } d.Close(); it.Pick?.Invoke(); return true; }
            // Down the approach by itself, until she's stopped.
            IEnumerator Down(Strip s, string shot = null)
            {
                if (flyer == null || s == null) { Check(false, at + ": nothing to land"); yield break; } landTo = s; landEnd = EasyEnd(s); bool down = false; float w = Time.realtimeSinceStartup; while (InPlane && flyer != null && !flyCrashed && Time.realtimeSinceStartup - w < 300) { if (flyer.OnGround && !down) { down = true; if (shot != null) yield return Shot(shot); } if (flyer.OnGround && flyer.V < 0.3f || odd == null && flyJob == null && down && flyer.V < 0.5f) break; if (veilTo > 0) break; yield return null; }
                Check(InPlane && !flyCrashed && down, $"{at}: down on {s.Name} {(flyCrashed ? "CRASHED " + flyWhy : "")}{(flyer != null ? $"at {flyer.Pos}, {flyer.V:0.0} m/s" : "")}"); landTo = null;
            }
            OwnedPlane Get(string id) { var s = AirSpec.Of(id); var p = new OwnedPlane { id = id, tail = "N" + (110 + Save.planes.Count * 37) + "PL", since = Save.day, stand = FleetFree(s), fuel = 1 }; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); return p; }
            IEnumerator Board1(OwnedPlane p)
            {
                You.gameObject.SetActive(true); You.Place(p.At + Quaternion.Euler(0, p.yaw, 0) * new Vector3(-p.Spec.Half - 6, 0, p.Spec.NoseD), 0); Rig.Snap(); stoodDue = 0; yield return Until(() => stood.Exists(x => x.Own == p && x.Up), 60); var st = stood.Find(x => x.Own == p && x.Up); if (st == null) { Check(false, at + ": the " + p.id + " isn't standing at " + p.At); yield break; } StepAboard(st); yield return Frames(3); Check(InCabin, at + ": aboard the " + p.id); if (InCabin) Buckle(); yield return null;
            }

            if (part == 1)
            {
                You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick(); yield return Frames(10);
                // ---------- The simulator ----------
                at = "simulator"; ParkingGarage.FootY = 0; You.Place(SimFoot + Vector3.left * 2, 90); ParkingGarage.FootY = 0; yield return Until(() => fieldParts.Exists(p => p.Name == "Hangar 1" && p.Root != null), 60); yield return Frames(20); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.Root.gameObject.SetActive(false);
                foreach (var (name, eye, to) in new[] { ("2200-simulator", SimAt + V3(-7.5f, 1.7f, -5.5f), SimAt + V3(0, 1.8f, 0)), ("2201-simulator-steps", SimAt + V3(-6.5f, 1.7f, 0), SimAt + V3(0, 2.2f, 0)) }) { for (int i = 0; i < 8; i++) { Rig.Focus = eye; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye)); Rig.Cam.fieldOfView = 70; yield return null; } yield return snap(name, 0.1f); }
                Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; You.Place(SimFoot, 90); yield return Frames(6); Check(simSpot != null, "the simulator can be used"); SimDial(); yield return snap("2202-which-cockpit", 0.6f); Take(AirSpec.Medium.Name); yield return snap("2203-what-day", 0.6f); Take("Just land it"); yield return Until(() => InPlane, 60); yield return Clear(); Time.captureDeltaTime = 0.06f;
                Check(InPlane && odd != null && odd.Sim && !flyer.OnGround, "she's on the way in"); if (InPlane) { yield return Shot("2204-in-the-simulator"); int cash = Save.money, planes = Save.planes.Count; var before = Save.planeBackDay; float hp = Save.hp; CrashPlane("You flew it into the ground."); yield return Clear(); yield return Frames(4); Check(InPlane && !flyCrashed && !flyer.OnGround, "a crash puts you back at the start"); Check(Save.money == cash && Save.hp == hp && Save.planeBackDay == before && Save.planes.Count == planes, "and costs nothing"); }
                yield return Down(odd?.Land, "2205-simulator-touching"); yield return Until(() => Hud.Dial != null, 40); Check(Hud.Dial != null, "scored, and asks if you want another go"); yield return snap("2206-again", 0.2f); Hud.Dial?.Close(); yield return null;
                for (int day = 1; day < SimDays.Length - 1; day++) { at = "simulator " + SimDays[day].name; if (odd == null) break; odd.Day = day; SimSet(); yield return null; yield return Until(() => flyAir.Ready, 40); if (day == 1) { flyer.Lever = 1; hold = 0; float w = Time.realtimeSinceStartup; flyStick = () => new Vector2(Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, Strips()[1].Yaw(0)) / 25, -1, 1), flyer.V > flyer.LiftSpeed ? 0.7f : 0); while (InPlane && flyAloft < 11 && Time.realtimeSinceStartup - w < 120) yield return null; Check(Mathf.Abs(woundTurn) > 0.05f, at + ": it quits after you leave the ground"); flyStick = () => landTo != null ? AutoStick(Time.deltaTime) : Vector2.zero; } else for (float t = 0; t < (day == 3 ? 0.5f : 7); t += Time.deltaTime) yield return null; Check(InPlane && odd != null, at + ": flying"); yield return Shot((2206 + day) + "-simulator-" + SimDays[day].name.Replace(' ', '-').ToLower()); if (day >= 3 && day != 5) yield return Down(odd.Land); later.Clear(); Hud.Dial?.Close(); yield return null; }
                at = "simulator"; Time.captureDeltaTime = 0; SimOut(); yield return Clear(); yield return Until(() => !InPlane, 30); yield return Frames(10); Check(!InPlane && !InCabin && Flat(You.transform.position - SimFoot).magnitude < 3, "climbed out in the hangar, at " + You.transform.position); Check(oddWind == Vector3.zero && oddFog == 0 && woundTurn == 0, "and the weather stayed in the box"); yield return snap("2213-climbed-out", 0.5f);

                // ---------- New York and back ----------
                var jet = Get("737"); var small = Get("787"); Air.Applicants(true); AirRoute Way(string to) => Air.Open(AirWorld.Of("MPL"), AirWorld.Of(to), Save.day); var ny = Way("JFK"); var rome = Way("FCO"); Air.Staff(jet); Air.Staff(small);
                at = "New York"; yield return Board1(jet); if (InCabin)
                {
                    StartUp(); yield return snap("2215-where-to", 0.6f); if (Take(ny.B.Name)) { yield return Frames(3); if (Hud.Dial != null) { yield return snap("2216-who-flies", 0.6f); Take("Captain"); } } Time.captureDeltaTime = 0.08f; yield return Frames(20); yield return snap("2217-boarding", 0); yield return Until(() => trip != null && trip.On >= trip.People, 90); Check(trip != null && trip.On == trip.People && trip.People > 0, at + ": " + trip?.On + " of " + trip?.People + " aboard"); GetUp(); if (inCabin != null) { inCabin.Yaw = 180; yield return Frames(4); yield return snap("2218-full-cabin", 0); Buckle(); } int purse = Air.A.purse; ShutDoors(); yield return Until(() => InPlane, 20); Check(InPlane && flyer != null, at + ": doors shut, engines on"); yield return Frames(6);
                    if (InPlane) { yield return snap("2219-gate-and-rings", 0); var go = Flat(trip.Gate - trip.From.Mid).normalized; hold = trip.Gate.y; Fling(trip.Gate - go * 700, Quaternion.LookRotation(go).eulerAngles.y); yield return Frames(3); yield return Shot("2220-the-ring-in-the-sky"); yield return Until(() => aloft != null, 90); hold = 0; Check(aloft != null, at + ": through the ring and over the clouds"); yield return Clear(); }
                    if (aloft != null)
                    {
                        yield return Frames(8); yield return snap("2221-over-the-clouds", 0); yield return Outside("2222-from-outside", new Vector3(-26, 3, 30), new Vector3(0, 3, 0)); WalkCabin(); yield return Frames(4); Check(inCabin != null, at + ": out of the seat"); if (inCabin != null) { inCabin.Yaw = 180; inCabin.Me = OnTheAisle(inCabin.C, new Vector3(0, inCabin.Me.y, jet.Spec.Z(jet.Spec.Length * 0.35f))); yield return Frames(4); yield return snap("2223-walking-the-cabin", 0); BackToControls(); } yield return Frames(3); skipping = true; yield return Until(() => trip == null || trip.T.there, 120); Check(trip != null && trip.T.there, at + ": turned round there"); yield return Until(() => veilTo > 0 || veil > 0, 5); yield return Clear(); skipping = true; yield return Until(() => aloft == null, 120); yield return Clear(); Check(aloft == null && trip != null && trip.To != null, at + ": home's dead ahead"); yield return Frames(4); yield return Shot("2224-home-ahead"); yield return Down(trip?.To, "2225-landing"); LeavePlane(); yield return Frames(6); Check(trip == null, at + ": that was the flight"); Check(Air.A.purse != purse, at + ": it paid " + (Air.A.purse - purse)); yield return snap("2226-paid", 0); OffPlane(); yield return Frames(4);
                    }
                }
                // ---------- Rome, and get out ----------
                at = "Rome"; Time.captureDeltaTime = 0; yield return Board1(small); if (InCabin)
                {
                    Book(inCabin.St, rome, false); Time.captureDeltaTime = 0.08f; yield return Until(() => trip != null && trip.On >= trip.People, 90); ShutDoors(); yield return Until(() => InPlane, 20); if (InPlane) { hold = trip.Gate.y; Fling(trip.Gate, 90); yield return Until(() => aloft != null, 60); hold = 0; yield return Clear(); skipping = true; yield return Until(() => aloft == null, 400); yield return Clear(); Check(Abroad.Here != null, at + ": in " + (Abroad.Here != null ? Abroad.Here.Id : "nowhere")); yield return Shot("2228-rome-ahead"); yield return Down(trip?.To, "2229-rome-landing"); }
                    if (InPlane && Abroad.Here != null)
                    {
                        LeavePlane(); yield return Frames(6); Check(trip != null && trip.T.there && trip.Boarding, at + ": they get off, the others get on"); OffPlane(); Time.captureDeltaTime = 0; yield return Frames(12); Check(!InCabin && !InPlane, at + ": standing in Italy at " + You.transform.position); yield return snap("2230-standing-there", 1); var st = stood.Find(x => x.Own == small); Check(st != null && st.Up && Flat(st.At - You.transform.position).magnitude < 60, at + ": she's beside you"); Check(vanHere != null || vanFor != null, at + ": a van to the terminal");
                        if (st != null) { StepAboard(st); yield return Frames(3); if (InCabin) { Buckle(); StartUp(); Hud.Dial?.Close(); yield return Frames(3); Time.captureDeltaTime = 0.08f; yield return Until(() => trip != null && trip.On >= trip.People, 90); if (!InPlane) ShutDoors(); yield return Until(() => InPlane, 20); Check(InPlane, at + ": going home"); if (InPlane) { hold = trip.Gate.y; Fling(trip.Gate, 270); yield return Until(() => aloft != null, 60); hold = 0; yield return Clear(); skipping = true; yield return Until(() => aloft == null, 200); yield return Clear(); Check(Abroad.Here == null, at + ": back in your own valley"); yield return Down(trip?.To); LeavePlane(); yield return Frames(6); Check(trip == null, at + ": finished"); OffPlane(); yield return Frames(4); } } }
                    }
                }
                // ---------- First class ----------
                at = "first class"; Time.captureDeltaTime = 0; yield return Board1(jet); if (InCabin) { Book(inCabin.St, ny, true); yield return Frames(3); Time.captureDeltaTime = 0.1f; var seat = inCabin.C.Spots.Find(p => p.Kind == "seat"); if (seat != null) { inCabin.Seat = seat; inCabin.Yaw = 90; } yield return Until(() => aloft != null, 420); Check(aloft != null, at + ": your crew took her up"); yield return Clear(); yield return Frames(5); yield return snap("2233-first-class", 0); skipping = true; yield return Until(() => trip == null || trip.T.there, 120); yield return Frames(40); yield return Clear(); skipping = true; yield return Until(() => trip == null, 500); Check(trip == null, at + ": and brought her home"); yield return Frames(6); yield return snap("2234-home-again", 0); if (InPlane) LeavePlane(); if (InCabin) OffPlane(); }
            }

            if (part == 2)
            {
                var big = Get("787"); Air.Applicants(true); Air.Staff(big); var r = Air.Open(AirWorld.Of("MPL"), AirWorld.Of("LHR"), Save.day); at = "getting up there"; yield return Board1(big); if (!InCabin) { Note(bad + " FAILED"); yield break; } Book(inCabin.St, r, false); Time.captureDeltaTime = 0.1f; yield return Until(() => trip != null && trip.On >= trip.People, 90); ShutDoors(); yield return Until(() => InPlane, 20); beatsAuto = 0.94f; int shot = 2240, runs = 0;
                foreach (var key in new[] { "collapse", "engine", "gun", "smoke", "pressure", "storm", "baby", "fight", "fuel", "dog", "stowaway", "fish", "note", "ice", "jets", "nice", "lamp" })
                {
                    int ways = 1; for (int k = 0; k < ways; k++)
                    {
                        at = key + " " + (k + 1); if (!InPlane || flyer == null || trip == null) { Check(false, at + ": no plane to be in"); break; } if (inCabin != null) BackToControls(); yield return Clear(); later.Clear(); Hud.Dial?.Close(); trip.Free = false; trip.Crew = false; trip.T.there = false; wound = default; Save.hp = 100; Trouble = null; EndCruise(); var c = new OverClouds { Long = 400 }; c.Over = () => { }; BeginCruise(c); c.At = flyer.Pos; yield return Frames(2);
                        troubleTruth = k + runs; runs++; troubleSet = key; TroubleNow(); var m = Trouble; if (m == null || m.Key != key) { Check(false, at + ": didn't happen"); break; } yield return Until(() => Hud.Dial != null || Trouble == null || Trouble.At != null, 20); yield return Frames(3); if (k == 0) yield return snap(shot++ + "-" + key, 0); var road = new StringBuilder(); bool cabin = false, first = true; float w = Time.realtimeSinceStartup;
                        while (Trouble != null && InPlane && Time.realtimeSinceStartup - w < 75)
                        {
                            var d = Hud.Dial; if (d != null && !d.Closing) { if (first) ways = Mathf.Max(ways, d.Count); int n = first ? Mathf.Min(k, d.Count - 1) : UnityEngine.Random.Range(0, d.Count); first = false; var it = d.Nth(n); road.Append(" > ").Append(it.Label); yield return null; d.Close(); it.Pick?.Invoke(); yield return Frames(2); continue; }
                            if (Trouble.At != null && inCabin != null && inCabin.Seat == null && !inCabin.Pit) { var to = Trouble.At.Value; inCabin.Me = OnTheAisle(inCabin.C, to); foreach (float e in new[] { 1.25f, -1.25f }) { var off = OnTheAisle(inCabin.C, to + new Vector3(0, 0, e)); if (Mathf.Abs(off.y - to.y) < 0.4f && Mathf.Abs(off.x - to.x) < 0.8f && Mathf.Abs(off.z - to.z) > 0.8f && Trouble.Things.TrueForAll(g => g == null || (g.transform.localPosition - off).sqrMagnitude > 0.5f)) { inCabin.Me = off; break; } } var look = to - inCabin.Me; if (new Vector2(look.x, look.z).magnitude > 0.2f) inCabin.Yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg; yield return Frames(3); if (!cabin && k == 0) { cabin = true; yield return snap(shot++ + "-" + key + "-in-the-back", 0); } var act = TroubleAct(inCabin); if (act == null) { Check(false, at + road + ": can't reach it at " + to + " from " + inCabin.Me); break; } road.Append(" > ").Append(act.Say); act.Tap(); yield return Frames(2); continue; }
                            yield return null;
                        }
                        Check(Trouble == null && InPlane, at + road + ": over with" + (Trouble != null ? ", stuck" + (Trouble.At != null ? " waiting at a spot" : "") : "") + ", stars " + (trip != null ? trip.T.rate.ToString("0.0") : "?")); if (Trouble != null) Settled("", 0); aloft.Over = () => { };
                    }
                }
                at = "birds"; beatsAuto = -1; Note(runs + " ways through it");
            }

            if (part == 3)
            {
                You.Place(Town.FieldStand, 0); int shot = 2280; OfferOdd("fire"); yield return snap("2279-the-call", 0.8f); OddAsk("fire", "Ranger Okafor", "fire", "Three fires up by Pinecrest, one airplane, no pilot. Tell me you're close.", "Drop on the fires, low"); yield return snap("2278-the-ask", 0.6f); Hud.Dial?.Close(); yield return null;
                foreach (var key in OddKeys) for (int go = 0; go < 2; go++)
                {
                    at = key + " " + go; oddTruth = go; int cash = Save.money; Time.captureDeltaTime = 0; yield return Clear(); OddStart(key); yield return Until(() => InPlane && odd != null && flyJob != null, 60); yield return Clear(); if (!InPlane || odd == null) { Check(false, at + ": didn't start"); continue; } var o = odd; var j = flyJob; Time.captureDeltaTime = 0.06f; yield return Frames(6);
                    if (flyer.OnGround) { if (go == 0) yield return Outside(shot++ + "-" + key + "-ready", new Vector3(26, 5, 34), new Vector3(0, 3, 0)); var s1 = Strips()[1]; Fling(s1.Mid + Vector3.up * 220, s1.Yaw(0)); } hold = flyer.Pos.y; for (float t = 0; t < 5 && InPlane; t += Time.deltaTime) yield return null; if (!InPlane || flyCrashed) { Check(false, at + ": crashed at once, " + flyWhy); yield return Until(() => !InPlane, 40); continue; }
                    if (go == 0) { yield return Shot(shot++ + "-" + key); yield return Outside(shot++ + "-" + key + "-outside", new Vector3(-30, 6, -44), new Vector3(0, 2, 30), 62); } bool strip = key == "ice" || key == "wounded"; float began = Time.realtimeSinceStartup;
                    if (strip)
                    {
                        flyer.Pos = At0(0, 0.02f, 0); flyer.Yaw = 90; flyer.V = 0; flyer.Lever = flyer.Power = 0; flyer.OnGround = true; flyer.Gamma = 0; flyer.Bank = 0; flyer.Pitch = 0; flyAir.Follow(flyer.Pos, Vector3.zero); yield return Frames(10); if (go == 0) yield return Outside(shot++ + "-" + key + "-on-the-ground", new Vector3(16, 4, 20), new Vector3(0, 1.5f, 0), 62); yield return Until(() => !InPlane || flyCrashed || j.Stops[0].Done, 150); Check(InPlane && !flyCrashed && j.Stops[0].Done, at + ": they're aboard " + flyWhy); if (InPlane && !flyCrashed) { hold = 190; Fling(At0(500, 180, 0), 90); }
                    }
                    else while (InPlane && !flyCrashed && odd == o && j.Next != null && Time.realtimeSinceStartup - began < 200)
                    {
                        var s = j.Next; if (s.Near <= 0) { yield return null; continue; } var from = Flat(s.At - flyer.Pos).normalized; if (from.sqrMagnitude < 0.5f) from = Vector3.forward; float high = Mathf.Clamp((s.Low + s.High) / 2, 60, 330); int left = j.Stops.FindAll(x => x.Done).Count, tries = o.Tries; hold = s.At.y + high; if (key != "storm") { float low = 1e9f; var best = from; for (int q = 0; q < 12; q++) { var way = Quaternion.Euler(0, q * 30, 0) * from; float top = 0; for (int b = -160; b <= 560; b += 40) top = Mathf.Max(top, FlyFloor(s.At + way * b + Vector3.up * high)); if (top < low - 6) { low = top; best = way; } } from = best; hold = Mathf.Max(hold, low + 30); } bool storm = key == "storm"; Fling(s.At - from * Mathf.Min(s.Near * 0.8f, storm ? 165 : 150) + Vector3.up * high, Quaternion.LookRotation(from).eulerAngles.y + (storm ? 130 : 0)); yield return null;      // past it, not through it
                        if (o.DropAt) { yield return null; if (key != "storm") { float w = Time.realtimeSinceStartup; while (InPlane && !flyCrashed && Time.realtimeSinceStartup - w < 25 && Flat(s.At - flyer.Pos).magnitude > flyer.V * Mathf.Clamp((flyer.Pos.y - s.At.y) / 26, 0.8f, 4)) yield return null; } o.Drop(); if (go == 0 && j.Stops.IndexOf(s) == 0) { for (int i = 0; i < 12; i++) yield return null; yield return Outside(shot++ + "-" + key + "-dropping", new Vector3(-46, 18, 30), new Vector3(0, -6, -20), 66); } float t0 = Time.time; while (InPlane && Time.time - t0 < 3.2f) yield return null; }
                        else yield return Until(() => s.Done || !InPlane || flyCrashed, 25);
                    }
                    Check(InPlane && !flyCrashed && odd == o && j.Next == null, $"{at}: the work's done, {o.Good} good, {o.Tries} tries {(flyCrashed ? "CRASHED " + flyWhy : "")}"); if (!InPlane || flyCrashed || odd != o) { yield return Until(() => !InPlane, 60); continue; }
                    if (o.Away) { yield return Until(() => !o.Away || !InPlane, 60); yield return Clear(); Check(InPlane && !o.Away, at + ": out of there and over Maple"); } else LineUp(j.Land, EasyEnd(j.Land)); if (!InPlane || flyer == null) { continue; } later.Clear(); hold = 0; yield return Down(j.Land); yield return Until(() => flyJob == null, 15); Check(flyJob == null && odd == null, at + ": over, and they know it"); Check(Save.money > cash, at + ": paid " + (Save.money - cash)); if (go == 0) yield return snap(shot++ + "-" + key + "-after", 0); Time.captureDeltaTime = 0; if (InPlane) LeavePlane(); if (InCabin) OffPlane(); yield return Frames(8); Check(!InPlane && !InCabin && You.gameObject.activeSelf, at + ": out and standing at " + You.transform.position); Check(oddWind == Vector3.zero, at + ": the wind's gone"); TwinGone();
                }
                oddTruth = -1;
            }
            Time.captureDeltaTime = 0; Time.timeScale = 1; flyStick = null; Application.logMessageReceived -= Hear; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
