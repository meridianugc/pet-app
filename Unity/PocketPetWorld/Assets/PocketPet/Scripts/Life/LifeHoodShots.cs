using UnityEngine;

namespace PocketPet
{
    /// Cloud screenshots of the three neighborhoods (OnlyShots "hoods", run by CityShots).
    public partial class Life
    {
        static (string name, float hour, Vector3 eye, Vector3 target, float fov, float wait)[] HoodViews => new[]
        {
            // Maple Lane.
            ("970-maple-from-home", 13f, V3(5.5f, 1.7f, -6.4f), V3(3, 3, -22), 74f, 14f),
            ("971-maple-east", 13f, V3(40, 1.7f, -8.6f), V3(80, 3, -16), 66f, 8f),
            ("972-maple-north-side", 13f, V3(52, 1.8f, -15.5f), V3(52, 2.8f, -3), 78f, 5f),
            ("973-porch-close", 13f, V3(34.5f, 1.7f, -9.2f), V3(33, 1.8f, -3), 62f, 4f),
            ("974-maple-west", 13f, V3(-16, 1.7f, -9), V3(-40, 3, -4), 70f, 8f),
            ("975-next-door", 13f, V3(2, 2.4f, -12), V3(-11, 2.6f, -2), 62f, 5f),
            ("976-back-yards", 13f, V3(-30, 6.5f, 22), V3(-29, 1, 4), 74f, 5f),
            ("977-maple-golden", 18.4f, V3(-12, 1.7f, -14.5f), V3(24, 3, -21), 66f, 14f),
            ("978-maple-night", 21.5f, V3(40, 1.7f, -12), V3(84, 3, -8), 66f, 12f),
            // Willow Heights.
            ("979-willow-gate", 13f, V3(40, 2, -106), V3(40, 4, -121), 66f, 12f),
            ("980-hillcrest", 13f, V3(46, 1.7f, -160), V3(100, 4, -157), 66f, 8f),
            ("981-hillcrest-north", 13f, V3(70, 1.8f, -165.3f), V3(70, 3.4f, -150), 82f, 5f),
            ("982-hillcrest-south", 13f, V3(64, 1.8f, -155), V3(64, 3.2f, -170), 82f, 5f),
            ("983-willow-green", 13f, V3(74, 2.2f, -204), V3(79, 2, -186), 72f, 6f),
            ("984-villa", 13f, V3(82, 1.8f, -201), V3(75, 3, -216), 72f, 6f),
            ("985-villa-pool", 13f, V3(82, 3.2f, -232.5f), V3(73, 1.8f, -221), 74f, 5f),
            ("986-willow-night", 21.5f, V3(92, 1.7f, -204), V3(62, 3.5f, -216), 70f, 14f),
            // The Flats.
            ("987-flats-street", 13f, V3(236, 1.7f, -110), V3(276, 3, -116), 70f, 14f),
            ("988-row-close", 13f, V3(217, 1.7f, -108.5f), V3(219, 2.6f, -102), 72f, 5f),
            ("989-stoops", 13f, V3(200, 1.7f, -110.5f), V3(196, 3, -121), 78f, 5f),
            ("990-motel", 13f, V3(254, 1.8f, -161.5f), V3(258.5f, 3, -176), 78f, 6f),
            ("991-alley", 13f, V3(198, 2.4f, -136), V3(240, 3, -140), 70f, 6f),
            ("992-vacant-lot", 13f, V3(252, 1.7f, -157), V3(252, 1.4f, -146), 74f, 5f),
            ("993-flats-golden", 18.4f, V3(203, 1.7f, -160), V3(262, 3, -164), 66f, 12f),
            ("994-motel-night", 21.5f, V3(252, 1.8f, -160), V3(260, 3.6f, -176), 78f, 12f),
        };

        /// Can you still get to the places in the neighborhoods that jobs send you to?
        void HoodWalks(System.Text.StringBuilder log)
        {
            foreach (var m in Markets) if (!Town.Walkable(m.At)) log.AppendLine("Walk: nobody can stand at " + m.Place + " " + m.At);
            foreach (var w in Town.FlatsWalls) if (!Town.Walkable(w)) log.AppendLine("Walk: wall spot in a house " + w);
            log.AppendLine("Walk: home door to across the street: " + WalkProbe(V3(5.5f, 0, -3), V3(5.5f, 0, -17)));
            log.AppendLine("Walk: villa door: " + WalkProbe(PocketPet.Town.VillaDoor + V3(0, 0, 0.6f), V3(77, 0, -206)));
            log.AppendLine("Walk: motel lot: " + WalkProbe(V3(256, 0, -164), V3(256, 0, -174)));
        }
    }
}
