using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "workshop" (shots 2345-2399): the hall where planes are worked on. Every part looked at, every upgrade bolted on and
    /// checked on the plane itself, every repair done by the crew and by hand; then she's flown, and lands herself in fog at both airports.
    public partial class Life
    {
        IEnumerator WorkShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string x) { log.AppendLine(x); File.WriteAllText(Path.Combine(folder, "workshop-report.txt"), log.ToString()); } void Check(bool ok, string x) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + x); }
            var said = new HashSet<string>(); void Hear(string text, string trace, LogType type) { if (type == LogType.Exception && said.Add(text)) Check(false, "broke: " + text + " " + trace.Split('\n')[0]); } Application.logMessageReceived += Hear;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 900000000; Save.day = 23; Save.minute = 13 * 60; Weather.Force = 0; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); stoodFor = null; flyStick = () => Vector2.zero;
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            IEnumerator Wait(float s) { float w = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - w < s) yield return null; }
            IEnumerator Clear() { yield return Until(() => veil <= 0 && veilTo <= 0, 60); }
            bool Take(string label) { var d = Hud.Dial; var it = d != null ? d.Find(label) : null; if (it == null || !it.Enabled) { Check(false, "no choice \"" + label + "\" on " + (d != null ? d.Title : "a dial that isn't there")); return false; } d.Close(); it.Pick?.Invoke(); return true; }
            OwnedPlane Get(string id) { var s = AirSpec.Of(id); var p = new OwnedPlane { id = id, tail = "N" + (110 + Save.planes.Count * 37) + "PL", since = Save.day, stand = FleetFree(s), fuel = 1 }; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); return p; }
            int Tris(Transform on) { int n = 0; foreach (var m in on.GetComponentsInChildren<MeshFilter>()) if (m.sharedMesh != null) for (int i = 0; i < m.sharedMesh.subMeshCount; i++) n += (int)m.sharedMesh.GetIndexCount(i) / 3; return n; }
            IEnumerator Beside(OwnedPlane p) { You.gameObject.SetActive(true); You.Place(p.At + Quaternion.Euler(0, p.yaw, 0) * new Vector3(-p.Spec.Half - 6, 0, p.Spec.NoseD), 0); Rig.Snap(); stoodDue = 0; yield return Until(() => stood.Exists(x => x.Own == p && x.Up), 60); Check(stood.Exists(x => x.Own == p && x.Up), p.id + ": standing at home"); }
            IEnumerator In(OwnedPlane p) { yield return Beside(p); WorksEnter(p); yield return Until(() => works != null && works.Ship != null && worksUi != null, 60); yield return Clear(); yield return Wait(1); Check(works != null && works.Ship != null, p.id + ": in the hall"); }
            // Opens a part's dial and gives the camera time to get there.
            IEnumerator Part(string key, float wait = 1.4f) { if (Hud.Dial != null) { Hud.Dial.Close(); yield return null; } var x = works.Spots.Find(q => q.Key == key); if (x == null) { Check(false, "no " + key + " on the " + works.P.id); yield break; } WorksTap(x); yield return Wait(wait); if (key != "Paint") Check(Hud.Dial != null && Hud.Dial.Count > 0, works.P.id + " " + key + ": " + (Hud.Dial?.Count ?? 0) + " things to do"); }
            IEnumerator Fit(string key, string label, Func<AirFit, bool> there, string shot = null, Func<string> wrong = null)
            {
                yield return Part(key, 0.5f); int cash = Save.money, was = works.P.fit.Key; if (!Take(label)) yield break; Check(works.Busy, label + ": the crew's on it"); if (shot != null && shot.StartsWith("*")) { yield return Wait(1.2f); yield return snap(shot.Substring(1), 0); shot = null; } yield return Until(() => !works.Busy, 30); yield return Wait(0.6f);
                Check(there(works.P.fit) && works.P.fit.Key != was && Save.money < cash, $"{works.P.id} {label}: on her, for ${cash - Save.money:N0}"); string no = wrong?.Invoke(); if (wrong != null) Check(no == null, works.P.id + " " + label + ": " + (no ?? "shows on the plane")); yield return Until(() => Hud.Dial != null, 8); if (shot != null) { Hud.Dial?.Close(); yield return Wait(1.0f); yield return snap(shot, 0); } Hud.Dial?.Close(); yield return null;
            }

            // ---------- The 737, all of it ----------
            var jet = Get("737"); var small = Get("sr22"); var wide = Get("787"); yield return In(jet); if (works == null) { Note(bad + " FAILED"); yield break; }
            Note($"  hall and plane: {Tris(works.Root)} triangles, the plane alone {Tris(works.Ship.transform)}"); Check(works.Spots.Count == 8, works.Spots.Count + " parts to tap"); int seen = works.Spots.Count(x => x.R != null && x.R.gameObject.activeSelf); Check(seen >= 5, seen + " of them in view from where you come in"); yield return snap("2345-the-hall", 0);
            int shot = 2346; foreach (var key in new[] { "Engines", "Wheels", "Wingtips", "Body", "Cockpit", "Cabin", "Freight" }) { yield return Part(key); yield return snap(shot++ + "-737-" + key.ToLower(), 0); Hud.Dial?.Close(); WorksBack(); yield return Wait(0.6f); }
            float r0 = jet.Spec.EngineR, w0 = jet.Spec.Span; yield return Fit("Engines", "Bigger fans", f => f.fans == 1, "*2354-crew-at-work", () => jet.Spec.EngineR > r0 ? null : "the cowls didn't grow"); yield return Fit("Engines", "Newest engines", f => f.fans == 2, "2355-newest-engines"); yield return Fit("Wheels", "Carbon brakes", f => f.stops == 1); yield return Fit("Wheels", "Brakes and reversers", f => f.stops == 2, "2356-reversers"); yield return Fit("Wingtips", "Winglets", f => f.tips == 1, "2357-winglets"); yield return Fit("Wingtips", "Split tips", f => f.tips == 2, "2358-split-tips");
            yield return Fit("Cockpit", "Glass screens", f => f.deck == 1, "2359-glass-screens"); yield return Fit("Cockpit", "Lands herself", f => f.deck == 2); yield return Fit("Cockpit", "Runway on the glass", f => f.deck == 3, "2360-pane-in-front"); foreach (var (label, bit, name) in new[] { ("Mood lights", AirFit.Mood, "2361-mood-lights"), ("Screens", AirFit.Screens, "2362-screens"), ("Wifi", AirFit.Wifi, null), ("A bar", AirFit.Bar, "2363-a-bar") }) yield return Fit("Cabin", label, f => f.Has(bit), name);
            int n0 = Airline.Seats(jet.Spec); foreach (var (label, plan, name) in new[] { ("Pack them in", 1, "2364-packed-in"), ("Business up front", 2, "2365-business"), ("First class", 3, "2366-first-class") })
            {
                yield return Part("Cabin", 0.5f); if (!Take("Seats")) continue; yield return Wait(0.4f); if (plan == 1) yield return snap("2367-which-seats", 0.3f); int cash = Save.money; if (!Take(label)) continue; yield return Until(() => !works.Busy, 30); yield return Wait(0.6f); int now = Airline.Seats(jet.Spec); Check(jet.fit.plan == plan && Save.money < cash && (plan == 1 ? now > n0 : now < n0), $"737 {label}: {now} seats, she came with {n0}"); yield return Until(() => Hud.Dial != null, 8); Hud.Dial?.Close(); yield return Wait(1); yield return snap(name, 0);
            }
            yield return Fit("Freight", "Fly boxes", f => f.Freight, "2368-freight-door", () => jet.Spec.BigDoor > 0 ? null : "no big door"); WorksBack(); var inside = works.Spots.Find(x => x.Key == "Cabin"); WorksTap(inside); yield return Wait(1); Hud.Dial?.Close(); works.At = inside; yield return Wait(0.3f); yield return snap("2369-freight-inside", 0); WorksBack(); yield return Fit("Freight", "Fly people", f => !f.Freight); WorksBack(); yield return Wait(1.4f); yield return snap("2370-all-of-it-on", 0); Note($"  737 with everything on: {Tris(works.Ship.transform)} triangles"); Note($"  spent ${jet.fit.spent:N0} on a ${jet.Spec.Stock.price:N0} plane");

            // ---------- Worn out, and put right ----------
            for (int i = 0; i < 5; i++) jet.fit.worn[i] = 0.62f + i * 0.08f; jet.fit.light = AirFit.Wheels; WorksBack(); yield return Wait(1.2f); yield return snap("2371-worn", 0); { yield return Part("Body", 1); yield return snap("2372-worn-body", 0); int cash = Save.money; if (Take("Put it right")) { yield return Until(() => !works.Busy, 30); Check(jet.fit.worn[AirFit.Body] < 0.01f && Save.money < cash, $"the crew put the body right for ${cash - Save.money:N0}"); yield return Until(() => Hud.Dial != null, 8); } }
            WorkGame.Auto = 0.97f; beatsAuto = 0.97f; foreach (var (key, part, name) in new[] { ("Engines", AirFit.Engines, "2373-bolts"), ("Wheels", AirFit.Wheels, null), ("Cockpit", AirFit.Deck, "2374-lamps"), ("Cabin", AirFit.Cabin, "2375-wiping"), ("Body", AirFit.Body, "2376-rivets") })
            {
                if (part == AirFit.Body) jet.fit.worn[part] = 0.7f; yield return Part(key, 0.5f); WorkGame.Auto = name != null ? -1 : 0.97f; if (!Take("Do it yourself")) continue; Check(works.Busy, key + ": your hands on it"); if (name != null) { yield return Wait(part == AirFit.Deck ? 1.3f : 0.4f); yield return snap(name, 0); } WorkGame.Auto = 0.97f; yield return Until(() => works == null || !works.Busy, 60); Check(works != null && !works.Busy && jet.fit.worn[part] < 0.2f, $"{key} by hand: {jet.fit.worn[part] * 100:0}% worn after"); yield return Until(() => Hud.Dial != null, 8); Hud.Dial?.Close(); yield return null;
            }
            Check(jet.fit.light < 0, "the amber light's out"); jet.fit.worn[AirFit.Engines] = 0.8f; WorkGame.Auto = 0; yield return Part("Engines", 0.5f); if (Take("Do it yourself")) { yield return Until(() => !works.Busy, 60); Check(jet.fit.worn[AirFit.Engines] > 0.2f, $"a bad job leaves her {jet.fit.worn[AirFit.Engines] * 100:0}% worn"); yield return Until(() => Hud.Dial != null, 8); } WorkGame.Auto = beatsAuto = -1; jet.fit.Mend(AirFit.Engines); Hud.Dial?.Close(); WorksBack();
            var where = You.transform.position; WorksLeave(); yield return Until(() => works == null, 20); yield return Clear(); yield return Wait(1); Check(works == null && You.gameObject.activeSelf && Rig.Mode != CameraRig.View.Scope && GameObject.Find("Work hall") == null, "back out beside her"); Check((You.transform.position - where).magnitude < 1, "where you were"); yield return Until(() => stood.Exists(x => x.Own == jet && x.Up), 30); yield return snap("2377-back-outside", 0.5f);

            // ---------- A little one, and a big one ----------
            foreach (var (p, name) in new[] { (small, "2378-sr22"), (wide, "2382-787") })
            {
                yield return In(p); if (works == null) continue; int num = int.Parse(name.Substring(0, 4)); yield return snap(name, 0); Note($"  {p.id} in the hall: {Tris(works.Root)} triangles"); foreach (var x in works.Spots.Select(q => q.Key).ToList()) { if (x == "Paint") continue; yield return Part(x, 1.2f); if (x is "Engines" or "Cabin") yield return snap(++num + "-" + p.id + "-" + x.ToLower(), 0); Hud.Dial?.Close(); WorksBack(); yield return null; }
                yield return Fit("Engines", p == small ? "Curved blades" : "Newest engines", f => f.fans == 2, ++num + "-" + p.id + "-engines-on"); WorksBack(); WorksLeave(); yield return Until(() => works == null, 20); yield return Clear();
            }

            // ---------- She lands herself, in fog ----------
            Weather.Force = -1; Weather.Want = Weather.Kind.Fog; Hud.Dial?.Close(); yield return Beside(jet); var st = stood.Find(x => x.Own == jet && x.Up); if (st != null)
            {
                StepAboard(st); yield return Wait(0.3f); if (InCabin) { Buckle(); yield return null; TakeControls(); } yield return Until(() => InPlane && flyer != null, 20); Check(InPlane, "up front, engines running"); Time.captureDeltaTime = 0.06f; int num = 2388; foreach (var (go, name) in new[] { (1, "Maple"), (0, "Eastgate") })
                {
                    if (!InPlane || flyer == null) break; var s = Strips()[go]; flyGo = go; autoStrip = null; int end = EasyEnd(s); var way = s.Way(end); var over = new Vector3(way.z, 0, -way.x); Fling(s.Aim(end) - way * 3300 + over * 500 + Vector3.up * 330, s.Yaw(end) + 40); yield return Until(() => flyAir.Ready, 40); FlyView1(true); AutoOn(true); Check(flyAuto, name + ": autopilot's on"); float w = Time.realtimeSinceStartup; bool pic = false, near = false, locked = false;
                    while (InPlane && !flyCrashed && Time.realtimeSinceStartup - w < 260) { locked |= landTo != null; float left = Flat(s.Aim(end) - flyer.Pos).magnitude; if (!pic && landTo != null && left < 1500) { pic = true; yield return snap(num++ + "-" + name.ToLower() + "-through-the-fog", 0); } if (!near && left < 420) { near = true; yield return snap(num++ + "-" + name.ToLower() + "-nearly-down", 0); } if (flyer.OnGround && flyer.V < 0.5f) break; if (!flyAuto && !flyer.OnGround) break; yield return null; }
                    Check(locked, name + ": found the runway"); Check(InPlane && !flyCrashed && flyer.OnGround && flyer.V < 0.6f && Mathf.Abs(Vector3.Dot(flyer.Pos - s.Mid, over)) < s.Half + 2, $"{name}: landed herself, {(flyCrashed ? "CRASHED " + flyWhy : "")} at {flyer?.Pos}, {flyer?.V:0.0} m/s, hardest {flyWorst:0.0}"); yield return snap(num++ + "-" + name.ToLower() + "-down", 0); if (flyCrashed) { yield return Until(() => !InPlane, 40); break; } for (float t = 0; t < 1; t += Time.deltaTime) yield return null;
                }
                if (InPlane) { jet.fit.worn[AirFit.Engines] = 0.95f; LampOn(true); yield return Wait(0.5f); yield return snap("2396-amber-light", 0); Check(jet.fit.light >= 0 && lampPic != null, "the amber light's on: " + (jet.fit.light >= 0 ? PartNames[jet.fit.light] : "none")); LeavePlane(); yield return Wait(0.5f); if (InCabin) OffPlane(); }
            }
            Time.captureDeltaTime = 0; Weather.Want = null; flyStick = null; Application.logMessageReceived -= Hear; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
