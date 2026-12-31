using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The five parts of putting a lost plane right, as bits.
    public static class Mend { public const int Metal = 1, Power = 2, Glass = 4, Cabin = 8, Coat = 16, Whole = 31; }

    /// A plane somebody lost: the same shape Airframe builds for all of them, with what the years did to it. Each part that gets
    /// put right shows: the holes and rust go, the engines come back, then the glass, the cabin, and last of all the paint.
    public partial class Airframe
    {
        bool stripped;                                      // no propeller on the shaft

        static string Mix(string a, string b, float t) => "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(a), Shapes.Hex(b), t));

        /// done: which parts have been put right. wheels: standing on them, or down on its belly.
        public static Transform Lost(Transform on, string name, Vector3 at, Quaternion turn, AirSpec spec, Jet.Livery livery, int done, bool wheels, int seed, string dirt)
        {
            bool Is(int part) => (done & part) != 0; string Old(string hex) => Is(Mend.Coat) ? hex : Is(Mend.Metal) ? Mix(hex, "#9AA38C", 0.86f) : Mix(hex, dirt, 0.52f);
            var worn = new Jet.Livery { Name = Is(Mend.Coat) ? livery.Name : "", Body = Old(livery.Body), Belly = Old(livery.Belly), Tail = Old(livery.Tail), Stripe = Old(livery.Stripe), Engine = Is(Mend.Power) ? Old(livery.Engine) : Mix("#6B4A33", dirt, 0.25f), Text = livery.Text };
            var a = new Airframe(spec, worn); a.Root = new GameObject(name).transform; a.Root.SetParent(on, false); a.Root.localPosition = at; a.Root.localRotation = turn; a.stripped = !Is(Mend.Power);
            coarse = true; host = NewKit(); var k = host;
            try
            {
                a.Colors(); if (!Is(Mend.Metal)) { a.wing = Shapes.Mat(Shapes.Hex(Mix("#C3C8CE", dirt, 0.5f)), 0.15f); a.under = Shapes.Mat(Shapes.Hex(Mix("#8E9298", dirt, 0.5f)), 0.1f); }
                a.Body(k); a.Doors(k); a.Windscreen(k); a.Fairing(k); a.Wings(k); a.Tail(k); if (Is(Mend.Power) || spec.Power == AirSpec.Drive.Nose || spec.Power == AirSpec.Drive.Props) a.Engines(k); if (wheels) a.Gear();
                a.Years(k, done, seed, dirt); k.Build(a.Root, "Airframe", true, true);
            }
            finally { coarse = false; host = null; }
            a.Titles(); return a.Root;
        }

        /// Where she's come down hard: a patch of new metal riveted over each dent, and they stay.
        void Scars(Kit k)
        {
            if (paint.Scars <= 0) return; var rng = new System.Random(S.Id.Length * 31 + 9); var bare = Shapes.Mat(Shapes.Hex("#B9BEC3"), 0.55f); var edge = Shapes.Mat(Shapes.Hex("#6E747B"), 0.3f); float wide = 0.34f + 0.42f * S.U; float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < paint.Scars; i++) { int s = i % 2 == 0 ? -1 : 1; float d = R(S.NoseLen * 1.1f, S.Length - S.TailLen * 0.7f), a = R(104, 128), w = R(0.8f, 1.5f) * wide, h = R(12, 20); Vector2 p0 = new Vector2(d, s * a), p1 = new Vector2(d + 0.06f, s * (a + h)), p2 = new Vector2(d + w, s * (a + h * 0.92f)), p3 = new Vector2(d + w * 0.94f, s * (a + 1)); Patch(k, bare, p0, p1, p2, p3, 0.014f, 3, 2); Line(k, edge, 0.03f, true, p0, p1, p2, p3); }
        }

        void Years(Kit k, int done, int seed, string dirt)
        {
            var rng = new System.Random(seed * 71 + 5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); Material M(string hex, float shine = 0.1f) => Shapes.Mat(Shapes.Hex(hex), shine);
            var rust = M("#7A4A2B"); var deep = M("#5A3320"); var hole = M("#15140F"); var rib = M("#9BA56F", 0.2f); var bare = M("#B7BCC1", 0.6f); var ply = M("#B98F5A"); var tarp = M(new[] { "#2C62A8", "#6E6A4C", "#4A5058", "#B98A4A", "#3E6B4A" }[seed % 5], 0.25f); var rope = M("#D8CFB4"); float U = S.U, from = S.NoseLen * 1.05f, to = S.Length - S.TailLen * 0.55f;
            float wide = 0.55f + 0.75f * U;
            if ((done & Mend.Metal) == 0)
            {
                // Rust in ragged spots, bigger underneath and along the seams, and streaks running down from the windows.
                for (int i = 0; i < 44; i++)
                {
                    int s = rng.Next(2) * 2 - 1; float d = R(from, to), a = R(18, 165), w = R(0.2f, 0.9f) * wide, h = R(5, 21); var m = i % 3 == 0 ? deep : rust;
                    Patch(k, m, new Vector2(d + w * R(0, 0.3f), s * a), new Vector2(d + w * R(0, 0.3f), s * (a + h)), new Vector2(d + w * R(0.7f, 1), s * (a + h * R(0.6f, 1))), new Vector2(d + w * R(0.7f, 1), s * (a + h * R(0, 0.35f))), 0.012f, 2, 2);
                }
                for (float d = S.WindowsFrom + S.Pitch * 0.5f; d < S.WindowsTo; d += S.Pitch * Mathf.Max(1, Mathf.Round(1.1f / S.Pitch))) foreach (int s in new[] { -1, 1 }) { float a = beltLow + 2, w = R(0.03f, 0.07f) * wide; Patch(k, deep, new Vector2(d - w, s * a), new Vector2(d - w * 0.4f, s * (a + R(14, 34))), new Vector2(d + w * 0.4f, s * (a + R(14, 34))), new Vector2(d + w, s * a), 0.011f, 2, 1); }
                // Panels gone: dark inside, with the frame showing.
                for (int i = 0; i < 4; i++)
                {
                    int s = i % 2 * 2 - 1; float d = Mathf.Lerp(from, to, (i + R(0.2f, 0.8f)) / 4), w = R(0.7f, 1.15f) * wide, a = R(92, 112), h = R(18, 28);
                    Patch(k, hole, new Vector2(d, s * a), new Vector2(d, s * (a + h)), new Vector2(d + w, s * (a + h)), new Vector2(d + w, s * a), 0.016f, 3, 2); for (int j = 0; j <= 3; j++) Line(k, rib, 0.045f * wide, false, new Vector2(d + w * j / 3, s * a), new Vector2(d + w * j / 3, s * (a + h))); Line(k, rib, 0.04f * wide, false, new Vector2(d, s * (a + h * 0.5f)), new Vector2(d + w, s * (a + h * 0.5f)));
                }
                for (int i = 0; i < 5; i++) { int s = rng.Next(2) * 2 - 1; float d = R(from, to), a = R(20, 60), w = R(0.4f, 0.9f) * wide, h = R(10, 20); Patch(k, bare, new Vector2(d, s * a), new Vector2(d, s * (a + h)), new Vector2(d + w, s * (a + h)), new Vector2(d + w, s * a), 0.01f, 2, 2); }
                // What blew in and stayed lies along the top.
                var on = M(dirt, 0.05f); for (int i = 0; i < 7; i++) { float d = R(from * 0.7f, to), w = R(0.8f, 2.0f) * wide, h = R(8, 20), c = R(-9, 9); Patch(k, on, new Vector2(d + w * 0.2f, c - h), new Vector2(d, c + h), new Vector2(d + w, c + h * 0.6f), new Vector2(d + w * 0.8f, c - h * 0.8f), 0.02f, 3, 2); }
            }
            else if ((done & Mend.Coat) == 0)
                // New metal, not painted yet: a few panels in another primer.
                for (int i = 0; i < 6; i++) { int s = i % 2 * 2 - 1; float d = R(from, to), a = R(30, 105), w = R(0.7f, 1.2f) * wide, h = R(16, 28); Patch(k, i % 3 == 0 ? bare : M("#B3A06A", 0.2f), new Vector2(d, s * a), new Vector2(d, s * (a + h)), new Vector2(d + w, s * (a + h)), new Vector2(d + w, s * a), 0.01f, 3, 2); }
            if ((done & Mend.Glass) == 0)
            {
                // Boards where the windscreen was, and over half the windows.
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i += 2)
                {
                    if (s > 0 && i == 0) continue; var (l0, h0) = PaneAt(i); var (l1, h1) = PaneAt(i + 1); Vector2 D(Vector2 p) => new Vector2(GlassD(p.x), p.y * s); Patch(k, ply, D(l0), D(l1), D(h1), D(h0), 0.05f, 4, 3); Line(k, deep, 0.03f, false, Vector2.Lerp(D(l0), D(h0), 0.5f), Vector2.Lerp(D(l1), D(h1), 0.5f));
                }
                float up = S.WinTop, low = S.WinLow; for (float d = S.WindowsFrom + S.Pitch * 0.5f; d < S.WindowsTo; d += S.Pitch) foreach (int s in new[] { -1, 1 }) if (rng.Next(100) < 55) { float w = Mathf.Min(S.WinWide * 0.62f, S.Pitch * 0.48f), a0 = AngleAt(S.Mid + up + 0.04f), a1 = AngleAt(S.Mid + low - 0.04f); Patch(k, ply, new Vector2(d - w, s * a0), new Vector2(d - w, s * a1), new Vector2(d + w, s * a1), new Vector2(d + w, s * a0), 0.03f, 2, 1); }
            }
            if ((done & Mend.Cabin) == 0)
            {
                // A tarp tied over the door, so the rain stays out of what's left in there.
                float d = Mathf.Clamp(S.Entry, 0.5f, S.Length), w = 0.72f + 0.38f * U; Patch(k, tarp, new Vector2(d - w, 14), new Vector2(d - w * 0.86f, -112), new Vector2(d + w * 1.12f, -121), new Vector2(d + w * 0.94f, 22), 0.045f, 12, 4);
                foreach (float e in new[] { -0.8f, 0.05f, 0.85f }) Line(k, rope, 0.035f, false, new Vector2(d + e * w, 60), new Vector2(d + e * w * 1.04f, -138));
            }
            if ((done & Mend.Power) == 0 && S.Power != AirSpec.Drive.Nose && S.Power != AirSpec.Drive.Props)
                // The bare mounts the engines hung on.
                foreach (int s in new[] { -1, 1 })
                {
                    bool tail = S.Power == AirSpec.Drive.Tail; var red = M("#C24B2A", 0.3f);
                    if (tail) { Section(S.EngineD + S.EngineLong * 0.45f, out _, out _, out float half); foreach (float z in new[] { 0.25f, 0.6f }) { var p = V(s * half * 0.92f, S.EngineY, S.Z(S.EngineD + S.EngineLong * z)); k.Tube(rib, p, p + V(s * 0.45f * U + s * 0.15f, 0.02f, 0), 0.07f + 0.05f * U, 6); k.Box(red, p + V(s * 0.5f * U + s * 0.15f, 0.02f, 0), V(0.05f, 0.32f, 0.32f), 0, 0.5f, true, true); } }
                    else foreach (float x in S.Engine2X > 0 ? new[] { S.EngineX, S.Engine2X } : new[] { S.EngineX }) { var w = WingAt(x); var le = V(s * x, w.Le.y - 0.12f * U, w.Le.z + 0.15f); k.Tube(rib, le + V(0, 0, -0.9f * U), le + V(0, -0.45f * U, 1.1f * U), 0.13f * U, 6); k.Tube(rib, le + V(0, -0.35f * U, -0.8f * U), le + V(0, -0.45f * U, 1.1f * U), 0.09f * U, 6); k.Box(red, le + V(0, -0.45f * U, 1.15f * U), V(0.5f * U, 0.5f * U, 0.08f), 0, 0.5f, true, true); }
                }
        }
    }
}
