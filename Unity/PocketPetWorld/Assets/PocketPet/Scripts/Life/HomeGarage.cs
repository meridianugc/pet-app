using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The home garage over the driveway. Level 1: walls, a roof that hides when the camera
    /// looks in, a roll-up door that opens as you drive up, shelves, a workbench and a light.
    /// Level 2: the floor becomes a car elevator down to the underground vault, with
    /// hazard stripes, guide rails and a control panel on the outside wall.
    public partial class Home
    {
        public int GarageLevel { get; private set; }
        public Transform GarageDoor { get; private set; }
        public Transform GarageLift { get; private set; }
        public Thing GaragePanel { get; private set; }
        /// The living room bookcase (it hides the door to the secret room).
        public Thing Bookcase { get; private set; }
        public Transform BookcaseModel { get; private set; }
        Light garageBeacon;
        Transform garageRoot;

        /// Where the car sits in the garage, nose out to the street.
        public static readonly Vector3 GarageSpot = new Vector3(16.6f, 0, -3.4f);
        public static readonly Rect GarageInside = new Rect(14.85f, -5.9f, 4.1f, 5.7f);
        public static readonly Vector3 GaragePanelStand = new Vector3(13.85f, 0, -5.5f);
        /// The walls the car bumps into (the front is the door).
        public static readonly Rect[] GarageSolids = { new Rect(14.5f, -6.1f, 0.25f, 6.2f), new Rect(18.95f, -6.1f, 0.3f, 6.2f), new Rect(14.5f, -0.25f, 4.75f, 0.3f) };

        public void SetGarage(int level)
        {
            if (level <= GarageLevel) return;
            if (garageRoot == null) garageRoot = Child("Garage");
            var keep = stuff;
            stuff = garageRoot;
            while (GarageLevel < level)
            {
                GarageLevel++;
                if (GarageLevel == 1) BuildGarage();
                else if (GarageLevel == 2) BuildCarLift();
            }
            stuff = keep;
            RebuildWalls();
        }

        void BuildGarage()
        {
            var root = garageRoot;
            var siding = Look.Paint("#E9E3D8");
            var trim = Shapes.Mat(Shapes.Hex("#3B3F4A"), 0.45f);
            var roofMat = Shapes.Mat(Shapes.Hex("#4A505C"), 0.3f);
            Look.Ground(root, new Rect(14.6f, -6.0f, 4.6f, 6.0f), 0.022f, Look.Concrete(0.6f), "Garage floor");
            Shapes.RoundedBox(root, V(14.65f, 1.4f, -3.0f), V(0.22f, 2.8f, 6.1f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(19.15f, 1.4f, -3.0f), V(0.22f, 2.8f, 6.1f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(16.9f, 1.4f, -0.05f), V(4.7f, 2.8f, 0.2f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(16.9f, 2.6f, -6.0f), V(4.7f, 0.42f, 0.22f), siding, "Header", false, 0.02f);
            foreach (var x in new[] { 14.65f, 19.15f }) Shapes.Box(root, V(x, 1.2f, -6.06f), V(0.28f, 2.4f, 0.12f), trim, "Door trim");
            Shapes.Box(root, V(16.9f, 2.42f, -6.08f), V(4.6f, 0.08f, 0.1f), trim, "Door trim");
            Roofs.Add(Shapes.RoundedBox(root, V(16.9f, 2.92f, -3.0f), V(5.2f, 0.24f, 6.7f), roofMat, "Garage roof", false, 0.04f).GetComponent<Renderer>());
            Roofs.Add(Shapes.RoundedBox(root, V(16.9f, 3.12f, -3.0f), V(4.4f, 0.18f, 6.0f), roofMat, "Garage roof top", false, 0.04f).GetComponent<Renderer>());
            // House number and a lantern by the door.
            Town.Sign(V(18.4f, 2.62f, -6.13f), 180, "12", "#2E3340", 0.5f, 0.3f, root);
            var lantern = Shapes.RoundedBox(root, V(19.4f, 2.0f, -6.15f), V(0.22f, 0.34f, 0.2f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Lantern", false, 0.04f);
            LampGlows.Add(lantern.GetComponent<Renderer>());

            // The roll-up door: white panels with grooves and a handle.
            GarageDoor = new GameObject("Garage door").transform;
            GarageDoor.SetParent(root, false);
            GarageDoor.position = V(16.9f, 1.2f, -6.02f);
            var white = Shapes.Mat(Shapes.Hex("#F4F2EC"), 0.35f);
            Shapes.Box(GarageDoor, Vector3.zero, V(4.2f, 2.4f, 0.07f), white, "Panel");
            for (int i = 1; i < 5; i++) Shapes.Box(GarageDoor, V(0, -1.2f + i * 0.48f, -0.04f), V(4.2f, 0.03f, 0.02f), Shapes.Mat(Shapes.Hex("#D5D2CB"), 0.3f), "Groove");
            Shapes.Box(GarageDoor, V(0, -0.9f, -0.06f), V(0.5f, 0.06f, 0.05f), trim, "Handle");

            // Inside: shelves on the left wall, a workbench at the back right, a pegboard, a light.
            var shelf = Shapes.Mat(Shapes.Hex("#9AA1AD"), 0.6f);
            for (int i = 0; i < 3; i++) Shapes.Box(root, V(15.0f, 0.5f + i * 0.6f, -3.6f), V(0.4f, 0.05f, 2.2f), shelf, "Shelf");
            foreach (var z in new[] { -4.65f, -2.55f }) Shapes.Box(root, V(15.0f, 0.95f, z), V(0.4f, 1.9f, 0.05f), shelf, "Shelf post");
            string[] boxColors = { "#C9A27A", "#5BAA6E", "#4F7CC7", "#D9534F", "#F2C14E", "#B5B9C2" };
            for (int i = 0; i < 7; i++)
                Shapes.RoundedBox(root, V(15.0f, 0.68f + (i % 3) * 0.6f, -4.3f + i * 0.28f), V(0.32f, 0.3f, 0.24f), Shapes.Mat(Shapes.Hex(boxColors[i % boxColors.Length]), 0.2f), "Bin", false, 0.03f);
            var bench = Shapes.RoundedBox(root, V(18.3f, 0.45f, -0.55f), V(1.1f, 0.9f, 0.6f), Look.Wood("#8C6646", 1), "Workbench", false, 0.03f);
            Shapes.Box(root, V(18.3f, 1.45f, -0.18f), V(1.2f, 0.9f, 0.04f), Shapes.Mat(Shapes.Hex("#C4A27A"), 0.2f), "Pegboard");
            foreach (var (x, y, c) in new[] { (17.9f, 1.6f, "#D9534F"), (18.25f, 1.35f, "#2F3542"), (18.6f, 1.6f, "#F2C14E") })
                Shapes.Box(root, V(x, y, -0.22f), V(0.07f, 0.35f, 0.04f), Shapes.Mat(Shapes.Hex(c), 0.5f), "Tool");
            var tBench = MakeThing(bench, "garagebench", "Workbench", V(18.3f, 0.45f, -0.55f), 0, 0.6f);
            tBench.Stand = V(18.3f, 0, -1.25f); tBench.Face = 0;
            tBench.Add(new Act { Name = "Tinker at the bench", Minutes = 60, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Hygiene, -6f) }, Trains = Skill.Mechanic, Xp = 40, Anim = "punch", Line = "Where did I put that wrench?" });
            tBench.Add(new Act { Name = "Build a birdhouse", Minutes = 90, Main = Need.Fun, Gain = 22, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Line = "Measure twice, cut once.", Done = "A cozy birdhouse for the yard." });
            Shapes.Box(root, V(16.9f, 2.7f, -3.0f), V(1.2f, 0.05f, 0.3f), Shapes.Glow(Shapes.Hex("#F4F8FF")), "Ceiling light");
            Lamp(V(16.9f, 2.4f, -3.0f), 6f, 0.9f, "#F4F8FF");
        }

        void BuildCarLift()
        {
            var root = garageRoot;
            var dark = Shapes.Mat(Shapes.Hex("#0B0C10"), 0.1f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f);
            // The shaft opening (dark) under the moving floor plate.
            Shapes.Box(root, V(16.6f, 0.026f, -3.2f), V(2.9f, 0.01f, 5.3f), dark, "Shaft");
            // Hazard stripes around the edge.
            Shapes.Box(root, V(15.08f, 0.03f, -3.2f), V(0.16f, 0.012f, 5.5f), yellow, "Stripe");
            Shapes.Box(root, V(18.12f, 0.03f, -3.2f), V(0.16f, 0.012f, 5.5f), yellow, "Stripe");
            Shapes.Box(root, V(16.6f, 0.03f, -0.48f), V(3.2f, 0.012f, 0.16f), yellow, "Stripe");
            for (int i = 0; i < 7; i++) Shapes.Box(root, V(15.4f + i * 0.4f, 0.031f, -0.48f), V(0.12f, 0.013f, 0.17f), dark, "Chevron");
            // The plate itself, with a tread pattern and wheel stops.
            GarageLift = new GameObject("Car elevator").transform;
            GarageLift.SetParent(root, false);
            GarageLift.position = V(16.6f, 0, -3.2f);
            Shapes.Box(GarageLift, V(0, -0.02f, 0), V(2.84f, 0.08f, 5.24f), steel, "Plate");
            for (int i = -6; i <= 6; i++) Shapes.Box(GarageLift, V(0, 0.022f, i * 0.4f), V(2.7f, 0.006f, 0.05f), Shapes.Mat(Shapes.Hex("#767C86"), 0.8f), "Tread");
            foreach (var x in new[] { -0.8f, 0.8f }) Shapes.Box(GarageLift, V(x, 0.05f, 2.2f), V(0.5f, 0.08f, 0.14f), yellow, "Wheel stop");
            // Guide rails at the back corners.
            foreach (var x in new[] { 15.1f, 18.1f }) Shapes.Box(root, V(x, 1.3f, -0.35f), V(0.12f, 2.6f, 0.12f), steel, "Rail");

            // The control panel, on the outside of the left wall.
            var panel = Shapes.RoundedBox(root, V(14.48f, 1.2f, -5.5f), V(0.1f, 0.55f, 0.4f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.6f), "Elevator panel", false, 0.03f);
            Shapes.Box(panel.transform, V(-0.6f, 0.1f, 0), V(0.2f, 0.15f, 0.4f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Up button");
            Shapes.Box(panel.transform, V(-0.6f, -0.18f, 0), V(0.2f, 0.15f, 0.4f), Shapes.Glow(Shapes.Hex("#F2C14E")), "Down button");
            var beacon = Shapes.Ball(root, V(14.5f, 2.35f, -5.5f), 0.16f, Shapes.Glow(Shapes.Hex("#FFB020")), "Beacon");
            beacon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            garageBeacon = Lamp(V(14.3f, 2.3f, -5.5f), 4f, 0f, "#FFB020");
            GaragePanel = MakeThing(panel, "carlift", "Car elevator", V(14.48f, 1.2f, -5.5f), 270, 0.1f);
            GaragePanel.Stand = GaragePanelStand; GaragePanel.Face = 90;
        }

        /// The amber beacon flashes while the elevator moves.
        public void GarageBeacon(bool on)
        {
            if (garageBeacon != null) garageBeacon.intensity = on ? (Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? 1.6f : 0.2f) : 0;
        }

        /// Walls of the garage on the walking grid (the door side stays open).
        void GarageWalls()
        {
            if (GarageLevel < 1) return;
            for (int z = -6; z <= -1; z++)
            {
                Grid.SetWall(new Vector2Int(14, z), new Vector2Int(15, z), true);
                Grid.SetWall(new Vector2Int(18, z), new Vector2Int(19, z), true);
            }
            for (int x = 15; x <= 18; x++) Grid.SetWall(new Vector2Int(x, -1), new Vector2Int(x, 0), true);
        }
    }
}
