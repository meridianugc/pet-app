using System;
using Unity.Collections;

namespace PocketPet
{
    /// Puts a war zone's shapes back together (Tools/blender/karsa/pack.py): they're stored as differences, which
    /// makes the download smaller and loses nothing.
    public static class WarPack
    {
        public static byte[] Open(byte[] s)
        {
            if (s[3] == (byte)'3') { byte[] all = null; Pour(s, n => all = new byte[n], (from, n, at) => Buffer.BlockCopy(from, 0, all, at, n)); return all; }
            if (s[3] != (byte)'2') return s;
            int pieces = BitConverter.ToInt32(s, 4), i = 16, o = 16; var d = new byte[BitConverter.ToInt32(s, 12)];
            Buffer.BlockCopy(s, 0, d, 0, 12); d[3] = (byte)'1';
            for (int p = 0; p < pieces; p++) Piece(s, ref i, d, ref o);
            Buffer.BlockCopy(s, i, d, o, d.Length - o); return d;
        }

        /// The same, straight to where the phone's meshes are filled from. A zipped place is opened a piece at a time, so the
        /// whole of it is only ever in memory once.
        public static NativeArray<byte> OpenNative(byte[] s)
        {
            if (s[3] != (byte)'3') return new NativeArray<byte>(Open(s), Allocator.Persistent);
            NativeArray<byte> all = default;
            try { Pour(s, n => all = new NativeArray<byte>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory), (from, n, at) => NativeArray<byte>.Copy(from, 0, all, at, n)); }
            catch { if (all.IsCreated) all.Dispose(); throw; }
            return all;
        }

        static void Piece(byte[] s, ref int i, byte[] d, ref int o)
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
            i += count * 3; while (o % 4 != 0) d[o++] = 0;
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

        /// The big places come zipped as well (version 3), with the colors kept as how far each is from the one beside it.
        static void Pour(byte[] s, Action<int> room, Action<byte[], int, int> put)
        {
            int pieces = BitConverter.ToInt32(s, 4), size = BitConverter.ToInt32(s, 12), at = 16; room(size); var zip = new Unzip(s, 20); byte[] some = new byte[1 << 19], done = new byte[1 << 19];
            Buffer.BlockCopy(s, 0, done, 0, 12); done[3] = (byte)'1'; done[12] = done[13] = done[14] = done[15] = 0; put(done, 16, 0);
            for (int p = 0; p < pieces; p++)
            {
                zip.Read(some, 0, 36); bool mapped = some[2] == 0; int n = BitConverter.ToInt32(some, 28), count = BitConverter.ToInt32(some, 32), rest = n * 20 + count * 3, full = 40 + n * 20 + count * 4;
                if (some.Length < 36 + rest) Array.Resize(ref some, 36 + rest); if (done.Length < full) done = new byte[full]; zip.Read(some, 36, rest);
                for (int k = 36 + n * 12, end = k + n; k < end; k++) { byte r = some[k]; some[k + n] += r; some[k + n * 2] += r; }
                if (!mapped) for (int k = 36 + n * 16, end = k + n; k < end; k++) { byte g = some[k + n] += some[k]; some[k + n * 2] += g; }
                int i = 0, o = 0; Piece(some, ref i, done, ref o); put(done, o, at); at += o;
            }
            if (size > at) { done = new byte[size - at]; zip.Read(done, 0, done.Length); put(done, done.Length, at); }
        }
    }

    /// Plain deflate, written out so it doesn't lean on a library a phone build may have left behind. Gives as much as it's
    /// asked for at a time.
    class Unzip
    {
        readonly byte[] s, past = new byte[1 << 16], bits = new byte[320]; readonly int[] one = new int[1 << 15], two = new int[1 << 15]; int i, have, o, left, back, stored = -1; ulong hold; bool open;
        public Unzip(byte[] from, int at) { s = from; i = at; }

        public void Read(byte[] d, int at, int n)
        {
            for (int end = at + n; at < end;)
            {
                if (left > 0) { int k = Math.Min(left, end - at); left -= k; while (k-- > 0) { byte b = past[(o - back) & 0xFFFF]; past[o++ & 0xFFFF] = b; d[at++] = b; } continue; }
                if (!open) { Block(); continue; }
                if (stored >= 0) { if (stored-- == 0) { open = false; continue; } byte b = (byte)Take(8); past[o++ & 0xFFFF] = b; d[at++] = b; continue; }
                if (have < 48) Fill();
                int e = one[(int)(hold & 0x7FFF)], c = e & 15; hold >>= c; have -= c; e >>= 4; if (c == 0 || i > s.Length + 16) throw new Exception("War pack: bad code");
                if (e < 256) { past[o++ & 0xFFFF] = (byte)e; d[at++] = (byte)e; continue; } if (e == 256) { open = false; continue; }
                e -= 257; int more = LongMore[e]; left = LongFrom[e] + (int)(hold & (1UL << more) - 1); hold >>= more; have -= more;
                e = two[(int)(hold & 0x7FFF)]; c = e & 15; hold >>= c; have -= c; e >>= 4; more = BackMore[e]; back = BackFrom[e] + (int)(hold & (1UL << more) - 1); hold >>= more; have -= more;
            }
        }

        static readonly int[] LongFrom = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 }, LongMore = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        static readonly int[] BackFrom = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 }, BackMore = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        static readonly int[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };

        /// A table to look codes up in, fifteen bits at a time: which sign, and how many bits it really took.
        static void Codes(int[] t, byte[] bits, int from, int n)
        {
            var many = new int[16]; for (int i = 0; i < n; i++) many[bits[from + i]]++; many[0] = 0; var next = new int[16]; for (int b = 1, c = 0; b < 16; b++) next[b] = c = c + many[b - 1] << 1;
            Array.Clear(t, 0, t.Length);
            for (int i = 0; i < n; i++)
            {
                int b = bits[from + i]; if (b == 0) continue; int c = next[b]++, r = 0; for (int k = 0; k < b; k++) r |= (c >> k & 1) << b - 1 - k;
                for (int k = r; k < t.Length; k += 1 << b) t[k] = i << 4 | b;
            }
        }

        void Fill() { while (have <= 56) { if (i < s.Length) hold |= (ulong)s[i] << have; i++; have += 8; } }
        int Take(int n) { if (have < n) Fill(); int v = (int)(hold & (1UL << n) - 1); hold >>= n; have -= n; return v; }

        void Block()
        {
            Take(1); int kind = Take(2); open = true; stored = -1;
            if (kind == 0) { Take(have & 7); stored = Take(16); Take(16); return; }
            if (kind == 1) { for (int k = 0; k < 288; k++) bits[k] = (byte)(k < 144 ? 8 : k < 256 ? 9 : k < 280 ? 7 : 8); for (int k = 0; k < 30; k++) bits[288 + k] = 5; Codes(one, bits, 0, 288); Codes(two, bits, 288, 30); return; }
            int a = Take(5) + 257, b = Take(5) + 1, c = Take(4) + 4; Array.Clear(bits, 0, bits.Length); for (int k = 0; k < c; k++) bits[Order[k]] = (byte)Take(3); Codes(one, bits, 0, 19); Array.Clear(bits, 0, bits.Length);
            for (int k = 0; k < a + b;)
            {
                Fill(); int e = one[(int)(hold & 0x7FFF)]; Take(e & 15); e >>= 4; if (e < 16) { bits[k++] = (byte)e; continue; }
                byte again = e == 16 ? bits[k - 1] : (byte)0; int n = e == 16 ? 3 + Take(2) : e == 17 ? 3 + Take(3) : 11 + Take(7); while (n-- > 0) bits[k++] = again;
            }
            Codes(one, bits, 0, a); Codes(two, bits, a, b);
        }
    }
}
