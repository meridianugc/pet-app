using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The garage behind the doors on the front of a home for sale out west: a real room with a floor, a light and a workbench.
    /// The doors roll up by themselves as you walk or drive up to them, before you've bought the place too, and come down behind you.
    /// (The garage next door, with the elevator to the vault, is HomeGarage in LifeHomeGarage.cs.)
    public class FrontGarage
    {
        public class Bay { public Transform Door; public GameObject Back; public float X0, X1, Top, Open; public Rect Shut; public int Barred = -1; public float Mid => (X0 + X1) / 2; public float Half => (X1 - X0) / 2; }

        public const float Deep = 6.4f, High = 2.24f;
        public WestEstate.House Home; public Transform Root; public Vector3 At; public float X0, X1, Floor; public readonly List<Bay> Bays = new List<Bay>(); public GameObject Room; public Light Lamp;

        /// The ones standing now.
        public static readonly List<FrontGarage> Standing = new List<FrontGarage>();

        /// Seen from the middle of the house's front: +z is the street, the garage runs back from 0.
        public Vector3 Local(Vector3 p) => Root.InverseTransformPoint(p) - At;
        public Vector3 World(float x, float y, float z) => Root.TransformPoint(At + new Vector3(x, y, z));
        public bool Inside(Vector3 l, float more = 0) => l.x > X0 - more && l.x < X1 + more && l.z < 0.1f && l.z > -Deep - more;
        public Bay Nearest(float x) { Bay best = null; foreach (var b in Bays) if (best == null || Mathf.Abs(b.Mid - x) < Mathf.Abs(best.Mid - x)) best = b; return best; }

        public static void SetDoor(Bay b, float open) { b.Open = open; b.Door.localScale = new Vector3(1, 1 - 0.95f * Mathf.SmoothStep(0, 1, open), 1); }

        /// The view behind you stays in the room with you, or looks in under the door; from outside it never ends up in the room.
        public static Vector3 CameraFit(Vector3 me, Vector3 cam)
        {
            for (int i = 0; i < Standing.Count; i++)
            {
                var g = Standing[i]; if (g.Root == null || (g.Root.TransformPoint(g.At) - me).sqrMagnitude > 700) continue;
                Vector3 c = g.Local(me), p = g.Local(cam); if (c.y < -2.5f || c.y > 2.5f) return cam; float under = g.Floor + 1.88f;
                if (g.Inside(c, 0.2f))
                {
                    if (p.z > -0.3f)
                    {
                        var b = g.Nearest(c.x); p.y = Mathf.Min(p.y, under); float t = Mathf.Clamp(-c.z / Mathf.Max(p.z - c.z, 0.01f), 0.25f, 1), cross = Mathf.Lerp(c.x, p.x, t);
                        p.x = c.x + (Mathf.Clamp(cross, b.X0 + 0.25f, b.X1 - 0.25f) - c.x) / t;
                    }
                    else p = new Vector3(Mathf.Clamp(p.x, g.X0 + 0.25f, g.X1 - 0.25f), Mathf.Min(p.y, High - 0.18f), Mathf.Max(p.z, -Deep + 0.85f));      // in front of the bench and the shelves
                    p.y = Mathf.Max(p.y, g.Floor + 0.4f); return g.Root.TransformPoint(p + g.At);
                }
                if (c.z < 0.1f || p.z > c.z && (c.z > 3 || !g.Bays.Exists(b => Mathf.Abs(c.x - b.Mid) < b.Half && b.Open > 0.5f))) continue;
                // Rolling in: down a little with every metre, so the top of the doorway never cuts the view off.
                if (p.z > c.z) { p.y = Mathf.Min(p.y, under + c.z * 0.5f); return g.Root.TransformPoint(p + g.At); }
                if (p.z < 0.45f && p.x > g.X0 - 0.5f && p.x < g.X1 + 0.5f && p.z > -Deep - 2 && c.z > 0.5f) return g.Root.TransformPoint(Vector3.Lerp(c, p, (c.z - 0.45f) / (c.z - p.z)) + g.At + Vector3.up * 0.4f);
            }
            return cam;
        }
    }

    public partial class Town
    {
        /// Where the garage doors are in the models (Tools/blender/malibu/houses.py): half the width of the street wall, then each door
        /// as from, to and top, in metres in from the corner. The doors themselves are parts called Garage0 and Garage1 (cut_garages.py).
        static readonly Dictionary<string, (float wide, (float a, float b, float top)[] doors)> HouseDoors = new Dictionary<string, (float, (float, float, float)[])>
        {
            { "bluff", (7.6f, new[] { (1.0f, 5.9f, 2.15f) }) }, { "seaglass", (8.0f, new[] { (0.8f, 6.0f, 2.2f) }) }, { "sunset", (8.2f, new[] { (0.7f, 6.3f, 2.2f) }) }, { "overlook", (8.2f, new[] { (0.8f, 6.2f, 2.2f) }) },
            { "casa", (8.4f, new[] { (0.8f, 3.5f, 2.15f), (3.9f, 6.6f, 2.15f) }) }, { "barn", (7.8f, new[] { (0.8f, 6.0f, 2.2f) }) }, { "mid", (8.6f, new[] { (0.8f, 6.2f, 2.2f) }) }, { "cottage", (6.9f, new[] { (0.8f, 5.2f, 2.15f) }) }, { "pacific", (8.8f, new[] { (0.8f, 6.6f, 2.25f) }) },
        };
        /// The simple shape of a house for sale starts behind its garage: it may still stand while you're in there, until all its neighbors are up.
        static bool FarSetBack(West.Home h) => WestEstate.ForSale(h.At) != null && !West.InMountains(h.At.x, h.At.z); const float FarBehind = FrontGarage.Deep + 0.5f;
        /// On which side of a house for sale its garage is (1 or -1; 0 for any other house), and how wide its forecourt has to be there to drive in.
        static (int side, float wide) Forecourt(West.Home h) { if (WestEstate.ForSale(h.At) == null || West.InMountains(h.At.x, h.At.z)) return (0, 6.4f); var lot = HillLot(h.N); var (w, doors) = HouseDoors[lot.Model]; return (lot.Flip ? -1 : 1, Mathf.Max(6.4f, w - doors[0].a + 0.3f)); }

        /// What stops you at a house with a garage you can go into: everything round the room, the piers between its doors, and the doors while they're down.
        FrontGarage OpenGarage(WestEstate.House own, HomeLot lot, GameObject h, Vector3 at, float half, float z0, float z1, float floor)
        {
            var (w, doors) = HouseDoors[lot.Model]; int s = lot.Flip ? -1 : 1; float X(float u) => s * (w - u); float u0 = 0.56f, u1 = doors[doors.Length - 1].b + 0.45f;
            var g = new FrontGarage { Home = own, Root = root, At = at, X0 = Mathf.Min(X(u0), X(u1)), X1 = Mathf.Max(X(u0), X(u1)), Floor = floor };
            Rect R(float xa, float xb, float za, float zb) => Rect.MinMaxRect(at.x + Mathf.Min(xa, xb), za, at.x + Mathf.Max(xa, xb), zb); float back = at.z - FrontGarage.Deep;
            Solids.Add(Rect.MinMaxRect(at.x - half, z0, at.x + half, back)); Solids.Add(R(X(u1), -s * half, back, z1)); Solids.Add(R(X(u0), s * half, back, z1));
            // Along the front: what's left of the wall, and the doors.
            float u = u0; for (int i = 0; i <= doors.Length; i++) { float to = i < doors.Length ? doors[i].a : u1; parcel.Firm.Add(R(X(u), X(to), at.z - 0.24f, z1)); if (i < doors.Length) u = doors[i].b; }
            for (int i = 0; i < doors.Length; i++)
            {
                var (a, b, top) = doors[i]; var panel = Deep(h.transform, "Garage" + i); if (panel == null) { Debug.LogError("[PocketPet] No garage door in " + lot.Model); continue; }
                var pivot = new GameObject("Garage door").transform; pivot.SetParent(h.transform, false); pivot.localPosition = V(0, top, 0); panel.SetParent(pivot, true); foreach (var r in panel.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var bay = new FrontGarage.Bay { Door = pivot, X0 = Mathf.Min(X(a), X(b)), X1 = Mathf.Max(X(a), X(b)), Top = top, Shut = R(X(a), X(b), at.z - 0.2f, at.z) }; parcel.Firm.Add(bay.Shut); g.Bays.Add(bay);
                // Its inside: a flat panel, so no daylight comes through between the boards.
                var k = new Kit(); k.Box(Pt("#D5CFC2", 0.3f), V(w - (a + b) / 2, -top / 2, -0.215f), V(b - a - 0.06f, top - 0.04f, 0.015f), 0, 0.5f, true, true); foreach (float y in new[] { 0.25f, 0.5f, 0.75f }) k.Box(Pt("#A9A395", 0.3f), V(w - (a + b) / 2, -top * y, -0.225f), V(b - a - 0.06f, 0.02f, 0.012f), 0, 0.5f, true, true); bay.Back = k.Build(pivot, "Inside of the door", false, true); bay.Back.SetActive(false);
            }
            // The bench and the shelves along the back wall.
            parcel.Firm.Add(R(X(u0), X(u1), back, back + 0.62f)); parcel.Firm.Add(R(X(u1 - 0.72f), X(u1), back, back + 1.37f)); return g;
        }

        IEnumerator FrontGarageSteps(FrontGarage g, string model)
        {
            var (w, doors) = HouseDoors[model]; var h = g.Home; var at = g.At; int n = h.K, s = Mathf.Abs(g.X1) > Mathf.Abs(g.X0) ? 1 : -1; float wide = g.X1 - g.X0, y0 = g.Floor; const float D = FrontGarage.Deep, H = FrontGarage.High;
            var room = new GameObject("Front garage"); room.transform.SetParent(root, false); room.transform.localPosition = at; g.Room = room; var k = new Kit { Chart = true }; var lit = new Kit();
            // u: metres in from the outer wall. Everything is the other way round in a mirrored house.
            float outer = s > 0 ? g.X1 : g.X0; float X(float u) => outer - s * u;
            void B(Material m, float u, float y, float z, float du, float dy, float dz) => k.Box(m, V(X(u + du / 2), y + dy / 2, z + dz / 2), V(du, dy, dz), 0, 0.5f, true, true);
            bool spanish = h.Look == "spanish", beach = h.Look == "beach"; var wall = spanish ? Sf("stucco", "#F0E4CC") : h.Look == "ranch" || h.Look == "cottage" || beach ? Sf("boards", "#EFEBE0") : Sf("plaster", "#ECE8DE"); var skirt = Pt("#4A4E54", 0.4f); var concrete = Sf("concrete", "#9A9C9C"); var steel = Pt("#A9B0B6", 0.8f); var dark = Pt("#1E2024", 0.4f); var wood = Sf("timber", "#A37A4E"); var red = Pt("#C8322B", 0.5f); var line = Pt("#F2C14E", 0.4f);
            // Floor and ceiling, three walls, and the inside of the front wall round the doors.
            k.Ground(concrete, Rect.MinMaxRect(g.X0, -D, g.X1, 0), y0); k.Box(wall, V((g.X0 + g.X1) / 2, H + 0.01f, -D / 2 - 0.1f), V(wide, 0.02f, D - 0.2f), 0, 0.5f, false, true);
            B(wall, 0, 0, -D - 0.08f, wide, H, 0.08f); B(wall, -0.08f, 0, -D, 0.08f, H, D - 0.22f); B(wall, wide, 0, -D, 0.08f, H, D - 0.22f); yield return null;
            float u0 = w - Mathf.Abs(outer), from = 0; for (int i = 0; i <= doors.Length; i++) { float to = i < doors.Length ? doors[i].a - u0 : wide; if (to - from > 0.02f) B(wall, from, 0, -0.26f, to - from, H, 0.04f); if (i < doors.Length) { if (H - doors[i].top > 0.02f) B(wall, to, doors[i].top, -0.26f, doors[i].b - doors[i].a, H - doors[i].top, 0.04f); from = doors[i].b - u0; } }
            B(skirt, 0, y0, -D, wide, 0.14f, 0.015f); B(skirt, 0, y0, -D, 0.015f, 0.14f, D - 0.26f); B(skirt, wide - 0.015f, y0, -D, 0.015f, 0.14f, D - 0.26f);
            // The line between two cars, a strip of steel under each door, and a drain.
            float mid = doors.Length > 1 ? (doors[0].b + doors[1].a) / 2 - u0 : (doors[0].a + doors[0].b) / 2 - u0; B(line, mid - 0.05f, y0, -D + 1.1f, 0.1f, 0.006f, D - 1.9f); foreach (var d in doors) B(steel, d.a - u0, y0, -0.2f, d.b - d.a, 0.006f, 0.07f);
            // How the doors run: rails along the ceiling, and the motor between them.
            foreach (var d in doors)
            {
                float a = d.a - u0, b = d.b - u0, c = (a + b) / 2; foreach (float r in new[] { a + 0.03f, b - 0.07f }) { B(steel, r, 0.1f, -0.3f, 0.04f, H - 0.16f, 0.04f); B(steel, r, H - 0.1f, -2.9f, 0.04f, 0.05f, 2.64f); } B(steel, c - 0.03f, H - 0.06f, -3.3f, 0.06f, 0.05f, 3.02f); B(steel, a, H - 0.12f, -0.33f, b - a, 0.05f, 0.05f);
                B(Pt("#E7E9EB", 0.5f), c - 0.17f, H - 0.2f, -3.75f, 0.34f, 0.18f, 0.5f); lit.Box(Shapes.Glow(Shapes.Hex("#FFF3D8")), V(X(c), H - 0.205f, -3.5f), V(0.22f, 0.012f, 0.3f), 0, 0.5f, false, true);
            }
            foreach (float z in new[] { -1.6f, -5.0f }) foreach (float f in new[] { 0.27f, 0.73f }) { float u = wide * f; B(steel, u - 0.62f, H - 0.04f, z - 0.09f, 1.24f, 0.035f, 0.18f); lit.Box(Shapes.Glow(Shapes.Hex("#F4F8FF")), V(X(u), H - 0.047f, z), V(1.16f, 0.012f, 0.12f), 0, 0.5f, false, true); }
            yield return null;
            // Along the back: a workbench with its tools, a red chest, and shelves.
            float bw = Mathf.Min(2.6f, wide * 0.44f), z1 = -D + 0.02f; B(wood, 0.15f, y0 + 0.88f, z1, bw, 0.06f, 0.6f); foreach (float u in new[] { 0.2f, 0.15f + bw - 0.11f }) B(dark, u, y0, z1 + 0.05f, 0.06f, 0.88f, 0.5f); B(wood, 0.2f, y0 + 0.2f, z1 + 0.05f, bw - 0.1f, 0.03f, 0.5f);
            B(Sf("boards", "#8A7258"), 0.2f, y0 + 1.05f, z1, bw - 0.1f, 0.85f, 0.025f); string[] grips = { "#C8322B", "#F2B92E", "#2E6FBF", "#1E2024" };
            for (int i = 0; i < 9; i++) { float u = 0.35f + i * (bw - 0.45f) / 8, tall = 0.2f + (i * 5 + n) % 4 * 0.07f; B(steel, u, y0 + 1.72f - tall, z1 + 0.025f, 0.035f, tall, 0.02f); B(Pt(grips[i % 4], 0.4f), u - 0.005f, y0 + 1.72f - tall - 0.1f, z1 + 0.025f, 0.045f, 0.11f, 0.03f); }
            B(red, 0.35f, y0 + 0.23f, z1 + 0.06f, 0.9f, 0.6f, 0.48f); for (int i = 0; i < 3; i++) B(steel, 0.45f, y0 + 0.36f + i * 0.18f, z1 + 0.54f, 0.7f, 0.02f, 0.02f); B(Pt("#2B4F7A", 0.5f), 1.5f, y0 + 0.94f, z1 + 0.15f, 0.42f, 0.2f, 0.24f); B(steel, 1.56f, y0 + 1.14f, z1 + 0.25f, 0.3f, 0.03f, 0.04f);
            k.Cyl(steel, V(X(0.15f + bw - 0.35f), y0 + 0.94f, z1 + 0.35f), 0.05f, 0.12f, 10); B(dark, 0.15f + bw - 0.47f, y0 + 1.06f, z1 + 0.25f, 0.24f, 0.1f, 0.14f); yield return null;
            float sa = 0.15f + bw + 0.25f, sw = wide - sa - 0.15f; if (sw > 3.2f) { sa += sw - 3.2f; sw = 3.2f; } foreach (float u in new[] { sa, sa + sw - 0.04f }) foreach (float z in new[] { z1, z1 + 0.46f }) B(dark, u, y0, z, 0.04f, 1.95f, 0.04f);
            string[] tins = { "#2E6FBF", "#E0B040", "#3DA35D", "#C8322B", "#EDEFF3" }, bins = { "#D9DDE0", "#C9A46E", "#5C7F99", "#B98A5E" };
            for (int y = 0; y < 4; y++)
            {
                float top = y0 + 0.12f + y * 0.58f; if (top > 1.95f) break; B(steel, sa, top, z1, sw, 0.03f, 0.5f);
                for (float u = sa + 0.1f; u < sa + sw - 0.4f;) { int c = (int)(u * 10) + y * 7 + n; if (c % 3 == 0) { for (int j = 0; j < 2; j++) k.Cyl(Pt(tins[(c + j) % 5], 0.45f), V(X(u + 0.1f + j * 0.2f), top + 0.03f, z1 + 0.25f), 0.085f, 0.2f, 12); u += 0.45f; } else { float bx = 0.34f + c % 4 * 0.05f; if (u + bx > sa + sw - 0.05f) break; B(c % 3 == 1 ? Sf("boards", bins[c % 4]) : Pt(bins[c % 4], 0.35f), u, top + 0.03f, z1 + 0.06f, bx, 0.24f + c % 3 * 0.06f, 0.36f); u += bx + 0.08f; } }
            }
            yield return null;
            // On the side wall: what this family does on a day off.
            if (beach) for (int i = 0; i < 3; i++) { var board = Pt(new[] { "#F2C23A", "#F4F1E8", "#2C7F9E" }[i], 0.6f); B(board, 0.02f, y0 + 0.75f + i * 0.42f, -4.2f, 0.06f, 0.36f, 2.1f); B(steel, 0, y0 + 0.72f + i * 0.42f, -3.7f, 0.12f, 0.025f, 0.03f); B(steel, 0, y0 + 0.72f + i * 0.42f, -2.7f, 0.12f, 0.025f, 0.03f); }
            else
            {
                // A bicycle on two hooks.
                float u = 0.09f, y = y0 + 1.15f; var frame = Pt(new[] { "#C8322B", "#2E6FBF", "#1E8F6A" }[n % 3], 0.6f); Vector3 P(float yy, float zz) => V(X(u), y + yy, zz); void T(Vector3 a, Vector3 b, float r) => k.Tube(frame, a, b, r, 6);
                foreach (float z in new[] { -3.9f, -2.85f }) { var c = P(0, z); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = a + Mathf.PI / 9; k.Tube(dark, c + V(0, Mathf.Sin(a) * 0.33f, Mathf.Cos(a) * 0.33f), c + V(0, Mathf.Sin(b) * 0.33f, Mathf.Cos(b) * 0.33f), 0.02f, 5); if (i % 3 == 0) k.Tube(steel, c, c + V(0, Mathf.Sin(a) * 0.32f, Mathf.Cos(a) * 0.32f), 0.004f, 3); } B(steel, 0, y + 0.34f, z - 0.02f, 0.14f, 0.03f, 0.04f); }
                T(P(0, -3.9f), P(-0.02f, -3.45f), 0.014f); T(P(0, -3.9f), P(0.42f, -3.6f), 0.012f); T(P(-0.02f, -3.45f), P(0.48f, -3.62f), 0.018f); T(P(0.42f, -3.6f), P(0.46f, -3.0f), 0.018f); T(P(-0.02f, -3.45f), P(0.38f, -2.99f), 0.02f); T(P(0, -2.85f), P(0.58f, -3.03f), 0.016f); B(dark, u - 0.05f, y + 0.48f, -3.75f, 0.1f, 0.04f, 0.25f); B(dark, u - 0.06f, y + 0.57f, -3.06f, 0.22f, 0.03f, 0.05f);
            }
            // A stack of spare tires in the corner, and the button for the doors.
            for (int i = 0; i < 3; i++) { k.Cyl(dark, V(X(wide - 0.4f), y0 + i * 0.2f, -D + 1.05f), 0.31f, 0.19f, 20); k.Cyl(steel, V(X(wide - 0.4f), y0 + 0.002f + i * 0.2f, -D + 1.05f), 0.16f, 0.192f, 14); }
            B(Pt("#F4F5F6", 0.5f), wide - 0.02f, y0 + 1.15f, -0.9f, 0.02f, 0.14f, 0.09f); lit.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), V(X(wide - 0.025f), y0 + 1.24f, -0.855f), V(0.012f, 0.025f, 0.025f));
            yield return null; var steps = k.BuildSteps(room.transform, "Garage room", false, true); while (steps.MoveNext()) yield return null; lit.Build(room.transform, "Garage lights", false, true);
            var l = new GameObject("Garage light").AddComponent<Light>(); l.transform.SetParent(room.transform, false); l.transform.localPosition = V((g.X0 + g.X1) / 2, H - 0.45f, -D * 0.52f); l.type = LightType.Point; l.range = 8.5f; l.intensity = 1.5f; l.color = Shapes.Hex("#FFF6E6"); l.shadows = LightShadows.None; g.Lamp = l;
            room.SetActive(false); FrontGarage.Standing.RemoveAll(x => x.Root == null || x.Home == h); FrontGarage.Standing.Add(g);
        }
    }

    public partial class Life
    {
        /// The garages on the front of the western homes: each door rolls up when you come and down again when you've gone.
        void FrontGaragesTick()
        {
            var all = FrontGarage.Standing; if (all.Count == 0) return; var land = Abroad.Here; bool about = land != null && land.Id == "west" && ShopIn == null && !AtWork && Basement.Here == null && !inRide && !garageRide;
            var car = MyCar != null ? MyCar.transform : null; var me = InCar && car != null ? car.position : You.transform.position;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var g = all[i]; if (g.Root == null) { all.RemoveAt(i); continue; }
                var l = g.Local(me); float far = new Vector2(l.x, l.z).magnitude; if (far > 90 && !g.Room.activeSelf && g.Bays[0].Barred == 1) continue;
                bool here = about && far < 40, guests = OwnsHome(HomeOf(g.Home.Key)) == 2 && !g.Inside(l, 0.5f), moving = false;
                foreach (var b in g.Bays)
                {
                    float off = Mathf.Abs(l.x - b.Mid) - b.Half; bool near = false;
                    if (here && !guests) near = InCar ? off < 0.9f && l.z > -FrontGarage.Deep && (l.z < 6.5f || l.z < 13 && Vector3.Dot(car.forward, g.Root.forward) < -0.5f) : off < 1.1f && l.z > -3.4f && l.z < 4.6f;
                    // Never down onto a car that's standing in the doorway.
                    if (!near && !InCar && car != null) { var c = g.Local(car.position); near = Mathf.Abs(c.x - b.Mid) < b.Half + 0.8f && c.z > -2.7f && c.z < 2.6f; }
                    float now = Mathf.MoveTowards(b.Open, near ? 1 : 0, far > 90 ? 1 : Time.deltaTime / 1.3f);
                    if (now != b.Open) { if ((b.Open == 0 || b.Open == 1) && far < 20) Sfx("ui_open_002", 0.3f); FrontGarage.SetDoor(b, now); }
                    moving |= now > 0; int bar = now < 0.8f ? 1 : 0; var west = Abroad.Coast; if (b.Barred == bar || west == null) continue; var parcel = Town.WestParcels.Find(p => p.Root == g.Root); if (parcel == null || !parcel.Filed) continue;
                    b.Barred = bar; west.Bar(parcel.W(b.Shut), parcel.At.y + parcel.Lo, parcel.At.y + parcel.Hi, bar == 1);
                }
                bool show = moving || here && g.Inside(l, 1); if (g.Room.activeSelf != show) { g.Room.SetActive(show); foreach (var b in g.Bays) if (b.Back != null) b.Back.SetActive(show); }
            }
        }
    }
}
