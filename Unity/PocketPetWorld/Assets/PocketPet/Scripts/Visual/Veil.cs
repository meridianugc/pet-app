using UnityEngine;

namespace PocketPet
{
    /// Fog and blizzards. A dozen places in the game set how far you can see (a car, a rooftop, a plane); this lays the
    /// weather over whatever they chose just before the picture is drawn and takes it off again after, so none of them notice.
    [DefaultExecutionOrder(32000)]
    public class Veil : MonoBehaviour
    {
        static Veil I; static float thick, near, far, wroteNear, wroteFar; static bool laid;

        /// 0 clear, 1 so thick you see 60 meters.
        public static void Set(float how)
        {
            thick = how;
            if (I != null || how <= 0) return;
            I = new GameObject("Veil").AddComponent<Veil>(); I.gameObject.AddComponent<VeilOff>(); DontDestroyOnLoad(I.gameObject);
        }

        void LateUpdate()
        {
            Lift(); if (thick <= 0.004f) return;
            near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance; float k = Mathf.Pow(thick, 0.45f);
            wroteNear = RenderSettings.fogStartDistance = Mathf.Lerp(near, 2, k); wroteFar = RenderSettings.fogEndDistance = Mathf.Lerp(far, Mathf.Min(far, 75), k); laid = true;
        }

        internal static void Lift()
        {
            if (!laid) return; laid = false;
            // Someone chose a new view since: that one counts.
            if (Mathf.Approximately(RenderSettings.fogStartDistance, wroteNear)) RenderSettings.fogStartDistance = near;
            if (Mathf.Approximately(RenderSettings.fogEndDistance, wroteFar)) RenderSettings.fogEndDistance = far;
        }
    }

    [DefaultExecutionOrder(-32000)]
    public class VeilOff : MonoBehaviour { void Update() => Veil.Lift(); }
}
