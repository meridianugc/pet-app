using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// While driving to a waypoint: a thin blue line painted along the roads, the shortest
    /// way there, like a phone's map app. Recomputed as you go, so wrong turns re-route.
    public partial class Life
    {
        LineRenderer routeLine;
        float routeClock;
        readonly List<Vector3> routePts = new List<Vector3>();

        void RouteTick(bool show)
        {
            if (routeLine == null)
            {
                var go = new GameObject("Route line");
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);   // lie flat on the road
                routeLine = go.AddComponent<LineRenderer>();
                routeLine.alignment = LineAlignment.TransformZ;
                routeLine.sharedMaterial = Shapes.Glow(new Color(0.2f, 0.47f, 0.92f, 1f));
                routeLine.startWidth = routeLine.endWidth = 0.5f;
                routeLine.numCornerVertices = 4;
                routeLine.numCapVertices = 4;
                routeLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                routeLine.receiveShadows = false;
            }
            if (!show || waypoint == null) { if (routeLine.enabled) routeLine.enabled = false; return; }
            routeLine.enabled = true;
            routeClock -= Time.unscaledDeltaTime;
            if (routeClock > 0 && routePts.Count > 0) { routePts[0] = Lift(MePos); routeLine.SetPosition(0, routePts[0]); return; }
            routeClock = 0.6f;
            BuildRoute(MePos, waypoint.Value);
            routeLine.positionCount = routePts.Count;
            routeLine.SetPositions(routePts.ToArray());
        }

        static Vector3 Lift(Vector3 p) { p.y = 0.07f; return p; }

        void BuildRoute(Vector3 from, Vector3 to)
        {
            routePts.Clear();
            var nodes = Town.Nodes;
            int a = Nearest(from), b = Nearest(to);
            routePts.Add(Lift(from));
            if (a >= 0 && b >= 0)
            {
                // Dijkstra over the road graph (small: a few dozen intersections).
                int n = nodes.Count;
                var dist = new float[n]; var prev = new int[n]; var done = new bool[n];
                for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
                dist[a] = 0;
                for (int k = 0; k < n; k++)
                {
                    int u = -1; float best = float.MaxValue;
                    for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                    if (u < 0 || u == b) break;
                    done[u] = true;
                    foreach (var v in nodes[u].Links)
                    {
                        float d = dist[u] + (nodes[u].P - nodes[v].P).magnitude;
                        if (d < dist[v]) { dist[v] = d; prev[v] = u; }
                    }
                }
                var chain = new List<int>();
                for (int c = b; c >= 0; c = prev[c]) { chain.Add(c); if (c == a) break; }
                chain.Reverse();
                // Skip the first corner if we're already past it, heading toward the second.
                if (chain.Count >= 2 && Vector3.Dot(nodes[chain[0]].P - from, nodes[chain[1]].P - from) < 0) chain.RemoveAt(0);
                foreach (var c in chain) routePts.Add(Lift(nodes[c].P));
            }
            routePts.Add(Lift(to));
        }

        int Nearest(Vector3 p)
        {
            int best = -1; float bd = float.MaxValue;
            foreach (var node in Town.Nodes)
            {
                float d = (node.P - p).sqrMagnitude;
                if (d < bd) { bd = d; best = node.Index; }
            }
            return best;
        }
    }
}
