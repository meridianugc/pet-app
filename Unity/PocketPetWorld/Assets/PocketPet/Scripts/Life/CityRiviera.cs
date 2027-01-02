using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Riviera: Nice with its long promenade, its pebble beach, the old town and the castle hill; the road along the
    /// sea to Monaco (CityMonaco.cs) with its harbor, its rock and the streets they race through; and a wine château in the
    /// hills behind the airport.
    public partial class Riviera : EuroCity
    {
        public override string Id => "riviera"; public override string Name => "Nice";
        public override string Language => "French"; public override string Hello => "Bonjour !"; public override string Thanks => "Merci !";
        public override Vector2 Origin => new Vector2(-6000, -15400);
        public override Rect Ground => Rect.MinMaxRect(-2800, -800, 1400, 872);
        protected override Rect City => Rect.MinMaxRect(-1000, -400, 40, 448);
        protected override float SX => -480; protected override float SZ => 272;
        protected override Vector2? AirAt => new Vector2(400, 700); protected override string RentSign => "LOCATION"; protected override string AirPaint => "#1F6FA8";
        protected override string Look => "riviera"; protected override string Grand => "haussmann";
        static bool OldTown(float x, float z) => x > -243 && z < 10;
        protected override string LookAt(float x, float z) => z < -300 && !OldTown(x, z) ? "haussmann" : Look;
        protected override (int, int) Floors(float x, float z) => OldTown(x, z) ? (4, 5) : (4, 6);
        protected override string Paving => "#8A8378"; protected override string Grass => "#A6A868"; protected override string Awning => "#1F6FA8";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Oleander; protected override Town.EuroPlant YardTree => Town.EuroPlant.Lemon;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress, Town.EuroPlant.Oleander);
        protected override string TicketSign => "BILLETS"; protected override string CafeSign => "CAFÉ";
        protected override string[] Posters => new[] { "PARIS", "MONACO", "MILANO", "MARSEILLE", "CANNES", "AVIGNON", "ROMA", "CHAMONIX" };
        protected override float WaterY(float x, float z) => Sea0;
        const float Sea0 = -1.3f, Shore = -424, AirShore = -720, AirEast = -1032;
        Material sand, ash, rock, cream;

        protected override string[] UpNames => new[] { "Avenue de la Californie", "Rue de Rivoli", "Boulevard Gambetta", "Rue du Congrès", "Rue Meyerbeer", "Avenue Durante", "Rue d'Angleterre", "Rue Masséna", "Avenue Jean Médecin", "Rue Droite", "Rue de la Préfecture", "Rue Rossetti", "Rue Ségurane" };
        protected override string[] AcrossNames => new[] { "Rue Vernier", "Rue Trachel", "Rue de Dijon", "Avenue Thiers", "Rue de la Buffa", "Boulevard Victor Hugo", "Rue Pastorelli", "Rue de l'Hôtel des Postes", "Rue de France", "Rue Saint-François de Paule", "Promenade des Anglais" };

        static float Up01(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        // The castle hill at the end of Nice's bay.
        const float CastX = 142, CastZ = -276, CastH = 52;

        protected override float Land(float x, float z)
        {
            // The pebbles slope into the water.
            if (z < -400) return x > AirEast && x < 40 ? -Mathf.InverseLerp(-408, Shore, z) * 1.7f : x > 440 && x < 640 ? Monaco(x, z) : 0;
            if (x < -1000)      // the hills with the vines, behind the airport
            {
                float edge = Up01(-160, 120, z) * (1 - Up01(-1160, -1020, x)); return edge * (26 + 16 * Mathf.Sin(x * 0.0061f + 0.8f) * Mathf.Cos(z * 0.0072f) + 30 * Up01(260, 860, z));
            }
            float hills = 0; if (z > 456) hills = 56 * Up01(460, 860, z) * Up01(-1000, -900, x) * (1 - Up01(-700, -640, x) * (1 - Up01(-320, -260, x)));
            if (x < 40) return hills;
            float d = new Vector2((x - CastX) * 1.15f, z - CastZ).magnitude, castle = CastH * (1 - Up01(24, 112, d)); return Mathf.Max(Mathf.Max(castle, hills), x > 240 ? Monaco(x, z) : 0);
        }
        protected override Material Cover(float x, float z, float slope) => slope > 0.75f ? rock : z < -400 && x < 40 && x > AirEast ? gravel : grass;

        protected override void Plan()
        {
            rock = Surf.Get("ashlar", "#B7A688", 0.4f) ?? EuroTex.Stone("#B7A688", 2);
            Up(-993, 14, -900, 9, -810, 14, -716, 9, -632, 9, -548, 14, -412, 14, -330, 9, -250, 14, -170, 7, -110, 7, -50, 7, 33, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 84, 9, 10, 14, -70, 9, -150, 9, -230, 9, -300, 9, -386, 20);
            Wet(-2800, -800, AirEast, AirShore); Wet(AirEast, -800, 1400, Shore); Wet(HarW, Shore, HarE, HarN);
            Take(-325.5f, -145.5f, -257, -74.5f); Take(-325.5f, -225.5f, -257, -154.5f); Take(-166.5f, -295.5f, -53.5f, -234.5f); Take(-803, -376, -720.5f, -304.5f); Take(-803, 88.5f, -720.5f, 144);
            District("Vieux-Nice", -243, -376, 26, 3); District("Promenade des Anglais", -1000, -440, 26, -376); District("Place Masséna", -326, -146, -257, -74); District("Promenade du Paillon", -326, -226, -257, -154); District("Cours Saleya", -167, -296, -53, -234); District("Colline du Château", 46, -400, 240, -160); District("Cimiez", -700, 460, 240, 872); District("Bellet", -2700, 0, -1040, 872); District("Villefranche-sur-Mer", 244, -424, 440, 60); PlanMonaco();
            Sight("Promenade des Anglais", -560, -398, -65); Sight("Hôtel Negresco", -762, -392, 0); Sight("Place Masséna", -291, -96, 180); Sight("Cours Saleya", -160, -265, 90); Sight("Colline du Château", 118, -290, -110); Sight("Cathédrale russe", -762, 86, 0); Sight("Château de Bellet", ChatX - 6, ChatZ - 52, 0);
            Road("Quai des États-Unis", Town.WayCountry, 9, true, 38, -386, 60, -404, 240, -408, 400, -404, 434, -340, 446, -236, 480, -186); Road("Montée du Château", Town.WayCountry, 6, true, 38, -230, 70, -200, 130, -176, 196, -196, 214, -262, 186, -318, 140, -316, 112, -286); Road("Route de l'Aéroport", Town.WayCountry, 9, true, -1484, -300, -1240, -300, -1080, -340, -1000, -386);
            Road("Chemin de Bellet", Town.WayCountry, 6, true, -1240, -300, -1256, -150, -1370, -20, -1500, 40, ChatX + 60, ChatZ - 40, ChatX, ChatZ - 44); Road("Route de Saint-Paul", Town.WayCountry, 7, true, -1500, 40, -1420, 220, -1300, 430, -1240, 640, -1250, 866); Road("Avenue de Cimiez", Town.WayCountry, 8, true, -810, 446, -810, 560, -860, 700, -850, 866);
            Paint("#BFD3A2", -325.5f, -225.5f, -257, -154.5f); Paint("#C9D7A0", 60, -370, 226, -180); Paint("#EFE2C2", -1000, -424, 40, -400); Paint("#CBBFA0", ChatX - 260, ChatZ - 40, ChatX + 260, ChatZ + 260);
        }

        protected override IEnumerator Sights()
        {
            sand = EuroTex.Stone("#E6DCC4"); ash = EuroTex.Stone("#CFC4AC"); cream = EuroTex.Stucco("#F4EBDA"); water = EuroTex.Water("#2F86A0"); Bay(); yield return null; Promenade(); yield return null; Negresco(); yield return null; Massena(); yield return null; Saleya(); yield return null; Castle(); yield return null; Russian(); yield return null; Villefranche(); yield return null; yield return Chateau(); yield return null; yield return MonacoBuild();
            Grove(-1900, 300, 0, 760, 120, 7, Town.EuroPlant.Olive, Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress); Grove(-500, 660, 0, 520, 70, 8, Town.EuroPlant.Umbrella, Town.EuroPlant.Olive); yield return null;
        }

        /// A wall down into the water from a to b, the water on its right-hand side as you go, with a rail on top.
        void Wall(float ax, float az, float bx, float bz, bool rail = true, params float[] gaps)
        {
            var m = EuroTex.Stone("#A79F8E"); var cope = EuroTex.Stone("#D2C9B6"); Vector3 a = P(ax, 0, az), b = P(bx, 0, bz), d = (b - a).normalized, side = new Vector3(d.z, 0, -d.x); float len = (b - a).magnitude; for (float s = 0; s < len - 0.1f; s += 50)
            {
                float e = Mathf.Min(len, s + 50); Vector3 p = a + d * s, q = a + d * e, mid = (p + q) / 2; var k = K(mid.x - L.Origin.x, mid.z - L.Origin.y); var deep = Vector3.down * 4; k.Face(m, p + deep, p, q, q + deep, Vector2.one * 0.5f); k.Box(cope, mid - side * 0.1f + Vector3.up * 0.02f, new Vector3(0.9f, 0.16f, e - s), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true);
            }
            // The rail, open where a jetty 6 m wide starts.
            if (!rail) return; var i = -side * 0.4f; float from = 0; foreach (float g in new List<float>(gaps) { len + 3 }) { float to = g - 3; Town.EuroRailing(L, white, a + i + d * from, a + i + d * to, 1); for (float s = from; s <= to; s += 0.5f) { var p = a + i + d * s; L.Solid(new Rect(p.x - 0.25f, p.z - 0.25f, 0.5f, 0.5f)); } from = g + 3; }
        }

        void Bay()
        {
            Sea(Rect.MinMaxRect(-2800, -800, AirEast, AirShore), Sea0); Sea(Rect.MinMaxRect(AirEast, -800, 1400, -416), Sea0); Sea(Rect.MinMaxRect(HarW, -416, HarE, HarN), Sea0);
            Wall(-2800, AirShore, AirEast, AirShore, false); Wall(AirEast, AirShore, AirEast, -400); Wall(40, -400, 40, Shore); Wall(40, Shore, 464, Shore); Wall(464, Shore, HarW, Shore, false); Wall(HarE, Shore, 1400, Shore); Wall(HarE, HarN, HarE, Shore); Wall(HarW, HarN, HarE, HarN, true, 60, 120, 180); Wall(HarW, Shore, HarW, HarN);
            var r = new System.Random(5); for (int i = 0; i < 120; i++) { float x = 46 + (float)r.NextDouble() * 590, z = Shore - 1.2f - (float)r.NextDouble() * 5, s = 1.2f + (float)r.NextDouble() * 1.6f; K(x, z).Box(rock, P(x, Sea0 + 0.2f, z), new Vector3(s * 1.3f, s, s), Quaternion.Euler(r.Next(50) - 25, r.Next(360), r.Next(50) - 25), Vector2.one * 0.4f, true, true); }
            for (int i = 0; i < 30; i++) { float x = -960 + i * 62 + (float)r.NextDouble() * 30, z = -500 - (float)r.NextDouble() * 220; int n = i; Town.EuroThing(L, P(x, Sea0 + 0.2f, z), 8, 12, (k, p) => Town.EuroYacht(k, p, n * 53, n % 3 != 0)); } Superyacht(-420, -640, 100, 74, "#F4F6F8", "#1B2F4A"); Superyacht(330, -560, 60, 58, "#1B2B40", "#D9B24A");
        }

        /// A motor yacht of three decks, with a helicopter pad on the long ones.
        void Superyacht(float x, float z, float yaw, float len, string hull, string band) => Super(x, Sea0, z, yaw, hull, band, () => SuperyachtOut(x, z, yaw, len, hull, band));
        void SuperyachtOut(float x, float z, float yaw, float len, string hull, string band)
        {
            var at = P(x, Sea0, z); var k = K(x, z); var q = Quaternion.Euler(0, yaw, 0); var h = M(hull, 0.75f); var b = M(band, 0.6f); var teak = PocketPet.Look.Wood("#B98A5A"); var w = M("#F7F8FA", 0.7f); float wide = len * 0.17f, high = len * 0.075f; Town.EuroHull(k, at, q, h, teak, len, wide, high, len * 0.03f, 0.2f, 0.62f); void Bx(Material m, float bx, float y, float bz, float sx, float sy, float sz) => k.Box(m, at + q * new Vector3(bx, y, bz), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true);
            float y0 = high; for (int d = 0; d < 3; d++) { float dl = len * (0.62f - d * 0.15f), dw = wide * (0.82f - d * 0.12f), dz = -len * 0.06f - d * 0.4f; Bx(w, 0, y0 + 0.3f, dz, dw, 0.6f, dl); Bx(dark, 0, y0 + 1.25f, dz, dw - 0.2f, 1.3f, dl - 0.6f); Bx(w, 0, y0 + 2.2f, dz - 0.8f, dw + 0.5f, 0.6f, dl + 1.6f); y0 += 2.5f; } Bx(b, 0, high * 0.8f, 0, wide * 0.99f, 0.3f, len * 0.6f);
            k.Tube(w, at + q * new Vector3(-wide * 0.2f, y0, -len * 0.08f), at + q * new Vector3(-wide * 0.14f, y0 + 4, -len * 0.12f), 0.3f, 8, true, 0.15f); k.Tube(w, at + q * new Vector3(wide * 0.2f, y0, -len * 0.08f), at + q * new Vector3(wide * 0.14f, y0 + 4, -len * 0.12f), 0.3f, 8, true, 0.15f); Bx(w, 0, y0 + 3.4f, -len * 0.115f, wide * 0.34f, 0.3f, 1.4f); foreach (int e in new[] { -1, 1 }) k.Dome(w, at + q * new Vector3(e * wide * 0.2f, y0 + 1, -len * 0.02f), 0.8f, 1.3f, 12, 5);
            if (len > 65) { var pad = at + q * new Vector3(0, high + 0.05f, len * 0.33f); k.Disc(M("#3E4650"), pad, 4, 20); k.Ring(M("#F2C230"), pad, 3.2f, 0.04f, 20); }
        }

        /// Eight kilometers of promenade, or as many meters of it as fit: palms, blue chairs, white pergolas, beach clubs below.
        void Promenade()
        {
            var blue = M("#2F6FC0", 0.4f); var walk = EuroTex.Slabs("#D9CDBB"); for (float x = -1000; x < 40; x += 104) K(x + 52, -398).Ground(walk, L.R(x, -400, x + 104, -394.6f), 0.02f, 0.4f);
            for (float x = -985; x < 30; x += 26) { Trees(Town.EuroPlant.Umbrella, 9, x, -395.4f); Town.EuroLamp(L, P(x + 13, -399), 1); float c0 = x + 4; for (int i = 0; i < 5; i++) { var p = P(c0 + i * 1.3f, -398.4f); int n = i; Town.EuroThing(L, p, 1, 1, (k, q) => { k.Box(blue, q + new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.05f, 0.5f), 0, 1, true, true); k.Box(blue, q + new Vector3(0, 0.75f, 0.24f), new Vector3(0.55f, 0.5f, 0.05f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(blue, q + new Vector3(e * 0.26f, 0.35f, 0), new Vector3(0.04f, 0.7f, 0.5f), 0, 1, true, true); } }); } if (Mathf.RoundToInt((x + 985) / 26) % 3 == 0) Someone(c0 + 1.3f, 0.45f, -398.5f, 180, true); }
            foreach (float x in new[] { -880f, -460f, -120f }) { var k = K(x, -397); for (int i = 0; i < 7; i++) foreach (float z in new[] { -399.4f, -395.8f }) k.Cyl(white, P(x + i * 3, 0, z), 0.12f, 2.9f, 8, false); for (int i = 0; i < 25; i++) k.Box(white, P(x + i * 0.75f, 2.95f, -397.6f), new Vector3(0.08f, 0.14f, 4.6f), 0, 1, true, true); foreach (float z in new[] { -399.4f, -395.8f }) k.Box(white, P(x + 9, 2.85f, z), new Vector3(18.6f, 0.16f, 0.14f), 0, 1, true, true); }
            // Beach clubs: rows of loungers under parasols of one color each, a bar on a deck.
            string[] tints = { "#1F6FA8", "#E8B93A", "#C8322E", "#2F8F7A", "#F2EFE6", "#E58A4A" }; for (int c = 0; c < 6; c++)
            {
                float x0 = -960 + c * 162; var tint = M(tints[c], 0.2f); for (int i = 0; i < 24; i++) { float x = x0 + i % 8 * 4.6f, z = -405 - i / 8 * 4, y = Land(x, z); int n = i; Town.EuroThing(L, P(x, y, z), 2, 2.6f, (k, p) => { k.Box(white, p + new Vector3(0, 0.32f, 0.2f), new Vector3(0.7f, 0.08f, 1.5f), 0, 1, true, true); k.Box(tint, p + new Vector3(0, 0.39f, 0.2f), new Vector3(0.62f, 0.07f, 1.45f), 0, 1, true, true); k.Box(tint, p + new Vector3(0, 0.6f, 1.1f), new Vector3(0.62f, 0.07f, 0.7f), Quaternion.Euler(-40, 0, 0), Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Box(white, p + new Vector3(e * 0.3f, 0.15f, 0), new Vector3(0.05f, 0.34f, 0.05f), 0, 1, true, true); if (n % 2 == 0) { var f = p + new Vector3(1.1f, 0, 0.5f); k.Cyl(white, f, 0.03f, 2.3f, 6, false); k.Cyl(tint, f + Vector3.up * 2.05f, 1.35f, 0.42f, 10, false, 0.5f, 0.05f); } }); if (n % 5 == 2) Someone(x, y + 0.06f, z + 0.3f, 180, true); }
                { float x = x0 + 52; var k = K(x, -407); B(k, wood, x - 6, x + 8, -0.9f, 0.04f, -412, -401); B(k, white, x - 5, x + 3, 0.04f, 1.1f, -403.5f, -402.9f); B(k, white, x - 5.4f, x + 3.4f, 2.7f, 2.85f, -404.6f, -401.4f); foreach (float px in new[] { x - 5.2f, x + 3.2f }) foreach (float pz in new[] { -404.4f, -401.6f }) k.Cyl(white, P(px, 0, pz), 0.06f, 2.7f, 6, false); B(k, tint, x - 5.4f, x + 3.4f, 2.85f, 3.3f, -404.7f, -404.5f); Letters(P(x - 1, 3.06f, -404.75f), 0, new[] { "PLAGE BLEUE", "CASTEL", "RUHL", "OPÉRA PLAGE", "BEAU RIVAGE", "LIDO" }[c], c == 4 ? "#1B2F4A" : "#FFFFFF", 5, 0.34f); Cafes(x + 5, -409, x + 5, -405, 2, tints[c]); Someone(x - 1, 0.05f, -402.4f, 180); Solid(x - 5, -403.6f, x + 3, -402.8f); }
            }
            Stroll(-990, -396.8f, -500, -396.8f); Stroll(-440, -396.8f, 30, -396.8f); Stroll(-990, -376, -250, -376); { var k = K(-250, -396); k.Box(M("#0055A4"), P(-250, 1, -399.4f), new Vector3(0.4f, 1.8f, 0.4f)); Letters(P(-250, 1.5f, -399.1f), 0, "#ILOVENICE", "#C8322E", 6, 1.2f); }
        }

        /// The white palace hotel with the pink dome.
        void Negresco()
        {
            const float x0 = -799, x1 = -724, z0 = -368, z1 = -310, H = 23; var pink = M("#D98C93", 0.35f); var k = K(-762, -340); var slate = M("#5F7F86", 0.35f); B(k, cream, x0, x1, 0, H, z0, z1); Solid(x0, z0, x1, z1); K(-762, -372).Ground(slabs, L.R(-803, -376, -720.5f, z0), 0.02f, 0.5f);
            foreach (var (at, yaw, len) in new[] { (P(x0, z0), 0f, x1 - x0), (P(x1, z0), -90f, z1 - z0), (P(x1, z1), 180f, x1 - x0), (P(x0, z1), 90f, z1 - z0) }) { var s = new Site(L, at, yaw); int n = Mathf.RoundToInt(len / 4.7f); float bay = len / n; foreach (float y in new[] { 5f, 21.6f }) Town.EuroLedge(k, white, s.W(0, y, 0), s.W(len, y, 0), 0.7f, 0.7f); for (int i = 0; i < n; i++) for (int f = 0; f < 5; f++) { float u = (i + 0.5f) * bay, y = f == 0 ? 0.7f : 5.9f + (f - 1) * 3.9f; Opening(k, s, u, y, 1.9f, f == 0 ? 3.4f : 2.6f, false, white, dark, 0.2f); if (f > 0) { s.Box(k, white, u - 1.2f, u + 1.2f, y - 0.2f, y - 0.05f, -0.8f, 0); for (int b = 0; b <= 8; b++) s.Box(k, iron, u - 1.15f + b * 0.2875f - 0.015f, u - 1.15f + b * 0.2875f + 0.015f, y - 0.05f, y + 0.9f, -0.78f, -0.74f); s.Box(k, iron, u - 1.2f, u + 1.2f, y + 0.9f, y + 0.96f, -0.8f, -0.72f); } } }
            k.Hip(slate, P(-761.5f, H, -339), x1 - x0 + 1, z1 - z0 + 1, 7, 0); var c = P(x0 + 5, 0, z0 + 5); k.Cyl(cream, c, 9, H + 4, 24, false); k.Ring(white, c + Vector3.up * (H + 3.4f), 9.5f, 0.8f, 24); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); if (d.x > 0.3f && d.z > 0.3f) continue; for (int f = 0; f < 5; f++) k.Box(dark, c + d * 8.98f + Vector3.up * (3 + f * 4.6f), new Vector3(1.6f, 2.8f, 0.1f), Quaternion.LookRotation(d), Vector2.one, true, true); }
            Town.EuroDome(k, pink, white, c + Vector3.up * (H + 4.2f), 9, 9, 12, 1.4f); SolidPoly(x0 + 5, z0 + 5, 9.1f, 24, 0); Letters(P(-752, 20, z0 - 0.9f), 180, "HOTEL NEGRESCO", "#C9708A", 22, 1.7f); Town.EuroArches(k, white, P(-768, 0, z0 - 4), P(-752, 0, z0 - 4), 4.6f, 3, 0.7f, 2.8f, 1, 0.5f, null, white, true); B(k, white, -768, -752, 4.6f, 5, z0 - 4.6f, z0); foreach (float x in new[] { -768f, -762.7f, -757.3f, -752f }) Solid(x - 0.5f, z0 - 4.6f, x + 0.5f, z0 - 3.4f); k.Ground(M("#8E1F24", 0.1f), L.R(-762, z0 - 8, -758, z0), 0.03f, 0.5f); Someone(-764, 0, z0 - 5.4f, 180); Someone(-756, 0, z0 - 5.4f, 180); Trees(Town.EuroPlant.Umbrella, 9, -780, -374, -744, -374, -728, -374); Town.EuroCar(L, P(-772, 0, -373.6f), 90, 0);
        }

        /// The red square with black and white waves underfoot, seven men sitting on poles, and Apollo in his fountain.
        void Massena()
        {
            const float x0 = -325.5f, x1 = -257, z0 = -145.5f, z1 = -74.5f; var black = EuroTex.Slabs("#3A3835"); var pale2 = EuroTex.Slabs("#EFE9DC"); K(-291, -110).Ground(pale2, L.R(x0, z0, x1, z1), 0.012f, 0.5f); for (int i = 0; i < 17; i++) for (int j = 0; j < 17; j++) if ((i + j) % 2 == 0) K(-291, -110).Ground(black, L.R(x0 + i * 4.03f, z0 + j * 4.17f, x0 + (i + 1) * 4.03f, z0 + (j + 1) * 4.17f), 0.018f, 0.5f);
            Color[] c = { new Color(1, 0.75f, 0.5f), new Color(0.6f, 0.9f, 1), new Color(0.8f, 1, 0.7f), new Color(1, 0.6f, 0.7f), new Color(0.75f, 0.7f, 1), new Color(1, 0.95f, 0.6f), Color.white }; for (int i = 0; i < 7; i++) { float x = i % 2 == 0 ? -316 : -266, z = -140 + i * 10; var k = K(x, z); k.Cyl(steel, P(x, 0, z), 0.16f, 11, 10, false, 0.5f, 0.1f); Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f); var g = Shapes.Glow(c[i]); var at = P(x, 11, z); k.Cyl(steel, at - Vector3.up * 0.1f, 0.7f, 0.12f, 14); k.Tube(g, at + new Vector3(0, 0.35f, 0), at + new Vector3(0, 1.3f, 0.1f), 0.3f, 10, true, 0.24f); k.Dome(g, at + new Vector3(0, 1.4f, 0.12f), 0.22f, 0.4f, 10, 5); foreach (int e in new[] { -1, 1 }) { k.Tube(g, at + new Vector3(e * 0.16f, 0.2f, 0), at + new Vector3(e * 0.3f, 0.25f, 0.8f), 0.14f, 8); k.Tube(g, at + new Vector3(e * 0.3f, 1.15f, 0.08f), at + new Vector3(e * 0.36f, 0.5f, 0.5f), 0.08f, 8); } }
            Fountain(-291, -132, 9, 0); { var k = K(-291, -132); k.Cyl(marble, P(-291, 0, -132), 1.6f, 3.4f, 12); Town.EuroStatue(k, marble, P(-291, 3.4f, -132), 6, 0, 3); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; Rider(k, P(-291 + Mathf.Cos(a) * 5.4f, 0.6f, -132 + Mathf.Sin(a) * 5.4f), 90 - a * Mathf.Rad2Deg, bronzeR); } }
            Cafes(-318, -84, -318, -96, 3); Cafes(-264, -84, -264, -96, 3); Benches(-300, -80, -282, -80, 2, 180); Lamps(-322, -78, -260, -78, 4); Stroll(-308, -142, -308, -78); Stroll(-274, -78, -274, -142); Stroll(-322, -110, -260, -110);
            // The garden below it: a sheet of water that comes and goes, palms, lawns.
            const float g0 = -225.5f, g1 = -154.5f; K(-291, -190).Ground(EuroTex.Slabs("#6E6A64"), L.R(x0, g0, x1, g1), 0.014f, 0.5f); K(-291, -190).Ground(water, L.R(-303, g0 + 8, -279, g1 - 8), 0.03f, 0.1f); foreach (int e in new[] { -1, 1 }) { K(-291 + e * 24, -190).Ground(lawn, L.R(Mathf.Min(-291 + e * 16, -291 + e * 32), g0 + 4, Mathf.Max(-291 + e * 16, -291 + e * 32), g1 - 4), 0.03f, 0.1f); for (int i = 0; i < 6; i++) Trees(i % 2 == 0 ? Town.EuroPlant.Umbrella : Town.EuroPlant.Oleander, i % 2 == 0 ? 9 : 4, -291 + e * 24, g0 + 9 + i * 10.5f); Benches(-291 + e * 13.6f, g0 + 10, -291 + e * 13.6f, g1 - 10, 4, e * 90); } for (int i = 0; i < 18; i++) K(-291, -190).Cyl(M("#DDEFF4", 0.8f), P(-299 + i % 3 * 8, 0.03f, g0 + 12 + i / 3 * 9), 0.05f, 1.6f, 5, false, 0.5f, 0.02f); Stroll(-306, g0 + 2, -306, g1 - 2); Stroll(-276, g1 - 2, -276, g0 + 2);
        }

        Material bronzeR => M("#4B6B5C", 0.45f);

        /// The flower market: striped canopies down the long square, the opera at one end and terraces all along.
        void Saleya()
        {
            Piazza(-166.5f, -295.5f, -53.5f, -234.5f, 8, "#B9AD98", "#E3D8C4"); string[] a = { "#E8B93A", "#C8322E", "#2F8F7A", "#1F6FA8", "#E58A4A" }, bloom = { "#E8466A", "#F2C53D", "#8E5AC8", "#F4F1E8", "#E8762C", "#D93A3A" }; for (int i = 0; i < 24; i++)
            {
                float x = -156 + i % 12 * 8.4f, z = i < 12 ? -272 : -260; int n = i; Solid(x - 2.6f, z - 1.1f, x + 2.6f, z + 1.1f); Town.EuroThing(L, P(x, z), 4, 3.2f, (k, p) => { var s = M(a[n % 5], 0.15f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Cyl(steel, p + new Vector3(e * 2.8f, 0, f * 1.6f), 0.03f, 2.5f, 5, false); for (int b = 0; b < 8; b++) { float u = -3 + b * 0.75f; foreach (int f in new[] { -1, 1 }) { Vector3 lo = p + new Vector3(u, 2.45f, f * 1.9f), hi = p + new Vector3(u, 3.05f, 0), w = Vector3.right * 0.75f; var m = b % 2 == 0 ? s : white; k.Face(m, lo, hi, hi + w, lo + w, Vector2.one); k.Face(m, lo + w, hi + w, hi, lo, Vector2.one); } } k.Block(wood, p, new Vector3(5, 0.8f, 1.8f)); for (int b = 0; b < 20; b++) { var q = p + new Vector3(-2.2f + b % 10 * 0.49f, 0.8f, -0.45f + b / 10 * 0.8f); var m = M(bloom[(n + b) % 6], 0.2f); if (n % 3 == 2) { k.Dome(m, q, 0.2f, 0.16f, 7, 2); } else { k.Cyl(M("#3E6A3A"), q, 0.09f, 0.22f, 6); k.Dome(m, q + Vector3.up * 0.2f, 0.2f, 0.24f, 7, 3); } } }); if (i % 3 == 0) Someone(x + 0.4f, 0, z + (i < 12 ? -1.7f : 1.7f), i < 12 ? 0 : 180);
            }
            Cafes(-160, -240, -64, -240, 9, "#F2EFE6"); Cafes(-160, -290, -64, -290, 9, "#C8322E"); Stroll(-162, -266, -58, -266); Stroll(-162, -246, -58, -246); Stroll(-58, -284, -162, -284);
        }

        /// The castle hill: ruins, a lookout over the whole bay, and a waterfall down its town side.
        void Castle()
        {
            float y = Height(CastX, CastZ); K(CastX, CastZ).Disc(slabs, P(CastX, y + 0.05f, CastZ), 15, 28, 0.4f); var k = K(CastX, CastZ); var o = P(CastX, y, CastZ); for (int i = 0; i < 26; i++) { float a = i * Mathf.PI * 2 / 26; if (i > 9 && i < 13) continue; var p = o + new Vector3(Mathf.Cos(a) * 15, 0, Mathf.Sin(a) * 15); k.Box(sand, p + Vector3.up * 0.2f, new Vector3(3.8f, 1.8f, 0.5f), 90 - a * Mathf.Rad2Deg, 0.5f, true, true); L.Solid(new Rect(p.x - 0.9f, p.z - 0.9f, 1.8f, 1.8f)); }
            Curtain(sand, ash, CastX + 22, CastZ - 10, CastX + 22, CastZ + 14, 7, 2.4f, 5, false); for (int i = 0; i < 3; i++) { float x = CastX - 6 + i * 8, z = CastZ + 24; float h = Height(x, z); B(K(x, z), sand, x - 1.6f, x + 1.6f, h - 1, h + 3 + i * 1.4f, z - 0.8f, z + 0.8f); Solid(x - 1.6f, z - 0.8f, x + 1.6f, z + 0.8f); }
            Benches(CastX - 9, CastZ - 8, CastX - 9, CastZ + 6, 3, 90); { var p = o + new Vector3(-12.6f, 0, -4); k.Cyl(steel, p, 0.05f, 1.3f, 6); k.Tube(steel, p + new Vector3(0.3f, 1.35f, 0), p + new Vector3(-0.35f, 1.5f, 0), 0.12f, 10, true, 0.16f); }
            // The fall: steps of rock with white water over them, into a pool.
            float wx = 84, wz = -300; var foam = M("#E6F2F4", 0.6f); for (int i = 0; i < 9; i++) { float x = wx - i * 3.4f, h = Height(x, wz); K(x, wz).Box(rock, P(x, h + 1.2f, wz), new Vector3(3.6f, 4.4f, 9 - i * 0.2f), Quaternion.Euler(0, i * 9 % 20 - 10, 0), Vector2.one * 0.4f, true, true); K(x, wz).Box(foam, P(x - 1.9f, h + 1.3f, wz), new Vector3(0.12f, 4.3f, 4), 0, 1, true, true); K(x, wz).Box(foam, P(x, h + 3.45f, wz), new Vector3(3.7f, 0.1f, 4), 0, 1, true, true); }
            foreach (var (dx, dz) in new[] { (30f, 20f), (-26f, 26f), (34f, -24f), (-10f, 44f), (20f, 50f), (54f, 6f), (-40f, 6f), (0f, -44f), (30f, -50f), (-34f, -34f), (62f, -30f), (-56f, 34f) }) if (!NearWay(CastX + dx, CastZ + dz, 6)) Trees(Town.EuroPlant.Umbrella, 10, CastX + dx, CastZ + dz); var r = new System.Random(9); for (int i = 0; i < 50; i++) { float a = (float)r.NextDouble() * 6.28f, d = 34 + (float)r.NextDouble() * 62, x = CastX + Mathf.Cos(a) * d * 0.87f, z = CastZ + Mathf.Sin(a) * d; if (NearWay(x, z, 6) || x < 48 || z < -392) continue; Trees(i % 3 == 0 ? Town.EuroPlant.Cypress : i % 3 == 1 ? Town.EuroPlant.Olive : Town.EuroPlant.Umbrella, i % 3 == 0 ? 8 : 6, x, z); }
        }

        /// Brick and majolica, five onions of green and gold.
        void Russian()
        {
            K(-762, 116).Ground(lawn, L.R(-803, 88.5f, -720.5f, 144), 0.02f, 0.1f); K(-762, 96).Ground(gravel, L.R(-766, 88.5f, -758, 108), 0.03f, 0.3f); var k = K(-762, 122); var br = EuroTex.Brick(); var s = At(-762, 108, 0); s.Box(k, br, -13, 13, 0, 15, 0, 28); s.Solid(-13, 13, 0, 28); s.Solid(-5, 5, -4.6f, 0); s.Box(k, br, -5, 5, 0, 8, -4.6f, 0); Town.EuroPediment(k, white, green, s.W(-5, 8, -4.6f), s.W(5, 8, -4.6f), 4, 5); Opening(k, s, 0, 0.3f, 3, 5, false, white, wood, 4.9f); foreach (float y in new[] { 1f, 9.4f, 14.2f }) s.Box(k, white, -13.3f, 13.3f, y, y + 0.6f, -0.3f, 28.3f); foreach (float u in new[] { -9f, 9f }) { Opening(k, s, u, 3, 2, 5, false, white, dark); Opening(k, s, u, 10.4f, 1.6f, 2.8f, false, white, dark); }
            var leaf = M("#3E8E6E", 0.6f); foreach (var (u, w, r, h) in new[] { (0f, 14f, 4.6f, 13f), (-9f, 5f, 2.4f, 7f), (9f, 5f, 2.4f, 7f), (-9f, 23f, 2.4f, 7f), (9f, 23f, 2.4f, 7f) }) { var p = s.W(u, 15, w); k.Cyl(br, p, r, h, 12, false); k.Ring(white, p + Vector3.up * (h - 0.8f), r + 0.25f, 0.8f, 12); var b = p + Vector3.up * h; k.Cyl(leaf, b, r * 0.9f, r * 0.7f, 16, false, 0.5f, r * 1.25f); k.Cyl(leaf, b + Vector3.up * r * 0.7f, r * 1.25f, r * 0.9f, 16, false, 0.5f, r * 0.62f); k.Cyl(leaf, b + Vector3.up * r * 1.6f, r * 0.62f, r * 1.1f, 16, false, 0.5f, 0.08f); var t = b + Vector3.up * r * 2.6f; k.Cyl(gold, t, 0.07f, r * 0.8f + 1, 6); k.Box(gold, t + Vector3.up * (r * 0.5f + 0.7f), new Vector3(r * 0.5f + 0.4f, 0.14f, 0.1f), 0, 1, true, true); }
            Trees(Town.EuroPlant.Cypress, 9, -796, 94, -728, 94, -796, 138, -728, 138); Trees(Town.EuroPlant.Olive, 5, -790, 116, -734, 116); Benches(-770, 98, -770, 104, 1, 90); Stroll(-762, 90, -762, 102);
        }

        /// The fishing village round the bend: houses in every shade of apricot stacked over the water.
        void Villefranche()
        {
            var r = new System.Random(21); for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++) { float x = 262 + i * 15.5f + row % 2 * 6, z = -386 + row * 34; if (x > 418 - row * 6) continue; Terrace(x, z, x + 14, z + 11, "riviera", 3 + r.Next(3), 2100 + row * 40 + i); } for (int i = 0; i < 6; i++) { float x = 268 + i * 24; int n = i; Town.EuroThing(L, P(x, Sea0 + 0.2f, -436), 4, 2, (k, p) => Town.EuroRowboat(k, p, n * 37, new[] { "#2F6B9A", "#C8322E", "#F0E6D0" }[n % 3], 5.4f)); } Stroll(250, -398, 400, -396); Lamps(260, -418, 420, -418, 6);
        }

        /// A house on a slope, with a stone footing down to the ground below it.
        void Terrace(float x0, float z0, float x1, float z1, string look, int floors, int seed, int fronts = 15, bool shops = false)
        {
            float mid = Height((x0 + x1) / 2, (z0 + z1) / 2), low = Mathf.Min(Mathf.Min(Height(x0, z0), Height(x1, z0)), Mathf.Min(Height(x0, z1), Height(x1, z1))); if (mid - low > 0.4f) B(K((x0 + x1) / 2, (z0 + z1) / 2), sand, x0 - 0.3f, x1 + 0.3f, low - 0.5f, mid + 0.02f, z0 - 0.3f, z1 + 0.3f); House(x0, z0, x1, z1, look, floors, seed, fronts, -1, shops);
        }

        // ---------- The wine château ----------

        const float ChatX = -1640, ChatZ = 170;
        /// Vines in rows over the hills, lavender, and a stone house with two round towers and a cellar door.
        IEnumerator Chateau()
        {
            float y = Height(ChatX, ChatZ); var k = K(ChatX, ChatZ); var tile = EuroTex.RoofTile(); var o = P(ChatX, y, ChatZ); void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(K(ChatX + (x0 + x1) / 2, ChatZ + (z0 + z1) / 2), m, ChatX + x0, ChatX + x1, y + y0, y + y1, ChatZ + z0, ChatZ + z1);
            House(ChatX - 20, ChatZ, ChatX + 20, ChatZ + 14, "noble", 3, 4401, 15, 3, false); foreach (int e in new[] { -1, 1 }) { var c = o + new Vector3(e * 21, -3, 2); k.Cyl(sand, c, 5, 17, 20, false); k.Cyl(tile, c + Vector3.up * 17, 5.6f, 6.5f, 20, false, 0.5f, 0.1f); for (int f = 0; f < 3; f++) foreach (float a in new[] { 200f, 250, 290, 340 }) { var d = Quaternion.Euler(0, a - 90, 0) * Vector3.forward; k.Box(dark, c + d * 4.98f + Vector3.up * (5.4f + f * 4), new Vector3(1, 1.8f, 0.12f), Quaternion.LookRotation(d), Vector2.one, true, true); } Solid(ChatX + e * 21 - 4, ChatZ - 2, ChatX + e * 21 + 4, ChatZ + 6); }
            Bx(sand, -60, -34, -3, 6, 2, 18); k.Gable(tile, sand, o + new Vector3(-47, 6, 10), 26, 16, 4, 0); Solid(ChatX - 60, ChatZ + 2, ChatX - 34, ChatZ + 18); { var s = At(ChatX - 47, ChatZ + 2, 0); Opening(k, s, 0, 0.2f, 4.4f, 3.4f, false, ash, wood, 0.4f); for (int i = 0; i < 5; i++) { k.Tube(wood, s.W(4 + i * 1.5f, 0.75f, -1.8f), s.W(4 + i * 1.5f, 0.75f, -0.6f), 0.62f, 14); foreach (float t in new[] { -1.5f, -0.9f }) k.Tube(iron, s.W(4 + i * 1.5f, 0.75f, t - 0.04f), s.W(4 + i * 1.5f, 0.75f, t + 0.04f), 0.65f, 14); } s.Solid(3.2f, 11, -2, -0.4f); Letters(s.W(0, 5.1f, -0.1f), 180, "CAVES DE BELLET", "#5A1F2C", 9, 0.8f); }
            K(ChatX, ChatZ - 14).Ground(gravel, L.R(ChatX - 30, ChatZ - 26, ChatX + 30, ChatZ - 1), 0, 0.3f); for (float gx = -30; gx < 30; gx += 10) for (float gz = -30; gz < -1; gz += 9.6f) { float a = ChatX + gx, b = ChatZ + gz; K(a, b).Hill(gravel, G(a, b) + Vector3.up * 0.03f, G(a, b + 9.7f) + Vector3.up * 0.03f, G(a + 10, b + 9.7f) + Vector3.up * 0.03f, G(a + 10, b) + Vector3.up * 0.03f, new Vector2(a, b) * 0.3f, new Vector2(a, b + 9.7f) * 0.3f, new Vector2(a + 10, b + 9.7f) * 0.3f, new Vector2(a + 10, b) * 0.3f); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Trees(Town.EuroPlant.Cypress, 9, ChatX + e * 32, ChatZ - 4 - i * 9); Trees(Town.EuroPlant.Olive, 5, ChatX + 40, ChatZ + 10, ChatX + 48, ChatZ + 4, ChatX + 44, ChatZ + 20); { var f = G(ChatX, ChatZ - 16); var kk = K(ChatX, ChatZ - 16); kk.Cyl(sand, f, 3, 0.7f, 20); kk.Disc(water, f + Vector3.up * 0.72f, 2.6f, 20); kk.Cyl(sand, f, 0.4f, 2.2f, 10); kk.Disc(sand, f + Vector3.up * 2.2f, 1, 14); Solid(ChatX - 3, ChatZ - 19, ChatX + 3, ChatZ - 13); } yield return null;
            // The vines: posts, wires, leaves, grapes. Every row is a string of short pieces that come and go with distance.
            var leaf = M("#6F8F3E", 0.1f); var leaf2 = M("#86A04A", 0.1f); var grape = M("#3E1C3A", 0.6f); int made = 0; foreach (var (x0, z0, x1, z1) in new[] { (ChatX - 250f, ChatZ + 40f, ChatX - 70f, ChatZ + 220f), (ChatX - 50f, ChatZ + 40f, ChatX + 110f, ChatZ + 220f), (ChatX - 260f, ChatZ - 110f, ChatX - 80f, ChatZ + 10f) }) for (float z = z0; z < z1; z += 5) for (float x = x0; x < x1; x += 12)
            {
                if (NearWay(x + 6, z, 7)) continue; Vector3 a = G(x, z), b = G(x + 11.4f, z); int n = Mathf.RoundToInt(x * 3 + z); Town.EuroThing(L, a, 12, 1.8f, (kk, p) => { var d = b - a; kk.Cyl(wood, p, 0.05f, 1.5f, 4, false); kk.Box(leaf, p + d / 2 + Vector3.up * 0.95f, new Vector3(0.42f, 0.8f, d.magnitude * 0.98f), Quaternion.LookRotation(d), Vector2.one, true, true); for (int i = 0; i < 5; i++) { var q = p + d * ((i + 0.5f) / 5); kk.Box(leaf2, q + Vector3.up * (1.1f + (n + i) % 3 * 0.12f), new Vector3(0.6f, 0.5f, 1.3f), Quaternion.LookRotation(d) * Quaternion.Euler(0, (n * i) % 30 - 15, 8), Vector2.one, true, true); } }, (kk, p) => { var d = b - a; for (int i = 0; i < 8; i++) foreach (int e in new[] { -1, 1 }) kk.Dome(grape, p + d * ((i + 0.5f) / 8) + new Vector3(0, 0.5f, e * 0.26f), 0.09f, 0.2f, 6, 3); }); Solid(x, z - 0.3f, x + 11.4f, z + 0.3f); if (++made % 60 == 0) yield return null;
            }
            var lav = M("#8A6FC0", 0.05f); var stem = M("#8F9A70", 0.05f); for (float z = ChatZ - 110; z < ChatZ - 34; z += 2.6f) for (float x = ChatX + 74; x < ChatX + 190; x += 9) { if (NearWay(x + 4, z, 6)) continue; Vector3 a = G(x, z), b = G(x + 8.7f, z); Town.EuroThing(L, a, 9, 0.7f, (kk, p) => { var d = b - a; kk.Box(stem, p + d / 2 + Vector3.up * 0.18f, new Vector3(0.7f, 0.4f, d.magnitude), Quaternion.LookRotation(d), Vector2.one, true, true); for (int i = 0; i < 6; i++) kk.Dome(lav, p + d * ((i + 0.5f) / 6) + Vector3.up * 0.3f, 0.72f, 0.42f, 7, 2); }); if (++made % 60 == 0) yield return null; }
            Stroll(ChatX - 24, ChatZ - 8, ChatX + 24, ChatZ - 8); Someone(ChatX - 44, Height(ChatX - 44, ChatZ - 1), ChatZ - 1, 180);
        }

        protected override void Spots()
        {
            Counter("cafe", -291, -70, "CAFÉ DE LYON", "#F6EBD2", "#8E1F24"); Counter("crepe", -110, -230, "CHEZ PIPO SOCCA", "#FFFFFF", "#C9643A"); Counter("bakery", -170, -150, "BOULANGERIE ESPUNO", "#F6EBD2", "#7A4A22"); Counter("seafood", -420, -376, "LE GALET", "#FFFFFF", "#1F6FA8"); Counter("wine", -50, -150, "LA CAVE DE BACCHUS", "#F6EBD2", "#5A1F2C"); Counter("bistro", -632, -376, "BRASSERIE DU PALAIS", "#F6EBD2", "#1B2F4A"); Counter("cafe", -500, 144, "CAFÉ DE LA GARE", "#F6EBD2", "#1F6FA8"); Counter("wine", ChatX - 10, ChatZ, "DÉGUSTATION", "#F6EBD2", "#5A1F2C");
            Doors["biz-azur"] = FrontDoor(-246, -250, "AZUR YACHT CHARTER", "#F2F0EA", "#1F6FA8"); Doors["nicevilla"] = FrontDoor(-900, -376, "VILLA AZUR", "#F6EBD2", "#1F6FA8", true); Doors["vineyard"] = FrontDoor(ChatX + 8, ChatZ, "CHÂTEAU DE BELLET", "#F6EBD2", "#5A1F2C", true); MonacoSpots(); Stroll(-246, -370, -246, 440); Stroll(-990, 10, -256, 10); Stroll(-990, 158, -550, 158); Stroll(-168.5f, -230, -168.5f, 6); Stroll(-108.5f, -230, -108.5f, 6);
        }
    }
}
