using UnityEngine;

namespace PocketPet
{
    /// Puts a seated person on a bike: feet on the pedals or pegs, hands on the grips. Call it from
    /// LateUpdate, after the clip has posed the bones.
    public class RiderRig
    {
        public Transform Head { get; private set; }
        Transform torso, neck, uaL, uaR, laL, laR, fistL, fistR, ulL, ulR, llL, llR, footL, footR;

        public bool Ready => torso != null && ulL != null;

        public void Find(Avatar who)
        {
            Head = torso = neck = uaL = uaR = laL = laR = fistL = fistR = ulL = ulR = llL = llR = footL = footR = null;
            foreach (var b in who.GetComponentsInChildren<Transform>())
                switch (b.name)
                {
                    case "Torso": torso = b; break; case "Neck": neck = b; break; case "Head": Head = b; break;
                    case "UpperArm.L": uaL = b; break; case "UpperArm.R": uaR = b; break;
                    case "LowerArm.L": laL = b; break; case "LowerArm.R": laR = b; break;
                    case "Fist.L": fistL = b; break; case "Fist.R": fistR = b; break;
                    case "UpperLeg.L": ulL = b; break; case "UpperLeg.R": ulR = b; break;
                    case "LowerLeg.L": llL = b; break; case "LowerLeg.R": llR = b; break;
                    case "Foot.L": footL = b; break; case "Foot.R": footR = b; break;
                }
        }

        /// Leans the upper body toward the bars, with the head still looking ahead.
        public void Crouch(Transform bike, float degrees, float headUp)
        {
            if (torso != null) torso.rotation = Quaternion.AngleAxis(degrees, bike.right) * torso.rotation;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(-headUp, bike.right) * neck.rotation;
        }

        /// The ankle goes to this spot and the sole stays level. out: how far the knee points away from the bike.
        public void Leg(int side, Transform bike, Vector3 ankle, float outward = 0)
        {
            Transform thigh = side < 0 ? ulL : ulR, shin = side < 0 ? llL : llR, foot = side < 0 ? footL : footR;
            if (thigh == null || shin == null || foot == null) return;
            var level = foot.rotation;
            var end = shin.InverseTransformPoint(foot.position);
            Bend(thigh, shin, foot, ankle, thigh.position + bike.forward * 1.2f + bike.up * 0.3f + bike.right * side * outward);
            foot.position = shin.TransformPoint(end);
            foot.rotation = level;
        }

        /// The wrist stops a palm short of the grip; elbows hang down and out.
        public void Hand(int side, Transform bike, Vector3 grip, float outward = 0.35f, float down = 0.6f)
        {
            Transform ua = side < 0 ? uaL : uaR, la = side < 0 ? laL : laR, fist = side < 0 ? fistL : fistR;
            if (ua == null) return;
            var wrist = Vector3.MoveTowards(grip, ua.position, 0.07f);
            Bend(ua, la, fist, wrist, ua.position + bike.right * side * outward - bike.up * down - bike.forward * 0.2f);
        }

        /// Two bones to an exact spot, the middle joint pointing at the pole.
        static void Bend(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
        {
            if (a == null || b == null || c == null) return;
            Vector3 at = a.position, dir = to - at;
            var tip = b.InverseTransformPoint(c.position);      // the foot isn't the shin's child
            float ab = (b.position - at).magnitude, bc = (c.position - b.position).magnitude;
            if (ab < 1e-4f || bc < 1e-4f || dir.sqrMagnitude < 1e-6f) return;
            float far = Mathf.Clamp(dir.magnitude, Mathf.Abs(ab - bc) + 0.002f, ab + bc - 0.002f);
            dir.Normalize();
            var side = Vector3.ProjectOnPlane(pole - at, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + far * far - bc * bc) / (2 * ab * far), -1, 1);
            var joint = at + dir * (cos * ab) + side * (Mathf.Sqrt(1 - cos * cos) * ab);
            a.rotation = Quaternion.FromToRotation(b.position - at, joint - at) * a.rotation;
            b.rotation = Quaternion.FromToRotation(b.TransformPoint(tip) - b.position, at + dir * far - b.position) * b.rotation;
        }
    }
}
