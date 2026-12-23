using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay at eye level: OnlyShots "baycity" is the streets, bridges and nature, "baycity2"
    /// stands in front of every business.
    public partial class Life
    {
        (string name, float hour, Vector3 eye, Vector3 target, float fov, float wait)[] BayViews(bool shops, System.Text.StringBuilder log)
        {
            if (shops)
            {
                var list = new List<(string, float, Vector3, Vector3, float, float)>(); int n = 800;
                foreach (var s in Town.BaySites)
                {
                    if (n >= 820) break;   // the rest are in other places
                    var ahead = Quaternion.Euler(0, s.Face, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, ahead);
                    log.AppendLine($"{s.Id}: door {s.Door:0.0} stand {s.Stand:0.0} face {s.Face:0}, 5 m to the door: {WalkProbe(s.Stand - ahead * 5, s.Stand)}");
                    list.Add(($"{n++}-{s.Id}", n % 6 == 0 ? 21f : 13f, s.Door - ahead * 13 + side * 6 + Vector3.up * 1.8f, s.Door + ahead * 3 - side * 1.5f + Vector3.up * 4, 68, 7));
                }
                return list.ToArray();
            }
            foreach (var m in Markets) if (m.City == "Silver Bay") log.AppendLine($"buyers, {m.Crew}: {(Town.Walkable(m.At) ? "clear" : "blocked")}, from 4 m each way: {WalkProbe(m.At + V3(4, 0, 0), m.At)} / {WalkProbe(m.At - V3(4, 0, 0), m.At)}");
            foreach (var (what, a, b) in new[] { ("Bay Bridge", V3(740, 0, -295), V3(890, 0, -295)), ("bridge walk", V3(752, 0, -302), V3(886, 0, -302)), ("tunnel", V3(890, 0, 40), V3(975, 0, 40)), ("tunnel walk", V3(906, 0, 46), V3(972, 0, 46)), ("truss bridge", V3(745, 0, 40), V3(890, 0, 40)), ("riverwalk", V3(883, 0, 60), V3(883, 0, 280)), ("fairway 1", V3(936, 0, 330), V3(936, 0, 460)) }) log.AppendLine($"{what}: {WalkProbe(a, b)}");
            return new (string, float, Vector3, Vector3, float, float)[]
            {
                ("770-bay-bridge", 13, V3(745, 9, -262), V3(830, 14, -300), 60, 14), ("771-on-the-bridge", 13, V3(764, 1.8f, -297), V3(850, 14, -295), 66, 6), ("772-port-ship", 13, V3(812, 6, -306), V3(846, 10, -345), 72, 6),
                ("773-port-street", 13, V3(968, 4, -386), V3(1010, 4, -350), 64, 8), ("774-truss", 13, V3(750, 5, 52), V3(790, 5, 40), 62, 8), ("775-ridge", 13, V3(870, 5, 20), V3(930, 12, 44), 66, 6), ("776-in-the-tunnel", 13, V3(916, 1.8f, 38), V3(960, 3, 41), 66, 5),
                ("777-riverwalk", 17.5f, V3(884, 1.8f, 62), V3(886, 1.8f, 100), 62, 8), ("778-hills-street", 13, V3(1412, 1.7f, -52), V3(1436, 4, -36), 72, 8), ("779-hills-row", 13, V3(1440, 26, 175), V3(1440, 0, 200), 72, 6), ("780-hills-front", 13, V3(1404, 1.7f, -56), V3(1430, 3, -70), 72, 5),
                ("781-clubhouse", 13, V3(1218, 3, 330), V3(1262, 6, 348), 62, 8), ("782-club-terrace", 13, V3(1290, 2.5f, 366), V3(1268, 3, 344), 66, 5), ("783-golf", 13, V3(1012, 9, 316), V3(1000, 0, 370), 62, 8),
                ("784-old-town", 13, V3(1062, 1.7f, -58), V3(1110, 6, -46), 66, 9), ("785-old-town-north", 13, V3(1066, 1.7f, 46), V3(1120, 7, 60), 66, 8), ("786-downtown", 13, V3(1232, 1.7f, -54), V3(1290, 22, -20), 70, 9), ("787-downtown-avenue", 13, V3(1230, 1.7f, -60), V3(1229, 20, 40), 66, 6),
                ("788-arena-side", 20, V3(1310, 1.7f, -300), V3(1350, 10, -330), 70, 8), ("789-skyline", 13, V3(735, 24, -130), V3(1150, 30, -60), 55, 8), ("790-skyline-golden", 18.4f, V3(735, 24, -130), V3(1150, 30, -60), 55, 10), ("791-street-night", 21.5f, V3(1062, 1.7f, -58), V3(1110, 6, -46), 66, 10), ("792-downtown-night", 21.5f, V3(1232, 1.7f, -54), V3(1290, 22, -20), 70, 9),
            };
        }
    }
}
