using System.Runtime.InteropServices;
using UnityEngine;

namespace PocketPet
{
    /// The phone's taps, from a tick you barely feel (0.1) to a hard knock (1). Unlike the old buzz these
    /// have a strength. The phone's own System Haptics switch turns them off.
    public static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PocketPetHaptic(int style, float strength);
#else
        static void PocketPetHaptic(int style, float strength) { }
#endif
        static float next;

        /// One knock.
        public static void Hit(float strength)
        {
            next = Time.unscaledTime + 0.12f;
            PocketPetHaptic(strength > 0.55f ? 2 : 1, Mathf.Clamp(strength, 0.15f, 1));
        }

        /// Call it every frame while something rumbles: light taps, this many a second.
        public static void Rumble(float strength, float rate)
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1 / rate;
            PocketPetHaptic(0, Mathf.Clamp(strength, 0.05f, 1));
        }
    }
}
