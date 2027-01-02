using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The station of a city you reach by rail (EuroCity.cs). You come in from the square through a hall and walk
    /// straight on to the platforms; the tracks run north, out of the shed, between grass banks and into a hill.
    /// All of it is measured from (SX, SZ): the middle of the tracks, where the platforms begin.
    public abstract partial class EuroCity
    {
        protected const float Hall0 = -46, Hall1 = -12, HallW = 56, PlatLong = 150, Mouth = 416, Gap = 5.65f, SideAt = 16.65f, ShedW = 23.4f, HillHigh = 11;

        /// The middle of the tracks at the station, where its platforms begin.
        public Vector2 StationAt => new Vector2(SX, SZ);
        /// Where the station stands. Both are whole eights from the corner of the ground, so its banks are straight.
        protected abstract float SX { get; }
        protected abstract float SZ { get; }
        protected virtual float HallHigh => 15;
        protected EuroNet.Place Net => EuroNet.On(Id);
        /// False: no train goes there, so there is no station, no cutting and no hill over a tunnel. SX, SZ are then just the middle its ground is counted from.
        public virtual bool Rails => true;

        /// Track, stop and boards, before anything is built.
        void PlanStation(bool city = true)
        {
            if (!Rails) return;
            Take(SX - 60, SZ - 114, SX + 60, SZ + 176); Paint("#EADFCB", SX - 60, SZ - 114, SX + 60, SZ + Hall0); Paint("#CFD3D9", SX - HallW, SZ + Hall0, SX + HallW, SZ + Hall1); Paint("#CFD3D9", SX - ShedW, SZ + Hall1, SX + ShedW, SZ + PlatLong);
            const float start = -2, end = Mouth + 170; var p = new List<Vector3>(); for (float z = start; z <= end + 0.1f; z += 8) p.Add(P(SX, 0, SZ + z));
            float Half(float s) => Mathf.SmoothStep(Gap, 2.3f, Mathf.InverseLerp(170, 285, s)); float Most(float s) => s < 290 ? 24 : 46;
            float first = 8 + EuroRail.TrainLength / 2, last = Mouth - start + EuroRail.TrainLength / 2 + 14; var net = Net;
            var r = L.Line = new EuroRail(p, Half, Most, first, last, true) { Fare = 40, RealMinutes = 90, Veil = last - 2 };
            var stop = r.Stops[0] = new EuroRail.Stop { City = net.City, Name = net.Station, Sign = net.Sign, Middle = first, Front = P(SX, SZ - 53), FrontYaw = 0, Track = P(SX, SZ - 6) }; stop.Side[0] = 1; stop.Side[1] = -1;
            stop.Boards.Add((P(SX, HallHigh - 3.6f, SZ + Hall1 - 1.75f), 180, 0.9f)); stop.Boards.Add((P(SX, 4.4f, SZ + 5.4f), 180, 0.42f)); stop.Places.Add(P(SX - 1.7f, SZ + 34)); stop.Places.Add(P(SX + 1.7f, SZ + 34));
            r.Goes[0].AddRange(EuroNet.From(net.City));
            if (city) { L.Arrive = P(SX, SZ - 58); L.ArriveYaw = 180; L.Door = P(SX, SZ + Hall0); L.DoorStand = P(SX, SZ - 50); L.Taxi = P(SX - 26, SZ - 72); L.Rental = P(SX + 24, SZ - 76); }
            L.Spots.Add((net.Station, P(SX, SZ - 60), 0)); District(net.Station, SX - 60, SZ - 114, SX + 60, SZ + 176);
        }

        /// The platforms with the slopes onto them, the yard and the cutting. -1: not the station's ground.
        float StationGround(float x, float z)
        {
            float dx = Mathf.Abs(x - SX), dz = z - SZ; if (!Rails || dz <= Hall1 || dz >= Mouth || dx >= ShedW + 0.6f) return -1;
            if (dz > 160) return dx < 8 ? 0 : -1;
            if (dz < -3.5f || dz > PlatLong + 3.5f || !(dx < 4 || dx > SideAt - 4 && dx < SideAt + 4)) return 0;
            return Mathf.Min(Mathf.InverseLerp(-3.5f, 0, dz), Mathf.InverseLerp(PlatLong + 3.5f, PlatLong, dz)) * EuroRail.PlatformY;
        }

        /// The hill the trains go into: grass banks either side of the tracks that rise to its top.
        /// How far to each side the hill over the tunnel runs out.
        protected virtual float HillReach => 168;
        float Hill(float x, float z)
        {
            float dz = z - SZ, dx = Mathf.Abs(x - SX); if (dz < 300 || !Rails) return 0;
            return HillHigh * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(300, 404, dz)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(56, HillReach, dx));
        }

        IEnumerator Station()
        {
            float x0 = SX - HallW, x1 = SX + HallW, z0 = SZ + Hall0, z1 = SZ + Hall1, H = HallHigh; var k = K(SX, SZ - 30);
            Square(); yield return null; yield return Forecourt();
            Hall(k, x0, x1, z0, z1, H); yield return null;
            Front(k, x0, x1, z0, H); yield return null;
            Platforms(); yield return null;
            Shed(K(SX, SZ + 60)); yield return null;
            Yard(); yield return null;
        }

        /// The square: paving, trees, lamps, benches and a taxi rank.
        protected virtual void Square()
        {
            Piazza(SX - 60, SZ - 114, SX + 60, SZ + Hall0, 12);
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++) Trees(StreetTree, 8, SX + e * 52, SZ - 106 + i * 15); Benches(SX + e * 46, SZ - 98, SX + e * 46, SZ - 68, 3, 90); Lamps(SX + e * 34, SZ - 106, SX + e * 34, SZ - 56, 3);
                Trees(YardTree, YardTree == Town.EuroPlant.Olive ? 4 : 7, SX + e * 40, SZ + 4, SX + e * 47, SZ + 30, SX + e * 38, SZ + 60, SX + e * 50, SZ + 92, SX + e * 41, SZ + 124, SX + e * 48, SZ + 156);
                K(SX + e * 42, SZ + 80).Ground(lawn, L.R(SX + Mathf.Min(e * 25, e * 60), SZ + Hall1, SX + Mathf.Max(e * 25, e * 60), SZ + 176), 0.012f, 0.1f);
            }
            Cafes(SX - 50, SZ - 54, SX - 30, SZ - 54, 4); for (int i = 0; i < 3; i++) { if (CarFree) LondonRides.EBox(K(SX - 40, SZ - 66), P(SX - 40 + i * 6.5f, SZ - 66), Quaternion.Euler(0, 90, 0), i == 1 ? "#B5242B" : "#F2F0EA"); else Town.EuroCar(L, P(SX - 40 + i * 6.5f, SZ - 66), 90, 0); Solid(SX - 41.9f + i * 6.5f, SZ - 66.9f, SX - 38.1f + i * 6.5f, SZ - 65.1f); }
        }

        protected virtual Material HallWall => OwnWall;
        protected virtual Material HallTrim => OwnTrim;
        protected virtual string FloorHex => "#E4DAC6";
        /// What's written over the counters, and the cities on the posters.
        protected virtual string TicketSign => Language == "Swedish" ? "BILJETTER" : Language == "Danish" ? "BILLETTER" : "BIGLIETTI";
        protected virtual string CafeSign => Language == "Swedish" ? "KAFÉ" : Language == "Danish" ? "CAFÉ" : "CAFFÈ";
        protected virtual string[] Posters => Language == "Italian" ? new[] { "ROMA", "VENEZIA", "FIRENZE", "MILANO", "NAPOLI", "PARIGI", "VIENNA", "ZURIGO" } : new[] { "STOCKHOLM", "GÖTEBORG", "MALMÖ", "KØBENHAVN", "KIRUNA", "OSLO", "HAMBURG", "BERLIN" };

        void Hall(Kit k, float x0, float x1, float z0, float z1, float H)
        {
            var wall = HallWall; var trim = HallTrim; var floor = EuroTex.Slabs(FloorHex); var line = EuroTex.Slabs("#8C5A44"); var plaster = M("#EFE4CF", 0.15f); var oak = PocketPet.Look.Wood("#5E3B24"); var red = M("#8E2A2A", 0.35f); var pane = Town.Fit.HouseGlass;
            k.Ground(floor, L.R(x0, z0 - 1, x1, z1 + 0.2f), 0.03f, 0.5f); for (float x = x0 + 8; x < x1; x += 8) B(k, line, x - 0.12f, x + 0.12f, 0.02f, 0.036f, z0, z1, false); foreach (float x in new[] { SX - 21, SX + 21 }) B(k, line, x - 0.4f, x + 0.4f, 0.02f, 0.038f, z0, z1, false);
            // Its ends, its back beside the trains, and the arches you walk through.
            foreach (var (a, b) in new[] { (x0, x0 + 0.8f), (x1 - 0.8f, x1) }) { B(k, wall, a, b, 0, H, z0, z1); Solid(a, z0, b, z1); Rows(k, At(a < SX ? a : b, (z0 + z1) / 2, a < SX ? 90 : -90), (z0 - z1) / 2 + 1, (z1 - z0) / 2 - 1, H, wall, trim, 2); }
            foreach (var (a, b) in new[] { (x0, SX - 21), (SX + 21, x1) }) { B(k, wall, a, b, 0, H, z1 - 1, z1); Solid(a, z1 - 1, b, z1); }
            Town.EuroArches(k, wall, P(SX - 21, 0, z1 - 1), P(SX + 21, 0, z1 - 1), H, 5, 0.72f, 5.6f, 1, 1, null, trim, true); for (int i = 0; i <= 5; i++) { float x = SX - 21 + i * 8.4f; Solid(Mathf.Max(SX - 21, x - 1.18f), z1 - 1, Mathf.Min(SX + 21, x + 1.18f), z1); }
            Town.EuroArches(k, wall, P(SX - 16, 0, z0), P(SX + 16, 0, z0), 9, 4, 0.66f, 4.2f, 1, 1.2f, null, trim, true); for (int i = 0; i <= 4; i++) { float x = SX - 16 + i * 8; Solid(Mathf.Max(SX - 16, x - 1.36f), z0, Mathf.Min(SX + 16, x + 1.36f), z0 + 1.2f); }
            foreach (var (a, b) in new[] { (x0, SX - 16), (SX + 16, x1) }) { Town.EuroArches(k, wall, P(a, 0, z0), P(b, 0, z0), 9, 5, 0.66f, 4.2f, 1, 1.2f, null, trim, true); B(k, pane, a + 0.5f, b - 0.5f, 0.6f, 7, z0 + 0.58f, z0 + 0.62f); B(k, trim, a, b, 0, 0.6f, z0 + 0.3f, z0 + 0.9f); Solid(a, z0, b, z0 + 1.2f); }
            B(k, wall, x0, x1, 9, H, z0, z0 + 1.2f); for (int i = 0; i < 14; i++) { float x = x0 + 4 + i * 8; B(k, oak, x - 1.7f, x + 1.7f, 10, H - 1.4f, z0 + 1.2f, z0 + 1.26f); B(k, glow, x - 1.55f, x + 1.55f, 10.15f, H - 1.55f, z0 + 1.26f, z0 + 1.29f); B(k, oak, x - 0.05f, x + 0.05f, 10.15f, H - 1.55f, z0 + 1.29f, z0 + 1.34f); }
            // The ceiling: deep ribs and a strip of daylight down the middle.
            B(k, roof, x0 - 0.6f, x1 + 0.6f, H + 0.1f, H + 0.9f, z0 - 0.6f, z1 + 0.6f); B(k, plaster, x0, x1, H - 0.1f, H + 0.1f, z0, z1); for (int i = 0; i <= 14; i++) B(k, plaster, x0 + i * 8 - 0.35f, x0 + i * 8 + 0.35f, H - 0.7f, H - 0.1f, z0 + 1.2f, z1 - 1); foreach (float z in new[] { z0 + 9.5f, z1 - 9.5f }) B(k, plaster, x0, x1, H - 0.6f, H - 0.1f, z - 0.3f, z + 0.3f);
            for (int i = 0; i < 14; i++) B(k, glow, x0 + i * 8 + 1, x0 + i * 8 + 7, H - 0.16f, H - 0.1f, z0 + 12, z1 - 12);
            // Flat columns along the back wall, with a picture of a city between each two.
            var far = Posters; int n = 0;
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i <= 4; i++) { float x = SX + e * (22.2f + i * 8.1f); B(k, trim, x - 0.6f, x + 0.6f, 0, H - 0.7f, z1 - 1.4f, z1 - 1); B(k, trim, x - 0.8f, x + 0.8f, 0, 1, z1 - 1.55f, z1 - 1); B(k, gold, x - 0.8f, x + 0.8f, H - 1.3f, H - 0.7f, z1 - 1.55f, z1 - 1); if (i < 4) Poster(k, x + e * 4.05f, 5, z1 - 1, far[n % far.Length], n++); }
            // Tickets on the left, the bar on the right.
            foreach (var (a, b, name) in new[] { (SX - 52f, SX - 28f, TicketSign), (SX + 28f, SX + 52f, CafeSign) })
            {
                float w = z1 - 1; B(k, oak, a, b, 0, 1.05f, w - 3.6f, w - 3); B(k, marble, a - 0.1f, b + 0.1f, 1.05f, 1.12f, w - 3.8f, w - 2.8f); B(k, oak, a, b, 0, 3.4f, w - 1, w - 0.6f); B(k, red, a, b, 3.4f, 4.2f, w - 1.1f, w - 0.6f); Solid(a - 0.1f, w - 3.8f, b + 0.1f, w); Letters(P((a + b) / 2, 3.8f, w - 1.16f), 180, name, "#F6EBD2", 7, 0.6f);
                for (int s = 0; s < 3; s++) { B(k, marble, a + 0.4f, b - 0.4f, 1.36f + s * 0.6f, 1.4f + s * 0.6f, w - 1.32f, w - 1); if (a > SX) for (float x = a + 1; x < b - 0.5f; x += 0.62f) k.Cyl(M(new[] { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD" }[((int)((x - a) * 3) + s) % 5], 0.7f), P(x, 1.4f + s * 0.6f, w - 1.16f), 0.05f, 0.34f, 7, true, 0.5f, 0.025f); }
                Someone((a + b) / 2 - 3, 0.03f, w - 2, 180); Someone((a + b) / 2 + 4, 0.03f, w - 2, 180);
            }
            foreach (float x in new[] { SX - 40, SX - 28, SX + 28, SX + 40 }) { float z = (z0 + z1) / 2 - 3; B(k, oak, x - 3, x + 3, 0.38f, 0.46f, z - 0.5f, z + 0.5f); B(k, oak, x - 3, x + 3, 0.46f, 1.0f, z - 0.06f, z + 0.06f); foreach (int e in new[] { -1, 1 }) B(k, iron, x + e * 2.6f - 0.05f, x + e * 2.6f + 0.05f, 0.03f, 0.38f, z - 0.4f, z + 0.4f); Solid(x - 3, z - 0.5f, x + 3, z + 0.5f); }
            Someone(SX - 41, 0.46f, (z0 + z1) / 2 - 3.33f, 180, true); Someone(SX + 29, 0.46f, (z0 + z1) / 2 - 3.33f, 180, true);
            for (int i = 0; i < 5; i++) { float x = SX - 44 + i * 22, z = z0 + 17; k.Tube(gold, P(x, H - 0.1f, z), P(x, H - 5, z), 0.04f, 6, false); k.Cyl(gold, P(x, H - 5.2f, z), 1.3f, 0.12f, 20); for (int a = 0; a < 8; a++) { float g = a * Mathf.PI / 4; k.Dome(warm, P(x + Mathf.Cos(g) * 1.3f, H - 5.08f, z + Mathf.Sin(g) * 1.3f), 0.2f, 0.36f, 8, 3); } }
        }

        void Poster(Kit k, float x, float y, float z, string name, int n)
        {
            string[] skies = { "#F2B66D", "#8EC3D6", "#D9D2C2", "#F4D58A", "#E9B7B0", "#CFE0C8" }, hills = { "#C2573A", "#C9713F", "#6C7F8C", "#4F6E9A", "#7D5A7A", "#9C8A4A" }, near = { "#2B5F75", "#5B7A3C", "#2E3B47", "#1F4E8C", "#3A3550", "#34543C" };
            void At(Material m, float a, float b, float lo, float hi, float d) => B(k, m, x + a, x + b, y + lo, y + hi, z - d, z - d + 0.03f);
            At(dark, -1.3f, 1.3f, -0.1f, 3.5f, 0.06f); At(M("#F5EEDD"), -1.2f, 1.2f, 0, 3.4f, 0.09f); At(M(skies[n % 6]), -1.1f, 1.1f, 0.75f, 3.3f, 0.11f); k.Tube(M("#FFF3D0"), P(x + 0.45f, y + 2.6f, z), P(x + 0.45f, y + 2.6f, z - 0.125f), 0.3f, 16);
            for (int i = 0; i < 9; i++) { float a = -1.1f + i * 0.2444f, h = 0.35f + (i * 53 + n * 29) % 17 * 0.055f; At(M(hills[n % 6]), a, a + 0.25f, 0.75f, 1.1f + h, 0.13f); if (i % 3 == n % 3) At(M(hills[n % 6]), a + 0.09f, a + 0.16f, 1.1f + h, 1.45f + h, 0.13f); At(M(near[n % 6]), a, a + 0.25f, 0.75f, 0.95f + ((i * 31 + n * 7) % 11) * 0.04f, 0.15f); }
            Letters(P(x, y + 0.38f, z - 0.105f), 180, name, "#2A2622", 1.9f, 0.34f);
        }

        /// What the street sees over the arches: every city has its own.
        protected virtual void Front(Kit k, float x0, float x1, float z, float H)
        {
            var own = Own; if (own != null) { Facing(own, k, x0, x1, z, H); return; }
            Town.EuroLedge(k, HallTrim, P(x0, 9, z), P(x1, 9, z), 0.7f, 0.7f); Town.EuroLedge(k, HallTrim, P(x0, H - 0.2f, z), P(x1, H - 0.2f, z), 1, 1); Windows(k, x0, x1, z, 14, 10.2f, H - 1.2f, 3);
            Letters(P(SX, H + 1.6f, z - 0.3f), 180, Net.Station.ToUpperInvariant(), "#3B3128", 30, 1.3f);
        }

        /// A row of framed windows in a wall that looks south.
        protected void Windows(Kit k, float x0, float x1, float z, int n, float lo, float hi, float wide)
        {
            var pane = Town.Fit.HouseGlass; float bay = (x1 - x0) / n;
            for (int i = 0; i < n; i++) { float x = x0 + (i + 0.5f) * bay; B(k, HallTrim, x - wide / 2 - 0.3f, x + wide / 2 + 0.3f, lo - 0.3f, hi + 0.3f, z - 0.12f, z); B(k, dark, x - wide / 2, x + wide / 2, lo, hi, z - 0.2f, z - 0.1f); B(k, pane, x - wide / 2, x + wide / 2, lo, hi, z - 0.27f, z - 0.26f); B(k, HallTrim, x - 0.06f, x + 0.06f, lo, hi, z - 0.34f, z - 0.12f); B(k, HallTrim, x - wide / 2, x + wide / 2, (lo + hi) / 2 - 0.05f, (lo + hi) / 2 + 0.05f, z - 0.34f, z - 0.12f); }
        }

        void Platforms()
        {
            var concrete = PocketPet.Look.Concrete(1); var yellow = M("#E8C23A", 0.3f); var blue = M("#1F4E8C", 0.5f); const float up = EuroRail.PlatformY; float z0 = SZ, z1 = SZ + PlatLong;
            K(SX, SZ - 7).Ground(slabs, L.R(SX - ShedW, SZ + Hall1, SX + ShedW, SZ - 0.4f), 0.024f, 0.5f);
            foreach (float at in new[] { -SideAt, 0, SideAt })
            {
                float a = SX + at - 4, b = SX + at + 4;
                for (float z = z0; z < z1 - 1; z += 50) { var k = K(SX, z + 25); B(k, concrete, a, b, 0, up, z, z + 50, false); foreach (int e in new[] { -1, 1 }) { float c = SX + at + e * 3.75f; B(k, slabs, c - 0.25f, c + 0.25f, up - 0.02f, up + 0.012f, z, z + 50, false); c = SX + at + e * 3.1f; B(k, yellow, c - 0.08f, c + 0.08f, up, up + 0.016f, z, z + 50, false); } }
                foreach (var (z, zz) in new[] { (z0, z0 - 3.5f), (z1, z1 + 3.5f) })
                {
                    var k = K(SX, z); Vector3 l0 = P(a, 0.025f, zz), l1 = P(a, up, z), r1 = P(b, up, z), r0 = P(b, 0.025f, zz); if (zz < z) k.Face(concrete, l0, l1, r1, r0, Vector2.one * 0.2f); else k.Face(concrete, l1, l0, r0, r1, Vector2.one * 0.2f);
                    foreach (var (s, t) in new[] { (l0, l1), (r0, r1) }) { var foot = new Vector3(t.x, 0, t.z); k.Tri(concrete, s, t, foot, Vector2.zero, Vector2.one, Vector2.right); k.Tri(concrete, foot, t, s, Vector2.right, Vector2.one, Vector2.zero); }
                }
                for (int c = 0; c < 9; c++)
                {
                    float z = z0 + 11 + c * 16; var k = K(SX, z); var p = P(SX + at, up, z); if (at == 0 || c % 2 == 0) Town.EuroBenchAt(L, P(SX + at, up, z + 5), 90, false); if (at == 0 || c % 2 == 0) Solid(SX + at - 0.35f, z + 4.1f, SX + at + 0.35f, z + 5.9f);
                    if (c % 2 == 0) { B(k, blue, SX + at - 0.06f, SX + at + 0.06f, 3.6f, 4.3f, z + 8, z + 11.6f); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(SX + at, 4.3f, z + 9.8f + e * 1.6f), P(SX + at, 5.4f, z + 9.8f + e * 1.6f), 0.025f, 5, false); Letters(P(SX + at + e * 0.075f, 3.95f, z + 9.8f), e * 90, Net.Sign, "#F6F7F9", 3.2f, 0.36f); } }
                }
            }
            // The other two tracks, each with a train of its own that waits all day.
            string[] paints = { "#1F5F8F", "#4A6E4C" }, bands = { "#E9E4D6", "#D9B24A" };
            foreach (int e in new[] { -1, 1 })
            {
                float x = SX + e * (SideAt - Gap); Town.EuroTrack(K(x, SZ + 40), P(x, SZ), P(x, SZ + 80)); Town.EuroTrack(K(x, SZ + 120), P(x, SZ + 80), P(x, SZ + 166)); Buffer(K(x, SZ), P(x, SZ - 0.8f)); Buffer(K(x, SZ + 166), P(x, SZ + 166), true); Buffer(K(SX, SZ), P(SX + e * Gap, SZ - 0.8f));
                int cars = e < 0 ? 4 : 3; for (int c = 0; c < cars; c++) { var at = P(x, 0.27f, SZ + 17 + c * 25.4f); var kit = new Kit { Chart = true }; Town.EuroCoach(kit, Vector3.zero, 25, paints[e < 0 ? 0 : 1], bands[e < 0 ? 0 : 1], c == cars - 1 ? 1 : 0); var go = kit.Build(L.Tile(at), "Waiting train", true, true); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, -90, 0)); }
                Solid(x - 1.5f, SZ + 4, x + 1.5f, SZ + 5 + cars * 25.4f);
            }
            Someone(SX - 0.36f, up + 0.45f, SZ + 32.4f, -90, true); Someone(SX + 1.9f, up, SZ + 58, 90); Someone(SX - 2, up, SZ + 84, -90); Someone(SX + SideAt, up, SZ + 22, 0); Someone(SX - SideAt, up, SZ + 47, 180);
        }

        void Buffer(Kit k, Vector3 at, bool south = false)
        {
            var red = M("#C8322E", 0.4f); float w = south ? -1 : 1; k.Box(red, at + Vector3.up * 0.95f, new Vector3(2.4f, 0.4f, 0.35f), 0, 1, true, true);
            foreach (int e in new[] { -1, 1 }) { var s = Vector3.right * (e * 0.75f); k.Box(dark, at + s + Vector3.up * 0.5f, new Vector3(0.2f, 1, 0.3f), 0, 1, true, true); k.Tube(dark, at + s + new Vector3(0, 0.95f, w * 0.15f), at + s + new Vector3(0, 0.95f, w * 0.5f), 0.16f, 10); k.Tube(dark, at + s + Vector3.up * 0.8f, at + s + new Vector3(0, 0.05f, -w * 0.9f), 0.07f, 6); }
            L.Solid(new Rect(at.x - 1.2f, at.z - 0.45f, 2.4f, 0.9f));
        }

        /// 0: a roof on iron pillars over each platform. 1: one great arch of steel and glass over all of it. 2: a folded white roof on leaning legs.
        protected virtual int ShedKind => 0;

        void Shed(Kit k0)
        {
            const float up = EuroRail.PlatformY; float z0 = SZ + Hall1, z1 = SZ + PlatLong; var pane = Town.Fit.HouseGlass; var frame = M(ShedKind == 1 ? "#5E6A64" : ShedKind == 2 ? "#F2F2EE" : "#5E6A70", 0.4f); int n = 9; float bay = (z1 - z0) / n;
            // The two long walls: brick to the shoulder, with tall panes over it.
            foreach (int e in new[] { -1, 1 })
            {
                float x = SX + e * ShedW, a = Mathf.Min(x, x + e * 0.6f), b = Mathf.Max(x, x + e * 0.6f); Solid(a, z0, b, z1);
                for (int i = 0; i < n; i++) { float z = z0 + i * bay; var k = K(SX, z + bay / 2); B(k, HallWall, a, b, 0, 2.2f, z, z + bay); B(k, HallTrim, a - 0.08f, b + 0.08f, 2.2f, 2.4f, z, z + bay); B(k, pane, x + e * 0.27f, x + e * 0.33f + 0.01f, 2.4f, 6, z, z + bay); B(k, HallWall, a - 0.1f, b + 0.1f, 0, 6.2f, z - 0.5f, z + 0.5f); foreach (float f in new[] { 0.25f, 0.5f, 0.75f }) B(k, frame, x + e * 0.24f, x + e * 0.36f + 0.02f, 2.4f, 6, z + bay * f - 0.05f, z + bay * f + 0.05f); B(k, frame, a, b, 6, 6.3f, z, z + bay); }
            }
            if (ShedKind == 1)
            {
                const int cut = 14; const float rise = 15.5f; Vector3 A(int j, float z, float more = 0) { float t = Mathf.PI * j / cut; return P(SX - Mathf.Cos(t) * (ShedW + 0.3f + more), 6.2f + Mathf.Sin(t) * (rise + more), z); }
                for (int i = 0; i <= n; i++)
                {
                    float z = z0 + i * bay; var k = K(SX, Mathf.Min(z, z1 - 1));
                    for (int j = 0; j < cut; j++) { k.Tube(frame, A(j, z), A(j + 1, z), 0.24f, 6, false); k.Tube(frame, A(j, z, -1.5f), A(j + 1, z, -1.5f), 0.14f, 5, false); k.Tube(frame, A(j, z, j % 2 == 0 ? 0 : -1.5f), A(j + 1, z, j % 2 == 0 ? -1.5f : 0), 0.08f, 4, false); }
                    if (i == n) break; float zz = z + bay;
                    for (int j = 0; j < cut; j++) { bool sky = j > 2 && j < cut - 3; var m = sky ? pane : lead; Vector3 a = A(j, z, 0.2f), b = A(j + 1, z, 0.2f), c = A(j + 1, zz, 0.2f), d = A(j, zz, 0.2f); k.Face(m, a, d, c, b, Vector2.one * 0.3f); k.Face(m, a, b, c, d, Vector2.one * 0.3f); k.Tube(frame, a, d, 0.09f, 5, false); if (sky) foreach (float f in new[] { 0.33f, 0.67f }) k.Tube(frame, Vector3.Lerp(a, d, f), Vector3.Lerp(b, c, f), 0.05f, 4, false); }
                }
                // The great fan of glass over the way out.
                var end = K(SX, z1 - 1); for (int j = 1; j < cut; j++) { var a = A(j, z1); end.Tube(frame, P(a.x - L.Origin.x, 9.5f, SZ + PlatLong), a, 0.1f, 5, false); } B(end, frame, SX - ShedW + 0.9f, SX + ShedW - 0.9f, 9.3f, 9.7f, z1 - 0.2f, z1 + 0.2f);
                for (int j = 1; j + 1 < cut; j++) { var a = A(j, z1); var b = A(j + 1, z1); var c = new Vector3(a.x, 9.5f, a.z); var d = new Vector3(b.x, 9.5f, b.z); if (a.y < 9.6f || b.y < 9.6f) continue; end.Face(pane, c, a, b, d, Vector2.one * 0.3f); end.Face(pane, d, b, a, c, Vector2.one * 0.3f); }
                for (int c = 0; c < 6; c++) foreach (float at in new[] { -SideAt, 0, SideAt }) { float z = SZ + 14 + c * 24; if (z > z1 - 4) continue; var k = K(SX, z); k.Tube(iron, P(SX + at, up, z), P(SX + at, 5.4f, z), 0.09f, 8); foreach (int e in new[] { -1, 1 }) { k.Tube(iron, P(SX + at, 5.2f, z), P(SX + at + e * 1.2f, 5.4f, z), 0.04f, 5, false); k.Dome(warm, P(SX + at + e * 1.2f, 5.0f, z), 0.24f, 0.4f, 8, 3); } Solid(SX + at - 0.2f, z - 0.2f, SX + at + 0.2f, z + 0.2f); B(k, iron, SX + at - 0.04f, SX + at + 0.04f, 5.35f, 5.42f, z, z + 12); }
                return;
            }
            foreach (float at in new[] { -SideAt, 0, SideAt })
            {
                float x = SX + at; for (int i = 0; i < 3; i++) { float z = SZ + 25 + i * 50; var k = K(SX, z); if (ShedKind == 0) k.Gable(frame, frame, P(x, 5.9f, z), 50, 9.4f, 0.8f, 90, 0.02f, 0.2f); }
                for (int c = 0; c < 10; c++)
                {
                    float z = SZ + 6 + c * 15.4f; if (z > z1 - 2) continue; var k = K(SX, z); var p = P(x, up, z); Solid(x - 0.24f, z - 0.24f, x + 0.24f, z + 0.24f); B(k, glow, x - 0.12f, x + 0.12f, 5.45f, 5.52f, z + 2, z + 7); k.Cyl(frame, p, 0.24f, 0.3f, 8);
                    if (ShedKind == 0) { k.Cyl(frame, p, 0.13f, 5.2f, 8, false); foreach (int e in new[] { -1, 1 }) k.Tube(frame, p + Vector3.up * 3.9f, p + new Vector3(e * 3.6f, 5.25f, 0), 0.06f, 5); continue; }
                    // Naples: four white branches carry a roof folded like paper.
                    k.Cyl(frame, p, 0.2f, 2.8f, 8, false, 0.5f, 0.14f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(frame, p + Vector3.up * 2.7f, p + new Vector3(e * 3.6f, 5.6f, f * 5), 0.1f, 6);
                    float za = z - 7.7f, zb = z, zc = z + 7.7f; foreach (var (s, t, y0, y1) in new[] { (za, zb, 5.5f, 6.9f), (zb, zc, 6.9f, 5.5f) }) { Vector3 a = P(x - 4.8f, y0, s), b = P(x - 4.8f, y1, t), d = P(x + 4.8f, y0, s), g = P(x + 4.8f, y1, t); k.Face(frame, a, b, g, d, Vector2.one * 0.3f); k.Face(frame, d, g, b, a, Vector2.one * 0.3f); }
                }
            }
        }

        /// Out of the shed: the tracks draw together, the banks rise, and the line goes into the hill.
        void Yard()
        {
            var r = L.Line; Town.EuroLineBed(L, r, K, 0, Mouth + 4); float x0 = SX - 8, x1 = SX + 8, mz = SZ + Mouth;
            for (float z = SZ + 170; z < mz; z += 49) { var k = K(SX, z); foreach (int e in new[] { -1, 1 }) { var at = P(SX + e * 7.3f, 0, z); k.Tube(iron, at, at + Vector3.up * 7, 0.12f, 6, false, 0.08f); k.Tube(iron, at + Vector3.up * 6.2f, P(SX + e * r.Half(z - SZ + 2), 5.9f, z), 0.05f, 5, false); Solid(SX + e * 7.3f - 0.14f, z - 0.14f, SX + e * 7.3f + 0.14f, z + 0.14f); } }
            foreach (int t in new[] { 0, 1 }) for (float s = 4; s < Mouth; s += 30) K(SX, SZ + s + 8).Tube(iron, r.At(t, s) + Vector3.up * 5.4f, r.At(t, Mathf.Min(Mouth + 20, s + 30)) + Vector3.up * 5.4f, 0.02f, 3, false);
            // A fence along the tracks where the ground is level, then walls that hold the banks.
            var wall = EuroTex.Stone("#B5A88E"); var cope = EuroTex.Stone("#D2C7AF");
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? x0 : x1, from = 200; while (from < 296 && Mathf.Max(Height(x + e * 0.5f, SZ + from + 8), Height(x + e * 2, SZ + from + 8)) < 0.25f) from += 8;
                Town.EuroRailing(L, cope, P(x, 0, SZ + 178), P(x, 0, SZ + from), 1.1f); Solid(x - 0.25f, SZ + 178, x + 0.25f, SZ + from);
                Town.EuroRailing(L, cope, P(SX + e * ShedW, 0, SZ + PlatLong), P(SX + e * ShedW, 0, SZ + 178), 1.1f); Solid(SX + e * ShedW - 0.25f, SZ + PlatLong, SX + e * ShedW + 0.25f, SZ + 178); Town.EuroRailing(L, cope, P(SX + e * ShedW, 0, SZ + 178), P(x, 0, SZ + 178), 1.1f); Solid(SX + Mathf.Min(e * 8, e * ShedW), SZ + 177.75f, SX + Mathf.Max(e * 8, e * ShedW), SZ + 178.25f);
                for (float z = from; z < Mouth; z += 8)
                {
                    float a = Height(x + e * 0.5f, SZ + z), b = Height(x + e * 0.5f, SZ + z + 8), h = Mathf.Max(0, Mathf.Max(a, b)) + 1; var k = K(x, SZ + z); B(k, wall, x - 0.3f, x + 0.3f, 0, h, SZ + z, SZ + z + 8); B(k, cope, x - 0.42f, x + 0.42f, h, h + 0.18f, SZ + z, SZ + z + 8);
                }
                Solid(x - 0.3f, SZ + from, x + 0.3f, mz);
            }
            // The mouth: a stone front, dark behind it, and grass over the top.
            var km = K(SX, mz); Town.LinePortal(L, r, km, Mouth + 2.6f, 1, wall, cope); float top = Mathf.Max(HillHigh, Mathf.Max(Height(SX - 7, mz + 1.4f), Height(SX + 7, mz + 1.4f))); B(km, wall, x0, x1, 7.2f, top + 1, mz, mz + 1.2f); B(km, cope, x0 - 0.4f, x1 + 0.4f, top + 1, top + 1.2f, mz - 0.2f, mz + 1.4f); foreach (int e in new[] { -1, 1 }) B(km, wall, SX + Mathf.Min(e * 6, e * 8), SX + Mathf.Max(e * 6, e * 8), 0, 7.2f, mz, mz + 1.2f);
            Solid(x0, mz, x1, mz + 1.2f); var black = M("#0B0B0C", 0); const float deep = 170; for (float z = 1; z < deep; z += 50) { var k = K(SX, mz + z); float zz = Mathf.Min(deep, z + 50); Vector3 V(float x, float y, float at) => P(SX + x, y, mz + at); k.Face(black, V(-6.2f, 0, z), V(-6.2f, 8, z), V(-6.2f, 8, zz), V(-6.2f, 0, zz), Vector2.one); k.Face(black, V(6.2f, 0, zz), V(6.2f, 8, zz), V(6.2f, 8, z), V(6.2f, 0, z), Vector2.one); k.Face(black, V(-6.2f, 8, z), V(6.2f, 8, z), V(6.2f, 8, zz), V(-6.2f, 8, zz), Vector2.one); k.Face(black, V(-6.2f, 0.02f, z), V(-6.2f, 0.02f, zz), V(6.2f, 0.02f, zz), V(6.2f, 0.02f, z), Vector2.one); if (zz >= deep) k.Face(black, V(-6.2f, 0, zz), V(-6.2f, 8, zz), V(6.2f, 8, zz), V(6.2f, 0, zz), Vector2.one); }
            var plants = new System.Random(5); for (int i = 0; i < 70; i++) { float x = SX + (float)(plants.NextDouble() - 0.5) * 300, z = SZ + 200 + (float)plants.NextDouble() * 370; if (Mathf.Abs(x - SX) < 13 || HillReach < 168 && Mathf.Abs(x - SX) > HillReach || !Ground.Contains(new Vector2(x, z)) || City.Contains(new Vector2(x, z)) || L.NearWay(new Vector2(x + L.Origin.x, z + L.Origin.y), 3) != null) continue; Trees(i % 3 == 0 ? Bank.a : i % 3 == 1 ? Bank.b : Bank.c, i % 3 == 2 ? (Bank.c == Town.EuroPlant.Bush ? 1.6f : 4) : 9, x, z); }
        }
    }
}
