using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "clinic" (pictures 1090-1094): dying on your feet, crouched, behind cover and flat behind the rifle,
    /// then waking up at the clinic in one piece. Report: clinic-report.txt.
    public partial class Life
    {
        IEnumerator ClinicShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "clinic-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }
            var who = You.Look;
            Transform Bone(string n) { foreach (var t in who.Body.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }
            // How long each piece of the body is. Nothing about a pose changes these.
            string[] pairs = { "Hips>UpperLeg.L", "Hips>UpperLeg.R", "UpperLeg.L>LowerLeg.L", "UpperLeg.R>LowerLeg.R", "LowerLeg.L>Foot.L", "LowerLeg.R>Foot.R", "Hips>Torso", "Torso>Head", "UpperArm.L>LowerArm.L", "UpperArm.R>LowerArm.R", "LowerArm.L>Fist.L", "LowerArm.R>Fist.R" };
            float[] Sizes() { var o = new float[pairs.Length]; for (int i = 0; i < o.Length; i++) { var p = pairs[i].Split('>'); var a = Bone(p[0]); var b = Bone(p[1]); o[i] = a == null || b == null ? 0 : (a.position - b.position).magnitude; } return o; }
            string Worst(float[] was, out float most) { var now = Sizes(); most = 0; string which = "nothing"; for (int i = 0; i < now.Length; i++) if (Mathf.Abs(now[i] - was[i]) > most) { most = Mathf.Abs(now[i] - was[i]); which = pairs[i]; } return which + " " + (most * 100).ToString("0.0") + " cm"; }

            Time.captureDeltaTime = 1 / 15f;
            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.dealOn = true; Save.permit = true; int rifle = Array.FindIndex(Arms.Guns, g => g.Type == Arms.SniperRifle); Save.guns = new List<int> { 0, 4, rifle }; Save.ammo = new[] { 900, 900, 300, 900 }; Save.gun = 4;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; tourDies = true;
            foreach (var how in new[] { "standing", "crouched", "cover", "prone" })
            {
                Save.minute = 10 * 60; Save.hp = 100; Save.armor = 0; Save.wanted = 0; Save.gun = how == "prone" ? rifle : 4;
                You.ResetAll(); You.Place(new Vector3(-22, 0, -62), 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap();
                yield return Play(2); var was = Sizes(); float tall = Bone("Head").position.y;
                gunOut = true; lastShotAt = Time.time; yield return Play(1);
                if (how == "crouched") { crouched = true; yield return Play(1); }
                if (how == "cover")
                {
                    for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { lastShotAt = Time.time; yield return null; }
                    if (BestFace(12, out var face, out float at)) TakeCover(face, at); else Note("INFO  no cover near");
                    lastShotAt = Time.time; yield return Play(1.5f);
                }
                if (how == "prone") { GoProne(); yield return Play(1.5f); Note("INFO  behind the rifle " + Sniping); }
                Hurt(500, You.transform.position + new Vector3(-0.2f, 1.2f, 0));
                float pulled = 0; string where = ""; for (int i = 0; i < 27 && dying; i++) { yield return null; string w = Worst(was, out float m); if (m > pulled) { pulled = m; where = w; } }
                Check(how + ": falls in one piece", You.Look.Limp && pulled < 0.08f, "down " + You.Look.Limp + ", furthest " + where);
                for (int i = 0; i < 120 && dying; i++) yield return null;
                Check(how + ": wakes up", !dying && !You.Look.Limp && Save.hp > 60, "hp " + Save.hp);
                Hud.CloseModal(); yield return Play(2.5f);
                string worst = Worst(was, out float most); float head = Bone("Head").position.y;
                Check(how + ": every bone back in place", most < 0.02f, worst);
                Check(how + ": on their feet", Mathf.Abs(head - tall) < 0.12f, "head at " + head.ToString("0.00") + " m, was " + tall.ToString("0.00"));
                Check(how + ": gun away, standing up", !gunOut && !crouched && !inCover && !Sniping, "gun " + gunOut + ", crouched " + crouched + ", cover " + inCover + ", rifle " + Sniping);
                var y = You.transform.position;
                Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = 45; Rig.Cam.nearClipPlane = 0.05f;
                var eye = y + new Vector3(1.6f, 1.5f, 2.8f); Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(y + Vector3.up * 0.9f - eye));
                Time.timeScale = 0; yield return snap("109" + Array.IndexOf(new[] { "standing", "crouched", "cover", "prone" }, how) + "-woke-" + how, 0); Time.timeScale = 1;
            }
            // Everybody else falls in one piece too.
            Save.gun = 4; You.ResetAll(); You.Place(new Vector3(-22, 0, -62), 90); gunOut = true; tourSure = true; yield return Play(1);
            foreach (var how in new[] { Falling.Limp, Falling.Stagger, Falling.Knees })
            {
                lastShotAt = Time.time;
                var f = SpawnFoe(0, new Vector3(-17, 0, -62), 5, 60, false); f.Think = f.NextShot = Time.time + 9999; f.Strafe = 0; f.Raid = false; f.Posted = true; f.Post = f.Pos; f.Body.transform.rotation = Quaternion.Euler(0, 270, 0);
                yield return Play(0.6f); who = f.Body; var was = Sizes();
                fallAs = how; lastShotFrom = You.transform.position + Vector3.up * 1.4f; lastShotPower = how == Falling.Limp ? 2.1f : 1; hitSide = 0; HitFoe(f, 500, BodyParts.Of(f.Body).Chest, BodyParts.Part.Chest); if (!f.Down) KnockDown(f);
                float pulled = 0; string where = ""; for (int i = 0; i < 60; i++) { lastShotAt = Time.time; yield return null; string w = Worst(was, out float m); if (m > pulled) { pulled = m; where = w; } }
                Check(how + ": a Viper falls in one piece", f.Body.Limp && pulled < 0.08f, "limp " + f.Body.Limp + ", furthest " + where);
                var at = BodyParts.Of(f.Body).Chest; Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = 45; Rig.Cam.nearClipPlane = 0.05f; var eye = at + new Vector3(0.6f, 1.9f, -2.4f); Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                Time.timeScale = 0; yield return snap("1095-fell-" + how.ToString().ToLowerInvariant(), 0); Time.timeScale = 1; Rig.Mode = CameraRig.View.Overview; Remove(f); foes.Remove(f);
            }
            who = You.Look; ClearFoes(); gunOut = false; tourSure = false;
            tourDies = false; Time.captureDeltaTime = 0; Rig.Mode = CameraRig.View.Overview;
            Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors));
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
            Application.logMessageReceived -= hook;
        }
    }
}
