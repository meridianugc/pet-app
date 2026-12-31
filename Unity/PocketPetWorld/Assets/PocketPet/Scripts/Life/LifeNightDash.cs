using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The race itself: pick somebody by looking at their car, pick what it's for, line up in the street and go. A line on the
    /// road shows the way round, the bar on top shows both cars, and the police may have something to say about it.
    public partial class Life
    {
        enum RacePhase { Off, Pick, Line, Go, After }
        RacePhase race; int racePick, raceStakes; MeetRacer raceFoe2; RaceLine raceLine; RaceDriver raceAi; float raceMine, raceT, raceOff, raceCops, raceOrbit, raceSwipe = float.NaN; int raceCount, racePot; bool raceWon, raceCopsCame, raceOver;
        RectTransform nightUi, nightMe, nightThem; Text nightName, nightCar, nightMsg, nightBig; readonly Image[] nightChips = new Image[3]; readonly Text[] nightTags = new Text[3]; LineRenderer nightWay; float nightWayAt; Vector3 nightEye, nightLook;
        /// For the test tour: a foot that drives the line for you.
        internal bool RaceBot; RaceDriver raceBot;

        /// Hands off the pedals while you're choosing or waiting for the flag.
        bool NightHeld => race == RacePhase.Pick || race == RacePhase.Line;
        bool NightRacing => race != RacePhase.Off;

        bool NightAction(out string text, out Action act)
        {
            text = null; act = null;
            if (race != RacePhase.Off || StoryOn || meetRoot == null || meetScatter || meetBuilt < 14 || meetCars.Count == 0 || Mathf.Abs(MyCar.Speed) > 0.8f || Flat(MyCar.transform.position - raceMeetAt).magnitude > 24 || Save.wanted > 0 || riding && !OnMoto || boating) return false;
            text = "Race"; act = OpenNightPick; return true;
        }

        /// What a win against this one pays.
        int NightStake(MeetRacer m) => m.R.Stake;
        /// You can only put up a car that's yours, with another one left at home, and only against somebody you've already beaten (or who has yours).
        string KeysBlocked(MeetRacer m) =>
            !OwnCar || superOut ? "Bring a car you own" : Save.fleet.Count == 0 ? "It's your only car" : !RaceBeat(m.Who) && m.Yours == null ? "Beat them for cash first" : null;

        // ---------- Choosing ----------

        void OpenNightPick()
        {
            if (MyCar.Upset) return;
            race = RacePhase.Pick; MyCar.Stop(); Dash.SetAction(null, null); Dash.Show(false); Hud.CloseMenu();
            racePick = 0; for (int i = 0; i < meetCars.Count; i++) if (!meetCars[i].Out && RaceOpen(meetCars[i].Who)) racePick = i; raceStakes = 1; raceOrbit = 0;
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 44;
            nightUi = Ui.Rect("Night race", Hud.Safe); Ui.Stretch(nightUi); var bottom = new Vector2(0.5f, 0);
            nightName = Lit(nightUi, "", 88, Color.white, bottom, new Vector2(0, 176), new Vector2(1100, 104)); nightName.fontStyle = FontStyle.Italic;
            nightCar = Lit(nightUi, "", 28, new Color(1, 1, 1, 0.85f), bottom, new Vector2(0, 276), new Vector2(1500, 40));
            Round(nightUi, "back", Hud.Glass, Color.white, 110, () => NightFlip(-1), out var l); Ui.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 20), Vector2.one * 110);
            Round(nightUi, "play1", Hud.Glass, Color.white, 110, () => NightFlip(1), out var r); Ui.Place(r.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 20), Vector2.one * 110);
            string[] art = { "hugging-face", "money-bag", "key" };
            for (int i = 0; i < 3; i++)
            {
                int k = i; Round(nightUi, "blank", Hud.Glass, Color.white, 118, () => { raceStakes = k; ShowNight(false); Sfx("ui_click_002", 0.5f); }, out nightChips[i]);
                Ui.Place(nightChips[i].rectTransform, bottom, bottom, new Vector2((i - 1) * 170, 48), Vector2.one * 118);
                var icon = nightChips[i].transform.Find("Icon").GetComponent<Image>(); icon.sprite = ActIcons.Art(i == 0 ? "waving-hand" : art[i]); icon.color = Color.white; icon.preserveAspect = true;
                nightTags[i] = Lit(nightUi, "", 24, Color.white, bottom, new Vector2((i - 1) * 170, 12), new Vector2(200, 32));
            }
            Round(nightUi, "flag", Hud.Mint, Hud.Ink, 176, NightGo, out var go); Ui.Place(go.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 34), Vector2.one * 176);
            Round(nightUi, "close", Hud.Glass, Color.white, 86, () => NightEnd(), out var x); Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 40), Vector2.one * 86);
            ShowNight(true); Sfx("ui_open_002", 0.5f);
        }

        void NightFlip(int by) { racePick = (racePick + by + meetCars.Count) % meetCars.Count; ShowNight(false); Sfx("ui_click_002", 0.4f); }

        void ShowNight(bool snap)
        {
            var m = meetCars[racePick]; bool open = RaceOpen(m.Who); string keys = KeysBlocked(m);
            if (raceStakes == 2 && keys != null) { if (!snap) Toast(keys + ".", true); raceStakes = 1; }
            nightName.text = m.R.Name.ToUpperInvariant(); nightName.color = Color.Lerp(Shapes.Hex(m.R.Tint), Color.white, 0.3f);
            nightCar.text = !open ? "BEAT " + NightRacer.All[m.Who - 1].Name.ToUpperInvariant() + " FIRST" : (m.Yours != null ? "IN YOUR " : "") + CarName(m.Model).ToUpperInvariant() + (RaceBeat(m.Who) ? "   ·   BEATEN" : "");
            nightTags[0].text = "For fun"; nightTags[1].text = "$" + NightStake(m).ToString("N0"); nightTags[2].text = "For the keys";
            for (int i = 0; i < 3; i++)
            {
                bool can = open && (i != 2 || keys == null) && (i != 1 || CanBuy(Save, NightStake(m))), on = i == raceStakes;
                nightChips[i].color = on ? (i == 2 ? Hud.Coral : Hud.Gold) : Hud.Glass; nightChips[i].rectTransform.localScale = Vector3.one * (on ? 1.12f : 0.94f); nightChips[i].transform.Find("Icon").GetComponent<Image>().color = new Color(1, 1, 1, can ? 1 : 0.3f); nightTags[i].color = new Color(1, 1, 1, can ? 1 : 0.45f);
            }
            if (m.Body != null && !m.Out) HandsOf(m.Body).Set(open ? PocketPet.Gesture.Kind.Wave : PocketPet.Gesture.Kind.Arms);
            if (snap) NightCamera(1);
        }

        static Gesture HandsOf(Avatar a) => a.TryGetComponent<Gesture>(out var g) ? g : a.gameObject.AddComponent<Gesture>();

        void NightCamera(float k)
        {
            var m = meetCars[racePick]; raceOrbit += Time.unscaledDeltaTime; float yaw = m.Yaw + (m.Yaw > 90 ? 20 : -20) + Mathf.Sin(raceOrbit * 0.3f) * 7;
            var look = m.At + Vector3.up * 0.6f + Quaternion.Euler(0, m.Yaw, 0) * Vector3.right * 0.5f; var eye = m.At + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.4f, 7.2f);
            nightEye = Vector3.Lerp(nightEye, eye, k); nightLook = Vector3.Lerp(nightLook, look, k); Rig.Cam.nearClipPlane = 0.2f; Rig.Cam.transform.SetPositionAndRotation(nightEye, Quaternion.LookRotation(nightLook - nightEye));
        }

        void NightGo()
        {
            var m = meetCars[racePick];
            if (!RaceOpen(m.Who)) { Toast("Beat " + NightRacer.All[m.Who - 1].Name + " first.", true); return; }
            if (m.Out) { Toast(m.R.Name + " is out racing right now.", true); return; }
            if (raceStakes == 1 && !CanBuy(Save, NightStake(m))) { Toast("You need $" + NightStake(m).ToString("N0") + " to put up.", true); return; }
            if (raceStakes == 2)
            {
                if (KeysBlocked(m) != null) { ShowNight(false); return; }
                // The one choice here you can't take back, so it's asked twice.
                Hud.OpenDial("Race for the keys?", new List<RadialDial.Item>
                {
                    new RadialDial.Item { Label = "Your car", Tag = "if you lose", Sub = "You lose your " + CarName(Save.car) + " for good, unless you win it back", Icon = "key", Tint = Hud.Coral, Pick = () => NightLineUp(m) },
                    new RadialDial.Item { Label = "Not tonight", Sub = "Keep your car", Icon = "cross-mark", Pick = () => { } },
                }, new RadialDial.Options { Icon = "key", Confirm = true, Text = "Win and " + m.R.Name + "'s " + CarName(m.Model) + " is yours. Lose and they drive home in yours." });
                return;
            }
            NightLineUp(m);
        }

        // ---------- The start ----------

        void NightLineUp(MeetRacer m)
        {
            raceLine = NightRoute(Save.day * 8 + m.Who, 1300, 3200);
            if (raceLine == null || raceLine.P.Count < 60) { Toast("The streets are blocked tonight. Try another one.", true); NightEnd(); return; }
            raceFoe2 = m; m.Out = true; race = RacePhase.Line; raceT = 0; raceCount = 4; raceMine = 0; raceOff = 0; raceWon = raceOver = raceCopsCame = false; racePot = raceStakes == 1 ? NightStake(m) : 0;
            if (racePot > 0) Spend(racePot, "Race stake");
            raceCops = UnityEngine.Random.value < 0.14f + 0.12f * Mathf.Min(4, nightRun) ? UnityEngine.Random.Range(0.35f, 0.75f) : 9; nightRun++;
            if (nightUi != null) Destroy(nightUi.gameObject);
            var way = raceLine.Way(0); var side = RaceLine.Right(way); var from = raceLine.P[0]; float yaw = Quaternion.LookRotation(way).eulerAngles.y;
            MyCar.transform.SetPositionAndRotation(from + side * RaceLine.Side, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); MyCar.Running = true; MyCar.NitroLeft = MyCar.NitroCap; reverseGear = false;
            // Their own car, sharpened or softened toward yours, so it's always a race and the ladder still means something.
            var mine = MyCar.Spec; var own = Car.Lineup[m.Model]; float edge = m.R.Edge;
            float accel = Mathf.Lerp(own.Accel, mine.Accel * edge, 0.75f), top = Mathf.Lerp(own.TopSpeed, mine.TopSpeed * Mathf.Lerp(1, edge, 0.7f), 0.75f);
            CarPower pull = null;
            if (mine.Real)
            {
                var like = mine.Copy(); like.Pace *= Mathf.Sqrt(Mathf.Clamp(accel / Mathf.Max(mine.Accel, 0.1f), 0.2f, 4)); pull = like.Power; top = pull.Top;
            }
            raceAi = new RaceDriver(m.Ride, raceLine, accel, top, Mathf.Lerp(0.55f, 1.15f, Mathf.InverseLerp(0.8f, 1.04f, edge)), -RaceLine.Side, pull); m.Ride.Running = true; raceAi.Step(0.0001f, false);
            raceBot = RaceBot ? new RaceDriver(MyCar, raceLine, mine.Accel, mine.TopSpeed, 1.15f, RaceLine.Side, mine.Real ? mine.Power : null) : null;
            if (m.Body != null) m.Body.gameObject.SetActive(false);
            var flag = meetFans.Find(f => f.Starter); if (flag?.Body != null) { var at = from + way * 9; at.y = Town.GroundY(at.x, at.z, from.y); flag.Body.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-Flat(way))); HandsOf(flag.Body).Set(PocketPet.Gesture.Kind.Wave); }
            Dash.Show(true); Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            BuildNightBar(m); NightWay(0);
        }
        int nightRun;

        void BuildNightBar(MeetRacer m)
        {
            nightUi = Ui.Rect("Night race", Hud.Safe); Ui.Stretch(nightUi); var top = new Vector2(0.5f, 1);
            nightMsg = Lit(nightUi, "", 34, Color.white, top, new Vector2(0, -142), new Vector2(900, 50)); nightBig = Lit(nightUi, "", 110, Color.white, top, new Vector2(0, -200), new Vector2(1200, 170)); nightBig.fontStyle = FontStyle.Italic;
            var track = Ui.Panel("Track", nightUi, new Color(0.05f, 0.06f, 0.1f, 0.6f), false, 5f); track.raycastTarget = false; Ui.Place(track.rectTransform, top, top, new Vector2(0, -92), new Vector2(560, 40));
            for (int i = 0; i < 6; i++) { var sq = Ui.Panel("Finish", track.transform, (i % 3 + i / 3) % 2 == 0 ? Color.white : Color.black); sq.sprite = null; sq.raycastTarget = false; Ui.Place(sq.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(i / 3 == 0 ? -20 : -13, i % 3 * 13.3f), new Vector2(7, 13.3f)); }
            RectTransform Dot(Color c, float y) { var h = Ui.Rect("Holder", track.transform); Ui.Place(h, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, y), Vector2.zero); var d = Ui.Panel("Car", h, c, true); d.type = Image.Type.Simple; d.raycastTarget = false; Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18)); return h; }
            nightThem = Dot(Shapes.Hex(m.R.Tint), 10); nightMe = Dot(Hud.Mint, -10);
        }

        /// The way round, drawn on the road ahead of you.
        void NightWay(float s)
        {
            if (nightWay == null)
            {
                var go = new GameObject("Race line"); go.transform.SetParent(transform, false); go.transform.rotation = Quaternion.Euler(90, 0, 0); nightWay = go.AddComponent<LineRenderer>(); nightWay.alignment = LineAlignment.TransformZ;
                nightWay.sharedMaterial = Shapes.Glow(Shapes.Hex("#FF4FA3")); nightWay.startWidth = nightWay.endWidth = 0.6f; nightWay.numCornerVertices = 2; nightWay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; nightWay.receiveShadows = false;
            }
            nightWay.enabled = true; int from = Mathf.Clamp((int)((s + 6) / RaceLine.Gap), 0, raceLine.P.Count - 2), n = Mathf.Min(70, raceLine.P.Count - from); nightWay.positionCount = n;
            for (int i = 0; i < n; i++) nightWay.SetPosition(i, raceLine.P[from + i] + Vector3.up * 0.07f);
        }

        // ---------- The race ----------

        void RaceTick()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (race == RacePhase.Pick)
            {
                if (meetScatter || !InCar) { NightEnd(); return; }
                if (Hud.Busy) return;
                NightCamera(1 - Mathf.Exp(-Time.unscaledDeltaTime * 7));
                float x = Input.touchCount > 0 ? Input.GetTouch(0).position.x : Input.mousePosition.x; bool held = Input.touchCount > 0 || Input.GetMouseButton(0);
                if (!held) raceSwipe = float.NaN; else if (float.IsNaN(raceSwipe)) raceSwipe = x; else if (!float.IsInfinity(raceSwipe) && Mathf.Abs(x - raceSwipe) / Screen.width > 0.12f) { NightFlip(x < raceSwipe ? 1 : -1); raceSwipe = float.PositiveInfinity; }
                return;
            }
            // Locked up, blown up or out of the car: that's the race.
            if (!InCar || MyCar == null || raceFoe2?.Ride == null) { if (!raceOver) RaceDone(false, InCar ? null : "You left the race."); NightEnd(); return; }
            raceT += dt;
            if (race == RacePhase.Line)
            {
                int count = 3 - Mathf.FloorToInt(Mathf.Max(0, raceT - 1.2f)); if (raceT < 1.2f) count = 4;
                if (count != raceCount && count <= 3) { raceCount = count; nightBig.text = count > 0 ? count.ToString() : "GO!"; nightBig.color = count > 0 ? Color.white : Hud.Mint; Sfx(count > 0 ? "ui_click_002" : "ui_confirmation_002", 0.9f); if (count > 0) Haptics.Hit(0.25f); }
                if (count > 0) return;
                race = RacePhase.Go; raceT = 0; var flag = meetFans.Find(f => f.Starter); if (flag?.Body != null) { var way = raceLine.Way(0); flag.Body.transform.position += RaceLine.Right(way) * 4.6f; HandsOf(flag.Body).Set(PocketPet.Gesture.Kind.Clap); }
                foreach (var f in meetFans) if (!f.Starter && f.Body != null) HandsOf(f.Body).Set(PocketPet.Gesture.Kind.Clap);
                return;
            }
            // Close races are the good ones: they lift a little when they're far ahead and dig when they're far behind.
            float gap = raceAi.S - raceMine; raceAi.Push = gap > 40 ? Mathf.Lerp(1, 0.9f, (gap - 40) / 80) : gap < -30 ? Mathf.Lerp(1, 1.07f, (-gap - 30) / 60) : 1;
            if (!raceAi.Done) raceAi.Step(dt, true);
            else if (raceOver && Flat(raceFoe2.Ride.transform.position - raceFoe2.At).magnitude > 1 && raceT > 3) Home2(raceFoe2);
            if (race == RacePhase.After) { if (raceT > 5) NightEnd(); return; }
            if (raceBot != null && !raceBot.Done) raceBot.Step(dt, false);
            raceMine = Mathf.Max(raceMine, raceLine.Find(MyCar.transform.position, raceMine, out float off));
            raceOff = off > 24 ? raceOff + dt : 0;
            if (nightMsg != null)
            {
                bool lead = raceMine >= raceAi.S; string say = raceOff > 1.5f ? "Get back to the line!  " + Mathf.CeilToInt(16 - raceOff) : raceT < 2 ? "" : lead ? "1st" : "2nd"; if (nightMsg.text != say) { nightMsg.text = say; nightMsg.color = raceOff > 1.5f ? Hud.Coral : lead ? Hud.Mint : Hud.Gold; }
                if (raceT > 1 && nightBig.text != "") nightBig.text = "";
                float w = 560 - 60; nightMe.anchoredPosition = new Vector2(18 + w * Mathf.Clamp01(raceMine / raceLine.Length), -10); nightThem.anchoredPosition = new Vector2(18 + w * Mathf.Clamp01(raceAi.S / raceLine.Length), 10);
            }
            if (Time.time > nightWayAt) { nightWayAt = Time.time + 0.15f; NightWay(raceMine); }
            if (!raceCopsCame && raceMine / raceLine.Length > raceCops)
            {
                raceCopsCame = true; Save.wanted = Mathf.Max(Save.wanted, 2); Hud.Say("Cops! Keep going!", Hud.Coral, 2.4f); Wild("police chase");
            }
            if (raceMine >= raceLine.Length - 7) RaceDone(raceAi.S < raceLine.Length - 1.5f, null);
            else if (raceAi.Done) RaceDone(false, null);
            else if (raceOff > 16) RaceDone(false, "You lost the line.");
        }

        void RaceDone(bool won, string why)
        {
            if (raceOver) return;
            raceOver = true; raceWon = won; race = RacePhase.After; raceT = 0; if (nightWay != null) nightWay.enabled = false;
            var m = raceFoe2; var r = m.R; int i = m.Who; bool first = won && !RaceBeat(i);
            if (nightBig != null) { nightBig.text = won ? "YOU WIN" : "BEATEN"; nightBig.color = won ? Hud.Mint : Hud.Coral; nightMsg.text = "\"" + (won ? r.Sulk : r.Brag) + "\"  " + r.Name; nightMsg.color = Color.white; }
            if (why != null) Toast(why, true);
            RadioHears(won ? "won a race" : "lost a race", r.Name); Sfx(won ? "jingle_skill" : "ui_error_004", 0.7f); Haptics.Hit(won ? 0.6f : 0.3f);
            GainXp(Skill.Driving, won ? 30 + i * 8 : 12); Save[Need.Fun] += won ? 22 : 8;
            if (won)
            {
                Save.nightBeat |= 1 << i; Save.nightWins++; Burst(MyCar.transform.position + Vector3.up * 1.6f, Hud.Gold);
                if (racePot > 0) Earn(racePot * 2, "Street race");
                if (raceStakes == 2) WinKeys(m);
                bool king = i == NightRacer.West - 1 || i == NightRacer.All.Length - 1; if (first && !king) Toast(NightRacer.All[i + 1].Name + " wants to race you now.");
                else if (first) { int prize = i < NightRacer.West ? 50000 : 250000; Earn(prize, "King of the streets"); Toast("Nobody left to beat. " + (i < NightRacer.West ? "The streets are" : "Los Angeles is") + " yours. $" + prize.ToString("N0") + " from the whole lot of them."); }
            }
            else if (raceStakes == 2) LoseKeys(m);
            racePot = 0; if (!Shooting) Save.Write();
        }

        void WinKeys(MeetRacer m)
        {
            RadioHears("pink slip", "around"); if (m.Yours != null)
            {
                Save.nightLost.RemoveAll(l => l.who == m.Who); m.Yours.garage = 0; m.Yours.slot = 0; Save.fleet.Add(m.Yours); Toast("Your " + CarName(m.Yours.model) + " is coming home."); m.Yours = null;
            }
            else
            {
                Save.fleet.Add(new OwnedCar { model = m.Model, paint = m.R.Paint, glow = m.R.Glow }); Toast(m.R.Name + "'s " + CarName(m.Model) + " is yours. It'll be with your other cars.");
                Save.nightRide[m.Who] = 1 - Save.nightRide[m.Who]; Save.nightGone[m.Who] = 0;      // they turn up in something else from now on
            }
            keysWon = m; RefreshFleet();
        }
        MeetRacer keysWon; bool keysLost;

        /// They take yours. It waits for you at the next meet, with them at the wheel.
        void LoseKeys(MeetRacer m)
        {
            if (Save.fleet.Count == 0) return;
            Save.nightLost.Add(new LostCar { who = m.Who, car = PackCurrent() }); Toast(m.R.Name + " has your " + CarName(Save.car) + " now. Win it back at a meet.", true); keysLost = true;
        }

        void NightEnd()
        {
            if (race == RacePhase.Off) return;
            bool line = race == RacePhase.Line && !raceOver; if (line && racePot > 0) { Earn(racePot, "Race called off"); racePot = 0; }
            race = RacePhase.Off; raceBot = null; if (nightUi != null) Destroy(nightUi.gameObject); if (nightWay != null) nightWay.enabled = false;
            if (raceFoe2 != null)
            {
                Home2(raceFoe2); var flag = meetFans.Find(f => f.Starter); if (flag?.Body != null) { var at = raceMeetAt + new Vector3(12.6f, 0, 1.4f); at.y = Town.GroundY(at.x, at.z, 0); flag.Body.transform.position = at; HandsOf(flag.Body).Set(PocketPet.Gesture.Kind.None); }
                if (keysWon != null && keysWon == raceFoe2) { if (raceFoe2.Ride != null) { Car.All.Remove(raceFoe2.Ride); Destroy(raceFoe2.Ride.gameObject); } if (raceFoe2.Body != null) Destroy(raceFoe2.Body.gameObject); meetCars.Remove(raceFoe2); }
            }
            keysWon = null; raceFoe2 = null;
            if (InCar)
            {
                Dash.Show(true); Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.Snap();
                if (keysLost)
                {
                    // Out on a bridge there's nowhere to stand: you both roll back to the lot, and the keys change hands there.
                    MyCar.Stop(); ExitCar(); if (InCar) { SnapToRoad(raceMeetAt, true, out var back); back.y = Town.GroundY(back.x, back.z, 0); MyCar.transform.position = back; MyCar.Stop(); ExitCar(); }
                }
            }
            if (keysLost && !InCar)
            {
                keysLost = false; var next = Save.fleet[0]; Save.fleet.RemoveAt(0); Unpack(next); UnblockCar(); Car.All.Remove(MyCar); Destroy(MyCar.gameObject); Save.carBelow = Save.garage >= 2 && Save.carGarage == 0; SpawnMyCar(); RefreshFleet(); if (!Shooting) Save.Write();
                Toast("You're on foot. Call a car on your phone, or walk it off.");
            }
            if (Save.wanted > 0 && meetRoot != null && !meetScatter && Flat(MePos - raceMeetAt).magnitude < 60) Scatter("You brought cops! Everybody out!");
        }
    }
}
