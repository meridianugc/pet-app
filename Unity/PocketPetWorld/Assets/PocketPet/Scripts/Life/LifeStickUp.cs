using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Point a gun at whoever is behind a till, or at somebody on the sidewalk, close enough that they know it's for them.
    /// Nobody takes it the same way: most empty the register, some shake so hard it takes twice as long, one has pressed
    /// the button under the counter while you were talking, one says no, and one keeps a shotgun down there. No button for
    /// any of it. You aim, and they decide.
    public partial class Life
    {
        class Cornered
        {
            public enum Kind { Calm, Shaky, Stubborn, Button, Shotgun, Runner, Fighter, Armed }
            public enum Do { Shock, Hands, Empty, Done, Refuse, Duck }
            public Avatar Who; public Taken Hold; public Keeper Till; public Kind Nature; public Do Now; public float Since, For, LastAimed, Held; public int Cash; public string Place, Extra; public bool Gave, Told, Called; public Vector3 Counter;
        }
        readonly List<Cornered> cornered = new List<Cornered>();
        Avatar threatened; float threatFor, stickCallAt = -1; int stickStars; string stickSay;

        static readonly string[] CalmLines = { "Okay. Okay! It's yours.", "Easy. I'm opening it.", "Take it. I just work here." };
        static readonly string[] ShakyLines = { "Oh God. Oh God. Please don't.", "I'm trying! It sticks!", "Please, I have kids!" };
        static readonly string[] StubbornLines = { "No. Get out of my store.", "You won't do it. I know your type.", "I've been robbed by scarier." };
        static readonly string[] FoldLines = { "All right! All right!", "Okay! Put it down, I'm doing it!" };
        static readonly string[] AgainLines = { "You again?!", "Not you. Not again.", "I told them you'd come back." };
        static readonly string[] WalletLines = { "Here! Take it, take it!", "Don't shoot! Here's my wallet!", "Okay, okay. It's all I've got." };
        static readonly string[] BoltLines = { "Help! Somebody help!", "They've got a gun!" };

        /// Shops you can pull a gun in: anywhere with somebody behind a till. Not a place you own.
        Workplace tillRoom; bool tillHere;
        bool ShopFight { get { if (ShopIn != tillRoom) { tillRoom = ShopIn; tillHere = ShopIn != null && !AtWork && airIn == null && !UnderFight && (ShopIn.Id == "house" || ShopIn.GetComponentInChildren<Keeper>(true) != null); } return tillHere && ShopIn != null && !rangeOn && !(bizIn != null && Save.empire.Get(bizIn) != null) && !(InRow && OwnsShop(bizIn.Substring(RowKey.Length))); } }

        string PlaceOf(Avatar a) { var p = a.transform.position; return (bizIn ?? (ShopIn != null ? ShopIn.name : "")) + Mathf.RoundToInt(p.x / 6) + "," + Mathf.RoundToInt(p.z / 6); }
        int RobbedDaysAgo(string place) { int i = Save.robbed.LastIndexOf(place); return i < 0 || i >= Save.robbedDay.Count ? 999 : Save.day - Save.robbedDay[i]; }

        /// Who your gun is on: the closest to the middle of the view, within a few steps, with nothing solid between.
        Avatar AtGunpoint()
        {
            bool gun = gunOut && !knifeOut && heldGun != null && (Aiming || firing), blade = gunOut && knifeOut && blockHeld; if (!gun && !blade || InCar || dying || foes.Exists(f => f.Active && !f.Calm && Flat(f.Pos - You.transform.position).sqrMagnitude < 900 && f.Team != 1)) return null;
            var cam = Rig.Cam.transform; var me = You.transform.position; float reach = gun ? 5.5f : 2; Avatar best = null; float off = 1;
            foreach (var a in Avatar.Live)
            {
                if (a == null) continue; var to = a.transform.position - me; if (Mathf.Abs(to.y) > 1.2f || to.x * to.x + to.z * to.z > reach * reach || !Fightable(a)) continue;
                // Anywhere from the belt to the face counts, and once they know it's for them it takes a lot more to lose them (they duck and reach for things).
                float g = 180; for (float y = 0.95f; y < 1.7f; y += 0.3f) g = Mathf.Min(g, Vector3.Angle(cam.forward, a.transform.position + Vector3.up * y - cam.position)); g /= cornered.Exists(x => x.Who == a) ? 30 : 11; if (g >= off || townies.Exists(t => t.Is(a)) || BrawlOf(a) != null) continue; best = a; off = g;
            }
            return best;
        }

        void StickTick(float dt)
        {
            var who = AtGunpoint();
            if (who == null || who != threatened) { threatened = who; threatFor = 0; } else threatFor += dt;
            if (who != null)
            {
                var c = cornered.Find(x => x.Who == who); if (c != null) c.LastAimed = Time.time; else if (threatFor > 0.3f) Corner(who);
                lastShotAt = Mathf.Max(lastShotAt, Time.time - 4);       // the gun stays out while you mean it
            }
            for (int i = cornered.Count - 1; i >= 0; i--) if (i < cornered.Count) CornerTick(cornered[i], dt);
            // Whoever called it in: they come once you're back outside.
            if (stickCallAt > 0 && Time.time > stickCallAt && ShopIn == null && !AtWork && !InTower) { stickCallAt = -1; if (Save.wanted < stickStars) { Save.wanted = stickStars; lostFor = 0; copClock = 2.5f; Toast(stickSay, true); Sfx("street_alarm", 0.35f); } }
            for (int i = pats.Count - 1; i >= 0; i--) if (Time.time > pats[i].at) { var (w, _) = pats[i]; pats.RemoveAt(i); if (w != null && w.isActiveAndEnabled && !w.Limp && !Scared.On(w) && Flat(w.transform.position - You.transform.position).sqrMagnitude < 500) { NpcLine(w, Pick(PatLines), 3); if (Random.value < 0.35f && Flat(w.transform.position - You.transform.position).sqrMagnitude < 64) { Scared.Start(w, Scared.Doing.Call, You.transform.position, Vector3.zero, 9); } } }
        }

        void Corner(Avatar who)
        {
            if (!Fightable(who)) return; who.TryGetComponent<Keeper>(out var till); string place = PlaceOf(who); int ago = till != null ? RobbedDaysAgo(place) : 999; float r = Nature(who, 21);
            Cornered.Kind kind = till != null
                ? ago < 4 ? r < 0.4f ? Cornered.Kind.Shotgun : r < 0.75f ? Cornered.Kind.Button : Cornered.Kind.Shaky : till.Bank ? r < 0.6f ? Cornered.Kind.Button : Cornered.Kind.Calm : r < 0.36f ? Cornered.Kind.Calm : r < 0.58f ? Cornered.Kind.Shaky : r < 0.74f ? Cornered.Kind.Stubborn : r < 0.88f ? Cornered.Kind.Button : Cornered.Kind.Shotgun
                : r < 0.5f ? Cornered.Kind.Calm : r < 0.66f ? Cornered.Kind.Shaky : r < 0.84f ? Cornered.Kind.Runner : r < 0.94f ? Cornered.Kind.Fighter : Cornered.Kind.Armed;
            Corner(who, kind);
        }

        void Corner(Avatar who, Cornered.Kind kind)
        {
            who.TryGetComponent<Keeper>(out var till); string place = PlaceOf(who); bool again = till != null && RobbedDaysAgo(place) < 4;
            var c = new Cornered { Who = who, Hold = Taken.Take(who), Till = till, Nature = kind, Since = Time.time, LastAimed = Time.time, For = Random.Range(0.35f, 0.7f), Place = place };
            float late = Save.minute > 19 * 60 ? 1.5f : Save.minute > 14 * 60 ? 1.2f : 0.8f, seed = Nature(who, 40 + Save.day);
            c.Cash = till != null ? till.Bank ? Mathf.RoundToInt(2200 + seed * 5200) : Mathf.RoundToInt((160 + seed * 620) * late) : Mathf.RoundToInt(15 + seed * seed * 240); if (again) c.Cash /= 4;
            c.Extra = till == null && Nature(who, 23) > 0.45f ? Nature(who, 24) > 0.6f ? "watch" : "phone" : null;
            c.Hold.Gone = () => cornered.Remove(c); cornered.Add(c); street.Add(who); gatheredAt = Time.time;
            WoundPose.On(who).Jolt(Flat(who.transform.position - You.transform.position).normalized, 0.4f); cryAt = -9; if (kind == Cornered.Kind.Shaky || Random.value < 0.3f) Cry(who, "scream", 0.45f);
            if (again) NpcLine(who, Pick(AgainLines), 2);
            // Everybody else in there puts their hands on their heads.
            foreach (var a in Avatar.Live) if (a != null && a != who && a != You.Look && Fightable(a) && !Scared.On(a) && Flat(a.transform.position - who.transform.position).sqrMagnitude < (ShopIn != null ? 14 * 14 : 7 * 7) && Mathf.Abs(a.transform.position.y - who.transform.position.y) < 1.5f && (ShopIn != null || !townies.Exists(t => t.Is(a)))) { street.Add(a); if (ShopIn != null || Nature(a, 5) < 0.4f) Scared.Start(a, Scared.Doing.Freeze, You.transform.position, Vector3.zero, 14); else { Scared.CanStand = StreetOk; Scared.Start(a, Scared.Doing.Run, You.transform.position, Vector3.zero, 14); } }
            if (till == null) Witnessed(who.transform.position, 0, true);
        }

        /// The police hear about it: how soon after you're out of the door, and how hard they come.
        void CallItIn(float after, int stars, string say) { float at = Time.time + after; if (stickCallAt < 0 || at < stickCallAt) stickCallAt = at; stickStars = Mathf.Max(stickCallAt < 0 ? 0 : stickStars, stars); stickSay = say; }

        void Uncorner(Cornered c, Scared.Doing how, float quiet)
        {
            cornered.Remove(c); if (c.Who == null) return; WoundPose.Off(c.Who); GunPose.On(c.Who).Crouch = 0; if (c.Hold != null) c.Hold.Free(how, You.transform.position, quiet); Regesture(c.Who, quiet + 6);
        }

        /// Back to work with their hands, after a while (being scared empties them).
        void Regesture(Avatar a, float after) { if (a.TryGetComponent<Keeper>(out _)) StartCoroutine(BackToWork(a, after)); }
        System.Collections.IEnumerator BackToWork(Avatar a, float after) { yield return new WaitForSeconds(after); if (a != null && !Scared.On(a) && !a.Limp && a.TryGetComponent<PocketPet.Gesture>(out var g) && g.Now == PocketPet.Gesture.Kind.None) g.Set(PocketPet.Gesture.Kind.Rest); }

        void CornerTick(Cornered c, float dt)
        {
            var who = c.Who; if (who == null || who.Limp || !who.isActiveAndEnabled) { cornered.Remove(c); return; }
            float now = Time.time, age = now - c.Since; var me = You.transform.position; var to = Flat(me - who.transform.position); float d = to.magnitude; bool aimed = now - c.LastAimed < 0.5f, shot = firedAt > c.Since && now - firedAt < 1.2f;
            // Bent over the till they drop out of your sights. As long as the gun still points their way, it counts.
            if (c.Now == Cornered.Do.Empty && gunOut && d < 7 && Vector3.Angle(Flat(Rig.Cam.transform.forward), -to) < 50) c.LastAimed = now;
            gatheredAt = now; var pose = WoundPose.On(who); var legs = GunPose.On(who);
            if (c.Now != Cornered.Do.Empty && c.Now != Cornered.Do.Duck && d > 0.1f) who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(to), dt * 8);
            who.Play("idle", false, true);
            void Go(Cornered.Do next, float seconds) { c.Now = next; c.Since = now; c.For = seconds; }
            // You walked off, or put it away: they get out of there and make the call.
            if (d > 14 || InCar || c.Now != Cornered.Do.Done && now - c.LastAimed > 4.5f && c.Now != Cornered.Do.Duck)
            {
                if (c.Till != null && !c.Called) { c.Called = true; CallItIn(6, 1, "The clerk called the police."); }
                Uncorner(c, c.Till != null ? Scared.Doing.Call : Scared.Doing.Run, 10); return;
            }
            switch (c.Now)
            {
                case Cornered.Do.Shock:
                    if (age < c.For) return;
                    if (c.Nature == Cornered.Kind.Runner) { NpcLine(who, Pick(BoltLines), 2); Uncorner(c, Scared.Doing.Run, 14); return; }
                    if (c.Nature == Cornered.Kind.Fighter && d < 3.2f) { NpcLine(who, "You're gonna have to use it!", 2); cornered.Remove(c); var b = StartBrawl(who, true); if (b != null) { b.Temper = 1; b.NextAt = now + 0.2f; } gunOut = false; return; }
                    if (c.Nature == Cornered.Kind.Armed) { NpcLine(who, "Yeah? Me too.", 1.6f); Go(Cornered.Do.Duck, 0.75f); return; }
                    if (c.Nature == Cornered.Kind.Stubborn) { NpcLine(who, Pick(StubbornLines), 2.6f); pose.Arms = WoundPose.Hands.Free; Go(Cornered.Do.Refuse, 6.5f); return; }
                    if (c.Nature == Cornered.Kind.Shotgun) { NpcLine(who, "Sure. Money's under the counter.", 2.4f); pose.Arms = WoundPose.Hands.Up; Go(Cornered.Do.Hands, 1.1f); return; }
                    NpcLine(who, Pick(c.Till == null ? WalletLines : c.Nature == Cornered.Kind.Shaky ? ShakyLines : CalmLines), 2.6f); pose.Arms = WoundPose.Hands.Up; Go(Cornered.Do.Hands, c.Nature == Cornered.Kind.Shaky ? 1.5f : 0.9f);
                    if (c.Nature == Cornered.Kind.Button && !c.Called) { c.Called = true; CallItIn(9, 2, "There was a button under the counter. They're already here!"); }
                    return;
                case Cornered.Do.Hands:
                    if (c.Nature == Cornered.Kind.Shaky) FistHands.On(who).Shake = 1;
                    if (age < c.For) return;
                    if (c.Nature == Cornered.Kind.Shotgun) { Go(Cornered.Do.Duck, 1.15f); return; }
                    pose.Arms = WoundPose.Hands.Free; if (c.Till != null) Sfx("impactTin_medium_001", 0.5f); Go(Cornered.Do.Empty, c.Till == null ? 0.7f : c.Nature == Cornered.Kind.Shaky ? 5.5f : 2.8f); return;
                case Cornered.Do.Refuse:
                    // Closer, or one in the ceiling, and most of them come round.
                    if (aimed && d < 1.9f) c.Held += dt;
                    if (shot || c.Held > 1.6f) { NpcLine(who, Pick(FoldLines), 2); pose.Arms = WoundPose.Hands.Up; c.Nature = Cornered.Kind.Calm; Go(Cornered.Do.Hands, 0.6f); return; }
                    if (age > c.For)
                    {
                        cornered.Remove(c); var b = StartBrawl(who, true); if (b != null) { b.Temper = 1; b.Full = b.Hp = b.Full + 20; Hands(b).Take(Makeshift.Make(Town.transform, Makeshift.Index("bat"))); } gunOut = false; if (!c.Called) CallItIn(10, 1, "The clerk called the police."); return;
                    }
                    if (d < 3.4f && !c.Told && age > 2.6f) { c.Told = true; NpcLine(who, "Last chance. Walk away.", 2.2f); }
                    return;
                case Cornered.Do.Duck:
                    // Going for it. You have about a second to make up your mind.
                    legs.Crouch = Mathf.MoveTowards(legs.Crouch, c.Nature == Cornered.Kind.Shotgun ? 1.1f : 0.1f, dt * 4); pose.Arms = WoundPose.Hands.Free; if (age < c.For) return;
                    if (c.Nature == Cornered.Kind.Shotgun && (shot || c.Held > 0)) { NpcLine(who, "Okay! It's staying down there!", 2); c.Nature = Cornered.Kind.Calm; legs.Crouch = 0; pose.Arms = WoundPose.Hands.Up; Go(Cornered.Do.Hands, 0.7f); return; }
                    TakeUpArms(c); return;
                case Cornered.Do.Empty:
                    bool till = c.Till != null; if (till) { who.Play("pickup", false, true); if (now > c.Held) { c.Held = now + (c.Nature == Cornered.Kind.Shaky ? 0.75f : 0.5f); Sfx(c.Nature == Cornered.Kind.Shaky && Random.value < 0.4f ? "impactTin_medium_001" : "cash_rustle", 0.45f); } }
                    if (age < c.For) return; c.Gave = true; HandOver(c, to, d); pose.Arms = WoundPose.Hands.Up; Go(Cornered.Do.Done, 0); return;
                case Cornered.Do.Done:
                    if (c.Till == null && age > 2.2f) { Uncorner(c, Scared.Doing.Run, 12); return; }
                    if (c.Nature == Cornered.Kind.Shaky) FistHands.On(who).Shake = 1;
                    return;
            }
        }

        /// The money, on the counter or on the sidewalk between you.
        static readonly float[] TillSides = { -0.45f, 0.45f, -0.3f, 0.3f, 0 };

        void HandOver(Cornered c, Vector3 to, float d)
        {
            var who = c.Who; var way = d > 0.1f ? to / d : who.transform.forward; bool till = c.Till != null; float y = who.transform.position.y; var spot = who.transform.position + way * Mathf.Min(till ? 0.72f : 1.1f, d * 0.6f);
            float top = y; if (till)
            {
                // Beside the screen in front of them, wherever there's counter to put it on.
                top = y + 1.02f; var side = Vector3.Cross(Vector3.up, way); var mid = spot;
                foreach (float o in TillSides) if (Physics.Raycast(mid + side * o + Vector3.up * 1.7f, Vector3.down, out var hit, 1.7f) && hit.point.y > y + 0.6f && hit.point.y < y + 1.4f) { spot = mid + side * o; top = hit.point.y; break; }
            }
            var s = Haul.Make(Town.transform, till ? "bag" : "cash", new Vector3(spot.x, top + 0.005f, spot.z), Random.Range(0, 360f), c.Cash); s.Lifted = () => { if (till) { Save.robbed.Add(c.Place); Save.robbedDay.Add(Save.day); if (Save.robbed.Count > 60) { Save.robbed.RemoveAt(0); Save.robbedDay.RemoveAt(0); } Save.stickups++; } else Save.muggings++; };
            if (c.Extra != null) Haul.Make(Town.transform, c.Extra, new Vector3(spot.x, y + 0.005f, spot.z) + Vector3.Cross(Vector3.up, way) * 0.28f, Random.Range(0, 360f));
            Sfx(till ? "impactSoft_medium_000" : "impactSoft_medium_000", 0.4f); Remember(who, "robbed", 1); Rap(Crime.Robbery); Save.heat = Mathf.Min(100, Save.heat + (till ? 5 : 2)); if (!c.Called && till) { c.Called = true; CallItIn(c.Till.Bank ? 4 : 14, c.Till.Bank ? 3 : 1, "The clerk called it in. The police are looking for you."); }
        }

        /// They had one too.
        void TakeUpArms(Cornered c)
        {
            var who = c.Who; cornered.Remove(c); bool pump = c.Nature == Cornered.Kind.Shotgun; int gun = System.Array.FindIndex(Arms.Guns, g => pump ? g.Type == Arms.Shotgun : g.Type == Arms.Pistol); if (gun < 0) gun = 0;
            var at = who.transform.position; var turn = who.transform.rotation; var home = c.Hold; WoundPose.Off(who); GunPose.On(who).Crouch = 0;
            var f = SpawnFoe(0, at, gun, 60, false, who.Top, who.Bottom, null, who); f.Raid = false; f.Shop = true; f.Purse = c.Cash; f.Room = ShopIn; f.Posted = c.Till != null; f.Post = at; f.Style = Manner.Street; f.Body.transform.rotation = turn; f.NextShot = Time.time + 0.55f; f.Engaged = Time.time;
            who.gameObject.SetActive(false); street.Remove(who); away.Add((who, Time.time + 240)); Destroy(home);
            NpcLine(f.Body, pump ? "Now you get out!" : "Drop it!", 2); PlayClip(Arms.Sound("rack"), 0.7f); if (!c.Called) CallItIn(8, 2, "Gunfire at the store. The police are on their way.");
        }

        // ---------- Picking it up ----------

        Haul swagNear; float swagLooked;

        /// Money and small things go in your pocket as you reach them. Nothing to tap.
        void SwagTick()
        {
            if (Time.time < swagLooked + 0.1f && Time.time >= swagLooked) return; swagLooked = Time.time; if (InCar || dying || !Hud.Walking) return; var me = You.transform.position; swagNear = null; float best = 1.35f * 1.35f;
            foreach (var s in Haul.Live) { if (s.House != null) continue; var o = s.transform.position - me; if (o.y < -0.6f || o.y > 1.7f) continue; float d = o.x * o.x + o.z * o.z; if (d < best) { best = d; swagNear = s; } }
            if (swagNear == null || Time.time < liftFrom + 0.4f) return; Pocket(swagNear);
        }

        void Pocket(Haul s)
        {
            liftFrom = Time.time; s.Lifted?.Invoke(); int i = Haul.Index(s.Kind.Key);
            if (s.Cash > 0) { Save.dirty += s.Cash; Toast("+$" + s.Cash.ToString("N0") + " in cash"); Sfx(s.Kind.Key == "bag" ? "money_bag" : "cash_rustle", 0.6f); Burst(s.transform.position + Vector3.up * 0.2f, Hud.Gold); }
            else { Save.loot[i]++; Toast(s.Kind.Name + ". Gold Coast Pawn gives about $" + s.Kind.Worth + "."); Sfx("impactSoft_medium_000", 0.5f); }
            Destroy(s.gameObject);
        }

        /// The back counter at the pawn shop.
        string PawnBlocked() { foreach (int n in Save.loot) if (n > 0) return null; return "You've got nothing to sell"; }
        void PawnAll()
        {
            int sum = 0, count = 0; for (int i = 0; i < Save.loot.Length && i < Haul.All.Length; i++) { sum += Save.loot[i] * Haul.All[i].Worth; count += Save.loot[i]; Save.loot[i] = 0; }
            sum = Mathf.RoundToInt(sum * (Save.prisonPal ? 1.15f : 1) * (Save.empire.Get("pawn") != null ? 1.3f : 0.9f + 0.02f * Skills.Level(Save.skills[(int)Skill.Charisma]))); Save.dirty += sum; Toast("+$" + sum.ToString("N0") + " for " + count + (count == 1 ? " thing" : " things") + ", no questions"); Sfx("money_bag", 0.7f); Burst(You.Head, Hud.Gold);
        }
    }
}
