using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "moves" (pictures 3300-3339, film.mjpg): every new movement on a man and a woman with a rifle, feet that
    /// stay where they're put, hits from every side, a fight in an ordinary street with nothing set up for it, and what
    /// people nobody sees cost. Report: moves-report.txt.
    public partial class Life
    {
        IEnumerator MovesShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "moves-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            void Hold() { if (gunOut) lastShotAt = Time.time; Save.wanted = 0; Save.hp = 100; copClock = cruiserClock = 99; }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov = 45) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            void Normal() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; }
            void Empty(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !foes.Exists(f => f.Body == a) && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }

            // A film: every frame drawn small into one file, one picture after the other.
            string film = Path.Combine(folder, "film.mjpg"); var rt = new RenderTexture(960, 440, 24) { antiAliasing = PictureLooks }; var tex = new Texture2D(960, 440, TextureFormat.RGB24, false);
            void Frame()
            {
                var was = Rig.Cam.targetTexture; Rig.Cam.targetTexture = rt; Rig.Cam.Render(); Rig.Cam.targetTexture = was;
                var keep = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 440), 0, 0); tex.Apply(); RenderTexture.active = keep;
                using var f = new FileStream(film, FileMode.Append); var b = tex.EncodeToJPG(88); f.Write(b, 0, b.Length);
            }

            Time.captureDeltaTime = 1 / 20f;
            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            int rifle = Array.FindIndex(Arms.Guns, g => g.Long && g.Auto && g.Range > 24); if (rifle < 0) rifle = 5;
            Save.day = 10; Save.minute = 17.5f * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, rifle }; Save.gun = rifle; Save.ammo = new[] { 900, 900, 300, 900 }; Save.hp = 100; Save.wanted = 0; Save.money = 5000;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0; Hud.Root.gameObject.SetActive(true);
            var street = new Vector3(-14, 0, -60); You.Place(street, 90); Normal(); Rig.ShoulderFrom(90); Rig.Snap(); yield return Play(3); Empty(70);

            // ---------- Each movement, on two bodies ----------
            Avatar.NeverSleep = true;
            var cast = new List<(Avatar a, GameObject gun)>();
            for (int i = 0; i < 2; i++)
            {
                var a = Avatar.Spawn(Town.transform, i == 0 ? "Casual_Male" : "Casual2_Female", 1, 2, 3, 1, "Mover " + i); a.transform.SetPositionAndRotation(street + new Vector3(6, 0, i * 2.2f - 1.1f), Quaternion.Euler(0, 270, 0));
                var g = Arms.Make(Town.transform, rifle); var h = g.AddComponent<GunHold>(); h.Hand = a.Hand; h.Owner = a.transform; h.Raise = 1; a.AutoLook = false; cast.Add((a, g));
            }
            yield return Play(0.5f);
            Check("the movements are there", cast[0].a.MoveCount >= 24 && cast[1].a.MoveCount >= 24, cast[0].a.MoveCount + " and " + cast[1].a.MoveCount);
            Transform Bone(Avatar a, string n) { foreach (var t in a.Body.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }
            float tall = Bone(cast[0].a, "Head").position.y;
            // way: where they go, seen from themselves. Films it, and measures how much a planted foot slides.
            IEnumerator Go(string name, Vector3 way, float speed, float low, float knee, float secs, bool ready = true)
            {
                var from = new List<Vector3>(); foreach (var c in cast) from.Add(c.a.transform.position);
                var feet = new List<Transform>(); foreach (var c in cast) { feet.Add(Bone(c.a, "Foot.L")); feet.Add(Bone(c.a, "Foot.R")); }
                var was = new Vector3[feet.Count]; float slid = 0, time = 0, gone = 0, t = 0; bool shot = false; float floor = float.MaxValue;
                while (t < secs)
                {
                    float dt = Time.deltaTime; t += dt; Hold();
                    for (int i = 0; i < cast.Count; i++)
                    {
                        var a = cast[i].a; var p = GunPose.On(a); p.Strafe = ready; p.Crouch = Mathf.MoveTowards(p.Crouch, low, dt * 4); p.Kneel = Mathf.MoveTowards(p.Kneel, knee, dt * 5);
                        if (speed > 0) { a.transform.position += a.transform.rotation * way * speed * dt; if (i == 0) gone += speed * dt; }
                        a.Play(speed > 2.5f ? "run" : speed > 0 ? "walk" : "idle", false, true);
                    }
                    // There and back again, so they stay in the picture.
                    var mid = (cast[0].a.transform.position + cast[1].a.transform.position) / 2; Look(mid + new Vector3(-4.1f, 1.35f, -2.6f), mid + Vector3.up * 0.85f, 46);
                    yield return null;
                    for (int i = 0; i < feet.Count; i++)
                    {
                        float h = feet[i].position.y - cast[i / 2].a.transform.position.y; floor = Mathf.Min(floor, h);
                        float other = feet[i ^ 1].position.y - cast[i / 2].a.transform.position.y; if (t > 0.6f && speed > 0 && h < 0.105f && h < other && was[i] != Vector3.zero) { slid += Flat(feet[i].position - was[i]).magnitude; time += dt; }
                        was[i] = feet[i].position;
                    }
                    Frame(); if (!shot && t > secs * 0.6f) { shot = true; yield return Still(name); }
                }
                float head = Bone(cast[0].a, "Head").position.y - cast[0].a.transform.position.y, slide = time > 0 ? slid / time : 0; Note("MOVE  " + name.PadRight(22) + "head " + head.ToString("0.00") + " m, lowest ankle " + floor.ToString("0.00") + ", planted foot slides " + slide.ToString("0.00") + " m/s at " + speed.ToString("0.0") + ", crouch shown " + cast[0].a.LowShown.ToString("0.00"));
                if (speed > 0 && speed < 2.5f) Check(name + ": feet stay where they're put", slide < Mathf.Max(0.35f, speed * 0.35f), slide.ToString("0.00") + " m/s");
                Check(name + ": nobody sinks into the street", floor > -0.03f, floor.ToString("0.00"));
                for (int i = 0; i < cast.Count; i++) cast[i].a.transform.position = from[i];
            }
            yield return Go("3300-aim", Vector3.zero, 0, 0, 0, 1.5f); yield return Go("3301-forward", Vector3.forward, 1.6f, 0, 0, 2);
            yield return Go("3302-back", Vector3.back, 1.5f, 0, 0, 2); yield return Go("3303-left", Vector3.left, 1.4f, 0, 0, 2); yield return Go("3304-right", Vector3.right, 1.4f, 0, 0, 2);
            yield return Go("3305-crouch", Vector3.zero, 0, 1, 0, 1.5f); Check("a crouch is really low", Bone(cast[0].a, "Head").position.y < tall - 0.42f, (tall - Bone(cast[0].a, "Head").position.y).ToString("0.00") + " m lower");
            yield return Go("3306-crouch-forward", Vector3.forward, 1.5f, 1, 0, 2); yield return Go("3307-crouch-left", Vector3.left, 1.1f, 1, 0, 2); yield return Go("3308-crouch-right", Vector3.right, 1.1f, 1, 0, 2);
            yield return Go("3309-kneel", Vector3.zero, 0, 0.85f, 1, 1.6f); yield return Go("3310-run", Vector3.forward, 3.8f, 0, 0, 1.4f);
            // Close up, for the hits and for how a pistol sits in the hands.
            void Near() { var mid = (cast[0].a.transform.position + cast[1].a.transform.position) / 2; Look(mid + new Vector3(-3.7f, 1.3f, -2.3f), mid + Vector3.up * 0.8f, 46); }
            foreach (var c in cast) c.gun.SetActive(false); var small = new List<GameObject>();
            foreach (var c in cast) { var g = Arms.Make(Town.transform, 0); var h = g.AddComponent<GunHold>(); h.Hand = c.a.Hand; h.Owner = c.a.transform; h.Raise = 1; small.Add(g); }
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { Hold(); foreach (var c in cast) c.a.Play("idle", false, true); yield return null; }
            var hands = cast[0].a.transform.position + Vector3.up * 1.3f; Look(hands + new Vector3(-1.5f, 0.1f, -0.5f), hands, 40); yield return Still("3340-pistol-front"); Look(hands + new Vector3(-0.4f, 0.1f, 1.5f), hands + Vector3.left * 0.25f, 40); yield return Still("3341-pistol-side");
            foreach (var g in small) Destroy(g); foreach (var c in cast) c.gun.SetActive(true); yield return null;
            Look(hands + new Vector3(-0.3f, 0.15f, 1.4f), hands + Vector3.left * 0.25f, 40); yield return Still("3342-rifle-side"); Look(hands + new Vector3(-0.3f, 0.15f, -1.4f), hands + Vector3.left * 0.25f, 40); yield return Still("3343-rifle-other-side");
            int n = 3311;
            foreach (var hit in new[] { "hitchest", "hitleft", "hitright", "hithead", "hitleg", "throw" })
            {
                foreach (var c in cast) c.a.React(hit); float t = 0; bool shot = false;
                while (t < 1.1f) { t += Time.deltaTime; Hold(); Near(); foreach (var c in cast) { GunPose.On(c.a).Crouch = 0; GunPose.On(c.a).Kneel = 0; c.a.Play("idle", false, true); } yield return null; Frame(); if (!shot && t > 0.2f) { shot = true; yield return Still(n++ + "-" + hit); } }
            }
            foreach (var pose in new[] { "drop", "prone", "crawl", "rise", "climb", "knockback", "getup" })
            {
                foreach (var c in cast) c.a.Play(pose, true); float t = 0; bool shot = false; while (t < 1.2f) { t += Time.deltaTime; Hold(); Near(); yield return null; Frame(); if (!shot && t > 0.5f) { shot = true; yield return Still(n++ + "-" + pose); } }
            }
            foreach (var c in cast) { Destroy(c.gun); Destroy(c.a.gameObject); }

            // ---------- A fight in an ordinary street ----------
            // Nothing parked for it, and they start as far off as they really do.
            Normal(); You.Place(street, 90); gunOut = true; yield return Play(1); Empty(70);
            for (int i = 0; i < 5; i++) { var at = street + new Vector3(24 + i * 2.2f, 0, (i % 3 - 1) * 3.2f); for (int k = 0; k < 10 && !Town.Walkable(at); k++) at.x += 0.6f; var f = SpawnFoe(0, at, i % 2 == 0 ? rifle : 5, 70, false); f.Raid = false; f.Story = true; f.Hp = 9999; }
            float open = 0, kneel = 0, behind = 0, moving = 0, all = 0, pairs = 0, bunched = 0; int frame = 0;
            for (float t = 0; t < 20; t += Time.deltaTime)
            {
                Hold(); Save.hp = 100; if (frame % 30 == 15 && foes.Count > 0) { var f = foes[(frame / 30) % foes.Count]; if (f.Active) Struck(f.Body, BodyParts.Part.Chest, f.Pos + Vector3.up * 1.3f); }
                foreach (var f in foes) if (f.Active) { all += Time.deltaTime; float v = GunPose.On(f.Body).enabled ? f.Body.Going.magnitude : 0; if (f.HasHide && f.Phase > 0) behind += Time.deltaTime; else if (f.OnKnee) kneel += Time.deltaTime; else if (v > 0.4f) moving += Time.deltaTime; else open += Time.deltaTime; }
                for (int i = 0; i < foes.Count; i++) for (int j = 0; j < i; j++) if (foes[i].Active && foes[j].Active && t > 3) { pairs += Time.deltaTime; if (Flat(foes[i].Pos - foes[j].Pos).magnitude < 0.9f) bunched += Time.deltaTime; }
                var mid = Vector3.zero; int live = 0; foreach (var f in foes) if (f.Active) { mid += f.Pos; live++; } if (live > 0) mid /= live; else mid = street + Vector3.right * 14;
                var eye = Vector3.Lerp(You.transform.position, mid, 0.35f) + new Vector3(0, 2.1f, -1.5f); Look(eye, mid + Vector3.up * 0.8f, 40);
                yield return null; if (t > 2) Frame(); if (frame == 120 || frame == 260 || frame == 420) yield return Still("33" + (30 + frame / 140) + "-street-fight"); frame++;
            }
            float P(float x) => all > 0 ? 100 * x / all : 0;
            Note("FIGHT they spend " + P(behind).ToString("0") + "% behind something, " + P(kneel).ToString("0") + "% on a knee, " + P(moving).ToString("0") + "% moving, " + P(open).ToString("0") + "% standing still in the open");
            Check("nobody just stands there", P(open) < 35, P(open).ToString("0") + "%"); Check("they get down", P(behind) + P(kneel) > 25, (P(behind) + P(kneel)).ToString("0") + "%");
            Check("they keep apart", pairs > 0 && bunched / pairs < 0.06f, (100 * bunched / Mathf.Max(0.01f, pairs)).ToString("0.0") + "% of the time two are on top of each other");
            Normal(); yield return Play(0.3f); yield return Still("3335-your-view"); ClearFoes(); gunOut = false;

            // ---------- What people cost ----------
            Time.captureDeltaTime = 0; Avatar.NeverSleep = false; var crowd = new List<Avatar>();
            for (int i = 0; i < 40; i++) { var a = Avatar.Spawn(Town.transform, Avatar.Bodies[i % Avatar.Bodies.Length].model, i % 6, i % 8, i % 12, i % 8, "Crowd " + i); a.transform.position = street + new Vector3(-8 - i % 8 * 1.5f, 0, -4 + i / 8 * 1.6f); a.Play("walk", false, true); crowd.Add(a); }
            Look(street + Vector3.up * 1.6f, street + new Vector3(10, 1.4f, 0), 60);          // they're all behind the camera
            IEnumerator Cost(string name, bool awake)
            {
                Avatar.NeverSleep = awake; for (int i = 0; i < 40; i++) { Hold(); yield return null; }
                var sw = new System.Diagnostics.Stopwatch(); double anim = 0; int count = 0; var rec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Animation, "Director.ProcessFrame"); sw.Start();
                for (int i = 0; i < 90; i++) { Hold(); yield return null; anim += rec.LastValue / 1e6; count++; }
                rec.Dispose(); Note("COST  " + name.PadRight(28) + "a frame " + (sw.Elapsed.TotalMilliseconds / count).ToString("0.0") + " ms, animation " + (anim / count).ToString("0.00") + " ms, asleep " + Avatar.Sleeping);
            }
            yield return Cost("40 behind you, all awake", true); yield return Cost("40 behind you, resting", false); int slept = 0; foreach (var a in crowd) if (a.Asleep) slept++;
            Check("people nobody sees rest", slept >= 34, slept + " of 40"); yield return Cost("all awake again", true); yield return Cost("resting again", false);
            Look(street + Vector3.up * 1.6f, street + new Vector3(-12, 1.2f, 0), 60); yield return null; yield return null; yield return null; yield return null;
            int up = 0; foreach (var a in crowd) if (!a.Asleep) up++; Check("they're moving the moment you look", up >= 25, up + " of 40"); yield return Still("3336-crowd-seen");
            foreach (var a in crowd) Destroy(a.gameObject);

            Application.logMessageReceived -= hook; foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
