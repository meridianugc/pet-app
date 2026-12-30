using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    public static partial class ShapeShelf
    {
        /// Tests: every shape that could be in the picture right now but isn't there yet, and how many meters inside its range it already is.
        public static void Missing(List<(string name, float inside)> into)
        {
            into.Clear();
            foreach (var s in shapes)
            {
                if (s.Fixed || s.Mesh != null) continue;
                // Joined blocks stand in for their pieces until every piece is back, so those aren't missed.
                bool shown = false; for (int u = s.First; u < s.First + s.Users && !shown; u++) shown = users[u].R != null && users[u].R.enabled && !users[u].R.forceRenderingOff && users[u].R.gameObject.activeInHierarchy;
                if (!shown) continue;
                float past = Past(s); if (past < 0) into.Add((s.Name + " #" + s.First, -past));
            }
        }
        /// Tests: how fast the camera really goes, when the test's own frames take longer than the phone's.
        public static void Going(float metresASecond) => speed = metresASecond;
    }

    /// Test tour "fastdrive": I-10 from Pinecrest through Maple City to its east end, at 217 and at
    /// 332 mph (the quickest car there is), and what of the town wasn't there in time. The car is carried along the
    /// lane as far each frame as on a hot phone (24 a second), since the test machine only manages a few. Pictures on the fly lie beside the same spot after standing still.
    /// Report: fastdrive-report.txt.
    public partial class Life
    {
        IEnumerator FastDriveShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "fastdrive-report.txt"), log.ToString()); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note(type + ": " + msg + "\n" + trace); };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); Save.minute = 14 * 60; Save.day = 9; Save.wanted = 0;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds; You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Hud.CloseModal();
            Traffic.Paused = true; Dash.ShotGas = 0; Dash.ShotSteer = 0; Rig.Mode = CameraRig.View.Chase;

            // One line all the way, each road joined where the last one ends.
            var line = new List<Vector3>(); var S = new List<float> { 0 };
            foreach (var w in new[] { Town.I10E0b, Town.I10E0a, Town.I10E1, Town.I10E2, Town.I10E3 })
            {
                float from = 2; if (line.Count > 0) { var end = line[line.Count - 1]; from = w.Near(end.x, end.z); float gap = (w.At(from) - end).magnitude; if (gap > 12 || from > w.Len - 20) { Note(w.Name + " doesn't join (" + gap.ToString("0") + " m): left out"); continue; } }
                for (float s = from; s < w.Len - 2; s += 4) line.Add(w.At(s) + Way.Right(w.Dir(s)) * 1.8f);
            }
            for (int i = 1; i < line.Count; i++) S.Add(S[i - 1] + (line[i] - line[i - 1]).magnitude);
            float length = S[S.Count - 1]; int seg = 0;
            void Put(float s, float speed)
            {
                if (s < S[seg]) seg = 0; while (seg < S.Count - 2 && S[seg + 1] < s) seg++;
                var d = line[seg + 1] - line[seg]; var p = Vector3.Lerp(line[seg], line[seg + 1], (s - S[seg]) / Mathf.Max(S[seg + 1] - S[seg], 0.01f)); d.y = 0;
                MyCar.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, Quaternion.LookRotation(d)); MyCar.Fuel = 100;
                if (speed > 0) MyCar.Launch(speed); else MyCar.Stop();
            }
            Note("I-10 east, " + length.ToString("0") + " m");
            var now = new List<(string name, float inside)>();
            foreach (float speed in new[] { 97f, 148f })
            {
                Put(0, 0); Rig.Snap(); yield return new WaitForSecondsRealtime(8);
                Rig.Cam.enabled = false;        // drawing without a graphics chip would hold every frame up
                string mph = (speed * 2.237f).ToString("0");
                var gone = new Dictionary<string, (float time, float inside, Vector3 at)>(); int lateWas = ShapeShelf.TooLate, frames = 0, most = 0; float real = 0, time = 0, next = 0, looked = 0;
                var stops = new Queue<float>(new[] { 0.3f, 0.5f, 0.65f, 0.8f }.Select(f => f * length)); int stop = 0;
                for (float s = 0; s < length - 5;)
                {
                    const float dt = 1 / 24f; real += Time.unscaledDeltaTime; ShapeShelf.Going(speed);
                    s += speed * dt; time += dt; frames++; Put(s, speed); Save.wanted = 0;
                    yield return new WaitForEndOfFrame();
                    if (time >= next)
                    {
                        ShapeShelf.Missing(now); float gap = time - looked; looked = time; next = time + 0.1f; most = Mathf.Max(most, now.Count);
                        foreach (var (name, inside) in now) { gone.TryGetValue(name, out var g); gone[name] = (g.time + gap, Mathf.Max(g.inside, inside), g.time > 0 ? g.at : MyCar.transform.position); }
                    }
                    if (speed < 100 && stops.Count > 0 && s >= stops.Peek())
                    {
                        // As it looked at that moment, then the same place once everything has had time to come.
                        stops.Dequeue(); stop++; Rig.Cam.enabled = true;
                        yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(folder, "191" + stop + "a-at-" + mph + ".png")); yield return null;
                        for (float t = 0; t < 7; t += Time.unscaledDeltaTime) { Put(s, 0); yield return null; }
                        yield return snap("191" + stop + "b-standing-still", 0.2f);
                        Rig.Cam.enabled = false; yield return null; yield return null;
                    }
                }
                Note("---- " + mph + " mph: " + time.ToString("0") + " s at 24 frames a second, " + (real * 1000 / Mathf.Max(frames, 1)).ToString("0") + " ms for each here");
                Note("asked for too late: " + (ShapeShelf.TooLate - lateWas) + "; in range but missing: " + gone.Count + " shapes, most at once " + most + ", for over half a second " + gone.Values.Count(g => g.time > 0.5f) + ", over 20 m inside their range " + gone.Values.Count(g => g.inside > 20));
                foreach (var g in gone.OrderByDescending(g => g.Value.inside).Take(25)) Note("    " + g.Value.inside.ToString("0") + " m inside, missing " + g.Value.time.ToString("0.0") + " s  " + g.Key + "  car at " + g.Value.at.ToString("0"));
                Rig.Cam.enabled = true;
            }
            Note("done"); MyCar.Stop(); Traffic.Paused = false; Dash.ShotGas = -1; ExitCar();
            Application.logMessageReceived -= hook;
        }
    }
}
