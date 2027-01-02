using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The far view's paints. From a few hundred meters up a brick wall is one color, and a square of town has a hundred such surfaces, each a
    /// thing of its own to draw. There they all become dots on the color chart, so a square is drawn in a handful of goes.
    /// Snow, rain and the seasons still lie on them as on the real thing. Anything with a picture on it keeps its own look.
    public static partial class ShapeShelf
    {
        /// A road keeps its grain in the nearest make, where you still see it. Where a surface's color is on the chart (nowhere: its points already say), and what it's drawn with there.
        class Ink_ { public Material Look; public Vector2? At; public bool Road; }
        static readonly ConcurrentDictionary<Material, Ink_> inks = new ConcurrentDictionary<Material, Ink_>(); static readonly Dictionary<(float, float), Material> inkLooks = new Dictionary<(float, float), Material>();
        /// From which of the lighter makes on (see From). Tests change it.
        public static int InkFrom;
        static readonly VertexAttributeDescriptor[] InkPoints = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2) };

        static Material InkLook(float weather, float shine)
        {
            if (!inkLooks.TryGetValue((weather, shine), out var m) || m == null) inkLooks[(weather, shine)] = m = Surf.Charted(Kit.ChartSheet, weather, shine); return m;
        }

        static void Ink(Material m)
        {
            if (inks.ContainsKey(m)) return; Ink_ ink = null; Vector2 at;
            if (Surf.FromAfar(m, out var c, out float weather)) { if (Kit.Dot(c, out at)) ink = new Ink_ { At = at, Road = m.name == "Surf asphalt", Look = InkLook(weather > 3.9f ? 4.4f : weather > 1.9f ? 3 : weather > 0.3f ? 0.9f : 0, weather > 0.3f ? 0.2f : 0.3f) }; }
            else if (Shapes.IsPlain(m, out c, out float shine) && shine < 0.9f && c.a > 0.99f) { if (Kit.Dot(c, out at)) ink = new Ink_ { At = at, Look = InkLook(0, shine < 0.52f ? 0.3f : 0.66f) }; }
            else if (m.name.StartsWith("Chart 0.") && m.GetTexture("_BaseMap") == Kit.ChartSheet) ink = new Ink_ { Look = InkLook(0, m.GetFloat("_Smoothness") < 0.52f ? 0.3f : 0.66f) };
            if (ink != null && ink.Look == null) ink = null; inks[m] = ink;
        }
    }
}
