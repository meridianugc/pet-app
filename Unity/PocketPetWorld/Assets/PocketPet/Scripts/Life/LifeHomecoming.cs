using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The end of three months. They stand round the helipad and say it badly, and then you're at your own front door, with a dog
    /// that has forgotten how to stop. Afterwards there's a shelf in the gun room, and some of them come home too.
    public partial class Life
    {
        /// Everybody who's still there, round the pad.
        IEnumerator Farewell()
        {
            yield return BackToPost("fire"); if (!AtBase) yield break; var pad = TourPlace("helipad").at; float a0 = 20; for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, a0 + i * 30, 0) * Vector3.forward * 5.4f; lakePosts[i] = (CityStand(new Vector2(pad.x + o.x, pad.z + o.z), 3), a0 + i * 30 + 180); } if (sami != null) { var o = Quaternion.Euler(0, a0 - 28, 0) * Vector3.forward * 4.6f; sami.transform.position = CityStand(new Vector2(pad.x + o.x, pad.z + o.z), 3); }
            SetObjective(pad, "Kite is waiting"); tourIdleAt = Time.time + 9999; yield return Till(() => !AtBase || Flat(You.transform.position - pad).magnitude < 9, 240); if (!AtBase) yield break;
            // You were faster than they were: nobody says goodbye across a yard.
            yield return Till(() => !AtBase || squad.FindAll(a => a.Active && Flat(a.Pos - pad).magnitude < 7.5f).Count >= Mathf.Min(3, squad.Count), 25); if (!AtBase) yield break;
            var who = new List<(Avatar b, string line)>(); foreach (var a in squad) if (a.Active && a.Who >= 0) who.Add((a.Body, FarewellSays(a.Who))); if (who.Count > 3) who.RemoveRange(3, who.Count - 3); if (sami != null) who.Add((sami, Save.tourSami > 0 ? "I am going to teach again. In a room with a map. You will be a dot on it." : "You came. That is not nothing. Go home now."));
            foreach (var (b, line) in who) { if (!AtBase || b == null) yield break; NpcLine(b, line, 3.8f); yield return new WaitForSeconds(4.1f); }
        }
        static IEnumerator Till(System.Func<bool> done, float most) { for (float t = 0; t < most && !done(); t += Time.deltaTime) yield return null; }
        static string FarewellSays(int who) => who switch
        {
            0 => "I still count to the old number. Now I count to the new one too. It's a better number.", 1 => "Drink water. Sleep. If you wake up at three, that's normal. Call me at three.", 2 => "I'm buying the boat. You're coming on the boat. It's not a question.", 3 => "I'm glad it was you walking in front.",
            _ => new[] { "See you when I see you. Sooner than that.", "Don't you dare get boring.", "You owe me a dinner somewhere with a door." }[who % 3],
        };

        // ---------- Your own front door ----------

        bool homeTest; bool HomeDue => Save.portMonth && Save.homeComing == 0;
        Avatar homeLove; bool homeScene;
        /// Behind the curtain: not where you left from, but on the path to the door, with whoever's waiting on the step.
        void HomeAtLast()
        {
            Save.homeComing = 1; homeScene = true; if (InCar) ExitCar(); var door = Home.FrontDoor; You.Grid = null; You.Place(door + new Vector3(0, 0, -9.5f), 0); Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = 0; Rig.Snap(); if (Save.minute < 16 * 60 || Save.minute > 19 * 60) Save.minute = 17.6f * 60;
            if (Mochi != null) { Mochi.GoOutside(door + new Vector3(-0.9f, 0, -1.3f)); Mochi.HoldStill(60, You.transform.position); }
            var love = Love; if (love != null) { var l = love.Look; homeLove = Avatar.Spawn(Town.transform, l.Model, l.Skin, l.Hair, 9, 2, love.P.First, -1, 1, 1); homeLove.transform.SetPositionAndRotation(door + new Vector3(0.7f, 0, -1.2f), Quaternion.Euler(0, 180, 0)); homeLove.Play("idle", true, true); }
        }

        IEnumerator HomeScene()
        {
            var door = Home.FrontDoor; string first = Love != null ? Love.P.First : ""; yield return new WaitForSeconds(1.6f); if (Mochi != null) { Mochi.Bark(); yield return new WaitForSeconds(0.5f); Mochi.Release(); Mochi.HoldStill(30, You.transform.position); }
            // He can't wait for you to get there.
            for (float t = 0; t < 4 && Mochi != null; t += Time.deltaTime) { var to = Flat(You.transform.position - Mochi.transform.position); if (to.magnitude < 2.7f) break; if (to.magnitude < 7) Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 13, Time.deltaTime * 3); Mochi.transform.rotation = Quaternion.LookRotation(to); Mochi.transform.position += to.normalized * Mathf.Min(to.magnitude, 5.2f * Time.deltaTime); Mochi.Gallop(); yield return null; }
            if (Mochi != null) { Mochi.Release(); Mochi.Trick(); Hud.Say("Mochi has forgotten how to stop.", Hud.Gold, 3.2f); } yield return new WaitForSeconds(1.2f);
            if (homeLove != null)
            {
                yield return Till(() => homeLove == null || Flat(You.transform.position - homeLove.transform.position).magnitude < 2.6f, 60); if (homeLove != null) { HandsOf(homeLove).Set(PocketPet.Gesture.Kind.Wave); NpcLine(homeLove, "You said three months. It's been three months and I left the porch light on for all of it.", 4.6f); yield return new WaitForSeconds(4.8f); HandsOf(homeLove).Set(PocketPet.Gesture.Kind.None); NpcLine(homeLove, "You smell terrible. Come in.", 3); Save.needs[(int)Need.Social] = Save.needs[(int)Need.Fun] = 100; yield return new WaitForSeconds(2.6f); }
                for (float t = 0; t < 2.4f && homeLove != null; t += Time.deltaTime) { var to = Flat(door + Vector3.forward * 0.9f - homeLove.transform.position); if (to.magnitude < 0.2f) break; homeLove.transform.rotation = Quaternion.LookRotation(to); homeLove.transform.position += to.normalized * 1.5f * Time.deltaTime; homeLove.Play("walk", false, true); yield return null; } if (homeLove != null) Destroy(homeLove.gameObject);
            }
            else { Hud.Say("The mail's in. The lawn's long. Nothing's on fire.", Hud.Gold, 4); yield return new WaitForSeconds(4); }
            Save.homeComing = 2; homeScene = false; var crew = HomeCrew; yield return new WaitForSeconds(2); if (crew.Count > 0) Notify("job", SquadFaces[crew[0].who].Name, crew.Count == 1 ? "I'm in town. If you've got something that needs doing, and it's stupid, call me first." : "We're in town, " + crew.Count + " of us. If you've got something that needs doing, and it's stupid, call us first.", "Good", () => { }); if (!Shooting) Save.Write();
        }

        // ---------- The ones who come home with you ----------

        /// Whoever trusts you enough moved to your city: they come along on a raid, and don't want paying for it.
        internal List<SquadHand> HomeCrew { get { var l = Save.portMonth ? OnPayroll.FindAll(h => h.trust >= 60) : new List<SquadHand>(); l.Sort((a, b) => b.trust - a.trust); if (l.Count > 3) l.RemoveRange(3, l.Count - 3); return l; } }

        /// The shelf in the gun room: a ship's bell, a scarf, a door with a bird on it, a cup and a stone.
        Transform trophyShelf;
        void HangTrophies()
        {
            if (!Save.portMonth || trophyShelf != null || SecretRoom == null) return; trophyShelf = WarProps.Put("trophies", SecretRoom.TrophyWall); trophyShelf.localPosition = Vector3.zero;
        }
    }
}
