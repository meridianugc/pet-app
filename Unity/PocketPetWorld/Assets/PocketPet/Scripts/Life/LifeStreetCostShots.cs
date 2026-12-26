using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "streetcost": stands on busy corners at 8 AM and says what a frame costs there and how many people
    /// are about. Uses nothing new, so it runs the same on older builds (tours-before.txt). Report: streetcost-report.txt.
    public partial class Life
    {
        IEnumerator StreetCostShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "streetcost-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; while (!Careers.IsWorkday(Save.day)) Save.day++; Save.wanted = 0; Weather.Force = 0;
            int n = 0;
            foreach (var (name, at, yaw) in new[] { ("Main Street", new Vector3(-22, 0, -57), 90f), ("Maple Lane", new Vector3(-20, 0, -7.6f), 90f), ("Maple City", new Vector3(430, 0, -254), 90f), ("Silver Bay", new Vector3(1100, 0, -80), 90f), ("Palm Shores", new Vector3(200, 0, -470), 90f), ("Pinecrest", new Vector3(-1200, 0, 306), 270f), ("Main Street again", new Vector3(-22, 0, -57), 90f) })
            {
                Save.minute = 8 * 60; You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap();
                float end = Time.unscaledTime + 40; while (Time.unscaledTime < end) { Save.minute = 8 * 60; yield return null; }
                IEnumerator Time_(bool drawing, List<double> ms)
                {
                    Rig.Cam.enabled = drawing; for (int i = 0; i < 10; i++) yield return null;
                    var clock = Stopwatch.StartNew(); double last = 0; for (int i = 0; i < (drawing ? 60 : 400); i++) { yield return null; double now = clock.Elapsed.TotalMilliseconds; ms.Add(now - last); last = now; }
                    Rig.Cam.enabled = true;
                }
                var work = new List<double>(); var all = new List<double>(); yield return Time_(false, work); yield return Time_(true, all); work.Sort(); all.Sort();
                var people = Avatar.Live.Where(a => a != null && a.isActiveAndEnabled).ToList(); var cam = Rig.Cam.transform.position;
                Note($"{name,-20} everything but drawing {work[work.Count / 2],6:0.00} ms (slow ones {work[(int)(work.Count * 0.98f)],6:0.00}), with drawing {all[all.Count / 2],7:0.0} ms, people {people.Count,3}, within 60 m {people.Count(a => (a.transform.position - cam).magnitude < 60),3}, held {HeldMB()} MB");
                yield return snap("170" + n++ + "-" + name.ToLowerInvariant().Replace(' ', '-'), 0.2f);
            }
            Note("DONE");
        }
    }
}
