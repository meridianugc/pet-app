using UnityEngine;

namespace PocketPet
{
    /// The top of the control tower. It really is up there, 48 meters over the airfield, so what you see
    /// out of the glass is the airport itself: jets landing, rolling between the concourses and leaving.
    public partial class Workplace
    {
        public const float CabW = 16, CabY = 48;
        public Thing CabLift, CabGlass, CabDesk;
        /// The tower elevator, at the east end of Concourse C.
        public Thing TowerDoor;

        /// Where to build it so its middle lands on the tower (interiors are lifted north, this one isn't).
        public static readonly Vector3 CabOrigin = new Vector3(Town.TowerAt.x - CabW / 2, 0, Town.TowerAt.z - CabW / 2 - Lift);

        /// Whether a camera there would be out through the glass, or have the elevator in its view of you.
        public bool CabHides(Vector3 look, Vector3 cam)
        {
            float x = cam.x - O.x - 8, z = cam.z - O.z - 8;
            if (x * x + z * z > 6.7f * 6.7f) return true;
            for (int i = 1; i <= 10; i++)
            {
                var p = Vector3.Lerp(look, cam, i / 10f); x = p.x - O.x; z = p.z - O.z;
                if (x > 6.4f && x < 9.6f && z > 7.95f && z < 11.2f) return true;
            }
            return false;
        }

        void TowerCab()
        {
            Air = new AirStyle(); S = O; entryAt = O + V(8, 0, 5.6f); centerAt = O + V(8, 0, 8);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            var ground = O; O += V(0, CabY, 0); var k = new Kit(); var mid = V(8, 0, 8);
            Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);
            var carpet = Look.Carpet("#34495E"); var steel = M("#C7CCD3", 0.75f); var dark = M("#22262D", 0.5f); var wood = Look.Wood("#B98A5E", 1); var white = M("#ECEBE6", 0.45f); var glow = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            Vector3 Q(float a, float r, float y) => P(8 + Mathf.Sin(a) * r, y, 8 + Mathf.Cos(a) * r);
            k.Cyl(carpet, P(8, 0, 8), 7.3f, 0.02f, 24); k.Cyl(white, P(8, 4.0f, 8), 7.4f, 0.15f, 24); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = (i + 1) * Mathf.PI / 8; k.Tri(white, P(8, 3.95f, 8), Q(b, 7.4f, 3.95f), Q(a, 7.4f, 3.95f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(white, P(8, 3.95f, 8), Q(a, 7.4f, 3.95f), Q(b, 7.4f, 3.95f), Vector2.zero, Vector2.up, Vector2.right); k.Box(steel, Q(a, 4.6f, 3.9f), V(0.1f, 0.08f, 4.6f), a * Mathf.Rad2Deg, 0.5f, true, true); k.Box(glow, (Q(a, 5.6f, 3.88f) + Q(b, 5.6f, 3.88f)) / 2, V(0.9f, 0.05f, 0.12f), (a + b) / 2 * Mathf.Rad2Deg, 0.5f, true, true); }
            // Glass all the way round, leaning out, with a rail to hold on to.
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = (i + 1) * Mathf.PI / 8, m = (a + b) / 2; k.Tube(steel, Q(a, 7.2f, 0), Q(a, 7.35f, 4), 0.07f, 6, false); k.Box(dark, Q(m, 7.15f, 0.25f), V(2.9f, 0.5f, 0.16f), m * Mathf.Rad2Deg, 0.5f); k.Tube(steel, Q(a, 6.75f, 1.05f), Q(b, 6.75f, 1.05f), 0.04f, 6, false); if (i % 2 == 0) k.Tube(steel, Q(a, 6.75f, 0), Q(a, 6.75f, 1.05f), 0.03f, 6, false); }
            // Desks in an arc facing the concourses and runways: radar, strips, radios, and the crew.
            string[] crew = { "Suit_Female", "Casual_Male", "Suit_Male", "Casual2_Female" };
            for (int i = 0; i < 5; i++)
            {
                float a = (new[] { 100f, 145, 180, 215, 260 }[i]) * Mathf.Deg2Rad, yaw = a * Mathf.Rad2Deg; var turn = Quaternion.Euler(0, yaw, 0); var at = Q(a, 5.0f, 0); Vector3 D(float x, float y, float z) => at + turn * V(x, y, z);
                k.Block(dark, at, V(2.4f, 0.72f, 0.8f), yaw, 0.5f); k.Box(wood, D(0, 0.76f, -0.05f), V(2.5f, 0.06f, 1.0f), yaw, 0.5f);
                for (int s = -1; s <= 1; s++)
                {
                    var face = turn * Quaternion.Euler(-18, 0, 0); var c = D(s * 0.76f, 1.08f, 0.22f); k.Box(dark, c, V(0.7f, 0.5f, 0.05f), face, Vector2.one, true, true); k.Box(Shapes.Glow(Shapes.Hex(s == 0 ? "#0C2A1C" : "#10233A")), c - face * V(0, 0, 0.03f), V(0.64f, 0.44f, 0.01f), face, Vector2.one);
                    if (s == 0) { for (int q = 0; q < 7; q++) k.Box(Shapes.Glow(Shapes.Hex(q == 0 ? "#F2C230" : "#3DDC97")), c + face * V(-0.24f + (q * 37 % 48) / 100f, -0.16f + (q * 23 % 32) / 100f, -0.04f), V(0.03f, 0.03f, 0.01f), face, Vector2.one); k.Box(Shapes.Glow(Shapes.Hex("#2C8F5F")), c - face * V(0, 0, 0.037f), V(0.008f, 0.42f, 0.01f), face * Quaternion.Euler(0, 0, 40), Vector2.one); }
                    else for (int q = 0; q < 5; q++) k.Box(Shapes.Glow(Shapes.Hex(q == 0 ? "#F2C230" : "#CFE3FF")), c + face * V(-0.05f - q * 0.02f, 0.15f - q * 0.075f, -0.04f), V(0.44f - q * 0.04f, 0.025f, 0.01f), face, Vector2.one);
                }
                for (int q = 0; q < 6; q++) k.Box(Shapes.Mat(Shapes.Hex(new[] { "#F2C230", "#F6F5F0", "#8FC7E8" }[q % 3]), 0.2f), D(-0.9f + q * 0.13f, 0.81f, -0.3f), V(0.1f, 0.02f, 0.3f), yaw, 0.5f);
                k.Cyl(white, D(0.9f, 0.79f, -0.3f), 0.05f, 0.1f, 10); k.Tube(dark, D(0.35f, 0.8f, -0.2f), D(0.35f, 1.1f, -0.3f), 0.012f, 5); k.Cyl(M("#C8372D"), D(0.62f, 0.79f, -0.34f), 0.04f, 0.03f, 10);
                if (i == 2) continue;      // this chair is free
                var chair = Q(a, 3.9f, 0); k.Cyl(steel, chair, 0.05f, 0.44f, 8); k.Cyl(steel, chair, 0.32f, 0.05f, 10); k.Box(dark, chair + V(0, 0.46f, 0), V(0.52f, 0.1f, 0.5f), yaw, 0.5f); k.Box(dark, chair + turn * V(0, 0.8f, -0.27f), V(0.48f, 0.6f, 0.08f), yaw, 0.5f, true, true);
                var who = Avatar.Spawn(root, crew[i > 2 ? i - 1 : i], 1 + i % 4, i, (i * 3) % 8, i % 5, "Controller"); who.transform.position = chair + V(0, 0.5f + Sim.SitLift, 0); who.transform.rotation = turn; who.Freeze("sitdown");
            }
            // The elevator you came up in, with the coffee corner on its back.
            k.Block(white, P(8, 0, 9.4f), V(2.6f, 3.9f, 2.2f), 0, 0.5f); k.Box(steel, P(8, 1.2f, 8.26f), V(1.6f, 2.4f, 0.08f), 0, 0.5f); k.Box(dark, P(8, 1.2f, 8.2f), V(0.04f, 2.4f, 0.04f), 0, 0.5f); k.Box(glow, P(8, 2.55f, 8.22f), V(1.7f, 0.1f, 0.06f), 0, 0.5f);
            k.Block(wood, P(8, 0, 10.75f), V(1.8f, 0.9f, 0.5f), 0, 0.5f); k.Block(dark, P(7.6f, 0.9f, 10.75f), V(0.4f, 0.45f, 0.35f), 0, 0.5f); for (int i = 0; i < 4; i++) k.Cyl(white, P(8.1f + i * 0.14f, 0.9f, 10.75f), 0.05f, 0.1f, 8);
            Town.Sign(P(8, 3.1f, 8.2f), 180, "MAPLE TOWER", "#1C2A44", 2.3f, 0.45f, root);
            k.Build(root, "Tower cab", false, true);
            Lamp(V(8, 3.4f, 4.5f), 9, 0.7f, "#FFE3B8"); Lamp(V(8, 3.4f, 12.5f), 9, 0.7f, "#FFE3B8");
            Thing Make(string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face) { var g = Group(title, at); var b = g.AddComponent<BoxCollider>(); b.size = size; return MakeThing(g, id, title, stand, face); }
            CabLift = Make("cablift", "Elevator down", V(8, 1.3f, 8.3f), V(1.8f, 2.6f, 0.5f), V(8, 0, 7.2f), 0);
            CabGlass = Make("cabglass", "Binoculars", V(8, 1.2f, 14.4f), V(3.5f, 1.6f, 0.9f), V(8, 0, 13.3f), 0);
            CabDesk = Make("cabdesk", "Controller's desk", V(8, 1.0f, 3.0f), V(2.4f, 1.4f, 1.0f), V(8, 0, 4.4f), 180);
            O = ground;
            // You can walk anywhere inside the ring of desks and glass.
            for (int x = 0; x < CabW; x++) for (int z = 0; z < CabW; z++) { float dx = x + 0.5f - mid.x, dz = z + 0.5f - mid.z, r = Mathf.Sqrt(dx * dx + dz * dz); bool desk = z < 8 && r > 4.3f, lift = x >= 6 && x < 10 && z >= 8 && z < 11; if (r > 6.3f || desk || lift) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z)); }
        }
    }
}
