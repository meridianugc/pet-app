using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "escape" (shots 2650-2749): the last two missions down the mine, played from the morning Teo is caught to the
    /// border, by somebody who walks to the ring, hits whoever is near and hits gates. escape-report.txt has PASS or FAIL.
    public partial class Life
    {
        IEnumerator EscapeShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 2650; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "escape-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook; ThumbWatch = true;
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(34, t.Length)); }
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { if (pic > 2745) yield break; Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"    picture {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            IEnumerator Both(string name) { bool was = muleInside; MuleView(true); yield return PitWait(0.4f); yield return Still(name); MuleView(false); yield return PitWait(0.7f); yield return Still(name + "-behind"); MuleView(was); yield return null; }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 14 * 60; Save.mine = new MineSave { next = 4, door = true, built = new List<string> { "Tips", "Legs", "Chest", "ArmL", "ArmR", "Head", "Lamp", "Back" }, picks = new List<string> { "builder", "both", "arm" } }; CameraRig.ThirdPerson = false; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 60;
            { var gone = new List<string>(); foreach (string a in "eyes shield man-standing boxing-glove door elevator house airplane fire".Split(' ')) if (ActIcons.Art(a) == null) gone.Add(a); Check("every picture is there", gone.Count == 0, string.Join(", ", gone)); }
            { var gone = new List<string>(); foreach (string a in "suit_breath suit_burn under_hiss under_works under_alarm".Split(' ')) if (AirSounds.Clip(a) == null) gone.Add(a); Check("every sound is there", gone.Count == 0, string.Join(", ", gone)); }
            float money = Save.money, minute = Save.minute, before = Memory_(), top = 0; var from = You.transform.position; GoToMine(); float wait = Time.realtimeSinceStartup; while ((!InMine || mineBusy) && Time.realtimeSinceStartup - wait < 60) yield return null; Check("you're down there", InMine && !mineBusy); if (!InMine) { Note("1 FAILED"); yield break; }

            Time.captureDeltaTime = 1 / 30f; blind = true; Rig.Cam.cullingMask = 0; tourDies = true; muleRang = muleBlows = muleSeared = 0; int fell = 0, rangOn9 = 0; bool wasDown = false, bolt = false, gunShot = false, ran = false, rocketPic = false; var stick = Vector2.zero; muleStick = () => stick; string goal = "", place = ""; float goalSince = 0, stepAt = -9, sayAt = 0, dialAt = 0, began = Time.time, walked = 0, out_ = 0, tapAt = 0, pathAt = -9, farSince = 0; int was = Pit.next, talks = 0, lastLevel = -1, jumps = 0; var seen = new HashSet<string>(); var last = Vector3.zero; List<Vector2Int> way = null; float hurtMost = 0; bool died = false, deadUp = false, torched = false; int locks = 0; bool locked = false;
            while (InMine && Pit.next < PitMissions && Time.time - began < 3000)
            {
                yield return null; if (mine == null || !InMine) break; float now = Time.time; var me = muleOn ? muleAt : You.transform.position; float step = Flat(me - last).magnitude; if (step < 1) walked += step; last = me; stick = Vector2.zero; if (mine.Id != place) { place = mine.Id; top = Mathf.Max(top, Memory_()); Note($"---- {place} at {now - began:0} s, memory {Memory_():0.00} GB"); way = null; continue; }
                if (muleOn && place == "mine" && !cuffed) { rangOn9 = muleRang; if (muleHull < 100 && seen.Add("rifles hurt")) Check("rifles never hurt it", false, $"hull {muleHull:0}"); } if (muleFell != wasDown) { wasDown = muleFell; if (wasDown) { fell++; Note($"  knocked down on level {MuleLevel} at {now - began:0} s"); } }
                if (muleOn && !rocketPic && pitRockets.Count > 0 && pitRockets[0].T != null && Flat(pitRockets[0].T.position - me).magnitude < 9) { rocketPic = true; yield return Still("rocket-coming"); } if (muleOn && !gunShot && heavies.Exists(h => h.Kind == BigGun && h.Phase == 2)) { gunShot = true; yield return PitWait(0.4f); yield return Both("big-gun"); } if (muleOn && !ran && foes.Exists(f => f.Fled && f.Leaving && Flat(f.Pos - me).magnitude < 12 && Vector3.Dot(Flat(f.Pos - me).normalized, MuleAhead) > 0.7f)) { ran = true; yield return Both("they-run"); } if (muleOn && !bolt && shellBoxes.Exists(c => c.Gone)) { bolt = true; yield return Both("shells-go-up"); } if (muleOn && muleRang > 25 && seen.Add("dents")) yield return Both("bullets-bounce"); if (place == "climb" && lineFrom > 0 && now > lineFrom + 1 && shellBoxes.Count > 0 && seen.Add("line")) yield return Both("all-of-them-fire");
                if (Pit.next != was) { Note($"---- mission {was + 1} done at {now - began:0} s"); was = Pit.next; } if (!mine.Grid.Stand(me, 0.05f)) { if (out_ == 0) Note($"  in a wall at {me - mine.O:0.0}"); out_ += Time.deltaTime; } if (MuleStuck != locked) { locked = MuleStuck; if (locked) { locks++; if (seen.Add("locked")) yield return Both("too-hot"); } }
                if (muleOn && place == "climb" && climbAt != lastLevel) { lastLevel = climbAt; Note($"  level {MuleLevel} at {now - began:0} s, hull {muleHull:0}, heat {muleHeat:0.00}, plates gone {muleLost}, {foes.Count} guards"); }
                if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = now; if (now - dialAt > 0.9f) { yield return Still("choice"); Hud.CloseModal(); chose = 0; dialAt = 0; } continue; } dialAt = 0;
                if (now - sayAt > 2.4f) { sayAt = now; if (!workOn && goalAt == null && ++talks % 4 == 1 && talks < 80) yield return Still("talk"); skip = true; }
                string g = chip.gameObject.activeSelf ? chipText.text : ""; string key = g + (muleOn && place == "climb" ? MuleLevel : ""); if (key != goal) { goal = key; goalSince = now; farSince = now; way = null; if (g != "" && seen.Add(key)) { yield return PitWait(1.0f); if (muleOn) yield return Both(Slug(g)); else yield return Still(Slug(g)); Note("  goal: " + g); } continue; }
                if (muleOn && workOn && !cuffed) { if (now > workedAt + 0.5f && now - goalSince > 1) { if (mineUi.gameObject.activeSelf) ThumbWork(); else Note("  no button for " + workWord); workedAt = now; } continue; }
                if (cuffed || mulePinned || g == "") { goalSince = now; continue; }

                if (!muleOn)
                {
                    if (goalAt == null) { goalSince = now; continue; } float off = Flat(goalAt.Value - me).magnitude; if (workOn && off < workReach * 0.9f) { if (now > workedAt + 0.45f) ThumbWork(); } else if (now - stepAt > 1.6f) { stepAt = now; You.Run = true; You.WalkTo(goalAt.Value); }
                    if (place == "saltflat" && me.z - mine.FlatO.z > 110 && seen.Add("flat on foot")) { Rig.SetFirstPerson(false); yield return PitWait(0.8f); yield return Still("on-foot"); Rig.SetFirstPerson(true); }
                    if (now - goalSince > 130) { Check("you can get to \"" + g + "\"", false, $"{off:0.0} m away at {me - mine.O:0.0}"); goalSince = now; You.ResetAll(); You.Place(Dig(goalAt.Value.x - mine.O.x, goalAt.Value.z - mine.O.z), 0); } continue;
                }
                if (workOn && Flat(workAt - me).magnitude < workReach) { if (now > workedAt + 0.5f) { if (seen.Add("press " + workWord)) yield return Still(Slug(workWord)); ThumbWork(); } continue; }
                if (place == "saltflat") { float z = me.z - mine.FlatO.z; foreach (var (at, n) in new[] { (24f, "salt-one"), (54f, "salt-two"), (68f, "salt-three") }) if (z > at && seen.Add(n)) yield return Both(n); }

                // Whoever is nearest and can be seen, or the ring; round the pillars by the map.
                Foe foe = null; float near = 99; foreach (var f in foes) if (f.Active) { float m = Flat(f.Pos - me).magnitude; if (m < near) { near = m; foe = f; } }
                Vector3? to = foe != null && near < 26 ? foe.Pos : goalAt; if (to == null) { goalSince = now; continue; } var d = Flat(to.Value - me); bool fighting = foe != null && near < 26;
                if (fighting && near < 9 && near > 4 && seen.Add("fight" + (place == "climb" ? MuleLevel : "9"))) { suitYaw = Quaternion.LookRotation(d).eulerAngles.y; suitTilt = 0; yield return PitWait(0.3f); yield return Both("guards-on-" + (place == "climb" ? MuleLevel : "9")); }
                var next = MuleWay(me, to.Value);
                bool gateNear = false; Vector3 gateAt = default; if (place == "climb") for (int i = 0; i < mine.PitGates; i++) if (!mine.PitGateOpen(i) && Flat(mine.PitGateAt(i) - me).magnitude < 2.2f) { gateNear = true; gateAt = mine.PitGateAt(i); } if (place == "climb" && g == "Get him out" && Flat(mine.O + new Vector3(62, 0, 113.8f) - me).magnitude < 3) { gateNear = true; gateAt = mine.O + new Vector3(62, 0, 113.8f); } if (place == "mine" && !doorDown && Flat(mine.MineDoorAt - me).magnitude < 2.4f) { gateNear = true; gateAt = mine.MineDoorAt; }
                var face = fighting && near < 2.6f ? d : gateNear && !fighting ? Flat(gateAt - me) : Flat(next - me); if (face.sqrMagnitude > 0.01f) suitYaw = Mathf.MoveTowardsAngle(suitYaw, Quaternion.LookRotation(face).eulerAngles.y, 220 * Time.deltaTime); suitTilt = Mathf.MoveTowards(suitTilt, 0, 60 * Time.deltaTime); bool facing = Vector3.Angle(Quaternion.Euler(0, suitYaw, 0) * Vector3.forward, face) < 30;
                if (facing && !(fighting && near < 1.5f) && !(gateNear && Flat(gateAt - me).magnitude < 0.9f)) stick = new Vector2(0, muleHeat > 0.8f ? 0.8f : 1);
                // The first gate with the torch, the others with the fist.
                if (gateNear && !fighting && place == "climb" && climbAt == 1 && !torched) { if (!muleHeld) PressMule(true); if (muleTorch && now - muleDown > 0.8f && seen.Add("torch")) { yield return Both("torch"); } if (muleHeat > 0.85f) { PressMule(false); torched = true; } }
                else if ((fighting && near > 2 && near < 6.4f || g == "Hold the flame on the shells" && Flat(to.Value - me).magnitude < 6.5f) && facing && muleHeat < (muleHeld ? 0.9f : 0.55f)) { if (!muleHeld) PressMule(true); if (!fighting) stick = Vector2.zero; if (muleTorch && now - muleDown > 0.7f && seen.Add(fighting ? "flame" : "flame on shells")) yield return Both(fighting ? "flame" : "flame-on-shells"); }
                else { if (muleHeld) PressMule(false); if ((fighting && near < 2.3f || gateNear && !fighting) && facing && now > tapAt && muleHeat < 0.92f) { tapAt = now + 0.75f; PressMule(true); PressMule(false); if (gateNear && seen.Add("hit" + (place == "climb" ? MuleLevel : "9"))) { yield return PitWait(MuleSuit.Lands + 0.05f); yield return Still("hit-" + (place == "climb" ? MuleLevel : "9")); } } }
                hurtMost = Mathf.Max(hurtMost, 100 - muleHull);
                // Once, on level six, it's shot to a stop.
                if (place == "climb" && climbAt == 2 && fighting && !died) { died = true; muleFell = true; Note("  (shot to a stop, for the test)"); } if (died && !deadUp && !muleFell && place == "climb" && climbAt == 2 && muleHull > 99) { deadUp = true; yield return Still("up-again"); }
                if (now - goalSince > 200) { jumps++; Check("you can get through \"" + g + "\"", false, $"at {me - mine.O:0.0}, next {next - mine.O:0.0}, {foes.FindAll(f => f.Active).Count} guards left{(wayNone ? ", and NO way there is wide enough" : "")}"); goalSince = now; if (foe != null) { FoesGone(); foreach (var f in foes.FindAll(x => x.Active).ToArray()) Remove(f); } var p = mine.MineNear(to.Value.x - mine.O.x, to.Value.z - mine.O.z, 0.5f); MulePut(p, suitYaw); }
            }
            blind = false; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; muleStick = null; Check("both missions finished", Pit.next >= PitMissions, $"at {Pit.next}, {Time.time - began:0} s of the game"); Check("walked it", walked > 500, $"{walked:0} m, moved by hand {jumps} times"); Check("never inside a wall", out_ < 1, $"{out_:0.0} s"); Check("bullets ring off it", rangOn9 > 20, $"{rangOn9} on level nine, {muleRang} in all"); Check("rockets and the big gun hurt", muleBlows > 2, $"{muleBlows} blows, {hurtMost:0} of 100 at most, knocked down {fell} times, {muleSeared} set alight, locked up {locks} times"); Check("never stuck on one fight", fell < 6, $"{fell}"); Check("the shells at the mouth went up", mouthBlew); Check("up again at the last gate", deadUp); Note("  picks: " + string.Join(", ", Pit.picks) + $", memory at most {top:0.00} GB");
            wait = Time.realtimeSinceStartup; while ((InMine || mineBusy) && Time.realtimeSinceStartup - wait < 40) { skip = true; yield return null; } yield return new WaitForSecondsRealtime(1.5f); Check("home again", !InMine && ShopIn == null && !muleOn && !InPlane && You.gameObject.activeSelf && Flat(You.transform.position - from).magnitude < 1.5f, You.transform.position.ToString("0.0")); Check("nothing at home moved on", Mathf.Abs(Save.minute - minute) < 12 && Save.money == money, $"{Save.minute - minute:0.0} min, {Save.money - money:0}"); Check("the light's back", !WarLight.On && CameraRig.Cave == null && FightMap.Exact == null && WarLight.Moon == 1 && foes.Count == 0); yield return Still("home");

            // Coming back to a checkpoint: straight to level four with the plates you had.
            Pit.next = 5; Pit.level = 4; Pit.lost = 4; GoToMine(); wait = Time.realtimeSinceStartup; while ((!muleOn || mineBusy) && Time.realtimeSinceStartup - wait < 40) yield return null; yield return PitWait(2); Check("back at the gate you got to", muleOn && climbAt == 4 && muleLost == 4 && mine.PitGateOpen(3) && !mine.PitGateOpen(4), $"level {MuleLevel}, {muleLost} plates gone"); yield return Still("checkpoint"); LeaveMine(); wait = Time.realtimeSinceStartup; while ((InMine || mineBusy) && Time.realtimeSinceStartup - wait < 40) yield return null; yield return new WaitForSecondsRealtime(1.5f); Check("home from halfway", !InMine && !muleOn && !InPlane && You.gameObject.activeSelf && You.Grid == mineGridWas);
            Note($"memory {before:0.00} GB before, {Memory_():0.00} GB after"); Check("it's all put away", Memory_() - before < 0.05f, $"{(Memory_() - before) * 1000:0} MB more"); Application.logMessageReceived -= hook; ThumbWatch = false; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }

        // ---------- How the pilot finds its way ----------

        List<Rect> wayEdges; byte[] wayFree; int[] wayFar; readonly List<int> wayRow = new List<int>(); Vector3 wayTo; int wayW, wayD; bool wayNone;
        /// By quarter meters and with the Mule's own width, so it never heads for a gap it can't fit through. From here toward there: the next spot in a straight line.
        Vector3 MuleWay(Vector3 me, Vector3 to)
        {
            const float C = 0.25f, Room = 0.48f; var g = mine.Grid; var o = new Vector3(g.MinX, 0, g.MinZ); wayW = Mathf.RoundToInt(g.Width / C); wayD = Mathf.RoundToInt(g.Depth / C); int size = wayW * wayD;
            Vector3 At(int i) => o + new Vector3((i % wayW + 0.5f) * C, 0, (i / wayW + 0.5f) * C); int Of(Vector3 p) => Mathf.Clamp((int)((p.x - o.x) / C), 0, wayW - 1) + Mathf.Clamp((int)((p.z - o.z) / C), 0, wayD - 1) * wayW;
            bool changed = wayEdges != g.Edges || wayFree == null || wayFree.Length != size; if (changed) { wayEdges = g.Edges; wayFree = new byte[size]; wayFar = new int[size]; }
            bool Free(int i) { if (wayFree[i] == 0) wayFree[i] = (byte)(g.Stand(At(i), Room) ? 1 : 2); return wayFree[i] == 1; }
            if (changed || Flat(to - wayTo).sqrMagnitude > 1)
            {
                // How far every spot is from where it's going.
                wayTo = to; System.Array.Clear(wayFar, 0, size); wayRow.Clear(); for (float r = 0; r < 3 && wayRow.Count == 0; r += 0.5f) for (int a = 0; a < 16; a++) { int i = Of(to + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * r); if (wayFar[i] == 0 && Free(i)) { wayFar[i] = 1; wayRow.Add(i); } }
                for (int k = 0; k < wayRow.Count; k++) { int i = wayRow[k], x = i % wayW, z = i / wayW; for (int d = 0; d < 4; d++) { int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = z + (d == 2 ? 1 : d == 3 ? -1 : 0); if (nx < 0 || nz < 0 || nx >= wayW || nz >= wayD) continue; int n = nx + nz * wayW; if (wayFar[n] != 0 || !Free(n)) continue; wayFar[n] = wayFar[i] + 1; wayRow.Add(n); } }
            }
            int here = -1, least = int.MaxValue; int cx = Of(me) % wayW, cz = Of(me) / wayW; for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { int nx = cx + x, nz = cz + z; if (nx < 0 || nz < 0 || nx >= wayW || nz >= wayD) continue; int n = nx + nz * wayW; int score = wayFar[n] + (x * x + z * z) * 3; if (wayFar[n] > 0 && score < least) { least = score; here = n; } }
            wayNone = here < 0; if (wayNone) return to; var best = At(here);
            for (int s = 0; s < 14 && wayFar[here] > 1; s++)
            {
                int x = here % wayW, z = here / wayW, next = here; for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= wayW || nz >= wayD) continue; int n = nx + nz * wayW; if (wayFar[n] > 0 && wayFar[n] < wayFar[next]) next = n; }
                if (next == here) break; here = next; var q = At(here); bool clear = true; float len = Flat(q - me).magnitude; for (float d = 0.2f; clear && d < len; d += 0.2f) clear = g.Stand(Vector3.Lerp(me, q, d / len), 0.47f); if (!clear && s > 1) break; best = q;
            }
            best.y = me.y; return best;
        }
    }
}
