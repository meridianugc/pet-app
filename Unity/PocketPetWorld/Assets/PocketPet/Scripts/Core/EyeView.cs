using UnityEngine;

namespace PocketPet
{
    /// First person: the camera sits where your eyes are, the way you play unless you pick third person.
    /// It rides on the head of the real body, so crouching, jumping, climbing, sitting down and slopes all carry it,
    /// and looking down you see yourself.
    public partial class CameraRig
    {
        /// In first person by default; the view button or a pinch changes it. Remembered between sessions.
        public static bool FirstPerson
        {
            get => !Touring && PlayerPrefs.GetInt("camfp", 1) == 1;
            set => PlayerPrefs.SetInt("camfp", value ? 1 : 0);
        }
        /// The screenshot tours were filmed over the shoulder, and still are unless one asks for the eyes.
        public static bool Touring;

        /// The view's own clock keeps going while the game is paused. In a test tour, where frames take as long as they
        /// take, it goes by game time instead, so the view moves as it would on a phone.
        public static float Clock => Time.captureDeltaTime > 0 ? Time.time : Time.unscaledTime;
        static float Tick => Time.captureDeltaTime > 0 ? Time.deltaTime : Time.unscaledDeltaTime;

        /// The camera while it's at your eyes, null otherwise: what your hands hold is placed in front of it.
        public static Transform EyeCam { get; private set; }

        /// Set by Life every frame. Something you do with your whole body, or lying down: the view steps back so you see it.
        public bool StepBack;
        /// Set by Life every frame. The body goes its own way (walking to something you tapped, sitting down, riding
        /// an elevator): the view turns with it instead of steering it.
        public bool BodyLeads;
        /// Where the eyes rest while the hands are busy with something in front of you, in degrees down.
        public float? Glance;

        /// On a ladder you hang back from it on your arms, so you see the rungs and your hands.
        public Vector3 EyesBack;
        Vector3 eyesBack;

        bool PlayerView => Mode == View.Overview && FollowTarget != null && FollowTarget == Avatar.Player && Avatar.Player.gameObject.activeInHierarchy;
        bool EyesWanted => (FirstPerson || Glass) && !StepBack && PlayerView && Head() != null;
        /// Seeing through your own eyes right now.
        public bool Eyes => EyeCam != null && EyesWanted;
        /// No finger has turned the view for this long.
        public float LookedAgo => Clock - lookedAt;

        /// Looking through a scope on the gun: how strong it is, and that you see through it even from over the shoulder.
        public float Zoom = 1; public bool Glass;
        /// How far the crouch has your head down right now, in meters. The view follows it exactly; only the steps are smoothed.
        public float Down;

        /// What the crosshair is on with a gun out. Rising from behind something, or going down, keeps you looking at it:
        /// your eyes move half a meter, and without this the shot would go over their head.
        public Vector3? HoldOn;
        float downWas, eyeWas, standY, risingUntil;

        const float EyeFov = 60, EyeUp = 0.085f, EyeAhead = 0.115f;

        Avatar eyeBody;
        Transform eyeBound, eyeHead, stand;
        Vector3 headScale = Vector3.one, headOff, bodyLast;
        float bodyYawLast, followUntil, pinched = 1, pinchAt;
        bool wasEyes;

        readonly System.Collections.Generic.List<Renderer> hair = new System.Collections.Generic.List<Renderer>();

        /// Something else starts moving you: the view goes along from now on, however lately you looked around.
        public void LetBodyLead() => lookedAt = Mathf.Min(lookedAt, Clock - 5);

        /// Lying down, seen from beyond the feet.
        public bool Lying;
        /// Leaning out past a corner: how far to the right, in meters.
        public float LeanBy;

        Transform Head()
        {
            var me = Avatar.Player;
            if (me == null) return null;
            if (eyeBody == null || eyeBody.transform != me) eyeBody = me.GetComponent<Avatar>();
            if (eyeBody == null || eyeBody.Body == null) return null;
            if (eyeBound == eyeBody.Body && eyeHead != null)
            {
                if (vests != Vests.Changes) { vests = Vests.Changes; FindHair(); }
                return eyeHead;
            }
            eyeBound = eyeBody.Body; eyeHead = null; vests = Vests.Changes; FindHair();
            foreach (var t in eyeBound.GetComponentsInChildren<Transform>()) if (t.name == "Head") { eyeHead = t; headScale = t.localScale; break; }
            neckBone = eyeHead != null && eyeHead.parent != null && eyeHead.parent.name.ToLower().Contains("neck") ? eyeHead.parent : null; if (neckBone != null) neckScale = neckBone.localScale;
            return eyeHead;
        }

        int vests;
        void FindHair() { hair.Clear(); foreach (var r in eyeBound.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Hair")) hair.Add(r); }

        public void SetFirstPerson(bool on)
        {
            FirstPerson = on;
            pinched = 1;
            if (!on)
            {
                // Out to just behind your shoulder, not up to the old high view.
                ThirdPerson = CloseInside = true;
                ShoulderDistance = Indoors ? 2.7f : 3.1f; ShoulderPitch = Mathf.Clamp(ShoulderPitch, -20, 30);
                wasShoulder = true;
            }
            else { ShoulderPitch = Mathf.Clamp(ShoulderPitch, -30, 20); if (Avatar.Player != null && !Gun && !wasShoulder) Yaw = Avatar.Player.eulerAngles.y; }
        }

        /// Pinching out steps back behind you. It takes a real pinch, so two thumbs on the screen don't do it.
        void PinchEyes(float factor)
        {
            if (Clock - pinchAt > 0.4f) pinched = 1;
            pinchAt = Clock;
            pinched = Mathf.Max(1, pinched * factor);
            if (pinched > 1.45f) SetFirstPerson(false);
        }

        /// After the body has been posed for this frame, before the hands are.
        internal void EyesLate()
        {
            bool on = EyesWanted;
            if (neckBone != null && backHidden) neckBone.localScale = neckScale;     // the head hangs from it: read where that is first
            if (on) { ApplyEyes(false); Sway(); }
            else if (wasEyes) LeaveEyes();
            if (on && eyeHead != null) HideHead();
            BackHair(on && EyesBack != Vector3.zero);
            // Your neck too, down to the collar.
            if (backHidden && neckBone != null) neckBone.localScale = neckScale * 0.0001f;
        }

        /// Leaning back on a ladder puts your eyes behind your own shoulders, where long hair hangs: it's left out until you're off.
        readonly System.Collections.Generic.List<(Renderer r, int slot)> backHair = new System.Collections.Generic.List<(Renderer, int)>();
        Transform neckBone; Vector3 neckScale = Vector3.one;
        bool backHidden; static Texture2D noHair; static MaterialPropertyBlock noHairBlock;
        void BackHair(bool hide)
        {
            if (hide == backHidden) return;
            backHidden = hide;
            if (!hide) { foreach (var (r, slot) in backHair) if (r != null) r.SetPropertyBlock(null, slot); backHair.Clear(); return; }
            if (noHair == null) { noHair = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "No hair" }; noHair.SetPixel(0, 0, Color.clear); noHair.Apply(); }
            noHairBlock ??= new MaterialPropertyBlock(); noHairBlock.SetTexture("_BaseMap", noHair);
            foreach (var r in eyeBound.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].name.StartsWith("Real hair_")) { r.SetPropertyBlock(noHairBlock, i); backHair.Add((r, i)); }
            }
        }

        void LeaveEyes()
        {
            wasEyes = false; EyeCam = null; Through = 0;
            if (eyeHead != null) eyeHead.localScale = headScale;
            foreach (var r in hair) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (stand != null) stand.gameObject.SetActive(false);
        }

        /// Your own head would be all you see. It folds away, and a plain shape throws its shadow instead.
        void HideHead()
        {
            if (stand == null)
            {
                stand = Shapes.Ball(transform, Vector3.zero, 1, Shapes.Mat(Color.gray), "Head shadow").transform;
                stand.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            stand.gameObject.SetActive(true);
            stand.SetPositionAndRotation(eyeHead.position + Vector3.up * 0.08f + Quaternion.Euler(0, yawSmooth, 0) * Vector3.forward * 0.02f, Quaternion.Euler(0, yawSmooth, 0));
            stand.localScale = new Vector3(0.17f, 0.27f, 0.22f);
            eyeHead.localScale = headScale * 0.0001f;
            // Long hair hangs from the shoulders too: only its shadow stays.
            foreach (var r in hair) if (r != null && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        void ApplyEyes(bool snap)
        {
            var head = Head(); var me = Avatar.Player;
            if (head == null) return;
            float dt = Tick;
            if (!wasEyes) { snap = true; if (!wasShoulder) { Yaw = me.eulerAngles.y; ShoulderPitch = 0; } wasShoulder = true; bodyLast = me.position; bodyYawLast = me.eulerAngles.y; }
            // Through a door or out of a car: look the way you came out, unless somebody just said where to look.
            var moved = me.position - shoulderPivotLast; moved.y = 0;
            if (moved.sqrMagnitude > 36) { snap = true; if (!Gun || BodyLeads) Yaw = me.eulerAngles.y; ShoulderPitch = Mathf.Clamp(ShoulderPitch, -10, 10); }
            shoulderPivotLast = me.position;

            float turned = Mathf.Abs(Mathf.DeltaAngle(bodyYawLast, me.eulerAngles.y)); var went = me.position - bodyLast; went.y = 0;
            if (turned > 0.15f || went.magnitude > 0.3f * dt) followUntil = Clock + 0.6f;
            bodyLast = me.position; bodyYawLast = me.eulerAngles.y;
            if (BodyLeads && !Gun && LookedAgo > 1.2f && orbitFinger < 0 && !dragging)
            {
                if (Clock < followUntil) Yaw = Mathf.LerpAngle(Yaw, me.eulerAngles.y, 1 - Mathf.Exp(-dt * 6));
                if (Glance.HasValue) ShoulderPitch = Mathf.Lerp(ShoulderPitch, Glance.Value, 1 - Mathf.Exp(-dt * 4));
            }

            gunNow = Mathf.MoveTowards(gunNow, Gun ? 1 : 0, dt * 4);
            aimNow = Mathf.MoveTowards(aimNow, Gun ? Aim : 0, dt * 5.5f);
            dropNow = Gun ? Drop : 0; sideNow = Gun ? Side : 1;      // kept up for a switch to third person
            kick *= Mathf.Exp(-dt * 8);
            float k = snap ? 1 : 1 - Mathf.Exp(-dt * 38);            // your eyes answer your finger at once
            RoundTick(dt);
            yawSmooth = Mathf.LerpAngle(yawSmooth, Yaw + roundYaw, k);
            pitchSmooth = Mathf.Lerp(pitchSmooth, ShoulderPitch + roundPitch, k);

            // The head's place over your feet, with the bounce of every step mostly taken out.
            var at = Lifted(me); var off = head.position - at; off.y += Down;
            // Crouched, the body's own ups and downs reach your eyes less than they do standing.
            if (Down < 0.02f) standY = off.y; else if (Mathf.Abs(standY - off.y) < 0.2f) off.y = Mathf.Lerp(off.y, standY, 0.4f);
            if (snap || (off - headOff).sqrMagnitude > 2.5f) headOff = off;
            else
            {
                float fall = Mathf.Abs(off.y - headOff.y) > 0.16f ? 20 : Down > 0.2f ? 4 : 8;
                headOff.y = Mathf.Lerp(headOff.y, off.y, 1 - Mathf.Exp(-dt * fall));
                float flat = 1 - Mathf.Exp(-dt * 9);
                headOff.x = Mathf.Lerp(headOff.x, off.x, flat); headOff.z = Mathf.Lerp(headOff.z, off.z, flat);
            }
            var level = Quaternion.Euler(0, yawSmooth, 0);
            var neck = at + headOff + Vector3.down * Down;
            // Looking down leans the head out over the chest, so you see your own legs and feet.
            var position = neck + Vector3.up * EyeUp + level * Vector3.forward * (EyeAhead + 0.13f * Mathf.Clamp01(pitchSmooth / 70));
            eyesBack = Vector3.Lerp(eyesBack, EyesBack, snap ? 1 : 1 - Mathf.Exp(-dt * 7)); position += eyesBack;
            position += level * Vector3.right * LeanBy; position.y = Mathf.Max(position.y, at.y + 0.3f);
            position = EyeClip(me.position, position);
            if (Mathf.Abs(Down - downWas) > 0.0005f) risingUntil = Clock + 0.15f;
            downWas = Down;
            float rose = position.y - eyeWas; eyeWas = position.y;
            if (HoldOn.HasValue && !snap && Clock < risingUntil && Mathf.Abs(rose) < 0.3f)
            {
                var to = HoldOn.Value - position; float away = new Vector2(to.x, to.z).magnitude;
                if (away > 3)
                {
                    float turn = (Mathf.Atan2(to.y + rose, away) - Mathf.Atan2(to.y, away)) * Mathf.Rad2Deg;
                    ShoulderPitch += turn; pitchSmooth += turn;
                }
            }
            float aim = aimNow * aimNow * (3 - 2 * aimNow), fov = Mathf.Lerp(EyeFov, Zoom > 1 ? 2 * Mathf.Atan(Mathf.Tan(EyeFov * 0.5f * Mathf.Deg2Rad) / Zoom) * Mathf.Rad2Deg : 44, aim);
            EyeAim = aim; Through = Glass ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.92f, aim)) : 0;
            Cam.nearClipPlane = 0.04f;
            Cam.fieldOfView = snap ? fov : Mathf.MoveTowards(Cam.fieldOfView, fov, dt * (Zoom > 1 ? 220 : 90));
            Cam.transform.SetPositionAndRotation(position, Quaternion.Euler(pitchSmooth - kick.x, yawSmooth + kick.y, LeanBy * -26));
            shoulderPos = position; shoulderPivot = neck; distanceSmooth = 0.2f;     // so stepping back glides out from here
            Focus = focusSmooth = me.position;
            wasEyes = true; EyeCam = Cam.transform;
        }

        /// The eyes lean out ahead of the feet: never through a shop's wall.
        static Vector3 EyeClip(Vector3 me, Vector3 eye)
        {
            if (WarWalls(me)) return WarEyes(me, eye);
            if (!Town.RoomAt(me, out var r, out _) && !Workplace.RoomAt(me, out r, out _)) return eye;
            const float gap = 0.12f;
            if (r.width > gap * 3) eye.x = Mathf.Clamp(eye.x, r.xMin + gap, r.xMax - gap);
            if (r.height > gap * 3) eye.z = Mathf.Clamp(eye.z, r.yMin + gap, r.yMax - gap);
            return eye;
        }
    }

    /// Runs the first person view after the body is posed (GunPose 50, WoundPose 52) and before the hands (GunHold 55).
    [DefaultExecutionOrder(54)]
    public class EyeView : MonoBehaviour
    {
        public CameraRig Rig;
        void LateUpdate() { if (Rig != null) Rig.EyesLate(); }
    }
}
