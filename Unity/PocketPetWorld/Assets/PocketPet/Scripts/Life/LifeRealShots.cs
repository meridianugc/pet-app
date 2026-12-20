using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for the real-proportion people and the over-the-shoulder camera.
    public partial class Life
    {
        IEnumerator RealShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 10; Save.minute = 14 * 60 + 30; Save.money = 20000;
            Rig.Bounds = Town.CamBounds;
            var at = OutfittersStand + new Vector3(3f, 0, 7f);
            at.y = 0;

            // Everyone in the cast, side by side.
            var crowd = new List<Avatar>();
            for (int i = 0; i < Avatar.Bodies.Length; i++)
            {
                var a = Avatar.Spawn(Town.transform, Avatar.Bodies[i].model, i % 6, (i * 3) % 8, (i * 5) % 12, (i * 3) % 8, "Lineup " + i);
                a.transform.position = at + new Vector3((i - 5.5f) * 0.85f, 0, 0);
                a.transform.rotation = Quaternion.identity;
                a.AutoLook = false;
                crowd.Add(a);
            }
            You.Place(at + new Vector3(0, 0, -6), 0);
            Cam(at + Vector3.up * 0.95f, 180, 4, 11.5f);
            yield return snap("500-cast", 2.5f);
            Cam(at + new Vector3(-3.4f, 1.45f, 0), 180, 2, 3.1f);
            yield return snap("501-faces-left", 1.2f);
            Cam(at + new Vector3(3.4f, 1.45f, 0), 180, 2, 3.1f);
            yield return snap("502-faces-right", 1.2f);
            Cam(at + new Vector3(-0.4f, 1.55f, 0), 200, 2, 1.25f);
            yield return snap("503-face-close", 1.2f);
            foreach (var a in crowd) Destroy(a.gameObject);

            // You, over the shoulder.
            CameraRig.ThirdPerson = true;
            You.Place(at, 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Snap();
            yield return snap("504-shoulder", 1.5f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { You.Drive(Vector3.forward); yield return null; }
            yield return snap("505-shoulder-walk", 0.05f);
            You.Drive(Vector3.zero);
            You.Place(at, 30);
            Cam(at + Vector3.up * 1.55f, 30 + 180, 3, 1.3f);
            yield return snap("506-you-portrait", 1.2f);

            // Behind the wheel: the close chase camera.
            Save.carClaimed = true;
            RebuildCar();
            var node = Town.NearestNode(at);
            var road = node != null ? node.P : at + new Vector3(0, 0, -5);
            road.y = 0;
            You.Place(at, 0);
            Rig.FollowTarget = You.transform;
            EnterCar();
            MyCar.transform.SetPositionAndRotation(road, Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            yield return snap("507-chase", 1.5f);
            ExitCar();
        }
    }
}
