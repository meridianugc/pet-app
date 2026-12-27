using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The fair in Maple Park: timber huts in a ring, somebody behind every counter, people going round with something warm in
    /// their hands. In the middle stands the tree, the haunted house or the flag, depending on the time of year.
    public partial class Life
    {
        enum Hut { Cocoa, Ginger, Baubles, Knits, Toys, Nuts, Candles, Cider, Pumpkins, Candy, Grill, Lemonade, Pie, Sparklers }

        static readonly Dictionary<Hut, (string sign, string color, string keeper, string model, int skin, int hair, int top, Act[] acts)> HutBook = new Dictionary<Hut, (string, string, string, string, int, int, int, Act[])>
        {
            [Hut.Cocoa] = ("HOT COCOA", "#6B2E22", "Marge", "OldClassy_Female", 1, 6, 4, new[] { Eat("Hot cocoa · $5", 5, 160, "Two marshmallows. Fine, three."), Eat("Cocoa and a cookie · $8", 8, 260, "That's a cookie with ambitions.") }),
            [Hut.Ginger] = ("GINGERBREAD", "#8A4B22", "Otis", "Worker_Male", 4, 1, 2, new[] { Eat("Gingerbread man · $4", 4, 200, "Head first. It's kinder."), Wrap("Gingerbread house, wrapped · $30", 30) }),
            [Hut.Baubles] = ("GLASS ORNAMENTS", "#7A1F35", "Ilse", "Casual2_Female", 0, 3, 8, new[] { Wrap("Hand-blown ornament, wrapped · $24", 24) }),
            [Hut.Knits] = ("WOOL & MITTENS", "#2E4F6B", "Bjorn", "Casual3_Male", 0, 5, 5, new[] { Wrap("A scarf, wrapped · $38", 38) }),
            [Hut.Toys] = ("TOY MAKER", "#2F6B45", "Mr. Pell", "OldClassy_Male", 2, 6, 3, new[] { Wrap("A wooden train, wrapped · $45", 45) }),
            [Hut.Nuts] = ("ROASTED CHESTNUTS", "#5B3A20", "Sal", "Worker_Male", 3, 0, 6, new[] { Eat("Paper cone of chestnuts · $6", 6, 210, "Careful, those are lava.") }),
            [Hut.Candles] = ("CANDLES", "#5A4632", "Wren", "Casual_Female", 5, 2, 7, new[] { Wrap("Beeswax candles, wrapped · $18", 18) }),
            [Hut.Cider] = ("APPLE CIDER", "#7C3A1C", "Marge", "OldClassy_Female", 1, 6, 4, new[] { Eat("Hot cider · $5", 5, 160, "Cinnamon stick and everything."), Eat("Caramel apple · $6", 6, 200, "My dentist is going to hear about this.") }),
            [Hut.Pumpkins] = ("PUMPKIN PATCH", "#B5571B", "Otis", "Worker_Male", 4, 1, 2, new[] { new Act { Name = "Carve a pumpkin · $10", Cost = 10, Minutes = 12, Main = Need.Fun, Gain = 150, Line = "He's got my smile.", OnDone = l => l.Hud.Say("One more for the pile by the gate", Hud.Gold, 3) } }),
            [Hut.Candy] = ("PENNY CANDY", "#54307A", "Wren", "Casual_Female", 5, 2, 7, new[] { Eat("Bag of candy · $4", 4, 120, "Dinner."), }),
            [Hut.Grill] = ("SMOKE & RIBS", "#7A1F1A", "Big Dell", "Worker_Male", 5, 0, 1, new[] { Eat("Ribs and corn · $12", 12, 420, "Don't talk to me for ten minutes."), Eat("Hot dog · $5", 5, 220, "Mustard. Only mustard.") }),
            [Hut.Lemonade] = ("FRESH LEMONADE", "#C79A1E", "Ivy's mom", "Casual2_Female", 2, 3, 8, new[] { Eat("Lemonade · $4", 4, 110, "That's the stuff.") }),
            [Hut.Pie] = ("PIE CONTEST", "#3B5C8A", "June", "OldClassy_Female", 1, 6, 0, new[] { Eat("Slice of cherry pie · $6", 6, 240, "This one gets my vote. So did the last one.") }),
            [Hut.Sparklers] = ("SPARKLERS", "#1F3B7A", "Cy", "Casual3_Male", 3, 2, 4, new[] { new Act { Name = "Light a sparkler · $3", Cost = 3, Minutes = 3, Main = Need.Fun, Gain = 90, Line = "Write your name! Quick!", OnDone = l => l.StartCoroutine(l.Sparkler()) } }),
        };
        static Act Eat(string name, int cost, float gain, string line) => new Act { Name = name, Cost = cost, Minutes = 6, Main = Need.Hunger, Gain = gain, Also = new[] { (Need.Fun, 60f) }, Prop = "mug", Line = line };
        static Act Wrap(string name, int cost) => new Act { Name = name, Cost = cost, Minutes = 2, Main = Need.Fun, Gain = 40, Line = "Could you wrap it? Thank you.", OnDone = l => { l.Save.presents++; l.Hud.Say("Wrapped, with a bow. Give it to somebody", Hud.Gold, 4); } };

        IEnumerator MakeFair(Season.Day day)
        {
            // Trees that stand in the way step aside until it's over.
            int seen = 0; var all = new List<Transform>(); foreach (Transform t in Town.TopLevel) all.Add(t);
            foreach (var t in all) { if (++seen % 700 == 0) yield return null; if (t == null || !t.gameObject.activeSelf) continue; var d = t.position - FairAt; if (d.x * d.x + d.z * d.z > 14.5f * 14.5f) continue; if (t.name == "Tree" || t.name == "Pine" || t.name == "Bush") { t.gameObject.SetActive(false); fairHid.Add(t.gameObject); } }
            Town.Solids.RemoveAll(r => r.width < 1 && (r.center - new Vector2(FairAt.x, FairAt.z)).sqrMagnitude < 14.5f * 14.5f); yield return null;
            // The middle.
            if (day == Season.Day.Christmas) { var it = BigTree(); while (it.MoveNext()) yield return null; } else if (day == Season.Day.Halloween) { var it = MakeHaunt(); while (it.MoveNext()) yield return null; } else { var it = Cookout(); while (it.MoveNext()) yield return null; }
            if (Season.NewYearsEve) { MakeBall(); yield return null; }
            // The ring of huts, open toward the pond.
            var kinds = day == Season.Day.Christmas ? new[] { Hut.Knits, Hut.Cocoa, Hut.Baubles, Hut.Ginger, Hut.Toys, Hut.Nuts, Hut.Candles } : day == Season.Day.Halloween ? new[] { Hut.Candy, Hut.Pumpkins, Hut.Cider } : new[] { Hut.Lemonade, Hut.Grill, Hut.Pie, Hut.Sparklers };
            for (int i = 0; i < kinds.Length; i++)
            {
                float ang = day == Season.Day.Halloween ? new[] { 10f, 52f, 94f }[i] : day == Season.Day.July4 ? 20 + i * 62 : 8 + i * 39, ring = day == Season.Day.Halloween ? 11.6f : 10.2f; var way = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0, Mathf.Sin(ang * Mathf.Deg2Rad)); var at = FairAt + way * ring; at.y = Town.GroundY(at.x, at.z, 0.4f); var it = MakeHut(kinds[i], at, -way, day); while (it.MoveNext()) yield return null;
            }
            // Fairgoers.
            string[] models = { "Casual_Male", "Casual2_Female", "Casual3_Male", "Casual_Female", "OldClassy_Male", "Casual3_Female", "Suit_Male", "Casual2_Male" }; for (int i = 0; i < 8; i++) { var a = Avatar.Spawn(fair, models[i], (i * 5 + 1) % 6, (i * 3) % 7, (i * 7 + 3) % 10, i % 6, "At the fair"); a.AutoLook = false; var g = new Fairgoer { A = a, At = i % huts.Count, Ang = i * 45, Out = 1.1f + (i * 37 % 10) * 0.05f, Wait = i }; fairgoers.Add(g); Costume.On(a, day == Season.Day.Halloween ? (Costume.Kind)(1 + i * 4 % 7) : day == Season.Day.July4 ? (i % 4 == 0 ? Costume.Kind.UncleSam : Costume.Kind.None) : Season.NewYearsEve ? (i % 2 == 0 ? Costume.Kind.Party : Costume.Kind.None) : i % 3 == 0 ? Costume.Kind.Santa : Costume.Kind.None); a.gameObject.SetActive(false); yield return null; }
        }

        static Material Planks(string hex) => PocketPet.Surf.Get("timber", hex, 1, true) ?? Mt(hex, 0.15f);

        IEnumerator MakeHut(Hut kind, Vector3 at, Vector3 way, Season.Day day)
        {
            var book = HutBook[kind]; var root = new GameObject("Hut " + kind).transform; root.SetParent(fair, false); root.SetPositionAndRotation(at, Quaternion.LookRotation(way)); var wood = Planks("#8A6442"); var dark = Planks("#5C4029"); var paint = Mt(book.color, 0.3f); var rng = new System.Random((int)kind * 17 + 3); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            const float W = 1.45f, D = 1.0f;       // half width, half depth: the counter is on +z
            FolkKit(root, "Hut", k =>
            {
                k.Box(dark, new Vector3(0, 0.05f, 0), new Vector3(W * 2 + 0.1f, 0.1f, D * 2)); for (int i = 0; i < 14; i++) k.Box(wood, new Vector3(-W + 0.104f + i * 0.207f, 1.25f, -D + 0.03f), new Vector3(0.200f, 2.3f, 0.035f), R(-0.4f, 0.4f), 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 9; i++) k.Box(wood, new Vector3(e * W, 1.25f, -D + 0.13f + i * 0.205f), new Vector3(0.035f, 2.3f, 0.198f), 0, 0.5f, true, true); k.Box(dark, new Vector3(e * W, 1.2f, D - 0.05f), new Vector3(0.11f, 2.4f, 0.11f)); k.Box(dark, new Vector3(e * W, 1.2f, -D + 0.05f), new Vector3(0.11f, 2.4f, 0.11f)); }
                for (int i = 0; i < 14; i++) k.Box(paint, new Vector3(-W + 0.104f + i * 0.207f, 0.53f, D - 0.02f), new Vector3(0.196f, 0.88f, 0.03f), 0, 0.5f, true, true); k.Box(dark, new Vector3(0, 1.0f, D - 0.08f), new Vector3(W * 2 + 0.16f, 0.055f, 0.52f), 0, 0.5f, true, true); k.Box(wood, new Vector3(0, 1.62f, -D + 0.19f), new Vector3(W * 2 - 0.1f, 0.035f, 0.30f), 0, 0.5f, true, true); k.Box(wood, new Vector3(0, 1.12f, -D + 0.19f), new Vector3(W * 2 - 0.1f, 0.035f, 0.30f), 0, 0.5f, true, true);
                // A pitched roof with the boards showing, its gable toward you, and a carved edge.
                foreach (int e in new[] { -1, 1 }) { var tilt = Quaternion.Euler(0, 0, -e * 31); var mid = new Vector3(e * 0.86f, 2.86f, 0.1f); k.Box(dark, mid, new Vector3(2.06f, 0.06f, D * 2 + 0.85f), tilt, Vector2.one * 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(wood, mid + tilt * new Vector3(-0.86f + i * 0.345f, 0.045f, 0), new Vector3(0.335f, 0.03f, D * 2 + 0.9f), tilt * Quaternion.Euler(0, 0, e * 2.5f), Vector2.one * 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(paint, new Vector3(e * 0.86f, 2.86f, D + 0.56f) + tilt * new Vector3(-0.90f + i * 0.225f, -0.085f, 0), new Vector3(0.15f, 0.15f, 0.025f), tilt * Quaternion.Euler(0, 0, 45), Vector2.one * 0.5f, true, true); }
                k.Box(dark, new Vector3(0, 3.41f, 0.1f), new Vector3(0.14f, 0.10f, D * 2 + 0.95f), 0, 0.5f, true, true); k.Tri(wood, new Vector3(-W, 2.4f, D), new Vector3(0, 3.3f, D), new Vector3(W, 2.4f, D), Vector2.zero, Vector2.up, Vector2.right); k.Tri(wood, new Vector3(-W, 2.4f, D), new Vector3(W, 2.4f, D), new Vector3(0, 3.3f, D), Vector2.zero, Vector2.right, Vector2.up);
                k.Tri(wood, new Vector3(-W, 2.4f, -D), new Vector3(0, 3.3f, -D), new Vector3(W, 2.4f, -D), Vector2.zero, Vector2.up, Vector2.right); k.Tri(wood, new Vector3(-W, 2.4f, -D), new Vector3(W, 2.4f, -D), new Vector3(0, 3.3f, -D), Vector2.zero, Vector2.right, Vector2.up); k.Box(paint, new Vector3(0, 2.55f, D + 0.06f), new Vector3(2.3f, 0.40f, 0.05f), 0, 0.5f, true, true); k.Box(dark, new Vector3(0, 2.77f, D + 0.07f), new Vector3(2.38f, 0.045f, 0.07f), 0, 0.5f, true, true); k.Box(dark, new Vector3(0, 2.33f, D + 0.07f), new Vector3(2.38f, 0.045f, 0.07f), 0, 0.5f, true, true);
            });
            Print(root, new Vector3(0, 2.55f, D + 0.088f), book.sign, "#F6E9CC", 2.2f, 0.32f); yield return null;
            // A string of bulbs under the roof's edge and a lamp over the counter.
            FolkKit(root, "Lights", k => { for (int i = 0; i <= 18; i++) { float x = Mathf.Lerp(-1.62f, 1.62f, i / 18f); var p = new Vector3(x, 3.44f - Mathf.Abs(x) * 0.601f - 0.20f, D + 0.60f); Bulb(k, Shapes.Glow(Shapes.Hex(day == Season.Day.Halloween ? (i % 2 == 0 ? "#FF8A1F" : "#9A4DFF") : day == Season.Day.July4 ? new[] { "#FF5A5A", "#FFFFFF", "#6E97FF" }[i % 3] : "#FFD48A")), p, 0.026f); } k.Tube(Mt("#1E1F22", 0.4f), new Vector3(0, 2.62f, 0.25f), new Vector3(0, 2.28f, 0.25f), 0.008f, 5); k.Cyl(Mt("#2A2C30", 0.5f), new Vector3(0, 2.16f, 0.25f), 0.13f, 0.12f, 16, true, 0.5f, 0.04f); Orb(k, Shapes.Glow(Shapes.Hex("#FFD9A0")), new Vector3(0, 2.15f, 0.25f), 0.055f, 10); });
            FolkKit(root, "Goods", k => HutGoods(kind, k, R)); yield return null;
            var who = Avatar.Spawn(root, book.model, book.skin, book.hair, book.top, 2, book.keeper); who.AutoLook = true; who.transform.localPosition = new Vector3(0.1f, 0.1f, 0.12f); who.transform.localRotation = Quaternion.identity; Costume.On(who, day == Season.Day.Christmas ? ((int)kind % 2 == 0 ? Costume.Kind.Santa : Costume.Kind.Elf) : day == Season.Day.Halloween ? (kind == Hut.Candy ? Costume.Kind.Witch : Costume.Kind.Horns) : Costume.Kind.UncleSam);
            var front = at + way * 1.95f; front.y = Town.GroundY(front.x, front.z, 0.4f); huts.Add((front, at)); foreach (float s in new[] { -0.75f, 0, 0.75f }) foreach (float u in new[] { -0.5f, 0.45f }) { var c = at + Quaternion.LookRotation(way) * new Vector3(s * 1.6f, 0, u); FairSolid(c, 1.05f, 1.05f); }
            var tap = root.gameObject.AddComponent<Thing>(); tap.Id = "fair-" + kind; tap.Title = book.sign.Substring(0, 1) + book.sign.Substring(1).ToLowerInvariant(); tap.Stand = front; tap.Face = Quaternion.LookRotation(-way).eulerAngles.y; tap.Seat = front; var box = root.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.5f); box.size = new Vector3(2.9f, 2.4f, 1.4f); foreach (var a in book.acts) tap.Add(a); Reach.Sort(root);
        }

        /// What's for sale: on the counter, on the two shelves behind, and hanging from the beam.
        static void HutGoods(Hut kind, Kit k, System.Func<float, float, float> R)
        {
            const float C = 1.03f, S1 = 1.14f, S2 = 1.64f, Fr = 0.92f, Bk = -0.80f; var steel = Mt("#C9CDD1", 0.8f); var cream = Mt("#F4EEDF", 0.3f); var kraft = Mt("#B98D5E", 0.12f); var red = Mt("#B3202A", 0.5f); var green = Mt("#2F6B45", 0.4f); var gold = Mt("#D9B03A", 0.85f); var copper = Mt("#B5683A", 0.8f);
            void Cup(Vector3 p, string hex, bool foam) { k.Cyl(Mt(hex, 0.5f), p, 0.034f, 0.095f, 12, true, 0.5f, 0.042f); if (foam) Orb(k, cream, p + Vector3.up * 0.097f, 0.034f, 9, 0.6f); }
            void Jar(Vector3 p, string fill, float r = 0.065f, float h = 0.17f) { k.Cyl(Mt(fill, 0.75f), p, r, h, 14); k.Cyl(Mt("#DDE6E8", 0.9f), p + Vector3.up * h, r * 0.9f, 0.012f, 14); k.Cyl(kraft, p + Vector3.up * (h + 0.012f), r * 0.98f, 0.026f, 14); }
            void Gift(Vector3 p, float w, float h, float d, string hex, float yaw) { var q = Quaternion.Euler(0, yaw, 0); k.Box(Mt(hex, 0.55f), p + Vector3.up * h / 2, new Vector3(w, h, d), yaw, 0.5f, true, true); k.Box(gold, p + Vector3.up * (h / 2 + 0.001f), new Vector3(w * 0.13f, h + 0.004f, d + 0.004f), yaw, 0.5f, true, true); k.Box(gold, p + Vector3.up * (h / 2 + 0.001f), new Vector3(w + 0.004f, h + 0.004f, d * 0.13f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Orb(k, gold, p + q * new Vector3(e * w * 0.13f, h + 0.012f, 0), w * 0.13f, 7, 0.6f); }
            void Flame(Vector3 p, float s = 1) { k.Tube(Shapes.Glow(Shapes.Hex("#FFB23E")), p, p + Vector3.up * 0.020f * s, 0.003f * s, 6, false, 0.0075f * s); k.Tube(Shapes.Glow(Shapes.Hex("#FFE08A")), p + Vector3.up * 0.020f * s, p + Vector3.up * 0.052f * s, 0.0075f * s, 6, false, 0.0008f); }
            void Shelf(System.Action<Vector3, int> put, int n) { for (int s = 0; s < 2; s++) for (int i = 0; i < n; i++) put(new Vector3(Mathf.Lerp(-1.25f, 1.25f, (i + 0.5f) / n), s == 0 ? S1 : S2, Bk + R(-0.02f, 0.02f)), s * n + i); }
            switch (kind)
            {
                case Hut.Cocoa: case Hut.Cider:
                {
                    bool cocoa = kind == Hut.Cocoa; foreach (float x in new[] { -1.0f, -0.62f }) { k.Cyl(copper, new Vector3(x, C + 0.05f, Fr - 0.12f), 0.14f, 0.34f, 22, true, 0.5f, 0.15f); k.Dome(copper, new Vector3(x, C + 0.39f, Fr - 0.12f), 0.15f, 0.08f, 20, 5); Orb(k, Mt("#1E1F22", 0.4f), new Vector3(x, C + 0.485f, Fr - 0.12f), 0.02f); k.Tube(steel, new Vector3(x, C + 0.13f, Fr + 0.02f), new Vector3(x, C + 0.13f, Fr + 0.10f), 0.013f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(steel, new Vector3(x + e * 0.1f, C, Fr - 0.12f), new Vector3(x + e * 0.1f, C + 0.06f, Fr - 0.12f), 0.012f, 6); }
                    for (int i = 0; i < 12; i++) Cup(new Vector3(0.55f + i % 4 * 0.12f, C, Fr - 0.20f + i / 4 * 0.12f), cocoa ? "#B3202A" : "#C9A26B", cocoa); Jar(new Vector3(-0.25f, C, Fr - 0.02f), cocoa ? "#F7F1E6" : "#8A4B22"); Jar(new Vector3(-0.07f, C, Fr - 0.02f), cocoa ? "#5B3220" : "#B5571B");
                    if (cocoa) for (int i = 0; i < 9; i++) k.Cyl(Mt("#B07A45", 0.15f), new Vector3(0.12f + i % 3 * 0.09f, C + 0.012f + i / 3 * 0.014f, Fr - 0.02f + (i % 2) * 0.02f), 0.040f, 0.013f, 12); else for (int i = 0; i < 6; i++) { var p = new Vector3(0.10f + i % 3 * 0.11f, C + 0.045f, Fr - 0.05f + i / 3 * 0.10f); Orb(k, Mt("#A8541B", 0.85f), p, 0.045f); k.Tube(cream, p + Vector3.up * 0.04f, p + Vector3.up * 0.13f, 0.005f, 5); }
                    Shelf((p, i) => { if (i % 3 == 0) Jar(p, cocoa ? "#4A2A1C" : "#C0762E"); else if (i % 3 == 1) Cup(p, i % 2 == 0 ? "#2F6B45" : "#B3202A", false); else { k.Box(kraft, p + Vector3.up * 0.10f, new Vector3(0.13f, 0.2f, 0.09f), R(-8, 8)); k.Box(cream, p + new Vector3(0, 0.11f, 0.048f), new Vector3(0.08f, 0.07f, 0.004f), 0); } }, 11); break;
                }
                case Hut.Ginger:
                {
                    var bread = Mt("#A8662F", 0.12f); foreach (float x in new[] { -0.95f, -0.40f }) { var p = new Vector3(x, C, Fr - 0.12f); k.Box(cream, p + Vector3.up * 0.006f, new Vector3(0.44f, 0.012f, 0.36f)); k.Box(bread, p + Vector3.up * 0.10f, new Vector3(0.26f, 0.18f, 0.20f)); foreach (int e in new[] { -1, 1 }) { k.Box(bread, p + new Vector3(e * 0.085f, 0.245f, 0), new Vector3(0.21f, 0.016f, 0.25f), Quaternion.Euler(0, 0, -e * 42), Vector2.one * 0.5f, true, true); for (int i = 0; i < 6; i++) Orb(k, Mt(new[] { "#C3281E", "#3E9E5C", "#F2C230" }[i % 3], 0.6f), p + new Vector3(e * (0.04f + i % 3 * 0.05f), 0.305f - i % 3 * 0.045f, -0.08f + i / 3 * 0.16f), 0.014f, 7); } k.Box(cream, p + new Vector3(0, 0.06f, 0.102f), new Vector3(0.06f, 0.11f, 0.006f)); foreach (int e in new[] { -1, 1 }) k.Box(cream, p + new Vector3(e * 0.08f, 0.115f, 0.102f), new Vector3(0.045f, 0.045f, 0.006f)); }
                    for (int i = 0; i < 10; i++) Man(new Vector3(0.12f + i % 5 * 0.24f, C + 0.012f, Fr - 0.16f + i / 5 * 0.22f), true); Shelf((p, i) => { if (i % 4 == 0) Jar(p, "#C3281E"); else Man(p + Vector3.up * 0.10f, false); }, 10);
                    void Man(Vector3 p, bool flat) { var q = flat ? Quaternion.identity : Quaternion.Euler(-78, 0, 0); void B(float x, float z, float w, float d, float yaw) => k.Box(bread, p + q * new Vector3(x, 0, z), new Vector3(w, 0.014f, d), q * Quaternion.Euler(0, yaw, 0), Vector2.one * 0.5f, true, true); B(0, 0, 0.055f, 0.075f, 0); k.Tube(bread, p + q * new Vector3(0, -0.007f, 0.058f), p + q * new Vector3(0, 0.007f, 0.058f), 0.030f, 14); B(-0.040f, 0.018f, 0.055f, 0.024f, 22); B(0.040f, 0.018f, 0.055f, 0.024f, -22); B(-0.020f, -0.055f, 0.026f, 0.055f, 12); B(0.020f, -0.055f, 0.026f, 0.055f, -12); foreach (var (x, z) in new[] { (-0.010f, 0.064f), (0.010f, 0.064f), (0f, 0.02f), (0f, -0.008f) }) Orb(k, cream, p + q * new Vector3(x, 0.009f, z), 0.0045f, 6); } break;
                }
                case Hut.Baubles:
                {
                    string[] c = { "#B3202A", "#D9B03A", "#2F6B45", "#3E6FB0", "#C9CDD1", "#8A3A78" }; void Hang(Vector3 top, float len, float r, int i) { k.Tube(Mt("#CBB681", 0.4f), top, top - Vector3.up * len, 0.0025f, 4, false); var p = top - Vector3.up * (len + r); Orb(k, Mt(c[i % 6], 0.92f), p, r, 14, i % 3 == 1 ? 1.35f : 1); k.Cyl(gold, p + Vector3.up * (r * (i % 3 == 1 ? 1.32f : 0.97f)), r * 0.22f, r * 0.26f, 8); if (i % 2 == 0) for (int j = 0; j < 12; j++) { float a = j * Mathf.PI / 6; Orb(k, cream, p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), r * 0.07f, 5); } }
                    k.Tube(kraft, new Vector3(-1.35f, 2.22f, 0.72f), new Vector3(1.35f, 2.22f, 0.72f), 0.018f, 8); for (int i = 0; i < 17; i++) if (i < 7 || i > 9) Hang(new Vector3(-1.28f + i * 0.16f, 2.21f, 0.72f), 0.10f + (i * 5 % 4) * 0.07f, 0.048f + (i % 3) * 0.008f, i); foreach (float x in new[] { -0.95f, -0.32f, 0.32f, 0.95f }) { k.Box(kraft, new Vector3(x, C + 0.025f, Fr - 0.10f), new Vector3(0.52f, 0.05f, 0.34f)); for (int i = 0; i < 12; i++) Orb(k, Mt(c[(i + (int)(x * 10) + 20) % 6], 0.92f), new Vector3(x - 0.19f + i % 4 * 0.127f, C + 0.085f, Fr - 0.21f + i / 4 * 0.11f), 0.045f, 12); } Shelf((p, i) => Gift(p, 0.13f, 0.12f, 0.13f, c[i % 6], R(-12, 12)), 10); break;
                }
                case Hut.Knits:
                {
                    string[] c = { "#8E2A2A", "#E9E1CF", "#2E4F6B", "#4E6B45", "#C98F3C", "#6B4A6E" }; for (int s = 0; s < 6; s++) for (int i = 0; i < 4; i++) { var m = Mt(c[(s + i) % 6], 0.06f); k.Box(m, new Vector3(-1.12f + s * 0.45f, C + 0.028f + i * 0.055f, Fr - 0.10f), new Vector3(0.34f, 0.048f, 0.28f), R(-3, 3), 0.5f, true, true); k.Tube(m, new Vector3(-1.29f + s * 0.45f, C + 0.028f + i * 0.055f, Fr + 0.04f), new Vector3(-0.95f + s * 0.45f, C + 0.028f + i * 0.055f, Fr + 0.04f), 0.024f, 8); }
                    k.Tube(kraft, new Vector3(-1.35f, 2.22f, 0.72f), new Vector3(1.35f, 2.22f, 0.72f), 0.018f, 8); foreach (int i in new[] { 0, 1, 2, 6, 7, 8 }) { float x = -1.2f + i * 0.30f; for (int b = 0; b < 12; b++) k.Box(Mt(c[(i + (b / 2) % 2 * 3) % 6], 0.06f), new Vector3(x, 2.19f - b * 0.055f, 0.745f + Mathf.Sin(b * 0.6f + i) * 0.006f), new Vector3(0.17f, 0.056f, 0.012f), 0, 0.5f, true, true); for (int f = 0; f < 7; f++) k.Tube(Mt(c[i % 6], 0.06f), new Vector3(x - 0.075f + f * 0.025f, 1.56f, 0.745f), new Vector3(x - 0.075f + f * 0.025f, 1.49f, 0.745f), 0.004f, 4); }
                    Shelf((p, i) => { if (i % 2 == 0) { k.Dome(Mt(c[i % 6], 0.06f), p, 0.10f, 0.14f, 16, 6); k.Ring(Mt("#E9E1CF", 0.06f), p, 0.106f, 0.045f, 16); Orb(k, Mt("#E9E1CF", 0.05f), p + Vector3.up * 0.16f, 0.034f); } else foreach (int e in new[] { -1, 1 }) { k.Box(Mt(c[i % 6], 0.06f), p + new Vector3(e * 0.055f, 0.022f, 0), new Vector3(0.08f, 0.035f, 0.13f), e * 8, 0.5f, true, true); } }, 9); break;
                }
                case Hut.Toys:
                {
                    // A little train that goes round the counter, blocks, a drum, and soldiers standing in a row.
                    for (int i = 0; i < 5; i++) { var p = new Vector3(-1.15f + i * 0.23f, C + 0.035f, Fr + 0.0f); var m = i == 0 ? green : i % 2 == 0 ? red : Mt("#D9A62E", 0.4f); k.Box(m, p + Vector3.up * 0.045f, new Vector3(0.18f, 0.07f, 0.09f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (float w in new[] { -0.055f, 0.055f }) k.Tube(Mt("#2A2320", 0.3f), p + new Vector3(w, 0, e * 0.046f), p + new Vector3(w, 0, e * 0.056f), 0.026f, 12); if (i == 0) { k.Tube(green, p + new Vector3(-0.09f, 0.10f, 0), p + new Vector3(0.02f, 0.10f, 0), 0.038f, 12); k.Cyl(gold, p + new Vector3(-0.055f, 0.13f, 0), 0.012f, 0.05f, 9, true, 0.5f, 0.02f); k.Box(red, p + new Vector3(0.055f, 0.13f, 0), new Vector3(0.06f, 0.10f, 0.09f)); } else for (int b = 0; b < 3; b++) k.Box(Mt(new[] { "#3E6FB0", "#E9E1CF", "#B3202A" }[b], 0.3f), p + new Vector3(-0.05f + b * 0.05f, 0.10f, 0), new Vector3(0.042f, 0.042f, 0.05f), R(-20, 20)); }
                    for (int i = 0; i < 9; i++) k.Box(Mt(new[] { "#C3281E", "#F2C230", "#3E6FB0", "#3E9E5C" }[i % 4], 0.35f), new Vector3(0.22f + (i < 5 ? i * 0.095f : i < 8 ? 0.045f + (i - 5) * 0.095f : 0.14f), C + 0.042f + (i < 5 ? 0 : i < 8 ? 0.084f : 0.168f), Fr - 0.05f), Vector3.one * 0.082f, R(-10, 10)); { var p = new Vector3(1.05f, C, Fr - 0.08f); k.Cyl(red, p, 0.14f, 0.17f, 22); k.Ring(gold, p, 0.145f, 0.02f, 22); k.Ring(gold, p + Vector3.up * 0.15f, 0.145f, 0.022f, 22); k.Disc(cream, p + Vector3.up * 0.174f, 0.135f, 22); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5, b = a + Mathf.PI / 10; k.Tube(cream, p + new Vector3(Mathf.Cos(a) * 0.143f, 0.02f, Mathf.Sin(a) * 0.143f), p + new Vector3(Mathf.Cos(b) * 0.143f, 0.155f, Mathf.Sin(b) * 0.143f), 0.003f, 4, false); } }
                    Shelf((p, i) => { if (i % 4 == 3) { var f = Mt("#9A6A3E", 0.05f); Orb(k, f, p + Vector3.up * 0.075f, 0.075f); Orb(k, f, p + Vector3.up * 0.18f, 0.055f); foreach (int e in new[] { -1, 1 }) { Orb(k, f, p + new Vector3(e * 0.042f, 0.225f, 0), 0.020f, 8); Orb(k, f, p + new Vector3(e * 0.075f, 0.10f, 0.03f), 0.027f, 8); Orb(k, f, p + new Vector3(e * 0.045f, 0.028f, 0.065f), 0.030f, 8); Orb(k, Mt("#17181B", 0.8f), p + new Vector3(e * 0.018f, 0.190f, 0.050f), 0.006f, 6); } Orb(k, Mt("#C9A26B", 0.05f), p + new Vector3(0, 0.168f, 0.048f), 0.022f, 8); return; } k.Cyl(Mt("#22252B", 0.4f), p, 0.030f, 0.09f, 10); k.Cyl(i % 2 == 0 ? red : Mt("#2E4F9B", 0.5f), p + Vector3.up * 0.09f, 0.036f, 0.09f, 10); Orb(k, Mt("#E8C39E", 0.3f), p + Vector3.up * 0.205f, 0.028f, 9); k.Cyl(Mt("#17181B", 0.35f), p + Vector3.up * 0.222f, 0.030f, 0.065f, 10); k.Box(cream, p + new Vector3(0, 0.186f, 0.026f), new Vector3(0.026f, 0.024f, 0.01f)); k.Box(gold, p + new Vector3(0, 0.10f, 0.034f), new Vector3(0.05f, 0.012f, 0.008f)); }, 12); break;
                }
                case Hut.Nuts:
                    k.Cyl(Mt("#26282C", 0.4f), new Vector3(-0.7f, C, Fr - 0.12f), 0.24f, 0.10f, 22); k.Disc(Shapes.Glow(Shapes.Hex("#FF6A1E")), new Vector3(-0.7f, C + 0.102f, Fr - 0.12f), 0.20f, 20); k.Cyl(Mt("#17181B", 0.5f), new Vector3(-0.7f, C + 0.12f, Fr - 0.12f), 0.24f, 0.03f, 22, true, 0.5f, 0.27f); for (int i = 0; i < 46; i++) { float a = i * 2.399f, r = 0.22f * Mathf.Sqrt(i / 46f); Orb(k, Mt(i % 5 == 0 ? "#C99A5E" : "#5A2E1A", 0.6f), new Vector3(-0.7f + Mathf.Cos(a) * r, C + 0.165f + R(0, 0.012f), Fr - 0.12f + Mathf.Sin(a) * r), 0.021f, 7, 0.8f); }
                    for (int i = 0; i < 12; i++) { var p = new Vector3(0.15f + i % 6 * 0.16f, C, Fr - 0.20f + i / 6 * 0.17f); k.Cyl(kraft, p, 0.012f, 0.14f, 12, false, 0.5f, 0.046f); for (int j = 0; j < 5; j++) { float a = j * 1.257f; Orb(k, Mt("#6B3720", 0.6f), p + new Vector3(Mathf.Cos(a) * 0.024f, 0.142f, Mathf.Sin(a) * 0.024f), 0.018f, 7, 0.8f); } } Shelf((p, i) => { k.Cyl(Mt("#C7AE86", 0.05f), p, 0.085f, 0.17f, 14, true, 0.5f, 0.075f); for (int j = 0; j < 7; j++) Orb(k, Mt("#5A2E1A", 0.6f), p + new Vector3(R(-0.05f, 0.05f), 0.175f, R(-0.05f, 0.05f)), 0.02f, 6, 0.8f); }, 9); break;
                case Hut.Candles:
                {
                    string[] c = { "#E9C46A", "#F4EEDF", "#B3202A", "#D98C3A", "#6E8B5E" }; for (int i = 0; i < 26; i++) { var p = new Vector3(-1.25f + i % 13 * 0.205f + R(-0.03f, 0.03f), C, Fr - 0.21f + i / 13 * 0.17f); float h = R(0.08f, 0.26f), r = R(0.022f, 0.042f); k.Cyl(Mt(c[i % 5], 0.45f), p, r, h, 12); k.Tube(Mt("#2A2320", 0.1f), p + Vector3.up * h, p + Vector3.up * (h + 0.016f), 0.002f, 4); if (i % 3 != 1) Flame(p + Vector3.up * (h + 0.010f)); }
                    Shelf((p, i) => { if (i % 3 == 0) { k.Box(Mt("#1E1F22", 0.5f), p + Vector3.up * 0.008f, new Vector3(0.11f, 0.016f, 0.11f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(Mt("#1E1F22", 0.5f), p + new Vector3(a * 0.048f, 0.016f, b * 0.048f), p + new Vector3(a * 0.048f, 0.17f, b * 0.048f), 0.005f, 5); k.Cyl(Mt("#1E1F22", 0.5f), p + Vector3.up * 0.17f, 0.072f, 0.05f, 4, true, 0.5f, 0.012f); k.Cyl(cream, p + Vector3.up * 0.016f, 0.022f, 0.06f, 10); Flame(p + Vector3.up * 0.082f); } else for (int j = 0; j < 3; j++) k.Cyl(Mt(c[(i + j) % 5], 0.45f), p + new Vector3(-0.045f + j * 0.045f, 0, j % 2 * 0.03f), 0.017f, 0.20f + R(-0.03f, 0.03f), 9); }, 9); break;
                }
                case Hut.Pumpkins:
                    for (int i = 0; i < 6; i++) Pumpkin(k, new Vector3(-1.1f + i * 0.44f, C, Fr - 0.09f), R(0.12f, 0.16f), R(-25, 25), i % 2 == 0, R(0.8f, 1.1f)); for (int i = 0; i < 9; i++) Pumpkin(k, new Vector3(-1.9f - i % 3 * 0.42f, 0, 0.6f + i / 3 * 0.45f), R(0.15f, 0.25f), R(0, 360), false, R(0.75f, 1.05f)); Shelf((p, i) => Pumpkin(k, p, R(0.075f, 0.11f), R(-30, 30), i % 4 == 0, R(0.7f, 1.2f)), 9); break;
                case Hut.Candy:
                {
                    string[] c = { "#E8476A", "#F2C230", "#7BC74D", "#9A4DFF", "#FF8A1F", "#F4EEDF" }; for (int i = 0; i < 11; i++) { var p = new Vector3(-1.2f + i * 0.24f, C, Fr - 0.05f); k.Cyl(Mt("#DDE6E8", 0.9f), p, 0.088f, 0.012f, 16); for (int j = 0; j < 22; j++) { float a = j * 2.4f, r = 0.07f * Mathf.Sqrt(j % 11 / 11f); Orb(k, Mt(c[(i + j % 2) % 6], 0.7f), p + new Vector3(Mathf.Cos(a) * r, 0.03f + j / 11 * 0.03f, Mathf.Sin(a) * r), 0.018f, 6); } k.Ring(Mt("#DDE6E8", 0.9f), p, 0.09f, 0.055f, 18); }
                    for (int i = 0; i < 9; i++) { var p = new Vector3(-0.9f + i * 0.22f, C, Fr - 0.24f); k.Tube(cream, p, p + Vector3.up * 0.22f, 0.004f, 5); for (int j = 0; j < 4; j++) k.Tube(Mt(c[(i + j) % 6], 0.75f), p + new Vector3(0, 0.27f, -0.007f - j * 0.0005f), p + new Vector3(0, 0.27f, 0.007f + j * 0.0005f), 0.055f - j * 0.013f, 18); } Shelf((p, i) => Jar(p, c[i % 6], 0.075f, 0.20f), 11); break;
                }
                case Hut.Grill:
                    k.Box(Mt("#26282C", 0.4f), new Vector3(-0.45f, C + 0.06f, Fr - 0.12f), new Vector3(1.5f, 0.12f, 0.40f)); k.Box(Shapes.Glow(Shapes.Hex("#FF5A1E")), new Vector3(-0.45f, C + 0.121f, Fr - 0.12f), new Vector3(1.42f, 0.004f, 0.33f)); for (int i = 0; i < 29; i++) k.Tube(steel, new Vector3(-1.14f + i * 0.049f, C + 0.14f, Fr - 0.30f), new Vector3(-1.14f + i * 0.049f, C + 0.14f, Fr + 0.06f), 0.005f, 5); for (int r = 0; r < 3; r++) for (int i = 0; i < 8; i++) k.Box(Mt(i % 2 == 0 ? "#6B2A18" : "#7E3520", 0.6f), new Vector3(-1.05f + r * 0.36f + i * 0.036f, C + 0.166f, Fr - 0.16f), new Vector3(0.034f, 0.036f, 0.24f), R(-2, 2), 0.5f, true, true); for (int i = 0; i < 5; i++) k.Tube(Mt("#A8452F", 0.5f), new Vector3(0.05f + i * 0.045f, C + 0.162f, Fr - 0.22f), new Vector3(0.05f + i * 0.045f, C + 0.162f, Fr - 0.05f), 0.015f, 8);
                    for (int i = 0; i < 7; i++) { var p = new Vector3(0.45f + i % 4 * 0.09f, C + 0.026f + i / 4 * 0.05f, Fr - 0.1f); k.Tube(Mt("#E9C046", 0.35f), p - Vector3.forward * 0.09f, p + Vector3.forward * 0.09f, 0.024f, 10, true, 0.017f); k.Tube(Mt("#8DA85A", 0.2f), p + Vector3.forward * 0.09f, p + Vector3.forward * 0.13f, 0.02f, 7, true, 0.006f); } foreach (var (x, h) in new[] { (0.98f, "#C3281E"), (1.08f, "#E5B93C"), (1.18f, "#5A2E1A") }) { k.Cyl(Mt(h, 0.6f), new Vector3(x, C, Fr - 0.05f), 0.032f, 0.15f, 12); k.Cyl(Mt(h, 0.6f), new Vector3(x, C + 0.15f, Fr - 0.05f), 0.02f, 0.05f, 10, true, 0.5f, 0.006f); } Shelf((p, i) => { if (i % 2 == 0) for (int j = 0; j < 6; j++) k.Cyl(cream, p + Vector3.up * j * 0.011f, 0.085f, 0.008f, 18, true, 0.5f, 0.10f); else Jar(p, "#6B1F14", 0.05f, 0.16f); }, 9); break;
                case Hut.Lemonade:
                    for (int i = 0; i < 3; i++) { var p = new Vector3(-1.05f + i * 0.42f, C, Fr - 0.12f); k.Cyl(kraft, p, 0.12f, 0.05f, 18); k.Cyl(Mt("#F2D95A", 0.9f), p + Vector3.up * 0.05f, 0.12f, 0.30f, 20); k.Cyl(steel, p + Vector3.up * 0.35f, 0.125f, 0.02f, 20); k.Tube(steel, p + new Vector3(0, 0.09f, 0.11f), p + new Vector3(0, 0.09f, 0.17f), 0.012f, 8); for (int j = 0; j < 5; j++) k.Tube(Mt("#E9C020", 0.5f), p + new Vector3(Mathf.Cos(j * 1.3f) * 0.117f, 0.12f + j * 0.045f, Mathf.Sin(j * 1.3f) * 0.117f), p + new Vector3(Mathf.Cos(j * 1.3f) * 0.124f, 0.12f + j * 0.045f, Mathf.Sin(j * 1.3f) * 0.124f), 0.034f, 12); } for (int i = 0; i < 12; i++) Cup(new Vector3(0.25f + i % 6 * 0.11f, C, Fr - 0.18f + i / 6 * 0.12f), "#F2E07A", false); Shelf((p, i) => { for (int j = 0; j < 5; j++) Orb(k, Mt("#F0CF2E", 0.5f), p + new Vector3(-0.07f + j % 3 * 0.07f, 0.035f + j / 3 * 0.055f, j / 3 * 0.02f), 0.036f, 9, 0.85f); }, 9); break;
                case Hut.Pie:
                    for (int i = 0; i < 8; i++) Pie(new Vector3(-1.12f + i * 0.32f, C + 0.012f, Fr - 0.08f), i); Shelf((p, i) => Pie(p, i + 3), 8);
                    void Pie(Vector3 p, int i) { k.Cyl(steel, p, 0.095f, 0.032f, 20, true, 0.5f, 0.125f); k.Disc(Mt(new[] { "#8E1F2A", "#B5571B", "#3B2A52", "#C98F3C" }[i % 4], 0.7f), p + Vector3.up * 0.034f, 0.112f, 20); for (int j = 0; j < 24; j++) { float a = j * Mathf.PI / 12; Orb(k, Mt("#D9A45E", 0.2f), p + new Vector3(Mathf.Cos(a) * 0.117f, 0.037f, Mathf.Sin(a) * 0.117f), 0.016f, 6, 0.7f); } for (int j = -2; j <= 2; j++) { float len = Mathf.Sqrt(0.0125f - j * j * 0.0020f); k.Box(Mt("#D9A45E", 0.2f), p + new Vector3(j * 0.044f, 0.039f, 0), new Vector3(0.018f, 0.006f, len * 1.9f)); k.Box(Mt("#D9A45E", 0.2f), p + new Vector3(0, 0.042f, j * 0.044f), new Vector3(len * 1.9f, 0.006f, 0.018f)); } if (i % 3 == 0) { k.Tri(Mt("#2E5BB0", 0.6f), p + new Vector3(-0.02f, 0.03f, 0.128f), p + new Vector3(0, 0.0f, 0.140f), p + new Vector3(0.02f, 0.03f, 0.128f), Vector2.zero, Vector2.zero, Vector2.zero); } } break;
                case Hut.Sparklers:
                    for (int i = 0; i < 6; i++) { var p = new Vector3(-1.05f + i * 0.42f, C, Fr - 0.1f); k.Cyl(Mt(new[] { "#B32232", "#F4F2EC", "#22336B" }[i % 3], 0.4f), p, 0.07f, 0.16f, 14); for (int j = 0; j < 11; j++) { float a = j * 2.4f; var q = p + new Vector3(Mathf.Cos(a) * 0.045f, 0.12f, Mathf.Sin(a) * 0.045f); var e = q + new Vector3(Mathf.Cos(a) * 0.06f, 0.24f, Mathf.Sin(a) * 0.06f); k.Tube(steel, q, e, 0.0015f, 4); k.Tube(Mt("#4A4C50", 0.2f), Vector3.Lerp(q, e, 0.4f), e, 0.004f, 5); } } Shelf((p, i) => LittleFlag(k, p, p + new Vector3(0.01f, 0.30f, 0), 0.17f, R(-15, 15)), 12); break;
            }
        }

        // ---------- What stands in the middle ----------

        IEnumerator BigTree()
        {
            var c = FairAt; c.y = Town.GroundY(c.x, c.z, 0.4f); const float H = 11.6f, Rad = 3.0f; var root = new GameObject("The big tree").transform; root.SetParent(fair, false); root.position = c; var rng = new System.Random(24); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            FolkKit(root, "Trunk", k => k.Tube(Mt("#4E3724", 0.12f), Vector3.zero, Vector3.up * H * 0.9f, 0.24f, 14, true, 0.04f)); yield return null;
            // Bough by bough: every branch has its own droop and its own twigs.
            const int Layers = 26; string[] green = { "#20402B", "#294D34", "#1A3524", "#315A3C" };
            for (int l = 0; l < Layers; l++)
            {
                float t = l / (float)(Layers - 1), y = 0.75f + (H - 1.15f) * t, reach = Mathf.Lerp(Rad, 0.16f, Mathf.Pow(t, 0.92f)); int n = Mathf.RoundToInt(Mathf.Lerp(23, 7, t)); float turn = l * 0.71f; if (l % 3 == 0) boughs = new Kit { Chart = true };
                for (int i = 0; i < n; i++)
                {
                    float a = turn + (i + R(-0.25f, 0.25f)) * Mathf.PI * 2 / n, len = reach * R(0.86f, 1.10f), droop = Mathf.Lerp(0.42f, -0.12f, t) * len * 0.62f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-o.z, 0, o.x); Vector3 On(float s) => Vector3.up * (y - droop * s * s + 0.10f * len * Mathf.Max(0, s - 0.75f)) + o * len * s; var m = Mt(green[(i + l) % 4], 0.12f); var m2 = Mt(green[(i + l + 1) % 4], 0.12f);
                    for (int s = 0; s < 6; s++) { float s0 = 0.16f + s * 0.14f; var p = On(s0); var q = On(s0 + 0.17f); float w = Mathf.Lerp(0.34f, 0.10f, s / 5f) * Mathf.Max(0.30f, len / Rad) * 1.25f; foreach (int e in new[] { -1, 1 }) { var tip = Vector3.Lerp(p, q, 0.95f) + side * e * w + Vector3.down * w * 0.24f; void Two(Material mm, Vector3 x0, Vector3 x1, Vector3 x2) { boughs.Tri(mm, x0, x1, x2, Vector2.zero, Vector2.zero, Vector2.zero); boughs.Tri(mm, x0, x2, x1, Vector2.zero, Vector2.zero, Vector2.zero); } Two(e > 0 ? m : m2, p, tip, q); Two(m, p + Vector3.up * 0.015f, Vector3.Lerp(p, tip, 0.8f) + Vector3.up * 0.07f, q); } }
                }
                if (l % 3 == 2 || l == Layers - 1) { boughs.Build(root, "Boughs", true, true); boughs = null; yield return null; }
            }
            // Four hundred lights wound round it, glass balls, a star.
            var lit = new Kit { Chart = true }; string[] tones = { "#FFD48A", "#FFD48A", "#FFD48A", "#FF6A5A", "#FFD48A", "#7FC4FF", "#FFD48A", "#8CE08A" }; for (int i = 0; i < 400; i++) { float t = i / 400f, a = i * 0.245f, r = Mathf.Lerp(Rad * 0.98f, 0.18f, Mathf.Pow(t, 0.92f)), y = 0.62f + (H - 1.2f) * t - Mathf.Lerp(0.42f, 0, t); Orb(lit, Shapes.Glow(Shapes.Hex(tones[i % 8])), new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 0.036f, 6); } lit.Build(root, "Lights", false, true); yield return null;
            FolkKit(root, "Ornaments", k => { string[] g = { "#B3202A", "#D9B03A", "#C9CDD1", "#2E5BB0" }; for (int i = 0; i < 110; i++) { float t = Mathf.Pow(i / 110f, 1.25f), a = i * 2.399f, r = Mathf.Lerp(Rad * 0.95f, 0.22f, Mathf.Pow(t, 0.92f)), y = 0.45f + (H - 1.3f) * t - Mathf.Lerp(0.42f, 0, t); Orb(k, Mt(g[i % 4], 0.92f), new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Mathf.Lerp(0.12f, 0.06f, t), 12); } }); yield return null;
            FolkKit(root, "Star", k => { var gold = Shapes.Glow(Shapes.Hex("#FFE08A")); foreach (float yaw in new[] { 45f, 135f }) Cut(k, gold, Vector3.up * (H + 0.30f), StarLine(0.52f, 0.40f), 0.05f, yaw); k.Tube(Mt("#8A6A2A", 0.6f), Vector3.up * (H - 0.55f), Vector3.up * (H - 0.1f), 0.03f, 8); });
            FolkKit(root, "Under it", k =>
            {
                // A low fence of split rails, and more presents than anybody ordered.
                for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = (i + 1) * Mathf.PI / 7; Vector3 P(float x, float y) => new Vector3(Mathf.Cos(x) * 3.65f, y, Mathf.Sin(x) * 3.65f); k.Tube(Mt("#6B4C31", 0.12f), P(a, 0), P(a, 0.72f), 0.055f, 8); k.Dome(Mt("#8A6442", 0.12f), P(a, 0.72f), 0.055f, 0.03f, 8, 2); foreach (float y in new[] { 0.30f, 0.56f }) k.Tube(Mt("#7D5A3B", 0.12f), P(a, y), P(b, y), 0.034f, 6); }
                string[] c = { "#B3202A", "#2F6B45", "#E9E1CF", "#2E4F9B", "#8A3A78", "#C98F3C" }; for (int i = 0; i < 34; i++) { float a = i * 2.399f, r = R(1.5f, 3.05f), w = R(0.22f, 0.55f), h = R(0.16f, 0.48f), d = R(0.2f, 0.45f), yaw = R(0, 90); var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); k.Box(Mt(c[i % 6], 0.55f), p + Vector3.up * h / 2, new Vector3(w, h, d), yaw); var gold = Mt(i % 2 == 0 ? "#D9B03A" : "#F4EEDF", 0.7f); k.Box(gold, p + Vector3.up * (h / 2 + 0.002f), new Vector3(w * 0.12f, h + 0.006f, d + 0.006f), yaw); k.Box(gold, p + Vector3.up * (h / 2 + 0.002f), new Vector3(w + 0.006f, h + 0.006f, d * 0.12f), yaw); foreach (int e in new[] { -1, 1 }) Orb(k, gold, p + Quaternion.Euler(0, yaw, 0) * new Vector3(e * w * 0.12f, h + 0.02f, 0), w * 0.12f, 8, 0.6f); }
            }); FairSolid(c, 7.1f, 5.0f); FairSolid(c, 5.0f, 7.1f);
            var lamp = new GameObject("Tree glow").AddComponent<Light>(); lamp.transform.SetParent(root, false); lamp.transform.localPosition = new Vector3(3.4f, 3.2f, -3.4f); lamp.type = LightType.Point; lamp.color = Shapes.Hex("#FFC98A"); lamp.range = 13; lamp.intensity = 2.4f; lamp.shadows = LightShadows.None; fairLamp = lamp;
        }
        static Kit boughs; Light fairLamp; readonly Light[] hutLamps = new Light[3]; readonly List<int> hutNear = new List<int>();

        IEnumerator Cookout()
        {
            var c = FairAt; c.y = Town.GroundY(c.x, c.z, 0.4f); var root = new GameObject("Cookout").transform; root.SetParent(fair, false); root.position = c;
            FolkKit(root, "Flagpole", k => { k.Cyl(Mt("#8E8A80", 0.2f), Vector3.zero, 0.8f, 0.35f, 24, true, 0.5f, 0.7f); LittleFlag(k, Vector3.up * 0.35f, Vector3.up * 11.4f, 3.4f, 20); }); FairSolid(c, 1.5f, 1.5f); yield return null;
            for (int t = 0; t < 4; t++)
            {
                float a = (t * 90 + 45) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.2f; int n = t; FolkKit(root, "Picnic table", k =>
                {
                    var wood = Planks("#A07850"); var q = Quaternion.Euler(0, 45 - n * 90, 0); void B(Material m, Vector3 o, Vector3 s, float tilt = 0) => k.Box(m, p + q * o, s, q * Quaternion.Euler(tilt, 0, 0), Vector2.one * 0.5f, true, true); for (int i = 0; i < 5; i++) B(wood, new Vector3(0, 0.75f, -0.32f + i * 0.16f), new Vector3(1.9f, 0.04f, 0.15f)); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) B(wood, new Vector3(0, 0.45f, e * (0.68f + i * 0.15f)), new Vector3(1.9f, 0.04f, 0.14f)); foreach (int x in new[] { -1, 1 }) { B(wood, new Vector3(x * 0.7f, 0.37f, e * 0.36f), new Vector3(0.09f, 0.84f, 0.05f), e * 28); B(wood, new Vector3(x * 0.7f, 0.41f, 0), new Vector3(0.05f, 0.09f, 1.6f)); } }
                    for (int x = 0; x < 12; x++) for (int z = 0; z < 7; z++) B(Mt((x + z) % 2 == 0 ? "#B32232" : "#F4F2EC", 0.12f), new Vector3(-0.77f + x * 0.14f, 0.773f, -0.42f + z * 0.14f), new Vector3(0.14f, 0.004f, 0.14f)); for (int i = 0; i < 6; i++) { var o = p + q * new Vector3(-0.6f + i % 3 * 0.6f, 0.776f, i < 3 ? -0.26f : 0.26f); k.Cyl(Mt("#F4F2EC", 0.4f), o, 0.08f, 0.012f, 18, true, 0.5f, 0.105f); k.Box(Mt("#7E3520", 0.5f), o + new Vector3(0.02f, 0.03f, 0), new Vector3(0.09f, 0.03f, 0.06f), i * 40); k.Cyl(Mt("#B32232", 0.5f), o + q * new Vector3(0.17f, 0, 0), 0.03f, 0.10f, 12, true, 0.5f, 0.038f); } k.Cyl(Mt("#3E7A3E", 0.4f), p + Vector3.up * 0.775f, 0.17f, 0.015f, 20); k.Dome(Mt("#D2324A", 0.5f), p + Vector3.up * 0.79f, 0.15f, 0.12f, 20, 5);
                }); FairSolid(c + p, 1.7f, 1.7f); yield return null;
            }
        }

        // ---------- The people ----------

        /// The lamps over the three counters nearest you really light the wood and the goods.
        void HutLamps(bool on)
        {
            if (fair == null || huts.Count == 0) return; var eye = Rig.Cam.transform.position; if (on) { hutNear.Clear(); for (int i = 0; i < huts.Count; i++) hutNear.Add(i); hutNear.Sort((a, b) => (huts[a].hut - eye).sqrMagnitude.CompareTo((huts[b].hut - eye).sqrMagnitude)); }
            for (int i = 0; i < hutLamps.Length; i++)
            {
                if (hutLamps[i] == null) { if (!on) continue; var l = new GameObject("Counter lamp").AddComponent<Light>(); l.transform.SetParent(fair, false); l.type = LightType.Point; l.color = Shapes.Hex("#FFC27A"); l.range = 5.5f; l.intensity = 2.4f; l.shadows = LightShadows.None; hutLamps[i] = l; }
                bool lit = on && i < hutNear.Count; hutLamps[i].enabled = lit; if (lit) { var (front, hut) = huts[hutNear[i]]; hutLamps[i].transform.position = hut + Flat(front - hut).normalized * 1.25f + Vector3.up * 1.75f; }
            }
        }

        void FairTick(float hour, float d)
        {
            bool near = d < 75, open = FairOpen(hour); if (fairLamp != null) fairLamp.enabled = near && !dimTown && (Season.Sun(hour) < 7.5f || Season.Sun(hour) > 17.5f); float dt = Time.deltaTime; bool count = nyCount >= 0; HutLamps(near && open && !dimTown && (fairLamp == null || fairLamp.enabled) && (Season.Sun(hour) < 7.5f || Season.Sun(hour) > 17.2f));
            foreach (var g in fairgoers)
            {
                bool show = near && open; if (g.A.gameObject.activeSelf != show) { g.A.gameObject.SetActive(show); if (show) { var h0 = huts[g.At]; Put(g, Bearing(h0.front), Flat(h0.front - FairAt).magnitude - g.Out * 0.4f); g.Go = false; g.A.Play("idle", false, true); } } if (!show || Scared.On(g.A)) continue;
                var (front, hut) = huts[g.At]; float at = Bearing(front), ring = Flat(front - FairAt).magnitude, lane = fairFor == Season.Day.Halloween ? 8.0f : fairFor == Season.Day.July4 ? 6.6f : 5.7f; var hands = HandsOf(g.A);
                if (count) { g.Go = false; var up = nyBall != null ? nyBall.position : FairAt; g.A.LookAt = up; g.A.transform.rotation = Quaternion.RotateTowards(g.A.transform.rotation, Quaternion.LookRotation(Flat(up - g.A.transform.position) + Vector3.forward * 0.001f), 200 * dt); if (nyCount == 0) hands.Set(PocketPet.Gesture.Kind.Clap); continue; }
                if (!g.Go)
                {
                    var face = Quaternion.LookRotation(Flat(hut - g.A.transform.position) + Vector3.forward * 0.001f); g.A.transform.rotation = Quaternion.RotateTowards(g.A.transform.rotation, face, 220 * dt); g.A.LookAt = hut + Vector3.up * 1.5f; if ((g.Wait -= dt) > 0) continue;
                    g.At = (g.At + UnityEngine.Random.Range(1, huts.Count)) % huts.Count; g.Go = true; g.A.LookAt = null; hands.Set(UnityEngine.Random.value < 0.6f ? PocketPet.Gesture.Kind.Cup : PocketPet.Gesture.Kind.None); g.A.Play("walk", false, true); continue;
                }
                // Round the ring on the inside, then up to the counter.
                float have = Bearing(g.A.transform.position), off = Mathf.DeltaAngle(have, at), rad = Flat(g.A.transform.position - FairAt).magnitude; const float Pace = 1.15f; bool open2 = fairFor == Season.Day.July4 || true; float want = Mathf.Abs(off) < 9 ? ring - g.Out * 0.4f : lane + g.Out * 0.5f;
                if (Mathf.Abs(off) < 1.2f + g.Out && Mathf.Abs(rad - want) < 0.15f) { g.Go = false; g.Wait = UnityEngine.Random.Range(5f, 15f); hands.Set(UnityEngine.Random.value < 0.5f ? PocketPet.Gesture.Kind.Sip : PocketPet.Gesture.Kind.Talk); g.A.Play("idle", false, true); if (open2 && d < 12 && UnityEngine.Random.value < 0.3f) NpcLine(g.A, FairWords(), 2.8f); continue; }
                float radial = Mathf.Clamp(want - rad, -1, 1), round = Mathf.Abs(off) < 0.6f ? 0 : Mathf.Sign(off); var away = Quaternion.Euler(0, have, 0) * Vector3.forward; var step = (away * radial * 1.4f + Quaternion.Euler(0, have + 90, 0) * Vector3.forward * round * (Mathf.Abs(radial) > 0.6f ? 0.5f : 1)).normalized; var to = You.transform.position - g.A.transform.position; if (to.sqrMagnitude < 1.2f && Vector3.Dot(to, step) > 0) step = (step - to.normalized * 0.9f).normalized;
                var p = g.A.transform.position + step * Pace * dt; p.y = Town.GroundY(p.x, p.z, p.y + 0.3f); g.A.transform.SetPositionAndRotation(p, Quaternion.RotateTowards(g.A.transform.rotation, Quaternion.LookRotation(step), 300 * dt));
            }
            void Put(Fairgoer g, float bearing, float r) { var p = FairAt + Quaternion.Euler(0, bearing, 0) * Vector3.forward * r; p.y = Town.GroundY(p.x, p.z, 0.4f); g.A.transform.position = p; }
        }
        static float Bearing(Vector3 p) => Mathf.Atan2(p.x - FairAt.x, p.z - FairAt.z) * Mathf.Rad2Deg;
        string FairWords() => fairFor == Season.Day.Halloween ? OneOf("My brother went in there an hour ago.", "I'm not scared. You go first.", "Is that a costume, or...?") : fairFor == Season.Day.July4 ? OneOf("Save room for pie.", "Good seats for the fireworks go fast.", "Who brought the big flag?") : OneOf("Smell that? That's chestnuts.", "I still haven't bought a single present.", "Look at that tree!", "My hands are freezing. Best night of the year.");

        IEnumerator Sparkler()
        {
            var hands = HandsOf(You.Look); hands.Set(PocketPet.Gesture.Kind.HoldRight, You.transform.position + You.transform.forward * 0.55f + Vector3.up * 1.25f); var ps = Sparks(You.transform); for (float t = 0; t < 14; t += Time.deltaTime) { var p = You.transform.position + You.transform.forward * 0.62f + Vector3.up * (1.42f + Mathf.Sin(t * 3.1f) * 0.10f) + You.transform.right * Mathf.Sin(t * 2.3f) * 0.22f; hands.Set(PocketPet.Gesture.Kind.HoldRight, p - Vector3.up * 0.18f); ps.transform.position = p; yield return null; }
            hands.Set(PocketPet.Gesture.Kind.None); ps.Stop(); Destroy(ps.gameObject, 1.5f);
        }
        static ParticleSystem Sparks(Transform parent)
        {
            var go = new GameObject("Sparkler"); go.transform.SetParent(parent, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.35f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f); m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 0.86f, 0.5f), Color.white); m.gravityModifier = 0.5f; m.maxParticles = 160;
            var e = ps.emission; e.rateOverTime = 320; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.02f; go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); ps.Play(); return ps;
        }
    }
}
