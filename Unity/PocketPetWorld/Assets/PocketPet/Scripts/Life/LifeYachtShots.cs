using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Test tour "yachts": the photo of every boat you can own, then buying two and a sportfisher, finding them in
    /// My Places, Take me there to one that's in dry stack, and driving her off.
    public partial class Life
    {
        IEnumerator OwnBoatShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Check(string what, bool ok) { log.AppendLine((ok ? "ok    " : "WRONG ") + what); File.WriteAllText(Path.Combine(folder, "yachts-report.txt"), log.ToString()); }
            bool On(string title) => Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == title && t.fontSize >= 36);
            IEnumerator Tap(string word)
            {
                yield return null; yield return null; yield return null;
                var page = Hud.PageUp != null ? Hud.PageUp : Hud.Root;
                var b = page.GetComponentsInChildren<Text>().Where(t => t.text == word).Select(t => t.GetComponentInParent<Button>()).FirstOrDefault(x => x != null);
                var img = b == null ? null : b.targetGraphic as Image ?? b.GetComponent<Image>(); var over = img == null ? "nothing: it isn't on the page" : ThumbBlocked(img);
                Check("press \"" + word + "\"" + (over == null ? "" : ", but the finger lands on " + over), over == null); if (b != null) b.onClick.Invoke(); yield return null; yield return null;
            }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.day = 17; Save.minute = 11 * 60; Save.money = 9000000; Rig.Bounds = Town.CamBounds;

            // The photos: from the water, each one alone in its berth.
            bool third = CameraRig.ThirdPerson; CameraRig.ThirdPerson = true;
            for (int i = 0; i <= Yachts.Length; i++)
            {
                if (i < Yachts.Length) { if (!Save.yachtsOwned.Contains(i)) Save.yachtsOwned.Add(i); MoorYacht(i); } else { Save.sportOwned = true; MoorSport(); }
                var y = BoatSpec(i); var boat = i < Yachts.Length ? yachtCar : sportCar; float L = y.Len * y.Scale; var (stand, face) = BoatStand(i);
                You.ResetAll(); You.Grid = null; You.Place(stand + new Vector3(0, 0, 14), 180); yield return new WaitForSeconds(1.5f);
                foreach (var (tag, turn) in new[] { ("bow", i < Yachts.Length ? 140f : 220f), ("stern", i < Yachts.Length ? 50f : 310f) })
                {
                    var aim = boat.transform.position + Vector3.up * (y.Kind == 0 ? L * 0.28f : L * 0.1f); var eye = aim + Quaternion.Euler(0, turn, 0) * Vector3.forward * L * (y.Kind == 0 ? 1.5f : 1.15f); eye.y = Town.OceanY + 1.5f + L * 0.22f;
                    Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = aim; Rig.Cam.fieldOfView = 52; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
                    Hud.Root.gameObject.SetActive(false); yield return snap(BoatKey(i) + "-" + tag, 1.5f); Hud.Root.gameObject.SetActive(true);
                }
            }
            CameraRig.ThirdPerson = third; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform;
            Save.yachtsOwned.Clear(); Save.sportOwned = false; Save.yachtSlip = -1; crafts[yachtIndex] = null; Destroy(yachtCar.gameObject); yachtCar = null; yachtShip = null;
            crafts[sportIndex] = null; Destroy(sportCar.gameObject); sportCar = null; sportShip = null; yield return null;

            // Buy two, the way the showroom does it.
            You.ResetAll(); You.Place(new Vector3(-26, 0, -60.2f), 90); yield return null;
            BuyYacht(0); yield return new WaitForSecondsRealtime(1.5f); Check("the cruiser: It's yours", Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == "It's yours")); yield return snap("1210-its-yours", 2); Hud.CloseModal();
            BuyYacht(2); bought = null; BuySport(); bought = null; yield return null; Check("the last yacht is in the slip", Save.yachtSlip == 2 && AtDock(2) && !AtDock(0) && AtDock(Yachts.Length));

            // My Places.
            placesLand = "all"; placesGroup = "All"; placesPick = null; OpenMyPlaces(); yield return snap("1211-my-places", 3); Check("all three are in My Places", EveryPlace.Count(p => p.Boat >= 0 && Owns(p)) == 3);
            placesGroup = "Boats"; OpenMyPlaces(); yield return snap("1212-boats", 3); foreach (var k in new[] { 0, 2, 4 }) Check(BoatSpec(k).Name + " has a card", Hud.Root.GetComponentsInChildren<Text>().Any(t => t.text == BoatSpec(k).Name));
            yield return Tap(Yachts[0].Name); Check("its own page", On(Yachts[0].Name)); yield return snap("1213-dry-stack-page", 3);
            yield return Tap("Take me there"); Check("the page closes and the way is on", !Hud.Covered && waypoint.HasValue && Flat(waypoint.Value - BoatStand(0).stand).magnitude < 1);
            Check("she's in the slip before you get there", Save.yachtSlip == 0 && yachtCar != null && yachtCar.Spec.Price == Yachts[0].Price); yield return snap("1214-the-way", 2);
            OpenMap("", MapKey(PlaceOf(BoatKey(2)))); yield return snap("1215-map", 3); Check("one pin for the slip, one for the sportfisher", mapPlaces.Count(p => p.Own != null && p.Own.Boat >= 0) == 2); Hud.CloseModal(); mapPad = null;

            // There: she's tied up, and she drives.
            You.ResetAll(); You.Place(BoatStand(0).stand, 90); yield return new WaitForSeconds(3); yield return snap("1216-at-the-dock", 2); Check("the trip is over at the dock", string.IsNullOrEmpty(Save.trip));
            var act = yachtCar.GetComponent<Thing>().Acts.Find(a => a.Name == "Take her out"); var no = act.Blocked(Save); Check("Take her out" + (no == null ? "" : ": " + no), no == null); act.OnDone(this); yield return new WaitForSeconds(3);
            Check("at the wheel", boating && InCar && MyCar == yachtCar); yield return snap("1217-at-the-wheel", 2);
            TakeMeThere(PlaceOf(BoatKey(2))); yield return null; Check("no swap while you're out on her", Save.yachtSlip == 0 && MyCar == yachtCar); yield return snap("1218-says-why", 0.5f);
            ExitCar(); yield return new WaitForSeconds(1); TakeMeThere(PlaceOf(BoatKey(2))); yield return null; Check("back at the dock: now the other one comes", Save.yachtSlip == 2);
            Hud.CloseModal(); log.AppendLine("done"); File.WriteAllText(Path.Combine(folder, "yachts-report.txt"), log.ToString());
        }
    }
}
