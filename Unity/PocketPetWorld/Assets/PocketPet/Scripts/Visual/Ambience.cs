using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a place sounds like: surf at the beach, cars and voices downtown, birds in the morning, crickets at
    /// night, rain over all of it. All real recordings (Resources/PocketPet/Places), faded into each other as you move.
    public class Ambience : MonoBehaviour
    {
        class Layer { public AudioSource A; public AudioLowPassFilter Wall; public float Want, Now; public bool Asked; }
        readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        AudioSource sky; AudioLowPassFilter skyWall;
        float muffle;

        public static Ambience Build(Transform parent)
        {
            var go = new GameObject("Ambience"); go.transform.SetParent(parent, false);
            var it = go.AddComponent<Ambience>();
            foreach (var n in new[] { "rain", "waves", "harbor", "street", "birds", "meadow", "pines", "suburb", "crickets" }) it.layers[n] = new Layer();
            return it;
        }

        AudioSource Source(string name, out AudioLowPassFilter wall)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 200;
            wall = g.AddComponent<AudioLowPassFilter>(); wall.cutoffFrequency = 22000; wall.enabled = false;
            return a;
        }

        public void Set(string name, float volume) { if (layers.TryGetValue(name, out var l)) l.Want = Mathf.Clamp01(volume); }
        public void Quiet() { foreach (var l in layers.Values) l.Want = 0; }

        /// inside 0 to 1: how much of a wall is between you and the outdoors. duck: engines and music drown it out.
        public void Tick(float inside, float duck, float dt)
        {
            muffle = Mathf.MoveTowards(muffle, inside, dt * 2.5f);
            foreach (var kv in layers)
            {
                var l = kv.Value;
                l.Now = Mathf.MoveTowards(l.Now, l.Want, dt * 0.45f);
                if (l.Now <= 0.001f) { if (l.A != null && l.A.isPlaying) l.A.Pause(); continue; }
                if (l.A == null)
                {
                    if (l.Asked) continue; l.Asked = true;
                    var clip = Resources.Load<AudioClip>("PocketPet/Places/" + kv.Key); if (clip == null) continue;
                    l.A = Source(kv.Key, out l.Wall); l.A.clip = clip; l.A.loop = true; l.A.time = Random.value * clip.length * 0.9f; l.A.Play();
                }
                else if (!l.A.isPlaying) { l.A.UnPause(); if (!l.A.isPlaying) l.A.Play(); }
                l.A.volume = l.Now * duck * Mathf.Lerp(1, 0.38f, muffle);
                bool wall = muffle > 0.02f; if (l.Wall.enabled != wall) l.Wall.enabled = wall;
                if (wall) l.Wall.cutoffFrequency = Mathf.Lerp(9000, 750, muffle);
            }
        }

        public void Thunder(float far)
        {
            var clip = Resources.Load<AudioClip>("PocketPet/Places/" + (far < 0.45f ? "thunder_near" : "thunder_far")); if (clip == null) return;
            if (sky == null) sky = Source("thunder", out skyWall);
            skyWall.enabled = muffle > 0.02f; skyWall.cutoffFrequency = Mathf.Lerp(9000, 600, muffle);
            sky.volume = 1; sky.pitch = Random.Range(0.92f, 1.05f);
            sky.PlayOneShot(clip, Mathf.Lerp(0.8f, 0.4f, far) * Mathf.Lerp(1, 0.55f, muffle));
        }
    }
}
