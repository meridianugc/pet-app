using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Yachts with their sterns to the jetties and houseboats along the canals: all of them boats you can walk onto.
    public abstract partial class EuroCity
    {
        readonly List<(float x, float level, float z, float yaw, bool sail, float len, string hex)> yachts = new List<(float, float, float, float, bool, float, string)>();
        readonly List<(float x, float level, float z, float yaw, string hull, string cabin, int seed, System.Action plain)> homeboats = new List<(float, float, float, float, string, string, int, System.Action)>();
        /// Tokyo's party boats: tied up at the nearest quay, or drawn by `plain` out on the water.
        protected readonly List<(float x, float level, float z, float yaw, int seed, System.Action plain)> yakas = new List<(float, float, float, float, int, System.Action)>();
        /// A yacht in a marina, her bow along yaw, her stern near a jetty. Under sail or far from one she's only to look at.
        protected void Yacht(float x, float level, float z, float yaw, bool sail, float len = 11, string hex = "#F4F6F7") { if (AutoYards) yachts.Add((x, level, z, yaw, sail, len, hex)); else YachtOut(x, level, z, yaw, sail, len, hex); }
        void YachtOut(float x, float level, float z, float yaw, bool sail, float len, string hex) => Town.EuroThing(L, P(x, level, z), len * 0.7f, 14, (k, p) => { if (sail) Town.EuroYacht(k, p, yaw, false); else Town.EuroMotorYacht(k, p, yaw, len, hex); });

        GameObject PlainBoat(Vector3 at, System.Action<Kit, Vector3> draw) { var go = new GameObject("Boat, far off"); go.transform.SetParent(L.Tile(at), false); go.transform.position = at; var k = new Kit(); draw(k, Vector3.zero); k.Build(go.transform, "Plain", true, true); return go; }
        void Marina()
        {
            var o = L.W(0, 0, 0); bool Wet(Vector3 p) => L.OnWater(new Vector2(o.x + p.x, o.z + p.z)); bool Shut(Vector3 p) => L.Hit(new Vector2(o.x + p.x, o.z + p.z)); int n = 0, tied = 0;
            bool Jetty(Vector3 p, out float high) { foreach (var (r, y) in L.Piers) if (r.Contains(new Vector2(o.x + p.x, o.z + p.z))) { high = y - o.y; return true; } foreach (var d in L.Decks) if (!d.Beach && d.Over(o.x + p.x, o.z + p.z, out _, out _, out float y)) { high = y - o.y; return true; } high = Mathf.Max(Height(p.x, p.z), 0.04f); return !Wet(p); }
            foreach (var (x, level, z, yaw0, sail, len0, hex) in yachts)
            {
                n++; float len = sail ? Mathf.Clamp(len0, 9, 14) : Mathf.Clamp(len0, 11, 28), beam = Town.BoatBeam(sail ? 0 : 1, len) + 0.3f; var c = new Vector3(x, 0, z); if (!Wet(c) || Jetty(c, out _)) continue; /* one that lay across a jetty */ int seed = n * 5 + Mathf.Abs(Mathf.RoundToInt(x)); float px = sail ? 0 : -(seed % 2 == 0 ? 1 : -1) * (Town.BoatBeam(1, len) * 0.9f - 0.55f), near = 99; bool done = false; string why = "";
                foreach (int turn in new[] { 0, 180, 90, 270 }) foreach (float slip in new[] { 0f, 1.5f, -1.5f, 3, -3, 5, -5 })
                {
                    if (done) break;
                    float yaw = turn == 0 ? yaw0 : Mathf.Round(yaw0 / 90) * 90 + turn; var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b) => c + q * new Vector3(a + slip, 0, b); float d = 0, quay = 0, most = len0 / 2 + (turn == 0 ? 22 : 14); while (d < most && !Jetty(A(px, -d), out quay)) d += 0.1f; near = Mathf.Min(near, d); if (d >= most || d < 1) continue;
                    bool ok = Jetty(A(px, -d - 0.5f), out quay) && quay > level + 0.5f && quay < level + 4.6f; bool over = false; if (!ok) why += $" {turn}: height {quay - level:0.0}"; for (float a = -d - 0.1f; ok && a > -d - 0.8f; a -= 0.1f) if (Shut(A(px, a))) over = true; float gap = Town.SternGap(sail, quay - level + (over ? 1.1f : 0)), off = -d + gap + len / 2; if (ok && over && NearWay(A(px, -d - 2).x, A(px, -d - 2).z, 0.2f)) { ok = false; why += $" {turn}: road"; } for (float a = -d - (over ? 2.9f : 1.5f); ok && a < -d - (over ? 0.8f : 0); a += 0.15f) if (!Jetty(A(px, a), out float there) || Mathf.Abs(there - quay) > 0.12f || Shut(A(px, a))) { ok = false; why += $" {turn}: plank end {(Shut(A(px, a)) ? "blocked" : "over water")}"; }
                    if (ok) for (float b = -len / 2 - (sail ? 0.2f : 1.3f); ok && b <= len / 2; b += 0.8f) for (float a = -beam; a <= beam + 0.01f; a += beam / 3) { var p = A(a, off + b); if (!Wet(p) || Shut(p) || Jetty(p, out _) || Docked(p, 0.6f)) { ok = false; why += $" {turn}: {p.x:0},{p.z:0} {(!Wet(p) ? "dry" : Shut(p) ? "blocked" : Docked(p, 0.6f) ? "boat" : "jetty")}"; break; } } if (!ok) continue;
                    tied++; done = true; var at = A(0, off); docked.Add((at, yaw, beam * 2, len)); var w = L.W(at.x, level, at.z); var plain = PlainBoat(w, (k, p) => { if (sail) Town.EuroYacht(k, p, yaw, false); else Town.EuroMotorYacht(k, p, yaw, len, hex); }); Town.MoorStern(L.Tile(w), Id + "-yacht" + n, w, yaw, sail, len, sail ? new[] { "#F4F1EA", "#1F3A5F", "#8E2F2A", "#2F5F4A" }[seed % 4] : hex, seed, gap, quay + o.y, over, plain); if (turn != 0 || n % 9 == 0) Debug.Log($"yacht {x:0},{z:0}: tied up at {at.x:0.0},{at.z:0.0} yaw {yaw:0}{(over ? " over the rail" : "")} plank {A(px, -d - 0.8f).x:0.0},{A(px, -d - 0.8f).z:0.0}"); break;
                }
                if (!done) { Debug.Log($"yacht {x:0},{z:0}: no jetty behind her ({near:0.0} m{why}), out on the water"); YachtOut(x, level, z, yaw0, sail, len0, hex); }
            }
            if (yachts.Count > 0) Debug.Log($"marina: {tied} of {yachts.Count} yachts tied up"); yachts.Clear(); foreach (var (x, level, z, yaw, hull, cabin, seed, plainly) in homeboats) { n++; if (Berth(x, level, z, yaw, hull, n, 2, cabin, seed)) continue; if (plainly != null) plainly(); else HouseboatOut(x, level, z, yaw, hull, cabin, seed); } homeboats.Clear(); foreach (var (x, level, z, yaw, seed, plainly) in yakas) { n++; if (!Berth(x, level, z, yaw, "", n, 4, null, seed)) plainly(); } yakas.Clear();
        }
    }
}
