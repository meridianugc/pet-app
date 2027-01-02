using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "suitjets" (pictures 4200-4239): every suit from the front and the back, and how the Saltfire holds itself
    /// on its jets: hovering, braking, flat out, turning, falling and coming down. Report: suitjets-report.txt.
    public partial class Life
    {
        IEnumerator SuitJetShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 4200; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "suitjets-report.txt"), log.ToString()); } void Check(string what, bool ok, string more = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (more != "" ? ": " + more : "")); }
            var errors = new List<string>(); Application.LogCallback hook = (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) errors.Add(m + " " + s.Split('\n')[0]); }; Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 31; Save.minute = 16 * 60; Weather.Force = 0; CameraRig.ThirdPerson = true; Rig.SetFirstPerson(false); Time.captureDeltaTime = 1 / 30f; SuitAway();
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; var court = OnGround(Manor.Court); You.Place(court, 0); Rig.Snap(); court = OnGround(Manor.Court + new Vector3(0, 0, 12)); for (int i = 0; i < 90; i++) yield return null; You.gameObject.SetActive(false); Hud.SetFight(true); Rig.Mode = CameraRig.View.Scope;
            void Eye(Vector3 at, Vector3 to, float fov) { Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; }

            // All of them side by side.
            var row = new List<Suit>(); for (int k = 1; k <= 8; k++) { if (k == 5) continue; var s = Suit.Build(null, court + new Vector3((row.Count - 3) * 1.25f, 0, 0), 180, k); s.Wear(); row.Add(s); } for (int i = 0; i < 20; i++) { foreach (var s in row) s.Tick(1 / 30f); yield return null; }
            int wings = 0; foreach (var s in row) foreach (var r in s.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Wing") || r.name.StartsWith("Blade")) wings++; Check("no wings on any of them", wings == 0, wings + " pieces");
            Eye(court + new Vector3(0, 1.5f, -8.6f), court + Vector3.up * 1.0f, 44); yield return snap(pic++ + "-all-front", 0); Eye(court + new Vector3(0, 1.5f, 8.6f), court + Vector3.up * 1.0f, 44); yield return snap(pic++ + "-all-back", 0); foreach (var s in row) Destroy(s.gameObject);

            // The Saltfire up close, and in the air over the court.
            var one = Suit.Build(null, court, 180, 1); one.Wear(); IEnumerator Hold(int n) { for (int i = 0; i < n; i++) { one.Tick(1 / 30f); yield return null; } }
            yield return Hold(20); foreach (var (name, turn, high, far, look, fov) in new[] { ("front", 20f, 1.2f, 3.4f, 1.0f, 40f), ("back", 160f, 1.5f, 3.2f, 1.1f, 40f), ("wrist", 62f, 1.0f, 0.9f, 0.98f, 40f) })
            { var to = court + Vector3.up * look + (name == "wrist" ? one.transform.right * 0.3f : Vector3.zero); Eye(court + Quaternion.Euler(0, 180 + turn, 0) * Vector3.forward * far + Vector3.up * high, to, fov); yield return snap(pic++ + "-saltfire-" + name, 0); }
            var air = court + Vector3.up * 13; one.transform.position = air;
            foreach (var (name, pose, thrust, lean, side, climb, open, pace, turn) in new[]
            {
                ("hover", Suit.Pose.Hover, 0.6f, 4f, 0f, 0f, 0.5f, 0f, 30f), ("brake", Suit.Pose.Hover, 1f, -22f, 0f, 0f, 0.5f, 0f, 60f), ("cruise-side", Suit.Pose.Cruise, 0.8f, 0f, 0f, 6f, 1f, 70f, 80f), ("cruise-behind", Suit.Pose.Cruise, 0.8f, 0f, 0f, 6f, 1f, 70f, 170f),
                ("cruise-ahead", Suit.Pose.Cruise, 0.8f, 0f, 0f, 6f, 1f, 70f, 25f), ("turn", Suit.Pose.Cruise, 1f, 0f, 48f, 0f, 1f, 70f, 165f), ("fall", Suit.Pose.Fall, 0f, 0f, 0f, 0f, 1f, 20f, 30f)
            })
            {
                one.Now = pose; one.Thrust = thrust; one.Lean = lean; one.Side = side; one.Climb = climb; one.Open = open; one.Pace = pace; one.Heat = 0.4f; yield return Hold(40);
                Eye(air + Vector3.up * 1.4f + Quaternion.Euler(0, 180 + turn, 0) * Vector3.forward * 4.2f, air + Vector3.up * 0.9f, 44); yield return Hold(1); yield return snap(pic++ + "-" + name, 0);
            }
            one.Now = Suit.Pose.Hover; one.Lean = 4; one.Side = 0; one.Pace = 0; one.Thrust = 0.8f; one.Damage = 3; yield return Hold(40); Check("the worn one smokes from somewhere", (one.Wound - air).magnitude < 4, one.Wound.ToString()); yield return snap(pic++ + "-hurt", 0); one.Damage = 0;
            one.transform.position = court; one.Now = Suit.Pose.Stand; one.Thrust = 0; one.Lean = 0; yield return Hold(30); one.Slam(); Eye(court + Quaternion.Euler(0, 205, 0) * Vector3.forward * 3.6f + Vector3.up * 1.1f, court + Vector3.up * 0.7f, 44); yield return Hold(9); yield return snap(pic++ + "-down", 0); Destroy(one.gameObject);
            You.gameObject.SetActive(true); Hud.SetFight(false); Rig.Mode = CameraRig.View.Overview; Rig.Snap();
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}
