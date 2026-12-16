using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Capybaras living around the Maple Park pond: a mom with three babies, a big male with a bird
    /// on his head, a lazy one with a yuzu, and a couple more grazing. You can pet or feed them.
    public partial class Life
    {
        readonly List<Capybara> capys = new List<Capybara>();

        void SetUpCapybaras()
        {
            var root = new GameObject("Capybaras").transform;
            root.SetParent(transform, false);
            Vector2 c = Town.PondCenter, sz = Town.PondSize;
            Vector3 At(float deg, float extra) { float a = deg * Mathf.Deg2Rad; return new Vector3(c.x + Mathf.Cos(a) * (sz.x + extra), 0, c.y + Mathf.Sin(a) * (sz.y + extra)); }

            var mom = Add(Capybara.Make(root, At(200, 2.2f), 1f, c, sz));
            for (int i = 0; i < 3; i++)
            {
                var b = Add(Capybara.Make(root, At(200, 2.2f) + new Vector3(i * 0.5f - 0.5f, 0, -0.9f - i * 0.3f), Random.Range(0.42f, 0.5f), c, sz));
                b.Mom = mom;
            }
            Add(Capybara.Make(root, At(160, 3.0f), 1.08f, c, sz, "bird"));
            Add(Capybara.Make(root, At(250, 1.2f), 0.95f, c, sz, "yuzu"));
            Add(Capybara.Make(root, At(320, 4.0f), 1.02f, c, sz));
            Add(Capybara.Make(root, At(30, 2.5f), 0.92f, c, sz));
        }

        Capybara Add(Capybara k)
        {
            k.Player = You.transform;
            var t = k.gameObject.AddComponent<Thing>();
            t.Id = "capybara"; t.Title = "Capybara";
            t.Dynamic = true; t.Follow = k.transform;
            t.Add(new Act
            {
                Name = "Pet the capybara", Minutes = 10, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Social, 10f) }, Anim = "pickup", Loop = true,
                Line = "Hey buddy. Who's the chillest?", Done = "It closed its eyes and leaned right into it.", OnDone = l => k.Petted()
            });
            t.Add(new Act
            {
                Name = "Feed it some grass · $2", Minutes = 5, Cost = 2, Main = Need.Fun, Gain = 30, Anim = "pickup", Loop = false,
                Line = "Snack time.", Done = "Crunch crunch. It wants more.", OnDone = l => k.Petted()
            });
            capys.Add(k);
            return k;
        }

        IEnumerator CapyShots(System.Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.minute = 16 * 60;
            if (capys.Count == 0) yield break;
            var mom = capys[0];
            Cam(mom.transform.position + Vector3.up * 0.4f, mom.transform.eulerAngles.y + 140, 14, 4.2f);
            yield return snap("236-capybara-family", 3f);
            var bird = capys[4];
            Cam(bird.transform.position + Vector3.up * 0.5f, bird.transform.eulerAngles.y + 150, 8, 2.6f);
            yield return snap("237-capybara-closeup", 1.5f);
            Cam(new Vector3(Town.PondCenter.x, 0.5f, Town.PondCenter.y), 200, 30, 26f);
            yield return snap("238-capybara-pond", 6f);
        }
    }
}
