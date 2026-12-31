using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The gates of a concourse at Maple International, one at a time, so a gate can change its colors while you stand there:
    /// the seats, the desk with its screen, the portal in the glass and the bridge you walk down to the plane.
    public partial class Workplace
    {
        public class ConGate
        {
            public int G; public Transform Dress, Plane, Gear; public bool Near; public AirSpec S; public JetWay Way; public Vector3 At, Door; public float Yaw, Dir; public string Key;
            /// Nothing stands here: the doors are shut.
            public bool Shut => S == null;
        }
        public readonly List<ConGate> ConGatesOf = new List<ConGate>(); static readonly float[] ConX = { 10.5f, 43, 89, 121.5f }; const float GateNose = 11, Apron = 4.6f; static Material conClear;
        /// The portal's middle, from the gate's own spot.
        const float PortalX = 6.2f;

        /// The outer walls between the portals: a low sill, bars and a rail, left open where you walk through.
        void GlassSide(Kit k, float z, Material white, Material steel)
        {
            var cuts = new List<(float a, float b)>(); foreach (float gx in ConX) cuts.Add((gx + PortalX - 1.12f, gx + PortalX + 1.12f)); float from = 0; cuts.Add((W, W));
            foreach (var (a, b) in cuts) { float m = (from + a) / 2, w = a - from; if (w > 0.01f) { k.Box(white, P(m, 0.35f, z), V(w, 0.7f, 0.25f), 0, 0.5f); k.Box(steel, P(m, 3.2f, z), V(w, 0.07f, 0.12f), 0, 0.5f); } from = b; }
            k.Box(white, P(W / 2, 5.6f, z), V(W, 0.5f, 0.3f), 0, 0.5f);
            for (float x = 0; x <= W; x += 3) { bool door = false; foreach (var (a, b) in cuts) door |= x > a - 0.1f && x < b + 0.1f && b > a; float y0 = door ? 3.4f : 0.3f; k.Box(x % 6 < 1 ? white : steel, P(x, (y0 + 5.7f) / 2, z), V(x % 6 < 1 ? 0.24f : 0.08f, 5.7f - y0, 0.2f), 0, 0.5f); }
        }

        internal string GateKeyIn(int g) => MapleGates.Key(g) + (MapleGates.Spec(g) == null ? "-" : MapleGates.Spec(g).Id);

        /// Put gate i together, or together again in new colors.
        internal void DressConGate(int i)
        {
            int g = Letter * 8 + i; while (ConGatesOf.Count <= i) ConGatesOf.Add(new ConGate()); var c = ConGatesOf[i]; Scrap(c.Dress); Scrap(c.Plane); Scrap(c.Gear); c.Plane = c.Gear = null; c.Near = false; c.G = g; c.Key = GateKeyIn(g);
            bool north = i % 2 == 1, mine = MapleGates.Mine[g]; float x = ConX[i / 2], dir = c.Dir = north ? 1 : -1, wallZ = north ? D : 0, face = north ? 180 : 0; string gate = MapleGates.Name(g), hex = mine ? MapleGates.Hex : ConMain[Letter], second = mine ? MapleGates.Trim : ConSoft[Letter]; Vector3 At(float dx, float y, float dz) => P(x + dx, y, wallZ - dir * dz);
            Material M(string h, float s = 0.4f) => Shapes.Mat(Shapes.Hex(h), s); var main = M(hex); var soft = M(second); var white = M("#ECEBE6", 0.45f); var steel = M("#C7CCD3", 0.75f); var dark = M("#2B313A", 0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFF6E6")); var wood = Look.Wood(Letter == 1 ? "#C9B79A" : "#B98A5E", 1);
            c.Dress = new GameObject("Dress " + gate).transform; c.Dress.SetParent(root, false); var k = new Kit { Chart = true }; void Say(Vector3 at, float yaw, string text, string color, float w, float h) => Town.Sign(at, yaw, text, color, w, h, c.Dress);

            // Seats in rows, an armrest between each two, a little table at the end with plugs in it.
            int skip = Letter == 0 && i == 0 ? 2 : 0;      // fewer at A1, so there's room to walk through the bridge doors
            for (int row = 0; row < 3; row++)
            {
                k.Box(dark, At(-3.4f + skip * 0.64f, 0.4f, 2.6f + row * 1.9f), V(7.4f - skip * 1.28f, 0.06f, 0.12f), 0, 0.5f);
                for (int s = skip; s < 6; s++)
                {
                    var p = At(-6.6f + s * 1.28f, 0, 2.6f + row * 1.9f); bool table = s == 5; k.Box(table ? wood : main, p + V(0, 0.45f, 0), V(1.0f, 0.09f, 0.62f), 0, 0.5f); foreach (float dx in new[] { -0.42f, 0.42f }) k.Box(steel, p + V(dx, 0.2f, 0), V(0.05f, 0.4f, 0.5f), 0, 0.5f);
                    if (table) { k.Box(dark, p + V(0, 0.53f, dir * 0.12f), V(0.34f, 0.07f, 0.12f), 0, 0.5f); foreach (float dx in new[] { -0.1f, 0, 0.1f }) k.Box(glow, p + V(dx, 0.572f, dir * 0.12f), V(0.045f, 0.01f, 0.03f), 0, 0.5f); continue; }
                    k.Box(main, p + V(0, 0.82f, -dir * 0.3f), V(1.0f, 0.68f, 0.08f), Quaternion.Euler(-dir * 8, 0, 0), Vector2.one, true, true); k.Box(soft, p + V(0, 1.12f, -dir * 0.335f), V(1.0f, 0.10f, 0.09f), Quaternion.Euler(-dir * 8, 0, 0), Vector2.one, true, true); foreach (float dx in new[] { -0.56f, 0.56f }) { k.Box(dark, p + V(dx, 0.66f, 0), V(0.06f, 0.04f, 0.46f), 0, 0.5f); k.Box(steel, p + V(dx, 0.55f, 0.12f * dir), V(0.04f, 0.2f, 0.04f), 0, 0.5f); }
                }
            }

            // The portal: a deep frame in the airline's color with light round it, and the doors.
            foreach (float dx in new[] { -1.46f, 1.46f }) k.Box(main, At(PortalX + dx, 1.7f, 0.2f), V(0.68f, 3.4f, 0.75f), 0, 0.5f); k.Box(main, At(PortalX, 3.02f, 0.2f), V(2.3f, 0.76f, 0.75f), 0, 0.5f, true, true); foreach (float dx in new[] { -1.1f, 1.1f }) k.Box(glow, At(PortalX + dx, 1.32f, 0.585f), V(0.05f, 2.62f, 0.03f), 0, 0.5f); k.Box(glow, At(PortalX, 2.63f, 0.585f), V(2.2f, 0.05f, 0.03f), 0, 0.5f, true, true); k.Box(soft, At(PortalX, 3.42f, 0.2f), V(3.6f, 0.08f, 0.8f), 0, 0.5f, true, true);
            c.S = MapleGates.Spec(g); bool wide = c.S != null && c.S.Half > 2.4f; int far = i / 2 % 2; float shift = !wide && (north ? far == 0 : far == 1) ? 3.5f : 0;
            var s0 = c.S ?? MapleGates.Plain("737"); float nose = c.S == null ? 3 : GateNose; c.Way = new JetWay(s0, nose, Apron, shift); c.Yaw = north ? 180 : 0; c.At = P(x + PortalX + (north ? c.Way.X : -c.Way.X), -Apron, wallZ + dir * c.Way.Wall); c.Door = P(x + PortalX, 0, wallZ - dir * 0.35f);
            if (c.Shut) { k.Box(dark, At(PortalX, 1.3f, 0.1f), V(2.2f, 2.6f, 0.08f), 0, 0.5f); foreach (float dx in new[] { -0.55f, 0.55f }) k.Box(M("#33475A", 0.9f), At(PortalX + dx, 1.45f, 0.15f), V(0.86f, 1.9f, 0.03f), 0, 0.5f); k.Box(steel, At(PortalX, 1.3f, 0.16f), V(0.06f, 2.6f, 0.05f), 0, 0.5f); foreach (float dx in new[] { -0.16f, 0.16f }) k.Tube(steel, At(PortalX + dx, 0.8f, 0.24f), At(PortalX + dx, 1.5f, 0.24f), 0.022f, 6); }
            else foreach (int e in new[] { -1, 1 }) { k.Box(dark, At(PortalX + e * 1.09f, 1.28f, -0.52f), V(0.06f, 2.5f, 0.95f), 0, 0.5f, true, true); k.Box(M("#33475A", 0.9f), At(PortalX + e * 1.05f, 1.45f, -0.52f), V(0.03f, 1.7f, 0.7f), 0, 0.5f, true, true); }
            Say(At(PortalX, 4.15f, 0.7f), face, gate, hex, 2.2f, 1.2f); if (mine) Say(At(PortalX - 5.6f, 4.15f, 0.7f), face, MapleGates.Brand, hex, 7.4f, 1.2f);

            // The desk, with a stripe of color and the screen over it that says where to. A rope lane leads up to it.
            k.Block(wood, At(3.4f, 0, 2.6f), V(1.8f, 1.08f, 0.7f), 0, 0.5f); k.Box(main, At(3.4f, 0.55f, 2.97f), V(1.7f, 0.62f, 0.04f), 0, 0.5f); k.Box(soft, At(3.4f, 0.21f, 2.975f), V(1.7f, 0.05f, 0.04f), 0, 0.5f); k.Box(white, At(3.4f, 1.12f, 2.6f), V(2.0f, 0.07f, 0.9f), 0, 0.5f); k.Box(dark, At(3.0f, 1.36f, 2.42f), V(0.46f, 0.32f, 0.05f), 0, 0.5f, true, true); k.Box(steel, At(3.0f, 1.18f, 2.42f), V(0.08f, 0.1f, 0.08f), 0, 0.5f); k.Box(dark, At(4.05f, 1.22f, 2.7f), V(0.18f, 0.14f, 0.24f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), At(4.05f, 1.295f, 2.72f), V(0.1f, 0.012f, 0.1f), 0, 0.5f);
            k.Box(dark, At(3.4f, 2.6f, 2.2f), V(2.6f, 1.2f, 0.1f), 0, 0.5f, true, true); foreach (float dx in new[] { -1.2f, 1.2f }) k.Box(steel, At(3.4f + dx, 1.3f, 2.2f), V(0.06f, 2.6f, 0.06f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#12304A")), At(3.4f, 2.6f, 2.26f), V(2.45f, 1.05f, 0.02f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex(hex)), At(3.4f, 3.06f, 2.275f), V(2.45f, 0.13f, 0.012f), 0, 0.5f);
            for (int r = 0; r < 4; r++) k.Box(Shapes.Glow(Shapes.Hex(r == 0 ? "#F2C230" : "#E8F1FF")), At(3.05f, 2.88f - r * 0.2f, 2.28f), V(1.5f - r * 0.2f, 0.08f, 0.01f), 0, 0.5f);
            foreach (float dx in new[] { 4.95f, 7.45f }) for (int j = 0; j < 3; j++) { var p = At(dx, 0, 1.3f + j * 1.25f); k.Cyl(steel, p, 0.16f, 0.03f, 14); k.Cyl(steel, p, 0.03f, 0.98f, 8); if (j < 2) k.Box(main, p + V(0, 0.9f, -dir * 0.625f), V(0.012f, 0.06f, 1.22f), 0, 0.5f, true, true); }
            k.Build(c.Dress, "Gate", true, true);

            // The bridge itself, clear on both sides.
            if (conClear == null) conClear = Town.SeeThrough(new Color(0.72f, 0.84f, 0.90f, 0.13f)); var b = new Kit { Chart = true }; var pane = new Kit(); c.Way.Draw(b, pane, c.At, c.Yaw, hex, conClear); b.Build(c.Dress, "Bridge", true, true); pane.Build(c.Dress, "Bridge glass", false, true); ConPlane(c, false);
        }

        /// Customers and guests, a departures board over the middle, bins and phones charging at standing tables.
        void FillShops(Kit k, string[] kinds, (float a, float b, float front, int dir)[] slots, int n)
        {
            Material M(string h, float s = 0.4f) => Shapes.Mat(Shapes.Hex(h), s); var steel = M("#C7CCD3", 0.75f); var dark = M("#22262D", 0.5f); var white = M("#ECEBE6", 0.45f); var wood = Look.Wood(n == 1 ? "#C9B79A" : "#B98A5E", 1); string[] who = { "Casual2_Female", "Suit_Male", "Casual_Male", "Casual3_Female", "Suit_Female", "Casual2_Male", "OldClassy_Female", "OldClassy_Male" }; int seed = n * 11; const float Near = 21;
            for (int i = 0; i < slots.Length; i++)
            {
                var (a, b, front, dir) = slots[i]; float w = b - a, back = dir > 0 ? 0 : 180, out1 = back + 180; string kind = kinds[i]; Vector3 Q(float x, float v) => P(a + x, 0, front + dir * v); void One(float x, float v, float yaw, bool sit = false, float seat = 0.5f) { seed++; Motion.Stay(Q(x, v), yaw, who[(seed * 5 + i) % who.Length], seed, sit, seat, Near); }
                switch (kind)
                {
                    case "coffee": One(1.6f + (w - 3.2f) / 5, 2.2f, back, true, 0.74f); One(1.6f + (w - 3.2f) * 3 / 5, 2.2f, back, true, 0.74f); One(w / 2 + 2.6f, 1.3f, back - 20); break;
                    case "bar": One(2 + (w - 4) / 6, 2.0f, back, true, 0.74f); One(2 + (w - 4) * 2 / 6, 2.0f, back, true, 0.74f); One(2 + (w - 4) * 5 / 6, 2.0f, back, true, 0.74f); break;
                    case "burger": case "taco": case "donut": case "noodle": One(w / 2 - 1.1f, 1.7f, back); One(w / 2 - 1.2f, 0.7f, back + 12); break;
                    case "lounge": One(1.4f, 1.95f, out1, true); One(7.4f, 1.95f, out1, true); One(4.4f, 4.95f, out1, true); break;
                    case "spa": One(1.5f + (w - 3) / 4, 4.55f, out1, true); One(1.5f + (w - 3) * 3 / 4, 4.55f, out1, true); break;
                    default: One(w * 0.32f, 5.1f, back + 10); One(w * 0.62f, 1.2f, back - 35); break;
                }
            }
            // Somebody at half of the little tables.
            foreach (var (x, z, s) in new[] { (54.5f, 9.3f, -1), (54.5f, 9.3f, 1), (76.5f, 9.3f, 1), (54.5f, 20.8f, 1), (76.5f, 20.8f, -1) }) { seed++; Motion.Stay(P(x + s * 0.8f, 0, z), s < 0 ? 90 : 270, who[seed % who.Length], seed, true, 0.5f, 26); }
            Motion.Flaps(P(66, 5.75f, 22.8f), 9.6f, 2.2f); foreach (float dx in new[] { -4, 4 }) k.Box(steel, P(66 + dx, 7.9f, 23), V(0.06f, 2.0f, 0.06f), 0, 0.5f);
            // Three bins in a row: trash, paper, bottles.
            foreach (var (x, z) in new[] { (36f, 7.6f), (95.5f, 22.4f), (36f, 22.4f), (95.5f, 7.6f) })
            {
                for (int j = 0; j < 3; j++) { var p = P(x + (j - 1) * 0.52f, 0, z); k.Box(steel, p + V(0, 0.5f, 0), V(0.5f, 1.0f, 0.5f), 0, 0.5f); k.Box(M(j == 0 ? "#2B313A" : j == 1 ? "#2B6CB0" : "#3F8F5A"), p + V(0, 1.02f, 0), V(0.52f, 0.05f, 0.52f), 0, 0.5f); k.Box(dark, p + V(0, 1.05f, 0), V(0.24f, 0.02f, 0.24f), 0, 0.5f); } Grid.Block(HouseGrid.ToCell(P(x, 0, z))); Grid.Block(HouseGrid.ToCell(P(x - 0.52f, 0, z)));
            }
            // A standing table where phones charge, a screen on its post.
            foreach (float x in new[] { 38f, 94f })
            {
                float z = x < 60 ? 20.6f : 9.4f; k.Box(wood, P(x, 1.05f, z), V(2.4f, 0.07f, 0.6f), 0, 0.5f, true, true); foreach (float e in new[] { -1f, 1f }) k.Box(steel, P(x + e, 0.52f, z), V(0.08f, 1.04f, 0.44f), 0, 0.5f); k.Box(steel, P(x, 1.5f, z), V(0.06f, 0.9f, 0.06f), 0, 0.5f); foreach (float s in new[] { -1f, 1f }) k.Box(Shapes.Glow(Shapes.Hex("#24567E")), P(x, 1.95f, z + s * 0.045f), V(0.9f, 0.5f, 0.02f), 0, 0.5f); k.Box(dark, P(x, 1.95f, z), V(0.96f, 0.56f, 0.07f), 0, 0.5f);
                for (int j = 0; j < 5; j++) k.Box(j % 2 == 0 ? dark : white, P(x - 0.9f + j * 0.42f, 1.095f, z + (j % 2 == 0 ? 0.12f : -0.1f)), V(0.08f, 0.012f, 0.16f), j * 25, 0.5f); for (float t = -1; t <= 1; t += 1) Grid.Block(HouseGrid.ToCell(P(x + t, 0, z))); seed++; Motion.Stay(P(x + 0.5f, 0, z + (x < 60 ? -0.75f : 0.75f)), x < 60 ? 0 : 180, who[seed % who.Length], seed, false, 0.5f, 26);
            }
        }

        void Scrap(Transform t) { if (t == null) return; foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(t.gameObject); }

        /// The plane at a gate: light from across the hall, real from its own windows, with the belts and trucks round it.
        internal void ConPlane(ConGate c, bool near)
        {
            Scrap(c.Plane); Scrap(c.Gear); c.Plane = c.Gear = null; c.Near = near; if (c.S == null) return; var s = c.S; var paint = MapleGates.Paint(c.G);
            if (near) { c.Plane = Airframe.Parked(root, s.Name, c.At, c.Yaw, s, paint); } else { var k = new Kit { Chart = true }; MapleGates.FarPlane(k, s, paint); c.Plane = k.Build(root, s.Name, true, true).transform; c.Plane.SetPositionAndRotation(c.At, Quaternion.Euler(0, c.Yaw, 0)); return; }
            c.Gear = new GameObject("Round " + s.Name).transform; c.Gear.SetParent(root, false); var y = new AirYard { Root = c.Gear }; y.Turnround(0, 0, c.G * 5 + 3, paint.Tail, true, c.G % 3 != 0, c.G % 4 != 1, s, true); float hold = s.Holds.Length > 0 ? s.Holds[0] : 9.6f, wide = Mathf.Max(0, s.Half - 1.98f); c.Gear.gameObject.AddComponent<BagBelt>().Set(V(hold + 0.3f, 1.27f, 9.8f + wide), V(hold + 0.3f, s.Belly + 0.78f, 1.8f + wide), c.G);
            c.Gear.SetPositionAndRotation(c.At + Quaternion.Euler(0, c.Yaw, 0) * V(0, 0, s.NoseD), Quaternion.Euler(0, c.Yaw - 270, 0));
        }

        /// Every now and then: colors that changed, and the real planes for the gates you're close to.
        internal void ConGatesTick(Vector3 me)
        {
            if (!IsConcourse || Unfinished) return; ConGate make = null, drop = null; float low = 44, high = 58; int near = 0;
            for (int i = 0; i < ConGatesOf.Count; i++)
            {
                var c = ConGatesOf[i]; if (c.Key != GateKeyIn(c.G)) { DressConGate(i); return; } if (c.S == null) continue; float d = Mathf.Abs(c.At.x - me.x) + Mathf.Abs(c.Door.z - me.z) * 0.4f; if (c.Near) { near++; if (d > high) { high = d; drop = c; } } else if (d < low) { low = d; make = c; }
            }
            if (drop != null) ConPlane(drop, false); else if (make != null && near < 3) ConPlane(make, true);
        }
    }
}
