using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The smaller boats you can step onto from a dock: sailboats with a cabin below, motor yachts with a saloon, a berth in the
    /// bow and a flybridge, fishing boats and wooden runabouts. Bow toward +z, waterline at y 0; the dock lies on side `e`.
    public partial class Town
    {
        /// Half the width of a boat of this kind.
        public static float BoatBeam(int kind, float len) => kind == 0 ? Mathf.Clamp(len * 0.155f, 1.45f, 2.0f) : kind == 1 ? Mathf.Clamp(len * 0.17f, 1.9f, 3.1f) : kind == 2 ? Mathf.Clamp(len * 0.15f, 1.35f, 1.8f) : 1.2f;

        static ShipStop MoorBoat(Transform parent, string id, string name, Vector3 at, float yaw, int kind, float len, string paint, int seed, int e, float shore, float astern = -1, bool over = false)
        {
            var v = new Vessel(id, name, at, yaw, shore); int look = seed & 1023; float b = BoatBeam(kind, len), edge = b + 0.55f;
            var s = Moor(parent, v, y => { BoatShell(y, kind, len, b, paint, look, e, edge, astern < 0); if (astern >= 0) PlankAstern(y, kind == 0 ? 0 : -e * (HullAt(-len / 2, len, b, 0.9f) - 0.55f), -len / 2, kind == 0 ? 0.55f : 0.4f, kind == 0 ? SailDeck : YMain, astern, over); }, y => BoatDeck(y, kind, len, b, look, e), y => kind == 0 ? SailRooms(y, len, b, look) : kind == 1 ? YachtRooms(y, len, b, look, e) : OpenRooms(y, kind, len, b, look), kind < 2 ? 18 : 14);
            s.NearAt = 48; return s;
        }

        static void BoatShell(ShipYard y, int kind, float len, float b, string paint, int look, int e, float edge, bool plank)
        {
            if (kind == 0) SailShell(y, len, b, paint, look, e, edge, plank); else if (kind == 1) YachtShell(y, len, b, paint, look, e, edge, plank); else OpenShell(y, kind, len, b, paint, look, e, edge, plank);
        }

        static float HullAt(float z, float len, float b, float stern) { float t = Mathf.Clamp01(z / len + 0.5f); return b * (t < 0.5f ? Mathf.Lerp(stern, 1, Mathf.Sin(t / 0.5f * Mathf.PI / 2)) : Mathf.Sqrt(Mathf.Max(0.0004f, 1 - Mathf.Pow((t - 0.5f) / 0.5f, 2.3f)))); }

        /// A sunken place in a deck: its floor and its lining.
        static void Well(ShipYard y, Material floor, Material lining, Rect r, float low, float high)
        {
            y.Deck(floor, null, r, low); const float t = 0.03f; y.Box(lining, r.xMin - t, r.xMin, low, high, r.yMin, r.yMax); y.Box(lining, r.xMax, r.xMax + t, low, high, r.yMin, r.yMax); y.Box(lining, r.xMin - t, r.xMax + t, low, high, r.yMin - t, r.yMin); y.Box(lining, r.xMin - t, r.xMax + t, low, high, r.yMax, r.yMax + t);
        }
        /// The board from the dock to the boat's side deck.
        static void StepAboard(ShipYard y, float edge, int e, float side, float low, float z)
        {
            float h = y.V.Shore - y.V.Origin.y, x0 = e * (edge + 0.35f), x1 = e * side; var board = Sf("planks", "#C6A577"); float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1), ya = x0 < x1 ? h : low, yb = x0 < x1 ? low : h; y.V.Floors.Add(new Vessel.Floor { R = Rect.MinMaxRect(a, z - 0.45f, b, z + 0.45f), Y0 = ya, Y1 = yb, Along = 2 });
            var d = V(b - a, yb - ya + 0.02f, 0); y.K.Box(board, V((a + b) / 2, (ya + yb) / 2 + 0.02f, z), V(d.magnitude + 0.1f, 0.05f, 0.72f), Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); y.V.Gates.Add(Rect.MinMaxRect(Mathf.Min(x0 - e * 0.5f, x0 + e * 1.0f), z - 0.6f, Mathf.Max(x0 - e * 0.5f, x0 + e * 1.0f), z + 0.6f));
        }
        static void BoatWheel(ShipYard y, Vector3 at, float r, Material rim, Material hub, float lean = 0)
        {
            var q = Quaternion.Euler(lean, 0, 0); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = (i + 1) * Mathf.PI / 9; y.K.Tube(rim, at + q * V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), at + q * V(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0), 0.018f, 6, false); if (i % 6 == 0) y.K.Tube(hub, at, at + q * V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0), 0.012f, 5); } y.K.Tube(hub, at + q * V(0, 0, -0.02f), at + q * V(0, 0, 0.1f), 0.05f, 10);
        }
        static void Cushion(ShipYard y, Material m, float x0, float x1, float h, float z0, float z1) { y.Box(m, x0, x1, h, h + 0.1f, z0, z1); y.Tube(m, V(Mathf.Min(x0, x1) + 0.03f, h + 0.07f, (z0 + z1) / 2 - Mathf.Abs(z1 - z0) / 2 + 0.03f), V(Mathf.Max(x0, x1) - 0.03f, h + 0.07f, Mathf.Min(z0, z1) + 0.03f), 0.05f, 7); }

        // ---------- Sailboat ----------

        const float SailDeck = 0.98f, SailWell = 0.5f, SailLow = -0.38f, SailRoof = 1.62f;
        static void SailShell(ShipYard y, float L, float b, string paint, int seed, int e, float edge, bool plank)
        {
            var side = Pt(paint, 0.6f); var white = Pt("#F6F4EC", 0.6f); var teak = Sf("planks", "#C6A577"); var steel = y.Steel; var wood = Sf("boards", "#A9744A"); var under = Pt("#EFE8D8", 0.3f); float Half(float z) => HullAt(z, L, b, 0.7f); float Top(float z) { float t = z / L + 0.5f; return SailDeck + 0.07f + 0.22f * t * t * t; }
            y.Hull(Pt("#8A2F2A", 0.3f), white, side, wood, -L / 2, L / 2, Half, z => Half(z) * 0.93f, Top, L * 0.1f, 0.5f, null, null, 20);
            var well = Rect.MinMaxRect(-b * 0.42f, -L * 0.42f, b * 0.42f, -L * 0.15f); var cab = Rect.MinMaxRect(-b * 0.68f, -L * 0.15f, b * 0.68f, L * 0.21f); y.Deck(teak, null, Rect.MinMaxRect(-b, -L / 2, b, L * 0.47f), SailDeck, z => Half(z) - 0.03f, new[] { well, cab });
            Well(y, teak, white, well, SailWell, SailDeck); foreach (int s in new[] { -1, 1 }) { float x = s * b * 0.42f; y.Box(wood, x + s * 0.012f, x + s * 0.07f, SailDeck - 0.02f, SailDeck + 0.16f, well.yMin, well.yMax); }
            // Below: the sole, sides, both ends, and the trunk's roof with the hatch slid open.
            float hx = 0.36f, h1 = cab.yMin + 0.95f; y.Deck(teak, null, cab, SailLow); y.Wall(white, wood, true, cab.xMin, cab.yMin, cab.yMax, SailLow, SailRoof, Pan(-L * 0.02f, L * 0.13f, 1.52f, 1.82f)); y.Wall(wood, white, true, cab.xMax, cab.yMin, cab.yMax, SailLow, SailRoof, Pan(-L * 0.02f, L * 0.13f, 1.52f, 1.82f)); y.Wall(wood, white, false, cab.yMax, cab.xMin, cab.xMax, SailLow, SailRoof); y.Wall(white, wood, false, cab.yMin, cab.xMin, cab.xMax, SailLow, SailRoof, new Notch { At = 0, W = hx * 2, Y0 = SailWell - SailLow - 0.02f, Y1 = SailRoof - SailLow });
            y.Deck(white, under, Rect.MinMaxRect(cab.xMin - 0.05f, cab.yMin - 0.05f, cab.xMax + 0.05f, cab.yMax + 0.05f), SailRoof + 0.06f, null, new[] { Rect.MinMaxRect(-hx, cab.yMin - 0.1f, hx, h1) }, true, 0.06f); y.Box(wood, -hx - 0.03f, hx + 0.03f, SailRoof + 0.07f, SailRoof + 0.13f, h1, h1 + 0.9f); foreach (int s in new[] { -1, 1 }) { y.Box(wood, s * hx, s * (hx + 0.05f), SailRoof + 0.05f, SailRoof + 0.12f, cab.yMin, h1 + 1.2f); y.Tube(wood, V(s * b * 0.55f, SailRoof + 0.16f, cab.yMin + 0.3f), V(s * b * 0.55f, SailRoof + 0.16f, cab.yMax - 0.3f), 0.022f); }
            y.Stair(Rect.MinMaxRect(-hx + 0.04f, cab.yMin, hx - 0.04f, cab.yMin + 0.8f), true, SailWell, SailLow, wood, false);
            // Mast, boom with the sail furled on it, stays, the rolled jib.
            float mz = L * 0.1f, mast = L * 1.25f, d0 = SailRoof + 0.06f; y.Tube(steel, V(0, SailLow, mz), V(0, d0 + mast, mz), 0.075f, 10); y.Stop(-0.08f, 0.08f, SailLow, 5, mz - 0.08f, mz + 0.08f); y.Tube(steel, V(0, d0 + 1.4f, mz), V(0, d0 + 1.3f, -L * 0.4f), 0.055f, 8); var cover = Sf("weave", seed % 2 == 0 ? "#2F5F9A" : "#B8402E");
            Loft(y.K, cover, u => V(0, d0 + 1.52f - 0.08f * u, Mathf.Lerp(mz - 0.1f, -L * 0.39f, u)), u => new Vector2(0.14f, 0.21f) * (1 - u * 0.45f), Quaternion.identity, 7, 10); foreach (var q in new[] { V(0, Top(L / 2), L * 0.49f), V(0, Top(-L / 2), -L / 2), V(b * 0.95f, SailDeck, mz), V(-b * 0.95f, SailDeck, mz) }) y.K.Tube(steel, V(0, d0 + mast * 0.97f, mz), q, 0.011f, 4, false); foreach (int s in new[] { -1, 1 }) y.Tube(steel, V(0, d0 + mast * 0.55f, mz), V(s * b * 0.55f, d0 + mast * 0.55f, mz), 0.025f, 5);
            Loft(y.K, Sf("weave", "#F2EEE2"), u => Vector3.Lerp(V(0, Top(L / 2) + 0.3f, L * 0.475f), V(0, d0 + mast * 0.9f, mz + 0.15f), u), u => new Vector2(0.09f, 0.09f) * (1.2f - u), Quaternion.identity, 5, 8);
            float gz = -L * 0.3f; if (plank) StepAboard(y, edge, e, Half(gz) - 0.25f, SailDeck, gz); y.V.Dry = Rect.MinMaxRect(cab.xMin, cab.yMin, cab.xMax, cab.yMax); y.Say(BoatNames[seed % BoatNames.Length], 0, 0.62f, -L / 2 - 0.02f, 0, b * 1.1f, 0.2f, paint == "#F4F1EA" ? "#1F3A5F" : "#F4F1EA");
        }
        static readonly string[] BoatNames = { "SEA BISCUIT", "KNOT WORKING", "MARISOL", "SECOND WIND", "PEARL", "LAZY GULL", "DORADO", "SALTY PAWS", "MISS PALOMA", "TIDE & SEEK", "BLUE HOUR", "OLD FLAME", "WANDERER" };

        static IEnumerator SailRooms(ShipYard y, float L, float b, int seed)
        {
            var wood = Sf("boards", "#8E5D38"); var cloth = Sf("weave", new[] { "#3F6F8F", "#B8553E", "#5F7F5A", "#C9A25E" }[seed % 4]); float z0 = -L * 0.15f, z1 = L * 0.21f, w = b * 0.68f - 0.06f, m = Mathf.Lerp(z0 + 0.95f, z1, 0.62f), low = SailLow;
            // Settees each side, a folding table, the galley by the steps, a berth forward.
            foreach (int s in new[] { -1, 1 }) { float x0 = s * w, x1 = s * (w - 0.52f); if (s < 0) y.Bulk(wood, x0, x1, low, low + 0.36f, m - 0.35f, z1 - 0.05f); else y.Bulk(wood, x0, x1, low, low + 0.36f, z0 + 1.0f, z1 - 0.05f); float a = s < 0 ? m - 0.35f : z0 + 1.0f; Cushion(y, cloth, x0, x1, low + 0.36f, a, z1 - 0.05f); y.Box(cloth, x0, x0 - s * 0.09f, low + 0.46f, low + 0.86f, a, z1 - 0.05f); }
            y.Bulk(wood, -w, -w + 0.5f, low, low + 0.88f, z0 + 0.9f, m - 0.4f); y.Box(Pt("#ECE7DB", 0.6f), -w, -w + 0.52f, low + 0.88f, low + 0.92f, z0 + 0.88f, m - 0.38f); y.K.Cyl(y.Steel, V(-w + 0.26f, low + 0.92f, z0 + 1.2f), 0.13f, 0.02f, 16); y.K.Cyl(Pt("#C9402E", 0.5f), V(-w + 0.26f, low + 0.93f, z0 + 1.22f), 0.1f, 0.14f, 16, true, 0.5f, 0.12f); y.Tube(y.Steel, V(-w + 0.08f, low + 0.92f, m - 0.62f), V(-w + 0.2f, low + 1.12f, m - 0.62f), 0.014f, 6); yield return null;
            y.Box(wood, -0.24f, 0.2f, low + 0.62f, low + 0.65f, m - 0.1f, z1 - 0.4f); y.Tube(y.Steel, V(-0.02f, low, m + 0.25f), V(-0.02f, low + 0.62f, m + 0.25f), 0.03f); y.K.Cyl(Pt("#F4F1E8", 0.6f), V(-0.12f, low + 0.65f, m + 0.15f), 0.04f, 0.09f, 12); y.Box(Pt("#2F6FB5"), 0.02f, 0.16f, low + 0.65f, low + 0.68f, m + 0.3f, m + 0.5f);
            foreach (int s in new[] { -1, 1 }) { y.Box(wood, s * w, s * (w - 0.18f), low + 1.32f, low + 1.35f, z0 + 1.0f, z1 - 0.05f); for (int i = 0; i < 9; i++) { float z = z1 - 0.2f - i * 0.055f; y.Box(Pt(BoxPaint[(i * 3 + seed) % 8], 0.2f), s * w, s * (w - 0.14f), low + 1.35f, low + 1.53f - i % 3 * 0.02f, z - 0.024f, z + 0.024f); } } y.Tube(Pt("#C9A24E", 0.8f), V(0, SailRoof - 0.02f, m), V(0, SailRoof - 0.22f, m), 0.012f, 5); y.K.Dome(Shapes.Glow(Shapes.Hex("#FFDFA0")), V(0, SailRoof - 0.3f, m), 0.07f, 0.1f, 10, 4); y.Lamp(0, SailRoof - 0.02f, m, 4.5f, 1.5f, "#FFDDAA", false);
            var nap = y.Use("berth", "Settee berth", V(w - 0.26f, low + 0.45f, (z0 + z1) / 2 + 0.5f), V(0.6f, 0.6f, 1.9f), V(0.1f, low, z0 + 1.15f), 40, low + 0.36f, V(w - 0.26f, 0, (z0 + z1) / 2 + 0.45f), 0); nap.Add(new Act { Name = "Nap to the slap of the water", Minutes = 90, Main = Need.Energy, Gain = 14, Pose = Pose.Lie, Asleep = true, Line = "Rock, rock, rock." }); var tea = y.Use("galley", "Galley", V(-w + 0.25f, low + 0.8f, z0 + 1.3f), V(0.6f, 0.7f, 0.9f), V(0.05f, low, z0 + 1.25f), 270); tea.Add(new Act { Name = "Put the kettle on", Minutes = 8, Main = Need.Energy, Gain = 200, Prop = "mug", Line = "Two burners and one mug. Plenty." }); var wh = y.Use("fly", "The wheel", V(0, SailWell + 0.9f, -L * 0.36f - 0.1f), V(0.8f, 0.9f, 0.4f), V(0, SailWell, -L * 0.36f + 0.55f), 180); wh.Add(new Act { Name = "Play captain", Minutes = 8, Main = Need.Fun, Gain = 260, Line = "Ready about!" }); yield return null;
            yield return y.Up("Cabin");
        }

        // ---------- Motor yacht ----------

        const float YMain = 0.98f, YRoof = 3.12f, YFore = 1.95f, YLow = -0.28f;
        static void YachtShell(ShipYard y, float L, float b, string paint, int seed, int e, float edge, bool plank)
        {
            var side = Pt(paint == "#B8402E" ? "#F4F1EA" : paint, 0.7f); var white = Pt("#F7F5EF", 0.6f); var teak = Sf("planks", "#C9A877"); var steel = y.Steel; var liner = Pt("#EFE9DC", 0.35f); var walnut = Sf("boards", "#7A5236"); float Half(float z) => HullAt(z, L, b, 0.9f); float zs = -L * 0.2f, zn = L * 0.15f; float Top(float z) => Mathf.Lerp(YMain + 0.22f, YFore + 0.12f, Mathf.SmoothStep(0, 1, (z - (zn - 1.9f)) / 1.9f));
            y.Hull(Pt("#23303B", 0.4f), white, side, white, -L / 2, L / 2, Half, z => Half(z) * 0.94f, Top, L * 0.1f, 0.6f, white, z => z > zn ? YFore : YMain, 24);
            float sx = b - 0.62f; var hall = Rect.MinMaxRect(-sx, zs, sx, zn); float cz = zn, run = 1.25f, cw = 0.36f, cx = -e * 0.45f; var hatch = Rect.MinMaxRect(cx - cw, cz - run, cx + cw, cz); float deck1 = zn;
            y.Deck(teak, null, Rect.MinMaxRect(-b, -L / 2 + 0.05f, b, deck1), YMain, z => Half(z) - 0.1f, new[] { hall }); y.Deck(teak, null, Rect.MinMaxRect(-b, deck1, b, L * 0.46f), YFore, z => Half(z) - 0.1f); y.Deck(Sf("planks", "#8E6A48"), null, hall, YMain, null, new[] { hatch });
            foreach (int s in new[] { -1, 1 }) y.Stair(Rect.MinMaxRect(Mathf.Min(s * (sx + 0.06f), s * (b - 0.11f)), zn - 1.3f, Mathf.Max(s * (sx + 0.06f), s * (b - 0.11f)), zn), true, YMain, YFore, teak, false, true);
            // The saloon: glass nearly all round, open to the cockpit.
            float len = zn - zs; Notch[] Sides() => new[] { Pan(zs + len * 0.3f, len * 0.44f, 0.85f, 1.8f), Pan(zs + len * 0.76f, len * 0.36f, 0.85f, 1.8f) };
            y.Wall(white, liner, false, zs, -sx - 0.05f, sx + 0.05f, YMain, YRoof - 0.1f, DoorCut(0, Mathf.Min(1.9f, sx * 1.3f), 2.0f)); y.Wall(white, liner, true, -sx, zs + 0.05f, zn - 0.05f, YMain, YRoof - 0.1f, Sides()); y.Wall(liner, white, true, sx, zs + 0.05f, zn - 0.05f, YMain, YRoof - 0.1f, Sides()); y.Wall(liner, white, false, zn, -sx - 0.05f, sx + 0.05f, YFore - 0.05f, YRoof - 0.1f, Pan(-sx * 0.52f, sx * 0.88f, 0.18f, 0.96f), Pan(sx * 0.52f, sx * 0.88f, 0.18f, 0.96f)); y.Wall(walnut, walnut, false, zn, cx < 0 ? cx + cw : -sx, cx < 0 ? sx : cx - cw, YMain, YFore - 0.05f); if (sx - Mathf.Abs(cx) - cw > 0.05f) y.Wall(walnut, walnut, false, zn, cx < 0 ? -sx : cx + cw, cx < 0 ? cx - cw : sx, YMain, YFore - 0.05f);
            foreach (int s in new[] { -1, 1 }) y.Rail(steel, V(cx + s * (cw + 0.03f), YMain, cz - run), V(cx + s * (cw + 0.03f), YMain, cz - 0.05f), 0.9f, 1);
            // The cabin in the bow, under the foredeck.
            float ce = L * 0.36f, bw = YachtBow(L, b); var cab = Rect.MinMaxRect(-bw, zn - run - 0.05f, bw, ce); float left = Mathf.Min(-bw, cx - cw - 0.05f), right = Mathf.Max(bw, cx + cw + 0.05f); cab = Rect.MinMaxRect(left, zn, right, ce); y.Deck(Sf("carpet", "#CBBFA8"), null, Rect.MinMaxRect(cx - cw - 0.02f, cz - run, cx + cw + 0.02f, zn + 0.02f), YLow, null, null, true); y.Deck(Sf("carpet", "#CBBFA8"), null, cab, YLow); y.Stair(Rect.MinMaxRect(cx - cw, cz - run, cx + cw, cz - 0.1f), true, YMain, YLow, walnut, false, true);
            y.Wall(liner, liner, true, cab.xMin, zn, ce, YLow, YFore - 0.06f, Port((zn + ce) / 2, 1.65f, 0.15f)); y.Wall(liner, liner, true, cab.xMax, zn, ce, YLow, YFore - 0.06f, Port((zn + ce) / 2, 1.65f, 0.15f)); y.Wall(walnut, walnut, false, ce, cab.xMin, cab.xMax, YLow, YFore - 0.06f); y.Wall(liner, walnut, false, zn, cab.xMin, cab.xMax, YLow, YMain, DoorCut(cx, cw * 2, YMain - YLow)); foreach (int s in new[] { -1, 1 }) y.Wall(walnut, walnut, true, cx + s * (cw + 0.03f), cz - run, zn, YLow, YMain - 0.05f); y.Wall(walnut, walnut, false, cz - run, cx - cw, cx + cw, YLow, YMain - 0.13f); y.Box(liner, cab.xMin, cab.xMax, YFore - 0.09f, YFore - 0.03f, zn, ce);
            // The flybridge on top, up a ladder from the cockpit on the side away from the dock.
            float lx = -e * (b - 0.8f), run2 = 1.95f; float fx = b - 0.35f; y.Deck(teak, liner, Rect.MinMaxRect(-fx, zs - 0.02f, fx, zn - 0.35f), YRoof); y.Deck(white, null, Rect.MinMaxRect(-fx, zs - 1.5f, fx, zs - 0.02f), YRoof - 0.0f, null, new[] { Rect.MinMaxRect(lx - 0.42f, zs - 1.6f, lx + 0.42f, zs) }, true, 0.12f); y.Box(white, -fx - 0.02f, fx + 0.02f, YRoof - 0.2f, YRoof - 0.02f, zn - 0.36f, zn + 0.25f);
            y.Stair(Rect.MinMaxRect(lx - 0.34f, zs - run2, lx + 0.34f, zs), true, YMain, YRoof, teak); y.Bulk(white, -fx, fx, YRoof, YRoof + 0.75f, zn - 0.5f, zn - 0.35f); foreach (int s in new[] { -1, 1 }) y.Bulk(white, s * fx, s * (fx - 0.1f), YRoof, YRoof + 0.75f, zs + 0.4f, zn - 0.4f); y.Glass.Box(Pane, V(0, YRoof + 0.98f, zn - 0.45f), V(fx * 1.9f, 0.46f, 0.02f)); y.Tube(steel, V(-fx, YRoof + 1.22f, zn - 0.45f), V(fx, YRoof + 1.22f, zn - 0.45f), 0.018f);
            void FlyRail(Vector3 p, Vector3 q) => y.Rail(steel, Vector3.Min(p, q), Vector3.Max(p, q)); if (lx - 0.44f + fx > 0.1f) FlyRail(V(-fx, YRoof, zs - 1.48f), V(lx - 0.44f, YRoof, zs - 1.48f)); if (fx - lx - 0.44f > 0.1f) FlyRail(V(lx + 0.44f, YRoof, zs - 1.48f), V(fx, YRoof, zs - 1.48f)); /* open over the stair, or your head meets it */ foreach (int s in new[] { -1, 1 }) FlyRail(V(s * fx, YRoof, zs - 1.48f), V(s * fx, YRoof, zs + 0.4f)); FlyRail(V(lx + e * 0.44f, YRoof, zs - 1.48f), V(lx + e * 0.44f, YRoof, zs - 0.05f));
            // Radar arch with its little roof, mast, dome; pillars under the overhang.
            foreach (int s in new[] { -1, 1 }) { y.Tube(white, V(s * fx * 0.95f, YRoof, zs + 0.5f), V(s * fx * 0.8f, YRoof + 2.15f, zs + 0.9f), 0.07f, 8); y.Tube(white, V(s * fx * 0.95f, YRoof + 0.7f, zn - 0.9f), V(s * fx * 0.8f, YRoof + 2.15f, zn - 1.3f), 0.04f, 7); y.Tube(steel, V(s * (fx - 0.05f), YMain, zs - 1.4f), V(s * (fx - 0.05f), YRoof - 0.1f, zs - 1.4f), 0.04f); y.Stop(s * (fx - 0.1f), s * fx, YMain, YRoof, zs - 1.45f, zs - 1.35f); }
            y.Box(white, -fx * 0.95f, fx * 0.95f, YRoof + 2.13f, YRoof + 2.22f, zs + 0.3f, zn - 0.7f); y.K.Dome(white, V(0, YRoof + 2.22f, zs + 0.9f), 0.28f, 0.26f, 14, 5); y.Tube(white, V(0.6f, YRoof + 2.2f, zs + 0.7f), V(0.6f, YRoof + 3.7f, zs + 0.5f), 0.014f, 5);
            // Rails round the foredeck, the transom with a gap to the bathing platform.
            float Edge(float z) => Half(z) - 0.06f; y.SideRail(steel, Edge, z => YFore, zn, L * 0.45f, 1, 0.95f, 1.2f); y.SideRail(steel, Edge, z => YFore, zn, L * 0.45f, -1, 0.95f, 1.2f); float tz = -L / 2 + 0.12f, tw = Half(-L / 2), gap = -e * (tw - 0.55f); y.Bulk(white, gap < 0 ? gap + 0.4f : -tw, gap < 0 ? tw : gap - 0.4f, YMain, YMain + 0.6f, tz - 0.05f, tz + 0.1f); var plat = Rect.MinMaxRect(-tw * 0.95f, -L / 2 - 1.15f, tw * 0.95f, -L / 2 + 0.06f); y.Deck(teak, white, plat, 0.42f, null, null, true, 0.14f);
            float gz = -L * 0.33f; if (plank) StepAboard(y, edge, e, Half(gz) - 0.35f, YMain, gz); y.V.Dry = Rect.MinMaxRect(Mathf.Max(cab.xMin, -b * 0.75f), cz - run, Mathf.Min(cab.xMax, b * 0.75f), ce - 0.05f); y.Say(BoatNames[seed * 5 % BoatNames.Length], e * tw * 0.12f, 0.8f, -L / 2 - 0.02f, 0, b * 1.1f, 0.2f, paint == "#1F3A5F" || paint == "#2F5F4A" || paint == "#2E7F86" ? "#F4F1EA" : "#1F3A5F");
        }

        /// Half the width of the cabin in the bow: what the hull leaves at its floor.
        static float YachtBow(float L, float b) { float z = L * 0.36f, t = z / L + 0.5f; return Mathf.Max(0.86f, HullAt(z + L * 0.11f * t * t * t, L, b, 0.9f) * 0.78f); }

        static IEnumerator YachtRooms(ShipYard y, float L, float b, int seed, int e)
        {
            float zs = -L * 0.2f, zn = L * 0.15f, sx = b - 0.68f, len = zn - zs; var walnut = Sf("boards", "#7A5236"); var stone = Sf("marble", "#EFEBE2"); var dark = Pt("#1F242A", 0.6f); string tint = new[] { "#D9D2C4", "#8FA3AE", "#C9B79A", "#5F7F8F" }[seed % 4]; var sofa = Sf("leather", tint); float cx = -e * 0.45f;
            // Along the dock side a sofa and a table, opposite the galley, the wheel forward.
            float sz0 = zs + 0.35f, sz1 = zs + len * 0.52f; y.Bulk(sofa, e * sx, e * (sx - 0.62f), YMain, YMain + 0.36f, sz0, sz1); Cushion(y, sofa, e * sx, e * (sx - 0.64f), YMain + 0.36f, sz0, sz1); y.Box(sofa, e * sx, e * (sx - 0.16f), YMain + 0.46f, YMain + 0.86f, sz0, sz1); foreach (float z in new[] { sz0 + 0.25f, sz1 - 0.25f }) y.K.Box(Sf("weave", seed % 2 == 0 ? "#2F5F8A" : "#C2703A"), V(e * (sx - 0.26f), YMain + 0.64f, z), V(0.12f, 0.36f, 0.36f), Quaternion.Euler(0, 0, e * 16), Vector2.one); y.Put("tableCoffee", e * (sx - 1.05f), YMain, (sz0 + sz1) / 2, 90, 0.95f, 0.42f, 0.45f); yield return null;
            float gx = -e * sx, ga = zs + 0.3f, gb = zn - 1.55f; y.Bulk(walnut, gx, gx + e * 0.58f, YMain, YMain + 0.86f, ga, gb); y.Box(stone, gx, gx + e * 0.62f, YMain + 0.86f, YMain + 0.9f, ga - 0.02f, gb + 0.02f); y.K.Cyl(y.Steel, V(gx + e * 0.3f, YMain + 0.9f, ga + 0.45f), 0.17f, 0.012f, 20); y.Tube(y.Steel, V(gx + e * 0.08f, YMain + 0.9f, ga + 0.45f), V(gx + e * 0.24f, YMain + 1.15f, ga + 0.45f), 0.014f, 6); if (gb - ga > 1.2f) y.Box(dark, gx + e * 0.08f, gx + e * 0.52f, YMain + 0.9f, YMain + 0.905f, gb - 0.7f, gb - 0.15f); y.Put("kitchenCoffeeMachine", gx + e * 0.25f, YMain + 0.9f, ga + 0.95f, e < 0 ? 270 : 90, 0.24f, 0.32f, 0.26f, false); for (int i = 0; i < 3; i++) y.Box(y.Steel, gx + e * 0.585f, gx + e * 0.6f, YMain + 0.3f + i * 0.2f, YMain + 0.315f + i * 0.2f, ga + 0.15f, gb - 0.15f); yield return null;
            float hx = e * (sx - 0.62f); y.Bulk(walnut, hx - 0.55f, hx + 0.55f, YMain, YMain + 0.92f, zn - 0.62f, zn - 0.08f); y.K.Box(dark, V(hx, YMain + 1.0f, zn - 0.32f), V(1.08f, 0.05f, 0.5f), Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) y.K.Box(Shapes.Glow(Shapes.Hex(s < 0 ? "#6FC3F0" : "#58E08A")), V(hx + s * 0.28f, YMain + 1.035f, zn - 0.33f), V(0.42f, 0.02f, 0.26f), Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); BoatWheel(y, V(hx, YMain + 0.92f, zn - 0.7f), 0.2f, dark, y.Steel, 20); y.K.Cyl(y.Steel, V(hx, YMain, zn - 1.25f), 0.05f, 0.55f, 12); y.Box(sofa, hx - 0.26f, hx + 0.26f, YMain + 0.55f, YMain + 0.68f, zn - 1.48f, zn - 1.02f); y.Box(sofa, hx - 0.25f, hx + 0.25f, YMain + 0.66f, YMain + 1.2f, zn - 1.55f, zn - 1.46f); y.Stop(hx - 0.26f, hx + 0.26f, YMain, YMain + 1.2f, zn - 1.52f, zn - 1.04f); y.Lamp(0, YRoof - 0.14f, zs + len * 0.4f, 6, 1.7f, "#FFE4BC"); yield return null;
            // The berth in the bow.
            float ce = L * 0.36f, bed = Mathf.Min(1.95f, ce - zn - 0.62f), bw = YachtBow(L, b) - 0.05f; y.Bulk(walnut, -bw, bw, YLow, YLow + 0.4f, ce - bed, ce - 0.06f); y.Box(Sf("weave", "#F2EEE4"), -bw + 0.03f, bw - 0.03f, YLow + 0.4f, YLow + 0.58f, ce - bed + 0.02f, ce - 0.08f); y.Box(Sf("weave", seed % 2 == 0 ? "#3F6684" : "#9A5A46"), -bw + 0.01f, bw - 0.01f, YLow + 0.56f, YLow + 0.62f, ce - bed, ce - bed + bed * 0.55f); foreach (int s in new[] { -1, 1 }) { y.K.Box(Sf("weave", "#FBF8F0"), V(s * bw * 0.48f, YLow + 0.66f, ce - 0.34f), V(bw * 0.78f, 0.14f, 0.36f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); y.K.Dome(Shapes.Glow(Shapes.Hex("#FFDFA0")), V(s * bw * 0.85f, YLow + 1.15f, ce - 0.12f), 0.06f, 0.1f, 8, 3); } y.Lamp(cx * 0.5f, YFore - 0.1f, zn + 0.35f, 4.5f, 1.4f, "#FFDDAA"); yield return null;
            if (len > 6)
            {
                // Room for more: a dining table inside, a desk, a wardrobe and a shower below.
                float tz = sz1 + 0.95f; y.Put("table", e * (sx - 0.85f), YMain, tz, 90, 1.3f, 0.75f, 0.8f); foreach (float d in new[] { -0.4f, 0.4f }) y.Put("chairCushion", e * (sx - 1.5f), YMain, tz + d, e < 0 ? 270 : 90, 0.45f, 0.9f, 0.45f, false); y.Put("televisionModern", gx + e * 0.12f, YMain + 1.1f, ga + 1.6f, e < 0 ? 90 : 270, 0.9f, 0.55f, 0.08f, false);
                float cb = Mathf.Max(bw, 0.86f); y.Put("bookcaseClosed", -cb + 0.32f, YLow, zn + 1.45f, 270, 0.9f, 1.8f, 0.45f); y.Put("shower", cb - 0.5f, YLow, zn + 1.0f, 90, 0.85f, 1.95f, 0.85f); { var sh = y.Use("shower", "Shower", V(cb - 0.5f, YLow + 1, zn + 1.0f), V(0.9f, 1.9f, 0.9f), V(cb - 1.3f, YLow, zn + 1.0f), 90); sh.Add(new Act { Name = "Shower", Minutes = 15, Main = Need.Hygiene, Gain = 300, Anim = "idle", Done = "Fresh water, warm and quick." }); } yield return null;
                y.Put("hotTub", 0, YRoof, zs + 1.6f, 0, 1.9f, 0.8f, 1.9f); var tub = y.Use("tub", "Hot tub", V(0, YRoof + 0.5f, zs + 1.6f), V(1.9f, 0.9f, 1.9f), V(-e * 0.3f, YRoof, zs + 0.35f), 0); tub.Add(new Act { Name = "Soak and watch the harbor", Minutes = 40, Main = Need.Hygiene, Gain = 90, Also = new[] { (Need.Fun, 40f), (Need.Energy, 20f) }, Line = "Bubbles, gulls, sun." }); yield return null;
                // The long deck aft: a table for four under a parasol, loungers in the sun, plants by the door.
                if (L > 20)
                {
                    float dz = -L * 0.35f, lz = -L / 2 + 1.7f; y.Put("homeRug", 0, YMain + 0.012f, dz, 0, 2.8f, 0.02f, 2.8f, false); y.Put("tableRound", 0, YMain, dz, 0, 1.2f, 0.75f, 1.2f); y.Put("parasol", 0, YMain + 0.02f, dz, 0, 2.5f, 2.5f, 2.5f, false); for (int i = 0; i < 4; i++) { float a = i * 90; var o = Quaternion.Euler(0, a, 0) * Vector3.forward * 0.95f; y.Put("chairCushion", o.x, YMain, dz + o.z, a, 0.48f, 0.9f, 0.48f, false); }
                    foreach (int s in new[] { -1, 1 }) { y.Put("sunLounger", s * 1.15f, YMain, lz, 180, 0.7f, 0.75f, 1.9f); if (s == e) y.Put("pottedPlant", s * (sx - 0.35f), YMain, zs - 0.4f, 0, 0.45f, 0.9f, 0.45f); } y.Put("sideTable", 0, YMain, lz + 0.3f, 0, 0.45f, 0.5f, 0.45f); yield return null;
                    var sun = y.Use("lounger", "Sun lounger", V(e * 1.15f, YMain + 0.4f, lz), V(0.8f, 0.8f, 1.9f), V(e * 1.15f, YMain, lz + 1.3f), 180, YMain + 0.42f, V(e * 1.15f, 0, lz), 0); sun.Add(new Act { Name = "Lie in the sun", Minutes = 40, Pose = Pose.Lie, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, 40f) }, Line = "Factor fifty and no plans." }); yield return null;
                }
            }
            // On the flybridge: a second wheel, a corner sofa and a sunpad.
            float fx = b - 0.45f, fy = YRoof; y.Bulk(Pt("#F2EFE7", 0.5f), -e * fx * 0.1f - 0.45f, -e * fx * 0.1f + 0.45f, fy, fy + 0.85f, zn - 1.0f, zn - 0.5f); BoatWheel(y, V(-e * fx * 0.1f, fy + 0.92f, zn - 1.08f), 0.19f, dark, y.Steel, 20); y.Bulk(sofa, e * fx, e * (fx - 0.55f), fy, fy + 0.42f, zs + 0.5f, zn - 1.1f); y.Box(sofa, e * fx, e * (fx - 0.12f), fy + 0.42f, fy + 0.8f, zs + 0.5f, zn - 1.1f); yield return null;
            var s1 = y.Use("sofa", "Saloon sofa", V(e * (sx - 0.3f), YMain + 0.5f, (sz0 + sz1) / 2), V(0.7f, 0.9f, sz1 - sz0), V(0, YMain, sz0 + 0.15f), e < 0 ? 270 : 90, YMain + 0.44f, V(e * (sx - 0.36f), 0, (sz0 + sz1) / 2), e < 0 ? 90 : 270); s1.Add(new Act { Name = "Kick back on the sofa", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 70, Line = "So this is what the other half does all day." });
            var g1 = y.Use("galley", "Galley", V(gx + e * 0.3f, YMain + 1.0f, ga + 0.7f), V(0.7f, 0.8f, 1.3f), V(gx + e * 0.98f, YMain, ga + 0.6f), e < 0 ? 90 : 270); g1.Add(new Act { Name = "Make a coffee", Minutes = 6, Main = Need.Energy, Gain = 260, Prop = "mug", Line = "The machine has more buttons than the boat." }); g1.Add(new Act { Name = "Raid the snack drawer", Minutes = 5, Main = Need.Hunger, Gain = 260, Prop = "plate", Line = "Olives. Obviously." });
            var b1 = y.Use("berth", "Bow cabin", V(0, YLow + 0.6f, ce - bed / 2), V(bw * 2, 0.7f, bed), V(cx * 0.6f, YLow, zn + 0.32f), 0, YLow + 0.56f, V(0, 0, ce - bed / 2), 180); b1.Add(new Act { Name = "Nap in the bow cabin", Minutes = 90, Main = Need.Energy, Gain = 16, Pose = Pose.Lie, Asleep = true, Line = "Every wave says shhh." });
            var h1 = y.Use("fly", "Flybridge wheel", V(-e * fx * 0.1f, fy + 0.95f, zn - 0.95f), V(0.9f, 0.7f, 0.6f), V(-e * fx * 0.1f, fy, zn - 1.55f), 0); h1.Add(new Act { Name = "Play captain", Minutes = 8, Main = Need.Fun, Gain = 260, Line = "Set a course for lunch!" }); yield return null;
            if (seed % 3 == 0 && !y.S.Follows) y.Hand(seed % 2 == 0 ? "Casual2_Female" : "Casual2_Male", seed, e * (fx - 0.3f), fy, zs + 1.2f, e < 0 ? 90 : 270, true, Gesture.Kind.None, null, 0.46f); yield return null;
            yield return y.Up("Saloon");
        }

        // ---------- Open boats ----------

        static void OpenShell(ShipYard y, int kind, float L, float b, string paint, int seed, int e, float edge, bool plank)
        {
            bool fish = kind == 2; float free = fish ? 0.92f : 0.74f, low = fish ? 0.42f : 0.22f; var side = fish ? Pt(paint, 0.65f) : Pt("#7A3F22", 0.8f); var white = Pt("#F6F4EC", 0.6f); var teak = Sf("planks", fish ? "#D9CDB4" : "#9A5A32"); var steel = y.Steel; float Half(float z) => HullAt(z, L, b, fish ? 0.92f : 0.78f); float Top(float z) { float t = z / L + 0.5f; return free + (fish ? 0.3f : 0.16f) * t * t * t; }
            y.Hull(Pt(fish ? "#23303B" : "#F2EEE2", 0.4f), fish ? white : null, side, fish ? white : steel, -L / 2, L / 2, Half, z => Half(z) * 0.9f, Top, L * 0.09f, 0.42f, null, null, 18);
            var well = Rect.MinMaxRect(-b * 0.74f, -L * 0.42f, b * 0.74f, L * (fish ? 0.26f : 0.1f)); y.Deck(fish ? white : teak, null, Rect.MinMaxRect(-b, -L / 2, b, L * 0.46f), free, z => Half(z) - 0.03f, new[] { well }); Well(y, teak, fish ? white : Pt("#7A3F22", 0.6f), well, low, free);
            if (fish)
            {
                // The console with its windshield, the T-top with rods in their holders, outboards.
                float cz = L * 0.02f; y.Bulk(white, -0.45f, 0.45f, low, low + 1.05f, cz, cz + 0.7f); y.Glass.Box(Pane, V(0, low + 1.35f, cz + 0.55f), V(0.86f, 0.55f, 0.02f), Quaternion.Euler(-16, 0, 0), Vector2.one); y.K.Box(Pt("#1F2328", 0.6f), V(0, low + 1.08f, cz + 0.15f), V(0.8f, 0.04f, 0.36f), Quaternion.Euler(-26, 0, 0), Vector2.one, true, true); y.K.Box(Shapes.Glow(Shapes.Hex("#6FC3F0")), V(0.16f, low + 1.115f, cz + 0.15f), V(0.34f, 0.01f, 0.22f), Quaternion.Euler(-26, 0, 0), Vector2.one, true, true); BoatWheel(y, V(-0.16f, low + 0.95f, cz - 0.1f), 0.19f, Pt("#1F2328", 0.6f), steel, 24);
                foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { cz - 1.0f, cz + 0.75f }) { y.Tube(steel, V(s * 0.72f, low, z), V(s * 0.66f, low + 2.15f, z), 0.03f); y.Stop(s * 0.69f, s * 0.75f, low, low + 2.1f, z - 0.03f, z + 0.03f); } y.K.Box(Sf("weave", seed % 2 == 0 ? "#2F7F86" : "#F4F1E8"), V(0, low + 2.2f, cz - 0.12f), V(1.75f, 0.08f, 2.1f), Quaternion.identity, Vector2.one, true, true); for (int i = 0; i < 4; i++) y.K.Tube(Pt("#2B2E33"), V(-0.6f + i * 0.4f, low + 2.1f, cz - 1.1f), V(-0.7f + i * 0.46f, low + 3.8f, cz - 1.7f), 0.016f, 4, false);
                foreach (int s in new[] { -1, 1 }) { var black = Pt("#1F2328", 0.6f); y.Box(black, s * 0.4f - 0.2f, s * 0.4f + 0.2f, 0.6f, 1.4f, -L / 2 - 0.62f, -L / 2 - 0.1f); y.Box(black, s * 0.4f - 0.08f, s * 0.4f + 0.08f, -0.5f, 0.6f, -L / 2 - 0.45f, -L / 2 - 0.2f); }
            }
            else { y.Glass.Box(Pane, V(0, free + 0.24f, L * 0.11f), V(b * 1.45f, 0.42f, 0.02f), Quaternion.Euler(-24, 0, 0), Vector2.one); y.Tube(steel, V(-b * 0.72f, free + 0.44f, L * 0.11f - 0.09f), V(b * 0.72f, free + 0.44f, L * 0.11f - 0.09f), 0.02f); y.Tube(steel, V(0, Top(L * 0.4f), L * 0.2f), V(0, Top(L * 0.45f) + 0.02f, L * 0.44f), 0.02f, 6); }
            float gz = -L * 0.3f; if (plank) StepAboard(y, edge, e, Half(gz) - 0.18f, free, gz); y.Say(BoatNames[seed * 7 % BoatNames.Length], 0, free * 0.7f, -L / 2 - 0.02f, 0, b * 1.1f, 0.17f, "#F4F1EA");
        }
        static IEnumerator OpenRooms(ShipYard y, int kind, float L, float b, int seed)
        {
            bool fish = kind == 2; float low = fish ? 0.42f : 0.22f; var hide = Sf("leather", fish ? "#EFEBE0" : "#C9402E"); if (fish)
            {
                float cz = L * 0.02f; y.Bulk(hide, -0.45f, 0.45f, low, low + 0.5f, cz - 1.05f, cz - 0.62f); y.Box(hide, -0.45f, 0.45f, low + 0.5f, low + 0.95f, cz - 1.1f, cz - 1.0f); y.Bulk(Pt("#F6F4EC", 0.5f), -0.42f, 0.42f, low, low + 0.45f, -L * 0.41f, -L * 0.41f + 0.5f); y.Box(Pt("#2F6FB5", 0.5f), -0.44f, 0.44f, low + 0.45f, low + 0.51f, -L * 0.41f - 0.02f, -L * 0.41f + 0.52f); y.K.Cyl(Pt("#F2F0E8", 0.4f), V(b * 0.5f, low, -L * 0.2f), 0.16f, 0.36f, 14, false, 0.5f, 0.19f); yield return null;
                var f = y.Use("fish", "Rod holder", V(-0.3f, low + 1.2f, -L * 0.36f), V(1.2f, 1.2f, 0.6f), V(0, low, -L * 0.26f), 180); f.Add(new Act { Name = "Drop a line off the back", Minutes = 45, Main = Need.Fun, Gain = 60, Line = "Something's nibbling. Or it's the dock.", Done = "Two small ones and a boot. Back they go." }); var wh = y.Use("fly", "The wheel", V(-0.16f, low + 1, cz), V(0.7f, 0.7f, 0.5f), V(-0.16f, low, cz - 0.35f), 0); wh.Add(new Act { Name = "Play captain", Minutes = 8, Main = Need.Fun, Gain = 260, Line = "Full throttle! In my head." });
            }
            else
            {
                foreach (float z in new[] { -L * 0.03f, -L * 0.24f }) { y.Bulk(hide, -b * 0.7f, b * 0.7f, low, low + 0.36f, z - 0.45f, z); for (int i = 0; i < 6; i++) y.Box(hide, -b * 0.7f + i * b * 0.234f, -b * 0.7f + (i + 0.92f) * b * 0.234f, low + 0.36f, low + 0.43f, z - 0.45f, z); y.Box(hide, -b * 0.7f, b * 0.7f, low + 0.36f, low + 0.8f, z - 0.56f, z - 0.45f); } BoatWheel(y, V(-b * 0.36f, 0.86f, L * 0.06f), 0.2f, Pt("#F4F1E8", 0.6f), y.Steel, 28); yield return null;
                var s = y.Use("seat", "Red leather seat", V(0, low + 0.5f, -L * 0.03f - 0.25f), V(b * 1.4f, 0.8f, 0.6f), V(b * 0.4f, low, L * 0.04f), 180, low + 0.42f, V(-b * 0.36f, 0, -L * 0.03f - 0.24f), 0); s.Add(new Act { Name = "Sit at the wheel", Minutes = 12, Pose = Pose.Sit, Main = Need.Fun, Gain = 160, Line = "Varnish, chrome, and not a cloud." });
            }
            yield return y.Up("Seats");
        }

        /// What you only see close to: rails, fenders, ropes, a life ring, bathing ladder.
        static IEnumerator BoatDeck(ShipYard y, int kind, float L, float b, int seed, int e)
        {
            float free = kind == 0 ? SailDeck : kind == 1 ? YMain + 0.2f : kind == 2 ? 0.92f : 0.74f; var steel = y.Steel; var rope = Pt("#D9C59A"); float Half(float z) => HullAt(z, L, b, kind == 0 ? 0.7f : 0.9f);
            for (int i = 0; i < 3; i++) { float z = -L * 0.2f + i * L * 0.2f, x = e * (Half(z) + 0.11f); y.Tube(Pt("#F2F0E8", 0.5f), V(x, free - 0.7f, z), V(x, free - 0.15f, z), 0.11f, 10); y.K.Dome(Pt("#2F5F9A", 0.5f), V(x, free - 0.16f, z), 0.1f, 0.07f, 10, 3); y.K.Tube(rope, V(x, free - 0.1f, z), V(e * (Half(z) - 0.04f), free + 0.1f, z), 0.012f, 4, false); }
            if (e == 0) e = 1; else foreach (float t in new[] { -0.46f, 0.34f }) { Vector3 p = V(e * Half(t * L) * 0.9f, free + 0.1f, t * L), q = V(e * (y.V.Quay > 0 ? y.V.Quay + 0.2f : b + 0.7f), y.V.Shore - y.V.Origin.y + 0.08f, (t + (t < 0 ? 0.06f : -0.04f)) * L); for (int i = 0; i < 5; i++) { Vector3 R(float u) => Vector3.Lerp(p, q, u) + Vector3.down * 0.5f * u * (1 - u); y.K.Tube(rope, R(i / 5f), R((i + 1) / 5f), 0.018f, 5, false); } y.Box(steel, e * Half(t * L) * 0.9f - 0.04f, e * Half(t * L) * 0.9f + 0.04f, free, free + 0.08f, t * L - 0.14f, t * L + 0.14f); }
            if (kind == 0) foreach (int s in new[] { -1, 1 }) { float gz = -L * 0.3f; y.SideRail(steel, z => Half(z) - 0.06f, z => free, -L * 0.48f, gz - 0.5f, s, 0.66f, 0.9f); if (s == e) y.SideRail(steel, z => Half(z) - 0.06f, z => free, gz + 0.5f, L * 0.44f, s, 0.66f, 1.6f); else y.SideRail(steel, z => Half(z) - 0.06f, z => free, gz - 0.5f, L * 0.44f, s, 0.66f, 1.6f); }
            for (int i = 0; i < 4; i++) y.K.Ring(rope, V(-e * b * 0.4f, (kind == 1 ? YFore : free) + 0.03f + i * 0.03f, L * 0.36f), 0.19f - i * 0.025f, 0.035f, 14);
            if (kind == 0) { float wz = -L * 0.36f; y.K.Cyl(Pt("#F6F4EC", 0.6f), V(0, SailWell, wz), 0.09f, 0.75f, 12); BoatWheel(y, V(0, SailWell + 0.85f, wz - 0.12f), 0.36f, steel, steel); y.K.Dome(Pt("#1F2328", 0.8f), V(0, SailWell + 0.75f, wz), 0.1f, 0.1f, 12, 4); y.Stop(-0.12f, 0.12f, SailWell, SailWell + 1.1f, wz - 0.1f, wz + 0.1f); var cloth = Sf("weave", "#F2EEE2"); foreach (int s in new[] { -1, 1 }) Cushion(y, cloth, s * b * 0.45f, s * b * 0.78f, SailDeck, -L * 0.29f + 0.55f, -L * 0.16f); }
            if (kind == 1) { float zs = -L * 0.2f; var sofa = Sf("weave", "#E9E2D2"); float a = -L / 2 + 0.3f; y.Bulk(sofa, -b * 0.2f, e * b * 0.62f, YMain, YMain + 0.42f, a, a + 0.55f); y.Put("table", e * b * 0.18f, YMain, a + 1.0f, 0, 0.9f, 0.6f, 0.5f); foreach (int s in new[] { -1, 1 }) y.Tube(steel, V(s * 0.25f, 0.42f, -L / 2 - 1.15f), V(s * 0.25f, -0.7f, -L / 2 - 1.2f), 0.02f, 6); y.Box(sofa, -b * 0.55f, b * 0.55f, YFore + 0.02f, YFore + 0.18f, L * 0.24f, L * 0.24f + 1.7f); y.Box(sofa, -b * 0.55f, b * 0.55f, YFore + 0.18f, YFore + 0.3f, L * 0.24f, L * 0.24f + 0.3f); }
            yield return y.Up("Boat trim");
        }
    }
}
