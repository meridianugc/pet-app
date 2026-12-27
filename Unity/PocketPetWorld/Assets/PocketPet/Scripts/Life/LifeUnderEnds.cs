using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// All eight photos on the wall, and what you do about it. Expose it: the front page, crowds with cameras on every level and
    /// a cut of the tours. Join it: the tenth chair, your own robe and a favor every week. Take it over: every building, the
    /// train, the jet and the takings are yours. You can change your mind after a week.
    public partial class Life
    {
        const int StoryPay = 60000, NightTakings = 5000, EndWait = 7;
        bool Exposed => Save.underEnd == 1;
        bool Member => Save.underEnd == 2;
        bool Boss => Save.underEnd == 3;
        /// Nobody down there stops you any more.
        bool FreeBelow => Save.underEnd > 0;
        int TourPay => Mathf.Min(9000, 4000 + 500 * Mathf.Max(0, Save.day - Save.underEndDay));

        // ---------- Three pictures ----------

        static GameObject FrontPage(Transform p) => Prop(p, k =>
        {
            var paper = Shapes.Mat(Shapes.Hex("#E9E3D2"), 0.15f); var ink = Shapes.Mat(Shapes.Hex("#23211E"), 0.1f); var grey = Shapes.Mat(Shapes.Hex("#8B8577"), 0.1f); var r = Quaternion.Euler(-14, 0, 0); Vector3 A(float x, float y, float z = 0.012f) => r * new Vector3(x, y, z) + Vector3.up * 0.05f; void B(Material m, float x, float y, float w, float h, float z = 0.012f) => k.Box(m, A(x, y, z), new Vector3(w, h, 0.012f), r, Vector2.one, true, true);
            B(paper, 0, 0.6f, 0.9f, 1.2f, 0); B(ink, 0, 1.09f, 0.78f, 0.1f); B(ink, 0, 0.98f, 0.78f, 0.012f); B(ink, 0, 0.88f, 0.7f, 0.07f); B(ink, 0, 0.78f, 0.5f, 0.07f); B(grey, -0.18f, 0.5f, 0.4f, 0.36f); B(Shapes.Mat(Shapes.Hex("#4F8E3F"), 0.4f), -0.18f, 0.47f, 0.14f, 0.2f, 0.02f); foreach (int s in new[] { -1, 1 }) B(Shapes.Glow(Shapes.Hex("#FFD23C")), -0.18f + s * 0.035f, 0.52f, 0.025f, 0.02f, 0.03f);
            for (int i = 0; i < 9; i++) B(grey, 0.24f, 0.66f - i * 0.045f, i == 8 ? 0.2f : 0.34f, 0.016f); for (int i = 0; i < 5; i++) B(grey, 0, 0.24f - i * 0.045f, 0.78f, 0.016f);
        });

        static GameObject TenthChair(Transform p) => Prop(p, k =>
        {
            var wood = Look.Wood("#4A2C1C", 1); var red = Shapes.Mat(Shapes.Hex("#7E1C2C"), 0.2f); var gold = Shapes.Mat(Shapes.Hex("#CDA24B"), 0.85f); k.Box(red, new Vector3(0, 0.5f, 0), new Vector3(0.6f, 0.12f, 0.58f), 0, 0.5f, true, true); k.Box(wood, new Vector3(0, 0.4f, 0), new Vector3(0.68f, 0.1f, 0.64f), 0, 0.5f, true, true); k.Box(wood, new Vector3(0, 0.98f, -0.3f), new Vector3(0.68f, 1.14f, 0.08f), 0, 0.5f, true, true); k.Box(red, new Vector3(0, 0.98f, -0.25f), new Vector3(0.5f, 0.86f, 0.04f), 0, 0.5f, true, true);
            foreach (int s in new[] { -1, 1 }) { foreach (int z in new[] { -1, 1 }) k.Box(wood, new Vector3(s * 0.29f, 0.18f, z * 0.27f), new Vector3(0.08f, 0.36f, 0.08f), 0, 0.5f); k.Box(wood, new Vector3(s * 0.33f, 0.76f, 0.02f), new Vector3(0.07f, 0.06f, 0.56f), 0, 0.5f, true, true); k.Box(wood, new Vector3(s * 0.33f, 0.62f, 0.26f), new Vector3(0.06f, 0.24f, 0.06f), 0, 0.5f); k.Cyl(gold, new Vector3(s * 0.3f, 1.55f, -0.3f), 0.05f, 0.08f, 12); k.Dome(gold, new Vector3(s * 0.3f, 1.63f, -0.3f), 0.05f, 0.06f, 12, 4); } Workplace.Lizard(k, gold, new Vector3(0, 1.1f, -0.225f), Quaternion.Euler(0, 180, 90), 0.5f);
        });

        /// Eight floors on one shaft, and a crown on top.
        static GameObject WholePlace(Transform p) => Prop(p, k =>
        {
            string[] c = { "#E3B32E", "#8C949B", "#D8C46A", "#7E1C2C", "#3E6E8E", "#4F9A5A", "#5E3FA8", "#D9652E" }; var dark = Shapes.Mat(Shapes.Hex("#2B2F36"), 0.4f); k.Box(Shapes.Glow(Shapes.Hex("#FFE2A8")), new Vector3(0, 0.7f, 0), new Vector3(0.1f, 1.4f, 0.1f), 0, 0.5f, true, true);
            for (int i = 0; i < 8; i++) { float y = 1.32f - i * 0.175f; k.Box(dark, new Vector3(0, y, 0), new Vector3(0.94f, 0.035f, 0.62f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex(c[i]), 0.35f), new Vector3(i % 2 == 0 ? -0.24f : 0.24f, y + 0.07f, 0), new Vector3(0.34f, 0.1f, 0.46f), 0, 0.5f, true, true); }
            for (int i = 0; i < 1; i++) Scales.CrownShape(k, new Vector3(0, 1.45f, 0));
        });

        // ---------- The choice ----------

        void EndingDial()
        {
            int left = Save.underEnd == 0 ? 0 : EndWait - (Save.day - Save.underEndDay); bool king = Save.kingState >= 2; string Wait(int n) => Save.underEnd == n ? "This is the one you picked." : left > 0 ? "You can change your mind in " + left + (left == 1 ? " day." : " days.") : null;
            Hud.OpenDial("All eight", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Expose it", Tag = "+$" + StoryPay.ToString("N0"), ModelKey = "endpage", Model = FrontPage, Tint = Shapes.Hex("#3C7DD9"), Current = Exposed, Enabled = Wait(1) == null, Sub = Wait(1) ?? "The front page. Crowds with cameras on every level, and a cut of the tours every day.", Pick = () => EndIt(1) },
                new RadialDial.Item { Label = "Join it", Tag = "A favor a week", ModelKey = "endchair", Model = TenthChair, Tint = Shapes.Hex("#7E1C2C"), Current = Member, Enabled = Wait(2) == null, Sub = Wait(2) ?? "Burn the string, keep the photos. The tenth chair, your own robe, and one favor every week.", Pick = () => EndIt(2) },
                new RadialDial.Item { Label = "Take it over", Tag = "All of it", ModelKey = "endplace", Model = WholePlace, Tint = Shapes.Hex("#D9A93A"), Current = Boss, Enabled = Wait(3) == null && king, Sub = Wait(3) ?? (king ? "Lost Avenue, the bank, the black market, the train, the jet and Suite 4. $" + NightTakings.ToString("N0") + " a night on top." : "Not while there's a king. Bring him his crown back, or beat him."), Pick = () => EndIt(3) },
            }, new RadialDial.Options { Icon = "puzzle-piece", Text = Save.underEnd == 0 ? "Eight photos, one string. So that's what they've been sitting on. Now what?" : "Eight photos, and what you did about them.", Confirm = true });
        }

        void EndIt(int n)
        {
            if (Save.underEnd == n) return; bool first = Save.First("underend" + n);
            // What you were only running goes back to whoever had it. What you bought stays yours.
            if (Boss) { Save.blockOwned = Save.underHad & 31; Save.arkSuite = (Save.underHad & 32) != 0; Save.deepPass = (Save.underHad & 64) != 0; }
            Save.underEnd = n; Save.underEndDay = Save.day; Save.underFavorDay = -99; Save.favorRun = false; Sfx("jingle_skill", 0.9f); Burst(You.Head, Hud.Gold); Save[Need.Fun] = 100;
            string me = DoorNameNow;
            if (n == 1)
            {
                PaperPanel.Open(this, "IT WAS UNDER THE AIRPORT", "", "Eight floors. A street with no sky, a jet with no number, and a king who asked our reporter if she'd eaten.\n\nThe pictures were found by " + me + ", who \"just wanted to know where the bags went\".\n\nThe airport had no comment. Then it had a gift shop.\n\nTours leave from the old stone every 20 minutes.", "SPECIAL EDITION, SOLD OUT BY NOON", 28);
                if (first) StartCoroutine(After(4, () => Earn(StoryPay, "The story of the year"))); HallQueue(airHall);
            }
            else if (n == 2)
            {
                PaperPanel.Open(this, "THE TENTH CHAIR", "", "To " + me + ":\n\nWe were going to send a car, but you know the way.\n\nThe robe is on the last hook. It's yours, it has your name in it, and nobody will ever ask you where you're going.\n\nOne vote a day. One favor a week. One rule: whoever finishes the pot makes the next one.", "Nine signatures, and a claw mark", 13);
            }
            else
            {
                Save.underHad = Save.blockOwned | (Save.arkSuite ? 32 : 0) | (Save.deepPass ? 64 : 0); Save.blockOwned = 31; Save.arkSuite = Save.deepPass = true;
                PaperPanel.Open(this, "UNDER NEW MANAGEMENT", "", "All staff, all floors:\n\nFrom tonight everything below the great hall answers to " + me + ". That means the street and its bank, the market, the train, the suite and the thing in the hangar that isn't there.\n\nThe jet's crew will load half as much again. The buyer will take whatever you bring.\n\nThe pie stays.", "Signed: the Commission, the king, and Marge", 14);
            }
            if (!Shooting) Save.Write();
        }

        /// Every morning, what the place did overnight.
        void UnderNewDay()
        {
            if (Exposed) { Save.money += TourPay; Toast("The underground tours paid you $" + TourPay.ToString("N0") + "."); }
            else if (Boss) { Save.money += NightTakings; Toast("The underground's takings: $" + NightTakings.ToString("N0") + "."); }
            else if (Member && Save.day - Save.underFavorDay == EndWait) Toast("The Commission owes you a favor again.");
        }

        // ---------- The tenth chair ----------

        void FavorDial(Workplace w)
        {
            Hud.OpenDial("One favor", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "An envelope", Tag = "+$15,000", Icon = "money-with-wings", Sub = "From a fund for a tunnel that was never dug.", Pick = () => Favor(w, "The envelope is under your chair. It has been there since Tuesday.", () => Earn(15000, "A favor from the table")) },
                new RadialDial.Item { Label = "Lose the file", Icon = "police-car-light", Enabled = Save.heat > 0 || Save.wanted > 0, Sub = Save.heat > 0 || Save.wanted > 0 ? "Every police computer forgets your name for the afternoon. Heat to zero." : "Nobody's looking for you.", Pick = () => Favor(w, "File? What file?", () => { Save.heat = 0; Save.wanted = 0; Toast("Heat 0. Nobody up there has ever heard of you."); }) },
                new RadialDial.Item { Label = "Clear the sky", Icon = "night-with-stars", Sub = "Your next night run in the black jet brings in twice as much.", Pick = () => Favor(w, "The radar will be down for cleaning. For as long as you like.", () => { Save.favorRun = true; Toast("Your next night run counts double."); }) },
            }, new RadialDial.Options { Icon = "handshake", Text = "One a week. Nobody writes it down.", Confirm = true });
        }

        void Favor(Workplace w, string says, Action does) { Save.underFavorDay = Save.day; councilAt = Time.time + 6; AirSounds.Under("gavel", 0.8f); NpcLine(w.Members.Count > 3 ? w.Members[3] : null, says, 4); does(); }

        /// How much more the jet brings in tonight.
        float NightMore() { float k = Boss ? 1.5f : 1; if (Save.favorRun) { Save.favorRun = false; k *= 2; } return k; }

        // ---------- Crowds ----------

        static readonly string[] CrowdModels = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Casual_Bald", "OldClassy_Female", "Casual2_Male" };
        static readonly string[] CrowdSays = { "Is that a REAL lizard?", "My cousin said this was a parking garage.", "Do they validate?", "I paid forty dollars and it's the best forty dollars I ever paid.", "Smile! No, you, with the tail!", "Where's the gift shop?" };
        readonly List<Avatar> tourists = new List<Avatar>(); float touristAt;

        /// People with phones, wherever there's room to stand and something to look at. A few of them wander.
        void LetThemIn(Workplace w)
        {
            tourists.Clear(); if (!Exposed || w == null || w.Grid == null || w.UnderLevel == 3 || w.UnderLevel == 0) return;
            var rng = new System.Random(w.UnderLevel * 31 + Save.day); var g = w.Grid; bool Ok(Vector3 p) => g.Walkable(HouseGrid.ToCell(p)); bool Room(Vector3 p) => Ok(p) && Ok(p + Vector3.right * 0.9f) && Ok(p + Vector3.left * 0.9f) && Ok(p + Vector3.forward * 0.9f) && Ok(p + Vector3.back * 0.9f); var lift = Flat(w.LiftStand); var taken = new List<Vector3>();
            foreach (var t in w.St.Values) taken.Add(Flat(t.Stand)); int still = 0, moving = 0; var from = HouseGrid.ToCell(lift);
            for (int tries = 0; tries < 500 && (still < 5 || moving < 2); tries++)
            {
                var p = Flat(w.O) + new Vector3(Mathf.Floor((float)rng.NextDouble() * w.W) + 0.5f, 0, Mathf.Floor((float)rng.NextDouble() * w.D) + 0.5f); if (!Room(p) || Flat(p - lift).magnitude < 4.5f || taken.Exists(q => Flat(q - p).sqrMagnitude < 3.2f)) continue;
                var way = g.FindPath(from, HouseGrid.ToCell(p)); if (way == null || way.Count == 0 || way[way.Count - 1] != HouseGrid.ToCell(p)) continue; int look = rng.Next(60);
                if (moving < 2 && w.Motion != null)
                {
                    bool done = false; foreach (var d in new[] { Vector3.right, Vector3.forward }) { float far = 0; while (far < 13 && Room(p + d * (far + 0.5f))) far += 0.5f; if (far < 6) continue; int had = w.Motion.transform.childCount; w.Motion.Walker(p, p + d * far, CrowdModels[look % 6], look, (float)rng.NextDouble(), false); moving++; taken.Add(p); for (int i = had; i < w.Motion.transform.childCount; i++) if (w.Motion.transform.GetChild(i).TryGetComponent<Avatar>(out var a)) tourists.Add(a); done = true; break; }
                    if (done) continue;
                }
                if (still >= 5) continue; Thing see = null; foreach (var t in w.St.Values) if (see == null || Flat(t.transform.position - p).sqrMagnitude < Flat(see.transform.position - p).sqrMagnitude) see = t; var face = see != null ? Flat(see.transform.position - p) : Vector3.forward;
                var who = Avatar.Spawn(w.transform, CrowdModels[look % 6], look % 6, look % 8, look % 5, look % 4, "Tourist"); who.transform.SetPositionAndRotation(p, Quaternion.LookRotation(face.sqrMagnitude > 0.1f ? face : Vector3.forward)); who.Play("idle", false, true); (who.GetComponent<PocketPet.Gesture>() ?? who.gameObject.AddComponent<PocketPet.Gesture>()).Set(still % 3 == 2 ? PocketPet.Gesture.Kind.Point : PocketPet.Gesture.Kind.Film, null, true); tourists.Add(who); taken.Add(p); still++;
            }
        }

        void CrowdTick()
        {
            if (tourists.Count == 0 || Time.time < touristAt || You.Current != null || Hud.Busy) return; var me = You.transform.position; Avatar near = null; float best = 5; foreach (var a in tourists) { if (a == null || !a.gameObject.activeInHierarchy) continue; float d = Flat(a.transform.position - me).magnitude; if (d < best) { best = d; near = a; } }
            if (near == null) { touristAt = Time.time + 1; return; } touristAt = Time.time + 17; AirSounds.Under("shutter_click", 0.5f); NpcLine(near, CrowdSays[Save.nestTalks++ % CrowdSays.Length], 3.4f);
        }

        GameObject hallQueue;

        /// The line for the tour, by the old stone in the great hall, with a guide holding a flag.
        void HallQueue(Workplace w)
        {
            if (!Exposed || w == null || w.Unfinished || w.Id != "greathall" || hallQueue != null) return; hallQueue = new GameObject("The tour"); hallQueue.transform.SetParent(w.transform, false); var on = hallQueue.transform;
            Town.Sign(w.O + new Vector3(9, 2.95f, 65.3f), 180, "SEE WHAT'S UNDER YOUR FEET", "#5B3FA8", 3.4f, 0.42f, on); Town.Sign(w.O + new Vector3(9, 2.52f, 65.3f), 180, "TOURS EVERY 20 MINUTES  ·  KING PERMITTING", "#20262B", 3.4f, 0.26f, on);
            int n = 0; for (float x = 12.5f; x < 24 && n < 6; x += 1.1f) { var p = Flat(w.O) + new Vector3(x, 0, 63.6f + (n % 2) * 0.25f); if (!w.Grid.Walkable(HouseGrid.ToCell(p))) continue; var a = Avatar.Spawn(on, CrowdModels[n % 6], (n * 5 + 1) % 6, (n * 3 + 2) % 8, n % 5, n % 4, n == 0 ? "Tour guide" : "Tourist"); a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, n == 0 ? 90 : 270, 0)); a.Play("idle", false, true); var g = a.gameObject.AddComponent<PocketPet.Gesture>(); g.Set(n == 0 ? PocketPet.Gesture.Kind.Talk : n % 3 == 1 ? PocketPet.Gesture.Kind.Text : n % 3 == 2 ? PocketPet.Gesture.Kind.Arms : PocketPet.Gesture.Kind.Film, null, true); n++; }
            var k = new Kit(); var brass = Shapes.Mat(Shapes.Hex("#C9A65A"), 0.85f); var rope = Shapes.Mat(Shapes.Hex("#7E1C2C"), 0.2f); Vector3 last = Vector3.zero; for (int i = 0; i < 5; i++) { var p = w.O + new Vector3(12.2f + i * 1.9f, 0, 62.7f); if (!w.Grid.Walkable(HouseGrid.ToCell(p))) { last = Vector3.zero; continue; } k.Cyl(brass, p, 0.16f, 0.03f, 16); k.Cyl(brass, p, 0.025f, 0.95f, 10); k.Dome(brass, p + Vector3.up * 0.95f, 0.045f, 0.045f, 10, 3); if (last != Vector3.zero) for (int j = 0; j < 8; j++) { Vector3 On(float t) => Vector3.Lerp(last, p, t) + Vector3.up * (0.88f - Mathf.Sin(t * Mathf.PI) * 0.18f); k.Tube(rope, On(j / 8f), On((j + 1) / 8f), 0.022f, 7, false); } last = p; } k.Build(on, "Rope", false);
        }
    }
}
