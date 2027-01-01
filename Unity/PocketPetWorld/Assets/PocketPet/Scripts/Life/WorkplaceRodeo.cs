using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside the Cowtown Coliseum on a rodeo night: the dirt, the red pipe rails, three chutes with a bull in the middle one, and
    /// the seats full of hats.
    public partial class Workplace
    {
        public const float RodeoW = 52, RodeoD = 42;
        public Vector3 RodeoChute => P(26, 0.03f, 29.4f);
        public Vector3 RodeoMiddle => P(26, 0.03f, 16);
        public Vector3 RodeoRail => P(23.4f, 0, 25.6f);
        Transform chuteGate;
        /// 0 shut, 1 wide open.
        public void SetChute(float open) { if (chuteGate != null) chuteGate.localRotation = Quaternion.Euler(0, open * 115, 0); }

        static Town.RoomLook RodeoLook => new Town.RoomLook { Floor = "concrete", FloorHex = "#9A9083", Wall = "brick", WallHex = "#A8694E", Dado = "boards", DadoHex = "#5A3A28", DadoH = 1.5f, Trim = "#3B2A1E", Frame = "#2A1D16", Ceil = "truss", CeilHex = "#6B5A48", H = 12, Lamp = "bay", LampHex = "#2B2622", Glow = "#FFF0D4", Light = "#FFE4B8", Power = 5.2f, View = null, Shop = false, Decor = Furnish("#7A5236", "#5E2620", "#D9A24A", "#E6D9BE", "#5E2620") };

        IEnumerator RodeoSteps()
        {
            Shell("concrete", "#9A9083", "#8D8478", "#A8694E", "#3B2A1E", null, "#5E2620", 0.6f, false); yield return null;
            var red = Shapes.Mat(Shapes.Hex("#A8322A"), 0.4f); var steel = Surf.Get("brushed", "#9AA1A6", 1); var wood = Surf.Get("timber", "#8A6A4C", 0.7f); var plank = Surf.Get("timber", "#6B4A30", 0.7f); var dirt = Surf.Get("dirt", "#A67F58", 0.5f); var white = Shapes.Mat(Shapes.Hex("#EFE8D8"), 0.2f); var dark = Shapes.Mat(Shapes.Hex("#201B18"), 0.3f);

            // The dirt, raked, with the tracks of the last rider in it.
            var k = new Kit { Chart = true }; k.Ground(dirt, Rect.MinMaxRect(O.x + 8, O.z + 5, O.x + 44, O.z + 31), O.y + 0.02f); var rake = Shapes.Mat(Shapes.Hex("#8E6A48"), 0.05f); for (int i = 0; i < 34; i++) { float x = 9 + i * 1.03f; k.Box(rake, P(x, 0.023f, 16), V(0.05f, 0.006f, 20.5f)); } k.Build(root, "Dirt", false, true); yield return null;

            // The rails: posts every two metres, five pipes, a board at the foot, and a gate in the front one that stands open.
            k = new Kit { Chart = true }; void Rail(float x0, float z0, float x1, float z1)
            {
                var a = P(x0, 0, z0); var b = P(x1, 0, z1); float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 2)); for (int i = 0; i <= n; i++) { var at = Vector3.Lerp(a, b, i / (float)n); k.Tube(red, at, at + Vector3.up * 1.75f, 0.055f, 8); k.Box(steel, at + Vector3.up * 0.02f, V(0.3f, 0.04f, 0.3f)); } foreach (float y in new[] { 0.45f, 0.78f, 1.1f, 1.42f, 1.72f }) k.Tube(red, a + Vector3.up * y, b + Vector3.up * y, 0.032f, 7, false);
                bool along = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); k.Box(plank, (a + b) / 2 + Vector3.up * 0.15f, along ? V(len, 0.28f, 0.6f) : V(0.6f, 0.28f, len)); if (along) BlockArea(x0, z0 - 0.3f, x1, z0 + 0.3f); else BlockArea(x0 - 0.3f, z0, x0 + 0.3f, z1);
            }
            Rail(8.5f, 5.5f, 12, 5.5f); Rail(15, 5.5f, 43.5f, 5.5f); Rail(8.5f, 5.5f, 8.5f, 27.5f); Rail(43.5f, 5.5f, 43.5f, 27.5f); Rail(8.5f, 27.5f, 20, 27.5f); Rail(32, 27.5f, 43.5f, 27.5f); foreach (float x in new[] { 12f, 15 }) { k.Tube(red, P(x, 0, 5.5f), P(x, 3.6f, 5.5f), 0.08f, 10); k.Dome(white, P(x, 3.6f, 5.5f), 0.12f, 0.12f, 12, 4); } k.Box(plank, P(13.5f, 3.3f, 5.5f), V(3, 0.5f, 0.1f)); k.Build(root, "Rails", true, true); Town.Sign(P(13.5f, 3.3f, 5.43f), 180, "RIDERS", "#5E2620", 2.4f, 0.36f, root); yield return null;

            // The chutes: planked stalls with numbers over them, a catwalk behind, and one gate that swings.
            k = new Kit { Chart = true }; for (int i = 0; i <= 3; i++) { float x = 20 + i * 4; for (float z = 27.5f; z < 31.6f; z += 2) k.Box(red, P(x, 1.1f, z), V(0.12f, 2.2f, 0.12f)); for (int b = 0; b < 5; b++) k.Box(plank, P(x, 0.35f + b * 0.42f, 29.5f), V(0.06f, 0.24f, 4)); }
            for (int i = 0; i < 3; i++) { float x = 22 + i * 4; k.Box(red, P(x, 2.55f, 27.5f), V(4, 0.12f, 0.12f)); foreach (int e in new[] { -1, 1 }) k.Box(red, P(x + e * 1.94f, 1.9f, 27.5f), V(0.12f, 1.4f, 0.12f)); k.Box(white, P(x, 2.95f, 27.45f), V(0.9f, 0.66f, 0.06f)); Town.Sign(P(x, 2.95f, 27.40f), 180, (i + 1).ToString(), "#EFE8D8", 0.7f, 0.56f, root); if (i != 1) { for (int b = 0; b < 5; b++) k.Box(red, P(x, 0.35f + b * 0.38f, 27.5f), V(3.8f, 0.07f, 0.07f)); foreach (float e in new[] { -1.2f, 0, 1.2f }) k.Box(red, P(x + e, 1.1f, 27.5f), V(0.07f, 1.6f, 0.07f)); k.Box(plank, P(x, 0.15f, 27.5f), V(3.8f, 0.28f, 0.6f)); } }
            k.Box(plank, P(26, 1.55f, 32), V(12.4f, 0.1f, 1)); foreach (float x in new[] { 20f, 24, 28, 32 }) k.Box(red, P(x, 0.78f, 32.4f), V(0.12f, 1.55f, 0.12f)); foreach (float y in new[] { 2.0f, 2.5f }) k.Tube(red, P(19.8f, y, 32.45f), P(32.2f, y, 32.45f), 0.03f, 7); BlockArea(20, 27.2f, 32, 32.6f); k.Build(root, "Chutes", true, true);
            chuteGate = new GameObject("Chute gate").transform; chuteGate.SetParent(root, false); chuteGate.position = P(24.1f, 0, 27.5f); var g = new Kit { Chart = true }; for (int b = 0; b < 5; b++) g.Box(red, V(1.9f, 0.35f + b * 0.38f, 0), V(3.7f, 0.08f, 0.08f)); foreach (float e in new[] { 0.1f, 1.2f, 2.5f, 3.7f }) g.Box(red, V(e, 1.1f, 0), V(0.08f, 1.7f, 0.08f)); g.Box(white, V(1.9f, 1.3f, -0.06f), V(2.6f, 0.5f, 0.03f)); g.Build(chuteGate, "Gate", true, true); yield return null;

            // Seats up both ends and behind the chutes, and nearly everybody in Fort Worth in them.
            void Stand(float x0, float z0, float x1, float z1, Vector3 up, int rows, int seed)
            {
                k = new Kit { Chart = true }; bool along = Mathf.Abs(up.z) > 0; float len = along ? x1 - x0 : z1 - z0; var crowd = new[] { new Kit(), new Kit(), new Kit() }; var rng = new System.Random(seed); float R() => (float)rng.NextDouble();
                for (int r = 0; r < rows; r++)
                {
                    float d = 0.5f + r, h = 0.5f + r * 0.5f; var mid = along ? P((x0 + x1) / 2, h / 2, up.z > 0 ? z0 + d : z1 - d) : P(up.x > 0 ? x0 + d : x1 - d, h / 2, (z0 + z1) / 2); k.Box(plank, mid, along ? V(len, h, 1) : V(1, h, len)); k.Box(wood, mid + V(0, h / 2 + 0.2f, 0) + up * 0.18f, along ? V(len, 0.07f, 0.4f) : V(0.4f, 0.07f, len)); for (float s = 0.5f; s < len; s += 2.4f) k.Box(dark, mid + V(0, h / 2 + 0.09f, 0) + up * 0.18f + (along ? V(s - len / 2, 0, 0) : V(0, 0, s - len / 2)), V(0.1f, 0.18f, 0.1f));
                    for (float s = 0.5f; s < len - 0.3f; s += 0.72f) { if (R() < 0.14f) continue; var seat = mid + V(0, h / 2 + 0.24f, 0) + up * 0.18f + (along ? V(s - len / 2 + R() * 0.1f, 0, 0) : V(0, 0, s - len / 2 + R() * 0.1f)); Fan(crowd[rng.Next(3)], seat, -up, rng); }
                }
                BlockArea(x0, z0, x1, z1); k.Build(root, "Stand", true, true); for (int i = 0; i < 3; i++) { var t = new GameObject("Crowd").transform; t.SetParent(root, false); crowd[i].Build(t, "Fans", false, true); t.gameObject.AddComponent<CrowdBob>().Beat = i * 0.37f + seed; }
            }
            Stand(46, 5, 51, 29, V(1, 0, 0), 5, 3); yield return null; Stand(1, 9, 6, 29, V(-1, 0, 0), 5, 5); yield return null; Stand(8, 34, 44, 41, V(0, 0, 1), 7, 7); yield return null;

            // Banners, flags of the state, a scoreboard, and hay by the door.
            k = new Kit { Chart = true }; k.Box(dark, P(26, 9.2f, 41.8f), V(12, 2.6f, 0.2f)); k.Box(plank, P(26, 9.2f, 41.72f), V(12.4f, 0.16f, 0.1f)); k.Build(root, "Board", false, true); Town.Sign(P(26, 9.7f, 41.62f), 180, "COWTOWN RODEO", "#201B18", 10, 1.3f, root); Town.Sign(P(26, 8.4f, 41.62f), 180, "EIGHT SECONDS", "#A8322A", 6, 0.8f, root);
            k = new Kit { Chart = true }; for (int i = 0; i < 6; i++) { var hay = P(5.2f + i % 3 * 1.1f, 0.25f + i / 3 * 0.5f, 1.0f); k.Box(Surf.Get("thatch", "#D2B061", 0.6f) ?? wood, hay, V(1.05f, 0.48f, 0.55f)); foreach (int e in new[] { -1, 1 }) k.Box(plank, hay + V(e * 0.28f, 0, 0), V(0.03f, 0.5f, 0.57f)); } BlockArea(4.6f, 0.7f, 8, 1.3f);
            for (int i = 0; i < 9; i++) { float x = 9 + i * 4.25f; for (int s = 0; s < 3; s++) k.Box(s == 0 ? Shapes.Mat(Shapes.Hex("#26415E"), 0.2f) : s == 1 ? white : red, P(x + (s - 1) * 0.5f, 8.2f, 0.12f), V(0.5f, 2.6f, 0.04f)); k.Box(plank, P(x, 9.55f, 0.14f), V(1.7f, 0.08f, 0.08f)); } k.Build(root, "Banners", false, true); Exit.Id = "story-down"; Exit.Title = "The street"; var noise = new GameObject("Noise").transform; noise.SetParent(root, false); noise.position = P(26, 3, 16); noise.gameObject.AddComponent<CrowdSound>(); yield return null;
        }

        /// Somebody in a hat, sitting.
        internal static void Fan(Kit k, Vector3 at, Vector3 face, System.Random rng)
        {
            string[] shirt = { "#B5382E", "#2F5F8A", "#E9E2D0", "#3E5A48", "#C98A3A", "#6B4A7A", "#8FA3AE", "#22252B" }, skin = { "#F0C8A4", "#D9A57C", "#A8714A", "#6E4A32" }, felt = { "#E9E2D0", "#6B4A30", "#22252B", "#C9AE82" }; Material M(string hex) => Shapes.Mat(Shapes.Hex(hex), 0.15f); var s = M(shirt[rng.Next(8)]); var f = M(skin[rng.Next(4)]); var jeans = M(rng.Next(3) == 0 ? "#3A3A40" : "#34506E"); var side = Vector3.Cross(Vector3.up, face);
            k.Tube(s, at, at + Vector3.up * 0.5f, 0.19f, 8, true, 0.14f); k.Dome(f, at + Vector3.up * 0.56f, 0.1f, 0.18f, 8, 4); k.Tube(f, at + Vector3.up * 0.48f, at + Vector3.up * 0.6f, 0.06f, 6, false, 0.1f); foreach (int e in new[] { -1, 1 }) { k.Tube(jeans, at + side * e * 0.1f + Vector3.up * 0.06f, at + side * e * 0.12f + face * 0.42f + Vector3.up * 0.06f, 0.075f, 6); k.Tube(jeans, at + side * e * 0.12f + face * 0.42f + Vector3.up * 0.08f, at + side * e * 0.12f + face * 0.44f - Vector3.up * 0.26f, 0.06f, 6); bool up = rng.Next(5) == 0; var hand = up ? at + side * e * 0.26f + Vector3.up * 0.95f : at + side * e * 0.14f + face * 0.3f + Vector3.up * 0.16f; k.Tube(s, at + side * e * 0.19f + Vector3.up * 0.43f, hand, 0.05f, 6, true, 0.035f); k.Dome(f, hand, 0.045f, 0.05f, 6, 2); }
            if (rng.Next(5) > 0) { var h = M(felt[rng.Next(4)]); k.Tube(h, at + Vector3.up * 0.675f, at + Vector3.up * 0.69f, 0.2f, 12); k.Tube(h, at + Vector3.up * 0.69f, at + Vector3.up * 0.8f, 0.105f, 10, true, 0.08f); } else k.Dome(M(rng.Next(2) == 0 ? "#3A2718" : "#8A6236"), at + Vector3.up * 0.62f, 0.115f, 0.14f, 8, 3);
        }
    }

    /// People in the stands can't keep still, and get up when somebody's on a bull.
    public class CrowdBob : MonoBehaviour
    {
        public static float Wild; public float Beat;
        void Update() { float v = Wild > 0.5f ? Mathf.Abs(Mathf.Sin(Time.time * 6.2f + Beat * 5)) * 0.13f : Mathf.Max(0, Mathf.Sin(Time.time * 1.3f + Beat * 5)) * 0.015f; var p = transform.localPosition; p.y = Mathf.Lerp(p.y, v, 0.3f); transform.localPosition = p; }
    }

    /// The noise of the place, louder when there's something to see.
    public class CrowdSound : MonoBehaviour
    {
        AudioSource s;
        void OnEnable() { if (s == null) { s = gameObject.AddComponent<AudioSource>(); s.clip = Beast.Sound("stands"); s.loop = true; s.volume = 0; s.spatialBlend = 0; } if (s.clip != null) s.Play(); }
        void Update() { var c = Camera.main; bool here = c != null && (c.transform.position - transform.position).sqrMagnitude < 90 * 90; s.volume = Mathf.MoveTowards(s.volume, !here ? 0 : CrowdBob.Wild > 0.5f ? 0.55f : 0.22f, Time.deltaTime * 0.5f); }
    }
}
