using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The saucer in Hangar Zero, and the rest of the hangar: it sits in a cradle sunk in the floor, so its deck is level
    /// with yours. A collar leads in through the hull. Inside is one round room that wasn't made for people your size, a
    /// chair that fits you anyway, and walls that stop being there when you sit down.
    public partial class Workplace
    {
        const float DeckR = 5.6f, HullR = 11;
        /// Everything that lifts when it wakes, the walls of the room as they are, and as they are when they show the sky.
        public Transform SaucerBody { get; private set; }
        Transform saucerWalls, saucerSky, saucerRing, saucerMap; Light saucerLamp, saucerGlow; Material saucerPulse;
        /// Where you sit in it (the top of the seat).
        public Vector3 SaucerSeat => SaucerBody.position + V(0, 0.52f, 1.5f);

        static Vector3 Spin(float a, float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);

        /// A shape turned on a wheel round y: profile goes from its first point outward (or up); out says which side you see.
        void Turned(Kit k, System.Func<int, int, Material> pick, (float r, float y)[] prof, int n, bool outside, float uv = 0.35f)
        {
            for (int j = 0; j + 1 < prof.Length; j++) for (int i = 0; i < n; i++)
            {
                var m = pick(j, i); if (m == null) continue; float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 p = Spin(a, prof[j].r, prof[j].y), q = Spin(b, prof[j].r, prof[j].y), s = Spin(b, prof[j + 1].r, prof[j + 1].y), t = Spin(a, prof[j + 1].r, prof[j + 1].y);
                Vector2 U(int e, int f) => new Vector2((i + e) * 0.7f, f == 0 ? j : j + 1) * uv; if (outside) k.Quad(m, p, q, s, t, U(0, 0), U(1, 0), U(1, 1), U(0, 1)); else k.Quad(m, t, s, q, p, U(0, 1), U(1, 1), U(1, 0), U(0, 0));
            }
        }

        IEnumerator Saucer()
        {
            var skin = Shapes.Mat(Shapes.Hex("#9FA8AE"), 0.93f); var skin2 = Shapes.Mat(Shapes.Hex("#8B959C"), 0.9f); var under = Shapes.Mat(Shapes.Hex("#4C555C"), 0.8f); var dark = Shapes.Mat(Shapes.Hex("#14181C"), 0.7f); var pearl = Shapes.Mat(Shapes.Hex("#D9DEDC"), 0.6f); var floor = Shapes.Mat(Shapes.Hex("#6E787E"), 0.75f);
            saucerPulse = new Material(Shapes.Glow(new Color(0.5f, 1.9f, 1.5f))); var glow = Shapes.Glow(new Color(0.45f, 1.7f, 1.35f)); var steel = Surf.Get("brushed", "#7B848B", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var k = new Kit(); const int n = 64;
            SaucerBody = new GameObject("Saucer").transform; SaucerBody.SetParent(root, false); SaucerBody.position = P(SaucerX, 0, SaucerZ);
            // The door faces the south wall: the hull stops either side of its collar.
            bool Door(int i, float half) => Mathf.Abs(Mathf.DeltaAngle((i + 0.5f) * 360f / n, 270)) < half;
            var top = new[] { (0f, 5.1f), (1.3f, 5.02f), (2.3f, 4.75f), (3.0f, 4.35f), (3.3f, 3.95f), (5.4f, 3.62f), (7.4f, 3.12f), (9.2f, 2.5f), (10.4f, 2.0f), (HullR, 1.62f) };
            var low = new[] { (HullR, 1.62f), (10.7f, 1.38f), (9.0f, 0.78f), (7.2f, 0.18f), (6.2f, -0.35f), (4.4f, -0.7f), (0f, -0.8f) };
            Turned(k, (j, i) => j >= 7 && Door(i, 11) ? null : j < 3 ? dark : j == 3 ? glow : (i / 4 + j) % 2 == 0 ? skin : skin2, top, n, true); Turned(k, (j, i) => j <= 3 && Door(i, 11.5f) ? null : j == 1 ? skin2 : under, low, n, true); yield return null;
            // Seams, and a ring of lights set into the rim. They run round it, slowly.
            for (int i = 0; i < 16; i++) { if (Door(i * 4, 13)) continue; float a = i * Mathf.PI / 8; for (int j = 4; j < 9; j++) k.Tube(dark, Spin(a, top[j].Item1, top[j].Item2 + 0.006f), Spin(a, top[j + 1].Item1, top[j + 1].Item2 + 0.006f), 0.013f, 4, false); }
            // The collar: a short square throat through the hull.
            foreach (int s in new[] { -1, 1 }) { k.Box(under, V(s * 1.62f, 1.12f, -8.7f), V(0.94f, 2.46f, 5.4f), 0, 0.5f, true, true); k.Box(pearl, V(s * 1.13f, 1.2f, -8.4f), V(0.06f, 2.4f, 5.9f), 0, 0.5f); k.Box(glow, V(s * 1.09f, 0.1f, -8.4f), V(0.03f, 0.05f, 5.8f), 0, 0.5f, true, true); k.Box(glow, V(s * 1.16f, 1.2f, -11.42f), V(0.07f, 2.4f, 0.04f), 0, 0.5f, true, true); }
            k.Box(under, V(0, 2.56f, -8.7f), V(4.18f, 0.3f, 5.4f), 0, 0.5f, true, true); k.Box(pearl, V(0, 2.4f, -8.4f), V(2.3f, 0.06f, 5.9f), 0, 0.5f, true, true); k.Box(glow, V(0, 2.38f, -11.42f), V(2.4f, 0.07f, 0.04f), 0, 0.5f, true, true); k.Box(floor, V(0, 0.003f, -8.4f), V(2.3f, 0.012f, 5.9f), 0, 0.5f); for (int i = 0; i < 5; i++) k.Box(glow, V(0, 0.012f, -10.8f + i * 1.15f), V(0.7f, 0.01f, 0.05f), 0, 0.5f);
            // Writing nobody has read yet, pressed into the metal beside the door.
            var rng = new System.Random(47); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) { var c = V(s * (1.36f + i * 0.2f), 1.75f - j * 0.36f, -11.42f); int kind = rng.Next(4); if (kind == 0) k.Ring(dark, c, 0.01f, 0.01f, 4); for (int q = 0; q < 3; q++) { float a = rng.Next(8) * Mathf.PI / 4, r = 0.03f + rng.Next(3) * 0.02f; k.Tube(glow, c + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), c + V(Mathf.Cos(a + 1.6f) * r * 1.2f, Mathf.Sin(a + 1.6f) * r * 1.2f, 0), 0.008f, 4); } }
            var b = k.BuildSteps(SaucerBody, "Hull", true, true); while (b.MoveNext()) yield return null; yield return null;
            saucerRing = new GameObject("Rim lights").transform; saucerRing.SetParent(SaucerBody, false); k = new Kit(); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 14) continue; k.Dome(saucerPulse, Spin(a, 9.8f, 2.24f), 0.17f, 0.1f, 10, 3); } k.Build(saucerRing, "Lamps", false);

            // The room: a floor of one piece, a ring to walk round, a ceiling that glows from nowhere.
            k = new Kit(); k.Disc(floor, V(0, 0.004f, 0), DeckR + 0.4f, 48); for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; if (i % 2 == 0) k.Box(glow, Spin(a, DeckR - 0.35f, 0.01f), V(0.05f, 0.012f, 0.3f), -a * Mathf.Rad2Deg, 0.5f); } k.Ring(dark, V(0, 0.006f, 0), 2.6f, 0.012f, 40);
            Turned(k, (j, i) => j == 0 ? glow : j == 2 ? dark : pearl, new[] { (0f, 3.35f), (0.7f, 3.3f), (2.6f, 3.18f), (2.8f, 3.18f), (DeckR, 2.98f) }, 48, false); b = k.BuildSteps(SaucerBody, "Room", false, true); while (b.MoveNext()) yield return null;
            // The walls, twice: pearl with a soft band of light, and the sky.
            saucerWalls = new GameObject("Walls").transform; saucerWalls.SetParent(SaucerBody, false); k = new Kit(); bool Gap(int i) => Door(i, 11.6f); Turned(k, (j, i) => Gap(i) ? null : j == 1 ? glow : j == 3 && i % 4 == 0 ? dark : pearl, new[] { (DeckR, 0f), (DeckR, 0.42f), (DeckR, 0.5f), (DeckR, 1.15f), (DeckR, 2.0f), (DeckR, 3.0f) }, n, true); foreach (int s in new[] { -1, 1 }) k.Box(pearl, V(s * 1.12f, 1.2f, -5.5f), V(0.14f, 2.4f, 0.5f), 0, 0.5f, true, true); k.Box(pearl, V(0, 2.7f, -5.5f), V(2.4f, 0.62f, 0.5f), 0, 0.5f, true, true); k.Build(saucerWalls, "Pearl", false);
            saucerSky = new GameObject("Sky").transform; saucerSky.SetParent(SaucerBody, false); k = new Kit(); var night = new Material(Shapes.Glow(new Color(0.008f, 0.012f, 0.03f))); Turned(k, (j, i) => night, new[] { (DeckR - 0.1f, 0.02f), (DeckR - 0.1f, 2.9f), (4.4f, 2.93f), (0f, 2.95f) }, n, true); var star = new[] { Shapes.Glow(new Color(1.6f, 1.6f, 1.7f)), Shapes.Glow(new Color(1.2f, 1.5f, 2.2f)), Shapes.Glow(new Color(2.0f, 1.5f, 1.0f)) };
            for (int i = 0; i < 620; i++) { float a = (float)rng.NextDouble() * Mathf.PI * 2, y = 0.1f + (float)rng.NextDouble() * 2.75f; bool band = i % 2 == 0; if (band) y = 1.5f + Mathf.Sin(a) * 0.9f + ((float)rng.NextDouble() - 0.5f) * 0.7f; float r = 0.006f + (float)rng.NextDouble() * (float)rng.NextDouble() * 0.022f; k.Box(star[i % 7 == 0 ? 2 : i % 3 == 0 ? 1 : 0], Spin(a, DeckR - 0.13f, Mathf.Clamp(y, 0.05f, 2.85f)), V(0.004f, r, r), -a * Mathf.Rad2Deg, 0.5f, true, true); }
            { var home = Shapes.Glow(new Color(0.25f, 0.6f, 1.3f)); var land = Shapes.Glow(new Color(0.35f, 0.9f, 0.4f)); var c = Spin(1.35f, 4.6f, 1.55f); Ball(k, home, c, 0.42f, 22); for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(i * 47, i * 83, 0) * Vector3.back; float wide = 0.16f + i % 3 * 0.05f; Ball(k, land, c + d * (0.432f - wide), wide, 16); } Ball(k, Shapes.Glow(new Color(0.9f, 0.9f, 0.86f)), Spin(1.75f, 4.7f, 2.0f), 0.11f, 14); } b = k.BuildSteps(saucerSky, "Stars", false, true); while (b.MoveNext()) yield return null; saucerSky.gameObject.SetActive(false);

            // The desk with no buttons, two plates for somebody's hands, a chair your size and two that aren't.
            k = new Kit(); for (int i = 0; i < 14; i++) { float a = Mathf.Lerp(28, 152, i / 14f) * Mathf.Deg2Rad, a2 = Mathf.Lerp(28, 152, (i + 1) / 14f) * Mathf.Deg2Rad, m = (a + a2) / 2; k.Box(pearl, Spin(m, 3.4f, 0.45f), V(0.62f, 0.9f, 0.56f), -m * Mathf.Rad2Deg, 0.5f, true, true); k.Box(dark, Spin(m, 3.33f, 0.93f), V(0.62f, 0.05f, 0.56f), Quaternion.Euler(0, -m * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, 14), Vector2.one, true, true); if (i % 3 == 1) k.Box(glow, Spin(m, 3.3f, 0.965f), V(0.3f, 0.02f, 0.06f), Quaternion.Euler(0, -m * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, 14), Vector2.one, true, true); }
            foreach (int s in new[] { -1, 1 }) { var c = V(s * 0.36f, 0.99f, 3.12f); k.Box(glow, c, V(0.13f, 0.02f, 0.15f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); for (int f = 0; f < 3; f++) k.Box(glow, c + V((f - 1) * 0.055f, 0.03f, 0.15f), V(0.028f, 0.02f, 0.16f), Quaternion.Euler(-14, (f - 1) * 16, 0), Vector2.one, true, true); }
            void Chair(Vector3 c, float yaw, float size) { var q = Quaternion.Euler(0, yaw, 0); k.Cyl(steel, c, 0.09f * size, 0.38f * size, 14); k.Box(pearl, c + V(0, 0.44f, 0) * size, V(0.52f, 0.12f, 0.5f) * size, yaw, 0.5f, true, true); k.Box(pearl, c + q * V(0, 0.86f, -0.27f) * size, V(0.48f, 0.78f, 0.09f) * size, q * Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); k.Box(glow, c + q * V(0, 0.86f, -0.335f) * size, V(0.05f, 0.6f, 0.01f) * size, q * Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); }
            Chair(V(0, 0, 1.5f), 0, 1); Chair(V(-1.7f, 0, 1.7f), -22, 0.56f); Chair(V(1.7f, 0, 1.7f), 22, 0.56f);
            // Somebody's things from the last seventy years: a coffee cup, tape, a clipboard, a tiny pair of boots.
            k.Cyl(Shapes.Mat(Shapes.Hex("#C9402F"), 0.4f), Spin(0.75f, 3.35f, 0.97f), 0.04f, 0.1f, 14); k.Box(Look.Wood("#8A6A45", 1), Spin(2.25f, 3.35f, 0.97f), V(0.24f, 0.012f, 0.32f), 24, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#F0EEE6"), 0.2f), Spin(2.25f, 3.35f, 0.982f), V(0.21f, 0.008f, 0.28f), 24, 0.5f); foreach (int s in new[] { -1, 1 }) { k.Box(under, V(4.6f + s * 0.07f, 0.05f, 0.4f), V(0.08f, 0.1f, 0.17f), 80, 0.5f); k.Box(under, V(4.6f + s * 0.07f, 0.13f, 0.44f), V(0.07f, 0.12f, 0.08f), 80, 0.5f); }
            b = k.BuildSteps(SaucerBody, "Desk", false, true); while (b.MoveNext()) yield return null;
            // The map that hangs over the desk: a ball of little lights, one of them red.
            saucerMap = new GameObject("Star map").transform; saucerMap.SetParent(SaucerBody, false); saucerMap.localPosition = V(0, 1.75f, 3.55f); k = new Kit(); for (int i = 0; i < 90; i++) { float y = 1 - 2 * (i + 0.5f) / 90, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f, q = 0.3f + 0.22f * (float)rng.NextDouble(); k.Box(i == 31 ? Shapes.Glow(new Color(2.4f, 0.3f, 0.2f)) : star[i % 2], V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * q, Vector3.one * (i == 31 ? 0.034f : 0.013f), i * 30, 0.5f, true, true); } for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20, a2 = (i + 1) * Mathf.PI / 20; k.Tube(glow, V(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.16f, Mathf.Sin(a) * 0.6f), V(Mathf.Cos(a2) * 0.6f, Mathf.Sin(a2) * 0.16f, Mathf.Sin(a2) * 0.6f), 0.004f, 4, false); } k.Build(saucerMap, "Lights", false); Works.Turn(saucerMap, Vector3.up, 14);

            // The cradle in the floor: a dark ring round a well of green light, six arms, cables.
            k = new Kit(); for (int i = 0; i < 6; i++) { float a = (i * 60 + 30) * Mathf.Deg2Rad; if (i == 4) a = 252 * Mathf.Deg2Rad; k.Tube(steel, O + V(SaucerX, 0, SaucerZ) + Spin(a, 12.2f, 0), O + V(SaucerX, 0, SaucerZ) + Spin(a, 10.2f, 1.15f), 0.16f, 10); k.Tube(yellow, O + V(SaucerX, 0, SaucerZ) + Spin(a, 10.3f, 1.05f), O + V(SaucerX, 0, SaucerZ) + Spin(a, 9.9f, 1.18f), 0.24f, 12); k.Box(dark, O + V(SaucerX, 0.1f, SaucerZ) + Spin(a, 12.2f, 0), V(0.7f, 0.2f, 0.9f), -a * Mathf.Rad2Deg, 0.5f); }
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 13) continue; k.Box(i % 4 == 0 ? glow : dark, O + V(SaucerX, 0.012f, SaucerZ) + Spin(a, 8.3f, 0), V(0.4f, 0.024f, 0.9f), -a * Mathf.Rad2Deg, 0.5f); }
            foreach (var (a, y) in new[] { (0.12f, 7.3f), (-0.2f, 7.8f), (0.4f, 8.2f) }) { var from = P(HgX1 - 0.4f, y, SaucerZ + a * 24); var to = O + V(SaucerX, 0, SaucerZ) + Spin(a, 9.6f, 2.35f); Vector3 last = from; for (int i = 1; i <= 12; i++) { float t = i / 12f; var p = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 2.2f; p.y = Mathf.Max(p.y, 2.2f); k.Tube(dark, last, p, 0.09f, 7, false); last = p; } }
            b = Built(k, "Cradle"); while (b.MoveNext()) yield return null;
            saucerLamp = UnderLamp(SaucerX, 2.5f, SaucerZ + 0.3f, "#BFF5E4", 8, 6); saucerLamp.transform.SetParent(SaucerBody, true); saucerGlow = UnderLamp(SaucerX, 6.4f, SaucerZ, "#6FF0CB", 24, 16); foreach (float a in new[] { 0f, 120f, 210f }) { var p = Spin(a * Mathf.Deg2Rad, 12, 0.7f); UnderLamp(SaucerX + p.x, 0.8f, SaucerZ + p.z, "#6FF0CB", 7, 6); }
            // Solid, all but the way in and the room.
            for (int x = -12; x < 12; x++) for (int z = -12; z < 12; z++) { float cx = SaucerX + x + 0.5f - SaucerX, cz = z + 0.5f, d = new Vector2(cx, cz).magnitude; if (d > 11.6f) continue; bool throat = Mathf.Abs(cx) < 1 && cz < -4; bool room = d < DeckR - 0.6f; bool desk = room && cz > 2.6f && d > 2.7f || Mathf.Abs(cx) < 1 && cz > 1 && cz < 2 || Mathf.Abs(Mathf.Abs(cx) - 1.7f) < 0.4f && cz > 1 && cz < 2.4f; if (throat || room && !desk) continue; Grid.Block(HouseGrid.ToCell(P(SaucerX + cx, 0, SaucerZ + cz))); }
            var seat = Station(BoxAt("The chair", V(SaucerX, 1, SaucerZ + 1.9f), V(1.4f, 1.6f, 1.9f)), "saucer", "A chair that fits you", V(SaucerX + 0.5f, 0, SaucerZ + 0.5f), 0); seat.Touch = P(SaucerX, 1.0f, SaucerZ + 1.5f); Spot("starmap", "The map of somewhere", V(SaucerX - 1.9f, 1.6f, SaucerZ + 3.1f), V(1.4f, 1.6f, 1.0f), V(SaucerX - 2.5f, 0, SaucerZ + 1.5f), 20);
            Sign(P(SaucerX, 3.05f, SaucerZ - 11.42f), 180, "EXHIBIT 1  ·  1947", "#20262B", 2.8f, 0.42f);
        }

        /// 0 asleep in its cradle, 1 awake: it hangs a hand's width off the floor, the walls are gone and the lights run.
        public void SaucerWake(float t, float time)
        {
            if (SaucerBody == null) return; float beat = 0.5f + 0.5f * Mathf.Sin(time * Mathf.Lerp(1.3f, 5, t)); Shapes.SetColor(saucerPulse, new Color(0.35f + 0.3f * beat, 1.1f + 1.4f * beat, 0.95f + 1.0f * beat));
            if (saucerRing != null) saucerRing.localRotation = Quaternion.identity; SaucerBody.position = P(SaucerX, Mathf.SmoothStep(0, 1, t) * 0.55f + Mathf.Sin(time * 1.1f) * 0.05f * t, SaucerZ); SaucerBody.rotation = Quaternion.Euler(Mathf.Sin(time * 0.7f) * 0.9f * t, 0, Mathf.Sin(time * 0.9f) * 0.9f * t);
            // From behind your shoulder the camera can end up in the middle of the map: then it steps aside.
            if (saucerMap != null && Camera.main is Camera eye && eye != null) { bool room = (eye.transform.position - saucerMap.position).sqrMagnitude > 1.7f; if (saucerMap.gameObject.activeSelf != room) saucerMap.gameObject.SetActive(room); }
            bool sky = t > 0.35f; if (saucerSky.gameObject.activeSelf != sky) saucerSky.gameObject.SetActive(sky); if (sky) saucerSky.GetChild(0).localRotation = Quaternion.Euler(0, time * 3, 0); if (saucerGlow != null) saucerGlow.color = Color.Lerp(Shapes.Hex("#6FF0CB"), Shapes.Hex("#B9FFF0"), t * beat);
        }

        // ---------- The south wall: cargo, benches and the truck lift ----------

        public Transform TruckDoor { get; private set; }
        Light truckLamp;

        IEnumerator HangarSouth()
        {
            var steel = Surf.Get("brushed", "#7C858C", 1); var dark = Shapes.Mat(Shapes.Hex("#22272C"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var k = new Kit(); TruckRoom(k, P(TruckX, 0, HgZ0 - 0.1f), 0, 0);
            foreach (int s in new[] { -1, 1 }) k.Box(steel, P(TruckX + s * (TruckW / 2 + 0.2f), 2.4f, HgZ0 + 0.06f), V(0.4f, 4.8f, 0.3f), 0, 0.5f, true, true); k.Box(steel, P(TruckX, 4.95f, HgZ0 + 0.06f), V(TruckW + 0.8f, 0.7f, 0.34f), 0, 0.5f, true, true); for (int i = 0; i < 16; i++) k.Box(i % 2 == 0 ? yellow : dark, P(TruckX - 3 + (i + 0.5f) * 0.375f, 4.68f, HgZ0 + 0.25f), V(0.375f, 0.16f, 0.03f), 0, 0.5f, true, true);
            var b = Built(k, "Truck lift"); while (b.MoveNext()) yield return null; TruckBands(root, P(TruckX, 0, HgZ0 - 0.1f), 0); TruckDoor = MakeShutter(root); TruckDoor.position = P(TruckX, 0, HgZ0 - 0.06f); TruckOpen(0); Sign(P(TruckX, 5.85f, HgZ0 + 0.3f), 0, "FREIGHT  ·  UP TO THE TRUCK TUNNEL", "#5E3FA8", 6.8f, 0.7f); truckLamp = UnderLamp(TruckX, 4.2f, 8.5f, "#FFE3B5", 9, 8);
            BlockArea(TruckX - TruckW / 2, HgZ0 - 1, TruckX + TruckW / 2, HgZ0); var t = Station(BoxAt("Truck lift", V(TruckX, 1.6f, HgZ0 + 0.1f), V(TruckW, 3.2f, 0.7f)), "trucklift", "The truck lift", V(TruckX + 0.5f, 0, HgZ0 + 1.6f), 180); t.Touch = P(TruckX + 3.25f, 1.3f, HgZ0 + 0.2f); yield return null;
            // Crates with no return address, strapped down; a forklift; a bench where they take apart things that fell.
            var rng = new System.Random(5); var wood = Look.Wood("#9A7B52", 1); var wood2 = Look.Wood("#7E6240", 1); var net = Shapes.Mat(Shapes.Hex("#4A515C"), 0.3f); var black = Shapes.Mat(Shapes.Hex("#25282B"), 0.35f);
            k = new Kit(); foreach (var (x, z, w, h, d) in new[] { (41f, 19.2f, 2.2f, 2.0f, 2.0f), (41.2f, 19.2f, 1.6f, 1.2f, 1.5f), (44.2f, 19.0f, 2.6f, 1.5f, 2.0f), (47.6f, 19.3f, 2.0f, 2.3f, 2.0f), (44.4f, 22.2f, 2.0f, 1.1f, 1.6f) })
            {
                float y0 = Mathf.Approximately(x, 41.2f) ? 2.14f : 0.14f; bool blk = rng.Next(3) == 0; k.Box(wood2, P(x, y0 - 0.07f, z), V(w + 0.1f, 0.14f, d + 0.1f), 0, 0.5f, true, true); k.Box(blk ? black : wood, P(x, y0 + h / 2, z), V(w, h, d), 0, 0.5f); foreach (int s in new[] { -1, 1 }) { foreach (int e in new[] { -1, 1 }) k.Box(blk ? steel : wood2, P(x + s * (w / 2 - 0.08f), y0 + h / 2, z + e * (d / 2 + 0.015f)), V(0.16f, h, 0.05f), 0, 0.5f, true, true); k.Box(blk ? steel : wood2, P(x, y0 + h / 2 + s * (h / 2 - 0.08f), z + d / 2 + 0.03f), V(w, 0.16f, 0.05f), 0, 0.5f, true, true); k.Box(net, P(x + s * w * 0.22f, y0 + h / 2, z), V(0.06f, h + 0.02f, d + 0.08f), 0, 0.5f, true, true); } if (y0 < 1) BlockArea(x - w / 2, z - d / 2, x + w / 2, z + d / 2);
            }
            Sign(P(44.2f, 1.0f, 20.09f), 0, "THIS SIDE UP (WE THINK)", "#8E2A2A", 1.9f, 0.3f); Sign(P(47.6f, 1.6f, 20.37f), 0, "ART", "#20262B", 0.9f, 0.4f); Sign(P(41f, 1.2f, 20.27f), 0, "NOT ART", "#20262B", 1.3f, 0.36f);
            ForkTruck(k, V(51.6f, 0, 20.4f), -24); BlockArea(50.8f, 19, 52.6f, 22); b = Built(k, "Cargo"); while (b.MoveNext()) yield return null;
            // Benches along the wall.
            k = new Kit(); for (int i = 0; i < 3; i++)
            {
                float x = 58 + i * 6.4f; k.Box(steel, P(x, 0.9f, 15.2f), V(5.2f, 0.07f, 1.3f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(x + s * 2.4f, 0.44f, 15.2f), V(0.1f, 0.88f, 1.1f), 0, 0.5f); k.Box(dark, P(x, 0.32f, 15.2f), V(4.8f, 0.05f, 1.1f), 0, 0.5f, true, true); k.Box(Look.Paint("#39424A"), P(x, 2.1f, 14.12f), V(5.0f, 1.7f, 0.05f), 0, 0.5f, true, true); BlockArea(x - 2.6f, 14, x + 2.6f, 16);
                for (int q = 0; q < 11; q++) { float tx = x - 2.2f + q * 0.44f, len = 0.24f + rng.Next(4) * 0.09f; k.Tube(q % 3 == 0 ? Shapes.Mat(Shapes.Hex("#B23A2E"), 0.4f) : steel, P(tx, 2.55f, 14.19f), P(tx, 2.55f - len, 14.19f), 0.025f, 8); k.Tube(steel, P(tx, 2.55f - len, 14.19f), P(tx, 2.4f - len, 14.19f), 0.05f, 6); } k.Tube(dark, P(x - 1.9f, 0.93f, 14.6f), P(x - 1.6f, 1.55f, 14.9f), 0.025f, 6); k.Cyl(dark, P(x - 1.6f, 1.48f, 15.0f), 0.17f, 0.12f, 14, true, 0.5f, 0.08f); k.Disc(Shapes.Glow(Shapes.Hex("#FFF0CF")), P(x - 1.6f, 1.475f, 15.0f), 0.14f, 14);
            }
            // On the benches: a panel of hull with writing on it, a toaster they keep blaming, a helmet for a very small head.
            var alien = Shapes.Mat(Shapes.Hex("#9FA8AE"), 0.93f); var green = Shapes.Glow(new Color(0.45f, 1.7f, 1.35f)); k.Box(alien, P(58.4f, 1.0f, 15.2f), V(1.5f, 0.06f, 0.8f), Quaternion.Euler(4, 12, 3), Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Box(green, P(57.95f + i * 0.17f, 1.05f, 15.2f), V(0.03f, 0.012f, 0.1f + i % 3 * 0.08f), 12, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#C7CCD1"), 0.85f), P(64.2f, 1.05f, 15.2f), V(0.34f, 0.22f, 0.2f), 14, 0.5f); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(64.2f, 1.165f, 15.2f + s * 0.04f), V(0.26f, 0.006f, 0.03f), 14, 0.5f); Ball(k, alien, P(70.4f, 1.13f, 15.2f), 0.19f, 20); Ball(k, Shapes.Mat(Shapes.Hex("#16301F"), 0.95f), P(70.4f, 1.13f, 15.27f), 0.15f, 18);
            b = Built(k, "Benches"); while (b.MoveNext()) yield return null; Spot("bench0", "What fell off it", V(58.4f, 1.1f, 15.2f), V(2.4f, 0.8f, 1.2f), V(58.5f, 0, 17), 180); Spot("toaster", "The toaster", V(64.2f, 1.1f, 15.2f), V(1.2f, 0.7f, 1.0f), V(64.5f, 0, 17), 180); foreach (float x in new[] { 58f, 64.4f, 70.8f }) UnderLamp(x, 2.7f, 15.7f, "#FFF0CF", 5, 3.4f);
            // Down at the far end, two tall tanks breathe out cold.
            k = new Kit(); foreach (var z in new[] { 19.6f, 25.6f }) { k.Cyl(Shapes.Mat(Shapes.Hex("#D3D8DA"), 0.7f), P(97.2f, 0.5f, z), 2.1f, 6.2f, 32); k.Dome(Shapes.Mat(Shapes.Hex("#D3D8DA"), 0.7f), P(97.2f, 6.7f, z), 2.1f, 0.9f, 32, 5); k.Cyl(dark, P(97.2f, 0, z), 1.9f, 0.5f, 24); foreach (var y in new[] { 1.6f, 3.6f, 5.6f }) k.Ring(steel, P(97.2f, y, z), 2.13f, 0.14f, 32); k.Tube(steel, P(95.1f, 1.0f, z), P(94.4f, 1.0f, z), 0.12f, 10); k.Tube(steel, P(94.4f, 0, z), P(94.4f, 1.3f, z), 0.12f, 10); BlockArea(95, z - 2, 99.4f, z + 2); } k.Tube(steel, P(97.2f, 7.4f, 19.6f), P(97.2f, 7.9f, 25.6f), 0.14f, 10);
            for (int i = 0; i < 9; i++) k.Tube(yellow, P(95.08f, 0.8f + i * 0.6f, 22.3f), P(95.08f, 0.8f + i * 0.6f, 22.9f), 0.025f, 6); foreach (var z in new[] { 22.3f, 22.9f }) k.Tube(yellow, P(95.08f, 0, z), P(95.08f, 7.2f, z), 0.03f, 6); Grid.Block(HouseGrid.ToCell(P(95.2f, 0, 22.6f))); Grid.Block(HouseGrid.ToCell(P(94.4f, 0, 19.6f))); Grid.Block(HouseGrid.ToCell(P(94.4f, 0, 25.6f))); b = Built(k, "Tanks"); while (b.MoveNext()) yield return null; Sign(P(94.98f, 3.0f, 19.6f), 270, "COLD", "#2A6A94", 1.4f, 0.5f); Sign(P(94.98f, 3.0f, 25.6f), 270, "COLDER", "#2A6A94", 1.9f, 0.5f);
        }

        void ForkTruck(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => O + at + q * V(x, y, z); var yellow = Shapes.Mat(Shapes.Hex("#F0B429"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#24282C"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#8E959C"), 0.75f); var tire = Shapes.Mat(Shapes.Hex("#17181A"), 0.2f);
            k.Box(yellow, A(0, 0.62f, -0.3f), V(1.15f, 0.62f, 1.7f), yaw, 0.5f, true, true); k.Box(dark, A(0, 0.85f, -1.12f), V(1.1f, 0.95f, 0.4f), yaw, 0.5f, true, true); k.Box(dark, A(0, 1.0f, -0.5f), V(0.52f, 0.14f, 0.5f), yaw, 0.5f, true, true); k.Box(dark, A(0, 1.32f, -0.74f), V(0.5f, 0.5f, 0.1f), yaw, 0.5f, true, true); k.Tube(dark, A(0, 0.95f, 0.35f), A(0, 1.3f, 0.12f), 0.025f, 6); k.Ring(dark, A(0, 1.3f, 0.1f), 0.17f, 0.03f, 16);
            foreach (int s in new[] { -1, 1 }) { k.Tube(dark, A(s * 0.5f, 0.9f, 0.45f), A(s * 0.46f, 2.15f, 0.2f), 0.035f, 6); k.Tube(dark, A(s * 0.5f, 1.2f, -1.1f), A(s * 0.46f, 2.15f, -0.9f), 0.035f, 6); k.Box(steel, A(s * 0.34f, 1.2f, 0.72f), V(0.1f, 2.3f, 0.12f), yaw, 0.5f, true, true); k.Box(steel, A(s * 0.3f, 0.1f, 1.32f), V(0.12f, 0.05f, 1.15f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(tire, A(s * 0.45f, 0.27f, e * 0.62f - 0.25f), A(s * 0.63f, 0.27f, e * 0.62f - 0.25f), 0.27f, 16); } k.Box(dark, A(0, 2.18f, -0.35f), V(1.0f, 0.06f, 1.25f), yaw, 0.5f, true, true); k.Box(steel, A(0, 0.55f, 0.8f), V(0.9f, 0.1f, 0.05f), yaw, 0.5f, true, true);
        }

        // ---------- The truck lift ----------

        public const float TruckDeep = 10.4f, TruckHigh = 4.6f;

        /// The room a car stands in while it goes up or down: the way out is at foot, facing yaw, and the room runs back from there.
        /// It's the same box at both ends, and only the bands on its walls move.
        public static void TruckRoom(Kit k, Vector3 foot, float yaw, float drop)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => foot + q * V(x, y, z); var wall = Surf.Get("concrete", "#6B7279", 0.5f); var steel = Surf.Get("brushed", "#7C858C", 1); var deck = Surf.Get("brushed", "#5E676E", 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var lamp = Shapes.Glow(Shapes.Hex("#FFE3B5")); const float hw = TruckW / 2, d = TruckDeep;
            k.Box(deck, A(0, -0.05f, -d / 2), V(TruckW, 0.1f, d), yaw, 0.3f); foreach (int s in new[] { -1, 1 }) { k.Box(wall, A(s * (hw + 0.1f), TruckHigh / 2, -d / 2), V(0.2f, TruckHigh + 0.2f, d), yaw, 0.5f); k.Box(yellow, A(s * (hw - 0.55f), 0.01f, -d / 2), V(0.14f, 0.02f, d - 1), yaw, 0.5f); k.Box(steel, A(s * (hw - 0.12f), 0.16f, -d / 2), V(0.2f, 0.32f, d - 0.4f), yaw, 0.5f); }
            k.Box(wall, A(0, TruckHigh / 2, -d - 0.1f), V(TruckW + 0.4f, TruckHigh + 0.2f, 0.2f), yaw, 0.5f); k.Box(steel, A(0, TruckHigh + 0.05f, -d / 2), V(TruckW + 0.2f, 0.1f, d), yaw, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(lamp, A(s * 1.6f, TruckHigh - 0.03f, -d / 2), V(0.24f, 0.05f, d - 3), yaw, 0.5f, false, true); _ = drop;
        }

        /// The light bands on the walls of the truck lift: slide them up or down by up to 1.15 m and it looks like the room moves.
        public static Transform TruckBands(Transform on, Vector3 foot, float yaw)
        {
            var t = new GameObject("Lift bands").transform; t.SetParent(on, false); t.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw, 0)); var k = new Kit(); var band = Shapes.Glow(Shapes.Hex("#B493FF")); var dark = Shapes.Mat(Shapes.Hex("#2A2F35"), 0.4f); const float hw = TruckW / 2, d = TruckDeep;
            for (int i = 0; i < 3; i++) { float y = 0.55f + i * 1.15f; foreach (int s in new[] { -1, 1 }) { k.Box(band, V(s * (hw - 0.01f), y, -d / 2), V(0.03f, 0.07f, d - 0.6f), 0, 0.5f, true, true); k.Box(dark, V(s * (hw - 0.005f), y + 0.5f, -d / 2), V(0.02f, 0.25f, d - 0.6f), 0, 0.5f, true, true); } k.Box(band, V(0, y, -d + 0.01f), V(TruckW - 0.4f, 0.07f, 0.03f), 0, 0.5f, true, true); }
            k.Build(t, "Bands", false).transform.localPosition = Vector3.zero; return t;
        }

        /// A steel shutter made of slats, its foot at the origin, seen from both sides. Scale it up out of the way with ShutterOpen.
        public static Transform MakeShutter(Transform on)
        {
            var t = new GameObject("Shutter").transform; t.SetParent(on, false); var k = new Kit(); var a = Surf.Get("brushed", "#7A838A", 1); var b = Surf.Get("brushed", "#697279", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); for (int i = 0; i < 15; i++) k.Box(i % 2 == 0 ? a : b, V(0, 0.155f + i * 0.31f, 0), V(TruckW, 0.31f, i % 2 == 0 ? 0.1f : 0.07f), 0, 0.5f, true, true); k.Box(yellow, V(0, 0.06f, 0), V(TruckW, 0.12f, 0.13f), 0, 0.5f, true, true); k.Build(t, "Slats").transform.localPosition = Vector3.zero; return t;
        }

        /// The slats fold up into the beam over the door.
        public static void ShutterOpen(Transform t, float open) { if (t == null) return; float s = Mathf.Lerp(1, 0.03f, Mathf.SmoothStep(0, 1, open)); t.localScale = V(1, s, 1); var p = t.position; t.position = new Vector3(p.x, t.parent != null ? ShutterFoot(t) + (1 - s) * 4.65f : p.y, p.z); }
        static readonly Dictionary<Transform, float> shutterFeet = new Dictionary<Transform, float>();
        static float ShutterFoot(Transform t) { if (!shutterFeet.TryGetValue(t, out float y)) { var gone = new List<Transform>(); foreach (var q in shutterFeet.Keys) if (q == null) gone.Add(q); foreach (var q in gone) shutterFeet.Remove(q); shutterFeet[t] = y = t.position.y; } return y; }
        public void TruckOpen(float open) => ShutterOpen(TruckDoor, open);
        /// Where the truck lift's way out is, and which way it faces.
        public Vector3 TruckMouth => P(TruckX, 0, HgZ0 - 0.1f);

        // ---------- The rooms behind the north wall ----------

        IEnumerator ReadyRoom()
        {
            // Lockers with names on them, flight suits, a bench, coffee.
            var k = new Kit(); var steel = Surf.Get("brushed", "#7C858C", 1); var blue = Look.Paint("#40566A"); var dark = Shapes.Mat(Shapes.Hex("#22272C"), 0.4f); var suit = Surf.Get("weave", "#2B2F33", 1); var wood = Look.Wood("#8A6A45", 1); var orange = Surf.Get("weave", "#B8602B", 1);
            for (int i = 0; i < 12; i++) { float x = 25 + i * 0.9f; if (x > 35.4f) break; bool open = i == 4; k.Box(blue, P(x, 1.0f, 72.7f), V(0.86f, 2.0f, 0.56f), 0, 0.5f); if (!open) { k.Box(steel, P(x, 1.0f, 72.41f), V(0.78f, 1.86f, 0.03f), 0, 0.5f, true, true); for (int j = 0; j < 4; j++) k.Box(dark, P(x, 1.62f + j * 0.05f, 72.385f), V(0.4f, 0.018f, 0.01f), 0, 0.5f, true, true); k.Box(dark, P(x + 0.28f, 1.05f, 72.38f), V(0.04f, 0.16f, 0.04f), 0, 0.5f, true, true); } else { k.Box(dark, P(x, 1.0f, 72.415f), V(0.76f, 1.84f, 0.01f), 0, 0.5f, true, true); k.Box(suit, P(x, 1.12f, 72.35f), V(0.46f, 1.2f, 0.12f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Tube(suit, P(x + s * 0.24f, 1.64f, 72.35f), P(x + s * 0.32f, 1.0f, 72.33f), 0.06f, 8); } } BlockArea(24.5f, 72, 36, 73);
            k.Box(wood, P(30, 0.45f, 69.8f), V(4.4f, 0.07f, 0.42f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(30 + s * 1.8f, 0.21f, 69.8f), V(0.08f, 0.42f, 0.36f), 0, 0.5f); BlockArea(28, 69.2f, 32, 70);
            // Four helmets on a shelf, and a board with every flight that never happened.
            k.Box(wood, P(43.7f, 1.5f, 68.5f), V(0.4f, 0.05f, 3.4f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) { Ball(k, i == 2 ? orange : Shapes.Mat(Shapes.Hex("#17191D"), 0.7f), P(43.68f, 1.68f, 67.2f + i * 0.86f), 0.16f, 18); Ball(k, Shapes.Mat(Shapes.Hex("#6E5A26"), 0.95f), P(43.62f, 1.68f, 67.2f + i * 0.86f), 0.13f, 16); }
            k.Box(steel, P(24.06f, 1.65f, 68), V(0.05f, 1.5f, 4.2f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#EEF0EC"), 0.5f), P(24.095f, 1.65f, 68), V(0.02f, 1.36f, 4.06f), 0, 0.5f, true, true); var ink = new[] { Shapes.Mat(Shapes.Hex("#223A8A"), 0.2f), Shapes.Mat(Shapes.Hex("#B0322A"), 0.2f), Shapes.Mat(Shapes.Hex("#22272C"), 0.2f) }; var rng = new System.Random(3); for (int r = 0; r < 7; r++) for (int c = 0; c < 4; c++) k.Box(ink[(r * 3 + c) % 3], P(24.108f, 2.2f - r * 0.17f, 66.5f + c * 1.0f), V(0.004f, 0.035f, 0.3f + (float)rng.NextDouble() * 0.45f), 0, 0.5f, true, true);
            // The table where the night gets planned: the coast under glass, three pins, a thread and a jet the size of your thumb.
            var top = Shapes.Mat(Shapes.Hex("#16324A"), 0.6f); var land = Shapes.Mat(Shapes.Hex("#6E7D4E"), 0.3f); var sand = Shapes.Mat(Shapes.Hex("#CDB37F"), 0.3f); var pale = Shapes.Mat(Shapes.Hex("#E9E6DA"), 0.3f); var red = Shapes.Mat(Shapes.Hex("#C2352B"), 0.4f); const float tx = 38, tz = 66.4f;
            k.Box(wood, P(tx, 0.86f, tz), V(3.4f, 0.09f, 1.9f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) { k.Box(dark, P(tx + s * 1.3f, 0.41f, tz), V(0.12f, 0.82f, 1.4f), 0, 0.5f); k.Box(steel, P(tx + s * 1.3f, 0.03f, tz), V(0.2f, 0.06f, 1.7f), 0, 0.5f); } k.Box(top, P(tx, 0.912f, tz), V(3.1f, 0.014f, 1.6f), 0, 0.5f, true); k.Box(land, P(tx + 0.1f, 0.922f, tz + 0.22f), V(2.9f, 0.018f, 1.12f), 0, 0.5f, true); k.Box(sand, P(tx + 0.1f, 0.921f, tz - 0.38f), V(2.9f, 0.014f, 0.1f), 0, 0.5f, true);
            for (int i = 0; i < 5; i++) k.Cyl(i % 2 == 0 ? pale : land, P(tx - 1.15f + i % 3 * 0.17f, 0.93f, tz + 0.2f + i * 0.13f), 0.12f, 0.1f + i % 2 * 0.06f, 7, true, 0.5f, 0.01f); foreach (int s in new[] { -1, 1 }) k.Box(pale, P(tx + 0.75f, 0.934f, tz + 0.3f + s * 0.1f), V(0.6f, 0.006f, 0.035f), 0, 0.5f, true); for (int i = 0; i < 18; i++) k.Box(pale, P(tx - 0.3f + i % 6 * 0.11f, 0.945f, tz + 0.1f + i / 6 * 0.12f), V(0.06f, 0.03f + i * 7 % 4 * 0.014f, 0.06f), 0, 0.5f, true);
            var pins = new[] { P(tx + 0.75f, 0.97f, tz + 0.4f), P(tx + 0.5f, 1.02f, tz - 0.62f), P(tx - 1.02f, 1.1f, tz + 0.34f), P(tx - 0.5f, 1.02f, tz + 0.66f) }; for (int i = 0; i < 4; i++) { k.Tube(steel, new Vector3(pins[i].x, P(0, 0.92f, 0).y, pins[i].z), pins[i], 0.005f, 6); Ball(k, red, pins[i], 0.022f, 10); k.Tube(red, pins[i], pins[(i + 1) % 4], 0.003f, 5); }
            k.Box(dark, P(tx + 1.1f, 0.97f, tz + 0.05f), V(0.05f, 0.03f, 0.22f), 30, 0.5f, true, true); k.Box(dark, P(tx + 1.1f, 0.965f, tz + 0.02f), V(0.2f, 0.012f, 0.09f), 30, 0.5f, true, true); k.Box(pale, P(tx + 1.25f, 0.925f, tz - 0.6f), V(0.3f, 0.02f, 0.21f), 12, 0.5f, true); BlockArea(36, 65, 40, 68);
            // Under the helmets, the parachutes on their hooks; a couch for whoever isn't flying; the squadron on the wall, faces scratched out.
            for (int i = 0; i < 5; i++) { float z = 64 + i * 0.8f; k.Box(i == 3 ? orange : suit, P(43.78f, 0.82f, z), V(0.3f, 0.62f, 0.46f), 0, 0.5f, true, true); k.Box(steel, P(43.9f, 1.22f, z), V(0.08f, 0.04f, 0.1f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(43.62f, 0.86f, z + s * 0.13f), V(0.02f, 0.7f, 0.05f), 0, 0.5f, true, true); } BlockArea(43, 63.4f, 44, 68);
            var hide = Shapes.Mat(Shapes.Hex("#4A2F22"), 0.45f); k.Box(dark, P(28, 0.12f, 63.7f), V(2.6f, 0.1f, 0.9f), 0, 0.5f); for (int i = 0; i < 3; i++) { k.Box(hide, P(27.2f + i * 0.8f, 0.34f, 63.74f), V(0.78f, 0.26f, 0.8f), 0, 0.5f); k.Box(hide, P(27.2f + i * 0.8f, 0.68f, 63.36f), V(0.76f, 0.5f, 0.2f), 0, 0.5f); } foreach (int s in new[] { -1, 1 }) k.Box(hide, P(28 + s * 1.3f, 0.42f, 63.7f), V(0.18f, 0.5f, 0.92f), 0, 0.5f); BlockArea(26, 63, 30, 64.4f); k.Box(wood, P(28, 0.36f, 65.6f), V(1.5f, 0.06f, 0.7f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(28 + s * 0.6f, 0.17f, 65.6f), V(0.06f, 0.34f, 0.6f), 0, 0.5f); for (int i = 0; i < 3; i++) k.Box(i == 1 ? red : pale, P(27.7f + i * 0.25f, 0.4f + i * 0.008f, 65.55f), V(0.22f, 0.012f, 0.3f), i * 14, 0.5f, true); BlockArea(27, 65, 29, 66);
            for (int i = 0; i < 6; i++) { float x = i < 3 ? 26.4f + i * 1.1f : 36.2f + (i - 3) * 1.5f, h = i % 2 == 0 ? 0.62f : 0.5f; k.Box(dark, P(x, 1.75f, 63.03f), V(i < 3 ? 0.8f : 1.1f, h, 0.04f), 0, 0.5f, true, true); k.Box(pale, P(x, 1.75f, 63.055f), V(i < 3 ? 0.7f : 1.0f, h - 0.1f, 0.012f), 0, 0.5f, true, true); k.Box(top, P(x, 1.8f, 63.064f), V(i < 3 ? 0.58f : 0.86f, h - 0.24f, 0.01f), 0, 0.5f, true, true); for (int j = 0; j < 4; j++) { float px = x + (j - 1.5f) * (i < 3 ? 0.13f : 0.2f); k.Box(suit, P(px, 1.71f, 63.072f), V(0.08f, 0.15f, 0.008f), 0, 0.5f, true, true); k.Box(pale, P(px, 1.82f, 63.072f), V(0.045f, 0.055f, 0.008f), 0, 0.5f, true, true); } }
            // The coffee corner.
            k.Box(Look.Paint("#4B5B66"), P(41.5f, 0.45f, 72.6f), V(3.4f, 0.9f, 0.7f), 0, 0.5f); k.Box(steel, P(41.5f, 0.92f, 72.6f), V(3.5f, 0.05f, 0.76f), 0, 0.5f, true, true); k.Box(dark, P(40.8f, 1.16f, 72.68f), V(0.34f, 0.44f, 0.36f), 0, 0.5f); k.Cyl(Town.Fit.HouseGlass, P(40.8f, 0.98f, 72.48f), 0.08f, 0.15f, 14); k.Cyl(Shapes.Mat(Shapes.Hex("#2A160C"), 0.8f), P(40.8f, 0.985f, 72.48f), 0.075f, 0.08f, 14); for (int i = 0; i < 5; i++) k.Cyl(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E9E6DC" : "#C9402F"), 0.4f), P(41.4f + i * 0.17f, 0.945f, 72.55f + i % 2 * 0.1f), 0.04f, 0.1f, 12); BlockArea(39.8f, 72, 43.2f, 73);
            var b = Built(k, "Ready room"); while (b.MoveNext()) yield return null; Sign(P(33, 2.95f, 61.93f), 180, "PILOTS", "#20262B", 1.9f, 0.34f); Sign(P(24.1f, 2.62f, 68), 90, "FLIGHTS THAT DID NOT HAPPEN", "#20262B", 3.2f, 0.26f); foreach (var (x, z) in new[] { (28.5f, 67f), (36f, 67f), (41f, 70f) }) { k = new Kit(); k.Box(Shapes.Glow(Shapes.Hex("#F0F5FF")), P(x, 3.36f, z), V(1.6f, 0.06f, 0.3f), 0, 0.5f, false, true); k.Build(root, "Tube", false); UnderLamp(x, 2.9f, z, "#EEF3FF", 8, 6); }
            Rug(V(28, 0, 65.4f), V(4.2f, 0, 3.4f), "#7A2E2A"); foreach (var (x, z, yaw) in new[] { (37.2f, 68.3f, 180f), (38.8f, 68.3f, 180f), (37.2f, 64.5f, 0f), (38.8f, 64.5f, 0f) }) Put(new[] { "chairDesk", "officeChair" }, V(x, 0, z), yaw, V(0.7f, 1.1f, 0.7f)); Put(new[] { "pottedPlant" }, V(24.8f, 0, 63.8f), 0, V(0.6f, 1.5f, 0.6f)); Put(new[] { "trashcan" }, V(39.4f, 0, 72.5f), 0, V(0.42f, 0.7f, 0.42f)); Put(new[] { "vending" }, V(37.6f, 0, 72.5f), 180, V(1.0f, 1.9f, 0.8f)); Put(new[] { "waterCooler" }, V(43.5f, 0, 70.6f), 270, V(0.4f, 1.3f, 0.4f)); yield return null;
            Spot("flightboard", "The flight board", V(24.2f, 1.6f, 68), V(0.4f, 1.6f, 4), V(26, 0, 68.5f), 270); Spot("coffee7", "Coffee", V(40.8f, 1.2f, 72.6f), V(1.2f, 0.9f, 0.8f), V(40.5f, 0, 71), 0); Spot("suits", "Flight suits", V(29, 1.2f, 72.5f), V(3, 2, 0.8f), V(28.5f, 0, 71), 0); yield return null;
        }

        IEnumerator ControlRoom()
        {
            // A long desk of screens under the window, and one big clock with four hands.
            var k = new Kit(); var steel = Surf.Get("brushed", "#7C858C", 1); var dark = Shapes.Mat(Shapes.Hex("#1B1F23"), 0.5f); var desk = Look.Wood("#4A3526", 1); var glass = Town.Fit.HouseGlass; var green = Shapes.Glow(Shapes.Hex("#3DE08A")); var amber = Shapes.Glow(Shapes.Hex("#FFB02E")); var blue = Shapes.Glow(Shapes.Hex("#6FC4FF")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var deep = Shapes.Glow(new Color(0.01f, 0.05f, 0.05f));
            k.Box(steel, P(60, 0.52f, 62.5f), V(10, 1.04f, 1), 0, 0.5f, true, true); k.Box(steel, P(60, 2.55f, 62.5f), V(10, 0.12f, 1), 0, 0.5f, true, true); for (int i = 0; i <= 4; i++) k.Box(steel, P(55 + i * 2.5f, 1.8f, 62.5f), V(0.1f, 1.5f, 0.12f), 0, 0.5f, true, true); k.Box(glass, P(60, 1.8f, 62.5f), V(9.9f, 1.46f, 0.02f), 0, 0.5f, true, true); BlockArea(55, 62, 65, 63);
            k.Box(desk, P(60, 0.78f, 64.0f), V(9.6f, 0.08f, 1.1f), 0, 0.5f, true, true); foreach (var x in new[] { 55.4f, 58.5f, 61.5f, 64.6f }) k.Box(dark, P(x, 0.38f, 64), V(0.12f, 0.76f, 1.0f), 0, 0.5f); BlockArea(55, 63, 65, 65); var rng = new System.Random(12);
            for (int i = 0; i < 6; i++)
            {
                float x = 56 + i * 1.6f; k.Box(dark, P(x, 1.12f, 63.75f), V(1.3f, 0.55f, 0.08f), 0, 0.5f, true, true); k.Box(deep, P(x, 1.12f, 63.795f), V(1.22f, 0.47f, 0.01f), 0, 0.5f, true, true); float z = 63.803f;
                if (i % 3 == 0) { for (int q = 0; q < 20; q++) { float a = q * Mathf.PI / 10, a2 = (q + 1) * Mathf.PI / 10; foreach (var r in new[] { 0.08f, 0.19f }) k.Tube(green, P(x + Mathf.Cos(a) * r, 1.12f + Mathf.Sin(a) * r, z), P(x + Mathf.Cos(a2) * r, 1.12f + Mathf.Sin(a2) * r, z), 0.003f, 4, false); } k.Tube(green, P(x, 1.12f, z), P(x + 0.14f, 1.25f, z), 0.004f, 4, false); foreach (var (px, py) in new[] { (0.1f, 0.05f), (-0.12f, 0.08f), (0.03f, -0.13f) }) k.Box(red, P(x + px, 1.12f + py, z + 0.004f), V(0.018f, 0.018f, 0.004f), 0, 0.5f, true, true); }
                else if (i % 3 == 1) for (int q = 0; q < 9; q++) k.Box(q % 4 == 1 ? amber : blue, P(x - 0.3f + (float)rng.NextDouble() * 0.1f, 1.31f - q * 0.047f, z), V(0.3f + (float)rng.NextDouble() * 0.3f, 0.018f, 0.004f), 0, 0.5f, true, true);
                else { float last = 1.12f; for (int q = 0; q < 28; q++) { float y = 1.12f + Mathf.Sin(q * 0.9f) * 0.12f * Mathf.Sin(q * 0.23f); k.Tube(green, P(x - 0.56f + q * 0.04f, last, z), P(x - 0.52f + q * 0.04f, y, z), 0.004f, 4, false); last = y; } }
                for (int q = 0; q < 10; q++) k.Box(rng.Next(5) == 0 ? amber : steel, P(x - 0.45f + q * 0.1f, 0.835f, 64.2f), V(0.07f, 0.03f, 0.07f), 0, 0.5f);
            }
            // Back wall: the runways up top, in lights, and what's under them.
            k.Box(dark, P(58, 1.9f, 72.95f), V(8, 2.0f, 0.06f), 0, 0.5f, true, true); foreach (var (x0, y0, x1, y1) in new[] { (55.2f, 1.2f, 55.2f, 2.5f), (60.8f, 1.2f, 60.8f, 2.5f), (54.8f, 2.65f, 61.2f, 2.65f) }) { for (int i = 0; i <= 16; i++) foreach (int s in new[] { -1, 1 }) { bool ew = Mathf.Abs(y1 - y0) < 0.01f; k.Box(i % 8 == 0 ? red : amber, P(Mathf.Lerp(x0, x1, i / 16f) + (ew ? 0 : s * 0.09f), Mathf.Lerp(y0, y1, i / 16f) + (ew ? s * 0.09f : 0), 72.91f), V(0.03f, 0.03f, 0.02f), 0, 0.5f, true, true); } } k.Box(blue, P(55.75f, 1.55f, 72.91f), V(0.22f, 0.26f, 0.02f), 0, 0.5f, true, true);
            foreach (var x in new[] { 50.5f, 65.5f }) { k.Box(steel, P(x, 0.66f, 72.4f), V(1.2f, 1.32f, 0.7f), 0, 0.5f); for (int i = 0; i < 4; i++) { k.Box(dark, P(x, 0.2f + i * 0.31f, 72.04f), V(1.1f, 0.27f, 0.02f), 0, 0.5f, true, true); k.Box(steel, P(x, 0.2f + i * 0.31f, 72.02f), V(0.24f, 0.03f, 0.03f), 0, 0.5f, true, true); } BlockArea(x - 0.6f, 72, x + 0.6f, 73); }
            var b = Built(k, "Control room"); while (b.MoveNext()) yield return null; Sign(P(52, 2.95f, 61.93f), 180, "CONTROL", "#20262B", 2.1f, 0.34f); Sign(P(58, 3.1f, 72.9f), 180, "WHAT THEY THINK IS UP THERE", "#20262B", 4.4f, 0.26f); foreach (var (x, z) in new[] { (54f, 68.5f), (62f, 68.5f) }) UnderLamp(x, 2.9f, z, "#BFD8FF", 9, 5); UnderLamp(60, 1.7f, 64.8f, "#7FE8C0", 5, 2);
            Spot("tower0", "The console", V(60, 1.1f, 64), V(3, 0.9f, 1), V(60.5f, 0, 65.6f), 180); foreach (var x in new[] { 57f, 63f }) { Put(new[] { "chairDesk", "officeChair" }, V(x, 0, 65.6f), 0, V(0.7f, 1.1f, 0.7f)); yield return null; }
        }

        // ---------- Elevator, train door, people ----------

        IEnumerator HangarCrew()
        {
            var k = new Kit(); LevelLift(k, 16, HgZ1, "7", "#20262B"); var steel = Surf.Get("brushed", "#7C858C", 1); var dark = Shapes.Mat(Shapes.Hex("#22272C"), 0.4f); var green = Shapes.Glow(Shapes.Hex("#58E07A")); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f);
            // The steel door at the end of the line.
            foreach (var (z, s) in new[] { (31f, -1), (33f, 1) }) k.Box(steel, P(3, 1.25f, z + s * 0.05f), V(2.2f, 2.5f, 0.1f), 0, 0.5f); k.Box(steel, P(3, 2.55f, 32), V(2.2f, 0.1f, 2.2f), 0, 0.5f, true, true); k.Box(dark, P(1.96f, 1.22f, 32), V(0.08f, 2.44f, 2), 0, 0.5f); k.Box(steel, P(2.03f, 1.1f, 32), V(0.07f, 2.16f, 1.2f), 0, 0.5f, true, true); foreach (var y in new[] { 0.35f, 1.1f, 1.85f }) k.Box(dark, P(2.075f, y, 32), V(0.03f, 0.1f, 1.1f), 0, 0.5f, true, true); k.Box(green, P(2.03f, 2.32f, 32), V(0.03f, 0.12f, 0.7f), 0, 0.5f, true, true); k.Tube(bronze, P(2.13f, 0.95f, 31.6f), P(2.13f, 1.3f, 31.6f), 0.02f, 8);
            var b = Built(k, "Ways in"); while (b.MoveNext()) yield return null; UnderLamp(3.2f, 2.2f, 32, "#E6FFEC", 4, 2); Sign(P(5.12f, 2.95f, 32), 90, "THE DEEP LINE", "#A5803A", 2.4f, 0.36f); Station(BoxAt("The Deep Line", V(2.2f, 1.1f, 32), V(0.5f, 2.2f, 1.6f)), "metro", "The Deep Line", V(3.5f, 0, 32.5f), 270); yield return null;
            Person("captain", "The captain", "Suit_Female", 3, 5, 106, 0, V(43.5f, 0, 47.5f), 230, false); yield return null; Person("engineer1", "Engineer", "Doctor_Female_Young", 1, 2, 100, 3, V(60.5f, 0, 16.6f), 190, false); yield return null; Person("engineer2", "Engineer", "Casual_Bald", 4, 0, 100, 1, V(77.5f, 0, 26.4f), 340, false); yield return null; Person("loader", "Loadmaster", "Worker_Female", 2, 6, 103, 4, V(49.6f, 0, 23.5f), 300, false); yield return null; Person("control", "Control", "Suit_Male", 2, 3, 102, 0, V(63.5f, 0, 66.5f), 200, false); yield return null;
            Motion.Walker(P(12, 0, 17.0f), P(90, 0, 17.0f), "Worker_Female", 3, 0.2f, false); yield return null; Motion.Walker(P(92, 0, 58), P(46, 0, 58), "Casual3_Male", 6, 0.6f, false); yield return null;
        }

        /// The light on the saucer breathes and the map turns, every frame you're down here.
        public Vector3 PlateButton => P(PlateMid.x + PlateW / 2 + 1.6f, 1.3f, PlateMid.z - 4);
    }
}
