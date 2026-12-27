using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "fists" (pictures 1400-1439) and "eyesfists" (1440-1459, through your own eyes): every punch as it
    /// lands, blocks, shoves, grabs and throws, things to swing, bumping into people, black eyes, giving up, being
    /// knocked out on both sides. Report: fists-report.txt.
    public partial class Life
    {
        IEnumerator FistShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; bool eyes = OnlyShots == "eyesfists";
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "fists-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            bool healthy = true;
            void Hold() { if (healthy) Save.hp = 100; Save.wanted = 0; fistUpUntil = Time.time + 9; }
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;      // the town is only drawn for the pictures: many times faster on the test machine
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            void Side(Vector3 from, float aim, float fov = 42) { var p = You.transform.position + You.transform.forward * 0.5f; Look(p + You.transform.rotation * from, p + Vector3.up * aim, fov); }
            void Back(float yaw) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }
            void Stand(Vector3 p, float yaw) { LeaveCover(); You.ResetAll(); You.Place(p, yaw); Back(yaw); }
            void Empty(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }
            var made = new List<Avatar>();
            Avatar Man(Vector3 at, float yaw, int look) { var a = Avatar.Spawn(Town.transform, look % 2 == 0 ? "Casual_Male" : "Casual2_Female", 1 + look % 4, look % 6, look * 3 % 8, look % 5, "Test person"); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); made.Add(a); return a; }
            void Clean() { foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); brawls.Clear(); collar = null; Mine.Take(null); foreach (var a in made) if (a != null) Destroy(a.gameObject); made.Clear(); reelUntil = 0; yourPush = Vector3.zero; fistMove = FistHands.Move.None; fistWind = 1; fistBlock = false; }

            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 15 * 60; Save.hp = 100; Save.wanted = 0; Save.combos = 7; Save.eyeBruise = 0; CameraRig.ThirdPerson = !eyes; Rig.Bounds = Town.CamBounds;
            Vector3 street = new Vector3(-22, 0, -60.6f), alley = new Vector3(14.4f, 0, -71.5f); int n0 = eyes ? 1440 : 1400;
            Stand(street, 90); yield return Play(3); Empty(30);

            // Every move against somebody who stands there and takes it.
            var moves = new[] { FistHands.Move.Jab, FistHands.Move.Cross, FistHands.Move.HookLeft, FistHands.Move.HookRight, FistHands.Move.Uppercut, FistHands.Move.Body, FistHands.Move.Shove };
            foreach (var m in moves)
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(1.05f, 0, 0), 270, 2); yield return Play(0.3f); Empty(0); fistsOn = true; var b = StartBrawl(a, false, true); b.NextAt = Time.time + 99; b.Temper = 1; b.Skill = 0; yield return Play(0.7f);
                if (m == FistHands.Move.Jab) { if (eyes) yield return Still("1440-guard"); else { Side(new Vector3(1.9f, 1.5f, 0.1f), 1.25f); yield return Still("1400-guard"); Back(90); yield return Play(0.2f); yield return Still("1401-buttons"); } }
                float hp = b.Hp; StartPunch(m); for (int i = 0; i < 40 && !fistDone; i++) { Hold(); yield return null; }
                if (!eyes) Side(new Vector3(1.75f, 1.5f, 0.15f), 1.3f, 38); yield return Still((n0 + 2) + "-" + m.ToString().ToLower()); if (!eyes) Back(90);
                Check(m + " lands", b.Hp < hp, (hp - b.Hp).ToString("0.0") + " damage, " + Flat(b.Pos - You.transform.position).magnitude.ToString("0.00") + " m apart"); yield return Play(0.25f);
                if (m == FistHands.Move.HookLeft || m == FistHands.Move.Shove) { if (!eyes) Side(new Vector3(1.9f, 1.5f, 0.4f), 1.2f); yield return Still((n0 + 3) + "-after-" + m.ToString().ToLower()); if (!eyes) Back(90); }
            }

            // Your block, their punch.
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(1.05f, 0, 0), 270, 3); yield return Play(0.3f); fistsOn = true; var b = StartBrawl(a, false, true); b.Temper = 1; b.NextAt = Time.time + 99; fistBlock = true; yield return Play(0.6f); healthy = false; Save.hp = 100;
                b.Left = 1; NextSwing(b); b.Now = Scuffle.Do.Swing; b.Move = FistHands.Move.Cross; for (int i = 0; i < 60 && !b.Landed; i++) { Save.wanted = 0; yield return null; }
                if (!eyes) Side(new Vector3(1.75f, 1.5f, 0.1f), 1.3f, 38); yield return Still((n0 + 4) + "-your-block"); if (!eyes) Back(90); Check("a block takes most of it", Save.hp > 97, Save.hp.ToString("0")); fistBlock = false; yield return Play(0.5f);
                Save.hp = 100; b.Left = 1; b.Now = Scuffle.Do.Square; NextSwing(b); b.Now = Scuffle.Do.Swing; b.Move = FistHands.Move.HookRight; for (int i = 0; i < 60 && !b.Landed; i++) { Save.wanted = 0; yield return null; } yield return null; yield return null;
                if (!eyes) Side(new Vector3(1.75f, 1.5f, 0.1f), 1.3f, 38); yield return Still((n0 + 5) + "-you-get-hit"); if (!eyes) Back(90); Check("an open guard hurts", Save.hp < 97, Save.hp.ToString("0")); healthy = true;
            }

            // By the shirt, and away with them.
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(1.0f, 0, 0), 270, 4); yield return Play(0.3f); fistsOn = true; var b = StartBrawl(a, false, true); b.Temper = 1; b.Skill = 0; b.NextAt = Time.time + 99; yield return Play(0.6f); PressCollar(); yield return Play(0.6f);
                Check("you've got them by the shirt", collar == b, b.Now.ToString()); if (!eyes) Side(new Vector3(1.75f, 1.5f, 0.1f), 1.25f, 38); yield return Still((n0 + 6) + "-by-the-shirt"); if (!eyes) Back(90);
                Throw(); yield return Play(0.34f); if (!eyes) Side(new Vector3(2.4f, 1.7f, -1.2f), 0.9f, 50); yield return Still((n0 + 7) + "-throw"); yield return Play(0.45f); yield return Still((n0 + 7) + "-throw-2"); if (!eyes) Back(90);
                Check("thrown off their feet", a.Limp || b.Now == Scuffle.Do.Floor, b.Now.ToString()); yield return Until(() => b.Now != Scuffle.Do.Floor && b.Now != Scuffle.Do.Fly, 7); yield return Play(1.5f); Check("and back up again", !a.Limp && b.Up, b.Now + ", " + a.transform.position.ToString("0.0")); if (!eyes) Side(new Vector3(2.4f, 1.6f, -0.4f), 1, 50); yield return Still((n0 + 8) + "-back-up"); if (!eyes) Back(90);
            }

            // Things to swing.
            for (int k = 0; k < Makeshift.All.Length; k++)
            {
                Clean(); Stand(street, 90); fistsOn = true; var s = Makeshift.Make(Town.transform, k); s.Lay(street + new Vector3(0.7f, 0, 0), 30 + k * 20); yield return Play(0.6f);
                if (k == 0) { if (!eyes) Side(new Vector3(1.6f, 1.6f, -0.2f), 0.2f, 45); yield return Still((n0 + 9) + "-on-the-ground"); if (!eyes) Back(90); Check("offered to pick up", scrapNear == s); PickUpScrap(); yield return Play(0.9f); Check("picked up", Mine.Held == s); if (Mine.Held != s) Mine.Take(s); } else Mine.Take(s);
                yield return Play(0.5f); if (!eyes) Side(new Vector3(1.3f, 1.5f, 1.3f), 1.2f, 38); if (!eyes || k < 2) yield return Still((n0 + 10) + "-" + s.Kind.Key); if (!eyes) Back(90);
                if (eyes && k > 1) continue;
                var a = Man(street + new Vector3(1.2f, 0, 0), 270, 5 + k); yield return Play(0.2f); var b = StartBrawl(a, false, true); b.NextAt = Time.time + 99; b.Temper = 1; b.Hp = b.Full = 100; int left = s.Left; float hp = b.Hp;
                StartPunch(k % 2 == 0 ? FistHands.Move.Swing : FistHands.Move.Overhead); for (int i = 0; i < 40 && !fistDone; i++) { Hold(); yield return null; } if (!eyes) Side(new Vector3(1.9f, 1.6f, 0), 1.25f, 42); yield return Still((n0 + 11) + "-swing-" + s.Kind.Key); if (!eyes) Back(90);
                Check(s.Kind.Key + " connects", b.Hp < hp, (hp - b.Hp).ToString("0")); if (s != null && !s.Spent) { s.Left = 1; b.Hp = 100; b.Now = Scuffle.Do.Square; yield return Play(0.9f); StartPunch(FistHands.Move.Overhead); for (int i = 0; i < 60 && !fistDone; i++) { Hold(); yield return null; } }
                yield return Play(0.1f); Check(s == null || s.Kind.Key == null ? "it broke" : s.Kind.Key + " breaks when it's done", Mine.Held == null); if (k == 0 || k == 6) yield return Still((n0 + 12) + "-broken-" + k);
            }

            // A real one, start to finish: you against somebody who can fight.
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(2.2f, 0, 0), 270, 6); yield return Play(0.3f); fistsOn = true; var b = StartBrawl(a, true); b.Temper = 1; b.Skill = 0.6f; b.Hp = b.Full = 90; healthy = false; Save.hp = 100; float t0 = Time.time, nextHit = 0; int shots = 0, swings = 0; var was = Scuffle.Do.Square;
                while (Time.time - t0 < 40 && !b.Beaten && brawls.Contains(b))
                {
                    Save.wanted = 0; Save.hp = Mathf.Max(Save.hp, 45); if (b.Now == Scuffle.Do.Swing && was != b.Now) swings++; was = b.Now; fistBlock = b.Now == Scuffle.Do.Swing && !b.Landed && shots % 2 == 0;
                    if (Time.time > nextHit && !fistBlock) { nextHit = Time.time + 0.55f; PressPunch(true); yield return null; PressPunch(false); }
                    if (!eyes && Time.time - t0 > 1.5f + shots * 2.2f && shots < 4) { yield return Still("1413-fight-" + shots++); }
                    yield return null;
                }
                Check("they fight back", swings > 1, swings + " swings"); Check("they end up on the ground", b.Beaten, b.Now + " with " + b.Hp.ToString("0") + " after " + (Time.time - t0).ToString("0.0") + " s"); fistBlock = false; healthy = true; yield return Play(1.6f);
                if (!eyes) { var p = BodyParts.Of(a).Chest; Look(p + new Vector3(-1.4f, 1.6f, 1.6f), p, 45); } yield return Still((n0 + 14) + "-knocked-out"); if (!eyes) Back(90); Check("a black eye", a.GetComponent<Bruise>() != null && a.GetComponent<Bruise>().Dark > 0.3f);
                b.UpAt = Time.time; You.Place(street - new Vector3(6, 0, 0), 90); yield return Until(() => !a.Limp && a.Current != "standup", 6); yield return Play(1); Check("they get up again later", !a.Limp && a.isActiveAndEnabled, a.Current); if (!eyes) { var p = a.transform.position; Look(p + a.transform.rotation * new Vector3(0.5f, 1.6f, 2.2f), p + Vector3.up * 1.1f, 40); } yield return Still((n0 + 15) + "-holding-their-jaw"); if (!eyes) Back(90);
            }

            // Somebody with no stomach for it.
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(1.1f, 0, 0), 270, 7); yield return Play(0.3f); fistsOn = true; var b = StartBrawl(a, false, true); b.Temper = 0; b.NextAt = Time.time + 99; b.Skill = 0; for (int i = 0; i < 12 && b.Now != Scuffle.Do.Quit; i++) { StartPunch(FistHands.Move.HookRight); yield return Play(0.75f); }
                Check("some give up", b.Now == Scuffle.Do.Quit, b.Now.ToString()); yield return Play(0.6f); if (!eyes) Side(new Vector3(1.8f, 1.6f, -0.2f), 1.2f, 45); yield return Still((n0 + 16) + "-gives-up"); if (!eyes) Back(90); yield return Play(4.5f); Check("and leave", !brawls.Contains(b));
            }

            if (!eyes)
            {
                // Walking into people.
                Clean(); fistsOn = false; Stand(street, 90); var a = Man(street + new Vector3(0.6f, 0, 0), 270, 8); yield return Play(0.4f); bumps.Clear(); Bump(a, Vector3.right * 2); yield return Play(0.4f); Side(new Vector3(1.8f, 1.6f, -0.3f), 1.25f, 45); yield return Still("1417-bump-once"); Back(90);
                Check("once is a grumble, unless they're trouble", BrawlOf(a) == null || Nature(a, 1) >= 0.93f, "temper " + Nature(a, 1).ToString("0.00")); if (BrawlOf(a) == null) { yield return Play(1.4f); Bump(a, Vector3.right * 2); yield return Play(0.33f); Side(new Vector3(1.8f, 1.6f, -0.3f), 1.25f, 45); yield return Still("1418-bump-twice"); Back(90); Check("twice and they shove you", BrawlOf(a) != null, ""); yield return Play(1); }
                Clean(); fistsOn = false; Stand(street, 90); a = Man(street + new Vector3(1.6f, 0, 0), 270, 9); yield return Play(0.3f); bumps.Clear(); var from = You.transform.position; for (int i = 0; i < 60 && bumps.Count == 0; i++) { You.transform.position += Vector3.right * 2.4f / 30; Hold(); yield return null; } Check("walking into somebody counts as a bump", bumps.Count > 0, (You.transform.position - from).ToString("0.0"));

                // People watching.
                Clean(); Stand(street, 90); yield return Play(0.3f); for (int i = 0; i < 7; i++) Man(street + Quaternion.Euler(0, i * 51, 0) * new Vector3(0, 0, 5.5f) * (i % 2 == 0 ? 0.8f : 1), i * 40, 10 + i).gameObject.AddComponent<Stroller>().enabled = false; a = Man(street + new Vector3(1.2f, 0, 0), 270, 21); yield return Play(0.3f); var c = StartBrawl(a, true); c.Temper = 1; yield return Play(1.6f);
                int looking = 0; foreach (var m in made) if (m != a && Scared.On(m)) looking++; Check("people stop to watch", looking > 1, looking + " of 7"); yield return Still("1419-crowd");

                // Close up: a black eye, and yours fading.
                Clean(); Stand(street, 90); a = Man(street + new Vector3(2, 0, 0), 270, 12); yield return Play(0.4f); Bruise.On(a).Set(1); yield return Play(0.1f); var head = BodyParts.Of(a).Head; Look(head + a.transform.rotation * new Vector3(-0.12f, 0.03f, 0.62f), head, 30); yield return Still("1420-black-eye"); Back(90);

                // The gym bag.
                Clean(); var bag = Town.Fit.Make(Town.transform, "punchBag", street + new Vector3(1.0f, 0, 0), 180, new Vector3(0.42f, 3.5f, 0.42f), 3); var sway = bag.AddComponent<BagSway>(); yield return Play(0.4f); fistsOn = true; float xp = Save.skills[(int)Skill.Fighting]; StartPunch(FistHands.Move.HookRight); yield return Play(0.45f); Side(new Vector3(2.1f, 1.5f, 0), 1.4f, 50); yield return Still("1421-bag"); Back(90); Check("the bag teaches you", Save.skills[(int)Skill.Fighting] > xp); Destroy(bag);
                for (int i = 0; i < 9; i++) Save.skills[i] = 40 + i * 60; Hud.ShowSkills(); yield return Play(0.5f); yield return Still("1422-skills"); Hud.CloseModal(); yield return Play(0.3f);

                // Things lying by the dumpsters.
                int near = 0; foreach (var bin in Town.Dumpsters) { Stand(Flat(bin) + new Vector3(4, 0, 0), 270); scrapClock = 0; yield return Play(0.6f); if (scraps.Count > 0) { near++; if (near == 1) { var s = scraps[0].it; Look(s.transform.position + new Vector3(1.6f, 1.4f, -1.2f), s.transform.position, 45); yield return Still("1423-by-the-dumpster"); Back(270); } } if (near > 2) break; } Check("there's something by the dumpsters", near > 0, near + " found, " + Town.Dumpsters.Count + " dumpsters");
            }

            // Your turn on the ground.
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(1.0f, 0, 0), 270, 14); yield return Play(0.3f); fistsOn = true; var b = StartBrawl(a, true); b.Skill = 1; b.Temper = 1; healthy = false; tourDies = true; Save.hp = 6; for (int i = 0; i < 300 && !dying; i++) { Save.wanted = 0; yield return null; }
                Check("they can knock you out", dying); for (float t = 0; t < 1.1f; t += Time.deltaTime) yield return null; if (!eyes) { var p = You.transform.position; Look(p + new Vector3(-1.5f, 1.9f, 2.2f), p + Vector3.up * 0.4f, 50); } yield return Still((n0 + 18) + "-out-cold"); if (!eyes) Back(90);
                for (int i = 0; i < 300 && dying; i++) yield return null; for (float t = 0; t < 2.4f; t += Time.deltaTime) yield return null; tourDies = false; healthy = true;
                Check("and you wake up where you fell", !dying && !You.Look.Limp && Save.hp > 20, "health " + Save.hp.ToString("0") + ", " + You.transform.position.ToString("0.0")); yield return Still((n0 + 19) + "-awake");
            }

            Clean(); Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
