using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The walls of a war place (the camp, Karsa, the pass, the port, the front) as the view meets them. They're a hand's
    /// breadth of plywood or mud brick, so they are looked up exactly: neither your eyes nor the view behind you ever ends up
    /// on the far side of one, however you turn.
    public partial class CameraRig
    {
        static readonly List<(Rect R, float Top)> wallsNear = new List<(Rect, float)>();
        static readonly List<Rect> wallsBeside = new List<Rect>();
        static List<Rect> wallsOf; static int wallsMany; static Vector2 wallsAt, houseAt; static bool houseNow;

        static bool WarWalls(Vector3 me)
        {
            var all = FightMap.Exact; if (all == null || all.Count == 0) { wallsOf = null; return false; }
            var at = new Vector2(me.x, me.z);
            if (wallsOf == all && wallsMany == all.Count && (at - wallsAt).sqrMagnitude < 36) return true;
            wallsOf = all; wallsMany = all.Count; wallsAt = at; houseAt = new Vector2(1e6f, 0); wallsNear.Clear();
            var area = new Rect(at.x - 18, at.y - 18, 36, 36); var tops = FightMap.ExactTops;
            for (int i = 0; i < all.Count; i++) if (all[i].Overlaps(area)) wallsNear.Add((all[i], tops != null && i < tops.Count ? tops[i] : 999));
            return true;
        }

        static float Apart(Rect r, Vector2 p) => PocketPet.Num.Max(r.xMin - p.x, p.x - r.xMax, r.yMin - p.y, p.y - r.yMax);

        /// Where the line from a to b meets this wall, with some room in front of it. Past 1: it doesn't.
        static float Meets(Rect r, float top, Vector3 a, Vector3 b, float room)
        {
            var p = new Vector2(a.x, a.z); float gap = Mathf.Min(room, Apart(r, p) - 0.01f); if (gap < 0) return 2;      // you're over it already
            if (!Crosses(p, new Vector2(b.x, b.z), new Rect(r.x - gap, r.y - gap, r.width + gap * 2, r.height + gap * 2), out float from, out float to)) return 2;
            return Mathf.Min(Mathf.Lerp(a.y, b.y, from), Mathf.Lerp(a.y, b.y, to)) > top + 0.1f ? 2 : from;
        }

        /// How much of the line from a to b is on your side of every wall. 'Behind': this is the view behind your back. It keeps
        /// out of windows, stays under the top of a doorway, and doesn't trail more than a step behind you through one.
        static float WarReach(Vector3 a, Vector3 b, float room, float feet, bool behind, bool trail)
        {
            float k = 1, len = new Vector2(b.x - a.x, b.z - a.z).magnitude; if (len < 0.01f) return 1;
            foreach (var (r, top) in wallsNear) k = Mathf.Min(k, Meets(r, top, a, b, room));
            foreach (var x in FightMap.Leaves) k = Mathf.Min(k, Meets(x.R, 999, a, b, room));
            foreach (var x in FightMap.Sills) k = Mathf.Min(k, Meets(x.R, behind && Mathf.Min(x.R.width, x.R.height) < 0.45f ? 999 : feet + x.Top, a, b, room));
            if (!behind) return k;

            // Doorways: two pieces of the same wall with a gap between them.
            wallsBeside.Clear(); var by = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 1.8f, Mathf.Min(a.z, b.z) - 1.8f, Mathf.Max(a.x, b.x) + 1.8f, Mathf.Max(a.z, b.z) + 1.8f);
            foreach (var (r, top) in wallsNear) if (Mathf.Min(r.width, r.height) < 0.7f && top > feet + 2.2f && r.Overlaps(by)) wallsBeside.Add(r);
            for (int i = 0; i < wallsBeside.Count; i++)
                for (int j = 0; j < wallsBeside.Count; j++)
                {
                    if (i == j) continue; var p = wallsBeside[i]; var q = wallsBeside[j]; Rect gap;
                    if (Mathf.Abs(p.center.y - q.center.y) < 0.15f && q.xMin - p.xMax > 0.5f && q.xMin - p.xMax < 1.8f && Mathf.Max(p.height, q.height) < 0.7f) gap = Rect.MinMaxRect(p.xMax, p.yMin, q.xMin, p.yMax);
                    else if (Mathf.Abs(p.center.x - q.center.x) < 0.15f && q.yMin - p.yMax > 0.5f && q.yMin - p.yMax < 1.8f && Mathf.Max(p.width, q.width) < 0.7f) gap = Rect.MinMaxRect(p.xMin, p.yMax, p.xMax, q.yMin);
                    else continue;
                    if (!Crosses(new Vector2(a.x, a.z), new Vector2(b.x, b.z), gap, out float from, out float to)) continue;
                    float head = feet + 1.98f, rise = b.y - a.y;
                    if (Mathf.Lerp(a.y, b.y, to) > head && rise > 0.01f) k = Mathf.Min(k, Mathf.Max(0, Mathf.Max(from - room / len, (head - a.y) / rise)));
                    if (trail && from > 0) k = Mathf.Min(k, to + Mathf.Max(0, 1.2f - from * len * 1.5f) / len);
                }
            return k;
        }

        /// Walls all round you: there's a ceiling too, or a walkway.
        static bool InWarHouse(Vector3 me)
        {
            var at = new Vector2(me.x, me.z); if ((at - houseAt).sqrMagnitude < 0.09f) return houseNow;
            houseAt = at; int shut = 0; var a = me + Vector3.up * 2.2f;
            for (int i = 0; i < 12; i++) { var b = a + Quaternion.Euler(0, i * 30 + 7, 0) * Vector3.forward * 11; foreach (var (r, top) in wallsNear) if (Meets(r, top, a, b, 0) <= 1) { shut++; break; } }
            return houseNow = shut >= 9;
        }

        /// The view behind you in a war place: first the point it looks past your shoulder from, then the way back from there.
        static void WarView(Vector3 me, float tall, ref Vector3 look, ref Vector3 cam)
        {
            var body = new Vector3(me.x, look.y, me.z); var along = cam - look;
            look = Vector3.Lerp(body, look, WarReach(body, look, 0.16f, me.y, true, false)); cam = look + along;
            if (InWarHouse(me) && cam.y > me.y + 2.35f && cam.y > look.y + 0.01f) cam = Vector3.Lerp(look, cam, Mathf.Clamp01((me.y + 2.35f - look.y) / (cam.y - look.y)));
            cam = Vector3.Lerp(look, cam, WarReach(look, cam, 0.16f, me.y, true, true));
            // No room behind you: over the top of your head, not inside it.
            float tight = Mathf.InverseLerp(0.8f, 0.4f, new Vector2(cam.x - me.x, cam.z - me.z).magnitude); if (tight > 0) cam.y = Mathf.Max(cam.y, Mathf.Lerp(cam.y, me.y + tall + 0.14f, tight));
        }

        /// While it eases to its place the view cuts no corner either.
        static Vector3 WarEase(Vector3 me, Vector3 look, Vector3 cam) => Vector3.Lerp(look, cam, WarReach(look, cam, 0.12f, me.y, true, false));

        /// Your eyes are a hand ahead of your feet, more when you look down or lean on the gun.
        static Vector3 WarEyes(Vector3 me, Vector3 eye)
        {
            var body = new Vector3(me.x, eye.y, me.z); return Vector3.Lerp(body, eye, WarReach(body, eye, 0.14f, me.y, false, false));
        }

        /// For the test tours: a wall between you and what you look out of.
        public bool ViewOutside { get { var me = Avatar.Player.position; if (!WarWalls(me)) return false; var c = Cam.transform.position; var a = new Vector3(me.x, c.y, me.z); foreach (var (r, top) in wallsNear) if (Meets(r, top, a, c, 0.02f) < 1) return true; return false; } }
    }
}
