using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "breakin" (pictures 1510-1534) and "eyesbreakin" (1535-1559, through your own eyes): watching a house,
    /// the lock, the boot, every room of it, the dog, the alarm, the safe, each kind of owner, and a television to the car.
    /// Report: breakin-report.txt.
    public partial class Life
    {
        IEnumerator BreakInShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; bool eyes = OnlyShots == "eyesbreakin"; int n0 = eyes ? 1535 : 1510;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "breakin-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            bool aim = false;
            void Hold() { Save.hp = 100; if (aim) { lastShotAt = Time.time; aimOn = true; } }
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;      // the town is only drawn for the pictures: many times faster on the test machine
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            void Back(float yaw) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }
            void Face(Avatar a) { var to = Flat(a.transform.position - You.transform.position); float yaw = Quaternion.LookRotation(to).eulerAngles.y; You.transform.rotation = Quaternion.Euler(0, yaw, 0); Back(yaw); }
            void Stand(Vector3 p, float yaw) { LeaveCover(); You.ResetAll(); You.Place(p, yaw); Back(yaw); }
            void Empty(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }
            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 15 * 60; Save.hp = 100; Save.wanted = 0; Save.dealOn = true; Save.guns = new List<int> { 0 }; Save.gun = 0; Save.ammo = new[] { 900, 900, 300, 900 }; Save.robbed.Clear(); Save.robbedDay.Clear();
            for (int i = 0; i < Save.loot.Length; i++) Save.loot[i] = 0; Save.burgled.Clear(); Save.burgledDay.Clear(); houseJobs.Clear(); cased.Clear(); CameraRig.ThirdPerson = !eyes; Rig.Bounds = Town.CamBounds;
            Stand(new Vector3(-22, 0, -60.6f), 90);
            Rig.Cam.enabled = false; for (int i = 0; i < 9000 && !Traffic.Crowd.MovedIn; i++) yield return null; Rig.Cam.enabled = true; Check("people live here", Locals.All.Count > 10, Locals.All.Count.ToString()); var houses = Locals.All.FindAll(l => l.Home != null && l.Home.Trade != "lobby"); Check("in houses with a front door", houses.Count > 10, houses.Count.ToString());
            void AtDoorOf(Local l, float back = 1.1f) { var way = Flat(-l.Home.Into); if (way.sqrMagnitude < 0.01f) way = Flat(l.Front - l.Home.Door); way.Normalize(); var p = Flat(l.Home.Door) + way * back; Stand(p, Quaternion.LookRotation(-way).eulerAngles.y); }
            // A house just the way this check needs it.
            IEnumerator Go(Local l, HouseJob.In owner, bool dark, bool dog = false, bool mean = false, bool alarm = false, bool loud = false)
            {
                if (InHouse) LeaveHouse(); foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); brawls.Clear(); foreach (var c in cornered.ToArray()) Uncorner(c, Scared.Doing.Watch, 0); cornered.Clear(); ClearFoes(); Save.wanted = 0; stickCallAt = -1; fistsOn = false; gunOut = false; aim = false; aimOn = false; yield return null; if (houseRoom != null) TakeDown(ref houseRoom); houseBuilt = -1; houseJobs.Clear(); yield return null;
                AtDoorOf(l); var j = JobAt(l); j.Dog = dog; j.Mean = mean; j.Alarm = alarm; j.Wealth = 0.8f; EnterHouse(l, loud); if (j.Body != null) { Destroy(j.Body.gameObject); j.Body = null; } j.Owner = HouseJob.In.Out; if (owner != HouseJob.In.Out) PutOwner(j, owner); j.Wake = 0; j.Dark = dark; houseRoom.HouseLamps(!dark); yield return Play(0.5f);
            }
            void See(float x, float z, float tx, float tz, float ty = 1.0f, float fov = 66) => Look(houseRoom.P0(x, 1.62f, z), houseRoom.P0(tx, ty, tz), fov);
            void StandIn(float x, float z, float yaw) { You.ResetAll(); You.Place(houseRoom.P0(x, 0, z), yaw); Back(yaw); }
            var one = houses[0]; foreach (var l in houses) if (l.Home.Door.z > -5000 && Roll(l.Index, 20) < 0.16f) { one = l; break; }

            // From across the street.
            AtDoorOf(one, 11); yield return Play(3); Check("you can watch a house", caseLocal != null, caseLocal == null ? "" : caseLocal.Name); yield return Still((n0 + 0) + "-watching"); yield return Until(() => caseLocal != null && cased.Contains(caseLocal.Index), 6); Check("and learn about it", cased.Count > 0); yield return Play(0.3f); yield return Still((n0 + 0) + "-learned");

            // The lock.
            AtDoorOf(one); yield return Play(0.8f); Check("the door offers a lock", doorLocal == one, doorLocal == null ? "nobody" : doorLocal.Name); yield return Still((n0 + 1) + "-front-door"); JobAt(one).Pins = 5; StartLock(); yield return Play(0.6f); Check("the lock opens up", lockUi != null); yield return Still((n0 + 2) + "-lock");
            if (lockUi != null)
            {
                var u = lockUi; float X(int i) => (i - (u.Count - 1) / 2f) * Mathf.Min(86, 430f / u.Count) - 14; void Up(int i, float lift) { u.Down(new Vector2(X(i), -80)); for (int q = 1; q <= 20; q++) u.Slid(new Vector2(X(i), -80 + lift / 0.62f * q / 20)); }
                Up(0, u.Right(0)); yield return Play(0.25f); yield return Still((n0 + 2) + "-lock-pin-up"); u.LetGo(); Check("a pin sets", u.Set == 1); Up(1, u.Right(1) * 0.6f); u.LetGo(); Check("short of the line it drops", u.Set == 1); Up(1, u.Right(1) + 40); Check("too far and it jams", u.Set <= 1); yield return Play(0.7f);
                for (int i = 0; i < u.Count; i++) if (!u.IsSet(i)) { Up(i, u.Right(i)); u.LetGo(); yield return Play(0.2f); if (i == u.Count - 2) yield return Still((n0 + 2) + "-lock-nearly"); } Check("all of them and it turns", u.Done); yield return Play(1.6f); Check("and you're in", InHouse);
            }

            // Every room of three different homes, lights on.
            int shown = 0; var seen = new HashSet<int>(); foreach (var l in houses)
            {
                int kind = Mathf.FloorToInt(Roll(l.Index, 20) * 11.99f); if (!seen.Add(kind) || shown >= (eyes ? 2 : 4)) continue; if (shown > 0 && kind % 6 == 0) continue; shown++; yield return Go(l, HouseJob.In.Out, false); string t = (n0 + 3) + "-home" + shown;
                See(1.2f, 2.2f, 8, 4.2f); yield return Still(t + "-living"); See(9.4f, 1.0f, 14.5f, 6); yield return Still(t + "-kitchen"); float bed = kind / 6 % 2 == 1 ? 10 : 0, study = 10 - bed; See(bed + 6.2f, 7.6f, bed + 2.6f, 11.2f, 0.8f, 72); yield return Still(t + "-bedroom"); See(study + 0.9f, 7.6f, study + 4.6f, 11.4f, 0.8f, 72); yield return Still(t + "-study"); See(8.4f, 7.5f, 8.6f, 11.6f, 0.7f, 74); yield return Still(t + "-bath");
                int goods = Haul.Live.FindAll(h => h.House == house).Count; Check("home " + shown + " has things in it", goods > 5, goods + " things, look " + kind);
            }

            // In the dark, with somebody asleep.
            yield return Go(one, HouseJob.In.Asleep, true); yield return Play(0.4f); yield return Still((n0 + 4) + "-dark"); { float bed = houseRoom.LieAt.x - houseRoom.P0(0, 0, 0).x > 8 ? 10 : 0; crouched = true; StandIn(bed + 4.6f - (bed > 0 ? 2.0f : 0), 7.7f, bed > 0 ? 40 : 340); yield return Play(0.6f); yield return Still((n0 + 4) + "-asleep"); See(bed + 4.9f, 10.4f, bed + 3.2f, 11.5f, 0.7f, 60); yield return Still((n0 + 4) + "-asleep-close"); } Check("sneaking doesn't wake them", house.Owner == HouseJob.In.Asleep && house.Wake < 0.6f, house.Wake.ToString("0.00"));

            // Helping yourself.
            { crouched = false; yield return Go(one, HouseJob.In.Out, false); int had = 0; foreach (int n in Save.loot) had += n; StandIn(1.6f + (houseRoom.LieAt.x - houseRoom.P0(0, 0, 0).x > 8 ? 10 : 0), 8.8f, 270); yield return Play(0.5f); Check("something in reach", nearKind != null, nearKind + " " + (nearHaul != null ? nearHaul.Kind.Key : "")); yield return Still((n0 + 5) + "-take"); TakeNear(); yield return Play(0.6f); int has = 0; foreach (int n in Save.loot) has += n; Check("it's yours", has > had || house.Gone.Count > 0, has + " things"); TakeNear(); yield return Play(0.5f); yield return Still((n0 + 5) + "-take-2"); }
            StandIn(6.2f, 5.6f, 0); yield return Play(0.4f); { var tv = Haul.Live.Find(h => h.House == house && h.Kind.Key == "tv"); nearHaul = tv; nearKind = "haul"; if (tv != null) TakeNear(); yield return Play(0.5f); Check("the television, in both arms", armful != null); yield return Still((n0 + 6) + "-tv"); if (!eyes) { var p = You.transform.position; Look(p + You.transform.rotation * new Vector3(1.5f, 1.6f, 1.9f), p + Vector3.up * 0.95f, 50); yield return Still((n0 + 6) + "-tv-front"); Back(0); } }
            StandIn(10.9f, 1.1f, 180); PutDown(); yield return Play(0.4f); { var art = Haul.Live.Find(h => h.House == house && h.Kind.Key == "painting"); Check("a painting on the wall", art != null); yield return Still((n0 + 7) + "-painting"); if (art != null) { nearHaul = art; nearKind = "haul"; TakeNear(); yield return Play(0.3f); PutDown(); yield return Play(0.4f); StandIn(10.9f, 1.0f, 180); yield return Play(0.4f); Check("a safe behind it", house.Safe && nearKind == "safe", nearKind); yield return Still((n0 + 7) + "-safe"); nearKind = "safe"; TakeNear(); yield return Play(0.4f); yield return Still((n0 + 7) + "-dial"); } }
            if (safeUi != null) { var u = safeUi; float dirty = Save.dirty; float at = 0; for (int i = 0; i < 3; i++) { float goal = u.Numbers[i] * 3.6f, by = -Mathf.DeltaAngle(at, goal); for (int q = 0; q < 30; q++) u.Turn(by / 30); at = goal; if (i == 1) { yield return Play(0.2f); yield return Still((n0 + 7) + "-dial-on"); } u.Stop(); yield return Play(0.2f); } Check("the safe opens", u.Done && Save.dirty > dirty, "+$" + (Save.dirty - dirty)); yield return Play(1); }

            // Out of the door and into the trunk.
            { var tv = Haul.Live.Find(h => h.House == house && h.Kind.Key == "tv"); if (tv != null) { nearHaul = tv; nearKind = "haul"; TakeNear(); } int k = Haul.Index("tv"), n = Save.loot[k]; LeaveHouse(); yield return Play(0.6f); Check("outside with it", armful != null && ShopIn == null); yield return Still((n0 + 8) + "-outside"); if (MyCar != null && armful != null) { You.Place(Flat(Trunk(MyCar)) - MyCar.transform.forward * 0.6f, MyCar.transform.eulerAngles.y); yield return Play(0.8f); Check("into the trunk", armful == null && Save.loot[k] == n + 1); } Check("they'll remember this house", Save.burgled.Count > 0); if (armful != null) PutDown(); }

            // The alarm: cut the right ones, then the wrong one.
            yield return Go(one, HouseJob.In.Out, true, alarm: true); StandIn(1.1f, 3.2f, 270); yield return Play(0.5f); Check("the alarm is counting", house.AlarmAt > Time.time, nearKind); yield return Still((n0 + 9) + "-alarm"); nearKind = "alarm"; TakeNear(); yield return Play(0.3f); yield return Still((n0 + 9) + "-alarm-box"); if (boxUi != null) { var u = boxUi; for (int i = 0; i < 3 && !u.Done; i++) { u.Cut(u.Lit); yield return Play(0.25f); if (i == 1) yield return Still((n0 + 9) + "-alarm-cut"); } } Check("and now it's quiet", house.AlarmOff); yield return Play(1);
            yield return Go(one, HouseJob.In.Asleep, true, alarm: true); house.AlarmAt = Time.time + 0.2f; yield return Play(1.2f); Check("it goes off", house.Ringing); Check("and wakes them", house.Owner != HouseJob.In.Asleep, house.Owner.ToString()); yield return Still((n0 + 10) + "-ringing");

            // The dog.
            yield return Go(one, HouseJob.In.Asleep, true, dog: true, mean: true); Check("there's a dog", house.Hound != null); if (house.Hound != null)
            {
                var h = house.Hound; StandIn(6.8f, 4.8f, 60); yield return Play(0.4f); var p = h.transform.position; if (!eyes) Look(p + new Vector3(-1.9f, 1.1f, -1.7f), p + Vector3.up * 0.3f, 48); yield return Still((n0 + 11) + "-dog-asleep"); h.To(Hound.Mood.Growl); yield return Play(0.5f); yield return Still((n0 + 11) + "-dog-growls"); Back(60); h.To(Hound.Mood.Bark); float hp = 100; for (int i = 0; i < 150; i++) { yield return null; hp = Mathf.Min(hp, Save.hp); if (hp < 99) break; Save.wanted = 0; } Check("teeth", hp < 99, hp.ToString("0")); yield return Still((n0 + 11) + "-dog-bites"); yield return Until(() => house.Wake > 0.3f || house.Owner != HouseJob.In.Asleep, 5); Check("and the whole house hears it", house.Wake > 0.3f || house.Owner != HouseJob.In.Asleep, house.Wake.ToString("0.00"));
                Save.money = 500; GiveTreat(); yield return Play(1.6f); Check("a treat works", h.Now == Hound.Mood.Eat, h.Now.ToString()); p = h.transform.position; if (!eyes) Look(p + new Vector3(-1.6f, 1.2f, -1.6f), p + Vector3.up * 0.25f, 48); yield return Still((n0 + 11) + "-dog-treat"); Back(60);
            }

            // Every kind of owner, woken up.
            foreach (var (lo, hi, name) in new[] { (0f, 0.3f, "calls"), (0.3f, 0.58f, "bat"), (0.58f, 0.76f, "gun"), (0.76f, 1f, "meek") })
            {
                var l = houses.Find(x => { float r = Roll(x.Index, 9); return r >= lo && r < hi; }); if (l == null) { Note("nobody who " + name); continue; } yield return Go(l, HouseJob.In.Asleep, true); StandIn(8.4f, 5.4f, houseRoom.LieAt.x - houseRoom.P0(0, 0, 0).x > 8 ? 45 : 315); house.Wake = 1.1f; yield return Play(0.8f); Check(name + ": they get up", house.Owner == HouseJob.In.Rising, house.Owner.ToString()); yield return Until(() => house == null || house.Owner == HouseJob.In.Met || house.Owner == HouseJob.In.Gone, 14); yield return Play(0.9f);
                bool right = name == "calls" ? house.CallAt > 0 : name == "bat" ? brawls.Count > 0 : name == "gun" ? foes.Count > 0 : house.Owner == HouseJob.In.Met; Check(name + ": they find you", right, house.Owner + ", " + brawls.Count + " fights, " + foes.Count + " guns"); if (house.Body != null && house.Body.isActiveAndEnabled) Face(house.Body); else if (foes.Count > 0) Face(foes[0].Body); yield return Still((n0 + 12) + "-owner-" + name); if (name == "calls") { yield return Play(6); Check("the police hear about it", stickCallAt > 0); }
            }

            // Sitting up with the television on, and coming home to you.
            yield return Go(one, HouseJob.In.Awake, false); if (!eyes) See(8.4f, 3.6f, 5.6f, 1.4f, 0.8f, 55); yield return Still((n0 + 13) + "-watching-tv"); StandIn(6.2f, 4.6f, 180); yield return Until(() => house.Owner != HouseJob.In.Awake, 5); Check("they see you in front of the TV", house.Owner != HouseJob.In.Awake, house.Owner.ToString());

            // Round again: the first room is gone and nothing is left behind.
            LeaveHouse(); yield return Play(0.5f); if (houseRoom != null) TakeDown(ref houseRoom); houseBuilt = -1; yield return Play(1); int left = Haul.Live.FindAll(h => h != null && h.House is HouseJob).Count; Check("nothing left over", left == 0, left.ToString());

            Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
