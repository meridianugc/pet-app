using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour for the vests ("vest"): everyone in both, you in the street, holes, aiming, the shop, SWAT.
    public partial class Life
    {
        IEnumerator VestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Check(string what, bool ok, string more = "") { log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : ": " + more)); File.WriteAllText(Path.Combine(folder, "vest-report.txt"), log.ToString()); }
            void Hold(Vector3 eye, Vector3 target, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            Hud.CloseModal(); Hud.CloseMenu();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 10; Save.minute = 14 * 60 + 30; Save.money = 20000; Save.dealOn = true; Save.permit = true;
            Save.guns = new List<int> { 0, 4 }; Save.gun = -1; Save.ammo = new[] { 900, 900, 300, 900 }; Save.hp = 100; Save.wanted = 0;
            Rig.Bounds = Town.CamBounds;
            float H = Avatar.RealHeight;

            // Everyone, front and back, in the tactical vest and then the street vest.
            var at = OutfittersStand + new Vector3(3f, 0, 7f); at.y = 0;
            var crowd = new List<Avatar>(); var on = new List<Vests>();
            for (int i = 0; i < Avatar.Bodies.Length; i++)
            {
                var a = Avatar.Spawn(Town.transform, Avatar.Bodies[i].model, i % 6, (i * 3) % 8, (i * 5) % 12, (i * 3) % 8, "Vest " + i);
                a.transform.position = at + new Vector3((i - 5.5f) * 0.85f, 0, 0); a.transform.rotation = Quaternion.identity; a.AutoLook = false;
                crowd.Add(a);
            }
            You.Place(at + new Vector3(0, 0, -9), 0);
            yield return null;
            for (int kind = 2; kind >= 1; kind--)
            {
                foreach (var v in on) if (v != null) v.Off();
                on.Clear(); yield return null;
                foreach (var a in crowd)
                {
                    var v = Vests.Wear(a, kind)?.GetComponent<Vests>(); on.Add(v);
                    Check(a.Model + " wears vest " + kind, v != null && v.On && v.GetComponentsInChildren<SkinnedMeshRenderer>().Length >= 3);
                }
                string k = kind == 2 ? "tactical" : "street";
                for (int side = 0; side < 2; side++)
                    for (int half = 0; half < 2; half++)
                    {
                        float x = half == 0 ? -2.55f : 2.55f, z = side == 0 ? 3.3f : -3.3f;
                        Hold(at + new Vector3(x, H * 0.85f, z), at + new Vector3(x, H * 0.72f, 0), 38);
                        yield return snap((kind == 2 ? "120" : "121") + (side * 2 + half) + "-" + k + (side == 0 ? "-front-" : "-back-") + (half + 1), 1.2f);
                    }
            }
            foreach (var v in on) if (v != null) v.Off();
            yield return null; yield return null;
            bool back = true;
            foreach (var a in crowd) foreach (var r in a.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("Hidden")) back = false;
            Check("hair is back after taking the vest off", back);
            // Close up, with holes.
            var one = Vests.Wear(crowd[0], 2)?.GetComponent<Vests>();
            for (int n = 0; n < 3 && one != null; n++)
            {
                one.Wear(1 - n * 0.45f); var c = crowd[0].transform.position;
                Hold(c + new Vector3(0.35f, H * 0.8f, 1.15f), c + new Vector3(0, H * 0.72f, 0), 38);
                yield return snap("122" + n + "-close-" + one.HolesShown + "-holes", 1f);
            }
            Check("holes grow as the armor goes", one != null && one.HolesShown >= 5, one != null ? one.HolesShown + "" : "no vest");
            foreach (var a in crowd) Destroy(a.gameObject);

            // You, the way you see yourself in the game.
            Save.armorKind = 2; Save.armor = 100;
            CameraRig.ThirdPerson = true; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform;
            You.Place(new Vector3(-26, 0, -60.2f), 90); Rig.ShoulderFrom(90); Rig.Snap();
            yield return snap("1230-you-standing", 2.5f);
            Check("you wear it", vestLook != null && vestLook.On && vestLook.Kind == 2);
            Save.gun = 4; gunOut = true; lastShotAt = Time.time + 60;
            yield return snap("1231-you-rifle", 2f);
            var me = You.transform.position;
            Hold(me + new Vector3(2.0f, 1.5f, -1.3f), me + Vector3.up * 1.15f, 42);
            yield return snap("1232-you-rifle-front", 1f);
            Hold(me + new Vector3(-1.6f, 1.6f, -1.6f), me + Vector3.up * 1.15f, 42);
            yield return snap("1233-you-rifle-back", 1f);
            PressCrouch(); lastShotAt = Time.time + 60; yield return new WaitForSeconds(1);
            Hold(me + new Vector3(1.7f, 1.2f, -1.6f), me + Vector3.up * 0.8f, 42);
            yield return snap("1234-you-crouched", 1f);
            PressCrouch(); gunOut = false; Save.gun = -1;
            Save.armor = 25; yield return new WaitForSeconds(0.5f);
            Check("shot-up armor shows", vestLook != null && vestLook.HolesShown >= 4, vestLook != null ? vestLook.HolesShown + " holes" : "no vest");
            Save.armorKind = 1; Save.armor = 50; yield return new WaitForSeconds(0.5f);
            Check("changing to the street vest", vestLook != null && vestLook.Kind == 1);
            Rig.Mode = CameraRig.View.Overview; Rig.ShoulderFrom(90); Rig.Snap();
            yield return snap("1235-you-street-vest", 1f);
            Save.armor = 0; yield return new WaitForSeconds(0.5f);
            Check("it comes off when it's shot through", vestLook == null);

            // Someone in armor facing you.
            var foe = SpawnFoe(1, me + new Vector3(4, 0, 0), 4, 90, false); foe.Armor = 80; foe.NextShot = Time.time + 999;
            yield return new WaitForSeconds(0.5f);
            Check("SWAT wears a vest", foe.Vest != null && foe.Vest.On);
            var p = foe.Pos; Hold(p + foe.Body.transform.forward * 2 + new Vector3(0.6f, 1.6f, 0.4f), p + Vector3.up * 1.2f, 42);
            yield return snap("1240-swat", 0.6f);
            ClearFoes(); Save.wanted = 0;

            // The shop's cards and mannequins.
            Rig.Mode = CameraRig.View.Overview; Save.armorKind = 2; Save.armor = 60;
            OpenOutfitters(1);
            // The photos are taken one after another, a few frames each, which is slow on the test machine.
            yield return null;
            for (float w = 0; w < 60 && Photo.Busy; w += Time.unscaledDeltaTime) yield return null;
            Check("the shop's photos are taken", !Photo.Busy);
            yield return snap("1250-shop-cards", 1f);
            Hud.CloseModal();
        }
    }
}
