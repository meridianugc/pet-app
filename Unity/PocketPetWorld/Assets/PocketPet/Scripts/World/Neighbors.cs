using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// How close the pet is with one neighbor. Saved with the pet's progress.
    [Serializable]
    public class Friendship
    {
        public string id;
        public int points;
        public string lastHi = "";
        public string lastPlay = "";
        public string lastGift = "";
    }

    /// The neighbor pets who live around town, and how close Mochi is with each.
    public static class Friends
    {
        public class Kind
        {
            public string Id, Name, Species, Fur, Belly, Likes, Hello, Favorite, Home, Model = "Neighbor";
            public string[] Lines;
        }

        public static readonly List<Kind> All = new List<Kind>
        {
            new Kind { Id = "pip", Name = "Pip", Species = "bunny", Fur = "#F4EDE4", Belly = "#FFFFFF", Home = "park",
                Likes = "flowers and quiet mornings", Hello = "Oh! H-hi...", Favorite = "plush",
                Lines = new[] { "I found a four-leaf clover!", "Do you like the pond too?", "Want to watch the ducks?", "You're nice to talk to." } },
            new Kind { Id = "biscuit", Name = "Biscuit", Species = "husky pup", Model = "Husky", Fur = "#C98B5A", Belly = "#F6DDC2", Home = "park",
                Likes = "fetch and zoomies", Hello = "HI HI HI!", Favorite = "ball",
                Lines = new[] { "Race you to the slide!", "I can run SO fast.", "Ball? Ball?! BALL!", "Best day ever!" } },
            new Kind { Id = "luna", Name = "Luna", Species = "fox", Model = "Fox", Fur = "#9E9AC8", Belly = "#ECEAF8", Home = "town",
                Likes = "books and stargazing", Hello = "Hello, friend.", Favorite = "book",
                Lines = new[] { "I read about the moon today.", "The cafe smells like cinnamon.", "Stars come out at nine.", "Want to hear a story?" } },
            new Kind { Id = "ziggy", Name = "Ziggy", Species = "raccoon", Fur = "#6C6872", Belly = "#D8D3DC", Home = "town",
                Likes = "jokes and snacks", Hello = "Heyyy buddy!", Favorite = "snack",
                Lines = new[] { "Why did the cookie cry? Its mom was a wafer so long!", "Got any snacks?", "I know a secret shortcut.", "You're my favorite neighbor." } },
        };

        public static Kind Get(string id) => All.Find(k => k.Id == id);

        public static readonly string[] Levels = { "New neighbor", "Pal", "Friend", "Good friend", "Best friend" };
        static readonly int[] Needed = { 0, 10, 30, 60, 100 };

        public static int Level(int points)
        {
            int level = 0;
            for (int i = 0; i < Needed.Length; i++) if (points >= Needed[i]) level = i;
            return level;
        }

        public static int NextAt(int points)
        {
            foreach (var n in Needed) if (points < n) return n;
            return -1;
        }

        public static Friendship Of(Progress p, string id)
        {
            if (p.friends == null) p.friends = new List<Friendship>();
            var f = p.friends.Find(x => x.id == id);
            if (f == null) { f = new Friendship { id = id }; p.friends.Add(f); }
            return f;
        }

        public static int BestFriends(Progress p)
        {
            int n = 0;
            if (p.friends != null) foreach (var f in p.friends) if (Level(f.points) >= 4) n++;
            return n;
        }

        public static int Count(Progress p, int atLeast)
        {
            int n = 0;
            if (p.friends != null) foreach (var f in p.friends) if (Level(f.points) >= atLeast) n++;
            return n;
        }
    }

    /// One neighbor pet walking around town. It wanders between favorite spots during
    /// the day, waves when Mochi comes close, and goes home at night.
    public class NeighborPet : MonoBehaviour
    {
        public Friends.Kind Kind;
        public Interactable Spot;
        public PetBody Body;
        public Vector3? Gather;   // during a town event, friends hang out by the stage
        public Vector3? Visit;    // coming over to Mochi's house
        DayCycle day;
        Transform mochi;
        Vector3[] route;
        int leg;
        float wait;
        bool home;
        float chatter;
        TextMesh nameTag;

        static readonly Vector3[] Park = { new Vector3(20, 0, 2), new Vector3(28, 0, 1), new Vector3(27.5f, 0, 9), new Vector3(21, 0, 8.5f), new Vector3(31, 0, 5), new Vector3(34, 0, 1.5f) };
        static readonly Vector3[] Town = { new Vector3(5, 0, -5.4f), new Vector3(13.5f, 0, -5.4f), new Vector3(33, 0, -5.4f), new Vector3(41, 0, -5.4f), new Vector3(14, 0, -12.5f), new Vector3(-4, 0, -12.5f) };

        public static NeighborPet Spawn(Transform parent, House house, Friends.Kind kind, DayCycle day, Transform mochi, int seed)
        {
            var go = new GameObject("Neighbor " + kind.Name);
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<NeighborPet>();
            n.Kind = kind;
            n.day = day;
            n.mochi = mochi;
            var rng = new System.Random(seed);
            var pool = new List<Vector3>(kind.Home == "park" ? Park : Town);
            pool.AddRange(kind.Home == "park" ? new[] { Town[0], Town[2] } : new[] { Park[0], Park[4] });
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            n.route = pool.ToArray();
            go.transform.position = n.route[0];
            n.Body = PetBody.Build(go.transform, new[] { kind.Model }, kind.Model == "Husky" ? 0.72f : 0.6f, kind.Fur, kind.Belly, 0);
            if (!n.Body.IsModel) n.Ears(kind);

            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.45f, 0);
            collider.size = new Vector3(1.1f, 0.9f, 1.1f);
            n.Spot = go.AddComponent<Interactable>();
            n.Spot.Title = kind.Name;
            n.Spot.Autonomous = false;
            n.Spot.Add("Say hi", NeedKind.Social, 0.25f, 3, PetPose.Stand, "Hi " + kind.Name + "!").With(xp: 3);
            n.Spot.Add("Play tag", NeedKind.Fun, 0.35f, 6, PetPose.Play, "Tag, you're it!").With(xp: 5, energy: 0.08f, min: LifeStage.Kid);
            n.Spot.Add("Share a snack", NeedKind.Social, 0.3f, 4, PetPose.Eat, "Want some?").With(xp: 5);
            n.Spot.Add("Give a gift", NeedKind.Social, 0.4f, 3, PetPose.Stand, "This is for you!").With(xp: 8);
            house.Objects.Add(n.Spot);

            var tag = new GameObject("Name tag");
            tag.transform.SetParent(go.transform, false);
            tag.transform.localPosition = new Vector3(0, 1.15f, 0);
            n.nameTag = tag.AddComponent<TextMesh>();
            if (Ui.Bold != null) { n.nameTag.font = Ui.Bold; tag.GetComponent<MeshRenderer>().sharedMaterial = Ui.Bold.material; }
            n.nameTag.text = kind.Name;
            n.nameTag.fontSize = 48;
            n.nameTag.characterSize = 0.035f;
            n.nameTag.anchor = TextAnchor.MiddleCenter;
            n.nameTag.color = Color.white;
            return n;
        }

        /// Gives each species its own ears or tail so they read differently from Mochi.
        void Ears(Friends.Kind kind)
        {
            var head = Body.HeadAnchor != null ? Body.HeadAnchor.parent : Body.transform;
            var fur = Shapes.Mat(Shapes.Hex(kind.Fur), 0.35f);
            var inner = Shapes.Mat(Shapes.Hex("#FFB7C8"), 0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#3A2A3E"), 0.6f);
            foreach (Transform t in head.GetComponentsInChildren<Transform>())
                if (t.name == "EarL" || t.name == "EarR") t.gameObject.SetActive(false);
            switch (kind.Species)
            {
                case "bunny":
                    foreach (var x in new[] { -0.08f, 0.08f })
                    {
                        var ear = Shapes.Ball(head, new Vector3(x, 0.34f, -0.03f), 0.2f, fur, "Ear").transform;
                        ear.localScale = new Vector3(0.09f, 0.34f, 0.06f);
                        ear.localRotation = Quaternion.Euler(0, 0, x * -60);
                        Shapes.Ball(ear, new Vector3(0, 0, 0.3f), 1, inner, "Inner").transform.localScale = new Vector3(0.5f, 0.8f, 0.4f);
                    }
                    break;
                case "husky pup":
                    foreach (var x in new[] { -0.2f, 0.2f })
                    {
                        var ear = Shapes.Ball(head, new Vector3(x, 0.08f, -0.02f), 0.2f, Shapes.Mat(Shapes.Hex("#8A5A36"), 0.3f), "Ear").transform;
                        ear.localScale = new Vector3(0.1f, 0.24f, 0.12f);
                        ear.localRotation = Quaternion.Euler(0, 0, x * 80);
                    }
                    break;
                case "fox":
                    foreach (var x in new[] { -0.13f, 0.13f })
                    {
                        var ear = Shapes.Make(PrimitiveType.Cube, head, new Vector3(x, 0.22f, -0.01f), new Vector3(0.12f, 0.12f, 0.05f), fur, "Ear").transform;
                        ear.localRotation = Quaternion.Euler(0, 0, 45);
                    }
                    break;
                case "raccoon":
                    var mask = Shapes.Ball(head, new Vector3(0, 0.06f, 0.15f), 0.2f, dark, "Mask").transform;
                    mask.localScale = new Vector3(0.36f, 0.1f, 0.12f);
                    foreach (var x in new[] { -0.15f, 0.15f })
                        Shapes.Ball(head, new Vector3(x, 0.2f, -0.02f), 0.12f, fur, "Ear").transform.localScale = new Vector3(0.12f, 0.12f, 0.06f);
                    break;
            }
        }

        bool Awake_ => day == null || (day.Now >= 7.5f && day.Now < 21.5f);

        void Update()
        {
            bool awake = Awake_;
            if (awake == home)
            {
                home = !awake;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = awake;
                GetComponent<Collider>().enabled = awake;
            }
            if (home) { Spot.UsePoint = Spot.FacePoint = new Vector3(999, 0, 999); return; }

            Vector3 pos = transform.position;
            float toMochi = mochi != null ? Vector3.Distance(pos, mochi.position) : 99;
            bool busy = toMochi < 1.8f;
            if (busy || wait > 0)
            {
                wait -= Time.deltaTime;
                Body.Show(busy ? PetPose.Sit : PetPose.Stand, false);
                if (mochi != null && toMochi < 4)
                {
                    var look = mochi.position - pos; look.y = 0;
                    if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5);
                }
            }
            else
            {
                var target = Visit.HasValue ? Visit.Value : Gather.HasValue && day != null && day.Now >= 10 && day.Now < 19 ? Gather.Value : route[leg % route.Length];
                var step = target - pos; step.y = 0;
                if (step.magnitude < 0.2f)
                {
                    if (!Gather.HasValue && !Visit.HasValue) leg++;
                    wait = UnityEngine.Random.Range(4f, 12f);
                }
                else
                {
                    transform.position = pos + step.normalized * Mathf.Min(step.magnitude, Time.deltaTime * 1.1f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step), Time.deltaTime * 6);
                    Body.Show(PetPose.Stand, true);
                }
            }
            // Friends stand where Mochi can walk up to them.
            Spot.FacePoint = transform.position;
            Spot.UsePoint = transform.position + transform.forward * 1.0f;

            chatter -= Time.deltaTime;
            if (nameTag != null && Camera.main != null)
            {
                nameTag.transform.rotation = Camera.main.transform.rotation;
                nameTag.gameObject.SetActive(toMochi < 7);
            }
        }

        public void Freeze(float seconds) => wait = Mathf.Max(wait, seconds);

        public string Line(System.Random rng = null)
        {
            if (chatter > 0) return null;
            chatter = 6;
            return Kind.Lines[UnityEngine.Random.Range(0, Kind.Lines.Length)];
        }
    }
}
