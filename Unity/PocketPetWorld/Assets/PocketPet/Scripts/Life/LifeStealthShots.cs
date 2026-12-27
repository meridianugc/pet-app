using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "stealth" (pictures 1060-1089): the knives, every takedown, the choke hold, the struggle, silencers,
    /// getting noticed, bottles and whistles, moving bodies and who calls the police. Report: stealth-report.txt.
    public partial class Life
    {
        IEnumerator StealthShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "stealth-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            bool keepWanted = false;
            void Hold() { if (!keepWanted) Save.wanted = 0; Save.hp = 100; lastShotAt = Time.time; }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov = 42)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            }
            // Beside whoever is standing where you're looking: right, up and ahead of them.
            void Round(Vector3 p, float yaw, Vector3 from, float aim, float fov = 42) { var q = Quaternion.Euler(0, yaw, 0); Look(p + q * from, p + Vector3.up * aim, fov); }
            void Stand(Vector3 p, float yaw) { LeaveCover(); You.ResetAll(); You.Place(p, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }
            void Empty(float reach)
            {
                foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None))
                    if (a != You.Look && !foes.Exists(f => f.Body == a) && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false);
            }
            Foe Guard(Vector3 at, float yaw, bool calm = true)
            {
                var f = SpawnFoe(0, at, 5, 60, false); f.Raid = false; f.NextShot = Time.time + 9999; f.Posted = true; f.Post = at;
                if (calm) { MakeCalm(f, at); f.RoundAt = Time.time + 9999; } else { f.Think = Time.time + 9999; f.Strafe = 0; }
                f.Body.transform.rotation = Quaternion.Euler(0, yaw, 0); return f;
            }
            // Off the ground at the shoulders, and your hands are on them.
            void DragCheck(Avatar who, string when = "")
            {
                Transform l = null, r = null; foreach (var t in who.Body.GetComponentsInChildren<Transform>()) { if (t.name == "UpperArm.L") l = t; else if (t.name == "UpperArm.R") r = t; }
                float high = (l.position.y + r.position.y) / 2 - You.transform.position.y; var k = KnifeHands.On(You.Look); float off = 9;
                foreach (var a in new[] { l, r }) off = Mathf.Min(off, (a.position - k.RightFist.position).magnitude);
                Check(when + "the shoulders are off the ground and in your hands", high > 0.35f && high < 1.05f && off < 0.17f, high.ToString("0.00") + " m up, hand " + off.ToString("0.00") + " m away");
            }
            void At2(Foe f) => Round(f.Pos, f.Body.transform.eulerAngles.y, new Vector3(0.8f, 1.6f, 2.4f), 1);
            void Clean() { LetGoOf(); ClearFoes(); callers.Clear(); foreach (var c in UnityEngine.Object.FindObjectsByType<Corpse>(FindObjectsSortMode.None)) Destroy(c.gameObject); firing = false; Save.wanted = 0; }
            IEnumerator Grabbed(float t) { yield return Until(() => grab == null || grab.T >= t, 6); }

            Time.captureDeltaTime = 1 / 15f;
            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 18.3f * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.ammo = new[] { 900, 900, 300, 900 };
            Save.armorKind = 0; Save.armor = 0; Save.hp = 100; Save.wanted = 0; Save.bloodOn = 0; Save.silenced.Clear(); Save.trunkBodies = 0;
            Save.knives.Clear(); for (int i = 0; i < Knives.All.Length; i++) Save.knives.Add(i); Save.knife = 1; Save.gun = 0;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0; PocketPet.Surf.Wet = 1;
            Vector3 street = new Vector3(-22, 0, -62), alley = new Vector3(14.4f, 0, -71.5f);

            Car car = null; if (OnlyShots == "drag") { Stand(alley, 180); yield return Play(3); for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { Hold(); yield return null; } goto bodies; }

            // The four knives, in your hand.
            Stand(street, 90); yield return Play(3); gunOut = true; knifeOut = true; yield return Play(1); Empty(40);
            for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { Hold(); yield return null; }
            for (int k = 0; k < Knives.All.Length; k++)
            {
                Save.knife = k; yield return Play(0.8f); var hand = KnifeHands.On(You.Look).RightFist.position;
                Round(hand, 90, new Vector3(0.62f, 0.14f, 0.42f), 0, 34); yield return Still("1060-" + Knives.All[k].Key); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap();
            }
            Save.knife = 1; yield return Play(0.6f); Check("a knife is in your hand", KnifeHands.On(You.Look).Knife != null, "out " + knifeOut);

            // Slash, back again, stab and block.
            foreach (var (how, name) in new[] { (KnifeHands.Move.Slash, "slash"), (KnifeHands.Move.Back, "back"), (KnifeHands.Move.Stab, "stab") })
                for (int i = 0; i < 3; i++)
                {
                    Swing(how); swingFor = 0.8f; swingDone = true; yield return Play(i == 0 ? 0.2f : i == 1 ? 0.37f : 0.54f);
                    Round(street, 90, new Vector3(1.0f, 1.55f, 2.1f), 1.2f); yield return Still("1061-" + name + "-" + i); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap(); You.transform.rotation = Quaternion.Euler(0, 90, 0); swingFrom = -9; yield return Play(0.4f);
                }
            blockHeld = true; yield return Play(0.6f); Round(street, 90, new Vector3(0.7f, 1.55f, 1.9f), 1.25f); yield return Still("1062-block"); blockHeld = false;

            // From behind, in the alley.
            foreach (var (kind, name) in new[] { (KnifeHands.Move.Cut, "1063-behind"), (KnifeHands.Move.Choke, "1064-choke") })
            {
                Clean(); Save.bloodOn = 0; Stand(alley, 180); gunOut = knifeOut = true; crouched = true; yield return Play(0.8f); Empty(40);
                var f = Guard(alley + new Vector3(0, 0, -1.2f), 180); yield return Play(0.4f);
                Check(name + ": they haven't noticed", f.Calm && takeFoe == f && takeKind == KnifeHands.Move.Cut, "wary " + f.Wary.ToString("0.00") + ", offered " + takeKind);
                if (kind == KnifeHands.Move.Cut) { Rig.Mode = CameraRig.View.Overview; yield return Still("1063-behind-ready"); PressKnife(); } else PressChoke();
                Check(name + ": starts", grab != null && grab.Kind == kind, grab == null ? "nothing" : grab.Kind.ToString());
                int i = 0;
                foreach (float t in kind == KnifeHands.Move.Cut ? new[] { 0.25f, 0.46f, 0.56f, 0.72f } : new[] { 0.2f, 0.5f, 0.85f })
                {
                    yield return Grabbed(t); if (grab == null) break;
                    Round(f.Pos, 180, new Vector3(-0.8f, 1.6f, 1.75f), 1.25f); yield return Still(name + "-" + i);
                    if (i == 1) { Round(f.Pos, 180, new Vector3(0.7f, 1.6f, 1.2f), 1.45f, 36); yield return Still(name + "-close"); }
                    i++;
                }
                yield return Until(() => grab == null, 5); yield return Play(1.5f);
                Round(f.Pos, 180, new Vector3(-0.7f, 1.9f, 2.4f), 0.4f, 50); yield return Still(name + "-after");
                Check(name + ": done, on the ground", f.Down && f.Body.Limp && grab == null, "down " + f.Down + ", limp " + f.Body.Limp);
                Check(name + ": nobody knows", Save.wanted == 0 && callers.Count == 0, "wanted " + Save.wanted + ", callers " + callers.Count);
                bool pool = f.Body.GetComponent<BloodPool>() != null; Check(name + (kind == KnifeHands.Move.Cut ? ": blood" : ": no blood"), pool == (kind == KnifeHands.Move.Cut), "pool " + pool + ", on you " + Save.bloodOn.ToString("0.00"));
            }

            // Round a corner and over the top, from cover against a car.
            Clean(); Save.bloodOn = 0; car = Car.Spawn(Town.transform, Car.Lineup[0], new Vector3(-10, 0, -60.2f), 90);
            Stand(new Vector3(-10.5f, 0, -62.2f), 0); gunOut = knifeOut = true; yield return Play(2.5f); Empty(40); PressCover(); yield return Play(0.8f);
            Check("in cover behind the car", inCover, "low " + (inCover && cover.Low) + ", deep " + (inCover ? cover.Deep.ToString("0.00") + ", top " + cover.Top.ToString("0.00") : ""));
            foreach (var (kind, name) in new[] { (KnifeHands.Move.Ribs, "1065-corner"), (KnifeHands.Move.Down, "1066-over") })
            {
                Clean(); Stand(new Vector3(-10.5f, 0, -62.4f), 0); gunOut = knifeOut = true; yield return Play(0.8f);
                var f = Guard(You.transform.position + Vector3.forward * 0.95f, 0); yield return Play(0.2f); f.Wary = 0; StartGrab(f, kind == KnifeHands.Move.Down ? KnifeHands.Move.Ribs : kind);
                if (grab != null) { grab.Kind = kind; if (kind == KnifeHands.Move.Down) KnifeHands.On(You.Look).Now = kind; }
                int i = 0;
                foreach (float t in new[] { 0.2f, 0.39f, 0.6f }) { yield return Grabbed(t); if (grab == null) break; Round(f.Pos, 0, new Vector3(1.5f, 1.6f, 1.3f), 1.2f); yield return Still(name + "-" + i++); }
                yield return Until(() => grab == null, 5); Check(name + ": done", f.Down, "down " + f.Down);
            }

            // They turn round first: the struggle, won and lost.
            foreach (bool win in new[] { true, false })
            {
                Clean(); Stand(street, 90); gunOut = knifeOut = true; yield return Play(0.8f); Empty(40);
                var f = Guard(street + Vector3.right * 1.1f, 270, false); yield return Play(0.1f); StartGrab(f, KnifeHands.Move.Struggle);
                for (int n = 0; n < 60 && grab != null; n++)
                {
                    if (win) grab.Power += 0.04f;
                    if (n == 6) { Round(street + Vector3.right * 0.5f, 90, new Vector3(1.9f, 1.55f, 0.1f), 1.25f); yield return Still(win ? "1067-struggle-winning" : "1068-struggle-losing"); }
                    Hold(); yield return null;
                }
                Check(win ? "you win the struggle" : "they shove you off", win ? f.Down : !f.Down && !f.Held_, "down " + f.Down);
            }

            // One of them pulls a knife.
            Clean(); Stand(street, 90); gunOut = knifeOut = true; yield return Play(0.6f);
            var stabber = Guard(street + Vector3.right * 1.3f, 270, false); stabber.Blade = 1; stabber.Held.SetActive(false); KnifeHands.On(stabber.Body).Hold(1); KnifeHands.On(stabber.Body).Ready = true; stabber.LungeAt = Time.time + 0.5f; blockHeld = true;
            yield return Until(() => Time.time < stabber.LungeFrom + 0.8f && Time.time > stabber.LungeFrom + 0.34f, 5); Round(street + Vector3.right * 0.7f, 90, new Vector3(2.3f, 1.6f, 0), 1.15f); yield return Still("1069-knife-fight");
            yield return Until(() => stabber.StaggerUntil > Time.time, 3); Check("a block stops the knife", stabber.StaggerUntil > Time.time, "staggered " + (stabber.StaggerUntil > Time.time)); blockHeld = false;

            // Silencers: how they look, and how far each shot carries.
            Clean(); knifeOut = false; Stand(street, 90); gunOut = true; aimOn = true;
            foreach (int g in new[] { 0, 4 })
            {
                Save.gun = g; mag = -1; if (!Save.silenced.Contains(g)) Save.silenced.Add(g); if (heldGun != null) { Destroy(heldGun); heldGun = null; heldKind = -1; }
                yield return Play(1); Check(Arms.Guns[g].Key + " takes a silencer", Silenced(g), "reach " + QuietReach(Arms.Guns[g]));
                Round(street, 90, new Vector3(1.1f, 1.45f, 1.15f), 1.35f, 38); yield return Still("1070-silencer-" + Arms.Guns[g].Key); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap();
            }
            aimOn = false; Save.gun = 0; mag = -1; yield return Play(0.8f);
            int shotgun = Array.FindIndex(Arms.Guns, x => x.Type != Arms.Pistol && !TakesSilencer(Array.IndexOf(Arms.Guns, x))); Check("some guns stay loud", shotgun >= 0 && !TakesSilencer(shotgun), shotgun < 0 ? "none" : Arms.Guns[shotgun].Key);
            var close = Guard(street + new Vector3(15, 0, 0), 90); var far = Guard(street + new Vector3(32, 0, 0), 90); yield return Play(0.2f); close.Wary = far.Wary = 0;
            Noise(You.transform.position, QuietReach(Arms.Guns[0]), 0, true);
            Check("a silenced pistol: heard at 15 m, not at 32 m", close.Wary > 0.3f && close.Calm && far.Wary < 0.1f, close.Wary.ToString("0.00") + " and " + far.Wary.ToString("0.00"));
            LoudShot(You.transform.position, true); yield return Play(1); Check("a loud shot wakes everybody", !close.Calm && !far.Calm, "calm " + close.Calm + " " + far.Calm);

            // Getting noticed.
            Clean(); Stand(street, 90); gunOut = knifeOut = true; crouched = true; yield return Play(0.6f); Empty(40);
            var guard = Guard(street + new Vector3(9, 0, 0), 270); float began = Time.time; bool pic = false;
            for (int i = 0; i < 200 && guard.Calm; i++) { Hold(); if (!pic && guard.Wary > 0.45f) { pic = true; yield return Still("1071-suspicious"); } yield return null; }
            float saw = Time.time - began; yield return Still("1072-spotted"); Check("facing you at 9 m they notice, but not at once", !guard.Calm && saw > 0.6f && saw < 12, saw.ToString("0.0") + " s");
            Clean(); yield return Play(0.2f); crouched = true; guard = Guard(street + new Vector3(9, 0, 0), 90); yield return Play(5); Check("with their back to you they don't", guard.Calm && guard.Wary < 0.1f, "wary " + guard.Wary.ToString("0.00"));

            // A bottle and a whistle.
            Rig.Mode = CameraRig.View.Overview; aimPoint = street + new Vector3(4, 0, -5); PressBottle(); yield return Play(0.25f); Round(street, 90, new Vector3(1.6f, 1.7f, 2.2f), 1.1f); yield return Still("1073-bottle");
            Rig.Mode = CameraRig.View.Overview; yield return Until(() => guard.Going, 4); Check("the bottle brings them over", guard.Going, "going " + guard.Going); yield return Play(1.5f); yield return Still("1074-going-to-look");
            Clean(); guard = Guard(street + new Vector3(9, 0, 0), 90); yield return Play(0.2f); PressWhistle(); yield return Play(0.6f); Round(street, 90, new Vector3(0.5f, 1.6f, 1.5f), 1.4f, 38); yield return Still("1075-whistle");
            yield return Play(0.3f); Check("the whistle does too", guard.Going, "going " + guard.Going);

            // A body: dragged, found, into the dumpster, into the trunk. The tour "drag" does only this and what follows.
            bodies:
            Clean(); Save.bloodOn = 0; Stand(alley, 180); gunOut = knifeOut = true; yield return Play(0.6f); Empty(40);
            var body = Guard(alley + new Vector3(0, 0, -1.2f), 180); yield return Play(0.3f); StartGrab(body, KnifeHands.Move.Cut); yield return Until(() => grab == null, 5); yield return Play(3);
            Rig.Mode = CameraRig.View.Overview; yield return Play(0.3f); Check("you can pick them up", bodyNear == body.Body, bodyNear == null ? "nobody near" : bodyNear.name); yield return Still("1076-body-button");
            PressBody(); yield return Play(0.6f); var before = body.Body.transform.position; float came = 0;
            // Away from the dumpster first, then over to it.
            for (int i = 0; i < 14 && dragging != null; i++) { You.transform.position -= Flat(Town.Dumpsters.Find(d => (d - alley).sqrMagnitude < 100) - You.transform.position).normalized * 0.09f; Hold(); yield return null; came = Mathf.Max(came, Flat(body.Body.transform.position - before).magnitude); }
            for (int i = 0; i < 40 && dragging != null && Flat(You.transform.position - (Vector3)Town.Dumpsters.Find(d => (d - alley).sqrMagnitude < 100)).magnitude > 1.9f; i++)
            { var to = Flat(Town.Dumpsters.Find(d => (d - alley).sqrMagnitude < 100) - You.transform.position); You.transform.position += to.normalized * 0.09f; Hold(); yield return null; if (i == 12) { DragCheck(body.Body); Look(You.transform.position + new Vector3(0.6f, 1.8f, 3f), You.transform.position + Vector3.up * 0.6f, 50); yield return Still("1077-dragging"); { var ahead = You.transform.forward; var side = Vector3.Cross(Vector3.up, ahead); Look(You.transform.position + ahead * 1.7f + side * 1.35f + Vector3.up * 1.5f, You.transform.position + ahead * 0.6f + Vector3.up * 0.55f, 62); }; yield return Still("1077-dragging-side"); } }
            DragCheck(body.Body, "at the end: ");
            Check("they come along", dragging != null && came > 0.5f, "moved " + came.ToString("0.0") + " m");
            // Let go: they slump and lie there, and you can pick them up again.
            PressBody(); yield return Play(3); Transform ribs = null; foreach (var t in body.Body.Body.GetComponentsInChildren<Transform>()) if (t.name == "Torso") ribs = t;
            Check("let go, they lie on the ground", dragging == null && body.Body.Limp && ribs.position.y - You.transform.position.y < 0.45f, "chest " + (ribs.position.y - You.transform.position.y).ToString("0.00") + " m up");
            { var ahead = Flat(ribs.position - You.transform.position).normalized; var side = Vector3.Cross(Vector3.up, ahead); Look(ribs.position + ahead * 1.5f + side * 0.9f + Vector3.up * 1.7f, ribs.position, 60); } yield return Still("1077-let-go");
            Rig.Mode = CameraRig.View.Overview; yield return Play(0.2f); PressBody(); yield return Play(0.8f); Check("and you can pick them up again", dragging == body.Body, dragging == null ? "no" : "yes"); if (dragging != null) DragCheck(body.Body, "again: ");
            Rig.Mode = CameraRig.View.Overview; yield return Play(0.2f); Check("the dumpster is offered", binNear != null, "near " + (binNear != null)); yield return Still("1078-dumpster-button");
            PressDump(); yield return Play(0.5f); Look(You.transform.position + new Vector3(0.3f, 2.2f, 2.8f), You.transform.position + Vector3.up * 0.9f, 55); yield return Still("1079-into-dumpster"); yield return Play(1.2f);
            Check("and they're gone", dumping == null && !foes.Contains(body), "left " + foes.Count); Rig.Mode = CameraRig.View.Overview; Check("blood on your clothes", Save.bloodOn > 0.2f, Save.bloodOn.ToString("0.00")); yield return Play(0.3f);
            Round(You.transform.position, You.transform.eulerAngles.y, new Vector3(0.4f, 1.5f, 2.1f), 1.05f); yield return Still("1080-bloody-shirt"); WashOff(); yield return Play(0.2f); yield return Still("1081-washed"); Check("washing gets it off", Save.bloodOn == 0, Save.bloodOn + "");

            // Somebody finds one.
            Clean(); Stand(street, 90); gunOut = knifeOut = true; yield return Play(0.5f); Empty(40);
            var lost = Guard(street + new Vector3(8, 0, 0), 90); var finder = Guard(street + new Vector3(17, 0, 0), 270); crouched = true; You.Place(street + new Vector3(-20, 0, 0), 90); yield return Play(0.2f); finder.Wary = 0; KnockDown(lost); Gore.Corpse(lost.Body);
            yield return Until(() => !finder.Calm, 5); Check("a guard who finds a body raises the alarm", !finder.Calm && finder.Found, "calm " + finder.Calm + ", found " + finder.Found);

            // Who calls the police.
            Clean(); Stand(street, 90); gunOut = true; yield return Play(0.4f); Empty(60);
            Check("nobody there, nobody calls", !Witnessed(street, 0, true) && Save.wanted == 0, "callers " + callers.Count);
            var witness = Avatar.Spawn(Town.transform, Avatar.Bodies[1].model, 2, 3, 1, 2, "Tour stroller"); var wp = street + new Vector3(12, 0, 0);
            witness.gameObject.AddComponent<Stroller>().Set(witness, wp, wp + Vector3.left * 2, 0, false, 0.1f); witness.transform.SetPositionAndRotation(wp, Quaternion.Euler(0, 270, 0)); gatheredAt = -9; yield return null; witness.transform.rotation = Quaternion.Euler(0, 270, 0);
            keepWanted = true; Save.wanted = 0; bool seen = Witnessed(street, 0, true); Check("somebody watching does", seen && callers.Count > 0 && Save.wanted == 0, "seen " + seen + ", callers " + callers.Count);
            yield return Play(2.5f); Rig.Mode = CameraRig.View.Overview; yield return Still("1082-witness"); if (witness != null) { Look(witness.transform.position + witness.transform.forward * 2 + Vector3.up * 1.6f, witness.transform.position + Vector3.up * 1.2f); yield return Still("1083-witness-close"); }
            yield return Until(() => Save.wanted > 0, 9); Check("and then the police are coming", Save.wanted > 0, "wanted " + Save.wanted); keepWanted = false; Save.wanted = 0;

            // A contract, up close.
            Clean(); Stand(street, 90); gunOut = false; yield return Play(0.3f); int before2 = Save.dirty, jobs = Save.contractsDone; AcceptCloseHit(); Check("Vic has somebody for you", closeHit != null, closeHit == null ? "nobody" : closeHit.Name + " at " + closeHit.At);
            if (closeHit != null)
            {
                closeHit.At = Town.Dumpsters.Find(d => (d - alley).sqrMagnitude < 100); Stand(alley + Vector3.forward * 5, 180); yield return Play(1); yield return Still("1088-contract-card");
                var mark = closeHit.Target; Check("they're there, with friends", mark != null && foes.Count > 1 && mark.Calm, foes.Count + " people");
                if (mark != null) { At2(mark); yield return Still("1089-contract"); foreach (var f in foes) f.Wary = 0; gunOut = knifeOut = true; StartGrab(mark, KnifeHands.Move.Cut); yield return Until(() => grab == null, 5); yield return Play(0.3f); Check("a quiet one pays extra", Save.contractsDone == jobs + 1 && Save.dirty - before2 >= 9000 + QuietBonus, "$" + (Save.dirty - before2)); }
            }

            // Vic's knives, a gun's page, the weapon wheel.
            Clean(); if (witness != null) Destroy(witness.gameObject); gunOut = false; Save.knives.Clear(); Save.knives.Add(1); Save.money = 5000; Rig.Mode = CameraRig.View.Overview; yield return Play(0.3f);
            OpenKnives(); yield return null; yield return snap("1084-vic-knives", 0.4f); OpenVicArms(); yield return null; yield return snap("1085-vic-guns", 0.4f); OpenGunPage(2, true); yield return null; yield return snap("1086-silencer-button", 0.4f); Hud.CloseModal();

            foreach (var f in foes) f.Calm = false;
            Clean(); gunOut = knifeOut = aimOn = crouched = false; if (car != null) Destroy(car.gameObject); PocketPet.Surf.Wet = 0; Time.captureDeltaTime = 0;
            Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors));
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
            Application.logMessageReceived -= hook;
        }
    }
}
