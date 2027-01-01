using UnityEngine;

namespace PocketPet
{
    /// The pickups you meet on the road and on lots. Places ask for "bl-hauler", the plain working truck; most of them get
    /// another make, always the same one at the same spot. Each has light copies (-lo, -park, -parkfar, -parkdot).
    public static class Pickups
    {
        static readonly (string kit, float wide)[] All = { ("bl-f150", 2.42f), ("bl-silverado", 2.43f), ("bl-hauler", 2.37f), ("bl-tacoma", 2.32f), ("bl-sierra", 2.45f), ("bl-f250", 2.42f), ("bl-c10", 2.16f) };
        /// Real width with the mirrors, 0 for anything that isn't one of these.
        public static float Wide(string kit) { foreach (var (k, w) in All) if (k == kit) return w; return 0; }
        public static string Any(int seed) => All[(seed % All.Length + All.Length) % All.Length].kit;
        public static string At(Vector3 p) => Any(Mathf.FloorToInt(p.x * 0.37f) * 7 + Mathf.FloorToInt(p.z * 0.37f) * 3 + Mathf.FloorToInt(p.x + p.z));
        /// The kind that really stands or drives there.
        public static string Mix(string kind, Vector3 p) => kind == "bl-hauler" ? At(p) : kind;
        public static string Mix(string kind, int seed) => kind == "bl-hauler" ? Any(seed) : kind;
    }
}
