using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The evening at the Vienna opera. Every night but Saturday the house fills at seven: overture, curtain, a party in Paris,
    /// bows, and again until eleven. Stand at the back for the price of a sausage, sit in the stalls, or take a chair in the
    /// emperor's box next to a baroness who knows everybody. Saturdays the seats go out and they dance until four. The house
    /// itself is in CityViennaOpera.cs.
    public partial class Life
    {
        enum OperaPart { Overture, Up, Act, Bows, Down, Break }
        const int BoxNights = 3, StandPrice = 15, StallPrice = 180, BoxPrice = 600, BallPrice = 400;
        int operaMode = -1, operaSeat = -1, operaPaid = -1, operaPaidDay = -1, operaSaid; OperaPart operaPart; float operaT, operaOpen = -1, operaDim = 1, operaPush, operaDance, operaSpin; bool operaHere;
        AudioSource operaMusic, operaClap; Rooftops.Deck operaDeck; readonly List<Avatar> operaFolk = new List<Avatar>(), operaPairs = new List<Avatar>(); readonly List<Light> operaLights = new List<Light>(); Avatar operaLady, operaPartner;

        void ViennaTick() { OperaTick(); if (Abroad.Here != null && Abroad.Here.Id == "vienna" && Abroad.Here.Built && Abroad.Here.Root != null) EyeTick(Abroad.Here, Time.deltaTime); }

        /// The ball is Saturday from eight until four on Sunday; every other night they play.
        bool OperaBall => Save.day % 7 == 6 && Save.minute >= 20 * 60 || Save.day % 7 == 0 && Save.minute < 4 * 60;
        bool OperaNight => Save.day % 7 != 6 && Save.minute >= 19 * 60 && Save.minute < 23 * 60;
        /// What a stolen thing brings: half as much again once Valerie has introduced you.
        int Fence(int pay) => Save.valerie >= BoxNights ? pay + pay / 2 : pay;

        static readonly (Vector3 at, Vector3 off, float seat, int price, string name)[] OperaSeats =
        {
            (Vienna.O(2, 0.05f, 29.25f), Vienna.O(0.6f, 0.05f, 28.6f), 0, StandPrice, "Standing room"),
            (Vienna.O(1.35f, 0.05f, 41.84f), Vienna.O(0.2f, 0.05f, 41.7f), 0.48f, StallPrice, "Stalls, row nine"),
            (Vienna.O(-1.2f, Vienna.BoxY, 26.1f), Vienna.O(-0.6f, Vienna.BoxY, 24.9f), 0.49f, BoxPrice, "The emperor's box"),
        };

        void WireOpera(Abroad.Land land)
        {
            operaMode = -1; operaOpen = -1; var desk = SpotThing(land.Root, "operadesk", "Box office", new Aurelia.DoorSpot { Door = Vienna.O(-24, 0, 17.8f), Stand = Vienna.O(-24, 0, 16.5f), Face = 0, Ok = true }, new Vector3(7, 3.4f, 1.2f));
            desk.Add(new Act { Name = "What's on tonight?", Minutes = 0, OnDone = l => l.Toast(l.Save.day % 7 == 6 ? "Tonight is the ball! Eight until four in the morning. The seats are already out." : "Tonight at seven: a party in Paris, with champagne. Standing at the back $" + StandPrice + ", stalls $" + StallPrice + ", a chair in the emperor's box $" + BoxPrice + ". Just go to your place. Saturday is the ball.") });
        }

        /// How far you are into the building: below nothing outside, the hall up to 20, then the house.
        static Vector2 OperaIn(Vector3 p) { var o = Vienna.O(0, 0, 0); return new Vector2(p.x - o.x, p.z - o.z); }

        void OperaLeave()
        {
            if (operaSeat >= 0) { operaSeat = -1; You.Mover = null; } operaDance = 0; if (!operaHere) return; operaHere = false; foreach (var a in operaFolk) if (a != null) Destroy(a.gameObject); foreach (var a in operaPairs) if (a != null) Destroy(a.gameObject); foreach (var l in operaLights) if (l != null) Destroy(l.gameObject); if (operaLady != null) Destroy(operaLady.gameObject); if (operaPartner != null) Destroy(operaPartner.gameObject); operaFolk.Clear(); operaPairs.Clear(); operaLights.Clear(); if (operaMusic != null) operaMusic.Stop(); operaDim = 1;
        }

        void OperaTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "vienna" || !land.Built || land.Root == null || Vienna.Stalls == null) { OperaLeave(); operaMode = -1; return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; var at = OperaIn(me); bool inside = !InCar && Mathf.Abs(at.x) < 31 && at.y > 0 && at.y < 84, house = inside && at.y > 20.4f; float far = Mathf.Max(Mathf.Abs(at.x) - 31, Mathf.Max(-at.y, at.y - 84));
            // Someone picked you up out of your chair: a flight home, the hospital.
            if (operaSeat >= 0 && (InCar || !house && operaDance <= 0)) { operaSeat = -1; You.Mover = null; }
            int mode = OperaBall ? 2 : OperaNight || operaMode == 1 && operaHere && operaPart != OperaPart.Break ? 1 : 0;
            if (mode != operaMode) { OperaLeave(); operaMode = mode; Vienna.Stalls.SetActive(mode != 2); Vienna.Crowd.SetActive(mode == 1); OperaWalls(land, mode != 2); operaPart = OperaPart.Break; operaT = 0; }
            if (far > 25 || mode == 0) { if (operaHere) OperaLeave(); OperaCurtain(mode == 2 ? 1 : 0, 99); return; }
            if (!operaHere) { if (!inside) { OperaCurtain(mode == 2 ? 1 : 0, 99); return; } OperaOpen(land); }
            OperaSound(house ? 1 : inside ? 0.25f : 0, dt); if (mode == 1) OperaPlay(me, house, dt); else OperaBallTick(me, house, dt);
            if (operaDim < 1 && house) { float a = operaDim; RenderSettings.ambientSkyColor *= a; RenderSettings.ambientEquatorColor *= a; RenderSettings.ambientGroundColor *= a; }
        }

        /// The rows of seats stop you, except on the night they aren't there.
        static void OperaWalls(Abroad.Land land, bool on) { for (int i = 0; i < land.Solids.Count && i < land.Tall.Count; i++) if (Vienna.StallWalls.Contains(land.Solids[i])) land.Tall[i] = on ? new Vector2(-5, 8) : new Vector2(1e6f, 1e6f + 1); }

        void OperaCurtain(float to, float pace) { if (operaOpen == to || Vienna.Drapes[0] == null) return; operaOpen = Mathf.MoveTowards(operaOpen < 0 ? 0 : operaOpen, to, pace); float w = Mathf.Lerp(1, 0.13f, Mathf.SmoothStep(0, 1, operaOpen)); foreach (var d in Vienna.Drapes) d.localScale = new Vector3(w, 1, 1); }

        static AudioClip OperaClip(string name) => Resources.Load<AudioClip>("PocketPet/Opera/" + name);
        AudioClip operaFirst, operaSong;

        void OperaOpen(Abroad.Land land)
        {
            operaHere = true; operaSaid = 0; operaT = operaPart == OperaPart.Break ? 12 : 0; var waltz = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); operaFirst = OperaClip("figaro"); operaSong = OperaClip("libiamo") ?? waltz;
            if (operaMusic == null) { operaMusic = new GameObject("Opera").AddComponent<AudioSource>(); operaMusic.transform.SetParent(transform, false); operaMusic.spatialBlend = 0; operaMusic.volume = 0; operaClap = new GameObject("Applause").AddComponent<AudioSource>(); operaClap.transform.SetParent(transform, false); operaClap.spatialBlend = 0; operaClap.clip = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); }
            operaDeck = Rooftops.Decks.Find(d => Mathf.Abs(d.Y - Vienna.BoxY) < 0.05f && d.Area.Contains(new Vector2(OperaSeats[2].at.x, OperaSeats[2].at.z)));
            Avatar Dress(string model, int look, int coat, string name, Vector3 p, float yaw) { var a = Avatar.Spawn(land.Root, model, 1 + look % 5, look * 3 % 8, coat, coat, name); a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); return a; }
            Avatar[] Two(int i, Vector3 p) => new[] { Dress("Suit_Male", i + 2, 1, "Dancer", p, 0), Dress("Suit_Female", i, new[] { 9, 2, 5, 7, 3, 6, 4 }[i % 7], "Dancer", p, 180) };
            void Lamp(Vector3 p, Vector3 to, float angle, float bright, string hex) { var l = new GameObject("Stage light").AddComponent<Light>(); l.transform.SetParent(land.Root, false); l.transform.position = p; l.transform.rotation = Quaternion.LookRotation(to - p); l.type = LightType.Spot; l.spotAngle = angle; l.range = 46; l.intensity = bright; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; operaLights.Add(l); }
            if (operaMode == 2) { for (int i = 0; i < 7; i++) operaPairs.AddRange(Two(i, Vienna.O(-6 + i * 2, 0.05f, 40))); operaMusic.clip = waltz; operaMusic.loop = true; if (waltz != null) operaMusic.Play(); OperaCurtain(1, 99); return; }
            float y = Vienna.StageY; operaFolk.Add(Dress("OldClassy_Female", 1, 9, "Violetta", Vienna.O(-1.3f, y, 62.6f), 172)); operaFolk.Add(Dress("Suit_Male", 3, 1, "Alfredo", Vienna.O(1.3f, y, 62.6f), 188)); operaFolk.Add(Dress("OldClassy_Male", 4, 1, "Conductor", Vienna.O(0, 0.5f, 51.6f), 0));
            string[] who = { "Suit_Female", "OldClassy_Male", "OldClassy_Female", "Suit_Male", "Suit_Female", "OldClassy_Male", "OldClassy_Female", "Suit_Male" }; for (int i = 0; i < 8; i++) { float u = (i < 4 ? -1 : 1) * (3.6f + i % 4 * 1.25f), v = 67.4f - i % 4 * 0.9f + i % 2 * 1.3f; operaFolk.Add(Dress(who[i], i * 2 + 1, i % 2 == 0 ? 3 + i : 1, "Guest", Vienna.O(u, y, v), 180 - u * 5)); }
            for (int i = 0; i < operaFolk.Count; i++) { var g = operaFolk[i].gameObject.AddComponent<Groove>(); g.Now = Groove.Mode.Off; g.Style = 2; g.TurnBody = false; } for (int i = 0; i < 2; i++) operaPairs.AddRange(Two(i + 1, Vienna.O(i * 4 - 2, y, 70)));
            operaLady = Dress("OldClassy_Female", 2, 9, "Baroness Valerie", Vienna.O(1.2f, Vienna.BoxY + 0.49f + Sim.SitLift, 26.1f), 0); operaLady.Freeze("sitdown"); Lamp(Vienna.O(-7, 14, 47), Vienna.O(-1, 1, 64), 46, 0, "#FFE2B0"); Lamp(Vienna.O(7, 14, 47), Vienna.O(1, 1, 64), 46, 0, "#FFD0C0");
        }

        void OperaSound(float near, float dt)
        {
            if (operaMusic == null) return; bool plays = operaMode == 2 || operaPart == OperaPart.Overture || operaPart == OperaPart.Act; operaMusic.volume = Mathf.MoveTowards(operaMusic.volume, plays && Speed > 0 ? near * 0.62f : 0, dt * 0.5f); if (operaClap != null) operaClap.volume = near * 0.6f;
            if (clubBeat != null && near > 0 && !clubOpenNear) clubBeat.Set(0, 0.9f);
        }
        bool clubOpenNear => InClub || InLounge;

        float OperaLong(OperaPart p) => p switch { OperaPart.Overture => operaFirst != null ? operaFirst.length : 9, OperaPart.Up => 4, OperaPart.Act => operaSong != null ? Mathf.Min(operaSong.length, 95) : 60, OperaPart.Bows => 11, OperaPart.Down => 4, _ => 20 };

        void OperaNext(OperaPart p)
        {
            operaPart = p; operaT = 0; if (p == OperaPart.Overture || p == OperaPart.Act) { operaMusic.clip = p == OperaPart.Act ? operaSong : operaFirst; operaMusic.loop = false; if (operaMusic.clip != null) operaMusic.Play(); } if (p == OperaPart.Bows) { operaClap.Play(); OperaBows(); } if (p == OperaPart.Break) operaSaid = 0;
            for (int i = 0; i < operaFolk.Count; i++) { if (operaFolk[i] == null) continue; var g = operaFolk[i].GetComponent<Groove>(); bool on = p == OperaPart.Act || p == OperaPart.Up || i == 2 && p == OperaPart.Overture; g.Restart(); g.Now = !on ? Groove.Mode.Off : i < 3 ? Groove.Mode.Chat : i % 3 == 0 ? Groove.Mode.Chat : Groove.Mode.Sip; if (p == OperaPart.Bows) operaFolk[i].Play("pickup", true, false); else operaFolk[i].Play("idle", false, true); }
        }

        void OperaPlay(Vector3 me, bool house, float dt)
        {
            if (Speed == 0) return; operaT += dt; if (operaT >= OperaLong(operaPart)) { if (operaPart == OperaPart.Break && !OperaNight) { return; } OperaNext((OperaPart)(((int)operaPart + 1) % 6)); }
            bool dark = operaPart != OperaPart.Break, open = operaPart is OperaPart.Up or OperaPart.Act or OperaPart.Bows; OperaCurtain(open ? 1 : 0, dt / 3.6f); operaDim = Mathf.MoveTowards(operaDim, dark ? 0.34f : 1, dt * 0.3f); foreach (var l in operaLights) l.intensity = Mathf.MoveTowards(l.intensity, open ? 26 : 0, dt * 12);
            // Two couples turn under the chandeliers while the others sing and drink.
            if (operaPart == OperaPart.Act) operaSpin += dt; for (int i = 0; i * 2 + 1 < operaPairs.Count; i++) { float o = operaSpin * 0.35f + i * Mathf.PI; Pair(operaPairs[i * 2], operaPairs[i * 2 + 1], Vienna.O(Mathf.Cos(o) * 3, Vienna.StageY, 71 + Mathf.Sin(o) * 1.6f), operaSpin * 1.5f + i, operaPart == OperaPart.Act, operaSpin * 3 + i); }
            if (operaSeat == 2 && operaLady != null)
            {
                string[] early = { "Sit, sit. The last man who had that chair was an archduke. He snored.", "You again. Good. The tenor's in voice tonight, for once.", "There you are. I kept your chair warm. Not personally.", "My dear friend! You're late. I told them to hold the overture." };
                if (operaSaid == 0 && operaPart is OperaPart.Overture or OperaPart.Break) { operaSaid = 1; NpcLine(operaLady, early[Mathf.Min(Save.valerie, 3)], 5); } if (operaSaid == 1 && operaPart == OperaPart.Act && operaT > 24) { operaSaid = 2; NpcLine(operaLady, "Third row, left. The minister. That isn't his wife.", 4.5f); }
            }
            OperaButtons(me, house); OperaSitTick(dt);
        }

        void OperaBows()
        {
            if (operaSeat < 0) return; float fun = operaSeat == 2 ? 45 : operaSeat == 1 ? 34 : 24; Save[Need.Fun] += fun; if (Save.First("viennaopera")) Toast("Your first night at the opera. You clapped until your hands hurt."); if (operaSeat != 2 || Save.operaDay == Save.day) return; Save.operaDay = Save.day; Save.valerie++; Save[Need.Social] += 25;
            string line = Save.valerie == 1 ? "You clap at the end, not in the middle. That's rare. Come again, I hate an empty chair." : Save.valerie == 2 ? "I know everyone in this house, you see. Who bought, who sold, who shouldn't have. One more evening and I'll tell you something useful." : Save.valerie == BoxNights ? "Doctor Falk, box eleven. He collects, and he never asks where a thing has been. I've told him you're a friend." : "Bravo! Bravo. She was flat, but bravo."; if (operaLady != null) NpcLine(operaLady, line, 7);
            if (Save.valerie == BoxNights) { Sfx("jingle_skill", 0.6f); Toast("Baroness Valerie introduced you to Doctor Falk. Stolen art and gold now bring you half as much again."); } if (!Shooting) Save.Write();
        }

        // ---------- Your place ----------

        void OperaButtons(Vector3 me, bool house)
        {
            if (!house || ScoreOn || InCar || Hud.Busy || operaDance > 0) return; if (operaSeat >= 0) { JobButton("man-standing", OperaRise); return; } if (OnLadder || You.OnPath && You.Current != null) return;
            for (int i = 0; i < OperaSeats.Length; i++)
            {
                var s = OperaSeats[i]; if (Flat(s.off - me).magnitude > 1.5f || Mathf.Abs(me.y - s.off.y) > 1) continue; int n = i; bool paid = operaPaidDay == Save.day && operaPaid >= i; if (!paid && operaSaidPrice != i) { operaSaidPrice = i; Hud.Say(s.name + " · $" + s.price, Hud.Gold, 3); }
                JobButton(i == 0 ? "man-standing" : "chair", () => OperaSit(n), 0, Hud.Gold); return;
            }
            operaSaidPrice = -1;
        }
        int operaSaidPrice = -1;

        void OperaSit(int n)
        {
            var s = OperaSeats[n]; if (!(operaPaidDay == Save.day && operaPaid >= n)) { if (!CanBuy(Save, s.price)) { Hud.Say("You need $" + s.price, Hud.Coral, 2); return; } Spend(s.price, "Vienna Opera"); operaPaid = n; operaPaidDay = Save.day; Sfx("cash_rustle", 0.4f); }
            if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; operaSeat = n; operaPush = 0; You.Mover = OperaHold; Rooftops.On = null; if (n > 0) { You.Sitting = true; You.Look.Freeze("sitdown"); } Sfx("cloth1", 0.4f); OperaSitTick(0); Rig.Yaw = 0;
        }

        /// A push of the stick that lasts gets you up again.
        bool OperaHold(Vector3 push, bool run, float dt) { operaPush = push.magnitude > 0.4f ? operaPush + dt : 0; if (operaPush > 0.35f) OperaRise(); return operaSeat >= 0; }

        void OperaSitTick(float dt) { if (operaSeat < 0) return; var s = OperaSeats[operaSeat]; var p = s.at + (s.seat > 0 ? Vector3.up * (s.seat + Sim.SitLift) : Vector3.zero); You.transform.SetPositionAndRotation(p, Quaternion.identity); upLast = p; }

        void OperaRise() { if (operaSeat < 0) return; int n = operaSeat; operaSeat = -1; You.Mover = null; You.ResetAll(); You.Look.Play("idle"); You.transform.position = upLast = OperaSeats[n].off; Rooftops.On = n == 2 ? operaDeck : null; }

        // ---------- The ball ----------

        const float BallLong = 34;

        void OperaBallTick(Vector3 me, bool house, float dt)
        {
            if (Speed == 0) return; operaSpin += dt; operaDim = 1; Vector3 Place(float o, float r) => Vienna.O(Mathf.Cos(o) * (6.6f * r), 0.05f, 41 + Mathf.Sin(o) * (6.4f * r)); int n = operaPairs.Count / 2; for (int i = 0; i < n; i++) if (operaPairs[i * 2] != null && operaPairs[i * 2 + 1] != null) Pair(operaPairs[i * 2], operaPairs[i * 2 + 1], Place(operaSpin * 0.24f + i * Mathf.PI * 2 / n, i % 2 == 0 ? 1.22f : 0.9f), operaSpin * 1.5f + i, true, operaSpin * 3 + i);
            if (operaDance > 0)
            {
                operaDance += dt; if (operaDance < BallLong && operaPartner != null) { var mid = Place(-operaDance * 0.05f - Mathf.PI / 2, 0.42f); Pair(You.Look, operaPartner, mid, operaDance * 1.45f, true, operaDance * 3); upLast = You.transform.position; if (Rig.Eyes) { Rig.Yaw = You.transform.eulerAngles.y; Rig.Focus = You.transform.position; } return; }
                operaDance = 0; You.Mover = null; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); You.Look.LookAt = null; if (operaPartner != null) { HandsOf(operaPartner).Set(PocketPet.Gesture.Kind.None); operaPartner.LookAt = null; operaPartner.Play("idle", false, true); operaPartner.transform.SetPositionAndRotation(Vienna.O(1.2f, 0.05f, 32), Quaternion.Euler(0, 200, 0)); NpcLine(operaPartner, new[] { "You only stepped on me twice. That's a compliment.", "Left turn! Most people can't do the left turn.", "Again? The night's young. It's always young here." }[UnityEngine.Random.Range(0, 3)], 4); }
                You.ResetAll(); You.Place(Vienna.O(0, 0.05f, 31), 0); upLast = You.transform.position; Save[Need.Fun] += 40; Save[Need.Social] += 30; if (Save.First("operaball")) Toast("You waltzed at the opera ball. Everybody saw it."); return;
            }
            if (operaPartner == null) { operaPartner = Avatar.Spawn(Abroad.Here.Root, "Suit_Female", 2, 3, 9, 9, "Antonia"); operaPartner.transform.SetPositionAndRotation(Vienna.O(1.2f, 0.05f, 32), Quaternion.Euler(0, 200, 0)); operaPartner.Play("idle", false, true); }
            if (!house || ScoreOn || InCar || Hud.Busy || me.y > 1 || Flat(me - Vienna.O(0, 0, 33)).magnitude > 6) return; bool paid = operaPaidDay == Save.day; if (operaSaidPrice != 9) { operaSaidPrice = 9; Hud.Say(paid ? "May I have this waltz?" : "The ball · $" + BallPrice, Hud.Gold, 3); }
            JobButton("mirror-ball", OperaWaltz, 0, Hud.Gold);
        }

        void OperaWaltz()
        {
            if (operaMode != 2 || operaDance > 0 || operaPartner == null) return; if (operaPaidDay != Save.day) { if (!CanBuy(Save, BallPrice)) { Hud.Say("You need $" + BallPrice, Hud.Coral, 2); return; } Spend(BallPrice, "The opera ball"); operaPaidDay = Save.day; operaPaid = 0; } You.ResetAll(); gunOut = false; You.Mover = RailHold; operaDance = 0.01f; NpcLine(operaPartner, "Alles Walzer!", 2.5f);
        }

        // ---------- For the tour ----------

        IEnumerator OperaShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 O(float u, float y, float v) => Vienna.O(u, y, v); yield return look("opera-front", O(26, 1.7f, -26), O(0, 12, 0), 78, 13); yield return look("opera-hall", O(-14, 1.7f, 2.4f), O(6, 5, 17), 84, 13); yield return look("opera-stairs", O(0, 1.7f, 2), O(0, 4.6f, 16), 80, 13); yield return look("opera-stalls", O(0, 1.7f, 31), O(0, 8, 56), 84, 13); yield return look("opera-boxes", O(0, 1.9f, 49), O(0, 8, 28), 88, 13); yield return look("opera-ceiling", O(-5, 1.7f, 44), O(2, 18, 38), 88, 13); yield return look("cafe-central", Vienna.W3(102, 1.7f, -112), Vienna.W3(102, 4, -90), 84, 13);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            float step = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 15f; Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            int day = Save.day; Save.valerie = 0; Save.operaDay = -1; Save.money = Mathf.Max(Save.money, 50000); SetSpeed(1); Save.day = 9; Save.minute = 19 * 60 + 5; yield return Stand(O(0, 0, -12), 0); yield return Stand(O(0.2f, 0, 41.6f), 0); yield return Until(() => operaHere, 5); test($"the house is full, {operaFolk.Count + operaPairs.Count} on stage", operaHere && Vienna.Crowd.activeSelf && operaFolk.Count == 11);
            int cash = Save.money; OperaSit(1); yield return Play(1); test("sitting in the stalls for $" + (cash - Save.money), operaSeat == 1 && cash - Save.money == StallPrice); yield return Until(() => { Save.minute = 19 * 60 + 30; return operaPart == OperaPart.Act && operaT > 6; }, 150); test("the curtain's up", operaPart == OperaPart.Act && operaOpen > 0.99f); test("music", operaMusic.isPlaying); yield return snap("2160-opera-act", 0.2f); OperaRise(); yield return Play(0.5f); test("up again, in the aisle", operaSeat < 0 && Town.Walkable(You.transform.position));
            yield return look("opera-from-box", O(-1.2f, Vienna.BoxY + 1.2f, 26.2f), O(0, 3, 62), 66, 20); yield return Stand(O(0, 0, 14), 0); You.transform.position = upLast = OperaSeats[2].off; Rooftops.On = operaDeck; yield return Play(0.5f); test("the box has a floor", operaDeck != null && Rooftops.On == operaDeck);
            for (int i = 0; i < BoxNights; i++) { Save.operaDay = -1; OperaSit(2); if (i == 0) { yield return Play(1); yield return snap("2161-the-box", 0.2f); } OperaBows(); OperaRise(); yield return Play(0.3f); } test("Valerie introduces you", Save.valerie == BoxNights && Fence(100) == 150 && Rooftops.On == operaDeck);
            Save.day = 13; Save.minute = 21 * 60; yield return Stand(O(0, 0, 31), 0); yield return Until(() => operaHere && operaMode == 2 && operaPairs.Count == 14, 6); test($"the ball: seats gone, seven couples (here {operaHere}, mode {operaMode}, stalls {Vienna.Stalls.activeSelf}, {operaPairs.Count} dancers, floor open {Town.Walkable(O(5, 0, 41.84f))})", !Vienna.Stalls.activeSelf && operaPairs.Count == 14 && Town.Walkable(O(5, 0, 41.84f))); yield return snap("2162-the-ball", 0.3f); OperaWaltz(); yield return Play(8); test("you're waltzing", operaDance > 4); yield return snap("2163-your-waltz", 0.2f); yield return Until(() => operaDance <= 0, 60); test("and back on your feet", You.Mover == null && Town.Walkable(You.transform.position));
            Save.day = day; Save.minute = 13 * 60; Save.valerie = 0; Save.operaDay = -1; yield return Play(1); test("the seats are back", Vienna.Stalls.activeSelf && !Town.Walkable(O(5, 0, 41.84f))); Time.captureDeltaTime = step; yield return Stand(O(0, 0, -20), 180);
        }
    }
}
