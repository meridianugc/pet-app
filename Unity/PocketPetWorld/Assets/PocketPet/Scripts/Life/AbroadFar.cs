using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The land past the part of a country that's switched on: plain ground and water in its right colors and
    /// heights, so from the air, a hilltop or a long street the country runs on to the horizon. Each tile's far
    /// ground shows only while the tile itself is off (Abroad.Stream). A belt round the edge is always there.
    public static class AbroadFar
    {
        const float Cell = 50, Belt = 1500, BeltCell = 250;

        /// `look` gives the ground at a local point: what it's made of and how high it is. `more` adds shapes of its
        /// own (small islands, say) to the far ground of the tile they stand on.
        public static IEnumerator Build(Abroad.Land l, Func<float, float, (Material m, float y)> look, Action<Func<float, float, Kit>> more = null, bool belted = true)
        {
            var root = new GameObject("Far land").transform; root.SetParent(l.Root, false);
            var area = Rect.MinMaxRect(l.Area.xMin - l.Origin.x, l.Area.yMin - l.Origin.y, l.Area.xMax - l.Origin.x, l.Area.yMax - l.Origin.y);
            // Past the edge the land goes on as it is at the edge.
            (Material m, float y) At(float x, float z) => look(Mathf.Clamp(x, area.xMin + 8, area.xMax - 8), Mathf.Clamp(z, area.yMin + 8, area.yMax - 8));
            void Lay(Kit k, float x, float z, float size)
            {
                var (m, _) = At(x + size / 2, z + size / 2); if (m == null) return;
                Vector3 Corner(float cx, float cz) => l.W(cx, At(cx, cz).y - 0.06f, cz);
                Vector3 a = Corner(x, z), b = Corner(x, z + size), c = Corner(x + size, z + size), d = Corner(x + size, z);
                Vector2 Uv(Vector3 p) => new Vector2(p.x - l.Origin.x, p.z - l.Origin.y) * 0.1f;
                k.Quad(m, a, b, c, d, Uv(a), Uv(b), Uv(c), Uv(d));
            }
            int n = 0; var extra = new Dictionary<Vector2Int, Kit>();
            Kit Extra(float x, float z) { var key = new Vector2Int(Mathf.FloorToInt((x + l.Origin.x) / Abroad.TileSize), Mathf.FloorToInt((z + l.Origin.y) / Abroad.TileSize)); return extra.TryGetValue(key, out var k) ? k : extra[key] = new Kit(); }
            more?.Invoke(Extra);
            foreach (var key in new List<Vector2Int>(l.Tiles.Keys))
            {
                float x0 = key.x * Abroad.TileSize - l.Origin.x, z0 = key.y * Abroad.TileSize - l.Origin.y;
                var k = extra.TryGetValue(key, out var had) ? had : new Kit();
                for (float x = x0; x < x0 + Abroad.TileSize - 1; x += Cell) for (float z = z0; z < z0 + Abroad.TileSize - 1; z += Cell) if (area.Contains(new Vector2(x + Cell / 2, z + Cell / 2))) Lay(k, x, z, Cell);
                var go = k.Build(root, "Far " + key, false, true); go.SetActive(false); l.Far[key] = go;
                if (++n % 24 == 0) yield return null;
            }
            if (!belted) yield break;
            // The belt, in pieces a thousand metres long.
            var belt = new Dictionary<Vector2Int, Kit>();
            for (float x = area.xMin - Belt; x < area.xMax + Belt; x += BeltCell)
                for (float z = area.yMin - Belt; z < area.yMax + Belt; z += BeltCell)
                {
                    if (area.Contains(new Vector2(x + BeltCell / 2, z + BeltCell / 2))) continue;
                    var key = new Vector2Int(Mathf.FloorToInt(x / 1000), Mathf.FloorToInt(z / 1000)); if (!belt.TryGetValue(key, out var k)) belt[key] = k = new Kit();
                    Lay(k, x, z, BeltCell);
                }
            yield return null;
            foreach (var kv in belt) kv.Value.Build(root, "Belt " + kv.Key, false, true);
        }
    }
}
