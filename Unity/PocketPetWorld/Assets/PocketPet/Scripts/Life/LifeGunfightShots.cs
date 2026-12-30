using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "gunfight" (pictures 990-1015): aiming, crouching, cover, leaning out, climbing over, diving, bullet
    /// marks, reloading and a ten-person shootout on Main Street, with the memory it costs. Report: gunfight-report.txt.
    public partial class Life
    {
        IEnumerator GunfightShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            int bad = 0;
            void Write() => File.WriteAllText(Path.Combine(folder, "gunfight-report.txt"), log.ToString());
            void Note(string s) { log.AppendLine(s); Write(); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Save.wanted = 0; yield return null; } }
            long Mb() => Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            IEnumerator Mem(string step)
            {
                var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null;
                Note("MEM   " + step.PadRight(30) + Mb() + " MB, objects " + Resources.FindObjectsOfTypeAll<GameObject>().Length + ", materials " + Resources.FindObjectsOfTypeAll<Material>().Length + ", meshes " + Resources.FindObjectsOfTypeAll<Mesh>().Length);
            }
            // The picture takes a while here, so the moment is held still for it.
            IEnumerator Still(string name, float wait) { Time.timeScale = 0; yield return snap(name, wait); Time.timeScale = 1; }
            IEnumerator Point(Vector3 at)
            {
                for (int i = 0; i < 12; i++)
                {
                    var want = Quaternion.LookRotation(at - Rig.Cam.transform.position).eulerAngles; var now = Rig.Cam.transform.eulerAngles;
                    Rig.Yaw += Mathf.DeltaAngle(now.y, want.y) * 0.85f; Rig.ShoulderPitch += Mathf.DeltaAngle(now.x, want.x) * 0.85f;
                    lastShotAt = Time.time; yield return null;
                }
            }
            IEnumerator Shoot(int shots)
            {
                for (int i = 0; i < shots; i++) { firing = true; float end = Time.time + 3; float was = lastShotAt; while (lastShotAt == was && Time.time < end) yield return null; firing = false; yield return Play(0.12f); }
            }
            void Side(Vector3 eye, Vector3 target, float fov = 45)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            IEnumerator Beside(string name, float left, float ahead, float up = 1.5f, float at = 0.9f)
            {
                Empty(9);
                float yaw = Rig.Yaw; var p = You.transform.position;
                Side(p + You.transform.right * left + You.transform.forward * ahead + Vector3.up * up, p + Vector3.up * at);
                yield return Still(name, 0.4f);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap(); yield return null;
            }
            bool Outside(Foe f) => f.Pos.z > -67 && f.Pos.z < -56.4f;
            void Out() { gunOut = true; lastShotAt = Time.time + 6; }

            // Every frame counts as a twelfth of a second, however long it really takes to draw here.
            Time.captureDeltaTime = 1 / 12f;
            // Nobody wanders in front of a picture.
            void Empty(float reach)
            {
                foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None))
                    if (a != You.Look && !foes.Exists(f => f.Body == a) && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false);
            }
            Hud.CloseModal(); Hud.CloseMenu();
            if (InCar) ExitCar();
            You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 18.3f * 60; Save.dealOn = true; Save.permit = true;
            Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.ammo = new[] { 900, 900, 300, 900 };
            Save.armorKind = 2; Save.armor = Arms.Armor[2].max; Save.hp = 100; Save.medkits = 2; Save.wanted = 0;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0;
            PocketPet.Surf.Wet = 1;
            var from = new Vector3(-26, 0, -60.2f);
            var cars = new List<Car>();
            void Park(int model, float x, float z, float yaw) => cars.Add(Car.Spawn(Town.transform, Car.Lineup[model], new Vector3(x, 0, z), yaw));
            Park(0, -20, -60.2f, 90); Park(Mathf.Min(5, Car.Lineup.Length - 1), -8, -60.2f, 90); Park(Mathf.Min(9, Car.Lineup.Length - 1), -2, -65.2f, 270); Park(Mathf.Min(3, Car.Lineup.Length - 1), -14, -65.2f, 270);
            You.Place(from, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap();
            yield return Play(4);
            yield return Mem("before any gun");

            // Out, down at your side; then up.
            Save.gun = 0; Out(); lastShotAt = Time.time - 1;
            yield return Play(1.5f);
            for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { lastShotAt = Time.time - 1; yield return null; }
            Check("the ground check works on this machine", GunProbe.Works, GunProbe.State);
            Check("the map of solid things is up", FightMap.On && FightMap.Count > 0 && FightMap.Measured > 0, FightMap.Count + " things, " + FightMap.Measured + " measured");
            FightMap.Faces(You.transform.position, 14, faces);
            var tall = new StringBuilder(); foreach (var f in faces) tall.Append(f.Car != null ? "car " : "").Append(f.Top.ToString("0.0")).Append(' ');
            Note("INFO  heights of what's near: " + tall);
            lastShotAt = Time.time - 1; yield return Still("990-gun-out", 0.5f);
            Empty(16); PressAim(true); yield return null; aimPressedAt = Time.unscaledTime; PressAim(false); yield return Play(0.6f);
            Check("a tap on Aim keeps the gun up", Aiming, "aiming " + Aiming);
            yield return Point(new Vector3(-8, 1.1f, -60)); yield return Still("991-aim", 0.4f);
            yield return Beside("992-aim-from-the-side", 2.4f, 1.4f);

            // Crouched, with a rifle.
            Save.gun = 4; mag = -1; PressCrouch(); Out(); yield return Play(1);
            Check("crouched", crouched && crouchNow > 0.9f, crouchNow.ToString("0.00"));
            yield return Still("993-crouch-aim", 0.3f);
            yield return Beside("994-crouch-from-the-side", 2.6f, 0.8f, 1.2f, 0.6f);
            PressCrouch(); yield return Play(0.5f);

            // Marks: a car's door and window, a wall, the road.
            You.Place(new Vector3(-20, 0, -63.6f), 0); Rig.ShoulderFrom(0); Rig.Snap(); Out(); yield return Play(0.8f);
            int marks = Bullets.Marks;
            for (int i = 0; i < 4; i++) { yield return Point(cars[0].transform.TransformPoint(new Vector3(1, 0.62f, -0.9f + i * 0.45f))); yield return Shoot(1); }
            yield return Point(cars[0].transform.TransformPoint(new Vector3(0.75f, 1.12f, 0))); yield return Shoot(2);
            yield return Play(0.4f);
            Check("bullets leave marks on a car", Bullets.Marks > marks, (Bullets.Marks - marks) + " marks from 6 shots; looked at " + GunProbe.Asked + ", found " + GunProbe.Found);
            Side(new Vector3(-20.6f, 1.4f, -63.4f), cars[0].transform.position + Vector3.up * 0.8f, 42); yield return Still("995-car-marks", 0.4f);
            Rig.Mode = CameraRig.View.Overview;
            You.Place(new Vector3(-4, 0, -57.6f), 0); Rig.ShoulderFrom(0); Rig.Snap(); Out(); yield return Play(0.8f);
            marks = Bullets.Marks;
            for (int i = 0; i < 5; i++) { yield return Point(new Vector3(-4.8f + i * 0.35f, 1.3f + (i % 2) * 0.3f, -53)); yield return Shoot(1); }
            yield return Play(0.4f);
            Check("bullets crack a shop window", Bullets.Marks > marks, (Bullets.Marks - marks) + " marks from 5 shots; aim point " + aimPoint);
            Empty(14); Side(new Vector3(-5.6f, 1.6f, -58.4f), aimPoint + Vector3.left * 0.4f, 45); yield return Still("996-window-cracks", 0.4f);
            Rig.Mode = CameraRig.View.Overview;
            // The brick between two shops, wherever there's no glass.
            float pier = -99; for (float x = -34; x < 30 && pier < -90; x += 0.1f) if (!FightMap.Blocked(new Vector3(x, 0, -57.6f), 1.9f) && FightMap.Ray(new Vector3(x, 1.5f, -57.6f), Vector3.forward, 6, out var w0) && !FightMap.Pane(new Vector3(x - 0.15f, 1.5f, -57.6f), Vector3.forward, 6, out _, out _) && !FightMap.Pane(new Vector3(x + 0.15f, 1.5f, -57.6f), Vector3.forward, 6, out _, out _)) pier = x;
            You.Place(new Vector3(pier, 0, -57.6f), 0); Rig.ShoulderFrom(0); Rig.Snap(); Out(); yield return Play(0.6f);
            marks = Bullets.Marks;
            for (int i = 0; i < 6; i++) { yield return Point(new Vector3(pier - 0.1f + i % 3 * 0.1f, 1.1f + i * 0.2f, -55.4f)); yield return Shoot(1); }
            yield return Play(0.4f);
            Check("bullets leave marks on brick", Bullets.Marks > marks, (Bullets.Marks - marks) + " marks from 6 shots at x " + pier.ToString("0.0"));
            Empty(14); Side(new Vector3(pier - 1.1f, 1.6f, -57.4f), new Vector3(pier, 1.5f, -55.4f), 45); yield return Still("996b-brick-marks", 0.4f);
            Rig.Mode = CameraRig.View.Overview;

            // Reload.
            mag = 5; PressReload(); yield return Play(0.55f);
            yield return Beside("997-reload", 1.8f, 1.2f, 1.5f, 1.2f);
            yield return Play(1.5f);

            // Behind the car.
            aimOn = false;
            You.Place(new Vector3(-20, 0, -62.0f), 0); Rig.ShoulderFrom(20); Rig.ShoulderPitch = 6; Rig.Snap(); Out(); yield return Play(0.8f);
            PressCover(); lastShotAt = Time.time - 1; yield return Play(1);
            Check("Cover puts you behind the car", inCover && cover.Car != null, "in cover " + inCover + ", car " + (inCover && cover.Car != null) + ", top " + cover.Top.ToString("0.00"));
            Empty(16); yield return Still("998-cover", 0.4f);
            yield return Beside("999-cover-from-the-side", 2.6f, 1.2f, 1.3f, 0.6f);
            PressAim(true); yield return Play(0.9f); Out();
            yield return Still("1000-cover-aim", 0.3f);
            yield return Beside("1001-cover-aim-from-the-side", 2.6f, 0.4f, 1.6f, 0.9f);
            PressAim(false); aimOn = false; yield return Play(0.6f);
            firing = true; yield return Play(0.5f); yield return Still("1002-fire-from-cover", 0); firing = false; yield return Play(0.8f);
            canVault = CanLand; var was = You.transform.position; bool could = canVault;
            if (inCover) ClimbOver(); yield return Play(0.3f); yield return Still("1003-climbing-over", 0);
            yield return Play(1);
            Check("climbing over the car", could && was.z - You.transform.position.z < -2, "could " + could + ", from z " + was.z.ToString("0.0") + " to " + You.transform.position.z.ToString("0.0"));
            was = You.transform.position; Roll(Vector3.right); yield return Play(0.32f); yield return Still("1004-dive", 0); yield return Play(1);
            Check("diving moves you", (You.transform.position - was).magnitude > 2, (You.transform.position - was).magnitude.ToString("0.0") + " m");

            // One person, standing in the open: chest, then head.
            LeaveCover(); crouched = false;
            You.Place(from, 90); Rig.ShoulderFrom(90); Rig.Snap(); Save.gun = 0; mag = -1; Out();
            var one = SpawnFoe(0, new Vector3(-15.5f, 0, -62.4f), 5, 60, false); one.Think = one.NextShot = Time.time + 999; one.Strafe = 0;
            yield return Play(0.8f); aimOn = true; Out(); yield return Play(0.6f);
            yield return Point(BodyParts.Of(one.Body).Chest);
            Check("the crosshair knows who it's on", aimOnFoe, "on somebody " + aimOnFoe);
            yield return Still("1005-on-target", 0);
            yield return Point(BodyParts.Of(one.Body).Chest); float hp = one.Hp; yield return Shoot(1);
            Check("a chest shot hurts", one.Hp < hp, hp + " to " + one.Hp);
            yield return Point(new Vector3(one.Pos.x, 1.2f, one.Pos.z + 1.6f)); hp = one.Hp; yield return Shoot(1);
            Check("a shot beside them misses", one.Hp == hp, hp + " to " + one.Hp);
            one.Hp = 55;
            for (int i = 0; i < 4 && one.Active; i++) { yield return Point(BodyParts.Of(one.Body).Head); yield return Shoot(1); }
            Check("a head shot drops them", one.Down, "health " + one.Hp);
            yield return Play(9);
            Side(one.Pos + new Vector3(-2.6f, 1.7f, -1.2f), one.Pos + Vector3.up * 0.1f, 50); yield return Still("1006-blood-pool", 0.3f);
            Rig.Mode = CameraRig.View.Overview;

            // Ten people: you and nine of them.
            aimOn = false; ClearFoes(); Save.gun = 4; mag = -1;
            You.Place(new Vector3(-26, 0, -62), 90); Rig.ShoulderFrom(90); Rig.Snap(); Out(); yield return Play(1);
            yield return Mem("before the shootout"); long before = Mb();
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-12 + i % 3 * 4.5f, 0, -58.6f - i / 3 * 3f);
                for (int k = 0; k < 8 && (!Town.Walkable(at) || FightMap.InCar(at, 0.5f)); k++) at.x += 0.8f;
                var f = SpawnFoe(0, at, i % 3 == 0 ? 6 : 5, 60, false); f.Think = Time.time + i * 0.05f;
            }
            PressCover();
            if (!inCover) { crouched = true; }
            Empty(40);
            int covered = 0, most = 0, shots = 0, frames = 0; float worst = 0; float start = Time.time, end = Time.time + 26; bool pic1 = false, pic2 = false, pic3 = false, pic4 = false;
            float hpWas = Save.hp, taken = 0;
            while (Time.time < end)
            {
                Save.wanted = 0; Out(); frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                int now = foes.FindAll(f => f.Active && f.HasHide && f.Phase > 0).Count; most = Mathf.Max(most, now); if (now > 0) covered++;
                foreach (var f in foes) if (f.LastShot == Time.time) shots++;
                taken += Mathf.Max(0, hpWas - Save.hp); Save.hp = 100; hpWas = 100;
                float t = Time.time - start;
                if (!pic1 && t > 5) { pic1 = true; yield return Still("1007-shootout", 0); }
                if (!pic2 && t > 8) { pic2 = true; var c = foes.Find(f => f.Active && f.HasHide && f.Phase > 0 && Outside(f)); if (c != null) { Side(c.Pos + c.Hide.Out * 2.6f + c.Hide.Along * 1.8f + Vector3.up * 1.6f, c.Pos + Vector3.up * 0.8f, 55); yield return Still("1008-them-in-cover", 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap(); } }
                if (t > 10)
                {
                    aimOn = true;
                    var go = foes.Find(f => f.Active && BodyParts.Of(f.Body) != null && FightMap.Clear(You.transform.position + Vector3.up * 1.4f, BodyParts.Of(f.Body).Chest));
                    if (go != null) { yield return Point(BodyParts.Of(go.Body).Chest); firing = true; yield return Play(0.3f); firing = false; }
                    if (!pic4 && t > 12) { var hit = foes.Find(f => f.Body != null && f.Body.GetComponentInChildren<BloodSoak>() != null && Outside(f)); if (hit != null) { pic4 = true; var b = BodyParts.Of(hit.Body).Chest; var s = hit.Body.GetComponentInChildren<BloodSoak>().transform; Side(s.position + s.forward * 1.5f + Vector3.up * 0.4f, b, 45); yield return Still("1008b-wound", 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap(); } }
                    if (!pic3 && t > 15) { pic3 = true; yield return Still("1009-shooting-back", 0); }
                }
                yield return null;
            }
            firing = false;
            Check("they take cover", most >= 3, "up to " + most + " of 9 at once");
            Check("they shoot back", shots > 5, shots + " shots, " + taken.ToString("0") + " health lost in 26 s");
            Note("INFO  down: " + foes.FindAll(f => f.Down).Count + ", marks " + Bullets.Marks + ", slowest frame " + (worst * 1000).ToString("0") + " ms over " + frames + " frames (this machine has no graphics card)");
            yield return Still("1010-after", 0.3f);
            yield return Mem("after the shootout"); long after = Mb();
            Check("the shootout stays light", after - before < 60, "+" + (after - before) + " MB with nine more people");
            ClearFoes(); gunOut = false; yield return Play(3);
            yield return Still("1011-gun-away", 0.3f);
            bool begging = foes.Exists(f => f.Last != Ending.None);      // the map stays up for anybody still crawling
            Check("everything's back once the gun's away", FightMap.On == begging && !Rig.Gun && !inCover, "map " + FightMap.On + ", view " + Rig.Gun);
            foreach (var c in cars) if (c != null) Destroy(c.gameObject);
            yield return Mem("put away");
            PocketPet.Surf.Wet = 0; Time.captureDeltaTime = 0;
            Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors));
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
            Application.logMessageReceived -= hook;
        }
    }
}
