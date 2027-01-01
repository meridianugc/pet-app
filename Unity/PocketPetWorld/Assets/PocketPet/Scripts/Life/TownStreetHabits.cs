using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What people hang, screw and string on their own house fronts, which is how you know what city you're in:
    /// air conditioners dripping on the sidewalk, caged windows, dishes, tangled cables, signs out over the street,
    /// a roof over the sidewalk. Only there when you're close, like the rest of a front (FrontParts).
    public partial class Town
    {
        /// Shares are of the windows (0 to 1). Hung: how many fronts carry a sign on end; Cable: how many black cables sag along the front.
        class Habit { public float Air, Dish, Cage, Hung, Wash; public int Cable; public bool Awning; public string[] Galleries; public string[] Words = { }, Hues = { "#C8322E", "#2A5A9E", "#1F6E4A", "#E8A22A" }; }
        static readonly Dictionary<string, Habit> habits = new Dictionary<string, Habit>
        {
            ["bangkok"] = new Habit { Air = 0.6f, Dish = 0.07f, Cage = 0.24f, Hung = 0.6f, Cable = 7, Words = new[] { "GOLD", "DENTIST", "MASSAGE", "HOTEL", "NOODLES", "TAILOR", "24 HOURS", "KARAOKE", "TATTOO", "PHARMACY", "ROOMS", "COFFEE" }, Hues = new[] { "#C8322E", "#F2288E", "#1F6E9E", "#E8A22A", "#2E7A4E", "#6A2E8E" } },
            ["bangkok old"] = new Habit { Air = 0.45f, Dish = 0.08f, Cage = 0.3f, Hung = 0.55f, Cable = 8, Words = new[] { "GOLD", "TEA", "HERBS", "SILVER", "AMULETS", "FLOWERS", "NOODLES", "SHRIMP", "GUESTHOUSE", "FANS" }, Hues = new[] { "#B4202A", "#C8322E", "#E8A22A", "#2E7A4E" } },
            ["rio"] = new Habit { Air = 0.4f, Dish = 0.05f, Cage = 0.06f, Hung = 0.2f, Cable = 3, Words = new[] { "SUCOS", "BOTECO", "HOTEL", "FARMÁCIA", "PADARIA" }, Hues = new[] { "#1F7A4A", "#F2B62A", "#2A5A9E" } },
            ["rio old"] = new Habit { Air = 0.25f, Dish = 0.1f, Cage = 0.1f, Cable = 5, Wash = 0.1f },
            ["cancun"] = new Habit { Air = 0.45f, Dish = 0.05f, Hung = 0.35f, Cable = 2, Words = new[] { "TACOS", "HOTEL", "BUCEO", "FARMACIA", "JUGOS", "CERVEZA" }, Hues = new[] { "#E8288E", "#12A0A8", "#F28A1E", "#5A9E2E" } },
            ["cancun old"] = new Habit { Air = 0.3f, Dish = 0.08f, Cage = 0.14f, Hung = 0.3f, Cable = 4, Words = new[] { "TACOS", "ABARROTES", "PLATA", "NIEVES", "TAMALES" }, Hues = new[] { "#E8288E", "#12A0A8", "#F28A1E" } },
            ["sydney"] = new Habit { Air = 0.14f, Awning = true, Hung = 0.15f, Words = new[] { "PUB", "HOTEL", "CHEMIST" } },
            ["sydney old"] = new Habit { Air = 0.06f, Awning = true, Hung = 0.3f, Words = new[] { "PUB", "HOTEL", "PIES", "ALES" }, Hues = new[] { "#1F5A4A", "#7A2A2A", "#22262A" } },
            ["valletta"] = new Habit { Air = 0.14f, Dish = 0.04f, Galleries = new[] { "#1F6A4A", "#9E2A2A", "#2A5A8E", "#C8A23A", "#3E6E6A", "#7A3A24" } }, ["istanbul old"] = new Habit { Air = 0.1f, Dish = 0.1f, Galleries = new[] { "#7A4A2A", "#8E2E2A", "#3E5E4E" } },
            ["ny brick"] = new Habit { Air = 0.42f, Dish = 0.02f }, ["ny brownstone"] = new Habit { Air = 0.24f }, ["neapolitan"] = new Habit { Air = 0.26f, Dish = 0.07f, Cable = 3 }, ["roman"] = new Habit { Air = 0.07f }, ["milanese"] = new Habit { Air = 0.12f },
            ["barcelona eixample"] = new Habit { Air = 0.16f }, ["barcelona gothic"] = new Habit { Air = 0.14f, Cable = 2 }, ["barcelona fisher"] = new Habit { Air = 0.14f, Dish = 0.08f, Cable = 2 }, ["madrid centro"] = new Habit { Air = 0.16f }, ["madrid latina"] = new Habit { Air = 0.14f, Cable = 2 }, ["sevilla"] = new Habit { Air = 0.26f }, ["sevilla triana"] = new Habit { Air = 0.2f, Cable = 2 },
            ["lisboa alfama"] = new Habit { Air = 0.08f, Dish = 0.1f, Cable = 3 }, ["porto ribeira"] = new Habit { Dish = 0.1f, Cable = 3 }, ["warsaw praga"] = new Habit { Dish = 0.14f }, ["krakow huta"] = new Habit { Dish = 0.12f }, ["kreuzberg"] = new Habit { Dish = 0.12f }, ["bucharest old"] = new Habit { Air = 0.2f, Cable = 4 }, ["bucharest modern"] = new Habit { Air = 0.45f, Dish = 0.05f }, ["belgrade old"] = new Habit { Air = 0.2f, Dish = 0.05f, Cable = 2 }, ["kyiv old"] = new Habit { Air = 0.16f }, ["dubai sand"] = new Habit { Air = 0.3f, Dish = 0.08f },
            ["tirana"] = new Habit { Air = 0.4f, Dish = 0.1f, Cable = 2, Wash = 0.1f }, ["skopje"] = new Habit { Air = 0.3f, Dish = 0.07f }, ["skopje old"] = new Habit { Air = 0.15f, Dish = 0.1f, Cable = 2 },
            ["pristina"] = new Habit { Air = 0.35f, Dish = 0.14f, Cable = 2, Wash = 0.08f }, ["chisinau"] = new Habit { Air = 0.3f, Dish = 0.1f }, ["podgorica"] = new Habit { Air = 0.4f, Dish = 0.08f, Wash = 0.08f },
            ["sarajevo"] = new Habit { Air = 0.12f, Dish = 0.08f }, ["belgrade"] = new Habit { Air = 0.35f, Dish = 0.05f }, ["bucharest"] = new Habit { Air = 0.35f, Dish = 0.04f, Cable = 3 }, ["sofia"] = new Habit { Air = 0.3f, Dish = 0.05f },
            ["kyiv"] = new Habit { Air = 0.3f, Dish = 0.04f }, ["minsk"] = new Habit { Air = 0.16f, Dish = 0.03f }, ["moscow"] = new Habit { Air = 0.2f }, ["nicosia"] = new Habit { Air = 0.35f, Dish = 0.1f, Cable = 2, Wash = 0.1f },
            ["athens"] = new Habit { Air = 0.4f, Dish = 0.06f, Cable = 2 }, ["istanbul"] = new Habit { Air = 0.3f, Dish = 0.14f, Cable = 2, Wash = 0.08f }, ["istanbul balat"] = new Habit { Air = 0.1f, Dish = 0.14f, Cable = 3, Wash = 0.14f }, ["istanbul modern"] = new Habit { Air = 0.4f, Dish = 0.06f },
        };

        /// One window without a balcony: what hangs under it, over it or beside it. True: there's no room left for a flower box.
        static bool HabitWindow(Kit k, EuroLot l, Side e, Material iron, float a, float z, float y, float sill, float head, int row, int dice)
        {
            if (!habits.TryGetValue(l.L.Name, out var b)) return false; float roll = Mathf.Abs(dice * 7919 + row * 31 + l.Seed % 97 * 53) % 1000 / 1000f, mid = (a + z) / 2;
            if (roll < b.Cage) { Cage(k, e, iron, a - 0.12f, z + 0.12f, y + sill - 0.1f, y + Mathf.Min(head, sill + 1.6f) + 0.06f, dice); return true; } roll -= b.Cage;
            if (roll < b.Air) { AirBox(k, e, dice % 3 == 0 ? a + 0.35f : mid, y + sill - 0.62f, dice); return true; } roll -= b.Air;
            if (roll < b.Dish) { Dish(k, e, iron, z + 0.1f, y + sill + 0.35f, dice); return false; } roll -= b.Dish;
            if (roll < b.Wash && row > 0) { Washing(k, e, a - 0.35f, z + 0.35f, y + sill - 0.3f, dice); return true; }
            return false;
        }

        /// A closed balcony of painted wood, all windows, on stone brackets: you see the whole street and nobody sees you.
        static bool HabitGallery(Kit k, EuroLot l, Side e, float a, float z, float y, int row, int dice)
        {
            if (!habits.TryGetValue(l.L.Name, out var b) || b.Galleries == null) return false; if (row > 2) return false; const float Deep = 0.85f; var wood = Pt(b.Galleries[(l.Id + row / 3) % b.Galleries.Length], 0.35f); var light = Pt("#F2EEE2", 0.3f); var glass = Pt("#5E7A86", 0.85f); float x0 = a - 0.3f, x1 = z + 0.3f, lo = y - 0.02f, hi = y + 2.75f, mid = (x0 + x1) / 2, w = x1 - x0;
            void B(Material m, float u0, float u1, float q0, float q1, float o0, float o1) => k.Box(m, e.P((u0 + u1) / 2, (q0 + q1) / 2, (o0 + o1) / 2), V(u1 - u0, q1 - q0, o1 - o0), e.Turn, Vector2.one * 0.5f, true, true);
            B(wood, x0, x1, lo, lo + 1, 0, Deep); B(glass, x0 + 0.05f, x1 - 0.05f, lo + 1, hi - 0.35f, 0, Deep - 0.05f); B(wood, x0, x1, hi - 0.35f, hi, 0, Deep); B(light, x0 - 0.08f, x1 + 0.08f, hi, hi + 0.09f, 0, Deep + 0.1f); B(light, x0 - 0.06f, x1 + 0.06f, lo - 0.1f, lo, 0, Deep + 0.07f);
            int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.55f)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, i / (float)n); B(wood, x - 0.035f, x + 0.035f, lo + 1, hi - 0.35f, Deep - 0.07f, Deep); if (i == n) break; float step = (w - 0.06f) / n; B(light, x + 0.09f, x + step - 0.09f, lo + 0.2f, lo + 0.82f, Deep, Deep + 0.018f); B(wood, x + 0.13f, x + step - 0.13f, lo + 0.25f, lo + 0.77f, Deep + 0.01f, Deep + 0.026f); } B(wood, x0, x1, lo + 1.72f, lo + 1.77f, Deep - 0.06f, Deep - 0.005f);
            foreach (float x in new[] { x0, x1 }) { B(wood, x - 0.02f, x + 0.02f, lo + 1, hi - 0.35f, Deep / 2 - 0.03f, Deep / 2 + 0.03f); } foreach (float x in new[] { x0 + 0.2f, x1 - 0.2f }) { k.Box(light, e.P(x, lo - 0.25f, Deep * 0.36f), V(0.16f, 0.3f, Deep * 0.7f), e.Turn, Vector2.one * 0.5f, true, true); k.Box(light, e.P(x, lo - 0.48f, Deep * 0.18f), V(0.16f, 0.2f, Deep * 0.34f), e.Turn, Vector2.one * 0.5f, true, true); }
            if (dice % 3 == 0) Blooms(k, e.P(mid, lo + 1.02f, Deep - 0.16f), dice); return true;
        }

        /// The outdoor half of an air conditioner on two arms: a grille, a fan, its pipe into the wall and the hose that drips on you.
        static void AirBox(Kit k, Side e, float x, float y, int dice)
        {
            var box = Pt(dice % 4 == 0 ? "#C9C2AE" : "#DEDFDA", 0.35f); var dark = Pt("#4A4F53", 0.4f); var arm = Pt("#8E9296", 0.5f); k.Box(box, e.P(x, y, 0.32f), V(0.82f, 0.56f, 0.32f), e.Turn, Vector2.one * 0.5f, true, true);
            k.Box(dark, e.P(x - 0.12f, y, 0.483f), V(0.5f, 0.48f, 0.01f), e.Turn, Vector2.one * 0.5f); for (int i = 0; i < 4; i++) k.Box(arm, e.P(x - 0.12f, y - 0.17f + i * 0.113f, 0.492f), V(0.5f, 0.018f, 0.01f), e.Turn, Vector2.one * 0.5f); k.Box(arm, e.P(x - 0.12f, y, 0.496f), V(0.1f, 0.1f, 0.012f), e.Turn, Vector2.one * 0.5f);
            foreach (float o in new[] { -0.3f, 0.3f }) { k.Box(arm, e.P(x + o, y - 0.3f, 0.25f), V(0.04f, 0.04f, 0.5f), e.Turn, Vector2.one * 0.5f, true, true); k.Tube(arm, e.P(x + o, y - 0.3f, 0.46f), e.P(x + o, y - 0.58f, 0.01f), 0.014f, 4, false); }
            k.Tube(Pt("#D8D4C6", 0.2f), e.P(x + 0.43f, y + 0.1f, 0.3f), e.P(x + 0.56f, y + 0.34f, 0.02f), 0.032f, 5, false); k.Tube(Pt("#9AA4A8", 0.2f), e.P(x + 0.34f, y - 0.28f, 0.3f), e.P(x + 0.4f, y - 1.05f - dice % 3 * 0.3f, 0.12f), 0.011f, 4, false);
        }

        static void Dish(Kit k, Side e, Material iron, float x, float y, int dice)
        {
            var at = e.P(x, y + 0.25f, 0.5f); var way = (e.Out + e.Right * (dice % 2 == 0 ? 0.5f : -0.4f) + Vector3.up * 0.55f).normalized; k.Tube(iron, e.P(x, y, 0), e.P(x, y, 0.42f), 0.02f, 4, false); k.Tube(iron, e.P(x, y, 0.42f), at - way * 0.05f, 0.02f, 4, false);
            k.Tube(Pt(dice % 3 == 0 ? "#8E9498" : "#E2E3DE", 0.4f), at, at + way * 0.11f, 0.07f, 12, true, 0.36f); var eye = at + way * 0.42f; k.Tube(iron, at - Vector3.up * 0.28f + way * 0.1f, eye, 0.011f, 4, false); k.Tube(Pt("#3A3E42", 0.3f), eye, eye - way * 0.07f, 0.035f, 6);
        }

        /// Bars that stand out from the window far enough for plants, a mop and somebody's shirts, with a tin roof on them.
        static void Cage(Kit k, Side e, Material iron, float a, float z, float y0, float y1, int dice)
        {
            const float Out = 0.55f; var bar = dice % 3 == 0 ? Pt("#E8E6DC", 0.35f) : iron; int n = Mathf.Max(3, Mathf.RoundToInt((z - a) / 0.17f)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(a, z, i / (float)n); k.Tube(bar, e.P(x, y0, Out), e.P(x, y1, Out), 0.01f, 4, false); } foreach (float x in new[] { a, z }) for (int i = 1; i < 3; i++) k.Tube(bar, e.P(x, y0, Out * i / 3), e.P(x, y1, Out * i / 3), 0.01f, 4, false);
            foreach (float y in new[] { y0, (y0 + y1) / 2, y1 }) { k.Box(bar, e.P((a + z) / 2, y, Out), V(z - a, 0.025f, 0.025f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float x in new[] { a, z }) k.Box(bar, e.P(x, y, Out / 2), V(0.025f, 0.025f, Out), e.Turn, Vector2.one * 0.5f, true, true); }
            k.Box(Pt("#7E8488", 0.3f), e.P((a + z) / 2, y0 + 0.01f, Out / 2), V(z - a, 0.02f, Out), e.Turn, Vector2.one * 0.5f, true, true); var tin = Pt(dice % 2 == 0 ? "#4E8A9A" : "#9AA0A0", 0.45f); Vector3 p = e.P(a - 0.1f, y1 + 0.28f, 0), q = e.P(z + 0.1f, y1 + 0.28f, 0), r = e.P(z + 0.1f, y1 + 0.02f, Out + 0.18f), s = e.P(a - 0.1f, y1 + 0.02f, Out + 0.18f); k.Face(tin, s, p, q, r, Vector2.one * 0.5f); k.Face(tin, r, q, p, s, Vector2.one * 0.5f);
            if (dice % 2 == 0) for (int i = 0; i < 3; i++) { var at = e.P(Mathf.Lerp(a + 0.2f, z - 0.2f, i / 2f), y0 + 0.02f, 0.34f); k.Cyl(Pt("#A85A38", 0.15f), at, 0.07f, 0.14f, 7, true, 0.5f, 0.1f); Blooms(k, at + Vector3.up * 0.15f, dice + i); }
            else for (float x = a + 0.15f; x < z - 0.25f; x += 0.36f) k.Box(Sf("weave", new[] { "#F1EDE4", "#C94A3C", "#4A78A8", "#E3C25A", "#D98AA0" }[(dice + (int)(x * 10)) % 5 is var c && c >= 0 ? c : 0]), e.P(x + 0.13f, y1 - 0.34f, 0.32f), V(0.28f, 0.44f, 0.012f), e.Turn, Vector2.one * 0.5f, false);
        }

        /// The whole front: cables along it, a sign on end, the roof over the sidewalk.
        static void HabitFront(Kit k, EuroFace f, EuroLot l, Side e, Material iron, int h)
        {
            if (!habits.TryGetValue(l.L.Name, out var b)) return; h = Mathf.Abs(h); float y0 = l.Y, top = y0 + l.Tall;
            if (b.Cable > 0 && l.Floors > 1)
            {
                // From bracket to bracket, each one with its own idea of straight, and a coil for whoever needs it next.
                var black = Pt("#17191B", 0.25f); int spans = Mathf.Max(1, Mathf.RoundToInt(e.Wide / 8)); float y = y0 + EuroFoot + 0.42f;
                for (int i = 0; i <= spans; i++) { float x = Mathf.Lerp(0.08f, e.Wide - 0.08f, i / (float)spans); k.Box(iron, e.P(x, y, 0.36f), V(0.06f, 0.06f, 0.72f), e.Turn, Vector2.one * 0.5f, true, true); for (int j = 0; j < 3; j++) k.Cyl(Pt("#D8D2C4", 0.5f), e.P(x, y + 0.03f, 0.3f + j * 0.18f), 0.03f, 0.09f, 6); }
                for (int i = 0; i < spans; i++) for (int c = 0; c < b.Cable; c++) { float xa = Mathf.Lerp(0, e.Wide, i / (float)spans), xb = Mathf.Lerp(0, e.Wide, (i + 1f) / spans), sag = 0.1f + (h / 3 + c * 37 + i * 11) % 9 * 0.055f, o = 0.28f + c * 0.06f; var last = e.P(xa, y + 0.08f, o); for (int j = 1; j <= 4; j++) { float t = j / 4f; var at = e.P(Mathf.Lerp(xa, xb, t), y + 0.08f - sag * 4 * t * (1 - t), o + Mathf.Sin(t * 3.1f + c) * 0.03f * (1 - Mathf.Abs(t * 2 - 1))); k.Tube(black, last, at, c % 4 == 0 ? 0.026f : 0.014f, 4, false); last = at; } }
                if (b.Cable > 4 && h % 3 == 0) { var c = e.P(e.Wide * 0.3f, y - 0.25f, 0.5f); for (int r = 0; r < 3; r++) for (int j = 0; j < 10; j++) { float p = j * Mathf.PI / 5, q = (j + 1) * Mathf.PI / 5, w = 0.24f + r * 0.03f; k.Tube(black, c + (e.Right * Mathf.Cos(p) + Vector3.up * Mathf.Sin(p)) * w + e.Out * r * 0.03f, c + (e.Right * Mathf.Cos(q) + Vector3.up * Mathf.Sin(q)) * w + e.Out * r * 0.03f, 0.014f, 4, false); } }
            }
            if (b.Awning && e.Wide > 4)
            {
                // Sydney walks in the shade: a roof over the sidewalk on iron stays, pressed tin underneath, a board along its edge.
                const float Deep = 1.9f; float y = y0 + EuroFoot - 0.32f; var edge = l.L.Shutter(l.Id); var under = Pt("#F2EEE2", 0.3f); k.Box(under, e.P(e.Wide / 2, y, Deep / 2), V(e.Wide - 0.1f, 0.1f, Deep), e.Turn, Vector2.one * 0.5f, true, true); k.Box(edge, e.P(e.Wide / 2, y + 0.06f, Deep), V(e.Wide - 0.06f, 0.44f, 0.07f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float o in new[] { -0.17f, 0.17f }) k.Box(under, e.P(e.Wide / 2, y + 0.06f + o, Deep + 0.04f), V(e.Wide - 0.1f, 0.03f, 0.02f), e.Turn, Vector2.one * 0.5f, true, true);
                int n = Mathf.Max(2, Mathf.RoundToInt(e.Wide / 3.4f)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(0.2f, e.Wide - 0.2f, i / (float)n); k.Tube(iron, e.P(x, y + 0.24f, Deep - 0.1f), e.P(x, y + 1.35f, 0.02f), 0.018f, 5, false); k.Box(iron, e.P(x, y + 1.35f, 0.03f), V(0.14f, 0.14f, 0.04f), e.Turn, Vector2.one * 0.5f, true, true); k.Box(under, e.P(x, y - 0.07f, Deep / 2), V(0.07f, 0.05f, Deep - 0.1f), e.Turn, Vector2.one * 0.5f, true, true); }
            }
            if (b.Words.Length > 0 && l.Floors > 2 && e.Wide > 5 && h / 7 % 100 < b.Hung * 100)
            {
                string word = b.Words[h / 11 % b.Words.Length], hue = b.Hues[h / 5 % b.Hues.Length]; float tall = Mathf.Min(word.Length * 0.62f + 0.5f, l.Tall - EuroFoot - 1.6f), lo = y0 + EuroFoot + 1.05f, x = h % 2 == 0 ? 0.55f : e.Wide - 0.55f, o = b.Awning ? 0.75f : 0.95f; if (tall < 2.2f) return; var board = Pt(hue, 0.4f); var rim = Shapes.Glow(Shapes.Hex(Bright(hue)));
                k.Box(board, e.P(x, lo + tall / 2, o), V(0.2f, tall, 0.9f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float q in new[] { o - 0.43f, o + 0.43f }) k.Box(rim, e.P(x, lo + tall / 2, q), V(0.225f, tall, 0.035f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float y in new[] { lo + 0.3f, lo + tall - 0.3f }) k.Box(iron, e.P(x, y, 0.27f), V(0.07f, 0.07f, 0.54f), e.Turn, Vector2.one * 0.5f, true, true);
                foreach (int side in new[] { -1, 1 }) { var t = new GameObject("Sign on end").transform; t.SetParent(f.Near.transform, false); t.localPosition = e.P(x + side * 0.112f, lo + tall / 2, o); t.localRotation = Quaternion.LookRotation(-e.Right * side) * Quaternion.Euler(0, 0, -90); Letters(t, Vector3.zero, word, Color.white, tall - 0.3f, 0.62f); }
            }
        }
        static string Bright(string hex) { var c = Color.Lerp(Shapes.Hex(hex), Color.white, 0.45f); return "#" + ColorUtility.ToHtmlStringRGB(c); }
    }
}
