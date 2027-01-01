using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Stockholm was built before the other cities, so it borrows their hands (like Rome in AureliaRoma.cs): kiosks, flower beds, benches
    /// under birches and people with somewhere to be, on every square that lay bare.
    public class Stockholm : EuroCity
    {
        public override string Id => "sweden"; public override string Name => "Stockholm"; public override Vector2 Origin => new Vector2(L.Origin.x, L.Origin.y); public override Rect Ground => City;
        protected override Rect City => Rect.MinMaxRect(-1320, -1420, 1320, 1070); public override bool Rails => false; protected override float SX => 0; protected override float SZ => 0; protected override string Paving => "#7A746E"; protected override int Things => 360;
        /// The glass square and the ship island, in parts: every part gets its share.
        protected override void Squares()
        {
            var tile = EuroTex.Slabs("#E9E7E2"); foreach (float x in new[] { 105f, 150 }) foreach (float z in new[] { 455f, 500 }) Square(x, z, x + 45, z + 45, tile, null, 0.02f);
            foreach (var (x0, z0, x1, z1) in new[] { (302f, -138f, 350f, -72f), (350, -138, 398, -72), (302, -72, 350, -8), (350, -72, 398, -8), (302, -8, 350, 58), (350, -8, 398, 58) }) Square(x0, z0, x1, z1, EuroTex.Cobble("#7A746E"), null, 0);
        }
        protected override void Plan() { } protected override void Spots() { } protected override float Land(float x, float z) => Norrhamn.Height(x, z); protected override IEnumerator Sights() { yield break; }
        protected override Town.EuroPlant YardTree => Town.EuroPlant.Birch; protected override Town.EuroPlant StreetTree => Town.EuroPlant.Birch;
        protected override void Hushed() { foreach (var d in Norrhamn.Doors.Values) quiet.Add(d.Stand); foreach (var d in Norrhamn.Jobs.Values) quiet.Add(d.Stand); foreach (var (_, d) in Norrhamn.Counters) quiet.Add(d.Stand); }

        /// The old town, the market, the palace park, the ship island, the amusement park's forecourt, the overlook and the arena up on the hill, the station.
        static readonly List<Rect> Open = new List<Rect> { Rect.MinMaxRect(-260, -170, 240, 90), Rect.MinMaxRect(-200, 350, -100, 450), Rect.MinMaxRect(200, 150, 300, 350), Rect.MinMaxRect(300, -140, 400, 60), Rect.MinMaxRect(1000, -190, 1300, 90), Rect.MinMaxRect(-380, -520, -250, -415), Rect.MinMaxRect(370, -1010, 630, -780), Rect.MinMaxRect(5, 700, 195, 860) };

        public IEnumerator Work(Abroad.Land land)
        {
            var laid = Kit.Laid; Into(land); var o = L.Origin; laid?.RemoveAll(q => q.Item2.width > 150 || q.Item2.height > 150 || !Open.Exists(g => g.Contains(q.Item2.center - o)));      // the squares; the courtyards have their own gardens
            Kit.Laid = laid; yield return Guarded(Dress()); Kit.Laid = null; yield return Abroad.FlushKits(L, Kits, Name);
        }
    }
}
