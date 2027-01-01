using UnityEngine;

namespace PocketPet
{
    /// Ladders and fire escapes (Rooftops.cs says where they are). Come up to one and the Jump button says Climb, or just
    /// keep walking into it. The stick goes up and down; let it be and you keep going the way you started. Jump lets go.
    public partial class Life
    {
        Rooftops.Climb ladder, ladderNear;
        bool ladderUp, ladderHeld;                  // held: the stick you walked up with hasn't been let go yet
        float ladderAt, ladderGo, ladderScan, ladderPush;
        float ladderStep = -1, ladderStepTime; int ladderPart;       // 0 getting on, 1 on it, 2 getting off
        Vector3 ladderFrom, ladderTo, upLast;

        public bool OnLadder => ladder != null || onWall;
        /// Off the ground on a ladder, a fire escape or a roof.
        bool Aloft => OnLadder || Rooftops.On != null;

        void LadderTick(bool free)
        {
            var me = You.transform.position; Rooftops.Aloft = Aloft;
            if (OnLadder)
            {
                ladderNear = null;
                // Something else took you somewhere (a car, a door, the hospital).
                if (InCar || dying || (Flat(me) - Flat(upLast)).sqrMagnitude > 1) DropLadder();
                return;
            }
            if (Rooftops.On != null && !Leaping)
            {
                if (InCar || (Flat(me) - Flat(upLast)).sqrMagnitude > 4) Rooftops.On = null;
                else if (Rooftops.On.Mapped) FeetOnRoof(ref me);
                if (Rooftops.On != null && Mathf.Abs(me.y - Rooftops.On.Y) > 0.02f) { me.y = Rooftops.On.Y; You.transform.position = me; }      // standing up or stopping puts you back at zero
            }
            upLast = me;
            if (!free || Leaping) { ladderNear = null; ladderPush = 0; return; }
            ladderScan -= Time.deltaTime;
            if (ladderScan <= 0) { ladderScan = You.Moving ? 0.04f : 0.1f; FindLadder(me); }
            // Walking into it for a moment gets you on too, except beside a door or where stairs and landings meet.
            bool into = ladderNear != null && ladderUp && !ladderNear.Stairs && ladderNear.Into == null && You.Moving && !You.OnPath && You.Current == null
                && Mathf.Abs(Mathf.DeltaAngle(Quaternion.LookRotation(You.Heading).eulerAngles.y, ladderNear.Yaw)) < 28
                && Flat(ladderNear.A - me).magnitude < 0.45f && !DoorBeside(me);
            // A long stair starts by itself when you walk toward it, from either end.
            if (!into && ladderNear != null && (ladderNear.Walk || ladderNear.Next != null || ladderNear.Prev != null) && You.Moving && !You.OnPath && You.Current == null) { var way = Flat(ladderUp ? ladderNear.B - ladderNear.A : ladderNear.A - ladderNear.B).normalized; into = Vector3.Dot(You.Heading.normalized, way) > 0.6f; }
            ladderPush = into ? ladderPush + Time.deltaTime : 0;
            if (ladderPush > (ladderNear == null ? 0.25f : ladderNear.Walk ? 0 : ladderNear.Stairs ? 0.1f : 0.25f))      // running, you'd be past the top step in a tenth of a second
                GetOn(ladderNear, ladderUp);
        }

        bool DoorBeside(Vector3 me)
        {
            foreach (var d in doors) if (d != null && Flat(d.Stand - me).sqrMagnitude < 2.2f * 2.2f) return true;
            return false;
        }

        void FindLadder(Vector3 me)
        {
            ladderNear = null;
            float best = 1.15f; bool lookDown = Rig.ShoulderPitch > 24; var on = Rooftops.On;
            if (on == null && (me.y > 0.05f || ParkingGarage.At(me) != null)) return;
            foreach (var c in Rooftops.Climbs)
            {
                if ((Mathf.Abs(c.A.x - me.x) > 12 || Mathf.Abs(c.A.z - me.z) > 12) && (Mathf.Abs(c.Land.x - me.x) > 3 || Mathf.Abs(c.Land.z - me.z) > 3)) continue;      // a long stair's top can be far from its foot
                if (c.Gone || c.Into != null && Pool(c.Into) == null) continue;
                for (int end = 0; end < 2; end++)
                {
                    bool up = end == 0;
                    if (up ? c.Dip : c.End || c.Into != null) continue;
                    if (!Rooftops.Reaches(c, !up, on)) continue;
                    var spot = up ? c.Low == null ? c.A : c.Foot : c.Land;
                    float d = Flat(spot - me).magnitude; if (!up && c.Finds) d = Mathf.Max(0, d - 0.6f);
                    // Where a way up and a way down start at one spot, looking down chooses the way down.
                    if (up == lookDown && !c.Dip && !c.End && c.Into == null) d += 0.5f;
                    if (d >= best) continue;
                    best = d; ladderNear = c; ladderUp = up;
                }
            }
        }

        /// The pool a pool ladder goes into, if it's here.
        Thing Pool(string id) { var t = (AtWork ? WorkThings : ShopIn != null ? ShopIn.Things : Home.Things).Find(x => x.Id == id); return t != null && t.gameObject.activeInHierarchy ? t : null; }

        void GetIn(Rooftops.Climb c)
        {
            var t = Pool(c.Into); var act = t?.Acts.Find(a => a.Name.StartsWith("Swim")); if (act == null) return;
            string why = act.Blocked?.Invoke(Save); if (why != null) { Toast(why, true); return; }
            // In from the ladder, and out by it again.
            if (FeetOk(c.Foot, c.Foot, out _)) { t.Stand = c.Foot; t.Face = c.Yaw; }
            You.ResetAll(); You.Use(t, act); if (Speed == 0) SetSpeed(1);
        }

        void GetOn(Rooftops.Climb c, bool up)
        {
            if (c.Into != null) { ladderNear = null; leapWanted = -1; GetIn(c); return; }
            if (You.Current != null) You.ResetAll();
            if (Speed == 0) SetSpeed(1);
            gunOut = false; firing = false;
            ladder = c; ladderNear = null; ladderPush = 0; leapWanted = -1;
            ladderAt = up ? 0 : c.Long; ladderGo = up ? 1 : -1; ladderHeld = true;
            var p = You.transform.position; p.y = Rooftops.On != null ? Rooftops.On.Y : SandFeet.Ground(p); Rooftops.Aloft = true;
            upLast = p; You.InAir = true;
            Move(0, p, up ? c.A : c.B, c.Stairs ? 0.15f : up ? 0.35f : 0.7f);
            You.Look.Play(c.Stairs ? "walk" : "idle", true, true);
            Sfx("impactGeneric_light_000", 0.35f);
        }

        void Move(int part, Vector3 from, Vector3 to, float seconds) { ladderPart = part; ladderStep = 0; ladderFrom = from; ladderTo = to; ladderStepTime = seconds; }

        void LadderMove(float dt)
        {
            if (onWall) { WallMove(dt); return; }
            var c = ladder; var t = You.transform; Vector3 p;
            float face = c.Stairs && ladderGo < 0 ? c.Yaw + 180 : c.Yaw;
            if (ladderPart != 1)
            {
                ladderStep = Mathf.Min(1, ladderStep + dt / ladderStepTime);
                float s = Mathf.SmoothStep(0, 1, ladderStep);
                p = Vector3.Lerp(ladderFrom, ladderTo, s);
                // Over the wall round the roof, or the rail of the landing.
                bool top = ladderPart == 2 ? ladderTo == c.Land : ladderFrom.y > ladderTo.y - 0.3f && ladderGo < 0;
                if (top && c.Finds) p.y = Mathf.Max(p.y, Mathf.Lerp(ladderFrom.y, ladderTo.y, s) + 0.9f * 4 * s * (1 - s) * (1 - 0.4f * s));
                if (top && !c.Stairs && c.High != null) p.y = Mathf.Max(p.y, Mathf.Lerp(ladderFrom.y, ladderTo.y, s) + (c.High.Wall + 0.1f - Mathf.Max(0, Mathf.Max(ladderFrom.y, ladderTo.y) - c.High.Y)) * 4 * s * (1 - s));
                if (ladderStep >= 1)
                {
                    if (ladderPart == 0) ladderPart = 1;
                    else { GotOff(ladderTo == c.Land); return; }
                }
            }
            else
            {
                var stick = Hud.Stick != null ? Hud.Stick.Value : Vector2.zero; bool pushed = stick.sqrMagnitude > 0.03f;
                if (!pushed) ladderHeld = false;
                if (pushed && !ladderHeld && Mathf.Abs(stick.y) > 0.15f) ladderGo = Mathf.Sign(stick.y);
                float push = pushed && !ladderHeld ? Mathf.Clamp01(Mathf.Abs(stick.y) * 1.3f) : 1;
                float before = ladderAt;
                ladderAt = Mathf.Clamp(ladderAt + ladderGo * push * (c.Stairs ? 1.9f : 1.75f) * (You.Run ? 1.6f : 1) * dt, 0, c.Long);
                if (Mathf.FloorToInt(before / 0.64f) != Mathf.FloorToInt(ladderAt / 0.64f)) Sfx("impactGeneric_light_00" + (Random.value < 0.5f ? 0 : 2), 0.16f);
                p = Vector3.Lerp(c.A, c.B, ladderAt / c.Long);
                if (c.Finds && ladderAt > c.Long - 4) RoofMap.Look(c.B);
                if (ladderAt >= c.Long && ladderGo > 0 && c.Next != null) { ladder = c.Next; ladderAt = 0; }
                else if (ladderAt <= 0 && ladderGo < 0 && c.Prev != null) { ladder = c.Prev; ladderAt = ladder.Long; }
                else if (c.Finds && ladderAt >= c.Long && ladderGo > 0) { if (OverTheEdge(c.B, Quaternion.Euler(0, c.Yaw, 0) * Vector3.forward, c.B.y, out var roof)) { c.Land = roof; Move(2, p, roof, 0.75f); } }
                else if (ladderAt >= c.Long && ladderGo > 0) { if (!c.End) Move(2, p, c.Land, c.Stairs ? 0.15f : 0.75f); }
                else if (ladderAt <= 0 && ladderGo < 0 && !c.Dip) Move(2, p, c.Foot, c.Stairs ? 0.15f : 0.35f);
            }
            t.position = upLast = p;
            // Up the ladder is where you look on the way up, and between your feet on the way down, unless you look about.
            bool onRungs = !c.Stairs && ladderPart != 2;
            Rig.EyesBack = onRungs ? Quaternion.Euler(0, c.Yaw, 0) * Vector3.back * 0.34f : Vector3.zero;
            if (Rig.Eyes && Rig.LookedAgo > 1) Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, !onRungs ? 2 : ladderGo > 0 ? -14 : 24, 1 - Mathf.Exp(-dt * 3));
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, face, 0), 1 - Mathf.Exp(-dt * 12));
            if (c.Stairs) { You.Look.Play("walk", false, true); You.Look.SetRate(0.9f); }
            else ClimbPose.On(You.Look).Ladder(p, Quaternion.Euler(0, c.Yaw, 0) * Vector3.forward, ladderPart == 1 || ladderPart == 0);
        }

        void GotOff(bool top)
        {
            var c = ladder; var deck = top ? c.High : c.Low; var p = top ? c.Land : c.Foot;
            DropLadder();
            if (top && c.Finds) { deck = Rooftops.Found; deck.Y = p.y; }
            Rooftops.On = deck; Rooftops.Aloft = deck != null; p.y = deck != null ? deck.Y : 0;
            You.transform.position = upLast = p;
            You.Look.Play("idle");
            Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.6f);
        }

        void DropLadder()
        {
            ladder = null; onWall = false; ladderNear = null; ladderStep = -1; You.InAir = false; Rooftops.On = null; You.Carry = Vector3.zero; Rig.EyesBack = Vector3.zero;
            ClimbPose.On(You.Look).Rest(); Rooftops.Aloft = false;
        }

        /// Jump, on a ladder: step off if you're near the bottom of it, or let go and drop.
        void LetGo()
        {
            if (onWall) { WallLetGo(); return; }
            var c = ladder;
            if (c == null || ladderPart != 1) return;
            var p = You.transform.position; float low = c.Low != null ? c.Low.Y : c.A.y;
            // Halfway up a long stair: turn round.
            if (c.Next != null || c.Prev != null) { ladderGo = -ladderGo; ladderHeld = true; return; }
            // Nothing but water under you: up again.
            if (c.Dip) { ladderGo = 1; ladderHeld = true; return; }
            if (c.Stairs || p.y - low < 1.3f) { ladderGo = -1; ladderAt = 0; Move(2, p, c.Foot, 0.35f); return; }
            var back = Quaternion.Euler(0, c.Yaw, 0) * Vector3.back; Rooftops.Deck deck = null; var land = Flat(p); bool ok = false;
            foreach (float d in new[] { 0.7f, 1.0f, 0.4f, 1.4f }) { land = Flat(p) + back * d; deck = Rooftops.Under(land, p.y); if (deck != null || FeetOk(land, land, out _)) { ok = true; break; } }
            if (!ok) return;
            DropLadder();
            hurdle = new Hurdle { From = Flat(p), Dir = back, Near = 0.05f, Far = 0.2f, Top = 0, Land = land, LandY = deck != null ? deck.Y : 0, Deck = deck, FromUp = true, Drop = p.y - (deck != null ? deck.Y : 0) };
            hurdleOn = true; StartLeap();
        }
    }

    /// Hands and feet on the rungs of a ladder, or both hands on top of a wall, on top of whatever clip is playing.
    [DefaultExecutionOrder(51)]
    public class ClimbPose : MonoBehaviour
    {
        const float Rung = 0.32f;
        Avatar body; Transform bound;
        readonly Transform[] arm = new Transform[2], elbow = new Transform[2], fist = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        bool rungs, hang, ready; Vector3 at, into, left, right; float weight;
        /// How far to bend your knees while your feet stay where they are, in meters.
        public float Tuck; bool sunk;

        public static ClimbPose On(Avatar a)
        {
            var p = a.GetComponent<ClimbPose>();
            if (p == null) { p = a.gameObject.AddComponent<ClimbPose>(); p.body = a; }
            return p;
        }

        public void Ladder(Vector3 feet, Vector3 wall, bool on) { rungs = on; hang = walls = false; at = feet; into = wall; }
        public void Hang(Vector3 l, Vector3 r, Vector3 wall, bool on) { hang = on; rungs = walls = false; left = l; right = r; into = wall; }
        public void Rest() { rungs = hang = walls = false; weight = Tuck = 0; }

        bool walls; float went; System.Func<Vector3, Vector3> onWall; readonly Vector3[] holds = new Vector3[4], leaves = new Vector3[4]; readonly bool[] moving = new bool[4];
        /// Hands and feet on a bare wall. Went: how far you've climbed, any way. Touch puts a spot on the wall as it's really shaped.
        public void Wall(Vector3 feet, Vector3 wall, float far, System.Func<Vector3, Vector3> touch)
        {
            if (!walls) { for (int i = 0; i < 4; i++) { holds[i] = touch(Rest(i, feet, wall)); moving[i] = false; } weight = 0; }
            walls = true; rungs = hang = false; at = feet; into = wall; went = far; onWall = touch;
        }
        /// Where a hand (0, 1) or foot (2, 3) wants to be on the wall, next to a body here.
        static Vector3 Rest(int i, Vector3 feet, Vector3 wall)
        {
            var side = Vector3.Cross(Vector3.up, wall) * (i % 2 == 0 ? -1 : 1);
            return feet + (i < 2 ? side * 0.26f + Vector3.up * 1.62f : side * 0.17f + Vector3.up * 0.3f);
        }

        /// Diagonal pairs, like anybody climbing: one hand and the other foot hold while the other two reach ahead.
        void OnWall()
        {
            var side = Vector3.Cross(Vector3.up, into);
            for (int i = 0; i < 4; i++)
            {
                float k = Mathf.Repeat(went / 0.7f + (i == 0 || i == 3 ? 0 : 0.5f), 1); bool go = k > 0.5f;
                if (go && !moving[i]) leaves[i] = holds[i];
                if (go)
                {
                    float s = Mathf.SmoothStep(0, 1, (k - 0.5f) * 2); var ahead = Rest(i, at + Reach * 0.17f, into);
                    holds[i] = Vector3.Lerp(leaves[i], onWall(ahead), s) - into * (0.09f * 4 * s * (1 - s));
                }
                moving[i] = go;
                float e = i % 2 == 0 ? -1 : 1;
                if (i < 2) Put(arm[i], elbow[i], fist[i], holds[i] - into * 0.05f, side * e + Vector3.down * 0.7f - into * 0.3f);
                else { var flat = foot[i - 2].rotation; Put(thigh[i - 2], shin[i - 2], foot[i - 2], holds[i] - into * 0.12f, into + side * e * 0.9f); foot[i - 2].rotation = flat; }
            }
        }
        /// The way you're climbing, one long.
        public Vector3 Reach;

        bool Bind()
        {
            if (body.Body == null) return false;
            if (body.Body == bound) return ready;
            bound = body.Body;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "UpperArm.L": case "UpperArm.R": arm[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": elbow[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                    case "UpperLeg.L": case "UpperLeg.R": thigh[s] = t; break;
                    case "LowerLeg.L": case "LowerLeg.R": shin[s] = t; break;
                    case "Foot.L": case "Foot.R": foot[s] = t; break;
                }
            }
            ready = true;
            for (int s = 0; s < 2; s++) ready &= arm[s] != null && elbow[s] != null && fist[s] != null && thigh[s] != null && shin[s] != null && foot[s] != null;
            return ready;
        }

        /// A hand or foot holds one rung while you go up past it, then moves up two.
        static float Step(float y, float ahead) { float k = y / (Rung * 2) + ahead, n = Mathf.Floor(k); return (n - ahead + Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - n) * 2 - 1))) * Rung * 2; }

        void LateUpdate()
        {
            weight = Mathf.MoveTowards(weight, rungs || hang || walls ? 1 : 0, Time.deltaTime * 7);
            // Nothing else moves the body back up, so without this it sank further every frame.
            if (sunk) { if (body.Body != null) body.Body.localPosition = Vector3.zero; sunk = false; }
            if (Tuck > 0.01f && Bind())
            {
                sunk = true;
                var on = (foot[0].position, foot[1].position); var turn = (foot[0].rotation, foot[1].rotation);
                body.Body.position += Vector3.down * Tuck;
                var out_ = Vector3.Cross(Vector3.up, into) * 0.35f;
                GunHold.Reach(thigh[0], shin[0], foot[0], on.Item1, into - out_); GunHold.Reach(thigh[1], shin[1], foot[1], on.Item2, into + out_);
                foot[0].rotation = turn.Item1; foot[1].rotation = turn.Item2;
            }
            if (weight <= 0.001f || !Bind()) return;
            if (walls) { OnWall(); return; }
            var side = Vector3.Cross(Vector3.up, into);
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -1 : 1;
                if (hang) { Put(arm[s], elbow[s], fist[s], s == 0 ? left : right, -into * 0.6f + side * e + Vector3.down * 0.4f); continue; }
                var hand = at + into * 0.27f + side * e * 0.19f; hand.y = 1.72f + Step(at.y, s * 0.5f);
                Put(arm[s], elbow[s], fist[s], hand, side * e + Vector3.down * 0.8f);
                var step = at + into * 0.16f + side * e * 0.12f; step.y = 0.42f + Step(at.y, 0.5f - s * 0.5f);
                var flat = foot[s].rotation;
                Put(thigh[s], shin[s], foot[s], step, into + side * e * 0.45f);
                foot[s].rotation = flat;
            }
        }

        void Put(Transform upper, Transform lower, Transform end, Vector3 to, Vector3 hint) => GunHold.Reach(upper, lower, end, Vector3.Lerp(end.position, to, weight), hint);
    }
}
