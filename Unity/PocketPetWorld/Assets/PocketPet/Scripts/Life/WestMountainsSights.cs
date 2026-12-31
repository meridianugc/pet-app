using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What people go to the mountains for: the lifts and lodges, Howelsen Hill's ski jumps, the hot springs, Fish Creek Falls, the old
    /// barn, the courthouse, Blue River Plaza, the rink on Maggie Pond and the overlook on Boreas Pass.
    public partial class Town
    {
        void PlanMtKeep(West.Cell c)
        {
            var r = c.R; bool plaza = c.Name == "Blue River Plaza"; Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, plaza ? 420 : 900, West.TownY, t => plaza ? t.MtPlazaSteps(r) : t.MtCourtSteps(r));
        }

        void PlanMountainSights()
        {
            const float T = West.TownY; Rect P(string n) => West.MtPlace(n); Parcel At(string name, Rect r, float up, System.Func<Town, IEnumerator> make, float y = T) => Put(name, r.xMin, r.yMin, r.xMax, r.yMax, up, y, make);
            for (int i = 0; i < West.Lifts.Length; i++) { int n = i; var (_, a, b, _) = West.Lifts[i]; At("Ski lift " + i, Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 6, Mathf.Min(a.y, b.y) - 6, Mathf.Max(a.x, b.x) + 6, Mathf.Max(a.y, b.y) + 6), 620, t => t.LiftSteps(n)); }
            At("Ski jumps", Rect.MinMaxRect(-4700, 5490, -4490, 5640), 1500, t => t.JumpSteps()); At("Howelsen lodge", P("Howelsen Hill"), 420, t => t.LodgeSteps(P("Howelsen Hill"), 1)); At("Gondola Square", P("Gondola Square"), 420, t => t.LodgeSteps(P("Gondola Square"), 0)); At("Peak 8 base", P("Peak 8"), 420, t => t.LodgeSteps(P("Peak 8"), 2)); At("Peak 9 base", P("Peak 9"), 420, t => t.LodgeSteps(P("Peak 9"), 3));
            At("Old barn", P("The old barn"), 700, t => t.OldBarnSteps(P("The old barn"))); At("Maggie Pond", P("Maggie Pond"), 420, t => t.PondSteps(P("Maggie Pond"))); At("Hot springs", P("Strawberry Park Hot Springs"), 420, t => t.MtSpringsSteps(P("Strawberry Park Hot Springs")), T + 36); At("Fish Creek Falls", P("Fish Creek Falls"), 700, t => t.MtFallsSteps(P("Fish Creek Falls")), T + 26); At("Boreas Pass", P("Boreas Pass"), 420, t => t.BoreasSteps(P("Boreas Pass")), T + 65); At("High Lonesome", P("High Lonesome"), 1400, t => t.LonesomeSteps(P("High Lonesome")), T + West.LonesomeUp);
            foreach (var q in West.MtBridges) { var (name, at, half, x, a, b) = q; At(name, x ? Rect.MinMaxRect(a, at - half - 1, b, at + half + 1) : Rect.MinMaxRect(at - half - 1, a, at + half + 1, b), 520, t => t.MtBridgeSteps(at, half, x, a, b)); }
            int s = 0; for (float z = 5120; z < 6890; z += 110) { float a = z, b = Mathf.Min(z + 110, 6900); int n = s++; At("Yampa River", Rect.MinMaxRect(West.YampaX - 24, a, West.YampaX + 24, b), 300, t => t.MtRiverSteps(true, a, b, n)).Lo = -9; } for (float x = -4900; x < -3260; x += 110) { float a = x, b = Mathf.Min(x + 110, -3250); int n = s++; At("Blue River", Rect.MinMaxRect(a, West.BlueZ - 24, b, West.BlueZ + 24), 300, t => t.MtRiverSteps(false, a, b, n)).Lo = -9; }
            foreach (var road in West.MtPass) for (float d = 0; d < road.Len - 1; d += 90) { var r = road; float a = d, b = Mathf.Min(d + 90, road.Len); var m = road.At((a + b) / 2, out _); Put("Mountain road", m.x - 62, m.z - 62, m.x + 62, m.z + 62, 620, 0, t => t.MtBankSteps(r, a, b)).Hi = 1e5f; }
            PlanWildWoods(); PlanCountry();
            foreach (var (road, at, top, under, back) in new[] {
                (West.UsForty.Prev, 60f, "40 NORTH", "STEAMBOAT  ·  BRECKENRIDGE", false), (West.UsForty, 60f, "CHAIN LAW IN EFFECT", "NEXT 20 MILES", false), (West.UsForty, 1240, "STEAMBOAT SPRINGS", "ELEV 6,732 FT", false), (West.UsForty, 1180, "40 SOUTH", "PALMDALE", true),
                (West.RabbitEars, 60, "RABBIT EARS PASS", "BRECKENRIDGE", false), (West.RabbitEars, 720, "SUMMIT", "ELEV 9,426 FT", false), (West.RabbitEars, 1430, "40 NORTH", "STEAMBOAT SPRINGS", true), (West.RabbitEars, 1400, "BRECKENRIDGE", "ELEV 9,600 FT", false),
                (West.HoosierPass, 60, "9 SOUTH", "FORT WORTH  ·  DALLAS", false), (West.HoosierPass, 620, "HOOSIER PASS", "CONTINENTAL DIVIDE", false), (West.HoosierPass, 1200, "9 NORTH", "BRECKENRIDGE", true), (West.HoosierPass, 640, "HOOSIER PASS", "CONTINENTAL DIVIDE", true) })
            { var r = road; float d = at; string a = top, b = under; bool turned = back; var p = r.At(d, out _); Put("Mountain sign", p.x - 14, p.z - 14, p.x + 14, p.z + 14, 460, p.y, t => t.RoadBoardSteps(r, d, a, b, turned)).Hi = 1e5f; }
        }

        // ---------- Lifts ----------

        /// A lift from its foot to its top: both terminals, towers, two cables, and the chairs or cabins going round.
        IEnumerator LiftSteps(int n)
        {
            var (name, a2, b2, cabins) = West.Lifts[n]; float Land(Vector2 p) => West.Ground(p.x, p.y) - West.TownY; var a = V(a2.x, Land(a2), a2.y); var b = V(b2.x, Land(b2), b2.y); var d = V(b.x - a.x, 0, b.z - a.z); float len = d.magnitude; d /= len; var turn = Quaternion.Euler(0, Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, 0); var across = turn * Vector3.forward; const float Hub = 4.4f; float High = cabins ? 13 : 9;
            void Turned(PineBlock p) => p.G.rotation = turn; void Block(Vector3 c, float hx, float hz) { var u = d * hx; var v = across * hz; float x = Mathf.Abs(u.x) + Mathf.Abs(v.x), z = Mathf.Abs(u.z) + Mathf.Abs(v.z); Solids.Add(new Rect(c.x - x, c.z - z, x * 2, z * 2)); }
            // Where the cable is held, along the line.
            var held = new List<(float s, float y)> { (0, a.y + Hub) }; int towers = Mathf.Max(2, Mathf.RoundToInt(len / 72)); foreach (var (at, back) in new[] { (a, -1f), (b, 1f) }) { var by = at + d * back * 3.5f - across * 6.2f; InPine(() => Turned(LiftStation(at + Vector3.up * Hub, at.y, back, Land(new Vector2(by.x, by.z)) - at.y))); foreach (int side in new[] { -1, 1 }) { Block(at + d * back * 2.6f + across * side * 1.2f, 0.3f, 0.33f); Block(at + d * back * 4.1f + across * side * 1.2f, 1.1f, 0.16f); } Block(at + d * back * 3.5f - across * 6.2f, 1.3f, 1.3f); yield return null; }
            for (int i = 1; i <= towers; i++) { float s = i == 1 ? 14 : i == towers ? len - 14 : len * (i - 0.5f) / towers; var p = a + d * s; p.y = Land(new Vector2(p.x, p.z)); float cable = p.y + (i == 1 || i == towers ? 6.6f : High); int num = i; InPine(() => Turned(LiftTower(p, cable, num))); Block(p, 0.7f, 0.7f); held.Add((s, cable)); yield return null; } held.Add((len, b.y + Hub));
            float Y(float s) { for (int i = 1; i < held.Count; i++) if (s <= held[i].s) { float t = (s - held[i - 1].s) / (held[i].s - held[i - 1].s); return Mathf.Lerp(held[i - 1].y, held[i].y, t) - 4 * t * (1 - t) * (held[i].s - held[i - 1].s) * 0.012f; } return held[held.Count - 1].y; }
            LiftLines[n] = s => { s = Mathf.Clamp(s, 0, len); var p = a + d * s - across * LiftR; return West.W(p.x, Y(s) + West.TownY, p.z); };
            var k = new Kit { Chart = true }; var steel = Pt("#4A4F55", 0.5f); foreach (int e in new[] { -1, 1 }) { var last = a + across * e * LiftR; last.y = Y(0); for (float s = 9; s < len + 8.9f; s += 9) { float q = Mathf.Min(s, len); var p = a + d * q + across * e * LiftR; p.y = Y(q); k.Tube(steel, last, p, 0.035f, 5, false); last = p; } }
            Sign(a - d * 6.4f + Vector3.up * (Hub + 3.2f), Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg, name, "#1F3F5F", 6.4f, 0.8f, root); var up = Steps(k, root, "Cable", false); while (up.MoveNext()) yield return null;
            // One is made, the rest are copies of its shapes; they go round for as long as the lift stands.
            var first = new GameObject(cabins ? "Cabin" : "Chair").transform; first.SetParent(root, false); if (cabins) CabinLook(first); else ChairLook(first, n % 2 == 0 ? "#B5382E" : "#2D5FB8"); foreach (var r in first.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; float loop = len * 2 + Mathf.PI * 2 * LiftR, gap = cabins ? 46 : 30; int many = Mathf.FloorToInt(loop / gap); gap = loop / many; var all = new List<Transform> { first }; while (all.Count < many) { all.Add(Instantiate(first.gameObject, root).transform); if (all.Count % 6 == 0) yield return null; }
            float speed = cabins ? 4.6f : 2.6f, half = Mathf.PI * LiftR; var up0 = Quaternion.LookRotation(d); void Put1(Transform c, float s)
            {
                Vector3 p; Quaternion q; if (s < len) { p = a + d * s - across * LiftR; p.y = Y(s); q = up0; }
                else if (s < len + half) { float w = (s - len) / LiftR; p = b + d * Mathf.Sin(w) * LiftR - across * Mathf.Cos(w) * LiftR; p.y = Y(len); q = up0 * Quaternion.Euler(0, -w * Mathf.Rad2Deg, 0); }
                else if (s < len * 2 + half) { float t = len * 2 + half - s; p = a + d * t + across * LiftR; p.y = Y(t); q = up0 * Quaternion.Euler(0, 180, 0); }
                else { float w = (s - len * 2 - half) / LiftR; p = a - d * Mathf.Sin(w) * LiftR + across * Mathf.Cos(w) * LiftR; p.y = Y(0); q = up0 * Quaternion.Euler(0, 180 - w * Mathf.Rad2Deg, 0); }
                c.localPosition = p; c.localRotation = q;
            }
            for (int i = 0; i < all.Count; i++) Put1(all[i], i * gap); parcel.Ticks.Add(t => { float s = t * speed; for (int i = 0; i < all.Count; i++) if (all[i] != null) Put1(all[i], Mathf.Repeat(s + i * gap, loop)); });
        }

        /// Where the uphill cable of each lift runs, s metres from its foot, in the world (once the lift stands).
        public readonly Dictionary<int, System.Func<float, Vector3>> LiftLines = new Dictionary<int, System.Func<float, Vector3>>();
        /// A chair or a cabin of your own to ride in, hanging from its zero, and where on a chair you sit.
        public static Transform LiftSeat(Transform parent, bool cabins, int n) { var c = new GameObject(cabins ? "Your cabin" : "Your chair").transform; c.SetParent(parent, false); if (cabins) CabinLook(c); else ChairLook(c, n % 2 == 0 ? "#B5382E" : "#2D5FB8"); return c; }
        public static readonly Vector3 LiftSitAt = new Vector3(0, -ChairDrop + 0.08f, 0.1f);

        /// A gondola cabin for eight, on its hanger: glass all round between red panels, a rack of skis outside the doors.
        static void CabinLook(Transform c)
        {
            var k = new Kit { Chart = true }; var red = Pt("#B5202A", 0.6f); var dark = Pt("#1F2329", 0.4f); var steel = Pt("#9AA2AA", 0.7f); var glass = Pt("#3A5260", 0.95f); var I = Quaternion.identity; k.Box(dark, V(0, 0, 0), V(0.22f, 0.3f, 0.8f), 0, 0.5f, true, true); k.Tube(steel, V(0, -0.1f, 0), V(0.35f, -0.9f, 0), 0.06f, 8); k.Tube(steel, V(0.35f, -0.9f, 0), V(0, -1.75f, 0), 0.06f, 8);
            Shell(k, red, V(0, -1.86f, 0), V(1.9f, 0.18f, 2.1f), 0.07f, I); Shell(k, glass, V(0, -2.6f, 0), V(1.94f, 1.4f, 2.1f), 0.2f, I); Shell(k, red, V(0, -3.5f, 0), V(1.98f, 0.62f, 2.14f), 0.16f, I); foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) k.Box(red, V(e * 0.93f, -2.6f, f * 0.98f), V(0.12f, 1.4f, 0.12f)); k.Box(dark, V(e * 0.98f, -2.8f, 0), V(0.03f, 1.8f, 0.05f)); for (int i = 0; i < 3; i++) k.Box(Pt(new[] { "#E3B62E", "#2D5FB8", "#E9ECEE" }[i], 0.6f), V(e * 1.05f, -3.0f, 0.42f + i * 0.13f), V(0.05f, 1.7f, 0.08f)); k.Box(steel, V(e * 1.06f, -3.5f, 0.55f), V(0.1f, 0.24f, 0.5f)); }
            k.Box(PineSnow, V(0, -1.74f, 0), V(1.6f, 0.08f, 1.8f), 0, 0.5f, true, true); k.Build(c, "Cabin", true, true);
        }

        // ---------- Howelsen Hill ----------

        static readonly (float z, float top, float lip, float lift, float w)[] Jumps = { (5512f, -4580f, -4630f, 6f, 2.6f), (5548, -4556, -4634, 12, 3.2f), (5590, -4524, -4640, 21, 3.8f) };
        /// A spot on a jump's track, from its hut (0) to its lip (1), in shore metres over the town's height.
        public static Vector3 JumpTrack(int n, float t) { var (z, top, lip, lift, _) = Jumps[n]; float G(float x) => West.Ground(x, z) - West.TownY; var a = V(top, G(top) + lift, z); var b = V(lip, G(lip) + 3.2f, z); var p = Vector3.Lerp(a, b, t); p.y = Mathf.Max(Mathf.Lerp(a.y, b.y, 1 - Mathf.Pow(1 - t, 1.55f)), G(p.x) + 0.8f); return p; }

        /// Three jumps side by side, small to big: a timber trestle carries each track down to its lip over the snow.
        IEnumerator JumpSteps()
        {
            var k = new Kit { Chart = true }; var wood = Surf.Get("timber", "#6E5236", 0.7f); var steel = Pt("#8E969E", 0.6f); float G(float x, float z) => West.Ground(x, z) - West.TownY; int n = 0; foreach (var (z, top, lip, lift, w) in Jumps)
            {
                Vector3 y0 = V(top, G(top, z) + lift, z), y1 = V(lip, G(lip, z) + 3.2f, z); const int N = 18; Vector3 L(float t) { var p = Vector3.Lerp(y0, y1, t); p.y = Mathf.Lerp(y0.y, y1.y, 1 - Mathf.Pow(1 - t, 1.55f)); if (p.y < G(p.x, z) + 0.8f) p.y = G(p.x, z) + 0.8f; return p; }
                for (int i = 0; i < N; i++)
                {
                    Vector3 a = L(i / (float)N), b = L((i + 1) / (float)N); var s = V(0, 0, w / 2); Sheet(k, wood, a - s, a + s, b + s, b - s); var u = Vector3.up * 0.18f; Sheet(k, PineSnow, a - s * 0.86f + u, a + s * 0.86f + u, b + s * 0.86f + u, b - s * 0.86f + u);
                    foreach (int e in new[] { -1, 1 }) { k.Tube(wood, a + s * e, b + s * e, 0.14f, 6); k.Tube(steel, a + s * e + Vector3.up * 0.9f, b + s * e + Vector3.up * 0.9f, 0.035f, 5, false); k.Tube(steel, a + s * e, a + s * e + Vector3.up * 0.9f, 0.03f, 5, false); k.Box(Pt("#5FA8D8", 0.3f), a + s * e * 0.24f + u * 1.1f, V(0.7f, 0.02f, 0.1f)); }
                    if (i % 2 == 0) { float foot = G(a.x, z) - 0.6f; if (a.y - foot > 1.6f) { foreach (int e in new[] { -1, 1 }) { k.Tube(wood, V(a.x, foot, z + e * (w / 2 + (a.y - foot) * 0.11f)), a + s * e, 0.15f, 7); Solids.Add(new Rect(a.x - 0.3f, z + e * (w / 2 + (a.y - foot) * 0.11f) - 0.3f, 0.6f, 0.6f)); } for (float h = foot + 2.6f; h < a.y - 1; h += 3) { float t = (h - foot) / (a.y - foot), wide = w / 2 + (a.y - foot) * 0.11f * (1 - t), wide2 = w / 2 + (a.y - foot) * 0.11f * Mathf.Max(0, 1 - t - 3 / (a.y - foot)); k.Tube(wood, V(a.x, h, z - wide), V(a.x, h, z + wide), 0.07f, 5, false); if (h + 3 < a.y) k.Tube(wood, V(a.x, h, z - wide), V(a.x, h + 3, z + wide2), 0.055f, 5, false); } } }
                }
                // The start hut and the judges' stand.
                k.Block(Surf.Get("siding", "#A8322A"), y0 + V(1.6f, -0.4f, 0), V(3, 2.9f, w + 1)); k.Box(PineSnow, y0 + V(1.6f, 2.6f, 0), V(3.4f, 0.3f, w + 1.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(wood, V(y0.x + 2.6f, G(y0.x + 2.6f, z) - 0.6f, z + e * w / 2), y0 + V(2.6f, -0.3f, e * w / 2), 0.18f, 7); if (++n == 3) Sign(y1 + V(-0.3f, -1.2f, 0), 270, "HOWELSEN HILL  ·  SINCE 1915", "#1F3F5F", 3.6f, 0.6f, root); yield return null;
            }
            { float x = -4668, z = 5570, y = G(x, z); k.Block(PineRubble, V(x, y - 1, z), V(5, 3, 5)); for (int i = 0; i < 4; i++) { float f = y + 2 + i * 2.7f; k.Block(Surf.Get("siding", "#EDE6D4"), V(x, f, z), V(4.4f, 1.2f, 4.4f)); k.Box(LateRoom, V(x, f + 1.75f, z), V(4.2f, 1.1f, 4.2f), 0, 0.5f, true, true); k.Block(Surf.Get("siding", "#EDE6D4"), V(x, f + 2.3f, z), V(4.4f, 0.4f, 4.4f)); } k.Box(PineSnow, V(x, y + 13, z), V(5, 0.4f, 5), 0, 0.5f, true, true); Solids.Add(new Rect(x - 2.5f, z - 2.5f, 5, 5)); }
            var up = Steps(k, root, "Ski jumps"); while (up.MoveNext()) yield return null;
        }

        // ---------- Lodges at the foot of the lifts ----------

        /// A base village: great lodges round a square with fires, wide chairs, racks of skis and bulbs overhead.
        IEnumerator LodgeSteps(Rect r, int which)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var c = V(r.center.x, 0, r.center.y); var fires = new List<Vector3>(); switch (which)
            {
                case 0: InPine(() => BigLodge(V(-4810, 0, 6432), 270, 46, 17, 11, "#6E4A30", "#3C434E", "GONDOLA SQUARE", "#1F3F5F")); yield return null; InPine(() => BigLodge(V(-4810, 0, 6528), 270, 44, 17, 11, "#7A5236", "#2F4F3E", "SHEEP MOUNTAIN GRILL", "#5A3E2B")); yield return null; SnowLot(k, snow, Rect.MinMaxRect(-4844, 6500, -4822, 6560)); SnowLot(k, snow, Rect.MinMaxRect(-4844, 6400, -4822, 6458)); fires.Add(V(-4800, 0, 6470)); fires.Add(V(-4800, 0, 6490)); break;
                case 1: InPine(() => BigLodge(V(-4812, 0, 5612), 270, 40, 17, 11, "#8C5E3C", "#8B2E2A", "HOWELSEN HILL LODGE", "#7A2E22")); SnowLot(k, snow, Rect.MinMaxRect(-4842, 5590, -4822, 5660)); fires.Add(V(-4806, 0, 5520)); fires.Add(V(-4798, 0, 5570)); break;
                case 2: InPine(() => BigLodge(V(-4574, 0, 7752), 0, 46, 17, 11, "#5E4630", "#3C434E", "PEAK 8 LODGE", "#1F3F5F")); yield return null; InPine(() => BigLodge(V(-4470, 0, 7752), 0, 46, 17, 11, "#7A5236", "#4A4E54", "ONE SKI HILL PLACE", "#2F4F3E")); yield return null; SnowLot(k, snow, Rect.MinMaxRect(-4506, 7768, -4440, 7792)); fires.Add(V(-4522, 0, 7728)); fires.Add(V(-4522, 0, 7744)); break;
                default: InPine(() => BigLodge(V(-3776, 0, 7752), 0, 44, 17, 11, "#6E4A30", "#2F4F3E", "BEAVER RUN", "#5A3E2B")); yield return null; InPine(() => BigLodge(V(-3668, 0, 7752), 0, 40, 17, 11, "#8C5E3C", "#3C434E", "PEAK 9 LODGE", "#1F3F5F")); yield return null; SnowLot(k, snow, Rect.MinMaxRect(-3706, 7768, -3646, 7792)); fires.Add(V(-3722, 0, 7726)); fires.Add(V(-3722, 0, 7742)); break;
            }
            var up = PinesUp(); while (up.MoveNext()) yield return null; string[] hue = { "#B3342B", "#2F5D8A", "#D9A441", "#3E6B4F" }; foreach (var f in fires) { FirePit(k, f); Solids.Add(new Rect(f.x - 0.9f, f.z - 0.9f, 1.8f, 1.8f)); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var q = f + Quaternion.Euler(0, a, 0) * V(0, 0, 3.4f); Adirondack(k, q, a + 180, hue[(i + which) % 4], i % 2 == 0); } } yield return null;
            if (fires.Count == 2) { var a = fires[0]; var b = fires[1]; var d = (b - a).normalized; var o = V(-d.z, 0, d.x) * 4.6f; var post = new List<Vector3>(); foreach (var p in new[] { a - d * 5, b + d * 5 }) foreach (int e in new[] { -1, 1 }) { var q = p + o * e; k.Tube(Hewn, q, q + Vector3.up * 4.6f, 0.11f, 8); Solids.Add(new Rect(q.x - 0.15f, q.z - 0.15f, 0.3f, 0.3f)); snow.Heap(q + Vector3.up * 4.58f, 0.15f, 0.12f, 1, 0, 7, 3, 0); post.Add(q + Vector3.up * 4.4f); } foreach (var (i, j) in new[] { (0, 2), (1, 3), (0, 3), (1, 2) }) Bulbs(k, post[i], post[j], 0.9f, i); }
            for (int i = 0; i < 4; i++) { var f = fires[i % 2]; var q = f + (which < 2 ? V(6.4f, 0, -2.6f + i / 2 * 3) : V(-2.6f + i / 2 * 3, 0, 6.4f)); if (West.RoadAt(q.x, q.z, 3) != null || Solids.Exists(s => q.x > s.xMin - 1.6f && q.x < s.xMax + 1.6f && q.z > s.yMin - 1.6f && q.z < s.yMax + 1.6f)) continue; var g = new GameObject("Ski rack").transform; g.SetParent(root, false); g.localPosition = q; g.localRotation = Quaternion.Euler(0, which < 2 ? 90 : 0, 0); var n = new Kit { Chart = true }; SkiRack(n, -1.3f, 1.3f, i + which); n.Build(g, "Skis", true, true); Solids.Add(which < 2 ? new Rect(q.x - 0.7f, q.z - 1.3f, 0.6f, 2.6f) : new Rect(q.x - 1.3f, q.z - 0.7f, 2.6f, 0.6f)); }
            for (float x = r.xMin + 4; x < r.xMax; x += 17) foreach (float z in new[] { r.yMin + 3, r.yMax - 3 }) { var q = new Vector2(x, z); if (West.RoadAt(x, z, 3) != null || Solids.Exists(s => q.x > s.xMin - 2 && q.x < s.xMax + 2 && q.y > s.yMin - 2 && q.y < s.yMax + 2) || Parking.Exists(s => s.Contains(q))) continue; Fir(k, k, V(x, 0, z), 7 + x % 3, 2, (int)Mathf.Abs(x), 9, 0.75f, true); Solids.Add(new Rect(x - 0.35f, z - 0.35f, 0.7f, 0.7f)); }
            if (which == 0) foreach (int e in new[] { -1, 1 }) { var p = V(-4812, 0, 6480 + e * 18); SnowArt(k, p, 90, e + 4); TeamBoard(k, p + V(1.6f, 0, 3.2f), 90, e + 2); yield return null; for (int i = 0; i < 3; i++) SeatAt(p + V(3.7f + i % 2 * 0.6f, 0.03f, -1.6f + i * 1.5f), 262 + i * 8, Rest.Stand); }
            snow.Build(root, PineSnow, "Snow"); yield return null; up = Steps(k, root, "Base village"); while (up.MoveNext()) yield return null;
        }

        // ---------- Steamboat ----------

        /// The courthouse on Lincoln Avenue: pale brick, tall steps, a clock tower over a lawn under snow, firs hung with lights.
        IEnumerator MtCourtSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var snow = new SnowPile(); var fronts = OpenFronts(r); fronts.Pick = SteamPick; var s = LookOf(West.VicLook + 4); k.Ground(PineSnow, r, 0.02f); var foot = new Rect(r.center.x - 9, r.center.y - 17, 18, 34); CityBuilding(k, fronts, foot, West.VicLook + 4, 2, 8, 0, 882, lobby: "County Courthouse", shops: false); ShadeFoot(k, foot); yield return null;
            float y = ShopTall + 2 * s.Cell.y; var t = new Rect(foot.center.x + 1, foot.center.y - 3, 6, 6); k.Block(s.Plain, V(t.center.x, y, t.center.y), V(6, 8, 6)); Belt(k, s.Stone, t, y + 7.6f, y + 8.2f, 0.35f); foreach (var o in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var q = V(t.center.x, y + 5, t.center.y) + o * 3.04f; k.Tube(s.Stone, q, q + o * 0.08f, 1.45f, 28); k.Tube(Pt("#F6F1E2", 0.4f), q, q + o * 0.12f, 1.25f, 28); var hand = Pt("#23262A", 0.4f); var side = Vector3.Cross(o, Vector3.up); k.Tube(hand, q + o * 0.14f, q + o * 0.14f + side * 0.55f + Vector3.up * 0.35f, 0.05f, 5); k.Tube(hand, q + o * 0.14f, q + o * 0.14f + Vector3.up * 1.05f, 0.035f, 5); }
            k.Cyl(Surf.Get("shingle", "#4A4E54", 1.2f), V(t.center.x, y + 8.2f, t.center.y), 4.6f, 5, 4, false, 0.5f, 0.1f); k.Tube(Pt("#C9A45C", 0.6f), V(t.center.x, y + 13, t.center.y), V(t.center.x, y + 16, t.center.y), 0.07f, 6); FarGable(k, s.Plain, PineSnow, t, y + 8.2f, true, 0.3f);
            k.Ground(Sf("slabs", "#A9A296"), Rect.MinMaxRect(foot.xMax, r.center.y - 2, r.xMax, r.center.y + 2), 0.05f); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { var q = V(r.xMax - 5 - i * 9, 0, r.center.y + e * (12 + i * 7)); if (foot.Contains(new Vector2(q.x + 2, q.z))) continue; Fir(k, k, q, 8 + i * 2, 2.4f, i * 7 + e, 10, 0.75f); Solids.Add(new Rect(q.x - 0.4f, q.z - 0.4f, 0.8f, 0.8f)); } for (float x = foot.xMax + 1.5f; x < r.xMax; x += 2) snow.Heap(V(x, 0, r.center.y + e * 2.7f), 1.2f, 0.45f, 0.7f, x * 40); }
            // Winter Carnival: two pieces of carved snow on the lawn, and who came to look.
            foreach (int e in new[] { -1, 1 }) { var p = V(r.xMax - 4.6f, 0, r.center.y + e * 6.2f); SnowArt(k, p, 90, e + 1); TeamBoard(k, p + V(1.9f, 0, e * 2.6f), 90, e + 3); yield return null; for (int i = 0; i < 2; i++) SeatAt(p + V(2.9f, 0.03f, -0.8f + i * 1.5f), 264 + i * 10, Rest.Stand); }
            snow.Build(root, PineSnow, "Snow"); var close = CloseFrontsSteps(fronts, k, lit, "Courthouse"); while (close.MoveNext()) yield return null;
        }

        /// The barn on every postcard of the town: silver boards, a gambrel roof, the mountain behind it.
        IEnumerator OldBarnSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var c = V(r.center.x - 6, 0, r.center.y); var old = Surf.Get("boards", "#8F8578", 1); var dark = Surf.Get("boards", "#5F564B", 1); var tin = Sf("corrugated", "#8C6E5C", 2); const float W = 7, L = 11, H = 4.6f; Vector3 P(float x, float y, float z) => c + V(x, y, z);
            float[] px = { -W, -W * 0.62f, 0, W * 0.62f, W }, py = { H, H + 4.4f, H + 6.6f, H + 4.4f, H }; foreach (int e in new[] { -1, 1 }) { k.Box(old, P(e * W, H / 2, 0), V(0.16f, H, L * 2), 0, 0.5f, true, true); for (int i = 0; i + 1 < 5; i++) { float a = px[i], b = px[i + 1], ya = py[i], yb = py[i + 1], z = e * L; Sheet(k, old, P(a, 0, z), P(a, ya, z), P(b, yb, z), P(b, 0, z)); } k.Box(dark, P(0, 1.9f, e * (L + 0.06f)), V(3.6f, 3.8f, 0.08f)); k.Box(dark, P(0, H + 2.6f, e * (L + 0.06f)), V(1.7f, 2, 0.08f)); foreach (float x in new[] { -4.6f, 4.6f }) k.Box(LateRoom, P(x, 2.2f, e * (L + 0.06f)), V(1, 1.2f, 0.06f)); foreach (int f in new[] { -1, 1 }) k.Tube(old, P(-1.8f * f, 0.1f, e * (L + 0.14f)), P(1.8f * f, 3.7f, e * (L + 0.14f)), 0.07f, 5); }
            for (int i = 0; i + 1 < 5; i++) { float a = px[i] * 1.07f, b = px[i + 1] * 1.07f; if (i == 0) a -= 0.5f; if (i == 3) b += 0.5f; Vector3 p0 = P(a, py[i] - (i == 0 ? 0.4f : 0), -L - 0.8f), p1 = P(a, py[i] - (i == 0 ? 0.4f : 0), L + 0.8f), p2 = P(b, py[i + 1] - (i == 3 ? 0.4f : 0), L + 0.8f), p3 = P(b, py[i + 1] - (i == 3 ? 0.4f : 0), -L - 0.8f); Sheet(k, tin, p0, p1, p2, p3); var u = Vector3.up * 0.3f; if (i == 1 || i == 2) { k.Quad(PineSnow, p0 + u, p1 + u, p2 + u, p3 + u, Vector2.zero, Vector2.up * 6, V(3, 6, 0), Vector2.right * 3); foreach (var (q0, q1) in new[] { (p0, p3), (p1, p2) }) Sheet(k, PineSnow, q0, q0 + u, q1 + u, q1); } }
            Solids.Add(new Rect(c.x - W, c.z - L, W * 2, L * 2)); Map.Add((new Rect(c.x - W, c.z - L, W * 2, L * 2), MapBlock, 3)); yield return null; var rail = Surf.Get("timber", "#7A6450", 0.8f); for (float z = r.yMin + 3; z < r.yMax - 3; z += 3) { bool gate = Mathf.Abs(z - c.z) < 5; if (gate) continue; float x = r.xMax - 5; k.Tube(rail, V(x, -0.2f, z), V(x, 1.25f, z), 0.08f, 7); snow.Heap(V(x, 1.22f, z), 0.12f, 0.1f, 1, 0, 8, 3); if (z + 3 < r.yMax - 3 && Mathf.Abs(z + 3 - c.z) >= 5) foreach (float y in new[] { 0.45f, 0.95f }) k.Tube(rail, V(x, y, z), V(x, y, z + 3), 0.055f, 6); }
            { float end = r.yMin + 3; while (end + 3 < r.yMax - 3) end += 3; float shut = r.yMin + 3, open = r.yMin + 3; for (float z = r.yMin + 3; z < r.yMax - 3; z += 3) { if (z <= c.z - 5) shut = z; if (z < c.z + 5) open = z + 3; } Solids.Add(Rect.MinMaxRect(r.xMax - 5.1f, r.yMin + 2.9f, r.xMax - 4.9f, shut + 0.1f)); Solids.Add(Rect.MinMaxRect(r.xMax - 5.1f, open - 0.1f, r.xMax - 4.9f, end + 0.1f)); } Sleigh(k, V(r.xMax - 16, 0, c.z + 8), 60); for (int i = 0; i < 10; i++) snow.Heap(c + V(i % 2 == 0 ? -W - 1 : W + 1, 0, -10 + i * 2.2f), 1.6f, 0.8f, 0.8f, i * 30); snow.Build(root, PineSnow, "Snow"); var up = Steps(k, root, "Old barn"); while (up.MoveNext()) yield return null;
        }

        /// Strawberry Park: pools of hot water walled with river stone, stepping down through the snow, steam over them, a bath house and a teepee.
        IEnumerator MtSpringsSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var rocks = new SnowPile(); var water = Surf.Water("#4FA8B0", 0.5f); InPine(() => Cabin(V(-5746, 0, 5548), 0, 11, 8, 3.6f, "#6E4A30", "#3C434E", "STRAWBERRY PARK", "#5A3E2B")); var up = PinesUp(); while (up.MoveNext()) yield return null; var pools = new[] { (V(-5776, 0, 5548), 7f), (V(-5782, 0, 5567), 6), (V(-5774, 0, 5584), 5.4f), (V(-5759, 0, 5594), 4.6f) }; int n = 0;
            foreach (var (c, rad) in pools)
            {
                k.Disc(water, c + Vector3.up * 0.34f, rad, 32); int m = Mathf.RoundToInt(rad * 4.4f); for (int i = 0; i < m; i++) { float a = i * Mathf.PI * 2 / m, s = 0.6f + i * 37 % 5 * 0.09f; var q = c + V(Mathf.Cos(a) * (rad + 0.15f), 0, Mathf.Sin(a) * (rad + 0.15f)); Crag(rocks, q, s, s * 0.95f, i + n * 40, 9, 5); if (i % 3 != 0) snow.Heap(q + V(Mathf.Cos(a) * 0.18f, s * 0.78f, Mathf.Sin(a) * 0.18f), s * 0.55f, 0.13f, 1, 0, 9, 4); }
                for (int i = 0; i < 6; i++) { float a = i * 1.05f + n; var q = c + V(Mathf.Cos(a) * (rad + 1.7f), 0, Mathf.Sin(a) * (rad + 1.7f)); k.Tube(PineIron, q, q + V(0, 1.1f, 0), 0.02f, 5); k.Cyl(PineWarm, q + V(0, 1.05f, 0), 0.07f, 0.18f, 6); k.Cyl(PineIron, q + V(0, 1.23f, 0), 0.11f, 0.09f, 6, true, 0.5f, 0.01f); } float half = rad * 0.72f; Solids.Add(new Rect(c.x - half, c.z - half, half * 2, half * 2)); n++; yield return null;
            }
            { var c = V(-5790, 0, 5604); var hide = Sf("weave", "#E4D8BE", 1.5f); k.Cyl(hide, c, 2.7f, 5.6f, 14, false, 0.5f, 0.2f); for (int i = 0; i < 7; i++) { float a = i * 0.9f; k.Tube(Hewn, c + V(Mathf.Cos(a) * 0.35f, 5, Mathf.Sin(a) * 0.35f), c - V(Mathf.Cos(a) * 0.55f, -6.6f, Mathf.Sin(a) * 0.55f), 0.045f, 5); } k.Ring(Pt("#A33B2B", 0.2f), c + Vector3.up * 0.9f, 2.32f, 0.3f, 14); Solids.Add(new Rect(c.x - 2, c.z - 2, 4, 4)); }
            foreach (var (x, z) in new[] { (-5795f, 5540f), (-5796, 5558), (-5794, 5576), (-5762, 5536), (-5736, 5600), (-5742, 5606) }) { Fir(k, k, V(x, -0.2f, z), 9 + (x + z) % 4, 2.4f, (int)(x + z), 9, 0.75f, true); Solids.Add(new Rect(x - 0.4f, z - 0.4f, 0.8f, 0.8f)); } rocks.Build(root, PineRock, "Pool stones"); snow.Build(root, PineSnow, "Snow"); up = Steps(k, root, "Hot springs"); while (up.MoveNext()) yield return null;
            // Steam: soft puffs that rise, swell and thin out.
            var mist = Shapes.Mat(new Color(1, 1, 1, 0.10f), 0); var puff = new Kit(); puff.Dome(mist, Vector3.zero, 1, 0.7f, 10, 4); var one = new GameObject("Steam").transform; one.SetParent(root, false); puff.Build(one, "Puff", false, true); var all = new List<(Transform t, Vector3 at, float off)>(); for (int i = 0; i < 20; i++) { var t = i == 0 ? one : Instantiate(one.gameObject, root).transform; var (c, rad) = pools[i % 4]; all.Add((t, c + Quaternion.Euler(0, i * 137, 0) * V(0, 0.4f, rad * 0.2f * (i % 4)), i * 0.37f)); }
            parcel.Ticks.Add(t => { foreach (var (p, at, off) in all) { if (p == null) return; float u = Mathf.Repeat(t * 0.16f + off, 1); p.localPosition = at + V(Mathf.Sin(t * 0.3f + off * 9) * 0.5f + u, u * 3.6f, u * 0.7f); p.localScale = Vector3.one * (0.5f + 1.9f * Mathf.Sin(u * Mathf.PI)); } });
        }

        /// Fish Creek Falls: water between curtains of ice, a timber viewing deck in front.
        IEnumerator MtFallsSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var rocks = new SnowPile(); var f = new GameObject("Falls").transform; f.SetParent(root, false); f.position = V(-5622, 0, 6494); f.rotation = Quaternion.Euler(0, 90, 0); var keep = FallsWater; InPine(() => FallsLook(f, 25)); FallsWater = keep; yield return null;
            // The cliff goes on either side of the hollow, and firs stand along its top.
            for (int i = 0; i < 12; i++) { int e = i % 2 == 0 ? -1 : 1; float z = 6494 + e * (11 + i * 2.6f), h = 24 - i * 1.3f; var q = V(-5628 - i % 3 * 3, -0.5f, z); Crag(rocks, q, 6.5f - i * 0.2f, h, i + 60, 13, 8); snow.Heap(q + Vector3.up * (h * 0.93f), 3.4f, 0.8f, 1, i * 50); CragSolid(q, 6.5f - i * 0.2f, i + 60, 13, 8); if (i > 3) Fir(k, k, q + V(8 + i % 2 * 2, 0, e * 2), 9 + i % 4, 2.4f, i, 9, 0.75f, true); }
            // Rock closes the hollow behind the water, and boulders lie along the front of the pool.
            for (int i = 0; i < 3; i++) { var q = V(-5638, -0.5f, 6486 + i * 8); Crag(rocks, q, 5.6f, 23 - i % 2 * 2, i + 80, 13, 8); CragSolid(q, 5.6f, i + 80, 13, 8); snow.Heap(q + Vector3.up * 21, 3.2f, 0.8f, 1, i * 50); } foreach (int e in new[] { -1, 1 }) { var q = V(-5633, -0.5f, 6494 + e * 9.6f); Crag(rocks, q, 4.8f, 21, 90 + e, 13, 8); CragSolid(q, 4.8f, 90 + e, 13, 8); } for (int i = 0; i < 9; i++) { float s = 0.9f + i * 5 % 4 * 0.15f; var q = V(-5622.2f, -0.2f, 6485 + i * 2.25f); Crag(rocks, q, s, s, i + 110, 10, 5); snow.Heap(q + Vector3.up * s * 0.75f, s * 0.6f, 0.15f, 1, 0, 9, 4); }
            Solids.Add(new Rect(-5638, 6486, 16, 16)); yield return null; var plank = Surf.Get("planks", "#8A6A4C"); k.Box(plank, V(-5600, 0.06f, 6494), V(8, 0.12f, 12), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { var a = V(-5604 + i * 8, 0.1f, 6494 + e * 6); k.Tube(Hewn, a, a + Vector3.up * 1.2f, 0.09f, 7); } foreach (float y in new[] { 0.55f, 1.1f }) { k.Tube(Hewn, V(-5604, y, 6488), V(-5604, y, 6500), 0.06f, 6); foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, V(-5604, y, 6494 + e * 6), V(-5596, y, 6494 + e * 6), 0.06f, 6); } Solids.Add(new Rect(-5604.1f, 6488, 0.2f, 12)); foreach (int e in new[] { -1, 1 }) Solids.Add(new Rect(-5604, 6494 + e * 6 - 0.1f, 8, 0.2f));
            Sign(V(-5590, 1.7f, 6503), 90, "FISH CREEK FALLS  ·  283 FT", "#5A3E2B", 3.6f, 0.7f, root); foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, V(-5590.1f, -0.2f, 6503 + e * 1.5f), V(-5590.1f, 2, 6503 + e * 1.5f), 0.07f, 7); SnowLot(k, snow, Rect.MinMaxRect(-5572, 6500, -5552, 6534)); rocks.Build(root, PineRock, "Cliff", true); snow.Build(root, PineSnow, "Snow"); var up = Steps(k, root, "Falls deck"); while (up.MoveNext()) yield return null;
        }

        // ---------- Breckenridge ----------

        /// Blue River Plaza: the great lit fir, a stage, fires and benches, the river lodge behind.
        IEnumerator MtPlazaSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); k.Ground(Sf("slabs", "#B4ADA0"), r, 0.03f); float cx = r.center.x; InPine(() => BigLodge(V(cx, 0, r.yMin + 24), 0, 46, 17, 11, "#6E4A30", "#3C434E", "RIVERWALK LODGE", "#1F3F5F")); var up = PinesUp(); while (up.MoveNext()) yield return null; var c = V(cx, 0, r.yMax - 21); Fir(k, k, c, 15, 4.4f, 5, 17, 0.8f); Solids.Add(new Rect(c.x - 1.6f, c.z - 1.6f, 3.2f, 3.2f)); yield return null;
            string[] glow = { "#FFD27A", "#FF5A4A", "#5AC46A", "#5AA8FF" }; for (int i = 0; i < 150; i++) { float t = i / 150f, a = i * 2.4f; k.Dome(Shapes.Glow(Shapes.Hex(glow[i % 4])), c + V(Mathf.Cos(a) * 4.1f * (1 - t), 1.6f + t * 13, Mathf.Sin(a) * 4.1f * (1 - t)), 0.075f, 0.09f, 6, 2); } k.Dome(Shapes.Glow(Shapes.Hex("#FFE9A8")), c + Vector3.up * 14.9f, 0.34f, 0.5f, 6, 3); k.Ring(PineRubble, c, 3, 0.55f, 24); snow.Heap(c, 3, 0.7f, 1, 0, 20, 5); yield return null;
            foreach (int e in new[] { -1, 1 }) { var f = c + V(e * 15, 0, 2); FirePit(k, f); Solids.Add(new Rect(f.x - 0.9f, f.z - 0.9f, 1.8f, 1.8f)); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var q = f + Quaternion.Euler(0, a, 0) * V(0, 0, 3.6f); Adirondack(k, q, a + 180, i % 2 == 0 ? "#2F5D8A" : "#B3342B", i % 2 == 1); } CocoaHut(k, snow, c + V(e * 25, 0, -3)); Solids.Add(new Rect(c.x + e * 25 - 1.8f, c.z - 5, 3.6f, 3.6f)); Sleigh(k, c + V(e * 24, 0, 8), e * 40); }
            var post = new List<Vector3>(); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; var q = c + V(Mathf.Cos(a) * 20, 0, Mathf.Sin(a) * 11); InPine(() => PineLamp(k, q, (c - q).normalized, i)); Bulbs(k, q + Vector3.up * 4.9f, c + Vector3.up * 13, 1.6f, i); } snow.Build(root, PineSnow, "Snow"); up = Steps(k, root, "Plaza"); while (up.MoveNext()) yield return null;
        }

        /// Maggie Pond, frozen: swept ice with skate marks, a rim of snow, lamps and bulbs all round.
        IEnumerator PondSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var c = V(r.center.x, 0, r.center.y); const float A = 42, B = 28; const int N = 48; Vector3 P(float a, float s) => c + V(Mathf.Cos(a) * A * s, 0.05f, Mathf.Sin(a) * B * s); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = a + Mathf.PI * 2 / N; k.Tri(MtIce, c + Vector3.up * 0.05f, P(b, 1), P(a, 1), Vector2.zero, Vector2.up, Vector2.right); if (i % 12 != 6 && i % 12 != 7) snow.Heap(P(a, 1.05f), 2.6f, 0.45f + i % 3 * 0.14f, 0.7f, -a * Mathf.Rad2Deg); }
            for (int i = 0; i < 90; i++) { float a = i * 2.4f, s = 0.12f + i % 11 * 0.078f; k.Box(Pt("#F6FAFC", 0.5f), P(a, s) + Vector3.up * 0.006f, V(1.6f + i % 4 * 0.6f, 0.002f, 0.025f), i * 47); } yield return null; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.2f; var q = P(a, 1.17f); if (!r.Contains(new Vector2(q.x, q.z))) continue; InPine(() => PineLamp(k, q, (c - q).normalized, i % 6)); } var f = c + V(-48, 0, 30); FirePit(k, f); Solids.Add(new Rect(f.x - 0.9f, f.z - 0.9f, 1.8f, 1.8f)); InPine(() => Cabin(V(c.x + 40, 0, r.yMax - 12), 0, 11, 7, 3.4f, "#A63A2C", "#4A4E54", "SKATE HOUSE", "#1F3F5F")); var up = PinesUp(); while (up.MoveNext()) yield return null;
            snow.Build(root, PineSnow, "Snow"); up = Steps(k, root, "Pond"); while (up.MoveNext()) yield return null;
        }

        /// Up on Boreas Pass: the section house by the old railroad, a snowplow engine's rotary, a stone wall, and the whole valley below.
        IEnumerator BoreasSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); InPine(() => Cabin(V(-3478, 0, 8860), 180, 13, 8, 3.7f, "#7A5236", "#5A3A2A", "BOREAS SECTION HOUSE", "#7A2E22")); var up = PinesUp(); while (up.MoveNext()) yield return null;
            // The ground falls away towards the edge: the wall and the sign stand on it.
            float Low(float x, float z) => West.Ground(x, z) - parcel.At.y; float sy = Low(-3440, r.yMin + 4.4f);
            foreach (var (x0, x1) in new[] { (r.xMin + 2, -3468f), (-3441f, r.xMax - 2) }) { int n = Mathf.CeilToInt((x1 - x0) / 2); float w = (x1 - x0) / n; for (int i = 0; i < n; i++) { float x = x0 + (i + 0.5f) * w, y = Low(x, r.yMin + 3); k.Box(PineRubble, V(x, y + 0.25f, r.yMin + 3), V(w + 0.02f, 1.5f, 0.6f), 0, 0.5f, true, true); snow.Heap(V(x, y + 0.98f, r.yMin + 3), 1.05f, 0.24f, 0.5f, 0, 10, 4); } Solids.Add(Rect.MinMaxRect(x0, r.yMin + 2.7f, x1, r.yMin + 3.3f)); }
            // Fifty metres of narrow gauge with a rotary plow standing on it.
            var iron = Pt("#5A4A40", 0.5f); float z0 = r.yMax - 8; for (float x = r.xMin + 3; x < r.xMax - 3; x += 0.7f) k.Box(Hewn, V(x, 0.05f, z0), V(0.22f, 0.14f, 1.9f)); foreach (int e in new[] { -1, 1 }) k.Box(iron, V(r.center.x, 0.18f, z0 + e * 0.46f), V(r.width - 6, 0.13f, 0.07f), 0, 0.5f, true, true); { var o = V(-3440, 0.2f, z0); var black = Pt("#23262A", 0.4f); k.Box(black, o + V(0, 0.8f, 0), V(7, 0.4f, 2)); k.Block(Surf.Get("boards", "#5A2A22"), o + V(-1, 1, 0), V(5, 2.4f, 2.2f)); k.Box(PineSnow, o + V(-1, 3.5f, 0), V(5.4f, 0.24f, 2.5f), 0, 0.5f, true, true); k.Tube(black, o + V(2.4f, 1.7f, 0), o + V(3.7f, 1.7f, 0), 1.35f, 24, true, 1.6f); for (int i = 0; i < 10; i++) { var q = Quaternion.Euler(i * 36, 0, 0); k.Box(iron, o + V(3.76f, 1.7f, 0) + q * V(0, 0.8f, 0), V(0.1f, 1.3f, 0.34f), q * Quaternion.Euler(0, 24, 0), Vector2.one, true, true); } foreach (float x in new[] { -2.4f, 0.6f }) foreach (int e in new[] { -1, 1 }) k.Tube(iron, o + V(x, 0.42f, e * 0.42f), o + V(x, 0.42f, e * 0.55f), 0.42f, 18); Solids.Add(new Rect(o.x - 3.6f, o.z - 1.4f, 7.6f, 2.8f)); }
            Sign(V(-3440, sy + 1.6f, r.yMin + 4.4f), 0, "BOREAS PASS  ·  11,481 FT", "#5A3E2B", 3.8f, 0.7f, root); foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, V(-3440 + e * 1.6f, sy - 0.2f, r.yMin + 4.3f), V(-3440 + e * 1.6f, sy + 1.9f, r.yMin + 4.3f), 0.07f, 7); SnowLot(k, snow, Rect.MinMaxRect(-3444, 8812, -3422, 8846)); snow.Build(root, PineSnow, "Snow"); up = Steps(k, root, "Overlook"); while (up.MoveNext()) yield return null;
        }
    }
}
