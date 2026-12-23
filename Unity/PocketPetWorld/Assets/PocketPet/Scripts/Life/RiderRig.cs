using UnityEngine;

namespace PocketPet
{
    /// Puts a seated person on a bike: feet on the pedals or pegs, hands on the grips. Call it from
    /// LateUpdate, after the clip has posed the bones.
    public class RiderRig
    {
        public Transform Head { get; private set; }
        Transform waist, torso, neck, uaL, uaR, laL, laR, fistL, fistR, ulL, ulR, llL, llR, footL, footR;

        public bool Ready => torso != null && ulL != null;

        public void Find(Avatar who)
        {
            Head = waist = torso = neck = uaL = uaR = laL = laR = fistL = fistR = ulL = ulR = llL = llR = footL = footR = null;
            foreach (var b in who.GetComponentsInChildren<Transform>())
                switch (b.name)
                {
                    case "Abdomen": waist = b; break; case "Torso": torso = b; break; case "Neck": neck = b; break; case "Head": Head = b; break;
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

        /// Bends from the waist until the back leans this far forward from the bike's own upright, and further
        /// if the arms still can't reach the grips. The head stays up, looking where you're going.
        public void Lean(Transform bike, float degrees, Vector3 gripL, Vector3 gripR)
        {
            var low = waist != null ? waist : torso;
            if (torso == null || neck == null || uaL == null || uaR == null) return;
            var axis = bike.right; float bent = 0;
            float Now() { var d = neck.position - low.position; return Mathf.Atan2(Vector3.Dot(d, bike.forward), Vector3.Dot(d, bike.up)) * Mathf.Rad2Deg; }
            void Tip(float by)
            {
                bent += by;
                low.rotation = Quaternion.AngleAxis(by * (low == torso ? 1 : 0.65f), axis) * low.rotation;
                if (low != torso) torso.rotation = Quaternion.AngleAxis(by * 0.35f, axis) * torso.rotation;
            }
            for (int i = 0; i < 3; i++) Tip(degrees - Now());
            float back = Mathf.Max(0.2f, (neck.position - low.position).magnitude);
            for (int i = 0; i < 4; i++)
            {
                float over = Mathf.Max(Short(uaL, laL, fistL, gripL), Short(uaR, laR, fistR, gripR));
                if (over < 0.001f || Now() > 64) break;
                Tip(Mathf.Min(over / back * Mathf.Rad2Deg, 12));
            }
            float up = bent - 8;
            neck.rotation = Quaternion.AngleAxis(-up * 0.5f, axis) * neck.rotation;
            if (Head != null) Head.rotation = Quaternion.AngleAxis(-up * 0.5f, axis) * Head.rotation;
        }

        /// How much further away a grip is than a comfortable, slightly bent arm.
        static float Short(Transform ua, Transform la, Transform fist, Vector3 grip)
        {
            if (la == null || fist == null) return 0;
            return (Wrist(grip, ua) - ua.position).magnitude - ((la.position - ua.position).magnitude + (fist.position - la.position).magnitude) * 0.93f;
        }

        static Vector3 Wrist(Vector3 grip, Transform ua) => Vector3.MoveTowards(grip, ua.position, 0.08f);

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

        /// The wrist stops a palm short of the grip; elbows hang down and out. Returns how far off its mark it ended up.
        public float Hand(int side, Transform bike, Vector3 grip, float outward = 0.35f, float down = 0.6f)
        {
            Transform ua = side < 0 ? uaL : uaR, la = side < 0 ? laL : laR, fist = side < 0 ? fistL : fistR;
            if (ua == null || fist == null) return 0;
            var wrist = Wrist(grip, ua) - bike.up * 0.07f + bike.forward * 0.02f;
            Bend(ua, la, fist, wrist, ua.position + bike.right * side * outward - bike.up * down - bike.forward * 0.2f);
            return (fist.position - wrist).magnitude;
        }

        /// Takes hold of a straight bar: palm on top of it, fingers curling over the front. bars: the part that
        /// turns, so the hand turns with it.
        public float Hold(int side, Transform bike, Transform bars, Vector3 grip, float outward, float down)
        {
            Transform ua = side < 0 ? uaL : uaR, la = side < 0 ? laL : laR, fist = side < 0 ? fistL : fistR;
            if (ua == null || fist == null) return 0;
            var across = bars.right;
            // Along the hand, a little nose down, and out of its back. (In the hand bone: +Y and +Z.)
            var fingers = Quaternion.AngleAxis(16, across) * Vector3.ProjectOnPlane(bike.forward, across).normalized;
            var back = Vector3.Cross(fingers, across);
            var wrist = grip - fingers * 0.068f + back * 0.03f;
            Bend(ua, la, fist, wrist, ua.position + bike.right * side * outward - bike.up * down - bike.forward * 0.2f);
            fist.rotation = Quaternion.LookRotation(back, fingers);
            return (fist.position - wrist).magnitude;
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
