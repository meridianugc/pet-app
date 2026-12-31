using UnityEngine;

namespace PocketPet
{
    /// How Harrow's truck meets things at Dry Lake: its real outline against theirs. It slides along what it brushes and can always
    /// turn or back out of what it's up against; nothing holds it that you can't see it touching.
    public partial class Life
    {
        const float TruckHalf = 1.22f, TruckLong = 2.95f, WreckHalf = 0.85f, WreckLong = 2.15f;

        static float Reaches(Vector2 axis, float yaw, float half, float lng) { var f = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)); return Mathf.Abs(Vector2.Dot(axis, f)) * lng + Mathf.Abs(Vector2.Dot(axis, new Vector2(f.y, -f.x))) * half; }

        /// Two turned boxes: the shortest way to move the first so that they no longer overlap.
        static bool BoxesMeet(Vector3 a, float yawA, float halfA, float longA, Vector3 b, float yawB, float halfB, float longB, out Vector3 away)
        {
            float ya = yawA * Mathf.Deg2Rad, yb = yawB * Mathf.Deg2Rad, least = 1e9f; away = Vector3.zero; var d = new Vector2(a.x - b.x, a.z - b.z);
            for (int i = 0; i < 4; i++)
            {
                float t = (i < 2 ? ya : yb) + (i % 2) * Mathf.PI / 2; var axis = new Vector2(Mathf.Sin(t), Mathf.Cos(t)); float between = Vector2.Dot(d, axis), over = Reaches(axis, ya, halfA, longA) + Reaches(axis, yb, halfB, longB) - Mathf.Abs(between);
                if (over <= 0) return false; if (over < least) { least = over; away = new Vector3(axis.x, 0, axis.y) * (between < 0 ? -over : over); }
            }
            return true;
        }

        /// What the truck is into here, all of it: the way out, or false when it's clear.
        bool TruckInto(Vector3 at, float yaw, out Vector3 away)
        {
            away = Vector3.zero; float most = 0; var local = Flat(at - karsa.O);
            foreach (var r in karsa.War.Solids)
            {
                if (r.xMax < local.x - 3.4f || r.xMin > local.x + 3.4f || r.yMax < local.z - 3.4f || r.yMin > local.z + 3.4f) continue;
                if (BoxesMeet(local, yaw, TruckHalf, TruckLong, new Vector3(r.center.x, 0, r.center.y), 0, r.width / 2, r.height / 2, out var by) && by.magnitude > most) { most = by.magnitude; away = by; }
            }
            foreach (var c in looseCars) if (c.T != null && Stays(c) && BoxesMeet(Flat(at), yaw, TruckHalf, TruckLong, Flat(c.T.position), c.T.eulerAngles.y, WreckHalf, WreckLong, out var by) && by.magnitude > most) { most = by.magnitude; away = by; }
            return most > 0.001f;
        }

        /// The burning one in the alley doesn't move for anybody.
        bool Stays(LooseCar c) => c.T.position.z > K(0, 130).z;

        void MoveTruck(float go, float turn, float dt)
        {
            float want = go * 11 * (go < 0 ? 0.6f : 1); truck.Speed = Mathf.MoveTowards(truck.Speed, want, dt * (Mathf.Abs(want) > Mathf.Abs(truck.Speed) ? 3.6f : 6.5f));
            // Up against something the wheels still scrub round, so there's always a way off it.
            float way = Mathf.Abs(truck.Speed) > 0.3f ? Mathf.Sign(truck.Speed) : go < -0.1f ? -1 : 1, rolls = Mathf.Max(Mathf.Clamp01(Mathf.Abs(truck.Speed) / 3), Mathf.Abs(go) > 0.2f ? 0.4f : 0);
            float yaw = truck.Yaw + turn * 58 * rolls * way * dt; var from = truck.Root.position; var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var at = from + ahead * (truck.Speed * dt); var pushed = Vector3.zero;
            for (int i = 0; i < 6 && TruckInto(at, yaw, out var by); i++) { at += by * 1.02f; pushed += by; }
            if (pushed.sqrMagnitude > 1e-6f)
            {
                float square = Mathf.Abs(Vector3.Dot(pushed.normalized, ahead)), into = -Vector3.Dot(pushed.normalized, ahead) * Mathf.Sign(truck.Speed);
                if (into > 0.8f) truck.Speed = 0; else truck.Speed *= Mathf.Exp(-dt * (0.6f + square * 5));
                // Brushing along something turns the truck along it.
                if (square < 0.8f && square > 0.02f && into > 0) { var along = Vector3.ProjectOnPlane(ahead * Mathf.Sign(truck.Speed == 0 ? way : truck.Speed), pushed.normalized) * Mathf.Sign(truck.Speed == 0 ? way : truck.Speed); yaw += Mathf.Clamp(Vector3.SignedAngle(ahead, along, Vector3.up), -40, 40) * Mathf.Min(1, dt * 2.5f); }
                // Wedged between two things: stay, unless where it stands is no better.
                if ((at - from).magnitude > 0.6f || TruckInto(at, yaw, out _) && !TruckInto(from, truck.Yaw, out _)) { at = from; yaw = truck.Yaw; truck.Speed *= 0.5f; }
            }
            // The edge of the camp is the berm and the hills.
            at.x = Mathf.Clamp(at.x, karsa.O.x + 4, karsa.O.x + Workplace.LakeW - 4); at.z = Mathf.Clamp(at.z, karsa.O.z + 4, karsa.O.z + 163);
            truck.Root.position = at; truck.Yaw = yaw; truck.Bob += dt * Mathf.Abs(truck.Speed); float sway = Mathf.Clamp01(Mathf.Abs(truck.Speed) / 4);
            truck.Root.rotation = Quaternion.Euler(Mathf.Clamp(Mathf.Sin(truck.Bob * 1.7f) * 0.5f * sway - (truck.Speed - want) * 0.15f, -2.5f, 2.5f), yaw, Mathf.Sin(truck.Bob * 1.1f) * 0.4f * sway);
        }

        /// The dead cars. Hit the roadblock hard enough and it flies apart; a car that's already been hit gets shoved out of the way.
        void ShoveCars(float dt)
        {
            foreach (var c in looseCars)
            {
                if (c.T == null || Stays(c) || !BoxesMeet(Flat(truck.Pos), truck.Yaw, TruckHalf, TruckLong, Flat(c.T.position), c.T.eulerAngles.y, WreckHalf, WreckLong, out var away)) continue;
                float quick = Mathf.Abs(truck.Speed);
                if (quick >= 4.2f && c.V.sqrMagnitude <= 9)
                {
                    var local = Quaternion.Euler(0, -truck.Yaw, 0) * Flat(c.T.position - truck.Pos); c.Hit = true; float to = Mathf.Sign(local.x + 0.01f); var side = Quaternion.Euler(0, truck.Yaw, 0) * new Vector3(to * 0.75f, 0, 0.8f * Mathf.Sign(truck.Speed)); c.V = side * quick * 1.15f; c.Spin = -to * Random.Range(70f, 130f); truck.Speed *= 0.68f; truckJolt = 1;
                    PlayClip(CarSound.Any("crash"), 0.9f); Haptics.Hit(1); Bullets.Burst(c.T.position - side.normalized + Vector3.up, -side.normalized, side.normalized, Bullets.Kind.Metal, 2.6f); Bullets.Burst(c.T.position + Vector3.up * 0.3f, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2.4f);
                }
                else if (c.Hit || lakeStep > 0) { c.T.position -= away; truck.Speed *= Mathf.Exp(-dt * 0.9f); }
                else { truck.Root.position += away; truck.Speed = 0; if (truckSaid < 0.5f && quick > 0.5f) { truckSaid = 0.6f; Radio("Dalton", "Back up. Take a run at it.", 2.2f); } }
            }
        }
    }
}
