using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A month in Karsa. You live at Post Nine, south of the city gate: a bunk, a mess, a radio, the map hall, and Sami, who
    /// speaks for you out there. Days pass, some nights they shell the place, and the gate is always open: walk out of it and
    /// you're in the city. The jobs are in LifeTourJobs.cs, the map table in WarTable.cs, going in by yourself in LifeAlone.cs.
    public partial class Life
    {
        const int BaseStage = 30, JobStage = 40, AloneStage = 60, TourDays = 30;
        int landAs;                                          // where the plane puts you: 0 the first street, 1 Post Nine, 2 by yourself
        bool postsOn, tourBusy, tourShelled; string tourSpot = ""; int tourTalk; float tourShellAt, tourShellEnd, tourIdleAt; Transform tourLoose, nightLoose; internal WarTable Table;
        Avatar sami, reece; readonly List<Avatar> tourFolk = new List<Avatar>();

        /// The city's own meters.
        Vector3 CT(float x, float z) => K(x - WarCity.StreetX, z);
        Vector3 CityStandAt(float x, float z, float within = 5) { var p = CT(x, z); return CityStand(new Vector2(p.x, p.z), within); }
        (Vector3 at, float yaw) TourPlace(string n) => karsa.Varos.Spots.TryGetValue(n, out var s) ? s : (CT(180, -10), 0f);
        bool AtBase => InKarsaCity && missionStage == BaseStage;
        bool OnJob => InKarsaCity && missionStage == JobStage;
        static int ContractMission => System.Array.FindIndex(Missions, m => m.group == "contract");

        void GoToPost() { landAs = 1; GoToKarsa(false); }

        // ---------- The post ----------

        void AtPost(string spot)
        {
            TourClear(); EndMission(); ClearFoes(); if (Save.tourMonth) MonthTwo(); if (Save.passMonth) MonthThree(); mission = ContractMission; missionStage = BaseStage; stageAt = Time.time; order = CrewOrder.Cover; RadioFresh(); tourSpot = "?"; tourTalk = 0; tourIdleAt = Time.time + 20;
            lakeNoGun = true; gunOut = firing = false; crouched = false; LeaveCover(); You.ResetAll(); Save.plates = PlatesMost; Save.armor = ArmorFull; Save.hp = Mathf.Max(Save.hp, 60); cityAt = -1; cityWoken = false; SquadBack(); TourPosts(); TourPeople();
            if (spot != null) { var (at, yaw) = TourPlace(spot); You.Place(CityStand(new Vector2(at.x, at.z), 3), yaw); DeployCamera(yaw); Rig.ShoulderFrom(yaw); }
            for (int i = 0; i < squad.Count && i < 4; i++) if (lakePosts[i] != null) squad[i].Body.transform.SetPositionAndRotation(lakePosts[i].Value.at, Quaternion.Euler(0, lakePosts[i].Value.yaw, 0));
            SetTable(); objectiveText = "Post Nine"; ShowObjective();
        }

        /// Where the four of them pass the time when nobody's shooting.
        void TourPosts()
        {
            postsOn = true; lakePace = 1.3f; void Stand(int i, float x, float z, float yaw) => lakePosts[i] = (CityStandAt(x, z, 3), yaw);
            Stand(0, 196.6f, -18.6f, 75); Stand(1, 156.4f, -44.6f, 200); Stand(2, 166.2f, -33.4f, 60); Stand(3, 188.4f, -38.6f, 330);
        }

        void TourPeople()
        {
            FolkGone(); var s = TourPlace("sami"); sami = TourPerson("Sami", "Casual3_Male", 3, 2, 9, 2, s.at, s.yaw);
            if (Save.tourEnd == 0) reece = TourPerson("Reece", "Casual2_Male", 0, 5, 103, 4, TourPlace("truck").at + new Vector3(3.4f, 0, 1.2f), 250);
            BunksFill(); CorvusStands();
        }

        Avatar TourPerson(string name, string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw)
        {
            var b = Avatar.Spawn(karsa.transform, model, skin, hair, top, bottom, name, -1, 1, 2); b.transform.SetPositionAndRotation(CityStand(new Vector2(at.x, at.z), 4), Quaternion.Euler(0, yaw, 0)); b.Play("idle", true, true); tourFolk.Add(b); return b;
        }

        void FolkGone() { if (tourLoose != null) foreach (Transform t in tourLoose) if (t.name == "fallen") Destroy(t.gameObject); foreach (var b in tourFolk) if (b != null) Destroy(b.gameObject); tourFolk.Clear(); atPost.Clear(); stones.Clear(); sami = reece = null; }

        /// Everything a job or the post put down.
        void TourClear()
        {
            if (dragging != null) DropBody(false); LakeLeaveTruck(); DropEnd(); JobClear(); AloneClear(); CellClear(); FolkGone(); ShowScoreButton(null); postsOn = false; for (int i = 0; i < 4; i++) lakePosts[i] = null; lakeNoGun = false; squadGoal = null; tourShelled = false; evNap = 0;
            if (tourLoose != null) Destroy(tourLoose.gameObject); tourLoose = new GameObject("Out in Karsa").transform; tourLoose.SetParent(karsa.transform, false); tourLoose.position = Vector3.zero;
        }

        /// Going home: the same, and nothing stays behind.
        void TourGone() { if (karsa == null) return; TourClear(); if (tourLoose != null) Destroy(tourLoose.gameObject); if (nightLoose != null) Destroy(nightLoose.gameObject); tourLoose = nightLoose = null; tourBusy = false; landAs = 0; aloneOn = false; }

        /// Everybody on their feet. Fresh (a new day, a new job): whoever is fit and wanted now. Otherwise the ones who were
        /// there a minute ago, and the dead and the bleeding stay as they are.
        void SquadBack(bool fresh = true)
        {
            if (fresh) { if (squad.Exists(a => a.Bleeding)) SettleWounded(true); var go = HandsOut; bool same = squad.Count > 0 && go.Count == squadWho.Count && !squad.Exists(a => a.Dead || a.Hurt); for (int i = 0; same && i < go.Count; i++) same = go[i].who == squadWho[i]; if (!same) SpawnSquad(); }
            foreach (var a in squad) { if (a.Body == null || a.Dead) continue; if (a.Bleeding) { a.Aboard = false; a.Body.gameObject.SetActive(true); continue; } a.Helping = null; if (a.Down) { Gore.GetUp(a.Body); a.Down = false; a.Frozen = false; } a.Hp = 100; a.Aboard = false; a.HasHide = false; a.Body.gameObject.SetActive(true); if (a.Held != null) a.Held.SetActive(true); }
        }
        void SquadAway() { foreach (var a in squad) { if (a.Dead) continue; if (a.Bleeding) Patched(a, false); a.Aboard = true; if (a.Body != null) a.Body.gameObject.SetActive(false); if (a.Held != null) a.Held.SetActive(false); } }
        void SquadRound(Vector3 at) { int i = 0; foreach (var a in squad) if (a.Body != null && !a.Dead && !a.Bleeding) a.Body.transform.position = CityStand(new Vector2(at.x, at.z) + new Vector2(Mathf.Cos(i * 1.57f + 0.6f), Mathf.Sin(i++ * 1.57f + 0.6f)) * 3, 5); }

        /// Day or night, with up to four fires where they're needed (the light picture has room for no more). Behind the curtain only.
        void TourLight(bool night, params Vector2[] fires)
        {
            if (nightLoose != null) Destroy(nightLoose.gameObject); nightLoose = null; if (night || WarLight.Night) { WarLight.End(); WarLight.Begin(night); } karsaNight = gogglesOn = night;
            if (karsaDust != null) Destroy(karsaDust.gameObject); if (karsaSmoke != null) Destroy(karsaSmoke.gameObject); karsaDust = karsaSmoke = null; KarsaAir(); if (!night) return;
            nightLoose = new GameObject("Night fires").transform; nightLoose.SetParent(karsa.transform, false); nightLoose.position = Vector3.zero;
            if (fires.Length > 0) { var was = warLoose; warLoose = nightLoose; foreach (var f in fires) FireDrum(CityStandAt(f.x, f.y, 6), 1); warLoose = was; return; }
            foreach (var n in new[] { "table", "bunk", "fire", "gate" }) WarLight.Lamp(TourPlace(n).at + Vector3.up * (n == "fire" ? 1.2f : 2.6f), 13, new Color(1, 0.72f, 0.42f) * 1.3f);
            Flames.Burn(TourPlace("fire").at + Vector3.up * 0.3f, 0.4f, 99999, false, nightLoose);
        }

        // ---------- What you can do there ----------

        static readonly (string spot, string says, string icon, float reach)[] TourDoes =
        {
            ("table", "The war map", "world-map", 3.1f), ("bunk", "Sleep", "bed", 2.4f), ("bench", "The gun bench", "wrench", 2.4f), ("radio", "Call home", "telephone-receiver", 2.4f), ("mess", "Eat", "pot-of-food", 2.6f), ("helipad", "The helicopter home", "helicopter", 4.5f), ("fire", "Sit with them", "fire", 2.8f),
        };

        void BaseTick(float dt, Vector3 me)
        {
            float z = me.z - karsa.O.z; if (tourShelled) { ShelledTick(); return; }
            if (z > 6 && !tourBusy) { LeavePost(); return; } if (tourBusy || Hud.Busy || contractBusy) { jobButtonUp = false; ShowScoreButton(null); return; }
            string spot = "", says = "Post Nine   day " + Mathf.Min(TourToday, TourDays), icon = null; float near = 99; System.Action act = null;
            foreach (var d in TourDoes) { float r = Flat(TourPlace(d.spot).at - me).magnitude; if (r < d.reach && r < near) { near = r; spot = d.spot; says = d.says; icon = d.icon; var key = d.spot; act = () => TourDo(key); } }
            foreach (var who in new[] { sami, reece }) { if (who == null) continue; float r = Flat(who.transform.position - me).magnitude; if (r < 6) { var face = Flat(me - who.transform.position); if (face.sqrMagnitude > 0.1f) who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(face), dt * 4); } if (r < 2.3f && r < near) { near = r; spot = who.name; says = "Talk to " + (who == sami ? "Sami" : "Reece"); icon = "speech-balloon"; bool s = who == sami; act = () => TourTalk(s); } }
            PostPeople(dt, me, ref near, ref spot, ref says, ref icon, ref act); UpsNear(me, ref near, ref spot, ref says, ref icon, ref act);
            jobButtonUp = false; if (act != null) JobButton(icon, act); else ShowScoreButton(null);
            if (spot != tourSpot) { tourSpot = spot; objectiveText = says; ShowObjective(); }
            // They talk to each other when there's nothing else to do.
            if (Time.time > tourIdleAt) { tourIdleAt = Time.time + Random.Range(26f, 50f); var (who, line) = PostTalk[Random.Range(0, PostTalk.Length)]; if (who < squad.Count && Flat(squad[who].Pos - me).magnitude < 16) NpcLine(squad[who].Body, line, 3.4f); }
        }

        static readonly (int who, string line)[] PostTalk =
        {
            (2, "Boone's rule: never eat anything you can't name."), (2, "I had four aces and the lights went out. Four."), (0, "Somebody's been moving my pins on that map."), (1, "Drink water. No, that's coffee. Water."), (3, "The city's loud tonight. That's good. It's quiet I don't like."),
            (0, "Reece says the trucks leave at six. So we leave at five."), (3, "Every time we change the road, they're on the new one."), (1, "If you're bleeding, it's my job. If you're sad, it's Boone's."), (2, "You know what I miss? Curbs."),
        };

        void TourDo(string spot)
        {
            Sfx("ui_click_002", 0.5f);
            switch (spot)
            {
                case "table": OpenWarTable(); break;
                case "bunk": if (!contractBusy) StartCoroutine(TourSleep()); break;
                case "bench": OpenGunBench(new List<int> { issuedGun }, issuedGun); break;
                case "radio": StartCoroutine(TourCall()); break;
                case "mess": Save.needs[(int)Need.Hunger] = 100; Save.hp = Mathf.Min(100, Save.hp + 35); NpcLine(squad.Count > 2 ? squad[2].Body : null, new[] { "Beans. Different beans.", "It's stew if you don't ask.", "Eat. You look like a fence post." }[Random.Range(0, 3)], 2.6f); Hud.Say("You ate", Hud.Mint, 1.6f); StartCoroutine(TourPause(1.4f)); break;
                case "fire": { var (who, line) = PostTalk[Random.Range(0, PostTalk.Length)]; Radio(HarrowNames[who], line, 3.4f); Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 15); StartCoroutine(TourPause(2)); break; }
                case "helipad": Hud.OpenDial("Kite is warming up", new List<RadialDial.Item> { new RadialDial.Item { Label = "Fly home", Icon = "airplane", Sub = "The post keeps your bunk. Come back any time", Pick = LeaveKarsa }, new RadialDial.Item { Label = "Stay", Icon = "tent", Pick = () => { } } }, new RadialDial.Options { Icon = "helicopter" }); break;
            }
        }

        IEnumerator TourPause(float s) { tourBusy = true; yield return new WaitForSeconds(s); tourBusy = false; }

        IEnumerator TourCall()
        {
            tourBusy = true; PlayClip(Resources.Load<AudioClip>("PocketPet/AirAudio/under_phone_ring"), 0.4f); yield return new WaitForSeconds(2.4f); if (!AtBase) { tourBusy = false; yield break; }
            string who = Love != null ? Love.P.Name : "Mochi"; var lines = Love != null
                ? new[] { "You sound far away. You are far away. Come home in one piece.", "Mochi sleeps on your side of the bed now.", "Is it hot? You always say it's fine. Is it fine?", "I left the porch light on. I'll leave it on." }
                : new[] { "The neighbor holds the phone to Mochi's ear. There's breathing, and then a bark.", "Nobody picks up. You leave the weather on the machine.", "The mail's in. The lawn's long. Nothing's on fire." };
            string say = lines[Random.Range(0, lines.Length)]; Hud.Say(Love != null ? who + ": " + say : say, Hud.Gold, 4.6f); if (Love != null) Voice.Say(say, true, 3, 1); Save.needs[(int)Need.Social] = 100; yield return new WaitForSeconds(3); tourBusy = false;
        }

        void TourTalk(bool isSami)
        {
            var who = isSami ? sami : reece; if (who == null) return; int done = TourCount; string line;
            if (isSami)
            {
                if (done >= 2 && Save.tourSami == 0) { SamiAsks(); return; }
                var says = done == 0 ? new[] { "I am Sami. I taught geography. Now the geography is on fire, so I translate.", "When I stop talking out there, you stop walking. Yes?", "My brother sells phones by the market. He thinks I still teach." }
                    : done < 4 ? new[] { "They said my name on the radio yesterday. Not on your radio.", "There is a man who counts your trucks. Everybody knows. Nobody says.", "My daughter asked why I come home by a different street every night." }
                    : done < 7 ? new[] { "They knew the road before we did. I ask myself who writes the road down.", "The man in the cinema pays in new dollars. New. Where do you get new dollars in Varos?", "If something happens to me, my family is on Tanners' Lane. The blue door." }
                    : new[] { "You kept your word. That is rarer than water here.", "There is a road over the mountains. My cousin drove it once. Once.", "I will teach again. You will come and sit at the back." };
                line = says[tourTalk++ % says.Length];
            }
            else { var says = done < 3 ? new[] { "Trucks, fuel, water, coffee. If it moves, I signed for it. Want a coffee?", "I do the road list every night. Boring job. Somebody has to.", "You're the new one. Don't worry, the new ones get the easy roads." } : new[] { "Terrible, that ambush. Terrible. Who could've known?", "Nice watch? This? It was my father's.", "You're asking a lot of questions for somebody on a day rate." }; line = says[tourTalk++ % says.Length]; }
            NpcLine(who, line, 4.4f); StartCoroutine(TourPause(1.6f));
        }

        /// Being seen with you is dangerous for him. What you do about that is remembered.
        void SamiAsks() => Hud.OpenDial("Sami", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Drop him at the corner", Icon = "door", Sub = "Two streets short, lights off, every night from now on", Pick = () => SamiSaid(2, "Nobody will see the truck. Thank you. This is a good thing you do.") },
            new RadialDial.Item { Label = "Move his family", Icon = "house-with-garden", Tag = "$2,000", Enabled = CanBuy(Save, 2000), Sub = "A room on the other side of the river, paid until spring", Pick = () => { Spend(2000, "A room for Sami's family"); SamiSaid(3, "I will not say thank you. There is no word that is big enough."); } },
            new RadialDial.Item { Label = "He'll be fine", Icon = "waving-hand", Sub = "You've got your own problems", Pick = () => SamiSaid(-1, "Of course. Yes. I will be fine.") },
        }, new RadialDial.Options { Icon = "house", MustPick = true, Text = "Sami waits until Reece has gone round the back of the truck.\n\n\"When you drive me home, people look out of the windows. They look at the truck, and then they look at my door. I have a daughter. Do you understand what I am asking?\"" });
        void SamiSaid(int trust, string line) { Save.tourSami = trust; if (sami != null) NpcLine(sami, line, 4); if (!Shooting) Save.Write(); }

        // ---------- Nights ----------

        IEnumerator TourSleep(bool? shells = null, bool? gate = null)
        {
            tourBusy = true; contractBusy = true; jobButtonUp = false; ShowScoreButton(null); You.ResetAll(); yield return Curtain(1, 0.7f);
            string held = null;
            if (gate ?? shells == null && NightDue)
            {
                yield return NightAtTheGate(); if (!OnContract || missionStage != AttackStage) { tourBusy = false; yield break; }
                contractBusy = true; yield return new WaitForSeconds(2.2f); held = GateHeldSays(); yield return Curtain(1, 1.2f); TourLight(false); AtPost("door"); yield return null;
            }
            else if (shells ?? Random.value < (HasUp(UpTowers) ? 0.17f : 0.33f))
            {
                // Three in the morning.
                TourLight(true); var (door, yaw) = TourPlace("door"); You.Place(CityStand(new Vector2(door.x, door.z), 3), yaw); DeployCamera(yaw); Rig.ShoulderFrom(yaw); yield return null; yield return null; yield return Curtain(0, 0.5f); contractBusy = false;
                tourShelled = true; tourShellAt = Time.time + 1.2f; tourShellEnd = Time.time + 26; Radio("Vance", "INCOMING! Up, up! Get under the hall roof!", 3); SetObjective(TourPlace("table").at, "Get to the map hall"); for (int i = 0; i < 4 && i < squad.Count; i++) { var t = TourPlace("table").at; lakePosts[i] = (CityStand(new Vector2(t.x - 3 + i * 2, t.z - 4), 3), i * 40); } lakePace = 4.6f;
                while (tourShelled && OnContract) yield return null; if (!OnContract || missionStage != BaseStage) { tourBusy = false; yield break; }
                contractBusy = true; yield return new WaitForSeconds(2.6f); yield return Curtain(1, 0.7f);
            }
            TourMorning(); yield return null; yield return null; yield return new WaitForSeconds(0.5f); yield return Curtain(0, 0.9f); contractBusy = false; tourBusy = false;
            Hud.Say(held ?? "Day " + TourToday + (OnPayDays ? "   +$" + TourRate.ToString("N0") : ""), Hud.Gold, held != null ? 5 : 2.4f); Radio(HarrowNames[Random.Range(0, 4)], held != null ? "Sun's up. Look at the gate. Look at it. And we're still here." : TourWakes[Random.Range(0, TourWakes.Length)], 3.4f);
        }

        /// Month two pays double, and month three doubles that.
        int TourRate => (Save.dayRate > 0 ? Save.dayRate : 600) * (MonthNow == 3 ? 4 : MonthNow);
        static readonly string[] TourWakes = { "Nothing happened. Write that down, it's rare.", "Morning. There's coffee, or something that used to be.", "They hit the power station again. You slept through it.", "Quiet night. I didn't sleep at all.", "Somebody left bread at the gate. Nobody knows who. It was good bread." };

        void TourMorning()
        {
            Save.tourDay++; string news = HandsMorning(); SquadBack(); TourPeople(); if (news != null) StartCoroutine(MorningNews(news)); Save.hp = 100; Save.needs[(int)Need.Energy] = 100; if (OnPayDays) Earn(TourRate, "Harrow Group"); UpsMorning(); if (WarLight.Night) TourLight(false); var b = TourPlace("door"); foreach (var f in foes.ToArray()) if (f.Down) { }
            You.Place(CityStand(new Vector2(b.at.x, b.at.z), 3), 0); DeployCamera(0); Rig.ShoulderFrom(0); TourPosts(); for (int i = 0; i < 4 && i < squad.Count; i++) squad[i].Body.transform.position = lakePosts[i].Value.at; if (objBeacon != null) objBeacon.SetActive(false); tourSpot = "?"; if (!Shooting) Save.Write();
        }

        /// Shells walking across the yard: never on top of you if you keep moving, and nothing gets through the hall's roof.
        void ShelledTick()
        {
            var me = You.transform.position; var t = TourPlace("table").at; bool under = Mathf.Abs(me.x - t.x) < 7 && Mathf.Abs(me.z - t.z) < 8; if (under && Time.time < tourShellEnd - 5) tourShellEnd = Time.time + 5;
            if (Time.time > tourShellAt && Time.time < tourShellEnd - 2)
            {
                tourShellAt = Time.time + Random.Range(1.3f, 2.9f);
                for (int i = 0; i < 30; i++) { var o = Random.insideUnitCircle.normalized * Random.Range(9f, 24f); var at = me + new Vector3(o.x, 0, o.y); if (at.z > karsa.O.z - 4 || Mathf.Abs(at.x - t.x) < 10 && Mathf.Abs(at.z - t.z) < 11 || !WalkableHere(at)) continue; StartCoroutine(TheirShell(at, 46)); break; }
            }
            if (Time.time > tourShellEnd) { tourShelled = false; if (objBeacon != null) objBeacon.SetActive(false); Radio("Dalton", under ? "That's it. Count heads. Everybody? Good. Back to bed." : "That's it. And you, next time: UNDER the roof.", 3.4f); }
        }

        /// One of theirs coming in: you hear it before it's there.
        IEnumerator TheirShell(Vector3 at, float dmg) { yield return Whistle(at, 1.15f); if (!OnContract || karsa == null) yield break; Blow(at, 6.5f, dmg, false, 1.25f); WarLight.Flash(at + Vector3.up * 1.5f, 28, 24, 0.2f); }

        // ---------- Out of the gate and back in ----------

        void LeavePost()
        {
            jobButtonUp = false; ShowScoreButton(null); lakeNoGun = false; postsOn = false; for (int i = 0; i < 4; i++) lakePosts[i] = null; OpenCity(ContractMission); tourSpot = "?";
        }

        /// Walking home from the city, or put back there after a job.
        void BackAtPost() { cityWant = -1; AtPost(null); Radio("Imani", "Gate's behind us. Guns down.", 2.4f); if (!Shooting) Save.Write(); }

        IEnumerator BackToPost(string spot) { contractBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.45f); onBid = null; if (OnPass || OnPort || OnFront) yield return ZoneTo(0); if (WarLight.Night) TourLight(false); AtPost(spot); yield return null; yield return null; yield return null; yield return Curtain(0, 0.8f); contractBusy = false; }

        /// Gone down out there, on a job or on a walk: Vance sews, and a day is gone.
        void TourDown()
        {
            bool alone = tourSolo && missionStage == JobStage || missionStage == CityStage && !squad.Exists(a => a.Active && !a.Aboard); if (missionStage != BaseStage && alone && MayBeTaken) { TakenPrisoner(); return; }
            if (onBid != null) { CompanyDown(); return; } if (missionStage != BaseStage) SettleWounded(false); if (missionStage == AttackStage) { gateLost = true; int took = Mathf.Min(4000, (int)Mathf.Max(0, Save.money) / 10); if (took > 0) Spend(took, "What they took from Post Nine"); } Gore.Clean(You.Look); Save.hp = 65; Save.tourDay++; Sfx("ui_error_004", 0.6f); StartCoroutine(TourWakeUp());
        }
        IEnumerator TourWakeUp() { yield return BackToPost("door"); Radio("Vance", "Eleven stitches. You were out for a day. Don't make me run out of thread.", 4); }

        // ---------- Quiet, and what might be under it ----------

        float omenAt; AudioSource omenSound; Avatar watcher; float watcherAt; Vector3 watcherTo;
        /// Something's off. Half the time it's nothing: a phone rings in an empty house, the shutters come down one after the
        /// other, a dog stops barking, a man on the corner looks at you and walks away. The other half, they come.
        void Omen(Vector3 me, float odds = 0.5f, int kind = -1)
        {
            omenAt = Time.time + Random.Range(32f, 70f); bool real = Random.value < odds; if (kind < 0) kind = Random.Range(0, sami != null ? 5 : 4); var side = Quaternion.Euler(0, Random.value < 0.5f ? 80 : -80, 0) * Flat(You.transform.forward).normalized; var at = me + side * Random.Range(9f, 16f) + Vector3.up * 2.5f;
            switch (kind)
            {
                case 0: StartCoroutine(OmenRings(at)); break;
                case 1: StartCoroutine(OmenShuts(me)); break;
                case 2: StartCoroutine(OmenDog(at)); break;
                case 3: if (!Watched(me)) StartCoroutine(OmenDog(at)); break;
                case 4: if (Save.tourSami >= 0) NpcLine(sami, new[] { "...", "Wait.", "Those children. They were playing here a minute ago." }[Random.Range(0, 3)], 2.4f); break;
            }
            StartCoroutine(OmenThen(real, missionStage));
        }

        IEnumerator OmenThen(bool real, int stage)
        {
            yield return new WaitForSeconds(Random.Range(4f, 15f)); if (!InKarsaCity || missionStage != stage || contractBusy) yield break;
            if (real) CityPatrol(You.transform.position); else if (Random.value < 0.5f && squad.Exists(a => a.Active)) Radio(HarrowNames[Random.Range(0, 4)], new[] { "Nothing. It was nothing.", "Okay. Breathe. Keep walking.", "I really thought that was it.", "My heart's going to need a day off." }[Random.Range(0, 4)], 2.8f);
        }

        void OmenPlay(string clip, Vector3 at, float vol)
        {
            if (omenSound == null) { omenSound = new GameObject("Somewhere close").AddComponent<AudioSource>(); omenSound.transform.SetParent(karsa.transform, false); omenSound.spatialBlend = 1; omenSound.minDistance = 5; omenSound.maxDistance = 60; omenSound.rolloffMode = AudioRolloffMode.Linear; }
            omenSound.transform.position = at; var c = Resources.Load<AudioClip>("PocketPet/" + clip); if (c != null) omenSound.PlayOneShot(c, vol);
        }
        IEnumerator OmenRings(Vector3 at) { for (int i = 0; i < 4 && karsa != null; i++) { OmenPlay("AirAudio/under_phone_ring", at, 0.7f); yield return new WaitForSeconds(i == 2 ? 3.4f : 2.7f); } }
        IEnumerator OmenShuts(Vector3 me) { for (int i = 0; i < 4 && karsa != null; i++) { OmenPlay("AirAudio/under_shutter", me + Quaternion.Euler(0, i * 97, 0) * Vector3.forward * (8 + i * 3) + Vector3.up * 2, 0.8f); yield return new WaitForSeconds(Random.Range(0.5f, 1.3f)); } }
        IEnumerator OmenDog(Vector3 at) { string[] b = { "Audio/dog_bark", "Audio/dog_bark_b", "Audio/dog_bark_c" }; int n = Random.Range(4, 8); for (int i = 0; i < n && karsa != null; i++) { OmenPlay(b[Random.Range(0, 3)], at, 0.75f); yield return new WaitForSeconds(Random.Range(0.35f, 0.9f)); } }

        /// A man standing further up the street, looking. Then he puts his phone away and goes round the corner.
        bool Watched(Vector3 me)
        {
            if (watcher != null) return true; var f = Flat(Rig.Cam.transform.forward).normalized;
            for (int i = 0; i < 40; i++)
            {
                var at = me + Quaternion.Euler(0, Random.Range(-32f, 32f), 0) * f * Random.Range(20f, 38f); if (!karsa.Grid.Stand(at, 0.4f) || WarCity.Wet(at) || !Clear(me, at)) continue;
                for (int j = 0; j < 30; j++) { var to = at + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(8f, 18f); if (!karsa.Grid.Stand(to, 0.4f) || WarCity.Wet(to) || Clear(me, to) || !Clear(at, to)) continue; watcherTo = to; watcher = Avatar.Spawn(karsa.transform, "Casual_Bald", 3, 1, 9, 2, "A man on the corner"); watcher.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(me - at))); watcher.Play("idle", true, true); watcherAt = Time.time + Random.Range(3f, 6f); return true; }
            }
            return false;
        }

        void WatcherTick(float dt)
        {
            if (watcher == null) return; var p = watcher.transform.position; var me = You.transform.position; if (Time.time < watcherAt && (me - p).sqrMagnitude > 81) { var l = Flat(me - p); if (l.sqrMagnitude > 0.1f) watcher.transform.rotation = Quaternion.LookRotation(l); return; }
            var to = Flat(watcherTo - p); float quick = Time.time > watcherAt + 1 && foes.Exists(f => f.Active && f.Team == 2 && !f.Calm) ? 4.4f : 1.5f; if (to.magnitude < 0.5f || Time.time > watcherAt + 30) { Destroy(watcher.gameObject); watcher = null; return; }
            watcher.transform.position += to.normalized * Mathf.Min(to.magnitude, quick * dt); watcher.transform.rotation = Quaternion.Slerp(watcher.transform.rotation, Quaternion.LookRotation(to), dt * 6); watcher.Play(quick > 2.6f ? "run" : "walk", false, true);
        }

        // ---------- People who walk with you ----------

        class Escort { public Avatar B; public readonly List<Vector3> Way = new List<Vector3>(); public float LookAt, Hp = 100, Scared, StillFor; public Vector3 WasAt; public bool Down; }

        /// Where to head next along a way: as far on as you can walk to in a straight line with your shoulders clear, or the next square if a corner's in the way.
        Vector3 NextOn(List<Vector3> way, Vector3 p)
        {
            if (way.Count == 0) return p; var g = karsa.Dry ?? karsa.Grid;
            for (int i = Mathf.Min(3, way.Count - 1); i > 0; i--) { var d = Flat(way[i] - p); int n = Mathf.CeilToInt(d.magnitude / 0.3f); bool free = true; for (int k = 1; k <= n && free; k++) free = g.Stand(p + d * (k / (float)n), 0.34f); if (free) return way[i]; }
            return way[0];
        }

        /// One step of the way there: straight if nothing's between, otherwise round it. True once they've arrived.
        bool Lead(Escort w, Vector3 goal, float speed, float dt, float stop = 0.5f)
        {
            var p = w.B.transform.position; var to = Flat(goal - p); if (to.magnitude <= stop) { w.B.Play("idle", false, true); return true; }
            if (!(to.magnitude < 16 && Clear(p, goal)))
            {
                if (Time.time > w.LookAt) { w.LookAt = Time.time + 1.4f; w.Way.Clear(); foreach (var c in (karsa.Dry ?? karsa.Grid).FindPath(HouseGrid.ToCell(p), HouseGrid.ToCell(goal), true)) w.Way.Add(HouseGrid.ToWorld(c)); }
                while (w.Way.Count > 1 && Flat(w.Way[0] - p).sqrMagnitude < 0.8f) w.Way.RemoveAt(0); if (w.Way.Count > 0) to = Flat(NextOn(w.Way, p) - p);
            }
            else w.Way.Clear();
            if (to.sqrMagnitude < 0.001f) { w.B.Play("idle", false, true); return false; }
            // Caught on a corner for two seconds: squeeze past it, onto the next square of the way.
            if (Flat(p - w.WasAt).magnitude > 0.5f) { w.WasAt = p; w.StillFor = 0; } else if ((w.StillFor += dt) > 2 && w.Way.Count > 0) { w.StillFor = 0; w.B.transform.position = p = Vector3.MoveTowards(p, new Vector3(w.Way[0].x, p.y, w.Way[0].z), 1.5f); w.Way.Clear(); w.LookAt = 0; return false; }
            var step = to.normalized * Mathf.Min(to.magnitude, speed * dt); if (WalkableHere(p + step)) w.B.transform.position = p + step; else for (int s = -1; s <= 1; s += 2) { var q = p + Quaternion.Euler(0, s * 65, 0) * step; if (WalkableHere(q)) { w.B.transform.position = q; break; } }
            w.B.transform.rotation = Quaternion.Slerp(w.B.transform.rotation, Quaternion.LookRotation(to), dt * 8); w.B.Play(speed > 2.6f ? "run" : "walk", false, true); return false;
        }

        /// Staying close behind you, and getting down when it's loud.
        void Follow(Escort w, int place, float dt, bool duck = true)
        {
            if (w.B == null || w.Down) return; var me = You.transform.position; var pose = WoundPose.On(w.B); bool hot = duck && foes.Exists(f => f.Team == 2 && f.Active && !f.Calm && (f.Pos - w.B.transform.position).sqrMagnitude < 40 * 40 && Time.time - f.LastShot < 3); if (hot) w.Scared = Time.time + 2.2f;
            if (Time.time < w.Scared && Flat(me - w.B.transform.position).magnitude < 26) { pose.Now = WoundPose.Shape.Kneel; pose.Arms = WoundPose.Hands.Head; w.B.Play("idle", false, true); return; }
            pose.Now = WoundPose.Shape.None; pose.Arms = WoundPose.Hands.Free; float d = Flat(me - w.B.transform.position).magnitude; Lead(w, me, d > 7 ? 4.6f : d > 4 ? 3 : 1.9f, dt, 1.7f + place * 0.8f);
        }
    }
}
