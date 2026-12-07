using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The office and the lab as walk-in buildings with stations to work at:
    /// desks, a printer, a meeting table, a filing cabinet, a coffee machine;
    /// a microscope, a mixing bench, a sample fridge and a whiteboard.
    public class Workplace
    {
        public static Workplace Office, Lab;

        public string Name;
        public Store Building;
        public Interactable FrontDesk;
        public readonly Dictionary<string, Interactable> Stations = new Dictionary<string, Interactable>();
        public readonly List<(string name, PetBody body)> Coworkers = new List<(string, PetBody)>();

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);

        public static Workplace Of(Interactable item)
        {
            foreach (var w in new[] { Office, Lab })
            {
                if (w == null) continue;
                if (w.FrontDesk == item) return w;
                foreach (var s in w.Stations.Values) if (s == item) return w;
            }
            return null;
        }

        public string StationId(Interactable item)
        {
            foreach (var kv in Stations) if (kv.Value == item) return kv.Key;
            return item == FrontDesk ? "front" : null;
        }

        Interactable Station(string id, string title, Vector3 at, Vector3 use, Vector3 size, string look)
        {
            var go = new GameObject(title);
            go.transform.SetParent(Building.transform, false);
            go.transform.position = at;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, size.y / 2, 0);
            col.size = size;
            var spot = go.AddComponent<Interactable>();
            spot.Title = title;
            spot.UsePoint = use;
            spot.FacePoint = at;
            spot.Autonomous = false;
            spot.Add(look, NeedKind.Fun, 0.03f, 1.5f, PetPose.Stand, "Ooh, work stuff!").With(xp: 1);
            Building.Owner.Objects.Add(spot);
            if (id != null) Stations[id] = spot;
            return spot;
        }

        void Block(float x, float z) => Building.Owner.Grid.Block(HouseGrid.ToCell(new Vector3(x, 0, z)));

        GameObject Model(string[] names, Vector3 at, float yaw, Vector3 size)
            => Catalog.Spawn(Building.transform, names, at, yaw, size, true, names[0]);

        void Coworker(string name, Vector3 at, float yaw, string fur, string belly, bool sit = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Building.transform, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var body = PetBody.Build(go.transform, new[] { "Coworker" }, 0.62f, fur, belly);
            body.Show(sit ? PetPose.Sit : PetPose.Stand, false);
            var tag = Store.Sign(go.transform, name, at + Vector3.up * 1.05f, Shapes.Hex("#4A4658"));
            if (tag != null) tag.transform.localScale = Vector3.one * 0.6f;
            Coworkers.Add((name, body));
        }

        // ---------- The office ----------

        public static Workplace BuildOffice(Transform parent, House house, Outdoors world)
        {
            var w = new Workplace { Name = "Office" };
            var s = Store.Shell(parent, house, world, "Office", "Brightside Co.", new RectInt(8, -20, 8, 7), "#E9E4F2", "#4A4658", "#D8DCE6");
            s.IsWork = true;
            w.Building = s;
            var t = s.transform;

            // Reception by the door.
            Shapes.RoundedBox(t, new Vector3(14.5f, 0.45f, -15.3f), new Vector3(1.6f, 0.9f, 0.7f), M("#6C63A8", 0.4f), "Reception", false, 0.05f);
            Shapes.RoundedBox(t, new Vector3(14.5f, 0.92f, -15.3f), new Vector3(1.7f, 0.05f, 0.8f), M("#F4F1FA", 0.5f), "Counter", false, 0.02f);
            w.FrontDesk = w.Station(null, "Office", new Vector3(14.5f, 0, -15.3f), new Vector3(13.7f, 0, -14.6f), new Vector3(1.6f, 1.2f, 0.8f), "Say hi at reception");
            w.Block(14.5f, -15.3f); w.Block(15f, -15.3f);

            // The boss desk with a computer.
            w.Model(new[] { "desk" }, new Vector3(10f, 0, -19.1f), 180, new Vector3(1.8f, 0.85f, 0.8f));
            w.Model(new[] { "computerScreen" }, new Vector3(10f, 0.78f, -19.25f), 180, new Vector3(0.7f, 0.5f, 0.3f));
            w.Model(new[] { "computerKeyboard" }, new Vector3(10f, 0.78f, -18.95f), 180, new Vector3(0.5f, 0.05f, 0.2f));
            w.Model(new[] { "chairDesk" }, new Vector3(10f, 0, -18.3f), 0, new Vector3(0.6f, 1f, 0.6f));
            Shapes.RoundedBox(t, new Vector3(9.35f, 0.82f, -19.0f), new Vector3(0.3f, 0.04f, 0.22f), M("#FFFFFF", 0.2f), "Paper tray", false, 0.01f);
            w.Station("desk", "Boss desk", new Vector3(10f, 0, -19.1f), new Vector3(10.6f, 0, -17.9f), new Vector3(1.8f, 1.3f, 0.9f), "Sit at the desk");
            w.Block(9.5f, -19.1f); w.Block(10.5f, -19.1f);

            // Printer.
            Shapes.RoundedBox(t, new Vector3(14.8f, 0.35f, -19.0f), new Vector3(0.9f, 0.7f, 0.7f), M("#B8BDC9", 0.4f), "Printer stand", false, 0.04f);
            Shapes.RoundedBox(t, new Vector3(14.8f, 0.9f, -19.0f), new Vector3(0.75f, 0.4f, 0.6f), M("#EDEFF4", 0.5f), "Printer", false, 0.06f);
            Shapes.RoundedBox(t, new Vector3(14.8f, 1.12f, -18.85f), new Vector3(0.5f, 0.04f, 0.3f), M("#FFFFFF", 0.2f), "Paper", false, 0.01f);
            Shapes.Ball(t, new Vector3(15.05f, 1.05f, -18.68f), 0.05f, Shapes.Glow(Shapes.Hex("#6CF08A")), "Light");
            w.Station("printer", "Printer", new Vector3(14.8f, 0, -19.0f), new Vector3(14.4f, 0, -18.0f), new Vector3(0.9f, 1.2f, 0.8f), "Watch it print");
            w.Block(14.8f, -19.0f);

            // Meeting table with two coworkers.
            w.Model(new[] { "tableRound" }, new Vector3(12.6f, 0, -17.2f), 0, new Vector3(1.5f, 0.78f, 1.5f));
            w.Model(new[] { "chair" }, new Vector3(11.7f, 0, -17.2f), 90, new Vector3(0.5f, 0.9f, 0.5f));
            w.Model(new[] { "chair" }, new Vector3(13.5f, 0, -17.2f), -90, new Vector3(0.5f, 0.9f, 0.5f));
            w.Coworker("Otto", new Vector3(11.55f, 0.42f, -17.2f), 90, "#9C8F86", "#E9DFD6");
            w.Coworker("Mabel", new Vector3(13.65f, 0.42f, -17.2f), -90, "#F2B37A", "#FFF1E0");
            w.Station("meeting", "Meeting table", new Vector3(12.6f, 0, -17.2f), new Vector3(12.6f, 0, -16.1f), new Vector3(1.5f, 1.0f, 1.5f), "Join the chat");
            w.Block(12.6f, -17.2f);

            // Filing cabinet on the left wall.
            Shapes.RoundedBox(t, new Vector3(8.65f, 0.7f, -16.4f), new Vector3(0.6f, 1.4f, 1.1f), M("#8E96A6", 0.5f), "Filing cabinet", false, 0.04f);
            for (int i = 0; i < 3; i++)
            {
                Shapes.RoundedBox(t, new Vector3(8.97f, 0.3f + i * 0.42f, -16.4f), new Vector3(0.04f, 0.34f, 0.95f), M("#A9B0BE", 0.5f), "Drawer", false, 0.02f);
                Shapes.RoundedBox(t, new Vector3(9.0f, 0.38f + i * 0.42f, -16.4f), new Vector3(0.03f, 0.04f, 0.25f), M("#3E3A48", 0.6f), "Handle", false, 0.01f);
            }
            w.Station("filing", "Filing cabinet", new Vector3(8.7f, 0, -16.4f), new Vector3(9.7f, 0, -16.4f), new Vector3(0.7f, 1.5f, 1.2f), "Peek in the drawers");

            // Coffee corner.
            w.Model(new[] { "kitchenCabinet" }, new Vector3(9.2f, 0, -14.9f), 90, new Vector3(0.8f, 0.9f, 0.8f));
            w.Model(new[] { "kitchenCoffeeMachine" }, new Vector3(9.2f, 0.9f, -14.9f), 90, new Vector3(0.35f, 0.4f, 0.35f));
            w.Station("coffee", "Coffee machine", new Vector3(9.2f, 0, -14.9f), new Vector3(10.1f, 0, -14.9f), new Vector3(0.8f, 1.4f, 0.8f), "Sniff the coffee");

            // A plant, a whiteboard chart and a rug.
            w.Model(new[] { "pottedPlant" }, new Vector3(15.3f, 0, -17.1f), 0, new Vector3(0.6f, 1.2f, 0.6f));
            w.Model(new[] { "rugRectangle" }, new Vector3(12.6f, 0.02f, -17.2f), 0, new Vector3(2.8f, 0.02f, 2.0f));
            Shapes.RoundedBox(t, new Vector3(12.6f, 1.7f, -19.72f), new Vector3(1.8f, 1.0f, 0.04f), M("#FFFFFF", 0.3f), "Chart", false, 0.02f);
            for (int i = 0; i < 4; i++)
                Shapes.RoundedBox(t, new Vector3(12.0f + i * 0.4f, 1.35f + i * 0.08f, -19.68f), new Vector3(0.22f, 0.16f + i * 0.16f, 0.02f), M(i % 2 == 0 ? "#7C5CFF" : "#5FAE5A", 0.3f), "Bar", false, 0.01f);

            world.Places.Add(new Outdoors.Place { Name = "Office", Point = s.Entrance, Spot = w.FrontDesk });
            Office = w;
            return w;
        }

        // ---------- The lab ----------

        public static Workplace BuildLab(Transform parent, House house, Outdoors world)
        {
            var w = new Workplace { Name = "Lab" };
            var s = Store.Shell(parent, house, world, "Lab", "Spark Lab", new RectInt(31, -20, 6, 7), "#E6F6F5", "#3FA8A0", "#F2F7F7");
            s.IsWork = true;
            w.Building = s;
            var t = s.transform;
            var white = M("#F7FAFA", 0.4f);
            var teal = M("#3FA8A0", 0.4f);

            // Front desk.
            Shapes.RoundedBox(t, new Vector3(35.7f, 0.45f, -15.2f), new Vector3(1.0f, 0.9f, 0.6f), teal, "Front desk", false, 0.04f);
            w.FrontDesk = w.Station(null, "Lab", new Vector3(35.7f, 0, -15.2f), new Vector3(35.0f, 0, -14.6f), new Vector3(1.0f, 1.2f, 0.7f), "Read the safety rules");
            w.Block(35.7f, -15.2f);

            // Microscope bench.
            Shapes.RoundedBox(t, new Vector3(32.6f, 0.45f, -19.1f), new Vector3(1.8f, 0.9f, 0.7f), white, "Bench", false, 0.04f);
            Shapes.Cylinder(t, new Vector3(32.4f, 1.0f, -19.1f), new Vector3(0.12f, 0.1f, 0.12f), M("#3E3A48", 0.5f), "Scope base");
            Shapes.RoundedBox(t, new Vector3(32.4f, 1.25f, -19.15f), new Vector3(0.08f, 0.4f, 0.08f), M("#3E3A48", 0.5f), "Scope arm", false, 0.02f);
            Shapes.Cylinder(t, new Vector3(32.4f, 1.42f, -19.05f), new Vector3(0.05f, 0.12f, 0.05f), M("#D7DCE2", 0.8f), "Eyepiece");
            for (int i = 0; i < 4; i++)
                Shapes.Cylinder(t, new Vector3(32.9f + i * 0.13f, 1.0f, -19.2f), new Vector3(0.04f, 0.09f, 0.04f), Shapes.Mat(Color.HSVToRGB(i * 0.22f, 0.5f, 0.95f), 0.6f), "Vial");
            w.Station("microscope", "Microscope", new Vector3(32.6f, 0, -19.1f), new Vector3(32.6f, 0, -18.1f), new Vector3(1.8f, 1.5f, 0.8f), "Peek through the lens");
            w.Block(32.2f, -19.1f); w.Block(33.0f, -19.1f);

            // Mixing bench with flasks.
            Shapes.RoundedBox(t, new Vector3(35.4f, 0.45f, -19.1f), new Vector3(1.6f, 0.9f, 0.7f), white, "Bench", false, 0.04f);
            string[] flasks = { "#FF6B9A", "#6CC4FF", "#FFD45C", "#7ED07A" };
            for (int i = 0; i < 4; i++)
            {
                Shapes.Ball(t, new Vector3(34.85f + i * 0.36f, 1.05f, -19.15f), 0.13f, Shapes.Glow(Shapes.Hex(flasks[i])), "Flask");
                Shapes.Cylinder(t, new Vector3(34.85f + i * 0.36f, 1.22f, -19.15f), new Vector3(0.04f, 0.08f, 0.04f), M("#E9F3F2", 0.9f), "Neck");
            }
            w.Station("mixing", "Mixing bench", new Vector3(35.4f, 0, -19.1f), new Vector3(35.2f, 0, -18.1f), new Vector3(1.6f, 1.5f, 0.8f), "Watch the bubbles");
            w.Block(35.0f, -19.1f); w.Block(35.8f, -19.1f);

            // Sample fridge.
            w.Model(new[] { "kitchenFridgeSmall", "kitchenFridge" }, new Vector3(31.75f, 0, -16.6f), 90, new Vector3(0.7f, 1.3f, 0.7f));
            w.Station("fridge", "Sample fridge", new Vector3(31.75f, 0, -16.6f), new Vector3(32.6f, 0, -16.6f), new Vector3(0.8f, 1.4f, 0.8f), "Feel the cold air");

            // Whiteboard on the right wall.
            Shapes.RoundedBox(t, new Vector3(36.8f, 1.6f, -17.4f), new Vector3(0.04f, 1.0f, 1.6f), M("#FFFFFF", 0.3f), "Whiteboard", false, 0.02f);
            for (int i = 0; i < 3; i++)
                Shapes.RoundedBox(t, new Vector3(36.77f, 1.85f - i * 0.22f, -17.4f), new Vector3(0.02f, 0.04f, 1.1f - i * 0.25f), M(i == 0 ? "#3FA8A0" : "#7C5CFF", 0.3f), "Writing", false, 0.01f);
            w.Station("whiteboard", "Whiteboard", new Vector3(36.6f, 0, -17.4f), new Vector3(35.8f, 0, -17.4f), new Vector3(0.4f, 2.0f, 1.6f), "Doodle on the board");

            w.Coworker("Dr. Fizz", new Vector3(34.0f, 0, -17.6f), 200, "#C8B6FF", "#F3EEFF", false);
            w.Model(new[] { "pottedPlant" }, new Vector3(31.8f, 0, -14.7f), 0, new Vector3(0.5f, 1.0f, 0.5f));

            world.Places.Add(new Outdoors.Place { Name = "Lab", Point = s.Entrance, Spot = w.FrontDesk });
            Lab = w;
            return w;
        }
    }
}
