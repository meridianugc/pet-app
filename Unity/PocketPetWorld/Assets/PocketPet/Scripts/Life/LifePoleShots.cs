using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test drives into lamp posts and signals: square on, with a corner, and sideways in a slide. None may
    /// stop the car, every one must end up lying on the ground, and stand again later. Writes poles-report.txt.
    public partial class Life
    {
        IEnumerator PoleShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(Time.realtimeSinceStartup.ToString("0") + " s: " + s); File.WriteAllText(Path.Combine(folder, "poles-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            var was = MyCar.Spec; MyCar.Spec = Car.Lineup[13]; MyCar.Fuel = 100;
            Traffic.Paused = true; Dash.ShotGas = 0; Dash.ShotSteer = 0;
            int mask = Rig.Cam.cullingMask, shot = 960;
            float bump = 0; System.Action<float> onBump = v => bump = Mathf.Max(bump, v); MyCar.Bumped += onBump;

            var kinds = new SortedDictionary<string, int>();
            foreach (var q in Pole.All()) { kinds.TryGetValue(q.Kind, out int c); kinds[q.Kind] = c + 1; }
            foreach (var kv in kinds) Note("standing: " + kv.Key + " " + kv.Value);

            void Put(Vector3 at, Vector3 dir, float speed)
            {
                at.y = PocketPet.Town.GroundY(at.x, at.z, 1);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir)); MyCar.Stop(); if (speed > 0) MyCar.Launch(speed); Rig.Snap();
            }
            // Nothing solid between the car and the pole, or for a while behind it.
            var around = new List<Rect>(); var aroundAt = Vector3.positiveInfinity;
            bool Clear(Vector3 foot, Vector3 dir, float before, float after)
            {
                var side = new Vector3(dir.z, 0, -dir.x); float ground = PocketPet.Town.GroundY(foot.x, foot.z, 1);
                // Only what's near counts, looked up once a pole: there are thousands.
                if (foot != aroundAt)
                {
                    aroundAt = foot; around.Clear(); float far = Mathf.Max(before, after) + 3;
                    foreach (var r in Car.Solids) if (r.xMin < foot.x + far && r.xMax > foot.x - far && r.yMin < foot.z + far && r.yMax > foot.z - far && !Pole.Owns(r)) around.Add(r);
                }
                for (float s = -before; s <= after; s += 0.8f)
                    foreach (float o in new[] { -1.3f, 0, 1.3f })
                    {
                        var p = foot + dir * s + side * o; var q = new Vector2(p.x, p.z);
                        foreach (var r in around) if (r.Contains(q)) return false;
                        if (Mathf.Abs(PocketPet.Town.GroundY(p.x, p.z, 1) - ground) > 0.5f) return false;
                    }
                return true;
            }
            Pole Find(string kind, int skip, float before, float after, out Vector3 dir)
            {
                dir = Vector3.forward; aroundAt = Vector3.positiveInfinity;
                foreach (var q in Pole.All())
                {
                    if (q.Kind != kind || q.Down || q.Foot.y > 1) continue;
                    foreach (var d in new[] { q.transform.right, -q.transform.right, q.transform.forward, -q.transform.forward })
                        if (Clear(q.Foot, d, before, after)) { if (skip-- > 0) break; dir = d; return q; }
                }
                // No long clear run anywhere: a short one will do.
                return after > 13 ? Find(kind, 0, before, after > 20 ? 20 : 12, out dir) : null;
            }

            // Lets the place load, without drawing it: that's slow here.
            IEnumerator Settle()
            {
                Rig.Cam.cullingMask = 0; for (int i = 0; i < 90; i++) yield return null;
                Rig.Cam.cullingMask = mask;
            }

            // Runs into one and follows it until it lies still.
            IEnumerator Hit(string name, Pole q, Vector3 dir, float speed, float off, bool slide, bool pictures)
            {
                if (q == null) { Note(name + ": NO POLE TO HIT"); yield break; }
                var side = new Vector3(dir.z, 0, -dir.x); float lead = slide ? 4.5f : Mathf.Clamp(speed * 0.5f, 5, 12);
                Rig.Cam.cullingMask = pictures ? mask : 0; Time.captureDeltaTime = 1 / 60f; bump = 0;
                Put(q.Foot - dir * lead + side * off, dir, speed);
                if (slide)
                {
                    // Already sideways: the door gets there first.
                    yield return null;
                    MyCar.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, 65, 0) * dir);
                }
                float t = 0, hitAt = -1, before = 0, after = -1, high = 0, low = 9, far = 0, rest = -1; int picture = 0; float[] when = { 0.08f, 0.35f, 0.8f, 1.5f };
                while (t < 12)
                {
                    if (hitAt < 0) before = MyCar.Speed;
                    yield return null; t += Time.deltaTime;
                    if (hitAt < 0 && q.Down) hitAt = t;
                    if (hitAt < 0) { if (t > 4) break; continue; }
                    if (after < 0 && t > hitAt + 0.1f) after = MyCar.Speed;
                    var (a, b) = q.Ends; high = Mathf.Max(high, Mathf.Min(a.y, b.y)); far = Mathf.Max(far, new Vector2(a.x - q.Foot.x, a.z - q.Foot.z).magnitude);
                    low = Mathf.Min(low, Mathf.Min(a.y - PocketPet.Town.GroundY(a.x, a.z, a.y + 0.5f), b.y - PocketPet.Town.GroundY(b.x, b.z, b.y + 0.5f)));
                    if (pictures && picture < when.Length && t > hitAt + when[picture]) { picture++; yield return snap(shot++ + "-" + name.Replace(' ', '-').Replace(",", "") + "-" + picture, 0); Time.captureDeltaTime = 1 / 60f; }
                    if (q.AtRest) { rest = t - hitAt; break; }
                }
                Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
                if (hitAt < 0) { Note(name + ": MISSED at " + q.Foot); yield break; }
                var e = q.Ends; float lies = Mathf.Abs((e.top - e.foot).normalized.y);
                Note(name + " at " + speed + ": " + before.ToString("0.0") + " -> " + after.ToString("0.0") + " m/s, flew " + far.ToString("0.0") + " m, whole pole " + high.ToString("0.0") + " m up, at rest after " + rest.ToString("0.0") + " s, lies at " + (Mathf.Asin(Mathf.Clamp01(lies)) * Mathf.Rad2Deg).ToString("0") + " deg, lowest end " + low.ToString("0.00") + ", length " + (e.top - e.foot).magnitude.ToString("0.0") + ", other bumps " + bump.ToString("0.0"));
            }

            // Small things that still stop a car, to see that none of them is a lamp.
            int firm = 0; foreach (var r in Car.Solids) if (r.width < 0.9f && r.height < 0.9f && !Pole.Owns(r)) { firm++; if (firm <= 400) log.Append(r.center.x.ToString("0.0")).Append(',').Append(r.center.y.ToString("0.0")).Append(' ').Append(r.width.ToString("0.0")).Append("; "); }
            log.AppendLine(); Note("small things that still stop a car: " + firm);
            // Into the middle of town, so its lamps are up.
            Put(new Vector3(470, 0, -140), Vector3.forward, 0); yield return Settle();
            Note("city lamps up round here: " + Pole.All().FindAll(o => o.Kind == "city").Count);
            Rig.Cam.cullingMask = 0; float wall = Time.realtimeSinceStartup; for (int i = 0; i < 60; i++) yield return null;
            Rig.Cam.cullingMask = mask; Note("a frame here without the picture: " + ((Time.realtimeSinceStartup - wall) / 60 * 1000).ToString("0") + " ms");

            Vector3 dir1; int skip = 0;
            foreach (float speed in new[] { 1.5f, 6f, 12f, 20f, 35f, 50f }) { var q = Find("city", skip++, 14, 50, out dir1); yield return Hit("city lamp, square", q, dir1, speed, 0, false, speed == 20 || speed == 6); }
            foreach (float speed in new[] { 12f, 25f }) { var q = Find("city", skip++, 14, 45, out dir1); yield return Hit("city lamp, corner", q, dir1, speed, 0.8f, false, false); }
            foreach (float speed in new[] { 12f, 20f, 28f }) { var q = Find("city", skip++, 14, 45, out dir1); yield return Hit("city lamp, sliding", q, dir1, speed, 0, true, speed == 20); }
            { var q = Find("signal", 0, 14, 40, out dir1); yield return Hit("signal", q, dir1, 20, 0, false, true); }
            { var q = Find("highway", 0, 14, 40, out dir1); yield return Hit("highway lamp", q, dir1, 30, 0, false, true); }
            foreach (float side in new[] { -1f, 1f }) { var q = Find("drift" + side, 0, 12, 20, out dir1); yield return Hit("drift park", q, dir1, 18, 0, true, side > 0); }

            // The ones that only go up when you're near, and how each kind looks standing.
            foreach (var (kind, place) in new[] { ("bay2", "Silver Bay"), ("bay1", "Silver Bay"), ("globe3.9", ""), ("globe4.6", ""), ("pine2", ""), ("pine0", ""), ("cargo", ""), ("strip1", "") })
            {
                Pole q = Pole.All().Find(o => o.Kind == kind);
                var tried = new List<Vector2>();
                if (q == null && place != "")
                    foreach (var r in Town.Parking)
                    {
                        if (!Town.District(new Vector3(r.center.x, 0, r.center.y)).StartsWith(place) || tried.Exists(o => (o - r.center).magnitude < 150)) continue;
                        tried.Add(r.center);
                        Put(new Vector3(r.center.x, 0, r.center.y), Vector3.forward, 0); yield return Settle();
                        q = Pole.All().Find(o => o.Kind == kind); if (q != null) break;
                    }
                if (q == null) { Note(kind + ": none anywhere"); continue; }
                Put(q.Foot - q.transform.right * 9 + q.transform.forward * 2, q.transform.right, 0);
                for (int i = 0; i < 60; i++) yield return null;
                yield return snap(shot++ + "-" + kind + "-stands", 0.2f);
                var hit = Find(kind, 0, 8, 14, out dir1);
                yield return Hit(kind, hit, dir1, 16, 0, false, hit != null);
            }

            // At night: the light goes out with it.
            Save.minute = 22 * 60; for (int i = 0; i < 30; i++) yield return null;
            { var q = Find("city", skip++, 14, 45, out dir1); if (q != null) { Put(q.Foot - dir1 * 12, dir1, 0); yield return null; yield return snap(shot++ + "-night-before", 0.3f); yield return Hit("night", q, dir1, 20, 0, false, true); } }
            Save.minute = 14 * 60;

            // Down a whole street with two wheels on the sidewalk.
            {
                var q = Find("city", 2, 14, 110, out dir1);
                if (q != null)
                {
                    int n0 = MyCar.PolesHit; Put(q.Foot - dir1 * 10, dir1, 25); Dash.ShotGas = 1; Time.captureDeltaTime = 1 / 60f; float slowest = 99, t = 0;
                    while (t < 4) { yield return null; t += Time.deltaTime; slowest = Mathf.Min(slowest, MyCar.Speed); }
                    Dash.ShotGas = 0; Time.captureDeltaTime = 0; Note("down the sidewalk with the gas on: " + (MyCar.PolesHit - n0) + " knocked down, slowest " + slowest.ToString("0.0") + " m/s, ends at " + MyCar.Speed.ToString("0.0"));
                    yield return snap(shot++ + "-sidewalk", 0);
                }
            }
            // Go away, and they stand again.
            int lying = Pole.Fallen.Count; MyCar.Stop();
            Put(new Vector3(-2000, 0, -2000), Vector3.forward, 0); Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 20f;
            for (float t = 0; t < 45; t += Time.deltaTime) yield return null;
            Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
            Note("gone for 45 s: " + lying + " were down, " + Pole.Fallen.Count + " still are");
            MyCar.Bumped -= onBump; MyCar.Spec = was; MyCar.Stop(); Dash.ShotGas = -1;
        }
    }
}
