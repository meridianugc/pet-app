using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots of the action dial and the picture shops (OnlyShots "dial", 630-659).
    public partial class Life
    {
        IEnumerator DialShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            Save.day = 3; Save.minute = 10 * 60; Save.money = 64000;
            foreach (var t in townies) PlaceForNow(t, true);
            var center = new Vector2(Screen.width / 2f, Screen.height / 2f);

            // Around the house.
            You.Place(new Vector3(3, 0, 2), 30);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = new Vector3(3, 0, 2); Rig.Yaw = 30; Rig.Pitch = 50; Rig.Distance = 10;
            OpenSelfMenu(center);
            yield return snap("630-dial-you", 1.5f);
            Hud.CloseMenu();
            var fridge = Home.Things.Find(x => x.Id == "fridge") ?? Home.Things[0];
            OpenThingMenu(fridge, center);
            Hud.Dial.Preview(1);
            yield return snap("631-dial-fridge", 1.2f);
            Hud.CloseMenu();
            OpenThingMenu(Mochi.Spot, center);
            Hud.Dial.Preview(0);
            yield return snap("632-dial-mochi", 1.2f);
            Hud.CloseMenu();

            // People.
            var maya = townies.Find(x => x.P.Id == "maya");
            maya.B.met = true; maya.B.friend = 62; maya.B.romance = 60; maya.B.dating = true; maya.B.likes = 1 << 1; maya.B.facts = 2;
            OpenThingMenu(maya.Spot, center);
            Hud.Dial.Preview(4);
            yield return snap("633-dial-person", 1.2f);
            Hud.CloseMenu();
            OpenRomance(maya);
            yield return snap("634-dial-romance", 1.2f);
            OpenTopics(maya);
            yield return snap("635-dial-topics", 1.2f);
            AskDate(maya);
            Hud.Dial.Preview(2);
            yield return snap("636-dial-date", 1.2f);
            Hud.CloseMenu();
            Decide(Careers.Emails[0], s => { });
            Hud.Dial.Preview(0);
            yield return snap("637-dial-decision", 1.2f);
            Hud.CloseMenu();
            ResumeAfterDecision();

            // Business and the night side.
            Save.dealOn = true; Save.cartel = true; Save.dealSales = 400;
            OpenDrops();
            yield return snap("638-dial-drops", 1.2f);
            TicketMenu();
            yield return snap("639-dial-travel", 1.2f);
            Hud.CloseMenu();

            // Shops, apps and shelves.
            OpenVic();
            yield return snap("640-vic", 1.2f);
            OpenStash();
            yield return snap("641-stash", 1.2f);
            OpenPhone();
            yield return snap("642-phone", 1.2f);
            hustlePage = 0; OpenHustles();
            yield return snap("643-hustles", 1.2f);
            hustlePage = 2; OpenHustles();
            yield return snap("644-hustles-night", 1.2f);
            Save.permit = true;
            OpenOutfitters(0);
            yield return snap("645-guns", 2f);
            OpenOutfitters(2);
            yield return snap("646-ammo", 1.2f);
            OpenJobs();
            yield return snap("647-jobs", 1.2f);
            OpenUpgrades();
            yield return snap("648-builders", 1.2f);
            Hud.ShowSkills();
            yield return snap("649-skills", 1.2f);
            OpenPeople();
            yield return snap("650-people", 1.2f);
            Hud.CloseModal();

            // Your cars, photographed, and the floor buttons.
            Save.fleet.Add(new OwnedCar { model = 1, paint = "#2D6CDF", parts = new int[PerfParts.Length], kit = new int[10] });
            Save.fleet.Add(new OwnedCar { model = 4, paint = "#E2463A", parts = new int[PerfParts.Length], kit = new int[10] });
            if (InCar) ExitCar();
            OpenCarPicker(false);
            Hud.Dial?.Preview(1);
            yield return snap("651-your-cars", 3f);
            Hud.CloseMenu();
            EnterTower(2, 1);
            yield return new WaitForSecondsRealtime(3);
            OpenStairPicker();
            yield return snap("652-floors", 1.2f);
            Hud.CloseModal();
        }
    }
}
