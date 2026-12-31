using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What only Daybreak does: everything the cell has soaked up, let go at once. The hotter it is the further it reaches. Missiles go
    /// off, gray suits and guns go blind, and you come out of it cold. The button is where Blackout keeps its moon.
    public partial class Life
    {
        float dawnAt = -99, dawnSize; Light dawnLight; LineRenderer dawnRing; Material dawnHot; Vector3 dawnFrom; const float DawnRest = 5;
        int dawns;      // how many times, for whoever is teaching you
        bool DawnReady => suitOn && SuitNow.Dawn && !suitFell && suitFly.Heat > 0.12f && Time.time - dawnAt > DawnRest;

        void SuitDawn()
        {
            if (!suitOn || !SuitNow.Dawn || suitFell) return; if (!DawnReady) { Sfx("ui_error_004", 0.35f); if (suitFly.Heat <= 0.12f && Save.First("dawncold")) Hud.Say("Nothing to let go of yet. Fly hard, or take a hit, and it fills.", Hud.Gold, 4); return; }
            float k = Mathf.Clamp01(suitFly.Heat); dawns++; dawnAt = Time.time; dawnSize = 26 + 64 * k; dawnFrom = suit.Middle; suitFly.Heat = 0.02f; Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.4f + k * 0.6f); PlayClip(AirSounds.Clip("suit_light"), 1); Sfx("blast_b", 0.4f + 0.5f * k); AirSounds.Under("hiss", 0.8f); WarLight.Flash(dawnFrom, dawnSize, 26, 0.6f);
            foreach (var s in houndShots) if (s.On && (s.T.position - dawnFrom).magnitude < dawnSize) { Flames.Blast(s.T.position, 0.7f, -60); HoundShotOff(s); } foreach (var s in shells) if (s.On && (s.T.position - dawnFrom).magnitude < dawnSize) ShellOff(s);
            foreach (var t in airThings.ToArray()) if (t.On && (t.At() - dawnFrom).magnitude < dawnSize) t.Daze?.Invoke(2 + 3.5f * k); if (RivalUp && (RivalChest - dawnFrom).magnitude < dawnSize) { HurtRival(RivalChest, 40); if (hollow != null) RivalGo(RivalDoes.Reel); }
            if (HoundUp && hound.Away(dawnFrom) < dawnSize * 0.7f) { HoundReels("light"); HoundHit(hound.HeadAt, 40 + 60 * k, HurtBy.Splinter); } foreach (var t in trucks.ToArray()) if (t.H.T != null && (t.H.T.position - dawnFrom).magnitude < dawnSize) { t.Stun = Time.time + 6 * k + 2; t.V = 0; }
            foreach (var f in foes.ToArray()) if (f.Alive && (f.Pos + Vector3.up - dawnFrom).magnitude < dawnSize * 0.5f) { f.NextShot = Mathf.Max(f.NextShot, Time.time + 3 + 3 * k); lastShotFrom = dawnFrom; lastShotPower = 2; HitFoe(f, 34 + 40 * k, f.Pos + Vector3.up * 1.2f); }
            for (int i = 0; i < 5; i++) Bullets.Burst(dawnFrom, Random.insideUnitSphere, Vector3.down, Bullets.Kind.Metal, 4);
        }

        /// A light that goes out over everything, and three rings of it on their way.
        void DawnTick()
        {
            float age = Time.time - dawnAt; if (age > 1.2f) { if (dawnLight != null && dawnLight.enabled) { dawnLight.enabled = false; dawnRing.enabled = false; } return; }
            if (dawnLight == null)
            {
                dawnLight = new GameObject("Dawn").AddComponent<Light>(); dawnLight.transform.SetParent(transform, false); dawnLight.type = LightType.Point; dawnLight.color = new Color(1, 0.80f, 0.52f); dawnLight.shadows = LightShadows.None; dawnHot = Suit.Soft(); dawnRing = new GameObject("Ring").AddComponent<LineRenderer>(); dawnRing.transform.SetParent(dawnLight.transform, false); dawnRing.sharedMaterial = dawnHot; dawnRing.loop = false; dawnRing.useWorldSpace = true; dawnRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; dawnRing.positionCount = 150;
            }
            float t = age / 1.2f, r = dawnSize * (1 - (1 - t) * (1 - t)); dawnLight.enabled = dawnRing.enabled = true; dawnLight.transform.position = dawnFrom; dawnLight.range = dawnSize * 1.6f; dawnLight.intensity = 60 * (1 - t) * (1 - t); dawnRing.widthMultiplier = 0.5f + r * 0.05f; dawnRing.startColor = dawnRing.endColor = new Color(1, 0.74f, 0.38f, 0.75f * Mathf.Clamp01(age * 5) * (1 - t));
            for (int i = 0; i < 150; i++) { float a = i * Mathf.PI * 2 / 49.5f; var turn = Quaternion.Euler(i / 50 * 60 - 60, i / 50 * 75, 0); dawnRing.SetPosition(i, dawnFrom + turn * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r); }
        }
    }
}
