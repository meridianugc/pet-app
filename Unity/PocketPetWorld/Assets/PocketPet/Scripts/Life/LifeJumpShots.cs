using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tour of jumping (pictures 1100-1119): on the run, over the airport garage's walls, off its upper floors and
    /// over low things around town, with a pretend thumb on the stick and one on the button. Writes jump-report.txt.
    public partial class Life
    {
        IEnumerator JumpShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "jump-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            Time.captureDeltaTime = 1 / 20f;      // this machine draws slowly: count in game time
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }

            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1); Save.wanted = 0; Save.minute = 11 * 60; Save.hp = 100;
            Rig.Bounds = Town.CamBounds;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);

            void Stand(Vector3 at, float yaw, float feet = 0)
            {
                You.ResetAll(); You.Place(new Vector3(at.x, 0, at.z), yaw); ParkingGarage.FootY = feet;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap();
            }
            // Thumb down first, then slid up: the stick takes the first spot as its middle.
            IEnumerator Push(bool on)
            {
                if (!on) { Hud.Stick.ShotThumb = null; yield return null; yield return null; yield break; }
                Hud.Stick.ShotThumb = thumb; yield return null; yield return null;
                Hud.Stick.ShotThumb = thumb + Vector2.up * 90 * unit; yield return null;
            }
            void Press()
            {
                var e = new PointerEventData(EventSystem.current);
                ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerUpHandler);
            }
            // The lower foot above the ground you started on.
            Transform[] feet = null;
            float Foot() { if (feet == null) feet = Array.FindAll(You.Look.GetComponentsInChildren<Transform>(), t => t.name == "Foot.L" || t.name == "Foot.R"); float y = 99; foreach (var f in feet) y = Mathf.Min(y, f.position.y); return y - 0.1f; }
            // Follows one jump to its end: how high, how far, and whether the jump was really what you saw.
            float high = 0, shown = 0; bool wentOver = false;
            IEnumerator Watch(string shot, float when)
            {
                high = shown = 0; wentOver = false; int seen = 0, all = 0; bool took = false; float ground = SandFeet.Ground(You.transform.position);
                for (float t = 0; t < 1 && !Leaping; t += Time.deltaTime) yield return null;
                while (Leaping)
                {
                    wentOver |= leapOver; all++; if (You.Look.Current == "jump") seen++;
                    yield return new WaitForEndOfFrame();
                    high = Mathf.Max(high, Foot() - ground);
                    if (shot != null && !took && leapAt > when) { took = true; float was = Time.captureDeltaTime; Time.timeScale = 0; yield return snap(shot, 0.1f); Time.timeScale = 1; Time.captureDeltaTime = was; }
                    yield return null;
                }
                shown = all > 0 ? seen / (float)all : 0;
            }

            // ----- On the run, on open sidewalk -----
            foreach (bool run in new[] { false, true })
            {
                Stand(new Vector3(-4, 0, -16.6f), 270);
                yield return Play(0.6f);
                You.Run = run; yield return Push(true); yield return Play(0.8f);
                var a = You.transform.position; Press();
                yield return Watch(run ? "1100-running-jump" : null, 0.45f);
                float far = (You.transform.position - a).magnitude;
                Check((run ? "running" : "walking") + " jump keeps moving", far > (run ? 2.5f : 0.7f), far.ToString("0.0") + " m");
                Check((run ? "running" : "walking") + " jump leaves the ground and shows", high > 0.4f && shown > 0.9f, high.ToString("0.00") + " m, " + (shown * 100).ToString("0") + "% of it");
                a = You.transform.position; yield return Play(0.4f);
                Check("runs on after landing", (You.transform.position - a).magnitude > (run ? 1.2f : 0.4f) && You.Look.Current != "jump", You.Look.Current);
                yield return Push(false); You.Run = false; yield return Play(0.4f);
            }

            // ----- The airport's west garage: out over the east wall, toward the terminal -----
            var g = ParkingGarage.ById(3);
            float edge = g.Foot.xMax;
            Stand(g.World(38.6f, 0, 17.8f), 90);
            yield return Play(1.5f);
            yield return Push(true); yield return Play(2.5f);
            Check("just walking into the wall still stops you", You.transform.position.x < edge, At(You.transform.position));
            Check("the button offers to climb over", jumpPic == "vault", jumpPic);
            yield return snap("1101-at-the-garage-wall", 0.2f);
            Press(); yield return Watch("1102-over-the-garage-wall", 0.5f);
            Check("over the wall from a standstill, stick held", wentOver && You.transform.position.x > edge, At(You.transform.position) + ", feet up to " + high.ToString("0.00"));
            Check("feet clear the wall", high > 1.1f, high.ToString("0.00"));
            yield return Play(0.6f); yield return Push(false); yield return snap("1103-outside-the-garage", 0.4f);

            Stand(g.World(36.8f, 0, 17.8f), 90); You.Run = true; yield return Play(0.5f);
            yield return Push(true); for (float t = 0; t < 4 && You.transform.position.x < edge - 2.2f; t += Time.deltaTime) yield return null;
            Press(); yield return Watch("1104-running-over-it", 0.5f);
            Check("over the wall at a run", wentOver && You.transform.position.x > edge, At(You.transform.position));
            yield return Push(false); You.Run = false; yield return Play(0.5f);

            // And back in.
            Stand(new Vector3(edge + 1.6f, 0, g.Foot.yMin + 17.8f), 270); yield return Play(0.4f);
            yield return Push(true); yield return Play(1.2f); Press(); yield return Watch(null, 0);
            Check("back in over the same wall", wentOver && g.Foot.Contains(new Vector2(You.transform.position.x, You.transform.position.z)), At(You.transform.position));
            yield return Push(false); yield return Play(0.3f);

            // A plain jump in the garage, which used to do nothing at all.
            Stand(g.World(4.6f, 4, 12), 0, 4); yield return Play(0.6f);
            yield return Push(true); yield return Play(0.4f); Press(); yield return Watch("1105-jump-upstairs", 0.45f);
            Check("jumping on an upper floor", high > 0.4f && Mathf.Abs(ParkingGarage.FootY - 4) < 0.1f, high.ToString("0.00") + " m, floor " + ParkingGarage.FootY.ToString("0.0"));
            yield return Push(false);

            // Over the railing upstairs: down to the street. One floor is free, four floors hurt.
            foreach (int level in new[] { 1, 4 })
            {
                Save.hp = 100;
                Stand(g.World(40.2f, level * 4, 17.8f), 90, level * 4); yield return Play(0.8f);
                yield return Push(true); yield return Play(0.8f); Press();
                yield return Watch("110" + (level == 1 ? 6 : 7) + "-off-level-" + (level + 1), 0.6f);
                var p = You.transform.position;
                Check("off level " + (level + 1) + ", down to the street", p.x > edge && p.y == 0 && ParkingGarage.FootY < 0.1f && Town.Walkable(p), At(p) + ", health " + Save.hp.ToString("0"));
                Check(level == 1 ? "one floor doesn't hurt" : "four floors hurt but don't kill", level == 1 ? Save.hp > 99 : Save.hp > 5 && Save.hp < 60, Save.hp.ToString("0"));
                yield return Play(0.4f); yield return Push(false);
                yield return snap("110" + (level == 1 ? 8 : 9) + "-landed", 0.3f);
            }
            Save.hp = 100;

            // Every side of every garage at street level, from inside.
            foreach (var each in ParkingGarage.All)
            {
                int over = 0, tries = 0; string missed = "";
                foreach (var (lx, lz, yaw) in new[] { (2f, 10f, 270f), (2f, 25f, 270f), (42f, 10f, 90f), (42f, 25f, 90f), (4f, 38f, 0f), (40f, 38f, 0f), (13.5f, 2f, 180f), (31.6f, 2f, 180f) })
                {
                    var from = each.World(lx, 0, lz);
                    Stand(from, yaw); yield return Play(0.1f); yield return Push(true); yield return Play(0.6f);
                    tries++; Press(); yield return Watch(null, 0);
                    var p = You.transform.position;
                    if (!each.Foot.Contains(new Vector2(p.x, p.z))) over++; else missed += "  [" + lx + ", " + lz + " facing " + yaw + "]";
                    yield return Push(false);
                }
                Note("      " + each.Name + ": out over the wall at " + over + " of " + tries + " spots" + missed);
                Check(each.Name + " lets you out over most of its walls", over >= 6, over + "/" + tries);
            }

            // ----- Low things around town: whatever stands near these places -----
            Note("Gun probe: " + GunProbe.State);
            int climbed = 0, tall = 0, stuck = 0, shots = 0;
            foreach (var spot in new[] { new Vector3(300, 0, 610), new Vector3(20, 0, -60), new Vector3(-58, 0, -70), new Vector3(300, 0, -60), new Vector3(120, 0, -20) })
            {
                var near = new List<Rect>();
                foreach (var r in Town.Solids)
                    if (Mathf.Min(r.width, r.height) < 2 && Mathf.Max(r.width, r.height) > 1.2f && (r.center - new Vector2(spot.x, spot.z)).magnitude < 160) near.Add(r);
                near.Sort((p, q) => (p.center - new Vector2(spot.x, spot.z)).sqrMagnitude.CompareTo((q.center - new Vector2(spot.x, spot.z)).sqrMagnitude));
                int done = 0;
                foreach (var r in near)
                {
                    if (done >= 7) break;
                    bool alongX = r.width > r.height;
                    var from = alongX ? new Vector3(r.center.x, 0, r.yMin - 1.3f) : new Vector3(r.xMin - 1.3f, 0, r.center.y);
                    float yaw = alongX ? 0 : 90;
                    var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    float deep = alongX ? r.height : r.width;
                    if (!Town.Walkable(from) || !Town.Walkable(from + dir * (1.3f + deep + 0.6f))) continue;
                    done++;
                    Stand(from, yaw); yield return Play(0.5f); yield return Push(true); yield return Play(1.4f);
                    bool offered = jumpPic == "vault"; float top = hurdle.Top;
                    if (offered && shots < 5) { Press(); yield return Watch("111" + shots++ + "-over-something", 0.5f); }
                    else { Press(); yield return Watch(null, 0); }
                    yield return Push(false);
                    var p = You.transform.position;
                    if (wentOver) climbed++; else tall++;
                    if (!Town.Walkable(p)) { stuck++; Note("      stuck at " + At(p)); }
                    Note("      " + r.center.x.ToString("0") + ", " + r.center.y.ToString("0") + "  " + deep.ToString("0.0") + " m deep, " + (offered ? top.ToString("0.00") + " m tall" : "no way over") + (wentOver ? ", went over" : ""));
                }
            }
            Check("never ends up inside something", stuck == 0, stuck + " times");

            // Sprinting straight at thin fences and walls, from different distances: they stop you every time.
            int ran = 0, passed = 0;
            foreach (var r in Town.Solids)
            {
                if (ran >= 24) break;
                bool alongX = r.width > r.height; float thin = alongX ? r.height : r.width;
                if (thin > 0.35f || Mathf.Max(r.width, r.height) < 3 || (r.center - new Vector2(20, -60)).magnitude > 160) continue;
                float back = 2.2f + ran % 6 * 0.05f; var dir = alongX ? Vector3.forward : Vector3.right;
                var mid = new Vector3(r.center.x, 0, r.center.y); var from = mid - dir * (thin / 2 + back);
                bool open = true; for (float d = 0; d < back - 0.1f; d += 0.1f) open &= Town.Walkable(from + dir * d);
                if (!open || !Town.Walkable(mid + dir * (thin / 2 + 0.4f))) continue;
                ran++; Stand(from, alongX ? 0 : 90); You.Run = true; yield return Play(0.3f); yield return Push(true); yield return Play(1.2f);
                float along = Vector3.Dot(You.transform.position - mid, dir);
                if (along > -thin / 2) { passed++; Note("      ran into or through " + At(mid) + ", " + thin.ToString("0.00") + " m thin, ended " + along.ToString("0.00")); }
                yield return Push(false); You.Run = false;
            }
            Check("sprinting into thin walls stops you", ran > 0 && passed == 0, passed + " of " + ran + " went through");
            Check("got over low things in town", climbed > 0, climbed + " climbed, " + tall + " too tall");
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            Time.captureDeltaTime = 0;
        }
    }
}
