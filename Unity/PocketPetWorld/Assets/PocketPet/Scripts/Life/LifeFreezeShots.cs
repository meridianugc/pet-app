using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour of the map freeze and the run lock (shots 960-966), with pretend thumbs. Writes freeze-report.txt.
    public partial class Life
    {
        IEnumerator FreezeShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            int bad = 0;
            void Check(string what, bool ok, string more) { if (!ok) bad++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); File.WriteAllText(Path.Combine(folder, "freeze-report.txt"), log.ToString()); }
            Vector2 On(string pedal) { var r = (RectTransform)Dash.transform.Find(pedal); return RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)); }
            // By game clock, because the test machine draws slowly.
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }

            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.minute = 10 * 60;
            EnterCar();
            yield return Play(1);

            // Gas on, then the map comes up with the thumb still down.
            Dash.ShotPress = On("Gas");
            yield return Play(1.5f);
            Check("gas works before the map", Dash.Gas > 0.9f && MyCar.Speed > 2, "gas " + Dash.Gas + ", speed " + MyCar.Speed);
            OpenMap();
            yield return null; yield return null;
            var at = MyCar.transform.position; float speed = MyCar.Speed, minute = Save.minute;
            yield return snap("960-map-while-driving", 3f);
            Check("car is frozen under the map", (MyCar.transform.position - at).magnitude < 0.001f && Mathf.Abs(MyCar.Speed - speed) < 0.001f, "moved " + (MyCar.transform.position - at).magnitude + " m");
            Check("clock is frozen", Mathf.Abs(Save.minute - minute) < 0.0001f, minute + " to " + Save.minute);
            Check("gas under the map does nothing", Dash.Gas == 0 && Dash.Brake == 0, "gas " + Dash.Gas);
            Dash.ShotPress = On("Brake"); yield return null; yield return null;
            Check("brake under the map does nothing", Dash.Brake == 0, "brake " + Dash.Brake);
            Dash.ShotPress = On("Drift"); yield return null; yield return null;
            Check("drift under the map does nothing", !Dash.Drift, "drift " + Dash.Drift);
            Dash.ShotPress = null;
            Dash.Wheel.ShotThumb = new Vector2(Screen.width * 0.16f, Screen.height * 0.2f); yield return null; yield return null;
            Check("steering under the map does nothing", Dash.Steer == 0 && Dash.Wheel.Finger == -99, "steer " + Dash.Steer);
            Dash.Wheel.ShotThumb = null;
            Check("sound is off under the map", AudioListener.volume == 0, "volume " + AudioListener.volume);
            Hud.CloseModal();
            yield return null; yield return null; yield return null;
            Check("closing the map starts the game again", !Frozen && Time.timeScale == 1 && AudioListener.volume == 1, "time scale " + Time.timeScale);
            at = MyCar.transform.position;
            yield return Play(0.6f);
            Check("the car rolls on from where it was", (MyCar.transform.position - at).magnitude > 0.3f, "moved " + (MyCar.transform.position - at).magnitude + " m");
            Dash.ShotPress = On("Brake");
            yield return Play(0.2f); while (MyCar.Speed > 0.4f) yield return null;
            Dash.ShotPress = null;
            Check("brake works again", MyCar.Speed <= 0.4f, "speed " + MyCar.Speed);
            yield return Play(0.6f);
            ExitCar();
            Check("got out", !InCar, "");

            // On foot, on open sidewalk.
            You.ResetAll();
            You.Place(new Vector3(-4, 0, -16.6f), 270);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 270; Rig.Snap();
            yield return Play(0.5f);
            var stick = Hud.Stick;
            float unit = Hud.Canvas.scaleFactor;
            var thumb = new Vector2(150 * unit, 150 * unit);
            stick.ShotThumb = thumb; yield return null;
            for (int i = 1; i <= 8; i++) { stick.ShotThumb = thumb + Vector2.up * (12 * i * unit); yield return null; }
            yield return snap("961-push-up-shows-padlock", 0.8f);
            stick.ShotThumb = null; yield return null; yield return null;
            Check("a normal push up does not lock", !stick.Locked && stick.Value == Vector2.zero, "value " + stick.Value);

            IEnumerator SlideUp()
            {
                stick.ShotThumb = thumb; yield return null;
                for (int i = 1; i <= 8; i++) { stick.ShotThumb = thumb + Vector2.up * (20 * i * unit); yield return null; }
                yield return new WaitForSecondsRealtime(1f);
                yield return null;
            }
            yield return SlideUp();
            yield return snap("962-held-on-padlock", 0.3f);
            stick.ShotThumb = null;
            yield return null; yield return null;
            Check("slide up and hold locks the run", stick.Locked && You.Run, "locked " + stick.Locked + ", run " + You.Run);
            at = You.transform.position;
            yield return Play(1.5f);
            float ran = (You.transform.position - at).magnitude;
            Check("keeps running with no thumb down", ran > 4, ran.ToString("0.0") + " m in 1.5 s");
            yield return snap("963-running-hands-free", 0.2f);
            // The map freezes a locked run too, and it carries on after.
            OpenMap(); yield return null; yield return null;
            at = You.transform.position;
            yield return snap("964-map-on-foot", 2f);
            Check("frozen on foot", (You.transform.position - at).magnitude < 0.001f, "moved " + (You.transform.position - at).magnitude);
            Hud.CloseModal(); yield return null; yield return null;
            yield return Play(0.5f);
            Check("still locked after the map", stick.Locked && (You.transform.position - at).magnitude > 0.5f, "moved " + (You.transform.position - at).magnitude);
            stick.ShotThumb = thumb; yield return null; yield return null;
            stick.ShotThumb = null; yield return null; yield return null;
            Check("touching the stick stops it", !stick.Locked && !You.Run && stick.Value == Vector2.zero, "locked " + stick.Locked + ", run " + You.Run);
            yield return SlideUp(); stick.ShotThumb = null; yield return null; yield return null;
            bool was = stick.Locked;
            EnterCar(); yield return null; yield return null;
            Check("getting in the car ends it", was && !stick.Locked && !You.Run, "was " + was + ", now " + stick.Locked);
            // Each part of the picture that the phone measures under the map, switched off for a look.
            ExitCar(); yield return Play(0.5f);
            for (int i = -1; i < Lighting.Trials.Length; i++) { Lighting.Trial(i); yield return snap((970 + i).ToString() + "-" + (i < 0 ? "normal" : Lighting.Trials[i].Replace(" ", "-").Replace("%", "")), 0.3f); }
            Lighting.Trial(-1);
            log.AppendLine(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            File.WriteAllText(Path.Combine(folder, "freeze-report.txt"), log.ToString());
        }
    }
}
