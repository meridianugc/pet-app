using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The board in the bunker: eight photos to bring back from under the airport, the five pages, and string between them.
    public partial class Workplace
    {
        public Thing ClueWall { get; private set; }
        readonly List<GameObject> pinned = new List<GameObject>(); int pinnedAs = -1;
        const float BoardZ = 7.2f;

        Vector3 OnBoard(float across, float y, float off = 0) => R(0.1f + off, y, BoardZ + across);

        /// Where the photo of a level goes: two crooked rows of four.
        static (float across, float y, float lean) ClueSpot(int level) { int i = level - 1; return (1.32f - i % 4 * 0.88f, i < 4 ? 2.32f + (i % 2) * 0.05f : 1.42f - (i % 2) * 0.05f, (i * 37 % 11 - 5) * 0.9f); }

        void BuildClueWall()
        {
            var k = new Kit(); var cork = Surf.Get("carpet", "#A87B4F", 1.6f); var wood = Look.Wood("#6A4A2E", 1); var chalk = Shapes.Mat(Shapes.Hex("#7D5A38"), 0.05f); var brass = Shapes.Mat(Shapes.Hex("#C9A65A"), 0.8f); var lamp = Shapes.Glow(Shapes.Hex("#FFE2B0"));
            k.Box(cork, OnBoard(0, 1.85f, -0.03f), V(0.04f, 1.95f, 3.7f), 0, 0.5f, true, true); foreach (var y in new[] { 0.86f, 2.84f }) k.Box(wood, OnBoard(0, y), V(0.08f, 0.08f, 3.86f), 0, 0.5f, true, true); foreach (var z in new[] { -1.89f, 1.89f }) k.Box(wood, OnBoard(z, 1.85f), V(0.08f, 2.06f, 0.08f), 0, 0.5f, true, true);
            // An empty outline and a number for every photo still to find.
            for (int i = 1; i <= 8; i++) { var (a, y, _) = ClueSpot(i); foreach (var s in new[] { -1, 1 }) { k.Box(chalk, OnBoard(a, y + s * 0.27f, -0.008f), V(0.006f, 0.012f, 0.64f), 0, 0.5f, true, true); k.Box(chalk, OnBoard(a + s * 0.32f, y, -0.008f), V(0.006f, 0.55f, 0.012f), 0, 0.5f, true, true); } }
            foreach (var z in new[] { -0.9f, 0.9f }) { k.Tube(brass, OnBoard(z, 2.9f), OnBoard(z, 3.02f, 0.28f), 0.012f, 8); k.Tube(brass, OnBoard(z - 0.3f, 3.0f, 0.3f), OnBoard(z + 0.3f, 3.0f, 0.3f), 0.035f, 12); k.Box(lamp, OnBoard(z, 2.968f, 0.3f), V(0.03f, 0.012f, 0.54f), 0, 0.5f, false, true); }
            k.Build(root, "Clue board", false); for (int i = 1; i <= 8; i++) { var (a, y, _) = ClueSpot(i); Town.Sign(OnBoard(a, y, 0.0f), 90, i.ToString(), "#8E683F", 0.2f, 0.24f, root); }
            var g = Group("Clue wall", RL(0.15f, 0, BoardZ)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.7f, 0); b.size = V(0.4f, 2.2f, 3.8f); ClueWall = MakeThing(g, "cluewall", "The clue wall", RL(1.7f, 0, BoardZ), 270);
        }

        /// photos: bit n is level n's. pages: the five from the hidden offices.
        public void PinClues(int photos, int pages)
        {
            if (ClueWall == null || pinnedAs == photos * 64 + pages) return; pinnedAs = photos * 64 + pages; foreach (var o in pinned) if (o != null) Destroy(o); pinned.Clear();
            var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.3f); var pin = Shapes.Mat(Shapes.Hex("#E8C24A"), 0.7f); var paper = Shapes.Mat(Shapes.Hex("#EADFC2"), 0.1f); var ink = Shapes.Mat(Shapes.Hex("#4A443C"), 0.1f); var k = new Kit(); Vector3 last = Vector3.zero; bool any = false;
            for (int i = 1; i <= 8; i++)
            {
                if ((photos >> i & 1) == 0) continue; var (a, y, lean) = ClueSpot(i); var p = Print(root, i, 0.66f).transform; p.SetPositionAndRotation(OnBoard(a, y, 0.012f), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, lean)); pinned.Add(p.gameObject);
                var top = OnBoard(a, y + 0.25f, 0.035f); k.Dome(pin, top, 0.018f, 0.02f, 8, 3); k.Dome(pin, top, 0.018f, -0.02f, 8, 3); if (any) k.Tube(red, last, top, 0.004f, 5); last = top; any = true;
            }
            for (int i = 0; i < 5; i++)
            {
                if ((pages >> i & 1) == 0) continue; float a = 1.36f - i * 0.68f; var c = OnBoard(a, 1.0f, 0.008f); k.Box(paper, c, V(0.004f, 0.2f, 0.15f), Quaternion.Euler((i * 23 % 9 - 4) * 1.4f, 0, 0), Vector2.one, true, true); for (int j = 0; j < 5; j++) k.Box(ink, c + V(0.004f, 0.06f - j * 0.028f, 0), V(0.002f, 0.007f, j == 4 ? 0.06f : 0.11f), 0, 0.5f, true, true);
                var top = c + V(0.02f, 0.09f, 0); k.Dome(pin, top, 0.014f, 0.016f, 8, 3); if (any) k.Tube(red, last, top, 0.004f, 5); last = top; any = true;
            }
            if (any) pinned.Add(k.Build(root, "String and pins", false));
        }
    }
}
