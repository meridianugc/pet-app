using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Malmö: two old squares inside a canal, the brick church, the castle in its moat, the tower that turns a quarter
    /// round on its way up, the beach with its bathhouse on a pier, and the bridge that walks across the sea to Denmark.
    public class Malmo : EuroCity
    {
        public override string Id => "malmo"; public override string Name => "Malmö";
        public override string Language => "Swedish"; public override string Hello => "Hej!"; public override string Thanks => "Tack!";
        public override Vector2 Origin => new Vector2(-3000, -14800);
        public override Rect Ground => Rect.MinMaxRect(-800, -800, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-480, -560, 560, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "scanian"; protected override string Grand => "palace";
        protected override (int, int) Floors(float x, float z) => z < -200 ? (4, 5) : (3, 5);
        protected override string Paving => "#7E7972"; protected override string Grass => "#8AA558"; protected override string Awning => "#2F5D46";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Birch;
        protected override float WaterY(float x, float z) => Sea0;
        const float Sea0 = -2.4f, Shore = -480, CanS = 130, CanN = 144, Beach = -512;
        Material redB, step, copper, sand;

        protected override string[] UpNames => new[] { "Västra Varvsgatan", "Slottsgatan", "Västergatan", "Hjulhamnsgatan", "Södergatan", "Kalendegatan", "Östergatan", "Exercisgatan", "Drottninggatan", "Sallerupsvägen", "Nobelvägen", "Östra Farmvägen" };
        protected override string[] AcrossNames => new[] { "Carlsgatan", "Citadellsvägen", "Stormgatan", "Skeppsbron", "Norra Vallgatan", "Mäster Johansgatan", "Stora Nygatan", "Baltzarsgatan", "Regementsgatan", "Föreningsgatan", "Kaptensgatan", "Bergsgatan", "Ystadsvägen" };

        protected override float Land(float x, float z) => z > -566 || x > -392 ? 0 : -3 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-392, Beach, x)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-566, -590, z));
        protected override Material Cover(float x, float z, float slope) => x < -392 && z < -560 ? sand0 : grass;
        Material sand0 => Surf.Get("sand", "#DCCDA8", 1, true) ?? M("#DCCDA8", 0.05f);

        protected override void Plan()
        {
            Up(-473, 14, -380, 9, -288, 14, -196, 9, -104, 14, -8, 9, 92, 14, 228, 14, 320, 9, 412, 14, 486, 9, 553, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 123, 14, 40, 9, -40, 14, -126, 9, -212, 14, -300, 9, -390, 14, -470, 9, -553, 14);
            Wet(-800, -560, Shore, 872); Wet(-800, -800, Beach, -560); Wet(Shore, CanS, 800, CanN); Wet(-440, -190, -320, -178); Wet(-440, -82, -320, -70); Wet(-440, -178, -428, -82); Wet(-332, -178, -320, -82);
            Take(-97, -33, -12.5f, 35.5f); Take(-191.5f, -121.5f, -111, -47); Take(-3.5f, -33, 85, 35.5f); Take(-466, -205, -295, -47); Take(-466, 252.5f, -295, 434); Take(-466, -383, -295, -219);
            District("Stortorget", -97, -33, -12, 36); District("Lilla Torg", -192, -122, -111, -47); District("Sankt Petri", -4, -33, 85, 36); District("Malmöhus", -466, -205, -295, -47); District("Västra Hamnen", -466, 158, -288, 434); District("Slottsparken", -466, -383, -295, -219); District("Ribersborg", -800, -800, -392, -560); District("Öresund", -800, -560, Shore, 872);
            Sight("Stortorget", -54, -26, 0); Sight("Lilla Torg", -151, -116, 0); Sight("Sankt Petri kyrka", 0, 0, 90); Sight("Malmöhus", -380, -56, 180); Sight("Turning Torso", -380, 256, 0); Sight("Slottsmöllan", -340, -226, 180); Sight("Ribersborg", -430, -600, -90); Sight("Öresund Bridge", -330, -640, 215);
            Road("Limhamnsvägen", Town.WayCountry, 7, true, -288, -556, -288, -640, -190, -700, -190, -794); Road("Yttre Ringvägen", Town.WayCountry, 8, true, 556, -390, 680, -390, 740, -330, 794, -330); Road("Lundavägen", Town.WayCountry, 7, true, 412, 446, 412, 620, 470, 760, 470, 866);
            Paint("#BFD3A2", -466, -383, -295, -219); Paint("#BFD3A2", -466, -205, -295, -47); Paint("#EADFB8", Beach, -800, -392, -560); Paint("#EADFCB", -428, -178, -332, -82, 3);
        }

        protected override IEnumerator Sights()
        {
            redB = EuroTex.Brick("#9A4A34"); step = EuroTex.Stone("#D8CDB6"); copper = Surf.Get("brushed", "#6E9C8A", 0.5f) ?? M("#6E9C8A", 0.35f); sand = sand0;
            Shoreline(); yield return null; Stortorget(); yield return null; LillaTorg(); yield return null; Petri(); yield return null; Castle(); yield return null; Torso(); yield return null; Park(); yield return null; Ribban(); yield return null; yield return Bridge4();
        }

        void Shoreline()
        {
            Sea(Rect.MinMaxRect(-800, -560, Shore, 872), Sea0); Sea(Rect.MinMaxRect(-800, -800, -456, -566), Sea0); Sea(Rect.MinMaxRect(-800, -566, Shore, -560), Sea0); Quay(Shore, -556, 872, -1, Sea0, true, (CanS, CanN), (206, 214)); var b = new List<Rect>(); foreach (var (x, w) in new[] { (-473f, 13f), (-380f, 9f), (-288f, 14f), (-196f, 9f), (-104f, 14f), (-8f, 9f), (92f, 14f), (228f, 14f), (320f, 9f), (412f, 14f), (486f, 9f), (553f, 14f) }) b.Add(Bridge(null, x, w, CanS, CanN, Sea0, 1, "#9A9388")); River(Shore, 800, CanS, CanN, Sea0, b, false);
            for (float x = -455; x < 540; x += 27) { if (b.Exists(r => x > r.xMin - 5 && x < r.xMax + 5)) continue; int i = Mathf.RoundToInt(x / 27); Town.EuroLamp(L, P(x, CanS - 1.5f), 2, 90); if (i % 3 == 0) Smack(x + 9, Sea0, i % 2 == 0 ? 134 : 140, 90, i % 2 == 0 ? "#2F5F7A" : "#F0E6D0", "#8E3A2A"); }
            for (float z = -540; z < 430; z += 24) if (z < CanS - 8 || z > CanN + 8) Town.EuroLamp(L, P(-476.6f, z), 2, 0); Ship(P(-600, Sea0, 60), 4, "#F4F4F0", "#2F7A5A", 74); for (int i = 0; i < 9; i++) { int n = i; Town.EuroThing(L, P(-640 + i * 13 % 130, Sea0 + 0.2f, -420 + i * 90), 6, 12, (k, p) => Town.EuroYacht(k, p, n * 40, true)); }
            // The old lighthouse on the inner pier.
            var kl = K(-496, 210); B(kl, step, -510, -480.4f, Sea0 - 1, 0, 204, 216); L.Dry.Add(L.R(-510, 204, -480, 216)); for (int i = 0; i < 6; i++) kl.Cyl(i % 2 == 0 ? white : M("#C8322E", 0.4f), P(-500, i * 2.6f, 210), 2.6f - i * 0.2f, 2.6f, 14, false, 0.5f, 2.4f - i * 0.2f); kl.Cyl(iron, P(-500, 15.6f, 210), 2.4f, 0.3f, 14); kl.Cyl(warm, P(-500, 15.9f, 210), 1.1f, 2, 10, false); kl.Dome(copper, P(-500, 17.9f, 210), 1.6f, 1.6f, 12, 4); Solid(-502.6f, 207.4f, -497.4f, 212.6f); foreach (float z in new[] { 204.2f, 215.8f }) { foreach (float y in new[] { 0.5f, 1 }) kl.Tube(iron, P(-510, y, z), P(-480, y, z), 0.04f, 5, false); for (float q = -509.8f; q < -480; q += 2) kl.Tube(iron, P(q, 0, z), P(q, 1, z), 0.035f, 5); Solid(-510, z - 0.15f, -480.4f, z + 0.15f); } foreach (float y in new[] { 0.5f, 1 }) kl.Tube(iron, P(-509.8f, y, 204.2f), P(-509.8f, y, 215.8f), 0.04f, 5, false); Solid(-510, 204, -509.6f, 216);
            Stroll(-475, -540, -475, CanS - 4); Stroll(-475, CanN + 4, -475, 430); Stroll(-460, 125, 540, 125);
        }

        void King(Kit k, Vector3 at, float yaw)
        {
            var m = M("#4F6B5C", 0.5f); var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z) * 1.2f; foreach (var (x, z) in new[] { (-0.4f, 1.1f), (0.4f, 1.3f), (-0.4f, -1.2f), (0.4f, -1) }) k.Tube(m, A(x, 0, z), A(x * 0.8f, 1.5f, z * 0.85f), 0.16f, 7, true, 0.24f); k.Tube(m, A(0, 1.75f, -1.3f), A(0, 1.8f, 1.2f), 0.7f, 12); k.Tube(m, A(0, 1.9f, 1.2f), A(0, 3, 2), 0.5f, 9, true, 0.29f); k.Tube(m, A(0, 3, 1.85f), A(0, 2.65f, 2.7f), 0.29f, 8, true, 0.18f); k.Tube(m, A(0, 1.9f, -1.3f), A(0, 0.7f, -1.9f), 0.19f, 6, true, 0.06f); Town.EuroStatue(k, m, A(0, 1.7f, 0), 3.1f, yaw, 2);
        }

        /// The big square: the king on his horse, and the town hall with its Dutch gables and green copper.
        void Stortorget()
        {
            Piazza(-97, -33, -12.5f, 35.5f, 9, "#8A847C", "#C9C2B4"); var k = K(-54, 20); var s = At(-54.7f, 17, 0); s.Box(k, redB, -34, 34, 0, 15, 0, 17); s.Solid(-34, 34, 0, 17); s.Box(k, step, -34.3f, 34.3f, 0, 1, -0.3f, 17.3f); k.Hip(copper, s.W(0, 15, 8.5f), 68, 17, 8, 0, 0.7f);
            for (int f = 0; f < 3; f++) { s.Box(k, step, -34.2f, 34.2f, 5 * f + 4.6f, 5 * f + 5.1f, -0.35f, 0); for (int i = 0; i < 15; i++) { float u = -30.8f + i * 4.4f; if (f == 0 && i == 7) continue; Opening(k, s, u, 5 * f + 1.2f, 1.7f, 3, false, step, dark, 0.25f); } } for (int i = 0; i <= 15; i++) s.Box(k, step, -33 + i * 4.4f - 0.25f, -33 + i * 4.4f + 0.25f, 5, 15, -0.3f, 0); Opening(k, s, 0, 0.2f, 2.8f, 4.2f, false, step, wood, 0.7f);
            foreach (float u in new[] { -22f, 0f, 22f }) { float w = u == 0 ? 6.4f : 4.4f; for (int i = 0; i < 5; i++) s.Box(k, redB, u - w * (1 - i * 0.19f), u + w * (1 - i * 0.19f), 15 + i * 2, 17 + i * 2, -0.2f, 1.2f); for (int i = 0; i < 5; i++) { s.Box(k, step, u - w * (1 - i * 0.19f) - 0.3f, u + w * (1 - i * 0.19f) + 0.3f, 16.7f + i * 2, 17 + i * 2, -0.5f, 1.4f); foreach (int e in new[] { -1, 1 }) k.Cyl(step, s.W(u + e * w * (1 - i * 0.19f), 17 + i * 2, 0.4f), 0.24f, 1, 6, true, 0.5f, 0.05f); } Town.EuroStatue(k, step, s.W(u, 25, 0.4f), 2.4f, 180, (int)u + 30); Opening(k, s, u, 16, 1.6f, 3, false, step, dark, 0.35f); }
            Rows(-88.7f, 17, -20.7f, 34, 15, redB, step, 3, 14, 4.4f); CopperTop(k, copper, s.W(0, 22.4f, 8.5f), 3, 17); K(-54, -6).Block(step, P(-54.7f, 0, -4), new Vector3(3, 4, 6)); King(K(-54, -6), P(-54.7f, 4, -4), 180); Solid(-56.2f, -7, -53.2f, -1); Lamps(-90, -26, -90, 12, 3); Lamps(-19, -26, -19, 12, 3); Benches(-80, -18, -80, 6, 3, 90); Benches(-29, -18, -29, 6, 3, 90); Cafes(-92, -30, -64, -30, 4); Stroll(-70, -30, -70, 14); Stroll(-40, -30, -40, 14); Stroll(-92, 13.5f, -18, 13.5f);
        }

        /// The little square: crooked half-timbered houses round tables under blankets and heaters.
        void LillaTorg()
        {
            Piazza(-191.5f, -121.5f, -111, -47, 8, "#7A746C", "#B9B0A0"); string[] fills = { "#B5543C", "#D9B46A", "#A8462F", "#E3CFA0", "#C97B4F" }; int n = 0; var beam = PocketPet.Look.Wood("#3A2A1E");
            void Timber(float x, float z, float yaw, float w, float d, int floors)
            {
                var s = At(x, z, yaw); var k = K(x, z); var fill = n % 2 == 0 ? EuroTex.Brick(fills[n % 5]) : EuroTex.Stucco(fills[n % 5]); float h = floors * 2.9f; for (int f = 0; f < floors; f++) s.Box(k, fill, -w / 2, w / 2, f * 2.9f, f * 2.9f + 2.9f, -f * 0.25f, d); s.Solid(-w / 2, w / 2, -0.2f, d); k.Gable(roof, fill, s.W(0, h, (d - floors * 0.25f) / 2), w, d + floors * 0.25f, d * 0.55f, s.Yaw, 0.4f, 0.5f);
                foreach (var side in new[] { s, s.In(0, 0, d, 180) }) for (int f = 0; f < floors; f++)
                {
                    float y = f * 2.9f, o = side.Yaw == s.Yaw ? -f * 0.25f : 0; foreach (float yy in new[] { y + 0.05f, y + 2.75f }) side.Box(k, beam, -w / 2, w / 2, yy, yy + 0.2f, o - 0.08f, o); int bays = Mathf.RoundToInt(w / 1.7f); float bw = w / bays; for (int i = 0; i <= bays; i++) side.Box(k, beam, -w / 2 + i * bw - 0.1f, -w / 2 + i * bw + 0.1f, y, y + 2.9f, o - 0.09f, o);
                    for (int i = 0; i < bays; i++) { float u = -w / 2 + (i + 0.5f) * bw; if (f == 0 && i == bays / 2) { side.Box(k, green, u - 0.55f, u + 0.55f, 0.1f, 2.3f, o - 0.1f, o); side.Box(k, warm, u - 0.35f, u + 0.35f, 1.4f, 2, o - 0.13f, o); } else if ((i + f) % 3 != 2) { side.Box(k, white, u - 0.6f, u + 0.6f, y + 0.9f, y + 2.2f, o - 0.1f, o); side.Box(k, i % 4 == 0 ? warm : dark, u - 0.5f, u + 0.5f, y + 1, y + 2.1f, o - 0.13f, o); side.Box(k, white, u - 0.04f, u + 0.04f, y + 1, y + 2.1f, o - 0.16f, o); side.Box(k, white, u - 0.5f, u + 0.5f, y + 1.65f, y + 1.72f, o - 0.16f, o); } else k.Box(beam, side.W(u, y + 1.45f, o - 0.05f), new Vector3(0.18f, 3, 0.08f), Quaternion.Euler(0, side.Yaw, 0) * Quaternion.Euler(0, 0, i % 2 == 0 ? 30 : -30), Vector2.one, true, true); }
                } n++;
            }
            for (int i = 0; i < 5; i++) Timber(-178 + i * 13.6f, -58, 0, 13, 9, 2 + i % 2); for (int i = 0; i < 3; i++) { Timber(-181, -104 + i * 14.4f, -90, 13.6f, 9, 3 - i % 2); Timber(-121.5f, -104 + i * 14.4f, 90, 13.6f, 9, 2 + i % 2); }
            for (int i = 0; i < 4; i++) Cafes(-168, -98 + i * 9, -134, -98 + i * 9, 5, i % 2 == 0 ? "#8E3A32" : "#2F5D46"); Lamps(-173, -112, -129, -112, 4); var kk = K(-151, -112); kk.Cyl(iron, P(-151, 0, -110), 0.5f, 3.4f, 8, true, 0.5f, 0.3f); kk.Dome(warm, P(-151, 3.5f, -110), 0.7f, 1.2f, 10, 4); Solid(-151.6f, -110.6f, -150.4f, -109.4f); Stroll(-171, -104, -131, -104); Stroll(-151, -118, -151, -62); Stroll(-171, -65, -131, -65);
        }

        void Petri()
        {
            Piazza(-3.5f, -33, 85, 35.5f, 10, "#8A847C", "#C9C2B4"); K(40, 28).Ground(lawn, L.R(12, 21, 82, 33), 0.024f, 0.1f); K(40, -28).Ground(lawn, L.R(12, -31, 82, -19), 0.024f, 0.1f); var s = At(10, 1, 90); var k = K(30, 1); Belfry(k, s.In(0, 0, 6), redB, step, 6, 52, 5, true, false); CopperTop(k, copper, s.W(0, 53, 6), 6, 45); Opening(k, s, 0, 0.2f, 3.4f, 6.4f, true, step, wood, 0.6f); Nave(k, s, redB, step, 14.6f, 7.4f, 11, 24, 12, 60, true, 7); var c = s.W(0, 0, 60); k.Cyl(redB, c, 9, 21, 10); k.Cyl(copper, c + Vector3.up * 21, 9.4f, 7, 10, false, 0.5f, 0.3f); s.Solid(-7, 7, 60, 68); s.Solid(-4, 4, 60, 69.2f);
            Trees(Town.EuroPlant.Linden, 11, 18, 27, 34, 27, 50, 27, 66, 27, 18, -25, 34, -25, 50, -25, 66, -25); Benches(26, 22, 58, 22, 3, 180); Lamps(4, -28, 4, 30, 4); Stroll(5.5f, -30, 5.5f, 33); Stroll(12, -17.4f, 80, -17.4f);
        }

        /// Malmöhus: red walls and two fat round gun towers on an island in a moat.
        void Castle()
        {
            K(-380, -200).Ground(lawn, L.R(-466, -205, -295, -192), 0.02f, 0.1f); K(-380, -58).Ground(lawn, L.R(-466, -68, -295, -47), 0.02f, 0.1f); K(-454, -130).Ground(lawn, L.R(-466, -192, -442, -68), 0.02f, 0.1f); K(-306, -130).Ground(lawn, L.R(-318, -192, -295, -68), 0.02f, 0.1f); K(-380, -57).Ground(gravel, L.R(-384, -69, -376, -47), 0.03f, 0.3f);
            // The bridge is on the north side, so the wall there is what's open.
            var island = Rect.MinMaxRect(-428, -178, -332, -82); MoatNorth(Rect.MinMaxRect(-440, -190, -320, -70), island, Sea0, -384, -376); var br = Bridge(null, -380, 8, -82, -70, Sea0, 1, "#9A9388"); K(-380, -130).Ground(cobble, L.R(island.xMin, island.yMin, island.xMax, island.yMax), 0.018f, 0.5f);
            foreach (var (x, z) in new[] { (-418f, -92f), (-342f, -168f) }) { var kt = K(x, z); kt.Cyl(redB, P(x, 0, z), 9.6f, 13, 24, false, 0.5f, 9); kt.Cyl(step, P(x, 13, z), 9.4f, 0.6f, 24); kt.Cyl(roof, P(x, 13.6f, z), 9.8f, 6.6f, 24, false, 0.5f, 0.2f); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; kt.Box(dark, P(x + Mathf.Cos(a) * 9.2f, i % 2 == 0 ? 4 : 9, z + Mathf.Sin(a) * 9.2f), new Vector3(0.5f, 1.2f, 1.8f), -a * Mathf.Rad2Deg); } foreach (var (a, d) in new[] { (9.4f, 4f), (4f, 9.4f), (7f, 7f) }) Solid(x - a, z - d, x + a, z + d); }
            Rows(-416, -166, -354, -154, 11, redB, step, 2, 1, 5.2f); Rows(-416, -166, -404, -104, 11, redB, step, 2, 4, 5.2f); Rows(-376, -106, -344, -94, 11, redB, step, 2, 9, 5.2f);
            var k = K(-380, -130); var s = At(-376, -96, 180); foreach (var (x0, z0, x1, z1) in new[] { (-406f, -106f, -384f, -94f), (-376f, -106f, -344f, -94f), (-416f, -166f, -404f, -104f), (-404f, -166f, -354f, -154f) }) { B(k, redB, x0, x1, 0, 11, z0, z1); Solid(x0, z0, x1, z1); bool ax = x1 - x0 > z1 - z0; k.Gable(roof, redB, P((x0 + x1) / 2, 11, (z0 + z1) / 2), ax ? x1 - x0 : z1 - z0, 12, 7, ax ? 0 : 90, 0.3f); }
            B(k, redB, -384, -376, 5.6f, 15, -106, -94); k.Gable(roof, redB, P(-380, 15, -100), 12, 8, 5, 90, 0.3f); foreach (int e in new[] { -1, 1 }) B(k, step, -380 + e * 4 - 0.4f, -380 + e * 4 + 0.4f, 0, 5.8f, -94.4f, -94); Letters(P(-380, 7.6f, -93.8f), 0, "MALMÖHUS 1434", "#F3EBDA", 6, 0.7f);
            foreach (var (x0, x1) in new[] { (-406f, -385f), (-375f, -345f) }) { var f = At((x0 + x1) / 2, -94, 180); int m = Mathf.RoundToInt((x1 - x0) / 5); for (int i = 0; i < m; i++) foreach (float y in new[] { 1.6f, 6.4f }) Opening(k, f, (i - (m - 1) / 2f) * 5, y, 1.7f, 3, false, step, dark, 0.25f); } { var f = At(-404, -130, -90); for (int i = 0; i < 9; i++) foreach (float y in new[] { 1.6f, 6.4f }) Opening(k, f, (i - 4) * 5, y, 1.7f, 3, false, step, dark, 0.25f); }
            Trees(Town.EuroPlant.Linden, 10, -455, -180, -455, -150, -455, -120, -455, -90, -306, -180, -306, -150, -306, -120, -306, -90, -430, -58, -410, -58, -350, -58, -330, -58); Benches(-420, -63, -400, -63, 2, 0); Benches(-392, -124, -366, -124, 3, 0); Fountain(-378, -134, 3.4f, 0); Lamps(-388, -51, -388, -66, 2); Lamps(-396, -114, -350, -114, 4); Stroll(-378, -50, -378, -112); Stroll(-398, -118, -350, -118); Stroll(-448, -200, -448, -56); Stroll(-311, -200, -311, -56);
        }

        /// A moat whose bridge comes in from the north.
        void MoatNorth(Rect r, Rect island, float level, float a, float b)
        {
            var keep = EuroTex.Stone("#8E8579", 1.1f); void Side(float ax, float az, float bx, float bz) { var k = K((ax + bx) / 2, (az + bz) / 2); k.Face(keep, P(ax, level - 0.5f, az), P(ax, 0, az), P(bx, 0, bz), P(bx, level - 0.5f, bz), Vector2.one * 0.5f); }
            Side(r.xMin, r.yMin, r.xMin, r.yMax); Side(r.xMin, r.yMax, r.xMax, r.yMax); Side(r.xMax, r.yMax, r.xMax, r.yMin); Side(r.xMax, r.yMin, r.xMin, r.yMin); Side(island.xMin, island.yMax, island.xMin, island.yMin); Side(island.xMin, island.yMin, island.xMax, island.yMin); Side(island.xMax, island.yMin, island.xMax, island.yMax); Side(island.xMax, island.yMax, island.xMin, island.yMax);
            foreach (var w in Without(r, new List<Rect> { island })) Sea(w, level); foreach (var (q, o) in new[] { (r, 0.3f), (island, -0.3f) }) { void Curb(float x0, float x1, float z0, float z1) { B(K((x0 + x1) / 2, (z0 + z1) / 2), step, x0, x1, -0.1f, 0.4f, z0, z1); Solid(x0, z0, x1, z1); } Curb(q.xMin - 0.3f + Mathf.Min(0, -o), a, q.yMax + o - 0.3f, q.yMax + o + 0.3f); Curb(b, q.xMax + 0.3f, q.yMax + o - 0.3f, q.yMax + o + 0.3f); Curb(q.xMin - 0.3f, q.xMax + 0.3f, q.yMin - o - 0.3f, q.yMin - o + 0.3f); foreach (float x in new[] { q.xMin - o, q.xMax + o }) Curb(x - 0.3f, x + 0.3f, q.yMin, q.yMax); }
        }

        /// Turning Torso: nine cubes of five floors, each turned a little more than the last, 190 m, with a white steel spine.
        void Torso()
        {
            Piazza(-466, 252.5f, -295, 434, 16, "#9A9894", "#CFCBC2"); var k = K(-380, 330); var at = P(-380, 0, 330); var skin = M("#E9EAEA", 0.45f); var pane = M("#3A4A58", 0.9f); const float half = 12; k.Cyl(water, at, 34, 0.05f, 40); k.Ring(pale, at, 34, 0.4f, 40); k.Cyl(slabs, at, 20, 0.12f, 32);
            for (int f = 0; f < 54; f++) { float y = 4 + f * 3.4f + f / 6 * 0.35f, turn = f * 90f / 54; var q = Quaternion.Euler(0, turn, 0); if (f % 6 == 5) { k.Box(pane, at + Vector3.up * (y + 1.7f), new Vector3(half * 1.7f, 3.4f, half * 1.7f), q, Vector2.one * 0.3f, true, true); continue; } k.Box(skin, at + Vector3.up * (y + 1.7f), new Vector3(half * 2, 3.42f, half * 2), q, Vector2.one * 0.4f, true, true); for (int s = 0; s < 4; s++) { var t = q * Quaternion.Euler(0, s * 90, 0); for (int i = 0; i < 6; i++) k.Box(pane, at + Vector3.up * (y + 1.8f) + t * new Vector3(-9.6f + i * 3.84f, 0, half + 0.01f), new Vector3(2.5f, 1.7f, 0.06f), t, Vector2.one * 0.4f); } if (f % 3 == 0) { var a = at + Vector3.up * y + q * new Vector3(half + 4, 0, -half - 4); var b = at + Vector3.up * (y + 10.4f) + Quaternion.Euler(0, turn + 5, 0) * new Vector3(half + 4, 0, -half - 4); k.Tube(skin, a, b, 0.7f, 8); foreach (var c in new[] { new Vector3(half, 0, -half + 4), new Vector3(half - 4, 0, -half) }) k.Tube(skin, a, at + Vector3.up * (y + 1.7f) + q * c, 0.3f, 6); } }
            B(k, glass, -391, -369, 0.1f, 4.2f, 319, 341); foreach (var (a, d) in new[] { (34.2f, 14f), (14f, 34.2f), (25f, 25f) }) Solid(-380 - a, 330 - d, -380 + a, 330 + d); int n = 0; foreach (var (x, z) in new[] { (-448f, 280f), (-448f, 318f), (-448f, 356f), (-448f, 394f), (-314f, 280f), (-314f, 318f), (-314f, 356f), (-314f, 394f) }) { House(x - 12, z - 14, x + 12, z + 14, "modern", 4 + n % 3, 900 + n * 7, 15, n); n++; }
            K(-380, 408).Ground(lawn, L.R(-426, 384, -334, 430), 0.026f, 0.1f); Trees(Town.EuroPlant.Birch, 9, -416, 392, -404, 420, -390, 396, -374, 422, -360, 394, -344, 416); Lamps(-430, 262, -330, 262, 6); Benches(-424, 380, -336, 380, 5, 180); Stroll(-428, 258, -428, 428); Stroll(-330, 258, -330, 428); Stroll(-460, 268, -300, 268); Letters(P(-380, 4.9f, 318.6f), 180, "TURNING TORSO", "#3A4A58", 12, 0.9f);
        }

        void Park()
        {
            K(-380, -300).Ground(lawn, L.R(-466, -383, -295, -219), 0.02f, 0.1f); foreach (var r in new[] { L.R(-466, -303, -295, -297), L.R(-384, -383, -378, -219) }) K(-380, -300).Ground(gravel, r, 0.028f, 0.3f); Windmill(-340, -256, 180, "#8E4A36", "#3A4A44", 17); var pond = K(-430, -342); pond.Disc(water, P(-430, 0.05f, -342), 22, 32, 0.1f); pond.Ring(pale, P(-430, 0, -342), 22, 0.35f, 32); foreach (var (a, d) in new[] { (22f, 9f), (9f, 22f), (16f, 16f) }) Solid(-430 - a, -342 - d, -430 + a, -342 + d);
            var r2 = new System.Random(5); for (int i = 0; i < 44; i++) { float x = -462 + (float)r2.NextDouble() * 162, z = -380 + (float)r2.NextDouble() * 158; if (Mathf.Abs(z + 300) < 7 || Mathf.Abs(x + 381) < 7 || new Vector2(x + 340, z + 256).magnitude < 19 || new Vector2(x + 430, z + 342).magnitude < 26) continue; Trees(i % 3 == 0 ? Town.EuroPlant.Birch : Town.EuroPlant.Linden, 10, x, z); } Benches(-450, -294.4f, -400, -294.4f, 3, 180); Benches(-362, -305.6f, -310, -305.6f, 3, 0); Lamps(-460, -295, -300, -295, 7); for (int i = 0; i < 9; i++) Town.EuroTree(L, P(-374 + i * 8, -290), Town.EuroPlant.Flowers, 1); Stroll(-462, -300, -298, -300); Stroll(-381, -380, -381, -222);
        }

        /// The long sandy beach, and the green bathhouse out at the end of its pier.
        void Ribban()
        {
            const float pz = -640; var plank = PocketPet.Look.Wood("#A8947A"); L.Dry.Add(L.R(-660, pz - 2.4f, Beach + 4, pz + 2.4f)); L.Dry.Add(L.R(-706, pz - 24, -660, pz + 24)); L.Map.Add((L.R(-660, pz - 2.4f, -404, pz + 2.4f), Shapes.Hex("#F3E9D6"), 3)); L.Map.Add((L.R(-706, pz - 24, -660, pz + 24), Shapes.Hex("#F3E9D6"), 3)); Pier("Ribersborg pier", P(-400, 0.04f, pz), P(-660, 0.04f, pz), 2.4f); Pier("Kallbadhus", P(-659, 0.04f, pz), P(-706, 0.04f, pz), 24);
            for (float x = -660; x < -400; x += 20) { var k = K(x + 10, pz); B(k, plank, x, x + 20, -0.24f, 0.04f, pz - 2.4f, pz + 2.4f); for (float q = x + 1; q < x + 20; q += 5) foreach (int e in new[] { -1, 1 }) { k.Tube(plank, P(q, -4, pz + e * 2.1f), P(q, 1, pz + e * 2.1f), 0.12f, 6); } foreach (int e in new[] { -1, 1 }) foreach (float y in new[] { 0.55f, 1 }) k.Tube(white, P(x, y, pz + e * 2.1f), P(x + 20, y, pz + e * 2.1f), 0.05f, 5, false); } foreach (int e in new[] { -1, 1 }) Solid(-660, pz + e * 2.1f - 0.15f, -402, pz + e * 2.1f + 0.15f);
            var kb = K(-684, pz); var gr = EuroTex.Siding("#5E8A72"); B(kb, plank, -706, -660, -0.3f, 0.04f, pz - 24, pz + 24); foreach (var (x0, z0, x1, z1) in new[] { (-668f, pz - 22, -662f, pz - 3f), (-668f, pz + 3, -662f, pz + 22f), (-704f, pz - 22, -668f, pz - 16f), (-704f, pz + 16, -668f, pz + 22f) }) { B(kb, gr, x0, x1, 0, 3.4f, z0, z1); Solid(x0, z0, x1, z1); bool ax = x1 - x0 > z1 - z0; kb.Gable(lead, gr, P((x0 + x1) / 2, 3.4f, (z0 + z1) / 2), ax ? x1 - x0 : z1 - z0, ax ? z1 - z0 : x1 - x0, 1.6f, ax ? 0 : 90, 0.3f); float len = ax ? x1 - x0 : z1 - z0; for (float q = 1.5f; q < len - 1; q += 2.4f) { if (ax) { float z = z0 < pz ? z1 : z0; B(kb, white, x0 + q - 0.5f, x0 + q + 0.5f, 0.1f, 2.4f, z - 0.05f, z + 0.05f); } else B(kb, white, x0 - 0.05f, x0 + 0.05f, 0.1f, 2.4f, z0 + q - 0.5f, z0 + q + 0.5f); } }
            foreach (float z in new[] { pz - 22, pz + 22f }) { B(kb, gr, -667, -661, 3.4f, 7, Mathf.Min(z, z - Mathf.Sign(z - pz) * 6), Mathf.Max(z, z - Mathf.Sign(z - pz) * 6)); kb.Cyl(copper, P(-664, 7, z - Mathf.Sign(z - pz) * 3), 4.6f, 3.4f, 4, false, 0.5f, 0.1f); } Solid(-706, pz - 24, -705.6f, pz + 24); Solid(-706, pz - 24, -660, pz - 23.6f); Solid(-706, pz + 23.6f, -660, pz + 24); foreach (float y in new[] { 0.55f, 1 }) kb.Tube(white, P(-705.8f, y, pz - 16), P(-705.8f, y, pz + 16), 0.05f, 5, false); Benches(-698, pz - 10, -698, pz + 10, 4, 90); Letters(P(-661.7f, 2.9f, pz + 9), 90, "KALLBADHUS", "#F2F0EA", 9, 0.9f);
            var r = new System.Random(9); string[] suits = { "#C8322E", "#1F5C99", "#E8B93A", "#2F7A55" }; for (int i = 0; i < 22; i++) { float x = -496 + (float)r.NextDouble() * 84, z = -792 + (float)r.NextDouble() * 220; if (Mathf.Abs(z - pz) < 8) continue; var c = G(x, z); K(x, z).Box(M(suits[i % 4], 0.1f), c + Vector3.up * 0.06f, new Vector3(1, 0.03f, 2), i * 30); if (i % 3 == 0) { var k = K(x, z); k.Tube(white, c, c + Vector3.up * 2.3f, 0.04f, 5); k.Cyl(M(suits[(i + 1) % 4], 0.1f), c + Vector3.up * 1.9f, 1.5f, 0.5f, 10, false, 0.5f, 0.05f); } } Trees(Town.EuroPlant.Pine, 7, -384, -590, -380, -620, -386, -668, -378, -690, -386, -712); Lamps(-394, -580, -394, -700, 6); Benches(-397, -590, -397, -690, 5, -90); Stroll(-390, -572, -390, -724); Stroll(-404, pz, -655, pz); Stroll(-440, -575, -440, -630);
        }

        /// The Öresund Bridge: four pylons 200 m tall, cables like harp strings, trains below and cars above.
        IEnumerator Bridge4()
        {
            var con = EuroTex.Stone("#C6C4BE"); var truss = M("#4A5258", 0.4f); const float z = -764, half = 12; float Y(float x) => 22 + 16 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(120, -480, x));
            for (float x = -800; x < 800; x += 40)
            {
                var k = K(x + 20, z); float y0 = Y(x), y1 = Y(x + 40); k.Box(con, P(x + 20, (y0 + y1) / 2 + 9.4f, z), new Vector3(Mathf.Sqrt(1600 + (y1 - y0) * (y1 - y0)), 1.2f, half * 2), Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, 40) * Mathf.Rad2Deg), Vector2.one * 0.3f, true, true); k.Box(con, P(x + 20, (y0 + y1) / 2, z), new Vector3(40.2f, 1, 13), Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, 40) * Mathf.Rad2Deg), Vector2.one * 0.3f, true, true);
                foreach (int e in new[] { -1, 1 }) { Vector3 T(float u, float up) => P(x + u, Mathf.Lerp(y0, y1, u / 40) + up, z + e * 7); k.Tube(truss, T(0, 0.5f), T(20, 9), 0.5f, 5); k.Tube(truss, T(20, 9), T(40, 0.5f), 0.5f, 5); k.Tube(truss, P(x, y0 + 11, z + e * half), P(x + 40, y1 + 11, z + e * half), 0.12f, 4, false); for (int i = 0; i < 4; i++) k.Tube(truss, P(x + i * 10, y0 + 10, z + e * half), P(x + i * 10, y0 + 11, z + e * half), 0.08f, 4, false); }
                if (Mathf.RoundToInt(x / 40) % 3 == 0 && (x < -620 || x > -340)) { float foot = x < Beach ? Sea0 - 1 : 0; foreach (int e in new[] { -1, 1 }) k.Block(con, P(x, foot, z + e * 4.6f), new Vector3(3.4f, y0 - foot, 3)); k.Block(con, P(x, foot, z), new Vector3(5, 1.6f, 15)); if (x >= Beach) Solid(x - 2.5f, z - 7.5f, x + 2.5f, z + 7.5f); }
                yield return null;
            }
            foreach (float x in new[] { -610f, -350f }) foreach (int e in new[] { -1, 1 })
            {
                var k = K(x, z + e * 15); float foot = x < Beach ? Sea0 - 1 : 0; k.Cyl(con, P(x, foot, z + e * 15.5f), 4.6f, 60, 6, false, 0.3f, 3.6f); k.Cyl(con, P(x, foot + 60, z + e * 15.5f), 3.6f, 96, 6, true, 0.3f, 2.2f); k.Box(glow, P(x, foot + 156.6f, z + e * 15.5f), Vector3.one * 0.9f); if (x > Beach) Solid(x - 4.4f, z + e * 15.5f - 4.4f, x + 4.4f, z + e * 15.5f + 4.4f);
                for (int i = 1; i <= 10; i++) foreach (int d in new[] { -1, 1 }) { float u = x + d * i * 12.4f; k.Tube(M("#2B2F33", 0.4f), P(x, foot + 60 + i * 9, z + e * 15.5f), P(u, Y(u) + 10, z + e * half), 0.16f, 4, false); } if (e > 0) K(x, z).Box(con, P(x, Y(x) - 3, z), new Vector3(4, 4, 30), 0, 0.3f, true, true);
            }
        }

        /// The station: cream walls, red stripes, and a clock tower with a copper hat.
        protected override Material HallWall => EuroTex.Brick("#A85A40"); protected override Material HallTrim => EuroTex.Stone("#E3DAC6"); protected override float HallHigh => 14;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            foreach (float y in new[] { 9f, 10.4f, 12.9f }) B(k, HallTrim, x0, x1, y, y + 0.5f, z - 0.2f, z); Windows(k, x0, x1, z, 16, 10.9f, 12.8f, 2.4f); var c = Surf.Get("brushed", "#6E9C8A", 0.5f) ?? M("#6E9C8A", 0.35f); k.Gable(roof, HallWall, P(SX, H, z + 5), 112, 10, 4, 0, 0.6f); float tx = x0 + 10; B(k, HallWall, tx - 5, tx + 5, 9, 32, z - 1.2f, z + 9); foreach (float y in new[] { 15f, 21f, 27f, 32f }) B(k, HallTrim, tx - 5.4f, tx + 5.4f, y, y + 0.6f, z - 1.6f, z + 9.4f); k.Tube(white, P(tx, 24.4f, z - 1.2f), P(tx, 24.4f, z - 1.4f), 2, 24); k.Tube(dark, P(tx, 24.4f, z - 1.5f), P(tx, 25.9f, z - 1.5f), 0.08f, 4); k.Tube(dark, P(tx, 24.4f, z - 1.5f), P(tx + 1, 24.7f, z - 1.5f), 0.08f, 4); CopperTop(k, c, P(tx, 32.6f, z + 3.9f), 5, 18);
            foreach (int e in new[] { -1, 1 }) { float x = SX + e * 17; B(k, HallWall, x - 2, x + 2, 0, 19, z - 1, z + 1); k.Cyl(c, P(x, 19, z), 2.9f, 5, 4, false, 0.5f, 0.05f); Solid(x - 2, z - 1, x + 2, z + 1); } Letters(P(SX, 11.8f, z - 0.4f), 180, "MALMÖ CENTRAL", "#F3EBDA", 22, 1.6f);
        }

        protected override void Spots()
        {
            Counter("fika", -100, -60, "CAFÉ HOLLANDIA", "#F6EBD2", "#5B3A2A"); Counter("meatballs", -200, -60, "FALAFEL NO. 1", "#FFFFFF", "#2F5D46"); Counter("fika", 96, 60, "LILLA KAFFEROSTERIET", "#F6EBD2", "#2E3B47"); Counter("meatballs", -12, -140, "RÅDHUSKÄLLAREN", "#FFFFFF", "#8E2A20"); Counter("fika", -290, 200, "HAMNKAFÉET", "#FFFFFF", "#1F5C99"); Counter("fika", 236, -46, "KONDITORI KATARINA", "#FFFFFF", "#C9643A");
            Doors["home7"] = FrontDoor(-284, 340, Norrhamn.HomeNames[7], "#F2F0EA", "#2B2F36", true); Stroll(-99, -200, -99, 116); Stroll(-460, -34, 540, -34); Stroll(97, -550, 97, 116); Stroll(-283, -550, -283, 430);
        }
    }
}
