using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The crawl between the Lost Machine and the Back Rooms: a tin duct you go through on your hands and knees.
    public partial class Workplace
    {
        /// Where the crawl starts in the Lost Machine, on the west wall.
        public const float LostVentZ = 29.5f;

        IEnumerator VentSteps()
        {
            entryAt = P(4, 0, 40); const float every = 4, half = 24; var tin = Surf.Get("brushed", "#9BA2A8", 1.2f); var seam = Shapes.Mat(Shapes.Hex("#5E656C"), 0.6f); var dust = Shapes.Mat(Shapes.Hex("#6B665C"), 0.05f); var dark = Shapes.Mat(Shapes.Hex("#0D0E10"), 0.2f); var light = Shapes.Glow(Shapes.Hex("#FFE9A8"));
            var k = new Kit();
            for (float z = -half - every; z < half; z += every)
            {
                foreach (var s in new[] { -0.58f, 0.58f }) k.Box(tin, V(s, 0.5f, z + every / 2), V(0.04f, 1.04f, every), 0, 0.5f); k.Box(tin, V(0, 1.03f, z + every / 2), V(1.2f, 0.04f, every), 0, 0.5f, true, true); k.Box(tin, V(0, -0.02f, z + every / 2), V(1.2f, 0.04f, every), 0, 0.5f); k.Box(dust, V(0.06f, 0.002f, z + every / 2), V(0.5f, 0.004f, every), 0, 0.5f);
                // A folded seam every two meters, rivets, and a slot of yellow light from whatever's under you.
                for (int i = 0; i < 2; i++) { float zz = z + i * 2; foreach (var s in new[] { -0.55f, 0.55f }) k.Box(seam, V(s, 0.5f, zz), V(0.03f, 1.02f, 0.05f), 0, 0.5f); k.Box(seam, V(0, 1.0f, zz), V(1.12f, 0.03f, 0.05f), 0, 0.5f, true, true); k.Box(seam, V(0, 0.008f, zz), V(1.12f, 0.016f, 0.05f), 0, 0.5f); for (int j = 0; j < 5; j++) foreach (var s in new[] { -0.553f, 0.553f }) k.Dome(seam, V(s, 0.12f + j * 0.19f, zz + 0.06f), 0.009f, 0.01f, 6, 2); }
                for (int i = 0; i < 6; i++) { k.Box(light, V(0.57f * 0.98f, 0.36f + i * 0.045f, z + 3), V(0.012f, 0.016f, 0.5f), 0, 0.5f, true, true); k.Box(dark, V(0.555f, 0.382f + i * 0.045f, z + 3), V(0.02f, 0.012f, 0.54f), 0, 0.5f, true, true); }
                Lizard(k, seam, V(-0.556f, 0.55f, z + 1.1f), Quaternion.Euler(0, 270, 0) * Quaternion.Euler(0, 0, 90), 0.3f);
            }
            yield return null; var go = k.Build(root, "Duct", false); go.transform.position = P(4, 0, 40); ShaftBand = go.transform; BandEvery = every; bandHome = ShaftBand.localPosition; bandDir = Vector3.back; yield return null;
            k = new Kit(); foreach (var z in new[] { half - 1.5f, -half + 1.5f }) k.Box(dark, P(4, 0.5f, 40 + z), V(1.2f, 1.1f, 0.05f), 0, 0.5f); k.Build(root, "Ends", false);
            UnderLamp(4, 0.75f, 41.2f, "#FFE3B0", 5, 0.7f);
        }

        /// A square hole in a wall with its cover hanging by one screw. yaw is the way it faces; at is on the floor.
        void VentMouth(Kit k, Vector3 at, float yaw, Material steel)
        {
            var r = Quaternion.Euler(0, yaw, 0); var dark = Shapes.Mat(Shapes.Hex("#0B0C0D"), 0.1f); var c = O + at; k.Box(dark, c + r * V(0, 0.62f, 0.02f), V(1.02f, 0.92f, 0.03f), yaw, 0.5f, true, true);
            foreach (var s in new[] { -0.55f, 0.55f }) k.Box(steel, c + r * V(s, 0.62f, 0.05f), V(0.1f, 1.08f, 0.1f), yaw, 0.5f, true, true); foreach (var y in new[] { 0.12f, 1.12f }) k.Box(steel, c + r * V(0, y, 0.05f), V(1.2f, 0.1f, 0.1f), yaw, 0.5f, true, true);
            var hang = r * Quaternion.Euler(0, 0, -38); var pin = c + r * V(0.52f, 1.1f, 0.12f); foreach (var y in new[] { 0.0f, 0.96f }) k.Box(steel, pin + hang * V(0.5f, -y, 0), V(1.06f, 0.06f, 0.03f), hang, Vector2.one, true, true); foreach (var x in new[] { 0.0f, 1.0f }) k.Box(steel, pin + hang * V(x, -0.48f, 0), V(0.06f, 1.0f, 0.03f), hang, Vector2.one, true, true); for (int i = 1; i < 9; i++) k.Box(steel, pin + hang * V(0.5f, -i * 0.107f, 0), V(1.0f, 0.03f, 0.02f), hang, Vector2.one, true, true);
        }

        /// Water finding its way down the stairs: a sheet over every step, and streaks on the walls.
        void Flooded(Kit k)
        {
            var wet = Shapes.Mat(Shapes.Hex("#3E5A58"), 0.96f); var foam = Shapes.Mat(Shapes.Hex("#A9C2BC"), 0.7f); var slime = Shapes.Mat(Shapes.Hex("#3F5232"), 0.7f); float run = FlightRun / FlightSteps, drop = FlightDrop / FlightSteps;
            for (int n = -4; n < 8; n++)
            {
                var way = SpiralWay[((n % 4) + 4) % 4]; var side = Way.Right(way); var from = Corner(n); float y0 = -n * FlightDrop, yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; Vector3 Q(float s, float y, float d) => from + side * s + way * d + Vector3.up * (y0 + y);
                for (int i = 0; i < FlightSteps; i++) { float y = -(i + 1) * drop, w = 0.8f + (i * 7 + 28) % 5 * 0.09f, o = -0.24f + (i * 3 + 28) % 4 * 0.05f; k.Box(wet, Q(o, y + 0.012f, FlightWide / 2 + (i + 0.5f) * run), V(w, 0.008f, run), yaw, 0.5f); k.Box(wet, Q(o, y + drop / 2, FlightWide / 2 + i * run + 0.006f), V(w * 0.9f, drop, 0.012f), yaw, 0.5f); k.Box(foam, Q(o, y + 0.017f, FlightWide / 2 + i * run + 0.05f), V(w * 0.85f, 0.004f, 0.035f), yaw, 0.5f); }
                k.Box(wet, Q(0, -FlightDrop + 0.012f, FlightTurn), V(FlightWide, 0.01f, FlightWide), yaw, 0.5f); 
                // Where it has run down the wall for years: narrow streaks, each its own length.
                for (int i = 0; i < 16; i++) { float d = FlightWide / 2 + 0.15f + i * 0.27f, len = 0.35f + (i * 37 + n * 13 + 60) % 11 * 0.13f, top = 1.95f - FlightDrop * Mathf.Clamp01((d - FlightWide / 2) / FlightRun) + (i * 5 + 20) % 4 * 0.11f; k.Box(i % 3 == 0 ? wet : slime, Q(-FlightWide / 2 + 0.006f, top - len / 2, d), V(0.006f, len, 0.025f + (i * 11 + 44) % 5 * 0.012f), yaw, 0.5f); }
            }
        }
    }
}
