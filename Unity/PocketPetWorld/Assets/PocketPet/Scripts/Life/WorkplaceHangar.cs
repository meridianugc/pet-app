using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 7, Hangar Zero: a hangar with no doors anybody can see. The black jet stands on a steel plate that lifts it to
    /// the runways, a saucer hums in its cradle (WorkplaceSaucer.cs), and a truck lift in the south wall goes up to the
    /// cargo tunnel. The Deep Line's last stop is behind the west wall.
    public partial class Workplace
    {
        public const float HangarW = 106, HangarD = 76, HangarH = 15;
        const float HgX0 = 5, HgX1 = 101, HgZ0 = 14, HgZ1 = 62, SaucerX = 74, SaucerZ = 39, TruckX = 23, TruckZ0 = 3; public const float TruckW = 6;
        /// The plate the jet stands on: its middle, and how wide and long it is. The hatch in the grass is the same size.
        public static readonly Vector3 PlateMid = new Vector3(34, 0, 39);
        public const float PlateW = 16.6f, PlateL = 19.6f, JetShaftH = 26;
        /// The jet's nose sits this far ahead of the middle of the plate.
        public const float JetAhead = -0.6f;

        public Transform JetPlate { get; private set; }
        public Transform HangarJet { get; private set; }
        /// The jet's out: the plate stands empty.
        public static bool JetGone;
        CutLook hangarLook;

        IEnumerator HangarSteps()
        {
            entryAt = P(8, 0, 33.5f); centerAt = P(52, 0, 24); Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this); Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            var picture = Resources.LoadAsync<Texture2D>("PocketPet/UnderPhotos/level7"); HangarPlan(); yield return null;
            var parts = new[] { HangarShell(), HangarFloor(), HangarRoof(), JetPlateSteps(), Saucer(), HangarSouth(), HangarTank(), HangarCrack(), ReadyRoom(), ControlRoom(), HangarCrew() };
            foreach (var p in parts) { while (p.MoveNext()) yield return null; yield return null; }
            for (int i = 0; i < 40 && !picture.isDone; i++) yield return null;      // read off the disk while the rest went up
            HidePhoto(7, V(49.09f, 1.55f, 66.5f), 90, V(50.5f, 0, 66.5f), 270);
        }

        // ---------- The plan ----------

        void HangarPlan()
        {
            var concrete = Surf.Get("concrete", "#6D747B", 0.5f); var paint = Look.Paint("#3F474F"); var steel = Surf.Get("brushed", "#8C949B", 1); var floor = Surf.Get("concrete", "#7F868C", 0.35f);
            hangarLook = new CutLook { Floor = null, Wall = concrete, Dado = paint, Trim = steel, Ceiling = null, DadoH = 1.6f };
            // Under the saucer's skin the ceiling is low, and so is its doorway: they come before the hall they stand in.
            cutZones.Add((Rect.MinMaxRect(SaucerX - 5.2f, SaucerZ - 5.2f, SaucerX + 5.2f, SaucerZ + 5.2f), 2.95f)); cutZones.Add((Rect.MinMaxRect(SaucerX - 1.05f, SaucerZ - 11.4f, SaucerX + 1.05f, SaucerZ - 5), 2.35f));
            cutZones.Add((Rect.MinMaxRect(TankSpotX - PlateR, TankSpotZ - 2, TankSpotX + PlateR, TankSpotZ + PlateR), 2.95f));             // the round room
            Cut(HgX0, HgZ0, HgX1, HgZ1, HangarH, hangarLook);
            var room = new CutLook { Floor = Surf.Get("tile", "#8E969B", 1), Wall = Look.Paint("#C9CDCB"), Dado = Look.Paint("#4B5B66"), Trim = steel, Ceiling = Look.Paint("#DDE0DE") };
            Cut(24, 63, 44, 73, 3.4f, room); CutDoor(true, 62, 32, 34, 2.4f);
            Cut(49, 63, 67, 73, 3.4f, new CutLook { Floor = Surf.Get("carpet", "#2B3A48", 1), Wall = Look.Paint("#3C4852"), Dado = Look.Wood("#4A3526", 1), Trim = steel, Ceiling = Look.Paint("#6B747B") }); CutDoor(true, 62, 51, 53, 2.4f); CutGap(true, 62, 55, 65, 2.6f); CutGap(true, 63, 55, 65, 2.6f);
            CutGap(true, HgZ1, 14.8f, 17.2f, 2.9f);                                       // the elevator
            CutDoor(false, 4, 31, 33, 2.5f); CutCells(2, 31, 4, 33); cutZones.Add((Rect.MinMaxRect(1.9f, 31, 5.9f, 33), 2.5f));   // the Deep Line
            CutGap(true, HgZ0, TruckX - TruckW / 2, TruckX + TruckW / 2, 4.6f); cutZones.Add((Rect.MinMaxRect(TruckX - TruckW / 2, TruckZ0, TruckX + TruckW / 2, HgZ0 + 0.9f), 4.8f));
            CutGap(false, HgX1, CrackZ - 0.7f, CrackZ + 0.7f, 2.7f); cutZones.Add((Rect.MinMaxRect(HgX1 - 0.1f, CrackZ - 0.7f, HgX1 + 2.4f, CrackZ + 0.7f), 2.6f));      // what's behind the cold tanks
            CutTheRest();
        }

        IEnumerator HangarShell()
        {
            var k = new Kit(); var w = CutWalls(k); while (w.MoveNext()) yield return null; var b = Built(k, "Rooms"); while (b.MoveNext()) yield return null; k = new Kit();
            var steel = Surf.Get("brushed", "#5C656D", 1); var dark = Shapes.Mat(Shapes.Hex("#22272C"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var pipe = Shapes.Mat(Shapes.Hex("#8A3B2C"), 0.5f); var pipe2 = Shapes.Mat(Shapes.Hex("#77838C"), 0.6f); var rock = Surf.Get("dirt", "#4E4C49", 0.3f);
            // Ribs up the long walls and over the roof, like the inside of a whale.
            for (float x = HgX0 + 6; x < HgX1; x += 12)
            {
                foreach (int s in new[] { -1, 1 })
                {
                    float z = s < 0 ? HgZ0 : HgZ1; bool lift = s < 0 && Mathf.Abs(x - TruckX) < 4.4f; float foot = lift ? 5.4f : 0; if (x > 54 && x < 66 && s > 0) foot = 3.1f;
                    k.Box(steel, P(x, (11.5f + foot) / 2, z - s * 0.28f), V(0.5f, 11.5f - foot, 0.5f), 0, 0.5f, true, true); k.Box(steel, P(x, 12.9f, z - s * 1.9f), V(0.42f, 0.5f, 4.6f), Quaternion.Euler(s * 38, 0, 0), Vector2.one * 0.5f, true, true);
                    if (foot == 0) { k.Box(dark, P(x, 0.16f, z - s * 0.32f), V(0.8f, 0.32f, 0.7f), 0, 0.5f); for (int i = 0; i < 4; i++) k.Box(i % 2 == 0 ? yellow : dark, P(x, 0.5f + i * 0.28f, z - s * 0.545f), V(0.5f, 0.28f, 0.04f), 0, 0.5f, true, true); }
                }
            }
            for (float z = HgZ0 + 8; z < HgZ1; z += 10.7f) foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? HgX0 : HgX1; if (s < 0 && z > 29 && z < 35) continue; k.Box(steel, P(x - s * 0.28f, HangarH / 2, z), V(0.5f, HangarH, 0.5f), 0, 0.5f, true, true); }
            yield return null;
            // Pipes, a duct as wide as a car, and the cable trays that feed the thing in the cradle.
            foreach (var (y, m, r) in new[] { (9.2f, pipe, 0.16f), (9.7f, pipe2, 0.12f), (10.1f, pipe2, 0.09f) }) { k.Tube(m, P(HgX0, y, HgZ1 - 0.75f), P(HgX1, y, HgZ1 - 0.75f), r, 10, false); k.Tube(m, P(HgX0, y, HgZ0 + 0.75f), P(HgX1, y, HgZ0 + 0.75f), r, 10, false); }
            k.Tube(pipe2, P(HgX0, 11.8f, HgZ0 + 2.4f), P(HgX1, 11.8f, HgZ0 + 2.4f), 0.8f, 18, false); for (float x = HgX0 + 3; x < HgX1; x += 6) k.Ring(dark, P(x, 11.75f, HgZ0 + 2.4f), 0.83f, 0.08f, 18);
            for (int i = 0; i < 3; i++) k.Box(dark, P(HgX1 - 0.4f, 7.2f + i * 0.5f, 38), V(0.5f, 0.08f, 46), 0, 0.5f, true, true);
            b = Built(k, "Ribs"); while (b.MoveNext()) yield return null;
            Sign(P(52, 9.4f, HgZ1 - 1.0f), 180, "HANGAR  0", "#20262B", 17, 2.7f); Sign(P(52, 7.55f, HgZ1 - 1.0f), 180, "THIS ROOM IS NOT ON THE PLANS.  NEITHER ARE YOU.", "#8E2A2A", 14, 0.7f); Sign(P(HgX1 - 0.65f, 9.6f, 38), 270, "DO NOT WAKE IT", "#E3B32E", 11, 1.5f);
        }

        // ---------- The floor ----------

        IEnumerator HangarFloor()
        {
            var floor = Surf.Get("concrete", "#83898E", 0.35f); var line = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.4f); var red = Shapes.Mat(Shapes.Hex("#A8322B"), 0.4f); var white = Shapes.Mat(Shapes.Hex("#D9DCDD"), 0.4f); var joint = Shapes.Mat(Shapes.Hex("#4D5358"), 0.3f); var k = new Kit();
            // Round the plate, so the pit under it is a real hole.
            float px0 = PlateMid.x - PlateW / 2, px1 = PlateMid.x + PlateW / 2, pz0 = PlateMid.z - PlateL / 2, pz1 = PlateMid.z + PlateL / 2;
            foreach (var r in new[] { Rect.MinMaxRect(HgX0, HgZ0, HgX1, pz0), Rect.MinMaxRect(HgX0, pz1, HgX1, HgZ1), Rect.MinMaxRect(HgX0, pz0, px0, pz1), Rect.MinMaxRect(px1, pz0, HgX1, pz1) }) Look.Ground(root, new Rect(O.x + r.x, O.z + r.y, r.width, r.height), 0, floor, "Hangar floor");
            Look.Ground(root, new Rect(O.x + 1.9f, O.z + 31, 2.2f, 2), 0, floor, "Way to the train"); yield return null;
            for (float x = HgX0 + 8; x < HgX1; x += 8) if (x < px0 - 1 || x > px1 + 1) k.Box(joint, P(x, 0.004f, 38), V(0.04f, 0.008f, 48), 0, 0.5f); foreach (var z in new[] { 22f, 56f }) k.Box(joint, P(53, 0.004f, z), V(96, 0.008f, 0.04f), 0, 0.5f);
            // A walkway round the outside, a hatched edge round the plate, and a lane from the truck lift to the jet.
            foreach (var z in new[] { 17.4f, 59.6f }) k.Box(line, P(53, 0.007f, z), V(90, 0.014f, 0.12f), 0, 0.5f); foreach (var x in new[] { 8.2f, 97.8f }) k.Box(line, P(x, 0.007f, 38.5f), V(0.12f, 0.014f, 42.2f), 0, 0.5f);
            for (float d = 0; d < PlateL + 1; d += 0.9f) foreach (int s in new[] { -1, 1 }) k.Box(Mathf.RoundToInt(d / 0.9f) % 2 == 0 ? line : joint, P(PlateMid.x + s * (PlateW / 2 + 0.3f), 0.008f, pz0 + d), V(0.5f, 0.016f, 0.9f), 0, 0.5f);
            for (float d = 0; d < PlateW; d += 0.9f) foreach (int s in new[] { -1, 1 }) k.Box(Mathf.RoundToInt(d / 0.9f) % 2 == 0 ? line : joint, P(px0 + d + 0.45f, 0.008f, PlateMid.z + s * (PlateL / 2 + 0.3f)), V(0.9f, 0.016f, 0.5f), 0, 0.5f);
            foreach (int s in new[] { -1, 1 }) k.Box(white, P(TruckX + s * 2.6f, 0.007f, 20.5f), V(0.12f, 0.014f, 11), 0, 0.5f); for (int i = 0; i < 4; i++) k.Box(white, P(TruckX, 0.007f, 16.4f + i * 2.4f), V(0.2f, 0.014f, 1.3f), 0, 0.5f);
            // A red ring you're not supposed to cross, broken only at the door of the saucer.
            for (int i = 0; i < 72; i++) { float a = (i + 0.5f) * Mathf.PI / 36; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 9) continue; k.Box(red, P(SaucerX + Mathf.Cos(a) * 13.4f, 0.007f, SaucerZ + Mathf.Sin(a) * 13.4f), V(0.22f, 0.014f, 1.18f), -a * Mathf.Rad2Deg, 0.5f); }
            var b = Built(k, "Paint"); while (b.MoveNext()) yield return null;
        }

        // ---------- The roof ----------

        /// A square hole over the plate goes up into the dark. Everything else is steel and lamps.
        IEnumerator HangarRoof()
        {
            var deck = Surf.Get("corrugated", "#4A5157", 0.5f); var steel = Surf.Get("brushed", "#5C656D", 1); var dark = Shapes.Mat(Shapes.Hex("#1B1F23"), 0.4f); var lamp = Shapes.Glow(Shapes.Hex("#EAF3FF")); var k = new Kit(); float x0 = PlateMid.x - PlateW / 2 - 0.2f, x1 = PlateMid.x + PlateW / 2 + 0.2f, z0 = PlateMid.z - PlateL / 2 - 0.2f, z1 = PlateMid.z + PlateL / 2 + 0.2f;
            foreach (var r in new[] { Rect.MinMaxRect(HgX0, HgZ0, HgX1, z0), Rect.MinMaxRect(HgX0, z1, HgX1, HgZ1), Rect.MinMaxRect(HgX0, z0, x0, z1), Rect.MinMaxRect(x1, z0, HgX1, z1) }) k.Box(deck, P(r.center.x, HangarH + 0.1f, r.center.y), V(r.width, 0.2f, r.height), 0, 0.3f, false, true);
            for (float x = HgX0 + 6; x < HgX1; x += 12) { bool gap = x > x0 - 0.5f && x < x1 + 0.5f; foreach (var (a, b1) in gap ? new[] { (HgZ0 + 3.4f, z0), (z1, HgZ1 - 3.4f) } : new[] { (HgZ0 + 3.4f, HgZ1 - 3.4f) }) { k.Box(steel, P(x, HangarH - 0.75f, (a + b1) / 2), V(0.14f, 0.14f, b1 - a), 0, 0.5f, true, true); k.Box(steel, P(x, HangarH - 0.15f, (a + b1) / 2), V(0.2f, 0.2f, b1 - a), 0, 0.5f, false, true); int n = Mathf.Max(1, Mathf.RoundToInt((b1 - a) / 1.8f)); for (int i = 0; i < n; i++) { float za = Mathf.Lerp(a, b1, i / (float)n), zb = Mathf.Lerp(a, b1, (i + 1f) / n); k.Tube(steel, P(x, i % 2 == 0 ? HangarH - 0.75f : HangarH - 0.15f, za), P(x, i % 2 == 0 ? HangarH - 0.15f : HangarH - 0.75f, zb), 0.045f, 5, false); } } } yield return null;
            // Lamps in rows, brighter over the jet, off over the saucer: it makes its own.
            foreach (var (x, z) in new[] { (17f, 22f), (17f, 39f), (17f, 55f), (34f, 22f), (34f, 56f), (52f, 22f), (52f, 39f), (52f, 55f), (70f, 20f), (88f, 22f), (92f, 55f) })
            {
                k.Tube(dark, P(x, 12.2f, z), P(x, HangarH, z), 0.025f, 5, false); k.Cyl(dark, P(x, 11.8f, z), 0.62f, 0.42f, 18, true, 0.5f, 0.2f); k.Cyl(lamp, P(x, 11.74f, z), 0.52f, 0.05f, 18); k.Disc(lamp, P(x, 11.73f, z), 0.52f, 18);
                UnderLamp(x, 9.5f, z, "#E8F1FF", 19, 22);
            }
            // The shaft: bands of light every two meters, exactly like the one under the grass.
            JetShaft(k, P(PlateMid.x, HangarH, PlateMid.z), JetShaftH, 0); k.Box(dark, P(PlateMid.x, HangarH + JetShaftH, PlateMid.z), V(PlateW + 1, 0.2f, PlateL + 1), 0, 0.5f, false, true);
            var b = Built(k, "Roof"); while (b.MoveNext()) yield return null; UnderLamp(PlateMid.x, HangarH + 4, PlateMid.z, "#9FD8FF", 16, 12);
        }

        /// The four walls of the jet's shaft, from foot up. phase shifts the light bands.
        public static void JetShaft(Kit k, Vector3 foot, float h, float phase)
        {
            var wall = Surf.Get("concrete", "#59616A", 0.5f); var steel = Surf.Get("brushed", "#717A82", 1); var glow = Shapes.Glow(Shapes.Hex("#7FD0FF")); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.4f); float hx = PlateW / 2 + 0.2f, hz = PlateL / 2 + 0.2f, m = h / 2;
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(wall, foot + V(s * (hx + 0.2f), m, 0), V(0.4f, h, hz * 2 + 0.8f), 0, 0.4f, true, true); k.Box(wall, foot + V(0, m, s * (hz + 0.2f)), V(hx * 2, h, 0.4f), 0, 0.4f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(steel, foot + V(s * (hx - 0.12f), m, e * (hz - 0.12f)), V(0.24f, h, 0.24f), 0, 0.5f, true, true); k.Box(steel, foot + V(s * (hx - 0.1f), m, e * 4), V(0.2f, h, 0.3f), 0, 0.5f, true, true); }
                for (float y = phase; y < h - 0.1f; y += 2) { if (y < 0.05f) continue; bool big = Mathf.RoundToInt((y - phase) / 2) % 3 == 0; k.Box(big ? yellow : glow, foot + V(s * (hx - 0.015f), y, 0), V(0.03f, big ? 0.3f : 0.09f, hz * 2 - 1), 0, 0.5f, true, true); k.Box(big ? yellow : glow, foot + V(0, y, s * (hz - 0.015f)), V(hx * 2 - 1, big ? 0.3f : 0.09f, 0.03f), 0, 0.5f, true, true); }
            }
        }

        // ---------- The crack ----------

        const float CrackZ = 29.9f;
        /// Where your head is once you're all the way in.
        public Vector3 CrackDeep => P(HgX1 + 1.15f, 1.25f, CrackZ);

        /// The wall gave way here, from the other side. It's as wide as you are if you breathe in, and warm air comes out of it.
        IEnumerator HangarCrack()
        {
            var k = new Kit(); var wall = Surf.Get("concrete", "#6D747B", 0.5f); var rock = Surf.Get("stucco", "#6B4C3C", 0.6f, false, 1.2f, 1.2f); var dark = Shapes.Mat(Shapes.Hex("#0C0807"), 0.05f); var claw = Shapes.Mat(Shapes.Hex("#33383C"), 0.1f); var green = Shapes.Mat(Shapes.Hex("#49B36B"), 0.2f); var rng = new System.Random(8); float J() => (float)rng.NextDouble() - 0.5f;
            // Broken slabs lean in from both sides, wide apart at the hip and touching at the top.
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float y = i * 0.32f, half = 0.36f * (1 - Mathf.Pow(y / 2.75f, 2.4f)) + J() * 0.13f, wide = 0.86f - half; k.Box(wall, P(HgX1 + 0.17f + J() * 0.06f, y + 0.16f, CrackZ + s * (half + wide / 2)), V(0.36f, 0.4f, wide), Quaternion.Euler(s * (6 + J() * 26), J() * 14, 0), Vector2.one * 0.5f, true, true); k.Box(rock, P(HgX1 + 0.6f + J() * 0.2f, y + 0.16f, CrackZ + s * (half + 0.42f)), V(0.7f, 0.42f, 0.74f), Quaternion.Euler(s * 12 + J() * 30, J() * 30, J() * 20), Vector2.one * 0.5f, true, true); }
            yield return null;
            for (int i = 0; i < 14; i++) Rock(k, rock, P(HgX1 + 0.9f + J() * 0.8f + 0.5f, 0.2f + i % 7 * 0.4f, CrackZ + (i < 7 ? -1 : 1) * (0.62f + J() * 0.16f)), 0.32f, i); k.Box(rock, P(HgX1 + 1.1f, -0.04f, CrackZ), V(2.6f, 0.1f, 1.5f), 0, 0.5f); k.Box(dark, P(HgX1 + 2.35f, 1.35f, CrackZ), V(0.1f, 2.9f, 1.8f), 0, 0.5f, true, true); k.Box(dark, P(HgX1 + 1.35f, 2.72f, CrackZ), V(2.0f, 0.1f, 1.8f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(dark, P(HgX1 + 1.35f, 1.33f, CrackZ + s * 0.92f), V(2.0f, 2.76f, 0.1f), 0, 0.5f, true, true);
            for (int i = 0; i < 11; i++) { float a = i * 2.1f; Rock(k, i % 3 == 0 ? rock : wall, P(HgX1 - 0.25f - (i % 4) * 0.13f, 0.03f, CrackZ + (i % 2 == 0 ? -1 : 1) * (0.42f + i * 0.06f) + Mathf.Sin(a) * 0.05f), 0.07f + i % 3 * 0.035f, i + 30); }
            // Four claws, twice, and somebody's little arrow: a lizard with its nose down.
            foreach (var (z, y, lean) in new[] { (CrackZ + 1.05f, 1.75f, 18f), (CrackZ - 1.1f, 1.25f, -14f) }) for (int i = 0; i < 4; i++) k.Box(claw, P(HgX1 - 0.006f, y - i * 0.015f, z + (i - 1.5f) * 0.075f), V(0.008f, 0.46f - Mathf.Abs(i - 1.5f) * 0.07f, 0.016f), Quaternion.Euler(lean, 0, 0), Vector2.one, true, true);
            Lizard(k, green, P(HgX1 - 0.012f, 1.2f, CrackZ + 1.45f), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, 180), 0.4f); var b = Built(k, "The crack"); while (b.MoveNext()) yield return null;
            UnderLamp(HgX1 + 1.0f, 0.7f, CrackZ, "#FF8A3C", 5.5f, 5); Station(BoxAt("The crack", V(HgX1 + 0.1f, 1.3f, CrackZ), V(0.9f, 2.5f, 1.4f)), "crack", "A crack in the wall", V(HgX1 - 0.9f, 0, CrackZ), 90).Touch = P(HgX1 + 0.1f, 1.2f, CrackZ);
        }

        // ---------- The round stone room ----------

        /// The other end of the tank by the airfield fence: a drum of stone standing in the corner, older than the hangar round it.
        const float TankSpotX = 8.4f, TankSpotZ = 50;

        IEnumerator HangarTank()
        {
            var k = new Kit(); var stone = Surf.Get("ashlar", "#8C8172", 0.9f); var low = Surf.Get("ashlar", "#6F6658", 0.9f); var at = PlateSpot; const float R = 2.0f;
            PlateWall(k, at, 3, true, 180); Plate(k, at); k.Disc(stone, at + V(0, 3, 0), PlateR + 0.1f, 24); k.Ring(stone, at, R, 3.2f, 30, 270 + 21, 270 + 339); k.Cyl(low, at + V(0, 3.2f, 0), R + 0.12f, 0.24f, 36); k.Ring(low, at, R + 0.1f, 0.3f, 30, 270 + 21, 270 + 339);
            foreach (int s in new[] { -1, 1 }) k.Box(low, at + V(s * 0.7f, 1.5f, -1.68f), V(0.24f, 3, 0.6f), 0, 0.5f); k.Box(low, at + V(0, 2.84f, -1.68f), V(1.64f, 0.5f, 0.6f), 0, 0.5f, true, true); Lizard(k, Shapes.Mat(Shapes.Hex("#49B36B"), 0.2f), at + V(0, 2.86f, -1.99f), Quaternion.Euler(0, 0, 90), 0.62f);
            var b = Built(k, "Round room"); while (b.MoveNext()) yield return null; PlateSlab = PlateDoor(root, 180).transform; PlateSlab.position = at;
            for (int x = 6; x < 11; x++) for (int z = 47; z < 53; z++) { float dx = x + 0.5f - TankSpotX, dz = z + 0.5f - TankSpotZ; if (dx * dx + dz * dz < 2.3f * 2.3f) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); }
            Station(BoxAt("Stone room", V(TankSpotX, 1.4f, TankSpotZ - 1.7f), V(1.4f, 2.8f, 0.6f)), "plate", "Stone door", V(TankSpotX, 0, TankSpotZ - 3), 0); UnderLamp(TankSpotX, 2.4f, TankSpotZ - 0.2f, "#6F9CFF", 4, 1.4f); UnderLamp(TankSpotX, 3.0f, TankSpotZ - 3.6f, "#FFE3B5", 6, 4);
        }

        // ---------- The plate and what's on it ----------

        /// A slab of steel on four screws, its middle on the floor, its top at y 0.
        public static Transform MakePlate(Transform on)
        {
            var t = new GameObject("Jet plate").transform; t.SetParent(on, false); var k = new Kit(); var deck = Surf.Get("brushed", "#6A737A", 0.5f); var rib = Shapes.Mat(Shapes.Hex("#4B5258"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#24282C"), 0.4f); var blue = Shapes.Glow(Shapes.Hex("#6FC4FF"));
            k.Box(deck, V(0, -0.2f, 0), V(PlateW, 0.4f, PlateL), 0, 0.25f, true, true); for (int i = -5; i <= 5; i++) k.Box(rib, V(0, 0.004f, i * 1.75f), V(PlateW - 0.6f, 0.008f, 0.06f), 0, 0.5f); foreach (int s in new[] { -1, 0, 1 }) k.Box(rib, V(s * 5.2f, 0.004f, 0), V(0.06f, 0.008f, PlateL - 0.6f), 0, 0.5f);
            k.Box(yellow, V(0, 0.007f, 0), V(0.16f, 0.014f, PlateL - 2), 0, 0.5f); foreach (var (x, z) in new[] { (-1.95f, -1.6f + JetAhead), (1.95f, -1.6f + JetAhead), (0f, 5.2f + JetAhead) }) foreach (int s in new[] { -1, 1 }) k.Box(yellow, V(x, 0.05f, z + s * 0.5f), V(0.7f, 0.1f, 0.14f), 0, 0.5f);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 10; i++) k.Box(blue, V(s * (PlateW / 2 - 0.25f), 0.012f, -PlateL / 2 + 1 + i * (PlateL - 2) / 9), V(0.12f, 0.024f, 0.3f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Cyl(dark, V(s * (PlateW / 2 - 0.9f), -9, e * (PlateL / 2 - 0.9f)), 0.3f, 8.7f, 12); }
            k.Build(t, "Plate").transform.localPosition = Vector3.zero; return t;
        }

        /// Steps on wheels, up to the black jet's cockpit.
        void AirStairs(Kit k, float sx, float sz)
        {
            var steel = Surf.Get("brushed", "#9AA1A8", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var rubber = Shapes.Mat(Shapes.Hex("#17181A"), 0.2f);
            for (int i = 0; i < 7; i++) k.Box(steel, P(sx + 2.3f - i * 0.3f, 0.28f + i * 0.28f, sz), V(0.32f, 0.05f, 0.9f), 0, 0.5f, true, true); k.Box(steel, P(sx - 0.15f, 2.24f, sz), V(0.95f, 0.06f, 1.0f), 0, 0.5f, true, true);
            foreach (int s in new[] { -1, 1 }) { k.Tube(yellow, P(sx + 2.5f, 0.1f, sz + s * 0.47f), P(sx + 0.3f, 2.2f, sz + s * 0.47f), 0.04f, 8); k.Tube(yellow, P(sx + 2.5f, 1.05f, sz + s * 0.47f), P(sx + 0.3f, 3.15f, sz + s * 0.47f), 0.025f, 8); foreach (var (x, y) in new[] { (2.5f, 0.1f), (1.4f, 1.15f), (0.3f, 2.2f) }) k.Tube(yellow, P(sx + x, y, sz + s * 0.47f), P(sx + x, y + 0.95f, sz + s * 0.47f), 0.022f, 6); foreach (var x in new[] { 0.35f, 2.4f }) { k.Tube(rubber, P(sx + x, 0.13f, sz + s * 0.42f), P(sx + x, 0.13f, sz + s * 0.52f), 0.13f, 14); if (x < 1) k.Tube(steel, P(sx + x, 0.13f, sz + s * 0.44f), P(sx + x, 2.2f, sz + s * 0.44f), 0.03f, 6); } }
        }

        IEnumerator JetPlateSteps()
        {
            JetPlate = MakePlate(root); JetPlate.position = P(PlateMid.x, 0, PlateMid.z); yield return null; var k = new Kit(); var dark = Shapes.Mat(Shapes.Hex("#15181B"), 0.3f); var wall = Surf.Get("concrete", "#59616A", 0.5f); float hx = PlateW / 2, hz = PlateL / 2;
            foreach (int s in new[] { -1, 1 }) { k.Box(wall, P(PlateMid.x + s * (hx + 0.1f), -2, PlateMid.z), V(0.2f, 4, PlateL + 0.4f), 0, 0.5f, false); k.Box(wall, P(PlateMid.x, -2, PlateMid.z + s * (hz + 0.1f)), V(PlateW, 4, 0.2f), 0, 0.5f, false); } k.Box(dark, P(PlateMid.x, -4, PlateMid.z), V(PlateW, 0.1f, PlateL), 0, 0.5f);
            // Stairs on wheels at the cockpit, a fuel cart, chocks, a cart of things that beep.
            var steel = Surf.Get("brushed", "#9AA1A8", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var rubber = Shapes.Mat(Shapes.Hex("#17181A"), 0.2f); var red = Shapes.Mat(Shapes.Hex("#B23A2E"), 0.4f); float sx = PlateMid.x + 2.2f, sz = PlateMid.z + 3.4f + JetAhead;
            AirStairs(k, sx, sz);
            { var g = Group("Air stairs", Vector3.zero); var b = k.BuildSteps(g.transform, "Things by the jet", true, true); g.transform.position = Vector3.zero; while (b.MoveNext()) yield return null; }
            k = new Kit(); float cx = PlateMid.x - 10.3f, cz = 46; k.Box(red, P(cx, 0.75f, cz), V(1.5f, 0.9f, 2.6f), 0, 0.5f); k.Tube(steel, P(cx, 1.55f, cz - 1.0f), P(cx, 1.55f, cz + 1.0f), 0.5f, 18); foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) k.Tube(rubber, P(cx + s * 0.62f, 0.3f, cz + e * 0.85f), P(cx + s * 0.8f, 0.3f, cz + e * 0.85f), 0.3f, 16); k.Tube(rubber, P(cx + 0.7f, 0.9f, cz), P(cx + 1.0f, 0.05f, cz - 0.6f), 0.05f, 8); k.Tube(rubber, P(cx + 1.0f, 0.05f, cz - 0.6f), P(cx + 1.8f, 0.05f, cz - 2.4f), 0.05f, 8); BlockArea(cx - 1, cz - 1.4f, cx + 1, cz + 1.4f); Sign(P(cx - 0.77f, 0.8f, cz), 270, "JP-0  NO SMOKING", "#20262B", 1.9f, 0.32f);
            var bs = Built(k, "Fuel cart"); while (bs.MoveNext()) yield return null;
            // What sends the plate up: a yellow post with one big button.
            k = new Kit(); float bx = PlateMid.x + PlateW / 2 + 1.6f, bz = PlateMid.z - 4; k.Box(yellow, P(bx, 0.6f, bz), V(0.32f, 1.2f, 0.32f), 0, 0.5f); k.Box(rubber, P(bx, 1.24f, bz), V(0.42f, 0.1f, 0.42f), 0, 0.5f, true, true); k.Dome(red, P(bx, 1.29f, bz), 0.1f, 0.09f, 14, 4); k.Build(root, "Lift post"); Grid.Block(HouseGrid.ToCell(P(bx, 0, bz)));
            if (!JetGone) StandJet(); for (int x = 26; x < 43; x++) for (int z = 29; z < 49; z++) if (JetCell(x + 0.5f - PlateMid.x, z + 0.5f - PlateMid.z - JetAhead)) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            BlockArea(sx - 0.4f, sz - 0.4f, sx + 2.4f, sz + 0.4f);
            var j = Station(BoxAt("The Nightjar", V(PlateMid.x, 1.9f, PlateMid.z), V(4, 2.4f, 15)), "nightjar", "The Nightjar", V(sx + 3.3f, 0, sz), 270); j.Touch = P(sx + 1.6f, 1.6f, sz); yield return null;
        }

        /// Under the wings you can walk; into the wheels and the belly you can't.
        static bool JetCell(float x, float z) => Mathf.Abs(x) < 1.0f && z > -7.6f && z < 8.6f || Mathf.Abs(x) < 2.6f && z > -7.6f && z < 0 || Mathf.Abs(x) < 5.4f && z > -7.4f && z < -4;

        public void StandJet()
        {
            if (HangarJet != null) return; HangarJet = new GameObject("The Nightjar").transform; HangarJet.SetParent(root, false); HangarJet.position = P(PlateMid.x, 0, PlateMid.z + JetAhead); var parts = new Dictionary<string, Transform>(); BlackJet.Make(HangarJet, parts); foreach (var n in new[] { "BurnL", "BurnR" }) parts[n].gameObject.SetActive(false);
        }

        public void JetLeaves() { if (HangarJet != null) Destroy(HangarJet.gameObject); HangarJet = null; }
    }
}
