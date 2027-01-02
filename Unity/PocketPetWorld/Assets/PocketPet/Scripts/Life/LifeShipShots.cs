using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours of the ships you can board, on foot with the stick and through your own eyes: "ships" (the container ship, the Lady
    /// Vesper, one harbor boat of each kind, your yacht), "shipsnavy" (destroyer, submarine, patrol boat) and "shipscity" (the boats at the quays of the cities) and "shipsaway" (a ferry
    /// and the tall ship in Sweden, a sailing boat in Italy). Each starts on the quay, walks to the places below, takes a picture and walks off
    /// again. Report: <tour>-report.txt.
    public partial class Life
    {
        // Name, where your feet go (her own meters: across, up, along) and what to look at.
        static readonly Dictionary<string, (string name, Vector3 feet, Vector3 look)[]> shipStopsToSee = new Dictionary<string, (string, Vector3, Vector3)[]>
        {
            ["cargo"] = new[] { ("deck", V3(-7.6f, 4.6f, -14), V3(-7.6f, 6, 10)), ("mess", V3(-2.4f, 4.6f, -18), V3(-7, 5.6f, -18.6f)), ("laundry", V3(2.6f, 4.6f, -24.4f), V3(7, 5.6f, -23)), ("cabin", V3(-2.6f, 7.4f, -18), V3(-7, 8.4f, -18.6f)), ("captain", V3(2.6f, 10.2f, -18), V3(7, 11.2f, -19)), ("bridge", V3(-5.5f, 13, -23.6f), V3(2, 14.1f, -16)), ("wing", V3(8.6f, 13, -18.6f), V3(6, 12, 0)), ("engine", V3(-3.5f, -1, -15), V3(1, 0.3f, -22)), ("forecastle", V3(0, 6.3f, 24), V3(0, 6, 31)) },
            // The ready-made house you can build yourself (LifeBuildShots.cs).
            ["home"] = new[] { ("hall", V3(-0.6f, 0.15f, 10.6f), V3(0, 1.6f, 20)), ("living", V3(-6.8f, 0.15f, 18.2f), V3(4, 1.2f, 24)), ("kitchen", V3(6.8f, 0.15f, 18.2f), V3(-4, 1.2f, 24)), ("study", V3(-7, 0.15f, 11.2f), V3(-4, 1.4f, 17)), ("side room", V3(7, 0.15f, 13), V3(3, 1.4f, 17)), ("patio", V3(3, 0.15f, 28), V3(-3, 2, 22)), ("landing", V3(-2, 3.35f, 8.2f), V3(1.6f, 4, 16)), ("bedroom", V3(-6.8f, 3.35f, 18.2f), V3(2, 4.2f, 24)), ("terrace", V3(7, 3.35f, 24), V3(2, 4.6f, 18)) },
            ["vesper"] = new[] { ("sundeck", V3(0, 2.8f, 8.8f), V3(0, 4, 20)), ("wheelhouse", V3(0, 2.8f, 27.2f), V3(0, 4, 32)) },
            ["stalwart"] = new[] { ("deck", V3(-4.9f, 5, -2), V3(-5, 6.4f, 20)), ("bow", V3(2.5f, 5, 18.5f), V3(0, 6, 34)), ("mess", V3(-1.9f, 5, -11.9f), V3(-3.4f, 5.8f, -17)), ("wardroom", V3(-1.9f, 5, -1.4f), V3(-3, 5.8f, 6)), ("combat", V3(0, 5, 9.4f), V3(0, 6.1f, 16)), ("bridge", V3(-2.6f, 10.6f, 8), V3(0, 11.8f, 15)), ("wing", V3(4.6f, 10.6f, 12.6f), V3(6, 10, 30)), ("berthing", V3(1.8f, 2, -3.6f), V3(0, 3, 9)), ("engine", V3(0, 2, -11), V3(0, 3.1f, -17)) },
            ["sub"] = new[] { ("deck", V3(0, 0.6f, -8), V3(0, 2.5f, 8)), ("control", V3(-1.3f, -4.3f, 2.4f), V3(0, -3, 12)), ("torpedoes", V3(0, -4.3f, 15.7f), V3(0, -3.2f, 22)), ("bunks", V3(0.6f, -4.3f, 1), V3(0, -3.2f, -6)), ("engine", V3(0, -4.3f, -7), V3(0, -3, -13)) },
            ["patrol"] = new[] { ("deck", V3(0.6f, 1.85f, -5.4f), V3(0, 2.6f, -14)), ("wheelhouse", V3(0, 1.4f, -2.4f), V3(0, 2.5f, 4)) },
            ["liner"] = new[] { ("lobby", V3(-6, 4.6f, -13.4f), V3(5, 5.6f, -10)), ("dining", V3(0, 4.6f, -18.8f), V3(-1, 5.4f, -30)), ("show", V3(0, 4.6f, -8), V3(0, 5.6f, 6)), ("casino", V3(4.8f, 4.6f, 7.6f), V3(-2, 5.4f, 18)), ("library", V3(5.8f, 7.6f, -17), V3(-4, 8.5f, -10)), ("cabin", V3(1.3f, 7.6f, -7.6f), V3(6, 8.3f, -4)), ("suite", V3(-1.2f, 7.6f, -22), V3(-6, 8.4f, -20)), ("hall", V3(0, 7.6f, 14.4f), V3(0, 9, -8)), ("sun", V3(6.8f, 10.6f, -18), V3(0, 11, -27)), ("bar", V3(5.5f, 10.6f, -3), V3(-1, 11.3f, 2)), ("bridge", V3(-3, 10.6f, 4.6f), V3(1, 11.6f, 12)), ("prom", V3(-7.6f, 4.6f, -30), V3(-7.6f, 5.6f, 10)) },
            ["super"] = new[] { ("aft-deck", V3(-2, 2.4f, -14.1f), V3(0.6f, 3, -20)), ("beach-club", V3(2.25f, 0.55f, -23.85f), V3(-1.5f, 1.2f, -21)), ("saloon", V3(0, 2.4f, -12.3f), V3(0, 3.4f, -4)), ("dining", V3(-1.2f, 2.4f, -3.3f), V3(1.4f, 3.2f, 1.5f)), ("guest", V3(-1.05f, 2.4f, 3.6f), V3(-3, 3, 6)), ("owner", V3(-2.25f, 2.4f, 8.55f), V3(1, 3.1f, 9.6f)), ("lounge", V3(1.2f, 5.1f, 2.1f), V3(-0.6f, 6, -7)), ("bridge", V3(-1.65f, 5.1f, 4.2f), V3(0.5f, 6.3f, 8)), ("sun-deck", V3(0, 7.8f, -3.9f), V3(0, 8.4f, -9)) },
            ["yaka"] = new[] { ("bench", V3(0, 0.85f, -9.3f), V3(0, 1.4f, -5)), ("mats", V3(0, 0.35f, -4.6f), V3(0, 1, 3)), ("window-table", V3(-0.2f, 0.35f, 0.05f), V3(1.3f, 0.9f, 2.2f)), ("karaoke", V3(-0.1f, 0.35f, 3.9f), V3(0.1f, 1.3f, 6.2f)) },
            ["barge"] = new[] { ("bar", V3(-0.2f, 0.9f, -7.6f), V3(1.4f, 1.9f, -2)), ("dance-floor", V3(-1.2f, 0.9f, 2.9f), V3(0.8f, 2, 9)), ("terrace", V3(0, 3, 13.7f), V3(0.4f, 3.6f, 19)) },
            ["smack"] = new[] { ("deck", V3(0.9f, 0.6f, 2.2f), V3(-1, 1, 5)), ("wheelhouse", V3(0.3f, 0.6f, -3.6f), V3(-0.5f, 1.6f, -2)), ("nets", V3(1.45f, 0.6f, -4.8f), V3(0, 1, -6.4f)) },
            ["tour"] = new[] { ("stern", V3(0.4f, 0.85f, -7.2f), V3(0, 1.6f, -10.5f)), ("bar", V3(0.1f, 0.15f, -4.8f), V3(0.9f, 1.4f, -1)), ("saloon", V3(0, 0.15f, -0.2f), V3(0, 1.3f, 6)), ("wheel", V3(0, 0.15f, 4.9f), V3(0, 1.1f, 6.2f)) },
            ["ferry"] = new[] { ("saloon", V3(0, 1.55f, -9.2f), V3(0, 2.6f, 4)), ("cafe", V3(0, 1.55f, 1.4f), V3(-1.5f, 2.6f, 4)), ("upper", V3(0, 4, -5), V3(0, 5, 4)), ("sundeck", V3(0.4f, 6.45f, -5.6f), V3(0, 7.8f, 2)), ("wheelhouse", V3(0.4f, 6.45f, 1.8f), V3(0, 7.6f, 4)), ("foredeck", V3(0, 1.55f, 7.6f), V3(0, 2.4f, 13)) },
            ["vindros"] = new[] { ("deck", V3(2.6f, 3.25f, -3), V3(0, 4, -20)), ("reception", V3(0, 3.25f, -18.4f), V3(0, 4.2f, -23)), ("cabin", V3(-1.5f, 0.55f, -14.9f), V3(-3, 1.2f, -16.6f)), ("mess", V3(0, 0.55f, 6), V3(0, 1.6f, -6)), ("washroom", V3(1.5f, 0.55f, 7.6f), V3(3, 1.4f, 10)), ("wheel", V3(2.2f, 3.25f, -25.6f), V3(0, 4.2f, -26.2f)) },
        };

        /// Tests: show as much from below deck as from the street.
        static bool CabinFull;
        IEnumerator ShipShots(Func<string, float, IEnumerator> snap, string folder)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var log = new StringBuilder(); int bad = 0, pic = 0; void Note(string s) { log.AppendLine(s); Debug.Log("[ships] " + s); File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString()); } void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + stack.Split('\n').FirstOrDefault()); } }; Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 30f; float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            float Feet() => ParkingGarage.FootY; Vector3 Me() { var p = You.transform.position; p.y = 0; return p; }

            // The way from here to there by the game's own walking rule, 0.15 m a step, keeping off the walls where there's room.
            var high = new Dictionary<List<Vector2>, List<float>>();      // how high each step of a way is: stairs fold back over themselves
            List<Vector2> Way(Vessel v, Vector2 from, float feet, Func<Vector2, float, bool> there)
            {
                const float S = 0.15f; var was = Vessel.Here; float foot = ParkingGarage.FootY; Vessel.Here = v; var seen = new Dictionary<(int, int, int), (float cost, (int, int, int) prev, float y)>(); var open = new SortedSet<(float, int, (int, int, int))>(); int n = 0; (int, int, int) K(int x, int z, float y) => (x, z, Mathf.RoundToInt(y / 0.4f)); int sx = Mathf.RoundToInt(from.x / S), sz = Mathf.RoundToInt(from.y / S); float near = 9; for (int x = Mathf.FloorToInt(from.x / S); x <= Mathf.CeilToInt(from.x / S); x++) for (int z = Mathf.FloorToInt(from.y / S); z <= Mathf.CeilToInt(from.y / S); z++) { var c0 = new Vector2(x * S, z * S); float off = (c0 - from).magnitude; ParkingGarage.FootY = feet + v.Origin.y; if (off < near && Vessel.Walk(v.World(from.x, 0, from.y), v.World(c0.x, 0, c0.y)) == Vessel.Step.Fine) { near = off; sx = x; sz = z; } } var s0 = K(sx, sz, feet); seen[s0] = (0, s0, feet); open.Add((0, n++, s0)); List<Vector2> way = null;
                bool Step(Vector2 a, Vector2 b, float y, out float to) { ParkingGarage.FootY = y + v.Origin.y; to = 0; /* in short steps, as you really go: a long one jumps over the end of a rail you would catch on */ for (int i = 0; i < 2; i++) { var p = Vector2.Lerp(a, b, i / 3f); var q = Vector2.Lerp(a, b, (i + 1) / 3f); if (Vessel.Walk(v.World(p.x, 0, p.y), v.World(q.x, 0, q.y)) == Vessel.Step.No) return false; } return Vessel.Walk(v.World(a.x, 0, a.y), v.World(b.x, 0, b.y)) == Vessel.Step.Fine && v.Deck(b, y, out to) && to > y - 0.8f && Firm(b, to); }
                // Not along the very edge of a stair: a hair to the side and you'd be next to it.
                bool Firm(Vector2 b, float h) { foreach (var o in new[] { new Vector2(0.04f, 0), new Vector2(-0.04f, 0) , new Vector2(0, 0.04f), new Vector2(0, -0.04f) }) if (!v.Deck(b + o, h, out float side) || Mathf.Abs(side - h) > 0.6f) return false; return true; }
                while (open.Count > 0 && n < 400000)
                {
                    var (c, _, k) = open.Min; open.Remove(open.Min); var at = seen[k]; if (c > at.cost + 1e-4f) continue; var p = new Vector2(k.Item1 * S, k.Item2 * S);
                    if (there(p, at.y)) { way = new List<Vector2>(); var ys = new List<float>(); var q = k; while (!q.Equals(s0)) { way.Add(new Vector2(q.Item1 * S, q.Item2 * S)); ys.Add(seen[q].y); q = seen[q].prev; } way.Reverse(); ys.Reverse(); high.Clear(); high[way] = ys; break; }
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var q = p + new Vector2(dx, dz) * S; if (!Step(p, q, at.y, out float y)) continue; var nk = K(k.Item1 + dx, k.Item2 + dz, y); float cost = c + 1; foreach (var o in new[] { new Vector2(0.3f, 0), new Vector2(-0.3f, 0), new Vector2(0, 0.3f), new Vector2(0, -0.3f) }) if (!Step(q, q + o, y, out float _)) cost += 2; if (seen.TryGetValue(nk, out var had) && had.cost <= cost) continue; seen[nk] = (cost, k, y); open.Add((cost, n++, nk)); }
                }
                Vessel.Here = was; ParkingGarage.FootY = foot; return way;
            }
            // What stands between you and the next step, for the report.
            string Why(Vessel v, Vector2 a, Vector2 b)
            {
                float y = Feet() - v.Origin.y; var o = new StringBuilder($"at {a.x:0.000},{y:0.00},{a.y:0.000} yaw {v.Yaw:0}, aboard {Vessel.Here == v}, mover {(You.Mover == null ? "none" : You.Mover.Method.Name)}, fight {FightMap.On}, cap {You.Cap:0.0}, pace {You.Pace:0.00}; ");
                foreach (var d in new[] { (b - a).normalized, new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0) }) { o.Append($"to {d.x:0.0},{d.y:0.0}:"); for (float u = 0.04f; u < 0.33f; u += 0.04f) o.Append(Vessel.Walk(v.World(a.x, 0, a.y), v.World(a.x + d.x * u, 0, a.y + d.y * u)) == Vessel.Step.No ? "x" : "."); var go = v.World(d.x, 0, d.y) - v.World(0, 0, 0); go.y = 0; var got = You.Slide(go * 0.03f); o.Append($" slides {got.magnitude:0.000}; "); }
                foreach (var (n, l) in new[] { ("wall", v.Blocks), ("deck", v.Deckside), ("loose", v.Loose) }) foreach (var k in l) if (k.Y1 >= y + 0.4f && k.Y0 <= y + 1.6f && k.R.xMin < a.x + 0.5f && k.R.xMax > a.x - 0.5f && k.R.yMin < a.y + 0.5f && k.R.yMax > a.y - 0.5f) o.Append($"{n} [{k.R.xMin:0.00}..{k.R.xMax:0.00} {k.R.yMin:0.00}..{k.R.yMax:0.00}] "); return o.ToString();
            }
            // Walks it with the stick, looking where you go.
            IEnumerator Follow(Vessel v, List<Vector2> way, string what, Func<bool> done = null)
            {
                Rig.Cam.enabled = false; int i = 0, tries = 0; float last = 0, best = 1e9f; high.TryGetValue(way, out var hi); float Off(int k) => hi == null ? 0 : Mathf.Abs(hi[k] - (Feet() - v.Origin.y)); Vector3 At(int k) => Flat(v.World(way[k].x, 0, way[k].y));
                // Nothing between you and there. Ashore there is nothing to ask.
                bool Clear(int k) { if (Vessel.Here != v) return true; var a = Me(); var d = At(k) - a; int n = Mathf.CeilToInt(d.magnitude / 0.06f); for (int j = 1; j <= n; j++) if (Vessel.Walk(a, a + d * ((float)j / n)) == Vessel.Step.No) return false; return true; }
                bool Back(int k) { for (int j = i; j < k; j++) if (Vector3.Dot(At(j + 1) - At(j), At(i) - Me()) < -0.01f) return true; return false; }
                while (i < way.Count && !(done != null && done()))
                {
                    for (int j = Mathf.Min(way.Count - 1, i + 3); j >= i; j--) if ((At(j) - Me()).magnitude < (j == i ? 0.18f : 0.3f) && Off(j) < 0.3f && Clear(j)) { i = j + 1; best = 1e9f; last = 0; break; }
                    if (i >= way.Count) break; int ahead = Mathf.Min(way.Count - 1, i + 3); while (ahead > i && (Off(ahead) > 0.3f || Back(ahead) || !Clear(ahead))) ahead--; var d = At(ahead) - Me(); float far = d.magnitude; if (far < 0.2f && ahead == way.Count - 1) break; Rig.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * ((far < 0.5f ? 36 : 60) * unit); yield return null;
                    float left = (Flat(v.World(way[i].x, 0, way[i].y)) - Me()).magnitude; if (left < best - 0.02f) { best = left; last = 0; } else last += Time.deltaTime * 2; if (last > 1 && tries < 3 && Vessel.Here == v) { tries++; var end = way[way.Count - 1]; float endY = hi != null ? hi[hi.Count - 1] : Feet() - v.Origin.y; var again = Way(v, v.Local(Me()), Feet() - v.Origin.y, (p, y) => (p - end).magnitude < 0.2f && Mathf.Abs(y - endY) < 0.5f); if (again != null && again.Count > 0) { way = again; high.TryGetValue(way, out hi); i = 0; best = 1e9f; last = 0; continue; } }
                    if (last > 3) { var q = v.Local(Me()); Check(what + ": the walk there", false, $"stuck at {q.x:0.0},{Feet() - v.Origin.y:0.0},{q.y:0.0} going to {way[i].x:0.00},{way[i].y:0.00}"); Note("  why: " + Why(v, q, way[i])); break; }
                }
                Hud.Stick.ShotThumb = null; Rig.Cam.enabled = true; yield return null; yield return null;
            }
            Vector3 Flat(Vector3 p) { p.y = 0; return p; }

            // A heavy view: how much of it is this ship, how much all the ships, and how much the wider look ashore from below deck.
            IEnumerator Heavy(Vessel v)
            {
                if (draws.LastValue < 4000) yield break; IEnumerator Three() { for (int i = 0; i < 3; i++) yield return null; }
                string line = "      heavy: "; CabinFull = true; yield return Three(); line += $"full look {draws.LastValue}, {tris.LastValue}; "; CabinFull = false; var hid = PocketPet.Town.ShipsHide(v); yield return Three(); line += $"without this ship {draws.LastValue}, {tris.LastValue}; "; var rest = PocketPet.Town.ShipsHide(null); yield return Three(); line += $"without any ship {draws.LastValue}, {tris.LastValue}"; foreach (var r in hid.Concat(rest)) if (r != null) r.enabled = true; yield return Three(); Note(line);
            }

            IEnumerator Visit(string id, Vessel v)
            {
                if (v == null) { Check(id + " is there", false); yield break; } if (v.Gates.Count == 0) { Check(id + " has a gangway", false); yield break; }
                var g = v.Gates[0]; float side = Mathf.Sign(g.center.x), out0 = side > 0 ? g.xMax : -g.xMin; bool inboard = id == "vesper" || id.Contains("-yacht"); float yaw0 = inboard ? v.Yaw : v.Yaw - side * 90; var start = Flat(inboard ? v.World(g.center.x, 0, g.yMin - 0.7f) : v.World(side * (out0 + 0.9f), 0, g.center.y)); var foot = v.Local(start); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); Vessel.Here = null; ParkingGarage.FootY = 0; You.Place(start, yaw0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw0); Rig.ShoulderPitch = 6; Rig.Snap(); yield return Play(0.8f); for (int i = 0; i < 400 && PocketPet.Town.ShipsBusy; i++) yield return null;
                bool Free(Vector3 p) => You.Grid != null && You.Grid.Walkable(HouseGrid.ToCell(p)) || Town.Walkable(p); Check(v.Name + ": you can stand at the foot of the gangway", Free(start), $"{start.x:0.0},{start.z:0.0}"); { float stand = SandFeet.Ground(start); Check(v.Name + ": the ground there is level with the quay", Mathf.Abs(stand - v.Shore) < 0.5f, $"feet {stand:0.00}, quay {v.Shore:0.00}"); } yield return snap($"{1700 + pic++}-{id}-quay", 1.2f); Note($"INFO  {v.Name} from the quay: draws {draws.LastValue}, triangles {tris.LastValue}"); yield return Heavy(v);
                // Up the gangway: straight at it, then on by the rule.
                var up = new List<Vector2>(); for (float t = 0; t <= 3.4f; t += 0.15f) up.Add(inboard ? new Vector2(g.center.x, g.yMin - 0.7f + t) : new Vector2(side * (out0 + 0.9f - t), g.center.y)); yield return Follow(v, up, v.Name + " gangway", () => Vessel.Here == v); Check(v.Name + ": aboard", Vessel.Here == v); if (Vessel.Here != v) yield break;
                var list = new List<(string name, Vector3 feet, Vector3 look)>(); string kind = id.StartsWith("ferry") || id.Contains("-ferry") ? "ferry" : id.Contains("-super") ? "super" : id.Contains("-liner") ? "liner" : id.Contains("-tour") ? "tour" : id.Contains("-yaka") ? "yaka" : id.Contains("-barge") ? "barge" : id.Contains("-smack") ? "smack" : id.StartsWith("patrol") ? "patrol" : id; if (shipStopsToSee.TryGetValue(kind, out var known)) list.AddRange(known);
                yield return Play(1.5f); for (int i = 0; i < 400 && PocketPet.Town.ShipsBusy; i++) yield return null; foreach (var t in Vessel.Things) { if (t == null || known != null) continue; var q = v.Local(t.Stand); if (!v.Bounds.Contains(q)) continue; var p = t.transform.position; var l = v.Local(p); list.Add((t.Title.ToLowerInvariant().Replace(' ', '-').Replace("'", ""), V3(q.x, p.y - v.Origin.y - 0.8f, q.y), V3(l.x, p.y - v.Origin.y, l.y))); }
                foreach (var (name, feet, look) in list)
                {
                    if (Vessel.Here != v) { Check(v.Name + ": still aboard before " + name, false); yield break; } float tall = known != null ? 0.5f : 1.0f; var way = Way(v, v.Local(Me()), Feet() - v.Origin.y, (p, y) => (p - new Vector2(feet.x, feet.z)).magnitude < 0.35f && Mathf.Abs(y - feet.y) < tall);
                    if (way == null) { Check(v.Name + " " + name + ": a way there", false); continue; } yield return Follow(v, way, v.Name + " " + name); var at = v.Local(Me()); bool ok = Vessel.Here == v && (at - new Vector2(feet.x, feet.z)).magnitude < 0.8f; Check(v.Name + " " + name, ok, $"at {at.x:0.0},{Feet() - v.Origin.y:0.0},{at.y:0.0}");
                    for (int i = 0; i < 400 && PocketPet.Town.ShipsBusy; i++) yield return null; var eye = Me() + Vector3.up * (Feet() + 1.65f); var to = v.World(look.x, look.y, look.z) - eye; float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.6f); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return null; float eyeY = Rig.Cam.transform.position.y - Feet(); if (CameraRig.FirstPerson && Mathf.Abs(eyeY - 1.65f) > 0.35f) Check(v.Name + " " + name + ": eyes at standing height", false, eyeY.ToString("0.00"));
                    yield return snap($"{1700 + pic++}-{id}-{name}", 1.2f); Note($"INFO  {name}: draws {draws.LastValue}, triangles {tris.LastValue}, {PerfLog.UsedGb:0.00} GB"); yield return Heavy(v);
                }
                // And off again.
                if (id == "home")
                {
                    // Out by the front door, down the path, and in again: the door opens by itself.
                    var hall = Way(v, v.Local(Me()), Feet() - v.Origin.y, (p, y) => (p - new Vector2(0, 10.6f)).magnitude < 0.25f && Mathf.Abs(y - 0.15f) < 0.3f); if (hall == null) { Check(v.Name + ": a way to the front door", false); yield break; } yield return Follow(v, hall, v.Name + " to the front door"); List<Vector2> Line(float a, float b) { var l = new List<Vector2>(); for (float z = a; Mathf.Abs(z - b) > 0.1f; z = Mathf.MoveTowards(z, b, 0.15f)) l.Add(new Vector2(0, z)); return l; }
                    yield return Follow(v, Line(10.4f, 3), v.Name + " out of the front door"); var o = v.Local(Me()); Check(v.Name + ": out by the front door", o.y < 4.5f, $"at {o.x:0.0},{Feet():0.00},{o.y:0.0}"); yield return Follow(v, Line(3.4f, 11), v.Name + " in by the front door"); o = v.Local(Me()); Check(v.Name + ": in by the front door", Vessel.Here == v && o.y > 10, $"at {o.x:0.0},{Feet():0.00},{o.y:0.0}"); yield break;
                }
                var off = Way(v, v.Local(Me()), Feet() - v.Origin.y, (p, y) => g.Contains(p) && Mathf.Abs(y + v.Origin.y - v.Shore) < 0.45f); if (off == null) { Check(v.Name + ": a way off", false); yield break; } yield return Follow(v, off, v.Name + " off"); var last = new List<Vector2>(); var here = v.Local(Me()); if (inboard) for (float z = here.y; z > g.yMin - 1; z -= 0.15f) last.Add(new Vector2(here.x, z)); else for (float x = Mathf.Abs(here.x); x < out0 + 1.2f; x += 0.15f) last.Add(new Vector2(side * x, here.y)); yield return Follow(v, last, v.Name + " down the gangway", () => Vessel.Here == null); Check(v.Name + ": back on the quay", Vessel.Here == null, $"height {Feet():0.00}"); Note("INFO  longest step putting things up: " + PocketPet.Town.ShipLongest()); var slow = PocketPet.Town.ShipSlow(); if (slow != "") Note("INFO  steps over 15 ms: " + slow);
            }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 11 * 60; Save.wanted = 0; Vessel Find(string id) => Vessel.All.Find(v => v.Id == id); CameraRig.Touring = false; CameraRig.ThirdPerson = false; Rig.SetFirstPerson(true);
            if (OnlyShots == "buildhome")
            {
                Vessel home = null; yield return BuildHomeShots(snap, Note, Check, v => home = v); if (home != null) { yield return Visit("home", home); yield return BuiltHomeAfter(snap, Note, Check); }
            }
            else if (OnlyShots == "buildbelow") yield return BuildBelowShots(snap, folder, Note, Check);
            else if (OnlyShots == "buildvault") yield return BuildVaultShots(snap, Note, Check);
            else if (OnlyShots == "ships")
            {
                // The shell of each stands from the start; the harbor's boats too. Go near first so the places round them are up.
                yield return Visit("cargo", Find("cargo")); yield return Visit("vesper", Find("vesper"));
                foreach (var name in new[] { "Sailboat", "Motor yacht", "Fishing boat", "Runabout" }) yield return Visit(name.ToLowerInvariant().Replace(' ', '-'), Vessel.All.Find(v => v.Name == name && v.Id.StartsWith("boat")));
                Save.money = Mathf.Max(Save.money, 4000000); for (int k = 0; k < Yachts.Length; k++) { BuyYacht(k); Hud.CloseModal(); yield return Play(1); yield return Visit("yours-" + k, Yachts[k] == Sportfisher ? sportShip : yachtShip); }
            }
            else if (OnlyShots == "shipsnavy")
            {
                Save.career = "army"; Save.army = 2; Save.armyRoute = "captain"; Save.careerLevel = 3; Save.perf = 70; Save.day = 8; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1; You.Place(new Vector3(31, 0, -56.7f), 0); EnterOffice(); Hud.CloseModal(); ShipOut(); yield return Play(1); Hud.CloseModal(); yield return FlyOut(); Hud.CloseModal(); yield return Play(1); Note("INFO  ships: " + string.Join(", ", Vessel.All.Where(v => !v.Out).Select(v => v.Id))); foreach (var id in new[] { "stalwart", "sub" }) yield return Visit(id, Find(id)); yield return Visit("patrol", Vessel.All.Find(v => v.Id.StartsWith("patrol")));
            }
            else if (OnlyShots == "shipscity")
            {
                // The boats at the quays of the cities (EuroCityYards.cs, EuroCityMarina.cs): one of each kind, found by a piece of its id.
                EuroCity.AutoYards = true; Abroad.Land land = null; foreach (var (where, part, n) in new[] { ("amsterdam", "-home", 2), ("amsterdam", "-tour", 1), ("athens", "-yacht", 2), ("bergen", "-yacht", 2), ("bergen", "-smack", 1), ("hamburg", "-cargo", 1), ("hamburg", "-liner", 1), ("inverness", "-ferry", 1), ("riviera", "-super", 1), ("krakow", "-barge", 1), ("naples", "-liner", 1), ("paris", "-home", 1), ("tokyo", "-yaka", 1) })
                {
                    if (land == null || land.Id != where) { if (land != null) { land.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(land); yield return null; } land = Abroad.Lands.Find(l => l.Id == where); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; }
                    var some = PocketPet.Town.Dozing(where + part); foreach (var v in Vessel.All) if (v.Id.StartsWith(where + part) && !some.Exists(t => t.id == v.Id)) some.Add((v.Id, v.Origin)); Check($"{where}: there are boats of the kind {part}", some.Count > 0, some.Count + " of them");
                    for (int k = 0; k < n && k < some.Count; k++)
                    {
                        var (id, pos) = some[k * (some.Count - 1)]; var at = Flat(pos); Abroad.Stream(at); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, at, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false;
                        You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); Vessel v = null; for (int i = 0; i < 300 && (v = Find(id)) == null; i++) yield return null; for (int i = 0; i < 400 && PocketPet.Town.ShipsBusy; i++) yield return null; if (v != null) Abroad.Feet = v.Shore; yield return Visit(id, v);
                    }
                }
            }
            else
            {
                Abroad.Land land = null; foreach (var (where, id) in new[] { ("sweden", "ferry0"), ("sweden", "ferry3"), ("sweden", "vindros"), ("italy", "aurelia0"), ("italy", "aurelia1") })
                {
                    if (land == null || land.Id != where) { if (land != null) { land.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(land); yield return null; } land = Abroad.Lands.Find(l => l.Id == where); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; }
                    var v = Find(id); if (v != null) { var at = Flat(v.World(0, 0, 0)); Abroad.Stream(at); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, at, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false; } if (v != null) Abroad.Feet = v.Shore; yield return Visit(id, v);
                }
            }
            Hud.Stick.ShotThumb = null; Time.captureDeltaTime = 0; Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
        }
    }
}
