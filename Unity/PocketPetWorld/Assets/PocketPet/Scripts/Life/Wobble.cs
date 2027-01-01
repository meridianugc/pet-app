using UnityEngine;

namespace PocketPet
{
    /// How drink and weed show in a body, on top of whatever it's doing. Drunk: they sway over their own feet, the head
    /// lolls, the arms hang out for balance, and every few seconds they lose it for a moment and catch themselves. High:
    /// loose shoulders, heavy lids, red eyes, a slow lazy head and a grin. Order 53: after the clip, before the eyes and the hands.
    [DefaultExecutionOrder(53)]
    public class Wobble : MonoBehaviour
    {
        public float Drunk, High;       // 0..1 each
        /// Nothing here to fall off or out of: they may stagger.
        public bool Free = true;
        /// Just now losing their balance: 0..1, and which way (-1 left, 1 right).
        public float Stumble { get; private set; }
        public float Side { get; private set; } = 1;
        public int Stumbles { get; private set; }
        /// The roll of the body right now, in degrees: what the tests read.
        public float Lean { get; private set; }

        Avatar body; Transform bound, root, hips, abdomen, torso, neck, head;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], upper = new Transform[2], lower = new Transform[2];
        Vector3 wasAt, setAt; Quaternion wasTurn, setTurn; bool moved;
        float nextIn = 2.5f, trip = -1, seed; MaterialPropertyBlock red; float redShown = -1; Transform redOn;

        public static Wobble On(Avatar a)
        {
            var w = a.GetComponent<Wobble>();
            if (w == null) { w = a.gameObject.AddComponent<Wobble>(); w.body = a; w.seed = Mathf.Abs(a.GetInstanceID() % 50); a.gameObject.AddComponent<WobbleUndo>().Of = w; }
            return w;
        }

        bool Bind()
        {
            if (body == null || body.Body == null) return false; if (body.Body == bound) return root != null;
            bound = body.Body; root = null; moved = false; hips = abdomen = torso = neck = head = null;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Hips": hips = t; break; case "Abdomen": abdomen = t; break; case "Torso": torso = t; break; case "Neck": neck = t; break; case "Head": head = t; break;
                    case "UpperLeg.L": case "UpperLeg.R": thigh[s] = t; break; case "LowerLeg.L": case "LowerLeg.R": shin[s] = t; break; case "Foot.L": case "Foot.R": foot[s] = t; break;
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break; case "LowerArm.L": case "LowerArm.R": lower[s] = t; break;
                }
            }
            if (hips == null || abdomen == null || torso == null || neck == null || head == null) return false;
            for (int s = 0; s < 2; s++) if (thigh[s] == null || shin[s] == null || foot[s] == null || upper[s] == null || lower[s] == null) return false;
            root = hips.parent; return true;
        }

        /// Whatever this moved is put back first thing next frame, before anyone else puts back theirs.
        internal void Undo()
        {
            if (!moved || root == null) return; moved = false;
            if (root.localPosition == setAt) root.localPosition = wasAt; if (root.localRotation == setTurn) root.localRotation = wasTurn;
        }

        static void Turn(Transform b, Vector3 axis, float deg) { if (deg != 0) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation; }

        void LateUpdate()
        {
            Stumble = 0; Lean = 0;
            if (body == null || !body.Real || body.Limp) return;
            float k = Drunk, h = High;
            body.Lids = Mathf.Max(h * 0.56f, k * 0.34f * (0.75f + 0.25f * Mathf.Sin(Time.time * 0.8f))); body.Grin = Mathf.Max(h * 0.85f, k * 0.35f);
            if (k < 0.02f && h < 0.02f) { Red(0); trip = -1; return; }
            if (!Bind()) return;
            Red(Mathf.Max(h, k * 0.35f));
            float dt = Time.deltaTime, t = Time.time + seed; var fwd = transform.forward; var right = transform.right; var up = Vector3.up;
            bool lying = body.Body.localRotation != Quaternion.identity, seated = body.Current == "sitdown" || body.Current == "standup"; if (lying) return;
            string doing = body.Current; bool easy = doing == "idle" || doing == "walk" || doing == "run" || doing == "walk_carry";

            // Losing it for a moment: more often the more they've had.
            if (!seated && easy && Free && k > 0.3f)
            {
                if (trip < 0) { nextIn -= dt * Mathf.Lerp(0.6f, 1.5f, k); if (nextIn <= 0) { trip = 0; Side = Random.value < 0.5f ? -1 : 1; Stumbles++; nextIn = Random.Range(2.6f, 5.5f); } }
            }
            else if (trip < 0) nextIn = Mathf.Max(nextIn, 1);
            if (trip >= 0) { trip += dt / 1.05f; if (trip >= 1) trip = -1; else Stumble = Mathf.Sin(Mathf.PI * Mathf.Pow(trip, 0.7f)) * Mathf.Lerp(0.55f, 1, k); }

            if (!seated && easy)
            {
                // Swaying over the feet: the feet stay where the clip puts them, everything above goes round.
                float roll = (Mathf.Sin(t * 0.95f) * 0.62f + Mathf.Sin(t * 1.75f + 1) * 0.38f) * 8.5f * k + Side * 11 * Stumble;
                float pitch = ((Mathf.Sin(t * 0.71f + 2) * 0.6f + Mathf.Sin(t * 1.37f) * 0.4f) * 5.5f + 2) * k + 7 * Stumble;
                Lean = roll;
                wasAt = root.localPosition; wasTurn = root.localRotation;
                Vector3 a = foot[0].position, b = foot[1].position; Quaternion ra = foot[0].rotation, rb = foot[1].rotation; var on = transform.position;
                root.RotateAround(on, fwd, -roll); root.RotateAround(on, right, pitch);
                root.position += Vector3.down * (0.022f * k + 0.075f * Stumble + 0.012f * h);
                // One foot goes out to catch them.
                if (Stumble > 0.01f) { var go = (right * Side * 0.17f + fwd * 0.10f) * Stumble + up * 0.07f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(trip * 2.2f)); if (Side < 0) a += go; else b += go; }
                GunHold.Reach(thigh[0], shin[0], foot[0], a, fwd - right * 0.15f); GunHold.Reach(thigh[1], shin[1], foot[1], b, fwd + right * 0.15f); foot[0].rotation = ra; foot[1].rotation = rb;
                setAt = root.localPosition; setTurn = root.localRotation; moved = true;
                // The top half comes back the other way, a beat late.
                float late = (Mathf.Sin(t * 0.95f - 0.6f) * 0.62f + Mathf.Sin(t * 1.75f + 0.3f) * 0.38f) * 8.5f * k;
                Turn(abdomen, fwd, late * 0.75f + Side * 5 * Stumble); Turn(abdomen, right, 4 * k + 17 * Stumble + 4 * h); Turn(torso, right, 5 * h);
                // Arms out like somebody on a log.
                for (int s = 0; s < 2; s++)
                {
                    float e = s == 0 ? -1 : 1; float loose = Mathf.PerlinNoise(t * 0.7f, 3 + s * 9);
                    Turn(upper[s], fwd, e * ((7 + 15 * loose) * k + 46 * Stumble)); Turn(upper[s], right, -(Mathf.Sin(t * 1.2f + s * 2.1f) * 9 * k + 20 * Stumble)); Turn(lower[s], right, -(14 * k * loose + 26 * Stumble));
                }
            }
            else if (seated) { Turn(abdomen, fwd, Mathf.Sin(t * 0.8f) * 6 * k); Turn(abdomen, right, -3 * h); }

            // A heavy head: it rolls after the body, and drops and comes back up.
            float loll = (Mathf.Sin(t * 0.8f + 0.7f) * 0.7f + Mathf.Sin(t * 1.9f) * 0.3f) * 15 * k + Mathf.Sin(t * 0.42f) * 9 * h, drop = (7 + 9 * Mathf.Max(0, Mathf.Sin(t * 0.53f))) * k + 14 * Stumble - (5 + 7 * Mathf.Sin(t * 0.31f)) * h;
            Turn(neck, fwd, loll * 0.45f); Turn(head, fwd, loll * 0.55f); Turn(neck, right, drop * 0.5f); Turn(head, right, drop * 0.5f);
        }

        /// Red eyes.
        void Red(float k)
        {
            if (Mathf.Abs(k - redShown) < 0.03f && redOn == body.Body || body.Body == null) return; redShown = k; redOn = body.Body;
            foreach (var r in body.Body.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].name.StartsWith("Real eye_")) { if (k < 0.02f) r.SetPropertyBlock(null, i); else { red ??= new MaterialPropertyBlock(); red.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(1, 0.55f, 0.52f), k) * m[i].GetColor("_BaseColor")); r.SetPropertyBlock(red, i); } }
            }
        }

        void OnDisable() { Undo(); if (body != null) { body.Lids = body.Grin = 0; } }
    }

    /// Runs before everybody else who poses the body, so each puts back what they themselves changed, last one first.
    [DefaultExecutionOrder(-20)]
    public class WobbleUndo : MonoBehaviour { internal Wobble Of; void Update() { if (Of != null) Of.Undo(); } }
}
