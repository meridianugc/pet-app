using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One wrapped present a day, somewhere in the house. Tap it to open it.
    public class GiftBox : MonoBehaviour
    {
        float t;

        public static GiftBox Spawn(House house, Pet pet)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (pet.Progress.lastGift == today) return null;
            // Find a free tile in the living room or playroom.
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < 12; x++)
                for (int z = 0; z < 9; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (house.RoomOf(c) != 0 && house.Grid.Walkable(c) && (house.RoomName(HouseGrid.ToWorld(c)) == "Living room" || house.RoomName(HouseGrid.ToWorld(c)) == "Playroom"))
                        candidates.Add(c);
                }
            if (candidates.Count == 0) return null;
            var cell = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            var go = new GameObject("Daily surprise");
            go.transform.position = HouseGrid.ToWorld(cell);
            string[] wraps = { "#FF7FA6", "#7FA8FF", "#9BD67A", "#B98CFF", "#FFC93C" };
            var wrap = Shapes.Mat(Shapes.Hex(wraps[DateTime.Now.DayOfYear % wraps.Length]), 0.5f);
            var ribbon = Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.6f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.2f, 0), new Vector3(0.42f, 0.4f, 0.42f), wrap, "Box", false, 0.04f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.43f, 0), new Vector3(0.48f, 0.08f, 0.48f), wrap, "Lid", false, 0.03f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.24f, 0), new Vector3(0.08f, 0.5f, 0.44f), ribbon, "Ribbon", false, 0.01f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.24f, 0), new Vector3(0.44f, 0.5f, 0.08f), ribbon, "Ribbon", false, 0.01f);
            var l = Shapes.Ball(go.transform, new Vector3(-0.08f, 0.52f, 0), 0.14f, ribbon, "Bow"); l.transform.localScale = new Vector3(0.14f, 0.1f, 0.08f);
            var r = Shapes.Ball(go.transform, new Vector3(0.08f, 0.52f, 0), 0.14f, ribbon, "Bow"); r.transform.localScale = new Vector3(0.14f, 0.1f, 0.08f);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.3f, 0);
            col.size = new Vector3(0.7f, 0.8f, 0.7f);
            foreach (var rend in go.GetComponentsInChildren<Renderer>()) rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go.AddComponent<GiftBox>();
        }

        void Update()
        {
            t += Time.deltaTime;
            float wiggle = Mathf.Sin(t * 3) > 0.92f ? Mathf.Sin(t * 40) * 6 : 0;
            transform.rotation = Quaternion.Euler(0, t * 20, wiggle);
        }

        /// Opens the present and returns what was inside, in words.
        public string Open(Pet pet)
        {
            pet.Progress.lastGift = DateTime.Now.ToString("yyyy-MM-dd");
            string result;
            var lockedSurprise = Wardrobe.All.FindAll(o => o.Surprise && !Wardrobe.Unlocked(o, pet.Progress));
            float roll = UnityEngine.Random.value;
            if (lockedSurprise.Count > 0 && roll < 0.35f)
            {
                var o = lockedSurprise[UnityEngine.Random.Range(0, lockedSurprise.Count)];
                pet.Progress.outfits.Add(o.Id);
                result = "A new outfit: " + o.Name + "! Find it in " + pet.Name + "'s outfits.";
            }
            else if (roll < 0.75f)
            {
                int bricks = UnityEngine.Random.Range(4, 11) * 5;
                pet.AddBricks(bricks);
                result = bricks + " bricks for building!";
            }
            else
            {
                pet.Grow(15);
                pet.Needs.Add(NeedKind.Fun, 0.3f);
                result = "A toy! " + pet.Name + " got 15 XP from playing with it.";
            }
            pet.First("gift", "First daily surprise");
            pet.Save();
            Destroy(gameObject);
            return result;
        }
    }

    /// The secret notes, written ahead of time and delivered by the pet on their day.
    public static class Notes
    {
        public class Note { public string Id, Date, Text; }

        public static List<Note> All()
        {
            var list = new List<Note>();
            var asset = Resources.Load<TextAsset>("Notes/notes");
            if (asset == null) return list;
            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int bar = line.IndexOf('|');
                if (bar < 0) continue;
                var date = line.Substring(0, bar).Trim();
                var text = line.Substring(bar + 1).Trim().Replace("\\n", "\n");
                list.Add(new Note { Id = date + "#" + list.Count, Date = date, Text = text });
            }
            return list;
        }

        /// The first note that is due and not read yet, if any.
        public static Note NextUnread(Progress p)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            foreach (var n in All())
                if (string.CompareOrdinal(n.Date, today) <= 0 && !p.notesRead.Contains(n.Id)) return n;
            return null;
        }
    }
}
