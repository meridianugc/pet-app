using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The elevator in a home or a business with a garage under it: a cab behind the wall (the right-hand one in a
    /// home, the left-hand one by the front door in a business), with steel doors in a brass frame that slide open as
    /// you walk up. Local: the wall's face is at x 0, the cab at x above it.
    public class HomeLift : MonoBehaviour
    {
        /// Where the opening is along the wall, and its size.
        public const float At = 5.9f, BizAt = 4.5f, Wide = 1.56f, High = 2.4f;
        const float CabW = 1.8f, CabD = 1.7f, Front = 0.3f;
        static readonly List<HomeLift> all = new List<HomeLift>();

        /// While a ride has it, the doors stay how the ride wants them.
        public float? Hold;
        /// The one in a house you built that you're riding in now.
        public static HomeLift Aboard;
        /// In a house with an elevator on every story: only the doors on yours open.
        public bool Storied;
        public float Open { get; private set; }
        public Vector3 Cab => Level(Front + CabD / 2);
        /// Where you stand in the room when you've come out, and which way you face coming out.
        public Vector3 Out => Level(Storied ? -1.15f : -2);
        public float OutYaw => transform.eulerAngles.y + 270;
        Vector3 Level(float x) { var p = transform.TransformPoint(new Vector3(x, 0, 0)); p.y = 0; return p; }
        /// The floor of the cab, for the camera.
        public Rect Area
        {
            get { Vector3 a = transform.TransformPoint(new Vector3(0.05f, 0, -CabW / 2)), b = transform.TransformPoint(new Vector3(Front + CabD, 0, CabW / 2)); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }
        }
        Transform left, right; bool booth;

        public static HomeLift Holding(Vector3 p)
        {
            foreach (var l in all) if (l != null && l.isActiveAndEnabled && l.Area.Contains(new Vector2(p.x, p.z))) return l;
            return null;
        }

        public static HomeLift Build(Transform door, bool left = false, bool wall = true)
        {
            var g = new GameObject("Home elevator"); g.transform.SetParent(door, false); if (left) g.transform.localRotation = Quaternion.Euler(0, 180, 0); var lift = g.AddComponent<HomeLift>(); all.RemoveAll(l => l == null); all.Add(lift);
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            var gold = Shapes.Mat(Shapes.Hex("#C9A45C"), 0.85f); var dark = Shapes.Mat(Shapes.Hex("#23262C"), 0.5f); var lamp = Shapes.Glow(Shapes.Hex("#FFF4DE")); var stone = Surf.Get("marble", "#ECE7DC");
            // The cab opens toward the room (-x), so it's turned a quarter to the left.
            var cab = new GameObject("Elevator cab").transform; cab.SetParent(g.transform, false); cab.localPosition = V(Front + CabD / 2, 0, 0); cab.localRotation = Quaternion.Euler(0, 270, 0); BasementView.BuildCab(cab, CabW, CabD);
            lift.left = BasementView.Leaf(g.transform, -1, CabW); lift.right = BasementView.Leaf(g.transform, 1, CabW); foreach (var t in new[] { lift.left, lift.right }) t.localRotation = Quaternion.Euler(0, 270, 0);
            var k = new Kit();
            foreach (int e in new[] { -1, 1 }) { k.Box(gold, V(-0.02f, High / 2, e * (Wide / 2 + 0.06f)), V(0.1f, High, 0.14f)); k.Box(dark, V(0.15f, High / 2, e * (Wide / 2 + 0.06f)), V(0.3f, High, 0.12f)); }
            k.Box(gold, V(-0.02f, High + 0.07f, 0), V(0.1f, 0.14f, Wide + 0.26f), 0, 0.5f, true, true); k.Box(dark, V(0.15f, High + 0.2f, 0), V(0.3f, 0.4f, Wide + 0.24f), 0, 0.5f, true, true); k.Box(stone, V(0.12f, 0.005f, 0), V(0.36f, 0.03f, Wide), 0, 0.5f, true, true);
            // The call button, where there is wall for it.
            if (wall) k.Box(gold, V(-0.012f, 1.15f, Wide / 2 + 0.34f), V(0.024f, 0.3f, 0.13f), 0, 0.5f, true, true); if (wall) k.Box(lamp, V(-0.028f, 1.17f, Wide / 2 + 0.34f), V(0.012f, 0.05f, 0.05f), 0, 0.5f, true, true);
            k.Build(g.transform, "Elevator frame", false, true);
            if (wall) Town.Sign(g.transform.TransformPoint(V(-0.04f, High + 0.3f, 0)), g.transform.eulerAngles.y + 270, "ELEVATOR", "#8A6A3C", 1.3f, 0.24f, g.transform);
            var bulb = new GameObject("Cab light").AddComponent<Light>(); bulb.transform.SetParent(g.transform, false); bulb.transform.localPosition = V(Front + CabD / 2, 2.3f, 0); bulb.type = LightType.Point; bulb.range = 3.2f; bulb.intensity = 1.1f; bulb.color = Shapes.Hex("#FFF1DA"); bulb.shadows = LightShadows.None;
            lift.booth = !wall; lift.Slide(0);
            return lift;
        }

        /// One that stands free in a room: the same elevator in a housing 2 m wide. `at` is the middle of its front on the
        /// floor; yaw 0 opens toward -x, 270 toward -z.
        public static HomeLift Booth(Transform parent, Vector3 at, float yaw, Material skin, float tall, float deep)
        {
            var door = new GameObject("Elevator housing").transform; door.SetParent(parent, false); door.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var k = new Kit();
            foreach (int e in new[] { -1, 1 }) k.Box(skin, V(deep / 2, tall / 2, e * 0.95f), V(deep, tall, 0.1f));
            k.Box(skin, V(deep - 0.03f, tall / 2, 0), V(0.06f, tall, 1.8f)); k.Box(skin, V(0.045f, (High + 0.1f + tall) / 2, 0), V(0.11f, tall - High - 0.1f, 1.8f), 0, 0.5f, true, true);
            k.Box(skin, V(deep / 2, tall - 0.05f, 0), V(deep, 0.1f, 1.8f), 0, 0.5f, true, true);
            k.Build(door, "Housing", false, true);
            return Build(door, false, false);
        }

        public void Slide(float o)
        {
            Open = o; float e = CabW / 4 + Mathf.SmoothStep(0, 1, o) * CabW * 0.46f;
            // Standing free there's no wall to slide into: the doors fold up behind the frame.
            if (booth) { float inner = e - CabW / 4, outer = Mathf.Min(inner + CabW / 2, 0.95f); e = (inner + outer) / 2; left.localScale = right.localScale = new Vector3((outer - inner) / (CabW / 2), 1, 1); }
            left.localPosition = new Vector3(Front - 0.05f, 0, -e); right.localPosition = new Vector3(Front - 0.05f, 0, e);
        }

        void Update()
        {
            var you = Avatar.Player; if (you == null) return;
            var d = you.position - transform.position; d.y = 0;
            float next = Mathf.MoveTowards(Open, Hold ?? (d.magnitude < 2.6f && !(Storied && Mathf.Abs(ParkingGarage.FootY - transform.position.y) > 1.5f) ? 1 : 0), Time.deltaTime * 1.8f);
            if (!Mathf.Approximately(next, Open)) Slide(next);
        }
    }
}
