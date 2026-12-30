using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "eyescrouch" (your own eyes) and "crouch" (over the shoulder): getting down, moving while you're down,
    /// hitting what the crosshair is on, Fire alone from cover, the 2x and 3x scopes, and a real fight won from behind a car.
    /// Pictures 1970-1989. Report: crouch-report.txt.
    public partial class Life
    {
        IEnumerator CrouchShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "crouch-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 30f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = CameraRig.FirstPerson;
            Foe held = null; Vector3 heldAt = default;      // somebody to shoot at who stays where they are
            void Calm() { if (held != null && held.Body != null && foes.Contains(held)) held.Body.transform.position = heldAt; Save.wanted = 0; Save.hp = 100; Save.ammo = new[] { 900, 900, 300, 900 }; }
            IEnumerator Play(float seconds) { Rig.Cam.enabled = false; for (float t = 0; t < seconds; t += Time.deltaTime) { Calm(); yield return null; } Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Empty(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !foes.Exists(f => f.Body == a) && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }
            IEnumerator Side(string name, float right, float ahead, float up, float at, float fov = 45)
            {
                Empty(9); var p = You.transform.position; var turn = Quaternion.Euler(0, Rig.Yaw, 0); float yaw = Rig.Yaw, pitch = Rig.ShoulderPitch;
                var eye = p + turn * new Vector3(right, up, ahead); Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(p + Vector3.up * at - eye)); yield return Still(name);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.3f);
            }
            // Turns the view the way a thumb would, until the crosshair is on it.
            IEnumerator Point(Func<Vector3> at)
            {
                for (int i = 0; i < 16; i++)
                {
                    var want = Quaternion.LookRotation(at() - Rig.Cam.transform.position).eulerAngles; var now = Rig.Cam.transform.eulerAngles;
                    Rig.Yaw += Mathf.DeltaAngle(now.y, want.y) * 0.8f; Rig.ShoulderPitch += Mathf.DeltaAngle(now.x, want.x) * 0.8f; Rig.Cam.enabled = false; Calm(); yield return null;
                }
                Rig.Cam.enabled = true;
            }
            IEnumerator Stand(Vector3 at, float yaw)
            {
                Hud.Stick.ShotThumb = null; firing = shotOwed = aimOn = aimHeld = crouched = false; LeaveCover(); ClearFoes(); You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 2; Rig.Snap();
                gunOut = true; knifeOut = false; mag = -1; lastShotAt = Time.time; yield return Play(1); Empty(60);
            }
            Foe Dummy(Vector3 at) { var f = SpawnFoe(0, at, 5, 100000, false); f.Think = f.NextShot = Time.time + 9999; f.Strafe = 0; held = f; heldAt = at; return f; }
            Foe Again(Foe f) { ClearFoes(); return Dummy(new Vector3(14, 0, -61.6f)); }      // back on their feet
            Vector3 Chest(Foe f) => BodyParts.Of(f.Body).Chest;
            // One tap on Fire, the way a thumb does it. How many of them land?
            IEnumerator Taps(Foe f, int n, int[] hits)
            {
                hits[0] = 0;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) { ClearFoes(); f = Dummy(heldAt); yield return Play(0.2f); }       // somebody hit goes down, so every shot gets a new one
                    yield return Point(() => Chest(f)); float hp = f.Hp; var aimed = aimPoint; bool onThem = aimOnFoe; int had = mag; reloadUntil = 0; PressFire(true); yield return Play(0.07f); PressFire(false); yield return Play(0.55f);
                    if (f.Hp < hp) hits[0]++; else Note("INFO  miss " + i + ": rounds " + had + " to " + mag + ", aimed at " + aimed + " for " + Chest(f) + ", from " + ShotStart + ", down " + crouchNow.ToString("0.00") + ", on them " + onThem);
                }
            }

            Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 11 * 60; Save.dealOn = Save.permit = true; Weather.Force = 0;
            Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.gun = 4; Save.armorKind = 2; Save.armor = Arms.Armor[2].max; AimHelp = 0; Calm();
            foreach (int g in Save.guns) PlayerPrefs.DeleteKey(GlassKey(g));
            Rig.Bounds = Town.CamBounds; var street = new Vector3(-26, 0, -62f); var hit = new int[1];
            var cars = new List<Car>(); void Park(int m, float x, float z, float yaw) => cars.Add(Car.Spawn(Town.transform, Car.Lineup[m], new Vector3(x, 0, z), yaw));

            // ---- Down, with a vest on, changing clothes on the way.
            yield return Stand(street, 90); Check("the view", Rig.Eyes == eyes, "eyes " + Rig.Eyes);
            float tall = BodyParts.Of(You.Look).Head.y, high = Rig.Cam.transform.position.y;
            Save.armor = 0; yield return Play(0.5f); Save.armor = Arms.Armor[2].max; yield return Play(0.5f);
            PressCrouch(); float jump = 0, last = Rig.Cam.transform.position.y; Rig.Cam.enabled = false;
            for (int i = 0; i < 30; i++) { Calm(); yield return null; float y = Rig.Cam.transform.position.y; jump = Mathf.Max(jump, Mathf.Abs(y - last)); last = y; }
            Rig.Cam.enabled = true; float low = BodyParts.Of(You.Look).Head.y;
            Check("a crouch gets your whole body down", tall - low > 0.35f, "head " + tall.ToString("0.00") + " to " + low.ToString("0.00")); Check("and the view with it", high - last > 0.3f, "view " + high.ToString("0.00") + " to " + last.ToString("0.00"));
            Check("the way down is smooth", jump < 0.16f, "most in one step " + (jump * 100).ToString("0") + " cm"); yield return Still("1970-crouched");
            aimOn = true; yield return Play(0.6f); yield return Still("1971-crouched-aiming"); yield return Side("1972-crouched-from-the-side", 2.4f, 0.9f, 1.1f, 0.7f); aimOn = false;

            // ---- Moving while you're down.
            foreach (bool aim in new[] { false, true })
            {
                aimOn = aim; Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * (78 * unit); yield return Play(0.4f);
                var p = You.transform.position; var v = Rig.Cam.transform.position; float least = 99, most = 0, bob = 0, y0 = v.y; int n = 45; Rig.Cam.enabled = false; float t0 = Time.time;
                for (int i = 0; i < n; i++) { Calm(); yield return null; var q = You.transform.position; float s = Flat(q - p).magnitude / Time.deltaTime; least = Mathf.Min(least, s); most = Mathf.Max(most, s); p = q; bob = Mathf.Max(bob, Mathf.Abs(Rig.Cam.transform.position.y - y0)); }
                Rig.Cam.enabled = true; Hud.Stick.ShotThumb = null; string who = aim ? "aiming" : "crouched";
                Check(who + ": walking is steady and quick enough", least > (aim ? 1.6f : 2.2f) && most < (aim ? 2.0f : 2.8f), least.ToString("0.00") + " to " + most.ToString("0.00") + " m/s"); Check(who + ": the view stays level", bob < 0.06f, (bob * 100).ToString("0.0") + " cm"); Check(who + ": still down", crouched && crouchNow > 0.9f);
                yield return Play(0.3f);
            }

            // ---- Crouched in the open: does it hit what the crosshair is on?
            foreach (int g in new[] { 0, 4 })
            {
                Save.gun = g; yield return Stand(street, 90); PressCrouch(); yield return Play(0.5f); var f = Dummy(new Vector3(-6, 0, -61.4f)); yield return Play(0.3f);
                yield return Taps(f, 6, hit); Check("crouched, Fire only, " + Arms.Guns[g].Name + " at 20 m", hit[0] >= 5, hit[0] + " of 6 hit");
                if (g == 4) { ClearFoes(); f = Dummy(heldAt); yield return Play(0.2f); yield return Point(() => Chest(f)); PressFire(true); yield return Play(0.25f); yield return Still("1973-crouched-firing"); PressFire(false); }
            }

            // ---- Scopes.
            yield return Stand(street, 90); PressCrouch(); yield return Play(0.5f); var far = Dummy(new Vector3(14, 0, -61.6f)); yield return Play(0.3f); yield return Still("1974-no-scope");
            for (int k = 2; k <= 3; k++)
            {
                NextGlass(); Check("the button goes to " + k + "x", GunGlass == k, GunGlass.ToString()); aimOn = true; yield return Play(0.8f);
                float wide = Mathf.Tan(30 * Mathf.Deg2Rad) / Mathf.Tan(Rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad); Check(k + "x really is " + k + "x, crouched", Rig.Eyes && Mathf.Abs(wide - k) < 0.1f, wide.ToString("0.00") + "x, through " + CameraRig.Through.ToString("0.00"));
                yield return Taps(far, 6, hit); Check(k + "x, crouched, at 40 m", hit[0] >= 5, hit[0] + " of 6 hit"); far = Again(far); yield return Play(0.2f); yield return Point(() => Chest(far)); Check("the glass knows who it's on", aimOnFoe); yield return Still("197" + (3 + k) + "-scope-" + k + "x");
                aimOn = false; yield return Play(0.5f); Check(k + "x lets go", Rig.Eyes == eyes && CameraRig.Through == 0 && Rig.Zoom == 1); if (k == 2) { yield return Side("1977-scope-on-the-gun", 1.2f, 0.7f, 1.2f, 1.0f, 35); far = Again(far); yield return Play(0.3f); }
            }
            NextGlass(); Check("and back to plain sights", GunGlass == 1);
            Save.gun = 0; NextGlass(); yield return Play(0.5f); aimOn = true; yield return Play(0.8f); Check("a pistol takes one too", Scoped && Rig.Zoom == 2); aimOn = false; GunGlass = 1; Save.gun = 4;

            // ---- Behind a car: Fire alone, then a scope.
            Park(0, -20, -60.2f, 0); Park(Mathf.Min(5, Car.Lineup.Length - 1), -8, -60.2f, 0); yield return Stand(new Vector3(-22.2f, 0, -60.2f), 90); yield return Play(0.6f);
            PressCover(); yield return Play(1); Check("Cover puts you behind the car", inCover && cover.Car != null, "in cover " + inCover);
            if (inCover)
            {
                var f = Dummy(new Vector3(0, 0, -65.4f)); yield return Play(0.4f); Check("all the way down behind it", crouchNow > 1, crouchNow.ToString("0.00")); yield return Still("1978-in-cover");
                yield return Taps(f, 6, hit); Check("in cover, Fire only, at 22 m", hit[0] >= 5, hit[0] + " of 6 hit"); f = Dummy(heldAt); yield return Play(0.2f); yield return Point(() => Chest(f)); PressFire(true); yield return Play(0.3f); yield return Still("1979-cover-firing"); yield return Side("1980-cover-firing-from-the-side", 2.6f, 0.4f, 1.6f, 0.9f); PressFire(false);
                yield return Play(1.6f); Check("back down after", crouchNow > 1 && !Aiming, crouchNow.ToString("0.00"));
                ClearFoes(); f = Dummy(new Vector3(0, 0, -65.4f)); GunGlass = 3; aimOn = true; yield return Play(0.8f); yield return Taps(f, 6, hit); Check("in cover, 3x", hit[0] >= 5, hit[0] + " of 6 hit"); ClearFoes(); f = Dummy(heldAt); yield return Play(0.2f); yield return Point(() => BodyParts.Of(f.Body).Head); yield return Still("1981-cover-3x"); aimOn = false; GunGlass = 1; yield return Play(1);
                float k0 = coverK; Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.right * (78 * unit); yield return Play(0.6f); Check("sliding along it", !inCover || Mathf.Abs(coverK - k0) > 0.6f, (coverK - k0).ToString("0.0") + " m");
                yield return Play(2.4f); Hud.Stick.ShotThumb = null; Check("past its end you carry on, still crouched", !inCover && crouched, "in cover " + inCover + ", crouched " + crouched);
            }

            // ---- The same car, crouched beside it without taking cover: you come up just enough.
            yield return Stand(new Vector3(-21.8f, 0, -60.2f), 90); PressCrouch(); yield return Play(0.6f);
            { var f = Dummy(new Vector3(-12, 0, -61.6f)); yield return Play(0.4f); yield return Taps(f, 6, hit); Check("crouched beside a car, no cover button", hit[0] >= 5, hit[0] + " of 6 hit, down " + crouchNow.ToString("0.00")); yield return Play(1); Check("and down again", crouchNow > 0.9f, crouchNow.ToString("0.00")); }

            // ---- A real fight: four of them shooting back, you behind the car with a 2x.
            yield return Stand(new Vector3(-22.2f, 0, -60.2f), 90); PressCover(); yield return Play(0.8f); GunGlass = 2; float hurt = 0; Save.armor = 0;
            for (int i = 0; i < 4; i++) { var f = SpawnFoe(0, new Vector3(-2 + i * 3, 0, i % 2 == 0 ? -58.8f : -64.4f), 5, 60, false); f.Think = Time.time + i * 0.1f; }
            Rig.Cam.enabled = false; float from = Time.time; bool shown = false; int downs = 0;
            while (Time.time - from < 60 && foes.Exists(f => f.Active))
            {
                Save.hp = 100; yield return null; hurt += 100 - Save.hp; Foe best = null; float d = 1e9f;
                foreach (var f in foes) { if (!f.Active || !FightMap.Clear(You.transform.position + Vector3.up * 1.5f, BodyParts.Of(f.Body).Head)) continue; float e = Flat(f.Pos - You.transform.position).sqrMagnitude; if (e < d) { d = e; best = f; } }
                if (best == null || reloadUntil > 0) { aimOn = false; continue; }
                aimOn = true; for (int i = 0; i < 10 && best.Active; i++) { var b = BodyParts.Of(best.Body); var goal = FightMap.Clear(ShotStart, b.Chest) ? b.Chest : b.Head; var want = Quaternion.LookRotation(goal - Rig.Cam.transform.position).eulerAngles; var now = Rig.Cam.transform.eulerAngles; Rig.Yaw += Mathf.DeltaAngle(now.y, want.y) * 0.7f; Rig.ShoulderPitch += Mathf.DeltaAngle(now.x, want.x) * 0.7f; Save.hp = 100; yield return null; hurt += 100 - Save.hp; }
                if (!shown) { shown = true; Rig.Cam.enabled = true; yield return Still("1982-picking-them-off"); Rig.Cam.enabled = false; }
                firing = true; for (int i = 0; i < 6; i++) { Save.hp = 100; yield return null; hurt += 100 - Save.hp; } firing = false;
            }
            Rig.Cam.enabled = true; downs = 4 - foes.FindAll(f => f.Active).Count; Check("a fight from cover with a 2x is winnable", downs == 4, downs + " of 4 down in " + (Time.time - from).ToString("0") + " s, " + hurt.ToString("0") + " health lost without a vest"); yield return Still("1983-after");

            firing = aimOn = gunOut = false; ClearFoes(); LeaveCover(); crouched = false; foreach (var c in cars) if (c != null) Destroy(c.gameObject); GunGlass = 1; Save.wanted = 0; yield return Play(1); Check("put away clean", !Rig.Gun && Rig.Zoom == 1 && !Rig.Glass);
            Time.captureDeltaTime = 0; Check("no errors", errors.Count == 0, errors.Count + "\n" + string.Join("\n", errors)); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook;
        }
    }
}
