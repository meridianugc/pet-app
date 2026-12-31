using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Crane's party on the sand at Paradise Cove ("The Guest List"): a white tent with lights along its eaves, a bar, tall
    /// tables, a rope across the front with two men by it, and guests in white who run when the shooting starts.
    public partial class Life
    {
        readonly List<Avatar> partyGuests = new List<Avatar>(); const float PartyL = 5.2f, PartyD = 3.6f;

        /// Open sand by the cove, big enough for the tent: nothing stands within six metres of it, and it's level.
        Vector3 PartySand()
        {
            var cove = Known("Paradise Cove"); float feet = Abroad.Feet; Abroad.Feet = cove.y;
            for (float r = 12; r < 90; r += 4)
                for (int a = 0; a < 24; a++)
                {
                    var p = Footing(cove + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * r); bool ok = true;
                    for (float x = -7.5f; ok && x <= 7.5f; x += 1.5f) for (float z = -7.5f; ok && z <= 7.5f; z += 1.5f) { var q = p + new Vector3(x, 0, z); ok = Town.Walkable(q) && !Town.OnRoad(q) && !Town.RoomAt(q, out _, out _) && Mathf.Abs(PocketPet.Town.GroundY(q.x, q.z, p.y) - p.y) < 0.3f; }
                    if (ok) { Abroad.Feet = feet; return p; }
                }
            Abroad.Feet = feet; return Spot(cove, 1.6f, false);
        }

        /// The tent and everybody in it. front: the way its open side looks.
        void CraneParty(Vector3 at, float yaw)
        {
            partyGuests.Clear(); var g = Prop("Crane's party", at, yaw); Vector3 P(float x, float y, float z) => new Vector3(x, y, z); var turn = Quaternion.Euler(0, yaw, 0); Vector3 On_(float x, float z) => Footing(at + turn * new Vector3(x, 0, z));
            var k = new Kit { Chart = true }; Material cloth = Shapes.Mat(Shapes.Hex("#F6F3EA"), 0.15f), post = Shapes.Mat(Shapes.Hex("#E9E4D6"), 0.4f), brass = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.7f), rope = Shapes.Mat(Shapes.Hex("#7A1420"), 0.25f), wood = PocketPet.Surf.Get("wood", "#8A6A4A"), glass = Shapes.Mat(Shapes.Hex("#CFE3E6"), 0.9f), bottle = Shapes.Mat(Shapes.Hex("#2F5B3A"), 0.85f), glow = Shapes.Glow(Shapes.Hex("#FFE3B0"));
            void Tri(Vector3 a, Vector3 b, Vector3 c) { Vector2 U(Vector3 q) => new Vector2(q.x, q.z) / 2; k.Tri(cloth, a, b, c, U(a), U(b), U(c)); k.Tri(cloth, a, c, b, U(a), U(c), U(b)); }
            // The roof sags between two peaks and its four eaves.
            const float Eave = 2.75f, Peak = 4.9f; Vector3 Top(float u, float v) { float near = Mathf.Min(1, Mathf.Sqrt(Mathf.Pow((Mathf.Abs(u) - 0.5f) * 1.9f, 2) + v * v)); if (Mathf.Abs(u) < 0.5f) near = Mathf.Max(Mathf.Abs(v), 0.16f * (1 - Mathf.Abs(u) * 2)); near = Mathf.Max(near, Mathf.Max(Mathf.Abs(v), (Mathf.Abs(u) - 0.5f) * 2)); return P(u * PartyL, Eave + (Peak - Eave) * Mathf.Pow(1 - near, 1.45f), v * PartyD); }
            const int N = 16, M = 10; for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { float u0 = -1 + 2f * i / N, u1 = -1 + 2f * (i + 1) / N, v0 = -1 + 2f * j / M, v1 = -1 + 2f * (j + 1) / M; Vector3 a = Top(u0, v0), b = Top(u0, v1), c = Top(u1, v1), d = Top(u1, v0); Tri(a, b, c); Tri(a, c, d); }
            // The scalloped edge, the lights under it, the poles.
            void Edge(Vector3 a, Vector3 b) { int n = Mathf.RoundToInt((b - a).magnitude / 0.65f); for (int i = 0; i < n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n), q = Vector3.Lerp(a, b, (i + 1f) / n), m = (p + q) / 2; var down = Vector3.down; Tri(p, q, q + down * 0.2f); Tri(p, q + down * 0.2f, p + down * 0.2f); Tri(p + down * 0.2f, q + down * 0.2f, m + down * 0.36f); k.Dome(glow, m + down * 0.46f, 0.045f, 0.08f, 6, 2); } }
            Vector3 c0 = P(-PartyL, Eave, -PartyD), c1 = P(PartyL, Eave, -PartyD), c2 = P(PartyL, Eave, PartyD), c3 = P(-PartyL, Eave, PartyD); Edge(c0, c1); Edge(c1, c2); Edge(c2, c3); Edge(c3, c0);
            foreach (float x in new[] { -PartyL, 0, PartyL }) foreach (int e in new[] { -1, 1 }) k.Cyl(post, P(x, 0, e * PartyD), 0.055f, Eave, 10); foreach (int e in new[] { -1, 1 }) { k.Cyl(post, P(e * PartyL / 2, 0, 0), 0.07f, Peak - 0.05f, 10); k.Cyl(brass, P(e * PartyL / 2, Peak - 0.05f, 0), 0.05f, 0.5f, 8, true, 0.5f, 0.01f); }
            // The back wall in soft folds, the bar in front of it.
            for (int i = 0; i < 26; i++) { float x0 = -PartyL + i * PartyL / 13, x1 = x0 + PartyL / 13, z0 = -PartyD + (i % 2 == 0 ? 0.03f : 0.13f), z1 = -PartyD + (i % 2 == 0 ? 0.13f : 0.03f); Tri(P(x0, 0, z0), P(x0, Eave, z0), P(x1, Eave, z1)); Tri(P(x0, 0, z0), P(x1, Eave, z1), P(x1, 0, z1)); }
            k.Box(wood, P(0, 0.52f, -PartyD + 1.35f), P(4.4f, 1.04f, 0.6f)); k.Box(cloth, P(0, 1.07f, -PartyD + 1.35f), P(4.7f, 0.05f, 0.8f), 0, 0.5f, true, true);
            for (int i = 0; i < 9; i++) { float x = -1.9f + i * 0.47f; if (i % 3 == 0) { k.Cyl(bottle, P(x, 1.095f, -PartyD + 1.3f), 0.045f, 0.2f, 10); k.Cyl(bottle, P(x, 1.295f, -PartyD + 1.3f), 0.018f, 0.1f, 8); } else Flute(P(x, 1.095f, -PartyD + 1.45f)); }
            void Flute(Vector3 p) { k.Cyl(glass, p, 0.026f, 0.008f, 8); k.Cyl(glass, p, 0.005f, 0.09f, 5); k.Cyl(glass, p + Vector3.up * 0.09f, 0.014f, 0.11f, 8, true, 0.5f, 0.026f); }
            foreach (var (x, z) in new[] { (-3.4f, 0.4f), (0.1f, 0.9f), (3.4f, 0.2f) }) { k.Cyl(post, P(x, 0, z), 0.24f, 0.03f, 14); k.Cyl(post, P(x, 0, z), 0.035f, 1.08f, 8); k.Cyl(cloth, P(x, 1.08f, z), 0.38f, 0.035f, 18); k.Cyl(cloth, P(x, 0.5f, z), 0.2f, 0.58f, 14, false, 0.5f, 0.38f); Flute(P(x + 0.18f, 1.115f, z + 0.08f)); Flute(P(x - 0.12f, 1.115f, z + 0.16f)); k.Dome(glow, P(x, 1.115f, z - 0.1f), 0.04f, 0.09f, 8, 3); }
            // The rope across the front, open in the middle.
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { var p = P(e * (1.1f + i * 1.9f), 0, PartyD + 1.7f); k.Cyl(brass, p, 0.16f, 0.03f, 14); k.Cyl(brass, p, 0.03f, 0.95f, 8); k.Dome(brass, p + Vector3.up * 0.95f, 0.05f, 0.07f, 8, 3); if (i == 2) continue; var was = p + Vector3.up * 0.88f; for (int j = 1; j <= 6; j++) { float t = j / 6f; var q = p + P(e * 1.9f * t, 0.88f - 0.24f * 4 * t * (1 - t), 0); k.Tube(rope, was, q, 0.022f, 6, false); was = q; } } }
            k.Build(g.transform, "Tent", true, true);
            // Guests in white, in twos and threes round the tables.
            var spots = new[] { (-3.9f, 1.2f), (-2.8f, 1.1f), (-0.5f, 1.7f), (0.8f, 1.6f), (2.8f, 0.9f), (4.0f, 0.9f), (1.4f, -1.2f), (-1.2f, -1.3f) }; var faces = new[] { (-3.4f, 0.4f), (-3.4f, 0.4f), (0.1f, 0.9f), (0.1f, 0.9f), (3.4f, 0.2f), (3.4f, 0.2f), (0f, -2.3f), (0f, -2.3f) };
            for (int i = 0; i < spots.Length; i++) { var b = Avatar.Bodies[(i * 3 + 2) % Avatar.Bodies.Length]; var a = Mine_(Avatar.Spawn(Town.transform, b.model, (i * 5 + 1) % 6, i % 6, 0, 0, "Guest")); var p = On_(spots[i].Item1, spots[i].Item2); a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Yaw(p, On_(faces[i].Item1, faces[i].Item2)), 0)); a.Play("idle", false, true); HandsOf(a).Set(i % 3 == 0 ? PocketPet.Gesture.Kind.Talk : i % 3 == 1 ? PocketPet.Gesture.Kind.None : PocketPet.Gesture.Kind.Arms); partyGuests.Add(a); }
        }

        /// Shots, or the first man through the rope: everybody in white is off down the beach.
        void PartyRuns(Vector3 at)
        {
            int i = 0; foreach (var a in partyGuests) { if (a == null) continue; HandsOf(a).Set(PocketPet.Gesture.Kind.None); var away = Flat(a.transform.position - MePos); if (away.magnitude < 1) away = Vector3.forward; storyWalk.Add(Stroll(a, Spot(a.transform.position + Quaternion.Euler(0, (i++ % 5 - 2) * 16, 0) * away.normalized * 60, 0.5f), 4.2f)); } partyGuests.Clear();
        }
    }
}
