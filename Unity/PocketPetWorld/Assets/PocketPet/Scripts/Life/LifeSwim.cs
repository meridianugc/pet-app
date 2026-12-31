using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The Undertow in the water under the ice: how it fits through a hatch, the bubbles and the drifting snow of the deep, the
    /// day coming down through the hole you came in by, and a torpedo going off. Everything you hear there comes through a helmet.
    public partial class Life
    {
        bool UnderSea => InMine && mine.Id == "ice";
        /// How far down you are, in meters.
        float SeaDeep => UnderSea ? Mathf.Max(0, mine.IceO.y - suitFly.Pos.y) : 0;

        ParticleSystem seaBubbles, seaDust; readonly List<LineRenderer> seaShafts = new List<LineRenderer>(); AudioLowPassFilter seaEars; float seaBreath, seaTrail, seaLeak, seaDustOwed, seaShown; Material bubbleLook;
        class SeaFish { public Transform T; public Vector3 V, Off; public float Beat; }
        readonly List<SeaFish> seaFish = new List<SeaFish>(); Mesh fishShape; Material fishLook; Vector3 fishGo; float fishClock; int fishLeg;

        /// The suit is a barrel with somebody in it: a ball round the chest, and one more ahead when it's lying flat.
        bool SwimRoom(Vector3 p) { var c = p + Vector3.up; if (!mine.IceRoom(c, 0.5f)) return false; return true; }

        void SeaBegin()
        {
            SeaAway(); var ear = Object.FindFirstObjectByType<AudioListener>(); if (ear != null) { seaEars = ear.gameObject.AddComponent<AudioLowPassFilter>(); seaEars.cutoffFrequency = 1100; seaEars.lowpassResonanceQ = 1.1f; }
            seaBubbles = Cloud("Bubbles", Vector3.zero, mine.transform, false, 420); var m = seaBubbles.main; m.loop = false; m.playOnAwake = false; var e = seaBubbles.emission; e.enabled = false; bubbleLook = PuffLook("Blood", BubblePicture(), UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); seaBubbles.GetComponent<ParticleSystemRenderer>().sharedMaterial = bubbleLook; var turn = seaBubbles.rotationOverLifetime; turn.enabled = false;
            var n = seaBubbles.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.7f; var size = seaBubbles.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.7f, 1, 1.35f));
            seaDust = Cloud("Drift", Vector3.zero, mine.transform, false, 340); m = seaDust.main; m.loop = false; m.playOnAwake = false; e = seaDust.emission; e.enabled = false; FadePuff(seaDust, 1, 1, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.2f), (1f, 0.75f), (0f, 1f) }); n = seaDust.noise; n.enabled = true; n.strength = 0.12f; n.frequency = 0.3f;
            // Bars of daylight, down through the hole.
            var top = mine.IceSpot("hole"); for (int i = 0; i < 8; i++)
            {
                var l = new GameObject("Daylight") { layer = 1 }.AddComponent<LineRenderer>(); l.transform.SetParent(mine.transform, false); l.useWorldSpace = true; l.positionCount = 3; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthCurve = AnimationCurve.Linear(0, 0.35f, 1, 1); l.widthMultiplier = 2.2f + i % 3;
                var c = new Gradient(); c.SetKeys(new[] { new GradientColorKey(new Color(0.55f, 0.92f, 1), 0), new GradientColorKey(new Color(0.16f, 0.55f, 0.62f), 1) }, new[] { new GradientAlphaKey(0.17f, 0), new GradientAlphaKey(0.08f, 0.45f), new GradientAlphaKey(0, 1) }); l.colorGradient = c; float a = i * 0.785f; var from = top + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (1 + i % 3 * 0.7f); var to = from + new Vector3(Mathf.Cos(a) * (2 + i % 4), -24 - i % 3 * 4, Mathf.Sin(a) * 3 + 6); l.SetPosition(0, from); l.SetPosition(1, Vector3.Lerp(from, to, 0.45f)); l.SetPosition(2, to); seaShafts.Add(l);
            }
            Fishes(); seaDustOwed = 160; seaBreath = 1.5f; for (int i = 0; i < 160; i++) Drift(Rig.Cam.transform.position, Random.value * 6);
        }

        void SeaAway()
        {
            if (seaEars != null) DestroyImmediate(seaEars);   // gone at once: there can only be one, and the next may come this very frame
            seaEars = null; if (seaBubbles != null) Destroy(seaBubbles.gameObject); seaBubbles = null; if (seaDust != null) Destroy(seaDust.gameObject); seaDust = null; foreach (var l in seaShafts) if (l != null) Destroy(l.gameObject); seaShafts.Clear(); if (bubbleLook != null) { Destroy(bubbleLook.mainTexture); Destroy(bubbleLook); } bubbleLook = null;
            foreach (var f in seaFish) if (f.T != null) Destroy(f.T.gameObject); seaFish.Clear(); if (fishShape != null) Destroy(fishShape); fishShape = null; SeaDogsAway();
        }

        /// Round, dark in the middle, bright at the rim, and a spark of light up on one side.
        static Texture2D BubblePicture()
        {
            const int S = 64; var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Bubble", wrapMode = TextureWrapMode.Clamp }; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v); float rim = Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.09f, 2)), body = r < 0.85f ? 0.10f + 0.16f * r * r : 0, spark = Mathf.Exp(-((u + 0.34f) * (u + 0.34f) + (v - 0.4f) * (v - 0.4f)) / 0.018f), low = Mathf.Exp(-((u - 0.3f) * (u - 0.3f) + (v + 0.45f) * (v + 0.45f)) / 0.05f) * 0.35f; px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(rim * (0.55f + 0.3f * v) + body + spark + low) * Mathf.InverseLerp(1, 0.93f, r)); }
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        void Bubble(Vector3 at, Vector3 v, float size)
        {
            if (seaBubbles == null) return; float up = 0.9f + Mathf.Sqrt(size) * 3.2f, life = Mathf.Clamp((mine.MineRoof(at) - at.y) / up, 0.4f, 9);
            seaBubbles.Emit(new ParticleSystem.EmitParams { position = at, velocity = v * 0.25f + Vector3.up * up, startSize = size, startColor = new Color(0.78f, 0.96f, 1, 0.75f), startLifetime = life }, 1);
        }
        void Bubbles(Vector3 at, int n, float wide, float size) { for (int i = 0; i < n; i++) Bubble(at + Random.insideUnitSphere * wide, Random.insideUnitSphere * 3 * wide, size * Random.Range(0.35f, 1.2f)); }
        void Drift(Vector3 eye, float old) { var p = eye + Vector3.Scale(Random.insideUnitSphere, new Vector3(13, 9, 13)); seaDust.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(0.06f, -0.09f, 0.04f) + Random.insideUnitSphere * 0.05f, startSize = Random.Range(0.012f, 0.045f), startColor = new Color(0.62f, 0.86f, 0.88f, Random.Range(0.25f, 0.7f)), startLifetime = 7 - old }, 1); }

        /// Every frame down there.
        void DeepTick(float dt)
        {
            if (seaBubbles == null) SeaBegin(); mine.PlateTick(dt); var f = suitFly; var way = SuitAhead; var eye = Rig.Cam.transform.position; float glare = suitFell ? Mathf.PerlinNoise(Time.time * 14, 2) : 1; WarLight.You = f.Pos; WarLight.Headlight(suit.HeadAt + way * 0.2f, way, 44, 3.6f * glare);
            seaDustOwed += dt * 40; while (seaDustOwed > 1) { seaDustOwed--; Drift(eye + f.Vel * 0.7f, 0); }
            // Breathing out, and what the screws throw behind you.
            if ((seaBreath -= dt) < 0) { seaBreath = Mathf.Lerp(3.6f, 1.9f, Mathf.Clamp01(f.Speed / 14 + f.Heat)); Bubbles(suit.HeadAt - way * 0.25f + Vector3.up * 0.15f, 11, 0.09f, 0.07f); }
            if ((seaTrail -= dt) < 0 && f.Speed > 3) { bool fast = f.Now == SuitFlight.Way.Cruise; seaTrail = fast ? 0.035f : 0.16f; Bubbles(suit.Middle - f.Vel.normalized * (fast ? 1.1f : 0.6f), fast ? 2 : 1, 0.22f, fast ? 0.055f : 0.045f); }
            // Close to the bed it stirs.
            if (f.Speed > 5 && f.Pos.y - flyGround < 1.6f && Random_(dt * 9)) SeaSilt(new Vector3(f.Pos.x, flyGround + 0.2f, f.Pos.z), 1, 0.7f);
            if ((seaLeak -= dt) < 0) { seaLeak = Random.Range(0.25f, 0.6f); foreach (string s in new[] { "hatch", "bowtorn" }) { var at = mine.IceSpot(s); if ((at - eye).sqrMagnitude < 40 * 40) Bubbles(at, 2, 0.25f, 0.1f); } }
            for (int i = 0; i < seaShafts.Count; i++) { bool on = (seaShafts[i].GetPosition(0) - eye).sqrMagnitude < 60 * 60; if (seaShafts[i].enabled != on) seaShafts[i].enabled = on; if (on) { var p = seaShafts[i].GetPosition(0); float a = i * 0.785f, sway = Mathf.Sin(Time.time * 0.23f + i * 1.7f); seaShafts[i].SetPosition(2, p + new Vector3(Mathf.Cos(a) * (2 + i % 4) + sway * 1.4f, -24 - i % 3 * 4, Mathf.Sin(a) * 3 + 6 + sway)); } }
            FishTick(dt); SeaDogsTick(dt);
            if (Time.time > belowLitAt) { belowLitAt = Time.time + 0.1f; if (belowSkin == null || belowSkinOf != suit) { belowSkinOf = suit; belowSkin = System.Array.FindAll(suit.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer); } LightUp(belowSkin, f.Pos); foreach (var d in seaDogs) if (d.Body != null) LightUp(d.Skin, d.At); foreach (var q in seaFish) if (fishSkin.TryGetValue(q, out var s)) LightUp(s, q.T.position); }
        }

        void SeaSilt(Vector3 at, int n, float size) { SuitPuffs(at, false, 0, 1, 1); for (int i = 0; i < n; i++) suitDust.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * size * 0.5f, velocity = Random.insideUnitSphere * size * 0.9f + Vector3.up * 0.3f, startSize = size * Random.Range(0.9f, 1.8f), startColor = new Color(0.16f, 0.24f, 0.24f, 0.34f), startLifetime = 3.6f }, 1); }

        /// A torpedo goes off: no fire down there, only a white flash, a ball of gas falling up, and mud.
        void SeaBang(Vector3 at, float size)
        {
            float far = (at - Rig.Cam.transform.position).magnitude; WarLight.Flash(at, 13 + size * 9, 6 + size * 4, 0.16f); Bubbles(at, Mathf.RoundToInt(34 + size * 26), 0.5f + size * 0.7f, 0.22f + size * 0.12f); SeaSilt(at, 7, 1.2f + size * 0.7f); Sfx("blast", Mathf.Clamp01(1.25f - far / 160)); Sfx("blast_b", Mathf.Clamp01(1 - far / 130));
            if (far < 40) { flyShake = Mathf.Max(flyShake, Mathf.Lerp(0.6f + size * 0.3f, 0.1f, far / 40)); Haptics.Hit(Mathf.Clamp01(1 - far / 40)); var push = SuitChest - at; if (push.magnitude < 9) suitFly.Vel += push.normalized * Mathf.Lerp(7, 0, push.magnitude / 9); }
        }

        /// The Torch, or a fist, on whatever is welded shut.
        bool SeaStrikes(Vector3 at, float power, bool cut)
        {
            bool was = mine.PlateOpen; if (!mine.HitPlate(at, power, cut)) return false; if (cut && Random_(0.7f)) Bubbles(at, 2, 0.12f, 0.08f); if (!cut) { Sfx("impactPlate_heavy_001", 0.9f); if (Time.time > seaTold) { seaTold = Time.time + 12; Hud.Say("Welded. Hold the fist and burn it.", Hud.Gold, 3); } }
            if (mine.PlateOpen && !was) { PlayClip(CarSound.Any("crash"), 0.7f); Bubbles(mine.PlateAt, 40, 1, 0.16f); SeaSilt(mine.PlateAt, 6, 1.4f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.5f); } return true;
        }
        float seaTold;

        // ---------- Whoever lives there ----------

        readonly Dictionary<SeaFish, Renderer[]> fishSkin = new Dictionary<SeaFish, Renderer[]>();
        /// A shoal of cod round the wreck. They don't mind you until you're among them.
        void Fishes()
        {
            fishSkin.Clear(); fishLook ??= Shapes.Mat(Shapes.Hex("#8C9A86"), 0.45f); var v = new List<Vector3>(); var t = new List<int>(); const int L = 9, R = 8; float[] high = { 0.02f, 0.07f, 0.105f, 0.115f, 0.10f, 0.075f, 0.045f, 0.022f, 0.012f };
            for (int i = 0; i < L; i++) for (int j = 0; j < R; j++) { float a = j * Mathf.PI * 2 / R; v.Add(new Vector3(Mathf.Cos(a) * high[i] * 0.55f, Mathf.Sin(a) * high[i], 0.34f - i * 0.085f)); if (i == 0) continue; int p = (i - 1) * R + j, q = (i - 1) * R + (j + 1) % R, r = i * R + j, s = i * R + (j + 1) % R; t.AddRange(new[] { p, r, q, q, r, s }); }
            void Fin(Vector3 a, Vector3 b, Vector3 c) { int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(a); v.Add(b); v.Add(c); t.AddRange(new[] { o, o + 1, o + 2, o + 3, o + 5, o + 4 }); }
            Fin(new Vector3(0, 0, -0.32f), new Vector3(0, 0.13f, -0.47f), new Vector3(0, -0.13f, -0.47f)); Fin(new Vector3(0, 0.09f, 0.16f), new Vector3(0, 0.18f, 0.06f), new Vector3(0, 0.09f, 0.0f)); Fin(new Vector3(0, 0.08f, -0.03f), new Vector3(0, 0.15f, -0.12f), new Vector3(0, 0.05f, -0.17f)); Fin(new Vector3(0, -0.07f, -0.02f), new Vector3(0, -0.05f, -0.18f), new Vector3(0, -0.14f, -0.12f));
            foreach (int e in new[] { -1, 1 }) Fin(new Vector3(e * 0.05f, -0.03f, 0.15f), new Vector3(e * 0.13f, -0.09f, 0.03f), new Vector3(e * 0.05f, -0.06f, 0.05f));
            fishShape = new Mesh { name = "Cod" }; fishShape.SetVertices(v); fishShape.SetTriangles(t, 0); fishShape.RecalculateNormals(); fishShape.RecalculateBounds(); fishGo = mine.IceSpot("hatch") + new Vector3(8, 6, 0);
            for (int i = 0; i < 26; i++) { var g = new GameObject("Cod"); g.transform.SetParent(mine.transform, false); g.AddComponent<MeshFilter>().sharedMesh = fishShape; g.AddComponent<MeshRenderer>().sharedMaterial = fishLook; var f = new SeaFish { T = g.transform, Off = Vector3.Scale(Random.insideUnitSphere, new Vector3(3.4f, 1.7f, 4.2f)), Beat = Random.value * 6, V = Vector3.forward }; g.transform.localScale = Vector3.one * Random.Range(0.8f, 1.5f); g.transform.position = fishGo + f.Off; seaFish.Add(f); fishSkin[f] = new Renderer[] { g.GetComponent<MeshRenderer>() }; }
        }
        void FishTick(float dt)
        {
            var me = SuitChest; if ((fishClock -= dt) < 0) { fishClock = 9; fishLeg++; var h = mine.IceSpot("hatch"); fishGo = h + Quaternion.Euler(0, fishLeg * 72, 0) * new Vector3(13, 0, 0) + Vector3.up * (4 + 3 * Mathf.Sin(fishLeg * 2.1f)); }
            foreach (var f in seaFish)
            {
                var p = f.T.position; var from = p - me; var want = Vector3.ClampMagnitude((fishGo + f.Off - p) * 0.5f, 1.5f); float near = from.magnitude; if (near < 4) want = from / Mathf.Max(near, 0.1f) * Mathf.Lerp(7, 2, near / 4); if (mine.Ice(p + f.V.normalized * 0.9f)) want += Vector3.up * 3;
                f.V = Vector3.MoveTowards(f.V, want, dt * (near < 4 ? 16 : 1.4f)); p += f.V * dt; if (mine.Ice(p)) p += Vector3.up * dt * 3; f.Beat += dt * (5 + f.V.magnitude * 4); if (f.V.sqrMagnitude > 0.01f) f.T.rotation = Quaternion.Slerp(f.T.rotation, Quaternion.LookRotation(f.V) * Quaternion.Euler(0, Mathf.Sin(f.Beat) * 13, 0), 1 - Mathf.Exp(-dt * 6)); f.T.position = p;
            }
        }
    }
}
