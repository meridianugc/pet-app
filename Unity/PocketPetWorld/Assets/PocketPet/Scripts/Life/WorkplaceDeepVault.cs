using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Under the round table. The Commission's table is a lift: its legs are a drum that goes down into a round shaft, and at the bottom of
    /// that is a door two feet thick and everything they ever kept for themselves.
    public partial class Workplace
    {
        public const float ShaftR = 3.02f, ShaftHop = 16, TableTop = 0.794f, VaultW = 34, VaultD = 46;
        /// Where the table comes to rest down here, and the middle of the vault door.
        public static readonly Vector3 VaultPit = new Vector3(17, 0, 36), DeepDoorway = new Vector3(17, 0, 28.5f), IdolAt = new Vector3(17, 0, 12);

        /// The table itself, and what's laid on it.
        public Transform TableLift { get; private set; } Transform tablePlaces; Vector3 tableMid; bool tableFlat, tableSet;
        /// The four brass lizards in the chamber's floor.
        public readonly Transform[] FloorLizards = new Transform[4]; public static Vector3 LizardSpot(int i) => TableAt + Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward * 6.7f;
        public Transform DeepDoor { get; private set; } Transform deepWheel; bool deepShut = true;
        public GameObject Idol { get; private set; } public GameObject SwapBag { get; private set; }

        /// A square floor or ceiling, 2*half across, with a round hole in the middle.
        void Holed(Kit k, Material m, Vector3 c, float half, float r, bool up, float uv = 1, float halfZ = 0)
        {
            const int n = 48; if (halfZ == 0) halfZ = half; Vector2 U(Vector3 q) => new Vector2(q.x, q.z) * uv; Vector3 Rim(float t) => c + V(Mathf.Cos(t) * r, 0, Mathf.Sin(t) * r); Vector3 Edge(float t) { float a = Mathf.Cos(t), b = Mathf.Sin(t), d = 1 / Mathf.Max(Mathf.Abs(a) / half, Mathf.Abs(b) / halfZ); return c + V(a * d, 0, b * d); }
            for (int i = 0; i < n; i++)
            {
                float t0 = (i + 0.0f) * Mathf.PI * 2 / n, t1 = (i + 1.0f) * Mathf.PI * 2 / n; Vector3 p0 = Rim(t0), p1 = Rim(t1), e0 = Edge(t0), e1 = Edge(t1); if (up) k.Quad(m, p0, p1, e1, e0, U(p0), U(p1), U(e1), U(e0)); else k.Quad(m, p0, e0, e1, p1, U(p0), U(e0), U(e1), U(p1));
                // The square's own corner, when this slice goes round one.
                float mid = Mathf.Atan2(halfZ, half); foreach (float q in new[] { mid, Mathf.PI - mid, Mathf.PI + mid, Mathf.PI * 2 - mid }) if (q > t0 + 1e-3f && q < t1 - 1e-3f) { var x = Edge(q); if (up) k.Tri(m, e0, e1, x, U(e0), U(e1), U(x)); else k.Tri(m, e0, x, e1, U(e0), U(x), U(e1)); }
            }
        }

        /// The shaft between the chamber and the vault, from y0 up to y1: dressed stone, a band of light every so often, four brass rails.
        void ShaftWall(Kit k, Vector3 c, float y0, float y1)
        {
            var stone = Surf.Get("ashlar", "#75695A", 0.9f); var dark = Surf.Get("ashlar", "#4E463D", 0.9f); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.8f); var glow = Shapes.Glow(Shapes.Hex("#FFB95E")); const float step = 1.6f;
            for (int i = Mathf.RoundToInt(y0 / step); i < Mathf.RoundToInt(y1 / step); i++) { var at = c + Vector3.up * (i * step); k.Ring((i % 2 + 2) % 2 == 0 ? stone : dark, at, ShaftR + 0.03f, step - 0.2f, 48, 0, 360, true); k.Ring(brass, at + Vector3.up * (step - 0.2f), ShaftR, 0.05f, 48, 0, 360, true); k.Ring(glow, at + Vector3.up * (step - 0.15f), ShaftR + 0.04f, 0.1f, 48, 0, 360, true); k.Ring(brass, at + Vector3.up * (step - 0.05f), ShaftR, 0.05f, 48, 0, 360, true); }
            for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward; k.Box(brass, c + d * (ShaftR + 0.0f) + Vector3.up * (y0 + y1) / 2, V(0.1f, y1 - y0, 0.05f), i * 90 + 45, 0.5f); }
        }

        /// The round table, round c. Everything on it goes down with it.
        IEnumerator RoundTable(Vector3 c, bool places)
        {
            tableMid = c; TableLift = new GameObject("Round table").transform; TableLift.SetParent(root, false); TableLift.position = c; var k = new Kit(); var red = Surf.Get("weave", "#5A1720", 1.5f); var gold = Shapes.Mat(Shapes.Hex("#D9B45A"), 0.8f); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var dark = Look.Wood("#2E1C13", 1); var glow = Shapes.Glow(Shapes.Hex("#FFB95E")); var o = Vector3.zero;
            k.Cyl(red, o, 2.86f, 0.72f, 40, false, 0.5f, 2.78f); k.Ring(gold, V(0, 0.03f, 0), 2.87f, 0.05f, 40); k.Cyl(dark, V(0, 0.72f, 0), 2.95f, 0.07f, 48); k.Ring(brass, V(0, 0.73f, 0), 2.957f, 0.04f, 48); k.Disc(Surf.Get("leather", "#23402F", 1), V(0, TableTop, 0), 2.6f, 48); k.Ring(gold, V(0, 0.79f, 0), 2.6f, 0.008f, 48); k.Cyl(brass, V(0, -9, 0), 0.5f, 9, 24); Lizard(k, gold, V(1.1f, 0.802f, -1.0f), Quaternion.Euler(90, 40, 0), 1.0f);
            // A model of the airport, tents and all, with the levels hanging under it.
            for (int i = 0; i < 7; i++) k.Cyl(Shapes.Mat(Shapes.Hex("#F0F2F4"), 0.3f), V(-0.6f + i * 0.2f, 1.42f, 0), 0.13f, 0.16f, 8, false, 0.5f, 0.01f); k.Box(steelish, V(0, 1.4f, 0), V(1.7f, 0.04f, 0.6f), 0, 0.5f, true, true);
            for (int i = 0; i < 8; i++) { float s = 0.75f - i * 0.05f; k.Box(i < 4 ? glow : Shapes.Mat(Shapes.Hex("#4A3A2C"), 0.4f), V(0, 1.33f - i * 0.065f, 0), V(s * 1.6f, 0.02f, s * 0.7f), i * 9, 0.5f, true, true); } k.Tube(brass, V(0, 0.79f, 0), V(0, 1.42f, 0), 0.02f, 8); k.Cyl(brass, V(0, 0.79f, 0), 0.34f, 0.03f, 24);
            var b = k.BuildSteps(TableLift, "Table", true, true); while (b.MoveNext()) yield return null;
            tablePlaces = new GameObject("Places").transform; tablePlaces.SetParent(TableLift, false); tablePlaces.localPosition = V(0, TableTop + 0.006f, 0); k = new Kit(); for (int i = 0; i < 9 && places; i++)
            {
                // A place each: papers, a pen, a little lamp, water.
                var (at, yaw) = CouncilSeat(i); var rot = Quaternion.Euler(0, yaw, 0); var p = (at - TableAt).normalized * 2.25f;
                k.Box(Shapes.Mat(Shapes.Hex(i % 3 == 0 ? "#C9B07A" : "#EFE9DA"), 0.15f), p + rot * V(0.02f, 0.006f, 0), V(0.24f, 0.012f, 0.32f), yaw + i * 7 % 11, 0.5f); k.Box(gold, p + rot * V(0.2f, 0.008f, 0), V(0.012f, 0.012f, 0.15f), yaw + 20, 0.5f);
                k.Cyl(brass, p + rot * V(-0.32f, 0, 0.12f), 0.07f, 0.02f, 12); k.Tube(brass, p + rot * V(-0.32f, 0, 0.12f), p + rot * V(-0.32f, 0.26f, 0.12f), 0.012f, 6); k.Dome(Shapes.Glow(Shapes.Hex("#3F8F63")), p + rot * V(-0.32f, 0.24f, 0.12f), 0.11f, 0.08f, 14, 4); k.Cyl(Shapes.Mat(Shapes.Hex("#BFD6DE"), 0.9f), p + rot * V(0.34f, 0, 0.14f), 0.035f, 0.11f, 10);
            }
            if (places) k.Build(tablePlaces, "Places", true, true); tableSet = false; tableFlat = false; BlockTable(true); tableSet = true; yield return null;
        }

        static bool OnLift(int gx, int gz) => new Vector2(gx, gz).magnitude < 3.4f;
        void BlockTable(bool shut) { for (int gx = -3; gx <= 3; gx++) for (int gz = -3; gz <= 3; gz++) if (OnLift(gx, gz) && !(tableSet && gx == 0 && gz == 0)) Grid.Block(HouseGrid.ToCell(tableMid + V(gx, 0, gz)), shut); }

        /// How far down the table is: 0 is a table, TableTop level with the floor, more and it's on its way.
        public void SetTable(float down, bool folded = false)
        {
            if (TableLift == null) return; TableLift.position = tableMid + Vector3.down * down; float up = folded ? 0 : Mathf.Clamp01(1 - down / TableTop * 1.4f); tablePlaces.localScale = new Vector3(1, Mathf.Max(0.02f, up), 1); bool flat = Mathf.Abs(down - TableTop) < 0.02f; if (flat == tableFlat) return; tableFlat = flat; BlockTable(!flat);
        }

        /// The four in the floor, each on its own plate so it can turn. yaw: which way each nose points.
        void PlaceLizards(Material gold)
        {
            for (int i = 0; i < 4; i++) { var t = new GameObject("Floor lizard " + i).transform; t.SetParent(root, false); t.position = O + LizardSpot(i) + Vector3.up * 0.008f; var k = new Kit(); var ring = Shapes.Mat(Shapes.Hex("#26352E"), 0.6f); k.Disc(ring, V(0, 0, 0), 0.92f, 36); k.Ring(gold, V(0, -0.004f, 0), 0.93f, 0.014f, 36); Lizard(k, gold, V(0, 0.008f, 0), Quaternion.Euler(90, 0, 0), 1.5f); k.Build(t, "Lizard", false, true); t.rotation = Quaternion.Euler(0, i * 90 + 20, 0); FloorLizards[i] = t; }
        }

        /// 0 shut, 1 swung all the way back.
        public void OpenDeep(float t)
        {
            if (DeepDoor == null) return; float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.3f) / 0.7f)); deepWheel.localRotation = Quaternion.Euler(0, 0, -400 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.32f))); DeepDoor.localRotation = Quaternion.Euler(0, 104 * s, 0); bool shut = t < 0.6f; if (shut == deepShut) return; deepShut = shut; BlockDoor(shut);
        }
        void BlockDoor(bool shut) { for (int x = -2; x < 2; x++) Grid.Block(HouseGrid.ToCell(P(DeepDoorway.x + x + 0.5f, 0, 28.5f)), shut); }

        IEnumerator DeepVaultSteps()
        {
            entryAt = O + VaultPit; centerAt = O + DeepDoorway; var walnut = Look.Wood("#4A2E1E", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var gold = Shapes.Mat(Shapes.Hex("#E0B347"), 0.9f); var steel = Shapes.Mat(Shapes.Hex("#8C9299"), 0.75f); var dull = Shapes.Mat(Shapes.Hex("#5B6168"), 0.55f); var black = Shapes.Mat(Shapes.Hex("#17181B"), 0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFD79A")); var stone = Surf.Get("ashlar", "#75695A", 0.9f); var marble = Surf.Get("marble", "#33463D", 1); var ceil = Look.Paint("#8E836C");
            var hall = new CutLook { Floor = null, Wall = stone, Dado = Surf.Get("ashlar", "#4E463D", 0.9f), Trim = Shapes.Mat(Shapes.Hex("#3A332B"), 0.4f), Ceiling = null, DadoH = 1.1f }; var room = new CutLook { Floor = Surf.Get("marble", "#2B2B30", 1), Wall = Surf.Get("concrete", "#7C7568", 1), Dado = black, Trim = brass, Ceiling = Surf.Get("concrete", "#5E594F", 1), DadoH = 0.5f };
            Cut(10, 29, 24, 43, 5, hall); Cut(5, 4, 29, 28, 5.2f, room); CutDoor(true, 28, 15, 19, 3.6f, false); CutTheRest(); BlockDoor(true); yield return null;
            var k = new Kit(); var walls = CutWalls(k); while (walls.MoveNext()) yield return null; Holed(k, marble, P(17, 0, 36), 7, ShaftR, true); Holed(k, ceil, P(17, 5, 36), 7, ShaftR, false, 0.5f); k.Ring(brass, P(17, 4.9f, 36), ShaftR + 0.02f, 0.14f, 48); RingBelow(k, brass, P(17, 4.9f, 36), ShaftR, ShaftR + 0.2f, 48); k.Ring(black, P(17, -0.85f, 36), ShaftR, 0.85f, 48, 0, 360, true);
            foreach (float q in new[] { 3.3f, 5.6f, 5.75f }) for (int i = 0; i < 48; i++) { float a = i * 7.5f; k.Box(gold, P(17, 0.006f, 36) + Quaternion.Euler(0, a, 0) * Vector3.forward * q, V(q * Mathf.PI * 2 / 48 + 0.02f, 0.012f, 0.05f), a, 0.5f); } var shell = k.BuildSteps(root, "Deep vault", true, true); while (shell.MoveNext()) yield return null;
            // The shaft above, up to where the chamber would be: the eye in its ceiling, very small from down here.
            k = new Kit(); ShaftWall(k, P(17, 0, 36), 4.8f, 25.6f); RingBelow(k, glow, P(17, 25.5f, 36), 0, 1.1f, 24); RingBelow(k, black, P(17, 25.6f, 36), 1.1f, ShaftR + 0.1f, 48); var shaft = k.BuildSteps(root, "Shaft", false, true); while (shaft.MoveNext()) yield return null; var table = RoundTable(P(17, 0, 36), true); while (table.MoveNext()) yield return null; SetTable(TableTop, true);

            // ----- The landing: statues of the first nine, faces worn off, and the door.
            k = new Kit(); var marbleW = Surf.Get("marble", "#CFC8B8", 1); for (int i = 0; i < 8; i++)
            {
                float x = i < 4 ? 10.7f : 23.3f, z = 30.4f + i % 4 * 3.6f, yaw = i < 4 ? 90 : 270; var r = Quaternion.Euler(0, yaw, 0); var f = P(x, 0, z); k.Block(stone, f, V(0.9f, 0.9f, 0.9f), yaw, 0.5f); k.Box(brass, f + r * V(0, 0.6f, 0.455f), V(0.4f, 0.14f, 0.02f), yaw, 0.5f); var s = f + Vector3.up * 0.9f; k.Cyl(marbleW, s, 0.4f, 1.25f, 20, true, 0.5f, 0.27f); k.Cyl(marbleW, s + Vector3.up * 1.25f, 0.3f, 0.35f, 18, true, 0.5f, 0.2f); k.Dome(marbleW, s + Vector3.up * 1.5f, 0.24f, 0.42f, 18, 7); k.Box(black, s + r * V(0, 1.67f, 0.2f), V(0.2f, 0.26f, 0.06f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(marbleW, s + r * V(e * 0.29f, 1.3f, 0), s + r * V(e * 0.06f, 0.85f, 0.34f), 0.075f, 10); k.Tube(brass, s + r * V(0, 0.55f, 0.36f), s + r * V(0, 1.15f, 0.36f), 0.02f, 8); Grid.Block(HouseGrid.ToCell(P(x + (i < 4 ? -0.2f : 0.2f), 0, z)));
            }
            // The door frame: a stepped ring of steel bolted into the rock.
            var hub = P(17, 1.8f, 29.02f); foreach (var (r0, r1, z, m) in new[] { (1.86f, 2.5f, 0.10f, dull), (1.86f, 2.2f, 0.2f, steel) }) { for (int i = 0; i < 48; i++) { float a0 = i * 7.5f * Mathf.Deg2Rad, a1 = (i + 1) * 7.5f * Mathf.Deg2Rad; Vector3 Q(float a, float r) => hub + V(Mathf.Cos(a) * r, Mathf.Max(-1.79f, Mathf.Sin(a) * r), z); var a = Q(a0, r0); var b = Q(a0, r1); var c = Q(a1, r1); var d = Q(a1, r0); k.Quad(m, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); var e = b; var g = c; k.Quad(m, b, c, c - V(0, 0, z), b - V(0, 0, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, b - V(0, 0, z), c - V(0, 0, z), c, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            for (int i = 0; i < 20; i++) { float a = (i * 18 - 20) * Mathf.Deg2Rad; var p = hub + V(Mathf.Cos(a) * 2.35f, Mathf.Sin(a) * 2.35f, 0.1f); if (p.y > 0.12f) k.Tube(brass, p, p + Vector3.forward * 0.05f, 0.055f, 8); }
            var front = k.BuildSteps(root, "Landing", true, true); while (front.MoveNext()) yield return null; Jet.Letters(root, V(17, 4.45f, 29.16f) + O, 0, "EVERYTHING LANDS SOMEWHERE", "#E0B347", 5.6f, 0.36f); yield return null;

            // ----- The door: two feet of steel on a hinge as thick as your leg.
            DeepDoor = new GameObject("Vault door").transform; DeepDoor.SetParent(root, false); DeepDoor.position = P(15.0f, 1.8f, 29.2f); k = new Kit(); var mid = V(2.0f, 0, 0); void Slice(float r, float z0, float z1, Material side, Material face) { for (int i = 0; i < 48; i++) { float a0 = i * 7.5f * Mathf.Deg2Rad, a1 = (i + 1) * 7.5f * Mathf.Deg2Rad; Vector3 E(float a, float z) => mid + V(Mathf.Cos(a) * r, Mathf.Max(-1.77f, Mathf.Sin(a) * r), z); k.Quad(side, E(a0, z0), E(a1, z0), E(a1, z1), E(a0, z1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Tri(face, mid + V(0, 0, z1), E(a0, z1), E(a1, z1), Vector2.zero, Vector2.up, Vector2.one); k.Tri(face, mid + V(0, 0, z0), E(a1, z0), E(a0, z0), Vector2.zero, Vector2.up, Vector2.one); } }
            Slice(1.84f, -0.5f, 0.1f, steel, dull); Slice(1.62f, 0.1f, 0.2f, brass, steel); Slice(1.2f, 0.2f, 0.26f, steel, dull); for (int i = 0; i < 12; i++) { float a = (i * 30 + 15) * Mathf.Deg2Rad; var p = mid + V(Mathf.Cos(a) * 1.41f, Mathf.Sin(a) * 1.41f, 0.2f); k.Tube(gold, p, p + V(0, 0, 0.05f), 0.07f, 12); var q = mid + V(Mathf.Cos(a) * 1.55f, Mathf.Sin(a) * 1.55f, -0.2f); k.Tube(steel, q, q + V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.27f, 0.085f, 10); }
            k.Tube(dull, V(-0.1f, -1.5f, 0.05f), V(-0.1f, 1.5f, 0.05f), 0.16f, 16); foreach (float y in new[] { -1.0f, 1.0f }) k.Box(steel, V(0.35f, y, 0.16f), V(1.0f, 0.3f, 0.12f), 0, 0.5f, true, true); Lizard(k, gold, mid + V(0, 0.52f, 0.275f), Quaternion.Euler(0, 180, 0), 0.9f); k.Build(DeepDoor, "Door", true, true);
            deepWheel = new GameObject("Wheel").transform; deepWheel.SetParent(DeepDoor, false); deepWheel.localPosition = mid + V(0, -0.35f, 0.27f); k = new Kit(); k.Tube(brass, Vector3.zero, V(0, 0, 0.22f), 0.09f, 16); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); k.Tube(brass, V(0, 0, 0.17f), V(0, 0, 0.17f) + d * 0.52f, 0.025f, 8); k.Dome(brass, V(0, 0, 0.17f) + d * 0.52f - Vector3.up * 0.035f, 0.05f, 0.08f, 10, 4); } for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad, b = (i + 1) * 15 * Mathf.Deg2Rad; k.Tube(brass, V(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.45f, 0.17f), V(Mathf.Cos(b) * 0.45f, Mathf.Sin(b) * 0.45f, 0.17f), 0.028f, 8, false); } k.Build(deepWheel, "Wheel", true, true); yield return null;

            var inside = Treasure(walnut, brass, gold, steel, dull, black, glow); while (inside.MoveNext()) yield return null;
            foreach (var (x, z) in new[] { (12f, 33f), (22f, 33f), (12f, 40f), (22f, 40f) }) UnderLamp(x, 3.6f, z, "#FFC98A", 9, 5); UnderLamp(17, 3.9f, 31, "#FFE0B0", 8, 6); foreach (var (x, z) in new[] { (11f, 23f), (23f, 23f), (11f, 9f), (23f, 9f), (17f, 17f) }) UnderLamp(x, 4.2f, z, "#FFE2B8", 11, 8); UnderLamp(IdolAt.x, 4.2f, IdolAt.z, "#FFD27A", 7, 9);
        }

        /// What nine people kept back from every bag, every flight and every city for a hundred and forty years.
        IEnumerator Treasure(Material walnut, Material brass, Material gold, Material steel, Material dull, Material black, Material glow)
        {
            var k = new Kit(); var wood = Look.Wood("#A98457", 1); var canvas = Surf.Get("weave", "#B8AA8C", 1.5f); var note = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var paper = Shapes.Mat(Shapes.Hex("#E2E6D6"), 0.1f); var velvet = Surf.Get("weave", "#3A1020", 1.5f);
            // Ceiling ribs with a line of light in each.
            for (int i = 0; i < 5; i++) { float z = 6.5f + i * 4.8f; k.Box(dull, P(17, 5.05f, z), V(24, 0.3f, 0.4f), 0, 0.5f, true, true); k.Box(glow, P(17, 4.88f, z), V(20, 0.03f, 0.12f), 0, 0.5f, false, true); } yield return null;
            // Along both walls, the bags that were never found, on steel racks up to the ceiling.
            foreach (float x in new[] { 5.7f, 28.3f }) for (int b = 0; b < 5; b++)
            {
                float z0 = 5 + b * 4.4f, z1 = z0 + 4; foreach (float z in new[] { z0, z1 }) foreach (float e in new[] { -0.5f, 0.5f }) k.Box(steel, P(x + e, 1.7f, z), V(0.07f, 3.4f, 0.07f), 0, 0.5f); for (int s = 0; s < 3; s++) { float y = 0.25f + s * 1.1f; k.Box(dull, P(x, y, (z0 + z1) / 2), V(1.1f, 0.06f, 4), 0, 0.5f, true, true); for (int n = 0; n < 5; n++) { int seed = b * 17 + s * 7 + n * 3 + (x > 10 ? 5 : 0); Luggage.Add(k, (Luggage.Kind)(seed % 6 == 4 ? 0 : seed % 6), seed % 5, P(x, y + 0.03f, z0 + 0.5f + n * 0.75f), Quaternion.Euler(0, (x > 10 ? 270 : 90) + seed % 9 - 4, 0)); } }
                for (int c = 0; c < 4; c++) Grid.Block(HouseGrid.ToCell(P(x < 10 ? 5.5f : 28.5f, 0, z0 + c + 0.5f))); var part = k.BuildSteps(root, "Racks", true, true); while (part.MoveNext()) yield return null; k = new Kit();
            }
            // The back wall: a drawer for every city.
            k.Box(walnut, P(17, 1.6f, 4.25f), V(14, 3.2f, 0.5f), 0, 0.5f, true); for (int i = 0; i < 20; i++) for (int j = 0; j < 6; j++) { var p = P(10.35f + i * 0.7f, 0.4f + j * 0.48f, 4.51f); k.Box(brass, p, V(0.64f, 0.42f, 0.03f), 0, 0.5f, true, true); k.Box(black, p + V(0, 0.09f, 0.017f), V(0.26f, 0.09f, 0.006f), 0, 0.5f); k.Dome(steel, p + V(0, -0.1f, 0.02f), 0.025f, 0.02f, 8, 2); } for (int x = 10; x < 24; x++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, 4.5f))); yield return null;
            // Things too big for a shelf: paintings leaning on each other, a grandfather clock, a ship's bell, half a biplane.
            for (int i = 0; i < 5; i++) { k.Box(brass, P(8.2f + i * 0.08f, 0.85f - i * 0.03f, 25.4f + i * 0.13f), V(1.5f - i * 0.1f, 1.7f - i * 0.12f, 0.06f), Quaternion.Euler(-9, 0, 0), Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex(new[] { "#6B4A34", "#33506B", "#7A6A3A", "#4B2E3C", "#3E5A46" }[i]), 0.2f), P(8.2f + i * 0.08f, 0.85f - i * 0.03f, 25.4f + i * 0.13f) + Quaternion.Euler(-9, 0, 0) * V(0, 0, -0.035f), V(1.3f - i * 0.1f, 1.5f - i * 0.12f, 0.01f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); }
            k.Block(walnut, P(25.6f, 0, 26.6f), V(0.6f, 2.2f, 0.4f), 180, 0.5f); k.Tube(Shapes.Mat(Shapes.Hex("#F2EBD8"), 0.2f), P(25.6f, 1.85f, 26.39f), P(25.6f, 1.85f, 26.37f), 0.2f, 24); k.Box(black, P(25.6f, 1.92f, 26.36f), V(0.015f, 0.14f, 0.01f), 0, 0.5f); k.Box(black, P(25.65f, 1.85f, 26.36f), V(0.1f, 0.015f, 0.01f), 0, 0.5f); k.Box(brass, P(25.6f, 0.9f, 26.38f), V(0.3f, 0.8f, 0.01f), 0, 0.5f, true, true);
            { var red = Shapes.Mat(Shapes.Hex("#B5382C"), 0.4f); var cream = Shapes.Mat(Shapes.Hex("#E9DFC6"), 0.3f); k.Tube(red, P(24.6f, 3.6f, 20.5f), P(24.6f, 3.3f, 26.2f), 0.42f, 18, true, 0.16f); k.Box(cream, P(24.6f, 4.15f, 21.6f), V(5.6f, 0.07f, 1.1f), 0, 0.5f, true, true); k.Box(cream, P(24.6f, 3.0f, 21.6f), V(5.0f, 0.07f, 1.0f), 0, 0.5f, true, true); foreach (float e in new[] { -2, -0.7f, 0.7f, 2 }) k.Tube(walnut, P(24.6f + e, 3.0f, 21.9f), P(24.6f + e, 4.15f, 21.5f), 0.025f, 6); k.Box(walnut, P(24.6f, 3.6f, 20.05f), V(0.14f, 2.0f, 0.05f), Quaternion.Euler(0, 0, 38), Vector2.one, true, true); k.Dome(steel, P(24.6f, 3.6f, 20.2f), 0.13f, 0.1f, 12, 4); foreach (float e in new[] { -2.2f, 2.2f }) k.Tube(steel, P(24.6f + e, 4.15f, 21.6f), P(24.6f + e, 5.2f, 21.6f), 0.012f, 5); k.Box(red, P(24.6f, 3.75f, 26), V(0.06f, 0.9f, 0.6f), 0, 0.5f, true, true); }
            foreach (var (x, z) in new[] { (8.5f, 25.5f), (7.5f, 25.5f), (25.5f, 26.5f) }) Grid.Block(HouseGrid.ToCell(P(x, 0, z))); var big = k.BuildSteps(root, "Lost things", true, true); while (big.MoveNext()) yield return null;
            // The pedestal, and what's on it.
            k = new Kit(); var foot = P(IdolAt.x, 0, IdolAt.z); foreach (var (r, y, h) in new[] { (1.5f, 0f, 0.16f), (1.15f, 0.16f, 0.16f) }) k.Cyl(Surf.Get("marble", "#33463D", 1), foot + Vector3.up * y, r, h, 40); k.Cyl(black, foot + Vector3.up * 0.32f, 0.42f, 0.72f, 8, true, 0.5f, 0.34f); k.Cyl(velvet, foot + Vector3.up * 1.04f, 0.36f, 0.05f, 24); k.Ring(brass, foot + Vector3.up * 1.03f, 0.37f, 0.05f, 24); for (int gx = -1; gx <= 0; gx++) for (int gz = -1; gz <= 0; gz++) Grid.Block(HouseGrid.ToCell(foot + V(gx + 0.5f, 0, gz + 0.5f)));
            // Pallets for the gold, tables for the rest.
            var spots = new[] { (12f, 22f), (22f, 22f), (12f, 14f), (22f, 14f) }; foreach (var (x, z) in spots) { for (int i = 0; i < 5; i++) k.Box(wood, P(x - 0.6f + i * 0.3f, 0.15f, z), V(0.22f, 0.03f, 1.6f), 0, 0.5f, true); foreach (float e in new[] { -0.65f, 0, 0.65f }) k.Box(wood, P(x, 0.07f, z + e), V(1.42f, 0.13f, 0.1f), 0, 0.5f, true); for (int gx = -1; gx <= 0; gx++) for (int gz = -1; gz <= 0; gz++) Grid.Block(HouseGrid.ToCell(P(x + gx + 0.5f, 0, z + gz + 0.5f))); }
            foreach (float x in new[] { 12f, 22f }) { k.Block(walnut, P(x, 0.8f, 7.5f), V(2.6f, 0.07f, 0.95f), 0, 0.5f); k.Box(velvet, P(x, 0.875f, 7.5f), V(2.4f, 0.012f, 0.8f), 0, 0.5f); foreach (float ex in new[] { -1.15f, 1.15f }) foreach (float ez in new[] { -0.38f, 0.38f }) k.Box(walnut, P(x + ex, 0.4f, 7.5f + ez), V(0.09f, 0.8f, 0.09f), 0, 0.5f); for (int c = -2; c < 2; c++) Grid.Block(HouseGrid.ToCell(P(x + c + 0.5f, 0, 7.5f))); } var hold = k.BuildSteps(root, "Pallets", true, true); while (hold.MoveNext()) yield return null;

            // ---- The gold: bars laid like bricks, two armfuls to a pallet.
            var pk = new Kit(); for (int y = 0; y < 4; y++) for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { bool turn = y % 2 == 1; if (y == 3 && (i + j) % 3 == 1) continue; pk.Box(gold, V(-0.52f + i * 0.26f, 0.045f + y * 0.085f, -0.24f + j * 0.24f) + (turn ? V(0.01f, 0, 0.012f) : Vector3.zero), V(0.235f, 0.075f, 0.1f + (turn ? 0.02f : 0)), (i * 7 + j * 5 + y * 3) % 5 - 2, 0.5f, true, true); } var pile = pk.Build(root, "Gold", true, true); bool first = true; int nth = 0;
            void Take(GameObject like, ref bool one, Vector3 at, Vector3 from, int worth, float yaw = 0) { var g = one ? like : Object.Instantiate(like, root); one = false; g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Loots.Add(new Loot { At = at, From = from, Worth = worth, Thing = g }); }
            foreach (var (x, z) in spots) { Take(pile, ref first, P(x, 0.17f, z - 0.4f), P(x, 0, z - 1.6f), 92000 + nth * 1700); Take(pile, ref first, P(x, 0.17f, z + 0.4f), P(x, 0, z + 1.6f), 95000 + nth++ * 1300); } yield return null;
            // Bearer bonds in a steel case, and a tray of cut stones.
            pk = new Kit(); pk.Box(steel, V(0, 0.05f, 0), V(0.56f, 0.1f, 0.4f), 0, 0.5f, true, true); pk.Box(steel, V(0, 0.27f, -0.25f), V(0.56f, 0.4f, 0.05f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); for (int i = 0; i < 3; i++) { pk.Box(paper, V(-0.17f + i * 0.17f, 0.12f, 0), V(0.15f, 0.06f, 0.3f), 0, 0.5f); pk.Box(note, V(-0.17f + i * 0.17f, 0.152f, 0), V(0.13f, 0.003f, 0.27f), 0, 0.5f); } var bonds = pk.Build(root, "Bonds", true, true);
            pk = new Kit(); pk.Box(black, V(0, 0.02f, 0), V(0.46f, 0.04f, 0.34f), 0, 0.5f, true, true); for (int i = 0; i < 28; i++) { var m = Shapes.Mat(Shapes.Hex(new[] { "#EAF6FF", "#7EC8F2", "#E84A5F", "#4FCF8A" }[i * 5 % 4]), 0.98f); var p = V(-0.18f + i % 7 * 0.06f, 0.04f, -0.11f + i / 7 * 0.075f); pk.Cyl(m, p, 0.008f, 0.014f, 8, false, 0.5f, 0.023f); pk.Cyl(m, p + V(0, 0.014f, 0), 0.023f, 0.008f, 8, true, 0.5f, 0.014f); } var gems = pk.Build(root, "Stones", true, true); bool b1 = true, g1 = true;
            foreach (float x in new[] { 12f, 22f }) { foreach (float e in new[] { -0.85f, 0.85f }) Take(bonds, ref b1, P(x + e, 0.885f, 7.5f), P(x + e, 0, 8.7f), 121000 + (int)x * 200); Take(gems, ref g1, P(x, 0.885f, 7.6f), P(x, 0, 8.7f), 164000 + (int)x * 150); } yield return null;
            // The lizard: solid gold, a foot and a half long, green eyes. And the sandbag that weighs the same.
            Idol = new GameObject("The Tenth Chair"); Idol.transform.SetParent(root, false); Idol.transform.position = foot + Vector3.up * 1.09f; pk = new Kit(); var emerald = Shapes.Glow(Shapes.Hex("#2FE08A")); pk.Box(black, V(0, 0.02f, 0), V(0.3f, 0.04f, 0.5f), 0, 0.5f, true, true); var spine = new[] { (V(0, 0.13f, 0.25f), 0.05f), (V(0, 0.15f, 0.17f), 0.065f), (V(0, 0.13f, 0.06f), 0.075f), (V(0.01f, 0.115f, -0.05f), 0.07f), (V(0.04f, 0.09f, -0.15f), 0.045f), (V(0.0f, 0.07f, -0.22f), 0.03f), (V(-0.07f, 0.07f, -0.2f), 0.02f), (V(-0.09f, 0.08f, -0.12f), 0.01f) }; for (int i = 0; i + 1 < spine.Length; i++) pk.Tube(gold, spine[i].Item1, spine[i + 1].Item1, spine[i].Item2, 14, true, spine[i + 1].Item2);
            pk.Tube(gold, V(0, 0.135f, 0.24f), V(0, 0.125f, 0.32f), 0.05f, 12, true, 0.025f); foreach (int e in new[] { -1, 1 }) { pk.Dome(emerald, V(e * 0.036f, 0.155f, 0.25f), 0.014f, 0.014f, 10, 4); foreach (float z in new[] { 0.12f, -0.06f }) { pk.Tube(gold, V(e * 0.05f, 0.12f, z), V(e * 0.12f, 0.11f, z + 0.03f), 0.022f, 8); pk.Tube(gold, V(e * 0.12f, 0.11f, z + 0.03f), V(e * 0.13f, 0.045f, z + 0.05f), 0.02f, 8, true, 0.026f); } } for (int i = 0; i < 9; i++) pk.Tube(gold, V(0, 0.19f - i * 0.004f, 0.2f - i * 0.028f), V(0, 0.235f - i * 0.006f, 0.19f - i * 0.028f), 0.012f, 6, true, 0.002f);
            // The crown that isn't his: a small one, in rubies.
            for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 0.035f; pk.Tube(gold, V(0, 0.18f, 0.24f) + d, V(0, 0.225f, 0.24f) + d * 1.25f, 0.007f, 5, true, 0.003f); } pk.Ring(gold, V(0, 0.178f, 0.24f), 0.037f, 0.016f, 16); pk.Build(Idol.transform, "Lizard", true, true);
            SwapBag = new GameObject("Sandbag"); SwapBag.transform.SetParent(root, false); SwapBag.transform.position = foot + Vector3.up * 1.09f; pk = new Kit(); pk.Dome(canvas, V(0, 0, 0), 0.16f, 0.15f, 16, 6); pk.Tube(canvas, V(0, 0.13f, 0), V(0, 0.21f, 0), 0.035f, 10, true, 0.055f); pk.Build(SwapBag.transform, "Bag", true, true); SwapBag.SetActive(false); yield return null;
        }
    }
}
