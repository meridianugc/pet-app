using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "tactics" (pictures 1100-1139): how each crew fights, the police behind their doors, SWAT and the
    /// shield, grenades and Molotovs, fighting from a car, cars blowing up, orders to your crew and a ten-person
    /// shootout. Report: tactics-report.txt.
    public partial class Life
    {
        IEnumerator TacticsShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "tactics-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            int stars = 0;
            void Hold() { if (gunOut) lastShotAt = Time.time; Save.wanted = stars; Save.hp = 100; if (stars == 0) copClock = cruiserClock = 99; foreach (var c in cruisers) c.Pinned = 0; }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov = 45)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            }
            void Round(Vector3 p, float yaw, Vector3 from, float aim, float fov = 45) { var q = Quaternion.Euler(0, yaw, 0); Look(p + q * from, p + Vector3.up * aim, fov); }
            void Normal() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; }
            void Stand(Vector3 p, float yaw) { LeaveCover(); if (InCar) ExitCar(); You.ResetAll(); You.Place(p, yaw); Normal(); Rig.ShoulderFrom(yaw); Rig.Snap(); }
            void Empty(float reach)
            {
                foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None))
                    if (a != You.Look && a != gunner && !foes.Exists(f => f.Body == a) && !allies.Exists(x => x.Body == a) && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false);
            }
            Foe Put(Vector3 at, int gun, Manner style, bool still = true)
            {
                for (int k = 0; k < 8 && (!Town.Walkable(at) || FightMap.InCar(at, 0.5f)); k++) at.x += 0.7f;
                var f = SpawnFoe(style == Manner.Cop || style == Manner.Swat ? 1 : 0, at, gun, 70, false); f.Raid = false; f.Style = style; if (still) { f.Think = Time.time + 9999; f.NextShot = Time.time + 9999; f.Strafe = 0; } return f;
            }
            IEnumerator Douse() { yield return Until(() => { foreach (var h in hurtCars.Values) if (h.BlowAt > 0) return false; return true; }, 12); foreach (var w in wrecks) { Car.Solids.Remove(w.solid); if (w.go != null) Destroy(w.go); } wrecks.Clear(); foreach (var b in blazes) if (b.Item1 != null) Destroy(b.Item1.gameObject); blazes.Clear(); }
            void Clean() { stars = 0; LetGoOf(); ClearFoes(); ClearCruisers(); callers.Clear(); foreach (var c in UnityEngine.Object.FindObjectsByType<Corpse>(FindObjectsSortMode.None)) Destroy(c.gameObject); firing = windowFire = false; Save.wanted = 0; orderAt = firedAt = helpAt = flashAt = -99; blindUntil = -9; }
            long Mb() => Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            IEnumerator Mem(string step) { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; Note("MEM   " + step.PadRight(30) + Mb() + " MB, objects " + Resources.FindObjectsOfTypeAll<GameObject>().Length); }

            Time.captureDeltaTime = 1 / 15f;
            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 18.3f * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.ammo = new[] { 900, 900, 300, 900 };
            Save.armorKind = 0; Save.armor = 0; Save.hp = 100; Save.wanted = 0; Save.gun = 4; Save.silenced.Clear(); Save.throwables = new[] { 5, 5, 0 }; Save.money = 5000;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0; PocketPet.Surf.Wet = 1;
            Vector3 street = new Vector3(-26, 0, -62);
            Save.carClaimed = true; if (bow != null) Destroy(bow);
            var parked = new List<Car>(); foreach (var (x, z) in new[] { (-19f, -60.2f), (-9f, -60.2f), (-4f, -64.6f) }) parked.Add(Car.Spawn(Town.transform, Car.Lineup[parked.Count % 3], new Vector3(x, 0, z), 90));

            Stand(street, 90); yield return Play(3); gunOut = true; yield return Play(1); Empty(60);
            for (int i = 0; i < 90 && FightMap.Measured == 0; i++) { Hold(); yield return null; }

            // Vipers: half of them down and the rest run.
            var gang = new List<Foe>(); for (int i = 0; i < 6; i++) gang.Add(Put(street + new Vector3(12 + i % 3 * 2.4f, 0, i / 3 * 2.6f), 5, Manner.Street));
            yield return Play(1); Normal(); yield return Still("1100-vipers"); for (int i = 0; i < 3; i++) { gang[i].Hp = 0; KnockDown(gang[i]); Gore.Corpse(gang[i].Body); }
            yield return Until(() => gang.Exists(f => f.Fled), 6); yield return Play(0.9f); int ran = gang.FindAll(f => f.Fled).Count; yield return Still("1101-vipers-run"); yield return Play(3); ran = Mathf.Max(ran, gang.FindAll(f => f.Fled).Count);
            Check("half of the Vipers down, the rest run", ran == 3, ran + " of 3 ran");

            // Iron Jacks: one pins, one goes round.
            Clean(); Stand(street, 90); gunOut = true; crouched = true; yield return Play(0.5f); nextPair = 0;
            for (int i = 0; i < 4; i++) Put(new Vector3(-9 + i * 2.2f, 0, -59 - i % 2 * 4.4f), 5, Manner.Jacks, false);
            bool pinned = false, round = false; float most = 0;
            for (int i = 0; i < 330 && !(round && most > 50); i++)
            {
                Hold(); pinned |= foes.Exists(f => Time.time < f.PinUntil); foreach (var f in foes) { if (f.Flanking) { if (!round) { round = true; yield return Play(1.2f); yield return Still("1102-jacks-flank"); Look(f.Pos + new Vector3(2.4f, 2.2f, -2.4f), f.Pos + Vector3.up, 60); yield return Still("1103-flanker"); Normal(); } most = Mathf.Max(most, Vector3.Angle(Vector3.right, Flat(f.Pos - street))); break; } }
                yield return null;
            }
            Check("Iron Jacks: one keeps you down", pinned, "pinned " + pinned); Check("and another comes round the side", round && most > 40, most.ToString("0") + " degrees round");

            // Grenade and Molotov: thrown, going off, burning.
            Clean(); Stand(street, 90); gunOut = true; yield return Play(0.6f); Empty(60);
            foreach (var kind in new[] { Thrown.Kind.Frag, Thrown.Kind.Molotov })
            {
                bool frag = kind == Thrown.Kind.Frag; string n = frag ? "1104-grenade" : "1106-molotov"; int had = Save.throwables[(int)kind];
                // The bottle breaks where the crosshair points, so that's where they stand.
                float off = frag ? 12 : Mathf.Clamp(aimPoint.x - street.x, 6, 12); var a = Put(street + new Vector3(off, 0, 0.6f), 5, Manner.Owls); var b = Put(street + new Vector3(off + 1.6f, 0, -0.8f), 5, Manner.Owls); yield return Play(0.4f);
                aimPoint = a.Pos; PressToss(kind); yield return Play(0.3f); yield return Still(n + "-throw"); aimPoint = a.Pos;
                Check(n + ": one less in your pocket", Save.throwables[(int)kind] == had - 1, had + " to " + Save.throwables[(int)kind]);
                yield return Until(() => frag ? !a.Active || a.Hp < 60 : blazes.Count > 0, 7); yield return Play(0.14f); Look(street + new Vector3(3, 2.1f, -4), a.Pos + Vector3.up * 1.3f, 55); yield return Still(n + "-now");
                yield return Play(0.34f); yield return Still(n + "-a-moment-later"); yield return Play(1.8f); yield return Still(n + "-after");
                Check(n + ": it hurts", !a.Active || a.Hp < 60 || !b.Active || b.Hp < 60, "one " + (a.Active ? a.Hp.ToString("0") : "down") + ", two " + (b.Active ? b.Hp.ToString("0") : "down"));
                Normal(); ClearFoes(); yield return Play(frag ? 1 : 5);
            }

            // The police: out behind their doors, an order first, and what happens if you listen.
            yield return Douse(); Clean(); Stand(street, 90); gunOut = true; yield return Play(0.5f); stars = 2; cruiserClock = 99; copClock = 99;
            var cop = SpawnCruiser(street + new Vector3(20, 0, -1), 270); cop.Speed = 0; yield return Until(() => foes.Exists(f => f.AtDoor), 8); var officers = foes.FindAll(f => f.AtDoor);
            Check("two officers get out behind their doors", officers.Count == 2 && cop.Doors.Count == 2, officers.Count + " officers, " + cop.Doors.Count + " doors");
            yield return Until(() => orderAt > 0, 6); float told = orderAt; yield return Play(0.6f); yield return Still("1109-drop-it"); var cp = cop.Car.transform; Look(cp.position + cp.forward * 5.2f - cp.right * 2.6f + Vector3.up * 1.7f, cp.position + Vector3.up * 0.8f, 50); yield return Still("1110-behind-doors"); Look(cp.position - cp.forward * 3.4f - cp.right * 2.4f + Vector3.up * 1.7f, cp.position + cp.forward * 0.6f + cp.right * 0.6f + Vector3.up * 0.8f, 55); yield return Still("1111-door-close"); Normal();
            Check("they tell you to drop it", told > 0, "told " + (told > 0)); bool early = officers.Exists(f => f.LastShot > told); Check("and don't shoot yet", !early, "shot " + early);
            gunOut = false; yield return Play(6); bool shot = officers.Exists(f => f.LastShot > told); Check("put it away and they don't shoot", !shot && Complying, "shot " + shot + ", giving up " + Complying); if (Hud.Busy) Hud.CloseModal();
            gunOut = true; orderAt = Time.time - 10; firedAt = Time.time; yield return Until(() => officers.Exists(f => f.LastShot > Time.time - 1), 10); Check("shoot and they shoot back", officers.Exists(f => f.LastShot > told), "yes"); yield return Still("1112-police-shoot");
            { int none = -1; struck.Clear(); shotPasserby = null; var door = cop.Doors.Count > 0 ? cop.Doors[0].transform : cp; var goal = door.TransformPoint(new Vector3(0, 0.6f, -0.5f)); var from = goal + cp.forward * 6 + Vector3.up * 0.6f; var end = Fly(from, (goal - from).normalized, Arms.Guns[0], 20, null, null, null, true, ref none); Check("a door stops a pistol", (end - goal).magnitude < 1.2f, (end - goal).magnitude.ToString("0.00") + " m from the panel"); }

            // SWAT behind a shield, and a flashbang.
            Clean(); Stand(street, 90); gunOut = true; crouched = true; yield return Play(0.5f); stars = 5; swatClock = copClock = cruiserClock = 999;
            for (int i = 0; i < 4; i++) { var f = Put(street + new Vector3(19 + i, 0, i % 2 * 1.4f - 0.6f), 4, Manner.Swat, false); f.Armor = 80; f.Helmet = f.Helmet ?? ArmyKit.Hat(f.Body, ArmyKit.Helmet); if (i == 0) f.Shield = Riot.On(f.Body); }
            var lead = foes[foes.Count - 4]; flashAt = Time.time + 999; float d0 = Flat(lead.Pos - street).magnitude; yield return Play(5); yield return Still("1113-swat"); Look(lead.Pos + new Vector3(-3.4f, 1.6f, -2.4f), lead.Pos + Vector3.up, 50); yield return Still("1114-shield"); Look(lead.Pos + new Vector3(0.6f, 1.8f, -4.2f), lead.Pos + new Vector3(1.4f, 1, 0), 50); yield return Still("1115-stack"); Normal();
            float d1 = Flat(lead.Pos - street).magnitude; Check("they come slowly behind the shield", d1 < d0 - 2 && d1 > 3.5f, d0.ToString("0.0") + " to " + d1.ToString("0.0") + " m"); float spread = 0; foreach (var f in foes) if (f.Active) spread = Mathf.Max(spread, Flat(f.Pos - lead.Pos).magnitude); Check("close together", spread < 5.5f, spread.ToString("0.0") + " m");
            if (lead.Shield != null) { float was = lead.Shield.Left, hp = lead.Hp; int none = -1; struck.Clear(); var goal = lead.Shield.transform.position; var from = You.transform.position + Vector3.up * 1.3f; Fly(from, (goal - from).normalized, Arms.Guns[0], 30, null, null, null, true, ref none); Check("the shield stops bullets", lead.Shield != null && lead.Shield.Left < was && struck.Count == 0, "shield " + was + " to " + (lead.Shield == null ? 0 : lead.Shield.Left)); }
            flashAt = -99; yield return Until(() => Time.time < blindUntil, 12); Check("a flashbang blinds you", Time.time < blindUntil, "blind " + (Time.time < blindUntil)); yield return Play(0.9f); yield return Still("1116-flashed"); yield return Play(1.6f); yield return Still("1117-coming-back");

            // Your crew takes cover and does what you say.
            Clean(); Stand(street, 90); gunOut = true; yield return Play(0.5f); raidStage = 3; raidTarget = 2; raidStageAt = Time.time; raidSpawned = true;
            for (int i = 0; i < 3; i++) { var a = new Ally { Name = "Tour " + i, Gun = 5, Body = Avatar.Spawn(Town.transform, Avatar.Bodies[i].model, i, i, 2 + i, 1, "Crew " + i) }; a.Body.transform.position = street + new Vector3(-1.5f, 0, -1.6f + i * 1.6f); a.Body.transform.rotation = Quaternion.Euler(0, 90, 0); a.Held = Arms.Make(Town.transform, 5); var h = a.Held.AddComponent<GunHold>(); h.Hand = a.Body.Hand; h.Owner = a.Body.transform; allies.Add(a); }
            for (int i = 0; i < 4; i++) { var f = Put(new Vector3(0 + i * 1.8f, 0, -59 - i % 2 * 4), 5, Manner.Jacks, false); f.Raid = true; f.Hp = 9999; }
            int hid = 0; for (int i = 0; i < 160; i++) { Hold(); foreach (var a in allies) a.Hp = 100; hid = Mathf.Max(hid, allies.FindAll(a => a.HasHide && a.WayAt >= a.Way.Count).Count); yield return null; }
            Check("your crew gets behind something", hid >= 2, hid + " of 3"); yield return Still("1118-crew"); var covered = allies.Find(a => a.HasHide); if (covered != null) { Look(covered.Pos + new Vector3(-2.6f, 1.8f, -2.4f), covered.Pos + Vector3.up * 0.8f, 55); yield return Still("1119-crew-cover"); Normal(); }
            float Mid() { float x = 0; int n = 0; foreach (var a in allies) if (a.Active) { x += a.Pos.x; n++; } return n > 0 ? x / n : 0; }
            orderOpen = true; orderDrag = new Vector2(0, 60); yield return Play(0.2f); yield return Still("1120-crew-dial"); orderOpen = false;
            // Everyone back where they started: by now the Jacks may have come round the side, and there'd be nobody left to push toward.
            for (int i = 0; i < allies.Count; i++) allies[i].Body.transform.position = street + new Vector3(-1.5f, 0, -1.6f + i * 1.6f);
            { int k = 0; foreach (var f in foes) if (f.Active) { f.Body.transform.position = new Vector3(k * 1.8f, 0, -59 - k % 2 * 4); k++; } }
            float x0 = Mid(); GiveOrder(CrewOrder.Push); for (int i = 0; i < 120; i++) { Hold(); foreach (var a in allies) a.Hp = 100; yield return null; } float x1 = Mid(); float ahead = 99; foreach (var a in allies) foreach (var f in foes) if (f.Active) ahead = Mathf.Min(ahead, Vector3.Dot(f.Pos - a.Pos, pushWay));
            Check("push up: they go forward", x1 > x0 + 1.5f, (x1 - x0).ToString("0.0") + " m, way " + pushWay.ToString("0.0") + ", crew " + string.Join(" ", allies.ConvertAll(a => a.Pos.x.ToString("0"))) + ", them " + string.Join(" ", foes.ConvertAll(f => f.Pos.x.ToString("0"))) + ", nearest ahead " + ahead.ToString("0.0")); yield return Still("1121-push");
            // And again: back means away from them, so they have to be in front.
            for (int i = 0; i < allies.Count; i++) allies[i].Body.transform.position = street + new Vector3(8, 0, -1.6f + i * 1.6f); x1 = Mid();
            { int k = 0; foreach (var f in foes) if (f.Active) { f.HasHide = f.Rush = f.Flanking = false; f.Phase = 0; f.Body.transform.position = new Vector3(k * 1.8f, 0, -59 - k % 2 * 4); k++; } }
            GiveOrder(CrewOrder.Back); for (int i = 0; i < 120; i++) { Hold(); foreach (var a in allies) a.Hp = 100; yield return null; } float x2 = Mid(); Check("fall back: they come back", x2 < x1 - 1.5f, (x2 - x1).ToString("0.0") + " m");
            foreach (var a in allies) { if (a.Body != null) Destroy(a.Body.gameObject); if (a.Held != null) Destroy(a.Held); } allies.Clear(); raidStage = 0; raidTarget = -1; raidSpawned = false; order = CrewOrder.Cover;

            // From the car: lean out, shoot their tires and their driver, duck.
            Clean(); Stand(street, 90); gunOut = false; Save.gun = 0; MyCar.transform.SetPositionAndRotation(street, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); yield return Play(0.4f); EnterCar(); stars = 2; cruiserClock = copClock = 999; yield return Play(1);
            cop = SpawnCruiser(street + new Vector3(17, 0, 0.6f), 90); cop.Speed = 0; cop.Pinned = 0; yield return Play(0.3f); yield return Still("1122-car-buttons");
            windowOut = true; windowAt = Time.time; yield return Play(0.6f); yield return Still("1123-window"); Check("you're out of the window", gunner != null && gunner.gameObject.activeSelf && gunnerGun != null, "gun " + (gunnerGun != null));
            var mc = MyCar.transform; Look(mc.position + mc.forward * 3.4f - mc.right * 3.2f + Vector3.up * 1.7f, mc.position - mc.right * 0.6f + Vector3.up, 45); yield return Still("1124-window-close"); Look(mc.position - mc.forward * 3f - mc.right * 2.6f + Vector3.up * 2f, mc.position - mc.right * 0.5f + mc.forward + Vector3.up, 45); yield return Still("1125-window-behind"); Rig.Mode = CameraRig.View.Chase; yield return Play(0.3f);
            void At3(Vector3 p, FightMap.CarPart part, float dmg) => CarShot(new FightMap.Hit { Car = cop.Car, Part = part, Point = p, Normal = Vector3.up }, dmg, true);
            At3(cop.Car.transform.TransformPoint(new Vector3(0.8f, 0.3f, -1.3f)), FightMap.CarPart.Wheel, 20); Check("tires go flat", HurtOf(cop.Car).Flat != 0, "flat " + HurtOf(cop.Car).Flat);
            windowFire = true; int rounds = Save.ammo[Arms.Guns[0].Ammo]; yield return Play(1.6f); windowFire = false; yield return Still("1126-window-shooting"); Check("you can shoot from it", Save.ammo[Arms.Guns[0].Ammo] < rounds, (rounds - Save.ammo[Arms.Guns[0].Ammo]) + " rounds");
            ducked = true; yield return Play(0.5f); Look(mc.position + mc.forward * 3.4f - mc.right * 3.2f + Vector3.up * 1.7f, mc.position + Vector3.up, 45); yield return Still("1127-ducked"); Check("ducking hides you", !gunner.gameObject.activeSelf, "up " + gunner.gameObject.activeSelf); ducked = false; Rig.Mode = CameraRig.View.Chase;

            // Smoke, fire, and up it goes.
            var target = cop.Car; var tp = target.transform.position; HurtCar(target, 60, true); yield return Play(2); Look(tp + new Vector3(-6, 2.2f, -4), tp + Vector3.up * 1.2f, 50); yield return Still("1128-smoking");
            HurtCar(target, 30, true); yield return Play(2.5f); yield return Still("1129-burning"); tp = target.transform.position; HurtOf(target).BlowAt = Time.time; Look(tp + new Vector3(-8, 2.4f, -3.2f), tp + Vector3.up * 1.6f, 55); yield return null; yield return Play(0.14f); yield return Still("1130-blows-up"); yield return Play(0.3f); yield return Still("1131-a-moment-later"); yield return Play(3); yield return Still("1132-wreck");
            Check("the police car is gone and a wreck is left", !cruisers.Contains(cop) && wrecks.Exists(w => w.go != null && Flat(w.go.transform.position - tp).magnitude < 4), wrecks.Count + " wrecks; a car passing close by can go up with it"); Look(tp + new Vector3(-3.4f, 1.8f, -3), tp + Vector3.up * 0.7f, 50); yield return Still("1133-wreck-close");
            // Yours too, from the inside.
            var mine = MyCar; var spec = MyCar.Spec; stars = 0; Save.wanted = 0; Rig.Mode = CameraRig.View.Chase; HurtCar(MyCar, 85, false); yield return Play(1); yield return Still("1134-get-out"); Check("a warning to get out", HurtOf(MyCar).BlowAt > 0, "yes"); ExitCar(); You.Place(street + new Vector3(-16, 0, 0), 90); Normal(); Rig.ShoulderFrom(90); Rig.Snap(); yield return Until(() => MyCar != mine, 12); yield return Play(0.4f); yield return Still("1135-yours-blows");
            Check("the same car comes back", MyCar != null && MyCar != mine && MyCar.Spec.Full == spec.Full, MyCar == null ? "none" : MyCar.Spec.Full + ", was " + spec.Full); yield return Douse(); if (MyCar != null) MyCar.transform.position = new Vector3(-70, 0, -62);

            // Ten people.
            Clean(); Stand(street, 90); Save.gun = 4; mag = -1; gunOut = true; yield return Play(1); Empty(40); yield return Mem("before the shootout"); long before = Mb();
            for (int i = 0; i < 9; i++) Put(new Vector3(-10 + i % 3 * 4.5f, 0, -58.6f - i / 3 * 3), i % 3 == 0 ? 6 : 5, i < 3 ? Manner.Owls : i < 6 ? Manner.Jacks : Manner.Street, false);
            crouched = true; float worst = 0, from2 = Time.realtimeSinceStartup; int frames = 0;
            for (int i = 0; i < 330; i++)
            {
                Hold(); frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (i == 60 || i == 200) yield return Still(i == 60 ? "1136-ten-people" : "1138-ten-people-later");
                if (i == 110 || i == 220) { var f = foes.Find(o => o.Active); if (f != null) { aimPoint = f.Pos; Save.throwables[0] = Save.throwables[1] = 5; PressToss(i == 110 ? Thrown.Kind.Frag : Thrown.Kind.Molotov); } } if (i == 160) yield return Still("1137-after-grenade"); yield return null;
            }
            Note("INFO  " + frames + " frames, " + ((Time.realtimeSinceStartup - from2) * 1000 / frames).ToString("0") + " ms each, slowest " + (worst * 1000).ToString("0") + " ms (this machine has no graphics card)");
            yield return Mem("after the shootout"); long after = Mb(); Check("the shootout stays light", after - before < 50, "+" + (after - before) + " MB");

            // Vic's tray.
            Clean(); gunOut = crouched = false; Normal(); yield return Play(0.4f); OpenVicArms(); yield return null; yield return snap("1139-vic", 0.4f); Hud.CloseModal();
            foreach (var c in parked) if (c != null) Destroy(c.gameObject);
            PocketPet.Surf.Wet = 0; Time.captureDeltaTime = 0;
            Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors));
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
            Application.logMessageReceived -= hook;
        }
    }
}
