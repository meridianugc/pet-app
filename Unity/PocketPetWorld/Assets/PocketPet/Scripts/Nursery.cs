using UnityEngine;

namespace PocketPet
{
    /// Builds the Cozy Village nursery: a warm, sunlit room with a play mat in the middle
    /// where the newborn lies. Day lighting fades to a cozy night light while the baby sleeps.
    public class Nursery : MonoBehaviour
    {
        public Transform MatCenter { get; private set; }
        Light sun;
        Light fill;
        Light nightLight;
        Transform mobile;
        Material windowSky;
        float night;

        static readonly Color SkyDay = Shapes.Hex("#BFE6FF");
        static readonly Color SkyNight = Shapes.Hex("#2B2459");

        public static Nursery Build(Transform parent)
        {
            var go = new GameObject("Nursery");
            go.transform.SetParent(parent, false);
            var nursery = go.AddComponent<Nursery>();
            nursery.Construct();
            return nursery;
        }

        void Construct()
        {
            var t = transform;
            var wall = Shapes.Mat(Shapes.Hex("#F7D9E3"), 0.1f);
            var wall2 = Shapes.Mat(Shapes.Hex("#E9DDF7"), 0.1f);
            var trim = Shapes.Mat(Shapes.Hex("#FFF8F0"), 0.4f);
            var woodA = Shapes.Mat(Shapes.Hex("#E2B48A"), 0.45f);
            var woodB = Shapes.Mat(Shapes.Hex("#D9A77B"), 0.45f);
            var white = Shapes.Mat(Shapes.Hex("#FFFDF8"), 0.5f);
            var mint = Shapes.Mat(Shapes.Hex("#BDEBD7"), 0.2f);
            var butter = Shapes.Mat(Shapes.Hex("#FFE7A3"), 0.3f);
            var sky = Shapes.Mat(Shapes.Hex("#A9D8FF"), 0.3f);
            var rose = Shapes.Mat(Shapes.Hex("#FFB3C7"), 0.25f);

            // Floor: soft wooden planks.
            for (int i = 0; i < 10; i++)
            {
                float x = -4.5f + i;
                Shapes.RoundedBox(t, new Vector3(x, -0.05f, 0), new Vector3(0.98f, 0.1f, 9f), i % 2 == 0 ? woodA : woodB, "Plank", false, 0.03f);
            }

            // Walls with a skirting board and a wallpaper stripe.
            Shapes.RoundedBox(t, new Vector3(0, 2.5f, 4.5f), new Vector3(10, 5, 0.2f), wall, "BackWall", false, 0.02f);
            Shapes.RoundedBox(t, new Vector3(-5f, 2.5f, 0), new Vector3(0.2f, 5, 9f), wall2, "LeftWall", false, 0.02f);
            Shapes.RoundedBox(t, new Vector3(5f, 2.5f, 0), new Vector3(0.2f, 5, 9f), wall2, "RightWall", false, 0.02f);
            Shapes.RoundedBox(t, new Vector3(0, 0.15f, 4.35f), new Vector3(10, 0.3f, 0.1f), trim, "Skirting");
            Shapes.RoundedBox(t, new Vector3(0, 1.6f, 4.38f), new Vector3(10, 0.08f, 0.06f), trim, "Rail");
            for (int i = 0; i < 12; i++)
            {
                var star = Shapes.Ball(t, new Vector3(-4.2f + i * 0.78f, 3.2f + Mathf.Sin(i * 1.7f) * 0.5f, 4.38f), 0.12f, Shapes.Mat(Shapes.Hex("#FFF1B8"), 0.6f), "WallDot");
                star.transform.localScale = new Vector3(0.14f, 0.14f, 0.03f);
            }

            // Window with sky behind it and curtains.
            windowSky = new Material(Shapes.Glow(SkyDay));
            Shapes.Make(PrimitiveType.Quad, t, new Vector3(-1.6f, 2.9f, 4.39f), new Vector3(2.2f, 1.7f, 1), windowSky, "WindowSky")
                .transform.localRotation = Quaternion.Euler(0, 180, 0);
            Shapes.RoundedBox(t, new Vector3(-1.6f, 2.0f, 4.3f), new Vector3(2.5f, 0.14f, 0.3f), trim, "Sill");
            Shapes.RoundedBox(t, new Vector3(-1.6f, 3.78f, 4.34f), new Vector3(2.4f, 0.1f, 0.12f), trim, "FrameTop");
            Shapes.RoundedBox(t, new Vector3(-2.75f, 2.9f, 4.34f), new Vector3(0.1f, 1.8f, 0.12f), trim, "FrameL");
            Shapes.RoundedBox(t, new Vector3(-0.45f, 2.9f, 4.34f), new Vector3(0.1f, 1.8f, 0.12f), trim, "FrameR");
            Shapes.RoundedBox(t, new Vector3(-1.6f, 2.9f, 4.34f), new Vector3(0.06f, 1.7f, 0.08f), trim, "FrameMid");
            Shapes.RoundedBox(t, new Vector3(-3.0f, 2.7f, 4.2f), new Vector3(0.5f, 2.4f, 0.12f), rose, "CurtainL");
            Shapes.RoundedBox(t, new Vector3(-0.2f, 2.7f, 4.2f), new Vector3(0.5f, 2.4f, 0.12f), rose, "CurtainR");

            // Crib in the back right corner.
            var crib = new GameObject("Crib").transform;
            crib.SetParent(t, false);
            crib.localPosition = new Vector3(2.9f, 0, 3.0f);
            Shapes.RoundedBox(crib, new Vector3(0, 0.55f, 0), new Vector3(2.2f, 0.25f, 1.2f), white, "Base");
            Shapes.RoundedBox(crib, new Vector3(0, 0.75f, 0), new Vector3(2.0f, 0.18f, 1.0f), Shapes.Mat(Shapes.Hex("#E7F4FF"), 0.05f), "Mattress");
            for (int i = 0; i < 11; i++)
            {
                float x = -1.0f + i * 0.2f;
                Shapes.Pill(crib, new Vector3(x, 1.05f, -0.55f), new Vector3(0.06f, 0.4f, 0.06f), white, "Bar");
                Shapes.Pill(crib, new Vector3(x, 1.05f, 0.55f), new Vector3(0.06f, 0.4f, 0.06f), white, "Bar");
            }
            Shapes.RoundedBox(crib, new Vector3(0, 1.45f, -0.55f), new Vector3(2.2f, 0.08f, 0.1f), white, "Rail");
            Shapes.RoundedBox(crib, new Vector3(0, 1.45f, 0.55f), new Vector3(2.2f, 0.08f, 0.1f), white, "Rail");
            foreach (var x in new[] { -1.1f, 1.1f })
                foreach (var z in new[] { -0.55f, 0.55f })
                    Shapes.Pill(crib, new Vector3(x, 0.75f, z), new Vector3(0.12f, 0.75f, 0.12f), white, "Post");
            Shapes.RoundedBox(crib, new Vector3(-0.5f, 0.95f, 0), new Vector3(0.6f, 0.2f, 0.4f), butter, "Pillow");

            // Dresser with a lamp and toys on the left.
            var dresser = new GameObject("Dresser").transform;
            dresser.SetParent(t, false);
            dresser.localPosition = new Vector3(-3.7f, 0, 2.2f);
            Shapes.RoundedBox(dresser, new Vector3(0, 0.75f, 0), new Vector3(1.4f, 1.5f, 1.0f), mint, "Body");
            for (int i = 0; i < 3; i++)
            {
                Shapes.RoundedBox(dresser, new Vector3(0.71f, 0.35f + i * 0.45f, 0), new Vector3(0.05f, 0.36f, 0.85f), Shapes.Mat(Shapes.Hex("#D3F5E6"), 0.3f), "Drawer");
                Shapes.Ball(dresser, new Vector3(0.76f, 0.35f + i * 0.45f, 0), 0.08f, butter, "Knob");
            }
            Shapes.Cylinder(dresser, new Vector3(0, 1.62f, 0.15f), new Vector3(0.25f, 0.12f, 0.25f), butter, "LampBase");
            var shade = Shapes.Ball(dresser, new Vector3(0, 1.95f, 0.15f), 0.45f, Shapes.Glow(Shapes.Hex("#FFE6B8")), "LampShade");
            shade.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            nightLight = new GameObject("NightLight").AddComponent<Light>();
            nightLight.transform.SetParent(dresser, false);
            nightLight.transform.localPosition = new Vector3(0.3f, 2.1f, -0.2f);
            nightLight.type = LightType.Point;
            nightLight.color = Shapes.Hex("#FFC98A");
            nightLight.range = 7;
            nightLight.intensity = 0.4f;

            // Toy blocks stacked near the mat.
            var blockColors = new[] { "#FF9DB5", "#9FD3FF", "#FFE07A", "#A8E6C1" };
            for (int i = 0; i < 4; i++)
            {
                var block = Shapes.RoundedBox(t, new Vector3(2.4f + (i % 2) * 0.42f, 0.2f + (i / 2) * 0.4f, 0.4f + (i / 2) * 0.05f), Vector3.one * 0.38f, Shapes.Mat(Shapes.Hex(blockColors[i]), 0.5f), "Block");
                block.transform.localRotation = Quaternion.Euler(0, i * 17, 0);
            }

            // Round rug and quilted play mat where the baby lies.
            var rug = Shapes.Cylinder(t, new Vector3(0, 0.01f, 0.2f), new Vector3(5.2f, 0.01f, 4.2f), Shapes.Mat(Shapes.Hex("#FFF0D6"), 0.0f), "Rug");
            rug.transform.localScale = new Vector3(5.2f, 0.01f, 4.2f);
            var mat = Shapes.RoundedBox(t, new Vector3(0, 0.06f, 0.2f), new Vector3(2.4f, 0.1f, 1.8f), Shapes.Mat(Shapes.Hex("#CFE8FF"), 0.05f), "PlayMat", false, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                Shapes.RoundedBox(mat.transform, new Vector3(-0.9f + i * 0.6f, 0.055f, 0), new Vector3(0.04f, 0.02f, 1.7f), Shapes.Mat(Shapes.Hex("#B5DAFF"), 0.05f), "Quilt");
            }
            MatCenter = new GameObject("MatCenter").transform;
            MatCenter.SetParent(t, false);
            MatCenter.localPosition = new Vector3(0, 0.11f, 0.2f);

            // Hanging mobile above the mat: stars and a moon that slowly turn.
            mobile = new GameObject("Mobile").transform;
            mobile.SetParent(t, false);
            mobile.localPosition = new Vector3(0, 3.6f, 0.4f);
            Shapes.Cylinder(mobile, new Vector3(0, 0.6f, 0), new Vector3(0.02f, 0.6f, 0.02f), white, "String");
            Shapes.RoundedBox(mobile, Vector3.zero, new Vector3(1.4f, 0.05f, 0.05f), white, "Arm");
            Shapes.RoundedBox(mobile, Vector3.zero, new Vector3(0.05f, 0.05f, 1.4f), white, "Arm2");
            var hanging = new[] { new Vector3(0.68f, 0, 0), new Vector3(-0.68f, 0, 0), new Vector3(0, 0, 0.68f), new Vector3(0, 0, -0.68f) };
            var hangColors = new[] { butter, sky, rose, mint };
            for (int i = 0; i < hanging.Length; i++)
            {
                Shapes.Cylinder(mobile, hanging[i] + Vector3.down * 0.3f, new Vector3(0.01f, 0.3f, 0.01f), white, "Thread");
                Shapes.Ball(mobile, hanging[i] + Vector3.down * 0.68f, 0.26f, hangColors[i], "Charm");
            }

            // Lights: warm sun through the window, a cool fill, and soft ambient.
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(t, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(42, 160, 0);
            sun.color = Shapes.Hex("#FFE4C2");
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(t, false);
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(25, -30, 0);
            fill.color = Shapes.Hex("#D8E4FF");
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            ApplyAmbient(0);

            Motes.Build(t);
        }

        void ApplyAmbient(float n)
        {
            RenderSettings.ambientSkyColor = Color.Lerp(Shapes.Hex("#FFF1E6"), Shapes.Hex("#4B4385"), n);
            RenderSettings.ambientEquatorColor = Color.Lerp(Shapes.Hex("#F4D9E8"), Shapes.Hex("#3A3266"), n);
            RenderSettings.ambientGroundColor = Color.Lerp(Shapes.Hex("#D9B99B"), Shapes.Hex("#231C40"), n);
        }

        /// 0 is a sunny afternoon, 1 is a dim night with only the lamp on.
        public void SetNight(bool on) => targetNight = on ? 1 : 0;
        float targetNight;

        void Update()
        {
            night = Mathf.MoveTowards(night, targetNight, Time.deltaTime * 0.5f);
            sun.intensity = Mathf.Lerp(1.25f, 0.08f, night);
            fill.intensity = Mathf.Lerp(0.35f, 0.12f, night);
            nightLight.intensity = Mathf.Lerp(0.4f, 2.2f, night);
            Shapes.SetColor(windowSky, Color.Lerp(SkyDay, SkyNight, night));
            ApplyAmbient(night);
            mobile.localRotation = Quaternion.Euler(0, Time.time * 9f, Mathf.Sin(Time.time * 0.7f) * 2f);
        }
    }

    /// Floating dust motes in the sunbeam, the small touch that makes a room feel lived in.
    public static class Motes
    {
        public static void Build(Transform parent)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-0.8f, 2.2f, 2.0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 9f;
            main.startSpeed = 0.03f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            main.startColor = new Color(1f, 0.95f, 0.8f, 0.55f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 12;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.5f, 2.5f, 3f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.8f, 0.3f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("PocketPet/Particle") ?? Shapes.Glow(Color.white);
            ps.Play();
        }
    }
}
