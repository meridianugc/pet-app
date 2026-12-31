using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The people at Post Nine when nobody's shooting: talking to them, a round on you, who comes along and who stays, the two
    /// by the helipad who want a job, the ones on the cots, and the boots by the flagpole. And at home, the four you served with.
    public partial class Life
    {
        /// Somebody at the post you can walk up to.
        class PostBody { public Avatar B; public System.Func<string> Says; public string Icon; public System.Action Do; public bool Lies; public int Who; }
        readonly List<PostBody> atPost = new List<PostBody>();
        static readonly (float x, float z, float yaw)[] BenchSpots = { (170, -47, 40), (199, -42, 250) }, AskSpots = { (194.5f, -43.6f, 250), (192.6f, -44.8f, 20) };

        /// Everybody who isn't in the truck: on the bench, on a cot, by the helipad, or on the ground by the flagpole.
        void BunksFill()
        {
            if (Save.tourDay < 0 || lakeOn) return; var going = HandsOut; int bench = 0, cot = 0, stone = 0;
            foreach (var h in Save.hands)
            {
                var f = SquadFaces[h.who]; int who = h.who;
                if (h.lost)
                {
                    var t = WarProps.Put("fallen", tourLoose); float x = 185.6f + stone % 4 * 1.3f, z = -11.4f - stone / 4 * 1.4f; t.SetPositionAndRotation(CityStandAt(x, z, 1.5f), Quaternion.Euler(0, 180, 0)); stone++;
                    var at = t.position; atPost.Add(new PostBody { B = null, Who = who, Icon = "candle", Says = () => f.Name, Do = () => Remember(who), }); stones.Add((at, who)); continue;
                }
                if (h.left || going.Contains(h)) continue;
                if (h.back > Save.tourDay)
                {
                    if (cot > 7) continue; float x = 161 + (cot % 2 == 0 ? -2.45f : 2.45f), z = -19.1f + cot / 2 * 2.6f; cot++; var b = PostOne(h.who, x, z, 180); b.transform.position = CT(x, z - 0.92f) + Vector3.up * 0.62f; b.transform.rotation = Quaternion.Euler(0, 180, 0); b.Body.localRotation = Quaternion.Euler(-90, 0, 0); b.AutoLook = false;
                    atPost.Add(new PostBody { B = b, Who = who, Lies = true, Icon = "red-heart", Says = () => "Sit with " + f.Name, Do = () => Visit(who, b) }); continue;
                }
                if (bench < BenchSpots.Length) { var s = BenchSpots[bench++]; var b = PostOne(h.who, s.x, s.z, s.yaw); atPost.Add(new PostBody { B = b, Who = who, Icon = "speech-balloon", Says = () => "Talk to " + f.Name, Do = () => TalkTo(who, b) }); }
            }
            Askers(); for (int i = 0; i < 2; i++) { int who = Save.asking[i]; if (who < 0) continue; var f = SquadFaces[who]; var s = AskSpots[i]; var b = PostOne(who, s.x, s.z, s.yaw); atPost.Add(new PostBody { B = b, Who = who, Icon = "handshake", Says = () => f.Name + " wants a job", Do = () => Interview(who, b) }); }
        }
        readonly List<(Vector3 at, int who)> stones = new List<(Vector3, int)>();

        Avatar PostOne(int who, float x, float z, float yaw) { var f = SquadFaces[who]; var at = CityStandAt(x, z, 2); var b = TourPerson(f.Name, f.Model, f.Skin, f.Hair, ContractTop[who % 4], ContractPants[who % 4], at, yaw); return b; }

        /// Two at a time, and every couple of days it's somebody else.
        void Askers()
        {
            if (Save.contracts < 1) return; if (Save.askingDay >= 0 && Save.tourDay - Save.askingDay < 2) { for (int i = 0; i < 2; i++) if (Save.asking[i] >= 0 && HandOf(Save.asking[i]) != null) Save.asking[i] = -1; return; }
            var free = new List<int>(); for (int k = HiresFrom; k < SquadFaces.Length; k++) if (HandOf(k) == null && System.Array.IndexOf(Save.asking, k) < 0) free.Add(k); if (free.Count < 2) for (int k = HiresFrom; k < SquadFaces.Length; k++) if (HandOf(k) == null && !free.Contains(k)) free.Add(k);
            for (int i = 0; i < 2; i++) { if (free.Count == 0) { Save.asking[i] = -1; continue; } int n = Random.Range(0, free.Count); Save.asking[i] = free[n]; free.RemoveAt(n); } Save.askingDay = Save.tourDay;
        }

        /// Whoever's nearest to you at the post gets the button.
        void PostPeople(float dt, Vector3 me, ref float near, ref string spot, ref string says, ref string icon, ref System.Action act)
        {
            foreach (var a in squad) { if (a.Body == null || a.Aboard || a.Who < 0) continue; float r = Flat(a.Pos - me).magnitude; if (r < 2.3f && r < near) { near = r; int who = a.Who; var b = a.Body; spot = a.Name; says = "Talk to " + a.Name; icon = "speech-balloon"; act = () => TalkTo(who, b); } }
            foreach (var p in atPost)
            {
                if (p.B == null) { if (p.Icon != "candle") continue; int w = stones.FindIndex(s => s.who == p.Who); if (w < 0) continue; float q = Flat(stones[w].at - me).magnitude; if (q < 1.9f && q < near) { near = q; spot = "gone" + p.Who; says = p.Says(); icon = p.Icon; act = p.Do; } continue; }
                float r = Flat(p.B.transform.position - me).magnitude; if (!p.Lies && r < 5) { var face = Flat(me - p.B.transform.position); if (face.sqrMagnitude > 0.1f) p.B.transform.rotation = Quaternion.Slerp(p.B.transform.rotation, Quaternion.LookRotation(face), dt * 4); } if (r < 2.3f && r < near) { near = r; spot = "post" + p.Who; says = p.Says(); icon = p.Icon; act = p.Do; }
            }
        }

        // ---------- Talking ----------

        static readonly Dictionary<Temper, string[]> PostSmallTalk = new Dictionary<Temper, string[]>
        {
            [Temper.Calm] = new[] { "Quiet day. I'll take it.", "You sleep? You should sleep.", "Ask me tomorrow. Today I'm fine." }, [Temper.Careful] = new[] { "I walked the fence twice. There's a hole. I fixed the hole.", "Did you check your plates? Check them again.", "I don't like that hill." },
            [Temper.Hothead] = new[] { "When do we go? We should go.", "Somebody took my chair. I know who.", "Sitting here is worse than out there. I mean it." }, [Temper.Reckless] = new[] { "I found a shortcut. It's got a wall in it. For now.", "You worry too much. It's written on your forehead.", "What's the worst that happens? No, really, I collect them." },
            [Temper.Joker] = new[] { "Mess tent's got a review up. One star. I wrote it.", "I named the rat. Now nobody can shoot him.", "If I die, tell them it was something cool." }, [Temper.Quiet] = new[] { "Mm.", "It's fine.", "You can sit here. If you want." },
        };

        static string TrustSays(int t) => t < 15 ? "Doesn't trust you" : t < 35 ? "Not sure about you" : t < 60 ? "Trusts you" : t < 85 ? "Would come back for you" : "Family";

        void TalkTo(int who, Avatar b)
        {
            var h = HandOf(who); if (h == null || Hud.Busy) return; var f = SquadFaces[who]; bool round = Save.roundDay != Save.tourDay; bool sits = h.stays || !HandsOut.Contains(h), full = sits && HandsOut.Count >= SquadOut;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Talk", Icon = "speech-balloon", Sub = "The longer they know you, the more they say", Pick = () => TellMe(h, b) },
                new RadialDial.Item { Label = "A round on you", Icon = "beer-mug", Tag = "$300", Enabled = round && CanBuy(Save, 300), Sub = round ? "For everybody at the post. It isn't beer, it's warm and it says beer" : "They've had theirs today", Pick = () => ARound(b) },
                new RadialDial.Item { Label = sits ? "Come along" : "Stay in", Icon = sits ? "running-shoe" : "bed", Enabled = !full, Sub = sits ? full ? "Four fit in the truck. Somebody has to stay in first" : "Takes a place in the truck again" : "Leaves a place in the truck for somebody else", Pick = () => { h.stays = !sits; if (!Shooting) Save.Write(); NpcLine(b, h.stays ? "Fine. I'll do the laundry." : "Finally. Let me get my vest.", 2.4f); StartCoroutine(Shuffle()); } },
                new RadialDial.Item { Label = "Send home", Icon = "airplane-departure", Sub = "For good. They won't ask twice", Pick = () => LetGoOf(h, b) },
                new RadialDial.Item { Label = "Never mind", Icon = "waving-hand", Pick = () => { } },
            };
            Hud.OpenDial(f.Name, items, new RadialDial.Options { Icon = "busts-in-silhouette", Text = TradeName(f.Does) + ". " + TemperSays(f.Is) + ".\n\n" + TrustSays(h.trust) + ". " + (h.jobs == 0 ? "Hasn't been out with you yet." : h.jobs == 1 ? "One job with you." : h.jobs + " jobs with you.") });
        }

        /// A piece of who they are, once they know you well enough; otherwise the weather.
        void TellMe(SquadHand h, Avatar b)
        {
            var f = SquadFaces[h.who]; int[] need = { 0, 45, 65 }; string line; if (h.told < 3 && h.trust >= need[h.told]) { line = f.Story[h.told++]; Trusts(h, 4); } else { var small = PostSmallTalk[f.Is]; line = small[Random.Range(0, small.Length)]; }
            NpcLine(b, line, 4.6f); if (!Shooting) Save.Write(); StartCoroutine(TourPause(1.6f));
        }

        void ARound(Avatar b) { Spend(300, AtHq ? "A round at Dry Lake" : "A round at Post Nine"); Save.roundDay = Save.tourDay; foreach (var h in OnPayroll) Trusts(h, 4); Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 20); NpcLine(b, new[] { "To whoever's not here.", "You're a good boss. Don't let it get out.", "It's warm. It's perfect." }[Random.Range(0, 3)], 3); Sfx("jingle_money", 0.4f); if (!Shooting) Save.Write(); }

        void LetGoOf(SquadHand h, Avatar b) => Hud.OpenDial("Send " + SquadFaces[h.who].Name + " home?", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Yes, home", Icon = "airplane-departure", Pick = () => { h.left = true; if (!Shooting) Save.Write(); NpcLine(b, h.trust > 50 ? "Huh. Okay. ... Look after them." : "Suits me.", 3); StartCoroutine(Shuffle()); } },
            new RadialDial.Item { Label = "No", Icon = "waving-hand", Pick = () => { } },
        }, new RadialDial.Options { Icon = "airplane-departure", Confirm = true, Text = "Their bunk is empty by tonight, and they won't be back." });

        /// The line-up changed: behind a blink, everybody is where they should be now.
        IEnumerator Shuffle()
        {
            tourBusy = true; yield return new WaitForSeconds(2.2f); if (!AtBase && !AtHq) { tourBusy = false; yield break; } yield return Curtain(1, 0.35f); if (AtHq) HqPeople(); else ToPosts(); yield return null; yield return null; yield return Curtain(0, 0.45f); tourBusy = false;
        }
        void ToPosts() { SquadBack(); TourPosts(); TourPeople(); for (int i = 0; i < squad.Count && i < 4; i++) if (lakePosts[i] != null) squad[i].Body.transform.SetPositionAndRotation(lakePosts[i].Value.at, Quaternion.Euler(0, lakePosts[i].Value.yaw, 0)); tourSpot = "?"; }

        // ---------- Looking for work ----------

        void Interview(int who, Avatar b, int asked = 0)
        {
            var f = SquadFaces[who]; bool room = OnPayroll.Count < SquadMost; string heard = ""; if ((asked & 1) != 0) heard += "\n\n\"" + f.Was + "\""; if ((asked & 2) != 0) heard += "\n\n\"" + f.Bad + "\""; if ((asked & 4) != 0) heard += "\n\n\"" + f.Why + "\"";
            void Say(string line, int bit) { Voice.Say(line, f.Female, who % 5 + 1, 0.95f); Interview(who, b, asked | bit); }
            var items = new List<RadialDial.Item>(); if ((asked & 1) == 0) items.Add(new RadialDial.Item { Label = "What have you done?", Icon = "briefcase", Pick = () => Say(f.Was, 1) }); if ((asked & 2) == 0) items.Add(new RadialDial.Item { Label = "What goes wrong?", Icon = "warning", Pick = () => Say(f.Bad, 2) }); if ((asked & 4) == 0) items.Add(new RadialDial.Item { Label = "Why here?", Icon = "thinking-face", Pick = () => Say(f.Why, 4) });
            items.Add(new RadialDial.Item { Label = "Hire", Icon = "handshake", Tag = "$" + f.Fee.ToString("N0"), Enabled = room && CanBuy(Save, f.Fee), Sub = room ? TradeName(f.Does) + ". " + TemperSays(f.Is) : CompanyOpen ? "Every bunk is taken" : "Six bunks, and all of them taken", Pick = () => Hire(who, b) }); items.Add(new RadialDial.Item { Label = "Not this time", Icon = "waving-hand", Pick = () => NpcLine(b, "I'll be over there. For a day or two.", 2.4f) });
            Hud.OpenDial(f.Name, items, new RadialDial.Options { Icon = "busts-in-silhouette", Text = TradeName(f.Does) + ", $" + f.Fee.ToString("N0") + " to sign." + (heard == "" ? "\n\nStands up when you walk over. Looks at your boots first, then at you." : heard) });
        }

        void Hire(int who, Avatar b)
        {
            var f = SquadFaces[who]; Spend(f.Fee, f.Name + " signs on"); Save.hands.Add(new SquadHand { who = who, trust = 25 }); for (int i = 0; i < 2; i++) if (Save.asking[i] == who) Save.asking[i] = -1;
            Sfx("jingle_skill", 0.5f); NpcLine(b, new[] { "Where do I sleep?", "You won't be sorry. You might be, but not about me.", "Good. My bag's already here." }[Random.Range(0, 3)], 3); if (!Shooting) Save.Write(); StartCoroutine(Shuffle());
        }

        // ---------- The ones who are hurt, and the ones who are gone ----------

        void Visit(int who, Avatar b)
        {
            var h = HandOf(who); if (h == null) return; int left = h.back - Save.tourDay; Trusts(h, 3); NpcLine(b, new[] { "You came. Sit. Not on the leg.", "They say I'm lucky. I'd hate to see unlucky.", "Tell me what I missed. Lie if you have to.", "The ceiling has forty-one stripes." }[Random.Range(0, 4)] + (left > 1 ? " " + left + " more days." : " Tomorrow I'm out."), 4); StartCoroutine(TourPause(2));
        }

        void Remember(int who) { var h = HandOf(who); var f = SquadFaces[who]; Hud.Say(f.Name + ".   " + (h == null || h.jobs == 0 ? "Came out here with you." : h.jobs == 1 ? "One job with you." : h.jobs + " jobs with you.") + (h != null && h.told > 0 ? "   \"" + f.Story[h.told - 1] + "\"" : ""), Hud.Gold, 5); StartCoroutine(TourPause(2.4f)); }

        /// What the night changed: somebody's back on their feet, somebody's bunk is empty.
        string HandsMorning()
        {
            string news = null; foreach (var h in Save.hands) { if (h.lost || h.left) continue; if (h.back == Save.tourDay && h.back > 0) { news = SquadFaces[h.who].Name + " is out of the hospital."; } else if (h.trust < 12 && Random.value < 0.35f && !Shooting) { h.left = true; news = SquadFaces[h.who].Name + "'s bunk is empty. The bag's gone too."; } } return news;
        }
        IEnumerator MorningNews(string news) { yield return new WaitForSeconds(5.5f); if (AtBase) Hud.Say(news, Hud.Gold, 4); }

        // ---------- The four you served with ----------

        class OldFriend { public int Who; public string Where, Hello, Yes; public Vector3 At; public float Yaw; public string[] Not; public Avatar B; }
        /// Where each of them ended up, on the sidewalk outside it.
        static readonly OldFriend[] OldFriends =
        {
            new OldFriend { Who = 4, Where = "The Ironwood office", At = new Vector3(33, 0, -57), Yaw = 180, Hello = "Cole", Not = new[] { "I've got a desk now. A chair that goes up and down.", "Ask me when it's raining. I sit by the window when it rains." }, Yes = "I told them this morning. I left the plant with the kid at the front. When do we fly?" },
            new OldFriend { Who = 5, Where = "Maple Clinic", At = new Vector3(-22, 0, -67), Yaw = 0, Hello = "Okafor", Not = new[] { "I sleep at night here. Do you know what that's worth?", "Somebody asked me for a plaster today. A plaster. I nearly cried." }, Yes = "You'll need somebody who can count to ten while you're screaming. Yes. Okay. Yes." },
            new OldFriend { Who = 6, Where = "Wrench & Co.", At = new Vector3(91, 0, -57), Yaw = 180, Hello = "Ruiz", Not = new[] { "You ask Cole first? You asked Cole first.", "Give me a day. I've got a transmission in pieces, and it's personal." }, Yes = "YES. I mean, let me think. Yes." },
            new OldFriend { Who = 7, Where = "Hearth Kitchen", At = new Vector3(80, 0, -57), Yaw = 180, Hello = "Lindqvist", Not = new[] { "I'm learning sauce.", "Come tomorrow. I want to have said goodbye to the sauce." }, Yes = "I packed when I saw you across the street yesterday." },
        };
        bool OldSquadAbout => Veteran && Save.contracts > 0 && System.Array.Exists(OldFriends, o => HandOf(o.Who) == null);
        int OldAsks => Save.armyMissions >= 8 ? 1 : Save.armyMissions >= 3 ? 2 : 3;

        void OpenOldSquad()
        {
            var items = new List<RadialDial.Item>(); foreach (var o in OldFriends) { var f = SquadFaces[o.Who]; bool with = HandOf(o.Who) != null; var to = o; items.Add(new RadialDial.Item { Label = f.Name, Icon = with ? "check-mark-button" : f.Does == Craft.Medic ? "stethoscope" : f.Does == Craft.Marksman ? "bullseye" : f.Does == Craft.Gunner ? "wrench" : "briefcase", Tag = with ? "With you" : TradeName(f.Does), Enabled = !with, Sub = with ? "Already at Post Nine" : o.Where + ". Go and ask", Pick = () => { SetWaypoint(to.At, f.Name); Hud.Say(f.Name + " is outside " + to.Where, Hud.Gold, 3); } }); }
            items.Add(new RadialDial.Item { Label = "Not today", Icon = "waving-hand", Pick = OpenHarrow }); Hud.OpenDial("Your old squad", items, new RadialDial.Options { Icon = "busts-in-silhouette", Text = "\"I've read their files,\" Harrow says. \"I'd have hired them before you. They told me to ask you.\"" + (OnPayroll.Count >= SquadMost ? "\n\nAll six bunks are taken. Somebody has to go home first." : "") });
        }

        float oldLook; Transform oldRoot;
        /// They're only there while you're near enough to see them.
        void OldSquadTick()
        {
            if (Time.time < oldLook) return; oldLook = Time.time + 0.7f; bool about = OldSquadAbout && !contractBusy && Abroad.Here == null; var me = MePos;
            foreach (var o in OldFriends)
            {
                bool want = about && HandOf(o.Who) == null && Flat(o.At - me).sqrMagnitude < (o.B != null ? 80 * 80 : 60 * 60); if (want == (o.B != null)) continue; if (!want) { Destroy(o.B.gameObject); o.B = null; continue; }
                if (oldRoot == null) { oldRoot = new GameObject("Your old squad").transform; oldRoot.SetParent(transform, false); } var f = SquadFaces[o.Who]; var at = o.At; for (int i = 0; i < 16 && !Town.Walkable(at); i++) at = o.At + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * (0.6f + i / 8 * 0.7f); at.y = Town.GroundY(at.x, at.z, 0);
                o.B = Avatar.Spawn(oldRoot, f.Model, f.Skin, f.Hair, new[] { 9, 0, 104, 5 }[o.Who - ArmyFrom], 2, f.Name); o.B.transform.SetPositionAndRotation(at, Quaternion.Euler(0, o.Yaw, 0)); o.B.AutoLook = true; o.B.Play("idle", true, true); var who = o; MeetThing(o.B, f.Name, new Act { Name = "Talk", Minutes = 0, Anim = "idle", OnDone = l => l.AskOld(who) });
            }
        }

        /// They say yes sooner to somebody they've been through a lot with.
        void AskOld(OldFriend o)
        {
            int i = o.Who - ArmyFrom; var f = SquadFaces[o.Who]; if (HandOf(o.Who) != null || o.B == null) return; if (Save.oldAsked[i] > 0 && Save.oldDay[i] == Save.day) { NpcLine(o.B, new[] { "You already asked me today.", "Still thinking.", "Tomorrow. Go home." }[Random.Range(0, 3)], 2.6f); return; }
            if (OnPayroll.Count >= SquadMost) { NpcLine(o.B, "You've got six already. I'm not sleeping on a floor. Not again.", 3.2f); return; }
            Save.oldAsked[i]++; Save.oldDay[i] = Save.day; bool yes = Save.oldAsked[i] >= OldAsks; SquadMeets();
            if (!yes) { NpcLine(o.B, o.Not[(Save.oldAsked[i] - 1) % o.Not.Length], 4); Hud.Say(Save.armyMissions >= 3 ? "Ask again another day" : "You haven't been through much together. Keep asking", Hud.Gold, 3); if (!Shooting) Save.Write(); return; }
            Save.hands.Add(new SquadHand { who = o.Who, trust = Mathf.Min(85, 45 + Save.armyMissions * 3) }); NpcLine(o.B, o.Yes, 4.6f); Hud.Say(f.Name + " will be at Post Nine", Hud.Mint, 3.4f); Sfx("jingle_skill", 0.7f); if (!Shooting) Save.Write(); StartCoroutine(OldGoes(o));
        }
        IEnumerator OldGoes(OldFriend o) { oldLook = Time.time + 9; yield return new WaitForSeconds(5); if (o.B != null) { o.B.Play("wave", true); } }
    }
}
