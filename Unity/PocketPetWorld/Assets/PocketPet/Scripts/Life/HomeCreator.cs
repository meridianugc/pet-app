using System;
using UnityEngine;

namespace PocketPet
{
    /// The Creator studio add-on room: a photo set against the outer wall and a streaming
    /// corner on the back wall. Only the gear you've bought from Spark Lab stands in it.
    public partial class Home
    {
        public const int CreatorKind = 5;
        /// Asked while the room is built: do you own this piece of gear (Life.Gears index)?
        public static Func<int, bool> HasGear = i => false;

        GameObject Gear(string maker, Vector3 at, float facing, Vector3 size, bool block = true)
        {
            var go = Town.Fit.Make(stuff, maker, at, facing + 180, size, Mathf.RoundToInt(at.x * 3 + at.z * 7));
            if (go == null) return null;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (block) BlockArea(at, facing, new Vector3(size.x * 0.7f, size.y, Mathf.Max(0.4f, size.z * 0.6f)));
            return go;
        }

        void CreatorRoom()
        {
            var keep = Town.Fit.Look;
            Town.Fit.Look = new Town.Decor { Wood = "#B8885A", Front = "#2A2D33", Accent = "#E7B8B0", Top = "#E9ECEE", Seat = "#3A3F46", Leg = "#1E2024" };
            Put(new[] { "rugRectangle", "rugRounded" }, L(3.4f, 0.03f, 2.6f), Y(90), V(2.2f, 0, 1.6f), false, Shapes.Hex("#3A3F46"));

            // The set: backdrop on the outer wall, the spot you pose on, lights and cameras facing it.
            if (HasGear(4)) Gear("backdrop", L(4.55f, 0, 2.6f), Y(270), V(2.4f, 2.5f, 1.0f));
            else
            {
                // A plain painted panel until you buy paper.
                var wall = Rig("Photo wall", L(4.9f, 0, 2.6f), Y(270));
                Shapes.Box(wall, V(0, 1.3f, 0), V(2.2f, 2.4f, 0.04f), Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.08f), "Panel");
            }
            var spot = Rig("Photo spot", L(3.7f, 0, 2.6f), Y(270));
            Shapes.Cylinder(spot, V(0, 0.005f, 0), V(0.7f, 0.005f, 0.7f), Shapes.Mat(Shapes.Hex("#D9A24A"), 0.3f), "Mark");
            var set = MakeThing(spot.gameObject, Id("glimset"), "Photo set", L(3.7f, 0, 2.6f), Y(270), 0.1f);
            set.Stand = L(3.7f, 0, 2.6f); set.Face = Y(270);
            if (HasGear(0)) Gear("ringLight", L(2.4f, 0, 2.6f), Y(90), V(0.6f, 1.65f, 0.48f));
            if (HasGear(8)) { Gear("softbox", L(3.0f, 0, 1.15f), Y(50), V(0.66f, 1.85f, 0.66f)); Gear("softbox", L(2.9f, 0, 4.0f), Y(130), V(0.66f, 1.85f, 0.66f)); }
            if (HasGear(7)) Gear("ledPanel", L(4.55f, 0, 0.55f), Y(320), V(0.66f, 1.75f, 0.55f));
            if (HasGear(9)) Gear("cinemaCam", L(1.7f, 0, 2.0f), Y(80), V(0.85f, 1.55f, 0.85f));
            if (HasGear(2)) Gear("photoCam", L(1.7f, 0, 3.15f), Y(100), V(0.58f, 1.42f, 0.58f));
            else if (HasGear(1)) Gear("tripod", L(1.7f, 0, 3.15f), Y(100), V(0.58f, 1.35f, 0.58f));
            if (HasGear(3)) Gear("micStand", L(2.6f, 0, 3.4f), Y(240), V(0.3f, 1.5f, 0.3f), false);

            // The streaming corner on the back wall.
            GameObject desk = HasGear(6) ? Gear("streamDesk", L(1.3f, 0, 4.6f), Y(180), V(1.6f, 0.76f, 0.75f))
                : Put(new[] { "desk", "deskCorner" }, L(1.3f, 0, 4.6f), Y(180), V(1.4f, 0.76f, 0.7f), true, null, Shapes.Hex("#2A2D33"));
            if (!HasGear(6)) Catalog.Spawn(desk.transform, new[] { "laptop", "computerScreen" }, V(0, 0.78f, 0.05f), 0, V(0.4f, 0.25f, 0.3f), true, "Laptop").transform.localRotation = Quaternion.identity;
            Put(new[] { "chairDesk", "chair" }, L(1.3f, 0, 3.9f), Y(0), V(0.6f, 1.0f, 0.6f), false);
            var tDesk = MakeThing(desk, Id("glimdesk"), "Streaming desk", L(1.3f, 0, 4.6f), Y(180), 0.75f);
            tDesk.Stand = L(1.3f, 0, 3.6f); tDesk.Face = Y(0);
            tDesk.Seat = L(1.3f, 0, 3.9f); tDesk.SeatYaw = Y(0); tDesk.SeatHeight = 0.48f;
            if (HasGear(5)) Gear("greenScreen", L(3.4f, 0, 4.72f), Y(180), V(1.8f, 2.3f, 0.6f));
            else Gear("acoustic", L(3.4f, 1.0f, 4.95f), Y(180), V(1.6f, 1.2f, 0.06f), false);
            Gear("acoustic", L(3.4f, 1.1f, 0.05f), Y(0), V(1.6f, 0.9f, 0.06f), false);
            Town.Sign(transform.TransformPoint(L(1.3f, 2.1f, 4.95f)), transform.eulerAngles.y + Y(180), "ON AIR", "#E2463A", 0.9f, 0.28f, stuff);
            Put(new[] { "plantSmall3", "pottedPlant" }, L(0.4f, 0, 4.6f), 0, V(0.45f, 0.8f, 0.45f));
            CeilingLight(2.6f, 2.6f, "#FFF1E0");
            Town.Fit.Look = keep;
        }
    }
}
