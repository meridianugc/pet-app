using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketPet
{
    /// A different town event each week. It runs Friday to Sunday in the park, and the
    /// rest of the week a poster says what's coming.
    public static class TownEvents
    {
        public class Kind
        {
            public string Id, Name, Pitch, How, Game, Color;
        }

        public static readonly List<Kind> All = new List<Kind>
        {
            new Kind { Id = "talent", Name = "Talent Show", Game = "rhythm", Color = "#7C5CFF",
                Pitch = "Everyone in town shows off a talent on the park stage.", How = "Tap a lane when its note reaches the line. Hit the beat to wow the crowd!" },
            new Kind { Id = "picnic", Name = "Pet Picnic", Game = "orders", Color = "#E9775A",
                Pitch = "A big picnic on the lawn. Pack the best basket!", How = "Tap the foods each friend asks for to fill the picnic basket." },
            new Kind { Id = "science", Name = "Science Fair", Game = "potions", Color = "#2FA39A",
                Pitch = "Bubbling potions and big ideas at the science tent.", How = "Watch the flasks light up, then tap them in the same order." },
            new Kind { Id = "cleanup", Name = "Park Clean-up Day", Game = "cleanup", Color = "#5FAE5A",
                Pitch = "The whole town helps make the park sparkle.", How = "Tap the litter before it blows away. Leave the flowers!" },
            new Kind { Id = "mayor", Name = "Mayor for a Day", Game = "decisions", Color = "#E0A43A",
                Pitch = "Pets take turns being mayor and sorting the town's mail.", How = "Red stamp means do it now. Blue means later. Sort fast!" },
        };

        /// Screenshots set this to show an event on any day.
        public static bool ForceActive;

        public static int WeekNumber(DateTime d) => CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        public static string WeekId(DateTime d) => d.Year + "-W" + WeekNumber(d);
        public static Kind ThisWeek => All[(WeekNumber(DateTime.Now) + DateTime.Now.Year) % All.Count];
        public static bool Active => ForceActive || DateTime.Now.DayOfWeek == DayOfWeek.Friday || DateTime.Now.DayOfWeek == DayOfWeek.Saturday || DateTime.Now.DayOfWeek == DayOfWeek.Sunday;

        public static string DaysUntil()
        {
            int days = ((int)DayOfWeek.Friday - (int)DateTime.Now.DayOfWeek + 7) % 7;
            return days == 1 ? "tomorrow" : "in " + days + " days, on Friday";
        }

        public static string Medal(int score) => score >= 18 ? "gold" : score >= 10 ? "silver" : "bronze";

        public static string RibbonThisWeek(Progress p)
        {
            string week = WeekId(DateTime.Now);
            string best = null;
            if (p.ribbons != null)
                foreach (var r in p.ribbons)
                {
                    var parts = r.Split('|');
                    if (parts.Length == 3 && parts[0] == week) best = parts[2];
                }
            return best;
        }

        public static int Golds(Progress p)
        {
            int n = 0;
            if (p.ribbons != null) foreach (var r in p.ribbons) if (r.EndsWith("|gold")) n++;
            return n;
        }

        static int Rank(string medal) => medal == "gold" ? 3 : medal == "silver" ? 2 : medal == "bronze" ? 1 : 0;

        /// Records a result. Returns the bricks earned (only for a better ribbon than before this week).
        public static int Record(Progress p, int score, out string medal, out bool better)
        {
            medal = Medal(score);
            string had = RibbonThisWeek(p);
            better = Rank(medal) > Rank(had);
            p.bestEvent = Mathf.Max(p.bestEvent, score);
            if (!better) return 0;
            string week = WeekId(DateTime.Now);
            p.ribbons.RemoveAll(r => r.StartsWith(week + "|"));
            p.ribbons.Add(week + "|" + ThisWeek.Id + "|" + medal);
            int pay = medal == "gold" ? 60 : medal == "silver" ? 35 : 20;
            return pay - (had == null ? 0 : had == "silver" ? 35 : 20);
        }
    }

    /// Neighbors, friendships and the weekly town event, wired into the game.
    public class Social : MonoBehaviour
    {
        Pet pet;
        GameHud hud;
        House house;
        public readonly List<NeighborPet> Neighbors = new List<NeighborPet>();
        public Interactable Stage { get; private set; }
        GameObject decor;
        Renderer posterText;
        bool shown;
        public static readonly Vector3 StagePoint = new Vector3(35f, 0, 4f);

        public static Social Build(Transform parent, Pet pet, GameHud hud, House house, DayCycle day)
        {
            var go = new GameObject("Social");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Social>();
            s.pet = pet; s.hud = hud; s.house = house;
            int seed = 3;
            foreach (var kind in Friends.All) s.Neighbors.Add(NeighborPet.Spawn(go.transform, house, kind, day, pet.transform, seed++));
            s.BuildStage();
            return s;
        }

        static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        // ---------- The event stage ----------

        void BuildStage()
        {
            var root = new GameObject("Town event").transform;
            root.SetParent(transform, false);
            root.position = StagePoint;
            // The poster board is always there.
            var wood = Shapes.Mat(Shapes.Hex("#8A6142"), 0.3f);
            Shapes.RoundedBox(root, StagePoint + new Vector3(-2.6f, 0.7f, -1.4f), new Vector3(0.12f, 1.4f, 0.12f), wood, "Post", false, 0.03f);
            Shapes.RoundedBox(root, StagePoint + new Vector3(-1.4f, 0.7f, -1.4f), new Vector3(0.12f, 1.4f, 0.12f), wood, "Post", false, 0.03f);
            Shapes.RoundedBox(root, StagePoint + new Vector3(-2.0f, 1.25f, -1.42f), new Vector3(1.4f, 0.9f, 0.06f), Shapes.Mat(Shapes.Hex("#FFF8EF"), 0.2f), "Poster", false, 0.03f);
            posterText = Store.Sign(root, "", StagePoint + new Vector3(-2.0f, 1.25f, -1.46f), Shapes.Hex("#2E2440"));
            if (posterText != null) posterText.transform.localScale = Vector3.one * 0.38f;

            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(-1f, 0.8f, 0);
            collider.size = new Vector3(5f, 1.6f, 3.5f);
            Stage = root.gameObject.AddComponent<Interactable>();
            Stage.Title = "Town event";
            Stage.UsePoint = StagePoint + new Vector3(-2f, 0, -2.4f);
            Stage.FacePoint = StagePoint + new Vector3(-2f, 0, -1.4f);
            Stage.Autonomous = false;
            Stage.OnMap = true;
            house.Objects.Add(Stage);
            Refresh(true);
        }

        public void Refresh(bool force)
        {
            bool on = TownEvents.Active;
            if (!force && on == shown) return;
            shown = on;
            var ev = TownEvents.ThisWeek;
            Stage.Actions.Clear();
            if (on) Stage.Add("Join the " + ev.Name, NeedKind.Fun, 0.4f, 1, PetPose.Play, "Let's go!").With(xp: 0);
            else Stage.Add("Read the poster", NeedKind.Fun, 0.02f, 1, PetPose.Stand, "Ooh, what's this?").With(xp: 1);
            if (posterText != null)
                posterText.GetComponent<TextMesh>().text = on ? ev.Name + "\nTODAY!" : ev.Name + "\nFriday";

            if (decor != null) Destroy(decor);
            if (!on) { foreach (var n in Neighbors) n.Gather = null; return; }
            decor = new GameObject("Event decor");
            decor.transform.SetParent(transform, false);
            var t = decor.transform;
            var color = Shapes.Hex(ev.Color);
            // A little stage with a striped canopy and bunting.
            Shapes.RoundedBox(t, StagePoint + new Vector3(0.8f, 0.2f, 1.2f), new Vector3(4.2f, 0.4f, 2.4f), Shapes.Mat(Shapes.Hex("#C9A27A"), 0.25f), "Stage", false, 0.08f);
            for (int i = 0; i < 6; i++)
                Shapes.Box(t, StagePoint + new Vector3(-1.2f + i * 0.8f, 2.55f, 1.2f), new Vector3(0.8f, 0.08f, 2.6f), Shapes.Mat(i % 2 == 0 ? color : Color.white, 0.3f), "Canopy");
            foreach (var x in new[] { -1.2f, 2.8f })
                foreach (var z in new[] { 0.1f, 2.3f })
                    Shapes.Cylinder(t, StagePoint + new Vector3(x, 1.25f, z), new Vector3(0.08f, 1.25f, 0.08f), Shapes.Mat(Color.white, 0.4f), "Pole");
            var flagColors = new[] { color, Shapes.Hex("#FFD45C"), Shapes.Hex("#FF9DB5"), Shapes.Hex("#7FD3F7") };
            for (int i = 0; i < 12; i++)
            {
                float x = -1.2f + i * 0.36f;
                float sag = Mathf.Sin(i / 11f * Mathf.PI) * 0.25f;
                var flag = Shapes.Box(t, StagePoint + new Vector3(x, 2.35f - sag, 0.05f), new Vector3(0.2f, 0.22f, 0.02f), Shapes.Mat(flagColors[i % 4], 0.3f), "Bunting");
                flag.transform.rotation = Quaternion.Euler(0, 0, 45);
            }
            var banner = Store.Sign(t, ev.Name, StagePoint + new Vector3(0.8f, 2.95f, 0.0f), Shapes.Hex("#2E2440"));
            if (banner != null) banner.transform.localScale = Vector3.one * 0.8f;
            // Balloons.
            for (int i = 0; i < 5; i++)
            {
                var at = StagePoint + new Vector3(-1.6f + (i % 2) * 0.2f, 2.2f + i * 0.18f, -0.2f + i * 0.1f);
                Shapes.Ball(t, at, 0.32f, Shapes.Mat(flagColors[i % 4], 0.7f), "Balloon");
            }
            int k = 0;
            foreach (var n in Neighbors) n.Gather = StagePoint + new Vector3(-0.6f + k++ * 0.9f, 0, -1.2f);
        }

        float clock;

        void Update()
        {
            clock -= Time.deltaTime;
            if (clock > 0) return;
            clock = 5;
            Refresh(false);
        }

        // ---------- Actions ----------

        public void Prepare(Interactable item)
        {
            if (item == Stage) Refresh(false);
        }

        public bool Finish(Interactable item, PetAction action, Action<TownEvents.Kind> openEvent)
        {
            if (item == null) return false;
            if (item == Stage)
            {
                var ev = TownEvents.ThisWeek;
                if (action.Label.StartsWith("Join")) openEvent(ev);
                else hud.ShowToast("This week's town event: " + ev.Name + "! " + ev.Pitch + " Starts " + TownEvents.DaysUntil() + ".");
                return true;
            }
            var neighbor = Neighbors.Find(n => n.Spot == item);
            if (neighbor == null) return false;
            var kind = neighbor.Kind;
            var f = Friends.Of(pet.Progress, kind.Id);
            int before = Friends.Level(f.points);
            int gain = 0;
            string said = null;
            neighbor.Freeze(4);
            switch (action.Label)
            {
                case "Say hi":
                    if (f.lastHi != Today) { gain = f.points == 0 ? 5 : 3; f.lastHi = Today; }
                    said = f.points == 0 ? kind.Hello + " I'm " + kind.Name + ". I love " + kind.Likes + "." : neighbor.Line() ?? kind.Hello;
                    pet.First("met-" + kind.Id, "Met " + kind.Name + " the " + kind.Species);
                    break;
                case "Play tag":
                    if (f.lastPlay != Today) { gain = 5; f.lastPlay = Today; }
                    else gain = 1;
                    pet.Practice(Skill.Fitness, 3);
                    neighbor.Body.Bounce();
                    said = "Ha! You got me!";
                    break;
                case "Share a snack":
                {
                    string id = pet.Progress.bag.Find(x => Store.FindAny(x)?.Use == "carry") ?? (pet.Progress.pantry.Count > 0 ? pet.Progress.pantry[0] : null);
                    var snack = id != null ? Store.FindAny(id) : null;
                    if (snack == null)
                    {
                        hud.ShowToast(pet.Name + " has no snacks to share. Pick some up at Sunny Market or Bean & Bloom.");
                        return true;
                    }
                    if (!pet.Progress.bag.Remove(id)) pet.Progress.pantry.Remove(id);
                    gain = kind.Favorite == "snack" ? 10 : 6;
                    said = kind.Favorite == "snack" ? "SNACKS! You're the best!" : "Mmm, thank you!";
                    break;
                }
                case "Give a gift":
                {
                    if (f.lastGift == Today) { hud.ShowToast(kind.Name + " already got a gift today. Try again tomorrow!"); return true; }
                    string id = null;
                    StoreItem gift = null;
                    foreach (var t in pet.Progress.toys)
                    {
                        var it = Store.FindAny(t);
                        if (it == null) continue;
                        if (id == null || Likes(kind, it)) { id = t; gift = it; }
                        if (Likes(kind, it)) break;
                    }
                    if (gift == null)
                    {
                        hud.ShowToast(pet.Name + " needs a toy to give. Tumble Toys has lots! " + kind.Name + " loves " + kind.Likes + ".");
                        return true;
                    }
                    pet.Progress.toys.Remove(id);
                    f.lastGift = Today;
                    bool loved = Likes(kind, gift);
                    gain = loved ? 15 : 8;
                    said = loved ? "A " + gift.Name.ToLowerInvariant() + "?! It's my favorite thing ever!" : "Aww, a " + gift.Name.ToLowerInvariant() + ". Thank you!";
                    break;
                }
                default: return false;
            }
            f.points += gain;
            int after = Friends.Level(f.points);
            if (said != null) hud.ShowToast(kind.Name + ": \"" + said + "\"" + (gain > 0 ? "  +" + gain + " friendship" : ""));
            if (after > before)
            {
                hud.ShowToast(kind.Name + " is now your " + Friends.Levels[after] + "!");
                pet.First("friend-" + kind.Id + "-" + after, "Became " + Friends.Levels[after].ToLowerInvariant() + "s with " + kind.Name);
                pet.AddBricks(10 * after);
            }
            pet.Save();
            return true;
        }

        static bool Likes(Friends.Kind kind, StoreItem item)
        {
            string text = (item.Name + " " + item.Section + " " + item.About).ToLowerInvariant();
            switch (kind.Favorite)
            {
                case "plush": return text.Contains("plush") || text.Contains("bunny") || text.Contains("teddy");
                case "ball": return text.Contains("ball") || text.Contains("frisbee") || text.Contains("game");
                case "book": return text.Contains("book") || text.Contains("puzzle") || text.Contains("star");
                default: return false;
            }
        }

        /// Lines for the profile sheet.
        public string Summary()
        {
            var lines = new List<string>();
            foreach (var kind in Friends.All)
            {
                var f = pet.Progress.friends?.Find(x => x.id == kind.Id);
                int pts = f?.points ?? 0;
                if (pts == 0) continue;
                int next = Friends.NextAt(pts);
                lines.Add(kind.Name + ": " + Friends.Levels[Friends.Level(pts)] + (next > 0 ? "  (" + pts + "/" + next + ")" : "  ♥"));
            }
            return lines.Count == 0 ? "No friends yet. Say hi to a neighbor in the park or town!" : string.Join("\n", lines);
        }
    }
}
