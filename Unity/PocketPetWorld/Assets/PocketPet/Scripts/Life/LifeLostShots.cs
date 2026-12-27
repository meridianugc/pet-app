using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for what else there is to planes. "lost" (shots 1800-1899): every lost plane where it lies, walked up to, hauled home, put right part by
    /// part in the yard and flown. "checkride" (shots 1900-1949): a check ride in the SR22 from start to wings, the score for a landing, the logbook and the wings page.
    public partial class Life
    {
        IEnumerator LostShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "lost-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 500000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); Save.lost.Clear(); stoodFor = null;
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            IEnumerator From(string name, Vector3 eye, Vector3 at, float fov = 62)
            {
                eye.y = Mathf.Max(eye.y, SandFeet.Ground(eye) + 1.65f); You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.Root.gameObject.SetActive(false); void Look() { Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); Rig.Cam.fieldOfView = fov; Rig.Focus = eye; }
                Look(); yield return Frames(8); Look(); yield return snap(name, 0.6f); Hud.Root.gameObject.SetActive(true); You.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform;
            }
            Stood Of(int i) => stood.Find(x => x.Lost != null && x.Which == i);
            for (int i = 0; i < LostPlane.All.Length; i++)
            {
                var l = LostPlane.All[i]; string n = (1800 + i * 4).ToString() + "-" + l.Id; var q = Quaternion.Euler(0, l.Yaw, 0); float r = Mathf.Max(l.Spec.Length, l.Spec.Span * 1.5f); var far = l.At + q * new Vector3(-r * 2, 0, r); You.Place(far, 0); yield return Until(() => Of(i) != null && Of(i).Up, 60); var st = Of(i); if (st == null || !st.Up) { Check(false, l.Id + ": not there"); continue; }
                Note($"  {l.Id}: ground {SandFeet.Ground(l.At):0.0}, lies at {st.T.position}, tipped {st.T.eulerAngles}, {st.Solids.Count} solid squares"); Check(FoundOf(i) == null, l.Id + ": not found from far off"); var mid = st.At + Vector3.up * 1.5f;
                yield return From(n + "-from-here", l.At + q * new Vector3(-r * 0.75f, 0, r * 0.85f) + Vector3.up * 1.7f, mid); yield return From(n + "-other-side", l.At + q * new Vector3(r * 0.8f, 0, -r * 0.5f) + Vector3.up * 2.4f, mid); if (i % 2 == 0) yield return From(n + "-above", l.At + q * new Vector3(-r * 0.7f, 0, -r * 1.2f) + Vector3.up * r * 0.9f, mid);
                var deal = st.Deal.Stand; bool blocked = Town.Solids.Exists(x => x.Contains(new Vector2(deal.x, deal.z))); Check(!blocked, l.Id + ": there's room to stand and look her over"); You.Place(deal, st.Yaw + 90); yield return Until(() => FoundOf(i) != null, 6); Check(FoundOf(i) != null, l.Id + ": found by walking up"); if (i == 0) yield return snap("1850-found", 0.2f);
                if (i < 2) { LostDial(st); yield return snap((1851 + i) + "-dial-out-there", 0.8f); Hud.Dial?.Close(); yield return null; } if (i == 0) { LostStory(st); yield return snap("1853-story", 0.6f); Hud.CloseModal(); yield return null; }
                int cash = Save.money; HaulHome(st); Check(cash - Save.money == l.Haul && FoundOf(i).home, $"{l.Id}: hauled for ${l.Haul:N0}"); yield return null;
            }
            // The yard, with all ten in it, then each one done part by part.
            You.Place(new Vector3(1170, 0, 1690), 90); yield return Until(() => { for (int i = 0; i < 10; i++) if (Of(i) == null || !Of(i).Home || !Of(i).Up) return false; return true; }, 60);
            yield return From("1860-yard-from-the-air", new Vector3(1120, 70, 1600), new Vector3(1178, 0, 1705)); yield return From("1861-yard-row", new Vector3(1112, 1.7f, 1690), new Vector3(1180, 3, 1700), 74); yield return From("1862-hangar", new Vector3(1140, 2, 1688), new Vector3(1100, 6, 1689), 74); yield return From("1863-behind-her", new Vector3(1217, 1.7f, 1762), new Vector3(1215, 2, 1745), 70);
            for (int i = 0; i < LostPlane.All.Length; i++)
            {
                var l = LostPlane.All[i]; var st = Of(i); if (st == null || !st.Home) { Check(false, l.Id + ": not in the yard"); continue; } bool show = i == 0 || i == 4 || i == 7; var deal = st.Deal.Stand; Check(!Town.Solids.Exists(x => x.Contains(new Vector2(deal.x, deal.z))), l.Id + ": room to stand beside her in the yard"); var q = Quaternion.Euler(0, st.Yaw, 0); float r = Mathf.Max(st.S.Length, st.S.Span * 1.5f); You.Place(deal, st.Yaw + 90); if (i == 0) { LostDial(st); yield return snap("1864-dial-yard", 0.8f); Hud.Dial?.Close(); yield return null; }
                int[] order = { 0, 1, 2, 3, 4 }; foreach (int part in order) { int cash = Save.money; PutRight(st, part); if (cash - Save.money != l.Cost(part)) Check(false, $"{l.Id}: {MendParts[part].name} took {cash - Save.money}, not {l.Cost(part)}"); yield return Frames(2); if (show && part < 4) yield return From((1865 + i / 3 * 5 + part) + "-" + l.Id + "-" + MendParts[part].name, st.At + q * new Vector3(-r * 0.6f, 1.8f, r * 0.75f), st.At + Vector3.up * 1.6f); }
                yield return Until(() => stood.Exists(x => x.Own != null && x.Own.find == i + 1 && x.Up), 20); var mine = stood.Find(x => x.Own != null && x.Own.find == i + 1); Check(mine != null && mine.Up && Of(i) == null, $"{l.Id}: she's yours, {(mine != null ? mine.Own.tail + ", worth " + Worth(mine.Own) : "")}"); if (mine != null && show) yield return From((1880 + i) + "-" + l.Id + "-done", st.At + q * new Vector3(-r * 0.6f, 1.8f, r * 0.75f), st.At + Vector3.up * 1.6f);
            }
            Check(Save.planes.Count == 10 && Owned("737") == null, $"{Save.planes.Count} planes, and Summit still sells its own 737"); Check((Save.pilotMedals & 56) == 56, "three medals for finding, the first and the last");
            // The three nobody sells: walk aboard and start them.
            foreach (var s in AirSpec.Found)
            {
                var st = stood.Find(x => x.Own != null && x.S == s); if (st == null) continue; You.Place(DoorAt(st) + Quaternion.Euler(0, st.Yaw, 0) * Vector3.left * 3, st.Yaw + 90); StepAboard(st); yield return Frames(3); Check(InCabin, s.Id + ": aboard"); if (!InCabin) continue; yield return snap("189" + Array.IndexOf(AirSpec.Found, s) + "-" + s.Id + "-aboard", 0.5f); Buckle(); yield return null; TakeControls(); Check(InPlane && flyer != null, s.Id + ": starts"); if (!InPlane) { if (InCabin) OffPlane(); continue; }
                var a = flyer.Pos; float c = 0; flyer.Lever = 0.6f; while (InPlane && !flyCrashed && c < 14 && (flyer.Pos - a).magnitude < 14) { c += Mathf.Min(Time.deltaTime, 0.12f); yield return null; } Check(InPlane && !flyCrashed, $"{s.Id}: rolls off her spot, {(flyer != null ? (flyer.Pos - a).magnitude : 0):0} m {flyWhy}"); if (!InPlane || flyCrashed) { yield return Until(() => !InPlane, 40); continue; } flyer.Lever = 0; yield return Until(() => flyer == null || flyer.V < 0.2f, 20); LeavePlane(); yield return Frames(3); if (InCabin) OffPlane(); yield return null;
            }
            OpenLogbook(stood.Find(x => x.Own != null && x.S == AirSpec.Convair)); yield return snap("1895-logbook", 0.6f); Hud.CloseModal(); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }

        IEnumerator CheckShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "checkride-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 500000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); Save.planeRatings = Save.pilotMedals = Save.landings = 0; Save.landBest.Clear(); stoodFor = null; Vector2 hand = Vector2.zero;
            IEnumerator Until(Func<bool> done, float most) { float w = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - w < most) yield return null; }
            You.Place(new Vector3(1508, 0, 1653), 180); yield return Until(() => stood.Exists(x => x.Lost == null && x.S.Id == "sr22" && x.Up), 60); TakePlane(stood.Find(x => x.Lost == null && x.S.Id == "sr22"), false); yield return Until(() => stood.Exists(x => x.Own != null && x.Up), 20); var st = stood.Find(x => x.Own != null); if (st == null) { Check(false, "no plane"); yield break; }
            OpenPilotBook(st); yield return snap("1900-wings-empty", 0.6f); BookCheck(st); yield return null; Check(InCabin, "in the seat with the examiner"); flyStick = () => hand; TakeControls(); Check(checkRide != null && checkRide.Todo.Count == 5, "she's decided: " + (checkRide != null ? string.Join(", ", checkRide.Todo) : "nothing")); if (checkRide == null) yield break; yield return snap("1901-first-ask", 0.6f);
            var strip = Strips()[1]; var d = strip.Way(0); flyer.Pos = strip.Mid + Vector3.up * 220; flyer.Yaw = strip.Yaw(0); flyer.V = 65; flyer.Lever = flyer.Power = 0.8f; flyer.OnGround = false; flyAloft = 30; flyAir.Follow(flyer.Pos, flyer.Velocity); float c = 0; string last = "", now;
            while (InPlane && !flyCrashed && checkRide != null && (now = checkRide.Todo[checkRide.Step]) != "land" && c < 400)
            {
                c += Mathf.Min(Time.deltaTime, 0.12f); if (now != last) { last = now; Note("  asked: " + checkRide.Say.text); yield return snap((1902 + checkRide.Step) + "-" + now, 0.3f); if (checkRide == null) break; } var f = flyer; float want = now == "climb" || now == "up" ? 0.5f : 0, bank = now == "steep" ? checkRide.Aim + 3 : now == "turn" ? Mathf.Clamp(Mathf.DeltaAngle(f.Yaw, checkRide.Aim), -25, 25) : 0;
                f.FlapSetting = now == "slow" ? 2 : 0; f.Lever = now == "slow" ? Mathf.Clamp(0.5f + (f.StallSpeed * 1.27f - f.V) * 0.08f, 0, 1) : 0.85f; float hold = now == "level" ? checkRide.Aim : 250; if (now == "level" || now == "slow" || now == "turn" || now == "steep") want = Mathf.Clamp((hold - f.Pos.y) / 60 - f.Climb * 0.06f + (now == "steep" ? 0.25f : 0), -0.6f, 0.7f);
                hand.x = Mathf.Clamp((bank - f.Bank) / 20, -1, 1); if (Mathf.Abs(bank) > 1) hand.x = Mathf.Clamp(hand.x + bank / f.Lean, -1, 1); hand.y = want; yield return null; if (!Town.World.Contains(new Vector2(f.Pos.x, f.Pos.z))) { f.Pos = new Vector3(strip.Mid.x, f.Pos.y, strip.Mid.z); flyAir.Follow(f.Pos, f.Velocity); }
            }
            Check(checkRide != null && checkRide.Todo[checkRide.Step] == "land", $"everything she asked for in the air, {c:0} s {flyWhy}"); if (checkRide == null || !InPlane || flyCrashed) yield break;
            // Down on the mark.
            var aim = strip.Aim(0); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(strip.Glide[0] * Mathf.Deg2Rad); flyer.FlapSetting = 3; flyer.FlapDeg = 30; float slow = flyer.StallSpeed; flyer.Pos = aim - d * 500 + Vector3.up * 500 * glide; flyer.Yaw = strip.Yaw(0); flyer.V = slow * 1.25f; flyer.Lever = flyer.Power = 0.35f; flyer.Gamma = -strip.Glide[0]; flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyAloft = 30; flyCamYaw = flyer.Yaw; flyWorst = 0; flyBounces = 0; flyAir.Follow(flyer.Pos, flyer.Velocity); c = 0; bool shot = false;
            while (InPlane && !flyCrashed && c < 90)
            {
                c += Mathf.Min(Time.deltaTime, 0.12f); var r = aim - flyer.Pos; float away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), high = strip.A.y + Mathf.Max(0, away) * glide - flyer.Pos.y; hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, strip.Yaw(0) + Mathf.Clamp(-side * 0.8f - Vector3.Dot(flyer.Drift, over) * 0.9f, -12, 12)) / 25, -1, 1);
                if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; if (!shot && landUi != null) { shot = true; yield return snap("1910-score", 1); } if (flyer.V < 0.1f) break; } else if (flyer.Pos.y - strip.A.y < 7 && away < slow * 2.6f) { flyer.Lever = 0; hand.y = 0.6f; } else { flyer.Lever = Mathf.Clamp(0.33f + (slow * 1.2f - flyer.V) * 0.05f + high * 0.01f, 0, 1); hand.y = Mathf.Clamp((-strip.Glide[0] + high * 0.35f) / 15, -0.95f, 0.4f); } yield return null;
            }
            var best = Save.landBest.Find(b => b.strip == strip.Name); Check(!flyCrashed && best != null, "scored " + (best != null ? best.score + " in the " + best.plane : "nothing") + " " + flyWhy); Check(best != null && best.score >= 60 && Save.planeRatings == 1, "rated for single engines");
            if (InPlane && !flyCrashed) { LeavePlane(); yield return Until(() => !InCabin && !InPlane, 15); } flyStick = null; if (st.Own != null) { st.Own.dents = 3; st.Own.nick = "Pogo"; st.Own.quirk = 12; st.Own.flights = 14; Repaint(st); }
            OpenPilotBook(st); yield return snap("1911-wings", 0.6f); Hud.CloseModal(); OpenLogbook(st); yield return snap("1912-logbook", 0.6f); Hud.CloseModal(); var q2 = Quaternion.Euler(0, st.Yaw, 0); You.Place(st.At + q2 * new Vector3(-6, 0, -2), st.Yaw + 70); yield return snap("1913-dents", 0.8f); Rumor(); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
