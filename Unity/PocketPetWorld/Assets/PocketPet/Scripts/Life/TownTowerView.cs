using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The city you look down on from inside a tower, with the same walls, windows and roofs as downtown.
    public partial class Town
    {
        /// One tower for every box (its middle and size), all in one mesh.
        public static GameObject TowerView(Transform parent, string name, List<(Vector3 c, Vector3 s)> boxes)
        {
            var k = new Kit { Chart = true }; int[] tall = { 4, 5, 6, 7, 2, 4, 8 }, low = { 0, 1, 2, 3, 9, 10, 11 };
            for (int i = 0; i < boxes.Count; i++)
            {
                var (c, s) = boxes[i]; float y0 = c.y - s.y / 2, top = y0; var r = new Rect(c.x - s.x / 2, c.z - s.z / 2, s.x, s.z); var set = s.y > 56 || y0 > 20 ? tall : low; var look = LookOf(set[(i * 5 + i / 3) % set.Length]);
                if (y0 < 1)
                {
                    // Shops at the foot.
                    for (int q = 0; q < 4; q++) { var side = new Side(r, q); side.Wall(k, ShopWall, 0, side.Wide, 0, ShopTall, 0, i * 9, 0); }
                    Belt(k, look.Stone, r, ShopTall - 0.1f, ShopTall + 0.35f, 0.25f); top = ShopTall;
                }
                int floors = Mathf.Max(1, Mathf.RoundToInt((c.y + s.y / 2 - top) / look.Cell.y)); Shaft(k, look, r, top, floors, i, 0, false); float y = top + floors * look.Cell.y;
                if (s.y > 40) Belt(k, look.Stone, r, top + Mathf.Floor(floors * 0.7f) * look.Cell.y - 0.2f, top + Mathf.Floor(floors * 0.7f) * look.Cell.y + 0.2f, 0.3f);
                RoofTop(k, look, r, y, 1.0f, i, false);
            }
            return k.Build(parent, name, false, true);
        }
    }
}
