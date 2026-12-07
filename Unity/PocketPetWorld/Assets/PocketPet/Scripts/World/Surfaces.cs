using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the ground is like under the pet's feet, and how it changes: snow that
    /// piles up little by little when it snows (or in Snowy Peaks) and melts away
    /// after, footstep sounds for each surface, and paw prints in snow and sand.
    public class Surfaces : MonoBehaviour
    {
        public enum Ground { Grass, Wood, Tile, Carpet, Stone, Snow, Sand }

        /// 0 = bare ground, 1 = a full blanket of snow.
        public static float SnowDepth { get; private set; }
        static Color baseGround = Shapes.Hex("#8CCB6A"), baseGrass = Shapes.Hex("#8CCB6A"), baseLeaf = Shapes.Hex("#5FAE5A"), baseLeafTint = Color.white;
        static bool dirty = true;
        static readonly Color SnowWhite = Shapes.Hex("#F4F8FA");

        Pet pet;
        House house;
        Outdoors world;
        AudioSource source;
        readonly Dictionary<Ground, List<AudioClip>> steps = new Dictionary<Ground, List<AudioClip>>();
        Vector3 last;
        float stepClock, applyClock;
        bool leftFoot;
        readonly Queue<(GameObject go, float born)> prints = new Queue<(GameObject, float)>();
        Material printMat;

        public static void SetBase(Color ground, Color grass, Color leaf, Color leafTint)
        {
            baseGround = ground; baseGrass = grass; baseLeaf = leaf; baseLeafTint = leafTint;
            dirty = true;
        }

        public static Surfaces Build(Transform parent, Pet pet, House house, Outdoors world)
        {
            var go = new GameObject("Surfaces");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Surfaces>();
            s.pet = pet; s.house = house; s.world = world;
            s.source = pet.gameObject.AddComponent<AudioSource>();
            s.source.playOnAwake = false;
            s.source.spatialBlend = 0;
            s.source.volume = 0.55f;
            foreach (var clip in Resources.LoadAll<AudioClip>("PocketPet/Audio"))
            {
                string n = clip.name;
                Ground? g = n.Contains("footstep_grass") ? Ground.Grass : n.Contains("footstep_wood") ? Ground.Wood :
                            n.Contains("footstep_carpet") ? Ground.Carpet : n.Contains("footstep_concrete") ? Ground.Stone :
                            n.Contains("footstep_snow") ? Ground.Snow : (Ground?)null;
                if (g == null) continue;
                if (!s.steps.ContainsKey(g.Value)) s.steps[g.Value] = new List<AudioClip>();
                s.steps[g.Value].Add(clip);
            }
            SnowDepth = Wanted ? 1 : 0;   // a snowy world starts snowy; a change happens slowly
            s.last = pet.transform.position;
            s.printMat = Shapes.Mat(new Color(0.55f, 0.6f, 0.68f), 0.1f);
            return s;
        }

        static bool Wanted => Themes.Current.Id == "snowy" || DayCycle.Weather == Weather.Snow;

        void Update()
        {
            // Snow piles up over about a minute and a half, and melts over about three.
            float target = Wanted ? 1 : 0;
            float before = SnowDepth;
            SnowDepth = Mathf.MoveTowards(SnowDepth, target, Time.deltaTime / (target > SnowDepth ? 90f : 180f));
            applyClock -= Time.deltaTime;
            if (dirty || (applyClock <= 0 && !Mathf.Approximately(before, SnowDepth)))
            {
                applyClock = 0.25f;
                dirty = false;
                Apply();
            }

            // Footsteps.
            var pos = pet.transform.position;
            var moved = pos - last; moved.y = 0;
            last = pos;
            float speed = moved.magnitude / Mathf.Max(Time.deltaTime, 0.001f);
            if (speed < 0.3f || speed > 12f) { stepClock = 0.1f; return; }
            stepClock -= Time.deltaTime;
            if (stepClock > 0) return;
            stepClock = Mathf.Clamp(0.55f / speed, 0.18f, 0.42f);
            var ground = Under(pos);
            Step(ground, pos);
        }

        void Apply()
        {
            float d = SnowDepth;
            Shapes.SetColor(Palette.Grass, Color.Lerp(baseGround, SnowWhite, d));
            GrassField.SetColor(Color.Lerp(baseGrass, Shapes.Hex("#E4EEF0"), d * 0.9f));
            Shapes.SetColor(Palette.Leaf, Color.Lerp(baseLeaf, Shapes.Hex("#DDE8E4"), d * 0.6f));
            var tint = Color.Lerp(baseLeafTint, Shapes.Hex("#E8F0F0"), d * 0.65f);
            foreach (var m in Outdoors.LeafMats)
                if (m != null) { m.SetColor("_BaseColor", tint); if (m.HasProperty("_Color")) m.color = tint; }
        }

        /// The surface at a spot: floors inside, store floors, the street, the trail, sand, snow or grass.
        public Ground Under(Vector3 p)
        {
            var c = HouseGrid.ToCell(p);
            if (house.RoomOf(c) != 0)
            {
                string room = house.RoomName(p) ?? "";
                if (room.Contains("Bedroom") || room.Contains("Nursery")) return Ground.Carpet;
                if (room.Contains("Kitchen") || room.Contains("Bath")) return Ground.Tile;
                return Ground.Wood;
            }
            if (Store.At(p) != null) return Ground.Tile;
            if (c.y >= -11 && c.y <= -5) return SnowDepth > 0.5f ? Ground.Snow : Ground.Stone;
            if (SnowDepth > 0.35f) return Ground.Snow;
            if (Themes.Current.Id == "beach") return Ground.Sand;
            if (world != null && world.NoGrass.Contains(c)) return Ground.Stone;
            return Ground.Grass;
        }

        void Step(Ground ground, Vector3 pos)
        {
            List<AudioClip> clips;
            float pitch = Random.Range(0.92f, 1.08f), volume = 0.5f;
            switch (ground)
            {
                case Ground.Sand: steps.TryGetValue(Ground.Snow, out clips); pitch *= 0.72f; volume = 0.35f; break;   // a soft, low crunch
                case Ground.Tile: steps.TryGetValue(Ground.Stone, out clips); pitch *= 1.15f; volume = 0.4f; break;
                default: steps.TryGetValue(ground, out clips); break;
            }
            if (clips != null && clips.Count > 0)
            {
                source.pitch = pitch;
                source.PlayOneShot(clips[Random.Range(0, clips.Count)], volume * (pet.Stage == LifeStage.Baby ? 0.7f : 1f));
            }
            leftFoot = !leftFoot;
            if (ground == Ground.Snow || ground == Ground.Sand) Print(pos, ground);
        }

        /// A little paw print that fades after a while.
        void Print(Vector3 pos, Ground ground)
        {
            var side = pet.transform.right * (leftFoot ? -0.09f : 0.09f) * (pet.Body.Height / 0.75f);
            var mat = ground == Ground.Sand ? Shapes.Mat(Shapes.Hex("#C9B27E"), 0.05f) : printMat;
            var go = Shapes.Ball(transform, pos + side + Vector3.up * 0.005f, 1f, mat, "Paw print");
            float s = 0.11f * (pet.Body.Height / 0.75f);
            go.transform.localScale = new Vector3(s, 0.004f, s * 1.3f);
            go.transform.rotation = Quaternion.Euler(0, pet.transform.eulerAngles.y, 0);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            prints.Enqueue((go, Time.time));
            while (prints.Count > 60 || (prints.Count > 0 && Time.time - prints.Peek().born > 25f))
            {
                var old = prints.Dequeue();
                if (old.go != null) Destroy(old.go);
            }
        }
    }
}
