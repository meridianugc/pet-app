using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The rock point Cliffside Manor stands on: how high the ground is (the driveway climbs 12 m
    /// from Shore Boulevard to the motor court), and where the walls, furniture and cliff edges are.
    /// Both come from a map baked from the 3D model (Tools/blender/malibu/exportall.py mask), so
    /// cars, people and the camera agree with what you see, inside the house too.
    public static class Manor
    {
        public static Rect Area { get; private set; }
        /// Cars on show in the garage (added when the house is built).
        public static readonly List<Rect> Extra = new List<Rect>();
        /// The front doors only let you through once the house is yours.
        public static bool DoorsOpen;

        /// Model coordinates to world: the model's origin sits by Shore Boulevard.
        public static Vector3 At(float x, float y, float up = 0) => new Vector3(x - 150, up, y - 650);
        public static readonly Vector3 Court = At(4, -60), Rotunda = At(4, -93), Pool = At(28, -88);
        public const float Top = 12.06f;

        static ushort[] height;
        static byte[] flags;
        static float cell;
        static int nx, nz;

        static bool Ready()
        {
            if (height != null) return nx > 0;
            height = new ushort[0];
            var asset = Resources.Load<TextAsset>("PocketPet/manor-walk");
            if (asset == null) { Debug.LogError("[PocketPet] manor-walk is missing"); return false; }
            var b = asset.bytes;
            float x0 = System.BitConverter.ToSingle(b, 0), z0 = System.BitConverter.ToSingle(b, 4);
            cell = System.BitConverter.ToSingle(b, 8);
            nx = System.BitConverter.ToInt32(b, 16); nz = System.BitConverter.ToInt32(b, 20);
            height = new ushort[(nx + 1) * (nz + 1)];
            System.Buffer.BlockCopy(b, 24, height, 0, height.Length * 2);
            flags = new byte[nx * nz];
            System.Buffer.BlockCopy(b, 24 + height.Length * 2, flags, 0, flags.Length);
            Area = new Rect(x0, z0, nx * cell, nz * cell);
            return true;
        }

        // The coarse test comes first: this is asked for every car and every step, all over the map.
        public static bool In(float x, float z) => x > -199 && x < -102 && z < -646 && z > -765 && Ready() && x > Area.xMin && x < Area.xMax && z > Area.yMin && z < Area.yMax;
        public static bool In(Vector3 p) => In(p.x, p.z);

        public static float H(float x, float z)
        {
            if (!In(x, z)) return 0;
            float u = (x - Area.xMin) / cell, v = (z - Area.yMin) / cell;
            int i = Mathf.Clamp((int)u, 0, nx - 1), j = Mathf.Clamp((int)v, 0, nz - 1);
            u -= i; v -= j;
            int w = nx + 1, k = j * w + i;
            return Mathf.Lerp(Mathf.Lerp(height[k], height[k + 1], u), Mathf.Lerp(height[k + w], height[k + w + 1], u), v) * 0.01f;
        }

        static byte Flag(float x, float z)
        {
            int i = Mathf.Clamp((int)((x - Area.xMin) / cell), 0, nx - 1), j = Mathf.Clamp((int)((z - Area.yMin) / cell), 0, nz - 1);
            return flags[j * nx + i];
        }

        /// A wall, a sofa, the pool, the cliff edge, or the front doors of a house that isn't yours.
        public static bool Blocked(Vector2 p)
        {
            if (!In(p.x, p.y)) return false;
            byte f = Flag(p.x, p.y);
            if ((f & 1) != 0 || (f & 2) != 0 && !DoorsOpen) return true;
            foreach (var r in Extra) if (r.Contains(p)) return true;
            return false;
        }

        /// Is p under the roofs of the main floor?
        public static bool Indoors(Vector3 p)
        {
            if (!In(p)) return false;
            var d = new Vector2(p.x - Rotunda.x, p.z - Rotunda.z);
            if (d.magnitude < 13) return true;
            d = new Vector2(p.x - Court.x, p.z - Court.z);
            float a = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360);
            return d.magnitude > 20 && d.magnitude < 31 && a > 200 && a < 334;
        }

        /// If a solid wall stands between you and the camera, bring the camera in front of it.
        public static Vector3 ClipCamera(Vector3 from, Vector3 cam)
        {
            if (!In(from) && !In(cam)) return cam;
            const int steps = 24;
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector3.Lerp(from, cam, i / (float)steps);
                if (!In(p) || (Flag(p.x, p.z) & 4) == 0 || p.y > H(p.x, p.z) + 4.4f) continue;
                return Vector3.Lerp(from, cam, Mathf.Max(0.12f, (i - 1.5f) / steps));
            }
            return cam;
        }
    }
}
