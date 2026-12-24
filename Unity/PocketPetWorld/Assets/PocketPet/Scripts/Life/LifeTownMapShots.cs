using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// OnlyShots "townmap": writes townmap-report.txt, a plain list of every road, deck span, curved road,
    /// building footprint, solid and map square in the town, so new highways can be laid out around them.
    public partial class Life
    {
        IEnumerator TownMapShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var T = Town; var o = new StringBuilder();
            string F(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
            string R(Rect r) => F(r.xMin) + " " + F(r.yMin) + " " + F(r.xMax) + " " + F(r.yMax);
            o.AppendLine("WORLD " + R(T.World));
            foreach (var r in T.Roads) o.AppendLine("ROAD " + (r.Horizontal ? "H " : "V ") + F(r.At) + " " + F(r.From) + " " + F(r.To) + " " + F(r.Width) + " " + (r.Highway ? 1 : 0) + (r.Sky ? 1 : 0) + " " + r.Name);
            foreach (var s in T.Spans) o.AppendLine("SPAN " + s.R.Name + "|" + F(s.R.At) + " " + F(s.A) + " " + F(s.B) + " " + F(s.H) + " " + F(s.L) + " " + (s.Hill ? 1 : 0));
            foreach (var w in T.Ways)
            {
                var b = new StringBuilder("WAY " + w.Name + "|" + F(w.Half) + " " + (w.Raised ? 1 : 0) + "|");
                for (int i = 0; i < w.P.Count; i += 4) b.Append(F(w.P[i].x) + "," + F(w.P[i].y) + "," + F(w.P[i].z) + " ");
                var e = w.P[w.P.Count - 1]; b.Append(F(e.x) + "," + F(e.y) + "," + F(e.z));
                o.AppendLine(b.ToString());
            }
            foreach (var r in T.Roofs) o.AppendLine("ROOF " + R(r.foot) + " " + F(r.top));
            foreach (var r in T.Solids) o.AppendLine("SOLID " + R(r));
            foreach (var m in T.Map) o.AppendLine("MAP " + m.layer + " " + ColorUtility.ToHtmlStringRGB(m.color) + " " + R(m.area));
            foreach (var p in T.Pins) o.AppendLine("PIN " + F(p.at.x) + " " + F(p.at.y) + " " + p.label.Replace("\n", " "));
            File.WriteAllText(Path.Combine(folder, "townmap-report.txt"), o.ToString());
            // The mountain heights every 10 m (first line: x0 z0 step columns rows), for laying out new valleys and roads.
            var hm = new StringBuilder();
            var fld = Mtn.Field; int cols = Mathf.FloorToInt(fld.width / 10) + 1, rows = Mathf.FloorToInt(fld.height / 10) + 1;
            hm.AppendLine(F(fld.xMin) + " " + F(fld.yMin) + " 10 " + cols + " " + rows);
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++) hm.Append(Mtn.H(fld.xMin + i * 10, fld.yMin + j * 10).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(i + 1 < cols ? " " : "\n");
            }
            File.WriteAllText(Path.Combine(folder, "mtn-heights-report.txt"), hm.ToString());
            yield return snap("990-townmap", 0.2f);
        }
    }
}
