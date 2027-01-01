using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The way to the war: the night train to Kyiv, the road east, and past the last checkpoint. On foot or in a car, nobody stops you, though somebody
    /// tells you. On the other side is Sorvin (LifeFront.cs), alone. Out again and you stand where you left the city.
    public partial class Life
    {
        /// The land you walked into the war from. It waits, out of sight, till you're back.
        Abroad.Land frontLand; int frontTold; bool frontGoing;
        static Kyiv kyivIs; static Kyiv kyivCity => kyivIs ??= (Kyiv)EuroCity.All.Find(c => c is Kyiv);

        void KyivTick()
        {
            var land = Abroad.Here; if (frontLand != null || frontGoing || OnContract || land == null || !land.Built || land.Id != "kyiv") return;
            var o = kyivCity.At3(0, 0, 0); var me = InCar ? MePos : You.transform.position; float x = me.x - o.x, z = me.z - o.z; if (z < 226 || z > 296) { if (x < 560) frontTold = 0; return; }
            if (x > 606 && frontTold == 0) { frontTold = 1; Hud.Say("Soldier: \"Papers. Thank you. The museum's the other way.\"", Hud.Gold, 4); }
            if (x > 672 && frontTold == 1) { frontTold = 2; Hud.Say("Soldier: \"Past the barrier I can't come and get you. Nobody can. If you've left something in town, go and fetch it.\"", Hud.Coral, 5); Buzz(); }
            if (x > 726) StartCoroutine(IntoTheWar(land));
        }

        IEnumerator IntoTheWar(Abroad.Land land)
        {
            frontGoing = true; bool night = Save.minute < 6 * 60 || Save.minute > 20 * 60; Hud.CloseModal(); yield return Curtain(1, 0.5f);
            if (InCar) { ExitCar(); yield return null; }
            if (renting) ReturnRental(); var back = kyivCity.At3(694, 0, 254.6f); You.ResetAll(); You.Grid = null; You.Place(back, 270);
            // The city goes quiet but stays built: coming back is a step, not a wait.
            frontLand = land; land.Root.gameObject.SetActive(false); Abroad.Here = null; landAs = 0;
            if (!AloneAtTheFront(night)) { BackFromTheWar(); Toast("Not now. The road's closed.", true); yield return Curtain(0, 0.5f); }
            frontGoing = false;
        }

        /// Called when the war lets go of you, whichever way you came out of it.
        void BackFromTheWar()
        {
            var land = frontLand; if (land == null) return; frontLand = null; frontTold = 2; if (!land.Built || land.Root == null) { Save.abroad = ""; You.Place(Town.FieldStand, 0); return; }
            Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); Rig.Bounds = Town.CamBounds; Abroad.Stream(You.transform.position, true); Physics.SyncTransforms(); Rig.Snap();
        }

        // ---------- The tour's test ----------

        IEnumerator KyivShots(Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; var land = Abroad.Here; You.ResetAll(); if (InCar) ExitCar(); SetLow(kyivCity.At3(700, 0, 260), 90); frontTold = 1; yield return Play(1.5f); test("the soldier says his piece", frontTold == 2); yield return snap("kyiv-last-checkpoint", 0.05f);
            Rig.Yaw = 90; Hud.Stick.ShotPush = Vector2.up; yield return Until(() => frontGoing || OnContract, 200); Hud.Stick.ShotPush = Vector2.zero; test("you walked into the war", frontGoing || OnContract);
            yield return Until(() => OnContract && !contractBusy, 400); yield return Play(2); test("alone at the front", OnFront && aloneOn && Abroad.Here == null); yield return snap("kyiv-the-front", 0.05f);
            LeaveKarsa(); yield return Until(() => !contractBusy && !OnContract, 400); yield return Play(2); test("back in Kyiv", Abroad.Here == land && land.Root.gameObject.activeSelf && Flat(You.transform.position - kyivCity.At3(694, 0, 254.6f)).magnitude < 4); yield return snap("kyiv-back", 0.05f);
        }
    }
}
