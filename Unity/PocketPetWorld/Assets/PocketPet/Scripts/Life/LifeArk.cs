using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Living in the Ark: the blast door, the lever that shuts it, a suite you can buy and furnish, and what there is
    /// to do while the world ends upstairs.
    public partial class Life
    {
        const int SuitePrice = 750000;
        float gateAt, gateMoving, lockSwing, arkChatAt; bool lockedDown, suiteBusy, stageOn; readonly List<Groove> cast = new List<Groove>();

        /// Hands the room your choices before it's built.
        void ArkNow()
        {
            Workplace.ArkMine = Save.arkSuite; Workplace.ArkStyle = Save.arkStyle; Workplace.ArkView = Save.arkView; Workplace.ArkExtras.Clear(); foreach (var i in Save.arkItems) Workplace.ArkExtras.Add(i);
        }

        void ClearArk() { gateAt = gateMoving = 0; lockedDown = suiteBusy = stageOn = false; cast.Clear(); trainAt = null; }

        // ---------- The way in ----------

        void WireMetro(Workplace w) => w.St["metro"].Add(new Act { Name = "Go down to the Deep Line", Door = true, Dial = true, Minutes = 0, Blocked = s => s.deepPass || s.blockOwned != 0 || BeenTo(6) ? null : "The turnstile wants a Deep Line pass. The man at the papers stall prints them, or own something on this street.", OnDone = l => l.StartCoroutine(l.MetroDown()) });

        void BuyDeepPass() { PayBusiness(DeepPassPrice, "A Deep Line pass"); Save.deepPass = true; Sfx("jingle_skill", 0.6f); Toast("One Deep Line pass, still warm. The old subway stairs are at the west end of the street, by the cart."); }
        const int DeepPassPrice = 5000;

        void WireArk(Workplace w)
        {
            arkChatAt = Time.time + 5; WireTrain(w, "ark"); gateAt = 0; w.TrainDoors(-1, 0);
            w.St["metro"].Add(new Act { Name = "Go up to Lost Avenue", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.MetroUp()) });
            w.St["gate"].Add(new Act { Name = "Hold your pass to the reader", Minutes = 0, Blocked = s => s.arkGate ? lockedDown ? "Locked down" : "It knows you" : null, OnDone = l => { l.Save.arkGate = true; AirSounds.Under("safe_clunk", 0.9f); Hud.Say("Welcome to the Ark. Please wipe your feet.", Hud.Gold, 3); } });
            w.St["lockdown"].Add(new Act { Name = "Pull the lockdown lever", Minutes = 0, Blocked = s => lockedDown ? "It's already coming down" : !s.arkSuite ? "Residents only. Suite 4 is still for sale." : null, OnDone = l => l.StartCoroutine(l.Lockdown(w)) });
            w.St["clock4"].Add(new Act { Name = "Check the time", Minutes = 1, OnDone = l => l.Toast(new[] { "It's 4:00. Your phone disagrees.", "Still 4:00. The gardener says it's a lovely afternoon for it.", "4:00. It was 4:00 when they bought it." }[l.Save.arkTalks++ % 3]) });
            w.St["fountain"].Add(new Act { Name = "Toss in a coin · $1", Minutes = 1, Cost = 1, Main = Need.Fun, Gain = 200, Anim = "pickup", Loop = false, Done = "Someone will fish it out. They didn't get rich by leaving coins in fountains." });
            w.St["fountain"].Add(new Act { Name = "Sit and look at the sky", Minutes = 20, Main = Need.Fun, Gain = 90, Also = new[] { (Need.Energy, 20f) }, Line = "I know it's a ceiling. I know.", Done = "One of the clouds has come round four times." });
            w.St["arkpond"].Add(new Act { Name = "Feed the capybaras", Minutes = 10, Main = Need.Fun, Gain = 320, Anim = "pickup", Line = "You're the calmest people in here.", Done = "They have no idea they're a mile down. Or they do, and it's fine." });
            if (Save.arkGate) { gateAt = 0; }
            w.St["captain6"].Add(new Act { Name = "Talk to the captain", Minutes = 2, Main = Need.Social, Gain = 120, OnDone = l => l.CaptainTells(w) });
        }

        // ---------- Every frame ----------

        void ArkPlayTick(float dt)
        {
            var w = under; var me = You.transform.position; w.LampTick(me, dt); w.GardenTick(dt); w.ArkRoomsTick(dt); w.SuiteTick(); TrainWaits(w, dt); GateTick(w, me, dt);
            w.ArkTick(me, dt, Shooting || suiteBusy ? 12 : 2, h => WireWing(w, h)); if (stageOn) StageTick(w);
            if (Time.time < arkChatAt || lockedDown || You.Current != null || Hud.Busy) return;
            Avatar near = null; float best = 4.5f; string key = null;
            foreach (var id in ArkChat.Keys) { if (!w.People.TryGetValue(id, out var a) || a == null || !a.gameObject.activeInHierarchy) continue; float d = Flat(a.transform.position - me).magnitude; if (d < best) { best = d; near = a; key = id; } }
            if (near == null) { arkChatAt = Time.time + 0.5f; return; }
            arkChatAt = Time.time + 15; near.LookAt = You.Head; NpcLine(near, ArkChat[key][Save.arkTalks++ % ArkChat[key].Length], 3.6f);
        }

        static readonly Dictionary<string, string[]> ArkChat = new Dictionary<string, string[]>
        {
            ["porter"] = new[] { "Welcome to the end of the world. May I take your coat?", "The door weighs thirty tons. The bill was heavier." },
            ["rider1"] = new[] { "I only came down for the weekend. In 2009.", "The train's quicker than my helicopter. I sold the helicopter." },
            ["resident1"] = new[] { "We're told it's lovely outside. We don't check.", "I bought the suite next door too. For the quiet." },
            ["resident2"] = new[] { "It's always four o'clock. That's the whole point of the place.", "Do you know who the ninth chair is? Neither do we. We've met him." },
            ["resident3"] = new[] { "The clouds are on a loop. I've named them.", "We had a drill last week. Nobody came back up to check." },
            ["gardener"] = new[] { "Real grass. Fake sun. It's happier than most people I know.", "The capybaras came with the lease." },
            ["farmer"] = new[] { "Nine thousand days of salad. I've tasted day one.", "Take a strawberry. Take two. Who's counting?" },
            ["lifeguard"] = new[] { "No running. Really, where would you go?", "Nobody's ever drowned here. They can afford not to." },
        };

        // ---------- The door ----------

        /// It opens as you walk up to it and stays open behind you, unless somebody pulls the lever.
        void GateTick(Workplace w, Vector3 me, float dt)
        {
            if (!lockedDown) { var at = w.St["gate"].Stand; float gap = Flat(me - at).magnitude; bool want = Save.arkGate && (gateAt > 0 || gap < 17); MoveGate(w, want ? 1 : 0, dt / 4.6f); }
            if (lockedDown) w.Beacons(true, Time.time); else w.Beacons(gateMoving > 0, Time.time); gateMoving -= dt;
        }

        void MoveGate(Workplace w, float to, float by)
        {
            if (gateAt == to) { w.BlastOpen(gateAt); return; }
            if (gateAt == 0 || gateAt == 1) { AirSounds.Under("safe_clunk", 1); AirSounds.Under("blastdoor", 0.9f); Buzz(); }
            gateAt = Mathf.MoveTowards(gateAt, to, by); gateMoving = 0.5f; w.BlastOpen(gateAt); if (gateAt == 0) { AirSounds.Under("breaker", 0.9f); Buzz(); }
        }

        /// Everything shuts. Up top they look for you until there's nothing left to look for.
        IEnumerator Lockdown(Workplace w)
        {
            if (lockedDown) yield break;
            lockedDown = true; Save.arkLocks++; AirSounds.Under("latch", 1); var lever = w.LockLever; var up = lever.localRotation; yield return Over(0.45f, t => { if (lever != null) lever.localRotation = up * Quaternion.Euler(115 * Mathf.SmoothStep(0, 1, t), 0, 0); });
            AirSounds.Under("alarm", 0.8f); Hud.Say("LOCKDOWN", Hud.Coral, 2.5f); foreach (var id in new[] { "resident1", "resident2", "resident3" }) if (w.People.TryGetValue(id, out var a) && a != null) { NpcLine(a, id == "resident1" ? "Oh good. I was getting bored." : id == "resident2" ? "Is it happening? Is it finally happening?" : "Tell them to keep the noise down.", 3); break; }
            float t0 = Time.time, tick = 0; bool had = Save.wanted > 0 || Save.heat > 0;
            while (under == w && ShopIn == w && (gateAt > 0 || Time.time - t0 < 13 || Save.wanted > 0))
            {
                float dt = Time.deltaTime; if (!garageRide) MoveGate(w, 0, dt / 4.6f); tick += dt;
                if (gateAt <= 0 && tick > 1.3f) { tick = 0; if (Save.wanted > 0) { Save.wanted--; lostFor = 0; Sfx("ui_confirmation_002", 0.4f); if (Save.wanted == 0) ClearFoes(); } else if (Save.heat > 0) Save.heat = Mathf.Max(0, Save.heat - 9); }
                yield return null;
            }
            if (under != w || w == null) { lockedDown = false; yield break; }
            yield return Over(0.45f, t => { if (lever != null) lever.localRotation = up * Quaternion.Euler(115 * (1 - Mathf.SmoothStep(0, 1, t)), 0, 0); }); lockedDown = false;
            Sfx("jingle_skill", 0.5f); Toast(had ? "All clear. Up top, nobody can remember what you did." : "All clear. That was a lovely drill."); gateAt = Mathf.Max(gateAt, 0.001f);
        }

        // ---------- The wings ----------

        void WireWing(Workplace w, Workplace.BlockHouse h)
        {
            void On(string id, params Act[] acts) { if (!w.St.TryGetValue(id, out var t)) return; t.Acts.Clear(); foreach (var a in acts) t.Add(a); }
            switch (h.Id)
            {
                case "farm":
                    On("produce", new Act { Name = "Help yourself", Minutes = 10, Main = Need.Hunger, Gain = 420, Anim = "pickup", Loop = false, Line = "It tastes like June.", Done = "Best salad under any airport." }, new Act { Name = "Pick strawberries", Minutes = 15, Main = Need.Fun, Gain = 160, Also = new[] { (Need.Hunger, 120f) }, Anim = "pickup", Line = "One for the basket, two for me.", Done = "The basket is empty. Strange." }, new Act { Name = "Pick a crate of lettuce", Minutes = 6, Anim = "pickup", Loop = false, Blocked = s => s.kingState == 0 || s.kingState == 3 ? "That's a lot of lettuce for one person" : s.lettuceHeld ? "You're carrying one already" : null, OnDone = l => l.PickLettuce() });
                    break;
                case "stage":
                    On("show", new Act { Name = "Watch the show", Minutes = 60, Main = Need.Fun, Gain = 90, Also = new[] { (Need.Energy, 10f), (Need.Social, 15f) }, Pose = Pose.Sit, Line = "Shh. This is the bit with the boat.", Done = "Everyone on the boat lives. They wrote it that way." });
                    On("sing", new Act { Name = "Sing for them", Minutes = 30, Main = Need.Fun, Gain = 120, Also = new[] { (Need.Social, 60f), (Need.Energy, -12f) }, Move = "Call", Line = "This one's for anyone who still has an upstairs.", OnDone = l => l.SangForThem() });
                    cast.Clear(); for (int i = 0; i < w.StageCast.Count; i++) { var g = w.StageCast[i].gameObject.AddComponent<Groove>(); g.Now = i == 0 ? Groove.Mode.Chat : Groove.Mode.Dance; g.Style = i * 2; g.Energy = 0.7f; g.Face = w.O + new Vector3(68, 0, 60); cast.Add(g); } stageOn = true;
                    break;
                case "pool":
                    On("swim", new Act { Name = "Swim a few laps", Minutes = 0, OnDone = l => l.StartCoroutine(l.ArkSwim(w)) });
                    On("lounger", new Act { Name = "Lie back", Minutes = 45, Main = Need.Energy, Gain = 40, Also = new[] { (Need.Fun, 40f) }, Pose = Pose.Lie, Line = "Not a phone in the place.", Done = "You could get used to the end of the world." });
                    On("arktub", new Act { Name = "Soak in the hot tub", Minutes = 30, Main = Need.Hygiene, Gain = 160, Also = new[] { (Need.Fun, 70f), (Need.Energy, 25f) }, Pose = Pose.Sit, Line = "Ahhh.", Done = "Pruney. Worth it." });
                    break;
                case "suite": WireSuite(w, On); break;
            }
        }

        void StageTick(Workplace w)
        {
            if (w.StageSpots.Count == 0) return; float t = Time.time;
            for (int i = 0; i < w.StageSpots.Count; i++) { var l = w.StageSpots[i]; if (l == null) return; l.transform.position = w.O + new Vector3(64 + i * 4 + Mathf.Sin(t * 0.5f + i * 2) * 1.6f, 4.6f, 72.2f); l.color = Color.HSVToRGB(Mathf.Repeat(0.08f + 0.05f * Mathf.Sin(t * 0.21f + i * 2.1f), 1), 0.35f, 1); }
        }

        void SangForThem()
        {
            if (Save.arkSingDay == Save.day) { Toast("They've had one encore out of you today already."); return; }
            Save.arkSingDay = Save.day; Earn(1800, "Tips at the Ark theater"); Hud.Say("Somebody threw a bracelet.", Hud.Gold, 3);
        }

        /// Down the steps, two laps of the baths, and out again: at the nearest side, whenever you've had enough.
        IEnumerator ArkSwim(Workplace w)
        {
            if (garageRide) yield break;
            BeginUnderRide(); var edge = w.O + new Vector3(30.4f, 0, 66); yield return WalkRound(edge, 5); var worn = Undress(); CanLetGo("Get out"); yield return null; var body = You.Look.Body; var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; AirSounds.Under("splash", 0.6f);
            Vector3 mid = w.O + new Vector3(39, 0, 66); float a = Mathf.PI, gone = 0; You.Sitting = false; You.Look.Play("walk", true, true); const float laps = 2, speed = 0.36f; var start = edge; float deep = 0;
            while (a < Mathf.PI * (1 + laps * 2) && !LetMeGo && ShopIn == w)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += dt; float into = Mathf.Clamp01(gone / 1.8f); if (into >= 1) a += dt * speed * (0.85f + 0.3f * Mathf.Abs(Mathf.Sin(gone * 1.7f))); deep = Mathf.SmoothStep(0, 1, into);
                var on = mid + new Vector3(Mathf.Cos(a) * 6.2f, 0, -Mathf.Sin(a) * 4.2f); var at = Vector3.Lerp(start, on, deep); var way = into < 1 ? Vector3.right : new Vector3(-Mathf.Sin(a) * 6.2f, 0, -Mathf.Cos(a) * 4.2f); float yaw = Quaternion.LookRotation(way).eulerAngles.y;
                You.transform.SetPositionAndRotation(at, Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 5))); float flat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1, into));
                body.localPosition = new Vector3(0, Mathf.Lerp(-0.9f * deep, -0.50f + Mathf.Sin(gone * 2.4f) * 0.04f, flat), -0.85f * flat); body.localRotation = Quaternion.Euler(78 * flat, 0, Mathf.Sin(gone * 3.4f) * 7 * flat);
                var goal = at + You.transform.rotation * new Vector3(1.4f, 1.9f, -3.2f); goal.x = Mathf.Clamp(goal.x, w.O.x + 27, w.O.x + 51); goal.z = Mathf.Clamp(goal.z, w.O.z + 56, w.O.z + 76); float e = Mathf.SmoothStep(0, 1, gone / 1.4f); var look = Quaternion.LookRotation(at + Vector3.up * 0.1f - goal);
                cam.SetPositionAndRotation(Vector3.Lerp(gone < 1.4f ? c0 : cam.position, goal, gone < 1.4f ? e : 1 - Mathf.Exp(-dt * 2.5f)), Quaternion.Slerp(gone < 1.4f ? r0 : cam.rotation, look, gone < 1.4f ? e : 1 - Mathf.Exp(-dt * 4))); Rig.Focus = at;
                Save[Need.Fun] += dt * 1.6f; Save[Need.Hygiene] += dt * 2; Save[Need.Energy] -= dt * 0.2f; Save.skills[(int)Skill.Fitness] += dt * 1.2f; yield return null;
            }
            // Out at the nearest side.
            bool whole = !LetMeGo; var from = You.transform.position; var pool = Workplace.ArkBath; var out1 = edge; float near = 99;
            foreach (var side in new[] { new Vector3(pool.xMin - 0.6f, 0, from.z - w.O.z), new Vector3(pool.xMax + 0.6f, 0, from.z - w.O.z), new Vector3(from.x - w.O.x, 0, pool.yMin - 0.6f), new Vector3(from.x - w.O.x, 0, pool.yMax + 0.6f) })
            { var p = w.O + side; float d = Flat(p - from).magnitude; if (d < near && w.Grid.Walkable(HouseGrid.ToCell(p))) { near = d; out1 = p; } }
            var b0 = body.localPosition; var q0 = body.localRotation; var t0 = You.transform.rotation; var ashore = Flat(out1 - from); float yaw1 = ashore.sqrMagnitude > 0.01f ? Quaternion.LookRotation(ashore).eulerAngles.y : 0; AirSounds.Under("splash", 0.4f);
            if (ShopIn == w) yield return Over(Mathf.Clamp(Flat(out1 - from).magnitude / 1.6f, 0.9f, 2.4f), t => { float k = Mathf.SmoothStep(0, 1, t), up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1, t)); You.transform.SetPositionAndRotation(Vector3.Lerp(from, out1, k), Quaternion.Slerp(t0, Quaternion.Euler(0, yaw1, 0), Mathf.Min(1, t * 2))); body.localPosition = Vector3.Lerp(b0, Vector3.zero, up); body.localRotation = Quaternion.Slerp(q0, Quaternion.identity, up); });
            Dress(worn); if (ShopIn == w) UnderStand(w, out1, yaw1); garageRide = false; if (whole) Toast("Two laps, and nobody in your lane.");
        }

        // ---------- Your suite ----------

        void WireSuite(Workplace w, Action<string, Act[]> on)
        {
            void On(string id, params Act[] acts) => on(id, acts); bool mine = Save.arkSuite; Func<LifeSave, string> own = _ => Save.arkSuite ? null : "Look, don't touch. Suite 4 is for sale at the desk.";
            On("arkdesk", mine ? new Act { Name = "Redecorate", Minutes = 0, OnDone = l => l.SuiteStyleDial() } : new Act { Name = "Buy this suite", Minutes = 0, OnDone = l => l.SuiteBuyDial() }, new Act { Name = "Add something", Minutes = 0, Blocked = own, OnDone = l => l.SuiteExtraDial() });
            On("arkbed", new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 15, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night, world.", Done = "Good morning. Or something.", Blocked = own }, new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 13, Pose = Pose.Lie, Asleep = true, Blocked = own });
            On("arkbath", new Act { Name = "Take a long bath", Minutes = 40, Main = Need.Hygiene, Gain = 170, Also = new[] { (Need.Fun, 40f), (Need.Energy, 12f) }, Line = "They left bath salts.", Done = "Brand new.", Blocked = own });
            On("arkshower", new Act { Name = "Take a shower", Minutes = 15, Main = Need.Hygiene, Gain = 380, Line = "*singing in the shower*", Done = "Squeaky clean.", Blocked = own }, new Act { Name = "Use the bathroom", Minutes = 5, Main = Need.Bladder, Gain = 1200, Blocked = own });
            On("arkkitchen", new Act { Name = "Cook something good", Minutes = 40, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Fun, 15f) }, Trains = Skill.Cooking, Xp = 45, Prop = "pan", Line = "Everything's from down the hall.", Done = "Farm to table in ninety meters.", Blocked = own }, new Act { Name = "Coffee", Minutes = 5, Main = Need.Energy, Gain = 180, Prop = "mug", Blocked = own });
            On("arksofa", new Act { Name = "Look out of the window", Minutes = 30, Main = Need.Fun, Gain = 90, Also = new[] { (Need.Energy, 20f) }, Pose = Pose.Sit, Line = "What a view. What a liar.", Blocked = own });
            On("arkwardrobe", new Act { Name = "Change outfit", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenWardrobe(), Blocked = own });
            On("arkwindow", new Act { Name = "Change the view", Minutes = 0, OnDone = l => l.SuiteViewDial(w) });
            On("arksafe", new Act { Name = "Open the safe", Minutes = 0, Blocked = own, OnDone = l => l.OpenSafe() });
            On("arkpiano", new Act { Name = "Play the piano", Minutes = 30, Main = Need.Fun, Gain = 130, Move = "Type", Pose = Pose.Sit, Line = "I only know the sad one.", Blocked = own });
            On("arkarcade", new Act { Name = "Play a game", Minutes = 20, Main = Need.Fun, Gain = 160, Move = "Type", Line = "High score is \"THE CROWN\". Of course it is.", Blocked = own });
            On("arkguns", new Act { Name = "Pick a gun", Minutes = 0, Blocked = own, OnDone = l => l.OpenGunWall() });
            On("arkbar", new Act { Name = "Pour a drink", Minutes = 10, Main = Need.Fun, Gain = 260, Also = new[] { (Need.Energy, -8f) }, Prop = "mug", Line = "To upstairs.", Blocked = own });
            On("arktank", new Act { Name = "Watch the fish", Minutes = 15, Main = Need.Fun, Gain = 130, Line = "He's got a better place than me.", Blocked = own });
            On("arkfire", new Act { Name = "Warm your hands", Minutes = 10, Main = Need.Fun, Gain = 120, Also = new[] { (Need.Energy, 30f) }, Line = "Where does the smoke go?", Blocked = own });
        }

        /// A corner of the room, small enough to hold: floor, two walls, a window and a sofa in that style's colors.
        static GameObject SuiteModel(Transform p, Workplace.SuiteStyle s) => Prop(p, k =>
        {
            Material C(string hex, float shine = 0.4f) => Shapes.Mat(Shapes.Hex(hex), shine); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), 0, 0.5f, true, true);
            B(C(s.Floor), 0, 0.03f, 0, 1.3f, 0.06f, 1.0f); B(C(s.Wall), 0, 0.46f, -0.48f, 1.3f, 0.8f, 0.05f); B(C(s.Wall), -0.63f, 0.46f, 0, 0.05f, 0.8f, 1.0f); B(C(s.Trim, 0.8f), 0.08f, 0.52f, -0.45f, 0.84f, 0.46f, 0.02f); B(Shapes.Glow(Shapes.Hex(s.Glow)), 0.08f, 0.52f, -0.435f, 0.78f, 0.4f, 0.01f); B(C("#22324A"), 0.08f, 0.4f, -0.428f, 0.78f, 0.16f, 0.01f);
            B(C(s.Rug), 0.08f, 0.066f, 0.1f, 0.8f, 0.01f, 0.6f); B(C(s.Cloth), 0.08f, 0.16f, -0.1f, 0.66f, 0.14f, 0.26f); B(C(s.Cloth), 0.08f, 0.28f, -0.21f, 0.66f, 0.2f, 0.08f); foreach (var e in new[] { -1, 1 }) B(C(s.Cloth), 0.08f + e * 0.35f, 0.2f, -0.1f, 0.07f, 0.22f, 0.28f); B(C(s.Trim, 0.8f), 0.08f, 0.13f, 0.22f, 0.3f, 0.03f, 0.18f); k.Cyl(C(s.Trim, 0.8f), new Vector3(-0.45f, 0.06f, -0.3f), 0.015f, 0.42f, 8); k.Cyl(Shapes.Glow(Shapes.Hex(s.Glow)), new Vector3(-0.45f, 0.46f, -0.3f), 0.08f, 0.12f, 14, true, 0.5f, 0.05f);
        });

        void SuiteBuyDial()
        {
            bool can = CanBuy(Save, SuitePrice); var s = Workplace.StyleOf(Save.arkStyle);
            Hud.OpenDial("Suite 4", new List<RadialDial.Item> { new RadialDial.Item { Label = "Suite 4", Tag = "$" + SuitePrice.ToString("N0"), Enabled = can, ModelKey = "arksuite" + s.Key, Model = p => SuiteModel(p, s), Sub = can ? "Yours until the world ends, and a good while after." : ShortBy(Save, SuitePrice), Pick = BuySuite } }, new RadialDial.Options { Icon = "key", Text = "A bed, a bath, a kitchen, a window on wherever you like, and the lockdown lever by the door answers to you.", Confirm = true });
        }

        void BuySuite()
        {
            if (Save.arkSuite || !CanBuy(Save, SuitePrice)) return; float heat = Save.heat; PayBusiness(SuitePrice, "Suite 4, the Ark"); Save.heat = heat; Save.arkSuite = true; Save[Need.Fun] += 40; Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold);
            Toast("Suite 4 is yours. Pull the lever by the blast door whenever you'd like to be left alone."); RebuildSuite();
        }

        void SuiteStyleDial()
        {
            const int cost = 25000; var items = new List<RadialDial.Item>();
            foreach (var st in Workplace.SuiteStyles) { var s = st; bool now = s.Key == Save.arkStyle, can = CanBuy(Save, cost); items.Add(new RadialDial.Item { Label = s.Name, Tag = now ? "Now" : "$" + cost.ToString("N0"), Current = now, Enabled = !now && can, ModelKey = "arksuite" + s.Key, Model = p => SuiteModel(p, s), Sub = now ? "What it looks like now" : can ? "They'll have it done before you've turned round." : ShortBy(Save, cost), Pick = () => { PayBusiness(cost, "The decorators"); Save.arkStyle = s.Key; RebuildSuite(); } }); }
            Hud.OpenDial("Redecorate", items, new RadialDial.Options { Icon = "paintbrush", Confirm = true });
        }

        void SuiteExtraDial()
        {
            var items = new List<RadialDial.Item>();
            foreach (var (key, name, price, icon) in Workplace.SuiteExtras) { bool have = Save.arkItems.Contains(key), can = CanBuy(Save, price); items.Add(new RadialDial.Item { Label = name, Icon = icon, Tag = have ? "Yours" : "$" + price.ToString("N0"), Current = have, Enabled = !have && can, Sub = have ? "Already in" : can ? "Carried in by people who won't remember it." : ShortBy(Save, price), Pick = () => { PayBusiness(price, name); Save.arkItems.Add(key); RebuildSuite(); } }); }
            Hud.OpenDial("Add something", items, new RadialDial.Options { Icon = "couch-and-lamp", Confirm = true });
        }

        void SuiteViewDial(Workplace w)
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < Workplace.ArkViews.Length; i++) { int n = i; items.Add(new RadialDial.Item { Label = Workplace.ArkViews[i].name, Icon = Workplace.ArkViews[i].icon, Current = Workplace.ArkView == i, Pick = () => { w.SetArkView(n); if (Save.arkSuite) Save.arkView = n; Sfx("ui_confirmation_002", 0.4f); } }); }
            Hud.OpenDial("The window", items, new RadialDial.Options { Icon = "sunset" });
        }

        void RebuildSuite() { if (under != null && under.UnderLevel == 6 && !suiteBusy) StartCoroutine(SuiteRedone(under)); }

        /// The new room is put together out of sight and swapped in whole; you wait where you are for the second it takes.
        IEnumerator SuiteRedone(Workplace w)
        {
            suiteBusy = true; ArkNow(); Hud.CloseModal(); w.RedoSuite(); AirSounds.Under("bags", 0.7f); float t = 0, bang = 0.35f; var h = w.House("suite");
            while (under == w && h != null && !h.Wired && t < 20) { t += Time.deltaTime; if (t > bang) { bang += 0.45f; AirSounds.Under(bang % 0.9f < 0.45f ? "bags" : "latch", 0.5f); } yield return null; }
            suiteBusy = false; if (under == w) { Burst(You.Head + You.transform.forward, Hud.Gold); Sfx("jingle_skill", 0.4f); }
        }
    }
}
