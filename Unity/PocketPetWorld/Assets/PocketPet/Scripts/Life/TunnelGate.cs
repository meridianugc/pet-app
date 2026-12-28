using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The striped arms across both ends of the cargo tunnel. They lift for anything on wheels and stay down for you on
    /// foot: the ramp is for trucks (CargoTunnel.StopsWalk), and what stops you has to be there to see.
    public class TunnelGate : MonoBehaviour
    {
        const float North = 19.2f, West = 7.2f;      // where you stop on foot (CargoTunnel.StopsWalk), metres in from each end
        class Gate { public Vector3 Mid; public readonly List<Transform> Arms = new List<Transform>(); public float Up = -1; }
        readonly List<Gate> gates = new List<Gate>();
        WayTraffic trucks; Life life;

        public void Begin(WayTraffic trucks)
        {
            this.trucks = trucks; life = FindFirstObjectByType<Life>();
            var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.4f); var red = Shapes.Mat(Shapes.Hex("#D8362B"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#F6C531"), 0.4f);
            foreach (float s in new[] { North, CargoTunnel.End - West })
            {
                var g = new Gate { Mid = CargoTunnel.At(s, 0) }; gates.Add(g);
                foreach (int e in new[] { -1, 1 })
                {
                    var foot = CargoTunnel.At(s, e * (CargoTunnel.Half - 0.1f)); var to = g.Mid - foot; to.y = 0;
                    Shapes.RoundedBox(transform, foot + Vector3.up * 0.55f, new Vector3(0.36f, 1.1f, 0.36f), yellow, "Gate box", false, 0.06f);
                    var arm = new GameObject("Gate arm").transform; arm.SetParent(transform, false);
                    // Its own x runs out over the lane, so lifting is a turn about z.
                    arm.SetPositionAndRotation(foot + Vector3.up * 0.98f, Quaternion.LookRotation(Vector3.Cross(to.normalized, Vector3.up)));
                    for (int i = 0; i < 9; i++) Shapes.Box(arm, new Vector3(0.3f + i * 0.58f, 0, 0), new Vector3(0.58f, 0.12f, 0.06f), i % 2 == 0 ? red : white, "Arm");
                    g.Arms.Add(arm);
                }
            }
        }

        void Update()
        {
            var v = GarageView.Viewer;
            foreach (var g in gates)
            {
                float far = (v - g.Mid).sqrMagnitude; if (far > 300 * 300 && g.Up >= 0) continue;
                bool lift = far < 18 * 18 && life != null && life.InCar;
                if (!lift && trucks != null) foreach (var c in trucks.Trucks) if (c != null && c.gameObject.activeInHierarchy && (c.transform.position - g.Mid).sqrMagnitude < 20 * 20) { lift = true; break; }
                float up = g.Up < 0 ? 0 : Mathf.MoveTowards(g.Up, lift ? 1 : 0, Time.deltaTime * 1.8f); if (Mathf.Approximately(up, g.Up)) continue;
                g.Up = up; float a = Mathf.SmoothStep(0, 1, up) * 84;
                foreach (var arm in g.Arms) { var e = arm.localEulerAngles; e.z = a; arm.localEulerAngles = e; }
            }
        }
    }
}
