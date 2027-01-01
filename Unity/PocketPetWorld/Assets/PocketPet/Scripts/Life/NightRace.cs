using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A race through the streets as one smooth line: rounded corners, how fast each bend can be taken, and where you are on it.
    public class RaceLine
    {
        public const float Gap = 2.5f, Side = 1.9f;       // metres between points; how far right of the middle everybody drives
        public readonly List<Vector3> P = new List<Vector3>(); public readonly List<float> Bend = new List<float>();     // metres of radius
        public float Length => (P.Count - 1) * Gap;

        public static RaceLine Of(List<Vector3> corners, float startY)
        {
            var round = new List<Vector3> { corners[0] };
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Vector3 a = corners[i - 1] - corners[i], b = corners[i + 1] - corners[i]; float la = a.magnitude, lb = b.magnitude;
                if (la < 0.1f || lb < 0.1f || Vector3.Dot(a / la, b / lb) < -0.985f) { round.Add(corners[i]); continue; }
                float cut = PocketPet.Num.Min(10, la * 0.48f, lb * 0.48f); Vector3 p0 = corners[i] + a / la * cut, p2 = corners[i] + b / lb * cut;
                for (int k = 0; k <= 6; k++) { float t = k / 6f; round.Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * corners[i] + t * t * p2); }
            }
            round.Add(corners[corners.Count - 1]);
            var line = new RaceLine(); float left = 0, y = startY;
            void Put(Vector3 p) { y = Town.GroundY(p.x, p.z, y); line.P.Add(new Vector3(p.x, y, p.z)); }
            Put(round[0]);
            for (int i = 1; i < round.Count; i++)
            {
                var a = round[i - 1]; var d = round[i] - a; float len = d.magnitude; if (len < 1e-4f) continue; d /= len;
                float at = Gap - left; while (at <= len) { Put(a + d * at); at += Gap; }
                left = len - (at - Gap);
            }
            // Where a ramp meets a deck the ground can step up at once. Nobody's car should.
            for (int pass = 0; pass < 6; pass++) { bool step = false; for (int i = 1; i < line.P.Count; i++) if (Mathf.Abs(line.P[i].y - line.P[i - 1].y) > 0.5f) { step = true; for (int k = Mathf.Max(1, i - 4); k <= Mathf.Min(line.P.Count - 2, i + 3); k++) { var p = line.P[k]; p.y = (line.P[k - 1].y + p.y + line.P[k + 1].y) / 3; line.P[k] = p; } i += 3; } if (!step) break; }
            for (int i = 0; i < line.P.Count; i++)
            {
                Vector3 a = line.P[Mathf.Max(0, i - 2)], b = line.P[i], c = line.P[Mathf.Min(line.P.Count - 1, i + 2)]; a.y = b.y = c.y = 0;
                float turn = Vector3.Angle(b - a, c - b) * Mathf.Deg2Rad; line.Bend.Add(turn < 0.01f ? 9999 : Mathf.Max(4, (c - a).magnitude / 2 / turn));
            }
            return line;
        }

        public Vector3 At(float s) { float f = Mathf.Clamp(s / Gap, 0, P.Count - 1.001f); int i = (int)f; return Vector3.Lerp(P[i], P[i + 1], f - i); }
        public Vector3 Way(float s) { var d = At(s + 2) - At(s - 2); return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }
        public static Vector3 Right(Vector3 way) => new Vector3(way.z, 0, -way.x).normalized;

        /// How far along somebody is, looking only near where they were, so a shortcut through a yard counts for nothing.
        public float Find(Vector3 at, float near, out float off)
        {
            int from = Mathf.Max(0, (int)((near - 25) / Gap)), to = Mathf.Min(P.Count - 1, (int)((near + 90) / Gap)); float best = float.MaxValue; int hit = from;
            for (int i = from; i <= to; i++) { var d = P[i] - at; d.y *= 2; float m = d.sqrMagnitude; if (m < best) { best = m; hit = i; } }
            off = Mathf.Sqrt(best); return off < 24 ? hit * Gap : near;
        }
    }

    /// Somebody driving a race line: brakes for the bends, goes round whatever is in the way, never sees the future.
    public class RaceDriver
    {
        public Car Car; public RaceLine Line; public float S, V, Lat, Accel, Top, Nerve = 1, Push = 1, Slide; public bool Done;
        float aim, seen, yaw; readonly float[] safe; readonly CarPower real;

        /// With a real car's power it pulls exactly the way that car does; otherwise from accel and top alone.
        public RaceDriver(Car car, RaceLine line, float accel, float top, float nerve, float lat, CarPower power = null)
        {
            real = power;
            Car = car; Line = line; Accel = accel; Top = top; Nerve = nerve; Lat = aim = lat; yaw = Quaternion.LookRotation(line.Way(0)).eulerAngles.y;
            // The fastest you can be at each point and still make every bend after it.
            safe = new float[line.P.Count];
            for (int i = safe.Length - 1; i >= 0; i--) { float bend = Mathf.Sqrt(9.5f * nerve * line.Bend[i]); safe[i] = i == safe.Length - 1 ? bend : Mathf.Min(bend, Mathf.Sqrt(safe[i + 1] * safe[i + 1] + 2 * 9f * RaceLine.Gap)); }
        }

        /// Standing the wrong way round: it swings onto the line as it pulls away.
        public void Facing(float now) => yaw = now;

        public void Step(float dt, bool looks)
        {
            float before = V, max = safe[Mathf.Clamp((int)(S / RaceLine.Gap), 0, safe.Length - 1)] * Push, top = Top * Push;
            var way = Line.Way(S); var side = RaceLine.Right(way); float want = RaceLine.Side;
            if (looks && Car.gameObject.activeInHierarchy)
            {
                var me = Car.transform.position;
                foreach (var o in Car.All)
                {
                    if (o == Car || o == null || !o.isActiveAndEnabled) continue;
                    var rel = o.transform.position - me; float ahead = Vector3.Dot(rel, way); if (ahead < 0 || ahead > 12 + V * 1.1f || Mathf.Abs(rel.y) > 3) continue;
                    float across = Vector3.Dot(rel, side) + Lat; if (Mathf.Abs(across - want) > 2.5f && Mathf.Abs(across - Lat) > 2.3f) continue;
                    want = across > 0 ? across - 3.1f : across + 3.1f; seen = 0.8f; aim = Mathf.Clamp(want, -3.2f, 3.4f);
                    if (ahead < (Car.Length + o.Length) / 2 + 1.5f && Mathf.Abs(across - Lat) < 1.8f) max = Mathf.Min(max, Mathf.Max(0, Vector3.Dot(o.Vel, way)));
                }
            }
            if ((seen -= dt) <= 0) aim = RaceLine.Side;
            Lat = Mathf.MoveTowards(Lat, aim, Mathf.Min(4.5f, 0.6f + V * 0.3f) * dt);
            if (real != null) V += (V < top ? real.Net(V / Push) * Push * Push : 0) * dt;
            else { V += Accel * (1 - Mathf.Clamp01(V / Mathf.Max(top, 1)) * 0.85f) * dt; V -= (0.6f + V * 0.04f) * dt; }
            if (V > max) V = Mathf.Max(max, before - 11 * dt);
            V = Mathf.Clamp(V, 0, top); S += V * dt; if (S >= Line.Length - 1) { S = Line.Length - 1; Done = true; }
            var p = Line.At(S) + RaceLine.Right(Line.Way(S)) * Lat; var face = Line.Way(S + 3) ; float to = Quaternion.LookRotation(face).eulerAngles.y;
            yaw = Mathf.MoveTowardsAngle(yaw, to, (40 + V * 9) * dt);
            Car.AiGas = V > before ? 1 : 0; Car.Drive(p, Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(face.y, -0.5f, 0.5f)) * Mathf.Rad2Deg, yaw + Slide, 0), V, V < before - 0.02f);
        }
    }

    /// The people you meet out there after ten at night.
    public class NightRacer
    {
        public string Name, Tint, Paint, Glow, Body, Line, Brag, Sulk; public int Skin, Hair, Top, Bottom, Stake; public int[] Rides; public float Edge;

        /// Where the Los Angeles crew starts in the list. Their ladder is their own: the first of them races anybody.
        public const int West = 8;
        public static readonly NightRacer[] All =
        {
            new NightRacer { Name = "Nickel", Tint = "#7FD1FF", Paint = "#D9DDE3", Glow = "#3CE6FF", Rides = new[] { 1, 6 }, Stake = 300, Edge = 0.80f, Body = "Casual3_Male", Skin = 1, Hair = 2, Top = 2, Bottom = 1, Line = "My mom thinks I'm at the library.", Brag = "Did you see that? Did ANYBODY see that?", Sulk = "I missed a gear. Two gears. All of them." },
            new NightRacer { Name = "Dutch", Tint = "#F2C14E", Paint = "#F4F3EF", Glow = "#F2C14E", Rides = new[] { 24, 23 }, Stake = 600, Edge = 0.85f, Body = "Casual_Bald", Skin = 2, Hair = 0, Top = 3, Bottom = 2, Line = "Old car. Old driver. New tires.", Brag = "Age and tires, kid. Age and tires.", Sulk = "Huh. Back in my day you'd have crashed." },
            new NightRacer { Name = "Cricket", Tint = "#8CF08C", Paint = "#3FA34D", Glow = "#6CFF6C", Rides = new[] { 21, 14 }, Stake = 1200, Edge = 0.89f, Body = "Casual2_Female", Skin = 3, Hair = 3, Top = 1, Bottom = 0, Line = "I heard you're quick. I didn't hear you're quicker.", Brag = "Hop hop. Pay up.", Sulk = "Okay. Okay! That was clean." },
            new NightRacer { Name = "Moth", Tint = "#C77DFF", Paint = "#3B1E58", Glow = "#C77DFF", Rides = new[] { 19, 15 }, Stake = 2500, Edge = 0.93f, Body = "Casual3_Female", Skin = 0, Hair = 5, Top = 6, Bottom = 1, Line = "I only come out for the lights.", Brag = "You blinked.", Sulk = "The rotor's flooded. It's always flooded." },
            new NightRacer { Name = "Saint", Tint = "#FFFFFF", Paint = "#C8322B", Glow = "#FF4B3A", Rides = new[] { 22, 36 }, Stake = 5000, Edge = 0.965f, Body = "Suit_Male", Skin = 4, Hair = 1, Top = 0, Bottom = 0, Line = "I'll pray for your gearbox.", Brag = "Go in peace. And go slower.", Sulk = "Forgive me. I'm about to say a word." },
            new NightRacer { Name = "Vega", Tint = "#FFB347", Paint = "#F2A900", Glow = "#FFB347", Rides = new[] { 20, 16 }, Stake = 10000, Edge = 0.99f, Body = "Suit_Female", Skin = 3, Hair = 2, Top = 4, Bottom = 1, Line = "Ten thousand. It's a small number, if you say it fast.", Brag = "Money likes me. It just does.", Sulk = "Fine. I'll buy another one." },
            new NightRacer { Name = "Duchess", Tint = "#FF6FA8", Paint = "#1D2B6B", Glow = "#FF6FA8", Rides = new[] { 18, 17 }, Stake = 20000, Edge = 1.015f, Body = "Casual2_Female", Skin = 4, Hair = 1, Top = 8, Bottom = 0, Line = "You may address me from behind. Everybody does.", Brag = "Do send flowers.", Sulk = "How dreadful. Do that again sometime." },
            new NightRacer { Name = "Zero", Tint = "#FF2F2F", Paint = "#121318", Glow = "#FF2F2F", Rides = new[] { 33, 16 }, Stake = 40000, Edge = 1.04f, Body = "Casual3_Male", Skin = 1, Hair = 4, Top = 9, Bottom = 0, Line = "...", Brag = "...", Sulk = "...Again." },
            new NightRacer { Name = "Pollo", Tint = "#FFD166", Paint = "#E4572E", Glow = "#FFD166", Rides = new[] { 27, 8 }, Stake = 1000, Edge = 0.86f, Body = "Casual_Bald", Skin = 3, Hair = 0, Top = 1, Bottom = 1, Line = "You drove through a mountain to lose here? Respect.", Brag = "Tacos are on you. That's tradition.", Sulk = "Okay, okay. Tacos are on me." },
            new NightRacer { Name = "Marisol", Tint = "#4ECDC4", Paint = "#F4F6F8", Glow = "#4ECDC4", Rides = new[] { 34, 15 }, Stake = 2500, Edge = 0.90f, Body = "Casual2_Female", Skin = 3, Hair = 4, Top = 3, Bottom = 1, Line = "I learned to drive on the 405. Nothing scares me.", Brag = "You brake like a tourist.", Sulk = "That light was red. I'm just saying." },
            new NightRacer { Name = "Deuce", Tint = "#FF6B6B", Paint = "#16181D", Glow = "#FF6B6B", Rides = new[] { 25, 28 }, Stake = 6000, Edge = 0.94f, Body = "Casual3_Male", Skin = 5, Hair = 1, Top = 7, Bottom = 0, Line = "Hear that? That's gas money burning.", Brag = "There is no replacement for it.", Sulk = "She'll do better when she's warm. She's always better warm." },
            new NightRacer { Name = "Kenji", Tint = "#9B8CFF", Paint = "#F07F13", Glow = "#9B8CFF", Rides = new[] { 17, 18 }, Stake = 15000, Edge = 0.97f, Body = "Casual3_Male", Skin = 1, Hair = 3, Top = 5, Bottom = 2, Line = "I built this engine four times. The fifth one is in there.", Brag = "The data said I'd win by two. It was three.", Sulk = "So we build a sixth one." },
            new NightRacer { Name = "Lux", Tint = "#FF9FF3", Paint = "#F2C200", Glow = "#FF9FF3", Rides = new[] { 30, 38 }, Stake = 40000, Edge = 1.0f, Body = "Casual3_Female", Skin = 2, Hair = 5, Top = 4, Bottom = 0, Line = "I do my own stunts. All of them.", Brag = "Cut. Print. That's the take.", Sulk = "Nobody films this part." },
            new NightRacer { Name = "Midnight", Tint = "#5AC8FA", Paint = "#C1121F", Glow = "#5AC8FA", Rides = new[] { 37, 39 }, Stake = 100000, Edge = 1.045f, Body = "Suit_Male", Skin = 5, Hair = 2, Top = 0, Bottom = 0, Line = "There are four million people asleep up there. Try not to wake them.", Brag = "Go home. It's a nice drive.", Sulk = "Then it's your city. Look after it." },
        };
    }

    /// A car you lost for the keys. Whoever has it drives it, and will put it up again.
    [Serializable] public class LostCar { public int who; public OwnedCar car; }
}
