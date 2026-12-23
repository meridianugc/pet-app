using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tour "snow": rides every run top to bottom on the board by pressing the real on-screen
    /// arrows, and writes the ride times to snow-report.txt (shots 640-649).
    public partial class Life
    {
        IEnumerator SnowShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "snow-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = 20000; Save.boardOn = true; Save.skiGearDay = Save.day; Save.skiDay = Save.day;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            shotHands = true;

            // A pretend thumb, sent through the same touch system a real one uses.
            PointerEventData thumb = null; int held = 0;
            bool Press(int side)
            {
                if (side == held) return true;
                if (thumb != null) { ExecuteEvents.Execute(steerPad.gameObject, thumb, ExecuteEvents.pointerUpHandler); thumb = null; }
                held = side;
                if (side == 0) return true;
                var disc = side < 0 ? steerPad.Left : steerPad.Right;
                var at = RectTransformUtility.WorldToScreenPoint(null, disc.transform.position);
                thumb = new PointerEventData(EventSystem.current) { position = at, pointerId = side < 0 ? 1 : 2 };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(thumb, hits);
                if (hits.Count == 0) { Note("NOTHING UNDER THE ARROW at " + at); thumb = null; return false; }
                var got = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, thumb, ExecuteEvents.pointerDownHandler);
                if (got != steerPad.gameObject) { Note("SOMETHING ELSE IS OVER THE ARROW: " + hits[0].gameObject.name); thumb = null; return false; }
                return true;
            }

            // Steady game time, and no 3D drawing except for the pictures, so slow machines ride properly.
            Time.captureDeltaTime = 1 / 30f;
            for (int ri = 0; ri < Mtn.Runs.Count; ri++)
                foreach (int style in new[] { 0, 1 })      // 0: aim for the gates, 1: never touch the arrows
                {
                    Rig.Cam.enabled = false;
                    var ride = StartCoroutine(SkiDown(ri));
                    yield return null;
                    var k = ski;
                    held = 0; thumb = null;
                    float slow = 99, fast = 0, powder = 0; int frames = 0, crashes = 0; bool was = false, shotTaken = style == 1;
                    if (style == 0 && ri == 0)
                    {
                        // Do the arrows really move the board, each way?
                        float a = k.lat; Press(-1); for (int i = 0; i < 30; i++) yield return null;
                        float b = k.lat; Press(1); for (int i = 0; i < 60; i++) yield return null;
                        Note("left arrow for 1 s: " + (b - a).ToString("0.0") + " m, right arrow for 2 s: " + (k.lat - b).ToString("0.0") + " m");
                    }
                    while (ski == k && !k.done && frames++ < 4000)
                    {
                        if (style == 0) { float w = AutoSteer(k); Press(w > 0.35f ? 1 : w < -0.35f ? -1 : 0); }
                        if (k.time > 3) { slow = Mathf.Min(slow, k.v); fast = Mathf.Max(fast, k.v); }
                        if (Mathf.Abs(k.lat) > k.run.Half - 1.2f) powder += 1 / 30f;
                        if (k.crashed && !was) crashes++;
                        was = k.crashed;
                        if (!shotTaken && k.s > k.run.Total * 0.3f && held != 0 && !k.paused && k.airT <= 0)
                        {
                            shotTaken = true;
                            k.paused = true; Rig.Cam.enabled = true;
                            yield return snap("64" + ri + "-board-" + k.run.Name.Replace(" ", "-").ToLower(), 0.3f);
                            k.paused = false; Rig.Cam.enabled = false;
                        }
                        yield return null;
                    }
                    Note(k.run.Name + (style == 0 ? " (arrows)" : " (hands off)") + ": " + k.time.ToString("0.0") + " s, " + k.run.Total.ToString("0") + " m, speed " + slow.ToString("0.0") + "-" + fast.ToString("0.0")
                        + ", gates " + k.gatesHit + "/" + k.gatesTotal + ", tricks " + k.tricks + ", crashes " + crashes + ", powder " + powder.ToString("0.0") + " s");
                    for (int i = 0; i < 90 && ski != null; i++) yield return null;
                    Note("  ended at " + You.transform.position + ", busy " + palmBusy);
                }
            Time.captureDeltaTime = 0;
            Rig.Cam.enabled = true;
            shotHands = false;
            // The hill from across the valley, to see the new Widowmaker line.
            pineViewLock = true;
            Rig.Cam.farClipPlane = 1600; RenderSettings.fogStartDistance = 500; RenderSettings.fogEndDistance = 1500;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = new Vector3(-1585, 40, 335); Rig.Yaw = 270; Rig.Pitch = 34; Rig.Distance = 230; Rig.Snap();
            yield return snap("645-ski-hill", 4f);
            pineViewLock = false;
        }
    }
}
