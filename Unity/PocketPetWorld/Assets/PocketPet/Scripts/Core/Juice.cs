using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Little bits of delight: sparkle bursts, hearts, soft sounds, and Mochi
    /// reacting to what's going on around it (looking at taps, hopping when it
    /// earns bricks, greeting neighbors who walk by, cheering at big moments).
    public class Juice : MonoBehaviour
    {
        static Juice instance;
        AudioSource source;
        ParticleSystem sparkles;
        readonly Dictionary<string, List<AudioClip>> sounds = new Dictionary<string, List<AudioClip>>();
        Pet pet;
        GameHud hud;
        Social social;
        int lastBricks;
        readonly Dictionary<string, float> greeted = new Dictionary<string, float>();
        float lookTimer;
        Vector3 lookAt;

        static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            { "tap", new[] { "impactGeneric_light_000", "impactGeneric_light_002" } },
            { "pop", new[] { "impactSoft_medium_000", "impactSoft_medium_001" } },
            { "coin", new[] { "impactGlass_light_001", "impactTin_medium_001" } },
            { "wish", new[] { "impactBell_heavy_000" } },
            { "fanfare", new[] { "impactBell_heavy_000", "impactGlass_light_001" } },
            { "build", new[] { "impactWood_light_000", "impactPlate_light_000" } },
        };

        public static Juice Build(Transform parent, Pet pet, GameHud hud, Social social)
        {
            var go = new GameObject("Juice");
            go.transform.SetParent(parent, false);
            var j = go.AddComponent<Juice>();
            instance = j;
            j.pet = pet; j.hud = hud; j.social = social;
            j.source = go.AddComponent<AudioSource>();
            j.source.playOnAwake = false;
            j.source.volume = 0.6f;
            var clips = new Dictionary<string, AudioClip>();
            foreach (var c in Resources.LoadAll<AudioClip>("PocketPet/Audio")) clips[c.name] = c;
            foreach (var kv in Names)
            {
                var list = new List<AudioClip>();
                foreach (var n in kv.Value) if (clips.TryGetValue(n, out var clip)) list.Add(clip);
                j.sounds[kv.Key] = list;
            }
            j.sparkles = j.MakeSparkles();
            j.lastBricks = pet.Progress.bricks;
            pet.BricksChanged += j.OnBricks;
            pet.LeveledUp += (level, stage) =>
            {
                Burst(pet.transform.position + Vector3.up * 0.8f, Shapes.Hex("#FFD45C"), stage ? 70 : 40);
                Play("fanfare");
                pet.Body.Bounce();
            };
            pet.FirstReached += _ => { Burst(pet.transform.position + Vector3.up * 0.9f, Shapes.Hex("#FF9DB5"), 24); Play("wish"); };
            return j;
        }

        ParticleSystem MakeSparkles()
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = Resources.Load<Material>("PocketPet/Particle");
            if (material != null) renderer.sharedMaterial = material;
            return ps;
        }

        /// A burst of sparkles at a spot.
        public static void Burst(Vector3 at, Color color, int count = 18)
        {
            if (instance == null || instance.sparkles == null) return;
            var p = new ParticleSystem.EmitParams { position = at, startColor = color, applyShapeToPosition = true };
            instance.sparkles.Emit(p, count);
        }

        public static void Play(string name, float volume = 1f)
        {
            if (instance == null || !instance.sounds.TryGetValue(name, out var list) || list.Count == 0) return;
            instance.source.pitch = Random.Range(0.95f, 1.08f);
            instance.source.PlayOneShot(list[Random.Range(0, list.Count)], volume);
        }

        /// Mochi turns to look at something you tapped.
        public static void LookAt(Vector3 point)
        {
            if (instance == null) return;
            instance.lookAt = point;
            instance.lookTimer = 1.2f;
            Play("tap", 0.5f);
        }

        void OnBricks()
        {
            int now = pet.Progress.bricks;
            if (now > lastBricks)
            {
                Burst(pet.transform.position + Vector3.up * 0.7f, Shapes.Hex("#FF8A5B"), Mathf.Clamp((now - lastBricks) / 3, 6, 30));
                Play("coin", 0.7f);
            }
            else if (now < lastBricks) Play("pop", 0.6f);
            lastBricks = now;
        }

        void Update()
        {
            if (lookTimer > 0)
            {
                lookTimer -= Time.deltaTime;
                var to = lookAt - pet.transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.05f && pet.Doing == "Looking around")
                    pet.transform.rotation = Quaternion.Slerp(pet.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6);
            }
            // Say hi to neighbors who come close.
            if (social == null) return;
            foreach (var n in social.Neighbors)
            {
                if (n == null || !n.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(n.transform.position, pet.transform.position);
                if (d > 3f) continue;
                if (greeted.TryGetValue(n.Kind.Id, out var t) && Time.time - t < 120f) continue;
                greeted[n.Kind.Id] = Time.time;
                var f = pet.Progress.friends?.Find(x => x.id == n.Kind.Id);
                hud.Say(Voice.Speak(pet.Stage, f != null && f.points > 0 ? "Hi " + n.Kind.Name + "!" : "Who's that?"));
                pet.Body.Bounce();
                n.Body.Bounce();
                Burst(n.transform.position + Vector3.up * 0.9f, Shapes.Hex("#FF9DB5"), 10);
            }
        }
    }
}
