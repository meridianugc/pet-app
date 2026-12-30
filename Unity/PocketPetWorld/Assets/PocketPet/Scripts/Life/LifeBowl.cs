using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Pinline Lanes: bowl a five-frame game. Aim with a sweeping arrow, then stop the
    /// power bar; the ball rolls down the lane and knocks the pins it really reaches.
    /// Strikes and spares score like real bowling. With your partner it's turn by turn on
    /// one lane, and each of you sees the other's rolls.
    public partial class Life
    {
        public const int BowlFrames = 5, BowlPrice = 8;
        Workplace bowlRoom;
        Workplace Bowl => bowlRoom != null ? bowlRoom : BuildBowl();
        bool InBowl => bowlRoom != null && ShopIn == bowlRoom;
        bool bowling, bowlCoop, bowlMyTurn, bowlRolling;
        int bowlLane;
        readonly List<int> bowlMine = new List<int>(), bowlTheirs = new List<int>();
        RectTransform bowlBoard;
        Text bowlBoardText;
        readonly Queue<(float aim, float power, int down)> mateRolls = new Queue<(float, float, int)>();

        Workplace BuildBowl()
        {
            bowlRoom = Ready("bowl");
            Bowl.Exit.Add(new Act { Name = "Go outside", Minutes = 0, OnDone = l => l.LeaveBowl() });
            for (int i = 0; i < Bowl.Lanes.Count; i++)
            {
                int lane = i;
                Bowl.Lanes[i].Spot.Add(new Act { Name = "Bowl a game · $" + BowlPrice, Minutes = 1, Cost = BowlPrice, Line = "Let's roll.", Blocked = s => bowling ? "You're already bowling" : null, OnDone = l => l.StartBowling(lane, false, true) });
            }
            Bowl.ShoeDesk.Add(new Act { Name = "Rent shoes and a lane", Minutes = 2, Cost = 4, Line = "Size nine, please.", Done = "Stylish. Pick a lane." });
            Bowl.SnackBar.Add(new Act { Name = "Slice of pizza · $6", Minutes = 15, Cost = 6, Main = Need.Hunger, Gain = 160, Prop = "plate", Line = "Pepperoni!" });
            Bowl.SnackBar.Add(new Act { Name = "Nachos to share · $9", Minutes = 20, Cost = 9, Main = Need.Hunger, Gain = 120, Also = new[] { (Need.Social, 20f) }, Prop = "plate", Line = "Extra cheese." });
            Bowl.SnackBar.Add(new Act { Name = "Milkshake · $5", Minutes = 10, Cost = 5, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Hunger, 30f) }, Prop = "mug", Line = "Strawberry." });
            Bowl.Arcade.Add(new Act { Name = "Play arcade games · $5", Minutes = 30, Cost = 5, Main = Need.Fun, Gain = 50, Trains = Skill.Driving, Xp = 10, Anim = "punch", Line = "High score time.", Done = "Your initials are on the board." });
            Bowl.Claw.Add(new Act { Name = "Try the claw · $2", Minutes = 5, Cost = 2, Main = Need.Fun, Gain = 60, Anim = "pickup", Loop = false, Line = "Come on, come on...", OnDone = l => l.Toast(UnityEngine.Random.value < 0.3f ? "You won a plush capybara!" : "So close. It slipped.") });
            Bowl.ShoeDesk.Add(new Act { Name = "Add something new", Minutes = 0, Blocked = s => !OwnBowl ? "Only the owner can" : null, OnDone = l => l.BowlUpDial() });
            WireShopLift(Bowl, "biz:pinline");
            Bowl.ShoeDesk.Add(new Act { Name = "Run the business", Minutes = 0, Blocked = s => !OwnBowl ? "You don't own it yet" : null, OnDone = l => l.OpenCeo("pinline") });
            for (int k = 0; k < BowlUps.Length; k++) if ((Save.bowlUps & (1 << k)) != 0) PlaceBowlUp(k);
            return bowlRoom;
        }

        void SetUpBowl()
        {
            var door = new GameObject("Bowl door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = Town.BowlDoor;
            var t = door.AddComponent<Thing>();
            t.Id = "bowldoor"; t.Title = "Pinline Lanes";
            t.Stand = Town.BowlStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.2f); box.size = new Vector3(2.4f, 2.6f, 0.8f);
            t.Add(new Act { Name = "Go bowling", Minutes = 1, Blocked = s => s.wanted > 0 ? "Lose the police first" : s.minute < 10 * 60 ? "Opens at 10 AM" : null, OnDone = l => l.EnterBowl() });
        }

        void EnterBowl()
        {
            ShopIn = Bowl;
            You.ResetAll();
            You.Grid = Bowl.Grid;
            You.Place(Bowl.Entry, 90);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Bowl.Bounds;
            Rig.Focus = Bowl.Center; Rig.Yaw = 0; Rig.Pitch = 44; Rig.Distance = 22;
            Rig.Snap();
            Rig.EnterRoom(50);
            Sfx("ui_open_002", 0.5f);
            if (Save.First("bowl")) Toast("Pinline Lanes! Tap a lane to bowl. Pizza in the back, arcade on the right.");
        }

        void LeaveBowl()
        {
            if (bowling) StopBowling(true);
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(Town.BowlStand, 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Town.BowlStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        // ---------- Scoring ----------

        /// Where a list of rolls stands: the frame being bowled (== frames when the game is
        /// over), the ball within it, and how many pins are up for the next roll.
        static (int frame, int ball, int standing) BowlWhere(List<int> rolls)
        {
            int i = 0;
            for (int f = 0; f < BowlFrames; f++)
            {
                bool last = f == BowlFrames - 1;
                if (i >= rolls.Count) return (f, 0, 10);
                int a = rolls[i];
                if (!last)
                {
                    if (a == 10) { i++; continue; }
                    if (i + 1 >= rolls.Count) return (f, 1, 10 - a);
                    i += 2; continue;
                }
                // Last frame: a strike or spare earns a third ball.
                if (i + 1 >= rolls.Count) return (f, 1, a == 10 ? 10 : 10 - a);
                int b = rolls[i + 1];
                bool bonus = a == 10 || a + b == 10;
                if (!bonus) return (BowlFrames, 0, 0);
                if (i + 2 >= rolls.Count) return (f, 2, a == 10 && b < 10 ? 10 - b : 10);
                return (BowlFrames, 0, 0);
            }
            return (BowlFrames, 0, 0);
        }

        static int BowlScore(List<int> rolls)
        {
            int score = 0, i = 0;
            for (int f = 0; f < BowlFrames && i < rolls.Count; f++)
            {
                int R(int k) => k < rolls.Count ? rolls[k] : 0;
                if (R(i) == 10) { score += 10 + R(i + 1) + R(i + 2); i += 1; }
                else if (R(i) + R(i + 1) == 10) { score += 10 + R(i + 2); i += 2; }
                else { score += R(i) + R(i + 1); i += 2; }
            }
            return score;
        }

        static string BowlMarks(List<int> rolls)
        {
            var sb = new System.Text.StringBuilder();
            int i = 0;
            for (int f = 0; f < BowlFrames; f++)
            {
                bool last = f == BowlFrames - 1;
                string m = "";
                if (i < rolls.Count)
                {
                    int a = rolls[i];
                    if (!last && a == 10) { m = "X"; i++; }
                    else
                    {
                        m = a == 10 ? "X" : a == 0 ? "-" : a.ToString();
                        if (i + 1 < rolls.Count) { int b = rolls[i + 1]; m += " " + (a < 10 && a + b == 10 ? "/" : b == 10 ? "X" : b == 0 ? "-" : b.ToString()); }
                        if (last && i + 2 < rolls.Count) { int c = rolls[i + 2]; m += " " + (c == 10 ? "X" : c.ToString()); }
                        i += last ? 3 : 2;
                    }
                }
                sb.Append(m.PadRight(last ? 6 : 4)).Append(f < BowlFrames - 1 ? "│ " : "");
            }
            return sb.ToString();
        }

        // ---------- The game ----------

        void StartBowling(int lane, bool coop, bool myTurnFirst)
        {
            bowling = true; bowlCoop = coop; bowlMyTurn = myTurnFirst; bowlLane = lane;
            bowlMine.Clear(); bowlTheirs.Clear(); mateRolls.Clear();
            ResetPins(lane, true);
            var l = Bowl.Lanes[lane];
            You.ResetAll();
            You.Place(l.Spot.Stand + (coop && !myTurnFirst ? new Vector3(0.9f, 0, -0.6f) : Vector3.zero), 0);
            BowlCamera(false);
            ShowBowlBoard();
            Hud.SetGameUi(true);
            StartCoroutine(BowlLoop());
        }

        void StopBowling(bool tell)
        {
            if (!bowling) return;
            bowling = false;
            if (tell && bowlCoop) link?.Send("B|q", true);
            MiniClose();
            Hud.SetGameUi(false);
            if (bowlBoard != null) Destroy(bowlBoard.gameObject);
            bowlBoard = null;
            if (InBowl) { Rig.Bounds = Bowl.Bounds; Rig.Focus = Bowl.Center; Rig.Yaw = 0; Rig.Pitch = 44; Rig.Distance = 22; }
        }

        void BowlCamera(bool down)
        {
            var l = Bowl.Lanes[bowlLane];
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = new Rect(l.Foul.x - 6, l.Foul.z - 6, 12, 18);
            Rig.Focus = down ? l.Foul + new Vector3(0, 0.3f, 9.5f) : l.Foul + new Vector3(0, 0.4f, 4.5f);
            Rig.Yaw = 0; Rig.Pitch = down ? 22 : 14; Rig.Distance = down ? 6.5f : 9.5f;
        }

        IEnumerator BowlLoop()
        {
            while (bowling)
            {
                bool meDone = BowlWhere(bowlMine).frame >= BowlFrames;
                bool themDone = !bowlCoop || BowlWhere(bowlTheirs).frame >= BowlFrames;
                if (meDone && themDone) break;
                if (mateRolls.Count > 0)
                {
                    var r = mateRolls.Dequeue();
                    yield return RollBall(r.aim, r.power, r.down, false);
                    continue;
                }
                if (meDone || (bowlCoop && !bowlMyTurn)) { yield return null; continue; }
                // Your roll: aim, then power.
                var where = BowlWhere(bowlMine);
                You.Place(Bowl.Lanes[bowlLane].Spot.Stand, 0);
                BowlCamera(false);
                float aim = 0, power = 0;
                string frameName = "Frame " + (where.frame + 1) + (where.ball > 0 ? " · ball " + (where.ball + 1) : "");
                yield return MiniMeter(frameName + " · Aim", "Tap when the arrow points at the pocket", 2.6f + where.frame * 0.15f, 0.16f, p => aim = p);
                if (!bowling) yield break;
                yield return MiniPower(frameName + " · Power", "Tap near the top for a fast ball", 1.5f, p => power = p);
                if (!bowling) yield break;
                int down = PinsDown(aim, power, StandingMask(bowlLane), where.ball == 0 || where.standing == 10);
                if (bowlCoop) link?.Send("B|r|" + F(aim) + "|" + F(power) + "|" + down, true);
                yield return RollBall(aim, power, down, true);
                if (bowlCoop && BowlWhere(bowlMine).frame != where.frame)
                {
                    bowlMyTurn = false;
                    link?.Send("B|t", true);
                    You.Place(Bowl.Lanes[bowlLane].Spot.Stand + new Vector3(0.9f, 0, -0.6f), 0);
                    Hud.Say(MateName + "'s turn.", Pink, 2f);
                }
            }
            if (!bowling) yield break;
            // Game over.
            int mine = BowlScore(bowlMine), theirs = BowlScore(bowlTheirs);
            string result = !bowlCoop ? "Final score: " + mine + (mine >= 120 ? ". Bowling legend!" : mine >= 80 ? ". Nice game!" : ".")
                : mine > theirs ? "You won " + mine + " to " + theirs + "!" : mine < theirs ? MateName + " won " + theirs + " to " + mine + ". Rematch?" : "A tie at " + mine + "!";
            Hud.Say(result, Hud.Gold, 4f);
            Toast(result);
            Burst(You.Head, Hud.Gold);
            Sfx("jingle_skill", 0.6f);
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 35);
            if (bowlCoop) Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 35);
            GainXp(Skill.Fitness, 40 + mine * 0.4f);
            if (mine > Save.bowlBest) { Save.bowlBest = mine; if (mine > 0) Toast("New personal best: " + mine + "!"); }
            yield return Wait(2.5f);
            if (bowlCoop && together == "bowling") together = "";
            StopBowling(false);
        }

        int StandingMask(int lane)
        {
            int m = 0;
            var l = Bowl.Lanes[lane];
            for (int i = 0; i < 10; i++) if (l.Pins[i].gameObject.activeSelf) m |= 1 << i;
            return m;
        }

        /// Which pins fall: the ball takes out pins in its path, falling pins take out the
        /// pins behind them, and a well-placed fast ball in the pocket carries the whole rack.
        static int PinsDown(float aim, float power, int standing, bool fullRack)
        {
            float x = aim * 0.62f;
            if (Mathf.Abs(x) > 0.5f) return 0;   // gutter ball
            int down = 0;
            for (int i = 0; i < 10; i++)
                if ((standing & (1 << i)) != 0 && Mathf.Abs(Workplace.PinSpot(i).x - x) < 0.17f) down |= 1 << i;
            float pocket = Mathf.Min(Mathf.Abs(x - 0.076f), Mathf.Abs(x + 0.076f));
            if (fullRack && pocket < 0.05f && UnityEngine.Random.value < 0.35f + power * 0.55f) return standing;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < 10; i++)
                {
                    if ((down & (1 << i)) == 0) continue;
                    var a = Workplace.PinSpot(i);
                    for (int j = 0; j < 10; j++)
                    {
                        if ((standing & (1 << j)) == 0 || (down & (1 << j)) != 0) continue;
                        var b = Workplace.PinSpot(j);
                        float dx = Mathf.Abs(a.x - b.x), dz = b.y - a.y;
                        if (dz < 0.1f || dz > 0.6f || dx > 0.36f) continue;
                        if (UnityEngine.Random.value < 0.35f + 0.45f * power - dx * 0.5f) down |= 1 << j;
                    }
                }
            return down & standing;
        }

        IEnumerator RollBall(float aim, float power, int down, bool mine)
        {
            bowlRolling = true;
            var l = Bowl.Lanes[bowlLane];
            var list = mine ? bowlMine : bowlTheirs;
            var before = BowlWhere(list);
            int count = 0;
            for (int i = 0; i < 10; i++) if ((down & (1 << i)) != 0) count++;
            if (mine) You.Look.Play("pickup", true);
            yield return Wait(0.35f);
            BowlCamera(true);
            var ball = l.Ball;
            ball.gameObject.SetActive(true);
            float endX = Mathf.Clamp(aim * 0.62f, -0.62f, 0.62f);
            var start = l.Foul + new Vector3(aim * 0.12f, 0.11f, 0.1f);
            var end = l.Foul + new Vector3(endX, 0.11f, Workplace.HeadPinZ - Workplace.FoulZ + 1.4f);
            if (Mathf.Abs(endX) > 0.5f) end.x = l.Foul.x + Mathf.Sign(endX) * 0.65f;
            float dur = Mathf.Lerp(2.6f, 1.4f, power), t = 0;
            bool hit = false;
            Sfx("impactSoft_medium_000", 0.4f);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                // A little hook into the pocket near the end.
                var p = Vector3.Lerp(start, end, k);
                p.x += Mathf.Sin(k * Mathf.PI) * -aim * 0.08f;
                if (Mathf.Abs(endX) > 0.5f && k > 0.35f) p.x = end.x;
                ball.position = p;
                ball.Rotate(Vector3.right, 720 * Time.unscaledDeltaTime * (0.6f + power), Space.World);
                if (!hit && p.z >= l.Foul.z + Workplace.HeadPinZ - Workplace.FoulZ - 0.15f)
                {
                    hit = true;
                    if (count > 0) { Sfx("impactPlate_heavy_001", 0.6f); StartCoroutine(TopplePins(bowlLane, down, power)); }
                }
                yield return null;
            }
            ball.gameObject.SetActive(false);
            list.Add(count);
            var after = BowlWhere(list);
            string call = count == 10 && before.ball == 0 ? "STRIKE!" : before.ball > 0 && count == before.standing && count > 0 ? "Spare!" : count == 0 ? (Mathf.Abs(endX) > 0.5f ? "Gutter ball..." : "Missed!") : count + (count == 1 ? " pin" : " pins");
            Hud.Say((mine ? "" : MateName + ": ") + call, count == 10 || call == "Spare!" ? Hud.Gold : Color.white, 2f);
            if (call == "STRIKE!" || call == "Spare!") { Burst(l.Foul + new Vector3(0, 1, Workplace.HeadPinZ - Workplace.FoulZ), Hud.Gold); Sfx("jingle_skill", 0.5f); if (mine) You.Cheer(); }
            ShowBowlBoard();
            yield return Wait(1.4f);
            // Sweep the fallen pins; reset the rack for a new frame or a bonus ball.
            bool newRack = after.frame != before.frame || after.standing == 10;
            ResetPins(bowlLane, newRack);
            BowlCamera(false);
            bowlRolling = false;
        }

        IEnumerator TopplePins(int lane, int down, float power)
        {
            var l = Bowl.Lanes[lane];
            var falls = new List<(Transform pin, Vector3 axis, Vector3 slide, float delay)>();
            for (int i = 0; i < 10; i++)
            {
                if ((down & (1 << i)) == 0) continue;
                var s = Workplace.PinSpot(i);
                var dir = new Vector3(s.x * 2 + UnityEngine.Random.Range(-0.4f, 0.4f), 0, 1).normalized;
                falls.Add((l.Pins[i], Vector3.Cross(Vector3.up, dir), dir * UnityEngine.Random.Range(0.2f, 0.6f) * (0.5f + power), s.y * 0.35f));
            }
            float t = 0;
            while (t < 0.9f)
            {
                t += Time.unscaledDeltaTime;
                foreach (var f in falls)
                {
                    float k = Mathf.Clamp01((t - f.delay) / 0.35f);
                    f.pin.rotation = Quaternion.AngleAxis(85 * k, f.axis);
                    f.pin.position = l.PinHome[Array.IndexOf(l.Pins, f.pin)] + f.slide * k + Vector3.up * 0.04f * k;
                }
                yield return null;
            }
        }

        void ResetPins(int lane, bool full)
        {
            var l = Bowl.Lanes[lane];
            for (int i = 0; i < 10; i++)
            {
                var p = l.Pins[i];
                bool fallen = p.rotation != Quaternion.identity;
                if (full) { p.gameObject.SetActive(true); p.rotation = Quaternion.identity; p.position = l.PinHome[i]; }
                else if (fallen) p.gameObject.SetActive(false);
            }
        }

        void ShowBowlBoard()
        {
            if (bowlBoard == null)
            {
                var panel = Ui.Panel("Bowling board", Hud.Root, new Color(0.06f, 0.07f, 0.12f, 0.88f), false, 2.4f);
                bowlBoard = panel.rectTransform;
                panel.raycastTarget = false;
                Ui.Place(bowlBoard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1000, bowlCoop ? 150 : 96));
                bowlBoardText = Ui.Label("Text", bowlBoard, "", 26, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Stretch(bowlBoardText.rectTransform, 28, 28, 10, 10);
            }
            string Row(string who, List<int> rolls) => who.PadRight(8).Substring(0, 8) + "  " + BowlMarks(rolls) + "  " + BowlScore(rolls);
            bowlBoardText.text = Row("You", bowlMine) + (bowlCoop ? "\n" + Row(MateName, bowlTheirs) : "");
        }

        /// A bowling message from your partner.
        void MateBowl(string[] p)
        {
            switch (p[1])
            {
                case "r": if (p.Length >= 5 && bowling) mateRolls.Enqueue((Pf(p[2]), Pf(p[3]), Pi(p[4]))); break;
                case "t": if (bowling) { bowlMyTurn = true; Hud.Say("Your turn!", Pink, 2f); Buzz(); } break;
                case "q": if (bowling) { bowlCoop = false; bowlMyTurn = true; Toast(MateName + " stopped bowling."); if (bowlBoard != null) { Destroy(bowlBoard.gameObject); bowlBoard = null; } ShowBowlBoard(); } break;
            }
        }

        /// Plans together: both of you head to Pinline Lanes, lane 1. Whoever asked bowls first.
        void BowlTogether(int seat)
        {
            if (!InBowl)
            {
                if (ShopIn != null) { if (InCottage) LeaveCottage(); else LeaveShop(); }
                Hop(Town.BowlStand + new Vector3(seat == 0 ? -0.8f : 0.8f, 0, 0), 180);
                EnterBowl();
            }
            if (bowling) StopBowling(false);
            StartBowling(0, true, seat == 0);
            Toast(seat == 0 ? "Lane 1 is yours. You bowl first!" : MateName + " bowls first. You're up next.");
        }

        IEnumerator BowlShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.minute = 19.5f * 60;
            You.Place(Town.BowlStand + new Vector3(1.5f, 0, 2.5f), 180);
            Cam(Town.BowlDoor + new Vector3(0, 4, -4), 180, 16, 26f);
            yield return snap("247-bowling-outside", 3f);
            EnterBowl();
            Cam(Bowl.Center + new Vector3(0, 0, -1), 0, 40, 19f);
            yield return snap("248-bowling-inside", 2f);
            bowling = true; bowlCoop = false; bowlLane = 1;
            bowlMine.Clear(); bowlMine.Add(10); bowlMine.Add(7); bowlMine.Add(3);
            ResetPins(1, true);
            You.Place(Bowl.Lanes[1].Spot.Stand, 0);
            ShowBowlBoard();
            StartCoroutine(RollBall(0.12f, 0.95f, 1023, true));
            yield return snap("249-bowling-strike", 2.1f);
            yield return Wait(3f);
            StartCoroutine(MiniMeter("Frame 3 · Aim", "Tap when the arrow points at the pocket", 2.6f, 0.16f, p => { }));
            yield return snap("250-bowling-aim", 1.0f);
            miniTapped = true;
            yield return Wait(1f);
            StopBowling(false);
            LeaveBowl();
            // Cooking at home, step by step.
            var stove = HostStove();
            You.Place(DoorIn, 0);
            stove = HostStove();
            if (stove != null)
            {
                cookStove = stove;
                You.Place(stove.Stand, stove.Face);
                Cam(stove.Stand + Vector3.up * 0.8f, stove.Face, 40, 4.5f);
                StartCoroutine(MiniMash("Step 3 of 5 · Chop the garlic", "Tap fast to chop", 6f, 16, v => { }));
                yield return snap("251-cooking-steps", 1.5f);
                miniTaps = 99;
                yield return Wait(1f);
            }
        }
    }
}
