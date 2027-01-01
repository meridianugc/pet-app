using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// What only the Alps have, for the "eurochamonix" tour: the cable car both ways, the glass floor, and both runs skied.
    public partial class Life
    {
        IEnumerator AlpsShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            var o = Chamonix.CabinDoor(false) - new Vector3(-60, 0, -265.4f); Vector3 T(float x, float y, float z) => o + new Vector3(x, Chamonix.TopY + y, z);
            yield return look("village", at(3, 1.7f, -30), at(-10, 24, -300), 78, 13); yield return look("market", at(-92, 1.7f, -104), at(-60, 3, -100), 78, 17.2f); yield return look("river", at(-14, 1.7f, 50), at(-90, 0, 58), 76, 13); yield return look("mountain-air", at(120, 110, 60), at(-60, 170, -860), 62, 10); yield return look("valley-air", at(560, 70, -300), at(0, 0, 0), 62, 16.6f); yield return look("village-night", at(-52, 40, -250), at(0, 0, 40), 66, 20.5f);
            yield return look("cable-station", at(-44, 1.7f, -248), at(-60, 8, -270), 78, 13); yield return look("cable-up", at(-60, 1.7f, -258), at(-60, 60, -400), 70, 13); yield return look("summit-air", T(30, 20, -800), T(-60, 0, -880), 62, 10); yield return look("summit-deck", T(-44, 1.7f, -867), T(-66, 2, -888), 80, 13); yield return look("summit-valley", T(-50, 1.7f, -867), T(-20, -372, -200), 74, 13); yield return look("glass-floor", T(-79, 1.7f, -886), T(-81, -6, -889), 84, 13); yield return look("glass-side", T(-100, 2, -876), T(-80, 1, -888), 70, 13);
            yield return look("glacier", at(-400, 3, -350), at(-470, 60, -600), 74, 13); yield return look("piste", at(86, 2, -830), at(40, -60, -640), 74, 13); yield return look("piste-end", at(118, 1.7f, -306), at(90, 14, -380), 76, 13); yield return look("chalets", at(430, 1.7f, -70), at(500, 5, -150), 76, 13); yield return look("chalets-night", at(430, 1.7f, -70), at(500, 5, -150), 76, 20.5f);

            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 11 * 60; SetSpeed(1); You.ResetAll(); Rooftops.On = null; var gate = Chamonix.CabinDoor(false); You.Place(gate, 180); upLast = gate; Abroad.Stream(gate, true); yield return null; yield return null; test("the cable car is there", alpsLift != null); if (alpsLift == null) yield break;
            for (int up = 1; up >= 0; up--)
            {
                float t = 0; bool rode = false, half = false; alpsLift.Armed = true; Go(alpsLift, You.transform.position, alpsLift.At(alpsLift.Y), false); while (t < 120) { t += Time.deltaTime; rode |= alpsLift.Riding; if (rode && !half && up == 1 && alpsLift.Y > 180) { half = true; yield return snap("2050-in-the-cabin", 0.1f); } if (rode && !alpsLift.Riding && alpsLift.Glide < 0) break; yield return null; }
                float y = You.transform.position.y; test($"cable car {(up == 1 ? "up" : "down")} to {y:0} m in {t:0} s", rode && (up == 1 ? Rooftops.On == Chamonix.Platform && Mathf.Abs(y - Chamonix.TopY) < 0.1f : Rooftops.On == null && Town.Walkable(You.transform.position))); if (up == 1) yield return snap("2051-top", 1);
            }
            Save.skiGearDay = Save.day; for (int i = 0; i < 2; i++)
            {
                var run = Chamonix.Runs[i]; AlpsSki(i); yield return null; test(run.Name + ": off you go", ski != null); if (ski == null) continue; var k = ski; float t = 0, dip = 0; bool a = false, b = false; while (ski != null && t < 200) { t += Time.deltaTime; if (!a && k.s > run.Total * 0.12f) { a = true; yield return snap(2052 + i * 2 + "-ski", 0.05f); } if (!b && k.s > run.Total * 0.6f) { b = true; yield return snap(2053 + i * 2 + "-ski", 0.05f); } dip = Mathf.Max(dip, Mathf.Abs(You.transform.position.y - Abroad.H(You.transform.position.x, You.transform.position.z))); yield return null; }
                yield return null; var p = You.transform.position; test($"{run.Name}, {run.Total:0} m and {run.Prof[0] - run.Prof[run.Prof.Length - 1]:0} m down in {t:0} s, gates {k.gatesHit}/{k.gatesTotal}, never more than {dip:0.0} m off the snow", ski == null && !palmBusy && Town.Walkable(p) && dip < 6);
            }
            Save.minute = 13 * 60; You.ResetAll();
        }
    }
}
