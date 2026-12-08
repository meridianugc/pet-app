using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// People who live and work in town. They stroll the sidewalks or stand behind
    /// counters; walk up and talk to them, pick what to say, and they remember you.
    /// Staff can take your order or ring you up, and folks on the street hand out
    /// little errands (deliver a letter, bring someone a coffee) for bricks.
    public class Townsfolk : MonoBehaviour
    {
        public static Townsfolk Instance;

        public class Kind
        {
            public string Id, Name, Model, Role, Hello, Small;
            public string[] Chat;       // what they talk about
            public string Store;        // the shop they work in, or null for street folk
            public Vector3 Post;        // where staff stand
            public float PostYaw;
        }

        public static readonly List<Kind> All = new List<Kind>
        {
            new Kind { Id = "rosa", Name = "Rosa", Model = "Chef_Female", Role = "barista at Bean & Bloom", Store = "Cafe",
                Hello = "Welcome to Bean & Bloom! I'm Rosa. I make every drink with love.", Small = "The morning rush was wild!",
                Chat = new[] { "I'm trying a new cinnamon foam. Don't tell anyone.", "Regulars get a smiley face on their cup.", "The cocoa is extra chocolatey on cold days." } },
            new Kind { Id = "kim", Name = "Kim", Model = "Worker_Female", Role = "cashier at Sunny Market", Store = "Market",
                Hello = "Hi there! I'm Kim. I run the registers at Sunny Market.", Small = "I scanned 400 bananas today. A new record!",
                Chat = new[] { "The strawberries just came in. So fresh.", "Pro tip: the bakery aisle restocks every morning.", "I know every price in this store by heart." } },
            new Kind { Id = "max", Name = "Max", Model = "Casual2_Male", Role = "clerk at Tumble Toys", Store = "Toy shop",
                Hello = "Hey hey! I'm Max. I test all the toys. It's a tough job.", Small = "I've been bouncing this ball for an hour.",
                Chat = new[] { "The squeaky duck is our best seller.", "I built a tower of blocks taller than me yesterday!", "Kids love the plush bunnies." } },
            new Kind { Id = "park", Name = "Ms. Park", Model = "Suit_Female", Role = "receptionist at Brightside Co.", Store = "Office",
                Hello = "Good day. I'm Ms. Park, I keep Brightside running smoothly.", Small = "The phones have not stopped ringing.",
                Chat = new[] { "The boss desk is the one with the big screen.", "Otto and Mabel argue about the window desk every week.", "Always read before you sign. Always." } },
            new Kind { Id = "lee", Name = "Dr. Lee", Model = "Doctor_Female_Young", Role = "scientist at Spark Lab", Store = "Lab",
                Hello = "Oh! Hello. I'm Dr. Lee. Mind the bubbling flasks.", Small = "Something in the fridge is glowing. In a good way.",
                Chat = new[] { "Blue and yellow make green. Science!", "We're studying why plants love sunlight.", "Goggles are always in style." } },
            new Kind { Id = "leo", Name = "Leo", Model = "Casual_Male", Role = "skater who lives down the street",
                Hello = "Yo! I'm Leo. Nice pup!", Small = "Just cruising around town.",
                Chat = new[] { "The hiking trail has the best view in town.", "I'm saving up for a new skateboard.", "Have you tried the slide in the park? Classic." } },
            new Kind { Id = "ivy", Name = "Ivy", Model = "Casual2_Female", Role = "artist who paints by the pond",
                Hello = "Hello! I'm Ivy. I paint the ducks at the pond.", Small = "The light is so pretty today.",
                Chat = new[] { "I painted your house once. It's very cozy.", "The ducks never sit still for their portraits.", "Sunsets here are pink and gold." } },
            new Kind { Id = "sam", Name = "Sam", Model = "Casual3_Male", Role = "mail carrier",
                Hello = "Howdy! I'm Sam, I bring everyone's mail.", Small = "Three more streets to go!",
                Chat = new[] { "Somebody in town gets a LOT of letters.", "I know every mailbox by its squeak.", "Rain or shine, the mail gets there." } },
            new Kind { Id = "nora", Name = "Nora", Model = "Casual3_Female", Role = "jogger training for a race",
                Hello = "Hi! I'm Nora. Can't stop, I'm training! Okay, I can stop for a second.", Small = "Five laps around the park today.",
                Chat = new[] { "Stretch first, always.", "The town race is coming up soon!", "Running with a dog would be so fun." } },
            new Kind { Id = "june", Name = "Grandma June", Model = "OldClassy_Female", Role = "the town's sweetest grandma",
                Hello = "Oh, aren't you precious! I'm June. Everyone calls me Grandma June.", Small = "I baked cookies for the whole street.",
                Chat = new[] { "In my day this was all farmland.", "My secret ingredient is a pinch of love.", "You remind me of my old dog, Biscuit." } },
            new Kind { Id = "grant", Name = "Mr. Grant", Model = "Suit_Male", Role = "banker who's always in a hurry",
                Hello = "Ah, hello. Grant. Banker. Very busy. Very nice to meet you.", Small = "Meetings, meetings, meetings.",
                Chat = new[] { "Save a few bricks every day and watch them grow.", "I haven't had a vacation in six years.", "A good handshake says a lot." } },
            new Kind { Id = "gus", Name = "Gus", Model = "Casual_Bald", Role = "handyman who fixes everything",
                Hello = "Hey there. Name's Gus. If it's broken, I fix it.", Small = "Fixed two leaky faucets already.",
                Chat = new[] { "A little oil fixes most squeaks.", "Builder bots? Hmm. They're alright, I guess.", "Measure twice, cut once." } },
        };

        static readonly string[] Jokes =
        {
            "Why did the dog sit in the shade? It didn't want to be a hot dog!",
            "What do you call a sleeping bull? A bulldozer!",
            "Why are fish so smart? They live in schools!",
            "What did the ocean say to the beach? Nothing, it just waved!",
        };

        class Errand { public string From, To, Thing, Line; public int Reward; }
        static readonly (string thing, string line)[] Things =
        {
            ("letter", "Could you bring this letter to {0}? It's important!"),
            ("package", "This package is for {0}. Would you deliver it?"),
            ("flowers", "Would you give these flowers to {0}? Tell them they're from me!"),
            ("cookies", "I made cookies for {0}. Could you take them over?"),
        };

        Pet pet;
        GameHud hud;
        Shopping shopping;
        DayCycle day;
        House house;
        readonly List<Person> people = new List<Person>();
        Errand errand;
        GameObject marker, carried;

        public static Townsfolk Build(Transform parent, Pet pet, GameHud hud, House house, Shopping shopping, DayCycle day)
        {
            var go = new GameObject("Townsfolk");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Townsfolk>();
            Instance = t;
            t.pet = pet; t.hud = hud; t.shopping = shopping; t.day = day; t.house = house;
            var rng = new System.Random(11);
            foreach (var kind in All)
            {
                Vector3[] route;
                if (kind.Store != null)
                {
                    var store = Store.All.Find(s => s.Title == kind.Store);
                    if (store == null) continue;
                    var reg = store.Register;
                    Vector3 post;
                    if (reg != null)
                    {
                        // Behind the counter, facing the customer.
                        var across = reg.FacePoint - reg.UsePoint; across.y = 0;
                        post = reg.FacePoint + across.normalized * 0.75f;
                    }
                    else
                    {
                        var wp = Workplace.Office != null && Workplace.Office.Building == store ? Workplace.Office : Workplace.Lab != null && Workplace.Lab.Building == store ? Workplace.Lab : null;
                        var desk = wp?.FrontDesk;
                        post = desk != null ? desk.FacePoint + (desk.FacePoint - desk.UsePoint).normalized * 0.7f : store.Entrance;
                    }
                    route = new[] { post };
                }
                else
                {
                    // Street folk stroll up and down a sidewalk, sometimes crossing at the crosswalk.
                    bool north = rng.Next(2) == 0;
                    float z = north ? -6.4f : -10.6f;
                    float a = -8 + (float)rng.NextDouble() * 20, b = 18 + (float)rng.NextDouble() * 26;
                    route = rng.Next(3) == 0
                        ? new[] { new Vector3(a, 0, z), new Vector3(3.2f, 0, z), new Vector3(3.2f, 0, north ? -10.6f : -6.4f), new Vector3(b, 0, north ? -10.6f : -6.4f), new Vector3(3.2f, 0, north ? -10.6f : -6.4f), new Vector3(3.2f, 0, z) }
                        : new[] { new Vector3(a, 0, z), new Vector3(b, 0, z) };
                }
                var person = Person.Spawn(go.transform, kind, route, rng.Next(1000));
                if (person == null) continue;
                person.Spot.Add("Talk to " + kind.Name, NeedKind.Social, 0.12f, 1f, PetPose.Stand, "Hi!").With(xp: 2);
                house.Objects.Add(person.Spot);
                person.Watch(pet.transform);
                t.people.Add(person);
            }
            return t;
        }

        Friendship Of(string id)
        {
            var f = pet.Progress.folks.Find(x => x.id == id);
            if (f == null) { f = new Friendship { id = id }; pet.Progress.folks.Add(f); }
            return f;
        }

        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string LevelName(int points) => points >= 40 ? "Good friend" : points >= 15 ? "Friend" : points > 0 ? "Acquaintance" : "Stranger";

        /// Before the ring opens on a person: keep the label fresh.
        public void Prepare(Interactable item)
        {
            var person = people.Find(p => p.Spot == item);
            if (person == null) return;
            item.Title = person.Kind.Name;
            if (errand != null && errand.To == person.Kind.Id)
                foreach (var a in item.Actions) a.Label = "Deliver the " + errand.Thing;
            else
                foreach (var a in item.Actions) a.Label = "Talk to " + person.Kind.Name;
        }

        public bool Finish(Interactable item, PetAction action)
        {
            var person = item == null ? null : people.Find(p => p.Spot == item);
            if (person == null) return false;
            if (errand != null && errand.To == person.Kind.Id) { Deliver(person); return true; }
            Talk(person);
            return true;
        }

        // ---------- Conversations ----------

        void Talk(Person person)
        {
            var k = person.Kind;
            var f = Of(k.Id);
            person.Hold(pet.transform, 30f);
            if (f.points == 0 && string.IsNullOrEmpty(f.lastHi))
            {
                Card(k, k.Hello, new List<(string, Action)>
                {
                    ("Nice to meet you! I'm " + pet.Name + ".", () => Gain(person, 4, "\"" + pet.Name + "! What a great name.\"")),
                    ("You look like you're having a great day!", () => Gain(person, 3, "\"Aw, thank you! Now I am.\"")),
                    ("Gotta go, bye!", () => Gain(person, 1, "\"Oh! Okay, see you around!\"")),
                });
                f.lastHi = Today;
                return;
            }
            var options = new List<(string, Action)>();
            options.Add(("How's your day going?", () => Gain(person, f.lastHi == Today ? 0 : 3, "\"" + (UnityEngine.Random.value < 0.5f ? k.Small : k.Chat[UnityEngine.Random.Range(0, k.Chat.Length)]) + "\"")));
            if (k.Store == "Cafe") options.Add(("I'd like to order, please.", () => OpenStore("Cafe", StoreSheet.Mode.Menu, "\"Coming right up! What can I get you?\"")));
            else if (k.Store == "Market" || k.Store == "Toy shop") options.Add(("Can you ring me up?", () => RingUp(k.Store)));
            else if (k.Store == "Office" || k.Store == "Lab") options.Add(("Any tips for work?", () => Gain(person, 1, "\"" + k.Chat[UnityEngine.Random.Range(0, k.Chat.Length)] + "\"")));
            else if (errand == null && f.lastPlay != Today) options.Add(("Need any help today?", () => GiveErrand(person)));
            options.Add(("Want to hear a joke?", () =>
            {
                string joke = Jokes[UnityEngine.Random.Range(0, Jokes.Length)];
                bool laughed = UnityEngine.Random.value < 0.7f;
                if (laughed) person.Cheer();
                Gain(person, laughed ? 2 : 0, pet.Name + ": \"" + joke + "\"\n" + k.Name + (laughed ? ": \"Ha! Good one!\"" : ": \"...I don't get it.\""));
            }));
            options.Add(("See you later!", () => { person.Release(); hud.ShowToast(k.Name + ": \"Bye, " + pet.Name + "!\""); }));
            f.lastHi = Today;
            string greet = f.points >= 40 ? "There's my favorite pup! " : f.points >= 15 ? "Hey, " + pet.Name + "! " : "Oh, hi again! ";
            Card(k, greet + "What's up?", options);
        }

        void Gain(Person person, int points, string line)
        {
            var f = Of(person.Kind.Id);
            int before = f.points;
            f.points += points;
            hud.ShowToast(line + (points > 0 ? "  +" + points + " friendship" : ""));
            if (points >= 3) { person.Cheer(); Juice.Burst(person.transform.position + Vector3.up * 1.9f, Shapes.Hex("#FF9DB5"), 14); }
            if (LevelName(f.points) != LevelName(before) && f.points > 0)
            {
                hud.ShowToast(person.Kind.Name + " is now your " + LevelName(f.points).ToLowerInvariant() + "!");
                pet.First("folk-" + person.Kind.Id + "-" + LevelName(f.points), "Became " + LevelName(f.points).ToLowerInvariant() + "s with " + person.Kind.Name);
                Juice.Play("wish");
            }
            pet.Report("chat");
            pet.Save();
            person.Release(4f);
        }

        void OpenStore(string title, StoreSheet.Mode mode, string line)
        {
            var store = Store.All.Find(s => s.Title == title);
            if (store == null) return;
            hud.ShowToast(line);
            shopping.OpenSheet(store, mode, null);
        }

        void RingUp(string title)
        {
            var store = Store.All.Find(s => s.Title == title);
            if (store == null) return;
            if (Cart.Store != store || Cart.Count == 0) { hud.ShowToast("\"Your cart's empty! Grab something off the shelves first.\""); return; }
            OpenStore(title, StoreSheet.Mode.Checkout, "\"Let's see what you've got!\"");
        }

        // ---------- Errands ----------

        void GiveErrand(Person giver)
        {
            var targets = people.FindAll(p => p != giver);
            if (targets.Count == 0) return;
            var to = targets[UnityEngine.Random.Range(0, targets.Count)];
            var thing = Things[UnityEngine.Random.Range(0, Things.Length)];
            errand = new Errand { From = giver.Kind.Id, To = to.Kind.Id, Thing = thing.thing, Reward = 20 + UnityEngine.Random.Range(0, 3) * 5 };
            Of(giver.Kind.Id).lastPlay = Today;
            string where = to.Kind.Store != null ? " at the " + to.Kind.Store.ToLowerInvariant() : " out on the street";
            Card(giver.Kind, string.Format(thing.line, to.Kind.Name) + "\n\nYou'll find " + to.Kind.Name + where + ".", new List<(string, Action)>
            {
                ("You got it!", () => { Carry(thing.thing); hud.ShowToast("Errand: bring the " + thing.thing + " to " + to.Kind.Name + ". Follow the glowing light!"); giver.Release(3f); }),
                ("Sorry, not today.", () => { errand = null; giver.Release(3f); hud.ShowToast(giver.Kind.Name + ": \"No worries!\""); }),
            });
        }

        void Deliver(Person to)
        {
            var from = All.Find(k => k.Id == errand.From);
            int reward = errand.Reward;
            string thing = errand.Thing;
            errand = null;
            Carry(null);
            pet.AddBricks(reward);
            Of(from.Id).points += 3;
            to.Cheer();
            Gain(to, 4, to.Kind.Name + ": \"A " + thing + " from " + from.Name + "? That's so sweet!\"  +" + reward + " bricks");
            pet.First("errand", "Ran a first errand around town");
            Juice.Play("coin");
        }

        void Carry(string thing)
        {
            if (carried != null) Destroy(carried);
            carried = null;
            if (thing == null) return;
            var root = new GameObject("Errand " + thing).transform;
            root.SetParent(pet.Body.transform, false);
            float s = pet.Body.Height / 0.8f;
            root.localPosition = new Vector3(0, 0.3f * s, 0.36f * s);
            root.localScale = Vector3.one * s;
            switch (thing)
            {
                case "letter": Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.22f, 0.01f, 0.15f), Shapes.Mat(Shapes.Hex("#FFF6E0"), 0.2f), "Letter", false, 0.003f);
                    Shapes.Ball(root, new Vector3(0, 0.01f, 0), 0.04f, Shapes.Mat(Shapes.Hex("#E74C3C"), 0.4f), "Seal"); break;
                case "package": Shapes.RoundedBox(root, new Vector3(0, 0.06f, 0), new Vector3(0.2f, 0.14f, 0.2f), Shapes.Mat(Shapes.Hex("#C9A777"), 0.2f), "Box", false, 0.01f); break;
                case "flowers":
                    for (int i = 0; i < 5; i++) Shapes.Ball(root, new Vector3(-0.06f + i * 0.03f, 0.1f + (i % 2) * 0.03f, 0), 0.06f, Shapes.Mat(Color.HSVToRGB(0.9f - i * 0.08f, 0.5f, 1f), 0.3f), "Bloom");
                    Shapes.Cylinder(root, new Vector3(0, 0.03f, 0), new Vector3(0.05f, 0.05f, 0.05f), Shapes.Mat(Shapes.Hex("#5FAE5A"), 0.3f), "Stems"); break;
                default: Shapes.Cylinder(root, new Vector3(0, 0.03f, 0), new Vector3(0.18f, 0.02f, 0.18f), Shapes.Mat(Shapes.Hex("#B07A4F"), 0.3f), "Cookies"); break;
            }
            carried = root.gameObject;
        }

        // ---------- The talk card ----------

        RectTransform card;
        public bool CardOpen => card != null;

        void Card(Kind k, string text, List<(string label, Action act)> options)
        {
            if (card != null) Destroy(card.gameObject);
            var bg = Ui.Panel("Talk", hud.Safe, Ui.Card);
            Ui.Shadow(bg, 0.22f, 8);
            card = bg.rectTransform;
            float room = hud.Safe.rect.height > 1 ? hud.Safe.rect.height - 16 : 360;
            float h = Mathf.Min(room, 132 + options.Count * 48);
            Ui.Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(366, h));
            var head = Ui.Panel("Head", card, Shapes.Hex("#FF8A5B"));
            Ui.Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(366, 40));
            var f = Of(k.Id);
            var t = Ui.Label("Name", head.transform, k.Name + "  ·  " + (f.points > 0 ? LevelName(f.points) : k.Role), 15, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(336, 34));
            var body = Ui.Label("Says", card, "\"" + text + "\"", 14, Ui.Ink, false, TextAnchor.UpperLeft);
            Ui.Place(body.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(330, h - 58 - options.Count * 48));
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                var b = Ui.Button(o.label, card, o.label, i == 0 ? Shapes.Hex("#FFF1E8") : Color.white, Ui.Ink, 13, () =>
                {
                    var mine = card;
                    card = null;
                    if (mine != null) Destroy(mine.gameObject);
                    o.act();
                    Work.Instance?.Refresh();
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8 + (options.Count - 1 - i) * 48), new Vector2(340, 42));
            }
            Work.Instance?.Refresh();
        }

        /// For the cloud screenshot run.
        public Person Demo(string id, bool met)
        {
            var person = people.Find(p => p.Kind.Id == id);
            if (person == null) return null;
            if (met) { var f = Of(id); f.lastHi = "before"; f.points = Math.Max(f.points, 16); }
            Talk(person);
            return person;
        }

        public void CloseCard() { if (card != null) { Destroy(card.gameObject); card = null; } Work.Instance?.Refresh(); }

        void Update()
        {
            float hour = day != null ? day.Now : 12f;
            bool night = hour >= 21.5f || hour < 7f;
            foreach (var p in people)
            {
                if (p == null) continue;
                bool show = p.Kind.Store != null || !night || p.Kind.Id == "leo" || p.Kind.Id == "nora";
                if (p.gameObject.activeSelf != show) p.gameObject.SetActive(show);
            }
            // The glowing light over whoever gets the errand.
            Person target = errand == null ? null : people.Find(p => p.Kind.Id == errand.To);
            if (target == null || !target.gameObject.activeInHierarchy) { if (marker != null) marker.SetActive(false); return; }
            if (marker == null)
            {
                marker = Shapes.Ball(null, Vector3.zero, 0.25f, Shapes.Glow(Shapes.Hex("#FFD45C")), "Errand marker");
                foreach (var c in marker.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            marker.SetActive(true);
            marker.transform.position = target.transform.position + Vector3.up * (2.3f + Mathf.Sin(Time.time * 3f) * 0.12f);
        }
    }

    /// One townsperson: an animated character that walks a route, or stands at a post,
    /// and stops to face Mochi when Mochi comes to chat.
    public class Person : MonoBehaviour
    {
        public Townsfolk.Kind Kind;
        public Interactable Spot;
        Vector3[] route;
        int leg;
        float wait, hold;
        Transform holdFor;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>();
        string current = "", oneShot;
        float oneShotLeft;
        TextMesh tag;

        static readonly string[] Clips = { "idle", "walk", "victory", "pickup" };

        public static Person Spawn(Transform parent, Townsfolk.Kind kind, Vector3[] route, int seed)
        {
            var prefab = Resources.Load<GameObject>("Packs/People/" + kind.Model);
            var go = new GameObject(kind.Name);
            go.transform.SetParent(parent, false);
            go.transform.position = route[0];
            var p = go.AddComponent<Person>();
            p.Kind = kind;
            p.route = route;
            p.leg = seed % route.Length;
            p.wait = seed % 7;
            var holder = new GameObject("Body");
            holder.transform.SetParent(go.transform, false);
            if (prefab != null)
            {
                var model = Instantiate(prefab, holder.transform);
                Catalog.Fit(holder.transform, model.transform, new Vector3(1.2f, 1.75f, 1.2f), true);
                Dress(model, seed);
                p.SetUpAnimation(model, kind.Model);
            }
            else
            {
                Shapes.Cylinder(holder.transform, new Vector3(0, 0.6f, 0), new Vector3(0.45f, 0.6f, 0.45f), Shapes.Mat(Shapes.Hex("#7C5CFF"), 0.3f), "Body");
                Shapes.Ball(holder.transform, new Vector3(0, 1.45f, 0), 0.42f, Shapes.Mat(Shapes.Hex("#F2C9A0"), 0.3f), "Head");
            }
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.35f;
            p.Spot = go.AddComponent<Interactable>();
            p.Spot.Title = kind.Name;
            p.Spot.Autonomous = false;
            p.Spot.UsePoint = go.transform.position + go.transform.forward;
            p.Spot.FacePoint = go.transform.position;

            var font = Ui.Bold;
            if (font != null)
            {
                var tagGo = new GameObject("Name tag");
                tagGo.transform.SetParent(go.transform, false);
                tagGo.transform.localPosition = new Vector3(0, 2.05f, 0);
                p.tag = tagGo.AddComponent<TextMesh>();
                p.tag.font = font;
                p.tag.text = kind.Name;
                p.tag.fontSize = 48;
                p.tag.characterSize = 0.03f;
                p.tag.anchor = TextAnchor.MiddleCenter;
                p.tag.color = Color.white;
                tagGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            return p;
        }

        static readonly string[] SkinTones = { "#F6D3B3", "#E8B98F", "#C98E62", "#9C6644", "#6F4A32" };
        static readonly string[] HairColors = { "#2B2118", "#5A3B24", "#A0662D", "#E3C07A", "#B8B8B8", "#8E3B2E" };
        static readonly string[] Cloth = { "#5B8DEF", "#E86A6A", "#5FAE5A", "#F2C14E", "#8E6CDE", "#3FA8A0", "#F28AB2", "#4A4658", "#E9E4F2", "#C98F5E" };

        /// Gives each person their own skin, hair and outfit colors.
        static void Dress(GameObject model, int seed)
        {
            var rng = new System.Random(seed * 7 + 3);
            string skin = SkinTones[rng.Next(SkinTones.Length)];
            string hair = HairColors[rng.Next(HairColors.Length)];
            var used = new Dictionary<string, Material>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "");
                    if (!used.TryGetValue(n, out var m))
                    {
                        string l = n.ToLowerInvariant();
                        string hex = l.Contains("skin") ? skin
                            : l.Contains("hair") || l.Contains("beard") || l.Contains("brow") ? hair
                            : l.Contains("face") || l.Contains("eye") ? "#2E2420"
                            : l.Contains("dark") || l.Contains("shoe") || l.Contains("boot") ? "#3A3542"
                            : Cloth[rng.Next(Cloth.Length)];
                        m = Shapes.Mat(Shapes.Hex(hex), l.Contains("hair") ? 0.35f : 0.25f);
                        used[n] = m;
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }

        void SetUpAnimation(GameObject model, string name)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var clips = Resources.LoadAll<AnimationClip>("Packs/People/" + name);
            if (clips.Length == 0) return;
            graph = PlayableGraph.Create("Person " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Person", animator);
            mixer = AnimationMixerPlayable.Create(graph, Clips.Length);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < Clips.Length; i++)
            {
                AnimationClip found = null;
                foreach (var c in clips)
                {
                    string n = c.name.ToLowerInvariant();
                    if (n == Clips[i] || n.EndsWith("|" + Clips[i]) || n.EndsWith("_" + Clips[i])) { found = c; break; }
                }
                if (found == null && i == 0) { graph.Destroy(); return; }
                var playable = AnimationClipPlayable.Create(graph, found ?? clips[0]);
                playable.SetApplyFootIK(false);
                graph.Connect(playable, 0, mixer, i);
                slots[Clips[i]] = i;
            }
            mixer.SetInputWeight(0, 1);
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void Play(string clip)
        {
            if (!graph.IsValid() || clip == current) return;
            current = clip;
            if (!slots.TryGetValue(clip, out var index)) index = 0;
            var p = mixer.GetInput(index);
            if (clip == "victory" || clip == "pickup") p.SetTime(0);
        }

        /// Stops and faces someone, for a chat.
        public void Hold(Transform who, float seconds) { holdFor = who; hold = seconds; }
        public void Release(float after = 0f) { hold = Mathf.Min(hold, after); }
        public void Cheer() { oneShot = "victory"; oneShotLeft = 1.6f; }

        void Update()
        {
            var pos = transform.position;
            string want = "idle";
            if (hold > 0 && holdFor != null)
            {
                hold -= Time.deltaTime;
                var look = holdFor.position - pos; look.y = 0;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6);
            }
            else if (route.Length > 1)
            {
                var target = route[leg % route.Length];
                var step = target - pos; step.y = 0;
                // Pause politely if Mochi is right in the way.
                bool blocked = holdFor != null && Vector3.Distance(holdFor.position, pos + step.normalized * 0.6f) < 0.6f;
                if (wait > 0) wait -= Time.deltaTime;
                else if (step.magnitude < 0.15f) { leg++; wait = UnityEngine.Random.Range(1f, 5f); }
                else if (!blocked)
                {
                    transform.position = pos + step.normalized * Mathf.Min(step.magnitude, Time.deltaTime * 1.25f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step), Time.deltaTime * 5);
                    want = "walk";
                }
            }
            else if (route.Length == 1)
            {
                var back = route[0] - pos; back.y = 0;
                if (back.sqrMagnitude > 0.02f) { transform.position = pos + back.normalized * Mathf.Min(back.magnitude, Time.deltaTime); want = "walk"; }
            }
            if (oneShotLeft > 0) { oneShotLeft -= Time.deltaTime; want = oneShot; }
            Play(want);
            if (graph.IsValid())
                for (int i = 0; i < Clips.Length; i++)
                {
                    float w = slots.TryGetValue(current, out var idx) && idx == i ? 1 : 0;
                    mixer.SetInputWeight(i, Mathf.MoveTowards(mixer.GetInputWeight(i), w, Time.deltaTime * 6));
                }

            // Mochi talks from in front of them.
            Spot.FacePoint = transform.position;
            Spot.UsePoint = transform.position + transform.forward * 1.1f;
            if (tag != null && Camera.main != null)
            {
                tag.transform.rotation = Camera.main.transform.rotation;
                tag.gameObject.SetActive(Camera.main != null && Vector3.Distance(Camera.main.transform.position, transform.position) < 14f);
            }
        }

        public void Watch(Transform mochi) { if (hold <= 0) holdFor = mochi; }
    }
}
