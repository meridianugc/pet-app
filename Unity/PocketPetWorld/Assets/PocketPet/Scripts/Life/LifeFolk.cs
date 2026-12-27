using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// People who belong somewhere: behind a counter, waiting at a gate, walking a pier with a suitcase. Each group is a list
    /// of spots; only the few nearest to you, on your floor, are really there.
    public partial class Life
    {
        class Somebody { public AirYard.Person P; public Avatar Who; public Vector3? To; public bool Back; public float Wait; public string Name; }
        class FolkGroup { public readonly List<Somebody> All = new List<Somebody>(); public Transform On; }
        readonly List<FolkGroup> folkGroups = new List<FolkGroup>(); float folkDue; int folkUp;
        const int MostFolk = 11; const float FolkNear = 30, FolkFar = 40;

        FolkGroup AddFolk(Transform on, IEnumerable<AirYard.Person> people) { var g = new FolkGroup { On = on }; foreach (var p in people) g.All.Add(new Somebody { P = p }); folkGroups.Add(g); return g; }
        void Stroll(FolkGroup g, Vector3 a, Vector3 b, string model, int look) => g.All.Add(new Somebody { P = new AirYard.Person { At = a, Model = model, Look = look }, To = b });
        void DropFolk(FolkGroup g) { if (g == null) return; foreach (var f in g.All) SendAway(f); folkGroups.Remove(g); }
        void SendAway(Somebody f) { if (f.Who == null) return; Destroy(f.Who.gameObject); f.Who = null; folkUp--; }

        /// How far somebody is from you: another floor counts as far away.
        static float FolkAway(Vector3 at, Vector3 me, float feet) { float dy = Mathf.Abs(at.y - feet); return new Vector2(at.x - me.x, at.z - me.z).magnitude + (dy > 2 ? 14 : 0); }

        void FolkTick()
        {
            if (folkGroups.Count == 0) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); var me = InCabin ? new Vector3(0, -999, 0) : InCar && MyCar != null ? MyCar.transform.position : You.transform.position; float feet = ParkingGarage.FootY; if (!You.gameObject.activeInHierarchy && !InCar) { me = Rig.Cam.transform.position; feet = me.y - 1.6f; }
            if (Time.time >= folkDue)
            {
                folkDue = Time.time + 0.2f; Somebody best = null, last = null; Transform on = null; float most = FolkNear, least = 0; bool away = Abroad.Here != null || Inside && AirHouse.At(me) == null;
                foreach (var g in folkGroups) foreach (var f in g.All)
                {
                    bool gone = away || g.On == null || !g.On.gameObject.activeInHierarchy; float d = gone ? 999 : FolkAway(f.Who != null ? f.Who.transform.position : f.P.At, me, feet);
                    if (f.Who != null) { if (d > FolkFar) SendAway(f); else if (d > least) { least = d; last = f; } } else if (d < most) { most = d; best = f; on = g.On; }
                }
                // Somebody much nearer takes the place of whoever is farthest.
                if (best != null && folkUp >= MostFolk && last != null && least > most + 8) SendAway(last); if (best != null && folkUp < MostFolk) Bring(best, on);
            }
            if (folkUp > 0) foreach (var g in folkGroups) foreach (var f in g.All)
            {
                if (f.Who == null || f.To == null) continue; var t = f.Who.transform; var go = (f.Back ? f.P.At : f.To.Value) - t.position; go.y = 0; bool inWay = Vector3.Dot(go.normalized, me - t.position) > 0 && new Vector2(me.x - t.position.x, me.z - t.position.z).magnitude < 1.1f && Mathf.Abs(t.position.y - feet) < 2;
                if (f.Wait > 0) { f.Wait -= dt; if (f.Wait <= 0) f.Who.Play("walk", false, true); } else if (go.magnitude < 0.4f || inWay) { if (!inWay) f.Back = !f.Back; f.Wait = inWay ? 0.8f : UnityEngine.Random.Range(2f, 9f); f.Who.Play("idle", false, true); } else { t.position += go.normalized * 1.25f * dt; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(go), 240 * dt); }
            }
        }

        void Bring(Somebody f, Transform on)
        {
            var p = f.P; int n = p.Look * 7 + (int)(p.At.x * 3 + p.At.z); n = Mathf.Abs(n); var a = f.Who = Avatar.Spawn(on, p.Model ?? "Casual_Male", 1 + n % 5, n / 2 % 6, 100 + n / 3 % 8, 1 + n / 5 % 5, f.Name ?? "Somebody"); folkUp++; bool sits = p.Seat > 0; a.transform.SetPositionAndRotation(p.At + (sits ? Vector3.up * (p.Seat + Sim.SitLift) : Vector3.zero), Quaternion.Euler(0, f.To != null ? Quaternion.LookRotation(f.To.Value - p.At).eulerAngles.y : p.Yaw, 0));
            if (f.To != null) { f.Back = false; f.Wait = 0; a.Play("walk", false, true); return; } if (sits) a.Freeze("sitdown"); else a.Play("idle", false, true); if (p.Does is PocketPet.Gesture.Kind does) HandsOf(a).Set(does);
        }
    }
}
