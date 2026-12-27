using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The railway from Rome to Venice: 4 km of double track, out of Roma Termini over a stone viaduct, round the
    /// wine hills and across the lagoon, and the two stations at its ends. Everything in local meters. How trains run
    /// is EuroRail.cs, what the viaduct looks like is TownEuroRail.cs, getting on is LifeEuroTrain.cs.
    public static partial class Aurelia
    {
        const float RailZ = -677, RailBend = 150, RailUp = 1345, RailDown = 1680.35f, RailTurn = 820, RomeGap = 11.35f, VeniceGap = 5.65f;
        /// A stone gallery over the viaduct: here a train to another city goes dark, and comes out in the country beyond.
        const float GalleryAt = 1350, GalleryLong = 176;
        const float StairZ = -656, PlatS = 750, PlatE = 1050, WalkW = 904, WalkE = 912, VenN = -640, VenS = -800;
        static readonly Rect LineStrip = Rect.MinMaxRect(1664, -835, 1697, -622), LineSquare = Rect.MinMaxRect(1697, -862, 1800.4f, -738);

        /// Lays the line out before anything else is built, so nothing gets in its way.
        static void PlanRail()
        {
            var p = new List<Vector2> { new Vector2(757, RailZ) };
            void Arc(float cx, float cz, float r, float a0, float a1) { int n = Mathf.CeilToInt(Mathf.Abs(a1 - a0) * r / 4); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n); p.Add(new Vector2(cx + r * Mathf.Cos(a), cz + r * Mathf.Sin(a))); } }
            float turn = (RailDown - RailUp) / 2; Arc(RailUp - RailBend, RailZ + RailBend, RailBend, -Mathf.PI / 2, 0); Arc(RailUp + turn, RailTurn, turn, Mathf.PI, 0); p.Add(new Vector2(RailDown, VenS));
            float bend = 1195 - 757, up = bend + RailBend * Mathf.PI / 2, over = up + RailTurn - (RailZ + RailBend), down = over + turn * Mathf.PI, end = down + RailTurn - VenS;
            // How high it runs: up out of the yard, over the road at -300, high past the hills, low over the causeway.
            var high = new[] { (0f, 0f), (345f, 0f), (up + 227, 7.4f), (over - 320, 10f), (down + 120, 25f), (down + 240, 25f), (down + 1120, 7.6f), (end - 222, 0f), (end, 0f) };
            float Raw(float s) { s = Mathf.Clamp(s, 0, end); for (int i = 0; i + 1 < high.Length; i++) if (s <= high[i + 1].Item1) return Mathf.Lerp(high[i].Item2, high[i + 1].Item2, (s - high[i].Item1) / (high[i + 1].Item1 - high[i].Item1)); return 0; }
            float Y(float s) { float y = 0; for (int i = -4; i <= 4; i++) y += Raw(s + i * 10); return y / 9; }
            var pts = new List<Vector3>(); float gone = 0;
            for (int i = 0; i + 1 < p.Count; i++) { float len = (p[i + 1] - p[i]).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 8)); for (int j = 0; j < n; j++) { var q = Vector2.Lerp(p[i], p[i + 1], j / (float)n); pts.Add(P(q.x, Y(gone + len * j / n), q.y)); } gone += len; }
            pts.Add(P(p[p.Count - 1].x, 0, p[p.Count - 1].y));
            float Half(float s) => s < 600 ? Mathf.SmoothStep(RomeGap, 2.3f, Mathf.InverseLerp(311, 425, s)) : Mathf.SmoothStep(2.3f, VeniceGap, Mathf.InverseLerp(end - 290, end - 200, s));
            float Most(float s) => s > bend - 60 && s < up + 60 ? 35 : s > over - 60 && s < down + 60 ? 44 : 64;
            float first = 8 + EuroRail.TrainLength / 2, last = end - 6 - EuroRail.TrainLength / 2;
            var r = L.Line = new EuroRail(pts, Half, Most, first, last) { Fare = 54, RealMinutes = 192 };
            r.Stops[0] = new EuroRail.Stop { City = "Rome", Name = "Roma Termini", Sign = "ROMA TERMINI", Middle = first, Front = P(900, -600), FrontYaw = 180, Track = P(908, -658) }; r.Stops[0].Side[0] = -1; r.Stops[0].Side[1] = 1;
            r.Stops[1] = new EuroRail.Stop { City = "Venice", Name = "Venezia Santa Lucia", Sign = "VENEZIA S. LUCIA", Middle = last, Front = P(1742, -818), FrontYaw = 180, Track = P(RailDown, -806) }; r.Stops[1].Side[0] = 1; r.Stops[1].Side[1] = -1;
            r.Veil = GalleryAt; r.Goes[0].AddRange(EuroNet.From("Rome")); r.Goes[1].AddRange(EuroNet.From("Venice"));
            r.Stops[0].Boards.Add((P(900, 10.3f, -636.35f), 0, 1)); r.Stops[0].Boards.Add((P(900, 4.4f, -655.6f), 0, 0.42f)); r.Stops[1].Boards.Add((P(1700.45f, 6.6f, -836), 90, 0.6f)); r.Stops[1].Boards.Add((P(RailDown, 4.4f, -794.5f), 180, 0.42f));
            for (int t = 0; t < 2; t++) { r.Stops[0].Places.Add(P(t == 0 ? 880 : 885, t == 0 ? -660 : -694)); r.Stops[1].Places.Add(P(t == 0 ? 1682 : 1678.6f, -770)); }
            // Keep everything else off the line until the country stands: the yard and a strip 9 m either side.
            L.Keep = q => { float x = q.x - L.Origin.x, z = q.y - L.Origin.y; if (x < 1040 || x > 1700 || z < -850 || z > 1010) return false; return r.Off(q, out float s) < r.Half(s) + 6.5f; };
            L.Dry.Add(L.R(LineStrip.xMin, LineStrip.yMin, LineStrip.xMax, LineStrip.yMax)); L.Dry.Add(L.R(LineSquare.xMin, LineSquare.yMin, LineSquare.xMax, LineSquare.yMax));
            var yard = Shapes.Hex("#CFD3D9"); L.Map.Add((L.R(750, -797, 1097, -606), yard, 2)); L.Map.Add((L.R(LineSquare.xMin, LineSquare.yMin, LineSquare.xMax, LineSquare.yMax), Shapes.Hex("#EADFCB"), 2));
        }

        /// The ground where platforms stand up out of it, with the slopes that lead onto them.
        static float RailGround(float x, float z)
        {
            const float up = EuroRail.PlatformY;
            if (x > 746 && x < 1054 && z < -652 && z > -767)
            {
                float ends = Mathf.Min(Mathf.InverseLerp(746.5f, PlatS, x), Mathf.InverseLerp(1053.5f, PlatE, x));
                if (z > StairZ) return Mathf.Min(ends, Mathf.InverseLerp(-653, StairZ, z)) * up;
                bool cross = x > WalkW && x < WalkE;
                if (cross && z < -661 && z > -693) return Mathf.Lerp(up, 0.27f, Mathf.Min(Mathf.InverseLerp(-661, -664, z), Mathf.InverseLerp(-693, -690, z)));
                for (int p = 0; p < 4; p++) if (Mathf.Abs(z + 660 + p * 34) < 4) return ends * up;
                return 0;
            }
            if (x > 1676.35f && x < 1684.35f && z > -804 && z < -636) return Mathf.Min(Mathf.InverseLerp(-803.5f, VenS, z), Mathf.InverseLerp(-636.5f, VenN, z)) * up;
            return 0;
        }

        static void B(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one * 0.5f, true, under);

        /// Standing behind a counter or waiting on a platform.
        static void Someone(float x, float y, float z, float yaw, string model, int look, bool sit = false)
        {
            var at = P(x, y, z); var a = Avatar.Spawn(L.Tile(at), model, 1 + look % 4, look % 6, look * 3 % 8, look % 5, "Person"); a.transform.position = sit ? at + Vector3.up * Sim.SitLift : at; a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
        }

        /// The line itself: viaduct, tracks, gates.
        static IEnumerator Railway()
        {
            var r = L.Line; float end = r.Length; bool Lagoon(float x, float z) => x > 1402 && z < 400 && !LineStrip.Contains(new Vector2(x, z)) && !LineSquare.Contains(new Vector2(x, z));
            float S(float x, float z) { r.Off(new Vector2(L.Origin.x + x, L.Origin.y + z), out float s); return s; }
            Town.EuroLineBed(L, r, K, 0, 305); yield return null;
            yield return Town.EuroViaduct(L, r, K, 305, end - 182, new[] { S(RailUp, -300), S(RailUp, 600), S(RailDown, 600), S(RailDown, -300) }, (x, z) => Lagoon(x, z) ? Town.OceanY - 2 : Height(x, z), EuroTex.Stone("#CDBB98"), travertine);
            Town.EuroGallery(L, r, K, GalleryAt - GalleryLong / 2, GalleryAt + GalleryLong / 2, EuroTex.Stone("#CDBB98"), travertine, EuroTex.RoofTile()); yield return null;
            Town.EuroLineBed(L, r, K, end - 182, end);
            yield return Abroad.FlushKits(L, kits, "Aurelia");
        }

        // ---------- Roma Termini ----------

        /// A platform along x with its edges, its slopes at the ends, a roof on iron pillars, benches and signs.
        static void Platform(Kit k, float z, int number, Material floor, Material canopy)
        {
            const float up = EuroRail.PlatformY; var yellow = Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f); bool cross = number < 3;
            foreach (var (x0, x1) in cross ? new[] { (PlatS, WalkW), (WalkE, PlatE) } : new[] { (PlatS, PlatE) }) { B(k, floor, x0, x1, 0, up, z - 4, z + 4, false); foreach (int e in new[] { -1, 1 }) { B(k, travertine, x0, x1, up - 0.02f, up + 0.012f, z + e * 3.75f - 0.25f, z + e * 3.75f + 0.25f, false); B(k, yellow, x0, x1, up, up + 0.016f, z + e * 3.1f - 0.08f, z + e * 3.1f + 0.08f, false); } }
            if (cross)
            {
                // The way across the tracks: the platform slopes down to it on the side the train stops.
                float e = number == 1 ? -1 : 1, edge = z + e * 4, flat = z + e; var low = number == 1 ? 0.27f : 0.27f; B(k, floor, WalkW, WalkE, 0, up, Mathf.Min(z - e * 4, flat), Mathf.Max(z - e * 4, flat), false);
                Vector3 a = P(WalkW, up, flat), b = P(WalkE, up, flat), c = P(WalkE, low, edge), d = P(WalkW, low, edge); if (e < 0) k.Face(floor, d, a, b, c, Vector2.one * 0.2f); else k.Face(floor, a, d, c, b, Vector2.one * 0.2f);
            }
            k.Face(floor, P(746.5f, 0.02f, z - 4), P(746.5f, 0.02f, z + 4), P(PlatS, up, z + 4), P(PlatS, up, z - 4), Vector2.one * 0.2f); k.Face(floor, P(PlatE, up, z - 4), P(PlatE, up, z + 4), P(1053.5f, 0.02f, z + 4), P(1053.5f, 0.02f, z - 4), Vector2.one * 0.2f);
            foreach (int e in new[] { -1, 1 }) { k.Tri(floor, P(746.5f, 0, z + e * 4), P(PlatS, up, z + e * 4), P(PlatS, 0, z + e * 4), Vector2.zero, Vector2.one, Vector2.right); k.Tri(floor, P(PlatS, 0, z + e * 4), P(PlatS, up, z + e * 4), P(746.5f, 0, z + e * 4), Vector2.zero, Vector2.one, Vector2.right); }
            k.Gable(canopy, canopy, P(900, 5.9f, z), 300, 9, 0.9f, 0, 0.3f, 0.2f); var glow = Shapes.Glow(Shapes.Hex("#FFF1D6"));
            for (int c = 0; c < 20; c++)
            {
                float x = 757 + c * 15; var at = P(x, up, z); k.Cyl(steel, at, 0.24f, 0.3f, 8); k.Cyl(steel, at, 0.13f, 5.2f, 8, false); foreach (int e in new[] { -1, 1 }) k.Tube(steel, at + Vector3.up * 3.9f, at + new Vector3(0, 5.25f, e * 3.6f), 0.06f, 5); Solid(x - 0.24f, z - 0.24f, x + 0.24f, z + 0.24f);
                if (c % 3 == 1) { Town.EuroBenchAt(L, at + new Vector3(4, 0, 0), 0, false); Solid(x + 3.1f, z - 0.35f, x + 4.9f, z + 0.35f); } if (c % 2 == 0) B(k, glow, x + 3, x + 6, 5.45f, 5.52f, z - 0.12f, z + 0.12f);
                if (c % 5 == 2) { B(k, Shapes.Mat(Shapes.Hex("#1F4E8C"), 0.5f), x - 7.6f, x - 4.4f, 3.7f, 4.4f, z - 0.06f, z + 0.06f); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(x - 6 + e * 1.4f, 4.4f, z), P(x - 6 + e * 1.4f, 5.9f, z), 0.025f, 5, false); Jet.Letters(L.Tile(at), L.Tile(at).InverseTransformPoint(P(x - 6, 4.05f, z + e * 0.075f)), e > 0 ? 0 : 180, number + "   ROMA TERMINI", "#F6F7F9", 2.9f, 0.36f); } }
            }
        }

        /// The hall you walk through from the street to the trains, open at both ends.
        static void TerminiHall(Kit k, Material face, Material shade)
        {
            const float x0 = 840, x1 = 960, z0 = -636.5f, z1 = -610, top = 13; var plaster = Shapes.Mat(Shapes.Hex("#EFE4CF"), 0.15f); var floor = EuroTex.Slabs("#E4DAC6"); var line = EuroTex.Slabs("#8C5A44"); var red = Shapes.Mat(Shapes.Hex("#8E2A2A"), 0.35f); var oak = Look.Wood("#5E3B24"); var brass = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f); var warm = Shapes.Glow(Shapes.Hex("#FFE9C4")); var glow = Shapes.Glow(Shapes.Hex("#FFF4DF"));
            // The wings either side of it stay as they were; the hall itself has walls, a coffered ceiling and a glass strip along its middle.
            foreach (var (a, b) in new[] { (750.5f, x0), (x1, 1049.5f) }) k.Block(face, P((a + b) / 2, 0, -624.4f), new Vector3(b - a, 15, 27.2f), 0, 0.5f);
            B(k, face, x0, x1, 14.2f, 15, -638, -610.8f); for (int i = 0; i <= 20; i++) B(k, plaster, x0 + i * 6 - 0.3f, x0 + i * 6 + 0.3f, top - 0.5f, 14.2f, z0, z1); foreach (float z in new[] { -636.2f, -631, -627, -620, -616, -610.4f }) B(k, plaster, x0, x1, top - 0.35f, 14.2f, z - 0.3f, z + 0.3f); B(k, plaster, x0, x1, 14, 14.2f, z0, z1); B(k, glow, x0 + 1, x1 - 1, 13.9f, 14, -626.5f, -620.5f);
            // The street side inside, and the wall to the platforms.
            B(k, plaster, x0, 882, 0, top + 1, -610.5f, -609.9f); B(k, plaster, 918, x1, 0, top + 1, -610.5f, -609.9f); B(k, plaster, 882, 918, 7.55f, top + 1, -610.5f, -609.4f);
            foreach (var (a, b) in new[] { (x0, 882f), (918f, x1) }) { B(k, face, a, b, 0, 15, -638, -637.2f); B(k, plaster, a, b, 0, top + 1, -637.2f, z0); } B(k, face, 882, 918, 7.55f, 15, -638, -637.2f); B(k, plaster, 882, 918, 7.55f, top + 1, -637.2f, z0); Town.EuroArches(k, face, P(882, 0, -638), P(918, 0, -638), 7.6f, 6, 0.7f, 4, 1, 1.5f, null, travertine, true);
            for (int j = 0; j <= 6; j++) { float x = 882 + j * 6; Solid(x - 0.9f, -638, x + 0.9f, z0); Solid(x - 1.02f, -610.4f, x + 1.02f, -607); }
            Solid(x0, -638, 882, z0); Solid(918, -638, x1, z0); Solid(x0, -610.5f, 882, -609.4f); Solid(918, -610.5f, x1, -609.4f); Solid(750, -638, x0, -609.4f); Solid(x1, -638, 1050, -609.4f);
            // Floor: pale stone with red bands that lead you through.
            k.Ground(floor, L.R(x0, -638, x1, -607), 0.03f, 0.5f); foreach (float x in new[] { 882f, 918f }) B(k, line, x - 0.4f, x + 0.4f, 0.02f, 0.036f, -638, -607, false); for (float x = x0 + 6; x < x1; x += 12) B(k, line, x - 0.12f, x + 0.12f, 0.02f, 0.034f, z0, z1, false); foreach (float z in new[] { -632f, -615f }) B(k, line, x0, x1, 0.02f, 0.035f, z - 0.15f, z + 0.15f, false);
            // Tall flat columns with gilt heads, high windows between them, brass lamps on long rods.
            for (int i = 0; i <= 10; i++) foreach (var (z, e) in new[] { (z0, 1), (-610.5f, -1) }) { float x = x0 + i * 12; if (Mathf.Abs(x - 900) < 17 && z > z0) continue; if (Mathf.Abs(x - 900) < 17) continue; B(k, travertine, x - 0.7f, x + 0.7f, 0, 12.2f, Mathf.Min(z, z + e * 0.4f), Mathf.Max(z, z + e * 0.4f)); B(k, travertine, x - 0.95f, x + 0.95f, 0, 1.1f, Mathf.Min(z, z + e * 0.55f), Mathf.Max(z, z + e * 0.55f)); B(k, brass, x - 0.95f, x + 0.95f, 11.7f, 12.3f, Mathf.Min(z, z + e * 0.55f), Mathf.Max(z, z + e * 0.55f)); }
            for (int i = 0; i < 20; i++) { float x = x0 + 3 + i * 6; if (Mathf.Abs(x - 900) < 18) continue; B(k, oak, x - 1.3f, x + 1.3f, 7.3f, 11.4f, -610.56f, -610.48f); B(k, glow, x - 1.15f, x + 1.15f, 7.45f, 11.25f, -610.6f, -610.55f); B(k, oak, x - 0.05f, x + 0.05f, 7.45f, 11.25f, -610.64f, -610.58f); B(k, oak, x - 1.15f, x + 1.15f, 9.9f, 10, -610.64f, -610.58f); }
            for (int i = 0; i < 5; i++) { float x = 852 + i * 24; k.Tube(brass, P(x, 13.9f, -623.5f), P(x, 9.4f, -623.5f), 0.04f, 6, false); k.Cyl(brass, P(x, 9.2f, -623.5f), 1.3f, 0.12f, 20); for (int a = 0; a < 8; a++) { float g = a * Mathf.PI / 4; k.Dome(warm, P(x + Mathf.Cos(g) * 1.3f, 9.32f, -623.5f + Mathf.Sin(g) * 1.3f), 0.2f, 0.36f, 8, 3); } }
            // Between the columns on the platform side: more high windows, and posters under them.
            for (int i = 0; i < 10; i++) { float x = x0 + 6 + i * 12; if (Mathf.Abs(x - 900) < 18.5f) continue; B(k, oak, x - 2.6f, x + 2.6f, 7.3f, 11.4f, z0, z0 + 0.08f); for (int p = 0; p < 3; p++) B(k, glow, x - 2.45f + p * 1.66f, x - 0.9f + p * 1.66f, 7.45f, 11.25f, z0 + 0.08f, z0 + 0.12f); B(k, oak, x - 2.45f, x + 2.45f, 9.9f, 10, z0 + 0.1f, z0 + 0.16f); foreach (int e in new[] { -1, 1 }) Poster(k, x + e * 2.1f, 1.9f, z0, 1, i * 2 + (e > 0 ? 1 : 0)); }
            // The long wall along platform 1: flat pillars, a cornice, tall windows and posters.
            foreach (var (a, b) in new[] { (750.5f, 882f), (918f, 1049.5f) })
            {
                B(k, travertine, a, b, 8.6f, 9.1f, -638.5f, -638); B(k, travertine, a, b, 0, 0.9f, -638.18f, -638); int n = Mathf.RoundToInt((b - a) / 10); float w = (b - a) / n;
                for (int i = 0; i <= n; i++) B(k, travertine, Mathf.Max(a, a + i * w - 0.5f), Mathf.Min(b, a + i * w + 0.5f), 0, 8.6f, -638.28f, -638);
                for (int i = 0; i < n; i++) { float x = a + (i + 0.5f) * w; if (i % 3 == 1) { foreach (int e in new[] { -1, 1 }) Poster(k, x + e * 1.8f, 1.5f, -638, -1, i + (e > 0 ? 3 : 0) + (int)a); } else { B(k, travertine, x - 2.2f, x + 2.2f, 1.6f, 7.6f, -638.1f, -638); B(k, dark, x - 1.9f, x + 1.9f, 1.9f, 7.3f, -638.13f, -638.1f); B(k, Town.Fit.HouseGlass, x - 1.9f, x + 1.9f, 1.9f, 7.3f, -638.17f, -638.15f); foreach (float y in new[] { 3.7f, 5.5f }) B(k, white, x - 1.9f, x + 1.9f, y - 0.05f, y + 0.05f, -638.2f, -638.13f); foreach (float d in new[] { -0.63f, 0.63f }) B(k, white, x + d - 0.04f, x + d + 0.04f, 1.9f, 7.3f, -638.2f, -638.13f); } }
            }
            // Ticket windows along the west wall: oak and brass, a clerk behind the glass.
            B(k, oak, x0, x0 + 0.3f, 0, 4.6f, -634, -613); B(k, red, x0 + 0.3f, x0 + 0.36f, 3.5f, 4.4f, -633, -614); Jet.Letters(L.Tile(P(x0, -623)), L.Tile(P(x0, -623)).InverseTransformPoint(P(x0 + 0.4f, 3.95f, -623.5f)), 90, "BIGLIETTERIA", "#F6EBD2", 7, 0.7f); B(k, oak, x0 + 2.2f, x0 + 2.9f, 0, 1.05f, -634, -613); B(k, marble, x0 + 2.05f, x0 + 3.05f, 1.05f, 1.12f, -634.1f, -612.9f); B(k, glass, x0 + 2.54f, x0 + 2.56f, 1.3f, 2.5f, -634, -613); B(k, oak, x0 + 2.4f, x0 + 2.7f, 2.5f, 2.8f, -634, -613);
            for (int i = 0; i <= 5; i++) { float z = -634 + i * 4.2f; B(k, oak, x0 + 2.4f, x0 + 2.7f, 1.12f, 2.5f, z - 0.1f, z + 0.1f); if (i < 5) { B(k, warm, x0 + 2.46f, x0 + 2.72f, 2.56f, 2.74f, z + 1.6f, z + 2.6f); B(k, brass, x0 + 2.72f, x0 + 2.9f, 1.12f, 1.15f, z + 1.7f, z + 2.5f); } }
            Solid(x0, -634.1f, x0 + 3.05f, -612.9f); Someone(x0 + 1.4f, 0.03f, -627.7f, 90, "Suit_Female", 2); Someone(x0 + 1.4f, 0.03f, -619.3f, 90, "Suit_Male", 5);
            // The espresso bar along the east wall, and a newsstand by the doors.
            B(k, oak, x1 - 0.5f, x1, 0, 3.2f, -634, -616); for (int s = 0; s < 3; s++) { B(k, warm, x1 - 0.56f, x1 - 0.5f, 1.35f + s * 0.6f, 1.39f + s * 0.6f, -633.6f, -616.4f); B(k, marble, x1 - 0.85f, x1 - 0.5f, 1.4f + s * 0.6f, 1.44f + s * 0.6f, -633.6f, -616.4f); for (int i = 0; i < 28; i++) k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD" }[(i * 3 + s) % 5]), 0.7f), P(x1 - 0.68f, 1.44f + s * 0.6f, -633.3f + i * 0.61f), 0.05f, 0.34f, 7, true, 0.5f, 0.025f); }
            B(k, red, x1 - 3.1f, x1 - 2.5f, 0, 1.05f, -634, -616); B(k, marble, x1 - 3.3f, x1 - 2.4f, 1.05f, 1.12f, -634.1f, -615.9f); B(k, steel, x1 - 2.95f, x1 - 2.45f, 1.12f, 1.66f, -629, -627.6f); B(k, glass, x1 - 3.05f, x1 - 2.5f, 1.12f, 1.5f, -625, -620); for (int i = 0; i < 9; i++) k.Dome(Shapes.Mat(Shapes.Hex("#C98A45"), 0.25f), P(x1 - 2.8f, 1.13f, -624.6f + i * 0.52f), 0.16f, 0.13f, 8, 3); Jet.Letters(L.Tile(P(x1 - 5, -625)), L.Tile(P(x1 - 5, -625)).InverseTransformPoint(P(x1 - 0.55f, 3.6f, -625)), 270, "CAFFÈ TERMINI", "#7A2A2E", 6, 0.6f);
            Solid(x1 - 3.3f, -634.1f, x1, -615.9f); Someone(x1 - 1.6f, 0.03f, -627, 270, "Casual_Male", 3); for (int i = 0; i < 4; i++) { float z = -632 + i * 4.6f; k.Cyl(brass, P(x1 - 4.1f, 0.03f, z), 0.2f, 0.03f, 10); k.Cyl(brass, P(x1 - 4.1f, 0.05f, z), 0.03f, 0.72f, 6, false); k.Cyl(red, P(x1 - 4.1f, 0.76f, z), 0.2f, 0.07f, 12); Solid(x1 - 4.3f, z - 0.2f, x1 - 3.9f, z + 0.2f); }
            // Two rows of long benches and the ticket machines.
            foreach (float x in new[] { 862f, 872f, 928f, 938f }) { B(k, oak, x - 0.5f, x + 0.5f, 0.38f, 0.46f, -629, -618); B(k, oak, x - 0.06f, x + 0.06f, 0.46f, 1.05f, -629, -618); foreach (float z in new[] { -628.4f, -623.5f, -618.6f }) B(k, brass, x - 0.42f, x + 0.42f, 0.03f, 0.38f, z - 0.05f, z + 0.05f); Solid(x - 0.5f, -629, x + 0.5f, -618); }
            Someone(862.32f, 0.46f, -621, 90, "OldClassy_Female", 1, true); Someone(937.68f, 0.46f, -626, 270, "Casual_Bald", 4, true);
            foreach (float x in new[] { 877f, 879.2f, 920.8f, 923f }) { B(k, red, x - 0.4f, x + 0.4f, 0.03f, 1.75f, -612, -611.4f); B(k, Shapes.Glow(Shapes.Hex("#BFE3FF")), x - 0.28f, x + 0.28f, 1.05f, 1.5f, -612.02f, -611.98f); Solid(x - 0.4f, -612, x + 0.4f, -611.4f); }
        }

        /// A travel poster in a lit frame, 2.4 m wide: a sky, a sun, hills or towers, and where the train goes. face: 1 to be seen from the north, -1 from the south.
        static void Poster(Kit k, float x, float y, float z, int face, int n)
        {
            var (name, sky, far, near) = new[] { ("VENEZIA", "#F2B66D", "#C2573A", "#2B5F75"), ("FIRENZE", "#8EC3D6", "#C9713F", "#5B7A3C"), ("MILANO", "#D9D2C2", "#6C7F8C", "#2E3B47"), ("NAPOLI", "#F4D58A", "#4F6E9A", "#1F4E8C"), ("PARIGI", "#E9B7B0", "#7D5A7A", "#3A3550"), ("VIENNA", "#CFE0C8", "#9C8A4A", "#34543C") }[n % 6];
            void At(Material m, float a, float b, float lo, float hi, float d) => B(k, m, x + a, x + b, y + lo, y + hi, Mathf.Min(z + face * (d - 0.03f), z + face * d), Mathf.Max(z + face * (d - 0.03f), z + face * d)); Material C(string c) => Shapes.Mat(Shapes.Hex(c), 0.25f);
            At(dark, -1.3f, 1.3f, -0.1f, 3.5f, 0.06f); At(C("#F5EEDD"), -1.2f, 1.2f, 0, 3.4f, 0.09f); At(C(sky), -1.1f, 1.1f, 0.75f, 3.3f, 0.11f); k.Tube(C("#FFF3D0"), P(x + 0.45f, y + 2.6f, z), P(x + 0.45f, y + 2.6f, z + face * 0.125f), 0.3f, 16);
            for (int i = 0; i < 9; i++) { float a = -1.1f + i * 0.2444f, h = 0.35f + (i * 53 + n * 29) % 17 * 0.055f; At(C(far), a, a + 0.25f, 0.75f, 1.1f + h, 0.13f); if (i % 3 == n % 3) At(C(far), a + 0.09f, a + 0.16f, 1.1f + h, 1.45f + h, 0.13f); At(C(near), a, a + 0.25f, 0.75f, 0.95f + ((i * 31 + n * 7) % 11) * 0.04f, 0.15f); }
            var tile = L.Tile(P(x, z)); Jet.Letters(tile, tile.InverseTransformPoint(P(x, y + 0.38f, z + face * 0.105f)), face > 0 ? 0 : 180, name, "#2A2622", 1.9f, 0.34f);
        }

        /// What's left of the ground between the station, the line and the houses: a small garden, the sheds at the yard's end.
        static void TerminiYard(Kit k, Material face, Material shade)
        {
            k.Ground(gravel, L.R(757, -690, 1050, -664), 0.018f, 0.2f); k.Ground(gravel, L.R(757, -758, 1092, -698), 0.018f, 0.2f);
            foreach (float z in new[] { -699.65f, -722.35f, -733.65f, -756.35f }) { Town.EuroTrack(k, P(757, z), P(1092, z)); Buffer(k, P(756.2f, z), Vector3.right); } foreach (float z in new[] { RailZ + RomeGap, RailZ - RomeGap }) Buffer(k, P(756.2f, z), Vector3.right);
            // Planks across both tracks, where you walk over to the second platform.
            var plank = Look.Wood("#7A6650"); for (float z = -664; z > -690; z -= 0.5f) B(k, plank, WalkW, WalkE, 0.05f, 0.27f, z - 0.48f, z, false); foreach (float x in new[] { WalkW - 0.3f, WalkE + 0.3f }) foreach (float z in new[] { -668.5f, -685.5f }) { k.Cyl(white, P(x, 0, z), 0.07f, 2.2f, 8, false); B(k, dark, x - 0.3f, x + 0.3f, 2.1f, 2.6f, z - 0.08f, z + 0.08f); foreach (int e in new[] { -1, 1 }) k.Cyl(Shapes.Glow(Shapes.Hex("#FF5A3C")), P(x + e * 0.15f, 2.28f, z), 0.08f, 0.12f, 8); }
            for (int car = 0; car < 9; car++) { Town.EuroCoach(k, P(780 + car * 26.5f, 0.3f, -733.65f), 26.3f, "#F2F0EA", "#0F6E66", car == 0 ? -1 : car == 8 ? 1 : 0); if (car < 5) Town.EuroCoach(k, P(800 + car * 26.5f, 0.3f, -756.35f), 26.3f, "#7A2A2E", "#E8D9B8", car == 0 ? -1 : car == 4 ? 1 : 0); }
            Solid(764, -735.1f, 1008, -732.2f); Solid(784, -757.8f, 922, -754.9f);
            // The sheds the other tracks run into.
            Town.EuroArches(k, brick, P(1092, 0, -693.975f), P(1092, 0, -762.075f), 8, 6, 0.52f, 3.6f, 1, 2.5f, shade, travertine); k.Block(brick, P(1096, 0, -728), new Vector3(3, 8, 68.1f), 0, 0.5f); k.Gable(roof, brick, P(1094.7f, 8, -728), 68.1f, 6, 2, 90); Solid(1094.4f, -762.1f, 1097.5f, -693.95f); for (int i = 0; i <= 6; i++) { float z = -693.975f - i * 11.35f; Solid(1092, Mathf.Max(-762.1f, z - 2.72f), 1094.4f, Mathf.Min(-693.95f, z + 2.72f)); }
            // A garden by the line, where the houses stop.
            foreach (var (a, b) in new[] { (1107f, 1188f), (1212f, 1262f) })
            {
                k.Ground(lawn, L.R(a, -652, b, -608), 0.02f, 0.1f); foreach (var (p, q) in new[] { (new Vector2(a, -652), new Vector2(b, -652)), (new Vector2(a, -608), new Vector2(b, -608)), (new Vector2(a, -652), new Vector2(a, -608)), (new Vector2(b, -652), new Vector2(b, -608)) }) k.Box(travertine, P((p.x + q.x) / 2, 0.08f, (p.y + q.y) / 2), new Vector3(Mathf.Max(0.4f, q.x - p.x), 0.18f, Mathf.Max(0.4f, q.y - p.y)));
                for (float x = a + 8; x < b - 4; x += 14) { foreach (float z in new[] { -646f, -615f }) { UmbrellaPine(k, P(x, z), 0.95f); Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f); } Town.EuroTree(L, P(x + 7, -631), Town.EuroPlant.Oleander, 1.6f); Town.EuroBenchAt(L, P(x, -606.6f), 0, false); }
            }
        }

        static void Buffer(Kit k, Vector3 at, Vector3 way)
        {
            var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.4f); var q = Quaternion.LookRotation(way); k.Box(red, at + Vector3.up * 0.95f, new Vector3(2.4f, 0.4f, 0.35f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { var s = q * Vector3.right * (e * 0.75f); k.Box(dark, at + s + Vector3.up * 0.5f, new Vector3(0.2f, 1, 0.3f), q, Vector2.one, true, true); k.Tube(dark, at + s + way * 0.15f + Vector3.up * 0.95f, at + s + way * 0.5f + Vector3.up * 0.95f, 0.16f, 10); k.Tube(dark, at + s + Vector3.up * 0.8f, at + s - way * 0.9f + Vector3.up * 0.05f, 0.07f, 6); }
            L.Solid(new Rect(at.x - (Mathf.Abs(way.z) > 0.5f ? 1.2f : 0.45f), at.z - (Mathf.Abs(way.x) > 0.5f ? 1.2f : 0.45f), Mathf.Abs(way.z) > 0.5f ? 2.4f : 0.9f, Mathf.Abs(way.x) > 0.5f ? 2.4f : 0.9f));
        }

        // ---------- Venezia Santa Lucia ----------

        static void SantaLucia()
        {
            var pave = EuroTex.Slabs("#C9BFAE"); var pale = EuroTex.Slabs("#F1ECE0"); var white1 = EuroTex.Stone("#EDE6D6"); var bronze = Shapes.Mat(Shapes.Hex("#6B5A3C"), 0.6f); var pane = Town.Fit.HouseGlass; var glow = Shapes.Glow(Shapes.Hex("#FFF4DF")); var oak = Look.Wood("#6E4428"); var red = Shapes.Mat(Shapes.Hex("#8E2A2A"), 0.35f); const float up = EuroRail.PlatformY;
            // New ground: the strip the tracks end on, the square and the hall, with stone quays all round.
            void Land(Rect r) { for (float x = r.xMin; x < r.xMax - 0.1f; x += 52) for (float z = r.yMin; z < r.yMax - 0.1f; z += 54) { var p = Rect.MinMaxRect(x, z, Mathf.Min(x + 52, r.xMax), Mathf.Min(z + 54, r.yMax)); K(p.center.x, p.center.y).Ground(pave, L.R(p.xMin, p.yMin, p.xMax, p.yMax), 0.03f, 0.5f); } }
            Land(LineStrip); Land(LineSquare);
            void Quay(float ax, float az, float bx, float bz) { int n = Mathf.Max(1, Mathf.RoundToInt((Mathf.Abs(bx - ax) + Mathf.Abs(bz - az)) / 60)); for (int i = 0; i < n; i++) { float u0 = i / (float)n, u1 = (i + 1f) / n; float mx = Mathf.Lerp(ax, bx, (u0 + u1) / 2), mz = Mathf.Lerp(az, bz, (u0 + u1) / 2); K(mx, mz).Box(stone, P(mx, -1.35f, mz), new Vector3(Mathf.Abs(bx - ax) / n + 0.6f, 2.8f, Mathf.Abs(bz - az) / n + 0.6f), 0, 0.5f); } }
            Quay(1664, -835, 1664, -622); Quay(1697, -738, 1697, -622); Quay(1664, -622, 1697, -622); Quay(1664, -835, 1697, -835); Quay(1697, -862, 1697, -835); Quay(1697, -862, 1800, -862); Quay(1697, -738, 1800, -738);
            // The platform between the two tracks.
            var k = K(RailDown, -720); var canopy = Shapes.Mat(Shapes.Hex("#5E6A70"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f); float px0 = RailDown - 4, px1 = RailDown + 4;
            B(k, concrete, px0, px1, 0, up, VenS, VenN, false); foreach (int e in new[] { -1, 1 }) { B(k, travertine, RailDown + e * 3.75f - 0.25f, RailDown + e * 3.75f + 0.25f, up - 0.02f, up + 0.012f, VenS, VenN, false); B(k, yellow, RailDown + e * 3.1f - 0.08f, RailDown + e * 3.1f + 0.08f, up, up + 0.016f, VenS, VenN, false); }
            k.Face(concrete, P(px0, 0.03f, -803.5f), P(px0, up, VenS), P(px1, up, VenS), P(px1, 0.03f, -803.5f), Vector2.one * 0.2f); k.Face(concrete, P(px0, up, VenN), P(px0, 0.03f, -636.5f), P(px1, 0.03f, -636.5f), P(px1, up, VenN), Vector2.one * 0.2f);
            k.Gable(canopy, canopy, P(RailDown, 5.9f, -724), 140, 8.6f, 0.8f, 90, 0.3f, 0.2f);
            for (int c = 0; c < 10; c++)
            {
                float z = -789 + c * 14.4f; var at = P(RailDown, up, z); k.Cyl(steel, at, 0.24f, 0.3f, 8); k.Cyl(steel, at, 0.13f, 5.2f, 8, false); foreach (int e in new[] { -1, 1 }) k.Tube(steel, at + Vector3.up * 3.9f, at + new Vector3(e * 3.5f, 5.25f, 0), 0.06f, 5); Solid(RailDown - 0.24f, z - 0.24f, RailDown + 0.24f, z + 0.24f); B(k, glow, RailDown - 0.12f, RailDown + 0.12f, 5.45f, 5.52f, z + 3, z + 6);
                if (c % 2 == 1) { Town.EuroBenchAt(L, P(RailDown, up, z + 5), 90, false); Solid(RailDown - 0.35f, z + 4.1f, RailDown + 0.35f, z + 5.9f); }
                if (c % 3 == 0) { B(k, Shapes.Mat(Shapes.Hex("#1F4E8C"), 0.5f), RailDown - 0.06f, RailDown + 0.06f, 3.7f, 4.4f, z + 7, z + 10.6f); var tile = L.Tile(at); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(RailDown, 4.4f, z + 8.8f + e * 1.6f), P(RailDown, 5.9f, z + 8.8f + e * 1.6f), 0.025f, 5, false); Jet.Letters(tile, tile.InverseTransformPoint(P(RailDown + e * 0.075f, 4.05f, z + 8.8f)), e > 0 ? 90 : 270, "VENEZIA S. LUCIA", "#F6F7F9", 3.2f, 0.36f); } }
            }
            foreach (float x in new[] { RailDown - VeniceGap, RailDown + VeniceGap }) Buffer(k, P(x, -800.8f), Vector3.forward);
            // The hall: long, low and white, a flat roof that reaches out over the steps, bronze letters.
            const float x0 = 1700, x1 = 1784, z0 = -850, z1 = -822, high = 9; k = K(1742, -836); var inside = Shapes.Mat(Shapes.Hex("#F0E8D8"), 0.2f); var floor = EuroTex.Slabs("#D9CDB6");
            B(k, white1, x0 - 1.5f, x1 + 1.5f, high, high + 1.1f, z0 - 1, z1 + 5); B(k, inside, x0, x1, high - 0.12f, high, z0, z1 + 4.6f); B(k, white1, x0, x1, 0, high, z0 - 0.5f, z0); B(k, white1, x1, x1 + 0.5f, 0, high, z0 - 0.5f, z1); Solid(x0, z0 - 0.5f, x1 + 0.5f, z0); Solid(x1, z0, x1 + 0.5f, z1);
            foreach (var (a, b) in new[] { (z0 - 0.5f, -845f), (-841.6f, -838.2f), (-833.8f, -830.4f), (-827f, z1) }) { B(k, white1, x0 - 0.5f, x0, 0, high, a, b); Solid(x0 - 0.5f, a, x0, b); } B(k, white1, x0 - 0.5f, x0, 3.6f, high, z0, z1);
            // The front: tall panes between slim stone fins, and five wide doorways left open.
            for (int i = 0; i < 14; i++) { float a = x0 + i * 6, b = a + 6; bool door = i % 3 == 1; B(k, white1, a - 0.3f, a + 0.3f, 0, high, z1 - 0.6f, z1 + 0.6f); Solid(a - 0.3f, z1 - 0.6f, a + 0.3f, z1 + 0.6f); float low = door ? 3.4f : 0.5f; if (!door) { B(k, white1, a, b, 0, 0.5f, z1 - 0.2f, z1 + 0.2f); Solid(a, z1 - 0.2f, b, z1 + 0.2f); } B(k, pane, a + 0.3f, b - 0.3f, low, high, z1 - 0.02f, z1 + 0.02f); foreach (float y in new[] { 3.4f, 6.2f }) B(k, bronze, a + 0.3f, b - 0.3f, y - 0.06f, y + 0.06f, z1 - 0.08f, z1 + 0.08f); B(k, bronze, a + 2.96f, a + 3.04f, low, high, z1 - 0.06f, z1 + 0.06f); }
            B(k, white1, x1 - 0.3f, x1 + 0.5f, 0, high, z1 - 0.6f, z1 + 0.6f); Solid(x1 - 0.3f, z1 - 0.6f, x1 + 0.5f, z1 + 0.6f); Jet.Letters(L.Root, P(1742, high + 0.55f, z1 + 5.08f), 0, "FERROVIE  ·  VENEZIA SANTA LUCIA", "#6B5A3C", 34, 0.8f);
            k.Ground(floor, L.R(x0, z0, x1, z1), 0.045f, 0.5f); for (float x = x0 + 6; x < x1; x += 12) B(k, pale, x - 0.2f, x + 0.2f, 0.03f, 0.052f, z0, z1, false); for (int i = 0; i < 7; i++) foreach (float z in new[] { -844f, -836f, -828f }) B(k, glow, x0 + 4 + i * 12, x0 + 8 + i * 12, high - 0.16f, high - 0.11f, z - 0.15f, z + 0.15f);
            // The back and the far end, seen from the water: slim stone fins with dark glass between them, and lights in the roof.
            for (int i = 0; i < 14; i++) { float a = x0 + i * 6; B(k, white1, a - 0.3f, a + 0.3f, 0, high, z0 - 0.9f, z0 - 0.5f); B(k, dark, a + 0.3f, a + 5.7f, 3.2f, 8.2f, z0 - 0.54f, z0 - 0.5f); B(k, pane, a + 0.3f, a + 5.7f, 3.2f, 8.2f, z0 - 0.6f, z0 - 0.58f); foreach (float y in new[] { 3.2f, 5.7f, 8.2f }) B(k, bronze, a + 0.3f, a + 5.7f, y - 0.06f, y + 0.06f, z0 - 0.66f, z0 - 0.54f); B(k, bronze, a + 2.96f, a + 3.04f, 3.2f, 8.2f, z0 - 0.66f, z0 - 0.54f); }
            for (int i = 0; i < 4; i++) { float a = z0 + 0.6f + i * 6.8f; B(k, dark, x1 + 0.5f, x1 + 0.54f, 1, 8.2f, a, a + 5.8f); B(k, pane, x1 + 0.58f, x1 + 0.6f, 1, 8.2f, a, a + 5.8f); foreach (float y in new[] { 1f, 4.6f, 8.2f }) B(k, bronze, x1 + 0.52f, x1 + 0.66f, y - 0.06f, y + 0.06f, a, a + 5.8f); B(k, bronze, x1 + 0.52f, x1 + 0.66f, 1, 8.2f, a + 2.86f, a + 2.94f); }
            foreach (float x in new[] { x0 - 1.3f, x1 + 1.3f }) B(k, white1, x - 0.2f, x + 0.2f, high + 1.1f, high + 1.5f, z0 - 1, z1 + 5); foreach (float z in new[] { z0 - 0.8f, z1 + 4.8f }) B(k, white1, x0 - 1.5f, x1 + 1.5f, high + 1.1f, high + 1.5f, z - 0.2f, z + 0.2f);
            for (int i = 0; i < 7; i++) { float x = x0 + 6 + i * 12; B(k, steel, x - 3.2f, x + 3.2f, high + 1.1f, high + 1.45f, -842, -830); k.Gable(pane, steel, P(x, high + 1.45f, -836), 6, 11.6f, 1.1f, 0, 0.1f, 0.5f); if (i % 2 == 1) B(k, concrete, x + 4.6f, x + 7.4f, high + 1.1f, high + 2.5f, -828, -825); }
            // Inside: ticket desk and bar along the back, wooden benches, a wall of gold and blue mosaic.
            var gold = Surf.Get("mosaic", "#D9A93C") ?? bronze; var blue = Surf.Get("mosaic", "#3A6F8F") ?? steel; B(k, gold, x0 + 2, x1 - 2, 4.4f, 8.4f, z0, z0 + 0.06f); for (int i = 0; i < 16; i++) { float x = x0 + 5 + i * 5; float h = 0.5f + i * 37 % 11 * 0.13f; B(k, blue, x - 2.5f, x + 2.5f, 4.4f, 4.4f + h, z0 + 0.06f, z0 + 0.09f); if (i % 2 == 0) B(k, white1, x - 0.5f, x + 0.5f, 4.4f + h, 5.6f + h, z0 + 0.06f, z0 + 0.1f); }
            foreach (var (a, b, name) in new[] { (1708f, 1730f, "BIGLIETTI"), (1744f, 1770f, "BAR LAGUNA") })
            {
                B(k, oak, a, b, 0, 1.05f, -846.4f, -845.8f); B(k, marble, a - 0.1f, b + 0.1f, 1.05f, 1.12f, -846.6f, -845.6f); B(k, oak, a, b, 0, 3.4f, z0, z0 + 0.4f); B(k, red, a, b, 3.4f, 4.2f, z0, z0 + 0.5f); Solid(a - 0.1f, z0, b + 0.1f, -845.6f); var tile = L.Tile(P(a, -846)); Jet.Letters(tile, tile.InverseTransformPoint(P((a + b) / 2, 3.8f, z0 + 0.56f)), 0, name, "#F6EBD2", 7, 0.6f);
                for (float x = a + 1; x < b - 0.5f; x += 0.62f) for (int s = 0; s < 3; s++) if (name[0] == 'B' && name[1] == 'A') k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD" }[((int)(x * 3) + s) % 5]), 0.7f), P(x, 1.4f + s * 0.6f, z0 + 0.55f), 0.05f, 0.34f, 7, true, 0.5f, 0.025f);
                for (int s = 0; s < 3; s++) B(k, marble, a + 0.4f, b - 0.4f, 1.36f + s * 0.6f, 1.4f + s * 0.6f, z0 + 0.4f, z0 + 0.72f); Someone((a + b) / 2, 0.04f, -848, 0, a < 1740 ? "Suit_Male" : "Casual2_Female", (int)a % 7);
            }
            foreach (float x in new[] { 1722f, 1740f, 1758f }) { B(k, oak, x - 3, x + 3, 0.38f, 0.46f, -836.5f, -835.5f); B(k, oak, x - 3, x + 3, 0.46f, 1.0f, -836.06f, -835.94f); foreach (int e in new[] { -1, 1 }) B(k, bronze, x + e * 2.6f - 0.05f, x + e * 2.6f + 0.05f, 0.04f, 0.38f, -836.4f, -835.6f); Solid(x - 3, -836.5f, x + 3, -835.5f); } Someone(1741.4f, 0.46f, -835.66f, 0, "OldClassy_Female", 3, true);
            // The square in front, down to the water: broad steps, lamps, benches, boats waiting.
            k = K(1750, -780); for (int s = 0; s < 6; s++) B(k, travertine, 1712, 1788, -0.2f - s * 0.18f, 0.02f - s * 0.18f, -738 + s * 0.45f, -737.3f + s * 0.45f); for (float x = 1704; x < 1800; x += 12) B(k, pale, x - 0.25f, x + 0.25f, 0.02f, 0.038f, -817, -738.5f, false); foreach (float z in new[] { -800f, -776f, -752f }) B(k, pale, 1698, 1799, 0.02f, 0.039f, z - 0.25f, z + 0.25f, false);
            for (int i = 0; i < 5; i++) { Lamp(k, P(1712 + i * 19, -742)); if (i < 4) Town.EuroBenchAt(L, P(1721 + i * 19, -744), 0, false); } foreach (float x in new[] { 1716f, 1770f }) { k.Cyl(travertine, P(x, 0, -772), 2.4f, 0.5f, 16); Town.EuroTree(L, P(x, 0.5f, -772), Town.EuroPlant.Olive, 4.6f); Solid(x - 2, -774, x + 2, -770); }
            for (int i = 0; i < 4; i++) { float x = 1722 + i * 15; int n = i; Town.EuroThing(L, P(x, Town.OceanY + 0.25f, -733.4f), 6, 2, (kk, p) => { if (n % 2 == 0) Town.EuroGondola(kk, p, 90); else Town.EuroRowboat(kk, p, 90, "#2F6B7A", 6); }); Pole(x - 5.5f, -735.4f, n); }
            L.Spots.Add(("Venezia Santa Lucia", P(1742, 0, -812), 180)); L.Districts.Insert(0, (L.R(1650, -870, 1800, -610), "Santa Lucia"));
        }
    }
}
