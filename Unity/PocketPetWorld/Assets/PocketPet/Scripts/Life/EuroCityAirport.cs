using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The airport of a city that has one: the same runway, terminal, tower and hangars Rome and Stockholm have, in its own
    /// colors and languages, at the edge of the city with a road to it. What's written on it comes from Nations.cs.
    public abstract partial class EuroCity
    {
        /// How far the airport is moved from where Rome's lies, null for a city without one. Rome's: the runway along
        /// z = -1250, x -3140 to -1440; the terminal's doors at (-2150, -1020); the road past them at z = -1000, x -2420 to -1880.
        protected virtual Vector2? AirAt => null;
        /// Its colors and shape: the band on the terminal, a flat timber roof (north) or a white wave.
        protected virtual string AirPaint => "#1B2F63";
        protected virtual bool AirTimber => false;
        protected virtual string RentSign => "CAR RENTAL";

        const float Run0 = -3140;       // 1,700 m of runway

        void PlanAirport(Vector2 at)
        {
            float dx = at.x, dz = at.y; var port = Nations.PortOf(Id); Vector3 Q(float x, float z) => P(x + dx, z + dz);
            L.StationTaxi = L.Taxi; L.StationRental = L.Rental;
            L.RunwayA = Q(Run0 + 80, -1250); L.RunwayB = Q(Town.EuroRun1 - 80, -1250); L.Door = Q(-2150, -1019.8f); L.DoorStand = Q(-2150, -1018.4f);
            L.Arrive = Q(-2150, -1011); L.ArriveYaw = 0; L.Taxi = Q(-2100, -1001.5f); L.Rental = Q(-2205, -1013);
            District(port.Name, Run0 - 60 + dx, -1400 + dz, Town.EuroRun1 + 90 + dx, -920 + dz); L.Spots.Add((port.Name, Q(-2150, -1012), 180));
            Paint("#CFD3D9", -2300 + dx, -1086 + dz, -2000 + dx, -1020 + dz); Paint("#D6D9DE", -2380 + dx, -1194 + dz, -1920 + dx, -1086 + dz);
        }

        IEnumerator Airport(Vector2 at)
        {
            float dx = at.x, dz = at.y; var port = Nations.PortOf(Id); var own = Nations.In(Id).Paint; var l = L.Shift(dx, dz); Kit Q(float x, float z) => K(x + dx, z + dz); Vector3 A(float x, float y, float z) => l.W(x, y, z);
            var concrete = Surf.Get("concrete", "#B9BCC0"); var k = Q(-2150, -1100); var band = M(AirPaint, 0.4f); var yellow = Shapes.Glow(Shapes.Hex("#F2C230"));
            Town.EuroAirfield(l, Q, asphalt, concrete, grass, white, Run0); yield return null;
            Town.EuroAirport(l, Q, AirTimber, AirPaint); l.Solid(l.R(-2300.5f, -1086, -1999.5f, -1020)); yield return null;
            // Its name over the roof, and what's behind the doors.
            Town.EuroRoofSign(l, Q(-2150, -1020), A(-2150, AirTimber ? 14.6f : 18.6f, AirTimber ? -1011.6f : -1008.8f), port.Style.Name, "#F6F4EE", AirPaint, 100, 3.5f, true);
            Q(-2150, -1018).Box(band, A(-2150, 6.0f, -1017.8f), new Vector3(18, 1.35f, 0.16f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Q(-2150, -1018).Box(white, A(-2150, 6.0f + e * 0.72f, -1017.76f), new Vector3(18.2f, 0.09f, 0.26f), 0, 0.5f, true, true);
            Jet.Letters(L.Root, A(-2150, 5.95f, -1017.66f), 0, port.Style.Departures + " · " + port.Style.Arrivals, "#FFFFFF", 16, 0.9f);
            // The road past the doors and the parking lot over it.
            for (float x = -2420; x < -1880; x += 180) Q(x + 90, -1000).Ground(asphalt, l.R(x, -1006, x + 180, -994), 0.022f, 0.25f); L.Roads.Add(l.R(-2420, -1006, -1880, -994));
            for (float x = -2400; x < -1900; x += 125) Q(x + 62, -960).Ground(asphalt, l.R(x, -990, x + 125, -930), 0.02f, 0.25f); L.Parking.Add(l.R(-2400, -990, -1900, -930));
            for (float x = -2395; x < -1905; x += 3.2f) if (Mathf.Abs(x + 2150) > 9) foreach (float z in new[] { -976f, -944f }) Q(x, z).Box(white, A(x, 0.032f, z), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true);
            var r = new System.Random(Name.Length * 91 + 5); foreach (var (z, yaw, full) in new[] { (-976.2f, 0f, 0.6), (-944.2f, 180f, 0.5) }) for (int c = 0; c < 70; c++) { float x = -2393.4f + c * 7; if (r.NextDouble() > full || Mathf.Abs(x + 2150) < 9) continue; Town.EuroCar(l, A(x, 0, z), yaw, 0); l.Solid(l.R(x - 0.95f, z - 1.9f, x + 0.95f, z + 1.9f)); }
            for (int t = 0; t < 3; t++) Town.EuroCar(l, A(-2100 + t * 7, 0, -1001.5f), 90, 1);
            k.Block(band, A(-2205, 0.1f, -1014.4f), new Vector3(3, 1.1f, 0.9f), 0, 0.5f); k.Box(yellow, A(-2205, 2.4f, -1014.4f), new Vector3(2.8f, 0.6f, 0.2f), 0, 0.5f); k.Cyl(steel, A(-2205, 0.1f, -1014.4f), 0.06f, 2.1f, 6, false); Jet.Letters(L.Root, A(-2205, 2.4f, -1014.25f), 0, RentSign, "#1C2A44", 2.8f, 0.4f);
            yield return null; yield return Arrivals(l);
            // The airside fence, the hangars and the planes at the gates.
            l.Solid(l.R(-2420, -1088.3f, -2300, -1087.7f)); l.Solid(l.R(-2000, -1088.3f, -1880, -1087.7f)); for (int h = 0; h < 2; h++) l.Solid(l.R(-2595 + h * 90, -1175, -2525 + h * 90, -1125)); yield return null;
            var fleet = new[] { own, Jet.MapleAir, own, own == Jet.AureliaAir ? Jet.Nordvind : Jet.AureliaAir, own }; for (int g = 0; g < 5; g++) { Jet.Build(L.Tile(A(-2270 + g * 60, 0, -1130)), fleet[g], A(-2270 + g * 60, 0, -1132), 0).GearDown(true); yield return null; }
        }
    }
}
