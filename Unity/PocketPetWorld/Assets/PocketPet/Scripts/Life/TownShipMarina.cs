using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Marinas and canals full of boats you can board. Far off each is a plain copy; come near and the real one takes its place,
    /// so forty of them in a harbor cost no more than the two or three beside you. Plus the houseboat: somebody's home on the water.
    public partial class Town
    {
        class Dozer { public string Id; public Transform Root; public Vector3 At; public Func<ShipStop> Make; public GameObject Plain; public ShipStop On; }
        static readonly List<Dozer> dozers = new List<Dozer>();
        const float WakeAt = 105, DozeAt = 165;
        static void Doze(string id, Transform root, Vector3 at, GameObject plain, Func<ShipStop> make) => dozers.Add(new Dozer { Id = id, Root = root, At = at, Plain = plain, Make = make });
        /// Tests: where the boats whose id holds `part` lie, asleep or not.
        public static List<(string id, Vector3 at)> Dozing(string part) { var l = new List<(string, Vector3)>(); foreach (var d in dozers) if (d.Root != null && d.Id.Contains(part)) l.Add((d.Id, d.At)); return l; }
        /// Before the ships' own step, once a frame: at most one boat comes or goes.
        static void DozeTick(Vector3 cam)
        {
            Dozer wake = null, rest = null; float best = WakeAt, far = DozeAt;
            for (int i = dozers.Count - 1; i >= 0; i--)
            {
                var d = dozers[i]; if (d.Root == null) { dozers.RemoveAt(i); continue; } float m = (d.At - cam).magnitude; bool up = d.On != null && d.On.G != null;
                if (!up && m < best) { best = m; wake = d; } else if (up && m > far && Vessel.Here != d.On.V && shipMaking != d.On) { far = m; rest = d; }
            }
            if (wake != null) { wake.On = wake.Make(); if (wake.Plain != null) wake.Plain.SetActive(false); }
            else if (rest != null) { TakeIn(rest.On.G.gameObject); rest.On = null; if (rest.Plain != null) rest.Plain.SetActive(true); }
        }

        /// A yacht with her stern to the jetty and a gangplank over the gap. `gap`: from her stern to the jetty's edge.
        /// A high quay gets a longer one, so it never gets steep.
        public static float SternGap(bool sail, float high = 0) => (sail ? 0.9f : 1.65f) + Mathf.Max(0, high - 2.6f) * 2;
        public static void MoorStern(Transform root, string id, Vector3 at, float yaw, bool sail, float len, string paint, int seed, float gap, float shore, bool over, GameObject plain) =>
            Doze(id, root, at, plain, () => { var s = MoorBoat(root, id, BoatNames[seed % BoatNames.Length], at, yaw, sail ? 0 : 1, len, paint, seed, seed % 2 == 0 ? 1 : -1, shore, gap, over); return s; });

        /// The gangplank: from the jetty behind her, over the bathing platform, to the gap in the stern rail.
        static void PlankAstern(ShipYard y, float x, float stern, float inside, float deck, float gap, bool over)
        {
            float h = y.V.Shore - y.V.Origin.y, z0 = stern - gap - 0.35f, z1 = stern + inside, q0 = h; if (over) { h += 1.1f; z0 = stern - gap + 0.15f; } var board = Sf("planks", "#C6A577"); var steel = y.Steel; y.V.Floors.Add(new Vessel.Floor { R = Rect.MinMaxRect(x - 0.42f, z0, x + 0.42f, z1), Y0 = h, Y1 = deck, Along = 1 });
            var d = V(0, deck - h, z1 - z0); var q = Quaternion.Euler(-Mathf.Atan2(d.y, d.z) * Mathf.Rad2Deg, 0, 0); var c = V(x, (h + deck) / 2 + 0.015f, (z0 + z1) / 2); y.K.Box(board, c, V(0.7f, 0.05f, d.magnitude + 0.06f), q, Vector2.one * 0.5f, true, true); foreach (int s in new[] { -1, 1 }) y.K.Box(steel, c + V(s * 0.37f, 0.01f, 0), V(0.04f, 0.08f, d.magnitude + 0.06f), q, Vector2.one, true, true);
            for (int i = 1; i < 6; i++) y.K.Box(Pt("#8E6A48", 0.2f), c + q * V(0, 0.032f, d.magnitude * (i / 6f - 0.5f)), V(0.66f, 0.012f, 0.05f), q, Vector2.one, true, true); foreach (float t in new[] { 0.1f, 0.9f }) { var p = V(x - 0.37f, Mathf.Lerp(h, deck, t), Mathf.Lerp(z0, z1, t)); y.K.Tube(steel, p, p + V(0, 0.9f, 0), 0.016f, 6); } y.K.Tube(Pt("#F2EFE6", 0.2f), V(x - 0.37f, Mathf.Lerp(h, deck, 0.1f) + 0.88f, Mathf.Lerp(z0, z1, 0.1f)), V(x - 0.37f, Mathf.Lerp(h, deck, 0.9f) + 0.88f, Mathf.Lerp(z0, z1, 0.9f)), 0.013f, 5, false);
            if (!over) y.V.Gates.Add(Rect.MinMaxRect(x - 0.6f, z0 - 1.0f, x + 0.6f, z0 + 0.5f));
            else
            {
                // A railing along the quay: steps up, a landing over it, and the plank from there.
                float zq = stern - gap; y.Stair(Rect.MinMaxRect(x - 0.5f, zq - 1.9f, x + 0.5f, zq - 0.8f), true, q0, h, board, true, true); var flat = Rect.MinMaxRect(x - 0.5f, zq - 0.8f, x + 0.5f, z0); y.Deck(board, null, flat, h, null, null, true, 0.08f); foreach (float s in new[] { flat.xMin + 0.03f, flat.xMax - 0.03f }) { y.Rail(steel, V(s, h, flat.yMin), V(s, h, flat.yMax), 0.95f); y.Tube(steel, V(s, q0, zq - 0.7f), V(s, h, zq - 0.7f), 0.04f); }
                y.V.Gates.Add(Rect.MinMaxRect(x - 0.6f, zq - 3.0f, x + 0.6f, zq - 1.0f));
            }
            foreach (int s in new[] { -1, 1 }) y.K.Tube(Pt("#E8E0CC", 0.1f), V(x + s * 1.1f, deck - 0.1f, stern + 0.1f), V(x + s * 1.5f, q0 + 0.05f, stern - gap - 0.45f), 0.02f, 5, false);
        }

        // ---------- The houseboat ----------

        const float HomeL = 17.4f, HomeB = 2.5f, HomeDeck = 1.0f, HomeLow = 0.3f, HomeRoof = 2.95f; public const float HomeGate = 7.0f;
        static readonly string[] HomeNames = { "ZONNESCHIJN", "DE ZWAAN", "HOOP DOET LEVEN", "MARIA", "DRIFTWOOD", "STILLE WATER", "DE EEND", "JONGE JAN", "LA PALOMA", "NOORDERLICHT", "VROUWE ANNA" };
        public static float HomeGap(float quay, bool over) => HomeB + 0.15f + Mathf.Max(0.9f, (quay + (over ? 1.1f : 0) - HomeDeck) * 1.15f);
        public static void MoorHome(Transform root, string id, Vector3 at, float yaw, string hull, string cabin, int seed, int e, float gap, float shore, bool over, GameObject plain)
        {
            string name = HomeNames[seed % HomeNames.Length]; Doze(id, root, at, plain, () => { var s = Moor(root, new Vessel(id, name, at, yaw, shore), y => HomeShell(y, hull, cabin, seed, e, gap, over, name), y => HomeThings(y, e, seed), y => HomeRooms(y, seed), 16); s.NearAt = 46; return s; });
        }

        static void HomeShell(ShipYard y, string paint, string cabin, int seed, int e, float gap, bool over, string name)
        {
            const float D = HomeDeck, F = HomeLow, B = HomeB, Z = HomeL / 2; var side = Pt(paint, 0.4f); var deck = Sf("planks", "#9A7E5A"); var wall = seed % 3 == 0 ? Sf("boards", cabin) : Pt(cabin, 0.3f); var lining = Sf("boards", seed % 2 == 0 ? "#D9C6A0" : "#E6DFCF"); var trim = Pt("#F4F1E8", 0.4f); var steel = y.Steel; var r = Rect.MinMaxRect(-1.95f, -6.4f, 1.95f, 5.4f);
            // A flat iron hull with a rubbing strip, tires on the quay side, a white line where the water starts.
            foreach (int s in new[] { -1, 1 }) { y.Box(side, s * (B - 0.12f), s * B, -0.7f, D - 0.06f, -Z, Z); y.Box(trim, s * B, s * (B + 0.02f), 0.12f, 0.2f, -Z, Z); y.Box(Pt("#26282B", 0.2f), s * B, s * (B + 0.07f), D - 0.28f, D - 0.14f, -Z, Z); } foreach (int s in new[] { -1, 1 }) y.Box(side, -B, B, -0.7f, D - 0.06f, s * (Z - 0.12f), s * Z);
            y.Deck(deck, null, Rect.MinMaxRect(-B, -Z, B, Z), D, null, new[] { r }); y.Deck(Sf("planks", "#8E6A48"), null, r, F); for (int i = 0; i < 4; i++) { float z = -6 + i * 3.4f, x = e * (B + 0.12f); y.K.Tube(Pt("#26282B", 0.1f), V(x - 0.08f, 0.5f, z), V(x + 0.08f, 0.5f, z), 0.3f, 14); y.K.Tube(Pt("#D8C9A4", 0.1f), V(x, 0.8f, z), V(x - e * 0.15f, D, z), 0.015f, 4, false); }
            // The cabin: a front door toward the deck, a back door to the little one behind, windows with boxes of flowers.
            var panes = new Notch[4]; for (int i = 0; i < 4; i++) panes[i] = Pan(-5.1f + i * 2.45f, 1.5f, 1.25f, 2.15f); Notch Down(float x) => new Notch { At = x, W = 0.95f, Y0 = D - F - 0.02f, Y1 = D - F + 1.86f }; y.House(wall, lining, r, F, HomeRoof, new[] { Down(0.9f), Pan(-0.8f, 1.2f, 1.25f, 2.15f) }, new[] { Down(0), Pan(-1.25f, 0.8f, 1.25f, 2.15f), Pan(1.25f, 0.8f, 1.25f, 2.15f) }, panes, panes);
            y.Stair(Rect.MinMaxRect(-0.46f, r.yMax - 1.0f, 0.46f, r.yMax), true, F, D, Sf("boards", "#8A5A34"), false); y.Stair(Rect.MinMaxRect(0.44f, r.yMin, 1.36f, r.yMin + 1.0f), true, D, F, Sf("boards", "#8A5A34"), false);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float z = -5.1f + i * 2.45f, x = s * 1.97f; y.Box(trim, x, x + s * 0.05f, F + 2.15f, F + 2.24f, z - 0.85f, z + 0.85f); y.Box(trim, x, x + s * 0.05f, F + 1.16f, F + 1.25f, z - 0.85f, z + 0.85f); foreach (int f in new[] { -1, 1 }) y.Box(trim, x, x + s * 0.05f, F + 1.16f, F + 2.24f, z + f * 0.8f - 0.05f, z + f * 0.8f + 0.05f); if ((i + seed) % 2 == 0) { y.Box(Pt("#8A5A34", 0.2f), x, x + s * 0.24f, F + 0.92f, F + 1.13f, z - 0.7f, z + 0.7f); for (int j = 0; j < 7; j++) y.K.Dome(Pt(new[] { "#E05A7A", "#F2C230", "#F4F0E6", "#4F8A3E" }[(j + seed) % 4], 0.1f), V(x + s * 0.13f, F + 1.1f, z - 0.6f + j * 0.2f), 0.12f, 0.17f, 7, 3); } }
            foreach (var (x, z, s) in new[] { (0f, r.yMax, 1), (0.9f, r.yMin, -1) }) { float a = z + s * 0.02f; foreach (int f in new[] { -1, 1 }) y.Box(trim, x + f * 0.52f - 0.05f, x + f * 0.52f + 0.05f, D, D + 1.9f, a, a + s * 0.05f); y.Box(trim, x - 0.57f, x + 0.57f, D + 1.86f, D + 1.95f, a, a + s * 0.06f); float h = x + (s > 0 ? 0.52f : -0.52f); y.Box(Pt(seed % 2 == 0 ? "#8E2F2A" : "#1F4E3C", 0.4f), h - 0.03f, h + 0.03f, D + 0.02f, D + 1.84f, a + s * 0.05f, a + s * 0.95f); }
            // The roof is the garden: up the steep steps behind, a railing round it.
            const float H = HomeRoof + 0.12f; float sx = -1.35f; y.Deck(seed % 4 == 1 ? Sf("carpet", "#5E8A48") : deck, Pt("#E9E4D8", 0.3f), Rect.MinMaxRect(r.xMin - 0.15f, r.yMin - 0.15f, r.xMax + 0.15f, r.yMax + 0.3f), H, null, null, true, 0.14f); y.Stair(Rect.MinMaxRect(sx - 0.36f, -Z + 0.35f, sx + 0.36f, r.yMin - 0.15f), true, D, H, deck);
            Vector3 C(float x, float z) => V(x, H, z); float xa = r.xMin - 0.1f, xb = r.xMax + 0.1f, za = r.yMin - 0.1f, zb = r.yMax + 0.25f; y.Rail(steel, C(xa, za), C(xa, zb), 0.95f); y.Rail(steel, C(xb, za), C(xb, zb), 0.95f); y.Rail(steel, C(xa, zb), C(xb, zb), 0.95f); y.Rail(steel, C(sx + 0.42f, za), C(xb, za), 0.95f);
            y.K.Cyl(Pt("#26282B", 0.3f), V(1.45f, H, 0.3f), 0.1f, 0.85f, 10); y.K.Cyl(Pt("#26282B", 0.3f), V(1.45f, H + 0.85f, 0.3f), 0.18f, 0.07f, 10); y.Stop(1.34f, 1.56f, H, H + 0.9f, 0.19f, 0.41f);
            // Rails round both decks, open where the steps come down.
            foreach (int s in new[] { -1, 1 }) { y.Rail(steel, V(s * (B - 0.06f), D, -Z + 0.06f), V(s * (B - 0.06f), D, r.yMin - 0.2f), 0.95f); if (s != e) y.Rail(steel, V(s * (B - 0.06f), D, r.yMax + 0.2f), V(s * (B - 0.06f), D, Z - 0.06f), 0.95f); } y.Rail(steel, V(-B + 0.06f, D, Z - 0.06f), V(B - 0.06f, D, Z - 0.06f), 0.95f); y.Rail(steel, V(-B + 0.06f, D, -Z + 0.06f), V(B - 0.06f, D, -Z + 0.06f), 0.95f);
            foreach (int s in new[] { -1, 1 }) y.Say(name, s * (B + 0.03f), 0.55f, 6.9f, s < 0 ? 90 : 270, 2.2f, 0.26f, "#F4F1E8"); y.V.Dry = r; y.V.Roofs.Add(new Vessel.Block { R = r, Y0 = HomeRoof, Y1 = H }); QuaySteps(y, e, gap, over, 2.1f, HomeGate, D);
        }

        static IEnumerator HomeThings(ShipYard y, int e, int seed)
        {
            const float D = HomeDeck, H = HomeRoof + 0.12f; string[] pots = { "#B8643E", "#3F6E8C", "#D9CDB4", "#5E6670" }; for (int i = 0; i < 4; i++) { float x = -e * 2.15f, z = 5.75f + i * 0.72f; y.K.Cyl(Pt(pots[(i + seed) % 4], 0.3f), V(x, D, z), 0.2f, 0.36f, 12, true, 0.5f, 0.25f); y.K.Dome(Pt(i % 2 == 0 ? "#4F8A3E" : "#3E7046", 0.1f), V(x, D + 0.33f, z), 0.3f, 0.5f, 9, 4); for (int j = 0; j < 4; j++) y.K.Dome(Pt(new[] { "#E05A7A", "#F2C230", "#F4F0E6" }[(i + seed) % 3], 0.1f), V(x + Mathf.Cos(j * 1.6f) * 0.2f, D + 0.62f, z + Mathf.Sin(j * 1.6f) * 0.2f), 0.07f, 0.1f, 6, 3); y.Stop(x - 0.24f, x + 0.24f, D, D + 0.7f, z - 0.24f, z + 0.24f); } yield return null;
            // The bicycle that lives on deck, and wood for the stove under a cloth, out back.
            var black = Pt("#1E2124", 0.4f); foreach (float z in new[] { -8.05f, -7.0f }) for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = (i + 1) * Mathf.PI / 7; y.K.Tube(black, V(e * 2.28f, D + 0.36f + Mathf.Sin(a) * 0.33f, z + Mathf.Cos(a) * 0.33f), V(e * 2.28f, D + 0.36f + Mathf.Sin(b) * 0.33f, z + Mathf.Cos(b) * 0.33f), 0.018f, 5, false); } Vector3 W(float h, float z) => V(e * 2.28f, D + h, z); foreach (var (a, b) in new[] { (W(0.36f, -8.05f), W(0.8f, -7.85f)), (W(0.8f, -7.85f), W(0.82f, -7.2f)), (W(0.3f, -7.6f), W(0.8f, -7.85f)), (W(0.3f, -7.6f), W(0.82f, -7.2f)), (W(0.36f, -7.0f), W(1, -7.25f)), (W(0.3f, -7.6f), W(0.36f, -8.05f)) }) y.K.Tube(black, a, b, 0.02f, 6, false); y.K.Box(Pt("#6E4630", 0.3f), W(0.9f, -7.87f), V(0.14f, 0.06f, 0.26f), 0, 1); y.K.Tube(black, V(e * 2.05f, D + 1.02f, -7.28f), V(e * 2.45f, D + 1.02f, -7.28f), 0.02f, 6); y.Stop(e * 2.1f, e * 2.45f, D, D + 1, -8.4f, -6.66f);
            for (int i = 0; i < 9; i++) y.K.Tube(Sf("boards", "#A57A50"), V(-0.5f, D + 0.1f + i / 3 * 0.17f, -8.3f + i % 3 * 0.18f), V(0.4f, D + 0.1f + i / 3 * 0.17f, -8.3f + i % 3 * 0.18f), 0.085f, 8); y.Stop(-0.5f, 0.4f, D, D + 0.5f, -8.42f, -7.84f); yield return null;
            // Up top: chairs and a table or a row of panels that make the power, herbs in a box.
            if (seed % 3 == 1) for (int i = 0; i < 3; i++) { y.K.Box(Pt("#22324E", 0.8f), V(0.2f, H + 0.3f, -4.6f + i * 1.35f), V(2.3f, 0.05f, 1.2f), Quaternion.Euler(-16, 0, 0), Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) y.K.Tube(y.Steel, V(0.2f + s, H, -4.2f + i * 1.35f), V(0.2f + s, H + 0.4f, -4.2f + i * 1.35f), 0.02f, 5); y.Stop(-0.95f, 1.35f, H, H + 0.55f, -5.2f + i * 1.35f, -4 + i * 1.35f); }
            else { y.Put("sunLounger", 0.9f, H, -3.6f, 0, 0.7f, 0.75f, 1.9f); y.Put("sunLounger", -0.2f, H, -3.6f, 0, 0.7f, 0.75f, 1.9f); var sun = y.Use("homelounger", "Sun lounger", V(-0.2f, H + 0.4f, -3.6f), V(0.8f, 0.8f, 1.9f), V(-1.1f, H, -3.4f), 90, H + 0.42f, V(-0.2f, 0, -3.6f), 0); sun.Add(new Act { Name = "Lie in the sun", Minutes = 40, Pose = Pose.Lie, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, 40f) }, Line = "A tour boat waves. You wave back." }); } yield return null;
            y.Put("tableRound", -0.5f, H, 3.2f, 0, 1.1f, 0.75f, 1.1f); foreach (int s in new[] { -1, 1 }) y.Put("chairCushion", -0.5f, H, 3.2f + s * 0.9f, s > 0 ? 0 : 180, 0.46f, 0.9f, 0.46f); y.Put("parasol", -0.5f, H + 0.02f, 3.2f, 0, 2.3f, 2.4f, 2.3f, false); y.Bulk(Sf("boards", "#8A5A34"), 1.2f, 1.9f, H, H + 0.4f, 2.0f, 5.0f); for (int i = 0; i < 10; i++) y.K.Dome(Pt(i % 3 == 0 ? "#6E9A4A" : i % 3 == 1 ? "#4F8A3E" : "#8EB05A", 0.1f), V(1.55f + (i % 2 - 0.5f) * 0.3f, H + 0.38f, 2.2f + i * 0.28f), 0.18f, 0.22f + i % 4 * 0.06f, 7, 3);
            yield return y.Up("Roof garden");
        }

        static IEnumerator HomeRooms(ShipYard y, int seed)
        {
            const float F = HomeLow; var wood = Sf("boards", "#9A6A42"); var dark = Pt("#26282B", 0.4f); var stone = Sf("marble", "#E6E0D2"); var cloth = Sf("weave", new[] { "#3F6F8F", "#B8553E", "#5F7F5A", "#C9A25E" }[seed % 4]); var lining = Sf("boards", "#E6DFCF"); const float X = 1.84f;
            // Bedroom aft, behind a wall with an open door; then the kitchen; then the living room with the stove.
            y.Wall(lining, lining, false, -3.4f, -1.9f, 1.9f, F, HomeRoof - 0.05f, DoorCut(0.9f, 0.95f, 2.1f)); y.Bulk(wood, -X, -0.3f, F, F + 0.34f, -6.0f, -4.05f); y.Box(Sf("weave", "#F4F0E6"), -X + 0.02f, -0.32f, F + 0.34f, F + 0.54f, -5.98f, -4.07f); y.Box(cloth, -X + 0.01f, -0.3f, F + 0.5f, F + 0.57f, -5.3f, -4.05f); foreach (float x in new[] { -1.45f, -0.7f }) y.K.Box(Sf("weave", "#FBF8F0"), V(x, F + 0.62f, -5.72f), V(0.62f, 0.14f, 0.4f), Quaternion.Euler(14, 0, 0), Vector2.one, true, true); y.Box(wood, -X, -0.3f, F, F + 1.05f, -6.1f, -6.0f); y.Put("bookcaseClosed", 1.55f, F, -4.1f, 270, 0.9f, 1.8f, 0.42f); yield return null;
            y.Bulk(wood, -X, -X + 0.62f, F, F + 0.88f, -3.3f, -0.4f); y.Box(stone, -X, -X + 0.66f, F + 0.88f, F + 0.92f, -3.3f, -0.38f); y.K.Cyl(y.Steel, V(-X + 0.32f, F + 0.92f, -1.0f), 0.19f, 0.014f, 20); y.K.Tube(y.Steel, V(-X + 0.08f, F + 0.92f, -1.0f), V(-X + 0.1f, F + 1.18f, -1.0f), 0.016f, 6); y.K.Tube(y.Steel, V(-X + 0.1f, F + 1.18f, -1.0f), V(-X + 0.28f, F + 1.16f, -1.0f), 0.016f, 6); y.Box(dark, -X + 0.08f, -X + 0.58f, F + 0.92f, F + 0.94f, -2.5f, -1.9f); for (int i = 0; i < 4; i++) y.K.Cyl(Pt("#4A5157", 0.5f), V(-X + 0.2f + i % 2 * 0.26f, F + 0.94f, -2.35f + i / 2 * 0.3f), 0.09f, 0.02f, 12); y.K.Cyl(Pt("#C9402E", 0.5f), V(-X + 0.46f, F + 0.96f, -2.05f), 0.1f, 0.14f, 14, true, 0.5f, 0.12f); y.Put("kitchenFridgeSmall", -X + 0.32f, F + 0.0f, -0.02f, 90, 0.6f, 1.1f, 0.6f); yield return null;
            for (int i = 0; i < 5; i++) { y.K.Cyl(Pt(new[] { "#F2EFE6", "#3F6E8C", "#C9402E" }[i % 3], 0.5f), V(-X + 0.1f, F + 2.32f, -3 + i * 0.5f), 0.05f, 0.1f, 10); } y.Box(wood, -X, -X + 0.2f, F + 2.28f, F + 2.32f, -3.25f, -0.4f); y.Put("table", 1.25f, F, -2.0f, 90, 1.3f, 0.75f, 0.75f); foreach (float d in new[] { -0.38f, 0.38f }) y.Put("chair", 0.62f, F, -2.0f + d, 90, 0.42f, 0.9f, 0.42f, false); y.K.Cyl(Pt("#8EB05A", 0.4f), V(1.3f, F + 0.75f, -2), 0.06f, 0.18f, 10); for (int i = 0; i < 5; i++) y.K.Dome(Pt("#E0702A", 0.1f), V(1.3f + Mathf.Cos(i * 1.3f) * 0.08f, F + 1.02f + i % 2 * 0.05f, -2 + Mathf.Sin(i * 1.3f) * 0.08f), 0.05f, 0.08f, 6, 3); yield return null;
            y.K.Box(Sf("carpet", new[] { "#8E3A32", "#34506E", "#6E7F4E" }[seed % 3]), V(0.1f, F + 0.012f, 2.2f), V(2.0f, 0.02f, 2.2f), 0, 1); y.Bulk(cloth, -X, -X + 0.78f, F, F + 0.4f, 1.1f, 3.2f); y.Box(cloth, -X, -X + 0.2f, F + 0.4f, F + 0.85f, 1.1f, 3.2f); foreach (float z in new[] { 1.1f, 3.06f }) y.Box(cloth, -X, -X + 0.78f, F + 0.4f, F + 0.6f, z, z + 0.14f); foreach (float z in new[] { 1.5f, 2.8f }) y.K.Box(Sf("weave", "#F2E6C8"), V(-X + 0.34f, F + 0.62f, z), V(0.12f, 0.38f, 0.38f), Quaternion.Euler(0, 0, 16), Vector2.one); y.Put("tableCoffee", -0.35f, F, 2.15f, 90, 0.9f, 0.4f, 0.45f);
            // The stove on its tile, its pipe going up through the roof.
            y.Box(stone, 1.0f, X, F, F + 0.05f, -0.2f, 0.8f); y.Bulk(dark, 1.2f, 1.7f, F + 0.05f, F + 0.75f, 0.06f, 0.56f); y.Box(Shapes.Glow(Shapes.Hex("#FF8A3C")), 1.19f, 1.2f, F + 0.25f, F + 0.55f, 0.16f, 0.46f); y.K.Cyl(dark, V(1.45f, F + 0.75f, 0.3f), 0.08f, HomeRoof - F - 0.75f, 10); y.K.Cyl(Pt("#2F5F7A", 0.6f), V(1.36f, F + 0.75f, 0.14f), 0.1f, 0.16f, 12); yield return null;
            y.Box(wood, X - 0.28f, X, F + 0.0f, F + 1.05f, 1.2f, 3.6f); y.Stop(X - 0.28f, X, F, F + 1.05f, 1.2f, 3.6f); for (int j = 0; j < 2; j++) { y.Box(Pt("#3A2A20", 0.2f), X - 0.285f, X - 0.28f, F + 0.1f + j * 0.48f, F + 0.5f + j * 0.48f, 1.26f, 3.54f); for (int i = 0; i < 26; i++) { float z = 1.32f + i * 0.085f; y.Box(Pt(BoxPaint[(i * 5 + j + seed) % 8], 0.2f), X - 0.31f, X - 0.285f, F + 0.1f + j * 0.48f, F + 0.38f + i * 7 % 4 * 0.03f + j * 0.48f, z - 0.035f, z + 0.035f); } } y.Put("radio", X - 0.15f, F + 1.05f, 1.6f, 270, 0.34f, 0.24f, 0.16f, false); y.K.Box(Pt(new[] { "#C9A24E", "#5E8EA8", "#A8553E" }[seed % 3], 0.2f), V(-X - 0.0f, F + 1.75f, 4.3f), V(0.04f, 0.5f, 0.7f), 0, 1); yield return null;
            foreach (float z in new[] { -4.9f, -1.6f, 2.2f }) { y.K.Tube(dark, V(0.2f, HomeRoof, z), V(0.2f, F + 2.25f, z), 0.012f, 4); y.K.Cyl(Pt("#C9A24E", 0.5f), V(0.2f, F + 2.1f, z), 0.2f, 0.16f, 14, true, 0.5f, 0.06f); y.K.Dome(Shapes.Glow(Shapes.Hex("#FFDFA0")), V(0.2f, F + 2.06f, z), 0.07f, 0.09f, 8, 3); } y.Lamp(0.2f, F + 2, 2.0f, 6, 1.7f, "#FFDDAA", false); y.Lamp(0.2f, F + 2, -2.2f, 6, 1.5f, "#FFDDAA", false);
            var bed = y.Use("homebed", "Bed under the window", V(-1.05f, F + 0.5f, -5), V(1.5f, 0.7f, 1.9f), V(0.25f, F, -4.6f), 270, F + 0.56f, V(-1.05f, 0, -5), 0); bed.Add(new Act { Name = "Nap while the water slaps the hull", Minutes = 90, Main = Need.Energy, Gain = 16, Pose = Pose.Lie, Asleep = true, Line = "A duck complains. You don't." });
            var sofa = y.Use("homesofa", "Sofa by the stove", V(-X + 0.4f, F + 0.5f, 2.1f), V(0.8f, 0.9f, 2), V(0.55f, F, 1.1f), 270, F + 0.46f, V(-X + 0.42f, 0, 2.1f), 90); sofa.Add(new Act { Name = "Sit by the stove", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 70, Line = "The whole house rocks when a boat goes by." }); var stove = y.Use("homegalley", "Kitchen", V(-X + 0.3f, F + 0.95f, -2.2f), V(0.7f, 0.7f, 1.2f), V(-0.7f, F, -2.1f), 270); stove.Add(new Act { Name = "Make pancakes", Minutes = 15, Main = Need.Hunger, Gain = 300, Prop = "plate", Line = "With bacon and syrup. Both. It's the law here." });
            if (seed % 3 == 0) y.Hand(seed % 2 == 0 ? "Casual2_Female" : "Casual2_Male", seed, -0.35f, F, -1.5f, 270); yield return y.Up("Houseboat");
        }
    }
}
