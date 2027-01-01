using UnityEngine;

namespace PocketPet
{
    /// Somebody who has been pulled out of their day: a fist fight, a robbery, a hand on their collar. Whoever normally
    /// moves them (Traffic, Stroller, the townspeople) leaves them alone while this is on them, the same way they do for
    /// Scared. Let go of them with Free, and they walk back to where they were.
    public class Taken : MonoBehaviour
    {
        Avatar look;
        public Vector3 Home { get; private set; }
        public Quaternion Turned { get; private set; }
        /// They went away while you had them (the crowd was put away, or somebody shot them).
        public System.Action Gone;
        bool quitting;

        public static bool On(Avatar a) => a != null && a.TryGetComponent<Taken>(out _);

        public static Taken Take(Avatar a)
        {
            if (a.TryGetComponent<Taken>(out var t)) return t;
            Acting.Drop(a, out var home, out var turned); t = a.gameObject.AddComponent<Taken>(); t.look = a; t.Home = home; t.Turned = turned;
            // Already running from something: where they belong is where they ran from.
            if (a.TryGetComponent<Scared>(out var s)) { t.Home = s.Home; t.Turned = s.Turned; Destroy(s); }
            a.LookAt = null;
            if (a.TryGetComponent<Gesture>(out var g)) g.Clear();
            return t;
        }

        /// Back to their own day. How they leave: running, frozen, or simply walking off.
        public void Free(Scared.Doing how, Vector3 from, float quiet)
        {
            if (quitting) return; quitting = true; Gone = null;
            if (look != null && look.isActiveAndEnabled) { var s = Scared.Start(look, how, from, Vector3.zero, quiet); s.Belongs(Home, Turned); }
            Destroy(this);
        }

        void OnDisable()
        {
            if (quitting || look == null || gameObject.activeSelf) return;
            quitting = true; transform.SetPositionAndRotation(Home, Turned); GunPose.On(look).Crouch = 0; WoundPose.Off(look);
            var g = Gone; Gone = null; g?.Invoke(); Destroy(this);
        }
    }
}
