using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "smart" (pictures 3350-3389): fights nobody set the table for. A rival crew's own camp, soldiers starting far
    /// off down a street, a street in Los Angeles and a slope in Breckenridge, each at the distance it really starts at, and
    /// what happens when you slip away. Counts how they spend their time and who did what. Report: smart-report.txt.
    public partial class Life
    {
        IEnumerator SmartShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "smart-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            void Hold() { if (gunOut) lastShotAt = Time.time; Save.wanted = 0; Save.hp = 100; copClock = cruiserClock = 99; }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            void Stand(Vector3 p, float yaw) { LeaveCover(); if (InCar) ExitCar(); You.ResetAll(); You.Place(p, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }

            Time.captureDeltaTime = 1 / 15f; Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); SetSpeed(1);
            int rifle = GunKey("ak47"); Save.day = 10; Save.minute = 15 * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, rifle }; Save.gun = rifle; Save.ammo = new[] { 900, 900, 300, 900 }; Save.money = 5000;
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0;

            // A film of every fight, from over your shoulder and high enough to see who goes where.
            string film = Path.Combine(folder, "film.mjpg"); var rt = new RenderTexture(960, 440, 24) { antiAliasing = PictureLooks }; var tex = new Texture2D(960, 440, TextureFormat.RGB24, false);
            void Frame()
            {
                var cam = Rig.Cam; var p = cam.transform.position; var r = cam.transform.rotation; var was = cam.targetTexture; float fov = cam.fieldOfView; Vector3 mid = Vector3.zero; int n = 0; foreach (var f in foes) if (f.Active) { mid += f.Pos; n++; } if (n == 0) return; mid /= n;
                var to = Flat(mid - YouAt).normalized; cam.transform.position = YouAt + Vector3.up * 3.6f - to * 3.5f; cam.transform.LookAt(mid + Vector3.up * 0.8f); cam.fieldOfView = 42; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(p, r);
                var keep = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 440), 0, 0); tex.Apply(); RenderTexture.active = keep; using var s = new FileStream(film, FileMode.Append); var b = tex.EncodeToJPG(85); s.Write(b, 0, b.Length);
            }

            // One fight: you crouch where you are, shoot now and then and reload now and then; they do what they do.
            IEnumerator Fight(string name, int picture, float secs, int soldiers)
            {
                pushes = nades = fallBacks = searches = blindShots = 0; nextPair = pushNext = nadeNext = 0; satAt = YouAt; satSince = Time.time; crouched = true;
                float behind = 0, down = 0, moving = 0, open = 0, all = 0, pinned = 0, off = 0, slowest = 0, think = 0; int flank = 0, frames = 0, hides = 0; var flankers = new HashSet<Foe>(); var hid = new HashSet<Foe>(); float start = Time.time; bool hurt = false, shot1 = false, shot2 = false; float farthest = 0; var left = 0f;
                while (Time.time - start < secs)
                {
                    float dt = Time.deltaTime, t = Time.time - start; Hold(); crouched = true; if (t % 3 < 0.1f) firedAt = Time.time; if (t > secs * 0.45f && t < secs * 0.45f + 2) reloadUntil = Time.time + 0.5f; else if (t > secs * 0.45f + 2.2f && t < secs * 0.45f + 2.6f) reloadUntil = 0;
                    if (!hurt && t > secs * 0.3f) { hurt = true; foreach (var f in foes) if (f.Active) { f.Hp = f.HpFull * 0.4f; break; } }
                    foreach (var f in foes)
                    {
                        if (!f.Active || f.Calm) continue; all += dt; float v = f.Body.Going.magnitude; if (f.Hp > f.HpFull * 0.5f) f.Hp = f.HpFull;
                        if (f.HasHide && f.Phase > 0) { behind += dt; hid.Add(f); farthest = Mathf.Max(farthest, Flat(f.Pos - YouAt).magnitude); } else if (f.OnKnee) down += dt; else if (v > 0.4f) moving += dt; else open += dt;
                        if (Time.time < f.PinUntil) pinned += dt; if (f.Flanking && flankers.Add(f)) flank++;
                    }
                    var sw = System.Diagnostics.Stopwatch.StartNew(); Direct(); sw.Stop(); think += (float)sw.Elapsed.TotalMilliseconds; slowest = Mathf.Max(slowest, (float)sw.Elapsed.TotalMilliseconds);
                    yield return null; frames++; if (t < 18) Frame();
                    if (!shot1 && t > 7) { shot1 = true; yield return Still(picture + "-" + name); } if (!shot2 && t > secs * 0.7f) { shot2 = true; yield return Still(picture + 1 + "-" + name + "-later"); }
                }
                hides = hid.Count; reloadUntil = 0; float P(float x) => all > 0 ? 100 * x / all : 0; left = off;
                Note("FIGHT " + name + ": " + P(behind).ToString("0") + "% behind something, " + P(down).ToString("0") + "% on a knee, " + P(moving).ToString("0") + "% moving, " + P(open).ToString("0") + "% standing still in the open; " + hides + " used cover (up to " + farthest.ToString("0") + " m off), " + flank + " came round the side, " + pushes + " rushed, " + nades + " grenades, " + fallBacks + " fell back; the plan took " + (think / Mathf.Max(1, frames)).ToString("0.00") + " ms, most " + slowest.ToString("0.0"));
                Check(name + ": nobody just stands in the open", all > 0 && P(open) < 35, P(open).ToString("0") + "%");
            }

            // ---------- The Iron Jacks' own camp ----------
            raidTarget = 2; raidAt = (Town.NearestNode(Rivals[2].Rough) is var node && node != null) ? node.P : Rivals[2].Rough; raidAt.y = 0; raidStage = 3; raidSpawned = false; allies.Clear();
            var away = raidAt + new Vector3(-26, 0, 2); for (int i = 0; i < 40 && !Town.Walkable(away); i++) away = raidAt + Quaternion.Euler(0, i * 29, 0) * Vector3.left * 26;
            Stand(away, Quaternion.LookRotation(raidAt - away).eulerAngles.y); yield return Play(3); SpawnRivals(); gunOut = true; yield return Play(1); foreach (var f in foes) Alert(f); int inside = 0; foreach (var f in foes) if (!Town.Walkable(f.Pos)) inside++;
            Check("nobody starts inside a crate", inside == 0, inside.ToString()); yield return Fight("camp", 3350, 26, 0);
            var faces = new List<FightMap.Face>(); FightMap.Faces(raidAt, 9, faces); int crates = faces.FindAll(f => f.Low).Count; Check("the camp's crates count as cover", crates >= 6, crates + " sides");
            ClearFoes(); EndRaid(null); yield return Play(0.5f); FightMap.Faces(raidAt, 9, faces); Check("and they're gone with the camp", faces.FindAll(f => f.Low).Count < crates, faces.FindAll(f => f.Low).Count + " left");

            // ---------- Soldiers, far off down Main Street ----------
            var street = new Vector3(-26, 0, -62); Stand(street, 90); gunOut = true; yield return Play(2);
            void Team(Vector3 mid, Vector3 way, int n, Manner style) { var side = Vector3.Cross(Vector3.up, way); for (int i = 0; i < n; i++) { var at = mid + way * (i / 2 * 2.6f) + side * ((i % 2 * 2 - 1) * 2.2f); for (int k = 0; k < 12 && (!WalkableHere(at) || FightMap.InCar(at, 0.4f)); k++) at += way * 0.7f; var f = SpawnFoe(0, at, i % 3 == 2 ? 5 : rifle, 80, false); f.Style = style; f.Story = true; } }
            Team(street + Vector3.right * 33, Vector3.right, 6, Manner.Squad); yield return Fight("far-street", 3355, 34, 6);

            // You slip away: they shoot at the old spot, then come looking, and find you in the end.
            var old = YouAt; var gone = Vector3.zero; for (int i = 0; i < 400 && gone == Vector3.zero; i++) { var q = old + Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0) * Vector3.forward * UnityEngine.Random.Range(9f, 22f); if (WalkableHere(q) && !foes.Exists(f => f.Active && Clear(f.Pos, q))) gone = q; }
            if (gone == Vector3.zero) Check("somewhere to slip away to", false, "none");
            else
            {
                searches = blindShots = 0; nadeNext = pushNext = Time.time + 999; firedAt = -99; Stand(gone, 90); gunOut = true; crouched = true; foreach (var f in foes) { f.KnownAt = Time.time - 1; f.Known = old; } float t0 = Time.time, foundAt = -1; int fooled = 0, asked = 0;
                while (Time.time - t0 < 45 && foundAt < 0) { Hold(); firedAt = -99; crouched = true; yield return null; float t = Time.time - t0; if (t > 1.5f && t < 4) foreach (var f in foes) if (f.Active) { asked++; if (Flat(f.Known - old).magnitude < 5) fooled++; } if (t > 6) foreach (var f in foes) if (f.Active && f.Saw) foundAt = t; if (t > 9 && t < 9.1f) yield return Still("3360-looking-for-you"); }
                Check("they don't know you moved", asked > 0 && fooled > asked * 0.6f, fooled + " of " + asked); Check("they shoot at where you were", blindShots > 0, blindShots + " shots"); Check("then they come looking", searches > 0, searches + " of them"); Note("INFO  found you after " + (foundAt < 0 ? "more than 45" : foundAt.ToString("0")) + " s");
            }
            ClearFoes(); yield return Play(0.5f);

            // ---------- The West: a street in Los Angeles, a slope in Breckenridge ----------
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            foreach (var (name, x, z, picture) in new[] { ("los-angeles", -1189.5f, 2120f, 3365), ("breckenridge", -4170f, 8009f, 3370), ("ski-slope", -4196f, 7690f, 3375) })
            {
                var at = West.W(x, 0, z); at.y = Abroad.Level(at.x, at.z, 400); Abroad.Feet = at.y; for (int k = 0; k < 60 && !WalkableHere(at); k++) { at = West.W(x + k % 8 - 4, 0, z + k / 8 * 2); at.y = Abroad.Level(at.x, at.z, 400); }
                Stand(at, 0); yield return Play(4); for (int w = 0, had = -1; w < 30 && (w < 4 || had != land.Solids.Count); w++) { had = land.Solids.Count; yield return Play(2); } gunOut = true; yield return Play(1); var best = Vector3.forward; float room = -1;
                for (int a = 0; a < 360; a += 30) { var w = Quaternion.Euler(0, a, 0) * Vector3.forward; int free = 0; for (float m = 4; m < 36; m += 2) { var q = at + w * m; q.y = PocketPet.Town.GroundY(q.x, q.z, at.y); if (!WalkableHere(q)) break; free++; } if (free > room) { room = free; best = w; } }
                Stand(at, Quaternion.LookRotation(best).eulerAngles.y); gunOut = true; yield return Play(1); Team(at + best * Mathf.Min(24, room * 2), best, 5, name == "breckenridge" ? Manner.Street : Manner.Jacks);
                float low = 999, high = -999; foreach (var f in foes) { low = Mathf.Min(low, f.Pos.y); high = Mathf.Max(high, f.Pos.y); } Note("INFO  " + name + ": you stand at " + YouAt.y.ToString("0.0") + " m, they at " + low.ToString("0.0") + " to " + high.ToString("0.0") + ", open for " + room * 2 + " m, map boxes " + FightMap.Count);
                yield return Fight(name, picture, 24, 0); if (name != "ski-slope") { var near = new List<FightMap.Face>(); FightMap.Faces(YouAt, 20, near); Check(name + ": there are things to hide behind", near.Count > 4, near.Count + " sides"); } float off = 0; foreach (var f in foes) if (f.Active) off = Mathf.Max(off, Mathf.Abs(EyeOf(f.Pos).y - f.Pos.y - 1.55f)); Check(name + ": they look and shoot from their own height", off < 0.3f, off.ToString("0.00") + " m off"); ClearFoes(); yield return Play(0.5f);
            }

            Application.logMessageReceived -= hook; foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
