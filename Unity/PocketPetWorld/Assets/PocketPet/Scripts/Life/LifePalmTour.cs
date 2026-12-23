using UnityEngine;

namespace PocketPet
{
    /// The Palm Shores picture tours: "palmtown" (the streets), "palmbeach" (sand, harbor, coast road)
    /// and "palmnight".
    public partial class Life
    {
        bool PalmTour => OnlyShots.StartsWith("palm") && OnlyShots != "palm";

        static (string name, float hour, Vector3 eye, Vector3 target, float fov, float wait)[] PalmViews(string tour)
        {
            if (tour == "palmtown") return new[]
            {
                ("10-surf-street", 13f, V3(-20, 1.7f, -642), V3(20, 3, -626), 66f, 14f),
                ("11-surf-houses", 13f, V3(-60, 1.7f, -540), V3(-40, 3, -552), 66f, 6f),
                ("12-skate-park", 13f, V3(-86, 3, -550), V3(-30, 1, -592), 66f, 8f),
                ("13-food-trucks", 13f, V3(76, 1.7f, -612), V3(112, 2, -592), 66f, 8f),
                ("14-strip-sunset", 13f, V3(440, 1.7f, -540), V3(500, 7, -550), 64f, 12f),
                ("15-strip-corner", 13f, V3(446, 1.7f, -542), V3(462, 7, -528), 68f, 5f),
                ("16-strip-lot", 13f, V3(500, 2.5f, -592), V3(540, 3, -575), 66f, 5f),
                ("17-boardwalk-block", 13f, V3(214, 1.8f, -649), V3(240, 5, -631), 66f, 10f),
                ("18-plaza", 13f, V3(318, 2, -644), V3(300, 3, -615), 68f, 6f),
                ("19-mini-golf", 13f, V3(212, 5, -616), V3(245, 1, -600), 64f, 5f),
                ("20-resort", 13f, V3(226, 2, -545), V3(262, 22, -505), 74f, 12f),
                ("21-resort-pool", 13f, V3(222, 2.4f, -531), V3(250, 2, -520), 66f, 5f),
                ("22-resort-door", 13f, V3(255, 1.8f, -528), V3(260, 3, -515), 66f, 5f),
                ("23-harbor-sheds", 13f, V3(612, 1.8f, -645), V3(640, 5, -628), 66f, 10f),
                ("24-boat-yard", 13f, V3(676, 4, -606), V3(630, 3, -592), 66f, 6f),
                ("25-from-above", 13f, V3(150, 75, -760), V3(280, 0, -580), 60f, 10f),
                ("26-strip-above", 13f, V3(640, 60, -720), V3(520, 0, -560), 60f, 10f),
                ("27-golden", 18.4f, V3(330, 2, -649), V3(260, 8, -600), 66f, 12f),
            };
            if (tour == "palmbeach") return new[]
            {
                ("30-boardwalk", 13f, V3(180, 1.8f, -650), V3(230, 1.5f, -656), 66f, 14f),
                ("31-camps", 13f, V3(200, 1.8f, -676), V3(225, 0.6f, -672), 64f, 5f),
                ("32-tower", 13f, V3(217, 1.8f, -679), V3(210, 3, -668), 64f, 5f),
                ("33-surf-shack", 13f, V3(-14, 1.8f, -652), V3(-10, 2, -661), 70f, 10f),
                ("34-tiki", 13f, V3(248, 1.8f, -655), V3(255, 2, -663), 70f, 10f),
                ("35-ride-and-roll", 13f, V3(135, 1.8f, -653), V3(142, 1.5f, -660), 70f, 8f),
                ("36-volleyball", 13f, V3(100, 1.8f, -684), V3(112, 1, -675), 64f, 5f),
                ("37-quay", 13f, V3(690, 1.8f, -668), V3(630, 2, -680), 66f, 10f),
                ("38-dock", 13f, V3(604, 1.7f, -690), V3(624, 1, -720), 64f, 5f),
                ("39-boats", 13f, V3(642, 2.5f, -688), V3(634, 0.5f, -708), 60f, 5f),
                ("40-helicopter", 13f, V3(703, 1.8f, -658), V3(712, 1.6f, -667), 56f, 6f),
                ("41-air-tours", 13f, V3(712, 1.8f, -650), V3(735, 3, -660), 66f, 5f),
                ("42-coast-bridge", 13f, V3(752, 1.8f, -557), V3(830, 6, -560), 66f, 10f),
                ("43-tunnel", 13f, V3(948, 1.8f, -558), V3(980, 5, -560), 66f, 10f),
                ("44-in-tunnel", 13f, V3(976, 1.8f, -560), V3(1000, 3, -560), 70f, 4f),
                ("45-lookout", 13f, V3(1050, 2, -567), V3(1068, 1, -580), 70f, 8f),
                ("46-cliffs", 13f, V3(1000, 14, -770), V3(1050, 5, -650), 62f, 10f),
                ("47-sea-view", 13f, V3(300, 25, -800), V3(260, 8, -600), 60f, 8f),
                ("48-beach-golden", 18.4f, V3(150, 1.8f, -688), V3(255, 3, -664), 60f, 12f),
                ("49-harbor-golden", 18.4f, V3(600, 3, -668), V3(680, 3, -700), 62f, 10f),
            };
            return new[]
            {
                ("60-strip-night", 21.5f, V3(440, 1.7f, -540), V3(500, 7, -550), 64f, 14f),
                ("61-strip-sea-night", 21.5f, V3(446, 1.8f, -644), V3(480, 6, -630), 66f, 8f),
                ("62-boardwalk-night", 21.5f, V3(214, 1.8f, -649), V3(240, 5, -631), 66f, 10f),
                ("63-resort-night", 21.5f, V3(226, 2, -545), V3(262, 22, -505), 74f, 10f),
                ("64-pool-night", 21.5f, V3(236, 2, -531), V3(258, 3, -520), 66f, 5f),
                ("65-tiki-night", 21.5f, V3(248, 1.8f, -655), V3(255, 2, -663), 70f, 8f),
                ("66-bonfire", 21.5f, V3(268, 1.8f, -687), V3(260, 0.8f, -682), 64f, 6f),
                ("67-harbor-night", 21.5f, V3(612, 1.8f, -652), V3(650, 5, -630), 66f, 10f),
                ("68-surf-night", 21.5f, V3(-20, 1.7f, -642), V3(20, 3, -626), 66f, 10f),
                ("69-above-night", 21.5f, V3(150, 75, -760), V3(280, 0, -580), 60f, 10f),
                ("70-tunnel-night", 21.5f, V3(960, 1.8f, -558), V3(980, 5, -560), 66f, 10f),
                ("71-strip-dusk", 19.3f, V3(500, 1.8f, -540), V3(450, 7, -528), 66f, 10f),
            };
        }
    }
}
