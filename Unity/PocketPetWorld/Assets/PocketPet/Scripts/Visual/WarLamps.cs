using UnityEngine;

namespace PocketPet
{
    /// What the lamps of a place under the ground do to somebody standing in it, meter by meter (people.bytes, worked out by
    /// Tools/blender/mine/bake.py): how much light, what color, and which way most of it comes from.
    public class WarLamps
    {
        int w, d; byte[] cells; Vector3 origin;

        public static WarLamps Load(string path, Vector3 origin)
        {
            var file = Resources.Load<TextAsset>(path); if (file == null) return null; var b = file.bytes; Resources.UnloadAsset(file);
            return new WarLamps { w = System.BitConverter.ToInt32(b, 0), d = System.BitConverter.ToInt32(b, 4), cells = b, origin = origin };
        }

        /// Light amounts, as the shader has them. pull: 0 from all sides alike, 1 from one lamp only.
        public void At(Vector3 p, out Vector3 way, out Color light, out float pull)
        {
            float x = p.x - origin.x - 0.5f, z = p.z - origin.z - 0.5f; int x0 = Mathf.FloorToInt(x), z0 = Mathf.FloorToInt(z); way = Vector3.zero; light = Color.clear; pull = 0; float sum = 0;
            for (int i = 0; i < 4; i++)
            {
                int cx = x0 + (i & 1), cz = z0 + (i >> 1); if (cx < 0 || cz < 0 || cx >= w || cz >= d) continue; int o = 8 + (cz * w + cx) * 6; if (cells[o] + cells[o + 1] + cells[o + 2] == 0) continue;     // rock
                float k = (1 - Mathf.Abs(x - cx)) * (1 - Mathf.Abs(z - cz)); sum += k; light += new Color(cells[o] / 255f, cells[o + 1] / 255f, cells[o + 2] / 255f).linear * (4 * k); pull += cells[o + 3] / 255f * k; way += Way(cells[o + 4] | cells[o + 5] << 8) * k;
            }
            if (sum < 0.001f) { way = Vector3.up; light = new Color(0.05f, 0.04f, 0.03f); return; }
            light *= 1 / sum; light.a = 1; pull /= sum; way = way.sqrMagnitude < 0.0001f ? Vector3.up : way.normalized;
        }

        static Vector3 Way(int code)
        {
            float a = code / 255 / 254f * 2 - 1, b = code % 255 / 254f * 2 - 1; var v = new Vector3(a, 1 - Mathf.Abs(a) - Mathf.Abs(b), b); float t = Mathf.Max(0, -v.y);
            v.x += v.x >= 0 ? -t : t; v.z += v.z >= 0 ? -t : t; return v.normalized;
        }
    }
}
