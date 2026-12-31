using UnityEngine;

namespace PocketPet
{
    /// Somebody in the air: belly down with the arms and shins out in the wind, or hanging under a parachute with both hands
    /// up at the lines. On top of whatever clip is playing.
    [DefaultExecutionOrder(53)]
    public class SkyPose : MonoBehaviour
    {
        /// Under the cloth rather than falling.
        public bool Hangs; public float Speed = 3;
        Avatar body; Transform bound; float hang, wave; readonly Transform[] upper = new Transform[2], lower = new Transform[2], fist = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2]; Transform head, neck;

        public static SkyPose On(Avatar a) { if (!a.TryGetComponent<SkyPose>(out var p)) { p = a.gameObject.AddComponent<SkyPose>(); p.body = a; p.wave = Random.value * 9; } p.enabled = true; p.Hangs = false; p.hang = 0; return p; }
        public static void Off(Avatar a) { if (a != null && a.TryGetComponent<SkyPose>(out var p)) p.enabled = false; }

        void Bind()
        {
            bound = body.Body; if (bound == null) return;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": lower[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                    case "UpperLeg.L": case "UpperLeg.R": thigh[s] = t; break;
                    case "LowerLeg.L": case "LowerLeg.R": shin[s] = t; break;
                    case "Foot.L": case "Foot.R": foot[s] = t; break;
                    case "Head": head = t; break;
                    case "Neck": neck = t; break;
                }
            }
        }

        /// Turns a bone so that the next one lies that way from it, as the body sees it.
        void Point(Transform bone, Transform next, Vector3 way)
        {
            if (bone == null || next == null) return; var now = next.position - bone.position; if (now.sqrMagnitude < 1e-6f) return; bone.rotation = Quaternion.FromToRotation(now, transform.TransformDirection(way)) * bone.rotation;
        }

        void LateUpdate()
        {
            if (body == null) return; if (body.Body != bound) Bind(); if (bound == null) return; hang = Mathf.MoveTowards(hang, Hangs ? 1 : 0, Time.deltaTime * Speed); float k = Mathf.SmoothStep(0, 1, hang), t = Time.time * 7 + wave;
            for (int s = 0; s < 2; s++)
            {
                float side = upper[s] != null && transform.InverseTransformPoint(upper[s].position).x < 0 ? -1 : 1, flap = Mathf.Sin(t + s * 2.1f) * 0.05f * (1 - k), kick = Mathf.Sin(Time.time * 1.7f + s * 3) * 0.08f * k;
                Point(upper[s], lower[s], Vector3.Lerp(new Vector3(side, 0.18f + flap, -0.22f), new Vector3(side * 0.42f, 0.86f, 0.12f), k)); Point(lower[s], fist[s], Vector3.Lerp(new Vector3(side * 0.34f, 1, -0.30f + flap), new Vector3(-side * 0.16f, 1, 0.06f), k));
                Point(thigh[s], shin[s], Vector3.Lerp(new Vector3(side * 0.40f, -1, -0.10f + flap), new Vector3(side * 0.13f, -1, 0.34f + kick), k)); Point(shin[s], foot[s], Vector3.Lerp(new Vector3(side * 0.22f, -0.62f, -0.85f + flap), new Vector3(side * 0.05f, -1, -0.24f + kick), k));
            }
            // Falling, the chin is up: you look where you're going.
            if (neck != null) neck.rotation = Quaternion.AngleAxis(-26 * (1 - k), transform.right) * neck.rotation; if (head != null) head.rotation = Quaternion.AngleAxis(-24 * (1 - k), transform.right) * head.rotation;
        }
    }
}
