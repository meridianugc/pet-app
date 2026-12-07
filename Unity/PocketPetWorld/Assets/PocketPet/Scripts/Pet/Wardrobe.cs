using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Outfits the pet can wear. Each one is unlocked by a level, a daily surprise,
    /// or the time of year, and is built from soft shapes on the pet's head.
    public static class Wardrobe
    {
        public class Outfit
        {
            public string Id, Name, Unlock;
            public int Level;           // unlocked at this level (0 = not by level)
            public bool Surprise;       // can come from a daily surprise
            public int Month;           // only in this month (0 = any time)
            public Action<Transform> Build;
        }

        public static readonly List<Outfit> All = new List<Outfit>
        {
            new Outfit { Id = "bow", Name = "Bow", Level = 1, Unlock = "From the start", Build = Bow },
            new Outfit { Id = "party", Name = "Party hat", Level = 2, Unlock = "Level 2", Build = PartyHat },
            new Outfit { Id = "beanie", Name = "Beanie", Level = 3, Unlock = "Level 3", Build = Beanie },
            new Outfit { Id = "sunnies", Name = "Sunglasses", Surprise = true, Unlock = "Daily surprise", Build = Sunglasses },
            new Outfit { Id = "flowers", Name = "Flower crown", Surprise = true, Unlock = "Daily surprise", Build = FlowerCrown },
            new Outfit { Id = "scarf", Name = "Scarf", Level = 5, Unlock = "Level 5", Build = Scarf },
            new Outfit { Id = "hardhat", Name = "Hard hat", Level = 7, Unlock = "Level 7 (teen)", Build = HardHat },
            new Outfit { Id = "santa", Name = "Santa hat", Month = 12, Unlock = "In December", Build = SantaHat },
            new Outfit { Id = "crown", Name = "Crown", Level = 10, Unlock = "Level 10 (grown-up)", Build = Crown },
        };

        public static Outfit Get(string id) => All.Find(o => o.Id == id);

        public static bool Unlocked(Outfit o, Progress p)
        {
            if (p.outfits != null && p.outfits.Contains(o.Id)) return true;
            if (o.Level > 0 && p.level >= o.Level) return true;
            if (o.Month > 0 && DateTime.Now.Month == o.Month) return true;
            return false;
        }

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);

        static Mesh cone;
        static Mesh Cone()
        {
            if (cone != null) return cone;
            const int n = 24;
            var verts = new List<Vector3> { new Vector3(0, 1, 0), Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.AddRange(new[] { 0, 3 + i, 2 + i });
                tris.AddRange(new[] { 1, 2 + i, 3 + i });
            }
            cone = new Mesh { name = "Cone" };
            cone.SetVertices(verts);
            cone.SetTriangles(tris, 0);
            cone.RecalculateNormals();
            cone.RecalculateBounds();
            return cone;
        }

        static GameObject Cone(Transform parent, Vector3 pos, Vector3 scale, Material m, float tilt = 0)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            go.AddComponent<MeshFilter>().sharedMesh = Cone();
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // The anchor sits on top of the head; +Z is the way the pet faces.

        static void Bow(Transform a)
        {
            var pink = M("#FF7FA6", 0.5f);
            var l = Shapes.Ball(a, new Vector3(-0.1f, 0.02f, 0.02f), 0.12f, pink, "Loop"); l.transform.localScale = new Vector3(0.12f, 0.09f, 0.05f);
            var r = Shapes.Ball(a, new Vector3(0.04f, 0.02f, 0.02f), 0.12f, pink, "Loop"); r.transform.localScale = new Vector3(0.12f, 0.09f, 0.05f);
            a.localPosition += new Vector3(0.08f, -0.03f, 0);
            Shapes.Ball(a, new Vector3(-0.03f, 0.02f, 0.03f), 0.05f, M("#E0517F", 0.5f), "Knot");
        }

        static void PartyHat(Transform a)
        {
            Cone(a, new Vector3(0, -0.02f, 0), new Vector3(0.2f, 0.28f, 0.2f), M("#7FA8FF", 0.5f), -8);
            Shapes.Ball(a, new Vector3(0, 0.26f, -0.04f), 0.07f, M("#FFD36E", 0.4f), "Pom");
        }

        static void Beanie(Transform a)
        {
            var hat = Shapes.Ball(a, new Vector3(0, -0.02f, -0.01f), 1f, M("#FF8F6B", 0.1f), "Beanie");
            hat.transform.localScale = new Vector3(0.36f, 0.22f, 0.36f);
            var brim = Shapes.Cylinder(a, new Vector3(0, -0.07f, -0.01f), new Vector3(0.37f, 0.03f, 0.37f), M("#FFE1D2", 0.1f), "Brim");
            Shapes.Ball(a, new Vector3(0, 0.1f, -0.01f), 0.09f, M("#FFFFFF", 0.1f), "Pom");
        }

        static void Sunglasses(Transform a)
        {
            var dark = M("#1E1A2A", 0.9f);
            var l = Shapes.Cylinder(a, new Vector3(-0.1f, -0.15f, 0.21f), new Vector3(0.11f, 0.01f, 0.08f), dark, "Lens"); l.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var r = Shapes.Cylinder(a, new Vector3(0.1f, -0.15f, 0.21f), new Vector3(0.11f, 0.01f, 0.08f), dark, "Lens"); r.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.RoundedBox(a, new Vector3(0, -0.14f, 0.215f), new Vector3(0.1f, 0.015f, 0.015f), dark, "Bridge", false, 0.005f);
        }

        static void FlowerCrown(Transform a)
        {
            string[] petals = { "#FF8FB1", "#FFD36E", "#B9A4FF", "#FFFFFF", "#7FD1FF" };
            for (int i = 0; i < 9; i++)
            {
                float t = i / 9f * Mathf.PI * 2;
                var p = new Vector3(Mathf.Cos(t) * 0.17f, -0.04f, Mathf.Sin(t) * 0.17f);
                Shapes.Ball(a, p, 0.07f, M(petals[i % petals.Length], 0.3f), "Flower");
                Shapes.Ball(a, p + new Vector3(0.03f, -0.01f, 0.02f), 0.05f, M("#6CBF63", 0.3f), "Leaf");
            }
        }

        static void Scarf(Transform a)
        {
            var red = M("#E45B5B", 0.1f);
            var ring = Shapes.Cylinder(a, new Vector3(0, -0.36f, -0.06f), new Vector3(0.36f, 0.05f, 0.34f), red, "Scarf");
            var tail = Shapes.RoundedBox(a, new Vector3(0.1f, -0.44f, 0.12f), new Vector3(0.07f, 0.16f, 0.03f), red, "Tail", false, 0.02f);
            tail.transform.localRotation = Quaternion.Euler(10, 0, 10);
        }

        static void HardHat(Transform a)
        {
            var yellow = M("#FFC93C", 0.6f);
            var dome = Shapes.Ball(a, new Vector3(0, -0.01f, 0), 1f, yellow, "Dome");
            dome.transform.localScale = new Vector3(0.36f, 0.24f, 0.38f);
            Shapes.Cylinder(a, new Vector3(0, -0.06f, 0.04f), new Vector3(0.44f, 0.015f, 0.46f), yellow, "Brim");
            Shapes.RoundedBox(a, new Vector3(0, 0.08f, 0), new Vector3(0.05f, 0.05f, 0.34f), M("#F0B020", 0.6f), "Ridge", false, 0.02f);
        }

        static void SantaHat(Transform a)
        {
            Cone(a, new Vector3(0, -0.02f, -0.02f), new Vector3(0.32f, 0.3f, 0.32f), M("#E04848", 0.2f), -25);
            Shapes.Cylinder(a, new Vector3(0, -0.03f, -0.01f), new Vector3(0.34f, 0.04f, 0.34f), M("#FFFFFF", 0.05f), "Fur");
            Shapes.Ball(a, new Vector3(0, 0.22f, -0.15f), 0.08f, M("#FFFFFF", 0.05f), "Pom");
        }

        static void Crown(Transform a)
        {
            var gold = M("#F5C542", 0.85f);
            Shapes.Cylinder(a, new Vector3(0, 0.0f, 0), new Vector3(0.24f, 0.05f, 0.24f), gold, "Band");
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f * Mathf.PI * 2;
                Cone(a, new Vector3(Mathf.Cos(t) * 0.1f, 0.04f, Mathf.Sin(t) * 0.1f), new Vector3(0.06f, 0.09f, 0.06f), gold);
            }
            Shapes.Ball(a, new Vector3(0, 0.02f, 0.12f), 0.05f, M("#FF6B8F", 0.9f), "Gem");
        }
    }
}
