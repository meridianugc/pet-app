using UnityEngine;

namespace PocketPet
{
    public enum Mood { Content, Fussy, Crying, Asleep, Giggling, Smiling, Feeding }

    /// The newborn: a soft round baby built from simple shapes, with breathing,
    /// blinking, wiggling arms and legs, a face that changes with its mood, and a diaper.
    public class NewbornPet : MonoBehaviour
    {
        public Mood Mood { get; private set; } = Mood.Content;
        public Transform Head => head;
        public Transform Mouth => mouthAnchor;
        public Transform Belly => belly;

        Transform body, head, belly, mouthAnchor;
        Transform eyeL, eyeR, lidL, lidR, armL, armR, legL, legR, antenna;
        Transform smile, frown, open, tearL, tearR, diaper, cheekL, cheekR;
        Material diaperMat;
        Color bodyColor;
        float blinkTimer = 2f, blink, wiggle, bounce, squash;
        Vector3 lookTarget;
        float giggleUntil, smileUntil, feedUntil;

        static readonly Color DiaperClean = Shapes.Hex("#FFFFFF");
        static readonly Color DiaperDirty = Shapes.Hex("#F2E3B3");

        public static NewbornPet Build(Transform parent, Color color)
        {
            var go = new GameObject("Newborn");
            go.transform.SetParent(parent, false);
            var pet = go.AddComponent<NewbornPet>();
            pet.bodyColor = color;
            pet.Construct();
            return pet;
        }

        void Construct()
        {
            var skin = Shapes.Mat(bodyColor, 0.55f);
            var skinDark = Shapes.Mat(bodyColor * 0.92f + new Color(0, 0, 0, 1) * 0.08f, 0.5f);
            var eyeWhite = Shapes.Mat(Color.white, 0.9f);
            var pupil = Shapes.Mat(Shapes.Hex("#2A1F3D"), 0.95f);
            var sparkle = Shapes.Glow(Color.white);
            var blush = Shapes.Mat(Shapes.Hex("#FF9BB3"), 0.2f);
            var line = Shapes.Mat(Shapes.Hex("#5B3A55"), 0.3f);
            var tear = Shapes.Glow(Shapes.Hex("#9FDBFF"));
            diaperMat = new Material(Shapes.Mat(DiaperClean, 0.15f));

            // The baby sits propped up on the mat, facing the camera.
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            belly = Shapes.Ball(body, new Vector3(0, 0.42f, 0), 0.78f, skin, "Belly", true).transform;
            belly.localScale = new Vector3(0.8f, 0.74f, 0.74f);
            diaper = Shapes.Ball(body, new Vector3(0, 0.24f, 0), 0.7f, diaperMat, "Diaper", true).transform;
            diaper.localScale = new Vector3(0.76f, 0.42f, 0.7f);
            Shapes.RoundedBox(diaper, new Vector3(0, 0.38f, 0.42f), new Vector3(0.25f, 0.12f, 0.05f), Shapes.Mat(Shapes.Hex("#BFE3FF"), 0.3f), "Tab");

            head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 1.08f, 0);
            Shapes.Ball(head, Vector3.zero, 1.0f, skin, "Face", true);
            // Little ears and a sprout antenna, like the grown-up pet.
            Shapes.Ball(head, new Vector3(-0.44f, 0.18f, 0), 0.28f, skinDark, "EarL");
            Shapes.Ball(head, new Vector3(0.44f, 0.18f, 0), 0.28f, skinDark, "EarR");
            antenna = new GameObject("Antenna").transform;
            antenna.SetParent(head, false);
            antenna.localPosition = new Vector3(0, 0.48f, 0);
            Shapes.Pill(antenna, new Vector3(0, 0.1f, 0), new Vector3(0.05f, 0.1f, 0.05f), skinDark, "Stalk");
            Shapes.Ball(antenna, new Vector3(0, 0.24f, 0), 0.13f, Shapes.Mat(Shapes.Hex("#FFD86B"), 0.7f), "Tip");

            eyeL = Eye(new Vector3(-0.19f, 0.06f, 0.42f), eyeWhite, pupil, sparkle);
            eyeR = Eye(new Vector3(0.19f, 0.06f, 0.42f), eyeWhite, pupil, sparkle);
            lidL = Shapes.Ball(head, new Vector3(-0.19f, 0.06f, 0.4f), 0.235f, skin, "LidL").transform;
            lidR = Shapes.Ball(head, new Vector3(0.19f, 0.06f, 0.4f), 0.235f, skin, "LidR").transform;

            cheekL = Shapes.Ball(head, new Vector3(-0.3f, -0.1f, 0.38f), 0.14f, blush, "CheekL").transform;
            cheekR = Shapes.Ball(head, new Vector3(0.3f, -0.1f, 0.38f), 0.14f, blush, "CheekR").transform;
            cheekL.localScale = cheekR.localScale = new Vector3(0.16f, 0.09f, 0.05f);

            mouthAnchor = new GameObject("Mouth").transform;
            mouthAnchor.SetParent(head, false);
            mouthAnchor.localPosition = new Vector3(0, -0.16f, 0.47f);
            smile = Shapes.Ball(mouthAnchor, Vector3.zero, 1, line, "Smile").transform;
            smile.localScale = new Vector3(0.14f, 0.05f, 0.03f);
            frown = Shapes.Ball(mouthAnchor, Vector3.zero, 1, line, "Frown").transform;
            frown.localScale = new Vector3(0.1f, 0.03f, 0.03f);
            open = Shapes.Ball(mouthAnchor, Vector3.zero, 1, Shapes.Mat(Shapes.Hex("#B8436A"), 0.4f), "Open").transform;
            open.localScale = new Vector3(0.12f, 0.12f, 0.03f);
            tearL = Shapes.Ball(head, new Vector3(-0.24f, -0.06f, 0.45f), 0.06f, tear, "TearL").transform;
            tearR = Shapes.Ball(head, new Vector3(0.24f, -0.06f, 0.45f), 0.06f, tear, "TearR").transform;

            armL = Limb(new Vector3(-0.36f, 0.55f, 0.08f), skin);
            armR = Limb(new Vector3(0.36f, 0.55f, 0.08f), skin);
            legL = Limb(new Vector3(-0.2f, 0.12f, 0.28f), skin, true);
            legR = Limb(new Vector3(0.2f, 0.12f, 0.28f), skin, true);

            transform.localScale = Vector3.one * 0.62f;
        }

        Transform Eye(Vector3 position, Material white, Material pupil, Material sparkle)
        {
            var eye = new GameObject("Eye").transform;
            eye.SetParent(head, false);
            eye.localPosition = position;
            var w = Shapes.Ball(eye, Vector3.zero, 0.22f, white, "White").transform;
            w.localScale = new Vector3(0.22f, 0.26f, 0.12f);
            var p = Shapes.Ball(eye, new Vector3(0, -0.01f, 0.04f), 0.16f, pupil, "Pupil").transform;
            p.localScale = new Vector3(0.16f, 0.2f, 0.08f);
            Shapes.Ball(eye, new Vector3(0.035f, 0.05f, 0.08f), 0.06f, sparkle, "Sparkle");
            Shapes.Ball(eye, new Vector3(-0.03f, -0.05f, 0.08f), 0.03f, sparkle, "Sparkle2");
            return eye;
        }

        Transform Limb(Vector3 position, Material skin, bool leg = false)
        {
            var pivot = new GameObject(leg ? "Leg" : "Arm").transform;
            pivot.SetParent(body, false);
            pivot.localPosition = position;
            var piece = Shapes.Pill(pivot, new Vector3(0, -0.1f, leg ? 0.05f : 0), new Vector3(0.17f, 0.14f, 0.17f), skin, "Limb").transform;
            Shapes.Ball(pivot, new Vector3(0, -0.22f, leg ? 0.08f : 0), 0.19f, skin, leg ? "Foot" : "Hand");
            return pivot;
        }

        public void SetMood(Mood mood) => Mood = mood;
        public void Giggle(float seconds = 1.6f) { giggleUntil = Time.time + seconds; bounce = 1; }
        public void Smile(float seconds = 2.5f) { smileUntil = Time.time + seconds; }
        public void Feeding(float seconds = 0.3f) { feedUntil = Time.time + seconds; }
        public void Squish() { squash = 1; }
        public void LookAt(Vector3 world) => lookTarget = world;
        public void SetDiaperDirty(float amount) => Shapes.SetColor(diaperMat, Color.Lerp(DiaperClean, DiaperDirty, Mathf.Clamp01(amount)));

        void Update()
        {
            float t = Time.time;
            Mood shown = Mood;
            if (Time.time < feedUntil) shown = Mood.Feeding;
            else if (Time.time < giggleUntil) shown = Mood.Giggling;
            else if (Time.time < smileUntil && Mood != Mood.Asleep) shown = Mood.Smiling;

            bool asleep = shown == Mood.Asleep;
            bool crying = shown == Mood.Crying;
            bool fussy = shown == Mood.Fussy;

            // Breathing: slow when asleep, quick little sobs when crying.
            float breathRate = asleep ? 1.4f : crying ? 7f : 2.6f;
            float breath = Mathf.Sin(t * breathRate) * (asleep ? 0.035f : 0.022f);
            bounce = Mathf.MoveTowards(bounce, 0, Time.deltaTime * 1.5f);
            squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 3f);
            float hop = shown == Mood.Giggling ? Mathf.Abs(Mathf.Sin(t * 14f)) * 0.06f : 0;
            float sq = Mathf.Sin(squash * Mathf.PI) * 0.12f;
            body.localScale = new Vector3(1 + breath + sq, 1 - breath * 0.5f - sq, 1 + breath + sq);
            body.localPosition = new Vector3(0, hop, 0);

            // Head tilts toward whatever it is looking at, and droops when asleep.
            Vector3 local = transform.InverseTransformPoint(lookTarget == Vector3.zero ? head.position + transform.forward : lookTarget) - head.localPosition;
            float yaw = asleep ? 0 : Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.2f, local.z)) * Mathf.Rad2Deg, -30, 30);
            float pitch = asleep ? 14f : Mathf.Clamp(-local.y * 12f, -12, 12);
            float roll = asleep ? 10f : crying ? Mathf.Sin(t * 9f) * 6f : Mathf.Sin(t * 0.9f) * 4f;
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(pitch, yaw, roll), Time.deltaTime * 6f);
            antenna.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 8f, 0, Mathf.Sin(t * 2.3f) * 12f + roll);

            // Blinking, or closed eyes while asleep and while giggling hard.
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0) { blink = 1; blinkTimer = Random.Range(2.2f, 5f); }
            blink = Mathf.MoveTowards(blink, 0, Time.deltaTime * 7f);
            float closed = asleep || crying ? 1 : shown == Mood.Giggling ? 0.8f : Mathf.Sin(blink * Mathf.PI);
            SetLid(lidL, closed);
            SetLid(lidR, closed);

            // Mouth shapes for each mood.
            bool happy = shown == Mood.Smiling || shown == Mood.Giggling || (shown == Mood.Content && Mood != Mood.Fussy);
            smile.gameObject.SetActive(happy && shown != Mood.Giggling);
            frown.gameObject.SetActive(fussy || asleep);
            open.gameObject.SetActive(crying || shown == Mood.Giggling || shown == Mood.Feeding);
            if (crying) open.localScale = new Vector3(0.14f, 0.1f + Mathf.Abs(Mathf.Sin(t * 7f)) * 0.07f, 0.03f);
            else if (shown == Mood.Feeding) open.localScale = new Vector3(0.07f, 0.07f + Mathf.Sin(t * 10f) * 0.02f, 0.03f);
            else open.localScale = new Vector3(0.13f, 0.1f, 0.03f);
            frown.localScale = asleep ? new Vector3(0.06f, 0.025f, 0.03f) : new Vector3(0.1f, 0.03f, 0.03f);
            tearL.gameObject.SetActive(crying);
            tearR.gameObject.SetActive(crying);
            if (crying)
            {
                float drop = (t * 0.6f) % 1f;
                tearL.localPosition = new Vector3(-0.26f, -0.04f - drop * 0.3f, 0.44f);
                tearR.localPosition = new Vector3(0.26f, -0.04f - ((drop + 0.5f) % 1f) * 0.3f, 0.44f);
            }
            float blushAmount = happy ? 1.15f : 0.85f;
            cheekL.localScale = cheekR.localScale = new Vector3(0.16f, 0.09f, 0.05f) * blushAmount;

            // Arms and legs: lazy kicks when content, flailing when crying, still when asleep.
            float energy = asleep ? 0.05f : crying ? 1f : fussy ? 0.6f : shown == Mood.Giggling ? 1.2f : 0.35f;
            float speed = crying ? 9f : shown == Mood.Giggling ? 12f : 2.2f;
            wiggle += Time.deltaTime * speed;
            armL.localRotation = Quaternion.Euler(-10 + Mathf.Sin(wiggle) * 25 * energy, 0, -35 - Mathf.Sin(wiggle * 1.3f) * 30 * energy);
            armR.localRotation = Quaternion.Euler(-10 + Mathf.Sin(wiggle + 1.7f) * 25 * energy, 0, 35 + Mathf.Sin(wiggle * 1.1f + 0.5f) * 30 * energy);
            legL.localRotation = Quaternion.Euler(-70 + Mathf.Sin(wiggle * 0.9f) * 22 * energy, 0, -8);
            legR.localRotation = Quaternion.Euler(-70 + Mathf.Sin(wiggle * 0.9f + 2.4f) * 22 * energy, 0, 8);
        }

        static void SetLid(Transform lid, float closed)
        {
            // The lid is a skin-colored ball that slides down over the eye.
            lid.localScale = new Vector3(0.235f, Mathf.Lerp(0.02f, 0.27f, closed), 0.14f);
            lid.localPosition = new Vector3(lid.localPosition.x, 0.06f + (1 - closed) * 0.12f, 0.43f);
        }
    }
}
