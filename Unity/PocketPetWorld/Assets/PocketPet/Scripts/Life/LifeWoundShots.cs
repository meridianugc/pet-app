using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "wounds" (pictures 1020-1052): hands on guns, where a hit lands, every way of falling, the last
    /// moments, blood on walls and cars, footprints, bystanders and what comes afterward. Report: wounds-report.txt.
    public partial class Life
    {
        IEnumerator WoundShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "wounds-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            bool keepGun = true;
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Save.wanted = 0; Save.hp = 100; if (keepGun) lastShotAt = Time.time; alarmAt = Time.time; yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov = 42)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            }
            void At(Foe f, float side, float ahead, float up, float aim, float fov = 42) { var t = f.Body.transform; Look(t.position + t.right * side + t.forward * ahead + Vector3.up * up, t.position + Vector3.up * aim, fov); }
            void Empty(float reach)
            {
                foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None))
                    if (a != You.Look && !foes.Exists(f => f.Body == a) && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false);
            }
            Foe Someone(Vector3 at, float yaw, int gun = 5, int team = 0)
            {
                var f = SpawnFoe(team, at, gun, 60, false); f.Think = f.NextShot = Time.time + 9999; f.Strafe = 0; f.Raid = false; f.Posted = true; f.Post = at;
                f.Body.transform.rotation = Quaternion.Euler(0, yaw, 0); return f;
            }
            void Shot1(Foe f, BodyParts.Part part, int side, float dmg, float power = 1)
            {
                var b = BodyParts.Of(f.Body); var bone = LimbBone(f.Body, part, side, f.Pos + Vector3.up);
                var at = part == BodyParts.Part.Head ? b.Head : part == BodyParts.Part.Chest ? b.Chest : bone.position + (bone.GetChild(0).position - bone.position) * 0.5f;
                lastShotFrom = You.transform.position + Vector3.up * 1.4f; lastShotPower = power; hitSide = side;
                HitFoe(f, dmg, at + (lastShotFrom - at).normalized * 0.09f, part);
            }

            Time.captureDeltaTime = 1 / 15f;
            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 18.3f * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.ammo = new[] { 900, 900, 300, 900 };
            Save.armorKind = 0; Save.armor = 0; Save.hp = 100; Save.medkits = 2; Save.wanted = 0;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0; PocketPet.Surf.Wet = 1; tourSure = true;
            var car = Car.Spawn(Town.transform, Car.Lineup[0], new Vector3(-10, 0, -60.2f), 90);
            var me = new Vector3(-22, 0, -62f);
            You.Place(me, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap();
            yield return Play(3);
            gunOut = true; Save.gun = 0; lastShotAt = Time.time; yield return Play(1.2f); Empty(30);
            for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { lastShotAt = Time.time; yield return null; }

            // Against a shop front, and against a car. The tour "carblood" does only this part.
            IEnumerator WallAndCar()
            {
                float pier = 1e9f; for (float x = -34; x < 20 && pier > 1e8f; x += 0.1f) if (!FightMap.Blocked(new Vector3(x, 0, -57), 1) && FightMap.Ray(new Vector3(x, 1.3f, -57), Vector3.forward, 6, out var w0, false, false) && !FightMap.Pane(new Vector3(x, 1.3f, -57), Vector3.forward, 7, out _, out _) && Mathf.Abs(x - You.transform.position.x) < 20) pier = x;
                FightMap.Ray(new Vector3(pier, 1.3f, -57), Vector3.forward, 6, out var wall, false, false);
                You.Place(new Vector3(pier, 0, -62), 0); yield return Play(1); Empty(20); int was = BloodMarks.Walls;
                var slide = Someone(new Vector3(pier, 0, wall.Point.z - 0.75f), 180, 5); yield return Play(0.5f); fallAs = Falling.Slide; Shot1(slide, BodyParts.Part.Chest, 0, 500);
                if (!slide.Down) KnockDown(slide);
                for (int i = 0; i < 3; i++) { yield return Play(i == 0 ? 0.5f : i == 1 ? 0.8f : 3); Look(new Vector3(pier - 1.7f, 1.4f, wall.Point.z - 2.8f), new Vector3(pier, 0.8f, wall.Point.z), 45); yield return Still("1037-slide-" + i); }
                Check("blood lands on the wall", BloodMarks.Walls > was, (BloodMarks.Walls - was) + " marks, wall at z " + wall.Point.z.ToString("0.0") + ", x " + pier.ToString("0.0"));
                was = BloodMarks.Walls; You.Place(new Vector3(-10, 0, -65.5f), 0); yield return Play(0.8f); Empty(20);
                var hood = Someone(new Vector3(-8.7f, 0, -61.8f), 180, 5); yield return Play(0.5f); Shot1(hood, BodyParts.Part.Chest, 0, 500, 2);
                yield return Play(0.6f); Look(new Vector3(-6.6f, 1.6f, -64), new Vector3(-9, 0.7f, -61), 48); yield return Still("1038-car-0"); yield return Play(3); yield return Still("1038-car-1");
                // Down the side of it, the way the approved picture shows it.
                int doorWas = BloodMarks.Walls; You.Place(new Vector3(-11.4f, 0, -67.5f), 0); yield return Play(0.8f);
                var door = Someone(new Vector3(-10.6f, 0, -61.8f), 180, 5); yield return Play(0.5f); fallAs = Falling.Slide; Shot1(door, BodyParts.Part.Chest, 0, 500); if (!door.Down) KnockDown(door);
                for (int i = 0; i < 2; i++) { yield return Play(i == 0 ? 0.8f : 3); Look(new Vector3(-9.2f, 1.25f, -64.4f), new Vector3(-10.5f, 0.65f, -61), 46); yield return Still("1038b-door-" + i); }
                Check("and down a car door", BloodMarks.Walls > doorWas && BodyParts.Of(door.Body).Chest.z > -62.4f, (BloodMarks.Walls - doorWas) + " marks, chest at " + BodyParts.Of(door.Body).Chest);
                Check("blood lands on the car", BloodMarks.Walls > was, (BloodMarks.Walls - was) + " marks");
            }
            if (OnlyShots == "carblood") { yield return WallAndCar(); goto done; }

            // Hands on guns.
            aimOn = true; yield return Play(1);
            var y = You.transform; Vector3 hands = y.position + Vector3.up * 1.38f + y.forward * 0.42f;
            Look(hands + y.right * 0.75f + y.forward * 0.35f + Vector3.up * 0.12f, hands, 32); yield return Still("1020-hands-pistol");
            Look(hands - y.right * 0.75f + y.forward * 0.3f, hands, 32); yield return Still("1021-hands-pistol-left");
            Save.gun = 4; mag = -1; yield return Play(1);
            Look(hands + y.right * 0.85f + y.forward * 0.3f, hands + y.forward * 0.05f, 40); yield return Still("1022-hands-rifle");
            Look(hands - y.right * 0.85f + y.forward * 0.4f - Vector3.up * 0.1f, hands + y.forward * 0.08f, 40); yield return Still("1023-hands-rifle-left");
            Save.gun = 0; mag = -1; aimOn = false;

            // Arm: the gun drops, then the other hand comes up.
            var one = Someone(new Vector3(-17, 0, -62), 270, 6); yield return Play(0.6f);
            Shot1(one, BodyParts.Part.Arm, 1, 12);
            Check("an arm hit makes them drop the gun", one.Held == null && one.ArmHurt == 1, "side " + one.ArmHurt);
            yield return Play(0.55f); At(one, 1.4f, 2.1f, 1.5f, 1.05f); yield return Still("1024-arm-dropped");
            one.NextShot = Time.time + 999; yield return Play(2.8f); one.LastShot = Time.time; one.Saw = true; yield return Play(0.3f);
            Check("they switch hands", one.Held != null && one.Held.GetComponent<GunHold>().Hand.name == "Fist.L", one.Held == null ? "nothing in hand" : one.Held.GetComponent<GunHold>().Hand.name);
            At(one, -1.2f, 2.1f, 1.5f, 1.15f); yield return Still("1025-arm-left-hand"); Remove(one); foes.Remove(one);

            // Leg: down on a knee, then limping.
            var two = Someone(new Vector3(-17, 0, -62), 270, 6); two.Posted = false; yield return Play(0.5f);
            Shot1(two, BodyParts.Part.Leg, 1, 10); yield return Play(1);
            float low = two.Body.transform.position.y; At(two, 2.2f, 0.9f, 1.1f, 0.6f); yield return Still("1026-leg-knee");
            yield return Play(1.4f); two.StaggerUntil = 0; var limpFrom = two.Pos; two.NextShot = Time.time + 999;
            for (int i = 0; i < 3; i++) { float end = Time.time + 0.34f; while (Time.time < end) { Save.wanted = 0; alarmAt = lastShotAt = Time.time; Step(two, Vector3.forward * -1, 1.2f, Time.deltaTime, false); two.Body.transform.rotation = Quaternion.Euler(0, 180, 0); two.Body.Play("walk", false, true); yield return null; two.Body.transform.rotation = Quaternion.Euler(0, 180, 0); } At(two, 2.4f, 0.3f, 1.1f, 0.85f); yield return Still("1027-limp-" + i); }
            Remove(two); foes.Remove(two);

            // Chest: staggering, holding it.
            var three = Someone(new Vector3(-17, 0, -62), 270, 5); yield return Play(0.5f);
            Shot1(three, BodyParts.Part.Chest, 0, 25); yield return Play(0.9f); At(three, 1.3f, 2f, 1.4f, 1.05f); yield return Still("1028-chest-clutch"); Remove(three); foes.Remove(three);

            // The last moments.
            Foe four = null;
            foreach (var (how, name) in new[] { (Ending.Crawl, "1029-crawl"), (Ending.Beg, "1030-beg"), (Ending.GiveUp, "1031-give-up"), (Ending.Reach, "1032-reach") })
            {
                four = Someone(new Vector3(-17, 0, -62), 270, 5); yield return Play(0.5f);
                lastShotFrom = You.transform.position + Vector3.up * 1.4f; lastShotPower = 1; hitSide = 0;
                Linger(four, how, how == Ending.Beg ? BodyParts.Part.Chest : BodyParts.Part.Leg, BodyParts.Of(four.Body).Chest);
                Check(name + ": out of the fight but still there", !four.Active && four.Alive, four.Last.ToString());
                yield return Play(how == Ending.Crawl ? 6 : how == Ending.Reach ? 0.9f : 2.2f);
                if (how == Ending.Crawl) At(four, 2.4f, 0.6f, 1.3f, 0.2f, 50); else At(four, 1.3f, 2.3f, 1.25f, 0.6f); yield return Still(name);
                if (how == Ending.Crawl) { At(four, 1.6f, -2.4f, 1.9f, 0.1f, 60); yield return Still("1029b-crawl-trail"); }
                if (how == Ending.Reach) { four.LastShots = 5; for (int i = 0; i < 160 && four.Held == null && four.Last != Ending.None; i++) yield return Play(0.1f); Check("they get to the gun", four.Held != null, "armed " + (four.Held != null)); four.NextShot = Time.time + 99; four.LastUntil = Time.time + 99; yield return Play(1.4f); At(four, 1.2f, 2.2f, 1.1f, 0.6f); yield return Still("1033-reached"); }
                Remove(four); foes.Remove(four);
            }

            // Every way of falling, three moments each.
            foreach (var (how, name) in new[] { (Falling.Limp, "blown"), (Falling.Stagger, "stagger"), (Falling.Knees, "knees") })
            {
                var f = Someone(new Vector3(-17, 0, -62), 270, 5); yield return Play(0.5f); fallAs = how; var spot = f.Pos;
                Shot1(f, BodyParts.Part.Chest, 0, 500, how == Falling.Limp ? 2.1f : 1);
                if (!f.Down) { Note("INFO  " + name + " lingered"); KnockDown(f); }
                for (int i = 0; i < 3; i++) { yield return Play(i == 0 ? 0.45f : i == 1 ? 0.75f : 2.2f); Look(spot + new Vector3(0.4f, 1.3f, -3.4f), spot + new Vector3(0.7f, 0.6f, 0), 48); yield return Still("1034-" + name + "-" + i); }
                Check(name + ": ends up on the ground", f.Body.Limp && BodyParts.Of(f.Body).Chest.y - f.Pos.y < 0.55f, "chest " + (BodyParts.Of(f.Body).Chest.y - f.Pos.y).ToString("0.00") + " m up"); Remove(f); foes.Remove(f);
            }
            var head = Someone(new Vector3(-17, 0, -62), 270, 5); yield return Play(0.5f); Shot1(head, BodyParts.Part.Head, 0, 5);
            Check("a head shot ends it", head.Down, "health " + head.Hp); yield return Play(0.4f); Look(new Vector3(-16.6f, 1.3f, -65.4f), new Vector3(-16.6f, 0.6f, -62), 48); yield return Still("1035-head-0"); yield return Play(2); yield return Still("1035-head-1"); Check("nobody dies sitting up", BodyParts.Of(head.Body).Chest.y - head.Pos.y < 0.55f, "chest " + (BodyParts.Of(head.Body).Chest.y - head.Pos.y).ToString("0.00") + " m up");
            var hat = Someone(new Vector3(-17, 0, -60), 270, 5); hat.Helmet = ArmyKit.Hat(hat.Body, ArmyKit.Helmet); yield return Play(0.5f); Shot1(hat, BodyParts.Part.Head, 0, 40);
            Check("a helmet stops one weak round", !hat.Down && hat.Helmet == null, "health " + hat.Hp); yield return Play(0.25f); At(hat, 1.4f, 1.8f, 1.7f, 1.4f); yield return Still("1036-helmet"); Remove(hat); foes.Remove(hat);

            yield return WallAndCar();

            // Footprints, then yours: limping and bleeding.
            BloodMarks.Puddle(new Vector3(-17, 0, -62), 1.2f); You.Place(new Vector3(-17, 0, -62), 270); BloodFeet.On(You.Look); yield return Play(0.3f);
            for (int i = 0; i < 12; i++) { You.transform.position += Vector3.left * 0.66f; yield return null; yield return null; }
            Look(new Vector3(-20, 1.7f, -64.6f), new Vector3(-21, 0, -62), 50); yield return Still("1039-footprints");
            keepGun = false; gunOut = true; lastShotFrom = You.transform.position + new Vector3(6, 1.3f, 0); lastShotPower = 1; hitPart = BodyParts.Part.Leg; hitSide = 1; Hurt(10, You.transform.position + Vector3.up * 0.7f); yield return null;
            Check("a leg hit makes you limp", yourLimp > 6 && You.Look.GetComponent<WoundPose>().Limp > 0.5f, "limp " + yourLimp.ToString("0.0")); yield return Play(0.3f);

            // Bystanders.
            You.Place(new Vector3(-22, 0, -62), 90); Rig.Mode = CameraRig.View.Overview; Rig.ShoulderFrom(90); Rig.Snap();
            foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (a.GetComponent<Stroller>() != null) a.gameObject.SetActive(false);
            var crowd = new List<Avatar>();
            for (int i = 0; i < 8; i++)
            {
                var a = Avatar.Spawn(Town.transform, Avatar.Bodies[i % Avatar.Bodies.Length].model, i % 6, i % 8, i, i % 5, "Tour stroller"); var p = new Vector3(-19 + i * 3.2f, 0, i % 2 == 0 ? -57.4f : -66.6f);
                a.gameObject.AddComponent<Stroller>().Set(a, p, p + Vector3.right * 12, 0, false, 1.2f); a.transform.position = p; crowd.Add(a);
            }
            yield return null; yield return null; alarmAt = -99; Alarm(You.transform.position + Vector3.up);
            int scared = 0; var doing = new StringBuilder(); foreach (var a in crowd) if (a.TryGetComponent<Scared>(out var s)) { scared++; doing.Append(s.Now).Append(' '); }
            Check("people nearby react", scared >= 7, scared + " of 8: " + doing);
            yield return Play(1.2f); Look(new Vector3(-24, 2.4f, -62), new Vector3(-10, 0.8f, -61.5f), 55); yield return Still("1040-bystanders");
            foreach (var (what, name) in new[] { (Scared.Doing.Film, "1041-film"), (Scared.Doing.Freeze, "1042-cower") })
            {
                var a = crowd[what == Scared.Doing.Film ? 0 : 1]; a.transform.position = new Vector3(-15, 0, -62); Scared.Start(a, what, new Vector3(-22, 0, -62), default, 30); yield return Play(1.4f);
                Look(a.transform.position + new Vector3(-2.1f, 1.45f, -1.2f), a.transform.position + Vector3.up * 0.85f); yield return Still(name); a.gameObject.SetActive(false);
            }
            var hit = crowd[4]; alarmAt = -99; Alarm(You.transform.position); yield return Play(0.2f); hit.transform.position = new Vector3(-16, 0, -61); if (!street.Contains(hit)) street.Add(hit); yield return null;
            bool found = PasserbyRay(You.transform.position + Vector3.up * 1.2f, (hit.transform.position - You.transform.position).normalized, 30, out _, out var got);
            Check("a stranger in the way gets hit", found && got == hit, "found " + found);
            DropPasserby(hit, hit.transform.position + Vector3.up * 1.2f, Vector3.right, 1); int wanted = Save.wanted; Check("and the police come", wanted >= 2, "wanted " + wanted);
            yield return Play(2.5f); Save.wanted = 0;
            foreach (var a in crowd) if (a != null) Destroy(a.gameObject);

            // Afterward.
            ClearFoes(); gunOut = false; dead.Clear(); Corpse.Near(new Vector3(-14, 0, -61), 12, dead);
            Check("the bodies are still there", dead.Count >= 2, dead.Count + "");
            if (dead.Count > 0)
            {
                SetScene(); yield return null; keepGun = false;
                for (int i = 0; i < 25; i++) { alarmAt = -99; yield return null; }
                Look(scene.At + new Vector3(-9, 3.2f, -6.5f), scene.At + new Vector3(1, 0.6f, 0), 58); yield return Still("1043-aftermath");
                if (scene != null && scene.Van != null) { var v = scene.Van.transform; Look(v.position + v.right * 4.5f + v.forward * 3 + Vector3.up * 1.7f, v.position + Vector3.up, 50); yield return Still("1044-ambulance"); }
                Check("cruiser and ambulance there", scene.Cruiser != null && scene.Van != null, "cruiser " + (scene.Cruiser != null) + ", ambulance " + (scene.Van != null));
                ClearScene();
            }

            // The last one, slowly.
            keepGun = true; gunOut = true; You.Place(me, 90); Rig.Mode = CameraRig.View.Overview; Rig.ShoulderFrom(90); Rig.Snap(); yield return Play(0.6f);
            var a1 = Someone(new Vector3(-14, 0, -62), 270); var a2 = Someone(new Vector3(-13, 0, -64), 270); yield return Play(0.4f);
            yourShot = true; Shot1(a1, BodyParts.Part.Head, 0, 100); bool early = slowUntil > 0; Shot1(a2, BodyParts.Part.Head, 0, 100); yourShot = false;
            Check("only the last one falls slowly", !early && slowUntil > 0 && Mathf.Abs(Time.timeScale - SlowBy) < 0.01f, "first " + early + ", speed " + Time.timeScale);
            float until = Time.realtimeSinceStartup + 20; while (slowUntil > 0 && Time.realtimeSinceStartup < until) yield return null;
            Check("and time goes back to normal", Time.timeScale == 1 && Mathf.Abs(Time.fixedDeltaTime - stepWas) < 0.001f, "speed " + Time.timeScale + ", step " + Time.fixedDeltaTime);
            aimOn = true; yield return Play(0.6f); yield return Still("1045-buttons");

            done:
            ClearFoes(); gunOut = false; aimOn = false; tourSure = false; if (car != null) Destroy(car.gameObject); PocketPet.Surf.Wet = 0; Time.captureDeltaTime = 0;
            Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors));
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
            Application.logMessageReceived -= hook;
        }
    }
}
