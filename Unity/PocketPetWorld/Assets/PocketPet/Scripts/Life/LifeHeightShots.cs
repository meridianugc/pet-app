using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "heights" (shots 1600-1619, heights-report.txt): are you at the right height in the places
    /// Trenton found wrong in 418/420? Every tunnel on foot and on the mountain bike, riding I-10 into
    /// Pinecrest (wheels on the road, feet on the pedals). "westprone" (in the West tour) checks lying
    /// prone on Santa Monica's streets and bluff.
    public partial class Life
    {
        IEnumerator HeightShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "heights-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Note((ok ? "PASS  " : "FAIL  ") + what);
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note("ERROR " + msg.Split('\n')[0] + "  @ " + (trace ?? "").Split('\n')[0]); };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); if (InCar) { MyCar.Stop(); ExitCar(); }
            SetSpeed(1); Save.wanted = 0; Save.minute = 12 * 60; Rig.Bounds = Town.CamBounds;
            void Cam(Vector3 eye, Vector3 target, float fov)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }

            // 1. Every tunnel, sampled along its road: the ground under your feet must be the road, coming from the road.
            int n = 0;
            foreach (var c in Mtn.Cuts)
            {
                if (c.RoofB <= c.RoofA) continue;
                int bad = 0, all = 0; float worst = 0; Vector3 worstAt = default;
                for (int i = 0; i < c.P.Length; i++)
                {
                    if (!c.Roofed(c.S[i])) continue;
                    var p = c.P[i]; all++;
                    SandFeet.Feet = p.y;
                    float g = SandFeet.Ground(new Vector3(p.x, 0, p.z)), off = Mathf.Abs(g - p.y);
                    if (off > 0.5f) bad++;
                    if (off > worst) { worst = off; worstAt = p; }
                }
                SandFeet.Feet = 0;
                Check(c.Name + " tunnel on foot: " + all + " spots, " + bad + " more than 0.5 m off the road, worst " + worst.ToString("0.00") + " m at " + worstAt.ToString("0"), bad == 0);
                n++;
            }
            Note(n + " tunnels");

            // 3. Riding I-10 west into Pinecrest, where the road runs a little above the dug-out hill.
            {
                var at = new Vector3(-1150, 0, Town.I10WEndZ - 3);
                You.ResetAll(); You.Place(at, 270); yield return null;
                CallBike(); yield return null;
                if (myBike != null && You.Bike == myBike)
                {
                    myBike.Held = true;
                    float worst = 0;
                    for (int i = 0; i < 12; i++)
                    {
                        for (int k = 0; k < 8; k++) myBike.Ride(Vector3.left, false, 1 / 30f);
                        yield return null;
                        var bp = myBike.transform.position; float road = Town.GroundY(bp.x, bp.z, bp.y);
                        worst = Mathf.Max(worst, Mathf.Abs(bp.y - road));
                    }
                    var bt = myBike.transform;
                    Check("I-10 into Pinecrest by bike: worst height off the road " + worst.ToString("0.00") + " m, hands off their mark by " + myBike.Off.x.ToString("0.000") + "/" + myBike.Off.y.ToString("0.000"), worst < 0.15f);
                    Cam(bt.position + bt.right * 2.8f + bt.forward * 0.6f + Vector3.up * 1.0f, bt.position + Vector3.up * 0.6f, 42);
                    yield return snap("1615-bike-on-i10-side", 0.5f);
                    Cam(bt.position - bt.forward * 3.5f + Vector3.up * 1.6f, bt.position + Vector3.up * 0.8f, 50);
                    yield return snap("1616-bike-on-i10-back", 0.5f);
                    if (You.Bike != null) You.Bike.Dismount();
                }
                else Check("I-10 into Pinecrest by bike: no bike", false);
            }
            // 2. The mountain bike through each tunnel, mouth to mouth, frame by frame.
            foreach (var c in Mtn.Cuts)
            {
                if (c.RoofB <= c.RoofA || c.Name == "West tunnel") continue;     // that one hands you over to the West 60 m in (the west tours ride it)
                int a = 0; while (a < c.P.Length - 1 && c.S[a] < c.RoofA - 25) a++;
                int b = a; while (b < c.P.Length - 1 && c.S[b] < c.RoofB + 25) b++;
                var start = c.P[a]; var dir = c.P[Mathf.Min(a + 3, c.P.Length - 1)] - start; dir.y = 0; dir.Normalize();
                You.ResetAll(); SandFeet.Feet = start.y; You.Place(new Vector3(start.x, 0, start.z), Quaternion.LookRotation(dir).eulerAngles.y);
                yield return null;
                CallBike(); yield return null;
                if (myBike == null || You.Bike != myBike) { Check(c.Name + " by bike: no bike", false); continue; }
                myBike.Held = true;
                float worst = 0, took = 0; Vector3 worstAt = default; bool shot = false; int gone = a;
                while (took < 240)
                {
                    var me = You.transform.position;
                    // Steer along the road's middle line.
                    while (gone < c.P.Length - 1 && ((c.P[gone] - me).sqrMagnitude < 64 || Vector3.Dot(c.P[gone] - me, c.P[Mathf.Min(gone + 1, c.P.Length - 1)] - c.P[gone]) < 0)) gone++;
                    if (gone >= b) break;
                    var aim = c.P[gone] - me; aim.y = 0;
                    // The test machine draws about one frame a second: ride half a second of steps per frame.
                    for (int k = 0; k < 15; k++) { myBike.Ride(aim.normalized, true, 1 / 30f); took += 1 / 30f; }
                    yield return null;
                    var bp = myBike.transform.position;
                    if (Mtn.InBore(bp.x, bp.z, out float road, out _))
                    {
                        float off = Mathf.Abs(bp.y - road);
                        if (off > worst) { worst = off; worstAt = bp; }
                        if (!shot && Vector3.Distance(bp, start) > 120)
                        {
                            shot = true; var t = myBike.transform;
                            Cam(t.position - t.forward * 4.5f + t.right * 1.2f + Vector3.up * 1.7f, t.position + Vector3.up * 0.8f, 50);
                            yield return snap((1600 + n++) + "-bike-in-" + c.Name.Replace(' ', '-').ToLower(), 0.5f);
                        }
                    }
                }
                var end = You.transform.position;
                Check(c.Name + " by bike: rode " + (end - start).magnitude.ToString("0") + " m in " + took.ToString("0") + " s, worst height off the road " + worst.ToString("0.00") + " m at " + worstAt.ToString("0") + ", came out at height " + myBike.transform.position.y.ToString("0.0"), worst < 0.5f && gone >= b);
                if (You.Bike != null) You.Bike.Dismount();
                SandFeet.Feet = 0;
            }

            Note("done");
            Application.logMessageReceived -= hook;
        }
    }
}
