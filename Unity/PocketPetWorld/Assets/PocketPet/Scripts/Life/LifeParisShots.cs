using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// What only Paris has, for the "europaris" tour: up the tower by the stairs and both lifts, through the bones from one
    /// stair to the other, a look round the gallery, and a painting out of it at night.
    public partial class Life
    {
        IEnumerator ParisShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at)
        {
            Vector3 tower = Paris.LiftAt(1, 0), b = Vector3.up * Paris.Bones;
            yield return look("tower-under", tower + new Vector3(2, 1.7f, -30), tower + new Vector3(0, 40, 4), 88, 13); yield return look("tower-leg", tower + new Vector3(-40, 1.7f, -24), tower + new Vector3(-40, 12, -44), 80, 13); yield return look("tower-first", tower + new Vector3(-14.5f, Paris.Deck1 + 1.7f, 14), tower + new Vector3(6, Paris.Deck1 + 2, -24), 80, 13); yield return look("tower-first-view", tower + new Vector3(30, Paris.Deck1 + 1.7f, 31), tower + new Vector3(300, 0, 160), 74, 13);
            yield return look("tower-second", tower + new Vector3(-5, Paris.Deck2 + 1.7f, -14), tower + new Vector3(12, Paris.Deck2 + 1, 12), 82, 13); yield return look("tower-top", tower + new Vector3(4.6f, Paris.Deck3 + 1.7f, 5), tower + new Vector3(420, 0, 330), 74, 16.6f); yield return look("tower-top-floor", tower + new Vector3(5, Paris.Deck3 + 1.7f, -5), tower + new Vector3(-2, Paris.Deck3 + 1.4f, 1), 84, 13); yield return look("tower-night", tower + new Vector3(110, 1.7f, 140), tower + new Vector3(0, 110, 0), 86, 21.6f);
            yield return look("bones-stair", at(100, 0, -366) + Vector3.up * 1.7f, at(100, 0, -400) + b * 0.8f, 78, 13); yield return look("bones-stair-down", at(100, 0, -390) + Vector3.up * 1.7f, at(100, 0, -410) + Vector3.up * -2, 80, 13); var o = at(0, 0, 0); Vector3 B(float x, float z) => o + new Vector3(x, Paris.Bones + 1.7f, z); yield return look("bones-passage", B(98, -444), B(60, -444), 78, 13); yield return look("bones-chapel", B(64, -449), B(52, -440), 86, 13); yield return look("bones-secret", B(57, -474.5f), B(55, -482), 84, 13);
            var g = Paris.Gallery; Vector3 G(float x, float z) => new Vector3(g.xMin + x, 1.7f, g.yMin + z); yield return look("gallery-door", Paris.GalleryDoor + new Vector3(0, 1.7f, 12), Paris.GalleryDoor + new Vector3(0, 4, -6), 76, 13); yield return look("gallery", G(12, 6), G(80, 10), 82, 13); yield return look("gallery-lady", G(128, 10), G(142, 10), 60, 13); int i = 0; foreach (var p in Paris.Paintings) { if (i++ % 2 == 0) { var back = Quaternion.Euler(0, p.Yaw, 0) * Vector3.back; yield return look("painting-" + i, p.At + back * 4.5f - Vector3.up * 1.2f, p.At, 56, 13); } }

            // On foot from here on.
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } Hud.Root.gameObject.SetActive(true); float unit = Hud.Canvas.scaleFactor; float step = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 15f; Rig.Cam.enabled = false; var thumb = new Vector2(150, 150) * unit;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 13 * 60; SetSpeed(1); IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.ShoulderPitch = 4; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            var way = Rooftops.Climbs.FindAll(c => c.Next != null || c.Prev != null); test("the tower's stairs are there (" + way.Count + " ends)", way.Count == 4);
            foreach (var first in way) if (first.Next != null && (first.Low == null || first.Low == Paris.Platforms[0]))
            {
                float y = first.Low?.Y ?? 0; yield return Stand(first.Foot, first.Yaw); if (first.Low != null) { Rooftops.On = first.Low; You.transform.position = upLast = first.Foot; } yield return null; GetOn(first, true); float t = 0; while (OnLadder && t < 120) { t += Time.deltaTime; yield return null; } var want = first.Low == null ? Paris.Platforms[0] : Paris.Platforms[1]; test($"up the stairs from {y:0} m to {You.transform.position.y:0} m in {t:0} s", Rooftops.On == want && want.Open(You.transform.position));
            }
            for (int which = 0; which < 2; which++) for (int up = 1; up >= 0; up--)
            {
                if (towerLifts == null) { test("the lifts are there", false); break; }
                var l = towerLifts[which]; var gate = Paris.LiftOut(which, up == 0); yield return Stand(new Vector3(gate.x, 0, gate.z), 0); Rooftops.On = up == 0 ? Paris.Platforms[which + 1] : which == 1 ? Paris.Platforms[1] : null; You.transform.position = upLast = gate; l.Armed = true; float t = 0; while (Mathf.Abs(l.Y - (up == 0 ? l.High : l.Low)) > 0.01f && t < 40) { t += Time.deltaTime; yield return null; }
                Go(l, You.transform.position, Paris.LiftAt(which, l.Y), false); t = 0; bool rode = false; while (t < 60) { t += Time.deltaTime; rode |= l.Riding; if (rode && !l.Riding && l.Glide < 0) break; yield return null; } float goal = Paris.LiftOut(which, up == 1).y; test($"lift {which + 1} {(up == 1 ? "up" : "down")} to {You.transform.position.y:0} m in {t:0} s", rode && Mathf.Abs(You.transform.position.y - goal) < 0.1f && (Rooftops.On == null ? Town.Walkable(You.transform.position) : Rooftops.On.Open(You.transform.position)));
            }
            Rooftops.On = null; yield return Stand(at(100, 0, -368), 180); foreach (var (x, z) in new[] { (100f, -378f), (100, -404), (100, -443), (60, -444), (56, -451), (56, -476), (56, -451), (52, -444), (12, -444), (12, -404), (12, -370) }) { var to = new Vector3(o.x + x, 0, o.z + z); float t = 0; while (Flat(You.transform.position - to).magnitude > 0.6f && t < 40) { Rig.Yaw = Quaternion.LookRotation(Flat(to - You.transform.position)).eulerAngles.y; if (t == 0) { Hud.Stick.ShotThumb = thumb; yield return null; yield return null; } Hud.Stick.ShotThumb = thumb + Vector2.up * 90 * unit; t += Time.deltaTime; yield return null; } Hud.Stick.ShotThumb = null; yield return null; test($"through the bones: {x:0},{z:0}", t < 40); if (t >= 40) break; }
            // A picture at night: past the guards or not, the buyer pays once you're far enough away.
            Save.minute = 22 * 60; Save.artGone.Clear(); yield return Stand(Paris.GalleryDoor + new Vector3(0, 0, 4), 180); yield return Play(1); test("the guards are out (" + artGuards.Count + ")", artGuards.Count == 4 && artBeams.Count == 5); int cash = Save.dirty; var prize = Paris.Paintings[3]; TakeArt(prize); test("off the wall", artLoot.Count == 1 && !prize.Go.activeSelf); ArtAlarm("Test."); yield return Play(0.5f); test("the alarm goes", artAlarm); yield return Stand(Paris.GalleryDoor + new Vector3(0, 0, 175), 0); yield return Play(0.5f); test("paid " + (Save.dirty - cash), Save.dirty - cash == ArtPay(prize) && ArtGone(prize));
            yield return Stand(Paris.GalleryDoor + new Vector3(0, 0, 4), 180); yield return Play(1); TakeArt(Paris.Paintings[10]); test("the lady sets it off", artAlarm); float w8 = 0; while (artLoot.Count > 0 && w8 < 40) { w8 += Time.deltaTime; yield return null; } test($"caught after {w8:0} s standing still, and she's back", artLoot.Count == 0 && Paris.Paintings[10].Go.activeSelf); Save.artGone.Clear(); Save.minute = 13 * 60; You.ResetAll(); Rig.Cam.enabled = true; Time.captureDeltaTime = step;
        }
    }
}
