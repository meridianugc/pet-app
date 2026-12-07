using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The world's look, picked at the start: a green meadow, a snowy mountain town,
    /// a sunny beach town, or a cherry blossom village. It changes the ground, the
    /// trees, the sky, the house and a few themed props, and can be changed later.
    public class Themes : MonoBehaviour
    {
        public class Theme
        {
            public string Id, Name, About, Grass, Ground, Leaf, Sky, Wall, Swatch, Fx;
            public bool Seasonal;   // the meadow follows the real seasons
        }

        public static readonly List<Theme> All = new List<Theme>
        {
            new Theme { Id = "meadow", Name = "Green Meadow", About = "Rolling grass, leafy trees and real seasons.", Grass = "#8CCB6A", Ground = "#8CCB6A", Leaf = "#5FAE5A", Sky = "#BFE3F5", Wall = "#F6E3D3", Swatch = "#7DC066", Seasonal = true },
            new Theme { Id = "snowy", Name = "Snowy Peaks", About = "A cozy mountain town with snow all year.", Grass = "#A9C79B", Ground = "#9FBF8F", Leaf = "#3F7F5A", Sky = "#D6E4F0", Wall = "#E9D2BC", Swatch = "#CFE3F0", Fx = "snow" },
            new Theme { Id = "beach", Name = "Sunny Beach", About = "Warm sand, palm trees and ocean breezes.", Grass = "#B9CF7A", Ground = "#EBD9A8", Leaf = "#3FA66A", Sky = "#94D6F5", Wall = "#FFF4E2", Swatch = "#F2D49B" },
            new Theme { Id = "blossom", Name = "Blossom Village", About = "Pink cherry trees and drifting petals.", Grass = "#9BD77E", Ground = "#9BD77E", Leaf = "#F7B6CF", Sky = "#F3DCEB", Wall = "#FFF1F5", Swatch = "#F7B6CF", Fx = "petals" },
        };

        public static Theme Current { get; private set; } = All[0];
        public static Themes Instance { get; private set; }
        public static Theme Get(string id) => All.Find(t => t.Id == id) ?? All[0];

        Pet pet;
        GameHud hud;
        DayCycle day;
        GameObject decor;
        ParticleSystem fx;
        Action changed;

        public static Themes Build(Transform parent, Pet pet, GameHud hud, DayCycle day, Action changed)
        {
            var go = new GameObject("Themes");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Themes>();
            Instance = t;
            t.pet = pet; t.hud = hud; t.day = day; t.changed = changed;
            t.Apply(Get(pet.Progress.theme));
            return t;
        }

        public bool Chosen => !string.IsNullOrEmpty(pet.Progress.theme);

        public void Apply(Theme theme)
        {
            Current = theme;
            Shapes.SetColor(Palette.WallOuter, Shapes.Hex(theme.Wall));
            day.RefreshLook();
            BuildDecor();
            changed?.Invoke();
        }

        void BuildDecor()
        {
            if (decor != null) Destroy(decor);
            if (fx != null) Destroy(fx.gameObject);
            decor = new GameObject("Theme decor");
            decor.transform.SetParent(transform, false);
            var t = decor.transform;
            var rng = new System.Random(11);
            switch (Current.Id)
            {
                case "snowy":
                    // Snow drifts, snowmen and pines around the edges of town.
                    var snow = Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.2f);
                    foreach (var p in new[] { new Vector3(-6, 0, 6), new Vector3(15, 0, 12), new Vector3(-3, 0, -3), new Vector3(36, 0, 12), new Vector3(44, 0, -3), new Vector3(14, 0, -2.5f) })
                        Shapes.Ball(t, p + Vector3.up * -0.2f, 1.6f + (float)rng.NextDouble(), snow, "Drift").transform.localScale = new Vector3(2.4f, 0.6f, 1.8f);
                    Snowman(t, new Vector3(-2.2f, 0, -2.2f));
                    Snowman(t, new Vector3(33.5f, 0, -3f));
                    foreach (var p in new[] { new Vector3(-8, 0, 12), new Vector3(-9, 0, 2), new Vector3(46, 0, 12), new Vector3(42, 0, 15), new Vector3(16.5f, 0, 16) })
                        Pine(t, p, 1f + (float)rng.NextDouble() * 0.4f);
                    break;
                case "beach":
                    var sand = Shapes.Mat(Shapes.Hex(Current.Ground), 0.1f);
                    Shapes.RoundedBox(t, new Vector3(27, -0.045f, 6), new Vector3(20.5f, 0.03f, 23.5f), sand, "Beach", false, 0.5f);
                    foreach (var p in new[] { new Vector3(-6, 0, 6), new Vector3(15, 0, 11.5f), new Vector3(36, 0, 11), new Vector3(44, 0, -3), new Vector3(-8, 0, -3), new Vector3(33, 0, -3) })
                        Palm(t, p, 1f + (float)rng.NextDouble() * 0.3f, rng);
                    Umbrella(t, new Vector3(31.5f, 0, 9), "#FF6B6B");
                    Umbrella(t, new Vector3(19.5f, 0, 10.5f), "#7C5CFF");
                    foreach (var p in new[] { new Vector3(30.5f, 0.06f, 9.6f), new Vector3(18.6f, 0.06f, 11f) })
                        Shapes.RoundedBox(t, p, new Vector3(0.8f, 0.06f, 1.6f), Shapes.Mat(Shapes.Hex("#FFD45C"), 0.2f), "Towel", false, 0.03f);
                    break;
                case "blossom":
                    var lantern = Shapes.Glow(Shapes.Hex("#FF9DB5"));
                    foreach (var p in new[] { new Vector3(-1.5f, 0, -3), new Vector3(13.5f, 0, -3), new Vector3(17.5f, 0, -4.8f), new Vector3(20.5f, 0, -4.8f), new Vector3(34, 0, -3.5f) })
                    {
                        Shapes.Cylinder(t, p + Vector3.up * 0.7f, new Vector3(0.08f, 0.7f, 0.08f), Shapes.Mat(Shapes.Hex("#3A2A3E"), 0.5f), "Lantern post");
                        Shapes.RoundedBox(t, p + Vector3.up * 1.55f, new Vector3(0.35f, 0.45f, 0.35f), lantern, "Lantern", false, 0.12f);
                    }
                    // Pink petal carpets under the trees.
                    var petals = Shapes.Mat(Shapes.Hex("#FFC9DA"), 0.15f);
                    foreach (var p in new[] { new Vector3(15.5f, 0, 13), new Vector3(-2.5f, 0, 16), new Vector3(24, 0, 12), new Vector3(30, 0, -2) })
                        Shapes.Cylinder(t, p + Vector3.up * -0.02f, new Vector3(3f, 0.01f, 2.4f), petals, "Petals");
                    break;
            }
            if (Current.Fx == "petals")
                fx = Particles("Petals", Shapes.Hex("#FFB7CF"), 0.12f, 0.5f, 90);
            else if (Current.Fx == "snow")
                fx = Particles("Flurries", Color.white, 0.09f, 0.8f, 120);
        }

        ParticleSystem Particles(string name, Color color, float size, float speed, int rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(19, 12, -1);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 16f;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = rate * 18;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(64, 44, 1);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.9f;
            noise.frequency = 0.25f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = Resources.Load<Material>("PocketPet/Particle");
            if (material != null) renderer.sharedMaterial = material;
            ps.Play();
            return ps;
        }

        static void Snowman(Transform t, Vector3 at)
        {
            var white = Shapes.Mat(Color.white, 0.3f);
            Shapes.Ball(t, at + Vector3.up * 0.35f, 0.7f, white, "Snowman");
            Shapes.Ball(t, at + Vector3.up * 0.85f, 0.5f, white, "Snowman");
            Shapes.Ball(t, at + Vector3.up * 1.22f, 0.36f, white, "Snowman");
            var nose = Shapes.Cylinder(t, at + new Vector3(0, 1.22f, -0.2f), new Vector3(0.05f, 0.1f, 0.05f), Shapes.Mat(Shapes.Hex("#FF8A3D"), 0.4f), "Nose");
            nose.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.Cylinder(t, at + Vector3.up * 1.42f, new Vector3(0.28f, 0.03f, 0.28f), Shapes.Mat(Shapes.Hex("#2E2440"), 0.5f), "Hat brim");
            Shapes.Cylinder(t, at + Vector3.up * 1.55f, new Vector3(0.18f, 0.12f, 0.18f), Shapes.Mat(Shapes.Hex("#2E2440"), 0.5f), "Hat");
            Shapes.Cylinder(t, at + Vector3.up * 1.0f, new Vector3(0.4f, 0.04f, 0.4f), Shapes.Mat(Shapes.Hex("#E0475B"), 0.4f), "Scarf");
        }

        static void Pine(Transform t, Vector3 at, float s)
        {
            Shapes.Cylinder(t, at + Vector3.up * 0.5f * s, new Vector3(0.25f, 0.5f, 0.25f) * s, Shapes.Mat(Shapes.Hex("#8A6142"), 0.2f), "Trunk");
            var needles = Shapes.Mat(Shapes.Hex("#3F7F5A"), 0.2f);
            var snow = Shapes.Mat(Color.white, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                var layer = Shapes.Ball(t, at + Vector3.up * (1.3f + i * 0.75f) * s, 1f, needles, "Needles");
                layer.transform.localScale = new Vector3(1.9f - i * 0.5f, 1.0f, 1.9f - i * 0.5f) * s;
                var cap = Shapes.Ball(t, at + Vector3.up * (1.55f + i * 0.75f) * s, 1f, snow, "Snow cap");
                cap.transform.localScale = new Vector3(1.4f - i * 0.4f, 0.45f, 1.4f - i * 0.4f) * s;
            }
        }

        static void Palm(Transform t, Vector3 at, float s, System.Random rng)
        {
            var trunk = Shapes.Mat(Shapes.Hex("#B58A5A"), 0.2f);
            var lean = (float)rng.NextDouble() * 0.6f - 0.3f;
            for (int i = 0; i < 7; i++)
            {
                var seg = Shapes.Cylinder(t, at + new Vector3(lean * i * 0.12f, (0.25f + i * 0.45f) * s, 0), new Vector3(0.24f - i * 0.015f, 0.24f, 0.24f - i * 0.015f) * s, trunk, "Palm trunk");
                seg.transform.localRotation = Quaternion.Euler(0, i * 20, lean * 10);
            }
            var top = at + new Vector3(lean * 0.84f, 3.3f * s, 0);
            var frond = Shapes.Mat(Shapes.Hex("#3FA66A"), 0.3f);
            for (int i = 0; i < 7; i++)
            {
                var leaf = Shapes.Ball(t, top, 1f, frond, "Frond");
                leaf.transform.localScale = new Vector3(0.35f, 0.08f, 1.7f) * s;
                leaf.transform.localRotation = Quaternion.Euler(22, i * 360f / 7, 0);
                leaf.transform.localPosition = top + leaf.transform.localRotation * new Vector3(0, 0, 0.7f * s) + Vector3.down * 0.2f * s;
            }
            foreach (var o in new[] { new Vector3(0.15f, -0.2f, 0.1f), new Vector3(-0.12f, -0.22f, 0.05f), new Vector3(0, -0.25f, -0.15f) })
                Shapes.Ball(t, top + o * s, 0.22f * s, Shapes.Mat(Shapes.Hex("#6B4A2F"), 0.4f), "Coconut");
        }

        static void Umbrella(Transform t, Vector3 at, string hex)
        {
            Shapes.Cylinder(t, at + Vector3.up * 1.1f, new Vector3(0.05f, 1.1f, 0.05f), Shapes.Mat(Color.white, 0.4f), "Pole");
            var top = Shapes.Ball(t, at + Vector3.up * 2.2f, 1f, Shapes.Mat(Shapes.Hex(hex), 0.4f), "Umbrella");
            top.transform.localScale = new Vector3(2.4f, 0.6f, 2.4f);
        }

        // ---------- Picking ----------

        /// The world picker: four cards, tap one to pick it.
        public void ShowPicker(bool firstTime, Action done)
        {
            var sheet = hud.OpenSheet(firstTime ? "Pick your world" : "Change your world", Ui.Card, 460);
            if (firstTime) { var close = sheet.Find("Close"); if (close != null) Destroy(close.gameObject); }
            var prompt = Ui.Label("Prompt", sheet, "Where will " + pet.Name + " live? You can change it later in Build > Rooms.", 13, Ui.InkSoft);
            Ui.Place(prompt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(330, 36));
            for (int i = 0; i < All.Count; i++)
            {
                var theme = All[i];
                bool on = theme == Current && Chosen;
                var card = Ui.Button(theme.Id, sheet, "", on ? Shapes.Hex("#EFE8FF") : Color.white, Ui.Ink, 13, () =>
                {
                    pet.Progress.theme = theme.Id;
                    pet.First("world", "Moved into " + theme.Name);
                    pet.Save();
                    Apply(theme);
                    hud.ToggleProfile();
                    hud.ShowToast("Welcome to " + theme.Name + "!");
                    done?.Invoke();
                });
                var rect = (RectTransform)card.transform;
                Ui.Place(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14 + (i % 2) * 170, -86 - (i / 2) * 182), new Vector2(164, 174));
                var swatch = Ui.Panel("Swatch", rect, Shapes.Hex(theme.Swatch));
                Ui.Place(swatch.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(148, 76));
                var sky = Ui.Panel("Sky", swatch.rectTransform, Shapes.Hex(theme.Sky));
                Ui.Place(sky.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(148, 30));
                var tree = Ui.Panel("Tree", swatch.rectTransform, Shapes.Hex(theme.Leaf), true);
                Ui.Place(tree.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(40, 40));
                var house = Ui.Panel("House", swatch.rectTransform, Shapes.Hex(theme.Wall));
                Ui.Place(house.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 10), new Vector2(46, 36));
                var name = Ui.Label("Name", rect, theme.Name, 15, Ui.Ink, true);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(150, 22));
                var about = Ui.Label("About", rect, theme.About, 11, Ui.InkSoft);
                Ui.Place(about.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(148, 44));
            }
        }
    }
}
