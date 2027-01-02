using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Eye-level screenshots of the streets of Italia and Sverige (OnlyShots "italy", "italycoast",
    /// "sweden", "swedenwild", and the countryside in "italyroads" and "swedenroads"; pictures 1000-1079 and 1180-1209), with draw counts and door checks in the report.
    /// Eye and target are local to the country, heights above the ground there.
    public partial class Life
    {
        static (string name, string land, float hour, Vector3 eye, Vector3 target, float fov)[] AbroadViews(string tour) => tour switch
        {
            "italy" => new[]
            {
                ("1000-old-street", "italy", 13f, V3(-698, 1.7f, -60), V3(-702, 6, 20), 66f),
                ("1001-shop-close", "italy", 13f, V3(-698.4f, 1.7f, -52), V3(-706, 2.6f, -46), 70f),
                ("1002-corner", "italy", 13f, V3(-693, 1.7f, 6), V3(-714, 8, -16), 72f),
                ("1003-avenue", "italy", 13f, V3(4, 1.7f, 210), V3(-4, 8, 300), 66f),
                ("1004-piazza-lunga", "italy", 13f, V3(-50, 1.8f, -130), V3(-50, 5, -250), 70f),
                ("1005-rotonda", "italy", 13f, V3(-150, 1.8f, 150), V3(-150, 12, 60), 70f),
                ("1006-fontana", "italy", 13f, V3(-250, 1.8f, 414), V3(-250, 8, 470), 74f),
                ("1007-scalinata", "italy", 13f, V3(-66, 1.8f, 508), V3(-50, 16, 620), 66f), ("2835-steps-terrace", "italy", 13f, V3(-60, 17.2f, 645), V3(-48, 13, 560), 74f), ("2836-rotonda-inside", "italy", 13f, V3(-150, 2.3f, 30), V3(-146, 13, 60), 84f), ("2837-basilica-nave", "italy", 13f, V3(650, 3.3f, 395), V3(650, 13, 455), 76f), ("2838-basilica-crossing", "italy", 13f, V3(641, 3.3f, 436), V3(650, 15, 470), 78f), ("2839-piazza-lunga", "italy", 13f, V3(-34, 1.7f, -215), V3(-97, 8, -250), 72f),
                ("1008-arena", "italy", 13f, V3(-500, 1.8f, 190), V3(-500, 18, 300), 74f),
                ("1009-foro", "italy", 13f, V3(-410, 1.8f, 60), V3(-510, 6, 110), 66f),
                ("1010-san-aurelio", "italy", 13f, V3(650, 1.8f, 130), V3(650, 30, 400), 74f),
                ("1011-river-bridge", "italy", 13f, V3(352, 1.8f, 130), V3(396, -2, 196), 74f),
                ("1012-villa-borghi", "italy", 13f, V3(204, 1.7f, 872), V3(250, 0.4f, 905), 72f),
                ("1013-stazione", "italy", 13f, V3(900, 1.8f, -590), V3(900, 10, -690), 74f),
                ("1014-rooftops", "italy", 17.6f, V3(-300, 60, -160), V3(-60, 10, 60), 62f),
                ("1015-golden-street", "italy", 18.4f, V3(-598, 1.7f, -150), V3(-602, 6, -60), 66f),
                ("1016-night-street", "italy", 21.5f, V3(-698, 1.7f, -60), V3(-702, 6, 20), 66f),
                ("1017-night-fontana", "italy", 21.5f, V3(-250, 1.8f, 414), V3(-250, 8, 470), 74f),
            },
            "italycoast" => new[]
            {
                ("1020-positina-from-beach", "italy", 13f, V3(-2658, 2, 650), V3(-2500, 10, 600), 74f),
                ("1021-positina-lane", "italy", 13f, V3(-2424, 2, 383), V3(-2520, 3, 383), 74f),
                ("1022-costa-limone", "italy", 13f, V3(-2632, 1.8f, 745), V3(-2652, 0.8f, 660), 66f),
                ("1023-hill-farm", "italy", 13f, V3(1885, 3, 590), V3(1960, 3, 660), 70f),
                ("1024-montecielo-gate", "italy", 13f, V3(2300, 2, 905), V3(2300, 12, 960), 74f),
                ("1025-montecielo-square", "italy", 13f, V3(2300, 1.8f, 1000), V3(2318, 10, 1050), 78f),
                ("1026-montecielo-far", "italy", 17.6f, V3(2160, 22, 760), V3(2300, 14, 1020), 55f),
                ("1027-piazza-leone", "italy", 13f, V3(2520, 1.8f, -1050), V3(2440, 10, -1075), 70f),
                ("1028-grand-canal", "italy", 13f, V3(2150, 3.4f, -546), V3(2260, 4, -536), 70f),
                ("1029-little-canal", "italy", 13f, V3(2092, 2.4f, -656), V3(2092, 3, -720), 74f),
                ("1030-laguna-air", "italy", 17.6f, V3(2050, 70, -760), V3(2360, 0, -640), 60f),
                ("1031-canal-night", "italy", 21.5f, V3(2150, 3.4f, -546), V3(2260, 4, -536), 70f),
                ("1035-villa-lake", "italy", 13f, V3(262, 1.8f, 972), V3(284, 3, 1020), 70f),
                ("1032-airport-curb", "italy", 13f, V3(-2118, 2, -999), V3(-2160, 5, -1020), 78f),
                ("1033-airport-gate", "italy", 13f, V3(-2132, 3, -1094), V3(-2164, 4, -1122), 76f),
                ("1034-airport-air", "italy", 17.6f, V3(-2350, 40, -930), V3(-2150, 6, -1070), 60f),
            },
            "sweden" => new[]
            {
                ("1040-norrmalm-street", "sweden", 13f, V3(-398, 1.7f, 410), V3(-402, 7, 500), 66f),
                ("1041-shop-close", "sweden", 13f, V3(-398.4f, 1.7f, 420), V3(-407, 2.6f, 427), 70f),
                ("1042-corner", "sweden", 13f, V3(-293, 1.7f, 556), V3(-316, 9, 534), 72f),
                ("1043-stortorget", "sweden", 13f, V3(-30, 1.8f, -50), V3(-24, 6, -108), 78f),
                ("1044-old-lane", "sweden", 13f, V3(-130, 1.7f, -106), V3(-130, 5, -50), 72f),
                ("1045-old-lane-shop", "sweden", 13f, V3(-90, 1.7f, -110), V3(-130, 3, -110.5f), 72f),
                ("1046-slottet", "sweden", 13f, V3(-92, 1.8f, -34), V3(-101, 9, 33), 74f),
                ("1047-storkyrkan", "sweden", 13f, V3(-6, 1.8f, -47), V3(30, 24, -18), 84f),
                ("1048-riddaro", "sweden", 13f, V3(-306, 1.8f, -106), V3(-340, 22, -50), 78f),
                ("1049-stadshuset", "sweden", 13f, V3(-604, 1.8f, 63.5f), V3(-700, 28, 86), 78f),
                ("1050-varuhuset", "sweden", 13f, V3(100, 1.8f, 246), V3(104, 9, 268), 84f),
                ("1051-kungsparken", "sweden", 13f, V3(246, 1.8f, 168), V3(252, 4, 250), 70f),
                ("1052-konserthuset", "sweden", 13f, V3(-150, 1.8f, 362), V3(-150, 8, 430), 74f),
                ("1053-glastorget", "sweden", 13f, V3(150, 1.8f, 460), V3(150, 14, 510), 78f),
                ("1054-tall-ship", "sweden", 13f, V3(320, 2, -68), V3(290, 12, -36), 80f),
                ("1055-bridge", "sweden", 13f, V3(-30, 2, 96), V3(20, 0, 146), 72f),
                ("1056-old-town-air", "sweden", 17.6f, V3(-60, 62, -270), V3(-20, 6, -40), 62f),
                ("1057-night-street", "sweden", 21.5f, V3(-398, 1.7f, 410), V3(-402, 7, 500), 66f),
                ("1058-night-stortorget", "sweden", 21.5f, V3(-30, 1.8f, -46), V3(-30, 6, -108), 78f),
            },
            "swedenroads" => new[]
            {
                ("1180-ekby-street", "sweden", 13f, V3(1650, 1.8f, 641), V3(1760, 3, 650), 62f),
                ("1181-ekby-air", "sweden", 13f, V3(1720, 14, 610), V3(1690, 1, 676), 62f),
                ("1182-church", "sweden", 13f, V3(1975, 2, 1412), V3(1925, 12, 1400), 66f),
                ("1183-forestry-yard", "sweden", 13f, V3(-2151, 1.8f, -575), V3(-2185, 1.5f, -545), 64f),
                ("1184-campsite", "sweden", 13f, V3(-1698, 2, 1075), V3(-1760, 1, 1058), 64f),
                ("1185-airfield-from-runway", "sweden", 13f, V3(-2600, 7, -1251), V3(-2200, 0, -1245), 62f),
                ("1186-apron-air", "sweden", 13f, V3(-2150, 14, -1175), V3(-2150, 8, -1060), 62f),
                ("1187-farm-air", "sweden", 13f, V3(-2150, 90, -420), V3(-2150, 0, -250), 70f),
                ("1188-fields-air", "sweden", 13f, V3(2300, 120, 520), V3(2300, 0, 660), 80f),
                ("1189-country-road", "sweden", 13f, V3(2200, 1.8f, 641), V3(2300, 3, 645), 62f),
                ("1190-woods-air", "sweden", 13f, V3(2850, 180, 700), V3(2700, 0, 500), 80f),
                ("1191-runway", "sweden", 13f, V3(-2640, 9, -1251), V3(-2400, 0, -1249), 62f),
                ("1192-runway-air", "sweden", 13f, V3(-2700, 40, -1330), V3(-2560, 0, -1240), 62f),
                ("1193-terminal-sign", "sweden", 13f, V3(-2150, 15, -1150), V3(-2150, 15, -1060), 46f),
                ("1194-homestead", "sweden", 13f, V3(2700, 22, 600), V3(2640, 0, 540), 70f),
                ("1195-snow-road", "norrland", 13f, V3(200, 1.8f, -221), V3(60, 4, -230), 66f),
                ("1196-snow-woods-air", "norrland", 13f, V3(0, 70, -60), V3(-120, 0, -240), 72f),
                ("1196-forest-road", "sweden", 13f, V3(-2151.6f, 1.7f, -360), V3(-2150, 3, -260), 64f),
                ("1197-lake-road", "sweden", 13f, V3(-2500, 1.8f, -700), V3(-2620, 2, -790), 70f),
                ("1198-city-from-the-bridge", "sweden", 13f, V3(-1000, 3, 60), V3(-300, 8, 40), 60f),
                ("1199-city-from-the-air", "sweden", 13f, V3(-900, 110, -330), V3(0, 0, 200), 62f),
            },
            // The railway stations of Stockholm and Kiruna.
            "swedenrail" => new[]
            {
                ("1300-centralen-square", "sweden", 13f, V3(122, 1.7f, 762), V3(100, 11, 826), 78f),
                ("1301-centralen-street", "sweden", 13f, V3(100, 1.7f, 700), V3(100, 12, 826), 60f),
                ("1302-centralen-hall", "sweden", 13f, V3(70, 1.7f, 834), V3(114, 7, 854), 80f),
                ("1303-centralen-platforms", "sweden", 13f, V3(100, 1.7f, 875), V3(100, 3.4f, 912), 78f),
                ("1304-centralen-tracks", "sweden", 13f, V3(84, 5, 1044), V3(100, 5, 982), 66f),
                ("1305-centralen-side", "sweden", 13f, V3(-1, 1.7f, 770), V3(20, 6, 850), 74f),
                ("1306-centralen-passage", "sweden", 13f, V3(2, 1.7f, 850), V3(60, 4, 850), 74f),
                ("1307-centralen-air", "sweden", 16.6f, V3(240, 80, 700), V3(100, 5, 920), 62f),
                ("1308-hill-air", "sweden", 13f, V3(300, 70, 1080), V3(100, 6, 1290), 64f),
                ("1309-ring-road", "sweden", 13f, V3(-30, 3, 1296), V3(100, 11, 1310), 66f),
                ("1310-varuhuset", "sweden", 13f, V3(100, 1.8f, 246), V3(104, 9, 268), 84f),
                ("1311-kiruna-station", "norrland", 11f, V3(578, 1.8f, -334), V3(604, 5, -314), 78f),
                ("1312-kiruna-platform", "norrland", 11f, V3(610, 1.7f, -333), V3(660, 3, -333), 74f),
                ("1313-kiruna-ore", "norrland", 11f, V3(530, 1.8f, -334), V3(470, 2, -345), 70f),
                ("1314-kiruna-air", "norrland", 11f, V3(560, 50, -420), V3(690, 2, -330), 62f),
                ("1315-kiruna-cutting", "norrland", 11f, V3(1530, 2.4f, -330), V3(1610, 4, -333), 60f),
                ("1316-kiruna-fell-air", "norrland", 11f, V3(1420, 60, -460), V3(1600, 6, -330), 62f),
                ("1317-kiruna-night", "norrland", 22f, V3(606, 1.7f, -330), V3(700, 9, -334), 76f),
            },
            "italyroads" => new[]
            {
                ("1200-airport-road", "italy", 13f, V3(-2147, 1.8f, -760), V3(-2150, 3, -640), 66f),
                ("1201-airport-air", "italy", 13f, V3(-2300, 70, -800), V3(-2100, 0, -620), 72f),
                ("1202-wine-road", "italy", 13f, V3(1560, 1.8f, 598), V3(1700, 3, 602), 66f),
                ("1203-vineyards-air", "italy", 13f, V3(1650, 60, 480), V3(1750, 0, 640), 72f),
                ("1204-olive-road", "italy", 13f, V3(-1716, 1.8f, 420), V3(-1716, 3, 560), 66f),
                ("1205-olive-air", "italy", 13f, V3(-1800, 70, 380), V3(-1650, 0, 560), 72f),
                ("1206-city-from-the-road", "italy", 13f, V3(-2000, 40, 100), V3(-600, 0, 100), 60f),
            },
            _ => new[]
            {
                ("1210-quay", "sweden", 13f, V3(-90, 1.8f, 143), V3(-40, 1, 148), 74f),
                ("1211-quay-air", "sweden", 13f, V3(-190, 26, 110), V3(-120, 0, 150), 70f),
                ("1212-corner-house-back", "sweden", 13f, V3(-148, 2, -644), V3(-148, 4, -637), 74f),
                ("1213-arena-gates", "italy", 13f, V3(-420, 1.8f, 238), V3(-450, 3, 252), 70f),
                ("1214-arena-broken-end", "italy", 13f, V3(-497, 1.8f, 232), V3(-512, 6, 246), 78f),
                ("1060-tivoli-gate", "sweden", 13f, V3(1022, 1.8f, -40), V3(1070, 11, -30), 76f),
                ("1061-carousel", "sweden", 13f, V3(1134, 2, -116), V3(1152, 4, -98), 76f),
                ("1062-gamlegard", "sweden", 13f, V3(722, 1.8f, -150), V3(750, 2.4f, -130), 72f),
                ("1063-windmill", "sweden", 13f, V3(914, 1.8f, 28), V3(930, 7, 50), 72f),
                ("1064-regalskeppet", "sweden", 13f, V3(560, 1.8f, -46), V3(550, 18, -90), 80f),
                ("1065-nordic-museum", "sweden", 13f, V3(560, 1.8f, -28), V3(572, 18, 20), 80f),
                ("1066-villa-djuro", "sweden", 13f, V3(662, 1.8f, 54), V3(672, 3.4f, 74), 74f),
                ("1067-utsikten", "sweden", 17.6f, V3(-330, 2, -436), V3(-250, -4, -300), 66f),
                ("1068-arenan", "sweden", 13f, V3(500, 1.8f, -796), V3(500, 16, -880), 74f),
                ("1069-lake-cabin", "sweden", 13f, V3(-2696, 2.4f, -826), V3(-2694, 2, -850), 78f),
                ("1070-islet", "sweden", 13f, V3(2080, 9, -640), V3(2160, 1, -600), 66f),
                ("1080-airport-north", "sweden", 13f, V3(-2118, 2, -999), V3(-2160, 5, -1020), 78f),
                ("1071-lighthouse", "sweden", 17.6f, Vector3.zero, Vector3.zero, 66f),
                ("1072-kiruvik-street", "norrland", 11f, V3(476, 1.8f, -221), V3(540, 4, -214), 70f),
                ("1073-kiruvik-house", "norrland", 11f, V3(497, 1.8f, -221), V3(508, 3, -209), 72f),
                ("1074-kiruvik-church", "norrland", 11f, V3(588, 1.8f, 26), V3(612, 14, 66), 80f),
                ("1075-station-train", "norrland", 11f, V3(578, 1.8f, -334), V3(604, 5, -314), 78f),
                ("1076-ice-hotel", "norrland", 11f, V3(-216, 1.8f, -288), V3(-200, 4, -314), 78f),
                ("1077-huskies", "norrland", 11f, V3(1106, 1.5f, -134), V3(1098, 0.6f, -146), 70f),
                ("1078-reindeer", "norrland", 11f, V3(1050, 1.7f, 226), V3(1062, 1.2f, 256), 60f),
                ("1079-kiruvik-aurora", "norrland", 23f, V3(476, 1.8f, -221), V3(540, 14, -200), 78f),
            },
        };

        IEnumerator AbroadShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder();
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            CameraRig.ThirdPerson = true;
            Abroad.Land land = null;
            foreach (var v in AbroadViews(OnlyShots))
            {
                if (land == null || land.Id != v.land)
                {
                    if (land != null) { land.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(land); }
                    land = Abroad.Lands.Find(l => l.Id == v.land);
                    float began = Time.realtimeSinceStartup;
                    yield return BuildLand(land, null);
                    Abroad.Here = land; Save.abroad = land.Id;
                    land.Root.gameObject.SetActive(true);
                    log.AppendLine($"{land.Name} built in {Time.realtimeSinceStartup - began:0} s, {PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved");
                    DoorChecks(land, log);
                    if (land.Id == "norrland" && Norrland.Sky != null) Norrland.Sky.Strength = 0;
                }
                Vector3 W(Vector3 p) => land.W(p.x, Abroad.H(land.Origin.x + p.x, land.Origin.y + p.z) + p.y, p.z);
                Vector3 eye = W(v.eye), target = W(v.target);
                if (v.name.Contains("islet") && Norrhamn.Doors.TryGetValue("home4", out var cabin)) { target = cabin.Door + Vector3.up * 2; eye = cabin.Door + V3(-11, 3, -17); }
                if (v.name.Contains("lighthouse")) { target = Norrhamn.Lighthouse + Vector3.up * 11; eye = Norrhamn.Lighthouse + V3(-24, 5, -20); }
                Save.minute = v.hour * 60;
                if (v.name.Contains("aurora") && Norrland.Sky != null) Norrland.Sky.Strength = 1;
                var back = eye - (target - eye).normalized * 3;
                You.ResetAll(); You.Grid = null; You.Place(new Vector3(back.x, Abroad.H(back.x, back.z), back.z), 0);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = v.fov; Rig.Cam.nearClipPlane = v.name.Contains("close") ? 0.3f : 1;   // far from the middle of the world, a near plane this far out keeps OpenGL's depth steady; the phone doesn't need it
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                // Put the streets up in one go: at these frame rates the usual few milliseconds a frame would take all day.
                yield return null;
                Abroad.Stream(back);
                PocketPet.Town.EuroRush = true; PocketPet.Town.EuroWorst = 0;
                for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, back, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; }
                PocketPet.Town.EuroRush = false;
                yield return snap(v.name, 3f);
                log.AppendLine($"{v.name}: draws {draws.LastValue}, triangles {tris.LastValue}, {PerfLog.UsedGb:0.00} GB, blocks {PocketPet.Town.EuroBlocksUp}, sides {PocketPet.Town.EuroFacesUp}, hidden {PocketPet.Town.EuroHidden}{(Town.Walkable(new Vector3(eye.x, 0, eye.z)) ? "" : ", nobody could stand here")}");
                File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString());
            }
            Rig.Mode = CameraRig.View.Overview;
        }

        /// Is there still a clear place to stand at every door, counter and map spot?
        void DoorChecks(Abroad.Land land, System.Text.StringBuilder log)
        {
            int n = 0, bad = 0;
            void Check(string what, bool ok, Vector3 at) { n++; if (ok && Town.Walkable(at)) return; if (ok) { float feet = Abroad.Feet; Abroad.Feet = at.y; bool there = Town.Walkable(at); Abroad.Feet = feet; if (there) return; } bad++; log.AppendLine($"    can't stand at {what} {at.x - land.Origin.x:0.0},{at.z - land.Origin.y:0.0}{(ok ? "" : " (no door found)")}"); }
            var doors = DoorsOf(land.Id); if (EuroCity.Of(land.Id) is EuroCity city) foreach (var c in city.Counters) Check("counter " + c.name, c.at.Ok, c.at.Stand);
            foreach (var d in doors) Check("door " + d.Key, d.Value.Ok, d.Value.Stand);
            if (land.Id == "italy") foreach (var c in Aurelia.Counters) Check("counter " + c.kind, c.at.Ok, c.at.Stand);
            if (land.Id == "sweden") foreach (var c in Norrhamn.Counters) Check("counter " + c.kind, c.at.Ok, c.at.Stand);
            foreach (var s in land.Spots) Check("spot " + s.Item1, true, s.Item2);
            log.AppendLine($"    {n - bad} of {n} doors, counters and map spots can be reached");
        }
    }
}
