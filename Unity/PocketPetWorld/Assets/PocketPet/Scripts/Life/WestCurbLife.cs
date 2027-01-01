using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The small things between the trees along a city's curbs: planters, news racks, bikes, scooters to rent, painted boxes, bills on a
    /// post; and in cow country hitching rails, barrels, wagon wheels and hay. Only drawn close by.
    public partial class Town
    {
        enum CurbKind { Planter, News, Bikes, Painted, Scooters, Mail, Bills, Rail, Barrels, Hay, Dry, Wheel, Skis, Snowman, Wood, FatBikes, Brazier }
        static readonly CurbKind[] CityCurb = { CurbKind.Planter, CurbKind.News, CurbKind.Bikes, CurbKind.Painted, CurbKind.Planter, CurbKind.Scooters, CurbKind.Mail }, MusicCurb = { CurbKind.Bills, CurbKind.Painted, CurbKind.Bikes, CurbKind.Planter, CurbKind.Bills, CurbKind.Scooters }, CowCurb = { CurbKind.Rail, CurbKind.Barrels, CurbKind.Hay, CurbKind.Rail, CurbKind.Wheel }, DryCurb = { CurbKind.Dry, CurbKind.News, CurbKind.Dry, CurbKind.Bikes, CurbKind.Mail };

        static readonly CurbKind[] SnowCurb = { CurbKind.Skis, CurbKind.Wood, CurbKind.Snowman, CurbKind.Skis, CurbKind.FatBikes, CurbKind.Brazier, CurbKind.Bills };

        /// One of them at p. Turned by turn its front looks at the shops.
        static void CurbThing(Kit d, Vector3 p, float turn, CurbKind kind, int seed)
        {
            seed = Mathf.Abs(seed); var q = Quaternion.Euler(0, turn, 0); Vector3 P(float x, float y, float z) => p + q * V(x, y, z); void B(Material m, float x, float y, float z, float w, float h, float t) => d.Box(m, P(x, y, z), V(w, h, t), turn, 0.5f, true, true); string[] hue = { "#C8202F", "#2F6FA8", "#F0B03C", "#2F7F86", "#7A5AA0", "#E8652F" }; var dark = Pt("#2A2D31", 0.5f); var steel = Pt("#8E969E", 0.6f); var wood = Sf("timber", "#8A6440"); var white = Pt("#F2EFE6", 0.3f);
            switch (kind)
            {
                case CurbKind.Planter:
                {
                    var side = seed % 2 == 0 ? Pt("#4A5055", 0.4f) : Sf("concrete", "#CFC7B8"); foreach (int e in new[] { -1, 1 }) { B(side, 0, 0.27f, e * 0.3f, 1.8f, 0.54f, 0.06f); B(side, e * 0.87f, 0.27f, 0, 0.06f, 0.54f, 0.54f); } B(Sf("soil", "#4A3828"), 0, 0.44f, 0, 1.68f, 0.04f, 0.54f); var pen = PenAt(d, Vector3.zero); for (int i = 0; i < 5; i++) { var s = P(-0.68f + i * 0.34f, 0, (i % 2 - 0.5f) * 0.16f); Shrub(pen, s.x, s.z, i == 2 ? 0.27f : 0.2f, i % 2 == 0 ? "4E7A3C" : "6E8F4A", (i + seed) % 2 == 0 ? hue[(seed + i) % 6] : null, seed + i, p.y + 0.44f); } break;
                }
                case CurbKind.News:
                    for (int i = 0; i < 3; i++) { float x = -0.55f + i * 0.55f; var m = Pt(hue[(seed + i * 2) % 6], 0.5f); B(dark, x, 0.17f, 0, 0.08f, 0.34f, 0.08f); B(dark, x, 0.015f, 0, 0.34f, 0.03f, 0.34f); B(m, x, 0.7f, 0, 0.44f, 0.74f, 0.38f); B(Pt("#C9D6DC", 0.8f), x, 0.86f, 0.193f, 0.34f, 0.28f, 0.01f); B(white, x, 0.84f, 0.199f, 0.27f, 0.2f, 0.006f); B(dark, x, 0.9f, 0.203f, 0.24f, 0.035f, 0.004f); B(dark, x - 0.05f, 0.82f, 0.203f, 0.12f, 0.07f, 0.004f); d.Tube(steel, P(x - 0.1f, 0.64f, 0.215f), P(x + 0.1f, 0.64f, 0.215f), 0.012f, 5); B(dark, x + 0.12f, 1.1f, 0.1f, 0.08f, 0.08f, 0.12f); } break;
                case CurbKind.Bikes:
                    for (int i = 0; i < 3; i++) { float x = -0.8f + i * 0.8f; const int N = 8; for (int j = 0; j < N; j++) { float a = Mathf.PI * j / N, b = Mathf.PI * (j + 1) / N; d.Tube(steel, P(x, 0.5f + Mathf.Sin(a) * 0.35f, Mathf.Cos(a) * 0.32f), P(x, 0.5f + Mathf.Sin(b) * 0.35f, Mathf.Cos(b) * 0.32f), 0.025f, 6, false); } foreach (int e in new[] { -1, 1 }) d.Tube(steel, P(x, 0, e * 0.32f), P(x, 0.5f, e * 0.32f), 0.025f, 6, false); if ((i + seed) % 3 != 1) Bike(d, P(x + 0.14f, 0.01f, 0), turn, hue[(seed + i) % 6]); } break;
                case CurbKind.Painted:
                {
                    // A signal box someone was asked to paint: hills, a sun, big leaves.
                    string[,] set = { { "#F6A03C", "#D8452F", "#7A2F5A" }, { "#8FD0D8", "#2F7F86", "#1F4A5C" }, { "#F4D35E", "#4E8F5A", "#2B5A4A" }, { "#F5B7C0", "#C84F7A", "#5A3A7A" } }; int s = seed % 4; B(Sf("concrete", "#BDB6A8"), 0, 0.06f, 0, 0.98f, 0.12f, 0.66f); B(Pt(set[s, 0], 0.35f), 0, 0.82f, 0, 0.86f, 1.4f, 0.54f); B(Pt(set[s, 2], 0.35f), 0, 1.54f, 0, 0.92f, 0.06f, 0.6f); foreach (int e in new[] { -1, 1 }) { float z = e * 0.273f; for (int i = 0; i < 6; i++) { float x = -0.36f + i * 0.144f, h = 0.4f + 0.22f * Mathf.Sin(i * 1.3f + s), h2 = 0.26f + 0.14f * Mathf.Cos(i * 1.7f + s); B(Pt(set[s, 1], 0.35f), x, 0.12f + h / 2, z, 0.146f, h, 0.006f); B(Pt(set[s, 2], 0.35f), x, 0.12f + h2 / 2, z * 1.02f, 0.146f, h2, 0.006f); } var c = P(0.16f, 1.12f, z); d.Tube(Pt("#FFF2C8", 0.4f), c, c + q * V(0, 0, e * 0.008f), 0.17f, 18); for (int i = 0; i < 9; i++) { float a = i * 0.698f; d.Tube(Pt("#FFF2C8", 0.4f), P(0.16f + Mathf.Cos(a) * 0.2f, 1.12f + Mathf.Sin(a) * 0.2f, z * 1.01f), P(0.16f + Mathf.Cos(a) * 0.26f, 1.12f + Mathf.Sin(a) * 0.26f, z * 1.01f), 0.01f, 4, false); } } break;
                }
                case CurbKind.Scooters:
                    for (int i = 0; i < 4; i++) { float x = -0.75f + i * 0.5f; var m = Pt(hue[(seed % 3) * 2 % 6], 0.5f); foreach (int e in new[] { -1, 1 }) d.Tube(dark, P(x - 0.025f, 0.11f, e * 0.45f), P(x + 0.025f, 0.11f, e * 0.45f), 0.11f, 12); B(m, x, 0.16f, -0.02f, 0.15f, 0.05f, 0.72f); B(dark, x, 0.19f, -0.05f, 0.13f, 0.012f, 0.5f); d.Tube(m, P(x, 0.16f, 0.42f), P(x, 1.08f, 0.3f), 0.03f, 7); d.Tube(dark, P(x - 0.22f, 1.09f, 0.3f), P(x + 0.22f, 1.09f, 0.3f), 0.017f, 6); } break;
                case CurbKind.Mail:
                {
                    var m = Pt("#27477A", 0.45f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) B(m, a * 0.2f, 0.12f, b * 0.2f, 0.06f, 0.24f, 0.06f); B(m, 0, 0.66f, 0, 0.52f, 0.86f, 0.5f); for (int i = 0; i < 6; i++) { float a = i * 30 * Mathf.Deg2Rad, b = a + 30 * Mathf.Deg2Rad; Vector3 u = V(0, 1.09f + Mathf.Sin(a) * 0.22f, Mathf.Cos(a) * 0.25f), v = V(0, 1.09f + Mathf.Sin(b) * 0.22f, Mathf.Cos(b) * 0.25f); d.Tube(m, P(-0.26f, u.y - 0.02f, u.z * 0.9f), P(0.26f, u.y - 0.02f, u.z * 0.9f), 0.03f, 5); Sheet(d, m, P(-0.26f, u.y, u.z), P(0.26f, u.y, u.z), P(0.26f, v.y, v.z), P(-0.26f, v.y, v.z)); } foreach (int e in new[] { -1, 1 }) B(m, e * 0.25f, 1.17f, 0, 0.02f, 0.2f, 0.36f); B(Pt("#1B2F54", 0.4f), 0, 1.12f, 0.26f, 0.38f, 0.05f, 0.02f); B(white, 0, 0.78f, 0.256f, 0.3f, 0.2f, 0.008f); B(Pt("#C8202F", 0.4f), 0, 0.72f, 0.262f, 0.3f, 0.035f, 0.006f); break;
                }
                case CurbKind.Bills:
                {
                    // A round post for bills, layers of them, a lid like a drum.
                    d.Cyl(dark, p, 0.42f, 0.18f, 16); d.Cyl(Pt("#D9D2C2", 0.15f), P(0, 0.18f, 0), 0.36f, 1.85f, 16); d.Cyl(dark, P(0, 2.03f, 0), 0.44f, 0.12f, 16); d.Dome(dark, P(0, 2.15f, 0), 0.42f, 0.18f, 16, 3); for (int i = 0; i < 13; i++) { float a = i * 57 + seed * 13, y = 0.5f + i % 3 * 0.55f + (i % 2) * 0.06f; var t = q * Quaternion.Euler(0, a, 0); var c = p + Vector3.up * y + t * V(0, 0, 0.352f); int h = (seed + i) % 6; d.Box(Pt(hue[h], 0.15f), c, V(0.27f, 0.42f, 0.03f), t, Vector2.one * 0.5f, true, true); d.Box(white, c + t * V(0, 0.12f, 0.016f), V(0.21f, 0.05f, 0.004f), t, Vector2.one * 0.5f, true, true); d.Box(Pt(hue[(h + 3) % 6], 0.15f), c + t * V(0, -0.03f, 0.016f), V(0.19f, 0.16f, 0.004f), t, Vector2.one * 0.5f, true, true); d.Box(white, c + t * V(0, -0.16f, 0.016f), V(0.16f, 0.03f, 0.004f), t, Vector2.one * 0.5f, true, true); } break;
                }
                case CurbKind.Rail:
                    foreach (int e in new[] { -1, 1 }) d.Cyl(wood, P(e * 1.3f, 0, -0.45f), 0.08f, 1.15f, 8); d.Tube(wood, P(-1.55f, 1.02f, -0.45f), P(1.55f, 1.02f, -0.45f), 0.06f, 8); if (seed % 3 != 1) { string[] coat = { "#6E3F24", "#3A2A20", "#A87848", "#8C8478" }; Horse(d, P(0, 0, 0), turn + (seed % 2 == 0 ? 90 : 270), coat[seed / 3 % 4], false, seed); } else { B(Pt("#8E969E", 0.5f), 0, 0.28f, 0, 1.7f, 0.5f, 0.6f); B(Pt("#5E8C96", 0.9f), 0, 0.5f, 0, 1.6f, 0.07f, 0.5f); } break;
                case CurbKind.Barrels:
                    for (int i = 0; i < 3; i++) { var c = P(-0.75f + i * 0.72f, 0, i == 1 ? 0.08f : -0.05f); bool half = i == 1; d.Cyl(wood, c, 0.27f, 0.42f, 14, true, 0.5f, 0.32f); if (!half) d.Cyl(wood, c + V(0, 0.42f, 0), 0.32f, 0.42f, 14, true, 0.5f, 0.27f); foreach (float y in half ? new[] { 0.1f, 0.34f } : new[] { 0.1f, 0.34f, 0.52f, 0.76f }) d.Ring(dark, c + V(0, y, 0), 0.3f, 0.018f, 14); if (half) { var pen = PenAt(d, Vector3.zero); for (int j = 0; j < 3; j++) { var s = c + Quaternion.Euler(0, j * 120, 0) * V(0.14f, 0, 0); Shrub(pen, s.x, s.z, 0.17f, "5E8A3C", hue[(seed + j) % 6], seed + j, p.y + 0.4f); } } } break;
                case CurbKind.Hay:
                    for (int i = 0; i < 3; i++) { var hay = Sf("weave", i == 1 ? "#D2B668" : "#C9AA5A"); float x = i == 2 ? 0 : (i - 0.5f) * 1.05f, y = i == 2 ? 0.63f : 0.21f; B(hay, x, y, 0, 1, 0.42f, 0.5f); foreach (int e in new[] { -1, 1 }) B(Pt("#A8522A", 0.2f), x + e * 0.25f, y, 0, 0.018f, 0.43f, 0.51f); } for (int i = 0; i < 2; i++) d.Dome(Pt("#D9762A", 0.35f), P(-0.8f + i * 1.7f, 0.02f, 0.36f), 0.17f, 0.24f, 12, 4); break;
                case CurbKind.Wheel:
                    { var c = P(0, 0.62f, 0); const int N = 18; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = a + Mathf.PI * 2 / N; d.Tube(wood, c + q * V(Mathf.Cos(a) * 0.58f, Mathf.Sin(a) * 0.58f, 0), c + q * V(Mathf.Cos(b) * 0.58f, Mathf.Sin(b) * 0.58f, 0), 0.05f, 6); if (i % 2 == 0) d.Tube(wood, c, c + q * V(Mathf.Cos(a) * 0.56f, Mathf.Sin(a) * 0.56f, 0), 0.026f, 5); } d.Tube(dark, c + q * V(0, 0, -0.12f), c + q * V(0, 0, 0.12f), 0.1f, 10); var pen = PenAt(d, Vector3.zero); for (int i = 0; i < 4; i++) { var s = P(-0.75f + i * 0.5f, 0, 0.26f); Shrub(pen, s.x, s.z, 0.18f, "6E8F4A", i % 2 == 0 ? "#F0B03C" : "#3F6FC0", seed + i, p.y); } break; }
                case CurbKind.Skis:
                    // A rail with skis and boards stood in it, tips up.
                    foreach (int e in new[] { -1, 1 }) d.Cyl(wood, P(e * 1.25f, 0, 0), 0.07f, 1.1f, 8); foreach (float z in new[] { -0.09f, 0.09f }) d.Tube(wood, P(-1.4f, 1.0f, z), P(1.4f, 1.0f, z), 0.045f, 7); for (int i = 0; i < 9; i++) { float x = -1.08f + i * 0.27f; var m = Pt(hue[(i * 2 + seed) % 6], 0.6f); int f = i % 2 == 0 ? -1 : 1; if ((i + seed) % 4 == 3) { d.Box(m, P(x, 0.78f, f * 0.2f), V(0.27f, 1.52f, 0.025f), q * Quaternion.Euler(f * -8, 0, 0), Vector2.one * 0.5f, true, true); d.Dome(m, P(x, 1.5f, f * 0.1f), 0.13f, 0.12f, 8, 2); } else { foreach (int e in new[] { -1, 1 }) d.Box(m, P(x + e * 0.055f, 0.88f, f * 0.2f), V(0.085f, 1.72f, 0.02f), q * Quaternion.Euler(f * -8, 0, 0), Vector2.one * 0.5f, true, true); B(dark, x, 0.8f, f * 0.24f, 0.2f, 0.26f, 0.06f); d.Tube(steel, P(x + 0.13f, 0.02f, f * 0.3f), P(x + 0.13f, 1.22f, f * 0.12f), 0.012f, 5); } } break;
                case CurbKind.Snowman:
                    d.Dome(PineSnow, P(0, 0.3f, 0), 0.52f, 0.5f, 14, 5); d.Dome(PineSnow, P(0, 0.32f, 0), 0.52f, -0.34f, 14, 3); d.Dome(PineSnow, P(0, 0.98f, 0), 0.36f, 0.34f, 14, 4); d.Dome(PineSnow, P(0, 1.0f, 0), 0.36f, -0.28f, 14, 3); d.Dome(PineSnow, P(0, 1.48f, 0), 0.24f, 0.24f, 12, 4); d.Dome(PineSnow, P(0, 1.49f, 0), 0.24f, -0.2f, 12, 3); d.Ring(Pt(hue[seed % 6], 0.15f), P(0, 1.24f, 0), 0.25f, 0.07f, 14); d.Tube(Pt(hue[seed % 6], 0.15f), P(0.12f, 1.24f, 0.24f), P(0.17f, 0.8f, 0.36f), 0.055f, 6); d.Tube(Pt("#E8752A", 0.3f), P(0, 1.49f, 0.22f), P(0, 1.46f, 0.48f), 0.035f, 7, true, 0.006f); foreach (int e in new[] { -1, 1 }) { d.Dome(dark, P(e * 0.08f, 1.55f, 0.215f), 0.025f, 0.03f, 6, 2); d.Tube(wood, P(e * 0.32f, 1.05f, 0), P(e * 0.85f, 1.36f, 0.08f), 0.02f, 5); } for (int i = 0; i < 3; i++) d.Dome(dark, P(0, 0.85f + i * 0.14f, 0.35f), 0.025f, 0.03f, 6, 2); d.Cyl(dark, P(0, 1.67f, 0), 0.3f, 0.03f, 14); d.Cyl(dark, P(0, 1.69f, 0), 0.18f, 0.26f, 14); break;
                case CurbKind.Wood:
                    for (int j = 0; j < 4; j++) for (int i = 0; i < 8 - j % 2; i++) d.Tube((i + j) % 3 == 0 ? wood : Sf("timber", "#B08A5E"), P(-0.88f + (i + j % 2 * 0.5f) * 0.25f, 0.13f + j * 0.21f, -0.25f), P(-0.88f + (i + j % 2 * 0.5f) * 0.25f, 0.13f + j * 0.21f, 0.25f), 0.12f, 8); foreach (int e in new[] { -1, 1 }) d.Cyl(wood, P(e * 1.05f, 0, 0), 0.05f, 1.1f, 7); B(PineSnow, 0, 0.92f, 0, 1.9f, 0.12f, 0.46f); break;
                case CurbKind.FatBikes:
                    for (int i = 0; i < 2; i++) Bike(d, P(-0.4f + i * 0.8f, 0.01f, 0), turn, hue[(seed + i * 2) % 6]); d.Tube(steel, P(-1, 0.75f, 0.1f), P(1, 0.75f, 0.1f), 0.03f, 7); foreach (int e in new[] { -1, 1 }) d.Tube(steel, P(e, 0, 0.1f), P(e, 0.75f, 0.1f), 0.03f, 7); break;
                case CurbKind.Brazier:
                    for (int i = 0; i < 3; i++) d.Tube(dark, p + Quaternion.Euler(0, i * 120, 0) * V(0, 0, 0.3f), p + Quaternion.Euler(0, i * 120, 0) * V(0, 0.5f, 0.2f), 0.025f, 6); d.Cyl(dark, P(0, 0.45f, 0), 0.24f, 0.28f, 14, false, 0.5f, 0.36f); for (int i = 0; i < 5; i++) d.Tube(wood, p + Quaternion.Euler(0, i * 72, 0) * V(0, 0.62f, 0.2f), p + Quaternion.Euler(0, i * 72 + 150, 0) * V(0, 0.8f, 0.14f), 0.045f, 6); for (int i = 0; i < 5; i++) d.Cyl(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF9A3C" : "#FFD070")), p + Quaternion.Euler(0, i * 72, 0) * V(0, 0.66f, 0.1f), 0.08f, 0.3f + i % 3 * 0.09f, 6, false, 0.5f, 0.005f); break;
                case CurbKind.Dry:
                    { foreach (int e in new[] { -1, 1 }) { B(Sf("concrete", "#D2B892"), 0, 0.09f, e * 0.42f, 2, 0.18f, 0.1f); B(Sf("concrete", "#D2B892"), e * 0.96f, 0.09f, 0, 0.1f, 0.18f, 0.84f); } B(Sf("gravel", "#C2A47C"), 0, 0.05f, 0, 1.86f, 0.1f, 0.76f); var pen = PenAt(d, V(0, p.y + 0.08f, 0)); var s = P(-0.45f, 0, 0); Agave(pen, s.x, s.z, 0.6f, seed); d.Dome(Sf("stone", "#A88E6E"), P(0.2f, 0.06f, 0.12f), 0.24f, 0.26f, 8, 3); foreach (var (x, h) in new[] { (0.62f, 1.15f), (0.76f, 0.7f), (0.52f, 0.5f) }) { d.Cyl(Pt("#5E7F4E", 0.2f), P(x, 0.05f, x > 0.7f ? 0.12f : -0.1f), 0.085f, h, 9); d.Dome(Pt("#6A8C58", 0.2f), P(x, 0.05f + h, x > 0.7f ? 0.12f : -0.1f), 0.085f, 0.08f, 9, 3); } break; }
            }
        }

        /// Puts them out near by, and stands people talking on the busy curbs.
        static void CurbLife(CityFronts fronts, List<(Vector3 at, float turn)> gaps, CurbKind[] pick, int seed, bool busy)
        {
            var put = new List<(Vector3 at, float turn, CurbKind kind, int seed)>(); int i = 0; foreach (var (at, turn) in gaps) { int s = Mathf.Abs(seed * 5 + i * 3 + i / 4); i++; if (West.AtGas(at.x, at.z, 1.6f)) continue; if (busy && i % 3 == 0) { var q = Quaternion.Euler(0, turn, 0); SeatAt(at + q * V(-0.42f, 0, 0.35f), turn + 90, Rest.Stand); SeatAt(at + q * V(0.42f, 0, 0.35f), turn - 90, Rest.Stand); if (i % 6 == 0) SeatAt(at + q * V(0, 0, 1.0f), turn + 180, Rest.Stand); continue; } put.Add((at, turn, pick[s % pick.Length], s)); }
            for (int g = 0; g < put.Count; g += 4) { int from = g; fronts.Details.Add(d => { for (int j = from; j < Mathf.Min(from + 4, put.Count); j++) CurbThing(d, put[j].at, put[j].turn, put[j].kind, put[j].seed); }); }
        }
    }
}
