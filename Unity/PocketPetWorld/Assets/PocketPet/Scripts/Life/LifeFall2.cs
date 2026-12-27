using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Act 1, missions four to six: Vic's shed in the dark, three corners taken back, and a detective with a wall about you.
    public partial class Life
    {
        // ---------- 4. Lights Out ----------

        IEnumerator LightsCall()
        {
            yield return Tell(OldVic, "They cut the power to the shed. I'm sitting in the dark here.");
            yield return Tell(OldVic, "There's a van at the gate. There's another van. That's a lot of vans.");
            yield return Tell(OldVic, "I've known you since you sold out of a backpack. Come get me.");
        }

        IEnumerator LightsHold()
        {
            var shed = VicAt + new Vector3(0.6f, 0, 1.1f); Goal("light-bulb", "Get to Vic at the old shed", shed, "Old shed"); while (Flat(MePos - shed).magnitude > 80) yield return null;
            var vic = Cast(OldVic, Spot(shed, 0.3f), 0); GunPose.On(vic).Crouch = 1; if (this.vic != null) this.vic.gameObject.SetActive(false); var way = Flat(MePos - shed); way = way.magnitude < 3 ? Vector3.forward : way.normalized; Mark(Spot(shed + way * 14, 0.7f), Yaw(shed + way * 14, shed));
            var c = Curb(shed + new Vector3(0, 0, -12)); StoryCar("van", "#23262B", c.at, c.yaw); yield return GetTo(shed, 9, true); yield return Tell(OldVic, "Took you long enough! Get down, they're coming round the back!", vic);
            float hp = 1; int wave = 0; float next = Time.time + 1.5f;
            while (true)
            {
                if (Time.time > next && BadLeft == 0)
                {
                    if (wave == 3) break; wave++; int n = 2 + wave; next = Time.time + 1.5f;
                    for (int i = 0; i < n; i++) { float ang = wave == 1 ? 160 + i * 35 : wave == 2 ? 20 + i * 40 : i * 360f / n; Bad(shed + Quaternion.Euler(0, ang, 0) * Vector3.forward * (20 + i * 1.5f), wave == 3 && i == 0 ? 4 : i % 2 == 0 ? 5 : 6, 58 + wave * 4, false); }
                    Hud.Say(wave == 1 ? "Here they come!" : wave == 2 ? "Other side!" : "All of them! All sides!", Hud.Coral, 2.2f); if (wave > 1) NpcLine(vic, wave == 2 ? "There's more by the trees!" : "I hate the park!", 2.4f);
                }
                if (BadLeft > 0) { next = Time.time + 2.5f; foreach (var f in foes) if (f.Story && f.Active) { float d = Flat(f.Pos - shed).magnitude; if (d < 13 && Clear(f.Pos, vic.transform.position)) hp -= Time.deltaTime * 0.011f; if (d < 4) hp -= Time.deltaTime * 0.05f; } }
                if (vic.Limp || hp <= 0) { StoryFail("Vic didn't make it"); yield return null; } if (hp < 0.65f) Tale.style = false; if (Flat(MePos - shed).magnitude > 60) { StoryFail("You left Vic behind"); yield return null; }
                Goal("shield", "Keep them off Vic.  Wave " + Mathf.Max(1, wave) + " of 3"); GoalBar(hp, hp > 0.5f ? Hud.Mint : Hud.Coral); yield return null; chip.localScale = Vector3.one;
            }
            GoalBar(-1, default); Mark(Spot(shed + Vector3.forward * 4, 0.5f), 180);
        }

        IEnumerator LightsAfter()
        {
            foreach (var g in storyOld.ToArray()) if (g != null && g.TryGetComponent<Avatar>(out var o) && o.name == OldVic.Name) { Drop(g); storyOld.Remove(g); }
            var shed = VicAt + new Vector3(0.6f, 0, 1.1f); var vic = Cast(OldVic, Spot(shed, 0.3f), 0); Goal("speech-balloon", "Check on Vic", shed, "Vic"); yield return GetTo(shed, 5, true); yield return Meet(vic);
            yield return Tell(OldVic, "They knew which breaker. They knew where I sit. Only two people know where I sit.", vic); yield return Tell(Me, "You, me and Nico makes three.", You.Look); yield return Tell(OldVic, "Yeah. I was being polite.", vic);
            yield return Choose("Vic", "He's bleeding through his sleeve and pretending he isn't.", ("Send him home", "house", "Out of town until this is over. He'll be safe"), ("Keep him close", "handshake", "He stays, and he hears everything first"));
            if (chose == 0) { Pick_("vic safe", "vic close"); yield return Tell(OldVic, "My sister's got a couch. Fine. But I'm keeping my phone on.", vic); } else { Pick_("vic close", "vic safe"); yield return Tell(OldVic, "Good. I'd be terrible at a farm.", vic); }
            yield return Tell(OldVic, "He's coming for the corners next. You know that.", vic); CloseScene(); if (this.vic != null) this.vic.gameObject.SetActive(true); Drop(vic.gameObject); Save.hp = Mathf.Max(Save.hp, 80);
        }

        // ---------- 5. Block by Block ----------

        IEnumerator BlockCall()
        {
            yield return Tell(OldVic, "Three corners in Maple City. All ours yesterday. All his today.");
            yield return Tell(OldVic, "Nico walked them in. Our own people just stepped aside, because it was Nico.");
            yield return Tell(OldVic, "One's got a boxer. One's got a ledger. One's just got a lot of guns. Take them any way you like.");
        }

        static readonly (Vector3 at, string name, string art, string label, string sub)[] CraneCorners =
        {
            (new Vector3(410, 0, -112), "Pine Avenue", "boxing-glove", "Dutch's corner", "Bare hands. He only respects that"),
            (new Vector3(530, 0, -206), "Liberty Avenue", "open-book", "The ledger", "Take their book and the corner dries up. Quiet pays"),
            (new Vector3(650, 0, -260), "Harbor Avenue", "crossed-swords", "The strongpoint", "Six men and nothing clever about it"),
        };

        Vector3 BlockSpot(int i) => Spot(CraneCorners[i].at + new Vector3(9, 0, 9), 1.4f, false);

        IEnumerator BlockCorners()
        {
            while (Tale.bits != 7)
            {
                var ways = new List<(string, string, string)>(); var which = new List<int>(); for (int i = 0; i < 3; i++) if ((Tale.bits & 1 << i) == 0) { which.Add(i); ways.Add((CraneCorners[i].label, CraneCorners[i].art, CraneCorners[i].sub)); }
                int go = which[0]; if (which.Count > 1) { while (Hud.Busy || InFight) yield return null; yield return Choose("Which corner?", null, ways.ToArray()); go = which[chose]; }
                yield return go == 0 ? BlockFists(BlockSpot(0)) : go == 1 ? BlockLedger(BlockSpot(1)) : BlockGuns(BlockSpot(2));
                Tale.bits |= 1 << go; RaiseFlag(go, true); MarkHere(); if (!Shooting) Save.Write(); GoalBar(-1, default); Goal("crossed-storyFlags", CraneCorners[go].name + " is yours again"); storyOld.AddRange(storyThings); storyThings.Clear(); yield return Hold_(2.5f);
            }
        }

        IEnumerator BlockFists(Vector3 at)
        {
            Goal("boxing-glove", "Take Dutch's corner with your hands", at, CraneCorners[0].name); while (Flat(MePos - at).magnitude > 90) yield return null;
            var dutch = Cast(Dutch, at, Yaw(at, MePos)); var w1 = Thug(Spot(at + new Vector3(3, 0, 1.5f), 0.4f), 250, 1); var w2 = Thug(Spot(at + new Vector3(-2.6f, 0, 2), 0.4f), 120, 3); var way = Flat(MePos - at).normalized; Mark(Spot(at + way * 9, 0.7f), Yaw(at + way * 9, at));
            while (Flat(MePos - at).magnitude > 3.6f || InCar) { if (dutch.Limp) break; yield return null; }
            if (!dutch.Limp)
            {
                ClearWaypoint(false, true); Turn(dutch, MePos); yield return Tell(Dutch, "No guns on my corner. You want it back? Come and take it.", dutch); gunOut = false; var b = StartBrawl(dutch, true);
                if (b != null)
                {
                    b.Hp = b.Full = 118; b.Skill = 0.62f; b.Temper = 1; Goal("boxing-glove", "Put Dutch down"); while (!b.Beaten && b.Now != Scuffle.Do.Quit && dutch != null && !dutch.Limp && brawls.Contains(b)) { GoalBar(b.Hp / b.Full, Hud.Coral); yield return null; }
                    bool ran = !b.Beaten && b.Now != Scuffle.Do.Quit && dutch != null && !dutch.Limp; if (ran) { GoalBar(-1, default); yield return Hold_(1); yield return BlockFists(at); yield break; }
                }
            }
            if (foes.Exists(f => f.Down && f.Story)) Tale.style = false; GoalBar(-1, default); foreach (var w in new[] { w1, w2 }) if (w != null && !w.Limp) Scared.Start(w, Scared.Doing.Run, MePos, Vector3.zero, 14); yield return Tell(Me, "It's my corner. Tell your boss.");
        }

        IEnumerator BlockLedger(Vector3 at)
        {
            Goal("open-book", "Take the ledger. Quiet, if you can", at, CraneCorners[1].name); while (Flat(MePos - at).magnitude > 85) yield return null;
            var t = Prop("Ledger table", at, 0).transform; var wood = Shapes.Mat(Shapes.Hex("#7A5A3E"), 0.3f); Shapes.RoundedBox(t, new Vector3(0, 0.74f, 0), new Vector3(1.3f, 0.06f, 0.75f), wood, "Top", false, 0.02f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Shapes.Box(t, new Vector3(x * 0.58f, 0.36f, z * 0.3f), new Vector3(0.05f, 0.72f, 0.05f), wood, "Leg");
            var book = Shapes.RoundedBox(t, new Vector3(0.1f, 0.8f, 0.05f), new Vector3(0.3f, 0.05f, 0.42f), Shapes.Mat(Shapes.Hex("#6B1F28"), 0.35f), "Ledger", false, 0.01f); Shapes.Box(t, new Vector3(0.1f, 0.8f, 0.052f), new Vector3(0.285f, 0.035f, 0.41f), Shapes.Mat(Shapes.Hex("#EFE8D6"), 0.2f), "Pages"); for (int i = 0; i < 4; i++) Shapes.RoundedBox(t, new Vector3(-0.42f + i % 2 * 0.17f, 0.785f + i / 2 * 0.03f, -0.1f), new Vector3(0.15f, 0.028f, 0.07f), Shapes.Mat(Shapes.Hex("#6E9A6B"), 0.2f), "Cash", false, 0.005f);
            var way = Flat(MePos - at).normalized; Mark(Spot(at + way * 34, 0.8f), Yaw(at + way * 34, at)); for (int i = 0; i < 4; i++) Bad(at + Quaternion.Euler(0, i * 90 + 30, 0) * Vector3.forward * (i == 0 ? 2.6f : 7.5f), i % 2 == 0 ? 5 : 6, 60, true, "Crane's man", at);
            bool got = false, loud = false; StoryReachable(t.gameObject, "ledger", "Their ledger", at + new Vector3(0, 0, -0.85f), 0).Add(new Act { Name = "Take the ledger", Minutes = 1, Anim = "pickup", Loop = false, OnDone = l => got = true });
            while (!got) { if (!loud && StoryLoud) { loud = true; Tale.style = false; Goal("open-book", "They saw you. Get the book anyway", at, "The ledger"); } yield return null; }
            Destroy(book); Goal("running-shoe", "Walk away with it"); while (Flat(MePos - at).magnitude < 36) { GoalBar(Flat(MePos - at).magnitude / 36, Hud.Mint); yield return null; } for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].Story && foes[i].Active) { GiveUp(foes[i]); gaveUpToast = false; }
        }

        IEnumerator BlockGuns(Vector3 at)
        {
            Goal("crossed-swords", "Clear the strongpoint", at, CraneCorners[2].name); while (Flat(MePos - at).magnitude > 80) yield return null;
            var c = Curb(at); StoryCar("bl-suv", "#1B1D22", c.at, c.yaw); var way = Flat(MePos - at).normalized; Mark(Spot(at + way * 36, 0.8f), Yaw(at + way * 36, at)); for (int i = 0; i < 4; i++) Bad(at + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 6, i == 0 ? 4 : i % 2 == 0 ? 5 : 6, 64, true, "Crane's man", at);
            while (BadLeft > 1) yield return null; ClearWaypoint(false, true); Hud.Say("Two more, coming in from the street!", Hud.Coral, 2.2f); var from = Quaternion.Euler(0, 70, 0) * way; for (int i = 0; i < 2; i++) Bad(at + from * (19 + i * 3), 6, 70, false); yield return Clear_("crossed-swords", "Clear the strongpoint.");
        }

        IEnumerator BlockAfter()
        {
            yield return Phone(Crane, (Crane, "Three corners in one day. I'm told you did one of them with your hands."), (Me, "You can have the photographs."), (Crane, "Keep the corners. They were never what I came for."), (Crane, "Ask your detective what's on her wall."));
        }

        // Your flag on a corner, once you've taken it back. It stays up for good.
        readonly GameObject[] storyFlags = new GameObject[3];
        void BuildFlags() { bool all = Tale.next > 4; for (int i = 0; i < 3; i++) if (all || Tale.playing == 4 && !Tale.again && (Tale.bits & 1 << i) != 0) RaiseFlag(i, false); }

        void RaiseFlag(int i, bool show)
        {
            if (storyFlags[i] == null)
            {
                var g = new GameObject("Your flag"); g.transform.SetParent(Town.transform, false); var p = Spot(BlockSpot(i) + new Vector3(2.4f, 0, 1.6f), 0.25f, false); g.transform.position = p; var pole = Shapes.Mat(Shapes.Hex("#B9BEC6"), 0.7f); Shapes.Cylinder(g.transform, new Vector3(0, 2.6f, 0), new Vector3(0.07f, 2.6f, 0.07f), pole, "Pole"); Shapes.Cylinder(g.transform, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.08f, 0.5f), Shapes.Mat(Shapes.Hex("#6D7178"), 0.3f), "Foot"); Shapes.Ball(g.transform, new Vector3(0, 5.24f, 0), 0.13f, Shapes.Mat(Shapes.Hex("#E3B341"), 0.8f), "Finial");
                g.AddComponent<Banner>().Make(CrewColor); storyFlags[i] = g;
            }
            if (!show) return; Burst(storyFlags[i].transform.position + Vector3.up * 3, CrewColor); Sfx("jingle_skill", 0.6f); storyFlags[i].GetComponent<Banner>().Rise();
        }

        // ---------- 6. Hale's Wall ----------

        Vector3? bench; Vector3 HaleBench => bench ??= Spot(new Vector3(-58, 0, -52), 1.2f, false);

        IEnumerator WallCall()
        {
            yield return Tell(Hale, "It's Ruth Hale. I'm off duty for one hour, and I'm not writing any of this down.");
            yield return Tell(Hale, "Two people who worked that camera are dead. Somebody's tidying up.");
            yield return Tell(Hale, "Maple Park. Come alone. The dog can come.");
        }

        IEnumerator WallPark()
        {
            var at = HaleBench; Goal("police-officer", "Meet Detective Hale in Maple Park", at, "Maple Park"); while (Flat(MePos - at).magnitude > 90) yield return null; var hale = Cast(Hale, at, Yaw(at, MePos)); var way = Flat(MePos - at).normalized; Mark(Spot(at + way * 12, 0.7f), Yaw(at + way * 12, at)); while (Save.wanted > 0) yield return null;
            yield return GetTo(at, 4.5f, true); yield return Meet(hale); yield return Tell(Hale, "You're shorter than my wall makes you look.", hale); yield return Tell(Me, "You have a wall?", You.Look); yield return Tell(Hale, "Two years of it. Every business, every car, every friend. String and everything.", hale);
            if (Picked("sent tape")) yield return Tell(Hale, "And you sent me a tape. Nobody on my wall has ever sent me anything.", hale); yield return Tell(Hale, "So tell me why I shouldn't put you in the back of a car right now.", hale);
            yield return Choose("Detective Hale", "She isn't writing it down. She's watching your face.", ("The truth", "speech-balloon", "Crane, Nico and the jacket. All of it"), ("Only Crane", "detective", "Give her the name. Keep Nico out of it"), ("A lie", "joker", "You've never heard of any of them"));
            if (chose == 0) { Pick_("told truth", "told half", "told lie"); yield return Tell(Me, "Silas Crane had a man wear my jacket. My own friend gave it to him.", You.Look); yield return Tell(Hale, "That's the first thing anybody's told me this year that I believe.", hale); }
            else if (chose == 1) { Pick_("told half", "told truth", "told lie"); yield return Tell(Me, "Silas Crane. Start there.", You.Look); yield return Tell(Hale, "You left somebody out. You looked at your shoes when you did it.", hale); }
            else { Pick_("told lie", "told truth", "told half"); yield return Tell(Me, "I've never heard of any of these people.", You.Look); yield return Tell(Hale, "Fine. Then I'll have to like you for it.", hale); }
            yield return Tell(Hale, "Did you bring anyone?", hale); yield return Tell(Me, "No.", You.Look); yield return Tell(Hale, "Then who are they?", hale); CloseScene();
        }

        Avatar OldCast(Who w) { foreach (var g in storyOld) if (g != null && g.name == w.Name && g.TryGetComponent<Avatar>(out var a) && g.activeSelf) { storyOld.Remove(g); storyThings.Add(g); return a; } return null; }

        IEnumerator WallAmbush()
        {
            var at = HaleBench; var hale = OldCast(Hale) ?? Cast(Hale, at, 0); GunPose.On(hale).Crouch = 1; if (Flat(MePos - at).magnitude > 60) { Goal("police-officer", "Get back to Hale", at, "Maple Park"); yield return GetTo(at, 25); }
            var way = Flat(MePos - at); way = way.magnitude < 1 ? Vector3.back : way.normalized; Mark(Spot(at + way * 6, 0.6f), Yaw(at, at - way)); for (int i = 0; i < 5; i++) Bad(at + Quaternion.Euler(0, 130 + i * 28, 0) * way * (19 + i % 2 * 4), i == 2 ? 4 : i % 2 == 0 ? 5 : 6, 62, false); NpcLine(hale, "Get behind something!", 2);
            int shown = -1; while (BadLeft > 0) { if (hale.Limp) { StoryFail("Hale went down"); yield return null; } if (BadLeft != shown) { shown = BadLeft; Goal("shield", "Keep Hale alive.  " + shown + " left"); } yield return null; }
            GunPose.On(hale).Crouch = 0; yield return Tell(Hale, "They weren't here for you. They were here for me. Drive.", hale);
        }

        IEnumerator WallDrive()
        {
            var at = HaleBench; var hale = OldCast(Hale); if (!InCar) { if (hale == null) hale = Cast(Hale, at, 0); Goal("automobile", "Get Hale to a car", MyCar != null ? MyCar.DriverDoor : at, "Your car"); }
            float ask = Time.time + 6; bool sent = false;
            while (!InCar)
            {
                if (hale != null) { var to = Flat(You.transform.position - hale.transform.position); if (to.magnitude > 2.4f) { var p = hale.transform.position + to.normalized * Time.deltaTime * (to.magnitude > 7 ? 4.6f : 2.2f); hale.transform.position = Footing(p); hale.transform.rotation = Quaternion.LookRotation(to); hale.Play(to.magnitude > 7 ? "run" : "walk", false, true); } else hale.Play("idle", false, true); if (hale.Limp) { StoryFail("Hale went down"); yield return null; } }
                if (!sent && Time.time > ask && MyCar != null && Flat(MyCar.transform.position - You.transform.position).magnitude > 60 && CarCallBlocked() == null) { sent = true; CallCar(-1); GoalText("Your car's coming. Get Hale in it"); goalAt = null; }
                yield return null;
            }
            if (hale != null) Drop(hale.gameObject); Sfx("car_door", 0.6f); MarkHere(); var hq = Town.HQGate; Goal("police-car-light", "Get Hale to Police HQ", hq, "Police HQ"); yield return Tell(Hale, "Police HQ. Step on it."); float hp0 = Save.hp;
            Chaser("bl-suv", "#1B1D22", 46); float second = Time.time + 9, talk = Time.time + 14; int said = 0; bool out_ = false;
            while (true)
            {
                float d = Flat(MePos - hq).magnitude; if (second > 0 && Time.time > second) { second = -1; Chaser("bl-v8", "#2A2D33", 52); Hud.Say("Another one behind you!", Hud.Coral, 1.8f); }
                if (Time.time > talk && said < 3) { talk = Time.time + 11; string line = said == 0 ? "You drive exactly like my wall says you do." : said == 1 ? "If they're scared enough to shoot a cop, I'm close." : "Left. No. Your other left."; said++; Voice.Say(line, true, Hale.Voice, Hale.Pitch, Hale.Rate, 1, true); Hud.Say(line, Shapes.Hex(Hale.Color), LineTime(line)); }
                if (!InCar) { if (!out_) { out_ = true; GoalText("Back in the car. She's a target out here"); } } else if (out_) { out_ = false; GoalText("Get Hale to Police HQ"); } if (hurtCars.TryGetValue(MyCar, out var h) && h.Hp < 50) Tale.style = false; if (hounds.Count > 0) GoalBar(-1, default);
                if (d < 26 && InCar) break; yield return null;
            }
            ClearWaypoint(false, true); foreach (var h in hounds) h.Out = true; Goal("police-officer", "You made it. They won't follow you in here"); while (InCar && Mathf.Abs(MyCar.Speed) > 1) yield return null; yield return Hold_(0.6f);
        }

        IEnumerator WallBoard()
        {
            GoalBar(-1, default); Goal("round-pushpin", "See Hale's wall"); while (Hud.Busy || InCar && Mathf.Abs(MyCar.Speed) > 1) yield return null; OpenScene(); var wall = HaleWall(); bool lie = Picked("told lie");
            yield return Tell(Hale, "Well. You've earned a look."); yield return Tell(Me, "That's my whole life."); yield return Tell(Hale, "That's two years of being sure about you.");
            yield return Tell(Hale, lie ? "I'm still not sure you've told me one true thing. But they shot at me, not you." : "And tonight somebody who wasn't you tried to kill me. So I've got to move some string."); StartCoroutine(MoveString(wall)); yield return Hold_(1.4f);
            yield return Tell(Hale, "Silas Crane goes in the middle now."); yield return Tell(Hale, "Somebody keeps his books. Find me that somebody, and I can take your picture down."); if (Picked("told truth") || Picked("told half")) yield return Tell(Hale, "Start with your friend in the red car."); Destroy(wall.gameObject); CloseScene();
        }

        RectTransform crane_, mine_;

        /// Her wall, close up: photographs, faces, pins and red string, on cork.
        RectTransform HaleWall()
        {
            var r = Ui.Rect("Hale's wall", scene_); Ui.Stretch(r); r.SetAsFirstSibling(); var cork = Ui.Panel("Cork", r, Shapes.Hex("#8A6540")); cork.sprite = null; cork.raycastTarget = false; Ui.Stretch(cork.rectTransform); var rng = new System.Random(4);
            for (int i = 0; i < 160; i++) { var s = Ui.Panel("Grain", r, new Color(rng.Next(2) == 0 ? 0.32f : 0.7f, rng.Next(2) == 0 ? 0.22f : 0.52f, 0.2f, 0.22f), true); s.raycastTarget = false; Ui.Place(s.rectTransform, new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()), Center, Vector2.zero, Vector2.one * (6 + rng.Next(18))); }
            var pins = new List<Vector2>();
            RectTransform Card(float x, float y, float w, float h, float tilt, string name, Sprite photo, Who face)
            {
                var c = Ui.Panel("Photo", r, Shapes.Hex("#F3EFE4")); c.sprite = null; c.raycastTarget = false; Ui.Shadow(c, 0.4f, 8); Ui.Place(c.rectTransform, Center, Center, new Vector2(x, y), new Vector2(w, h)); c.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt); var p = Ui.Panel("Print", c.transform, face != null ? Shapes.Hex(face.Color) : Shapes.Hex("#3B4654"), face != null); p.raycastTarget = false;
                if (face != null) { p.color = Shapes.Hex(face.Color); Ui.Place(p.rectTransform, Center, Center, new Vector2(0, 14), Vector2.one * (h - 62)); Face(p, face, h - 62); } else { p.sprite = photo; p.type = Image.Type.Simple; p.preserveAspect = false; if (photo != null) p.color = Color.white; Ui.Place(p.rectTransform, Center, Center, new Vector2(0, 14), new Vector2(w - 20, h - 56)); if (photo == null) Hud.Art(p.transform, PlaceArt(name, "All"), Vector2.zero, h * 0.4f); }
                var t = Ui.Label("Name", c.transform, name, 20, Shapes.Hex("#2A2622"), true); Hud.Fit(t, 12); Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(w - 14, 28)); var pin = Ui.Panel("Pin", c.transform, Shapes.Hex("#D8352A"), true); pin.raycastTarget = false; Ui.Place(pin.rectTransform, new Vector2(0.5f, 1), Center, new Vector2(0, -8), Vector2.one * 20); pins.Add(new Vector2(x, y + h / 2 - 8)); return c.rectTransform;
            }
            mine_ = Card(0, 70, 230, 270, -2, Save.name, null, Me); Card(-430, 190, 190, 210, 5, "Vic", null, OldVic); Card(-440, -90, 190, 210, -4, "Nico Vale", null, Nico);
            var near = new[] { ("Your garage", "app-rides", 420f, 210f, 4f), ("Halden Tower", "app-sale", 470f, -70f, -5f), ("The Port", "app-map", 210f, -190f, 3f), ("Club Nova", "app-people", -190f, -200f, -3f), ("Your house", "app-places", -720f, 60f, 3f), ("Dirty money", "app-money", 740f, 90f, -3f) }; foreach (var (name, pic, x, y, tilt) in near) Card(x, y, 220, 180, tilt, name, PlacePhoto(pic), null);
            var middle = pins[0]; for (int i = 1; i < pins.Count; i++) { var d = pins[i] - middle; var s = Ui.Panel("String", r, Shapes.Hex("#C4251C")); s.sprite = null; s.raycastTarget = false; Ui.Place(s.rectTransform, Center, new Vector2(0, 0.5f), middle, new Vector2(d.magnitude, 4)); s.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
            crane_ = Card(0, 900, 250, 290, 2, "Silas Crane", null, Crane); return r;
        }

        IEnumerator MoveString(RectTransform wall)
        {
            if (crane_ != null) crane_.SetAsLastSibling(); for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 1.1f) { if (wall == null) yield break; float k = Mathf.SmoothStep(0, 1, t); mine_.anchoredPosition = Vector2.Lerp(new Vector2(0, 70), new Vector2(-215, 330), k); mine_.localScale = Vector3.one * Mathf.Lerp(1, 0.6f, k); crane_.anchoredPosition = Vector2.Lerp(new Vector2(0, 900), new Vector2(0, 60), k); yield return null; }
            Sfx("knife_block", 0.4f);
        }
    }

    /// A cloth flag on a pole, moving in the wind. It only moves while you're near enough to see it.
    public class Banner : MonoBehaviour
    {
        Mesh mesh; Vector3[] at; Transform cloth; float up = 1; const int W = 12, H = 6;

        public void Make(Color color)
        {
            cloth = new GameObject("Cloth").transform; cloth.SetParent(transform, false); at = new Vector3[(W + 1) * (H + 1)]; var uv = new Vector2[at.Length]; var tri = new List<int>();
            for (int y = 0; y <= H; y++) for (int x = 0; x <= W; x++) { int i = y * (W + 1) + x; at[i] = new Vector3(0.05f + x * 0.14f, y * 0.17f, 0); uv[i] = new Vector2(x / (float)W, y / (float)H); if (x < W && y < H) { int a = i, b = i + 1, c = i + W + 1, d = c + 1; tri.AddRange(new[] { a, c, b, b, c, d, a, b, c, b, d, c }); } }
            mesh = new Mesh { name = "Flag cloth", vertices = at, uv = uv, triangles = tri.ToArray() }; mesh.RecalculateNormals(); mesh.bounds = new Bounds(new Vector3(0.9f, 0.5f, 0), new Vector3(2.4f, 1.6f, 1.4f)); cloth.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; cloth.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Shapes.Mat(color, 0.15f); Hang();
        }

        public void Rise() { up = 0; }
        void Hang() { cloth.localPosition = new Vector3(0, Mathf.Lerp(0.5f, 4.05f, Mathf.SmoothStep(0, 1, up)), 0); }

        void Update()
        {
            if (Avatar.Player == null || (Time.frameCount + GetInstanceID()) % 2 != 0) return; var cam = Camera.main; if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 90 * 90) return; if (up < 1) { up = Mathf.Min(1, up + Time.deltaTime * 0.8f); Hang(); }
            for (int y = 0; y <= H; y++) for (int x = 0; x <= W; x++) { float k = x / (float)W; at[y * (W + 1) + x].z = Mathf.Sin(Time.time * 4.2f - k * 5.5f + y * 0.35f) * 0.16f * k; } mesh.vertices = at;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
