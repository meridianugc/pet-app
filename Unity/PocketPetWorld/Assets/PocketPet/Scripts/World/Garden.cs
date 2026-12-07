using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    [Serializable]
    public class PlotState { public string seed = ""; public long planted; public int watered; }

    /// Four garden beds in the side yard. Plants grow in real time: a sprout after a
    /// little while, ready to pick a few hours after planting. Watering speeds them up.
    public class Garden : MonoBehaviour
    {
        public class Crop { public string Id, Name, Leaf, Fruit; public float Hours; }

        public static readonly Crop[] Crops =
        {
            new Crop { Id = "carrot", Name = "Carrots", Leaf = "#5FAE5A", Fruit = "#FF8A3D", Hours = 2f },
            new Crop { Id = "strawberry", Name = "Strawberries", Leaf = "#4E9E50", Fruit = "#E8414E", Hours = 3f },
            new Crop { Id = "tomato", Name = "Tomatoes", Leaf = "#5FAE5A", Fruit = "#E84A3A", Hours = 4f },
            new Crop { Id = "sunflower", Name = "Sunflowers", Leaf = "#6CBF63", Fruit = "#FFC93C", Hours = 5f },
        };

        public class Bed
        {
            public int Index;
            public Interactable Spot;
            public Transform Plants;
            public int ShownStage = -1;
        }

        public readonly List<Bed> Beds = new List<Bed>();
        Pet pet;

        public static Garden Build(Transform parent, House house, Pet pet)
        {
            var go = new GameObject("Garden");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<Garden>();
            g.pet = pet;
            g.Construct(house);
            return g;
        }

        PlotState State(int i)
        {
            var p = pet.Progress;
            if (p.plots == null) p.plots = new List<PlotState>();
            while (p.plots.Count < 4) p.plots.Add(new PlotState());
            return p.plots[i];
        }

        void Construct(House house)
        {
            var soil = Shapes.Mat(Shapes.Hex("#7A5538"), 0.1f);
            var wood = Shapes.Mat(Shapes.Hex("#B57E52"), 0.3f);
            // A little picket fence around the beds.
            for (float x = 7.6f; x <= 12.4f; x += 0.4f)
            {
                Shapes.RoundedBox(transform, new Vector3(x, 0.3f, -5.4f), new Vector3(0.08f, 0.6f, 0.05f), wood, "Picket", false, 0.02f);
            }
            for (int i = 0; i < 4; i++)
            {
                var center = new Vector3(8.5f + i * 1.2f, 0, -3.2f);
                var bedRoot = new GameObject("Bed " + (i + 1)).transform;
                bedRoot.SetParent(transform, false);
                bedRoot.position = center;
                Shapes.RoundedBox(bedRoot, new Vector3(0, 0.1f, 0), new Vector3(0.95f, 0.2f, 1.6f), wood, "Frame", false, 0.04f);
                Shapes.RoundedBox(bedRoot, new Vector3(0, 0.17f, 0), new Vector3(0.82f, 0.08f, 1.46f), soil, "Soil", false, 0.03f);
                var plants = new GameObject("Plants").transform;
                plants.SetParent(bedRoot, false);
                house.Grid.Block(HouseGrid.ToCell(center + new Vector3(0, 0, -0.4f)));
                house.Grid.Block(HouseGrid.ToCell(center + new Vector3(0, 0, 0.4f)));
                var col = bedRoot.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.3f, 0);
                col.size = new Vector3(1f, 0.6f, 1.7f);
                var spot = bedRoot.gameObject.AddComponent<Interactable>();
                spot.Title = "Garden bed";
                spot.UsePoint = center + new Vector3(0, 0, -1.3f);
                spot.FacePoint = center;
                spot.Autonomous = false;
                Beds.Add(new Bed { Index = i, Spot = spot, Plants = plants });
            }
            UpdateBeds();
        }

        /// 0 empty, 1 sprout, 2 growing, 3 ready.
        public int Stage(int i)
        {
            var s = State(i);
            if (string.IsNullOrEmpty(s.seed)) return 0;
            var crop = Array.Find(Crops, c => c.Id == s.seed);
            if (crop == null) return 0;
            double hours = (DateTime.UtcNow.Ticks - s.planted) / (double)TimeSpan.TicksPerHour + s.watered * 0.5;
            double t = hours / crop.Hours;
            return t >= 1 ? 3 : t >= 0.4 ? 2 : 1;
        }

        public string Describe(int i)
        {
            var s = State(i);
            int stage = Stage(i);
            if (stage == 0) return "Empty bed";
            var crop = Array.Find(Crops, c => c.Id == s.seed);
            if (stage == 3) return crop.Name + ": ready to pick!";
            double hours = crop.Hours - ((DateTime.UtcNow.Ticks - s.planted) / (double)TimeSpan.TicksPerHour + s.watered * 0.5);
            int mins = Mathf.Max(1, (int)(hours * 60));
            return crop.Name + ": ready in " + (mins >= 60 ? (mins / 60) + "h " + (mins % 60) + "m" : mins + "m");
        }

        /// Sets the bed's actions for what it needs right now.
        public void PrepareActions(Bed bed)
        {
            bed.Spot.Actions.Clear();
            int stage = Stage(bed.Index);
            if (stage == 0) bed.Spot.Add("Plant seeds", NeedKind.Fun, 0.2f, 6, PetPose.Play, "In you go, little seeds!").With(cost: 5, xp: 6, min: LifeStage.Kid);
            else if (stage == 3) bed.Spot.Add("Harvest", NeedKind.Hunger, 0.3f, 6, PetPose.Eat, "Look how big!").With(xp: 10, min: LifeStage.Kid);
            else bed.Spot.Add("Water", NeedKind.Comfort, 0.15f, 5, PetPose.Stand, "Drink up, plants!").With(xp: 5, min: LifeStage.Kid);
            bed.Spot.Title = Describe(bed.Index);
        }

        /// Called when the pet finishes something at a bed. Returns a message, if any.
        public string Finish(Interactable spot, PetAction action)
        {
            var bed = Beds.Find(b => b.Spot == spot);
            if (bed == null) return null;
            var s = State(bed.Index);
            string message = null;
            switch (action.Label)
            {
                case "Plant seeds":
                    var crop = Crops[UnityEngine.Random.Range(0, Crops.Length)];
                    s.seed = crop.Id; s.planted = DateTime.UtcNow.Ticks; s.watered = 0;
                    message = "Planted " + crop.Name.ToLowerInvariant() + "! Ready in about " + crop.Hours + " hours.";
                    break;
                case "Water":
                    s.watered = Mathf.Min(s.watered + 1, 4);
                    message = "Watered! The plants grow a little faster.";
                    break;
                case "Harvest":
                    var picked = Array.Find(Crops, c => c.Id == s.seed);
                    s.seed = ""; s.watered = 0;
                    pet.Progress.harvests++;
                    pet.AddBricks(12);
                    message = "Picked " + (picked != null ? picked.Name.ToLowerInvariant() : "the crop") + "! +12 bricks";
                    pet.First("harvest", "First harvest from the garden");
                    break;
            }
            pet.Save();
            UpdateBeds();
            return message;
        }

        float clock;
        void Update()
        {
            clock -= Time.deltaTime;
            if (clock <= 0) { clock = 20f; UpdateBeds(); }
        }

        void UpdateBeds()
        {
            foreach (var bed in Beds)
            {
                int stage = Stage(bed.Index);
                if (stage == bed.ShownStage) continue;
                bed.ShownStage = stage;
                foreach (Transform c in bed.Plants) Destroy(c.gameObject);
                if (stage == 0) continue;
                var crop = Array.Find(Crops, c => c.Id == State(bed.Index).seed);
                var leaf = Shapes.Mat(Shapes.Hex(crop.Leaf), 0.3f);
                var fruit = Shapes.Mat(Shapes.Hex(crop.Fruit), 0.5f);
                for (int r = 0; r < 3; r++)
                {
                    var p = new Vector3(0, 0.2f, -0.45f + r * 0.45f);
                    float size = stage == 1 ? 0.12f : stage == 2 ? 0.26f : 0.34f;
                    if (crop.Id == "sunflower" && stage >= 2)
                    {
                        Shapes.Cylinder(bed.Plants, p + Vector3.up * size, new Vector3(0.04f, size, 0.04f), leaf, "Stem");
                        if (stage == 3) Shapes.Ball(bed.Plants, p + Vector3.up * size * 2.1f, 0.22f, fruit, "Bloom").transform.localScale = new Vector3(0.24f, 0.24f, 0.08f);
                        continue;
                    }
                    Shapes.Ball(bed.Plants, p + Vector3.up * size * 0.4f, size, leaf, "Leaves");
                    if (stage == 3)
                        for (int k = 0; k < 3; k++)
                            Shapes.Ball(bed.Plants, p + new Vector3(Mathf.Cos(k * 2.1f) * 0.12f, 0.12f, Mathf.Sin(k * 2.1f) * 0.12f), 0.09f, fruit, "Fruit");
                }
            }
        }
    }
}
