using System;

namespace PocketPet
{
    /// Puts a war zone's shapes back together (Tools/blender/karsa/pack.py): they're stored as differences, which
    /// makes the download smaller and loses nothing.
    public static class WarPack
    {
        public static byte[] Open(byte[] s)
        {
            if (s[3] != (byte)'2') return s;
            int pieces = BitConverter.ToInt32(s, 4), i = 16, o = 16; var d = new byte[BitConverter.ToInt32(s, 12)];
            Buffer.BlockCopy(s, 0, d, 0, 12); d[3] = (byte)'1';
            for (int p = 0; p < pieces; p++)
            {
                Buffer.BlockCopy(s, i, d, o, 36); bool mapped = s[i + 2] == 0, wide = s[i + 3] == 1; int corners = BitConverter.ToInt32(s, i + 28), count = BitConverter.ToInt32(s, i + 32); i += 36; o += 36;
                i = Pairs(s, i, d, o, corners, 4);
                int bytes = mapped ? 8 : 12;
                for (int c = 0; c < bytes; c++) { int sum = 0; for (int k = 0, at = o + 8 + c; k < corners; k++, at += 20) d[at] = (byte)(sum += s[i++]); }
                if (mapped) i = Pairs(s, i, d, o + 16, corners, 2);
                o += corners * 20;
                int top = -1;
                for (int k = 0; k < count; k++)
                {
                    int z = s[i + k] | s[i + count + k] << 8 | s[i + count * 2 + k] << 16, v = top + 1 - ((z >> 1) ^ -(z & 1)); if (v > top) top = v;
                    d[o++] = (byte)v; d[o++] = (byte)(v >> 8); if (wide) { d[o++] = (byte)(v >> 16); d[o++] = 0; }
                }
                i += count * 3; o += (4 - o % 4) % 4;
            }
            Buffer.BlockCopy(s, i, d, o, d.Length - o); return d;
        }

        /// Columns of 16 bit numbers: low bytes of them all, then the high ones.
        static int Pairs(byte[] s, int i, byte[] d, int o, int corners, int columns)
        {
            int high = corners * columns;
            for (int c = 0; c < columns; c++)
            {
                int sum = 0;
                for (int k = 0, at = o + c * 2; k < corners; k++, at += 20, i++) { int z = s[i] | s[i + high] << 8; sum += (z >> 1) ^ -(z & 1); d[at] = (byte)sum; d[at + 1] = (byte)(sum >> 8); }
            }
            return i + high;
        }
    }
}
