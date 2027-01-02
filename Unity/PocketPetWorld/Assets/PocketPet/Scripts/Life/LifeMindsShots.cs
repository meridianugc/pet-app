using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "minds" (pictures 3400-3419, film.mjpg): the same things happen on a street in Los Angeles and on Main Street in
    /// Breckenridge: people meet, you pull a gun, shots are fired, you drive at them, somebody is knocked down, and somebody you
    /// hurt sees you again. Report: minds-report.txt.
    public partial class Life
    {
        IEnumerator MindsShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "minds-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            void Hold() { Save.wanted = 0; Save.hp = 100; copClock = cruiserClock = 99; stickCallAt = -1; if (gunOut) lastShotAt = Time.time; }
            IEnumerator Still(string name) { Time.timeScale = 0; bool side = !InCar; if (side) { Rig.Mode = CameraRig.View.Scope; Beside(); } yield return snap(name, 0); if (side) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; } Time.timeScale = 1; }
            string film = Path.Combine(folder, "film.mjpg"); var rt = new RenderTexture(960, 440, 24) { antiAliasing = PictureLooks }; var tex = new Texture2D(960, 440, TextureFormat.RGB24, false);
            // From the curb, next to whoever this is about: from behind you, you'd be in the way.
            List<Mind> cast = null; Vector3 along = Vector3.forward, aim = Vector3.zero; float curb = 1;
            // The side with the road: on the other one the camera stands in a shop.
            void Curb(Vector3 at, Vector3 way) { float Shut(int side) { float n = 0; var r = Vector3.Cross(Vector3.up, way) * side; for (int a = -2; a <= 6; a++) for (int b = 2; b <= 12; b++) if (!Town.Walkable(at + way * (a * 1.5f) + r * (b * 0.5f))) n++; return n; } float right = Shut(1), left = Shut(-1); curb = left < right ? -1 : 1; Note("INFO  filmed from the " + (curb > 0 ? "right" : "left") + " (" + right + " and " + left + " spots taken)"); }
            // Standing people who stay folded at the waist, and people standing inside each other.
            Avatar bent = null; var folded = new Dictionary<Avatar, float>(); var bentOnes = new List<string>(); float inside = 0, looked = 0;
            void Posture(float dt)
            {
                foreach (var p in passers)
                {
                    var a = p.Look; if (a == null || a.Limp || a.Floored || !a.Real || a.Asleep || Flat(a.transform.position - YouAt).magnitude > 25) continue;
                    float tilt = BodyParts.Of(a).Tilt; bool ok = tilt < 27 || (a.Current == "Dance" || Acting.Of(a) is var mv && mv != null && (mv.Now == Acting.Doing.Dance || mv.Now == Acting.Doing.Sway)) && tilt < 45 || BrawlOf(a) != null || GunPose.On(a).Crouch > 0.1f || a.TryGetComponent<WoundPose>(out var w) && !w.Idle; folded[a] = ok ? 0 : (folded.TryGetValue(a, out float had) ? had : 0) + dt;
                    if (folded[a] > 1 && folded[a] - dt <= 1) bent = a; if (folded[a] > 1 && folded[a] - dt <= 1) bentOnes.Add(MindOf(a).High.ToString("0.0") + " high, wound " + a.TryGetComponent<WoundPose>(out _) + ", " + BodyParts.Of(a).Head.y.ToString("0.00") + " at " + a.transform.position.ToString("0.0") + ": " + a.Current + (Scared.On(a) ? " scared" : "") + (Acting.Of(a) is var x && x != null ? " " + x.Now : "") + " " + tilt.ToString("0"));
                    bool close = false; foreach (var q in passers) if (q != p && q.Look != null && q.Rest < 50 && p.Rest < 50 && !q.Look.Limp && Flat(q.Look.transform.position - a.transform.position).sqrMagnitude < 0.3f * 0.3f) close = true; looked += dt; if (close) inside += dt;
                }
            }
            void Beside()
            {
                if (InCar || cast == null) return; var mid0 = Vector3.zero; int n = 0; foreach (var m in cast) if (m.Who != null && n < 5 && Flat(m.Who.transform.position - YouAt).magnitude < 13) { mid0 += m.Who.transform.position; n++; }
                mid0 = n > 0 ? (mid0 / n * 2 + YouAt) / 3 : YouAt + along * 4; aim = (aim - mid0).sqrMagnitude > 100 ? mid0 : Vector3.Lerp(aim, mid0, 0.08f); var right = Vector3.Cross(Vector3.up, along) * curb;
                Rig.Cam.transform.position = aim + right * 4.6f - along * 3.4f + Vector3.up * 2.3f; Rig.Cam.transform.LookAt(aim + Vector3.up * 0.95f); Rig.Cam.fieldOfView = 50;
            }
            void Frame()
            {
                var cam = Rig.Cam; var p = cam.transform.position; var r = cam.transform.rotation; float fov = cam.fieldOfView; Beside(); var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = fov;
                var keep = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 440), 0, 0); tex.Apply(); RenderTexture.active = keep;
                using var s = new FileStream(film, FileMode.Append); var b = tex.EncodeToJPG(88); s.Write(b, 0, b.Length);
            }
            int mask = Rig.Cam.cullingMask;      // nothing is drawn while nobody films: a minute goes by in seconds
            IEnumerator Play(float secs, bool filmed = false, Action each = null) { float end = Time.time + secs; Rig.Cam.cullingMask = filmed ? mask : 0; while (Time.time < end) { Hold(); each?.Invoke(); yield return null; Posture(Time.deltaTime); if (filmed) Frame(); if (bent != null) { var b = bent; bent = null; Time.timeScale = 0; var m0 = Rig.Mode; Rig.Mode = CameraRig.View.Scope; Rig.Cam.cullingMask = mask; Rig.Cam.transform.position = b.transform.position + b.transform.right * 2.6f + Vector3.up * 1.3f; Rig.Cam.transform.LookAt(b.transform.position + Vector3.up); yield return snap("3419-folded", 0); Rig.Mode = m0; if (!filmed) Rig.Cam.cullingMask = 0; Time.timeScale = 1; } } Rig.Cam.cullingMask = mask; }
            void Look(Vector3 at, float yaw) { You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }

            Time.captureDeltaTime = 1 / 20f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); CameraRig.ThirdPerson = true;
            int rifle = GunKey("ak47"); Save.day = 10; Save.minute = 15 * 60; Save.permit = true; Save.bloodOn = 0; Save.guns = new List<int> { 0, rifle }; Save.gun = rifle; Save.ammo = new[] { 900, 900, 300, 900 }; Save.faces.Clear();
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; int pic = 3400; bool cities = OnlyShots == "cities"; PlainCities = !cities; if (cities) pic = 3430; var loud = new Dictionary<string, float>(); var calm = new Dictionary<string, float>();
            foreach (var (name, x, z) in cities ? new[] { ("los-angeles", -1189.5f, 2120f), ("breckenridge", -4170f, 8009f), ("fort-worth", -649f, 6700f) } : new[] { ("los-angeles", -1189.5f, 2120f), ("breckenridge", -4170f, 8009f) })
            {
                promenades ??= WestWalks(); var near0 = West.W(x, 0, z); int walk = 0; float s0 = 0, best = 1e9f;
                for (int i = 0; i < promenades.Count; i++) { var w = promenades[i]; for (float s = 20; s < w.L[w.L.Count - 1] - 20; s += 6) { float d = Flat(PasserAt(w, s, out _) - near0).sqrMagnitude; if (d < best) { best = d; walk = i; s0 = s; } } }
                var mid = PasserAt(promenades[walk], s0, out var way); mid.y = Abroad.Level(mid.x, mid.z, 400); Abroad.Feet = mid.y; gunOut = false; Curb(mid, way); float yaw = Quaternion.LookRotation(way).eulerAngles.y; Look(mid, yaw);
                yield return Play(4); for (int w = 0, had = -1; w < 30 && (w < 4 || had != land.Solids.Count); w++) { had = land.Solids.Count; yield return Play(1.5f); }
                float t0 = Time.time; while (passers.Count < WestCrowd && Time.time - t0 < 30) yield return Play(0.5f);
                Note("INFO  " + name + ": " + passers.Count + " people out walking, " + resters.FindAll(r => r.Out).Count + " sitting, height " + mid.y.ToString("0.0")); Check(name + ": there are people", passers.Count >= 12, passers.Count.ToString());

                // Everybody calm again, and this many of them on the sidewalk ahead of you, coming or going.
                List<Mind> Gather(int n, float from, float gap, bool coming)
                {
                    foreach (var p in passers) if (p.Look != null) { Acting.Drop(p.Look, out _, out _); if (p.Look.TryGetComponent<Scared>(out var sc)) Destroy(sc); WoundPose.Off(p.Look); if (p.Look.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); } foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); fistsOn = false; bumps.Clear(); minds.Clear(); mindSayAt = chatAt = aidAt = 0; alarmAt = firedAt = -99; var l = new List<Mind>();
                    for (int i = 0; i < passers.Count; i++) { var p = passers[i]; if (p.Look == null || p.Look.Limp || !p.Look.isActiveAndEnabled) continue; bool used = l.Count < n; p.Walk = walk; p.S = used ? s0 + from + l.Count * gap : i * 0.6f; p.Aside = p.Want = p.Blocked = p.Through = 0; p.Back = coming; p.Rest = used ? 0 : 99; p.Side = i % 2 == 0 ? 1 : 0.2f; p.Y = mid.y + 0.4f; if (used) l.Add(MindOf(p.Look)); }
                    roundClock = 0; cast = l; along = way; return l;
                }
                string Did(Mind m) => m.Who == null ? "gone" : m.Who.TryGetComponent<Scared>(out var s) ? s.Now.ToString() : Acting.Of(m.Who) is var a && a != null ? a.Now.ToString() : "";

                // ---------- Tour "cities": the same bump, gun, shots and near miss in each place, and what goes on by itself ----------
                if (cities)
                {
                    var all = new Dictionary<string, int>(); int asked = 0, big = 0, mild = 0, none = 0; var crowd = new List<Mind>(); float temper = 0, high = 0; int of = 0;
                    void Tally(List<Mind> who, Dictionary<Mind, string> did) { foreach (var m in who) { asked++; did.TryGetValue(m, out string d); d ??= "nothing"; all[d] = all.TryGetValue(d, out int c) ? c + 1 : 1; if (d is "Yell" or "March" or "Film" or "Run" or "Call" or "Fight") big++; else if (d is "Gaze" or "Stare" or "nothing" or "Wave" or "Smoke" or "Sway") { mild++; if (d == "nothing") none++; } } }
                    for (int turn = 0; turn < 3; turn++)
                    {
                        var did = new Dictionary<Mind, string>(); void See(List<Mind> who) { foreach (var m in who) { var d = BrawlOf(m.Who) != null ? "Fight" : Did(m); if (d != "" && d != "Back" && d != "Leap" && d != "Chat" && !did.ContainsKey(m)) did[m] = d; } }
                        sceneAt = Time.time + 99; crowd = Gather(12, 3.5f, 1.4f, true); foreach (var m in crowd) { temper += m.Temper; high += m.High > 0.4f ? 1 : 0; of++; } Look(mid, yaw); yield return Play(0.7f); gunOut = true; yield return Play(4, turn == 0, () => See(crowd)); gunOut = false; Tally(crowd, did); if (turn == 0) yield return Still(pic++ + "-" + name + "-gun");
                        did.Clear(); sceneAt = Time.time + 99; crowd = Gather(12, 6, 1.6f, true); yield return Play(0.7f); Alarm(YouAt); yield return Play(3, turn == 0, () => See(crowd)); Tally(crowd, did);
                        did.Clear(); sceneAt = Time.time + 99; crowd = Gather(6, 2.5f, 1.5f, true); yield return Play(0.5f); foreach (var m in crowd) Bump(m.Who, way); yield return Play(1.5f, turn == 0, () => See(crowd)); Tally(crowd, did); foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); fistsOn = false; bumps.Clear();
                        did.Clear(); sceneAt = Time.time + 99; crowd = Gather(6, 3, 1.5f, true); yield return Play(0.5f); foreach (var m in crowd) { Feel(m, "car", 0.3f); Acting.Start(m.Who, Acting.Doing.Leap, 0.6f, null, m.Who.transform.position + Vector3.Cross(Vector3.up, way) * 0.6f); StartCoroutine(AfterLeap(m)); } yield return Play(3, turn == 0, () => See(crowd)); Tally(crowd, did);
                    }
                    var told = new List<string>(); foreach (var k in all) told.Add(k.Key + " " + k.Value); loud[name] = 100f * big / asked; calm[name] = 100f * mild / asked; Note("CITY  " + name + ": temper " + (temper / of).ToString("0.00") + ", high " + (100 * high / of).ToString("0") + "%; of " + asked + " reactions " + loud[name].ToString("0") + "% loud, " + calm[name].ToString("0") + "% calm (" + string.Join(", ", told) + ")");
                    // Left alone for a minute and a half.
                    Gather(14, 5, 1.7f, true); scenes.Clear(); sceneAt = 0; Look(mid, yaw); yield return Play(9, true); yield return Still(pic++ + "-" + name + "-life"); yield return Play(12, true); yield return Still(pic++ + "-" + name + "-life-later"); yield return Play(60);
                    var seen0 = new List<string>(); int total = 0; foreach (var k in scenes) { seen0.Add(k.Key + " " + k.Value); total += k.Value; } Check(name + ": things go on by themselves", total >= (name == "fort-worth" ? 1 : 4), string.Join(", ", seen0));
                    foreach (string kind in name == "los-angeles" ? new[] { "rant", "dance", "live" } : name == "breckenridge" ? new[] { "smoke", "gaze", "snow" } : new[] { "howdy" })
                    {
                        sceneAt = Time.time + 99; crowd = Gather(2, 4.5f, 1.4f, true); yield return Play(0.6f); bool on = Begin(kind, crowd[0], crowd[1]); sceneAt = Time.time + 99; yield return Play(4, true); yield return Still(pic++ + "-" + name + "-" + kind); yield return Play(3, true); Check(name + ": " + kind, on, Did(crowd[0]) + " and " + Did(crowd[1]));
                    }
                    continue;
                }

                // ---------- Left alone: they meet, they talk ----------
                chats = rows = 0; var people = Gather(12, 3, 1.3f, true); yield return Play(0.3f); for (int i = 0; i < people.Count; i++) { people[i].NextTalk = 0; if (i % 2 == 0) foreach (var p in passers) if (p.Look == people[i].Who) p.Back = false; }
                Look(mid - way * 4, yaw); float think = 0, slow = 0; int ticks = 0; void Cost() { mindsClock = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); MindsTick(); sw.Stop(); float ms = (float)sw.Elapsed.TotalMilliseconds; think += ms; slow = Mathf.Max(slow, ms); ticks++; }
                yield return Play(9, true); yield return Still(pic++ + "-" + name + "-talking"); yield return Play(8); yield return Play(2, false, Cost); Check(name + ": people stop and talk", chats > 0, chats + " talks, " + rows + " arguments"); Note("INFO  one round of thinking for " + round.Count + " people takes " + (think / ticks).ToString("0.00") + " ms, at most " + slow.ToString("0.00"));
                people = Gather(4, 5, 1.2f, true); yield return Play(0.3f); rows = 0; int falls = 0; people[0].Temper = people[1].Temper = 0.98f; StartCoroutine(Quarrel(people[0], people[1], 6)); Acting.Pair(people[0].Who, people[1].Who, true, 6); yield return Play(3, true); yield return Still(pic++ + "-" + name + "-arguing");
                yield return Play(6, true, () => { if (Did(people[1]) == "Down") falls = 1; }); Note("INFO  the argument ended with " + (falls > 0 ? "a punch" : "words"));

                // ---------- You stand in their way ----------
                people = Gather(10, 3.5f, 1.3f, true); foreach (var m in people) { m.NextTalk = Time.time + 60; m.Temper = Mathf.Min(m.Temper, 0.5f); } inside = looked = 0; Look(mid, yaw); yield return Play(8, true); yield return Still(pic++ + "-" + name + "-round-you"); yield return Play(8);
                int past = 0; foreach (var m in people) if (m.Who != null && Vector3.Dot(m.Who.transform.position - YouAt, way) < -0.5f) past++; Check(name + ": they go round you", past >= 7, past + " of " + people.Count + " got by"); Check(name + ": and not through each other", inside < looked * 0.05f, (100 * inside / Mathf.Max(looked, 0.01f)).ToString("0.0") + "% of the time");

                // ---------- You pull a gun ----------
                people = Gather(10, 3.5f, 1.4f, true); Look(mid, yaw); yield return Play(0.8f); gunOut = true; var kinds = new Dictionary<Mind, string>(); void Watch() { foreach (var m in people) { var d = Did(m); if (d != "" && d != "Back" && !kinds.ContainsKey(m)) kinds[m] = d; } }
                yield return Play(2.2f, true, Watch); yield return Still(pic++ + "-" + name + "-gun-out"); yield return Play(3.5f, true, Watch); var sorts = new HashSet<string>(kinds.Values); gunOut = false; Check(name + ": a gun gets everybody's attention", kinds.Count >= 7, kinds.Count + " of " + people.Count); Check(name + ": and not everybody does the same", sorts.Count >= 3, string.Join(", ", kinds.Values));

                // ---------- Shots ----------
                people = Gather(12, 4, 1.6f, true); yield return Play(0.8f); kinds.Clear(); Alarm(YouAt); float off = 0; yield return Play(1.6f, true, Watch); yield return Still(pic++ + "-" + name + "-shots"); yield return Play(5, true, () => { Watch(); foreach (var m in people) if (m.Who != null && !m.Who.Limp) { var p = m.Who.transform.position; off = Mathf.Max(off, Mathf.Abs(p.y - Abroad.Level(p.x, p.z, p.y + 0.5f))); } });
                Check(name + ": shots scare the street", kinds.Count >= 9, kinds.Count + " of " + people.Count + ": " + string.Join(", ", kinds.Values)); Check(name + ": they keep their feet on the ground", off < 0.45f, off.ToString("0.00") + " m off"); yield return Play(50); int back = 0; foreach (var m in people) if (m.Who != null && !m.Who.TryGetComponent<Scared>(out _)) back++; Check(name + ": and go back to their day", back >= 9, back + " of " + people.Count + ": " + string.Join(", ", people.ConvertAll(Did)));

                // ---------- Your car comes down the sidewalk ----------
                people = Gather(8, 9, 3, false); leaps = hitByCar = yells = 0; kinds.Clear(); MyCar.gameObject.SetActive(true); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(mid - way * 9 + Vector3.up * 0.1f, Quaternion.LookRotation(way)); You.Place(mid - way * 9, yaw); EnterCar(); Rig.Snap(); yield return Play(0.6f); float fast = 0; Dash.ShotGas = 1; yield return Play(2.4f, true, () => fast = Mathf.Max(fast, MyCar.Speed)); yield return Still(pic++ + "-" + name + "-car"); yield return Play(1.5f, true, () => fast = Mathf.Max(fast, MyCar.Speed)); Dash.ShotGas = 0; MyCar.Stop(); yield return Play(5, true);
                Dash.ShotGas = -1; Check(name + ": they jump out of your way", leaps >= 2, leaps + " jumped, " + hitByCar + " hit, " + yells + " shouted, up to " + fast.ToString("0") + " m/s"); if (InCar) ExitCar(); MyCar.gameObject.SetActive(false); yield return Play(0.5f);

                // ---------- One of them is run down ----------
                people = Gather(7, 5, 1.5f, true); Look(mid, yaw); yield return Play(0.8f); foreach (var m in people) { m.Nerve = 0.7f; m.Fear = 0; } people[3].Social = 0.9f; helped = 0; var hurt = people[2]; RunDown(hurt.Who, way * 4, 9); yield return Play(1.7f, true); float head = BodyParts.Of(hurt.Who).Head.y - hurt.Who.transform.position.y; yield return Still(pic++ + "-" + name + "-run-down"); yield return Play(6, true); float up = BodyParts.Of(hurt.Who).Head.y - hurt.Who.transform.position.y;
                Check(name + ": hit by a car they go down, and get up", head < 0.7f && up > 1.2f, "head at " + head.ToString("0.00") + " m, then " + up.ToString("0.00")); Check(name + ": somebody comes to help", helped > 0, helped.ToString());

                // ---------- They remember ----------
                Check(name + ": it's saved", Save.faces.Exists(f => f.deed == "car" && f.like < -20 && f.land == (name == "breckenridge" ? 4 : 1)), Save.faces.Count + " faces"); var saved = JsonUtility.FromJson<LifeSave>(JsonUtility.ToJson(Save)); Check(name + ": and survives closing the game", saved.faces.Count == Save.faces.Count && saved.faces.Count > 0, saved.faces.Count.ToString());
                var face = Save.faces.FindLast(f => f.deed == "car"); foreach (var (kind, temper, nerve, like) in new[] { ("angry", 0.9f, 0.9f, -60f), ("scared", 0.2f, 0.2f, -60f), ("grateful", 0.5f, 0.5f, 60f) })
                {
                    foreach (var dead in Avatar.Live.ToArray()) if (dead != null && dead != You.Look && dead.Limp && !passers.Exists(p => p.Look == dead)) Destroy(dead.gameObject); deadSeen = null; deadClock = 0; yield return null; people = Gather(1, 8, 1, true); Look(mid, yaw); var m = people[0]; Recall(m.Who, face); m.Temper = temper; m.Nerve = nerve; m.Like = like; m.Deed = like > 0 ? "helped" : "car"; recalls = 0; kinds.Clear(); string seen = ""; fistsOn = false; yield return Play(3.2f, true, () => { var d = Did(m); if (d != "" && d != "Back" && seen == "") seen = d; }); if (kind == "angry") yield return Still(pic++ + "-" + name + "-remembers-you"); yield return Play(2.5f, true);
                    Check(name + ": " + kind + ", they know you again", recalls > 0 && seen == (kind == "angry" ? "March" : kind == "scared" ? "Avoid" : "Wave"), seen + (BrawlOf(m.Who) != null ? ", and a fight" : "") + (seen != (kind == "angry" ? "March" : kind == "scared" ? "Avoid" : "Wave") ? ", " + recalls + " recalls, " + Flat(m.Who.transform.position - YouAt).magnitude.ToString("0.0") + " m off, taken " + Taken.On(m.Who) + ", cornered " + cornered.Exists(c => c.Who == m.Who) + ", on " + m.Who.isActiveAndEnabled + ", in the round " + round.Contains(m) + ", friend " + (passers.Find(p => p.Look == m.Who)?.Friend != null) + ", fight " + InFight + ", foes " + foes.Count + ", like " + m.Like.ToString("0") + ", face " + (face != null) : "")); foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); fistsOn = false; yield return Play(0.5f);
                }
            }
            if (cities) { Check("Los Angeles makes more noise than Breckenridge", loud["los-angeles"] > loud["breckenridge"] * 1.4f, loud["los-angeles"].ToString("0") + "% and " + loud["breckenridge"].ToString("0") + "%"); Check("and Breckenridge stays calmer", calm["breckenridge"] > calm["los-angeles"] * 1.5f, calm["breckenridge"].ToString("0") + "% and " + calm["los-angeles"].ToString("0") + "%"); }
            {
                // Shoved, and at that very moment switched off and on, or given a new movement: that bent people for good.
                int tried = 0, straight = 0; string left = "";
                foreach (var p in passers)
                {
                    var a = p.Look; if (tried >= 8 || a == null || a.Limp || a.Floored || !a.isActiveAndEnabled) continue; tried++; WoundPose.On(a).Jolt(a.transform.forward * (tried % 2 == 0 ? 1 : -1), 1.4f); yield return null; yield return new WaitForEndOfFrame();
                    a.gameObject.SetActive(false); a.gameObject.SetActive(true); if (tried > 4) { WoundPose.On(a).Jolt(a.transform.right, 1.4f); yield return null; a.Play("pickup"); a.Play("idle"); }
                    yield return Play(1.6f); float t = BodyParts.Of(a).Tilt; if (t < 24) straight++; else left += " " + t.ToString("0");
                }
                int danced = 0, up = 0; string bentBy = "";
                foreach (var p in passers)
                {
                    var a = p.Look; if (danced >= 6 || a == null || a.Limp || a.Floored || !a.isActiveAndEnabled) continue; Acting.Drop(a, out _, out _); if (a.TryGetComponent<Scared>(out var sc)) Destroy(sc); yield return null; var s = Acting.Start(a, danced % 2 == 0 ? Acting.Doing.Dance : Acting.Doing.Yell, 9, You.transform); if (s == null) continue; danced++; yield return Play(0.6f + danced * 0.13f); yield return new WaitForEndOfFrame();
                    a.gameObject.SetActive(false); a.gameObject.SetActive(true); yield return null; Acting.Drop(a, out _, out _); a.Play("idle"); yield return Play(1.6f); float t = BodyParts.Of(a).Tilt; if (t < 20) up++; else bentBy += " " + t.ToString("0");
                }
                Check("and so do dancers and shouters", danced >= 4 && up == danced, up + " of " + danced + bentBy);
                Check("shoved at a bad moment they still stand straight", tried >= 4 && straight == tried, straight + " of " + tried + left);
            }
            {
                // Blotchy clothes up close in some pictures: which of the three shapes of a person is drawn, and how each of them looks.
                var near = passers.FindAll(p => p.Look != null && p.Look.isActiveAndEnabled && !p.Look.Limp); near.Sort((a, b) => (a.Look.transform.position - YouAt).sqrMagnitude.CompareTo((b.Look.transform.position - YouAt).sqrMagnitude));
                if (near.Count > 0)
                {
                    var a = near[0].Look; var group = a.GetComponentInChildren<LODGroup>(); Time.timeScale = 0; var m0 = Rig.Mode; Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.position = a.transform.position + a.transform.forward * 2.4f + Vector3.up * 1.4f; Rig.Cam.transform.LookAt(a.transform.position + Vector3.up * 1.05f); Rig.Cam.fieldOfView = 50;
                    for (int w = 0; w < 4; w++) yield return null; string drawn = ""; foreach (var q in a.GetComponentsInChildren<SkinnedMeshRenderer>()) drawn += " " + q.name + (q.isVisible ? " drawn" : " not"); Note("INFO  a person at 2.4 m:" + drawn + (group != null ? ", size " + group.size.ToString("0.00") + " scale " + group.transform.lossyScale.y.ToString("0.00") + ", levels " + group.lodCount : ", no levels") + ", bias " + QualitySettings.lodBias + ", fine " + QualitySettings.meshLodThreshold);
                    for (int l = -1; l < 3; l++) { if (group != null) group.ForceLOD(l); yield return null; yield return null; yield return snap((3421 + l) + "-person-level-" + (l < 0 ? "by-itself" : l.ToString()), 0); } if (group != null) group.ForceLOD(-1); Rig.Mode = m0; Time.timeScale = 1;
                }
            }
            {
                // Shoved, and at that very moment switched off and on, or given a new movement: that bent people for good.
                int tried = 0, straight = 0; string left = "";
                foreach (var p in passers)
                {
                    var a = p.Look; if (tried >= 8 || a == null || a.Limp || a.Floored || !a.isActiveAndEnabled) continue; tried++; WoundPose.On(a).Jolt(a.transform.forward * (tried % 2 == 0 ? 1 : -1), 1.4f); yield return null; yield return new WaitForEndOfFrame();
                    a.gameObject.SetActive(false); a.gameObject.SetActive(true); if (tried > 4) { WoundPose.On(a).Jolt(a.transform.right, 1.4f); yield return null; a.Play("Film"); a.Play("idle"); }
                    yield return Play(1.6f); float t = BodyParts.Of(a).Tilt; if (t < 24) straight++; else left += " " + t.ToString("0");
                }
                Check("shoved at a bad moment they still stand straight", tried >= 4 && straight == tried, straight + " of " + tried + left);
            }
            Check("nobody stays folded", bentOnes.Count == 0, string.Join(", ", bentOnes));
            PlainCities = false; Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
