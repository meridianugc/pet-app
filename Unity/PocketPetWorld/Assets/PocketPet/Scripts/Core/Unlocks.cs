using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Town places and house rooms open up as Mochi levels up, so there's always
    /// something new just ahead. Locked places show a sign and can't be entered yet.
    public class Unlocks : MonoBehaviour
    {
        public static Unlocks Instance;
        public static bool Bypass;   // screenshot runs walk everywhere

        public static readonly Dictionary<string, int> PlaceLevels = new Dictionary<string, int>
        {
            { "Cafe", 1 }, { "Pond", 1 }, { "Park bench", 1 },
            { "Slide", 2 }, { "Toy shop", 2 },
            { "Market", 3 }, { "Town event", 3 },
            { "Hiking trail", 4 }, { "Office", 4 },
            { "Lab", 6 }, { "Music hall", 7 },
            { "Little Paws", 10 },
        };

        public static readonly Dictionary<string, int> RoomLevels = new Dictionary<string, int>
        {
            { "study", 4 }, { "nursery", 8 },
        };

        Pet pet;
        GameHud hud;
        readonly Dictionary<string, Renderer> signs = new Dictionary<string, Renderer>();
        float bumped;

        public static int LevelFor(string place) => PlaceLevels.TryGetValue(place, out var l) ? l : 0;
        public static bool Open(string place, Progress p) => Bypass || p.level >= LevelFor(place);
        public static int RoomLevel(string id) => RoomLevels.TryGetValue(id, out var l) ? l : 0;

        /// What opens next, for the "next unlock" line.
        public static string Next(Progress p)
        {
            int best = int.MaxValue; var names = new List<string>();
            void Consider(int level, string name)
            {
                if (level <= p.level || level > best) return;
                if (level < best) { best = level; names.Clear(); }
                names.Add(name);
            }
            foreach (var kv in PlaceLevels) Consider(kv.Value, kv.Key);
            foreach (var kv in RoomLevels) Consider(kv.Value, "the " + kv.Key);
            foreach (var o in Wardrobe.All) if (o.Level > 0) Consider(o.Level, o.Name.ToLowerInvariant());
            int items = BuildItems.All.FindAll(i => i.MinLevel == best).Count;
            if (best == int.MaxValue) return null;
            if (items > 0) names.Add(items + " new build items");
            return "Level " + best + ": " + string.Join(", ", names);
        }

        /// Everything that opens exactly at this level.
        public static List<string> At(int level)
        {
            var list = new List<string>();
            foreach (var kv in PlaceLevels) if (kv.Value == level && level > 1) list.Add(kv.Key);
            foreach (var kv in RoomLevels) if (kv.Value == level) list.Add("the " + kv.Key + " (build it in Rooms)");
            return list;
        }

        public static Unlocks Build(Transform parent, Pet pet, GameHud hud, Outdoors world)
        {
            var go = new GameObject("Unlocks");
            go.transform.SetParent(parent, false);
            var u = go.AddComponent<Unlocks>();
            Instance = u;
            u.pet = pet; u.hud = hud;
            foreach (var place in world.Places)
            {
                int level = LevelFor(place.Name);
                if (level <= 1 || u.signs.ContainsKey(place.Name)) continue;
                var store = Store.All.Find(s => s.Title == place.Name);
                var at = store != null ? store.Entrance + Vector3.up * 2.3f : place.Point + Vector3.up * 2.0f;
                var sign = Store.Sign(go.transform, "Opens at\nlevel " + level, at, Shapes.Hex("#4A4658"));
                if (sign != null) u.signs[place.Name] = sign;
            }
            u.Refresh();
            pet.LeveledUp += (level, _) =>
            {
                u.Refresh();
                var opened = At(level);
                if (opened.Count > 0)
                {
                    hud.ShowToast("Now open: " + string.Join(", ", opened) + "!");
                    Juice.Burst(pet.transform.position + Vector3.up, Shapes.Hex("#7FD6FF"), 30);
                }
            };
            return u;
        }

        void Refresh()
        {
            foreach (var kv in signs) if (kv.Value != null) kv.Value.gameObject.SetActive(!Open(kv.Key, pet.Progress));
        }

        void Update()
        {
            // Signs face the camera.
            var cam = Camera.main;
            if (cam != null)
                foreach (var kv in signs)
                    if (kv.Value != null && kv.Value.gameObject.activeSelf)
                        kv.Value.transform.rotation = Quaternion.LookRotation(kv.Value.transform.position - cam.transform.position);

            // A locked shop's door won't open yet.
            var store = Store.At(pet.transform.position);
            if (store == null || Open(store.Title, pet.Progress)) return;
            pet.transform.position = store.Entrance;
            pet.WalkTo(store.Entrance);
            if (Time.time - bumped > 3f)
            {
                bumped = Time.time;
                hud.ShowToast("The " + store.Title.ToLowerInvariant() + " opens at level " + LevelFor(store.Title) + ".");
            }
        }
    }
}
