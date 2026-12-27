using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Getting into other people's houses. Stand across the street for a while and you learn who lives there, when
    /// they're out, and whether there's a dog or an alarm. Then the lock, or your boot. Inside it's dark, somebody may be
    /// asleep, and everything you touch makes a sound. What you can carry is what you get: small things go in the bag,
    /// a television takes both arms and a walk to the car.
    public partial class Life
    {
        /// One house and what has happened in it.
        class HouseJob
        {
            public enum In { Out, Asleep, Awake, Rising, Looking, Met, Gone }
            public Local Who; public int Index, Day; public float Wealth; public bool Dog, Mean, Alarm, Safe, Again, Kicked, Loud, Told, Dark; public int Pins; public readonly HashSet<string> Gone = new HashSet<string>(); public readonly Dictionary<string, string> Found = new Dictionary<string, string>();
            public In Owner; public Avatar Body; public GameObject Blanket; public Hound Hound; public float Wake, Since, AlarmAt = -1, KeysAt = -1, CallAt = -1, PathAt; public bool Ringing, AlarmOff, SafeOpen; public int Took; public List<Vector2Int> Path; public int Step;
        }
        readonly Dictionary<int, HouseJob> houseJobs = new Dictionary<int, HouseJob>(); HouseJob house; Workplace houseRoom; float houseLeft; int houseBuilt = -1, houseWanted = -1;
        static readonly Vector3 HouseAt = new Vector3(640, 0, 30);

        Local doorLocal, caseLocal; float doorLooked, caseFor, kickAt = -9; int kicks; readonly HashSet<int> cased = new HashSet<int>(); PinLock lockUi; SafeDial safeUi; AlarmBox boxUi; Vector3 fiddleAt; float houseBell, beepAt;
        Haul armful; float bagLoad; const float BagHolds = 6; Light houseTorch; string nearKind; Haul nearHaul; Workplace.Prize nearDrawer; bool InHouse => houseRoom != null && ShopIn == houseRoom && house != null;

        static float Roll(int who, int salt) { unchecked { uint h = (uint)(who * 73856093) ^ (uint)(salt * 83492791) ^ 0x9e3779b9u; h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; } }

        int BurgledDaysAgo(int i) { int at = Save.burgled.LastIndexOf(i); return at < 0 || at >= Save.burgledDay.Count ? 999 : Save.day - Save.burgledDay[at]; }

        HouseJob JobAt(Local l)
        {
            if (houseJobs.TryGetValue(l.Index, out var j) && j.Day >= Save.day - 1) return j;
            int i = l.Index, ago = BurgledDaysAgo(i); j = new HouseJob { Who = l, Index = i, Day = Save.day, Again = ago < 12, Wealth = Mathf.Clamp01(Roll(i, 1) * 0.75f + (l.Trait == Local.Habit.Shopper ? 0.25f : 0.1f)) };
            j.Dog = Roll(i, 2) < 0.34f; j.Mean = Roll(i, 3) < 0.45f; j.Alarm = j.Again || Roll(i, 4) < 0.15f + j.Wealth * 0.45f; j.Pins = Mathf.Clamp(3 + Mathf.RoundToInt(j.Wealth * 2) + (j.Again ? 1 : 0), 3, 6); if (j.Again) j.Wealth *= 0.45f; houseJobs[i] = j; return j;
        }

        // ---------- Pictures and buttons ----------

        RectTransform burgUi; Image pickLockImg, kickImg, takeImg, takeRing, treatImg, wakeImg, wakeRing, bellImg, bellRing, putDownImg, caseRing; string takePic = "bag", wakePic = "moon"; RectTransform caseCard; Image caseWho, caseDog, caseBell, caseClock, caseOut; RectTransform caseHand; string casePic = "moon";

        void SetUpBurglar()
        {
            burgUi = Ui.Rect("Break-ins", Hud.Safe); Ui.Stretch(burgUi);
            Hud.RoundButton(burgUi, "lockpick", Hud.Glass, Color.white, 128, StartLock, out pickLockImg); AtCorner(pickLockImg, 180, 300, 64); Hud.AddCaption(pickLockImg.transform, "Pick it"); Hud.RoundButton(burgUi, "boot", Hud.Glass, Color.white, 100, KickDoor, out kickImg); AtCorner(kickImg, 330, 250, 50); Hud.AddCaption(kickImg.transform, "Kick it in");
            Hud.RoundButton(burgUi, "duffel", HudOn, Color.white, 128, TakeNear, out takeImg); AtCorner(takeImg, 180, 300, 64); Hud.AddCaption(takeImg.transform, "Take"); takeRing = RingPart("Bag", takeImg.transform, Color.white, 140, 0.05f);
            Hud.RoundButton(burgUi, "bone", HudDark, Color.white, 96, GiveTreat, out treatImg); AtCorner(treatImg, 330, 250, 48); Hud.AddCaption(treatImg.transform, "Treat"); Hud.RoundButton(burgUi, "drop", HudDark, Color.white, 88, PutDown, out putDownImg); AtCorner(putDownImg, 330, 360, 44); Hud.AddCaption(putDownImg.transform, "Put down");
            Image Badge(string icon, Transform p, float size, Vector2 at, out Image pic) { var b = RoundPart(icon, p, HudDark, size, at); pic = RoundPart("Icon", b.transform, Color.white, size * 0.6f, Vector2.zero); pic.sprite = Icons.Get(icon); return b; }
            wakeImg = Badge("moon", burgUi, 84, Vector2.zero, out _); Ui.Place(wakeImg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), Vector2.one * 84); wakeRing = RingPart("Awake", wakeImg.transform, Shapes.Hex("#FF5A4E"), 92, 0.08f);
            bellImg = Badge("bell", burgUi, 84, Vector2.zero, out _); Ui.Place(bellImg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(104, -22), Vector2.one * 84); bellRing = RingPart("Left", bellImg.transform, Shapes.Hex("#FFC23D"), 92, 0.08f);

            // What you've learned about a house, over its door.
            caseCard = Ui.Rect("Watching", Hud.Root); Ui.Place(caseCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 64)); caseCard.SetAsFirstSibling(); caseRing = RingPart("Learning", caseCard, Color.white, 58, 0.1f);
            Badge("moon", caseCard, 56, new Vector2(-92, 0), out caseWho); caseClock = RoundPart("Clock", caseCard, HudDark, 56, new Vector2(-30, 0)); caseOut = RingPart("Out", caseClock.transform, Shapes.Hex("#3DDC97"), 50, 0.16f); caseHand = RoundPart("Hand", caseClock.transform, Color.white, 4, Vector2.zero).rectTransform; caseHand.pivot = new Vector2(0.5f, 0); caseHand.sizeDelta = new Vector2(4, 20);
            Badge("dog", caseCard, 56, new Vector2(32, 0), out caseDog); Badge("bell", caseCard, 56, new Vector2(94, 0), out caseBell); caseCard.gameObject.SetActive(false);
        }

        string caseOver; void BurglarHud()
        {
            bool free = FistFree && !Hud.Busy && !gunOut && !fistsOn && brawls.Count == 0, fiddling = lockUi != null || safeUi != null || boxUi != null, inside = InHouse;
            Show(pickLockImg, free && !inside && doorLocal != null && !fiddling && armful == null); Show(kickImg, pickLockImg.gameObject.activeSelf); Show(putDownImg, armful != null && !InCar && Hud.Walking && !Hud.Busy);
            if (pickLockImg.gameObject.activeSelf) { BigSpot(pickLockImg); if (GunButton) AtCorner(kickImg, 440, 308, 50); else AtCorner(kickImg, 330, 250, 50); }
            bool take = free && inside && nearKind != null && !fiddling && armful == null; Show(takeImg, take);
            if (take) { BigSpot(takeImg); SetIcon(takeImg, ref takePic, nearKind == "haul" ? nearHaul.Kind.Icon : nearKind == "drawer" ? "drawer" : nearKind == "safe" ? "dial" : "cutters", nearKind == "haul" ? "Take" : nearKind == "drawer" ? "Search" : nearKind == "safe" ? "Safe" : "Alarm"); takeRing.fillAmount = Mathf.Clamp01(bagLoad / BagHolds); }
            Show(treatImg, free && inside && house.Hound != null && house.Hound.Now != Hound.Mood.Friend && Flat(house.Hound.transform.position - You.transform.position).sqrMagnitude < 25 && !fiddling && Save.money >= 4); if (treatImg.gameObject.activeSelf) { if (GunButton) AtCorner(treatImg, 440, 308, 48); else AtCorner(treatImg, 330, 250, 48); }
            bool asleep = inside && (house.Owner == HouseJob.In.Asleep || house.Owner == HouseJob.In.Awake); Show(wakeImg, asleep); if (asleep) { wakeRing.fillAmount = house.Wake; string w = house.Owner == HouseJob.In.Asleep ? "moon" : "tv"; if (wakePic != w) { wakePic = w; wakeImg.transform.Find("Icon").GetComponent<Image>().sprite = Icons.Get(w); } }
            bool ticking = inside && house.AlarmAt > 0 && !house.AlarmOff; Show(bellImg, ticking); if (ticking) { bellRing.fillAmount = house.Ringing ? 1 : Mathf.Clamp01((house.AlarmAt - Time.time) / 26); bellRing.color = house.Ringing && Time.time % 0.4f < 0.2f ? Color.white : Shapes.Hex(house.Ringing ? "#FF5A4E" : "#FFC23D"); }

            bool card = false;
            if (caseLocal != null && !inside)
            {
                var at = Rig.Cam.WorldToScreenPoint(caseLocal.Home.Door + Vector3.up * 2.75f); if (at.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, at, null, out var p))
                {
                    card = true; caseCard.anchoredPosition = p; bool known = cased.Contains(caseLocal.Index); foreach (Transform t in caseCard) if (t != caseRing.transform && t.gameObject.activeSelf != known) t.gameObject.SetActive(known); Show(caseRing, !known); caseRing.fillAmount = caseFor / CaseTakes;
                    if (known)
                    {
                        var j = JobAt(caseLocal); string who = caseLocal.AtHome ? caseLocal.Asleep(Save.minute) ? "moon" : "person" : "walk"; if (casePic != who) { casePic = who; caseWho.sprite = Icons.Get(who); } caseWho.color = caseLocal.AtHome ? caseLocal.Asleep(Save.minute) ? Shapes.Hex("#8FB4FF") : Shapes.Hex("#FF8A5C") : Shapes.Hex("#3DDC97");
                        caseDog.color = j.Dog ? Shapes.Hex(j.Mean ? "#FF5A4E" : "#FFC23D") : new Color(1, 1, 1, 0.14f); caseBell.color = j.Alarm ? Shapes.Hex("#FFC23D") : new Color(1, 1, 1, 0.14f);
                        // A clock face: green while they're usually at work.
                        float from = caseLocal.Starts / 1440f, till = caseLocal.Ends / 1440f; bool works = till > from; caseOut.fillAmount = works ? till - from : 0; caseOut.transform.localRotation = Quaternion.Euler(0, 0, -from * 360); caseHand.localRotation = Quaternion.Euler(0, 0, -Save.minute / 1440f * 360);
                    }
                }
            }
            if (caseCard.gameObject.activeSelf != card) caseCard.gameObject.SetActive(card);
        }

        // ---------- Outside ----------

        const float CaseTakes = 4;

        void BurglarTick(float dt)
        {
            if (burgUi == null || Town == null) return; float now = Time.time; var me = You.transform.position; bool street = ShopIn == null && !AtWork && !InTower && !Deployed && !UnderFight && !dying;
            if (now > doorLooked + 0.2f || now < doorLooked)
            {
                doorLooked = now; Local door = null, look = null; float bd = 1.9f * 1.9f, bl = 32 * 32; var cam = Rig.Cam.transform;
                if (street && !InCar || street && MyCar != null && Mathf.Abs(MyCar.Speed) < 0.5f) foreach (var l in Locals.All)
                {
                    if (l.Home == null || l.Home.Trade == "lobby") continue; var to = l.Home.Door - me; to.y = 0; float d = to.sqrMagnitude; if (d > bl) continue;
                    if (!InCar && d < bd) { bd = d; door = l; } float off = Vector3.Angle(cam.forward, l.Home.Door + Vector3.up * 1.4f - cam.position); if (off < (d < 100 ? 26 : 13)) { bl = d; look = l; }
                }
                if (door != doorLocal) { doorLocal = door; kicks = 0; if (lockUi != null) EndFiddle(); } if (look != caseLocal) { caseLocal = look; caseFor = 0; }
                houseWanted = door != null && (lockUi != null || kicks > 0) ? door.Index : -1;
            }
            if (caseLocal != null && !cased.Contains(caseLocal.Index)) { if (!You.Moving && !gunOut) caseFor += dt; if (caseFor > CaseTakes) { cased.Add(caseLocal.Index); Sfx("ui_click_005", 0.4f); } }
            if (lockUi != null || safeUi != null || boxUi != null) if (Flat(me - fiddleAt).magnitude > 0.55f || gunOut || fistsOn || dying || InCar) EndFiddle();
            if (InHouse) HouseTick(dt); else { if (houseTorch != null) houseTorch.enabled = false; Stale(ref houseRoom, ref houseLeft); if (houseRoom == null) houseBuilt = -1; }
            ArmfulTick(dt); BurglarHud();
        }

        void EndFiddle() { if (lockUi != null) Destroy(lockUi.gameObject); if (safeUi != null) Destroy(safeUi.gameObject); if (boxUi != null) Destroy(boxUi.gameObject); lockUi = null; safeUi = null; boxUi = null; }

        float Nimble => Mathf.Clamp01(Save.breakins / 15f);

        void StartLock()
        {
            if (doorLocal == null || lockUi != null) return; EndFiddle(); var l = doorLocal; var j = JobAt(l); fiddleAt = You.transform.position; houseWanted = l.Index; lockUi = PinLock.Make(Hud.Safe, j.Pins, l.Index * 31 + Save.day, Nimble); You.transform.rotation = Quaternion.LookRotation(Flat(l.Home.Door - fiddleAt) + You.transform.forward * 1e-3f);
            lockUi.Opened = () => { if (lockUi != null) StartCoroutine(LockGives(l)); };
            lockUi.Slipped = () => { j.Wake += 0.06f; if (Random.value < 0.35f) Witnessed(You.transform.position, 7, false); };
        }

        System.Collections.IEnumerator LockGives(Local l) { yield return new WaitForSeconds(0.35f); EndFiddle(); if (doorLocal == l) EnterHouse(l, false); }

        void KickDoor()
        {
            if (doorLocal == null || Time.time < kickAt + 0.55f) return; var l = doorLocal; var j = JobAt(l); kickAt = Time.time; houseWanted = l.Index; bool bar = Mine.Held != null && Mine.Held.Kind.Key == "crowbar"; var at = l.Home.Door; You.transform.rotation = Quaternion.LookRotation(Flat(at - You.transform.position) + You.transform.forward * 1e-3f);
            WoundPose.On(You.Look).Jolt(-You.transform.forward, 0.6f); Rig.KickBy(1.3f, Random.Range(-1f, 1f)); Sfx("wood_hit", 0.9f); Haptics.Hit(0.8f); j.Wake += 0.4f; Witnessed(at, 20, false); kicks++;
            if (kicks >= (bar ? 1 : Mathf.Max(1, j.Pins - 1 - Skills.Level(Save.skills[(int)Skill.Fitness]) / 4))) { Sfx("wood_break", 1); j.Kicked = true; EnterHouse(l, true); }
        }

        // ---------- In ----------

        void EnterHouse(Local l, bool loud)
        {
            var j = JobAt(l); if (InCar) return; EndFiddle(); if (houseRoom != null && houseBuilt != l.Index) TakeDown(ref houseRoom); bool fresh = houseRoom == null; if (fresh) { houseRoom = Ready("house:" + l.Index); houseBuilt = l.Index; houseRoom.Exit.Add(new Act { Name = "Go outside", Minutes = 0, OnDone = x => x.LeaveHouse() }); }
            house = j; ShopIn = houseRoom; You.ResetAll(); You.Grid = houseRoom.Grid; You.Place(houseRoom.Entry, houseRoom.EntryYaw); MochiAway = true; ShopCamera(); Sfx(loud ? "wood_break_b" : "door_creak", loud ? 0.7f : 0.5f); Save.breakins++; doorLocal = null; caseLocal = null;
            if (fresh) FillHouse(j); if (loud) { j.Loud = true; HouseNoise(houseRoom.Entry, 16, 0.75f); }
            if (j.Alarm && !j.AlarmOff && j.AlarmAt < 0) j.AlarmAt = Time.time + (loud ? 13 : 26);
        }

        void FillHouse(HouseJob j)
        {
            var r = houseRoom; var root = r.transform; bool home = j.Who.AtHome, sleeps = j.Who.Asleep(Save.minute); j.Dark = Save.minute < 6.5f * 60 || Save.minute > 20 * 60; if (home && !sleeps) j.Dark = false; r.HouseLamps(!j.Dark);
            foreach (var g in r.Goods) if (!j.Gone.Contains(g.Key) && !(j.Again && Roll(j.Index, g.Key.Length * 7 + g.Key[0]) < 0.6f)) { var h = Haul.Make(root, g.Key, g.At, g.Yaw); h.House = j; }
            if (j.Body == null && j.Owner != HouseJob.In.Gone && home) PutOwner(j, sleeps ? HouseJob.In.Asleep : HouseJob.In.Awake); else if (!home && j.Owner != HouseJob.In.Gone) j.Owner = HouseJob.In.Out;
            if (j.Dog) { int b = j.Index % 5; var p = Pup.Spawn(root, b % 2 == 0 ? "Husky" : "ShibaInu", "house dog", Shapes.Hex(new[] { "#FFFFFF", "#9A9AA6", "#D98A5A", "#FFFFFF", "#8A6A50" }[b]), r.DogAt, j.Mean ? 1.15f : 0.95f); j.Hound = p.gameObject.AddComponent<Hound>(); j.Hound.Set(p, j.Mean, r.Grid); p.transform.rotation = Quaternion.Euler(0, 200, 0); if (j.Took > 0 || j.Told) j.Hound.Now = Hound.Mood.Bark; }
            if (j.Alarm) { var k = new Kit(); var white = Shapes.Mat(Shapes.Hex("#EDEBE4"), 0.4f); k.Box(white, Vector3.zero, new Vector3(0.15f, 0.2f, 0.035f), Quaternion.identity, Vector2.one, true, true); k.Box(Shapes.Glow(Shapes.Hex(j.AlarmOff ? "#30353B" : "#FF5A4E")), new Vector3(0, 0.06f, 0.019f), new Vector3(0.1f, 0.03f, 0.002f), Quaternion.identity, Vector2.one, true, true); for (int i = 0; i < 12; i++) k.Box(Shapes.Mat(Shapes.Hex("#B9B6AD"), 0.3f), new Vector3(-0.034f + i % 3 * 0.034f, 0.02f - i / 3 * 0.028f, 0.0195f), new Vector3(0.024f, 0.018f, 0.004f), Quaternion.identity, Vector2.one, true, true); var box = k.Build(root, "Alarm", true, true); box.transform.SetPositionAndRotation(r.PanelAt, Quaternion.Euler(0, 90, 0)); }
            j.Safe = r.HasSafe; if (j.Safe) { var k = new Kit(); var steel = PocketPet.Surf.Get("brushed", "#6E767F") ?? Shapes.Mat(Shapes.Hex("#6E767F"), 0.7f); k.Box(steel, new Vector3(0, 0, 0), new Vector3(0.44f, 0.36f, 0.05f), Quaternion.identity, Vector2.one, true, true); k.Box(Shapes.Mat(Shapes.Hex("#2B3036"), 0.5f), new Vector3(0, 0, 0.026f), new Vector3(0.38f, 0.3f, 0.006f), Quaternion.identity, Vector2.one, true, true); k.Tube(Shapes.Mat(Shapes.Hex("#C3C9CF"), 0.85f), new Vector3(0.02f, 0, 0.028f), new Vector3(0.02f, 0, 0.055f), 0.052f, 28); k.Tube(steel, new Vector3(-0.12f, -0.05f, 0.04f), new Vector3(-0.12f, 0.05f, 0.04f), 0.01f, 12); var box = k.Build(root, "Wall safe", true, true); box.transform.position = r.SafeAt; }
        }

        void PutOwner(HouseJob j, HouseJob.In how)
        {
            var r = houseRoom; var l = j.Who; var a = Avatar.Spawn(r.transform, l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Name); j.Body = a; j.Owner = how; j.Since = Time.time;
            if (how == HouseJob.In.Asleep) { a.transform.SetPositionAndRotation(r.LieAt, Quaternion.Euler(0, 180, 0)); a.Play("idle", false, true); a.Body.localRotation = Quaternion.Euler(-90, 0, 0); j.Blanket = Shapes.RoundedBox(a.transform, new Vector3(0, 0.03f, -0.6f), new Vector3(1.25f, 0.34f, 1.45f), Shapes.Mat(Shapes.Hex("#7F9BBF"), 0.08f), "Blanket", false, 0.17f); }
            else if (how == HouseJob.In.Awake) { a.transform.SetPositionAndRotation(r.SitAt + Vector3.up * Sim.SitLift, Quaternion.Euler(0, r.SitYaw, 0)); a.Freeze("sitdown"); }
        }

        void LeaveHouse()
        {
            var j = house; var l = j.Who; EndFiddle(); if (houseTorch != null) houseTorch.enabled = false; if (armful != null) armful.transform.SetParent(Town.transform, true);
            if (j.Took > 0 || j.Loud || j.Told) { Rap(Crime.Burglary); if (!Save.burgled.Contains(j.Index) || BurgledDaysAgo(j.Index) > 1) { Save.burgled.Add(j.Index); Save.burgledDay.Add(Save.day); while (Save.burgled.Count > 80) { Save.burgled.RemoveAt(0); Save.burgledDay.RemoveAt(0); } Locals.Did(l, Deed.BrokeIn, Mathf.Clamp(j.Took / 3f, 0.4f, 1.5f)); if (j.Body != null) Remember(j.Body, "broke-in", 1); } }
            if (j.Ringing) CallItIn(5, 2, "The alarm brought them. Get off this street."); house = null; var way = Flat(-l.Home.Into); if (way.sqrMagnitude < 0.01f) way = Flat(l.Front - l.Home.Door); if (way.sqrMagnitude < 0.01f) way = Vector3.forward; StepOutside(l.Front, Quaternion.LookRotation(way).eulerAngles.y);
        }

        // ---------- What they hear ----------

        /// Something in the house made a sound: how far it carries, and how much of it reaches the bedroom.
        void HouseNoise(Vector3 at, float reach, float much)
        {
            var j = house; if (j == null) return; noiseShown = Mathf.Max(noiseShown, reach); if (j.Hound != null) j.Hound.Hear(at, reach);
            if (j.Owner != HouseJob.In.Asleep && j.Owner != HouseJob.In.Awake || j.Body == null) return; float d = Flat(j.Body.transform.position - at).magnitude * (RoomClear(j.Body.transform.position, at) ? 1 : 1.5f); if (j.Owner == HouseJob.In.Awake) reach *= 0.6f;       // the TV's on
            if (d < reach) j.Wake += much * (1 - d / reach);
        }

        /// Nothing but air between two spots in the house (doorways count as air).
        bool RoomClear(Vector3 a, Vector3 b)
        {
            var g = houseRoom.Grid; float len = Flat(b - a).magnitude; int n = Mathf.CeilToInt(len / 0.2f); var was = HouseGrid.ToCell(a);
            for (int i = 1; i <= n; i++) { var c = HouseGrid.ToCell(Vector3.Lerp(a, b, i / (float)n)); if (c == was) continue; if (c.x != was.x && c.y != was.y) { var m = new Vector2Int(c.x, was.y); if (g.HasWall(was, m) || g.HasWall(m, c)) return false; } else if (g.HasWall(was, c)) return false; was = c; } return true;
        }

        static readonly string[] WhoLines = { "Hello? Who's there?", "Is somebody in here?!", "I heard that!" }, DialLines = { "There's somebody in my house! Send somebody!", "Police! Yes! They're in here right now!" }, MeekLines = { "Take it. Take whatever you want. Please.", "I didn't see your face. I didn't see anything." }, BatLines = { "You picked the wrong house!", "GET OUT OF MY HOUSE!" };

        float houseStep;
        void HouseTick(float dt)
        {
            var j = house; var r = houseRoom; float now = Time.time; var me = You.transform.position; j.Wake = Mathf.Max(0, j.Wake - dt * 0.018f); if (j.Hound != null) j.Hound.Tick(this, me, dt);
            if (You.Moving && (houseStep -= dt) <= 0) { houseStep = crouched ? 0.6f : 0.42f; HouseNoise(me, crouched ? 2.2f : You.Run ? 10 : 5, crouched ? 0.05f : You.Run ? 0.3f : 0.12f); }
            // The houseTorch in your hand, when the lights are off.
            if (j.Dark) { if (houseTorch == null) { houseTorch = new GameObject("Torch").AddComponent<Light>(); houseTorch.type = LightType.Spot; houseTorch.range = 11; houseTorch.spotAngle = 52; houseTorch.innerSpotAngle = 20; houseTorch.intensity = 5; houseTorch.color = Shapes.Hex("#FFF3DC"); houseTorch.shadows = LightShadows.None; } houseTorch.enabled = true; bool eyes = CameraRig.EyeCam != null; houseTorch.transform.SetPositionAndRotation(eyes ? CameraRig.EyeCam.position - CameraRig.EyeCam.up * 0.25f : me + Vector3.up * 1.2f + You.transform.forward * 0.25f, eyes ? CameraRig.EyeCam.rotation : You.transform.rotation * Quaternion.Euler(8, 0, 0)); } else if (houseTorch != null) houseTorch.enabled = false;

            // The alarm.
            if (j.AlarmAt > 0 && !j.AlarmOff)
            {
                if (!j.Ringing) { float left = j.AlarmAt - now; if (now > beepAt) { beepAt = now + (left > 14 ? 1.1f : left > 6 ? 0.6f : 0.28f); Sfx("ui_click_005", 0.35f); } if (left <= 0) { j.Ringing = true; houseBell = 0; j.Wake = 1.2f; if (!j.Told) { j.Told = true; } } }
                else if (now > houseBell) { houseBell = now + 3.6f; Sfx("street_alarm", 0.55f); if (j.Hound != null) j.Hound.Hear(me, 30); }
            }

            // Home from work, with you standing in the living room.
            if (j.Owner == HouseJob.In.Out) { if (j.KeysAt < 0 && j.Who.AtHome) { j.KeysAt = now + 4.5f; Sfx("keys", 0.8f); } else if (j.KeysAt > 0 && now > j.KeysAt) { j.KeysAt = -1; Sfx("door_creak", 0.8f); PutOwner(j, HouseJob.In.Looking); j.Body.transform.SetPositionAndRotation(r.Entry, Quaternion.Euler(0, 60, 0)); j.Body.Play("idle", false, true); j.Dark = false; r.HouseLamps(true); j.Wake = 0.6f; } }
            var a = j.Body; if (a == null || j.Owner == HouseJob.In.Gone || j.Owner == HouseJob.In.Met || j.Owner == HouseJob.In.Out) { HouseMet(j, dt); return; }
            if (a.Limp || !a.isActiveAndEnabled || BrawlOf(a) != null || cornered.Exists(c => c.Who == a)) { if (j.Owner == HouseJob.In.Asleep) GetUpFrom(j); j.Owner = HouseJob.In.Met; return; }
            var to = Flat(me - a.transform.position); float d = to.magnitude; bool clear = RoomClear(a.transform.position, me);
            switch (j.Owner)
            {
                case HouseJob.In.Asleep: if (j.Wake >= 1 || d < 0.9f && (j.Wake += dt * 0.12f) >= 1) { Rouse(j); } return;
                case HouseJob.In.Awake:
                    if (clear && d < 9 && (d < 1.4f || Vector3.Angle(a.transform.forward, to) < 62)) j.Wake += dt * (crouched ? 0.8f : 1.8f) * Mathf.Lerp(1.4f, 0.6f, d / 9); if (j.Wake >= 1) Rouse(j); return;
                case HouseJob.In.Rising:
                    a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(to + Vector3.forward * 1e-4f), dt * 7); a.Play("idle", false, true); if (now > j.Since + 1.5f) { j.Owner = HouseJob.In.Looking; j.PathAt = 0; j.Since = now; } return;
                case HouseJob.In.Looking:
                    if (clear && d < 4.2f) { Meet(j); return; }
                    if (now > j.Since + 26) { a.Play("idle", false, true); if (!j.Told) { j.Told = true; j.CallAt = now + 5; Dial(j); } return; }
                    if (now > j.PathAt) { j.PathAt = now + 0.7f; var g = r.Grid; var from = HouseGrid.ToCell(a.transform.position); var goal = HouseGrid.ToCell(me); if (!g.Walkable(goal)) goal = g.NearestWalkable(goal, from); if (!g.Walkable(from)) from = g.NearestWalkable(from, goal); j.Path = g.FindPath(from, goal); j.Step = 1; }
                    if (j.Path != null && j.Step < j.Path.Count) { var goal = HouseGrid.ToWorld(j.Path[j.Step]); goal.y = a.transform.position.y; var go = Flat(goal - a.transform.position); if (go.magnitude < 0.25f) j.Step++; else { a.transform.position += go.normalized * Mathf.Min(go.magnitude, dt * 1.7f); a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(go), dt * 9); } a.Play("walk", false, true); } else a.Play("idle", false, true); return;
            }
        }

        void GetUpFrom(HouseJob j)
        {
            var a = j.Body; if (j.Blanket != null) Destroy(j.Blanket); a.Body.localRotation = Quaternion.identity; var at = houseRoom.RiseAt; if (j.Owner == HouseJob.In.Awake) at = Flat(a.transform.position + a.transform.forward * 0.75f) + Vector3.up * houseRoom.Entry.y; if (!a.Limp) { a.transform.position = at; a.Play("idle", false, true); }
        }

        void Rouse(HouseJob j) { GetUpFrom(j); j.Owner = HouseJob.In.Rising; j.Since = Time.time; j.Dark = false; houseRoom.HouseLamps(true); Sfx("ui_click_002", 0.6f); NpcLine(j.Body, Pick(WhoLines), 2.4f); }

        void Dial(HouseJob j) { NpcLine(j.Body, Pick(DialLines), 3.2f); (j.Body.GetComponent<PocketPet.Gesture>() ?? j.Body.gameObject.AddComponent<PocketPet.Gesture>()).Set(PocketPet.Gesture.Kind.Call, null, true); }

        /// Face to face. What happens now is up to who they are.
        void Meet(HouseJob j)
        {
            var a = j.Body; j.Owner = HouseJob.In.Met; float r = Roll(j.Index, 9); a.Play("idle", false, true); if (gunOut && Aiming) { Corner(a, r < 0.2f ? Cornered.Kind.Runner : Cornered.Kind.Calm); return; }
            if (r < 0.3f) { j.Told = true; j.CallAt = Time.time + 5; Dial(j); }
            else if (r < 0.58f) { var b = StartBrawl(a, true, true); if (b != null) { NpcLine(a, Pick(BatLines), 2); b.Temper = 0.9f; Hands(b).Take(Makeshift.Make(Town.transform, Makeshift.Index("bat"))); } }
            else if (r < 0.76f) { j.Told = true; TakeUpArms(new Cornered { Who = a, Hold = Taken.Take(a), Nature = Roll(j.Index, 10) < 0.5f ? Cornered.Kind.Shotgun : Cornered.Kind.Armed, Cash = 40 + Mathf.RoundToInt(j.Wealth * 200), Place = "house", Called = false }); j.Owner = HouseJob.In.Gone; }
            else { NpcLine(a, Pick(MeekLines), 3); WoundPose.On(a).Arms = WoundPose.Hands.Up; }
        }

        void HouseMet(HouseJob j, float dt)
        {
            if (j.CallAt > 0 && Time.time > j.CallAt) { j.CallAt = -1; if (j.Body != null && !j.Body.Limp && j.Body.isActiveAndEnabled && BrawlOf(j.Body) == null) CallItIn(14, 2, "The owner called it in. They're close."); }
            var a = j.Body; if (a == null || a.Limp || BrawlOf(a) != null || !a.isActiveAndEnabled || j.Owner != HouseJob.In.Met) return; var to = Flat(You.transform.position - a.transform.position); if (to.sqrMagnitude > 0.04f && !cornered.Exists(c => c.Who == a) && !Scared.On(a)) a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(to), dt * 5);
        }

        // ---------- Taking things ----------

        void LateLook()
        {
            nearKind = null; nearHaul = null; if (!InHouse || armful != null) return; var me = You.transform.position; var r = houseRoom; var cam = Rig.Cam.transform; float best = 1.55f; var way = CameraRig.EyeCam != null ? Flat(cam.forward).normalized : You.transform.forward;
            float Score(Vector3 p) { var to = Flat(p - me); float d = to.magnitude; if (d > 1.65f) return 99; return d + (d > 0.35f ? (1 - Vector3.Dot(way, to / d)) * 0.7f : 0); }
            if (house.AlarmAt > 0 && !house.AlarmOff && !house.Ringing && Score(r.PanelAt) < best) { best = Score(r.PanelAt); nearKind = "alarm"; }
            foreach (var h in Haul.Live) if (h.House == house && h != armful) { float s = Score(h.transform.position); if (s < best) { best = s; nearHaul = h; nearKind = "haul"; } }
            foreach (var d in r.Drawers) if (!house.Gone.Contains("d:" + d.Key)) { float s = Score(d.At) + 0.12f; if (s < best) { best = s; nearDrawer = d; nearHaul = null; nearKind = "drawer"; } }
            if (house.Safe && !house.SafeOpen && (house.Gone.Contains("painting") || !r.Goods.Exists(g => g.Key == "painting")) && Score(r.SafeAt) - 0.8f < best) { nearHaul = null; nearKind = "safe"; }
        }

        void TakeNear()
        {
            if (nearKind == null || !InHouse) return; var j = house; var me = You.transform.position; fiddleAt = me;
            if (nearKind == "alarm") { EndFiddle(); boxUi = AlarmBox.Make(Hud.Safe); boxUi.Dead = () => { j.AlarmOff = true; Sfx("lock_open", 0.5f); Hud.Say("It's dead.", Hud.Mint, 1.6f); StartCoroutine(FiddleDone()); }; boxUi.Wrong = () => { j.AlarmAt = Time.time; StartCoroutine(FiddleDone()); }; return; }
            if (nearKind == "safe") { EndFiddle(); safeUi = SafeDial.Make(Hud.Safe, j.Index * 17 + 3, Nimble); safeUi.Opened = () => { j.SafeOpen = true; j.Took++; int n = Mathf.RoundToInt((1800 + Roll(j.Index, 12) * 9000) / 50f) * 50; Save.dirty += n; Toast("+$" + n.ToString("N0") + " in the safe"); Sfx("money_bag", 0.7f); Burst(houseRoom.SafeAt, Hud.Gold); StartCoroutine(FiddleDone()); }; return; }
            liftFrom = Time.time;
            if (nearKind == "drawer")
            {
                var d = nearDrawer; j.Gone.Add("d:" + d.Key); Sfx("footstep_wood_002", 0.5f); HouseNoise(d.At, 4.5f, 0.14f); float r = Roll(j.Index, d.Key.Length * 13 + d.Key[0] + 40);
                string got = r < 0.38f ? "cash" : r < 0.5f ? "watch" : r < 0.6f ? "necklace" : r < 0.7f ? "phone" : null; if (got == null) { Hud.Say(Pick(new[] { "Socks.", "Batteries and old keys.", "Take-out menus.", "Nothing." }), Color.white, 1.2f); return; }
                var h = Haul.Make(houseRoom.transform, got, d.At + Quaternion.Euler(0, d.Yaw, 0) * new Vector3(0.12f, 0.004f, 0.05f), d.Yaw + 25, got == "cash" ? 30 + Mathf.RoundToInt(Roll(j.Index, 60 + d.Key[0]) * (150 + j.Wealth * 700)) : 0); h.House = j; return;
            }
            var it = nearHaul; if (it == null) return; var k = it.Kind;
            if (k.Two) { armful = it; j.Gone.Add(k.Key); j.Took++; it.House = this; HouseNoise(it.transform.position, 6, 0.2f); Sfx("wood_drop", 0.3f); armful.gameObject.AddComponent<Armful>(); if (Mine.Held != null) Mine.Take(null); return; }
            if (bagLoad + k.Big > BagHolds) { Toast("Your bag's full. Empty it in your car.", true); return; }
            bagLoad += k.Big; j.Gone.Add(k.Key); j.Took++; HouseNoise(it.transform.position, 3, k.Key == "silver" ? 0.3f : 0.07f); if (k.Key == "silver") Sfx("knife_block_b", 0.5f); Pocket(it);
        }

        System.Collections.IEnumerator FiddleDone() { yield return new WaitForSeconds(0.6f); EndFiddle(); }

        void PutDown()
        {
            if (armful == null) return; var h = armful; armful = null; Destroy(h.GetComponent<Armful>()); var p = You.transform.position + You.transform.forward * 0.7f; h.transform.SetPositionAndRotation(p, Quaternion.Euler(0, You.transform.eulerAngles.y + 180, 0)); Sfx("wood_drop", 0.5f);
            if (InHouse) { h.transform.SetParent(houseRoom.transform, true); h.House = house; HouseNoise(p, 6, 0.2f); } else { h.House = this; leftOut.Add(h); }
        }
        readonly List<Haul> leftOut = new List<Haul>(); float eyedAt;

        /// Something big in both arms, all the way to the car.
        void ArmfulTick(float dt)
        {
            LateLook(); if (InCar) bagLoad = 0; for (int i = leftOut.Count - 1; i >= 0; i--) { var h = leftOut[i]; if (h == null) { leftOut.RemoveAt(i); continue; } float away = Flat(h.transform.position - You.transform.position).magnitude; if (away > 120) { Destroy(h.gameObject); leftOut.RemoveAt(i); } else if (armful == null && away < 1.1f && FistFree && !gunOut && Time.time > liftFrom + 1.2f && away > 0.2f && You.Moving && Vector3.Dot(You.transform.forward, Flat(h.transform.position - You.transform.position).normalized) > 0.7f) { armful = h; leftOut.RemoveAt(i); liftFrom = Time.time; h.gameObject.AddComponent<Armful>(); } }
            if (armful == null) return; if (dying || You.Look.Limp) { PutDown(); return; }
            liftFrom = -9; gunOut = false; fistsOn = false; You.Cap = Mathf.Min(You.Cap, 2.1f); bool trunk = MyCar != null && !InHouse && ShopIn == null && (InCar || Flat(Trunk(MyCar) - You.transform.position).sqrMagnitude < 2.2f * 2.2f && Mathf.Abs(MyCar.Speed) < 0.5f);
            if (trunk) { var k = armful.Kind; Save.loot[Haul.Index(k.Key)]++; Destroy(armful.gameObject); armful = null; bagLoad = 0; Sfx("car_door", 0.7f); Toast(k.Name + " in the trunk. Gold Coast Pawn gives about $" + k.Worth.ToString("N0") + "."); return; }
            if (ShopIn == null && Time.time > eyedAt) { eyedAt = Time.time + 2.5f; if (Random.value < 0.3f) Witnessed(You.transform.position, 0, false); }
        }

        void GiveTreat() { if (!InHouse || house.Hound == null || Save.money < 4) return; Save.money -= 4; liftFrom = Time.time; house.Hound.Treat(You.transform.position + You.transform.forward * 1.1f); }

        /// Teeth.
        public void Bitten(Hound h) { Hurt(7, h.transform.position); WoundPose.On(You.Look).Jolt(Flat(You.transform.position - h.transform.position).normalized, 0.5f); Rig.KickBy(1, Random.Range(-1f, 1f)); reelUntil = Time.time + 0.25f; Sfx("dog_growl", 0.8f); }
        public void Woof(Vector3 at, bool loud) { Sfx(Random.value < 0.5f ? "dog_bark" : "dog_bark_b", Mathf.Clamp01(1.1f - Flat(at - You.transform.position).magnitude / 22)); if (loud) HouseNoise(at, 24, 0.26f); }
    }

    /// A television or a painting, held out in front of you with both hands.
    [DefaultExecutionOrder(59)]
    public class Armful : MonoBehaviour
    {
        void LateUpdate()
        {
            var you = Avatar.Player; if (you == null) return; var eye = CameraRig.EyeCam; float yaw = you.eulerAngles.y; var turn = Quaternion.Euler(0, yaw, 0); var b = you.position;
            // Low enough to see over.
            if (eye != null) transform.SetPositionAndRotation(eye.position + turn * new Vector3(0, -1.02f, 0.52f), turn * Quaternion.Euler(14, 180, 0)); else transform.SetPositionAndRotation(b + turn * new Vector3(0, 0.62f, 0.46f), turn * Quaternion.Euler(8, 180, 0));
        }
    }

    /// The dog that lives there. Asleep on the floor until it hears you, then a growl, then everybody hears it. Some only
    /// bark. Some don't stop there. A treat settles most of them.
    public class Hound : MonoBehaviour
    {
        public enum Mood { Sleep, Growl, Bark, Eat, Friend }
        public Mood Now; Pup pup; bool mean, down; HouseGrid grid; float since, voice, biteAt, eatTill; Vector3 treat; Transform bone; List<Vector2Int> path; int step; float pathAt;
        public void Set(Pup p, bool mean, HouseGrid grid) { pup = p; this.mean = mean; this.grid = grid; since = Time.time; }
        internal void To(Mood m) { if (Now == Mood.Sleep && m != Mood.Sleep) { var p = transform.position; p.y -= 0.1f; transform.SetPositionAndRotation(p, Quaternion.Euler(0, transform.eulerAngles.y, 0)); down = false; } Now = m; since = Time.time; voice = 0; }
        public void Hear(Vector3 at, float reach) { float d = (at - transform.position).magnitude; if (Now == Mood.Sleep && d < reach * 0.75f) To(Mood.Growl); else if (Now == Mood.Growl && d < reach * 0.4f && Time.time > since + 1) To(Mood.Bark); }

        public void Treat(Vector3 at)
        {
            treat = at; treat.y = transform.position.y; To(Mood.Eat); eatTill = Time.time + (mean ? 14 : 9); var k = new Kit(); var m = Shapes.Mat(Shapes.Hex("#B5713A"), 0.3f); k.Tube(m, new Vector3(-0.05f, 0.02f, 0), new Vector3(0.05f, 0.02f, 0), 0.014f, 10); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Dome(m, new Vector3(e * 0.055f, 0.01f, f * 0.013f), 0.017f, 0.022f, 10, 4); bone = k.Build(transform.parent, "Treat", true, true).transform; bone.position = treat;
        }

        bool Go(Vector3 goal, float speed, float stop, float dt)
        {
            var off = goal - transform.position; off.y = 0; if (off.magnitude <= stop) { Face(off, dt); return true; }
            if (Time.time > pathAt) { pathAt = Time.time + 0.4f; var a = HouseGrid.ToCell(transform.position); var b = HouseGrid.ToCell(goal); if (!grid.Walkable(b)) b = grid.NearestWalkable(b, a); if (!grid.Walkable(a)) a = grid.NearestWalkable(a, b); path = grid.FindPath(a, b); step = 1; }
            var next = path != null && step < path.Count ? HouseGrid.ToWorld(path[step]) : goal; next.y = transform.position.y; var to = next - transform.position; to.y = 0; if (to.magnitude < 0.3f && path != null && step < path.Count) step++; else if (to.magnitude > 0.02f) { transform.position += to.normalized * Mathf.Min(to.magnitude, speed * dt); Face(to, dt); }
            pup.Play(speed > 3 ? "gallop" : "walk"); return false;
        }
        void Face(Vector3 to, float dt) { to.y = 0; if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 8); }

        public void Tick(Life life, Vector3 you, float dt)
        {
            float now = Time.time, d = Vector3.Distance(new Vector3(you.x, transform.position.y, you.z), transform.position); var to = you - transform.position;
            switch (Now)
            {
                case Mood.Sleep: pup.Play("idle_2_headlow"); if (!down) { down = true; transform.SetPositionAndRotation(transform.position + Vector3.up * 0.1f, Quaternion.Euler(0, transform.eulerAngles.y, 0) * Quaternion.Euler(0, 0, 86)); }     // flat out on their side
                    if (d < 1.5f) To(Mood.Growl); return;
                case Mood.Growl: pup.Play("idle"); Face(to, dt); if (now > voice) { voice = now + 2.4f; Life.Sfx("dog_growl", Mathf.Clamp01(1.1f - d / 14)); } if (d < 1.7f && now > since + 1.2f || d < 4 && now > since + 4.5f) To(Mood.Bark); else if (d > 7 && now > since + 9) To(Mood.Sleep); return;
                case Mood.Bark:
                    if (now > voice) { voice = now + Random.Range(0.5f, 1.1f); life.Woof(transform.position, true); }
                    if (Go(you, mean ? 5.2f : 2.6f, mean ? 0.85f : 2.4f, dt)) { pup.Play("idle"); if (mean && now > biteAt) { biteAt = now + 1.5f; life.Bitten(this); } } return;
                case Mood.Eat: if (Go(treat, 3.4f, 0.55f, dt)) pup.Play("idle_2_headlow"); if (now > eatTill) { if (bone != null) Destroy(bone.gameObject); To(mean && Random.value < 0.35f ? Mood.Growl : Mood.Friend); } return;
                default: if (d > 1.6f && d < 7) Go(you, 1.7f, 1.5f, dt); else { pup.Play("idle"); Face(to, dt); } return;
            }
        }
    }
}
