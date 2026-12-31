using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What fills a city block out west between its shops: the open lot in each row (taco trucks, a half court, a garden, a flower stand, a
    /// flea market, a little square, a Korean tent bar, a smokehouse on wheels), paintings on the bare walls beside it, neon blades over
    /// the sidewalk and big boards on the low roofs.
    public partial class Town
    {
        IEnumerator BlockLifeSteps(Kit kit, CityFronts fronts, West.Cell c, West.Plot plot)
        {
            var r = c.R; bool texas = r.yMin > West.TxFrom, desert = !texas && r.xMax < West.DzFrom, korea = !texas && !desert && r.yMin > 2570 && r.yMax < 2930 && r.xMin > -660 && r.xMax < 60, holly = !texas && !desert && r.xMax < -900 && r.yMin > 1500; int n = 0;
            if (c.Kind != West.Lot.Tall && c.Kind != West.Lot.Under) foreach (var (q, green) in plot.Open)
            {
                if (green || q.width > 36 || q.width < 11 || q.height < 12 || West.AtGas(q.center.x, q.center.y, 9)) continue; bool low = q.center.x < r.center.x; LotLife(kit, fronts, q, low, texas ? 1 : desert ? 2 : korea ? 3 : 0, c.N + n++ * 3); if (Pace.Long) yield return null;
            }
            // A painting on up to two bare walls.
            int art = 0; foreach (var s in plot.Shells)
            {
                if (art > 1) break; for (int side = 0; side < 4; side++)
                {
                    int bit = 1 << side; float wide = side < 2 ? s.Foot.width : s.Foot.height, deep = side < 2 ? 0 : 0; if (((s.Streets | s.Joined) & bit) != 0 || wide < 9.5f || wide > 40 || (s.Seed + side) % 3 == 0) continue;
                    // Somebody has to be able to see it: open ground in front, not another wall.
                    var e = new Side(s.Foot, side); var look = e.P(wide / 2, 0, 5 + deep); bool shut = false; foreach (var o in plot.Shells) if (look.x > o.Foot.xMin && look.x < o.Foot.xMax && look.z > o.Foot.yMin && look.z < o.Foot.yMax) shut = true; if (shut || West.AtGas(look.x, look.z, 1)) continue;
                    float cut = Mathf.Max(0.6f, (wide - 13) / 2); var on = side < 2 ? Rect.MinMaxRect(s.Foot.xMin + cut, s.Foot.yMin - 0.04f, s.Foot.xMax - cut, s.Foot.yMax + 0.04f) : Rect.MinMaxRect(s.Foot.xMin - 0.04f, s.Foot.yMin + cut, s.Foot.xMax + 0.04f, s.Foot.yMax - cut);
                    WallArt(kit, new Side(on, side), 4.25f, texas ? 3 + (c.N + art) % 4 : (c.N + art * 2) % 6); art++; yield return null; break;
                }
            }
            // Neon over the sidewalk, and one board on a roof.
            if (!desert && (c.Busy || holly || korea) && c.Kind != West.Lot.Tall)
            {
                int j = 0; foreach (var s in plot.Shells)
                {
                    j++; if (s.Floors < 2 || (s.Streets & 12) == 0 || (j + c.N) % (korea ? 2 : 3) != 0) continue; var e = new Side(s.Foot, (s.Streets & 4) != 0 ? 2 : 3); float x = Mathf.Min(e.Wide - 0.8f, 0.9f + s.Seed % 2 * (e.Wide - 1.8f)); NeonBlade(kit, e, x, s.Seed + c.N, korea); if (Pace.Long) yield return null;
                }
                if (c.N % (holly ? 2 : 3) == 0) foreach (var s in plot.Shells)
                {
                    if (s.Floors > 3 || (s.Streets & 12) == 0 || LookOf(s.Look).Top != Crown.Cornice || s.Foot.width < 13) continue; var l = LookOf(s.Look); RoofBoard(kit, V(s.Foot.center.x, ShopTall + s.Floors * l.Cell.y, s.Foot.center.y), c.N, texas); yield return null; break;
                }
            }
        }

        // ---------- The open lot in a row ----------

        /// kind: 0 Los Angeles, 1 Texas, 2 the desert, 3 Koreatown. The near side of the lot stays clear, so you can walk and drive through to the back.
        void LotLife(Kit k, CityFronts fronts, Rect q, bool low, int land, int seed)
        {
            // Local x runs along the street, -z looks at it.
            float yaw = low ? 90 : 270, half = q.height / 2, dz = q.width / 2 - 0.5f; var pen = PenAt(k, V(q.center.x, 0.03f, q.center.y), yaw); float x0 = -half + 4.6f, x1 = half - 0.7f, cx = (x0 + x1) / 2, w = x1 - x0; if (w < 6.5f) return;
            Vector3 P(float x, float y, float z) => pen.P(x, y, z); void Hard(float x, float z, float sx, float sz) { var a = P(x, 0, z); Solids.Add(new Rect(a.x - sz / 2, a.z - sx / 2, sz, sx)); } void Someone(float x, float z, float face, Rest how = Rest.Stand, float y = 0) => SeatAt(P(x, y, z), yaw + face, how); void Near(System.Action<Pen> make) => fronts.Details.Add(d => make(PenAt(d, pen.At, yaw)));
            var post = Sf("timber", "#6E5138"); var iron = Pt("#2A2C30", 0.5f); var white = Pt("#F7F5EF", 0.4f); string[] hue = { "#C8452F", "#2F7F86", "#E8B84A", "#4C6B9A", "#E07FA0", "#4C8B3B" };
            int pick = land == 1 ? new[] { 0, 4, 6, 5, 6, 3 }[seed % 6] : land == 2 ? new[] { 0, 4, 5, 1 }[seed % 4] : land == 3 ? new[] { 7, 3, 7, 0, 7, 4 }[seed % 6] : new[] { 0, 1, 2, 3, 4, 5 }[seed % 6];
            void Four(float inset, float h, out Vector3[] top) { top = new Vector3[4]; int i = 0; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { float x = cx + a * (w / 2 - inset), z = b * (dz - inset); k.Cyl(post, P(x, 0, z), 0.08f, h, 8); Hard(x, z, 0.24f, 0.24f); top[i++] = P(x, h - 0.1f, z); } }
            void Bulbs(Vector3[] t) => fronts.Details.Add(d => { BulbString(d, t[0], t[3], 0.55f); BulbString(d, t[1], t[2], 0.55f); BulbString(d, t[0], t[2], 0.45f); BulbString(d, t[1], t[3], 0.45f); });
            void Table(float x, float z, int s) { PicnicTable(k, P(x, 0, z), yaw, s); Hard(x, z, 1.9f, 1.7f); Someone(x + 0.4f, z + 0.76f, 180, Rest.Chair, 0.45f); if (s % 2 == 0) Someone(x - 0.35f, z - 0.76f, 0, Rest.Chair, 0.45f); int g = s; Near(p => { for (int i = 0; i < 3; i++) { float a = x - 0.5f + i * 0.5f; p.Box(Pt("#C8452F", 0.4f), a, 0.79f, (i % 2 - 0.5f) * 0.3f, 0.3f, 0.03f, 0.2f, true); p.Box(Pt("#E8C36A", 0.2f), a, 0.82f, (i % 2 - 0.5f) * 0.3f, 0.2f, 0.05f, 0.1f); p.Cyl(Pt(hue[(g + i) % 6], 0.5f), a + 0.22f, 0.78f, 0.12f, 0.035f, 0.13f, 8); } }); }
            switch (pick)
            {
                case 0:
                {
                    // Lunch from a truck, under strings of bulbs.
                    var back = Quaternion.Euler(0, yaw, 0); FoodTruck(PenAt(k, P(cx, -0.02f, dz - 2.7f), yaw), hue[seed % 6], hue[(seed + 2) % 6]); Hard(cx, dz - 1.6f, 6.4f, 2.3f); Four(0.25f, 3.6f, out var top); Bulbs(top); Table(cx - w * 0.24f, -1.2f, seed); if (w > 8) Table(cx + w * 0.24f, -2.6f, seed + 1);
                    Someone(cx - 0.5f, dz - 3.6f, 0); Someone(cx - 1.4f, dz - 4.6f, 20); if (seed % 2 == 0) Someone(cx + 1, dz - 4.3f, 200);
                    Near(p => { float x = cx + 2.3f, z = dz - 3.4f; p.Box(post, x, 0.6f, z, 0.7f, 1.15f, 0.06f, true); p.Box(Pt("#22302A", 0.2f), x, 0.64f, z - 0.035f, 0.58f, 0.95f, 0.02f, true); for (int i = 0; i < 5; i++) p.Box(Pt(i == 0 ? "#E8C36A" : "#EDEBE4", 0.2f), x - 0.04f, 1 - i * 0.17f, z - 0.05f, i == 0 ? 0.4f : 0.3f + i % 2 * 0.12f, 0.04f, 0.01f, true); Bin(p.K, p.P(cx - w / 2 + 0.7f, 0, 1.4f)); });
                    break;
                }
                case 1:
                {
                    // Half a basketball court.
                    var paint = Pt(new[] { "#3E7F9A", "#B65A3C", "#4E7F5A" }[seed % 3], 0.2f); var line = Pt("#F4EFE2", 0.3f); void G(Material m, float a0, float b0, float a1, float b1, float y) { var a = P(a0, y, b0); var b = P(a1, y, b1); k.Ground(m, Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)), a.y); }
                    G(paint, x0, -dz, x1, dz, 0.012f); G(Pt("#D9A24A", 0.2f), cx - 1.8f, dz - 5.4f, cx + 1.8f, dz - 0.6f, 0.02f); foreach (int e in new[] { -1, 1 }) { G(line, cx + e * 1.8f - 0.04f, dz - 5.4f, cx + e * 1.8f + 0.04f, dz - 0.6f, 0.027f); G(line, cx + e * (w / 2 - 0.2f) - 0.04f, -dz + 0.2f, cx + e * (w / 2 - 0.2f) + 0.04f, dz - 0.6f, 0.027f); } G(line, cx - w / 2 + 0.2f, dz - 0.64f, cx + w / 2 - 0.2f, dz - 0.56f, 0.027f); G(line, cx - 1.8f, dz - 5.44f, cx + 1.8f, dz - 5.36f, 0.027f); G(line, cx - w / 2 + 0.2f, -dz + 0.2f, cx + w / 2 - 0.2f, -dz + 0.28f, 0.027f);
                    for (int i = 0; i < 20; i++) { float a = Mathf.PI * (1 + i / 20f), b = Mathf.PI * (1 + (i + 1) / 20f), z = dz - 5.4f; Vector3 A(float t, float rr) => P(cx + Mathf.Cos(t) * rr, 0.027f, z + Mathf.Sin(t) * rr); Sheet(k, line, A(a, 1.76f), A(b, 1.76f), A(b, 1.84f), A(a, 1.84f)); }
                    k.Tube(iron, P(cx, 0, dz - 0.25f), P(cx, 3.1f, dz - 0.25f), 0.09f, 10); k.Tube(iron, P(cx, 3, dz - 0.25f), P(cx, 3.35f, dz - 1.2f), 0.06f, 8); Hard(cx, dz - 0.25f, 0.24f, 0.24f); pen.Box(white, cx, 3.5f, dz - 1.25f, 1.8f, 1.1f, 0.06f, true); pen.Box(Pt("#C8452F", 0.4f), cx, 3.35f, dz - 1.29f, 0.6f, 0.45f, 0.02f, true); pen.Box(white, cx, 3.35f, dz - 1.302f, 0.5f, 0.35f, 0.02f, true);
                    Near(p => { var rim = Pt("#E8642E", 0.5f); var net = Pt("#F1EFE8", 0.2f); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 R(float t, float rr, float y) => V(cx + Mathf.Cos(t) * rr, y, dz - 1.55f + Mathf.Sin(t) * rr); p.Tube(rim, R(a, 0.23f, 3.05f), R(b, 0.23f, 3.05f), 0.012f, 5); p.Tube(net, R(a, 0.23f, 3.04f), R(b, 0.13f, 2.62f), 0.005f, 3); p.Tube(net, R(b, 0.23f, 3.04f), R(a, 0.13f, 2.62f), 0.005f, 3); } p.Ball(Pt("#D9702F", 0.3f), cx + 1.2f, 0.12f, -1.2f, 0.12f, 12); p.K.Dome(Pt("#D9702F", 0.3f), p.P(cx + 1.2f, 0.13f, -1.2f), 0.12f, -0.12f, 12, 3); });
                    Someone(cx + 1.6f, -1.7f, 330); Someone(cx - 1.4f, dz - 4, 140); Someone(cx - 2.4f, 0.2f, 80); Bench(PenAt(k, P(cx, 0, -dz + 0.9f), yaw), 0, 0, 0); Hard(cx, -dz + 0.9f, 1.7f, 0.6f); break;
                }
                case 2:
                {
                    // Neighbors' vegetable beds, an arch of beans over the way in.
                    int cols = w > 9 ? 3 : 2; for (int i = 0; i < cols; i++) for (int j = 0; j < 2; j++)
                    {
                        float x = cx + (i - (cols - 1) / 2f) * 3, z = -dz * 0.3f + j * 4.6f; var plank = Sf("timber", "#A8845C"); foreach (int e in new[] { -1, 1 }) { pen.Box(plank, x + e * 0.75f, 0.22f, z, 0.06f, 0.44f, 3.2f, true); pen.Box(plank, x, 0.22f, z + e * 1.6f, 1.5f, 0.44f, 0.06f, true); } pen.Box(Sf("soil", "#4A3828"), x, 0.18f, z, 1.45f, 0.36f, 3.15f); Hard(x, z, 1.6f, 3.3f); int s = seed + i * 3 + j;
                        Near(p => { for (int m = 0; m < 8; m++) { float px = x - 0.36f + m % 2 * 0.72f, pz = z - 1.2f + m / 2 * 0.8f; switch (s % 5) { case 0: Shrub(p, px, pz, 0.24f, "4E7A3C", "#C8452F", s + m); break; case 1: p.Ball(Pt("#8DB85A", 0.2f), px, 0.36f, pz, 0.24f, 8); p.Ball(Pt("#B4D07A", 0.2f), px, 0.42f, pz, 0.15f, 7); break; case 2: p.Cyl(Pt("#5E8A3A", 0.2f), px, 0.36f, pz, 0.02f, 1.5f, 5); p.K.Disc(Pt("#E8B42C", 0.2f), p.P(px, 1.88f, pz), 0.2f, 10); p.K.Disc(Pt("#5A3A22", 0.2f), p.P(px, 1.885f, pz), 0.09f, 8); p.Ball(Pt("#6E9A3C", 0.2f), px, 0.9f, pz, 0.13f, 6); break; case 3: p.Tube(post, V(px, 0.3f, pz), V(px, 1.4f, pz), 0.015f, 4); Shrub(p, px, pz, 0.3f, "4E7A3C", "#E8452F", s * 5 + m); break; default: Shrub(p, px, pz, 0.2f, "4E7A3C", "#8A5AA8", s + m * 3); break; } } });
                    }
                    foreach (int e in new[] { -1, 1 }) { k.Cyl(post, P(cx + e * 0.9f, 0, -dz + 0.5f), 0.05f, 2.2f, 7); Hard(cx + e * 0.9f, -dz + 0.5f, 0.24f, 0.24f); } for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 9, b = Mathf.PI * (i + 1) / 9; k.Tube(post, P(cx + Mathf.Cos(a) * 0.9f, 2.2f + Mathf.Sin(a) * 0.55f, -dz + 0.5f), P(cx + Mathf.Cos(b) * 0.9f, 2.2f + Mathf.Sin(b) * 0.55f, -dz + 0.5f), 0.04f, 6); }
                    Near(p => { for (int i = 0; i < 16; i++) { float a = Mathf.PI * i / 15; Shrub(p, cx + Mathf.Cos(a) * 0.95f, -dz + 0.5f, 0.17f, "4E7A3C", "#F0B4C8", i, 1.9f + Mathf.Sin(a) * 0.55f); } p.Cyl(Pt("#8E9AA0", 0.7f), cx + 0.2f, 0, dz - 0.6f, 0.17f, 0.32f, 12, 0.2f); p.Tube(iron, V(cx + 0.7f, 0, dz - 0.4f), V(cx + 0.9f, 1.3f, dz - 0.15f), 0.015f, 5); });
                    if (cols < 3 || w > 10) Someone(cx - 1.5f, 1.2f, 90); Someone(cx + 1.5f, dz - 0.7f, 200); break;
                }
                case 3:
                {
                    // Flowers and fruit under a striped awning.
                    float zb = dz - 1.2f, bw = Mathf.Min(w, 8); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { zb + 1, zb - 2.2f }) { k.Cyl(post, P(cx + a * bw / 2, 0, z), 0.06f, z > zb ? 3 : 2.4f, 7); Hard(cx + a * bw / 2, z, 0.24f, 0.24f); } int bands = 10; for (int i = 0; i < bands; i++) { float a = cx - bw / 2 - 0.2f + (bw + 0.4f) * i / bands, b = cx - bw / 2 - 0.2f + (bw + 0.4f) * (i + 1) / bands; var m = i % 2 == 0 ? Pt(hue[seed % 6], 0.2f) : white; Vector3 a0 = P(a, 2.4f, zb - 2.6f), b0 = P(b, 2.4f, zb - 2.6f), a1 = P(a, 3.05f, zb + 1.1f), b1 = P(b, 3.05f, zb + 1.1f); Sheet(k, m, a0, b0, b1, a1); Sheet(k, m, a0, b0, P(b, 2.12f, zb - 2.62f), P(a, 2.12f, zb - 2.62f)); }
                    for (int t = 0; t < 3; t++) pen.Box(Sf("timber", "#B08A5E"), cx, 0.3f + t * 0.3f, zb - 1.1f + t * 0.55f, bw - 1, 0.06f, 0.55f, true); pen.Box(post, cx, 0.35f, zb + 0.1f, bw - 1.1f, 0.7f, 0.1f, true); Hard(cx, zb - 0.55f, bw - 1, 1.9f);
                    int count = Mathf.FloorToInt((bw - 1.2f) / 0.52f); for (int part = 0; part < 2; part++) { int g = part; Near(p => { string[] bloom = { "#E8452F", "#F0B03C", "#D85A9A", "#F4EFE2", "#8A5AA8", "#F07A3C" }; for (int t = 0; t < 3; t++) for (int i = g; i < count; i += 2) { float x = cx - bw / 2 + 0.85f + i * 0.52f, z = zb - 1.1f + t * 0.55f, y = 0.33f + t * 0.3f; bool fruit = t == 0; if (fruit) { p.Box(Sf("timber", "#C9A878"), x, y + 0.09f, z, 0.46f, 0.18f, 0.42f); for (int m = 0; m < 9; m++) p.Ball(Pt(new[] { "#E8862E", "#C8302A", "#7FA83C", "#F0C83C" }[(i + seed) % 4], 0.4f), x - 0.14f + m % 3 * 0.14f, y + 0.16f, z - 0.13f + m / 3 * 0.13f, 0.075f, 6); } else { p.Cyl(Pt("#8E9AA0", 0.7f), x, y, z, 0.13f, 0.26f, 9, 0.17f); p.Ball(Pt("#5E8A3A", 0.2f), x, y + 0.26f, z, 0.2f, 7); for (int m = 0; m < 9; m++) { float a = m * 2.4f, rr = 0.05f + m * 0.018f; p.Ball(Pt(bloom[(i * 2 + t + seed) % 6], 0.2f), x + Mathf.Cos(a) * rr, y + 0.42f - rr * 0.4f, z + Mathf.Sin(a) * rr, 0.055f, 5); } } } }); }
                    Someone(cx + 0.8f, zb - 2.1f, 0); if (seed % 2 == 0) Someone(cx - 1.4f, zb - 2.4f, 25); Someone(cx + bw / 2 + 0.1f - 0.7f, zb + 0.55f, 180); Bench(PenAt(k, P(cx, 0, -dz * 0.4f), yaw), 0, 0, 0); Hard(cx, -dz * 0.4f, 1.7f, 0.6f); break;
                }
                case 4:
                {
                    // A flea market: racks of shirts, records, lamps and chairs on a rug.
                    for (int i = 0; i < 2; i++) { float x = cx + (i - 0.5f) * Mathf.Min(5, w * 0.48f); var at = P(x, 0, dz - 2); Booth(k, at, yaw + 180, hue[(seed + i * 2) % 6], seed + i); Hard(x, dz - 2.7f, 2.3f, 0.8f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Hard(x + a * 1.4f, dz - 2 + b * 1.4f, 0.2f, 0.2f); Someone(x, dz - 1.6f, 180); }
                    for (int i = 0; i < 2; i++) { float x = cx + (i - 0.5f) * Mathf.Min(5, w * 0.48f), z = -dz * 0.35f; int s = seed + i * 4; foreach (int e in new[] { -1, 1 }) { k.Tube(iron, P(x + e * 0.85f, 0, z - 0.25f), P(x + e * 0.85f, 1.55f, z), 0.018f, 5); k.Tube(iron, P(x + e * 0.85f, 0, z + 0.25f), P(x + e * 0.85f, 1.55f, z), 0.018f, 5); } k.Tube(iron, P(x - 0.9f, 1.55f, z), P(x + 0.9f, 1.55f, z), 0.018f, 6); Hard(x, z, 1.9f, 0.5f); Near(p => { for (int m = 0; m < 14; m++) { float a = x - 0.8f + m * 0.123f; var cloth = Pt(hue[(m * 5 + s) % 6], 0.15f); p.Box(cloth, a, 1.12f, z, 0.05f, 0.72f, 0.44f, true); p.Tube(iron, V(a, 1.55f, z), V(a, 1.48f, z), 0.006f, 3); } }); }
                    Near(p => { float x = cx, z = 0.9f; p.Box(Pt("#8E3B2E", 0.1f), x, 0.015f, z, 3, 0.02f, 1.8f); p.Box(Pt("#E8C99A", 0.1f), x, 0.02f, z, 2.7f, 0.02f, 1.5f); p.Box(Pt("#2F5A6A", 0.1f), x, 0.025f, z, 2.2f, 0.02f, 1.05f); p.Cyl(Pt("#C9A45C", 0.7f), x - 1, 0, z, 0.12f, 0.03f, 10); p.Cyl(Pt("#C9A45C", 0.7f), x - 1, 0, z, 0.015f, 1.4f, 6); p.Cyl(Pt("#F0E2C0", 0.2f), x - 1, 1.3f, z, 0.24f, 0.3f, 12, 0.14f); for (int m = 0; m < 2; m++) p.Box(post, x + 0.4f + m * 0.5f, 0.17f, z, 0.42f, 0.32f, 0.4f, true); for (int m = 0; m < 18; m++) p.Box(Pt(hue[m * 7 % 6], 0.3f), x + 0.24f + m % 9 * 0.04f + m / 9 * 0.5f, 0.3f, z, 0.012f, 0.32f, 0.32f, true); });
                    Hard(cx + 0.65f, 0.9f, 1.0f, 0.5f); Someone(cx + 0.6f, -0.1f, 0); Someone(cx - w * 0.24f, -dz * 0.35f - 0.8f, 0); break;
                }
                case 5:
                {
                    // A tree in a ring to sit on, chess tables, planters along the back.
                    var stone = Sf("concrete", "#D9CFBE"); var c = P(cx, 0, 0.6f); k.Disc(Sf("cobble", "#B9AC98"), c + V(0, 0.008f, 0), Mathf.Min(w / 2, 5), 28); k.Ring(stone, c, 1.7f, 0.46f, 24); k.Ring(stone, c, 1.3f, 0.46f, 24, 0, 360, true); k.Disc(Sf("soil", "#4A3828"), c + V(0, 0.4f, 0), 1.35f, 20); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = a + Mathf.PI / 12; Vector3 R(float t, float rr) => c + V(Mathf.Cos(t) * rr, 0.462f, Mathf.Sin(t) * rr); k.Quad(Sf("timber", "#A8794C"), R(a, 1.28f), R(b, 1.28f), R(b, 1.74f), R(a, 1.74f), Vector2.zero, V(0.13f, 0, 0), new Vector2(0.13f, 0.2f), new Vector2(0, 0.2f)); } StreetTree(c + V(0, 0.36f, 0), seed); SolidRound(new Vector2(c.x, c.z), 1.7f, 1.7f); SeatAt(c + V(1.5f, 0.46f, 0), 90, Rest.Chair); SeatAt(c + V(0, 0.46f, -1.5f), 180, Rest.Chair);
                    foreach (int e in new[] { -1, 1 }) { float x = cx + e * Mathf.Min(3.4f, w / 2 - 1.3f), z = -dz * 0.55f; k.Cyl(stone, P(x, 0, z), 0.12f, 0.72f, 10); pen.Box(stone, x, 0.76f, z, 0.8f, 0.08f, 0.8f, true); foreach (int g in new[] { -1, 1 }) k.Cyl(stone, P(x + g * 0.85f, 0, z), 0.2f, 0.45f, 12); Hard(x, z, 0.9f, 0.9f); Someone(x - 0.85f, z, 90, Rest.Chair, 0.45f); if (e > 0 || seed % 2 == 0) Someone(x + 0.85f, z, 270, Rest.Chair, 0.45f); Near(p => { for (int m = 0; m < 64; m++) if ((m % 8 + m / 8) % 2 == 0) p.Box(Pt("#2A2C30", 0.3f), x - 0.28f + m % 8 * 0.08f, 0.802f, z - 0.28f + m / 8 * 0.08f, 0.08f, 0.006f, 0.08f); for (int m = 0; m < 9; m++) p.Cyl(Pt(m % 2 == 0 ? "#F7F1E2" : "#3A2418", 0.4f), x - 0.28f + m * 5 % 8 * 0.08f, 0.803f, z - 0.28f + m * 3 % 8 * 0.08f, 0.024f, 0.07f + m % 3 * 0.025f, 7, 0.012f); }); }
                    for (float x = x0 + 0.9f; x < x1 - 0.6f; x += 2.1f) { float a = x; pen.Box(stone, a, 0.3f, dz - 0.4f, 1.7f, 0.6f, 0.6f); Hard(a, dz - 0.4f, 1.7f, 0.6f); Near(p => { for (int i = 0; i < 4; i++) Shrub(p, a - 0.6f + i * 0.4f, dz - 0.4f, 0.32f, "4E7A3C", hue[(seed + i) % 6], seed * 3 + i, 0.5f); }); }
                    break;
                }
                case 6:
                {
                    // A smoker on a trailer, split oak beside it, and tables.
                    var black = Pt("#1F2124", 0.4f); float z = dz - 1.6f; k.Tube(black, P(cx - 2, 1.15f, z), P(cx + 1.6f, 1.15f, z), 0.62f, 18); k.Tube(black, P(cx + 1.6f, 0.95f, z), P(cx + 2.5f, 0.95f, z), 0.42f, 14); k.Cyl(black, P(cx - 1.7f, 1.6f, z), 0.11f, 1.9f, 10); foreach (float x in new[] { cx - 1.1f, cx + 0.5f }) { pen.Box(Pt("#3A3D42", 0.5f), x, 1.35f, z - 0.55f, 1.3f, 0.6f, 0.1f, true); k.Tube(Pt("#C4CACF", 0.8f), P(x - 0.3f, 1.35f, z - 0.68f), P(x + 0.3f, 1.35f, z - 0.68f), 0.025f, 6); } foreach (int e in new[] { -1, 1 }) k.Tube(black, P(cx - 0.35f, 0.33f, z + e * 0.7f), P(cx - 0.35f, 0.33f, z + e * 0.9f), 0.33f, 14); pen.Box(Pt("#4A4F55", 0.5f), cx, 0.45f, z, 4.8f, 0.12f, 1.1f, true); Hard(cx + 0.2f, z, 4.9f, 1.9f);
                    { float x = x0 + 0.8f; for (int j = 0; j < 4; j++) for (int i = 0; i < 6; i++) k.Tube(Sf("timber", (i + j) % 2 == 0 ? "#B08A5E" : "#8E6A46"), P(x - 0.55f + i * 0.22f, 0.12f + j * 0.2f, z + 0.1f), P(x - 0.55f + i * 0.22f, 0.12f + j * 0.2f, z + 1), 0.1f, 7); Hard(x, z + 0.55f, 1.4f, 0.95f); }
                    Four(0.25f, 3.6f, out var top); Bulbs(top); Table(cx - w * 0.24f, -1.6f, seed); if (w > 8) Table(cx + w * 0.24f, -2.8f, seed + 1); Someone(cx - 0.2f, z - 1.5f, 0); Someone(cx + 1.9f, z - 1.7f, 330);
                    Near(p => { for (int i = 0; i < 7; i++) p.Box(Pt("#7A3A22", 0.4f), cx - 1.6f + i * 0.35f, 0.92f + i % 2 * 0.02f, z - 0.95f, 0.26f, 0.09f, 0.18f, true); p.Box(Sf("timber", "#A8794C"), cx - 0.55f, 0.85f, z - 0.95f, 2.7f, 0.06f, 0.4f, true); });
                    break;
                }
                case 7:
                {
                    // An orange tent bar with a pan of rice cakes, stools round steel tables.
                    var tarp = Pt("#E8722E", 0.25f); var clear = Pt("#F4C9A0", 0.35f); float z0 = dz - 4.6f, z1 = dz - 0.5f, a = cx - Mathf.Min(w / 2, 3.6f), b = cx + Mathf.Min(w / 2, 3.6f); foreach (float x in new[] { a, (a + b) / 2, b }) foreach (float z in new[] { z0, z1 }) { k.Cyl(Pt("#C4CACF", 0.7f), P(x, 0, z), 0.03f, 2.3f, 6); if (x != (a + b) / 2 || z == z1) Hard(x, z, 0.2f, 0.2f); }
                    float ridge = (z0 + z1) / 2; Sheet(k, tarp, P(a - 0.25f, 2.25f, z0 - 0.35f), P(b + 0.25f, 2.25f, z0 - 0.35f), P(b + 0.25f, 3, ridge), P(a - 0.25f, 3, ridge)); Sheet(k, tarp, P(a - 0.25f, 2.25f, z1 + 0.3f), P(b + 0.25f, 2.25f, z1 + 0.3f), P(b + 0.25f, 3, ridge), P(a - 0.25f, 3, ridge)); Sheet(k, tarp, P(a, 0.05f, z1), P(b, 0.05f, z1), P(b, 2.3f, z1), P(a, 2.3f, z1)); Hard((a + b) / 2, z1, b - a, 0.2f); foreach (float x in new[] { a, b }) { Sheet(k, tarp, P(x, 0.05f, z0 + 1.6f), P(x, 0.05f, z1), P(x, 1.1f, z1), P(x, 1.1f, z0 + 1.6f)); Sheet(k, clear, P(x, 1.1f, z0 + 1.6f), P(x, 1.1f, z1), P(x, 2.3f, z1), P(x, 2.3f, z0 + 1.6f)); Hard(x, (z0 + 1.6f + z1) / 2, 0.2f, z1 - z0 - 1.6f); }
                    var steel = Pt("#C4CACF", 0.75f); pen.Box(steel, cx, 0.45f, z1 - 1.5f, b - a - 2.4f, 0.9f, 0.7f, true); Hard(cx, z1 - 1.5f, b - a - 2.4f, 0.7f); Someone(cx, z1 - 0.75f, 180); var glow = Shapes.Glow(Shapes.Hex("#FFD48A")); for (int i = 0; i < 3; i++) { k.Dome(glow, P(a + 1 + i * (b - a - 2) / 2, 2.2f, ridge), 0.09f, 0.09f, 8, 3); k.Dome(glow, P(a + 1 + i * (b - a - 2) / 2, 2.2f, ridge), 0.09f, -0.09f, 8, 3); }
                    foreach (int e in new[] { -1, 1 }) { float x = cx + e * w * 0.24f, z = -dz * 0.45f; k.Cyl(steel, P(x, 0, z), 0.09f, 0.7f, 10); k.Cyl(steel, P(x, 0.7f, z), 0.42f, 0.04f, 18); SolidRound(new Vector2(P(x, 0, z).x, P(x, 0, z).z), 0.45f, 0.45f); for (int i = 0; i < 3; i++) { float t = i * 120 * Mathf.Deg2Rad; k.Cyl(Pt(i % 2 == 0 ? "#C8302A" : "#2F6FA8", 0.4f), P(x + Mathf.Sin(t) * 0.8f, 0, z + Mathf.Cos(t) * 0.8f), 0.13f, 0.44f, 10, true, 0.5f, 0.17f); if ((i + seed + e) % 3 != 0) Someone(x + Mathf.Sin(t) * 0.8f, z + Mathf.Cos(t) * 0.8f, i * 120 + 180, Rest.Chair, 0.44f); } Near(p => { for (int i = 0; i < 4; i++) p.Cyl(Pt(i == 0 ? "#C8302A" : "#F1EFE8", 0.5f), x - 0.18f + i % 2 * 0.3f, 0.74f, z - 0.14f + i / 2 * 0.28f, 0.06f, 0.05f, 9, 0.09f); p.Cyl(Pt("#3E8A5A", 0.8f), x, 0.74f, z, 0.03f, 0.2f, 8, 0.012f); }); }
                    Near(p => { for (int i = 0; i < 3; i++) { float x = cx - 1.1f + i * 1.1f; p.Cyl(Pt("#2A2C30", 0.6f), x, 0.9f, z1 - 1.5f, 0.3f, 0.07f, 16); p.K.Disc(Pt(i == 0 ? "#D8432A" : i == 1 ? "#E8C36A" : "#8E5A34", 0.5f), p.P(x, 0.975f, z1 - 1.5f), 0.26f, 16); for (int m = 0; m < 9; m++) p.Box(Pt(i == 0 ? "#F4E2D0" : "#C98A4A", 0.4f), x + Mathf.Cos(m * 2.4f) * m * 0.024f, 0.985f, z1 - 1.5f + Mathf.Sin(m * 2.4f) * m * 0.024f, 0.09f, 0.03f, 0.03f); } });
                    break;
                }
            }
        }

        // ---------- Paintings on walls ----------

        /// 0 wings to stand between, 1 the city at night, 2 poppies on a hill, 3 a fan of shapes, 4 the lone star, 5 a road into the sunset, 6 a longhorn.
        static void WallArt(Kit k, Side e, float high, int kind)
        {
            float w = e.Wide, y0 = 0.45f, y1 = high - 0.3f, cx = w / 2, cy = (y0 + y1) / 2, h = y1 - y0; var o = Vector2.zero; Material M(string hex) => Pt(hex, 0.2f);
            void Tri(Material m, Vector2 a, Vector2 b, Vector2 c, float by) { if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0) (b, c) = (c, b); k.Tri(m, e.P(a.x, a.y, by), e.P(b.x, b.y, by), e.P(c.x, c.y, by), o, o, o); }
            void Four(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float by) { Tri(m, a, b, c, by); Tri(m, a, c, d, by); } void Blob(Material m, float x, float y, float rx, float ry, float by, int n = 18, float lean = 0) { float c = Mathf.Cos(lean), s = Mathf.Sin(lean); Vector2 R(float t) { float u = Mathf.Cos(t) * rx, v = Mathf.Sin(t) * ry; return new Vector2(x + u * c - v * s, y + u * s + v * c); } for (int i = 0; i < n; i++) Tri(m, new Vector2(x, y), R(i * Mathf.PI * 2 / n), R((i + 1) * Mathf.PI * 2 / n), by); }
            Vector2 Q(float x, float y) => new Vector2(Mathf.Clamp(x, 0, w), Mathf.Clamp(y, y0, y1)); void Sky(params string[] c) { for (int i = 0; i < c.Length; i++) e.Wall(k, M(c[i]), 0, w, y0 + h * i / c.Length, y0 + h * (i + 1) / c.Length, 0.02f); }
            var frame = Pt("#FBF8F0", 0.3f); e.Box(k, frame, 0, w, y0 - 0.1f, y0, 0.07f); e.Box(k, frame, 0, w, y1, y1 + 0.1f, 0.07f);
            void Palm2(float x, float foot, float tall, Material m, float by) { Four(m, Q(x - 0.09f, foot), Q(x + 0.09f, foot), Q(x + 0.17f, foot + tall), Q(x + 0.07f, foot + tall), by); for (int i = 0; i < 9; i++) { float a = Mathf.PI * (i / 8f * 1.3f - 0.15f), l = 0.75f; var c = new Vector2(x + 0.12f, foot + tall); var mid = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a) + 0.15f) * l * 0.55f; var tip = c + new Vector2(Mathf.Cos(a) * l, Mathf.Sin(a) * l - 0.25f); var side = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * 0.09f; Tri(m, Q(c.x, c.y), Q(mid.x + side.x, mid.y + side.y), Q(mid.x - side.x, mid.y - side.y), by); Tri(m, Q(mid.x + side.x, mid.y + side.y), Q(mid.x - side.x, mid.y - side.y), Q(tip.x, tip.y), by); } }
            void Star(Material m, float x, float y, float r, float by, int points = 5) { for (int i = 0; i < points; i++) { float a = Mathf.PI / 2 + i * Mathf.PI * 2 / points, d = Mathf.PI / points; Vector2 R(float t, float q) => new Vector2(x + Mathf.Cos(t) * q, y + Mathf.Sin(t) * q); Tri(m, new Vector2(x, y), R(a - d, r * 0.4f), R(a, r), by); Tri(m, new Vector2(x, y), R(a, r), R(a + d, r * 0.4f), by); } }
            switch (kind)
            {
                case 0:
                {
                    Sky("#2F7F86", "#358C92", "#3E9BA0"); string[] set = { "#F4EFE2", "#F0B4C8", "#F0B03C", "#E8642E" }; for (int layer = 0; layer < 4; layer++) for (int i = 0; i < 8; i++) foreach (int s in new[] { -1, 1 }) { float a = Mathf.Lerp(70, -48, i / 7f) * Mathf.Deg2Rad, l = (2.3f - layer * 0.5f) * (1 - Mathf.Abs(i - 2.5f) * 0.07f) * Mathf.Min(1, h / 3.4f); float x = cx + s * (0.55f + l * 0.5f * Mathf.Cos(a)), y = cy + 0.25f + l * 0.5f * Mathf.Sin(a); Blob(M(set[(3 - layer + i % 2) % 4]), x, y, l * 0.5f, 0.15f, 0.03f + layer * 0.012f + i * 0.001f, 12, s > 0 ? a : Mathf.PI - a); }
                    for (int i = 0; i < 9; i++) { float x = 0.5f + (w - 1) * i / 8; if (Mathf.Abs(x - cx) > 2.9f) Star(M("#F4EFE2"), x, y0 + 0.5f + i * 5 % 4 * h * 0.22f, 0.2f, 0.035f); } break;
                }
                case 1:
                {
                    Sky("#F07A5A", "#D8507A", "#8E3F8E", "#4A2F7A", "#2A2358"); Blob(M("#FFE9B0"), w * 0.7f, y0 + h * 0.62f, 0.62f, 0.62f, 0.03f, 26); for (int i = 0; i < 22; i++) Star(M("#FFF8DC"), 0.4f + i * 37 % 100 / 100f * (w - 0.8f), y0 + h * (0.68f + i * 13 % 10 * 0.03f), 0.06f, 0.028f, 4); var town = M("#1E1838"); var lit = M("#FFD27A"); float x = 0; for (int i = 0; x < w; i++) { float bw = 0.55f + i * 7 % 5 * 0.16f, bh = h * (0.16f + i * 11 % 7 * 0.05f), x1 = Mathf.Min(w, x + bw); e.Wall(k, town, x, x1, y0, y0 + bh, 0.04f); for (int j = 0; j < 4; j++) { float a = x + 0.12f + j % 2 * bw * 0.42f, b = y0 + bh * (0.35f + j / 2 * 0.35f); if ((i + j) % 3 != 0 && a + 0.12f < x1) e.Wall(k, lit, a, a + 0.12f, b, b + 0.15f, 0.045f); } x += bw; }
                    var leaf = M("#120E24"); Palm2(w * 0.12f, y0, h * 0.72f, leaf, 0.055f); Palm2(w * 0.22f, y0, h * 0.55f, leaf, 0.055f); Palm2(w * 0.9f, y0, h * 0.66f, leaf, 0.055f); break;
                }
                case 2:
                {
                    Sky("#BFE4E0", "#9CD4DC", "#78C0D4", "#5AA8C8"); for (int l = 0; l < 3; l++) for (int i = 0; i < 24; i++) { float a = w * i / 24, b = w * (i + 1) / 24; float H(float x) => y0 + h * (0.5f - l * 0.12f) + Mathf.Sin(x * (0.7f + l * 0.25f) + l * 2) * h * 0.09f; Four(M(new[] { "#7FA85A", "#5E8F4A", "#4A7A3E" }[l]), Q(a, y0), Q(b, y0), Q(b, H(b)), Q(a, H(a)), 0.028f + l * 0.008f); } Blob(M("#FFF3C4"), w * 0.2f, y0 + h * 0.8f, 0.42f, 0.42f, 0.026f, 22);
                    for (int i = 0; i < 26; i++) { float x = 0.35f + i * 61 % 100 / 100f * (w - 0.7f), y = y0 + 0.3f + i * 29 % 10 / 10f * h * 0.38f, r = 0.3f - (y - y0) / h * 0.4f; r = Mathf.Max(0.08f, r); Four(M("#3E6A34"), Q(x - 0.02f, y0), Q(x + 0.02f, y0), Q(x + 0.02f, y), Q(x - 0.02f, y), 0.05f); for (int p = 0; p < 4; p++) { float a = p * Mathf.PI / 2 + 0.5f; Blob(M(p % 2 == 0 ? "#F0862A" : "#F5A03C"), x + Mathf.Cos(a) * r * 0.5f, y + Mathf.Sin(a) * r * 0.5f, r * 0.62f, r * 0.5f, 0.055f + p * 0.003f, 10, a); } Blob(M("#FFE08A"), x, y, r * 0.22f, r * 0.22f, 0.07f, 8); } break;
                }
                case 3:
                {
                    string[] set = { "#E8452F", "#F0B03C", "#2F7F86", "#F4EFE2", "#1F3A5A", "#E07FA0" }; int nx = Mathf.Max(4, Mathf.RoundToInt(w / 1.2f)), ny = 3; float u = w / nx, v = h / ny; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { float a = i * u, b = y0 + j * v; int s = i * 7 + j * 5; e.Wall(k, M(set[s % 6]), a, a + u, b, b + v, 0.02f); var m = M(set[(s + 2 + i % 3) % 6]); switch ((i + j * 2) % 4) { case 0: Tri(m, new Vector2(a, b), new Vector2(a + u, b), new Vector2(a + u, b + v), 0.03f); break; case 1: Blob(m, a + u / 2, b + v / 2, u * 0.42f, v * 0.42f, 0.03f); break; case 2: Tri(m, new Vector2(a, b), new Vector2(a, b + v), new Vector2(a + u, b + v / 2), 0.03f); break; default: for (int q = 0; q < 6; q++) { float t = q * Mathf.PI / 12, t2 = t + Mathf.PI / 12; Tri(m, new Vector2(a, b), new Vector2(a + Mathf.Cos(t) * u, b + Mathf.Sin(t) * v), new Vector2(a + Mathf.Cos(t2) * u, b + Mathf.Sin(t2) * v), 0.03f); } break; } } break;
                }
                case 4:
                {
                    float third = w * 0.36f; e.Wall(k, M("#1F3A6A"), 0, third, y0, y1, 0.02f); e.Wall(k, M("#F4EFE2"), third, w, cy, y1, 0.02f); e.Wall(k, M("#B8302A"), third, w, y0, cy, 0.02f); Star(M("#F4EFE2"), third / 2, cy, Mathf.Min(third * 0.42f, h * 0.4f), 0.032f); for (int i = 0; i < 40; i++) { float x = i * 53 % 100 / 100f * (w - 0.5f), y = y0 + i * 31 % 100 / 100f * (h - 0.3f); e.Wall(k, M(x < third ? "#2A4A80" : y > cy ? "#E2DACB" : "#A02822"), x, x + 0.2f + i % 3 * 0.1f, y, y + 0.07f, 0.026f); } break;
                }
                case 5:
                {
                    Sky("#F4C46A", "#F09A4E", "#E0674A", "#B0466A", "#6A3A78"); float hy = y0 + h * 0.36f; Blob(M("#FFF0C0"), cx, hy + 0.35f, h * 0.24f, h * 0.24f, 0.026f, 26); for (int i = 0; i < 16; i++) { float a = w * i / 16, b = w * (i + 1) / 16; float H(float x) => hy + 0.12f + Mathf.Abs(Mathf.Sin(x * 1.3f)) * 0.34f * Mathf.Min(1, Mathf.Abs(x - cx) / 1.5f); Four(M("#5A2F5A"), Q(a, hy), Q(b, hy), Q(b, H(b)), Q(a, H(a)), 0.034f); } e.Wall(k, M("#C98A4A"), 0, w, y0, hy, 0.036f); Tri(M("#3A3038"), new Vector2(cx - w * 0.22f, y0), new Vector2(cx + w * 0.22f, y0), new Vector2(cx, hy), 0.042f); for (int i = 0; i < 4; i++) { float t = i * 0.24f, s = 1 - t; Four(M("#F4D35E"), new Vector2(cx - 0.08f * s, y0 + (hy - y0) * t), new Vector2(cx + 0.08f * s, y0 + (hy - y0) * t), new Vector2(cx + 0.06f * s, y0 + (hy - y0) * (t + 0.13f)), new Vector2(cx - 0.06f * s, y0 + (hy - y0) * (t + 0.13f)), 0.048f); }
                    foreach (float x in new[] { w * 0.12f, w * 0.86f }) { var g = M("#3E5A3A"); e.Wall(k, g, x - 0.11f, x + 0.11f, y0 + 0.3f, y0 + 1.9f, 0.055f); e.Wall(k, g, x - 0.5f, x, y0 + 0.95f, y0 + 1.12f, 0.055f); e.Wall(k, g, x - 0.5f, x - 0.33f, y0 + 0.95f, y0 + 1.55f, 0.056f); e.Wall(k, g, x, x + 0.45f, y0 + 1.15f, y0 + 1.32f, 0.055f); e.Wall(k, g, x + 0.28f, x + 0.45f, y0 + 1.15f, y0 + 1.75f, 0.056f); } break;
                }
                default:
                {
                    Sky("#D9A25A", "#E0B06A", "#E8C080"); Blob(M("#B8452F"), cx, cy + 0.1f, h * 0.44f, h * 0.44f, 0.026f, 30); var hide = M("#5A3422"); var pale = M("#F4E8D0"); for (int i = 0; i < 10; i++) foreach (int s in new[] { -1, 1 }) { float t = i / 10f, t2 = (i + 1) / 10f, reach = Mathf.Min(w * 0.42f, 3.2f); Vector2 C(float q, float off) => new Vector2(cx + s * (0.3f + q * reach), cy + 0.62f + Mathf.Sin(q * 2.6f) * -0.16f + q * q * 0.75f + off); float a = 0.12f * (1 - t) + 0.015f, b = 0.12f * (1 - t2) + 0.015f; Four(M(i > 7 ? "#4A3A30" : "#F4E8D0"), C(t, -a), C(t2, -b), C(t2, b), C(t, a), 0.045f); }
                    foreach (int s in new[] { -1, 1 }) Blob(hide, cx + s * 0.62f, cy + 0.36f, 0.34f, 0.13f, 0.04f, 12, s * -0.3f); Four(hide, new Vector2(cx - 0.42f, cy + 0.72f), new Vector2(cx + 0.42f, cy + 0.72f), new Vector2(cx + 0.24f, cy - 0.6f), new Vector2(cx - 0.24f, cy - 0.6f), 0.05f); Tri(pale, new Vector2(cx - 0.17f, cy + 0.7f), new Vector2(cx + 0.17f, cy + 0.7f), new Vector2(cx, cy - 0.3f), 0.056f); Blob(M("#C99A84"), cx, cy - 0.62f, 0.3f, 0.2f, 0.06f, 16); foreach (int s in new[] { -1, 1 }) { Blob(M("#1B1512"), cx + s * 0.11f, cy - 0.62f, 0.045f, 0.06f, 0.066f, 8); Blob(M("#1B1512"), cx + s * 0.28f, cy + 0.26f, 0.06f, 0.05f, 0.062f, 10); } break;
                }
            }
        }

        // ---------- Neon and roof boards ----------

        /// A tall lit sign standing out from the front, with a picture on both faces instead of words.
        static void NeonBlade(Kit k, Side e, float x, int seed, bool wide)
        {
            string[] ink = { "#FF4F9A", "#3FE0D0", "#FFD24A", "#FF6A3C", "#8A7AFF", "#5AF08A" }; var box = Pt(new[] { "#1E1A2A", "#2A1420", "#14262A", "#2A2414" }[seed & 3], 0.45f); var a = Shapes.Glow(Shapes.Hex(ink[seed % 6])); var b = Shapes.Glow(Shapes.Hex(ink[(seed / 2 + 3) % 6])); float y0 = 4.9f, y1 = wide ? 8.6f : 8.1f, o0 = 0.3f, o1 = 1.35f, mid = (o0 + o1) / 2; seed = Mathf.Abs(seed);
            Vector3 P(float y, float o, float s) => e.P(x + s, y, o); void Slab(Material m, float ya, float yb, float oa, float ob, float t) { var c = P((ya + yb) / 2, (oa + ob) / 2, 0); k.Box(m, c, Vec(e, t, yb - ya, ob - oa), 0, 0.5f, true, true); } void Line(Material m, float ya, float oa, float yb, float ob) { foreach (int s in new[] { -1, 1 }) k.Tube(m, P(ya, oa, s * 0.15f), P(yb, ob, s * 0.15f), 0.028f, 5); } void Loop(Material m, float y, float r, int n) { for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n, u = t + Mathf.PI * 2 / n; Line(m, y + Mathf.Sin(t) * r, mid + Mathf.Cos(t) * r, y + Mathf.Sin(u) * r, mid + Mathf.Cos(u) * r); } }
            Slab(box, y0, y1, o0, o1, 0.24f); foreach (float y in new[] { y0 + 0.4f, y1 - 0.4f }) k.Tube(Pt("#3A3D42", 0.5f), P(y, 0, 0), P(y, o0, 0), 0.04f, 6); Line(a, y0 + 0.1f, o0 + 0.1f, y1 - 0.1f, o0 + 0.1f); Line(a, y0 + 0.1f, o1 - 0.1f, y1 - 0.1f, o1 - 0.1f); Line(a, y0 + 0.1f, o0 + 0.1f, y0 + 0.1f, o1 - 0.1f); Line(a, y1 - 0.1f, o0 + 0.1f, y1 - 0.1f, o1 - 0.1f);
            for (int part = 0; part < 3; part++)
            {
                float y = Mathf.Lerp(y1 - 0.65f, y0 + 0.65f, part / 2f), r = 0.3f; switch ((seed + part * 3) % 7)
                {
                    case 0: Loop(b, y, r, 12); Loop(b, y, r * 0.5f, 8); break;
                    case 1: for (int i = 0; i < 5; i++) { float t = Mathf.PI / 2 + i * Mathf.PI * 0.8f, u = t + Mathf.PI * 0.8f; Line(b, y + Mathf.Sin(t) * r, mid + Mathf.Cos(t) * r, y + Mathf.Sin(u) * r, mid + Mathf.Cos(u) * r); } break;                                                // a star
                    case 2: Line(b, y + r, mid - r, y, mid); Line(b, y + r, mid + r, y, mid); Line(b, y + r, mid - r, y + r, mid + r); Line(b, y, mid, y - r, mid); Line(b, y - r, mid - 0.17f, y - r, mid + 0.17f); break;                       // a cocktail
                    case 3: Line(b, y + 0.02f, mid - r, y + 0.02f, mid + r); for (int i = 0; i < 6; i++) { float t = Mathf.PI * (1 + i / 6f), u = Mathf.PI * (1 + (i + 1) / 6f); Line(b, y + 0.02f + Mathf.Sin(t) * r, mid + Mathf.Cos(t) * r, y + 0.02f + Mathf.Sin(u) * r, mid + Mathf.Cos(u) * r); } for (int i = -1; i < 2; i++) Line(a, y + 0.1f, mid + i * 0.13f, y + 0.32f, mid + i * 0.13f + 0.04f); break;     // a steaming bowl
                    case 4: Line(b, y + r, mid + 0.02f, y, mid - 0.16f); Line(b, y, mid - 0.16f, y, mid + 0.12f); Line(b, y, mid + 0.12f, y - r, mid - 0.06f); break;                                                               // a bolt
                    case 5: Line(b, y + r, mid + 0.1f, y - 0.18f, mid + 0.1f); Line(b, y + r, mid + 0.1f, y + 0.12f, mid + 0.28f); for (int i = 0; i < 8; i++) { float t = i * Mathf.PI / 4, u = t + Mathf.PI / 4; Line(b, y - 0.2f + Mathf.Sin(t) * 0.1f, mid - 0.01f + Mathf.Cos(t) * 0.12f, y - 0.2f + Mathf.Sin(u) * 0.1f, mid - 0.01f + Mathf.Cos(u) * 0.12f); } break;       // a note
                    default: for (int i = 0; i < 3; i++) { Line(b, y + 0.28f - i * 0.2f, mid - 0.24f, y + 0.08f - i * 0.2f, mid); Line(b, y + 0.08f - i * 0.2f, mid, y + 0.28f - i * 0.2f, mid + 0.24f); } break;                                         // arrows to the door
                }
            }
        }
        /// Sizes along a side turned into sizes along the axes: `along` the wall, up, and out from it.
        static Vector3 Vec(Side e, float along, float up, float reach) => Mathf.Abs(e.Out.x) > 0.5f ? V(reach, up, along) : V(along, up, reach);

        /// A board on a low roof, looking both ways along the boulevard, painted like a film poster or an ad.
        static void RoofBoard(Kit k, Vector3 roof, int seed, bool texas)
        {
            const float W = 10.4f, H = 3.9f; var iron = Pt("#3E444A", 0.5f); float y0 = roof.y + 2.1f; for (int i = 0; i < 4; i++) { float x = roof.x - W / 2 + 0.7f + i * (W - 1.4f) / 3; k.Tube(iron, V(x, roof.y, roof.z), V(x, y0 + H, roof.z), 0.1f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(iron, V(x, roof.y, roof.z + e * 2), V(x, y0 + 1.2f, roof.z), 0.06f, 6); if (i < 3) { float b = x + (W - 1.4f) / 3; k.Tube(iron, V(x, roof.y + 0.2f, roof.z), V(b, y0, roof.z), 0.04f, 5); k.Tube(iron, V(b, roof.y + 0.2f, roof.z), V(x, y0, roof.z), 0.04f, 5); } }
            k.Box(Pt("#2A2D31", 0.4f), V(roof.x, y0 + H / 2, roof.z), V(W + 0.3f, H + 0.3f, 0.36f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 })
            {
                k.Box(iron, V(roof.x, y0 - 0.15f, roof.z + e * 0.8f), V(W, 0.06f, 1), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) { float x = roof.x - W / 2 + 1.3f + i * (W - 2.6f) / 3; k.Tube(iron, V(x, y0 - 0.1f, roof.z + e * 0.9f), V(x, y0 - 0.05f, roof.z + e * 1.5f), 0.03f, 5); k.Box(Shapes.Glow(Shapes.Hex("#FFF1CF")), V(x, y0, roof.z + e * 1.5f), V(0.5f, 0.12f, 0.2f), 0, 0.5f, true, true); }
                var face = new Side(Rect.MinMaxRect(roof.x - W / 2, roof.z - 0.2f, roof.x + W / 2, roof.z + 0.2f), e < 0 ? 0 : 1); RoofArt(k, face, y0, H, Mathf.Abs(seed) / 2 + (e > 0 ? 3 : 0), texas);
            }
        }
        static void RoofArt(Kit k, Side e, float y0, float H, int seed, bool texas)
        {
            float w = e.Wide, cy = y0 + H / 2; var o = Vector2.zero; Material M(string hex) => Pt(hex, 0.3f); void Tri(Material m, Vector2 a, Vector2 b, Vector2 c, float by) { if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0) (b, c) = (c, b); k.Tri(m, e.P(a.x, a.y, by), e.P(b.x, b.y, by), e.P(c.x, c.y, by), o, o, o); } void Blob(Material m, float x, float y, float rx, float ry, float by, int n = 20) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = a + Mathf.PI * 2 / n; Tri(m, new Vector2(x, y), new Vector2(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry), new Vector2(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry), by); } } void Bar(Material m, float a, float b, float c, float d, float by) => e.Wall(k, m, a, b, y0 + c, y0 + d, by);
            switch (texas ? 4 + seed % 3 : seed % 6)
            {
                case 0:       // a disaster film: the sun going down behind a leaning skyline
                    Bar(M("#2A1430"), 0, w, 0, H, 0.01f); Bar(M("#7A2440"), 0, w, 0, H * 0.7f, 0.015f); Bar(M("#D8502E"), 0, w, 0, H * 0.42f, 0.02f); Blob(M("#FFD27A"), w * 0.68f, y0 + H * 0.42f, 1.15f, 1.15f, 0.025f, 28); for (int i = 0; i < 11; i++) { float x = w * 0.3f + i * 0.66f, h = 0.7f + i * 7 % 5 * 0.36f, lean = (i % 3 - 1) * 0.2f; if (x + 0.6f + lean > w || x + lean < 0) continue; Tri(M("#160C1E"), new Vector2(x, y0), new Vector2(x + 0.55f, y0), new Vector2(x + 0.55f + lean, y0 + h), 0.03f); Tri(M("#160C1E"), new Vector2(x, y0), new Vector2(x + 0.55f + lean, y0 + h), new Vector2(x + lean, y0 + h), 0.03f); } for (int i = 0; i < 3; i++) Bar(M("#F4EFE2"), 0.5f, 3.4f - i * 0.8f, H * 0.72f - i * 0.62f, H * 0.72f - i * 0.62f + (i == 0 ? 0.46f : 0.3f), 0.03f); break;
                case 1:       // a cold soda with a slice of orange
                    Bar(M("#F0B03C"), 0, w, 0, H, 0.01f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 12; Vector2 R(float t) => new Vector2(Mathf.Clamp(w * 0.72f + Mathf.Cos(t) * 9, 0, w), Mathf.Clamp(cy + Mathf.Sin(t) * 9, y0, y0 + H)); Tri(M("#F5C65E"), new Vector2(w * 0.72f, cy), R(a), R(b), 0.015f); } Blob(M("#E8642E"), w * 0.82f, cy + 0.1f, 1.3f, 1.3f, 0.02f, 28); Blob(M("#F9D7A0"), w * 0.82f, cy + 0.1f, 1.14f, 1.14f, 0.025f, 28); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Tri(M("#F08A3C"), new Vector2(w * 0.82f + Mathf.Cos(a + 0.39f) * 0.12f, cy + 0.1f + Mathf.Sin(a + 0.39f) * 0.12f), new Vector2(w * 0.82f + Mathf.Cos(a + 0.08f) * 1.03f, cy + 0.1f + Mathf.Sin(a + 0.08f) * 1.03f), new Vector2(w * 0.82f + Mathf.Cos(a + 0.7f) * 1.03f, cy + 0.1f + Mathf.Sin(a + 0.7f) * 1.03f), 0.03f); } Bar(M("#C8302A"), w * 0.57f, w * 0.57f + 1.2f, 0.5f, 3.3f, 0.04f); Bar(M("#E2E6E8"), w * 0.57f + 0.08f, w * 0.57f + 1.12f, 3.3f, 3.45f, 0.04f); Bar(M("#F4EFE2"), w * 0.57f, w * 0.57f + 1.2f, 1.5f, 2.2f, 0.045f); Bar(M("#7A2A1A"), 0.6f, 4.8f, 2.1f, 2.9f, 0.03f); Bar(M("#C8302A"), 0.6f, 3.6f, 1.2f, 1.65f, 0.03f); break;
                case 2:       // sneakers in mid air
                    Bar(M("#3FB8C8"), 0, w, 0, H, 0.01f); Tri(M("#F4EFE2"), new Vector2(0, y0), new Vector2(w, y0), new Vector2(w, y0 + H * 0.75f), 0.015f); { float x = w * 0.42f, y = y0 + 1.05f; Vector2 S(float a, float b) => new Vector2(x + a * 1.15f, y + b * 1.15f); var red = M("#E8452F"); Tri(red, S(0, 0.2f), S(0.1f, 1.5f), S(1.2f, 0.2f), 0.03f); Tri(red, S(0.1f, 1.5f), S(1, 1.35f), S(1.2f, 0.2f), 0.03f); Tri(red, S(1, 1.35f), S(2.2f, 0.7f), S(1.2f, 0.2f), 0.03f); Tri(red, S(2.2f, 0.7f), S(3.3f, 0.45f), S(1.2f, 0.2f), 0.03f); Tri(red, S(3.3f, 0.45f), S(3.45f, 0.2f), S(1.2f, 0.2f), 0.03f); Tri(M("#FBF8F0"), S(-0.08f, -0.08f), S(-0.05f, 0.22f), S(3.55f, 0.22f), 0.035f); Tri(M("#FBF8F0"), S(-0.08f, -0.08f), S(3.55f, 0.22f), S(3.5f, -0.02f), 0.035f); for (int i = 0; i < 4; i++) Tri(M("#FBF8F0"), S(1.05f + i * 0.28f, 1.2f - i * 0.15f), S(1.2f + i * 0.28f, 1.28f - i * 0.15f), S(1.02f + i * 0.28f, 0.75f - i * 0.1f), 0.04f); Tri(M("#1F3A5A"), S(0.5f, 0.35f), S(1.9f, 0.72f), S(1.1f, 0.3f), 0.04f); } Bar(M("#1F3A5A"), 0.5f, 3.4f, 2.6f, 3.3f, 0.03f); Bar(M("#1F3A5A"), 0.5f, 2.3f, 2, 2.35f, 0.03f); break;
                case 3:       // a space film: rings and a small ship
                    Bar(M("#0E1230"), 0, w, 0, H, 0.01f); for (int i = 0; i < 40; i++) { float x = 0.2f + i * 61 % 100 / 100f * (w - 0.4f), y = 0.2f + i * 37 % 100 / 100f * (H - 0.4f); Bar(M("#DCE4FF"), x, x + 0.05f, y, y + 0.05f, 0.015f); } Blob(M("#E8A25A"), w * 0.3f, cy, 1.25f, 1.25f, 0.02f, 30); Blob(M("#C87A3E"), w * 0.3f + 0.12f, cy - 0.35f, 1, 0.3f, 0.025f, 20); Blob(M("#F0C080"), w * 0.3f - 0.2f, cy + 0.45f, 0.85f, 0.18f, 0.025f, 18); for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15, b = a + Mathf.PI / 15; Vector2 R(float t, float q) { float u = Mathf.Cos(t) * 2.3f * q, v = Mathf.Sin(t) * 0.5f * q; return new Vector2(w * 0.3f + u * 0.96f - v * 0.28f, cy + u * 0.28f + v * 0.96f); } if (Mathf.Sin(a + 0.1f) > 0) continue; Tri(M("#F4E2C0"), R(a, 0.78f), R(a, 1), R(b, 1), 0.035f); Tri(M("#F4E2C0"), R(a, 0.78f), R(b, 1), R(b, 0.78f), 0.035f); } for (int i = 0; i < 2; i++) Bar(M("#7AE0F0"), w * 0.6f, w * 0.6f + 3.4f - i * 1.1f, 2.3f - i * 0.8f, 2.9f - i * 0.8f - i * 0.15f, 0.03f); Tri(M("#F4EFE2"), new Vector2(w * 0.62f, y0 + 0.55f), new Vector2(w * 0.62f + 1.1f, y0 + 0.8f), new Vector2(w * 0.62f, y0 + 0.95f), 0.03f); break;
                case 4:       // a burger as wide as the board is high
                    Bar(M("#C8302A"), 0, w, 0, H, 0.01f); { float x = w * 0.7f; void Layer(string hex, float a, float b, float half, float by) => Bar(M(hex), x - half, x + half, a, b, by); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 16, b = a + Mathf.PI / 16; Tri(M("#D9964A"), new Vector2(x, y0 + 2.05f), new Vector2(x + Mathf.Cos(a) * 1.7f, y0 + 2.05f + Mathf.Sin(a) * 1.25f), new Vector2(x + Mathf.Cos(b) * 1.7f, y0 + 2.05f + Mathf.Sin(b) * 1.25f), 0.03f); } for (int i = 0; i < 9; i++) Blob(M("#F6E2B0"), x - 1.1f + i * 0.27f, y0 + 2.6f + i * 5 % 3 * 0.17f, 0.07f, 0.045f, 0.035f, 8); Layer("#6EA83C", 1.86f, 2.06f, 1.8f, 0.032f); Layer("#E8452F", 1.68f, 1.88f, 1.6f, 0.034f); Layer("#F5B82E", 1.52f, 1.7f, 1.75f, 0.036f); Layer("#5A3220", 1.08f, 1.54f, 1.68f, 0.034f); Layer("#D9964A", 0.6f, 1.1f, 1.65f, 0.032f); } Bar(M("#F5C65E"), 0.6f, 4.6f, 2.2f, 3.1f, 0.03f); Bar(M("#F4EFE2"), 0.6f, 3.4f, 1.3f, 1.75f, 0.03f); Bar(M("#F4EFE2"), 0.6f, 2.6f, 0.7f, 1, 0.03f); break;
                case 5:       // boots and a star
                    Bar(M("#E8D2A8"), 0, w, 0, H, 0.01f); Bar(M("#2F5A6A"), 0, w, 0, 0.5f, 0.015f); foreach (float x in new[] { w * 0.62f, w * 0.79f }) { Vector2 S(float a, float b) => new Vector2(x + a, y0 + 0.5f + b); var hide = M("#8E4A26"); var dark = M("#4A2616"); Tri(hide, S(0, 0.25f), S(0, 2.7f), S(0.85f, 0.25f), 0.03f); Tri(hide, S(0, 2.7f), S(0.95f, 2.7f), S(0.85f, 0.25f), 0.03f); Tri(hide, S(0.7f, 0.25f), S(0.85f, 0.85f), S(1.7f, 0.25f), 0.03f); Tri(dark, S(-0.05f, 0), S(-0.02f, 0.27f), S(0.4f, 0.27f), 0.034f); Tri(dark, S(0.4f, 0.17f), S(0.4f, 0.27f), S(1.76f, 0.27f), 0.034f); Tri(M("#F0B03C"), S(0.15f, 2.2f), S(0.47f, 1.2f), S(0.8f, 2.2f), 0.036f); Tri(hide, S(0.27f, 2.2f), S(0.47f, 1.5f), S(0.68f, 2.2f), 0.04f); } for (int i = 0; i < 5; i++) { float a = Mathf.PI / 2 + i * Mathf.PI * 0.4f, d = Mathf.PI / 5; Vector2 R(float t, float q) => new Vector2(1.9f + Mathf.Cos(t) * q, y0 + 2.4f + Mathf.Sin(t) * q); Tri(M("#B8302A"), R(0, 0), R(a - d, 0.42f), R(a, 1.05f), 0.03f); Tri(M("#B8302A"), R(0, 0), R(a, 1.05f), R(a + d, 0.42f), 0.03f); } Bar(M("#8E4A26"), 3.4f, 5.9f, 2.3f, 2.95f, 0.03f); Bar(M("#8E4A26"), 3.4f, 5, 1.6f, 1.95f, 0.03f); break;
                default:       // a motel pool at dusk
                    Bar(M("#F0866A"), 0, w, H * 0.45f, H, 0.01f); Bar(M("#F5B07A"), 0, w, H * 0.45f, H * 0.7f, 0.015f); Bar(M("#2FA8B8"), 0, w, 0, H * 0.45f, 0.01f); for (int i = 0; i < 14; i++) { float x = 0.3f + i * 43 % 100 / 100f * (w - 1.4f), y = 0.2f + i * 29 % 10 * 0.14f; Bar(M("#7FD8DC"), x, x + 0.9f, y, y + 0.05f, 0.02f); } Bar(M("#F4EFE2"), w * 0.5f, w - 0.3f, H * 0.45f, H * 0.45f + 1, 0.02f); for (int i = 0; i < 5; i++) { Bar(M("#2F5A6A"), w * 0.5f + 0.3f + i * 0.95f, w * 0.5f + 0.8f + i * 0.95f, H * 0.45f, H * 0.45f + 0.7f, 0.025f); } Bar(M("#C8302A"), w * 0.48f, w - 0.1f, H * 0.45f + 1, H * 0.45f + 1.15f, 0.025f); Blob(M("#FFE9B0"), w * 0.22f, y0 + H * 0.66f, 0.55f, 0.55f, 0.02f, 22); Bar(M("#F4EFE2"), 0.5f, 3.9f, H * 0.82f, H * 0.82f + 0.42f, 0.03f); break;
            }
        }
    }
}
