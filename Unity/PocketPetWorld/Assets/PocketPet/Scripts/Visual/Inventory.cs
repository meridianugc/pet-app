using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PocketPet
{
    /// Counts what's in memory, for perf.txt: the canvases the screen is drawn on, pictures, shapes, sounds and
    /// how many things there are. The phone itself only tells the total.
    public static class Inventory
    {
        struct Sum { public int N; public long Size; }

        static void Add(Dictionary<string, Sum> to, string name, long size)
        {
            to.TryGetValue(name, out var s); s.N++; s.Size += size; to[name] = s;
        }

        static readonly StringBuilder clean = new StringBuilder();
        /// Numbered copies count as one thing.
        static string Kind(string name)
        {
            clean.Clear(); int cut = name.IndexOf("(Clone)", StringComparison.Ordinal);
            for (int i = 0; i < (cut < 0 ? name.Length : cut) && clean.Length < 36; i++) if (!char.IsDigit(name[i])) clean.Append(name[i]); else if (clean.Length == 0 || clean[clean.Length - 1] != '#') clean.Append('#');
            return clean.Length == 0 ? "no name" : clean.ToString().Replace("\n", " ");
        }

        static void List(StringBuilder text, string title, Dictionary<string, Sum> all, int most)
        {
            var list = new List<KeyValuePair<string, Sum>>(all); list.Sort((a, b) => b.Value.Size.CompareTo(a.Value.Size));
            long size = 0; int n = 0; foreach (var kv in list) { size += kv.Value.Size; n += kv.Value.N; }
            text.Append("\n  ").Append(title).Append(' ').Append(n).Append(" = ").Append(size >> 20).Append(" MB: ");
            for (int i = 0; i < list.Count && i < most && list[i].Value.Size >= 1 << 19; i++)
                text.Append(i > 0 ? ", " : "").Append(list[i].Key).Append(list[i].Value.N > 1 ? " x" + list[i].Value.N : "").Append(' ').Append((list[i].Value.Size / 1048576f).ToString("0.0"));
        }

        static long Dots(GraphicsFormat f, int w, int h, int mips)
        {
            long size = 0;
            for (int i = 0; i < Mathf.Max(mips, 1); i++) size += (long)GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(w >> i, 1), Mathf.Max(h >> i, 1), f);
            return size;
        }

        public static string Take()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var text = new StringBuilder("IN MEMORY, " + PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split());
            var all = new Dictionary<string, Sum>();
            foreach (var r in Resources.FindObjectsOfTypeAll<RenderTexture>())
            {
                if (!r.IsCreated()) continue;
                long one = 0; int looks = Mathf.Max(r.antiAliasing, 1);
                if (r.graphicsFormat != GraphicsFormat.None && (r.memorylessMode & RenderTextureMemoryless.Color) == 0) one += Dots(r.graphicsFormat, r.width, r.height, r.useMipMap ? r.mipmapCount : 1);
                if (looks > 1 && r.graphicsFormat != GraphicsFormat.None && (r.memorylessMode & RenderTextureMemoryless.MSAA) == 0) one += looks * Dots(r.graphicsFormat, r.width, r.height, 1);
                if (r.depthStencilFormat != GraphicsFormat.None && (r.memorylessMode & RenderTextureMemoryless.Depth) == 0) one += (long)r.width * r.height * (r.depthStencilFormat == GraphicsFormat.D16_UNorm ? 2 : r.depthStencilFormat == GraphicsFormat.D32_SFloat_S8_UInt ? 5 : 4) * looks;
                Add(all, Kind(r.name) + " " + r.width + "x" + r.height + (looks > 1 ? " x" + looks + " looks" : "") + (r.depthStencilFormat != GraphicsFormat.None ? " depth" : "") + (r.memorylessMode != RenderTextureMemoryless.None ? " (" + r.memorylessMode + " free)" : ""), one * Mathf.Max(r.volumeDepth, 1));
            }
            List(text, "canvases", all, 24); all.Clear();
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                long size; try { size = Dots(t.graphicsFormat, t.width, t.height, t.mipmapCount) * (t.isReadable ? 2 : 1); } catch (Exception) { size = 0; }
                Add(all, Kind(t.name) + (t.isReadable ? " (kept twice)" : ""), size);
            }
            List(text, "pictures", all, 24); all.Clear();
            // A phone hands out graphics memory in pages of 16 KB, so many small shapes can take far more than they hold.
            long pages = 0; int held = 0; long Page(long b) => b <= 0 ? 0 : (b + 16383) / 16384 * 16384;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long size = 0; for (int i = 0; i < m.vertexBufferCount; i++) size += (long)m.GetVertexBufferStride(i) * m.vertexCount;
                long points = size; for (int i = 0; i < m.subMeshCount; i++) size += (long)m.GetIndexCount(i) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
                if (size > 0) { held++; pages += Page(points) + Page(size - points); }
                Add(all, Kind(m.name) + (m.isReadable ? " (kept twice)" : ""), m.isReadable ? size * 2 : size);
            }
            List(text, "shapes", all, 24); all.Clear(); text.Append("; ").Append(held).Append(" hold something, ").Append(pages >> 20).Append(" MB if each takes whole 16 KB pages");
            foreach (var a in Resources.FindObjectsOfTypeAll<AudioClip>()) Add(all, Kind(a.name), a.loadType == AudioClipLoadType.DecompressOnLoad && a.loadState == AudioDataLoadState.Loaded ? (long)a.samples * a.channels * 2 : 0);
            List(text, "sounds held open", all, 8);
            text.Append("\n  things ").Append(Resources.FindObjectsOfTypeAll<Transform>().Length).Append(", drawn ").Append(Resources.FindObjectsOfTypeAll<Renderer>().Length)
                .Append(", solid ").Append(Resources.FindObjectsOfTypeAll<Collider>().Length).Append(", surfaces ").Append(Resources.FindObjectsOfTypeAll<Material>().Length)
                .Append(", scripts ").Append(Resources.FindObjectsOfTypeAll<MonoBehaviour>().Length).Append("; counted in ").Append(clock.ElapsedMilliseconds).Append(" ms");
            return text.ToString();
        }
    }
}
