using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "westroads" (1780-1799): nothing unseen may stop you anywhere in the West. Every piece is put up and each of its
    /// walls has to have something you can see at it, every lane and sidewalk of every road has to be free, the land has to be closed
    /// all round, and your car drives every road both ways. Run it after any change to the land, its roads or what stands there.
    public partial class Life
    {
        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] WestRoadViews()
        {
            Vector3 On(West.Road r, float s, float lat, float y) { var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); return p + new Vector3(d.z, 0, -d.x) * lat + Vector3.up * y; }
            (string, float, bool, Vector3, Vector3, float) Along(string name, West.Road r, float s, float lat, float ahead, float hour = 13, float y = 1.7f) => (name, hour, true, On(r, s, lat, y), On(r, Mathf.Clamp(s + ahead, 0, r.Len - 1), 0, 1.9f), 68);
            var c = West.Chautauqua; var b = West.Bluffs; var k = West.Canyon; var u = West.Sunset; var o = West.Ocean;
            return new[]
            {
                Along("1780-where-the-grass-was", c, c.Len - 26, 2.5f, 60, 13, 2.6f), Along("1781-the-corner-back", b, 62, -2.5f, -60, 13, 2.6f), Along("1782-olas-homes", b, 95, 6, 30), Along("1783-olas-middle", b, 260, -6, 40), Along("1784-olas-end", b, b.Len - 60, 2.5f, 50, 13, 2.6f),
                Along("1785-canyon-mouth", k, 70, 6, 50), Along("1786-canyon-homes", k, 175, -6, 45), Along("1787-canyon-gate", k, k.Len - 26, 2.5f, 40, 13, 2.2f), Along("1788-ocean-into-canyon", o, 838, 6, 60), Along("1789-sunset-gate", u, u.Len - 34, 3, 40, 13, 2.4f),
                Along("1790-chautauqua-climb", c, 90, 6, 50), ("1791-town-wall", 13, false, new Vector3(-197, 1.7f, 368), new Vector3(-201, 2, West.InlandEnd), 70), ("1792-palisades-above", 13, true, new Vector3(-1040, 105, -60), new Vector3(-1230, 30, 90), 62), ("1793-canyon-above", 13, true, new Vector3(-800, 90, 10), new Vector3(-890, 6, 230), 62),
                ("1794-garden-close", 13, false, new Vector3(-1236, 1.7f, West.TopRoad(-1236)), new Vector3(-1240, 1.5f, West.TopRoad(-1240) + 14), 70), Along("1795-olas-dusk", b, 180, 6, 40, 19.4f), ("1796-south-fence", 13, false, new Vector3(150, 1.7f, 6), new Vector3(200, 2, 30), 70),
            };
        }

        IEnumerator WestRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; note(""); yield return WestWalls(land, note, snap); yield return snap("1797-walls-checked", 1); WestLanes(land, note); yield return null; WestClosed(land, note); yield return null; yield return WestDoorCheck(snap, note);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds;
            yield return WestDrives(snap, note, r => !r.City); note(WestWhole());
        }

        /// Drives your car along every road that `which` picks, there and back.
        IEnumerator WestDrives(Func<string, float, IEnumerator> snap, Action<string> note, Func<West.Road, bool> which, bool free = false)
        {
            int road = 0; foreach (var r in free ? West.FreeRoads : West.Roads)
            {
                if (!which(r)) continue;
                foreach (bool back in free || West.FreeRoads.Contains(r) ? new[] { false } : new[] { false, true })      // one side of a freeway goes one way only
                {
                    float from = 4, to = Mathf.Min(r.Len, r.Stop) - 9; if (r == West.Pch) { from = West.TubeEnd - West.PortalZ + 30; for (int i = 0; i < r.P.Count; i++) if (r.P[i].x < West.NorthEnd + 16) { to = r.L[i]; break; } }
                    var line = new List<Vector3>(); float lane = free ? 0 : r.Half * 0.5f; for (float s = from; s < to; s += 4) { var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); line.Add(West.W(p + new Vector3(d.z, 0, -d.x) * (back ? -lane : lane))); }
                    if (back) line.Reverse(); if (line.Count < 4) continue; int bumps = 0, nudged = 0; string where = ""; void Bump(float v) { foreach (var o in Car.All) if (o != null && o != MyCar && o.isActiveAndEnabled && (o.transform.position - MyCar.transform.position).sqrMagnitude < 64) { nudged++; return; } bumps++; if (where.Length < 200) { var q = West.S(MyCar.transform.position.x, MyCar.transform.position.z); where += $" {q.x:0},{q.y:0}"; } }
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(line[0] + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(line[2] - line[0]))); Rig.Snap(); WestRush(MePos, 200); yield return null; MyCar.Bumped += Bump;
                    var run = new WestRun(); Rig.Cam.enabled = false; yield return WestFollow(line, r == West.Pch || free && r.Main ? 22 : 14, run, snap, null, _ => { if (_.Contains("stuck")) note(_); }); Rig.Cam.enabled = true; MyCar.Bumped -= Bump; float left = Flat(MyCar.transform.position - line[line.Count - 1]).magnitude;
                    if (free && Mathf.Abs(MyCar.transform.position.y - line[line.Count - 1].y) > 1) where += $" ended {MyCar.transform.position.y - line[line.Count - 1].y:0.0} m off its height"; note($"{(run.Hops == 0 && bumps == 0 && left < 12 && !where.Contains("ended") ? "PASS" : "FAIL")}  drive {r.Name}{(back ? " back" : "")}: {run.Moved:0} m in {run.Clock:0} s, stuck {run.Hops}, bumps {bumps}{where}{(nudged > 0 ? $" (and {nudged} against other cars)" : "")}, {left:0} m short of the end");
                    // A picture at each end too: without one for a while the test machine takes the drive for stuck.
                    yield return snap($"1798-road-{road++:00}", 1);
                }
            }
        }

        /// Puts up every piece once and looks for something standing at each of its walls.
        IEnumerator WestWalls(Abroad.Land land, Action<string> note, Func<string, float, IEnumerator> snap, int region = 0)
        {
            bool was = MeshDiet.Off; MeshDiet.Off = true; int all = 0, ghosts = 0, wide = 0, closed = 0; var list = new List<string>();
            int done = 0; foreach (var p in Town.WestParcels)
            {
                if (ParcelRegion(p) != region || p.Name.StartsWith("LA far") || wallsOnly != null && !p.Name.StartsWith(wallsOnly)) continue; if (++done % 150 == 0) yield return snap($"1796-walls-{done / 150:00}", 1);
                if (p.Root != null) Town.ParcelDown(p); while (!Town.ParcelStep(p)) { } Settle(p); if (p.Solids.Count == 0) { Town.ParcelDown(p); continue; }
                var seen = new HashSet<long>(); long Key(int x, int z) => ((long)x << 32) ^ (uint)z; const float Cell = 0.5f; float Floor(float x, float z) => p.Lo >= 3 && p.At.y > 1 ? Abroad.Level(x, z, p.At.y + p.Lo + 1.6f) /* a room up in a tower or over a flight of steps */ : p.Lo < -20 || p.Name.StartsWith("Ski ") || p.Name == "Boreas Pass" ? Abroad.H(x, z) : p.At.y > 1 ? p.At.y : p.Lo > 0 ? West.PierY : Abroad.H(x, z);
                void Mark(Vector3 lo, Vector3 hi) { float g = Floor((lo.x + hi.x) / 2, (lo.z + hi.z) / 2); if (hi.y < g + (p.Name.StartsWith("Garage court") ? 0.19f : 0.3f) || lo.y > g + 2.3f) return; int x0 = Mathf.FloorToInt(lo.x / Cell), x1 = Mathf.FloorToInt(hi.x / Cell), z0 = Mathf.FloorToInt(lo.z / Cell), z1 = Mathf.FloorToInt(hi.z / Cell); if ((x1 - x0 + 1) * (z1 - z0 + 1) > 6000) return; for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) seen.Add(Key(x, z)); }
                // Water stops you too, and it lies flat: every square it covers counts as something you can see.
                void Wet(Vector3 a, Vector3 b, Vector3 c)
                {
                    float Side(Vector3 u, Vector3 v, float x, float z) => (v.x - u.x) * (z - u.z) - (v.z - u.z) * (x - u.x); int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Cell), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Cell), z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / Cell), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / Cell); if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 4000000) return;
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { float u = (x + 0.5f) * Cell, w = (z + 0.5f) * Cell, s = Side(a, b, u, w), t = Side(b, c, u, w), r = Side(c, a, u, w); if (s >= 0 && t >= 0 && r >= 0 || s <= 0 && t <= 0 && r <= 0) seen.Add(Key(x, z)); }
                }
                void Read(Transform under)
                {
                foreach (var r in under.GetComponentsInChildren<Renderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>(); var mesh = mf != null ? mf.sharedMesh : null; if (mesh == null || !mesh.isReadable) { closed++; Mark(r.bounds.min, r.bounds.max); continue; }
                    var m = r.transform.localToWorldMatrix; var v = mesh.vertices; for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                    for (int sub = 0; sub < mesh.subMeshCount; sub++) { if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue; var mats = r.sharedMaterials; bool wet = mats.Length > 0 && mats[Mathf.Min(sub, mats.Length - 1)] != null && mats[Mathf.Min(sub, mats.Length - 1)].name == "Surf sea"; var t = mesh.GetTriangles(sub); for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (wet) { Wet(a, b, c); continue; } Mark(Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c))); } }
                }
                }
                // Pumps, signs and the small things of shops and stands only go up when you're near: put them all out for the look.
                // The rest only where a wall has nothing behind it yet: it may belong to a bench or a hedge that comes when you're near.
                bool Bare() { foreach (var local in p.Solids) { if (local.width < 1 && local.height < 1) continue; var r = p.W(local); bool any = false; for (int x = Mathf.FloorToInt((r.xMin - 0.2f) / Cell); x <= Mathf.FloorToInt((r.xMax + 0.2f) / Cell) && !any; x++) for (int z = Mathf.FloorToInt((r.yMin - 0.2f) / Cell); z <= Mathf.FloorToInt((r.yMax + 0.2f) / Cell) && !any; z++) any = seen.Contains(Key(x, z)); if (!any) return true; } return false; }
                Read(p.Root); { var cars = ParkedCars.StandAll(p.Root); Read(cars); Destroy(cars.gameObject); } if (p.Name.StartsWith("Gas ")) for (var e = Town.GasEach(p.Root, Read, _ => { }); e.MoveNext();) { } else if (p.Name.StartsWith("Pier") || p.Name.StartsWith("Garage court") || Bare()) for (var e = Town.FrontsNear(p.Box, Read, _ => { }); e.MoveNext();) { }
                foreach (var local in p.Solids)
                {
                    if (local.width < 1 && local.height < 1) continue; all++; var r = p.W(local); float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
                    for (int x = Mathf.FloorToInt((r.xMin - 0.2f) / Cell); x <= Mathf.FloorToInt((r.xMax + 0.2f) / Cell); x++) for (int z = Mathf.FloorToInt((r.yMin - 0.2f) / Cell); z <= Mathf.FloorToInt((r.yMax + 0.2f) / Cell); z++) if (seen.Contains(Key(x, z))) { x0 = Mathf.Min(x0, x * Cell); x1 = Mathf.Max(x1, (x + 1) * Cell); z0 = Mathf.Min(z0, z * Cell); z1 = Mathf.Max(z1, (z + 1) * Cell); }
                    var at = West.S(r.center.x, r.center.y); for (int side = 0; side < 4; side++) { /* walls that stand just outside the block count too: a block may lie a step behind the fronts it belongs to */ bool alongX = side < 2; float u0 = alongX ? r.yMin : r.xMin, u1 = alongX ? r.yMax : r.xMax, edge = side == 0 ? r.xMin : side == 1 ? r.xMax : side == 2 ? r.yMin : r.yMax, way = side % 2 == 0 ? -1 : 1; int hit = 0, tried = 0; for (float u = u0 + 0.25f; u < u1; u += Cell) { tried++; for (float d = 0; d <= 1.7f; d += Cell) if (seen.Contains(alongX ? Key(Mathf.FloorToInt((edge + way * d) / Cell), Mathf.FloorToInt(u / Cell)) : Key(Mathf.FloorToInt(u / Cell), Mathf.FloorToInt((edge + way * d) / Cell)))) { hit++; break; } } if (tried == 0 || hit < tried * 0.8f) continue; if (side == 0) { x0 = Mathf.Min(x0, r.xMin); x1 = Mathf.Max(x1, r.xMin); } else if (side == 1) { x1 = Mathf.Max(x1, r.xMax); x0 = Mathf.Min(x0, r.xMax); } else if (side == 2) { z0 = Mathf.Min(z0, r.yMin); z1 = Mathf.Max(z1, r.yMin); } else { z1 = Mathf.Max(z1, r.yMax); z0 = Mathf.Min(z0, r.yMax); } }
                    string who = $"{p.Name} at shore {at.x:0},{at.y:0}, {r.height:0.0} by {r.width:0.0} m";
                    if (x1 < x0) { ghosts++; if (list.Count < 40) list.Add("  NOTHING THERE  " + who); continue; }
                    float over = PocketPet.Num.Max(x0 - r.xMin, r.xMax - x1, z0 - r.yMin, r.yMax - z1); bool slice = Mathf.Max(r.width, r.height) > 4 * Mathf.Min(r.width, r.height) && over < Mathf.Min(r.width, r.height) + 0.1f; if (over > 1.3f && !slice && !p.Name.EndsWith("pond")) { wide++; if (list.Count < 40) list.Add($"  STICKS OUT {over:0.0} m  " + who); }
                }
                Town.ParcelDown(p); yield return null;
            }
            MeshDiet.Off = was; note($"{(ghosts == 0 ? "PASS" : "FAIL")}  walls with nothing to see: {ghosts} of {all}"); note($"{(wide == 0 ? "PASS" : "FAIL")}  walls that stick out past what you see: {wide} ({closed} shapes could only be checked by their size)"); foreach (var l in list) note(l);
        }

        /// Every lane and both sidewalks of every road, a metre at a time.
        void WestLanes(Abroad.Land land, Action<string> note, int region = 0) => WestLanes(land, note, r => West.Region(r) == region);
        void WestLanes(Abroad.Land land, Action<string> note, Func<West.Road, bool> which)
        {
            foreach (var r in West.Roads)
            {
                if (!which(r)) continue;
                float to = Mathf.Min(r.Len, r.Stop) - 3, from = r == West.Pch ? 6 : 0, off = 0; int bad = 0, side = 0; string where = "", offAt = ""; if (r == West.Pch) for (int i = 0; i < r.P.Count; i++) if (r.P[i].x < West.NorthEnd + 13) { to = r.L[i]; break; }
                // Cars stand along the curbs of the streets with shops: that lane is counted by itself. A freeway's middle line is its barrier.
                bool deck = West.Freeways.Exists(f => f.Mid == r); if (deck) continue; int parked = 0;
                foreach (float lat in new[] { -r.Half - r.Walk * 0.6f, -r.Half + 1.1f, -r.Half * 0.5f, 0, r.Half * 0.5f, r.Half - 1.1f, r.Half + r.Walk * 0.6f })
                {
                    if (r.Walk < 0.1f && Mathf.Abs(lat) >= r.Half) continue;      // no sidewalk there, only the barrier
                    Vector3 last = Vector3.zero;
                    for (float s = from; s < to; s += 1)
                    {
                        var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); var q = p + new Vector3(d.z, 0, -d.x) * lat; if (r.Onto.Length > 0) q.y = r.Lie(q.x, q.z, p.y); var w = West.W(q); bool walk = Mathf.Abs(lat) > r.Half; bool tube = r == West.Pch && p.z > West.PortalZ; if (walk && tube) continue;
                        if (!tube && !walk && West.RoadAt(q.x, q.z, 0) is var o && (o == r || o == null)) { float gap = r == West.Pch && p.z > West.PortalZ - 2 ? 0 : Mathf.Abs(Abroad.Level(w.x, w.z, p.y) - r.Lie(q.x, q.z, p.y)); if (gap > off) { off = gap; offAt = $"{q.x:0},{q.z:0}"; } }
                        bool stop = land.Hit(new Vector2(w.x, w.z), w.y) || s > from && !tube && !walk && Abroad.CarBlocked(last, w, false); last = w; if (!stop) continue; if (!walk && r.Walk > 1.5f && r.Half >= 5 && Mathf.Abs(lat) > r.Half - 1.2f) { parked++; continue; } if (walk) side++; else bad++; if (where.Length < 160) where += $" {q.x:0},{q.z:0}{(walk ? " (sidewalk)" : "")}";
                    }
                }
                note($"{(bad == 0 && side == 0 && off < 0.3f ? "PASS" : "FAIL")}  {r.Name}: {bad} blocked spots on the road, {side} on the sidewalks{where}, {parked} m of parked cars, ground {off:0.00} m off the road at most {(off > 0.1f ? "at " + offAt : "")}");
            }
        }

        /// On or beside one of the roads into and between the mountain towns?
        static bool NearPass(float x, float z) { if (Mathf.Abs(x + 4150) < 14 && z < 4240 || Mathf.Abs(z - 7300) < 14 && x > -2300) return true; foreach (var r in West.MtPass) if (r.Box.xMin - 16 < x && x < r.Box.xMax + 16 && r.Box.yMin - 16 < z && z < r.Box.yMax + 16 && r.Off(x, z, out _, out _) < West.MtRim + 3) return true; return false; }

        /// Test tour "westclosed": only the coast's outer limit, with every piece's walls standing.
        IEnumerator WestClosedTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; int done = 0;
            // You stand out there, or the game puts the West away again.
            var at = West.W(14, 0, 57); at.y = Abroad.Level(at.x, at.z, 60); Abroad.Feet = at.y; You.Place(at, 0); yield return null;
            foreach (var p in Town.WestParcels) { if (ParcelRegion(p) != 0 || p.Name.StartsWith("LA far")) continue; if (++done % 150 == 0) yield return snap($"1795-pieces-{done / 150:00}", 1); if (p.Root != null) Town.ParcelDown(p); while (!Town.ParcelStep(p)) { } Settle(p); Town.ParcelDown(p); }
            WestClosed(land, note); yield return snap("1796-checked", 1);
        }

        /// The pieces the long wall checks can't settle, looked at by themselves: "westwalls".
        IEnumerator WestWallsTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at = West.W(14, 0, 57); at.y = Abroad.Level(at.x, at.z, 60); Abroad.Feet = at.y; You.Place(at, 0); yield return null;
            foreach (var (name, region) in new[] { ("Courthouse", 3), ("Reunion", 3), ("Lone Star", 3), ("Stadium", 3), ("Balboa", 1), ("Beverly Hills golf", 1), ("Back yards", 1), ("Farmers Market", 1), ("The Chateau", 1) }) { note(name + ":"); wallsOnly = name; yield return WestWalls(land, note, snap, region); } wallsOnly = null; yield return snap("1798-walls-checked", 1);
        }

        /// How far inland Malibu's fences and gates stand at x.
        static float MalibuTop(float x)
        {
            float top = -1e9f; foreach (var e in West.Edges) for (int i = 0; i + 1 < e.P.Length; i++) { var a = e.P[i]; var b = e.P[i + 1]; if (a.x > -1800 && b.x > -1800 || a.y > 395 || b.y > 395 || a.x == b.x || (x - a.x) * (x - b.x) > 0) continue; top = Mathf.Max(top, Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x))); }
            return top;
        }

        /// Walks everywhere you can walk, from the pier's gate on, and sees whether that ever leads out of the finished mile.
        /// The ground you can reach behind the city through Cahuenga Pass and up the 405, as the fences leave it: nothing else is meant to be open there.
        static Func<float, float, bool> PassesFenced()
        {
            const float S = 0.75f; var box = Rect.MinMaxRect(-1640, 1000, -1000, 3100); int W = (int)(box.width / S), H = (int)(box.height / S); var shut = new bool[W, H]; var seen = new bool[W, H]; var todo = new Queue<(int, int)>();
            foreach (var e in West.Edges) for (int i = 0; i + 1 < e.P.Length; i++) { Vector2 a = e.P[i], b = e.P[i + 1]; int n = Mathf.CeilToInt((b - a).magnitude / 0.25f); for (int j = 0; j <= n; j++) { var p = Vector2.Lerp(a, b, j / (float)Mathf.Max(1, n)); for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++) { int x = Mathf.RoundToInt((p.x + u * 0.3f - box.xMin) / S), z = Mathf.RoundToInt((p.y + v * 0.3f - box.yMin) / S); if (x >= 0 && z >= 0 && x < W && z < H) shut[x, z] = true; } } }
            void Go(int x, int z) { if (x < 0 || z < 0 || x >= W || z >= H || seen[x, z] || shut[x, z]) return; seen[x, z] = true; todo.Enqueue((x, z)); }
            Go((int)((-1171 - box.xMin) / S), (int)((2150 - box.yMin) / S)); while (todo.Count > 0) { var (x, z) = todo.Dequeue(); Go(x + 1, z); Go(x - 1, z); Go(x, z + 1); Go(x, z - 1); }
            return (x, z) => { int i = Mathf.RoundToInt((x - box.xMin) / S), j = Mathf.RoundToInt((z - box.yMin) / S); for (int u = -2; u <= 2; u++) for (int v = -2; v <= 2; v++) { int a = i + u, b = j + v; if (a >= 0 && b >= 0 && a < W && b < H && seen[a, b]) return true; } return false; };
        }

        void WestClosed(Abroad.Land land, Action<string> note, int region = 0)
        {
            var passes = region == 1 ? PassesFenced() : null;
            int fine = region >= 3 ? 2 : 1; float Step = 1.5f * fine; var seen = new HashSet<long>(); var todo = new Queue<(int x, int z, float y)>(); long Key(int x, int z) => ((long)x << 32) ^ (uint)z; int outside = 0; string where = ""; var via = new Dictionary<long, long>(); float feet = Abroad.Feet;
            // Every fence and wall round the edge stands before anybody sets off.
            foreach (var p in Town.WestParcels) if (p.Name.StartsWith("Edge ") && !p.Filed) { while (!Town.ParcelStep(p)) { } Town.FileParcel(p, land); Town.ParcelDown(p); }
            void Begin(float x, float z) { int i = Mathf.RoundToInt(x / Step), j = Mathf.RoundToInt(z / Step); seen.Add(Key(i, j)); todo.Enqueue((i, j, West.Ground(i * Step, j * Step))); }
            bool city = region == 1; if (region == 4) { Begin(West.LincolnX + 3, 5601); Begin(-4170, 8001); Begin(-4698, 5529); Begin(-4521, 7500); Begin(-5400, 6201); } else if (region == 3) { Begin(3, 4200); Begin(-1299, 5451); Begin(-129, 8199); Begin(-600, 5100); Begin(3, 6600); } else if (region == 2) { Begin(-3500, 1700); Begin(-1430, 1126); Begin(-2111, 1660); Begin(-2221, 3100); Begin(-2656, 2500); Begin(-5000, 2600); } else if (city) { Begin(-394, 700); Begin(-1171, 2150); Begin(-120, 3440); } else { Begin(-30, 60); Begin(-400, 0); Begin(-1300, West.TopRoad(-1300)); Begin(-880, 200); Begin(-250, 214); Begin(700, -6); }
            while (todo.Count > 0 && seen.Count < (region > 0 ? 5000000 : 1500000))
            {
                var (i, j, y) = todo.Dequeue(); float x = i * Step, z = j * Step, d = z - West.C(x);
                // Los Angeles is walked by its own tour.
                if (!city && z > West.InlandEnd + 7 && x > -1600 && West.InLA(x, z, 2)) continue; if (city && (z < West.InlandEnd + 2 || x < -1636)) continue; if (region == 2 && (x > West.LaHills || x > West.LaTop && z > 1500)) continue; if (city && z > West.LaRiver - 1 && Mathf.Abs(x) < 15 || region == 3 && z < West.BridgeZ0) continue;
                if (region == 4 && (z < West.TxFrom || x > West.TxX0) || region == 3 && x < West.TxX0 && Mathf.Abs(z - 7300) < 14 || region == 2 && z > West.DzZ1 && Mathf.Abs(x + 4150) < 14) continue;
                if (region < 2 && (West.InValleyLA(x, z, 2) || West.InArroyo(x, z, 8))) continue;
                if (!(region < 3 && West.OnHillRoad(x, z)) && (region == 4 ? !West.InValley(x, z, 2) && !NearPass(x, z) : region == 3 ? !West.InTexas(x, z, 2) && !(z < West.TxZ0 + 2 && Mathf.Abs(x) < 17) : region == 2 ? !(x > West.DzX0 - 2 && x < West.DzX1 + 2 && z > West.DzZ0 - 2 && z < West.DzZ1 + 2) && !West.InValleyLA(x, z, 2) && !West.ByHill(x, z, 18) && !(x > -1116 && Mathf.Abs(z - West.FourOhFiveZ) < 16) && !(x < -2990 && Mathf.Abs(z - West.HighwayZ) < 16) : city ? !West.InLA(x, z, 2) && !passes(x, z) || z > West.LaRiver + 2 : x < -1842 ? x < -6238 || z > MalibuTop(x) + 3 : x > West.MarinaX1 + 3 || x > 190 && z > West.MarinaZ1 + 3 || d > 420 && x < 100 && !(x < -960 && x > -1580) && !(x <= -1580 && x > -1668 && z < (x > -1625 ? Mathf.Lerp(368, 385, (x + 1625) / 45) : Mathf.Lerp(310, 368, (x + 1668) / 43)) + 3) || x > -780 && x < 180 && z > West.LincolnZ + 7 || x < -960 && x > -1600 && z > 388)) {
                    // The first one tells how it got there.
                    if (outside++ == 0 || outside % 400 == 0 && where.Length < 900) { if (outside > 1) where += " |"; long at = Key(i, j); for (int b = 0; b < 1500; b++) { if (b < 4 || b % 12 == 0 && b < 720) where += $" {(at >> 32) * Step:0.0},{(int)(uint)at * Step:0.0}"; if (!via.TryGetValue(at, out at)) break; } }
                    continue;
                }
                var here = West.W(x, y, z);
                for (int n = 0; n < 4; n++)
                {
                    int a = i + (n == 0 ? 1 : n == 1 ? -1 : 0), b = j + (n == 2 ? 1 : n == 3 ? -1 : 0); long key = Key(a, b); if (seen.Contains(key)) continue; float ax = a * Step, az = b * Step; if (Mathf.Abs(ax - West.TubeX) < 22 && az > 100) continue;
                    var there = West.W(ax, 0, az); Abroad.Feet = y; bool shut = false; for (int t = 1; t <= 6 * fine && !shut; t++) { var mid = Vector3.Lerp(here, there, t / (6f * fine)); shut = land.Hit(new Vector2(mid.x, mid.z), y); } if (shut || land.OnWater(new Vector2(there.x, there.z)) || (fine > 1 ? !Abroad.StepsTo(here, Vector3.Lerp(here, there, 0.5f), y) || !Abroad.StepsTo(Vector3.Lerp(here, there, 0.5f), there, Abroad.Level((here.x + there.x) / 2, (here.z + there.z) / 2, y)) : !Abroad.StepsTo(here, there, y))) continue;
                    seen.Add(key); via[key] = Key(i, j); todo.Enqueue((a, b, Abroad.Level(there.x, there.z, y)));
                }
            }
            Abroad.Feet = feet; note($"{(outside == 0 && seen.Count * Step * Step > 2e5f ? "PASS" : "FAIL")}  the mile is closed all round: {seen.Count * Step * Step / 1e6f:0.00} sq km to walk on, {outside} ways out{where}");
        }
    }
}
