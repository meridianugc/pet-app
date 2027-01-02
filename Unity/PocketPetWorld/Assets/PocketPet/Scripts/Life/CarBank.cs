using UnityEngine;

namespace PocketPet
{
    /// On a bank too steep to drive (the bluffs over the Coast Highway) the ground ahead and behind both stop a car, so one that
    /// ended up there could never leave. It slides down instead, over a low wall at the foot if need be, and stops where it's flat.
    public partial class Car
    {
        float bankV, bankAsk; Vector3 bankWay;
        /// How fast it's sliding down a bank right now (tests).
        public float BankSpeed => bankV;

        /// What stops it on each side (tests).
        public string Around() { string s = ""; var p = transform.position; for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; var q = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (Length * 0.45f + 0.4f); if (Solid(p, q)) { s += " " + i * 45; if (Abroad.Here != null) { s += " (" + Abroad.Here.What(new Vector2(q.x, q.z), p.y); if (Basement.Stops(p, q, true)) s += ", a cellar wall"; if (Abroad.DropsAt(p, q)) s += ", a drop"; s += ")"; } } } return s == "" ? "nothing solid round it" : "solid toward" + s; }

        bool Bank(float dt)
        {
            if (!Player || Spec.Boat || Spec.Sled || Abroad.Here == null) { bankV = 0; return false; }
            if (bankV <= 0 && Mathf.Abs(slopePitch) + Mathf.Abs(slopeRoll) < 20) { bankAsk = 0; return false; }
            var p = transform.position; var land = Abroad.Here; var at = new Vector2(p.x, p.z); if (Abroad.OnDeck(at, p.y) || Abroad.OnDeck(at, p.y - 0.5f)) { bankV = 0; return false; }
            const float R = 1.2f; var up = new Vector3(Abroad.H(p.x + R, p.z) - Abroad.H(p.x - R, p.z), 0, Abroad.H(p.x, p.z + R) - Abroad.H(p.x, p.z - R)) / (2 * R); float steep = up.magnitude;
            if (bankV <= 0)
            {
                // Trying to go and going nowhere counts on a gentler bank too.
                bankAsk = steep > 0.4f && Throttle + Brake > 0.1f && Mathf.Abs(Speed) < 0.6f ? bankAsk + dt : 0;
                if (steep < 0.85f && bankAsk < 0.8f) return false; bankV = 1; bankWay = -up / steep;
            }
            if (steep > 0.3f) { bankWay = Vector3.Slerp(bankWay, -up / steep, 1 - Mathf.Exp(-dt * 6)); bankWay.y = 0; bankWay.Normalize(); bankV = Mathf.Min(8, bankV + steep * 7 * dt); } else bankV -= 6 * dt;
            bool In(Vector3 q) => land.Hit(new Vector2(q.x, q.z), p.y + 0.4f);
            var next = p + bankWay * bankV * dt; bool inside = In(next) || In(next + bankWay * Width * 0.5f);
            if (inside)
            {
                // A low wall goes by under it. Anything thicker, or higher ground behind it, stops it here.
                bool over = false; for (float d = 0.5f; d <= 4 && !over; d += 0.5f) { var q = p + bankWay * d; over = !In(q) && !In(q + bankWay * Width * 0.5f) && Abroad.H(q.x, q.z) < p.y + 0.4f; }
                if (!over) { bankV = 0; bankAsk = 0; return false; } bankV = Mathf.Max(bankV, 2.5f); next = p + bankWay * bankV * dt;
            }
            if (land.OnWater(new Vector2(next.x, next.z)) || !land.Area.Contains(new Vector2(next.x, next.z)) || bankV <= 0) { bankV = 0; bankAsk = 0; return false; }
            transform.position = next; Speed = Mathf.MoveTowards(Speed, 0, 14 * dt); moveYaw = transform.eulerAngles.y; recoil = Vector3.zero; return true;
        }
    }
}
