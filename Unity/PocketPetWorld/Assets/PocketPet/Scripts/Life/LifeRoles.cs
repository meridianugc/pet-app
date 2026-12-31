using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What you are on a contract. Six roles, each with its own gun and something the others can't do; you pick one on day eight at
    /// Dry Lake and can learn a second between contracts. Here too: the man from Harrow who has been watching you shoot.
    public partial class Life
    {
        const int Pointman = 0, Breacher = 1, Marksman = 2, Gunner = 3, FieldMedic = 4, DroneHand = 5; const int SecondRolePrice = 1500;
        static readonly (string name, string gun, string does)[] Roles =
        {
            ("Pointman", "m4a1", "First through everything. You shoot straight on the move, and anyone within 18 meters shows on your map"),
            ("Breacher", "benelli_m4", "Shotgun and six charges instead of three. Doors you kick stun the room for longer"),
            ("Marksman", "m14", "One round, one man, a long way off. Your aim barely moves"),
            ("Machine gunner", "m249", "A belt of two hundred. It climbs half as much, and they keep their heads down when it talks"),
            ("Medic", "m4a1", "You get your people up on the spot, and plates go in twice as fast"),
            ("Drone operator", "m4a1", "Five drones instead of two, and each one stays up for 45 seconds"),
        };

        static string RoleName(int k) => k >= 0 && k < Roles.Length ? Roles[k].name : "Day 8";
        /// On a contract as this, by either of your roles.
        bool RoleIs(int k) => OnContract && !lakeOn && (Save.role == k || Save.role2 == k);
        int RoleGun(int k) => k >= 0 && k < Roles.Length ? GunKey(Roles[k].gun) : GunKey("m4a1");
        float PlateSeconds => RoleIs(FieldMedic) ? PlateTime / 2 : PlateTime;

        List<RadialDial.Item> RoleItems(System.Action<int> pick)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Roles.Length; i++) { int k = i; var r = Roles[i]; items.Add(new RadialDial.Item { Label = r.name, Art = i == FieldMedic ? ActIcons.Art("syringe") : i == DroneHand ? Icons.Get("drone") : i == Breacher ? Icons.Get("charge") : GunArt.Shape(i == Pointman ? "m4a1" : r.gun), Sub = r.does, Current = Save.role == k || Save.role2 == k, Pick = () => pick(k) }); }
            return items;
        }

        /// Day eight: no test. They ask, you answer.
        void RoleDay()
        {
            lakeNoGun = true; LakeStand(34.5f, 9.5f, 0); Post(0, 34.4f, 12.2f, 180); Post(1, 32.4f, 11.6f, 160); Post(2, 36.6f, 11.4f, 200); Post(3, 37, 10, 230); if (objBeacon != null) objBeacon.SetActive(false); objectiveText = "The briefing tent"; ShowObjective(); StartCoroutine(AskRole());
        }

        IEnumerator AskRole()
        {
            yield return new WaitForSeconds(1.8f); Radio("Dalton", "Sit. Tell me what you are.", 2.2f); yield return new WaitForSeconds(2.2f); if (!lakeOn || lakeDay != LakeRole) yield break;
            Hud.OpenDial("Your role", RoleItems(k =>
            {
                if (Save.role2 == k) Save.role2 = -1; Save.role = k; Save.lakeDay = Mathf.Max(Save.lakeDay, LakeRole + 1); Sfx("jingle_skill", 0.7f); if (!Shooting) Save.Write(); LakeGo(LakeRaid);
            }), new RadialDial.Options { Icon = "busts-in-silhouette", MustPick = true, Confirm = true, Text = "Eight days of dust, and Dalton finally sits down across from you with a pencil.\n\n\"Everybody here can shoot. When it goes wrong I need to know who's doing what. You can learn a second one later. Pick the one you'd want to be good at.\"" });
        }

        /// Between contracts: another one, for money and an afternoon.
        void OpenSecondRole()
        {
            Hud.OpenDial("Second role", RoleItems(k =>
            {
                if (k == Save.role) { Toast("That one's already yours.", true); return; } if (!CanBuy(Save, SecondRolePrice)) { Toast("The course costs $" + SecondRolePrice.ToString("N0") + ".", true); return; }
                Spend(SecondRolePrice, "Harrow training"); Save.role2 = k; Sfx("jingle_skill", 0.7f); Hud.Say(Roles[k].name + ". You keep both.", Hud.Gold, 2.6f); if (!Shooting) Save.Write();
            }), new RadialDial.Options { Icon = "graduation-cap", Confirm = true, Text = "An afternoon with somebody who does it for a living, $" + SecondRolePrice.ToString("N0") + ". You keep your first role and its gun, and get what the second one can do." + (Save.role2 >= 0 ? " It takes the place of " + RoleName(Save.role2).ToLowerInvariant() + "." : "") });
        }

        // ---------- The phone ----------

        /// From the phone: what Harrow has for you.
        void OpenHarrow()
        {
            var items = new List<RadialDial.Item>(); bool karsaOpen = Selected || Save.contracts > 0; if (Save.homeComing == 2) items.Add(CompanyItem());
            if (!Selected) { int day = Mathf.Clamp(Save.lakeDay, 0, LakeRaid); if (day == 0 && Veteran) day = 1; var d = LakeDays[day]; items.Add(new RadialDial.Item { Label = Save.lakeDay == 0 ? "Selection" : d.name, Icon = Save.lakeDay == 0 ? "tent" : d.icon, Tag = Save.lakeDay == 0 ? "Ten days" : d.day, Sub = Save.lakeDay == 0 ? (Veteran ? "Dry Lake. Your service counts: no shooting test, and $100 more a day" : "Dry Lake, in the desert. What you score sets your day rate") : d.brief, Pick = () => GoToLake() }); }
            if (karsaOpen)
            {
                if (Save.contracts > 0) { items.Add(new RadialDial.Item { Label = "Post Nine", Icon = "tent", Tag = Save.portMonth ? "Three months done" : Save.tourThree > 0 ? "Month three, day " + Mathf.Min(TourToday, TourDays) : Save.passMonth ? "Month two done" : Save.tourTwo > 0 ? "Month two, day " + Mathf.Min(TourToday, TourDays) : Save.tourMonth ? "Month one done" : "Day " + Mathf.Min(Save.tourDay + 1, TourDays) + " of " + TourDays, Sub = "Your bunk, the map table, the jobs on it, and the gate", Pick = GoToPost }); items.Add(new RadialDial.Item { Label = "Go in alone", Icon = "man-standing", Tag = Save.aloneBest > 0 ? "Best $" + Save.aloneBest.ToString("N0") : "Nobody pays", Sub = "No squad, no radio. Three stashes, and everybody wants you dead", Pick = OpenAlone }); }
                items.Add(new RadialDial.Item { Label = "Fly to Karsa", Icon = "airplane", Tag = "+$" + ContractPay.ToString("N0"), Sub = "One street, four of ours with you. Clear it to the clock tower", Pick = () => GoToKarsa(false) });
                items.Add(new RadialDial.Item { Label = "Karsa at night", Art = Icons.Get("goggles"), Tag = "+$" + (ContractPay + NightPay).ToString("N0"), Sub = "The same street in the dark. You get the goggles", Pick = () => GoToKarsa(true) });
            }
            if (karsaOpen && OldSquadAbout) items.Add(new RadialDial.Item { Label = "Your old squad", Icon = "handshake", Sub = "Cole, Okafor, Ruiz and Lindqvist are out, and back in town. Harrow says yes if they do", Pick = OpenOldSquad });
            int gun = RoleGun(Save.role); items.Add(new RadialDial.Item { Label = "Your gun", Art = GunArt.Shape(Arms.Guns[gun].Key), Sub = Save.role >= 0 ? Roles[Save.role].name + ": " + Arms.Guns[gun].Name + ". Sights, barrels, grips and magazines" : "Sights, barrels, grips and magazines, before you fly", Pick = () => OpenGunBench(new List<int> { gun }, gun) });
            if (Selected) items.Add(new RadialDial.Item { Label = "Second role", Icon = "graduation-cap", Tag = Save.role2 >= 0 ? RoleName(Save.role2) : "$" + SecondRolePrice.ToString("N0"), Enabled = Save.contracts > 0, Sub = Save.contracts > 0 ? "Learn what somebody else in the team does" : "After your first contract", Pick = OpenSecondRole });
            if (Save.lakeDay > 0) items.Add(new RadialDial.Item { Label = "Dry Lake", Icon = "tent", Tag = "$" + (Save.dayRate > 0 ? Save.dayRate : DayRateNow()) + " a day", Sub = "Any day over again. Only your best scores count", Pick = OpenLakeDays });
            items.Add(new RadialDial.Item { Label = "Not today", Icon = "door", Pick = () => { } });
            Hud.OpenDial("Harrow Group", items, new RadialDial.Options { Icon = "shield", Text = Selected ? "\"Karsa, in Varos. The Ash Column held this street until last week, and we've been told it's empty. Walk it to the clock tower and make sure.\"" + (Save.dayRate > 0 ? "\n\nYou're on $" + Save.dayRate + " a day. It's four days' work." : "") : Save.lakeDay == 0 ? "\"We look after people in places nobody else goes. It pays by the day, and it pays well, and there's a reason for that.\n\nBefore any of it there's ten days in the desert, so we know what we're buying.\"" : "\"Your bunk's still made. Come back when you're ready to go on.\"" });
        }

        // ---------- The man at the range ----------

        Avatar recruiter; Workplace recruiterRoom;

        /// A good round at the indoor range, and somebody has been standing behind you.
        void SeenShooting(int accuracy, int hits) { if (Save.harrowCard || Save.contracts > 0 || Save.lakeDay > 0 || recruiter != null || ShopIn == null || accuracy < 45 || hits < 6) return; StartCoroutine(RecruiterComes()); }

        IEnumerator RecruiterComes()
        {
            var room = ShopIn; recruiterRoom = room; while (Hud.Busy) yield return null; yield return new WaitForSeconds(0.7f); if (ShopIn != room || rangeOn) yield break;
            var me = You.transform.position; Vector3 at = me; bool found = false; for (int i = 0; i < 24 && !found; i++) { var q = me + Quaternion.Euler(0, 180 + (i % 2 == 0 ? 1 : -1) * i * 7, 0) * (Quaternion.Euler(0, You.transform.eulerAngles.y, 0) * Vector3.forward) * (i < 12 ? 3.4f : 2.2f); if (room.Grid.Walkable(HouseGrid.ToCell(q))) { at = q; found = true; } }
            if (!found) yield break; recruiter = Avatar.Spawn(room.transform, "Casual_Bald", 2, 1, 9, 2, "Somebody from Harrow"); recruiter.transform.position = at; var stop = me + Flat(at - me).normalized * 1.5f;
            for (float t = 0; t < 4 && ShopIn == room && Flat(recruiter.transform.position - stop).magnitude > 0.1f; t += Time.deltaTime) { var to = Flat(stop - recruiter.transform.position); recruiter.transform.position += to.normalized * Mathf.Min(1.35f * Time.deltaTime, to.magnitude); recruiter.transform.rotation = Quaternion.LookRotation(to); recruiter.Play("walk", false, true); yield return null; }
            if (ShopIn != room) { RecruiterGoes(); yield break; } recruiter.Play("idle", false, true); recruiter.transform.rotation = Quaternion.LookRotation(Flat(me - recruiter.transform.position)); NpcLine(recruiter, "Somebody taught you that, or nobody did. Either way.", 3); yield return new WaitForSeconds(2.8f); while (Hud.Busy) yield return null; if (ShopIn != room) { RecruiterGoes(); yield break; }
            Hud.OpenDial("The man behind you", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Take the card", Icon = "envelope", Sub = "It has a shield on it and one phone number", Pick = () => { Save.harrowCard = true; Sfx("jingle_skill", 0.6f); Hud.Say("Harrow Group is on your phone.", Hud.Gold, 3); if (!Shooting) Save.Write(); } },
                new RadialDial.Item { Label = "Call him now", Icon = "telephone-receiver", Sub = "He's standing right there, but fine", Pick = () => { Save.harrowCard = true; if (!Shooting) Save.Write(); OpenHarrow(); } },
                new RadialDial.Item { Label = "Not my thing", Icon = "waving-hand", Sub = "The number stays on your phone if you change your mind", Pick = () => { Save.harrowCard = true; if (!Shooting) Save.Write(); } },
            }, new RadialDial.Options { Icon = "shield", Text = "Boots too good for this neighborhood. He holds out a card without quite looking at you.\n\n\"Dalton. I work for the Harrow Group. We send small teams to bad places and pay them properly. Ten days in the desert first, on us. Most people go home on the second night.\"" });
            while (Hud.Busy) yield return null; var from = recruiter.transform.position; for (float t = 0; t < 3.5f && recruiter != null && ShopIn == room; t += Time.deltaTime) { var way = Flat(from - You.transform.position).normalized; var q = recruiter.transform.position + way * 1.35f * Time.deltaTime; if (!room.Grid.Walkable(HouseGrid.ToCell(q + way * 0.3f))) break; recruiter.transform.position = q; recruiter.transform.rotation = Quaternion.Slerp(recruiter.transform.rotation, Quaternion.LookRotation(way), Time.deltaTime * 6); recruiter.Play("walk", false, true); yield return null; }
            if (recruiter != null) recruiter.Play("idle", false, true); while (ShopIn == room) yield return null; RecruiterGoes();
        }

        void RecruiterGoes() { if (recruiter != null) Destroy(recruiter.gameObject); recruiter = null; recruiterRoom = null; }
    }
}
