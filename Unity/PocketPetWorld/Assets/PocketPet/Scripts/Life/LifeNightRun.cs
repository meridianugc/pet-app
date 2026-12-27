using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the black jet is for: three loads hanging under lit balloons, one over the sea, one over the mountains and one over
    /// the desert. Fly close and her hook takes it. Stay under 1,000 feet between them or the coast guard's radar sees you.
    /// Whatever you land with goes straight down under the grass: no customs.
    public partial class Life
    {
        const int NightBags = 800, CratePay = 9000; const float NightRadar = 305;
        /// The night belongs to the day it started on.
        int NightOf => Save.minute < 12 * 60 ? Save.day - 1 : Save.day;
        static int NightCost(int g) => Mathf.RoundToInt(Goods[g].buy * 0.22f) * NightBags * 3;

        class Balloon { public Transform Root, Bag, Load; public LineRenderer Line; public Light Lamp; public Stop At; public float Taken = -1, Sway; }
        readonly List<Balloon> balloons = new List<Balloon>(); int nightGood = -1; float nightTold;

        void NightBegins(int cargo, int good)
        {
            nightGood = cargo == 1 ? good : -1; if (nightGood >= 0) { int cost = NightCost(nightGood); if (Save.money + Save.dirty < cost) return; PayMixed(cost); }
            Save.nightRunDay = NightOf; Save.nightRuns++; flyRadar = 0; nightTold = 0; ClearBalloons();
            // A different trio every night: water, rock, sand.
            var sea = new[] { V3(620, 0, -1260), V3(1180, 0, -1180), V3(-160, 0, -1230) }; var hill = new[] { "Pinecrest Pass summit", "Pinecrest", "Cliffside" }; var sand = new[] { "Red Mesa", "Redline Dragway", "Maple City" }; int n = Save.nightRuns;
            var job = new FlyJob { Kind = 5, Land = Strips()[Strips().Count - 1] };
            void Hang(string name, string icon, Vector3 at, float up) { float g = Mathf.Max(0, FlyFloor(new Vector3(at.x, 900, at.z))); at.y = g + up; job.Stops.Add(new Stop { Name = name, Icon = icon, At = at, Near = 40, Low = -32, High = 30 }); }
            Hang("Over the water", "anchor", sea[n % 3], 105); Hang("In the mountains", "snow-capped-mountain", SightAt(hill[n % 3]) ?? V3(-1300, 0, 700), 150); Hang("Out past the last lights", "sunset", SightAt(sand[n / 3 % 3]) ?? V3(1700, 0, 300), 125);
            flyJob = job; for (int i = 0; i < 3; i++) balloons.Add(MakeBalloon(job.Stops[i], nightGood < 0)); JobHud(true); StartCoroutine(After(6.5f, () => { if (flyJob == job) Hud.Say("Three loads, hung out on balloons. Stay under 1,000 feet between them.", Hud.Gold, 5); }));
        }

        Balloon MakeBalloon(Stop s, bool crate)
        {
            var b = new Balloon { At = s, Sway = s.At.x }; var t = new GameObject("Night balloon").transform; t.SetParent(transform, false); t.position = s.At; b.Root = t;
            var k = new Kit(); var skin = Shapes.Mat(Shapes.Hex("#E9ECEE"), 0.5f); var band = Shapes.Glow(new Color(0.5f, 2.2f, 1.7f)); const float R = 3.4f; k.Dome(skin, Vector3.zero, R, R * 1.05f, 26, 9);
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 18, c = (i + 1) * Mathf.PI / 18; for (int j = 0; j < 26; j++) { float u = j * Mathf.PI / 13, w = (j + 1) * Mathf.PI / 13; Vector3 Q(float v, float h) { float r = Mathf.Cos(h) * R; return new Vector3(Mathf.Cos(v) * r, -Mathf.Sin(h) * R * 1.35f, Mathf.Sin(v) * r); } k.Quad(skin, Q(u, c), Q(u, a), Q(w, a), Q(w, c), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            k.Ring(band, new Vector3(0, -0.2f, 0), R + 0.03f, 0.4f, 26); b.Bag = k.Build(t, "Balloon", false).transform; b.Bag.localPosition = new Vector3(0, 9, 0);
            b.Load = crate ? NightCrate(t) : MakeLoad(t); b.Load.localPosition = new Vector3(0, -0.4f, 0); b.Line = Rope(t, new Vector3(0, 4.5f, 0), new Vector3(0, 0.6f, 0));
            b.Lamp = new GameObject("Balloon light").AddComponent<Light>(); b.Lamp.transform.SetParent(t, false); b.Lamp.transform.localPosition = new Vector3(0, 4, 0); b.Lamp.type = LightType.Point; b.Lamp.range = 26; b.Lamp.intensity = 14; b.Lamp.color = Shapes.Hex("#8FF5D6"); b.Lamp.shadows = LightShadows.None; return b;
        }

        /// A black case with bronze corners and nine little marks on the lid.
        Transform NightCrate(Transform on)
        {
            var k = new Kit(); var black = Shapes.Mat(Shapes.Hex("#17191D"), 0.5f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); k.Box(black, new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.9f, 0.9f), 0, 0.5f, true, true);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) foreach (float y in new[] { 0.08f, 0.82f }) k.Box(bronze, new Vector3(x * 0.6f, y, z * 0.4f), new Vector3(0.16f, 0.2f, 0.16f), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(bronze, new Vector3(-0.4f + i * 0.1f, 0.905f, 0), new Vector3(0.04f, 0.02f, 0.3f), 0, 0.5f); return k.Build(on, "Crate", false).transform;
        }

        void NightTick(float dt, FlyJob j)
        {
            var f = flyer; float beat = 0.6f + 0.4f * Mathf.Sin(Time.time * 3);
            foreach (var b in balloons)
            {
                if (b.Root == null) continue;
                if (b.Taken < 0) { b.Root.position = b.At.At + new Vector3(Mathf.Sin(Time.time * 0.3f + b.Sway) * 1.5f, Mathf.Sin(Time.time * 0.5f + b.Sway) * 0.8f, 0); b.Lamp.intensity = 14 * beat; continue; }
                // The hook has it: the balloon shoots up, the load swings in under the belly and the doors shut on it.
                b.Taken += dt; float k = Mathf.SmoothStep(0, 1, b.Taken / 3.2f); if (b.Bag != null) { b.Bag.position += Vector3.up * (6 + b.Taken * 20) * dt; b.Bag.localScale = Vector3.one * Mathf.Max(0.05f, 1 - b.Taken * 0.22f); }
                if (b.Load != null)
                {
                    var hang = new Vector3(Mathf.Sin(Time.time * 2.4f) * 1.2f * (1 - k), Mathf.Lerp(-7, 1.1f, k), Mathf.Lerp(-11, -1, k)); b.Load.position = Vector3.Lerp(b.Load.position, fieldPlane.TransformPoint(hang), 1 - Mathf.Exp(-dt * 16)); b.Load.rotation = Quaternion.Slerp(b.Load.rotation, fieldPlane.rotation, dt * 4);
                    b.Line.SetPosition(0, fieldPlane.TransformPoint(new Vector3(0, 1.1f, -1))); b.Line.SetPosition(1, b.Load.position + Vector3.up * 0.6f); if (k >= 1) { Destroy(b.Load.gameObject); Destroy(b.Line.gameObject); b.Load = null; PlayClip(CarSound.Any("thud"), 0.35f); }
                }
                if (b.Taken > 4.4f) { Destroy(b.Root.gameObject); b.Root = null; }
            }
            // Radar. High is quick, low is safe, and lights on doesn't help anybody.
            float high = f.Pos.y - Mathf.Max(0, flyGround); bool seen = !f.OnGround && high > NightRadar; flyRadar = Mathf.Clamp01(flyRadar + (seen ? dt * Mathf.Lerp(0.05f, 0.22f, Mathf.InverseLerp(NightRadar, NightRadar + 250, high)) : -dt * 0.06f));
            if (seen && Time.time > nightTold) { nightTold = Time.time + 9; Hud.Say("Too high. Under 1,000 feet, or they'll see you.", Hud.Coral, 2.4f); Haptics.Hit(0.4f); }
            if (flyRadar >= 1 && Save.wanted < 3) { Save.wanted = 3; lostFor = 0; flyRadar = 0.6f; Save.heat = Mathf.Min(100, Save.heat + 8); Toast("The coast guard has something on radar that isn't supposed to exist. They've sent a helicopter.", true); }
        }

        void CatchLoad(Stop s)
        {
            s.Done = true; var b = balloons.Find(q => q.At == s); if (b != null) { b.Taken = 0; if (b.Load != null) b.Load.SetParent(transform, true); if (b.Line != null) { b.Line.transform.SetParent(transform, true); b.Line.useWorldSpace = true; } if (b.Lamp != null) b.Lamp.enabled = false; }
            Save.nightLoads++; Sfx("ui_confirmation_002", 0.5f); Haptics.Hit(0.7f); flyShake = 0.35f; int left = 0; foreach (var q in flyJob.Stops) if (!q.Done) left++; Hud.Say(left == 0 ? "That's all three. Take her home." : left == 1 ? "Got it. One more." : "Got it. Two more.", Hud.Mint, 3);
        }

        void ClearBalloons() { foreach (var b in balloons) { if (b.Load != null) Destroy(b.Load.gameObject); if (b.Line != null) Destroy(b.Line.gameObject); if (b.Root != null) Destroy(b.Root.gameObject); } balloons.Clear(); }

        /// The end of the night. down: she's back under the grass, with however many you caught.
        void NightOver(FlyJob j, bool wreck)
        {
            ClearBalloons(); flyRadar = 0; int got = 0; foreach (var s in j.Stops) if (s.Done) got++;
            if (!j.Down) { if (!wreck && got > 0) Toast("You left the loads in the jet. The crew says finders, keepers.", true); return; }
            if (got == 0) { StartCoroutine(After(7, () => Toast(nightGood >= 0 ? "Back with an empty hold. They keep the deposit." : "Back with an empty hold. The Commission doesn't pay for sightseeing.", true))); return; }
            GainXp(Skill.Driving, 40 * got); string said;
            if (nightGood >= 0) { int bags = Mathf.RoundToInt(NightBags * got * NightMore()); Save.dealStock[nightGood] += bags; AddQuality(nightGood, bags, 3); said = bags.ToString("N0") + " " + Goods[nightGood].name.ToLower() + " straight off the plate and into your stash. No customs."; }
            else { int pay = Mathf.RoundToInt((CratePay * got + (got == 3 ? 5000 : 0)) * NightMore()); Earn(pay, "The Commission's crates"); said = "+$" + pay.ToString("N0") + "  ·  " + (got == 3 ? "All three crates, and something extra for not asking." : got + (got == 1 ? " crate" : " crates") + " signed for with a stamp nobody recognises."); }
            StartCoroutine(After(7, () => { Sfx("jingle_money", 0.6f); Toast(said); }));
        }
    }
}
