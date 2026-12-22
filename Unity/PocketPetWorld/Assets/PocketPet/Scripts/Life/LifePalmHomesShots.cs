using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check of the six Palm Shores beach homes from the street (shots 640-647).
    public partial class Life
    {
        IEnumerator PalmHomesShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 14 * 60;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            Cam(new Vector3(-300, 4, -666), 180, 28, 190);
            yield return snap("640-beach-homes-row", 3f);
            yield return new WaitForSecondsRealtime(1.5f);
            for (int i = 0; i < Town.BeachHomeX.Length; i++)
            {
                var stand = Town.BeachHomeStand(i);
                You.Place(stand + new Vector3(1.5f, 0, 1.5f), 180);
                Cam(new Vector3(stand.x, 3, -666), 165, 14, 26);
                yield return snap("64" + (i + 1) + "-beach-home-" + (i + 1), 2.5f);
                yield return new WaitForSecondsRealtime(1.5f);
            }
            // The buy dial when the money falls short.
            Save.money = 36186; Save.dirty = 1514102; Save.dealOn = true;
            var t = GameObject.Find("Cliff Edge Modern")?.GetComponent<Thing>();
            if (t != null) OpenThingMenu(t, new Vector2(Screen.width / 2f, Screen.height / 2f));
            yield return snap("647-cliff-edge-buy-dial", 2.5f);
            yield return new WaitForSecondsRealtime(1f);
            Hud.CloseModal();
            Rig.Bounds = Town.CamBounds;
        }
    }
}
