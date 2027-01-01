using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves in Hakone: steam over the hot pools and out of the yellow hillside. The night races are in LifeTouge.cs.
    public partial class Life
    {
        readonly Dictionary<int, ParticleSystem> hakoneSteam = new Dictionary<int, ParticleSystem>(); float hakoneNext;

        void HakoneTick()
        {
            var land = Abroad.Here; var vents = land == null ? null : land.Id == "hakone" ? Hakone.Vents : land.Id == "vesuvius" ? Vesuvius.Vents : null; if (vents == null || !land.Built || land.Root == null) { if (hakoneSteam.Count > 0) { foreach (var s in hakoneSteam.Values) if (s != null) Destroy(s.gameObject); hakoneSteam.Clear(); } return; }
            if (Time.time < hakoneNext) return; hakoneNext = Time.time + 0.4f; var me = InCar ? MePos : You.transform.position; bool made = false;
            // Only the ones you could see, one new one at a time.
            for (int i = 0; i < vents.Count; i++)
            {
                var (at, size) = vents[i]; float far = Flat(at - me).magnitude; bool has = hakoneSteam.TryGetValue(i, out var ps) && ps != null;
                if (has && far > 210) { Destroy(ps.gameObject); hakoneSteam.Remove(i); }
                else if (!has && !made && far < 180 && hakoneSteam.Count < 14)
                {
                    made = true; var on = new GameObject("Vent").transform; on.SetParent(land.Root, false); on.position = at; ps = Steam(on); ps.transform.SetParent(land.Root, true); Destroy(on.gameObject);
                    var m = ps.main; m.startLifetime = 2.6f + size * 0.6f; m.startSize = new ParticleSystem.MinMaxCurve(0.5f * size, 1.2f * size); m.maxParticles = 70; var em = ps.emission; em.rateOverTime = 12; var sh = ps.shape; sh.radius = 0.6f * size; ps.Play(); hakoneSteam[i] = ps;
                }
            }
        }

        /// What only Hakone has, for the "eurohakone" tour: the lake and the mountain, the springs, and a whole race down the pass.
        IEnumerator HakoneShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            foreach (var (name, l) in HakoneViews) yield return look(name, at(l[0], l[1], l[2]), at(l[3], l[4], l[5]), l[6], l[7]);
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 21 * 60; You.ResetAll(); Save.tougeWins = tougeField.Length - 1; Save.tougeDay = -1; int cars = Save.fleet.Count;
            var top = Hakone.PassTop + new Vector3(-13, 0, 19); top.y = Hakone.Top; You.Place(top, 0); Abroad.Stream(top, true); float t = 0; while (t < 40 && (tougeLoan == null || Array.Exists(tougeField, r => r.Car == null))) { t += Time.deltaTime; yield return null; }
            test($"the drift cars are up there after {t:0} s", tougeLoan != null && Array.TrueForAll(tougeField, r => r.Car != null)); if (TougeNo() != null) { test("they'll race: " + TougeNo(), false); yield break; } yield return snap("2450-lot-night", 1);
            var last = TougeNext(); Save.money += 200000; int cash = Save.money; TougeBot = true; TougeAsk(); test("in the borrowed Silvia against " + last.Name, TougeOn && InCar && MyCar == rental); if (!TougeOn) yield break; yield return snap("2451-touge-line", 0.8f); t = 0; bool a = false, b = false; float slow = 0, high = 0, drop = 0;
            while (touge == LapPhase.Line || touge == LapPhase.Go) { t += Time.deltaTime; if (t > 420) break; if (!a && tougeMine > 400) { a = true; yield return snap("2452-touge-hairpin", 0.1f); } if (!b && tougeMine > 1300) { b = true; yield return snap("2453-touge-half", 0.1f); } float v = tougeBot?.V ?? 0; high = Mathf.Max(high, v); if (touge == LapPhase.Go && tougeT > 6 && v < 2) slow += Time.deltaTime; if (MyCar != null) drop = Hakone.Top - MyCar.transform.position.y; yield return null; }
            test($"{tougeLine.Length:0} m and {drop:0} m down in {t:0} s, top {high * 3.6f:0} km/h, {slow:0} s stuck, {(tougeWon ? "won" : "lost")}", touge == LapPhase.After && slow < 3 && drop > 150); test("paid right: $" + (Save.money - cash), tougeWon ? Save.money >= cash + last.Stake : Save.money >= cash - last.Stake && Save.money < cash); test("her car is yours only if you won", (Save.fleet.Count == cars + 1) == tougeWon); yield return snap("2454-touge-done", 1);
            t = 0; while (TougeOn && t < 20) { t += Time.deltaTime; yield return null; } yield return null; test("the race is over and you keep the Silvia", !TougeOn && InCar && renting); TougeBot = false; if (MyCar != null) MyCar.Stop(); ReturnRental(); Save.minute = 13 * 60;
            // A minute by the springs: the steam has to be there.
            var spring = Hakone.Vents.Count > 0 ? Hakone.Vents[0].at : top; var by = new Vector3(spring.x + 9, 0, spring.z); by.y = Abroad.H(by.x, by.z); You.ResetAll(); You.Place(by, -90); Abroad.Stream(by, true); t = 0; while (t < 12) { t += Time.deltaTime; yield return null; } test(hakoneSteam.Count + " springs steam", hakoneSteam.Count > 0); yield return snap("2455-steam", 1);
        }

        // Eye, what it looks at, how wide, and the hour.
        static readonly (string, float[])[] HakoneViews =
        {
            ("fuji-lake", new[] { 60f, 1.7f, -108, -900, 60, -230, 70, 16.6f }), ("fuji-morning", new[] { -20f, 6, -126, -900, 60, -230, 50, 7 }), ("torii-lake", new[] { -330f, 2, -112, -372, 5, -150, 74, 17 }), ("castle", new[] { -128f, 1.7f, 120, -140, 14, 212, 74, 13 }), ("inn", new[] { 330f, 1.7f, -50, 330, 4, -10, 74, 19.5f }), ("pools", new[] { 326f, 1.7f, 4, 300, 0, 14, 74, 20.5f }),
            ("owakudani", new[] { 760f, 1.7f, 366, 844, 1, 366, 74, 13 }), ("hairpin", new[] { -800f, 1.7f, 174, -884, 1, 210, 74, 16.6f }), ("pass-air", new[] { -500f, 330, 60, -680, 80, 460, 66, 13 }), ("from-the-top", new[] { -826f, 1.7f, 752, -1500, 60, -200, 70, 17 }), ("lake-air", new[] { 240f, 120, -480, -400, 0, -120, 62, 13 }),
        };
    }
}
