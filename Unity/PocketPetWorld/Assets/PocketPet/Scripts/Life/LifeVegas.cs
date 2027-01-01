using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Las Vegas: the water show, the volcano, the Orb's face, the beam, the tables, and Mr. Takeda.
    public partial class Life
    {
        Transform[] vegasJets; AudioSource vegasSong, vegasRumble; Transform[] vegasFire; Transform vegasBeam; Texture2D orbArt; Color32[] orbPx; float orbNext, vegasBoom = -1, vegasBlow; bool vegasOn; Avatar vegasHost; int vegasHour = -1;

        void WireVegas(Abroad.Land land)
        {
            foreach (var pair in Vegas.Tables)
            {
                string kind = pair.Key.Substring(1); var thing = SpotThing(land.Root, "vegas" + pair.Key, kind == "cards" ? "Blackjack" : kind == "wheel" ? "Roulette" : "Slot machine", pair.Value, new Vector3(2, 1.6f, 1.4f));
                if (kind == "cards") { thing.Add(new Act { Name = "Play blackjack", Minutes = 0, Line = "Deal me in.", OnDone = l => l.OpenBlackjack(false) }); thing.Add(new Act { Name = "High roller table", Minutes = 0, Line = "The good chips, please. No, the other good chips.", OnDone = l => l.OpenBlackjack(true) }); }
                else if (kind == "wheel" && pair.Key[0] == 'a') thing.Add(new Act { Name = "Play roulette", Minutes = 0, Line = "All of it. Some of it. A bit of it.", Blocked = s => rouletteSpinning ? "The wheel's spinning" : null, OnDone = l => l.RouletteDial() });
                else thing.Add(new Act { Name = kind == "wheel" ? "Play the wheel's little sister" : "Play the slots", Minutes = 0, Line = "One pull. Maybe two.", OnDone = l => l.OpenSlots() });
            }
            (monacoWheel, monacoBall) = Riviera.SpinningWheel(land.Root); monacoWheel.position = Vegas.RouletteAt; monacoBall.position = Vegas.RouletteAt + new Vector3(0.6f, 0.05f, 0);
        }

        // ---------- The water show ----------

        const int VegasJetCount = 58;
        static Vector3 VegasJetAt(int i) { if (i < 34) { float a = i * Mathf.PI * 2 / 34; return Vegas.FountainsAt + new Vector3(Mathf.Cos(a) * 32, 0.3f, Mathf.Sin(a) * 24); } if (i < 50) { float a = (i - 34) * Mathf.PI / 8; return Vegas.FountainsAt + new Vector3(Mathf.Cos(a) * 14, 0, Mathf.Sin(a) * 11); } return Vegas.FountainsAt + new Vector3((i - 53.5f) * 3.2f, 0, 0); }
        void VegasWater(Vector3 me, float dt, Abroad.Land land, float m)
        {
            float near = Flat(me - Vegas.FountainsAt).magnitude; bool on = (m >= 17 * 60 || m < 60) && near < (vegasJets != null ? 260 : 220); if (!on) { VegasWaterOff(); return; }
            if (vegasJets == null)
            {
                vegasJets = new Transform[VegasJetCount]; var w = Shapes.Glow(Shapes.Hex("#EAF6FF")); var g = Shapes.Glow(Shapes.Hex("#FFE4B0")); for (int i = 0; i < VegasJetCount; i++) { var go = new GameObject("Jet").transform; go.SetParent(land.Root, false); go.position = VegasJetAt(i); var k = new Kit(); k.Cyl(i % 3 == 0 ? g : w, Vector3.zero, 0.13f, 1, 7, true, 1, 0.04f); for (int j = 0; j < 5; j++) { float b = j * Mathf.PI * 0.4f; k.Tube(w, new Vector3(0, 0.98f, 0), new Vector3(Mathf.Cos(b) * 0.5f, 0.9f, Mathf.Sin(b) * 0.5f), 0.04f, 4, false); } k.Build(go, "Jet", false, true); vegasJets[i] = go; }
                var s = new GameObject("Water show music"); s.transform.SetParent(land.Root, false); vegasSong = s.AddComponent<AudioSource>(); vegasSong.clip = Resources.Load<AudioClip>("PocketPet/Jukebox/swing"); vegasSong.loop = true; vegasSong.spatialBlend = 0; vegasSong.volume = 0; vegasSong.Play(); if (Save.First("vegaswater")) { Hud.Say("Twelve hundred jets, a hundred and forty meters, free. It's the only thing here that is.", Hud.Gold, 5); Save[Need.Fun] += 12; }
            }
            float t = Time.time, act = Mathf.Repeat(t / 9, 4); for (int i = 0; i < VegasJetCount; i++) { var j = vegasJets[i]; if (j == null) continue; float beat = t * 2.6f, high = i >= 50 ? 10 + 26 * Mathf.Pow(Mathf.Abs(Mathf.Sin(beat * 0.25f)), 6) : i >= 34 ? 4 + 9 * Mathf.Abs(Mathf.Sin(beat * 0.5f + (i - 34) * 0.4f)) : act < 1 ? 2 + 8 * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(beat + i * 0.55f), 2) : act < 2 ? (i % 2 == (int)(beat / 2) % 2 ? 11 : 2) : act < 3 ? 3 + 6 * (0.5f + 0.5f * Mathf.Sin(beat * 1.4f)) : 2 + 12 * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(beat * 3, 34) - i) / 5), 1.3f); j.localScale = new Vector3(1, Mathf.Lerp(j.localScale.y, high, dt * 4), 1); float lean = Mathf.Sin(beat * 0.5f + (act < 2 ? 0 : i * 0.18f)) * 16; j.rotation = Quaternion.Euler(Mathf.Cos(beat * 0.3f) * 5, 0, i < 50 ? lean : 0); } if (vegasSong != null) vegasSong.volume = Mathf.MoveTowards(vegasSong.volume, Mathf.InverseLerp(130, 30, near) * (InCar ? 0.2f : 0.5f), dt * 0.4f);
        }
        void VegasWaterOff() { if (vegasJets == null) return; foreach (var j in vegasJets) if (j != null) Destroy(j.gameObject); vegasJets = null; if (vegasSong != null) Destroy(vegasSong.gameObject); vegasSong = null; }

        // ---------- The volcano ----------

        /// Every hour on the hour after dark, for a minute, exactly as nature intended.
        void VegasVolcano(Vector3 me, float dt, Abroad.Land land, float m)
        {
            float far = Flat(me - Vegas.CraterAt).magnitude; int hour = (int)(m / 60); bool dark = hour >= 19 || hour < 1; if (hour != vegasHour) { if (vegasHour >= 0 && dark && far < 240) vegasBoom = 0; vegasHour = hour; } if (vegasBoom < 0) return; vegasBoom += dt;
            if (vegasFire == null) { vegasFire = new Transform[40]; string[] c = { "#FF7A2A", "#FFB43A", "#E8421E", "#FFE08A" }; for (int i = 0; i < 40; i++) { var go = new GameObject("Lava").transform; go.SetParent(land.Root, false); var k = new Kit(); var g = Shapes.Glow(Shapes.Hex(c[i % 4])); k.Dome(g, Vector3.zero, 0.5f, 0.9f, 7, 4); k.Dome(g, Vector3.zero, 0.5f, -0.5f, 7, 3); k.Build(go, "Blob", false, true); vegasFire[i] = go; } if (Save.First("vegasvolcano")) Hud.Say("On the hour, every hour. Geologists come here to feel better.", Hud.Gold, 4); Save[Need.Fun] += 6; }
            float up = Mathf.Clamp01(vegasBoom / 4) * Mathf.Clamp01((40 - vegasBoom) / 4); for (int i = 0; i < 40; i++) { var f = vegasFire[i]; if (f == null) continue; float life = 1.5f + i % 5 * 0.3f, t = Mathf.Repeat(vegasBoom + i * 0.37f, life), a = i * 2.4f + Mathf.Floor((vegasBoom + i * 0.37f) / life), v = 11 + i % 7 * 2.2f; f.position = Vegas.CraterAt + new Vector3(Mathf.Cos(a) * (1 + t * (2 + i % 4)), Mathf.Max(-1, v * t - 7 * t * t), Mathf.Sin(a) * (1 + t * (2 + i % 4))); f.localScale = Vector3.one * up * (1.6f - t / life); }
            vegasBlow -= dt; if (vegasBlow <= 0 && up > 0.4f) { vegasBlow = 2.6f; if (far < 160) { PlayClip(CarSound.Any("thud"), Mathf.InverseLerp(160, 20, far) * 0.8f); if (far < 70) Haptics.Hit(0.3f); } } if (vegasBoom > 40) VegasVolcanoOff();
        }
        void VegasVolcanoOff() { vegasBoom = -1; if (vegasFire != null) foreach (var f in vegasFire) if (f != null) Destroy(f.gameObject); vegasFire = null; }

        // ---------- The Orb ----------

        /// The biggest screen in the world, and it mostly does faces. A small picture drawn four times a second.
        void OrbTick(Vector3 me, float dt)
        {
            if (Vegas.Ball == null || Time.time < orbNext || Flat(me - Vegas.V3(132, 0, 69)).magnitude > 800) return; orbNext = Time.time + 0.22f; const int W = 128, H = 64; if (orbArt == null) { orbArt = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; orbPx = new Color32[W * H]; } float t = Time.time; int show = (int)(t / 14) % 5; float blink = Mathf.Repeat(t, 4.2f) < 0.3f ? 0.1f : 1, look = Mathf.Sin(t * 0.7f) * 0.05f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W, v = (y + 0.5f) / H; Color32 c; if (show == 0 || show == 3)
                {
                    // Four faces round the ball, one for each side of town.
                    float p = Mathf.Repeat(u * 4, 1) - 0.5f, q = v - 0.42f; c = show == 0 ? new Color32(255, 206, 46, 255) : new Color32(236, 122, 34, 255); float ex = Mathf.Abs(p) - 0.13f - look * Mathf.Sign(p), ey = (q - 0.12f) / blink; if (show == 0) { if (ex * ex * 2.2f + ey * ey < 0.005f) c = new Color32(48, 32, 20, 255); float s = q + 0.1f - p * p * 1.6f; if (Mathf.Abs(s) < 0.022f && Mathf.Abs(p) < 0.24f) c = new Color32(48, 32, 20, 255); } else { bool eye = Mathf.Abs(ex) < 0.075f - Mathf.Max(0, q - 0.06f) * 0.5f && q > 0.05f && q < 0.19f; float s = q + 0.1f - p * p * 0.9f; bool mouth = Mathf.Abs(p) < 0.28f && s > -0.05f && s < 0.04f && Mathf.Repeat(p * 12, 1) > 0.24f; if (eye || mouth) c = new Color32(255, 240, 130, 255); else if (Mathf.Repeat(p * 7, 1) < 0.08f) c = new Color32(196, 88, 20, 255); }
                }
                else if (show == 1) { float a = Mathf.Sin(u * 25 + t * 1.6f) + Mathf.Sin(v * 14 - t * 1.1f) + Mathf.Sin((u * 12 + v * 9) + t); c = Color.HSVToRGB(Mathf.Repeat(a * 0.13f + t * 0.03f, 1), 0.75f, 1); }
                else if (show == 2) { float p = Mathf.Repeat(u * 2, 1) - 0.5f, q = (v - 0.45f) * 0.55f, r = Mathf.Sqrt(p * p * 1.1f + q * q * 3) + 0; p -= look; float r2 = Mathf.Sqrt(p * p * 1.1f + q * q * 3); c = r2 < 0.06f ? new Color32(10, 12, 16, 255) : r2 < 0.15f ? (Color32)Color.Lerp(new Color(0.1f, 0.35f, 0.65f), new Color(0.4f, 0.8f, 0.9f), 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(q, p) * 22)) : new Color32(240, 238, 232, 255); if (Mathf.Abs(q) * 1.6f > 0.3f * blink) c = new Color32(214, 160, 128, 255); }
                else { float n = Mathf.Sin(u * 38 + v * 7) * Mathf.Sin(v * 31 + u * 12 + t * 0.4f); bool line = Mathf.Repeat(v * 12, 1) < 0.1f || Mathf.Repeat(u * 24 + t * 0.2f, 1) < 0.06f; c = line ? new Color32(90, 220, 255, 255) : n > 0.25f ? new Color32(40, 150, 90, 255) : new Color32(16, 40, 110, 255); }
                orbPx[y * W + x] = c;
            }
            orbArt.SetPixels32(orbPx); orbArt.Apply(false); if (Vegas.Ball.mainTexture != orbArt) Vegas.Ball.mainTexture = orbArt;
        }

        // ---------- Every frame ----------

        void VegasTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "vegas" || !land.Built || land.Root == null) { if (vegasOn) VegasGone(); return; }
            vegasOn = true; float dt = Time.deltaTime, m = Save.minute; var me = InCar ? MePos : You.transform.position; bool dark = m >= 18.5f * 60 || m < 6 * 60; EyeTick(land, dt); VegasWater(me, dt, land, m); VegasVolcano(me, dt, land, m); OrbTick(me, dt);
            if (vegasBeam == null) { vegasBeam = new GameObject("The beam").transform; vegasBeam.SetParent(land.Root, false); vegasBeam.position = Vegas.PyramidTip; var k = new Kit(); var g = Town.SeeThrough(new Color(0.8f, 0.92f, 1, 0.16f)); k.Cyl(g, Vector3.zero, 0.7f, 420, 14, false, 1, 3.4f); k.Cyl(Shapes.Glow(Shapes.Hex("#EAF6FF")), Vector3.zero, 0.25f, 420, 8, false, 1, 0.9f); k.Build(vegasBeam, "Light", false, true); } if (vegasBeam.gameObject.activeSelf != dark) vegasBeam.gameObject.SetActive(dark);
            // On Friday and Saturday nights somebody rich comes to lose money slowly, if the place is yours.
            var at = Vegas.V3(-110, 0.05f, -165); float far = Flat(me - at).magnitude; bool night = Save.day % 7 is 5 or 6 && (m >= 20 * 60 || m < 3 * 60) && FarHome("biz-vegas") > 0; if (vegasHost == null && night && far < 80) { vegasHost = Avatar.Spawn(land.Root, "Suit_Male", 2, 1, 0, 0, "Dominic, your floor manager"); vegasHost.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0)); vegasHost.Play("idle", false, true); } else if (vegasHost != null && (!night || far > 130)) { Destroy(vegasHost.gameObject); vegasHost = null; }
            if (vegasHost != null && !InCar && !gunOut && !Hud.Busy && Save.whaleDay != Save.day && far < 3.4f) { if (Save.First("vegaswhale")) NpcLine(vegasHost, "Boss. Mr. Takeda's plane just landed. He likes steak, quiet, and losing in style.", 5); JobButton("crown", WhaleDial, 1, Hud.Gold); }
        }
        void VegasGone() { vegasOn = false; vegasHour = -1; VegasWaterOff(); VegasVolcanoOff(); EyeGone(); if (vegasBeam != null) Destroy(vegasBeam.gameObject); vegasBeam = null; if (vegasHost != null) Destroy(vegasHost.gameObject); vegasHost = null; if (Vegas.Ball != null) Vegas.Ball.mainTexture = null; if (orbArt != null) Destroy(orbArt); orbArt = null; orbPx = null; }

        // ---------- The tour's pictures ----------

        IEnumerator VegasShots(Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } IEnumerator Stand(Vector3 at, float yaw) { SetLow(at, yaw); Abroad.Stream(You.transform.position, true); yield return Play(0.6f); } int money = Save.money, minute = (int)Save.minute; Save.money = Mathf.Max(money, 60000); Save.minute = 20 * 60;
            yield return Stand(Vegas.V3(62, 0, -30), 270); yield return Until(() => vegasJets != null, 20); test("the water show's on", vegasJets != null); yield return Play(3); yield return snap("2710-the-water-show", 0.05f); yield return Stand(Vegas.V3(60, 0, 50), 280); vegasHour = 19; yield return Until(() => vegasFire != null, 20); test("the volcano goes off", vegasFire != null); yield return Play(6); yield return snap("2711-the-volcano", 0.05f); yield return Stand(Vegas.V3(71, 0, 10), 45); yield return Play(1); test("the Orb has a face", Vegas.Ball != null && Vegas.Ball.mainTexture == orbArt && orbArt != null); yield return snap("2712-the-orb", 0.05f);
            foreach (var pair in Vegas.Tables) test("a way to " + pair.Key, Town.Walkable(pair.Value.Stand)); yield return Stand(Vegas.V3(60, 0, -134), 270); yield return snap("2713-the-forum", 0.05f); yield return Stand(Vegas.V3(84, 0, -140), 90); yield return snap("2714-the-pyramid-at-night", 0.05f); yield return Stand(Vegas.V3(-240, 0, -168), 0); yield return snap("2715-fremont-street", 0.05f); yield return Stand(Vegas.Tables["acards"].Stand, Vegas.Tables["acards"].Face); yield return snap("2716-at-the-table", 0.05f); OpenBlackjack(false); yield return Play(0.6f); yield return snap("2717-blackjack", 0.05f); Hud.CloseModal(); Save.money = money; Save.minute = minute;
        }
    }
}
