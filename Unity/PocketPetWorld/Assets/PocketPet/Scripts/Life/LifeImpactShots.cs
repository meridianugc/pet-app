using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "impact" (pictures 3380-3395, film.mjpg): a heavy hit knocks somebody down and they get up again, a leg shot at
    /// a run trips them, near misses send street crews to the ground but not SWAT. Report: impact-report.txt.
    public partial class Life
    {
        IEnumerator ImpactShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "impact-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            void Hold() { if (gunOut) lastShotAt = Time.time; Save.wanted = 0; Save.hp = 100; copClock = cruiserClock = 99; }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0); Time.timeScale = 1; }
            string film = Path.Combine(folder, "film.mjpg"); var rt = new RenderTexture(960, 440, 24) { antiAliasing = PictureLooks }; var tex = new Texture2D(960, 440, TextureFormat.RGB24, false);
            void Frame()
            {
                var was = Rig.Cam.targetTexture; Rig.Cam.targetTexture = rt; Rig.Cam.Render(); Rig.Cam.targetTexture = was;
                var keep = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 440), 0, 0); tex.Apply(); RenderTexture.active = keep;
                using var s = new FileStream(film, FileMode.Append); var b = tex.EncodeToJPG(88); s.Write(b, 0, b.Length);
            }
            IEnumerator Play(float secs, bool filmed = false) { float end = Time.time + secs; while (Time.time < end) { Hold(); yield return null; if (filmed) Frame(); } }

            Time.captureDeltaTime = 1 / 20f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            int rifle = GunKey("ak47"); Save.day = 10; Save.minute = 15 * 60; Save.dealOn = true; Save.permit = true; Save.guns = new List<int> { 0, rifle }; Save.gun = rifle; Save.ammo = new[] { 900, 900, 300, 900 };
            CameraRig.ThirdPerson = true; Rig.Bounds = Town.CamBounds; AimHelp = 0;
            var street = new Vector3(-26, 0, -62); You.Place(street, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap(); gunOut = true; yield return Play(3);

            Foe One(float away, Manner style, float side = 0) { var f = SpawnFoe(0, street + new Vector3(away, 0, side), rifle, 400, false); f.Style = style; f.Story = true; f.Engaged = Time.time; f.NextShot = Time.time + 3; f.Body.transform.rotation = Quaternion.Euler(0, -90, 0); return f; }
            void Blow(Foe f, BodyParts.Part part, float dmg, float power) { var b = BodyParts.Of(f.Body); var at = part == BodyParts.Part.Leg ? f.Pos + Vector3.up * 0.5f : b.Chest; lastShotFrom = YouAt + Vector3.up * 1.4f; lastShotPower = power; hitSide = 1; HitFoe(f, dmg, at, part); }
            float HeadUp(Foe f) => BodyParts.Of(f.Body).Head.y - f.Pos.y;
            // Watches one of them from the side: how low the head gets, and when they're standing again.
            IEnumerator Watch(Foe f, string name, float picture, float secs, Action<float, float, Vector3> tell)
            {
                float low = 9, upAt = -1, start = Time.time; var from = f.Pos; bool shot = false; Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = 45; Rig.Cam.transform.position = f.Pos + new Vector3(-1, 1.5f, -4.2f); Rig.Cam.transform.LookAt(f.Pos + Vector3.up * 0.7f);
                while (Time.time - start < secs && f.Active)
                {
                    Hold(); yield return null; Frame(); float t = Time.time - start, h = HeadUp(f); if (h < low) low = h; if (low < 0.7f && upAt < 0 && h > 1.3f) upAt = t;
                    if (!shot && t > picture) { shot = true; yield return Still(name); }
                }
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; tell(low, upAt, f.Body != null ? f.Pos - from : Vector3.zero);
            }

            var a = One(7, Manner.Street); yield return Play(0.6f); int was = knocks; Blow(a, BodyParts.Part.Chest, 60, 2);
            yield return Watch(a, "3380-knocked-down", 1.1f, 6, (low, up, went) => { Check("a heavy hit up close knocks them down", knocks == was + 1 && low < 0.6f, "head down to " + low.ToString("0.00") + " m, pushed " + went.magnitude.ToString("0.0") + " m"); Check("and they get up again", up > 0 && up < 5, up.ToString("0.0") + " s"); });
            ClearFoes(); yield return Play(0.3f);

            var swat = One(7, Manner.Swat); yield return Play(0.6f); was = knocks; Blow(swat, BodyParts.Part.Chest, 60, 2); yield return Play(0.5f); Check("SWAT stays standing after the same hit", knocks == was && HeadUp(swat) > 1, "head at " + HeadUp(swat).ToString("0.00") + " m"); ClearFoes(); yield return Play(0.3f);

            // Running, and shot in the leg.
            var r = One(24, Manner.Street); float t0 = Time.time; while (Time.time - t0 < 6 && r.Body.Going.magnitude < 2.7f) { Hold(); r.HasHide = false; r.Dash = true; r.StrafeFlip = Time.time + 1; r.NextFloor = 0; yield return null; }
            was = trips; float pace = r.Body.Going.magnitude; Blow(r, BodyParts.Part.Leg, 20, 1); yield return Watch(r, "3382-tripped", 0.7f, 5, (low, up, went) => Check("a leg shot at a run trips them", trips == was + 1 && low < 0.7f, "running " + pace.ToString("0.0") + " m/s, head down to " + low.ToString("0.00") + " m")); ClearFoes(); yield return Play(0.3f);

            // Real bullets past their ears, in the open.
            foreach (var (style, name, falls) in new[] { (Manner.Street, "street", true), (Manner.Swat, "swat", false) })
            {
                var f = One(16, style); yield return Play(0.5f); was = dives; float most = 0, low = 9; int none = -1; var gun = Arms.Guns[rifle]; bool shot = false; float begun = Time.time, next = 0;
                while (Time.time - begun < 4)
                {
                    Hold(); f.HasHide = f.Rush = false; f.Think = Time.time + 1;
                    if (Time.time > next) { next = Time.time + 0.14f; var from = YouAt + Vector3.up * 1.4f; var past = f.Pos + Vector3.up * (HeadUp(f) * 0.6f) + Vector3.Cross(Vector3.up, Flat(f.Pos - from).normalized) * 0.75f; struck.Clear(); Fly(from, (past - from).normalized, gun, 10, null, null, null, false, ref none); }
                    yield return null; Frame(); most = Mathf.Max(most, f.Fright); low = Mathf.Min(low, HeadUp(f)); if (!shot && f.Floor == 2) { shot = true; yield return Still("3384-flat-" + name); }
                }
                Check(name + (falls ? ": near misses put them on the ground" : ": near misses don't"), dives > was == falls, "fright up to " + most.ToString("0.00") + ", head down to " + low.ToString("0.00") + " m, hit " + struck.Count); ClearFoes(); yield return Play(0.3f);
            }

            // Killed while lying there: no standing up first.
            var k = One(7, Manner.Street); yield return Play(0.5f); Blow(k, BodyParts.Part.Chest, 60, 2); yield return Play(1.2f); k.Hp = 1; Blow(k, BodyParts.Part.Head, 50, 1); float top = 0; for (float t = 0; t < 1.5f; t += Time.deltaTime) { Hold(); yield return null; Frame(); if (k.Body != null) top = Mathf.Max(top, HeadUp(k)); }
            Check("shot on the ground, they stay there", k.Down && top < 0.9f, "head up to " + top.ToString("0.00") + " m"); ClearFoes();

            // Your own gun: the same climb every time, and the view comes back.
            var held = Arms.Guns[rifle]; yield return Play(1); string Run() { var s = new StringBuilder(); for (int n = 0; n < 12; n++) s.Append(Pattern(rifle, n, 0).side.ToString("0.0")).Append(' '); return s.ToString(); }
            Check("each gun kicks its own way", Pattern(rifle, 5, 0).side != Pattern(rifle + 1, 5, 0).side, Run());
            Rig.ShoulderPitch = 2; Rig.Snap(); yield return Play(0.5f); aimHeld = true; yield return Play(0.6f); float aimed = Rig.ShoulderPitch, yaw0 = Rig.Yaw; bool first = FirstShot(held);
            for (int n = 0; n < 10; n++) { FireShot(held, rifle); yield return Play(0.1f); } float risen = aimed - Rig.ShoulderPitch; bool second = FirstShot(held); yield return Play(1.5f); float left0 = aimed - Rig.ShoulderPitch, aside = Mathf.DeltaAngle(yaw0, Rig.Yaw); aimHeld = aimOn = false;
            Check("the first shot is the clean one", first && !second, first + ", then " + second); Check("a burst climbs", risen > 0.5f, risen.ToString("0.0") + " degrees"); Check("and the view settles back", Mathf.Abs(left0) < risen * 0.35f && Mathf.Abs(aside) < 1, left0.ToString("0.00") + " up, " + aside.ToString("0.00") + " aside left");

            // And a fight, to see it all together.
            for (int i = 0; i < 5; i++) One(13 + i * 2.5f, Manner.Street, (i % 2 * 2 - 1) * 2); knocks = trips = dives = 0; Rig.ShoulderFrom(90); Rig.Snap(); float from0 = Time.time, shoot = 0;
            while (Time.time - from0 < 20 && foes.Exists(f => f.Active))
            {
                Hold(); var goal = foes.Find(f => f.Active); if (goal != null && Time.time > shoot) { shoot = Time.time + 0.3f; var from = YouAt + Vector3.up * 1.4f; int none = -1; struck.Clear(); lastShotFrom = from; lastShotPower = GorePower(Arms.Guns[rifle]); Fly(from, Stray((BodyParts.Of(goal.Body).Chest - from).normalized, 2.2f), Arms.Guns[rifle], Arms.Guns[rifle].Damage, null, null, null, true, ref none); foreach (var s in new List<KeyValuePair<Foe, (float dmg, Vector3 at, BodyParts.Part part, int side)>>(struck)) { if (!foes.Contains(s.Key)) continue; HitFoe(s.Key, s.Value.dmg, s.Value.at, s.Value.part); } }
                yield return null; Frame();
            }
            Note("FIGHT " + knocks + " knocked down, " + trips + " tripped, " + dives + " went flat, " + foes.FindAll(f => f.Active).Count + " of 5 still up after " + (Time.time - from0).ToString("0") + " s");
            Check("no errors", errors.Count == 0, errors.Count == 0 ? "none" : string.Join("\n", errors));
            Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; ClearFoes(); Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
