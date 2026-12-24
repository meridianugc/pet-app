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
            // Close-ups: hold the camera still exactly where we want it.
            void Hold(Vector3 eye, Vector3 target, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            float H = Avatar.RealHeight;
            Hold(at + new Vector3(-3.0f, H * 0.82f, 3.2f), at + new Vector3(-3.0f, H * 0.78f, 0), 42);
            yield return snap("501-faces-left", 1.2f);
            Hold(at + new Vector3(2.6f, H * 0.82f, 3.2f), at + new Vector3(2.6f, H * 0.78f, 0), 42);
            yield return snap("502-faces-right", 1.2f);
            Hold(at + new Vector3(-0.42f, H * 0.93f, 0.9f), at + new Vector3(-0.42f, H * 0.9f, 0), 35);
            yield return snap("503-face-close", 1.2f);
            Hold(at + new Vector3(0.43f, H * 0.93f, 0.9f), at + new Vector3(0.43f, H * 0.9f, 0), 35);
            yield return snap("503b-face-close", 1.2f);
            // Every face up close, talking to the one beside them.
            for (int i = 0; i < crowd.Count; i++)
            {
                float x = (i - 5.5f) * 0.85f;
                crowd[i].LookAt = at + new Vector3(x + 0.5f, H * 0.88f, 2.5f);
                Hold(at + new Vector3(x + 0.12f, H * 0.93f, 1.0f), at + new Vector3(x, H * 0.88f, 0), 34);
                yield return snap("51" + (char)('a' + i) + "-face", 0.8f);
            }
            // From behind at waist height: the pants must stay hidden under every top.
            Hold(at + new Vector3(-2.55f, H * 0.6f, -3.0f), at + new Vector3(-2.55f, H * 0.55f, 0), 42);
            yield return snap("503c-backs-left", 1.2f);
            Hold(at + new Vector3(2.55f, H * 0.6f, -3.0f), at + new Vector3(2.55f, H * 0.55f, 0), 42);
            yield return snap("503d-backs-right", 1.2f);
            Rig.Mode = CameraRig.View.Overview;
            foreach (var a in crowd) Destroy(a.gameObject);

            // Mochi: her coat from the side, her face, and from as far as you usually see her.
            Mochi.GoOutside(at); Mochi.HoldStill(30, at + Vector3.forward * 4);
            Mochi.transform.SetPositionAndRotation(at, Quaternion.identity);
            Hold(at + new Vector3(1.5f, 0.75f, 0.35f), at + new Vector3(0, 0.36f, 0.05f), 38);
            yield return snap("520-mochi-side", 0.8f);
            Hold(at + new Vector3(0.28f, 0.68f, 1.25f), at + new Vector3(0, 0.46f, 0.25f), 34);
            yield return snap("521-mochi-face", 0.8f);
            Hold(at + new Vector3(-0.9f, 0.9f, -1.0f), at + new Vector3(0, 0.38f, 0), 38);
            yield return snap("522-mochi-back", 0.8f);
            Hold(at + new Vector3(2.4f, 1.6f, 3.6f), at + new Vector3(0, 0.4f, 0), 45);
            yield return snap("523-mochi-far", 0.8f);

            // You, over the shoulder.
            CameraRig.ThirdPerson = true;
            You.Place(at, 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Snap();
            yield return snap("504-shoulder", 1.5f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { You.Drive(Vector3.forward); yield return null; }
            yield return snap("505-shoulder-walk", 0.05f);
            You.Drive(Vector3.zero);
            You.Place(at, 0);
            Hold(at + new Vector3(0.3f, H * 0.9f, 1.4f), at + new Vector3(0, H * 0.82f, 0), 40);
            yield return snap("506-you-portrait", 1.2f);
            Rig.Mode = CameraRig.View.Overview;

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
