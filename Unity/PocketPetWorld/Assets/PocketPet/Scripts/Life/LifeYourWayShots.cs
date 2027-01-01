using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "anyshot" (pictures 3440-3459): at Josie's bag by the pier, with the mission's own guards, every kind of gun,
    /// standing, crouched and prone, near and far, noticed or not, and your car as cover. "runover" (3460-3479): your car
    /// against people at home and in Los Angeles, and against police cars. Report: yourway-report.txt.
    public partial class Life
    {
        IEnumerator YourWayShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "yourway-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            bool free = false;      // the police may come
            void Hold() { Save.hp = 100; if (!free) { Save.wanted = 0; copClock = cruiserClock = 99; stickCallAt = -1; } if (gunOut) lastShotAt = Time.time; }
            int mask = Rig.Cam.cullingMask;      // nothing is drawn between pictures
            IEnumerator Play(float secs, Action each = null) { float end = Time.time + secs; Rig.Cam.cullingMask = 0; while (Time.time < end) { Hold(); each?.Invoke(); yield return null; } Rig.Cam.cullingMask = mask; }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Eye(Vector3 from, Vector3 at, float fov = 45) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); }
            void Normal() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; }
            // In the West before anything waits, or the game puts the West away again.
            void GoWest(Vector3 at)
            {
                var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
                Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; at.y = Abroad.Level(at.x, at.z, 400); You.Place(at, 0); Abroad.Feet = at.y;
            }
            IEnumerator Settle(Vector3 at, float yaw) { You.Place(at, yaw); Abroad.Feet = at.y; Normal(); Rig.ShoulderFrom(yaw); Rig.Snap(); yield return Play(4); for (int w = 0, had = -1; w < 30 && (w < 4 || had != Abroad.Here.Solids.Count); w++) { had = Abroad.Here.Solids.Count; yield return Play(1.5f); } }

            Time.captureDeltaTime = 1 / 20f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); CameraRig.ThirdPerson = false; AimHelp = 0;
            Save.day = 10; Save.minute = 15 * 60; Save.permit = true; Save.bloodOn = 0; Save.carClaimed = true; if (bow != null) Destroy(bow); Save.ammo = new[] { 9000, 9000, 3000, 9000 }; Save.silenced.Clear(); Save.bulletCamOff = true; Save.suppressor = false; Save.faces.Clear();

            if (OnlyShots == "anyshot")
            {
                GoWest(Shore(74, West.C(74) - 60)); var bag = Spot(Shore(74, West.C(74) - 84), 1.6f, false); var road = Flat(Shore(74, West.C(74)) - bag).normalized;
                yield return Settle(Shore(74, West.C(74) - 60), 0); Note("INFO  the bag is at " + bag + ", " + Abroad.Here.Solids.Count + " solids");
                // Along the sand, along the pier's side and up toward the road: the first two open lines are used.
                var ways = new List<Vector3>(); foreach (float turn in new[] { 90f, -90f, 60f, -60f, 120f, 0f }) { var w = Quaternion.Euler(0, turn, 0) * road; bool open = true; for (float d = 3; d <= 92 && open; d += 2) { var p = bag + w * d; if (!WalkableHere(p) || Mathf.Abs(Abroad.Level(p.x, p.z, p.y + 3) - bag.y) > 2.5f) open = false; } if (open) ways.Add(w); }
                Note("INFO  " + ways.Count + " open lines to shoot along"); if (ways.Count == 0) ways.Add(Quaternion.Euler(0, 90, 0) * road);
                int pic = 3440;
                Vector3 From(float d, Vector3 w) { var p = bag + w * d; p.y = Abroad.Level(p.x, p.z, p.y + 3); return p; }
                List<Foe> Guards(bool calm) { ClearFoes(); var l = new List<Foe>(); int[] guns = { 5, 6, 5 }; for (int i = 0; i < 3; i++) { var f = Bad(bag + Quaternion.Euler(0, i * 120 + 20, 0) * Vector3.forward * (i < 2 ? 3.4f : 8.5f), guns[i], 62, calm, "Crane's man", bag); f.Body.transform.position = StandsAt(f.Pos); f.NextShot = f.Think = Time.time + 9999; l.Add(f); } return l; }
                Vector3 StandsAt(Vector3 p) { p.y = Abroad.Level(p.x, p.z, p.y + 3); return p; }
                var spots = new (string name, Func<BodyParts, Vector3> at)[] { ("forehead", b => b.Head + Vector3.up * 0.085f), ("head", b => b.Head), ("chin", b => b.Head - Vector3.up * 0.075f), ("chest", b => b.Chest) };
                Foe Outside(List<Foe> l, Vector3 me) { Foe best = null; float far = 1e9f; foreach (var f in l) { float d = Flat(f.Pos - me).magnitude; if (d < far) { far = d; best = f; } } return best; }

                // ---------- Flat on the sand with a sniper ----------
                int barrett = Mathf.Max(0, Array.FindIndex(Arms.Guns, g => g.Type == Arms.SniperRifle && g.Name.ToLower().Contains("barrett"))); var rifles = new List<int>(); for (int i = 0; i < Arms.Guns.Length; i++) if (Arms.Guns[i].Type == Arms.SniperRifle) rifles.Add(i);
                Save.guns = new List<int>(rifles); foreach (int key in new[] { GunKey("ak47") }) Save.guns.Add(key); int shots = 0, hits = 0, head = 0, headTried = 0; bool still = false;
                IEnumerator Prone(int gun, float d, int spot, bool calm, Vector3 way)
                {
                    Save.gun = gun; Save.guns = new List<int> { gun }; var me = From(d, way); var l = Guards(calm); var f = Outside(l, me); float yaw = Quaternion.LookRotation(Flat(f.Pos - me)).eulerAngles.y; You.Place(me, yaw); Abroad.Feet = me.y; Normal(); Rig.ShoulderFrom(yaw); Rig.Snap(); yield return Play(0.3f);
                    ProneHere(); if (!Sniping) { Check("you can lie down " + d + " m away", false, NestBlocked(Save) ?? "no reason"); yield break; }
                    yield return Play(0.3f); inMag = 5; boltAt = 0; ScopeUp(true); wind = Vector3.zero; bool fired = false; int had = bullets.Count; float off = 9;
                    for (int i = 0; i < 160 && !fired; i++)
                    {
                        var to = spots[spot].at(BodyParts.Of(f.Body)) - Rig.Cam.transform.position; var q = Quaternion.LookRotation(to).eulerAngles; var now = Rig.Cam.transform.eulerAngles; aimYaw += Mathf.DeltaAngle(now.y, q.y); aimPitch += Mathf.DeltaAngle(now.x, q.x); breath = 1; holding = true; Hold(); yield return null;
                        off = Vector3.Angle(Rig.Cam.transform.forward, spots[spot].at(BodyParts.Of(f.Body)) - Rig.Cam.transform.position) * Mathf.Deg2Rad * d; if (i > 6 && off < 0.02f) { if (!still && spot == 0 && d > 40) { still = true; yield return Still(pic++ + "-prone-on-his-forehead"); continue; } SniperFire(); fired = true; }
                    }
                    yield return Play(0.6f); bool down = !f.Active; shots++; if (down) hits++; if (spot < 3) { headTried++; if (f.HitPart == BodyParts.Part.Head) head++; }
                    if (!down || !fired) { Note("MISS  prone, " + Arms.Guns[gun].Name + ", " + d + " m, " + spots[spot].name + (calm ? ", unnoticed" : ", noticed") + ": " + (fired ? "stopped by " + (gunStopped == "" ? "nothing" : gunStopped) : "never on target, " + off.ToString("0.00") + " m off")); if (pic < 3446) yield return Still(pic++ + "-missed"); }
                    LeaveNest(false); yield return Play(0.2f); if (shots % 8 == 0) { Note("INFO  " + shots + " prone shots so far, " + hits + " down"); yield return Still("3458-along-the-way"); }
                }
                foreach (float d in new[] { 15f, 30f, 49f, 75f, 90f }) for (int s = 0; s < 4; s++) yield return Prone(barrett, d, s, s % 2 == 0, ways[s % Mathf.Min(2, ways.Count)]);
                foreach (int g in rifles) if (g != barrett) { yield return Prone(g, 49, 0, true, ways[0]); yield return Prone(g, 49, 3, false, ways[0]); }
                Check("prone: every shot on them kills", shots > 0 && hits == shots, hits + " of " + shots); Check("prone: a shot at the head counts as the head", head >= headTried * 0.9f, head + " of " + headTried);
                { var me = From(49, ways[0]); var l = Guards(true); yield return Prone(barrett, 49, 1, true, ways[0]); yield return Play(1.5f); int woke = foes.FindAll(f => f.Active && (!f.Calm || f.Wary > 0.3f)).Count; Check("the others hear it", woke == foes.FindAll(f => f.Active).Count, woke + " of " + foes.FindAll(f => f.Active).Count); }

                // ---------- Every other kind, standing and crouched ----------
                var kinds = new List<int>(); var seen = new HashSet<int>(); for (int i = 0; i < Arms.Guns.Length; i++) { var g = Arms.Guns[i]; if (g.Type == Arms.SniperRifle || seen.Add(g.Type)) kinds.Add(i); } Save.guns = new List<int>(kinds); int tried = 0, hit = 0, firsts = 0; var poor = new List<string>();
                foreach (int g in kinds) foreach (bool low in new[] { false, true }) foreach (float d in Arms.Guns[g].Type == Arms.Shotgun ? new[] { 8f, 18f } : Arms.Guns[g].Type < Arms.Shotgun ? new[] { 12f, 35f } : new[] { 20f, 49f, 90f })
                {
                    var way = ways[0]; var me = From(d, way); var l = Guards(!low); var f = Outside(l, me); float yaw = Quaternion.LookRotation(Flat(f.Pos - me)).eulerAngles.y; You.Place(me, yaw); Abroad.Feet = me.y; Normal(); Rig.ShoulderFrom(yaw); Rig.Snap(); Save.gun = g; mag = -1; gunOut = true; crouched = low; aimOn = true; yield return Play(0.8f);
                    int spot = tried % 2 == 0 ? 1 : 3; int used = 0; float hp = f.Hp;
                    for (int i = 0; i < 8 && f.Active && f.Hp >= hp; i++)
                    {
                        for (int k = 0; k < 14 || k < 70 && !aimOnFoe; k++) { var to = spots[spot].at(BodyParts.Of(f.Body)) - Rig.Cam.transform.position; var q = Quaternion.LookRotation(to).eulerAngles; var now = Rig.Cam.transform.eulerAngles; Rig.Yaw += Mathf.DeltaAngle(now.y, q.y); Rig.ShoulderPitch += Mathf.DeltaAngle(now.x, q.x); aimOn = true; Hold(); yield return null; }
                        bloom = 0; nextShot = 0; reloadUntil = 0; TryFire(); used++; yield return null;
                    }
                    tried++; bool ok = !f.Active || f.Hp < hp; if (ok && used == 1) firsts++; if (ok) hit++; else Note("MISS  " + (low ? "crouched" : "standing") + ", " + Arms.Guns[g].Name + ", " + d + " m, " + spots[spot].name + ", aimed at " + (aimOnFoe ? "them" : "something else, " + (aimPoint - Rig.Cam.transform.position).magnitude.ToString("0") + " m away")); if (ok && used > 3) poor.Add(Arms.Guns[g].Name + " at " + d + " m took " + used);
                    if (tried % 10 == 1) yield return Still((tried < 90 ? 3459 : 3457) + "-along-the-way"); aimOn = false; gunOut = false; crouched = false;
                }
                Check("standing and crouched: every gun hits what you aim at", hit == tried, hit + " of " + tried + ", " + kinds.Count + " guns"); Note("INFO  " + firsts + " of " + tried + " with the very first shot"); if (poor.Count > 0) Note("INFO  more than three shots: " + string.Join(", ", poor));

                // ---------- Your car between you and them ----------
                {
                    var way = ways[0]; var at = From(38, way); ClearFoes(); MyCar.gameObject.SetActive(true); MyCar.Stop(); var side = Vector3.Cross(Vector3.up, way); int right = 0, covered = 0; string why = "";
                    foreach (int turn in new[] { 1, -1 }) foreach (bool calm in new[] { true, false })
                    {
                        LeaveCover(); gunOut = false; crouched = false; MyCar.transform.SetPositionAndRotation(at + Vector3.up * 0.1f, Quaternion.LookRotation(side * turn)); You.Place(at, 0); EnterCar(); yield return Play(0.6f); var l = Guards(calm); Save.gun = GunKey("ak47"); if (!Save.guns.Contains(Save.gun)) Save.guns.Add(Save.gun); ExitCar(); Normal(); yield return Play(0.2f);
                        bool safe = Vector3.Dot(YouAt - MyCar.transform.position, way) > 0.5f; if (safe) right++; yield return Play(1.8f); if (inCover && cover.Car == MyCar) covered++; why += (safe ? "safe side" : "their side") + (inCover ? ", covered; " : ", not covered (gun " + gunOut + ", map " + FightMap.On + "); ");
                        if (turn == 1 && !calm) { Eye(YouAt + way * 3.2f + side * 2.4f + Vector3.up * 1.7f, MyCar.transform.position + Vector3.up * 0.8f); yield return Still("3450-behind-your-car"); Normal(); }
                        if (inCover && !calm) { var f = Outside(l, YouAt); float hp = f.Hp; for (int i = 0; i < 10 && f.Active && f.Hp >= hp; i++) { for (int k = 0; k < 12; k++) { var to = BodyParts.Of(f.Body).Chest - Rig.Cam.transform.position; var q = Quaternion.LookRotation(to).eulerAngles; var now = Rig.Cam.transform.eulerAngles; Rig.Yaw += Mathf.DeltaAngle(now.y, q.y); Rig.ShoulderPitch += Mathf.DeltaAngle(now.x, q.x); aimOn = true; Hold(); yield return null; } if (i == 0 && turn == 1) yield return Still("3451-over-the-hood"); bloom = 0; nextShot = 0; TryFire(); yield return null; } Check("you hit them from behind your car", !f.Active || f.Hp < hp, f.Hp.ToString("0") + " of " + hp.ToString("0")); aimOn = false; }
                    }
                    Check("you get out on the side away from them", right == 4, right + " of 4"); Check("and straight down behind the car", covered == 4, why); LeaveCover(); gunOut = false; ClearFoes(); MyCar.gameObject.SetActive(false);
                }
            }
            else
            {
                // ---------- Home: people on the sidewalk ----------
                int pic = 3460; Vector3 main = new Vector3(20, 0, -62); You.Place(main, 90); Normal(); Rig.Snap(); yield return Play(6);
                IEnumerator Drive(Avatar who, float speed, Action<bool> done, bool film)
                {
                    var ahead = Flat(who.transform.forward).normalized; var p = who.transform.position; MyCar.gameObject.SetActive(true); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(p - ahead * (speed * 0.9f + 3) + Vector3.up * 0.1f, Quaternion.LookRotation(ahead)); if (!InCar) { You.Place(MyCar.transform.position, 0); EnterCar(); }
                    Rig.Snap(); int down = ranDown + ranDead; MyCar.Launch(speed); bool got = false; float end = Time.time + 2.2f, near = 9, nearV = 0; string doing = "";
                    while (Time.time < end) { if (who == null) break; if (!got && MyCar.Speed < speed * 0.9f) MyCar.Launch(speed); Hold(); yield return null; if (who != null) { var at2 = MyCar.transform.InverseTransformPoint(who.transform.position); if (Mathf.Abs(at2.z) < 2.6f && Mathf.Abs(at2.x) < near) { near = Mathf.Abs(at2.x); nearV = MyCar.Speed; doing = Acting.Of(who) is { } ac ? ac.Now.ToString() : who.TryGetComponent<Scared>(out _) ? "scared" : who.Current; } } if (!got && ranDown + ranDead > down) { got = true; if (film) { yield return Play(0.15f); yield return Still(pic++ + "-hit"); yield return Play(0.35f); yield return Still(pic++ + "-thrown"); } } }
                    MyCar.Stop(); if (!got) Note("INFO  missed: " + (near < 9 ? near.ToString("0.0") + " m to the side at " + nearV.ToString("0") + " m/s, " + doing : "the car never got there, it stands at " + MyCar.transform.position.ToString("0") + (who != null ? " and they at " + who.transform.position.ToString("0") : ""))); done(got);
                }
                int ran = 0, knocked = 0; ranDown = ranDead = 0; var used2 = new HashSet<Avatar>(); var people = Traffic.Crowd; yield return Play(20);
                for (int i = 0; i < 20 && ran < 12; i++)
                {
                    Avatar who = null; var ps = people.Find(q => people.Free(q) && q.Now == StreetCrowd.Doing.Walk && q.Pram == null && !q.OnRoad && Flat(q.P - main).magnitude < 90 && people.BodyOf(q) != null && !used2.Contains(people.BodyOf(q).GetComponent<Avatar>())); if (ps != null) used2.Add(who = people.BodyOf(ps).GetComponent<Avatar>()); if (who == null) { if (InCar) ExitCar(); You.Place(main, 90); yield return Play(6); continue; }
                    ran++; yield return Drive(who, i % 2 == 0 ? 7 : 17, ok => { if (ok) knocked++; }, i < 2);
                }
                Check("home: people can be run over", knocked >= ran * 0.4f && ran >= 6, knocked + " of " + ran + ", " + ranDown + " knocked down, " + ranDead + " dead"); Check("home: some get out of the way, some don't", knocked < ran || ran < 6, knocked + " of " + ran); Check("home: a hard hit can kill", ranDead > 0, ranDead.ToString()); Check("home: a slow one doesn't always", ranDown > 0, ranDown.ToString());

                // ---------- Police cars ----------
                IEnumerator Ram(float speed, int times, Action<int> after)
                {
                    free = false; Save.wanted = 0; ramSum = 0; ramAt = ramSeen = -9; ramsCounted = 0; ClearCruisers(); int n = 0; free = true; copClock = cruiserClock = 99;
                    var spec = new Car.Model { Brand = "", Name = "police", Kit = "police", TopSpeed = 14, Paint = "#1E2A50" }; var at = new Vector3(20, 0, -62); var cop = Car.Spawn(Town.transform, spec, at, 90);
                    for (int i = 0; i < times && Save.wanted == 0; i++) { MyCar.Stop(); cop.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0)); MyCar.transform.SetPositionAndRotation(at - Vector3.right * (speed * 0.25f + 5.2f), Quaternion.Euler(0, 90, 0)); if (!InCar) { You.Place(MyCar.transform.position, 90); EnterCar(); } Rig.Snap(); MyCar.Launch(speed); float end = Time.time + 1.6f; int c0 = ramsCounted; while (Time.time < end && ramsCounted == c0) { copClock = 99; yield return null; } n++; if (i == 0 && speed < 9) yield return Still(pic++ + "-police-bumped"); yield return Play(1, () => copClock = 99); }
                    after(Save.wanted > 0 ? n : 99); Note("INFO  " + speed + " m/s: " + ramsCounted + " hits counted, wanted " + Save.wanted); if (Save.wanted > 0) { yield return Play(3); yield return Still(pic++ + "-they-come-after-you"); } if (cop != null) Destroy(cop.gameObject); free = false; Save.wanted = 0; ClearCruisers();
                }
                int soft = 0, mid = 0, hard = 0; yield return Ram(4.5f, 9, n => soft = n); yield return Ram(10, 6, n => mid = n); yield return Ram(19, 4, n => hard = n);
                Check("bumping a police car gets you chased in the end", soft >= 3 && soft <= 8, soft + " taps"); Check("harder hits get there sooner", hard < mid && mid < soft, hard + " hard, " + mid + " medium, " + soft + " soft"); Check("one real ram is enough", hard == 1, hard.ToString()); if (InCar) ExitCar(); MyCar.gameObject.SetActive(false);

                // ---------- Los Angeles ----------
                var near0 = West.W(-1189.5f, 0, 2120); GoWest(near0); promenades ??= WestWalks(); int walk = 0; float s0 = 0, best = 1e9f; for (int i = 0; i < promenades.Count; i++) { var w = promenades[i]; for (float s = 20; s < w.L[w.L.Count - 1] - 20; s += 6) { float d = Flat(PasserAt(w, s, out _) - near0).sqrMagnitude; if (d < best) { best = d; walk = i; s0 = s; } } }
                var la = PasserAt(promenades[walk], s0, out var along); la.y = Abroad.Level(la.x, la.z, 400); yield return Settle(la, Quaternion.LookRotation(along).eulerAngles.y); float t0 = Time.time; while (passers.Count < WestCrowd && Time.time - t0 < 30) yield return Play(0.5f);
                ran = knocked = 0; ranDown = ranDead = 0; used2.Clear();
                for (int i = 0; i < 12; i++) { var p = passers.Find(q => q.Look != null && !q.Look.Limp && !q.Look.Floored && q.Rest <= 0 && q.Look.isActiveAndEnabled && !used2.Contains(q.Look) && Flat(q.Look.transform.position - la).magnitude < 130); if (p == null) { yield return Play(3); continue; } used2.Add(p.Look); ran++; yield return Drive(p.Look, i % 2 == 0 ? 7 : 17, ok => { if (ok) knocked++; }, i < 2); }
                // ---------- Somebody with a stroller, and whoever walks beside them: never ----------
                {
                    int prams = 0, hitThem = 0; for (int i = 0; i < 8; i++)
                    {
                        var p = passers.Find(q => q.Look != null && !q.Look.Limp && !q.Look.Floored && q.Look.isActiveAndEnabled && !used2.Contains(q.Look) && !q.Jogs && q.Dog == null && Flat(q.Look.transform.position - la).magnitude < 130); if (p == null) { yield return Play(3); continue; }
                        used2.Add(p.Look); if (p.Pram == null) { p.Pram = StreetThings.Pram(transform); p.Busy = 1e9f; } yield return Play(0.1f); prams++; var who = p.Look; yield return Drive(who, i % 2 == 0 ? 7 : 17, _ => { }, i == 0); if (who == null || who.Limp || who.Floored || hitWhen.ContainsKey(who) || Acting.Of(who) is { Now: Acting.Doing.Down }) hitThem++;
                    }
                    Check("Los Angeles: nobody with a stroller is ever hit", prams >= 5 && hitThem == 0, hitThem + " of " + prams);
                }
                Check("Los Angeles: people can be run over", knocked >= ran * 0.4f && ran >= 6, knocked + " of " + ran + ", " + ranDown + " knocked down, " + ranDead + " dead"); Check("Los Angeles: some get out of the way, some don't", knocked < ran || ran < 6, knocked + " of " + ran);
            }
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count.ToString()); foreach (var e in errors) Note(e); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Time.captureDeltaTime = 0;
        }
    }
}
