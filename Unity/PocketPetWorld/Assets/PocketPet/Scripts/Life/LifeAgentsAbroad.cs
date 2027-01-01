using System;
using System.Collections.Generic;

namespace PocketPet
{
    /// The businesses in the rail and flight cities, for the agents: which sector each one is in, and how it grows.
    public partial class Life
    {
        /// By key. One that isn't here yet goes by the words that describe it (EuroBiz.What), and shops take the rest.
        static readonly Dictionary<string, string> AbroadSector = new Dictionary<string, string>();
        static void Put(string sector, string keys) { foreach (var k in keys.Split(' ')) AbroadSector["biz-" + k] = sector; }

        static string SectorAbroad(EuroBiz b)
        {
            if (AbroadSector.Count == 0)
            {
                Put("food", "forno lacryma rokeri distillery fiddler ramen coffeeshop chocolate gueuze brewery curry fisch tent braeu torte kugel bier parada tapes gines naranja sol pasteis conserva caves francesinha mathallen fisketorget kauppahalli pylsur taverna varvakios assyrtiko kafana rakija caru bangkok kyiv chisinau tirana podgorica zagreb vaduz bern riga tallinn pizza okraglak forum koneser choco alm");
                Put("stays", "capsule onsen grand hansa caldera kulm");
                Put("fun", "moulin guides ghosts techno kiez platja kapital ventas tablao caseta somni llimona fado sauna loyly vuoristorata lagoon geysir revelin splav bran therme hamam sydney cancun vegas rio sofia ljubljana bratislava luxembourg vilnius sanmarino broadway beachclub furdo filming film ring");
                Put("shops", "bottega valmori ljus parfum tailor diamond watch livraria hali moscow minsk andorra nicosia pristina skopje sarajevo gold neon kocka sklo");
                Put("wheels", "cykler azur fiaker vinge ferries catamaran regata vapur valletta supercars etaxi valente");
                Put("money", "exchange");
            }
            return AbroadSector.TryGetValue(b.Key, out var s) ? s : Sectors.OfWords(b.What);
        }

        static partial void AbroadSides(List<SideBiz> to)
        {
            foreach (var e in EuroBiz.All)
            {
                var b = e;
                to.Add(new SideBiz
                {
                    Key = b.Key, Name = b.Name, What = b.What, Land = b.Land, Icon = b.Pic, Sector = SectorAbroad(b),
                    Owned = l => l.FarHome(b.Key) > 0,
                    Made = l => b.Morning(l.FarHome(b.Key)),
                    GrowCost = l => { int n = l.FarHome(b.Key); return n < 1 || n >= EuroBiz.Top ? 0 : b.GrowPrice(n); },
                    Grow = l => l.SetFarHome(b.Key, l.FarHome(b.Key) + 1),
                });
            }
        }
    }
}
