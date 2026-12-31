using System;

namespace PocketPet
{
    /// Puts a war zone's shapes back together (Tools/blender/karsa/pack.py): they're stored as differences, which
    /// makes the download smaller and loses nothing.
    public static class WarPack
    {
        public static byte[] Open(byte[] s)
        {
            if (s[3] == (byte)'3') { Inflate(ref s); }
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

        /// The big places come zipped as well, so they're small on the phone too: that opened, and the colors, kept as how far
        /// each is from the one beside it, put back as version 2.
        static void Inflate(ref byte[] s)
        {
            var body = new byte[16 + BitConverter.ToInt32(s, 16)]; Buffer.BlockCopy(s, 0, body, 0, 16); body[3] = (byte)'2'; Unzip(s, 20, body, 16); s = body;
            for (int p = 0, pieces = BitConverter.ToInt32(s, 4), i = 16; p < pieces; p++)
            {
                bool mapped = s[i + 2] == 0; int n = BitConverter.ToInt32(s, i + 28), count = BitConverter.ToInt32(s, i + 32); i += 36;
                for (int k = i + n * 12, end = k + n; k < end; k++) { byte r = s[k]; s[k + n] += r; s[k + n * 2] += r; }
                if (!mapped) for (int k = i + n * 16, end = k + n; k < end; k++) { byte g = s[k + n] += s[k]; s[k + n * 2] += g; }
                i += n * 20 + count * 3;
            }
        }

        static readonly int[] LongFrom = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 }, LongMore = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        static readonly int[] BackFrom = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 }, BackMore = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        static readonly int[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };

        /// A table to look codes up in, fifteen bits at a time: which sign, and how many bits it really took.
        static int[] Codes(int[] t, byte[] bits, int from, int n)
        {
            var many = new int[16]; for (int i = 0; i < n; i++) many[bits[from + i]]++; many[0] = 0; var next = new int[16]; for (int b = 1, c = 0; b < 16; b++) next[b] = c = c + many[b - 1] << 1;
            Array.Clear(t, 0, t.Length);
            for (int i = 0; i < n; i++)
            {
                int b = bits[from + i]; if (b == 0) continue; int c = next[b]++, r = 0; for (int k = 0; k < b; k++) r |= (c >> k & 1) << b - 1 - k;
                for (int k = r; k < t.Length; k += 1 << b) t[k] = i << 4 | b;
            }
            return t;
        }

        /// Plain deflate, written out so it doesn't lean on a library a phone build may have left behind.
        static void Unzip(byte[] s, int i, byte[] d, int o)
        {
            ulong hold = 0; int have = 0; var bits = new byte[320]; int[] one = new int[1 << 15], two = new int[1 << 15];
            void Fill() { while (have <= 56) { if (i < s.Length) hold |= (ulong)s[i] << have; i++; have += 8; } }
            int Take(int n) { if (have < n) Fill(); int v = (int)(hold & (1UL << n) - 1); hold >>= n; have -= n; return v; }
            for (bool last = false; !last;)
            {
                last = Take(1) == 1; int kind = Take(2);
                if (kind == 0) { Take(have & 7); int n = Take(16); Take(16); for (; n > 0; n--) d[o++] = (byte)Take(8); continue; }
                int[] signs, backs;
                if (kind == 1) { for (int k = 0; k < 288; k++) bits[k] = (byte)(k < 144 ? 8 : k < 256 ? 9 : k < 280 ? 7 : 8); for (int k = 0; k < 30; k++) bits[288 + k] = 5; signs = Codes(one, bits, 0, 288); backs = Codes(two, bits, 288, 30); }
                else
                {
                    int a = Take(5) + 257, b = Take(5) + 1, c = Take(4) + 4; Array.Clear(bits, 0, bits.Length); for (int k = 0; k < c; k++) bits[Order[k]] = (byte)Take(3); var small = Codes(one, bits, 0, 19); Array.Clear(bits, 0, bits.Length);
                    for (int k = 0; k < a + b;)
                    {
                        Fill(); int e = small[(int)(hold & 0x7FFF)]; Take(e & 15); e >>= 4; if (e < 16) { bits[k++] = (byte)e; continue; }
                        byte again = e == 16 ? bits[k - 1] : (byte)0; int n = e == 16 ? 3 + Take(2) : e == 17 ? 3 + Take(3) : 11 + Take(7); while (n-- > 0) bits[k++] = again;
                    }
                    signs = Codes(one, bits, 0, a); backs = Codes(two, bits, a, b);
                }
                while (true)
                {
                    if (have < 48) while (have <= 56) { if (i < s.Length) hold |= (ulong)s[i] << have; i++; have += 8; }
                    int e = signs[(int)(hold & 0x7FFF)], n = e & 15; hold >>= n; have -= n; e >>= 4; if (n == 0) throw new Exception("War pack: bad code");
                    if (e < 256) { d[o++] = (byte)e; continue; } if (e == 256) break;
                    e -= 257; int more = LongMore[e], len = LongFrom[e] + (int)(hold & (1UL << more) - 1); hold >>= more; have -= more;
                    e = backs[(int)(hold & 0x7FFF)]; n = e & 15; hold >>= n; have -= n; e >>= 4; more = BackMore[e]; int from = o - BackFrom[e] - (int)(hold & (1UL << more) - 1); hold >>= more; have -= more;
                    while (len-- > 0) d[o++] = d[from++];
                }
            }
        }
    }
}
