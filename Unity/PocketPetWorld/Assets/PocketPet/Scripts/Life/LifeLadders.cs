using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// A ladder on every building. Where each one goes was worked out from pictures of the building's sides: the tour
    /// "ladderplan" writes them out, and Tools/ladders.py puts them in Resources/PocketPet, one file for home and one for each
    /// country, read when you're there. A building that isn't in there (new, or moved since) gets
    /// its ladder worked out the same way the first time you come near it. Tall ones are bolted to the wall, a house
    /// has one leaning on its eaves. Only the ones near you exist as shapes.
    public partial class Life
    {
        public class SideLadder
        {
            public Rect Foot; public Vector3 At;        // the building; and the middle of the ladder's foot
            public float Yaw, Top, Off;                 // facing the wall, how high the edge is, and how far the wall is from it
            public bool Lean;
            public GameObject Shape; public bool Hung;    // drawn; and there to be climbed
            Rooftops.Climb climb;
            public Rooftops.Climb Climb
            {
                get
                {
                    if (climb != null) return climb;
                    var c = climb = new Rooftops.Climb { A = At - In * 0.32f, Yaw = Yaw, Finds = true };
                    c.B = c.A + (Lean ? In * ((Top - At.y) * RungLean) : Vector3.zero); c.B.y = Top - 0.05f;
                    c.Foot = Flat(c.A - In * 0.4f); c.Land = c.B + In * 1.5f;
                    return c;
                }
            }
            public Vector3 In => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        }

        readonly Dictionary<Rect, SideLadder> sideLadders = new Dictionary<Rect, SideLadder>();
        readonly HashSet<Rect> ladderless = new HashSet<Rect>();       // looked at, and there's no good place
        readonly Dictionary<Vector2Int, List<SideLadder>> plannedLadders = new Dictionary<Vector2Int, List<SideLadder>>();
        readonly List<(float far, SideLadder l)> laddersNear = new List<(float, SideLadder)>(); readonly HashSet<SideLadder> laddersDrawn = new HashSet<SideLadder>(), laddersKeep = new HashSet<SideLadder>();
        readonly List<(Rect foot, float top)> ladderBuildings = new List<(Rect, float)>();
        float laddersAt; bool ladderPlanning, ladderBake; int ladderCount = -1; Abroad.Land ladderLand;
        const float LadderSeen = 110; const int LaddersShown = 40;      // a city abroad has thousands: only the nearest exist
         string ladderWhy = "";                    // why a building got none, for the test tour

        static Vector2Int LadderKey(Vector2 c) => new Vector2Int(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y));

        void LaddersTick()
        {
            if (Time.time < laddersAt || Town == null || ladderBake) return;
            laddersAt = Time.time + 0.4f;
            FileLadders();
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; laddersNear.Clear(); laddersKeep.Clear();
            // The town was built anew and forgot every ladder.
            foreach (var l in laddersDrawn) { if (!Rooftops.Climbs.Contains(l.Climb)) foreach (var q in laddersDrawn) Rooftops.Climbs.Add(q.Climb); break; }
            var on = ladderSide;
            foreach (var l in sideLadders.Values)
            {
                float far = Mathf.Max(Mathf.Abs(l.At.x - me.x), Mathf.Abs(l.At.z - me.z));
                if (far < LadderSeen || l == on) laddersNear.Add((l == on ? 0 : far, l));
            }
            laddersNear.Sort((a, b) => a.far.CompareTo(b.far));
            // One that comes into the nearest forty and goes again would flicker: the drawn ones stay a little longer.
            for (int i = 0; i < laddersNear.Count && i < LaddersShown + 12; i++) if (i < LaddersShown || laddersDrawn.Contains(laddersNear[i].l)) laddersKeep.Add(laddersNear[i].l);
            laddersGone.Clear(); foreach (var l in laddersDrawn) if (!laddersKeep.Contains(l)) laddersGone.Add(l);
            foreach (var l in laddersGone) TakeDown(l);
            int made = 0;
            foreach (var (far, l) in laddersNear)
            {
                if (!laddersKeep.Contains(l) || laddersDrawn.Contains(l) || made > 0 && far > 30 || made > 3) continue;
                // Somebody already put a ladder or a fire escape on this one.
                if (HasLadder(l.Foot)) { ladderless.Add(l.Foot); sideLadders.Remove(l.Foot); continue; }
                Hang(l); made++;
            }
            // One nobody has worked out yet.
            if (ladderPlanning || !GunProbe.Works || InCar || suitOn || !CanClimbWalls || Rooftops.On != null || OnLadder || Leaping) return;
            Rect next = default; float top = 0, best = 60;
            foreach (var (foot, high) in ladderBuildings)
            {
                float far = Vector2.Distance(foot.center, new Vector2(me.x, me.z)) - Mathf.Max(foot.width, foot.height) / 2;
                if (far < best && !sideLadders.ContainsKey(foot) && !ladderless.Contains(foot)) { best = far; next = foot; top = high; }
            }
            if (best < 60) StartCoroutine(PlanLadder(next, top));
        }

        /// The buildings there are now, and the ladders already worked out for them.
        void FileLadders()
        {
            var land = Abroad.Here; int count = Town.Roofs.Count; bool west = land != null && land.Id == "west";
            if (west) foreach (var p in Town.WestParcels) if (p.Ready) count += 1000 + p.Roofs.Count;
            if (count == ladderCount && land == ladderLand) return;
            bool newLand = land != ladderLand;
            if (newLand) { ladderless.Clear(); foreach (var r in new List<Rect>(sideLadders.Keys)) if (r.y < -5000) DropSide(r); }
            ladderCount = count; ladderLand = land; ladderBuildings.Clear();
            if (!laddersRead || newLand) { laddersRead = true; plannedLadders.Clear(); ReadLadders("home"); if (land != null) ReadLadders(land.Id); }
            var seen = new HashSet<Rect>();
            foreach (var (foot, top) in Town.Roofs) if (seen.Add(foot)) Building(foot, top);
            if (land != null) foreach (var foot in PocketPet.Town.EuroBuildings) if (land.Area.Overlaps(foot) && seen.Add(foot)) Building(foot, 0);

            if (west)
            {
                // The coast's blocks come and go as you drive along it, and their ladders with them.
                foreach (var p in Town.WestParcels) if (p.Ready) foreach (var (foot, top) in p.Roofs) { var at = p.W(foot); if (seen.Add(at)) Building(at, p.At.y + top); }
                foreach (var foot in new List<Rect>(sideLadders.Keys)) if (foot.y < -5000 && !seen.Contains(foot)) DropSide(foot);
            }

            void Building(Rect foot, float top)
            {
                if (Mathf.Min(foot.width, foot.height) < 3.1f || top > 0 && top < 2.6f) return;
                ladderBuildings.Add((foot, top));
                if (sideLadders.ContainsKey(foot) || ladderless.Contains(foot)) return;
                // The files are rounded, so one on the line between two squares may be filed in the next.
                for (int i = 0; i < 4; i++) if (Planned(foot, LadderKey(foot.center + new Vector2(i % 2 == 0 ? -0.02f : 0.02f, i < 2 ? -0.02f : 0.02f)))) return;
            }
            bool Planned(Rect foot, Vector2Int key)
            {
                if (!plannedLadders.TryGetValue(key, out var some)) return false;
                var l = some.Find(q => Mathf.Abs(q.Foot.width - foot.width) < 0.1f && Mathf.Abs(q.Foot.height - foot.height) < 0.1f && (q.Foot.center - foot.center).sqrMagnitude < 0.04f);
                if (l == null) return false;
                l.Foot = foot; AddSide(l); return true;
            }
        }

        void ReadLadders(string where)
        {
            var file = Resources.Load<TextAsset>("PocketPet/ladders-" + where); if (file == null) return;
            var raw = file.bytes; Resources.UnloadAsset(file); const int Each = 11;
            for (int row = 0; (row + 1) * Each * 4 <= raw.Length; row++)
            {
                float F(int i) => System.BitConverter.ToSingle(raw, (row * Each + i) * 4);
                var l = new SideLadder { Foot = new Rect(F(0), F(1), F(2), F(3)), At = new Vector3(F(4), F(5), F(6)), Yaw = F(7), Top = F(8), Off = F(9), Lean = F(10) > 0.5f };
                var key = LadderKey(l.Foot.center); if (!plannedLadders.TryGetValue(key, out var some)) plannedLadders[key] = some = new List<SideLadder>(); some.Add(l);
            }
        }

        static string LadderLine(SideLadder l) => string.Format(CultureInfo.InvariantCulture, "{0:0.00} {1:0.00} {2:0.00} {3:0.00} {4:0.00} {5:0.00} {6:0.00} {7:0.0} {8:0.00} {9:0.00} {10}", l.Foot.x, l.Foot.y, l.Foot.width, l.Foot.height, l.At.x, l.At.y, l.At.z, l.Yaw, l.Top, l.Off, l.Lean ? 1 : 0);

        /// A leaning one stands this much further out for every meter up.
        const float RungLean = 0.24f;

        void AddSide(SideLadder l)
        {
            sideLadders[l.Foot] = l;
        }

        /// Up on the wall: drawn, and there to be climbed.
        void Hang(SideLadder l)
        {
            if (l.Shape == null) l.Shape = LadderShape(l);
            if (!l.Hung) { l.Hung = true; Rooftops.Climbs.Add(l.Climb); }
            laddersDrawn.Add(l);
        }

        void TakeDown(SideLadder l)
        {
            if (l.Shape != null) { Destroy(l.Shape.GetComponent<MeshFilter>().sharedMesh); Destroy(l.Shape); l.Shape = null; }
            if (l.Hung) { l.Hung = false; Rooftops.Climbs.Remove(l.Climb); }
            laddersDrawn.Remove(l);
        }
        readonly List<SideLadder> laddersGone = new List<SideLadder>(); bool laddersRead;
        /// The one you're on, whatever else is near.
        SideLadder ladderSide { get { if (ladder == null || !ladder.Finds) return null; foreach (var l in laddersDrawn) if (l.Climb == ladder) return l; return null; } }

        void DropSide(Rect foot)
        {
            if (!sideLadders.TryGetValue(foot, out var l)) return;
            TakeDown(l); sideLadders.Remove(foot);
        }

        static bool HasLadder(Rect foot)
        {
            var round = new Rect(foot.x - 2, foot.y - 2, foot.width + 4, foot.height + 4);
            foreach (var c in Rooftops.Climbs) if (!c.Finds && c.Low == null && c.High != null && !c.Stairs && !c.Gone && round.Contains(new Vector2(c.A.x, c.A.z))) return true;
            return false;
        }

        // ---------- Working out where one goes ----------

        /// Could somebody stand there, on ground of that height? Your own feet stay on the level they're on: you may be up on a roof.
        bool StandsAt(Vector3 p, float ground) { float feet = Abroad.Feet; if (Abroad.Here != null) Abroad.Feet = ground; bool ok = CanStandAt(p); Abroad.Feet = feet; return ok; }

        IEnumerator PlanLadder(Rect foot, float top)
        {
            ladderPlanning = true; SideLadder best = null; ladderWhy = "";
            // A long wall has hundreds of spots to try: a few thousandths of a second of it a picture (0.1 s at once on the phone, before).
            yield return null; var clock = System.Diagnostics.Stopwatch.StartNew(); bool Long() => clock.Elapsed.TotalMilliseconds > (Shooting ? 40 : 3);      // (the test machines show a picture a second)
            // A second, easier look where the first finds nothing: deep eaves, a wall set back from its lot, a door close by.
            if (!HasLadder(foot)) for (int pass = 0; pass < 2 && best == null; pass++)
            {
                bool easy = pass > 0; float reach = easy ? 1.9f : 1.0f; int stood = 0, wall = 0, near = 0, no = 0; float cellOf = 0;      // a tall one's picture is coarse, so its edge is measured again from above
                var found = new List<(float cost, SideLadder l)>();
                for (int side = 0; side < 4; side++)
                {
                    var into = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left; var along = Vector3.Cross(Vector3.up, into);
                    float wide = side < 2 ? foot.width : foot.height, deep = side < 2 ? foot.height : foot.width;
                    var mid = new Vector3(foot.center.x, 0, foot.center.y) - into * deep / 2;
                    // Somewhere to stand at the foot of it?
                    var spots = new List<float>();
                    for (float s = -wide / 2 + 0.6f; s <= wide / 2 - 0.6f; s += 0.25f)
                    {
                        if (Long()) { yield return null; clock.Restart(); }
                        var p = mid + along * s; if (CanStandAt(p - into * 1.25f) && (easy || CanStandAt(p - into * 1.7f)) && (!DoorBeside(p - into) || easy && wide < 9)) spots.Add(s);
                    }
                    stood += spots.Count; if (spots.Count == 0) continue;
                    float ground = SandFeet.Ground(mid - into * 1.3f), tall = (top > 0 ? Mathf.Max(top - ground, 3) : 24) + 2.5f, half = Mathf.Clamp(Mathf.Max(Mathf.Min(wide / 2 + 0.5f, 14), tall / 2 + 0.5f), 4, 92);
                    const float Out = 2.6f; bool back = false; GunProbe.Look pic = default; float middle = Mathf.Clamp(spots[spots.Count / 2], -Mathf.Max(0, wide / 2 - half), Mathf.Max(0, wide / 2 - half));
                    var eye = mid + along * middle - into * Out; eye.y = ground + half - 0.4f;
                    for (float t = 0; t < 1 && !GunProbe.Face(eye, into, half, Out + 6, look => { pic = look; back = true; }); t += 0.02f) yield return null;
                    for (int i = 0; i < 40 && !back; i++) yield return null;
                    if (!back) continue;
                    float cell = half * 2 / pic.Size; cellOf = Mathf.Max(cellOf, cell > 0.2f ? cell : 0); int span = 0;
                    foreach (var s in spots)
                    {
                        if (++span % 24 == 0 || Long()) { yield return null; clock.Restart(); }
                        float q = s - middle; if (Mathf.Abs(q) > half - 0.5f) continue;
                        if (LadderColumn(pic, q, ground, cell, Out, easy ? 3.5f : 1.3f, out float edge, out float far, out float rough, out float eave) is false) continue;
                        wall++; float high = edge - ground; bool lean = high < 7.2f && eave > 0.2f;
                        float off = lean ? eave : far; if (off > reach) continue; near++;
                        float cost = off + rough * 2 + (top > 0 ? Mathf.Max(0, top - edge - 1) * 0.12f : 0) + 0.25f * Mathf.Clamp01(1 - (wide / 2 - Mathf.Abs(s)) / 3) * -1;
                        // Not the first thing you see: a side with a door on it is the front.
                        foreach (var d in doors) if (d != null) { var to = Flat(d.Stand - mid); if (Mathf.Abs(Vector3.Dot(to, along)) < wide / 2 + 1 && Mathf.Abs(Vector3.Dot(to, into)) < 3) { cost += 0.8f; break; } }
                        var at = mid + along * s - into * (lean ? off + 0.12f + high * RungLean : off + 0.14f); at.y = ground;
                        if (!StandsAt(at - into * 0.5f, ground) || !StandsAt(at - into * 0.85f, ground)) continue;
                        found.Add((cost, new SideLadder { Foot = foot, At = at, Yaw = Quaternion.LookRotation(into).eulerAngles.y, Top = edge, Off = lean ? 0.1f : off + 0.14f, Lean = lean }));
                    }
                }
                found.Sort((a, b) => a.cost.CompareTo(b.cost));
                // The best one that really leads onto something.
                for (int tries = 0; tries < 10 && found.Count > 0 && best == null; tries++)
                {
                    var l = found[0].l; var b = l.At - l.In * 0.32f + (l.Lean ? l.In * ((l.Top - l.At.y) * RungLean) : Vector3.zero); b.y = l.Top;
                    RoofMap.Forget(); float t0 = Time.time; bool ok = false;
                    while (Time.time - t0 < 1.5f) { if (OverTheEdge(b, l.In, l.Top - 0.05f + cellOf, out var land)) { ok = true; if (cellOf > 0.2f) l.Top = Mathf.Max(land.y, RoofMap.Peak(b + l.In * 0.3f, land)); break; } if (RoofMap.Knows(b + l.In * 1.5f, 2)) break; yield return null; }
                    if (ok) best = l; else no++; if (!ok) found.RemoveAll(f => Mathf.Abs(f.l.Yaw - l.Yaw) < 1 && Flat(f.l.At - l.At).sqrMagnitude < 9);
                }
                RoofMap.Forget(); ladderWhy += (easy ? ", then " : "") + stood + " spots, " + wall + " walls, " + near + " near, " + no + " led nowhere";
            }
            if (best != null) AddSide(best); else ladderless.Add(foot);
            ladderPlanning = false;
        }

        /// Up one line of the wall: how high it goes without a gap, how far it sticks out, how uneven it is, and how far
        /// the eaves stick out past the wall under them.
        static bool LadderColumn(GunProbe.Look pic, float s, float ground, float cell, float outBy, float setBack, out float edge, out float far, out float rough, out float eave)
        {
            edge = far = rough = eave = 0; int n = pic.Size, a = Mathf.Clamp((int)((s - 0.34f + pic.Half) / cell), 0, n - 1), b = Mathf.Clamp((int)((s + 0.34f + pic.Half) / cell), 0, n - 1);
            var outs = new List<float>(); float gap = 0; int first = Mathf.Max(0, Mathf.CeilToInt((0.35f + 0.4f) / cell));
            for (int r = first; r < n; r++)
            {
                float near = 99; for (int c = a; c <= b; c++) { float d = pic.Far[r * n + c]; if (d >= 0 && d < near) near = d; }
                if (near > outBy + setBack) { gap += cell; if (gap > 1.1f) break; continue; }
                gap = 0; outs.Add(outBy - near); edge = ground - 0.4f + (r + 1) * cell;
            }
            if (outs.Count < 4 || edge - ground < 2.6f || edge - ground > pic.Half * 2 - 1.2f) return false;
            far = -9; foreach (var o in outs) far = Mathf.Max(far, o);
            var flat = new List<float>(outs); flat.Sort(); float wall = flat[flat.Count / 2]; int under = Mathf.Max(1, outs.Count - Mathf.CeilToInt(0.9f / cell)); float most = -9;
            for (int i = 0; i < outs.Count; i++) { rough += Mathf.Abs(outs[i] - wall); if (i < under) most = Mathf.Max(most, outs[i]); }
            rough /= outs.Count; eave = far > most + 0.2f ? far : 0;
            return true;
        }

        // ---------- What it looks like ----------

        GameObject LadderShape(SideLadder l)
        {
            var at = new List<Vector3>(); var facing = new List<Vector3>(); var pic = new List<Vector2>(); var corners = new List<int>();
            // Out of the wall is -z, up is y, in ladder space.
            float high = l.Top - l.At.y, wall = l.Off, tilt = l.Lean ? Mathf.Atan(RungLean) * Mathf.Rad2Deg : 0, len = l.Lean ? high / Mathf.Cos(tilt * Mathf.Deg2Rad) + 0.7f : high + 1.0f;
            const float half = 0.24f;
            foreach (float s in new[] { -half, half })
            {
                Bar(new Vector3(s, 0.02f, 0), new Vector3(s, len, 0), 0.022f, 0.035f);
                if (l.Lean) { Bar(new Vector3(s, 0, 0), new Vector3(s, 0.05f, 0), 0.045f, 0.06f); continue; }
                Bar(new Vector3(s, len, 0), new Vector3(s, len, wall + 0.5f), 0.022f, 0.03f); Bar(new Vector3(s, len, wall + 0.5f), new Vector3(s, high - 0.5f, wall + 0.5f), 0.022f, 0.03f);
                for (float y = 1.2f; y < high - 0.2f; y += 2.4f) Bar(new Vector3(s, y, 0), new Vector3(s, y, wall + 0.05f), 0.015f, 0.02f);
            }
            for (float y = 0.4f; y < (l.Lean ? len - 0.1f : high + 0.1f); y += 0.32f) Bar(new Vector3(-half, y, 0), new Vector3(half, y, 0), 0.016f, 0.016f);
            var m = new Mesh { name = "Side ladder" }; m.SetVertices(at); m.SetNormals(facing); m.SetUVs(0, pic); m.indexFormat = at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetTriangles(corners, 0); m.UploadMeshData(true);
            var go = new GameObject("Side ladder"); go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(l.At, Quaternion.Euler(0, l.Yaw, 0) * Quaternion.Euler(tilt, 0, 0));
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = l.Lean ? Shapes.Mat(Shapes.Hex("#B4B9BF"), 0.6f) : Shapes.Mat(Shapes.Hex("#3B4048"), 0.45f);
            return go;

            void Bar(Vector3 p, Vector3 q, float w, float d)
            {
                var way = (q - p).normalized; var x = Mathf.Abs(way.y) > 0.9f ? Vector3.right : Mathf.Abs(way.x) > 0.9f ? Vector3.up : Vector3.right; var z = Vector3.Cross(way, x).normalized; x *= w; z *= d;
                Side(p, q, x, z); Side(p, q, -x, -z); Side(p, q, z, -x); Side(p, q, -z, x);
                End(q, x, z, way); End(p, z, x, -way);
            }
            void Side(Vector3 p, Vector3 q, Vector3 to, Vector3 by) => Quad(p + to - by, p + to + by, q + to + by, q + to - by, to.normalized);
            void End(Vector3 p, Vector3 x, Vector3 z, Vector3 to) => Quad(p - x - z, p + x - z, p + x + z, p - x + z, to);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to)
            {
                int i = at.Count; at.Add(a); at.Add(b); at.Add(c); at.Add(d); for (int k = 0; k < 4; k++) { facing.Add(to); pic.Add(Vector2.zero); }
                bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), to) < 0;
                if (turn) { corners.Add(i); corners.Add(i + 2); corners.Add(i + 1); corners.Add(i); corners.Add(i + 3); corners.Add(i + 2); }
                else { corners.Add(i); corners.Add(i + 1); corners.Add(i + 2); corners.Add(i); corners.Add(i + 2); corners.Add(i + 3); }
            }
        }
    }
}
