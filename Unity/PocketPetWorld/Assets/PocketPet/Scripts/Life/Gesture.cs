using UnityEngine;

namespace PocketPet
{
    /// Hands that do the real thing. Layered on top of the idle or sitting clip, the arms are
    /// solved with two-bone IK so the hands land where the action happens: fingers on a
    /// keyboard, a phone at the ear, a pen moving on paper, a thumb flicking through cash, a
    /// finger on an elevator button, a hand out for a handshake, a cloth going round on a
    /// counter, a wrench turning, dumbbells curling. Small props appear in the hands.
    [DefaultExecutionOrder(60)]
    public class Gesture : MonoBehaviour
    {
        public enum Kind { None, Type, Text, Call, Write, Count, Shake, Point, Wipe, Repair, Lift, Knock, Clipboard, Talk, Carry, Rail, Arms, Sip, Box, Pour, Swipe, Salute, Attention, Rest, Jacks, Pushup, Aim, Film, Watch, Tie, Wave, HoldLeft, HoldRight, Push, Strum, Cup, Clap, Preach, Drink }

        public Kind Now { get; private set; }
        /// Where the hands go (a keyboard, a counter, a door, the other person's hand). Null = in front of you.
        public Vector3? At;
        /// One-shot button press, layered over anything else.
        Vector3? pressAt; float pressT = -1;
        Transform glass; float drinkT = -1;

        Transform hips, torso, head, neck, uaL, uaR, laL, laR, fistL, fistR;
        bool found; Avatar who;
        float k, seed;
        Kind shown;
        GameObject propL, propR;

        void Awake() { seed = Random.value * 10f; BonesBack.On(gameObject); }
        /// Whether the hands are doing something, or still coming down from it.
        public bool Busy => Now != Kind.None || k > 0.001f || pressT >= 0;

        public static Kind Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return Kind.None;
            return System.Enum.TryParse<Kind>(s, true, out var k) ? k : Kind.None;
        }

        bool withProps = true;

        /// Starts a gesture. withProps false when the action already put something in your hand.
        public void Set(Kind kind, Vector3? at = null, bool withProps = true)
        {
            At = at;
            if (kind != Now || withProps != this.withProps) shown = Kind.None;   // props get rebuilt next frame
            this.withProps = withProps;
            Now = kind;
        }

        public void Set(string kind, Vector3? at = null) => Set(Parse(kind), at);

        public void Clear() { Now = Kind.None; At = null; }

        /// Reach out and press something (a button, a keypad), then bring the hand back.
        public void Press(Vector3 at) { pressAt = at; pressT = 0; }

        public void Restart() { found = false; }

        /// Where a guitar sits against the body, and which way its neck points (LateUpdate order: StreetFolk puts it there).
        public static Vector3 GuitarAt(Vector3 chest, Vector3 up, Vector3 fwd, Vector3 right) => chest - up * 0.17f + fwd * 0.20f + right * 0.07f;
        public static Vector3 GuitarNeck(Vector3 up, Vector3 right) => (-right * 0.93f + up * 0.37f).normalized;

        void Find()
        {
            hips = torso = head = neck = uaL = uaR = laL = laR = fistL = fistR = null;
            foreach (var b in GetComponentsInChildren<Transform>())
                switch (b.name)
                {
                    case "Hips": hips = b; break;
                    case "Torso": torso = b; break;
                    case "Head": head = b; break;
                    case "Neck": neck = b; break;
                    case "UpperArm.L": uaL = b; break;
                    case "UpperArm.R": uaR = b; break;
                    case "LowerArm.L": laL = b; break;
                    case "LowerArm.R": laR = b; break;
                    case "Fist.L": fistL = b; break;
                    case "Fist.R": fistR = b; break;
                }
            found = torso != null && uaL != null && uaR != null && laL != null && laR != null && fistL != null && fistR != null;
        }

        static void Rot(Transform b, Vector3 axis, float deg) { if (b != null && deg != 0) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation; }

        void LateUpdate()
        {
            using var part = FrameParts.In("hands");
            if (who == null) TryGetComponent(out who); if (who != null && who.Asleep) return;
            if (Now == Kind.None && k <= 0.001f && pressT < 0) { if (propL != null || propR != null) DropProps(); return; }
            if (!found || torso == null || fistR == null) { Find(); if (!found) return; }
            float dt = Time.deltaTime;
            if (Now != Kind.None) { if (shown != Now) { k = Mathf.Min(k, 0.3f); shown = Now; drinkT = -1; Props(); } k = Mathf.Min(1, k + dt * 3.2f); }
            else if (propL != null || propR != null) DropProps();
            else { k = Mathf.Max(0, k - dt * 3.5f); if (k <= 0.001f) { if (shown == Kind.Drink && who != null) { who.Gape = 0; who.Grip(1, 0); } if (shown == Kind.Film && who != null) { who.Grip(0, 0); who.Grip(1, 0); } shown = Kind.None; } }
            float w = Mathf.SmoothStep(0, 1, k);
            var up = transform.up; var fwd = transform.forward; var right = transform.right;
            var chest = torso.position;
            float t = Time.time + seed;
            Vector3 front = chest + fwd * 0.34f - up * 0.26f;
            Vector3 surface = At ?? front;
            Kind kind = Now != Kind.None ? Now : shown;
            if (w > 0.001f)
                switch (kind)
                {
                    case Kind.Type:
                    {
                        // Fingers on the keys, hands bobbing in turn like real typing.
                        var c = At ?? front;
                        float bl = Mathf.Max(0, Mathf.Sin(t * 15f)) * 0.014f, br = Mathf.Max(0, Mathf.Sin(t * 15f + 2.1f)) * 0.014f;
                        float drift = Mathf.Sin(t * 1.3f) * 0.03f;
                        Two(c - right * (0.11f - drift) + up * bl, c + right * (0.11f + drift) + up * br, w);
                        Look(-14, Mathf.Sin(t * 0.5f) * 6, w);
                        break;
                    }
                    case Kind.Text:
                    {
                        // Phone held low in both hands, thumbs going, head down.
                        var c = chest + fwd * 0.27f - up * 0.07f;
                        float th = Mathf.Max(0, Mathf.Sin(t * 11f)) * 0.01f;
                        Two(c - right * 0.045f + up * th, c + right * 0.045f, w);
                        Look(-26, 0, w);
                        break;
                    }
                    case Kind.Watch:
                    {
                        // The left wrist comes up and the eyes go down to it; the other hand pushes the sleeve back.
                        var c = chest + fwd * 0.25f - up * 0.03f - right * 0.03f;
                        Reach(uaL, laL, fistL, c, chest - right * 0.55f - up * 0.5f, w);
                        Reach(uaR, laR, fistR, c - right * 0.09f - up * 0.03f, chest + right * 0.5f - up * 0.6f, w * Mathf.Clamp01(Mathf.Sin(t * 0.8f) * 2));
                        Look(-24, -12, w);
                        break;
                    }
                    case Kind.Tie:
                    {
                        // Down at the front shoe, one hand each side of the laces, pulling the loops through.
                        var shoe = At ?? transform.position + fwd * 0.2f + up * 0.14f;
                        float pull = 0.05f + 0.05f * Mathf.Abs(Mathf.Sin(t * 3.2f));
                        Two(shoe - right * pull + up * 0.03f, shoe + right * pull + up * 0.03f, w);
                        Look(-20, 0, w);
                        break;
                    }
                    case Kind.Wave:
                    {
                        var hand = (head != null ? head.position : chest + up * 0.3f) + right * (0.3f + Mathf.Sin(t * 9f) * 0.08f) + up * 0.08f + fwd * 0.14f;
                        Reach(uaR, laR, fistR, hand, chest + right * 0.7f - up * 0.3f, w);
                        break;
                    }
                    case Kind.Strum:
                    {
                        // A guitar across the chest: the left hand walks up and down the neck, the right one brushes the strings.
                        var c = GuitarAt(chest, up, fwd, right); var neck = GuitarNeck(up, right); float beat = Mathf.Sin(t * 8.4f);
                        float fret = 0.44f + 0.07f * Mathf.Sin(Mathf.Floor(t * 0.7f) * 2.4f);
                        Reach(uaL, laL, fistL, c + neck * fret - up * 0.035f + fwd * 0.03f, chest - right * 0.6f - up * 0.5f, w);
                        Reach(uaR, laR, fistR, c - neck * 0.09f + fwd * 0.07f + up * (0.02f + beat * 0.05f), chest + right * 0.6f - up * 0.25f, w);
                        Look(-12, -14 + Mathf.Sin(t * 0.6f) * 12, w);
                        break;
                    }
                    case Kind.Cup:
                    {
                        // One hand out with a paper cup in it.
                        Reach(uaR, laR, fistR, chest + fwd * (0.40f + Mathf.Sin(t * 2.2f) * 0.012f) + right * 0.1f - up * 0.13f, chest + right * 0.45f - up * 0.5f, w);
                        break;
                    }
                    case Kind.Clap:
                    {
                        float apart = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.13f + 0.02f; var c = chest + fwd * 0.33f - up * 0.02f;
                        Two(c - right * apart, c + right * apart, w);
                        break;
                    }
                    case Kind.Preach:
                    {
                        // A book in the left hand, the right one making the point.
                        Reach(uaL, laL, fistL, chest + fwd * 0.3f - up * 0.1f - right * 0.1f, chest - right * 0.5f - up * 0.6f, w);
                        float high = Mathf.PerlinNoise(t * 0.8f, seed); var c = (head != null ? head.position : chest) + right * 0.27f + fwd * 0.26f + up * Mathf.Lerp(-0.25f, 0.22f, high) + up * Mathf.Sin(t * 6) * 0.03f;
                        Reach(uaR, laR, fistR, c, chest + right * 0.6f - up * 0.4f, w);
                        break;
                    }
                    case Kind.HoldLeft: Reach(uaL, laL, fistL, At ?? chest - right * 0.3f - up * 0.5f, chest - right * 0.5f - up * 0.6f - fwd * 0.2f, w); break;
                    case Kind.HoldRight: Reach(uaR, laR, fistR, At ?? chest + right * 0.3f - up * 0.5f, chest + right * 0.5f - up * 0.6f - fwd * 0.2f, w); break;
                    case Kind.Push:
                    {
                        // Both hands on the bar.
                        var c = At ?? transform.position + fwd * 0.42f + up * 1.02f;
                        Two(c - right * 0.17f, c + right * 0.17f, w);
                        break;
                    }
                    case Kind.Film:
                    {
                        // Phone held up in both hands, following what's going on.
                        var c = (head != null ? head.position : chest + up * 0.3f) + fwd * 0.36f + up * (0.02f + Mathf.Sin(t * 1.1f) * 0.012f) + right * Mathf.Sin(t * 0.7f) * 0.03f;
                        Two(c - right * 0.085f - up * 0.10f, c + right * 0.085f - up * 0.10f, w);
                        who ??= GetComponent<Avatar>();
                        if (who != null && who.Real) { who.TurnHand(fistL, right + fwd * 0.2f, up + fwd * 0.35f, w); who.TurnHand(fistR, -right + fwd * 0.2f, up + fwd * 0.35f, w); who.Grip(0, w * 0.7f); who.Grip(1, w * 0.7f); }
                        break;
                    }
                    case Kind.Call:
                    {
                        // Phone at the ear; the free hand talks.
                        var ear = (head != null ? head.position : chest + up * 0.3f) + right * 0.12f + fwd * 0.02f - up * 0.03f;
                        Reach(uaR, laR, fistR, ear, chest + right * 0.4f - up * 0.6f, w);
                        float g = Mathf.Max(0, Mathf.Sin(t * 0.9f));
                        Reach(uaL, laL, fistL, chest + fwd * 0.3f - up * 0.12f - right * 0.12f + up * Mathf.Sin(t * 4f) * 0.04f * g, chest - right * 0.5f - up * 0.6f, w * g * 0.8f);
                        Look(4, -12 + Mathf.Sin(t * 0.7f) * 10, w);
                        break;
                    }
                    case Kind.Write:
                    {
                        // Pen moving in little loops along a line; the other hand holds the page.
                        var c = At ?? front;
                        float along = Mathf.Repeat(t * 0.12f, 1f) * 0.2f - 0.1f;
                        var pen = c + right * (0.05f + along) + fwd * (Mathf.Sin(t * 9f) * 0.012f) + up * (0.01f + Mathf.Max(0, Mathf.Sin(t * 9f + 1)) * 0.008f);
                        Two(c - right * 0.16f + fwd * 0.03f, pen, w);
                        Look(-22, 4, w);
                        break;
                    }
                    case Kind.Count:
                    {
                        // A stack in the left hand, the right thumb flicking bills across.
                        var c = chest + fwd * 0.3f - up * 0.18f;
                        float flick = Mathf.Repeat(t * 2.2f, 1f);
                        float s = flick < 0.35f ? flick / 0.35f : 1 - (flick - 0.35f) / 0.65f;
                        Two(c - right * 0.06f, c + right * (0.12f - s * 0.13f) + up * s * 0.025f, w);
                        Look(-24, -4, w);
                        break;
                    }
                    case Kind.Shake:
                    {
                        var c = (At ?? chest + fwd * 0.55f - up * 0.25f);
                        c.y = chest.y - 0.24f + Mathf.Sin(t * 9f) * 0.035f;
                        Reach(uaR, laR, fistR, c, chest + right * 0.5f - up * 0.6f, w);
                        Look(0, 0, 0);
                        break;
                    }
                    case Kind.Point:
                    {
                        // Showing something off: an open hand sweeping toward it.
                        var target = At ?? chest + fwd * 3f;
                        var dir = (target - chest); dir.y *= 0.4f; dir = dir.sqrMagnitude > 0.001f ? dir.normalized : fwd;
                        var hand = chest + dir * 0.55f + right * 0.08f + up * (0.02f + Mathf.Sin(t * 1.6f) * 0.04f);
                        Reach(uaR, laR, fistR, hand, chest + right * 0.6f - up * 0.5f, w);
                        float g = Mathf.Max(0, Mathf.Sin(t * 1.1f));
                        Reach(uaL, laL, fistL, chest + fwd * 0.28f - up * 0.14f - right * 0.15f, chest - right * 0.5f - up * 0.6f, w * g * 0.7f);
                        break;
                    }
                    case Kind.Wipe:
                    {
                        var c = surface;
                        var p = c + right * Mathf.Sin(t * 4.2f) * 0.13f + fwd * Mathf.Cos(t * 4.2f) * 0.07f;
                        Reach(uaR, laR, fistR, p, chest + right * 0.5f - up * 0.6f, w);
                        Reach(uaL, laL, fistL, c - right * 0.26f, chest - right * 0.5f - up * 0.6f, w * 0.85f);
                        Look(-22, 6, w);
                        break;
                    }
                    case Kind.Repair:
                    {
                        // Both hands in on the job; the wrench hand cranks.
                        var c = surface;
                        float crank = Mathf.Sin(t * 5.5f);
                        Two(c - right * 0.12f + up * 0.02f, c + right * (0.08f + crank * 0.04f) + fwd * (Mathf.Cos(t * 5.5f) * 0.05f), w);
                        Look(-26, 0, w);
                        Rot(torso, right, 10 * w);
                        break;
                    }
                    case Kind.Lift:
                    {
                        // Dumbbell curls, one arm then the other.
                        float a = Mathf.Max(0, Mathf.Sin(t * 2.4f)), b = Mathf.Max(0, Mathf.Sin(t * 2.4f + Mathf.PI));
                        var low = chest - up * 0.5f + fwd * 0.08f;
                        var high = chest + fwd * 0.16f + up * 0.04f;
                        Reach(uaL, laL, fistL, Vector3.Lerp(low, high, a) - right * 0.2f, chest - right * 0.4f - up * 0.4f - fwd * 0.4f, w);
                        Reach(uaR, laR, fistR, Vector3.Lerp(low, high, b) + right * 0.2f, chest + right * 0.4f - up * 0.4f - fwd * 0.4f, w);
                        Look(2, 0, w);
                        break;
                    }
                    case Kind.Knock:
                    {
                        var door = At ?? chest + fwd * 0.45f;
                        float knock = Mathf.Repeat(t * 1.1f, 1f);
                        float tap = knock < 0.45f ? Mathf.Abs(Mathf.Sin(knock / 0.45f * Mathf.PI * 3)) : 0;
                        var p = door - fwd * (0.06f + tap * 0.07f);
                        Reach(uaR, laR, fistR, p, chest + right * 0.5f - up * 0.6f, w);
                        break;
                    }
                    case Kind.Clipboard:
                    {
                        // Board in the left hand, ticking boxes with the right.
                        var board = chest + fwd * 0.3f - up * 0.12f - right * 0.04f;
                        var pen = board + right * (0.03f + Mathf.Sin(t * 0.8f) * 0.05f) + up * (Mathf.Repeat(t * 0.3f, 1f) * 0.1f - 0.05f) + fwd * 0.02f;
                        Two(board - right * 0.08f, pen, w);
                        Look(-20, 0, w * (0.5f + 0.5f * Mathf.Max(0, Mathf.Sin(t * 0.6f))));
                        break;
                    }
                    case Kind.Talk:
                    {
                        float g = Mathf.Max(0, Mathf.Sin(t * 1.4f)), h = Mathf.Max(0, Mathf.Sin(t * 1.1f + 2f));
                        Reach(uaR, laR, fistR, chest + fwd * 0.32f - up * 0.16f + right * 0.16f + up * Mathf.Sin(t * 5f) * 0.05f, chest + right * 0.5f - up * 0.6f, w * g);
                        Reach(uaL, laL, fistL, chest + fwd * 0.3f - up * 0.18f - right * 0.16f + up * Mathf.Sin(t * 4.3f + 1) * 0.04f, chest - right * 0.5f - up * 0.6f, w * h * 0.8f);
                        break;
                    }
                    case Kind.Carry:
                    case Kind.Box:
                    {
                        var c = chest + fwd * 0.32f - up * 0.2f;
                        Two(c - right * 0.17f, c + right * 0.17f, w);
                        break;
                    }
                    case Kind.Rail:
                    {
                        // Leaning on the rail, taking in the view.
                        var c = At ?? chest + fwd * 0.45f - up * 0.32f;
                        Two(c - right * 0.24f, c + right * 0.24f, w);
                        Rot(torso, right, 8 * w);
                        break;
                    }
                    case Kind.Arms:
                    {
                        // Arms folded, watching.
                        var c = chest + fwd * 0.2f - up * 0.13f;
                        Two(c + right * 0.13f, c - right * 0.13f + up * 0.03f, w);
                        break;
                    }
                    case Kind.Sip:
                    {
                        float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(t * 0.55f) * 2.5f - 1.2f));
                        var low = chest + fwd * 0.26f - up * 0.2f + right * 0.1f;
                        var mouth = (head != null ? head.position : chest + up * 0.3f) + fwd * 0.12f - up * 0.06f;
                        Reach(uaR, laR, fistR, Vector3.Lerp(low, mouth, lift), chest + right * 0.5f - up * 0.6f, w);
                        Look(-6 + lift * 16, 0, w);
                        break;
                    }
                    case Kind.Drink:
                    {
                        // Up to the lips, head back while it goes down, and a breath after.
                        drinkT = drinkT < 0 ? 0 : drinkT + dt; float d = drinkT % 3.6f;
                        float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.85f, d)) - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.6f, 3.3f, d)), tip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1.3f, d)) - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.35f, 2.7f, d));
                        who ??= GetComponent<Avatar>(); Look(-5 * (1 - lift) + 20 * tip, 0, w);
                        var on = who != null && head != null ? who.FaceTurn(head) : transform.rotation; var lips = (head != null ? head.position : chest + up * 0.3f) + on * Lips((fistR.position - laR.position).magnitude);
                        if (glass == null || glass.parent != fistR) { glass = null; foreach (Transform x in fistR) if (x.name.StartsWith("Prop ")) glass = x; }
                        float tall = glass != null ? BarGlass.Tall(glass) : 0.1f, over = Mathf.Lerp(4, 52, lift * 0.25f + tip * 0.75f); var turn = transform.rotation * Quaternion.Euler(-over, 0, 0);
                        var middle = Vector3.Lerp(chest + fwd * 0.30f - up * 0.20f + right * 0.12f, lips - turn * Vector3.up * (tall * 0.5f) + fwd * 0.012f, lift);
                        Exactly(uaR, laR, fistR, middle + right * 0.066f - fwd * 0.066f - up * 0.008f, chest + right * 0.55f - up * 0.55f, w);
                        if (who != null && who.Real) { who.TurnHand(fistR, turn * new Vector3(-1, 0, 0.3f), turn * new Vector3(-0.32f, 0.05f, 1), w); who.Grip(1, w * 0.78f); who.Gape = Mathf.Max(who.Gape, 0.3f * tip); }
                        if (glass != null) { glass.rotation = Quaternion.Slerp(glass.rotation, turn, w); glass.position = fistR.position + Vector3.Lerp(Vector3.zero, -right * 0.066f + fwd * 0.066f + up * 0.008f, w) - glass.rotation * (Vector3.up * (tall * 0.5f) + BarGlass.Foot(glass)); BarGlass.Level(glass, 1 - Mathf.Clamp01(drinkT / 2.6f)); }
                        break;
                    }
                    case Kind.Pour:
                    {
                        var c = surface + up * 0.18f;
                        float tilt = Mathf.Max(0, Mathf.Sin(t * 1.3f));
                        Two(c - right * 0.2f, c + right * 0.06f + up * tilt * 0.05f, w);
                        Look(-20, 0, w);
                        break;
                    }
                    case Kind.Swipe:
                    {
                        // A keycard or a card through a reader.
                        var c = At ?? chest + fwd * 0.4f;
                        float s = Mathf.Repeat(t * 0.8f, 1f);
                        Reach(uaR, laR, fistR, c + up * (0.08f - s * 0.16f), chest + right * 0.5f - up * 0.6f, w);
                        break;
                    }
                    case Kind.Salute:
                    {
                        // Right hand snapped up to the brow, elbow out; left arm straight at the side.
                        var brow = (head != null ? head.position : chest + up * 0.3f) + fwd * 0.1f + right * 0.07f + up * 0.05f;
                        Reach(uaR, laR, fistR, brow, chest + right * 0.7f + up * 0.05f, w);
                        Reach(uaL, laL, fistL, chest - up * 0.62f - right * 0.23f + fwd * 0.02f, chest - right * 0.5f - fwd * 0.3f, w);
                        Look(-4, 0, w);
                        break;
                    }
                    case Kind.Attention:
                    {
                        // Standing straight, arms locked at the sides, chin up.
                        Two(chest - up * 0.62f - right * 0.23f + fwd * 0.02f, chest - up * 0.62f + right * 0.23f + fwd * 0.02f, w);
                        Look(-4, 0, w);
                        break;
                    }
                    case Kind.Rest:
                    {
                        // Parade rest: hands clasped at the small of the back.
                        var back = chest - up * 0.42f - fwd * 0.17f;
                        Reach(uaL, laL, fistL, back - right * 0.04f, chest - right * 0.5f - fwd * 0.5f, w);
                        Reach(uaR, laR, fistR, back + right * 0.04f, chest + right * 0.5f - fwd * 0.5f, w);
                        break;
                    }
                    case Kind.Jacks:
                    {
                        // Jumping jacks: arms swing from the sides to over the head.
                        float s = 0.5f - 0.5f * Mathf.Cos(t * 7f);
                        Vector3 L(float side) => Vector3.Lerp(chest - up * 0.6f + right * 0.26f * side, chest + up * 0.62f + right * 0.16f * side, s);
                        Two(L(-1), L(1), w);
                        break;
                    }
                    case Kind.Pushup:
                    {
                        // Palms flat on the ground under the shoulders.
                        float ground = transform.position.y + 0.04f;
                        var under = new Vector3(chest.x, ground, chest.z) + fwd * 0.05f;
                        Reach(uaL, laL, fistL, under - right * 0.22f, chest - right * 0.6f + up * 0.3f, w);
                        Reach(uaR, laR, fistR, under + right * 0.22f, chest + right * 0.6f + up * 0.3f, w);
                        break;
                    }
                    case Kind.Aim:
                    {
                        // A rifle up at the shoulder: trigger hand by the cheek, the other out on the handguard.
                        Reach(uaR, laR, fistR, chest + fwd * 0.2f + right * 0.11f + up * 0.02f, chest + right * 0.6f - up * 0.4f, w);
                        Reach(uaL, laL, fistL, chest + fwd * 0.52f + right * 0.03f + up * 0.04f, chest - right * 0.5f - up * 0.6f, w);
                        Look(-3, 0, w);
                        break;
                    }
                }

            // A quick button press on top of whatever else is going on.
            if (pressT >= 0 && pressAt.HasValue)
            {
                pressT += dt;
                float p = pressT < 0.45f ? Mathf.SmoothStep(0, 1, pressT / 0.45f) : pressT < 0.75f ? 1 : 1 - Mathf.SmoothStep(0, 1, (pressT - 0.75f) / 0.5f);
                var target = pressAt.Value - (pressAt.Value - chest).normalized * 0.03f;
                Reach(uaR, laR, fistR, target, chest + right * 0.5f - up * 0.6f, p);
                if (pressT > 1.25f) { pressT = -1; pressAt = null; }
            }
        }

        void Two(Vector3 left, Vector3 right, float w)
        {
            var chest = torso.position; var r = transform.right; var u = transform.up;
            Reach(uaL, laL, fistL, left, chest - r * 0.55f - u * 0.7f, w);
            Reach(uaR, laR, fistR, right, chest + r * 0.55f - u * 0.7f, w);
        }

        void Look(float pitch, float yaw, float w)
        {
            if (head == null || w <= 0) return;
            Rot(neck, transform.right, -pitch * 0.35f * w);
            Rot(head, transform.right, -pitch * 0.65f * w);
            Rot(head, transform.up, yaw * w);
        }

        // ---------- Props ----------

        void Props()
        {
            DropProps();
            if (!found) Find();
            if (!found || !withProps) return;
            switch (Now)
            {
                case Kind.Text: case Kind.Call: case Kind.Film: propR = Sim.MakeProp(fistR, "phone"); break;
                case Kind.Write: propR = Make(fistR, "pen"); break;
                case Kind.Count: propL = Make(fistL, "cash"); break;
                case Kind.Repair: propR = Sim.MakeProp(fistR, "wrench"); break;
                case Kind.Lift: propL = Make(fistL, "dumbbell"); propR = Make(fistR, "dumbbell"); break;
                case Kind.Clipboard: propL = Make(fistL, "clipboard"); propR = Make(fistR, "pen"); break;
                case Kind.Wipe: propR = Make(fistR, "cloth"); break;
                case Kind.Sip: propR = Sim.MakeProp(fistR, "mug"); break;
                case Kind.Box: propR = Make(fistR, "box"); break;
                case Kind.Swipe: propR = Make(fistR, "card"); break;
                case Kind.Pour: propR = Make(fistR, "bottle"); break;
            }
        }

        void DropProps()
        {
            if (propL != null) Destroy(propL);
            if (propR != null) Destroy(propR);
            propL = propR = null;
        }

        void OnDisable() => DropProps();

        static GameObject Make(Transform hand, string what)
        {
            var prop = new GameObject("Prop " + what);
            var t = prop.transform;
            t.SetParent(hand, false);
            var ls = hand.lossyScale;
            t.localScale = new Vector3(1 / Mathf.Max(ls.x, 1e-3f), 1 / Mathf.Max(ls.y, 1e-3f), 1 / Mathf.Max(ls.z, 1e-3f));
            var inner = new GameObject("Shape").transform;
            inner.SetParent(t, false);
            inner.localPosition = new Vector3(0, 0.05f, 0.02f);
            switch (what)
            {
                case "pen":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.012f, 0.07f, 0.012f), Shapes.Mat(Shapes.Hex("#1E1E24"), 0.7f), "Pen");
                    Shapes.Cylinder(inner, new Vector3(0, 0.06f, 0), new Vector3(0.013f, 0.012f, 0.013f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f), "Clip");
                    break;
                case "cash":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.16f, 0.035f, 0.07f), Shapes.Mat(Shapes.Hex("#7FAF6B"), 0.2f), "Stack", false, 0.004f);
                    Shapes.Box(inner, new Vector3(0, 0, 0), new Vector3(0.03f, 0.037f, 0.072f), Shapes.Mat(Shapes.Hex("#E8E1CC"), 0.2f), "Band");
                    break;
                case "dumbbell":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.03f, 0.08f, 0.03f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.8f), "Bar");
                    foreach (var y in new[] { -0.08f, 0.08f }) Shapes.Cylinder(inner, new Vector3(0, y, 0), new Vector3(0.09f, 0.03f, 0.09f), Shapes.Mat(Shapes.Hex("#2B2D33"), 0.5f), "Plate");
                    break;
                case "clipboard":
                    Shapes.RoundedBox(inner, new Vector3(0, 0.04f, 0.04f), new Vector3(0.22f, 0.3f, 0.012f), Shapes.Mat(Shapes.Hex("#8C6646"), 0.3f), "Board", false, 0.006f);
                    Shapes.Box(inner, new Vector3(0, 0.035f, 0.032f), new Vector3(0.19f, 0.25f, 0.004f), Shapes.Mat(Color.white, 0.2f), "Paper");
                    break;
                case "cloth":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.12f, 0.03f, 0.1f), Shapes.Mat(Shapes.Hex("#4FB3E8"), 0.1f), "Cloth", false, 0.012f);
                    break;
                case "box":
                    Shapes.RoundedBox(inner, new Vector3(-0.15f, 0, 0.1f), new Vector3(0.4f, 0.3f, 0.32f), Shapes.Mat(Shapes.Hex("#C49A6C"), 0.2f), "Box", false, 0.01f);
                    break;
                case "card":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.085f, 0.055f, 0.004f), Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.6f), "Card", false, 0.004f);
                    break;
                case "bottle":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.07f, 0.11f, 0.07f), Shapes.Mat(Shapes.Hex("#2E5E3A"), 0.9f), "Bottle");
                    Shapes.Cylinder(inner, new Vector3(0, 0.14f, 0), new Vector3(0.025f, 0.04f, 0.025f), Shapes.Mat(Shapes.Hex("#2E5E3A"), 0.9f), "Neck");
                    break;
            }
            return prop;
        }

        /// Two-bone IK: turns the upper and lower arm so the fist lands on the target.
        /// A hand exactly where it's told, with the elbow toward the pole. Reach below keeps the elbow where the clip has it and
        /// lands a few centimeters off after a long swing, which shows when there's something small to take hold of.
        public static void Exactly(Transform ua, Transform la, Transform fist, Vector3 target, Vector3 pole, float k)
        {
            if (ua == null || la == null || fist == null || k <= 0.001f) return;
            var ua0 = ua.rotation; Vector3 a = ua.position; float one = (la.position - a).magnitude, two = (fist.position - la.position).magnitude; if (one < 1e-4f || two < 1e-4f) return;
            var to = target - a; float far = Mathf.Clamp(to.magnitude, Mathf.Abs(one - two) + 0.01f, one + two - 0.002f); var way = to.sqrMagnitude < 1e-6f ? Vector3.forward : to.normalized;
            var side = pole - a; side -= way * Vector3.Dot(side, way); if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(way, Vector3.up); side.Normalize();
            float cos = Mathf.Clamp((one * one + far * far - two * two) / (2 * one * far), -1, 1); var elbow = a + way * (cos * one) + side * (Mathf.Sqrt(1 - cos * cos) * one);
            var fore = la.localRotation; ua.rotation = Quaternion.FromToRotation(la.position - a, elbow - a) * ua0;
            la.rotation = Quaternion.FromToRotation(fist.position - la.position, a + way * far - la.position) * la.rotation;
            if (k < 1) { var full = la.localRotation; ua.rotation = Quaternion.Slerp(ua0, ua.rotation, k); la.localRotation = Quaternion.Slerp(fore, full, k); }
        }

        /// From the head bone to between the lips, for an arm this long from elbow to wrist (measured on all twelve bodies).
        public static Vector3 Lips(float forearm) { float big = Mathf.InverseLerp(0.215f, 0.285f, forearm); return new Vector3(0, Mathf.Lerp(-0.030f, -0.038f, big), Mathf.Lerp(0.094f, 0.110f, big)); }

        public static void Reach(Transform ua, Transform la, Transform fist, Vector3 target, Vector3 pole, float k)
        {
            if (ua == null || la == null || fist == null || k <= 0.001f) return;
            var ua0 = ua.localRotation; var la0 = la.localRotation;
            Vector3 a = ua.position, b = la.position, c = fist.position;
            float lab = (b - a).magnitude, lcb = (c - b).magnitude;
            if (lab < 1e-4f || lcb < 1e-4f) return;
            float lat = Mathf.Clamp((target - a).magnitude, 0.01f, lab + lcb - 0.002f);
            float ac_ab_0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((c - a).normalized, (b - a).normalized), -1, 1));
            float ba_bc_0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((a - b).normalized, (c - b).normalized), -1, 1));
            float ac_at_0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((c - a).normalized, (target - a).normalized), -1, 1));
            float ac_ab_1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2 * lab * lat), -1, 1));
            float ba_bc_1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2 * lab * lcb), -1, 1));
            // Bend in the arm's own plane (from the animation); the pole only breaks a straight arm.
            var axis0 = Vector3.Cross(c - a, b - a);
            if (axis0.sqrMagnitude < 1e-8f) axis0 = Vector3.Cross(c - a, pole - a);
            if (axis0.sqrMagnitude < 1e-8f) return;
            axis0.Normalize();
            var axis1 = Vector3.Cross(c - a, target - a);
            var aG = ua.rotation; var bG = la.rotation;
            ua.localRotation = ua.localRotation * Quaternion.AngleAxis((ac_ab_1 - ac_ab_0) * Mathf.Rad2Deg, Quaternion.Inverse(aG) * axis0);
            la.localRotation = la.localRotation * Quaternion.AngleAxis((ba_bc_1 - ba_bc_0) * Mathf.Rad2Deg, Quaternion.Inverse(bG) * axis0);
            if (axis1.sqrMagnitude > 1e-8f) ua.localRotation = ua.localRotation * Quaternion.AngleAxis(ac_at_0 * Mathf.Rad2Deg, Quaternion.Inverse(aG) * axis1.normalized);
            ua.localRotation = Quaternion.Slerp(ua0, ua.localRotation, k);
            la.localRotation = Quaternion.Slerp(la0, la.localRotation, k);
        }
    }
}
