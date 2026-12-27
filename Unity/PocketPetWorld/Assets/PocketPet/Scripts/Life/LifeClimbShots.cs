using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tours of getting over things and up things, the way it's played on a phone: "climb" (fences, cars, props) and
    /// "climbup" (ladders and roofs) in third person, "eyesclimb" and "eyesclimbup" the same in first person (pictures 1120-1159). Every fence and wall near ten places, with the height check
    /// working and with it switched off, the garden fence at home, parked cars, props that don't stop you, the ladders
    /// behind Main Street, fire escapes to the roof, from roof to roof and back down. Writes climb-report.txt.
    public partial class Life
    {
        IEnumerator ClimbShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "climb-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            var errors = new List<string>();
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception && errors.Count < 10) { errors.Add(msg); Note("ERROR " + msg + "\n" + stack); } };
            Time.captureDeltaTime = 1 / 20f;
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; yield return Play(seconds); Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { float was = Time.captureDeltaTime; Rig.Cam.enabled = true; yield return null; Time.timeScale = 0; yield return snap(name, 0.1f); Time.timeScale = 1; Time.captureDeltaTime = was; }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            IEnumerator Push(Vector2 way) { Hud.Stick.ShotThumb = thumb; yield return null; yield return null; Hud.Stick.ShotThumb = thumb + way * 90 * unit; yield return null; }
            IEnumerator Free() { Hud.Stick.ShotThumb = null; yield return null; yield return null; }
            void Press() { var e = new PointerEventData(EventSystem.current); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerUpHandler); }
            void Stand(Vector3 at, float yaw, float pitch = 4)
            {
                if (OnLadder) DropLadder();
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); Rooftops.On = null; You.Place(new Vector3(at.x, 0, at.z), yaw); ParkingGarage.FootY = 0;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); Save.hp = 100; Save.wanted = 0; gunOut = false;
            }
            bool over_ = false; float high = 0, top_ = 0;
            IEnumerator Watch(string shot = null, float when = 0.4f)
            {
                over_ = false; high = top_ = 0; bool took = false; float from = You.transform.position.y;
                for (float t = 0; t < 1 && !Leaping; t += Time.deltaTime) yield return null;
                while (Leaping)
                {
                    if (leapOver) { over_ = true; top_ = over.Top; }
                    high = Mathf.Max(high, LeapUp());
                    if (shot != null && !took && leapAt > when && leapOver) { took = true; yield return Still(shot); Rig.Cam.enabled = false; }
                    yield return null;
                }
            }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds;
            bool eyes = OnlyShots.StartsWith("eyes"), ladders = OnlyShots.EndsWith("up"); int pic = (eyes ? 1140 : 1120) + (ladders ? 10 : 0); string Pic(string name) => (pic++) + "-" + name;
            Stand(new Vector3(-4, 0, -16.6f), 270); yield return Play(1.5f);
            Note("Height check: " + GunProbe.State + ", first person " + Rig.Eyes);
            Check("the right view", Rig.Eyes == eyes);

            if (!ladders)
            {
            // ----- Fences, walls and hedges, everywhere -----
            foreach (bool off in new[] { false, true })
            {
                GunProbe.Off = off; tops.Clear(); asking.Clear();
                int tried = 0, went = 0, stuck = 0, shots = 0; string missed = "";
                foreach (var spot in new[] { new Vector3(20, 0, -40), new Vector3(120, 0, -20), new Vector3(120, 0, -180), new Vector3(240, 0, -160), new Vector3(300, 0, -60), new Vector3(520, 0, -60), new Vector3(300, 0, 610), new Vector3(700, 0, -500), new Vector3(1200, 0, -60), new Vector3(-58, 0, -70) })
                {
                    var near = new List<Rect>();
                    foreach (var r in Town.Solids) if (Mathf.Min(r.width, r.height) < 1.2f && Mathf.Max(r.width, r.height) > 1.5f && (r.center - new Vector2(spot.x, spot.z)).magnitude < 220) near.Add(r);
                    near.Sort((p, q) => (p.center - new Vector2(spot.x, spot.z)).sqrMagnitude.CompareTo((q.center - new Vector2(spot.x, spot.z)).sqrMagnitude));
                    int done = 0; var used = new List<Vector2>();
                    foreach (var r in near)
                    {
                        if (done >= (off ? 3 : 5)) break;
                        if (used.Exists(u => (u - r.center).magnitude < 12)) continue;
                        if (Array.Exists(Town.Roofs.ToArray(), b => b.Item2 > LeapHigh && b.Item1.Contains(r.center))) continue;     // a shop's front, not a fence
                        bool alongX = r.width > r.height; float deep = alongX ? r.height : r.width, yaw = alongX ? 0 : 90; var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                        var mid = new Vector3(r.center.x, 0, r.center.y); var from = mid - dir * (deep / 2 + 1.5f);
                        if (!Town.Walkable(from) || !Town.Walkable(from + dir * 1.2f) || !Town.Walkable(mid + dir * (deep / 2 + 0.5f)) || !Town.Walkable(mid + dir * (deep / 2 + 0.9f)) || ParkingGarage.At(from) != null || Basement.Over(from.x, from.z) != null) continue;
                        used.Add(r.center); done++; tried++;
                        Stand(from, yaw); yield return Fast(0.4f); yield return Push(Vector2.up); yield return Fast(1.3f);
                        string said = JumpOffer.word; Rig.Cam.enabled = false; Press(); yield return Watch(shots < 4 && !off ? Pic("over-a-fence") : null, 0.38f); if (over_) shots++;
                        yield return Free(); Rig.Cam.enabled = true;
                        var p = You.transform.position; bool past = Vector3.Dot(p - mid, dir) > 0;
                        if (past) went++; else missed += "\n      not over " + At(mid) + ", " + deep.ToString("0.0") + " m deep, " + (tops.Count > 0 ? "looked at" : "not looked at") + ", said " + said;
                        if (past) Note("      " + At(mid) + "  " + top_.ToString("0.0") + " m tall, " + deep.ToString("0.0") + " m deep");
                        if (!Town.Walkable(p)) { stuck++; Note("      stuck at " + At(p)); }
                    }
                }
                Note("      missed:" + missed);
                Check((off ? "height check off: " : "") + "over nearly every fence and wall", tried > 12 && went >= tried * 0.85f, went + " of " + tried);
                Check((off ? "height check off: " : "") + "never stuck inside one", stuck == 0, stuck.ToString());
                GunProbe.Off = false;
            }

            // ----- Buildings stay buildings -----
            {
                int through = 0, faced = 0;
                foreach (var (foot, top) in Town.Roofs)
                {
                    if (faced >= 12) break;
                    if (top < 5 || foot.width < 8) continue;
                    var from = new Vector3(foot.center.x + 1.3f, 0, foot.yMin - 1.4f); if (!Town.Walkable(from) || Town.Walkable(from + Vector3.forward * 2.2f) || Rooftops.Climbs.Exists(c => (c.A - from).magnitude < 4)) continue;
                    faced++; Stand(from, 0); yield return Fast(0.2f); yield return Push(Vector2.up); yield return Fast(1f); Press(); yield return Watch(); yield return Free();
                    if (over_ && You.transform.position.z > foot.yMin + 0.3f) { through++; Note("      went through " + foot); }
                }
                Check("nobody climbs through a building", through == 0 && faced > 5, through + " of " + faced);
            }

            // ----- The garden fence at home, both ways -----
            foreach (float x in new[] { 4.5f, 10.5f })
            {
                Stand(new Vector3(x, 0, 16.2f), 0); yield return Fast(0.4f); yield return Push(Vector2.up); yield return Fast(1f); Press(); yield return Watch(x < 5 ? Pic("over-the-garden-fence") : null, 0.4f); yield return Free();
                Check("over your own back fence", over_ && You.transform.position.z > 18, At(You.transform.position));
                Rig.Yaw = 180; yield return Fast(0.2f); yield return Push(Vector2.up); yield return Fast(1f); Press(); yield return Watch(); yield return Free();
                Check("and back into the garden", You.transform.position.z < 17.9f, At(You.transform.position));
            }

            // ----- A parked car, from the side and over the hood -----
            {
                var street = new Vector3(-20, 0, -16.6f); Car c = null; var spec = MyCar;
                if (spec != null)
                {
                    c = spec; var wasAt = c.transform.position; var wasTurn = c.transform.rotation;
                    foreach (float turn in new[] { 0f, 90f })
                    {
                        c.transform.SetPositionAndRotation(street, Quaternion.Euler(0, turn, 0)); yield return null;
                        Stand(street + new Vector3(turn == 0 ? -2.6f : -4.2f, 0, 0), 90); yield return Fast(0.4f); yield return Push(Vector2.up); yield return Fast(0.3f);
                        Press(); yield return Watch(Pic(turn == 0 ? "over-a-car" : "over-it-lengthwise"), 0.5f); yield return Free();
                        Check(turn == 0 ? "over a parked car" : "over a car from end to end", over_ && You.transform.position.x > street.x + (turn == 0 ? 0.9f : 2), At(You.transform.position) + ", " + top_.ToString("0.0") + " m tall");
                    }
                    c.transform.SetPositionAndRotation(wasAt, wasTurn);
                }
            }

            // ----- Something you can walk through: a bench put in the way -----
            {
                var at = new Vector3(-14, 0, -16.6f); var bench = Shapes.Box(null, at + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 1.8f), Shapes.Mat(Shapes.Hex("#7A5236"), 0.3f), "Test bench");
                Stand(at + Vector3.left * 4, 90); You.Run = true; yield return Fast(0.4f); yield return Push(Vector2.up);
                for (float t = 0; t < 3 && You.transform.position.x < at.x - 2.1f; t += Time.deltaTime) yield return null;
                Press(); yield return Watch(Pic("over-a-bench"), 0.45f); yield return Free(); You.Run = false;
                Check("jumping clears a bench that doesn't stop you", over_ && high > 0.85f && You.transform.position.x > at.x, "feet up to " + high.ToString("0.0") + ", " + At(You.transform.position));
                Destroy(bench);
            }

            }
            if (ladders)
            {
            // ----- The ladder behind a Main Street shop -----
            Note("      " + Rooftops.Climbs.Count + " ladders and stairs, " + Rooftops.Decks.Count + " roofs and landings");
            IEnumerator Up(Rooftops.Climb c, bool walk, string shot)
            {
                // Pressed, or just walked into.
                Rig.Cam.enabled = false;
                if (walk) { yield return Push(Vector2.up); for (float t = 0; t < 3 && !OnLadder; t += Time.deltaTime) yield return null; }
                else { yield return Fast(0.3f); Check("the button says Climb", JumpOffer.word == "Climb", JumpOffer.word); Press(); for (float t = 0; t < 1 && !OnLadder; t += Time.deltaTime) yield return null; }
                bool took = false; Rig.Cam.enabled = false;
                for (float t = 0; t < 60 && OnLadder; t += Time.deltaTime) { if (shot != null && !took && ladderAt > c.Long * 0.45f) { took = true; yield return Still(shot); Rig.Cam.enabled = false; } yield return null; }
                Rig.Cam.enabled = true; yield return Free();
            }
            var backs = Rooftops.Climbs.FindAll(c => c.Low == null && c.A.x > -45 && c.A.x < 110 && c.A.z < -40 && c.A.z > -82);
            int reached = 0, open = 0;
            foreach (var c in backs)
            {
                if (!Town.Walkable(c.Foot)) { Note("      no room at the foot of the ladder at " + At(c.A)); continue; }
                open++; bool first = open == 1, walk = open % 2 == 0;
                Stand(c.Foot, c.Yaw); yield return Fast(0.2f); yield return Up(c, walk, first ? Pic("up-the-shop-ladder") : null);
                bool on = Rooftops.On == c.High && Mathf.Abs(You.transform.position.y - c.High.Y) < 0.05f; if (on) reached++; else Note("      didn't get up at " + At(c.A) + (walk ? " walking" : " pressing") + ", now " + At(You.transform.position));
                if (first && on)
                {
                    yield return Still(Pic("on-the-shop-roof"));
                    var a = You.transform.position; yield return Push(Vector2.up); yield return Play(1.2f); yield return Free();
                    Check("you can walk about up there", (You.transform.position - a).magnitude > 1 && Rooftops.On == c.High, At(You.transform.position));
                    // Back down the same ladder.
                    You.transform.position = c.Land; upLast = c.Land; Rig.Yaw = c.Yaw + 180; Rig.ShoulderPitch = 35; yield return Play(0.4f);
                    Check("the button says Climb down", JumpOffer.word == "Climb down", JumpOffer.word); Press(); yield return Play(0.3f);
                    for (float t = 0; t < 30 && OnLadder; t += Time.deltaTime) yield return null;
                    Check("down the ladder again", Rooftops.On == null && You.transform.position.y == 0 && Town.Walkable(You.transform.position), At(You.transform.position));
                }
            }
            Check("every ladder behind Main Street goes up", reached == open && open > 8, reached + " of " + open + ", " + backs.Count + " in all");

            // From one roof to the next, and off the edge into the street.
            {
                int hops = 0, tries = 0;
                foreach (var c in backs)
                {
                    if (tries >= 6) break;
                    var d = c.High; tries++; float yaw = 90; var from = new Vector3(d.Area.xMax - 0.4f, d.Y, d.Area.yMin + 1);
                    if (!d.Open(from)) continue;
                    Stand(from, yaw); Rooftops.On = d; You.transform.position = upLast = from; yield return Fast(0.3f); yield return Push(Vector2.up); yield return Play(0.4f); Press(); yield return Watch(tries == 1 ? Pic("roof-to-roof") : null, 0.5f); yield return Free();
                    bool ok = Rooftops.On != null && Rooftops.On != d || Rooftops.On == null && You.transform.position.y == 0 && Town.Walkable(You.transform.position); if (ok) hops++;
                    Note("      from " + At(from) + " to " + At(You.transform.position) + (Rooftops.On != null ? ", a roof" : ", the street") + (ok ? "" : "  <-- stuck"));
                }
                Check("over the edge of a roof", hops >= tries - 1, hops + " of " + tries);
            }

            // ----- Fire escapes: ladder, landings, stairs, roof -----
            {
                int whole = 0, asked = 0; string where = "";
                var feet = Rooftops.Climbs.FindAll(c => c.Low == null && c.High != null && Rooftops.Climbs.Exists(n => n.Low == c.High && n.Stairs)); int shut = feet.FindAll(c => !Town.Walkable(c.Foot)).Count;
                Check("you can get to the foot of the fire escapes", shut <= feet.Count / 20, shut + " of " + feet.Count + " blocked");
                foreach (var c in Rooftops.Climbs)
                {
                    if (asked >= 4) break;
                    if (c.Low != null || c.High == null || !Rooftops.Climbs.Exists(n => n.Low == c.High && n.Stairs) || !Town.Walkable(c.Foot)) continue;
                    asked++; bool shots = asked == 1; Stand(c.Foot, c.Yaw); yield return Fast(1.5f);
                    if (shots) yield return Still(Pic("a-fire-escape"));
                    var now = c; int flights = 0; bool ok = true;
                    while (now != null && flights < 12)
                    {
                        if (flights > 0) { You.transform.position = upLast = new Vector3(now.Foot.x, now.Low.Y, now.Foot.z); Rig.ShoulderPitch = 4; Rig.Yaw = now.Yaw; yield return Fast(0.3f); }
                        yield return Up(now, false, shots && flights < 2 ? Pic(flights == 0 ? "up-the-fire-escape" : "fire-escape-stairs") : null);
                        if (Rooftops.On != now.High) { ok = false; where += "\n      flight " + flights + " at " + At(now.A) + ", now " + At(You.transform.position); break; }
                        flights++; now = Rooftops.Climbs.Find(n => n.Low == Rooftops.On);
                    }
                    if (ok) whole++;
                    Note("      " + At(c.A) + ": " + flights + " flights, now at " + At(You.transform.position));
                    if (shots) yield return Still(Pic("top-of-the-fire-escape"));
                    if (asked == 2 && ok)
                    {
                        // Off the top landing or roof, straight down.
                        var d = Rooftops.On; float drop = d.Y; yield return Push(Vector2.up); yield return Play(0.6f); Press(); yield return Watch(); yield return Free();
                        Note("      jumped from " + drop.ToString("0") + " m, now " + At(You.transform.position) + ", health " + Save.hp.ToString("0"));
                    }
                }
                Check("up fire escapes, all the way", whole == asked && asked > 0, whole + " of " + asked + where);
            }

            // Letting go halfway up.
            if (backs.Count > 0)
            {
                var c = backs.Find(b => Town.Walkable(b.Foot)) ?? backs[0]; Stand(c.Foot, c.Yaw); yield return Fast(0.3f); Press(); for (float t = 0; t < 2 && !OnLadder; t += Time.deltaTime) yield return null; for (float t = 0; t < 5 && ladderAt < 3; t += Time.deltaTime) yield return null;
                Press(); yield return Watch(); yield return Play(0.3f);
                Check("jump lets go of a ladder", !OnLadder && You.transform.position.y == 0 && Town.Walkable(You.transform.position), At(You.transform.position));
            }
            }
            Stand(new Vector3(-4, 0, -16.6f), 270); yield return Push(Vector2.up); var w0 = You.transform.position; yield return Play(1); yield return Free();
            Check("walking is normal afterwards", (You.transform.position - w0).magnitude > 1 && You.transform.position.y == 0, At(You.transform.position));
            Check("no errors", errors.Count == 0, string.Join(" | ", errors));
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            Time.captureDeltaTime = 0;
        }
    }
}
