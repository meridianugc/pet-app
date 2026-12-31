using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Past the clock tower: the whole of Karsa is yours to walk, in any order. The Ash Column holds twelve places in it. Each
    /// one is quiet until you're close; between them there may be nothing for minutes, or three of them round the next corner.
    public partial class Life
    {
        internal const int HeldPay = 900; const int CityStage = 20, CityBonus = 7500;
        int cityAt = -1; bool cityWoken; float cityQuiet, cityLook, cityStir, citySaid; Vector3 cityGoal; int cityWant = -1;
        readonly List<Vector3> cityTrail = new List<Vector3>();

        /// What stands there, who says what about it, and how many hold it.
        static readonly (string name, int who, string near, int men)[] CityPlaces =
        {
            ("Hotel Varos", 1, "Ten floors of windows. I hate hotels.", 6), ("Covered market", 2, "In between the stalls. Watch your feet.", 5), ("Hospital", 3, "They're in the hospital. Aim careful in there.", 6),
            ("Embassy", 0, "Walls, towers, one gate. Somebody built that to keep people like us out.", 7), ("School", 3, "That's a school. It was a school.", 5), ("Bus yard", 2, "Between the buses. Shoot under them if you have to.", 4),
            ("Water tower", 1, "Whoever holds the tower sees the whole east side.", 4), ("Old fort", 0, "Four hundred years of people have tried that gate. Our turn.", 7), ("Radio mast", 1, "That's how they've been talking to each other. Take it off them.", 4),
            ("Cinema", 2, "I saw a film there once. The end was bad.", 5), ("Power station", 0, "They keep the lights off from in there.", 6), ("Football field", 3, "Nothing but open ground. Go round the edge.", 4),
        };
        static readonly string[] CityFree = { "That one's ours. Drink something.", "Clear. Take a minute, then we keep walking.", "It's quiet again. Enjoy it while it lasts.", "Nobody left in there. Write it down." };
        static readonly string[] CityEmpty = { "Not a soul. Even the dogs went somewhere.", "Somebody swept their step this morning.", "You hear that? No. Me neither.", "I keep thinking it's a door closing.", "My feet have had better contracts." };

        WarCity.Place CityPlace(int k) => karsa.Varos.Places.Find(p => p.Name == CityPlaces[k].name);
        bool CityHeld(int k) => (Save.karsaTaken & 1 << k) == 0;
        int CityLeft { get { int n = 0; for (int k = 0; k < CityPlaces.Length; k++) if (CityHeld(k)) n++; return n; } }
        internal int CityPlaceCount => CityPlaces.Length; internal bool CityIsHeld(int k) => CityHeld(k); internal string CityPlaceName(int k) => CityPlaces[k].name; internal string CityPlaceSays(int k) => CityPlaces[k].near;
        bool InKarsaCity => OnContract && !lakeOn && karsa != null && karsa.Varos != null;

        /// From the clock tower on.
        void OpenCity(int k)
        {
            if (Save.karsaTaken == (1 << CityPlaces.Length) - 1) Save.karsaTaken = 0;       // they came back
            mission = k; missionStage = CityStage; stageAt = Time.time; cityAt = -1; cityWoken = false; cityLook = 0; cityQuiet = Time.time + 25; citySaid = Time.time + 12; Save.plates = PlatesMost; Save.hp = 100;
            pulledUp = false; foreach (var a in squad) { if (a.Body == null || a.Dead) continue; if (a.Bleeding) Patched(a, false); if (a.Down) { Gore.GetUp(a.Body); a.Down = false; a.Frozen = false; } a.Hp = 100; }
            Radio("Dalton", "Harrow wants the rest of it. " + CityLeft + " places, any order you like. We're behind you.", 4.5f);
        }

        void CityTick(Vector3 me, int left)
        {
            if (me.z < karsa.O.z - 3 && left == 0) { BackAtPost(); return; }
            if (Bandage(Time.deltaTime, me)) handOnWound = true; else if (handOnWound) { handOnWound = false; ShowScoreButton(null); }
            if (Time.time > cityLook)
            {
                cityLook = Time.time + 0.6f;
                if (cityAt < 0 || !cityWoken)
                {
                    // The nearest one still held; it only changes its mind when another is a good deal nearer.
                    int best = -1; float near = 1e9f; for (int k = 0; k < CityPlaces.Length; k++) if (CityHeld(k)) { float d = CityAway(k, me) - (k == cityAt ? 14 : 0); if (d < near) { near = d; best = k; } }
                    if (best < 0) { CityDone(); return; } if (cityWant >= 0) { if (CityHeld(cityWant)) best = cityWant; else cityWant = -1; }
                    if (best != cityAt) { cityAt = best; cityGoal = CityStand(CityPlace(best).R.center, 14); SetObjective(cityGoal, CityPlaces[best].name); }
                    if (CityAway(cityAt, me) < 34) CityWake();
                }
                foreach (var f in foes) if (f.Team == 2 && f.Active && (f.Pos - me).sqrMagnitude > 110 * 110) { f.Leaving = true; f.GaveUp = true; f.DownAt = Time.time - 1.2f; }
            }
            if (cityWoken)
            {
                if (left == 0 && Time.time - stageAt > 6) CityTaken();
                return;
            }
            if (left > 0) { cityQuiet = Time.time + Random.Range(35f, 80f); return; }
            if (Time.time > citySaid) { citySaid = Time.time + Random.Range(28f, 55f); Radio(HarrowNames[Random.Range(0, 4)], CityEmpty[Random.Range(0, CityEmpty.Length)], 3.2f); }
            if (Time.time > cityQuiet) { cityQuiet = Time.time + Random.Range(35f, 80f); Omen(me, 0.6f); }
        }

        float CityAway(int k, Vector3 p) { var r = CityPlace(k).R; return new Vector2(Mathf.Max(0, Mathf.Abs(p.x - r.center.x) - r.width / 2), Mathf.Max(0, Mathf.Abs(p.z - r.center.y) - r.height / 2)).magnitude; }

        /// A spot to stand on near here.
        Vector3 CityStand(Vector2 at, float within)
        {
            for (float r = 0; r <= within; r += 0.7f) for (int i = 0; i < 12; i++) { var q = new Vector3(at.x + Mathf.Cos(i * 0.5236f) * r, 0, at.y + Mathf.Sin(i * 0.5236f) * r); if (karsa.Grid.Stand(q, 0.35f) && !WarCity.Low(q, out _)) return q; }
            return new Vector3(at.x, 0, at.y);
        }

        /// You're close enough: they were there all along. Some keep to where they stand, some come out to you.
        void CityWake()
        {
            var me = You.transform.position; var p = CityPlaces[cityAt]; var r = CityPlace(cityAt).R; cityWoken = true; stageAt = karsaFightAt = Time.time; Radio(HarrowNames[p.who], p.near, 3.8f); int put = 0;
            for (int tries = 0; tries < 90 && put < p.men; tries++)
            {
                var at = new Vector3(Random.Range(r.xMin - 4, r.xMax + 4), 0, Random.Range(r.yMin - 4, r.yMax + 4)); float d = (at - me).magnitude;
                if (d < 18 || !karsa.Grid.Stand(at, 0.4f) || WarCity.Low(at, out _) || d < 34 && SeenByYou(at)) continue;
                bool close = false; foreach (var o in foes) if (o.Active && (o.Pos - at).sqrMagnitude < 9) { close = true; break; } if (close) continue;
                var f = Talon(at, put % 3 != 2, p.men >= 7 && put == 0 ? 95 : 65); f.Body.transform.rotation = Quaternion.LookRotation(Flat(me - at)); f.NextShot = Time.time + Random.Range(1.5f, 4f); put++;
            }
            // Sometimes that isn't all of them.
            if (Random.value < 0.4f) CityPatrol(me);
        }

        /// Three of them on their way somewhere, and you're in it: out of a side street, never out of thin air in front of you.
        void CityPatrol(Vector3 me)
        {
            if (OnPass || OnPort) { StartCoroutine(OffTheMountain(me, 3)); return; }
            cityQuiet = Time.time + Random.Range(45f, 110f); var lanes = karsa.Varos.Lanes; var streets = karsa.Varos.Streets;
            for (int tries = 0; tries < 40; tries++)
            {
                var from = tries % 3 == 0 ? streets : lanes; var r = from[Random.Range(0, from.Count)]; var at = new Vector3(Random.Range(r.xMin + 1, r.xMax - 1), 0, Random.Range(r.yMin + 1, r.yMax - 1)); float d = (at - me).magnitude;
                if (d < 32 || d > 62 || !karsa.Grid.Stand(at, 0.4f) || WarCity.Low(at, out _) || SeenByYou(at)) continue;
                var cells = karsa.Grid.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(me)); if (cells.Count < 12 || cells.Count > 130 || (HouseGrid.ToWorld(cells[cells.Count - 1]) - me).sqrMagnitude > 9) continue;
                bool wet = false; foreach (var c in cells) if (WarCity.Low(HouseGrid.ToWorld(c), out _)) { wet = true; break; } if (wet) continue;
                // They stop well short of you and use what's there.
                int end = Mathf.Max(2, cells.Count - Random.Range(12, 18)); var way = new List<Vector3> { at };
                for (int i = 1; i < end; i++) if (i == end - 1 || cells[i + 1] - cells[i] != cells[i] - cells[i - 1]) way.Add(HouseGrid.ToWorld(cells[i]));
                int n = Random.Range(2, 5); for (int i = 0; i < n; i++) { way[0] = CityStand(new Vector2(at.x, at.z) + Random.insideUnitCircle * 2.2f, 3); Ash(way.ToArray(), i == 0 && Random.value < 0.3f); }
                karsaFightAt = Time.time; return;
            }
        }

        void CityTaken()
        {
            int k = cityAt; Save.karsaTaken |= 1 << k; cityWoken = false; cityAt = -1; cityLook = Time.time + 2.5f; cityQuiet = Time.time + Random.Range(30f, 90f); citySaid = Time.time + Random.Range(16f, 30f); HaltFight();
            Earn(HeldPay, "Harrow Group"); Sfx("jingle_skill", 0.7f); Hud.Say(CityPlaces[k].name + " is ours   +$" + HeldPay, Hud.Gold, 3); Radio(HarrowNames[Random.Range(0, 4)], CityFree[Random.Range(0, CityFree.Length)], 3.4f);
            Save.plates = PlatesMost; Save.hp = Mathf.Min(100, Save.hp + 50); foreach (var a in squad) if (!a.Down) a.Hp = 100; if (objBeacon != null) objBeacon.SetActive(false); if (!Shooting) Save.Write();
        }

        void CityDone()
        {
            int k = mission; EndMission(); ClearFoes(); Save.contracts++; Earn(CityBonus, "Harrow Group"); Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold);
            Hud.OpenDial("All of Karsa", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Post Nine", Icon = "tent", Pick = () => StartCoroutine(BackToPost("gate")) },
                new RadialDial.Item { Label = "Fly home", Icon = "airplane", Pick = LeaveKarsa },
                new RadialDial.Item { Label = "Stay a while", Icon = "refresh", Sub = "They'll be back by morning", Pick = () => OpenCity(k) },
            }, new RadialDial.Options { Icon = "shield", MustPick = true, Text = "Imani counts it off on her fingers. Twelve. Then she counts it again.\n\nNobody says anything for a while. Somewhere behind the market a shutter goes up.\n\nHarrow pays $" + CityBonus.ToString("N0") + " for the city." });
            if (!Shooting) Save.Write();
        }

        // ---------- Up to the roofs ----------

        readonly List<Rect> cityLadders = new List<Rect>(); UnityEngine.UI.Image ladderImg; string ladderSays = "";

        /// A ladder up the back of nearly every house that still has a roof (LifeLadders draws the nearest and lets you climb).
        void CityLadders() { cityLadders.Clear(); GunProbe.Carried.Clear(); GunProbe.Carried.Add(transform); GunProbe.Carried.Add(Rig.Cam.transform); foreach (var (foot, at, yaw, top) in karsa.Varos.Ladders) { AddSide(new SideLadder { Foot = foot, At = at, Yaw = yaw, Top = top, Off = 0.42f }); cityLadders.Add(foot); } }
        void NoCityLadders() { GunProbe.Carried.Clear(); if (cityLadders.Count == 0) return; if (Aloft) DropLadder(); Rooftops.On = null; Rooftops.Aloft = false; foreach (var r in cityLadders) DropSide(r); cityLadders.Clear(); }

        /// With a gun in your hands there's no Jump button: this one stands where a window's would.
        void LadderButton(bool show)
        {
            bool on = show && InKarsaCity && Rooftops.On == null && ladderNear != null && !OnLadder && !Leaping && !inCover; if (ladderImg == null) { if (!on) return; Hud.RoundButton(gunUi, "ladder", HudReady, Hud.Ink, 100, () => { if (ladderNear != null) GetOn(ladderNear, ladderUp); }, out ladderImg); AtCorner(ladderImg, 505, 450, 50); Hud.AddCaption(ladderImg.transform, "Climb"); }
            if (ladderImg.gameObject.activeSelf != on) ladderImg.gameObject.SetActive(on); if (!on) return;
            string word = ladderUp ? "Climb up" : "Climb down"; if (word != ladderSays) { ladderSays = word; ladderImg.transform.Find("Caption").GetComponent<UnityEngine.UI.Text>().text = word; }
        }

        /// Where you've walked, so the squad comes the same way: round the corners you went round, over the same bridge.
        void CityTrail(Vector3 me) { if (cityTrail.Count > 0 && (cityTrail[cityTrail.Count - 1] - me).sqrMagnitude < 0.8f) return; if (me.y > 0.4f || WarCity.Low(me, out _)) return; if (cityTrail.Count > 0 && (cityTrail[cityTrail.Count - 1] - me).sqrMagnitude > 36) cityTrail.Clear(); cityTrail.Add(me); if (cityTrail.Count > 60) cityTrail.RemoveAt(0); }

        /// The next step of that way for the i-th of them, when what's between here and their place in the line is a wall.
        bool TrailStep(int i, Vector3 p, Vector3 goal, out Vector3 to)
        {
            to = goal; if (cityTrail.Count < 6 || Flat(goal - p).sqrMagnitude < 9 && Clear(p, goal)) return false;
            // The latest spot of yours they can walk straight to, short of their place behind you.
            int last = Mathf.Max(0, cityTrail.Count - 3 - i * 2), near = 0; float best = 1e9f; for (int k = 0; k <= last; k++) { float d = Flat(cityTrail[k] - p).sqrMagnitude; if (d < best) { best = d; near = k; } }
            to = cityTrail[Mathf.Min(last, near + 2)]; return best < 100;
        }
    }
}
