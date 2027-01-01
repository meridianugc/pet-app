using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves in the Highlands: the steam train that comes over the viaduct every couple of minutes, and the thing in the
    /// loch. She only shows herself early in the morning or toward night, never when you wait for her, and never for long.
    /// Look at her for a moment and you've got your picture; the first one is worth a lot to the newspapers.
    public partial class Life
    {
        readonly Transform[] steamCars = new Transform[6]; readonly Transform[] steamPuffs = new Transform[14]; Transform steamRoot, nessie; float steamAt = -1, steamWait = 6, puffWait, nessieUp = -1, nessieSeen, nessieWait = 40; int puffNext; Vector3 nessieFrom, nessieTo; bool nessieShot;
        static readonly float[] SteamOff = { 0, 9.8f, 22.4f, 40.6f, 58.8f, 77 }; const float SteamPace = 11;

        void HighlandTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "inverness" || !land.Built || land.Root == null) { steamRoot = null; nessie = null; nessieUp = -1; return; }
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (steamRoot == null) { steamRoot = new GameObject("Steam train").transform; steamRoot.SetParent(land.Root, false); for (int i = 0; i < steamCars.Length; i++) { steamCars[i] = Inverness.SteamCar(steamRoot, Mathf.Min(i, 2)); steamCars[i].gameObject.SetActive(false); } var white = Shapes.Mat(Shapes.Hex("#EDEFF0"), 0.02f); for (int i = 0; i < steamPuffs.Length; i++) { var g = new GameObject("Steam"); g.transform.SetParent(steamRoot, false); var k = new Kit(); for (int j = 0; j < 5; j++) k.Dome(white, new Vector3(Mathf.Cos(j * 2.4f) * 0.4f, j * 0.1f - 0.3f, Mathf.Sin(j * 2.4f) * 0.4f), 0.55f, 0.6f, 9, 4); k.Build(g.transform, "Steam", false, true); g.SetActive(false); steamPuffs[i] = g.transform; } steamAt = -1; steamWait = 6; }
            SteamTick(dt); NessieTick(land, dt);
        }

        void SteamTick(float dt)
        {
            for (int i = 0; i < steamPuffs.Length; i++) { var p = steamPuffs[i]; if (!p.gameObject.activeSelf) continue; p.localScale += Vector3.one * dt * 0.9f; p.position += new Vector3(0.6f, 2.1f, 0.3f) * dt; if (p.localScale.x > 3.4f) p.gameObject.SetActive(false); }
            if (steamAt < 0) { steamWait -= dt; if (steamWait > 0) return; steamAt = 0; foreach (var c in steamCars) c.gameObject.SetActive(true); }
            steamAt += dt * SteamPace; const float half = Inverness.ViaHalf; float end = half * 2 + SteamOff[SteamOff.Length - 1] + 14; if (steamAt > end) { steamAt = -1; steamWait = 45 + UnityEngine.Random.value * 70; foreach (var c in steamCars) c.gameObject.SetActive(false); return; }
            for (int i = 0; i < steamCars.Length; i++)
            {
                float x = Inverness.ViaX - half + steamAt - SteamOff[i]; bool on = x > Inverness.ViaX - half && x < Inverness.ViaX + half; if (steamCars[i].gameObject.activeSelf != on) steamCars[i].gameObject.SetActive(on); if (!on) continue;
                Vector3 a = Inverness.Via(x - 2), b = Inverness.Via(x + 2); steamCars[i].SetPositionAndRotation((a + b) / 2 + Vector3.up * 0.13f, Quaternion.LookRotation(b - a));
            }
            puffWait -= dt; if (puffWait <= 0 && steamCars[0].gameObject.activeSelf) { puffWait = 0.34f; var p = steamPuffs[puffNext++ % steamPuffs.Length]; p.position = steamCars[0].TransformPoint(new Vector3(0, 4.2f, 4)); p.localScale = Vector3.one * 0.6f; p.gameObject.SetActive(true); }
            // The driver whistles at the middle if you're there to hear it.
            float mid = steamAt - half; if (mid >= 0 && mid - dt * SteamPace < 0 && Flat(You.transform.position - Inverness.Via(Inverness.ViaX)).magnitude < 320) Sfx("whistle", 0.35f);
        }

        bool NessieHour => Save.minute > 4.5f * 60 && Save.minute < 9 * 60 || Save.minute > 18.5f * 60 && Save.minute < 23 * 60;
        void NessieTick(Abroad.Land land, float dt)
        {
            var loch = Inverness.Loch; var me = You.transform.position; if (nessie == null) { nessie = Inverness.Monster(land.Root); nessie.gameObject.SetActive(false); nessieUp = -1; }
            if (nessieUp < 0)
            {
                bool by = me.x > loch.xMin - 90 && me.x < loch.xMax + 90 && me.z > loch.yMin - 90 && me.z < loch.yMax + 90; if (!by || !NessieHour) return; nessieWait -= dt; if (nessieWait > 0) return; nessieWait = 90 + UnityEngine.Random.value * 260;
                // Somewhere off your shore, clear of the island.
                for (int i = 0; i < 12; i++) { float x = Mathf.Clamp(me.x + (UnityEngine.Random.value - 0.5f) * 240, loch.xMin + 60, loch.xMax - 60), z = Mathf.Lerp(loch.yMin + 40, loch.yMax - 40, UnityEngine.Random.value), way = UnityEngine.Random.value < 0.5f ? -1 : 1; if (x - Inverness.Loch.xMin > 380 && x - Inverness.Loch.xMin < 590) continue; NessieRise(new Vector3(x, Inverness.Ness, z), new Vector3(x + way * 46, Inverness.Ness, z + (UnityEngine.Random.value - 0.5f) * 16)); break; }
                return;
            }
            nessieUp += dt; float t = nessieUp / 34, deep = 1 - Mathf.Clamp01(Mathf.Min(nessieUp / 4, (34 - nessieUp) / 5)); var at = Vector3.Lerp(nessieFrom, nessieTo, t); at.y += Mathf.Sin(nessieUp * 1.3f) * 0.16f - deep * 5.4f; nessie.SetPositionAndRotation(at, Quaternion.LookRotation(nessieTo - nessieFrom) * Quaternion.Euler(Mathf.Sin(nessieUp * 0.9f) * 2, Mathf.Sin(nessieUp * 0.5f) * 8, 0)); if (t >= 1) { nessie.gameObject.SetActive(false); nessieUp = -1; return; }
            if (nessieShot || deep > 0.2f || Rig == null || Rig.Cam == null) return; var eye = Rig.Cam.transform; var to = at + Vector3.up * 2 - eye.position; if (to.magnitude < 260 && Vector3.Angle(eye.forward, to) < 16) nessieSeen += dt; if (nessieSeen > 1.4f) NessieGot();
        }

        void NessieRise(Vector3 from, Vector3 to) { nessieFrom = from; nessieTo = to; nessieUp = 0; nessieSeen = 0; nessieShot = false; nessie.gameObject.SetActive(true); AirSounds.Under("splash", 0.3f); }

        void NessieGot()
        {
            nessieShot = true; bool first = Save.nessie == 0; Save.nessie++; int pay = first ? 25000 : 800; Earn(pay, "Loch Ness photo"); Save[Need.Fun] += 30; Sfx("jingle_skill", 0.7f); Toast(first ? "You got her! Three humps and a neck, in focus. The papers paid $" + pay.ToString("N0") + " for the picture." : "There she is again. Picture number " + Save.nessie + ", $" + pay.ToString("N0") + "."); if (first) RadioHears("photographed something in Loch Ness", "Loch Ness"); if (!Shooting) Save.Write();
        }

        IEnumerator HighlandShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at)
        {
            SetSpeed(1); yield return null; yield return null; test("the steam train's there", steamRoot != null); if (steamRoot == null) yield break; float t = 0; steamAt = Inverness.ViaHalf + 20; if (!steamCars[0].gameObject.activeSelf) steamCars[0].gameObject.SetActive(true); while (t < 3) { t += Time.deltaTime; yield return null; } yield return look("steam-train", at(-1130, 8, -212), at(-1050, 18, -256), 66, 13); yield return look("steam-train-close", at(-1062, 26, -222), Inverness.Via(-1040), 60, 13);
            yield return look("my-castle", at(-1360, 6, 70), at(-1360, 12, -88), 60, 16.6f); yield return look("my-castle-air", at(-1240, 60, 20), at(-1360, 6, -80), 60, 13); yield return look("castle-yard", at(-1360, 1.7f, -52), at(-1360, 10, -88), 82, 13); yield return look("loch-air", at(-480, 150, 260), at(-1100, 0, -100), 62, 16.6f); yield return look("cows", at(470, 1.7f, 96), at(430, 1, 140), 70, 13); yield return look("stills", at(520, 1.7f, -112), at(520, 5, -134), 78, 13); yield return look("hill-view", at(-900, Abroad.H(-10900, -18000) - Abroad.H(-10900, -18400) + 3, 400), at(-900, 0, -60), 66, 10);
            You.Place(at(-700, 0, 46), 220); nessie.gameObject.SetActive(true); NessieRise(at(-740, 0, -40) + Vector3.up * Inverness.Ness, at(-694, 0, -44) + Vector3.up * Inverness.Ness); t = 0; while (t < 8) { t += Time.deltaTime; yield return null; } yield return look("nessie", at(-714, 1.7f, 44), nessie.position + Vector3.up * 2, 40, 7); int had = Save.nessie, money = Save.money; NessieRise(nessieFrom, nessieTo); t = 0; while (t < 20 && Save.nessie == had) { t += Time.deltaTime; Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.SetPositionAndRotation(at(-714, 1.7f, 44), Quaternion.LookRotation(nessie.position + Vector3.up * 2 - at(-714, 1.7f, 44))); yield return null; } test("a picture of her pays: $" + (Save.money - money), Save.nessie == had + 1 && Save.money > money);
        }
    }
}
