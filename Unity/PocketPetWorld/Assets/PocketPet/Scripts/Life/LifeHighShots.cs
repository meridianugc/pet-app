using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "high" (pictures 4300-4399): the bong by the couch from reaching for it to putting it back, what being high
    /// looks like after, a beer out of the fridge, and one, two and four drinks on your feet. Report: high-report.txt.
    public partial class Life
    {
        IEnumerator HighShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "high-report.txt"), log.ToString()); }
            int bad = 0; void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + way * (85 * unit);
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            // Only the pictures are drawn: a test machine takes about a second over each one, and there are thousands of steps between them.
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.enabled = true; yield return null; yield return null; yield return snap(name, 0.1f); Rig.Cam.enabled = false; Time.timeScale = 1; }
            IEnumerator Until(Func<bool> done, int most) { for (int i = 0; i < most && !done(); i++) yield return null; }
            IEnumerator Stand(Vector3 at, float yaw, float look) { You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 8; Rig.Snap(); yield return Frames(6); Rig.Yaw = look; Rig.Snap(); yield return Frames(6); }
            // A picture of you from the front, wherever you are.
            IEnumerator Front(string name, float far = 2.1f, float high = 1.25f, float fov = 42, float round = 0)
            {
                var c = Rig.Cam; var was = Rig.Mode; float f = c.fieldOfView, n = c.nearClipPlane; Rig.Mode = CameraRig.View.Scope; var mid = You.transform.position + Vector3.up * (high * 0.78f); var from = mid + Quaternion.Euler(0, round, 0) * You.transform.forward * far + Vector3.up * high * 0.16f;
                c.nearClipPlane = 0.05f; c.fieldOfView = fov; c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(mid - from)); yield return Still(name); c.fieldOfView = f; c.nearClipPlane = n; Rig.Mode = was;
            }

            // The face itself, from wherever it's turned to.
            IEnumerator Close(string name)
            {
                Transform top = null; foreach (var t in You.Look.Body.GetComponentsInChildren<Transform>()) if (t.name == "Head") top = t; if (top == null) yield break;
                var c = Rig.Cam; var was = Rig.Mode; float f = c.fieldOfView, n = c.nearClipPlane; Rig.Mode = CameraRig.View.Scope; var mid = top.position + Vector3.up * 0.02f; var from = mid + You.Look.FaceTurn(top) * new Vector3(0.10f, 0.02f, 0.62f); c.nearClipPlane = 0.05f; c.fieldOfView = 30; c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(mid - from)); yield return Still(name); c.fieldOfView = f; c.nearClipPlane = n; Rig.Mode = was;
            }

            Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; Save.minute = 13 * 60; Save.money = 5000; Save.wanted = 0; for (int i = 0; i < 6; i++) Save.needs[i] = 85; SetSpeed(1); Save.buzz = Save.high = 0;
            var sofa = Home.Things.Find(x => x.Id == "sofa"); var fridge = Home.Things.Find(x => x.Id == "fridge"); You.Grid = null;

            // ---------- The bong ----------
            yield return Stand(sofa.Stand + new Vector3(0.35f, 0, 0.55f), 190, 190); yield return Frames(40); Check("the bong is out beside the couch", bongSet != null && bongSet.Table != null);
            if (bongSet != null) { var t = bongSet.Table.position; Note("INFO  couch seat " + sofa.Seat + ", table " + t); var c = Rig.Cam; Rig.Mode = CameraRig.View.Scope; var at = t + Vector3.up * 0.64f; var from = at + new Vector3(0.38f, 0.20f, 0.52f); c.nearClipPlane = 0.05f; c.fieldOfView = 38; c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); yield return Still("4300-on-the-table"); Rig.Mode = CameraRig.View.Overview; Rig.Snap(); yield return Frames(5); }
            yield return Still("4301-walking-up"); var bong = bongSet.Table.GetComponent<Thing>(); Check("it can be reached", CanTouch(bong)); Note("INFO  the big button says: " + (offer == null ? "nothing" : offer.Say));
            reachNow = bong; offer = WhatNow(); offer.Key = ""; DrawMain(); Check("one press, no list", offer.Say.StartsWith("Smoke"), offer.Say); Check("nothing lies over the button", ThumbBlocked(mainImg) == null, ThumbBlocked(mainImg) ?? ""); offer.Tap?.Invoke();
            var scene = BongScene.For(You.Look); yield return Until(() => scene.On, 90); Check("it starts", scene.On); float worst = 0, worstAt = 0;
            foreach (float when in new[] { 0.5f, 1.0f, 1.5f, 1.9f, 2.2f, 2.7f, 3.5f, 4.2f, 5.0f, 5.5f, 6.1f, 6.95f, 7.6f, 8.2f, 8.8f, 9.6f, 10.6f, 11.2f, 12.1f, 13.1f, 13.7f, 14.3f, 14.9f, 15.6f, 16.1f, 16.4f, 16.7f, 17.0f, 17.3f })
            {
                for (int i = 0; i < 200 && scene.On && scene.At < when; i++) { yield return null; if (scene.At > 1.1f && scene.At < 17 && scene.ShortBy > worst) { worst = scene.ShortBy; worstAt = scene.At; } }
                if (scene.On) Note("INFO  at " + scene.At.ToString("0.0") + " s: the clip slumps " + scene.Slump.ToString("0") + ", leans " + scene.Leaning.ToString("0") + " degrees, hands " + (scene.ShortBy * 100).ToString("0.0") + " cm off"); if (scene.On) yield return Still("43" + (when * 10).ToString("000").PadLeft(3, '0').Insert(0, "b-"));
            }
            Check("the hands reach what they hold all through", worst < 0.05f, (worst * 100).ToString("0.0") + " cm short at worst, at " + worstAt.ToString("0.0") + " s"); yield return Until(() => !scene.On, 200); Check("it ends by itself", !scene.On); yield return Until(() => You.Current == null, 90);
            Check("high now", Save.high > 0.5f, Save.high.ToString("0.00")); Check("everything is back on the table", (bongSet.Bong.position - bongSet.Table.TransformPoint(bongSet.BongAt)).magnitude < 0.01f); Check("the view is yours again", Rig.Mode == CameraRig.View.Overview);
            yield return Frames(120); yield return Still("4350-high-from-behind"); yield return Front("4351-high-front"); yield return Close("4352-high-face");

            // Called off half way: nothing stays in your hands.
            Save.high = 0.4f; yield return Stand(sofa.Stand + new Vector3(0, 0, 0.5f), 180, 180); You.Use(bong, bong.Acts[0]); yield return Until(() => scene.On && scene.At > 5, 400); You.Cancel(0); yield return Until(() => !scene.On && You.Current == null, 120);
            Check("stopped half way: it's all put back", !scene.On && (bongSet.Jar.position - bongSet.Table.TransformPoint(bongSet.JarAt)).magnitude < 0.01f && Rig.Mode == CameraRig.View.Overview); Check("and you're no higher", Save.high < 0.45f);

            // Through your own eyes: the view steps out for it and comes back.
            CameraRig.Touring = false; Save.high = 0; yield return Stand(sofa.Stand + new Vector3(0, 0, 0.5f), 180, 180); yield return Frames(20); Check("own eyes before", Rig.Eyes); You.Use(bong, bong.Acts[0]); yield return Until(() => scene.On && scene.At > 9, 500); Check("seen from outside while smoking", !Rig.Eyes); yield return Until(() => !scene.On && You.Current == null, 500);
            yield return Frames(60); Check("still from outside just after", !Rig.Eyes); yield return Until(() => Rig.Eyes, 300); Check("own eyes again after", Rig.Eyes); yield return Frames(60); yield return Still("4360-high-own-eyes"); CameraRig.Touring = true;

            // ---------- Drinks ----------
            Save.high = 0; CameraRig.High = 0; Save.buzz = 0; yield return Stand(fridge.Stand, fridge.Face, fridge.Face + 140); You.Use(fridge, fridge.Get("Crack open a beer")); yield return Until(() => You.Hands.Now == PocketPet.Gesture.Kind.Drink, 120); Check("the hand drinks", You.Hands.Now == PocketPet.Gesture.Kind.Drink); yield return Frames(12); yield return Front("4370-beer-up", 1.3f, 1.75f, 40, 150); yield return Frames(28); yield return Front("4371-beer-drink", 1.3f, 1.75f, 40, 115); yield return Until(() => You.Current == null, 200);
            Check("one drink shows", Woozy > 0.38f, Woozy.ToString("0.00")); Save.buzz = 0; yield return Stand(fridge.Stand, fridge.Face, fridge.Face + 140); You.Use(fridge, fridge.Get("Pour a whiskey")); yield return Until(() => You.Hands.Now == PocketPet.Gesture.Kind.Drink, 120); yield return Frames(42); yield return Front("4372-whiskey-drink", 1.3f, 1.75f, 40, 115); yield return Until(() => You.Current == null, 200);

            // ---------- On your feet: one, two and four drinks ----------
            var street = new Vector3(5.5f, 0, -10.5f);
            foreach (var (n, name) in new[] { (0f, "sober"), (1f, "one"), (2f, "two"), (4f, "four") })
            {
                Save.buzz = n; CameraRig.Woozy = n == 0 ? 0 : Woozy; yield return Stand(street, 90, 90); float roll = 0, off = 0; var body = Wobble.On(You.Look); int fell = body.Stumbles; var line = You.transform.position;
                for (int i = 0; i < 260; i++) { Save.buzz = n; Hud.Stick.ShotThumb = null; yield return null; roll = Mathf.Max(roll, Mathf.Abs(body.Lean)); if (n == 4 && (i == 40 || i == 75 || i == 110)) yield return Front("438" + i / 35 + "-four-standing", 3.0f, 1.25f); }
                float moved = Flat(You.transform.position - line).magnitude; int stood = body.Stumbles - fell; yield return Stand(street, 90, 90); line = You.transform.position; int snaps = 0; bool caught = false;
                for (int i = 0; i < 210; i++)
                {
                    Save.buzz = n; Push(new Vector2(0, 0.62f)); yield return null; off = Mathf.Max(off, Mathf.Abs(You.transform.position.z - line.z)); roll = Mathf.Max(roll, Mathf.Abs(body.Lean));
                    if (n > 1 && (i == 60 || i == 130)) yield return Front("439" + (n == 2 ? 0 : 2) + snaps++ + "-" + name + "-walking", 3.2f, 1.25f, 42, 25); if (n == 4 && !caught && body.Stumble > 0.85f) { caught = true; yield return Front("4399-caught-stumbling", 3.2f, 1.25f, 42, 25); yield return Still("4398-stumbling-from-behind"); }
                }
                Hud.Stick.ShotThumb = null; Note("INFO  " + name + ": leans " + roll.ToString("0") + " degrees, " + stood + " stumbles in 9 s standing (moved " + moved.ToString("0.0") + " m), " + off.ToString("0.0") + " m off a straight line in 7 s");
                if (n == 0) Check("sober: straight and steady", roll < 0.5f && off < 0.1f); if (n == 4) Check("four drinks: you can't walk straight", roll > 9 && off > 0.5f && stood > 0);
            }
            CameraRig.Touring = false; Save.buzz = 4; yield return Stand(street, 90, 90); yield return Frames(50); yield return Still("4397-drunk-own-eyes"); CameraRig.Touring = true;
            Save.buzz = Save.high = 0; yield return Frames(200); Check("it all wears off", CameraRig.Woozy < 0.01f && CameraRig.High < 0.01f);
            Rig.Cam.enabled = true; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
