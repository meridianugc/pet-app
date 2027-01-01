using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The people of the West who aren't going anywhere: on the benches and round the cafe tables, stretched out on the
    /// beach towels, looking out over the rails of the pier. A few bodies that turn up wherever you are, never while you look.
    public partial class Life
    {
        class Rester { public Avatar Look; public Vector3 At; public bool Out, Fled; public float Since; }
        static int WestSitters => WestCrowd > 40 ? 34 : 22;
        readonly List<Rester> resters = new List<Rester>(); readonly List<Town.Seat> restSeats = new List<Town.Seat>(); static List<Town.Seat> pierStands; float sitterNext, seatsNext;

        /// Along the pier's rails, looking at the sea.
        static List<Town.Seat> PierStands()
        {
            var all = new List<Town.Seat>(); int n = 0;
            foreach (var (a, b) in West.PierRails())
            {
                var d = b - a; float len = d.magnitude; if (len < 9) continue; d /= len; var side = new Vector2(d.y, -d.x); var mid = (a + b) / 2;
                bool On(Vector2 q) { foreach (var r in West.PierDecks) if (r.Contains(q)) return true; return false; }
                if (On(mid + side * 0.8f)) side = -side; if (!On(mid - side * 0.8f)) continue;
                for (float s = 5; s < len - 3; s += 8.5f + n++ % 3 * 2.3f) { var q = a + d * s - side * 0.62f; all.Add(new Town.Seat { At = West.W(new Vector3(q.x, West.PierY, q.y)), Yaw = Mathf.Atan2(side.x, side.y) * Mathf.Rad2Deg + n * 37 % 50 - 25, How = Town.Rest.Stand }); }
            }
            return all;
        }

        /// How many of the seats are taken: lunch and the evening are busy, at night only the benches of the late ones.
        float SeatsTaken(Town.Rest how) { float h = Save.minute / 60f % 24; if (how == Town.Rest.Towel) return h > 9 && h < 18.5f ? 0.7f : 0; return h < 6 ? 0.06f : h < 9 ? 0.3f : h < 21 ? 0.55f : 0.25f; }

        void WestSittersTick(bool there, Vector3 me)
        {
            if (!there) { if (resters.Count > 0) { foreach (var p in resters) if (p.Look != null) Destroy(p.Look.gameObject); resters.Clear(); } return; }
            float SeatReach = InCar ? 105 : 75; float dt = Time.deltaTime; sitterNext -= dt; seatsNext -= dt; if (dt <= 0) return;
            if (seatsNext <= 0) { seatsNext = 1.5f; restSeats.Clear(); Town.SeatsNear(me, SeatReach, restSeats); foreach (var s in pierStands ??= PierStands()) if (Flat(s.At - me).sqrMagnitude < SeatReach * SeatReach) restSeats.Add(s); }
            foreach (var p in resters)
            {
                if (p.Look == null) { p.Out = false; continue; } if (!p.Out) continue; float far = Flat(p.Look.transform.position - me).magnitude;
                if (!p.Fled && (p.Look.Limp || Scared.On(p.Look))) { p.Fled = true; if (!p.Look.Limp) { p.Look.Body.localRotation = Quaternion.identity; var t = p.Look.transform; t.position = new Vector3(t.position.x, Abroad.Level(t.position.x, t.position.z, t.position.y + 0.5f), t.position.z); } }
                if (far > SeatReach + 17 || p.Fled && !p.Look.Limp && far > 45 && !InSight(p.Look.transform.position)) { p.Out = false; if (!p.Look.Limp) p.Look.gameObject.SetActive(false); else { Destroy(p.Look.gameObject); p.Look = null; } }
            }
            if (sitterNext > 0 || restSeats.Count == 0) return; sitterNext = InCar || Shooting ? 0.08f : 0.2f;
            float eye = Rig.Cam.transform.position.y; Rester free = null; foreach (var p in resters) if (!p.Out) { free = p; break; } if (free == null && resters.Count >= WestSitters) return;
            for (int tries = 0; tries < 10; tries++)
            {
                var s = restSeats[Random.Range(0, restSeats.Count)]; float far = Flat(s.At - me).magnitude; if (!Shooting && Mathf.Abs(s.At.y + 1.6f - eye) > 9 || far < 9 || !Shooting && far < 60 && InSight(s.At)) continue;
                // The same seats are the taken ones for the hour, so nobody blinks out of a chair and into the next.
                int spot = Mathf.RoundToInt(s.At.x * 7) * 73 ^ Mathf.RoundToInt(s.At.z * 7) * 151 ^ Mathf.FloorToInt(Save.minute / 60) * 17; if ((spot & 1023) / 1023f > SeatsTaken(s.How)) continue;
                bool taken = false; foreach (var p in resters) if (p.Out && (p.At - s.At).sqrMagnitude < 0.36f) taken = true; if (taken) continue;
                if (free == null) { free = new Rester(); resters.Add(free); }
                if (free.Look == null) free.Look = Avatar.Spawn(transform, Avatar.Bodies[Random.Range(0, Avatar.Bodies.Length)].model, Random.Range(0, 6), Random.Range(0, 8), Random.Range(0, 12), Random.Range(0, 8), "Sitting out");
                var a = free.Look; a.gameObject.SetActive(true); free.At = s.At; free.Out = true; free.Fled = false; a.transform.SetPositionAndRotation(s.At + Vector3.up * (s.How == Town.Rest.Chair ? Sim.SitLift : s.How == Town.Rest.Towel ? 0.12f : 0), Quaternion.Euler(0, s.Yaw, 0));
                a.Body.localRotation = s.How == Town.Rest.Towel ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity; if (s.How == Town.Rest.Chair) a.Freeze("sitdown"); else a.Play("idle", false, true); return;
            }
        }

        bool InSight(Vector3 at) { var q = Rig.Cam.WorldToViewportPoint(at + Vector3.up * 0.8f); return q.z > 0 && q.x > -0.05f && q.x < 1.05f && q.y > -0.1f && q.y < 1.1f; }
    }
}
