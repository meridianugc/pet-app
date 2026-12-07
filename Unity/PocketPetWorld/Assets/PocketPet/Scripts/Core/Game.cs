using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Starts the game: builds the house, the pet, the camera, the lights and the HUD,
    /// then turns taps into orders. Tap the floor to walk there, tap furniture for a
    /// ring of things to do, tap the pet to show it some love.
    public class Game : MonoBehaviour
    {
        House house;
        Pet pet;
        CameraRig rig;
        GameHud hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>() != null) return;
            var go = new GameObject("PocketPetWorld");
            go.AddComponent<NativeBridge>();
            go.AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = true;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            house = House.Build(transform);
            rig = CameraRig.Build(transform, house.Center + new Vector3(-0.5f, 0, -0.5f));
            house.SetCamera(rig.Cam);
            Lighting.Build(transform, rig.Cam);
            pet = Pet.Spawn(transform, house, new Vector3(3.5f, 0, 2.5f));
            hud = GameHud.Build(transform, pet, rig.Cam);
            hud.FollowPressed += () => { rig.FollowTarget = pet.transform; rig.Distance = 8; };
            pet.Finished += a => pet.Body.Bounce();
            NativeBridge.Send("ready", "{}");

            StartCoroutine(Hello());
            if (File.Exists(Path.Combine(Application.persistentDataPath, "shots.flag"))) StartCoroutine(Shots());
        }

        IEnumerator Hello()
        {
            yield return new WaitForSeconds(1.2f);
            hud.Say("Hi! Welcome home!");
        }

        void Update()
        {
            bool began = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            Vector2 point = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            bool overUi = hud.IsOverUi(point);
            rig.HandleGestures(overUi && began);

            bool ended = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Ended : Input.GetMouseButtonUp(0);
            if (!ended || rig.Dragged || overUi || !rig.IsTap(point)) return;
            if (hud.RingOpen) { hud.CloseRing(); return; }
            Tap(point);
        }

        void Tap(Vector2 screen)
        {
            var ray = rig.Cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 200f)) return;

            if (hit.collider.GetComponentInParent<Pet>() == pet)
            {
                hud.OpenRing(pet.transform.position + Vector3.up * 0.6f, pet.Name, new List<(string, Color, System.Action)>
                {
                    ("Pet", Needs.Tint(NeedKind.Social), () => pet.Affection("Pet")),
                    ("Tickle", Needs.Tint(NeedKind.Fun), () => pet.Affection("Tickle")),
                    ("Hug", Needs.Tint(NeedKind.Comfort), () => pet.Affection("Hug")),
                });
                return;
            }

            var item = hit.collider.GetComponentInParent<Interactable>();
            if (item != null && item.Actions.Count > 0)
            {
                var options = new List<(string, Color, System.Action)>();
                foreach (var action in item.Actions)
                {
                    var chosen = action;
                    options.Add((action.Label, Needs.Tint(action.Need), () => pet.Use(item, chosen)));
                }
                hud.OpenRing(item.transform.position + Vector3.up * 0.8f, item.Title, options);
                return;
            }

            var cell = HouseGrid.ToCell(hit.point);
            if (house.Grid.IsFloor(cell))
            {
                pet.WalkTo(hit.point);
                TapMarker.Show(hit.point);
            }
        }

        /// Used by the cloud build to take screenshots from a few angles without anyone touching the phone.
        IEnumerator Shots()
        {
            string folder = Path.Combine(Application.persistentDataPath, "shots");
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(4f);
            var poses = new (string name, Vector3 focus, float yaw, float pitch, float distance)[]
            {
                ("1-house", house.Center, 35, 52, 13.5f),
                ("2-living", new Vector3(3, 0, 2.5f), 30, 45, 7.5f),
                ("3-bedroom", new Vector3(2.5f, 0, 7), 40, 50, 7f),
                ("4-kitchen", new Vector3(9.5f, 0, 2.5f), 320, 48, 7.5f),
                ("5-pet", pet.transform.position, 20, 35, 5f),
            };
            foreach (var pose in poses)
            {
                rig.Focus = pose.focus;
                rig.Yaw = pose.yaw;
                rig.Pitch = pose.pitch;
                rig.Distance = pose.distance;
                if (pose.name == "5-pet") { rig.Focus = pet.transform.position; hud.Say("Hi! I'm " + pet.Name + "!"); }
                yield return new WaitForSeconds(2.5f);
                // On iOS the path is relative to the app's Documents folder.
                ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + pose.name + ".png" : Path.Combine(folder, pose.name + ".png"));
                yield return new WaitForSeconds(0.6f);
            }
            File.WriteAllText(Path.Combine(folder, "done.txt"), "ok");
        }
    }

    /// A little ring that pops on the floor where you tapped.
    public static class TapMarker
    {
        static GameObject marker;

        public static void Show(Vector3 at)
        {
            if (marker == null)
            {
                marker = Shapes.Cylinder(null, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Shapes.Glow(new Color(1f, 1f, 1f, 1f)), "TapMarker");
                marker.AddComponent<MarkerFade>();
            }
            marker.transform.position = at + Vector3.up * 0.02f;
            marker.GetComponent<MarkerFade>().Restart();
        }

        class MarkerFade : MonoBehaviour
        {
            float t;
            public void Restart() { t = 0; gameObject.SetActive(true); }
            void Update()
            {
                t += Time.deltaTime * 2.5f;
                float s = Mathf.Lerp(0.2f, 0.7f, t);
                transform.localScale = new Vector3(s, 0.01f, s);
                if (t >= 1) gameObject.SetActive(false);
            }
        }
    }
}
