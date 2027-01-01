using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Clean-up pass for "invisible walls". Everything you bump into outdoors is a rectangle in
    /// Solids (and Car.Solids for driving). Over many builds some of those rectangles were left
    /// behind with nothing standing in them (a tree that got cleared, a sign that moved, padding
    /// wider than the building), so the car or your character stopped against thin air.
    ///
    /// Once the whole world is built we look at every visible mesh's footprint and:
    ///  - drop a solid that has nothing at all standing inside it,
    ///  - shrink a solid that is much bigger than what stands inside it, down to what's there.
    /// Water (ponds, pools, the lake) counts as something, so you still can't walk into it, and
    /// very long boundary lines (the map edge, the ocean, the river) are left alone.
    public partial class Town
    {
        struct Foot { public Rect R; public float Y0, Y1; public bool Wet; public string Name; public GameObject Go; }

        readonly List<Foot> feet = new List<Foot>();
        readonly Dictionary<long, List<int>> footGrid = new Dictionary<long, List<int>>();
        const float FootCell = 20f;
        static long FootKey(int x, int z) => ((long)x << 32) ^ (uint)z;

        static readonly string[] WetWords = { "water", "pond", "lake", "ocean", "river", "pool", "tub", "fountain", "surf", "wave", "harbor", "marina", "ice rink" };

        /// Only the invisible-wall check and the gas stations use the footprints, while the world is built: 13 MB.
        public void ForgetFootprints()
        {
            feet.Clear(); feet.TrimExcess(); footGrid.Clear(); footGrid.TrimExcess(); upright.Clear(); upright.TrimExcess(); footSeen.Clear(); footSeen.TrimExcess();
        }

        /// Every mesh in the scene with its footprint on the ground (moving cars left out).
        public void IndexFootprints()
        {
            feet.Clear(); footGrid.Clear(); upright.Clear();
            var cars = new HashSet<Transform>();
            foreach (var c in Car.All) if (c != null) cars.Add(c.transform);
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                bool onCar = false;
                for (var t = mf.transform; t != null; t = t.parent) if (cars.Contains(t)) { onCar = true; break; }
                if (onCar) continue;
                var b = mesh.bounds;
                var m = mf.transform.localToWorldMatrix;
                var c = m.MultiplyPoint3x4(b.center);
                Vector3 ax = m.GetColumn(0), ay = m.GetColumn(1), az = m.GetColumn(2), e = b.extents;
                var we = new Vector3(
                    Mathf.Abs(ax.x) * e.x + Mathf.Abs(ay.x) * e.y + Mathf.Abs(az.x) * e.z,
                    Mathf.Abs(ax.y) * e.x + Mathf.Abs(ay.y) * e.y + Mathf.Abs(az.y) * e.z,
                    Mathf.Abs(ax.z) * e.x + Mathf.Abs(ay.z) * e.y + Mathf.Abs(az.z) * e.z);
                string name = mf.gameObject.name.ToLowerInvariant();
                bool wet = false;
                foreach (var w in WetWords) if (name.Contains(w)) { wet = true; break; }
                var f = new Foot { R = new Rect(c.x - we.x, c.z - we.z, we.x * 2, we.z * 2), Y0 = c.y - we.y, Y1 = c.y + we.y, Wet = wet, Name = mf.gameObject.name, Go = mf.gameObject };
                // Flat things (roads, lawns, sidewalks, lot paint) never count: you can't bump into them.
                if (f.Y1 - f.Y0 < 0.3f && !f.Wet) continue;
                // Giant merged meshes (highway decks, forests, terrain) cover everything by their box,
                // so look at their actual upright faces instead.
                if (f.R.width > 150 && f.R.height > 150 && !f.Wet && KitLater.Readable(mesh)) { MarkUpright(mesh, m); continue; }
                int i = feet.Count;
                feet.Add(f);
                int x0 = Mathf.FloorToInt(f.R.xMin / FootCell), x1 = Mathf.FloorToInt(f.R.xMax / FootCell);
                int z0 = Mathf.FloorToInt(f.R.yMin / FootCell), z1 = Mathf.FloorToInt(f.R.yMax / FootCell);
                if ((x1 - x0 + 1) * (z1 - z0 + 1) > 4000) { x0 = x1 = z0 = z1 = int.MinValue; }   // giant meshes go in one bucket
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long k = FootKey(x, z);
                        if (!footGrid.TryGetValue(k, out var l)) footGrid[k] = l = new List<int>();
                        l.Add(i);
                    }
            }
        }

        readonly HashSet<int> footSeen = new HashSet<int>();
        readonly HashSet<long> upright = new HashSet<long>();   // 2 m cells with a wall or trunk of a giant mesh

        static float RoughGround(float x, float z) => x < Mtn.East ? Mtn.H(x, z) : Dunes.H(x, z);

        void MarkUpright(Mesh mesh, Matrix4x4 m)
        {
            var v = mesh.vertices; var tri = mesh.triangles;
            for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                Vector3 a = v[tri[t]], b = v[tri[t + 1]], c = v[tri[t + 2]];
                var n = Vector3.Cross(b - a, c - a);
                float len = n.magnitude;
                if (len < 1e-6f || Mathf.Abs(n.y) > 0.7f * len) continue;     // floors, roofs, road surfaces
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float g = RoughGround((x0 + x1) / 2, (z0 + z1) / 2);
                if (y0 > g + 2.5f || y1 < g + 0.3f) continue;
                int cx0 = Mathf.FloorToInt(x0 / 2), cx1 = Mathf.Min(Mathf.FloorToInt(x1 / 2), cx0 + 20);
                int cz0 = Mathf.FloorToInt(z0 / 2), cz1 = Mathf.Min(Mathf.FloorToInt(z1 / 2), cz0 + 20);
                for (int x = cx0; x <= cx1; x++)
                    for (int z = cz0; z <= cz1; z++) upright.Add(FootKey(x, z));
            }
        }

        bool UprightIn(Rect r)
        {
            if (upright.Count == 0) return false;
            int x0 = Mathf.FloorToInt(r.xMin / 2), x1 = Mathf.FloorToInt(r.xMax / 2), z0 = Mathf.FloorToInt(r.yMin / 2), z1 = Mathf.FloorToInt(r.yMax / 2);
            if ((x1 - x0 + 1) * (z1 - z0 + 1) > 5000) return true;
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (upright.Contains(FootKey(x, z))) return true;
            return false;
        }
        public readonly List<Rect> AuditGhosts = new List<Rect>(), AuditShrunk = new List<Rect>();
        readonly List<(Rect r, GameObject[] owners)> switchable = new List<(Rect, GameObject[])>();
        readonly List<bool> switchOn = new List<bool>();
        List<Rect> switchCarList;
        float switchClock = -1;

        /// Walls that belong to things that can be hidden: they only stop you while the thing shows.
        public void SolidSwitchTick()
        {
            if (switchable.Count == 0 || Time.unscaledTime < switchClock) return;
            switchClock = Time.unscaledTime + 0.5f;
            for (int i = 0; i < switchable.Count; i++)
            {
                bool want = false;
                foreach (var o in switchable[i].owners) if (o != null && o.activeInHierarchy) { want = true; break; }
                if (want == switchOn[i]) continue;
                switchOn[i] = want;
                var r = switchable[i].r;
                if (want) { Solids.Add(r); switchCarList?.Add(r); }
                else { Solids.Remove(r); switchCarList?.Remove(r); }
            }
        }

        /// The meshes that stand on the ground inside r (not overhead decks or signs).
        void FeetIn(Rect r, float ground, List<int> into, float maxSize = float.MaxValue)
        {
            into.Clear(); footSeen.Clear();
            void Scan(List<int> l)
            {
                foreach (int i in l)
                {
                    if (!footSeen.Add(i)) continue;
                    var f = feet[i];
                    if (!f.R.Overlaps(r)) continue;
                    if (f.Y0 > ground + 2.5f || f.Y1 < ground - 1.5f) continue;
                    if (f.R.width > maxSize && f.R.height > maxSize) continue;
                    into.Add(i);
                }
            }
            if (footGrid.TryGetValue(FootKey(int.MinValue, int.MinValue), out var giant)) Scan(giant);
            int x0 = Mathf.FloorToInt(r.xMin / FootCell), x1 = Mathf.FloorToInt(r.xMax / FootCell);
            int z0 = Mathf.FloorToInt(r.yMin / FootCell), z1 = Mathf.FloorToInt(r.yMax / FootCell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (footGrid.TryGetValue(FootKey(x, z), out var l)) Scan(l);
        }

        static Rect Shrink(Rect r, float by) => Rect.MinMaxRect(r.xMin + by, r.yMin + by, r.xMax - by, r.yMax - by);
        static Rect Clip(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        /// Things that keep stopping you even when small or thin: building walls, highway barriers
        /// and medians, bridge piers, docks, cliffs and anything that keeps you on a deck.
        static readonly string[] KeepWords = { "wall", "barrier", "divider", "parapet", "tunnel", "jersey", "pier", "pillar", "bridge", "dock", "cliff", "pylon", "deck", "guard" };

        static bool Small(Rect r) => r.width * r.height <= 9f && Mathf.Max(r.width, r.height) <= 4.5f;

        /// Hand-tuned spots that must stay exactly as they are: home, its yard and garage.
        static bool AuditSkip(Rect r) =>
            r.width > 80 || r.height > 80 || r.width * r.height < 0.01f
            || (r.center - new Vector2(7, 6)).magnitude < 45;

        /// Drops ghost solids and shrinks oversized ones, in both lists. Returns a report.
        public string AuditSolids(List<Rect> carSolids, out int removed, out int shrunk)
        {
            removed = shrunk = 0;
            AuditGhosts.Clear(); AuditShrunk.Clear(); switchable.Clear(); switchOn.Clear();
            switchCarList = carSolids;
            var verdict = new Dictionary<Rect, Rect?>();
            var report = new StringBuilder();
            var near = new List<int>();
            var onRoad = new StringBuilder();
            var passable = new HashSet<Rect>();
            var propNames = new Dictionary<string, int>();
            bool Prop(Rect r, List<int> near, bool wet)
            {
                if (wet) return false;
                foreach (int i in near)
                {
                    string n = feet[i].Name.ToLowerInvariant();
                    foreach (var k in KeepWords) if (n.Contains(k)) return false;
                }
                if (!Small(r) && Mathf.Min(r.width, r.height) > 0.7f) return false;
                foreach (int i in near) { propNames.TryGetValue(feet[i].Name, out int c); propNames[feet[i].Name] = c + 1; }
                return true;
            }
            void Judge(Rect s)
            {
                if (verdict.ContainsKey(s)) return;
                if (AuditSkip(s) || limits.Contains(s) || !World.Contains(s.center)) { verdict[s] = s; return; }
                float ground = GroundY(s.center.x, s.center.y, 0);
                FeetIn(Shrink(s, Mathf.Min(0.05f, Mathf.Min(s.width, s.height) * 0.2f)), ground, near);
                bool giant = UprightIn(s);
                if (near.Count == 0 && !giant)
                {
                    verdict[s] = null;
                    AuditGhosts.Add(s);
                    report.AppendLine("GHOST  " + Fmt(s));
                    return;
                }
                if (near.Count == 0) { verdict[s] = s; if (Small(s)) passable.Add(s); return; }
                if (!giant)
                {
                    bool seen = false;
                    foreach (int i in near) if (feet[i].Go != null && feet[i].Go.activeInHierarchy) { seen = true; break; }
                    if (!seen)
                    {
                        // Only switched-off things stand here (a building that isn't shown yet, a
                        // hidden prop): the wall comes and goes with them.
                        var owners = new List<GameObject>();
                        foreach (int i in near) if (feet[i].Go != null && !owners.Contains(feet[i].Go)) owners.Add(feet[i].Go);
                        switchable.Add((s, owners.ToArray()));
                        verdict[s] = s;
                        report.AppendLine("HIDDEN " + Fmt(s) + "  (" + Names(near) + ")");
                        return;
                    }
                }
                // What's actually standing there, clipped to the solid.
                Rect u = Clip(feet[near[0]].R, s);
                bool wet = false;
                foreach (int i in near)
                {
                    var c = Clip(feet[i].R, s);
                    if (c.width <= 0 || c.height <= 0) continue;
                    u = Rect.MinMaxRect(Mathf.Min(u.xMin, c.xMin), Mathf.Min(u.yMin, c.yMin), Mathf.Max(u.xMax, c.xMax), Mathf.Max(u.yMax, c.yMax));
                    wet |= feet[i].Wet;
                }
                float area = s.width * s.height, used = Mathf.Max(0, u.width) * Mathf.Max(0, u.height);
                if (!wet && !giant && area >= 8 && used < area * 0.6f && u.width > 0.2f && u.height > 0.2f)
                {
                    var t = Clip(Rect.MinMaxRect(u.xMin - 0.15f, u.yMin - 0.15f, u.xMax + 0.15f, u.yMax + 0.15f), s);
                    verdict[s] = t;
                    AuditShrunk.Add(s);
                    report.AppendLine("SHRUNK " + Fmt(s) + " -> " + Fmt(t) + "  (" + Names(near) + ")");
                    s = t;
                }
                else verdict[s] = s;
                if (Prop(s, near, wet)) { passable.Add(s); return; }
                // Anything still standing on a street gets listed so it can be checked by eye.
                foreach (var r in Roads)
                {
                    if (r.Sky || r.Mountain || !r.Area.Overlaps(Shrink(s, 0.1f))) continue;
                    float along = r.Horizontal ? s.center.x : s.center.y;
                    if (DeckOn(r, along) > 0.05f) continue;
                    onRoad.AppendLine("ONROAD " + Fmt(s) + " on " + r.Name + "  (" + Names(near) + ")");
                    break;
                }
            }
            foreach (var s in Solids) Judge(s);
            foreach (var s in carSolids) Judge(s);
            int Apply(List<Rect> list)
            {
                int cut = 0;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var v = verdict[list[i]];
                    if (v == null) { list.RemoveAt(i); cut++; }
                    else if (v.Value != list[i]) list[i] = v.Value;
                }
                return cut;
            }
            removed = Apply(Solids);
            Apply(carSolids);
            foreach (var kv in verdict) if (kv.Value != null && kv.Value.Value != kv.Key) shrunk++;
            // Props don't stop anyone anymore: you go right through benches, signs, lamps, trees, fences.
            int props = 0;
            for (int i = Solids.Count - 1; i >= 0; i--) if (passable.Contains(Solids[i])) { Solids.RemoveAt(i); props++; }
            for (int i = carSolids.Count - 1; i >= 0; i--) if (passable.Contains(carSolids[i])) carSolids.RemoveAt(i);
            var top = new List<KeyValuePair<string, int>>(propNames);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            report.Append("PROPS made pass-through: " + props + ". Kinds: ");
            for (int i = 0; i < top.Count && i < 60; i++) report.Append(top[i].Key + " " + top[i].Value + ", ");
            report.AppendLine();
            // Everything that only belongs to hidden things starts switched off.
            foreach (var x in switchable) { switchOn.Add(false); while (Solids.Remove(x.r)) { } while (carSolids.Remove(x.r)) { } }
            return "Solids audit: " + verdict.Count + " checked, " + removed + " ghosts removed, " + shrunk + " shrunk, " + switchable.Count + " tied to hidden things, " + feet.Count + " meshes, " + upright.Count + " upright cells\n" + report + onRoad;
        }

        string Names(List<int> near)
        {
            var seen = new List<string>();
            foreach (int i in near) { if (!seen.Contains(feet[i].Name)) seen.Add(feet[i].Name); if (seen.Count >= 4) break; }
            return string.Join(", ", seen);
        }

        static string Fmt(Rect r) => "[" + r.xMin.ToString("0.0") + "," + r.yMin.ToString("0.0") + " " + r.width.ToString("0.0") + "x" + r.height.ToString("0.0") + "]";

        /// A top-down picture of the whole map for the cloud screenshots: roads gray, solids white,
        /// ghost solids that were removed red, shrunk ones orange, gas stations green.
        public Texture2D SolidsMap(Rect area, List<Rect> ghosts, List<Rect> before, float metersPerPixel)
        {
            int w = Mathf.CeilToInt(area.width / metersPerPixel), h = Mathf.CeilToInt(area.height / metersPerPixel);
            var px = new Color32[w * h];
            var bg = new Color32(24, 30, 38, 255);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            void Fill(Rect r, Color32 c, bool outline = false)
            {
                if (!r.Overlaps(area)) return;
                int x0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - area.xMin) / metersPerPixel), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((r.xMax - area.xMin) / metersPerPixel), 0, w - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - area.yMin) / metersPerPixel), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((r.yMax - area.yMin) / metersPerPixel), 0, h - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (!outline || y == y0 || y == y1 || x == x0 || x == x1) px[y * w + x] = c;
            }
            foreach (var r in Roads) if (!r.Sky) Fill(r.Area, new Color32(70, 76, 88, 255));
            foreach (var f in feet) if (f.R.width < 200 && f.R.height < 200 && f.Y0 < 2.5f) Fill(f.R, new Color32(52, 70, 96, 255), true);
            foreach (var g in GasZones) Fill(g, new Color32(60, 200, 110, 255));
            foreach (var s in Car.Solids) if (s.width < 300 && s.height < 300) Fill(s, new Color32(225, 225, 230, 255));
            foreach (var s in before) Fill(s, new Color32(255, 150, 40, 255), true);
            foreach (var s in ghosts) Fill(Rect.MinMaxRect(s.xMin - 1, s.yMin - 1, s.xMax + 1, s.yMax + 1), new Color32(255, 40, 60, 255));
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
