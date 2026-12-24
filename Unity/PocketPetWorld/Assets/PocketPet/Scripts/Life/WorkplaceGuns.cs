using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple Outfitters on Main Street: gun walls along the back, a glass counter with Dusty
    /// behind it, armor on mannequins, an ammo shelf, and a three-lane range behind glass.
    public partial class Workplace
    {
        /// The paper targets on the range, each on a hinge at its base (0 = down, 1 = up).
        public readonly List<Transform> Targets = new List<Transform>();
        public Vector3 RangeSpot => O + new Vector3(15.0f, 0, 2.5f);

        IEnumerator OutfittersSteps()
        {
            Shell("wood", "#7A5A40", "#6B4E38", "#D8CBB4", "#3B2F25", "Maple Outfitters", "#C2622D", 0.7f, false);
            yield return null;
            var walnut = Look.Wood("#5C4030", 1);
            yield return null;
            var orange = Shapes.Mat(Shapes.Hex("#C2622D"), 0.45f);
            var steel = Shapes.Mat(Shapes.Hex("#8E959F"), 0.8f);

            // A solid back wall over the window band, then gun walls: pistols, SMGs, shotguns, rifles.
            string[] labels = { "PISTOLS", "SMGs", "SHOTGUNS", "RIFLES" };
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                float x = 2.3f + i * 2.4f;
                var wall = Group(labels[i] + " wall", V(x, 0, 11.6f));
                Shapes.RoundedBox(wall.transform, V(0, 1.6f, 0.215f), V(2.2f, 1.3f, 0.04f), Look.Paint("#D9CDB6"), "Pegboard", false, 0.02f);
                Shapes.RoundedBox(wall.transform, V(0, 1.6f, 0.22f), V(2.3f, 1.4f, 0.04f), walnut, "Frame", false, 0.02f);
                Shapes.RoundedBox(wall.transform, V(0, 0.45f, 0), V(2.2f, 0.9f, 0.7f), walnut, "Cabinet", false, 0.03f);
                Shapes.RoundedBox(wall.transform, V(0, 0.92f, 0), V(2.24f, 0.05f, 0.74f), orange, "Top", false, 0.02f);
                racks.Add(wall.transform);
                Town.Sign(P(x, 0.6f, 11.22f), 180, labels[i], "#C2622D", 1.4f, 0.28f, root);
                Block(V(x, 0, 11.6f), 0, V(2.2f, 1, 0.8f));
                Station(wall, "rack" + i, Rack(i), V(x, 0, 10.5f), 0);
            }

            yield return null;
            // The glass counter with Dusty behind it, a register and a couple of pistols on show.
            var counter = Group("Counter", V(5.8f, 0, 6.4f));
            Put(new[] { "glassCounter" }, V(5.8f, 0, 6.4f), 0, V(5.2f, 0.9f, 0.8f), false);
            yield return null;
            var counterBox = counter.AddComponent<BoxCollider>(); counterBox.center = V(0, 0.45f, 0); counterBox.size = V(5.2f, 0.9f, 0.8f);
            gunCounter = counter.transform;
            Put(new[] { "computerScreen" }, V(7.6f, 0.92f, 6.5f), 180, V(0.5f, 0.4f, 0.15f), false);
            yield return null;
            Block(V(5.8f, 0, 6.4f), 0, V(5.2f, 1, 0.8f));
            yield return null;
            Town.Sign(P(4.0f, 1.03f, 6.3f), 180, "Ask Dusty", "#C2622D", 0.72f, 0.17f, root);
            yield return null;
            var dusty = Person("dusty", "Dusty", "Casual_Bald", 2, 5, 9, 2, V(5.6f, 0, 7.3f), 180, false);
            yield return null;
            Station(counter, "counter", "Counter", V(5.8f, 0, 5.2f), 0);
            yield return null;
            Boss = MakeThing(dusty.gameObject, "dusty", "Dusty", V(4.6f, 0, 5.2f), 0);

            // Body armor on two mannequins by the left wall.
            for (int k = 0; k < 2; k++)
            {
                yield return null;
                var m = Group("Mannequin", V(1.3f, 0, 8.2f + k * 1.7f));
                m.transform.rotation = Quaternion.Euler(0, 90, 0);
                Town.Fit.Make(m.transform, "mannequin", Vector3.zero, 180, V(0.45f, 1.78f, 0.3f), k);
                var vest = Arms.Vest(m.transform, k + 1);
                vest.transform.localPosition = V(0, 1.36f, 0);
                Block(V(1.3f, 0, 8.2f + k * 1.7f), 0, V(0.6f, 1, 0.6f));
            }
            yield return null;
            var armorSpot = Group("Armor", V(1.3f, 0, 9.05f));
            var hit = armorSpot.AddComponent<BoxCollider>(); hit.center = V(0, 1.0f, 0); hit.size = V(0.8f, 2.0f, 3.4f);
            Station(armorSpot, "armor", "Body armor", V(2.6f, 0, 9.05f), 270);
            yield return null;
            Town.Sign(P(0.12f, 2.6f, 9.05f), 90, "BODY ARMOR", "#C2622D", 1.8f, 0.32f, root);

            yield return null;
            // The ammo shelf by the range glass, color-coded by kind.
            var shelf = Group("Ammo shelf", V(10.9f, 0, 4.6f));
            Put(new[] { "ammoShelf" }, V(10.9f, 0, 4.6f), 270, V(2.4f, 1.8f, 0.45f), false);
            yield return null;
            var shelfBox = shelf.AddComponent<BoxCollider>(); shelfBox.center = V(0, 0.9f, 0); shelfBox.size = V(0.6f, 1.8f, 2.4f);
            Block(V(10.9f, 0, 4.6f), 0, V(0.6f, 1, 2.4f));
            yield return null;
            Station(shelf, "ammo", "Ammo shelf", V(9.8f, 0, 4.6f), 90);
            yield return null;
            Town.Sign(P(10.9f, 2.35f, 4.6f), 270, "AMMO", "#C2622D", 1.0f, 0.3f, root);

            yield return null;
            // A gear table up front: med kits and holsters.
            var gear = Put(new[] { "tableRound", "table" }, V(3.4f, 0, 3.4f), 0, V(1.1f, 0.75f, 1.1f));
            yield return null;
            for (int k = 0; k < 3; k++)
            {
                yield return null;
                var kit = Shapes.RoundedBox(root, P(3.1f + k * 0.3f, 0.84f, 3.3f), V(0.24f, 0.16f, 0.18f), Shapes.Mat(Color.white, 0.4f), "Med kit", false, 0.03f);
                Shapes.Box(kit.transform, V(0, 0, -0.092f), V(0.1f, 0.03f, 0.01f), Shapes.Mat(Shapes.Hex("#E2463A"), 0.4f), "Cross");
                Shapes.Box(kit.transform, V(0, 0, -0.092f), V(0.03f, 0.1f, 0.01f), Shapes.Mat(Shapes.Hex("#E2463A"), 0.4f), "Cross");
            }
            yield return null;
            Station(gear, "gear", "Gear table", V(3.4f, 0, 2.3f), 0);
            yield return null;
            Rug(V(6.0f, 0.012f, 3.0f), V(5.4f, 0.01f, 2.6f), "#7A3B2A");

            yield return null;
            // The long-gun case: a lit glass cabinet with the Hawkeye on a stand and the scopes on a shelf.
            var lg = Group("Long gun case", V(10.6f, 0, 8.6f));
            var dark = Shapes.Mat(Shapes.Hex("#24262B"), 0.5f);
            Shapes.RoundedBox(lg.transform, V(0, 0.4f, 0), V(0.9f, 0.8f, 2.3f), walnut, "Base", false, 0.03f);
            var clear = new Material(Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f)) { color = new Color(0.81f, 0.9f, 0.95f, 0.18f) };
            if (clear.HasProperty("_Surface"))
            {
                clear.SetFloat("_Surface", 1); clear.SetOverrideTag("RenderType", "Transparent"); clear.renderQueue = 3000;
                clear.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); clear.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                clear.SetInt("_ZWrite", 0); clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            Shapes.RoundedBox(lg.transform, V(0, 1.45f, 0), V(0.86f, 1.3f, 2.26f), clear, "Glass", false, 0.02f);
            Shapes.RoundedBox(lg.transform, V(0, 2.13f, 0), V(0.94f, 0.08f, 2.34f), orange, "Top", false, 0.02f);
            var caseLight = Shapes.Box(lg.transform, V(0, 2.07f, 0), V(0.5f, 0.02f, 2.0f), Shapes.Glow(Shapes.Hex("#FFF1D6")), "Case light");
            gunCase = lg.transform;
            for (int k = 0; k < 3; k++)
            {
                yield return null;
                var sc = Shapes.Cylinder(lg.transform, V(0.1f, 0.95f, -0.6f + k * 0.6f), V(0.07f + k * 0.012f, 0.16f + k * 0.03f, 0.07f + k * 0.012f), dark, "Scope");
                sc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            yield return null;
            Block(V(10.6f, 0, 8.6f), 0, V(0.9f, 1, 2.3f));
            yield return null;
            Station(lg, "longguns", "Sniper rifles", V(9.5f, 0, 8.6f), 90);
            yield return null;
            Town.Sign(P(10.6f, 2.5f, 8.6f), 270, "LONG GUNS", "#3B4034", 1.6f, 0.3f, root);

            yield return null;
            // The range: glass between the shop and three lanes, a bench, a sand berm and targets.
            Glass(V(11.8f, 1.0f, 7.1f), V(0.06f, 2.0f, 8.6f));
            yield return null;
            WallZ(12, 3, 12);
            yield return null;
            Look.Ground(root, new Rect(O.x + 12, O.z + 3.8f, 6, 8.2f), 0.004f, Look.Concrete(0.35f), "Range floor");
            yield return null;
            Look.Ground(root, new Rect(O.x + 12, O.z + 10.2f, 6, 1.8f), 0.008f, Look.Tile("#C9A878", "#BF9E6E", 0.6f), "Sand");
            yield return null;
            Shapes.Box(root, P(15, 1.4f, 11.75f), V(6.0f, 2.8f, 0.4f), Shapes.Mat(Shapes.Hex("#3A3530"), 0.1f), "Berm");
            var bench = Group("Range bench", V(15, 0, 3.4f));
            foreach (var x in new[] { -1.85f, 0f, 1.85f }) Put(new[] { "rangeBooth" }, V(15 + x, 0, 3.4f), 0, V(1.85f, 2.3f, 1.0f), false);
            yield return null;
            var benchBox = bench.AddComponent<BoxCollider>(); benchBox.center = V(0, 1.1f, 0); benchBox.size = V(5.6f, 2.2f, 1.0f);
            Block(V(15, 0, 3.4f), 0, V(5.6f, 1, 0.5f));
            yield return null;
            for (int x = 12; x < 18; x++) for (int z = 4; z < 12; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            yield return null;
            Station(bench, "range", "Shooting range", V(15, 0, 2.5f), 0);
            yield return null;
            Town.Sign(P(15, 2.9f, 11.5f), 180, "RANGE", "#E2463A", 1.6f, 0.38f, root);
            yield return null;
            Town.Sign(P(17.88f, 2.2f, 2.2f), 270, "Eyes and ears on", "#3B2F25", 1.8f, 0.3f, root);

            yield return null;
            var paper = Shapes.Mat(Shapes.Hex("#F4EFE4"), 0.2f);
            var red = Shapes.Mat(Shapes.Hex("#E2463A"), 0.3f);
            var ink = Shapes.Mat(Shapes.Hex("#2E2A26"), 0.3f);
            foreach (var z in new[] { 10.6f, 8.2f })
                foreach (var x in new[] { 13.0f, 14.3f, 15.7f, 17.0f })
                {
                yield return null;
                    Shapes.Box(root, P(x, 0.05f, z), V(0.7f, 0.1f, 0.14f), Shapes.Mat(Shapes.Hex("#2B2D33"), 0.5f), "Target base");
                    var pivot = new GameObject("Target").transform;
                    pivot.SetParent(root, false);
                    pivot.position = P(x, 0.1f, z);
                    Shapes.Cylinder(pivot, V(0, 0.45f, 0), V(0.03f, 0.45f, 0.03f), steel, "Post");
                    Shapes.RoundedBox(pivot, V(0, 1.15f, -0.03f), V(0.62f, 0.8f, 0.02f), paper, "Body", false, 0.05f);
                    Shapes.Ball(pivot, V(0, 1.72f, -0.03f), 0.34f, paper, "Head").transform.localScale = V(0.34f, 0.34f, 0.03f);
                    int n = 0;
                    foreach (var (r, m) in new[] { (0.42f, ink), (0.3f, paper), (0.18f, red) })
                    {
                        var ring = Shapes.Cylinder(pivot, V(0, 1.15f, -0.05f - 0.01f * n++), V(r, 0.004f, r), m, "Ring");
                        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    pivot.localRotation = Quaternion.Euler(-88, 0, 0);
                    Targets.Add(pivot);
                }
        }

        static string Rack(int i) => i == 0 ? "Pistols" : i == 1 ? "SMGs" : i == 2 ? "Shotguns" : "Rifles";
    }
}
