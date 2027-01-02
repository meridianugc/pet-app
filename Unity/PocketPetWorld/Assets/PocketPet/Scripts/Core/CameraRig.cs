using UnityEngine;

namespace PocketPet
{
    /// A dollhouse camera: drag with one finger to slide around the house, pinch to zoom,
    /// twist with two fingers to turn. It glides smoothly and can follow the pet.
    public partial class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Vector3 Focus;
        public float Yaw = 35, Pitch = 55, Distance = 19f;
        public Transform FollowTarget;
        public enum View { Overview, Behind, Eyes, Chase, Scope }   // Scope: someone else (the sniper scope) drives the camera
        public View Mode = View.Overview;
        public Transform Walker;               // who the close views follow
        public float WalkerHeight = 1.7f;
        public int IgnoreFinger = -99;         // the finger on the joystick
        public float LookPitch = 14;
        public Rect Bounds = new Rect(-10, -20, 46, 38);

        Vector3 focusSmooth;
        float yawSmooth, pitchSmooth, distanceSmooth;
        Vector2 lastSingle;
        float lastPinch, lastTwist;
        bool dragging;
        public bool Dragged { get; private set; }
        Vector2 downAt;

        const float MinDistance = 3.2f;
        /// Outdoors you can swipe down far enough to tilt the camera up and look at the sky,
        /// the towers and the overpasses; inside rooms it stays above the walls.
        public bool Outdoors => Bounds.width > 200;
        float MinPitch => Outdoors ? -28 : 18;
        float MaxDistance => MaxDistanceOverride > 0 ? MaxDistanceOverride : 30f;
        public float MaxDistanceOverride;

        public static CameraRig Build(Transform parent, Vector3 focus)
        {
            var go = new GameObject("CameraRig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            rig.Focus = rig.focusSmooth = focus;
            rig.yawSmooth = rig.Yaw;
            rig.pitchSmooth = rig.Pitch;
            rig.distanceSmooth = rig.Distance;
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(go.transform, false);
            camGo.tag = "MainCamera";
            rig.Cam = camGo.AddComponent<Camera>();
            rig.Cam.fieldOfView = 42;
            rig.Cam.nearClipPlane = 0.3f;
            rig.Cam.farClipPlane = Reach.Far;
            rig.Cam.clearFlags = CameraClearFlags.SolidColor;
            rig.Cam.backgroundColor = Shapes.Hex("#BFE3F5");
            camGo.AddComponent<AudioListener>();
            rig.Apply(true);
            go.AddComponent<EyeView>().Rig = rig;
            return rig;
        }

        /// Handles drag, pinch and twist. Returns true while the gesture is a camera move,
        /// so taps are only treated as taps when the finger barely moved.
        /// Old behavior: one finger slides the camera over the map. Off: it orbits around you.
        public bool PanOnDrag;

        public void HandleGestures(bool overUi)
        {
            Dragged = false;
            if (Mode == View.Scope) return;
            if (Mode != View.Overview) { HandleLook(); return; }
            if (Gun) { dragging = false; orbitFinger = -1; HandleGun(overUi); return; }
            if (IgnoreFinger != -99) { dragging = false; HandleOrbit(); return; }   // a thumb is on the walk stick: another finger looks around
            orbitFinger = -1;
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                float pinch = Vector2.Distance(a.position, b.position);
                float twist = Mathf.Atan2(b.position.y - a.position.y, b.position.x - a.position.x) * Mathf.Rad2Deg;
                if (b.phase == TouchPhase.Began || a.phase == TouchPhase.Began) { lastPinch = pinch; lastTwist = twist; }
                ZoomBy(lastPinch / Mathf.Max(pinch, 1));
                Yaw += Mathf.DeltaAngle(lastTwist, twist);
                lastPinch = pinch;
                lastTwist = twist;
                dragging = false;
                Dragged = true;
                if (PanOnDrag) FollowTarget = null;   // zoom and twist stay centered on you
                return;
            }
            bool down, held, up;
            Vector2 position;
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                position = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !down && !up;
            }
            else
            {
                position = Input.mousePosition;
                down = Input.GetMouseButtonDown(0);
                up = Input.GetMouseButtonUp(0);
                held = Input.GetMouseButton(0) && !down;
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.01f) ZoomBy(1 - wheel * 0.1f);
            }
            if (down && !overUi) { dragging = true; lastSingle = downAt = position; }
            if (held && dragging)
            {
                Vector2 delta = position - lastSingle;
                lastSingle = position;
                if ((position - downAt).magnitude > Screen.dpi * 0.08f + 6)
                {
                    Dragged = true;
                    if (PanOnDrag)
                    {
                        FollowTarget = null;
                        float metersPerPixel = Distance * 1.2f / Screen.height;
                        var right = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
                        var forward = Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
                        Focus -= (right * delta.x + forward * delta.y) * metersPerPixel;
                        Focus.x = Mathf.Clamp(Focus.x, Bounds.xMin, Bounds.xMax);
                        Focus.z = Mathf.Clamp(Focus.z, Bounds.yMin, Bounds.yMax);
                    }
                    else
                    {
                        // Swipe turns the camera around you (and tilts it), staying on you.
                        float scale = 1080f / Mathf.Max(Screen.height, 1);
                        Yaw += delta.x * 0.25f * scale;
                        TiltBy(-delta.y * 0.12f * scale);
                        lookedAt = Clock;
                    }
                }
            }
            if (up)
            {
                Dragged = dragging && (position - downAt).magnitude > Screen.dpi * 0.08f + 6;
                dragging = false;
            }
        }

        // ---------- With a gun out ----------

        /// A gun is out: the view stays over your shoulder, any finger off the stick turns it, and it never drifts
        /// round behind you by itself. All of these are set by Life every frame.
        public bool Gun;
        public float Aim;                     // 1 while you're aiming down the barrel: closer in, zoomed a little
        public float Drop;                    // meters lower (crouched)
        public float Side = 1;                // which shoulder: 1 right, -1 left
        public float LookScale = 1;           // under 1 while the crosshair is over somebody
        float aimNow, dropNow, sideNow = 1, gunNow;
        Vector2 kick;                         // degrees up and to the side, from the gun's kick
        int gunFinger = -1;
        Vector2 gunLast;

        /// Your head turns, you don't: where you're going stays where it was, and the view comes back when you let go.
        public bool LookRound;
        float roundYaw, roundPitch;
        void RoundTick(float dt) { if (!LookRound) { roundYaw = Mathf.Lerp(roundYaw, 0, 1 - Mathf.Exp(-dt * 14)); roundPitch = Mathf.Lerp(roundPitch, 0, 1 - Mathf.Exp(-dt * 14)); } }

        /// Turns the view by a finger's move, in pixels.
        public void LookBy(Vector2 d)
        {
            float scale = 1080f / Mathf.Max(Screen.height, 1) * Mathf.Lerp(1, 0.55f / Mathf.Pow(Zoom, 0.85f), aimNow) * LookScale;
            if (LookRound) { roundYaw = Mathf.Clamp(roundYaw + d.x * 0.25f * scale, Eyes ? -115 : -178, Eyes ? 115 : 178); roundPitch = Mathf.Clamp(roundPitch - d.y * 0.16f * scale, -45, 45); lookedAt = Clock; return; }
            Yaw += d.x * 0.25f * scale;
            TiltBy(-d.y * 0.16f * scale);
            if (d.sqrMagnitude > 0.5f) lookedAt = Clock;
        }

        /// Moves everything the camera remembers along with you, so a road can go on somewhere else without a blink.
        public void Carry(Vector3 by)
        {
            Focus += by; focusSmooth += by; shoulderPos += by; shoulderPivot += by; shoulderPivotLast += by; carLast += by;
            Cam.transform.position += by;
        }

        /// The floor you stand on carries you along, and round its bends.
        public void CarryBy(Vector3 by, float yaw, Vector3 round)
        {
            Carry(by); var turn = Quaternion.Euler(0, yaw, 0); bodyLast += by; bodyYawLast += yaw; Yaw += yaw; yawSmooth += yaw; headOff = turn * headOff;
            shoulderPos = round + turn * (shoulderPos - round); shoulderPivot = round + turn * (shoulderPivot - round);
        }
        /// Inside something that moves: keeps a camera behind your shoulder within its walls.
        public static System.Func<Vector3, Vector3, Vector3> Cabin;

        /// The gun jumps: most of it settles back by itself, the rest you pull down again.
        public void KickBy(float up, float side) { kick += new Vector2(up, side) * 0.65f; ShoulderPitch = Mathf.Max(Eyes ? -78 : -35, ShoulderPitch - up * 0.35f); Yaw += side * 0.35f; }

        void HandleGun(bool overUi)
        {
            if (Input.touchCount == 0)
            {
                Vector2 p = Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) { gunFinger = overUi ? -1 : 0; gunLast = downAt = p; }
                if (Input.GetMouseButton(0) && gunFinger == 0) { LookBy(p - gunLast); gunLast = p; Dragged = (p - downAt).magnitude > 12; }
                else gunFinger = -1;
                return;
            }
            if (gunFinger == IgnoreFinger) gunFinger = -1;
            bool seen = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId == IgnoreFinger) continue;
                if (gunFinger < 0 && t.phase == TouchPhase.Began)
                {
                    var es = UnityEngine.EventSystems.EventSystem.current;
                    if (es != null && es.IsPointerOverGameObject(t.fingerId)) continue;      // Fire and Aim turn the view themselves
                    gunFinger = t.fingerId; gunLast = downAt = t.position;
                }
                if (t.fingerId != gunFinger) continue;
                seen = true;
                LookBy(t.position - gunLast); gunLast = t.position;
                if ((t.position - downAt).magnitude > 12) Dragged = true;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) gunFinger = -1;
            }
            if (!seen) gunFinger = -1;
        }

        int orbitFinger = -1;
        Vector2 orbitLast;

        /// While you walk with the stick, a second finger dragged anywhere turns the camera
        /// around you (sideways) and tilts it (up and down).
        void HandleOrbit()
        {
            bool seen = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId == IgnoreFinger) continue;
                if (orbitFinger < 0 && (t.phase == TouchPhase.Began || t.phase == TouchPhase.Moved))
                {
                    if (t.phase == TouchPhase.Began && UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t.fingerId)) continue;
                    orbitFinger = t.fingerId; orbitLast = t.position;
                }
                if (t.fingerId != orbitFinger) continue;
                seen = true;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { orbitFinger = -1; continue; }
                var d = t.position - orbitLast;
                orbitLast = t.position;
                float scale = 1080f / Mathf.Max(Screen.height, 1);
                Yaw += d.x * 0.25f * scale;
                TiltBy(-d.y * 0.12f * scale);
                if (d.sqrMagnitude > 0.5f) { Dragged = true; lookedAt = Clock; }
            }
            if (!seen) orbitFinger = -1;
        }

        int lookFinger = -1;
        Vector2 lookLast;

        /// In the close views, a finger dragged anywhere but the joystick turns the camera.
        void HandleLook()
        {
            // A look finger that's gone (lifted without an Ended event) lets the camera recenter.
            if (lookFinger >= 0) { bool alive = false; for (int i = 0; i < Input.touchCount; i++) if (Input.GetTouch(i).fingerId == lookFinger) alive = true; if (!alive) lookFinger = -1; }
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId == IgnoreFinger) continue;
                if (t.phase == TouchPhase.Began && lookFinger < 0)
                {
                    if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t.fingerId)) continue;
                    lookFinger = t.fingerId; lookLast = t.position; downAt = t.position; continue;
                }
                if (t.fingerId != lookFinger) continue;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { lookFinger = -1; Dragged = (t.position - downAt).magnitude > 12; continue; }
                var d = t.position - lookLast;
                lookLast = t.position;
                Yaw += d.x * 0.22f;
                LookPitch = Mathf.Clamp(LookPitch - d.y * 0.12f, Mode == View.Chase ? -32 : -40, 50);
                if ((t.position - downAt).magnitude > 12) Dragged = true;
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0) && Mode != View.Chase)
            {
                // Editor: drag with the mouse to look around.
                Yaw += Input.GetAxis("Mouse X") * 3;
            }
        }

        public bool IsTap(Vector2 position) => (position - downAt).magnitude <= Screen.dpi * 0.08f + 6;

        public void LookAt(Vector3 point, float distance = -1)
        {
            Focus = point;
            if (distance > 0) Distance = distance;
        }

        /// 0..1 from drinks: the view sways and rolls a little.
        public static float Woozy;
        /// 0..1 from the bong: the view floats, slowly. Reel: a stumble, seen from inside (-1 left, 1 right); it wears off by itself.
        public static float High, Reel;

        void LateUpdate()
        {
            using var part = FrameParts.In("camera");
            if (Mode == View.Scope) return;
            Apply(false);
            if (!EyesWanted) Sway();
        }

        void Sway()
        {
            if (Woozy > 0.001f)
            {
                float t = Time.time, a = Woozy;
                Cam.transform.rotation *= Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2.3f * a, Mathf.Sin(t * 0.73f + 1f) * 3.2f * a, (Mathf.Sin(t * 0.57f) * 0.7f + Mathf.Sin(t * 1.9f) * 0.3f) * 8f * a);
            }
            if (High > 0.001f) { float t = Time.time, h = High; Cam.transform.rotation *= Quaternion.Euler(Mathf.Sin(t * 0.37f) * 1.7f * h, Mathf.Sin(t * 0.26f + 2) * 2.2f * h, Mathf.Sin(t * 0.21f) * 2.6f * h); Cam.transform.position += Vector3.up * Mathf.Sin(t * 0.5f) * 0.022f * h; }
            if (Reel != 0) { Cam.transform.rotation *= Quaternion.Euler(Mathf.Abs(Reel) * 9, Reel * 4, -Reel * 15); Reel = Mathf.Abs(Reel) < 0.01f ? 0 : Reel * Mathf.Exp(-Tick * 3.2f); }
        }

        void Apply(bool snap)
        {
            if (Mode == View.Scope) return;
            if (Mode == View.Chase && Walker != null) { ApplyChase(snap); return; }
            if (Cam.fieldOfView != 42) Cam.fieldOfView = snap ? 42 : Mathf.MoveTowards(Cam.fieldOfView, 42, Tick * 30);
            if (Mode != View.Overview && Walker != null) { ApplyClose(snap); return; }
            if (EyesWanted) { if (snap) ApplyEyes(true); return; }      // otherwise EyeView does it, once the body has moved
            if (Shoulder) { ApplyShoulder(snap); return; }
            wasShoulder = false;
            if (Cam.nearClipPlane < 0.3f) Cam.nearClipPlane = 0.3f;
            if (FollowTarget != null) Focus = Vector3.Lerp(Focus, Lifted(FollowTarget), Time.deltaTime * 4f);
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 8);
            focusSmooth = Vector3.Lerp(focusSmooth, Focus, k);
            yawSmooth = Mathf.LerpAngle(yawSmooth, Yaw, k);
            pitchSmooth = Mathf.Lerp(pitchSmooth, Pitch, k);
            distanceSmooth = Mathf.Lerp(distanceSmooth, Distance, k);
            // Zoomed in, the camera tilts a little lower for a more personal angle.
            float zoomTilt = Mathf.InverseLerp(MaxDistance, MinDistance, distanceSmooth) * 10;
            float pitchNow = pitchSmooth - zoomTilt;
            var rotation = Quaternion.Euler(pitchNow, yawSmooth, 0);
            // Tilted low, the camera drops to just above the ground behind you and looks up.
            float low = Mathf.InverseLerp(18, -20, pitchNow);
            var position = focusSmooth + Vector3.up * (0.4f + low * 1.2f) - rotation * Vector3.forward * distanceSmooth;
            if (low > 0 && !Below)
            {
                float floor = Bare(position.x, position.z) + 0.45f;
                if (position.y < floor) position.y = floor;
            }
            if (Bounds.width > 200 && FollowTarget != null && Town.I != null) position = OutOfTowers(focusSmooth, position);
            Cam.transform.position = AboveMountain(position);
            Cam.transform.rotation = rotation;
        }

        /// How much higher to look while you go over something tall.
        public float Raise;

        /// Where a walker really is: out on the dunes and up in the mountains the walker stays at
        /// y 0 and only its body is lifted onto the ground, so the camera lifts with it.
        public static Vector3 Lifted(Transform t)
        {
            var p = t.position;
            if (!Rooftops.Aloft && p.y < 0.05f && !Vessel.Seated && (Vessel.Here != null || p.x < Mtn.East || Dunes.OnSand(p) || Manor.In(p) || p.z < -5000 || ParkingGarage.At(p) != null || AirHouse.At(p) != null || Hall.At(p) || WarCity.Low(p, out _) || Basement.Here != null) && t.GetComponent<SandFeet>() != null) p.y += SandFeet.Ground(p);
            return p;
        }

        /// Riding through the inside of a mountain (the salt mine).
        public static bool Below;

        /// Up in the mountains, never let the camera sink into a hillside.
        /// The bare ground there. Abroad it can lie far below the sea at home (an old port under a cliff).
        static float Bare(float x, float z) => z < -5000 ? Abroad.H(x, z) : Dunes.H(x, z);
        static Vector3 AboveMountain(Vector3 p)
        {
            if (Basement.Here != null || Below || Lab.Down || Vessel.Here != null) return p;        // down there the hillside is overhead
            if (p.z < -5000) { if (Abroad.TunnelAt(p, 2) != null) return p; float g = Abroad.H(p.x, p.z) + 1.2f; if (p.y < g) p.y = g; return p; }
            if (p.x >= Mtn.East || !Mtn.In(p.x, p.z) || Mtn.InTube(p)) return p;
            float floor = Mtn.Grid(p.x, p.z) + 1.2f;
            if (p.y < floor) p.y = floor;
            return p;
        }

        /// On foot outside: if the camera would end up inside a tall building (a tower downtown),
        /// slide it in toward you until it's just in front of the wall.
        static Vector3 OutOfTowers(Vector3 focus, Vector3 cam)
        {
            bool Inside(Vector3 p)
            {
                foreach (var (foot, top) in Town.I.Roofs)
                    if (top > 9 && Basement.Here == null && p.y < top + 0.5f && p.x > foot.xMin - 0.6f && p.x < foot.xMax + 0.6f && p.z > foot.yMin - 0.6f && p.z < foot.yMax + 0.6f) return true;
                return false;
            }
            if (!Inside(cam)) return cam;
            const int steps = 30;
            for (int i = 1; i <= steps; i++)
                if (Inside(Vector3.Lerp(focus, cam, i / (float)steps))) return Vector3.Lerp(focus, cam, Mathf.Max(0.08f, (i - 1) / (float)steps));
            return cam;
        }

        // ---------- Third person (on foot outside): over the right shoulder, like a street game ----------

        /// On foot outdoors the camera sits just behind you, over your shoulder. Pinch out past the limit
        /// for the old high view; pinch back in to return. Remembered between sessions.
        /// How far into aiming the view is, 0 to 1.
        public static float EyeAim { get; private set; }
        /// How much of the picture is the scope's, 0 to 1.
        public static float Through { get; private set; }
        public static bool ThirdPerson
        {
            get => PlayerPrefs.GetInt("cam3p", 1) == 1;
            set { PlayerPrefs.SetInt("cam3p", value ? 1 : 0); }
        }
        public bool Shoulder => (Gun || EyesWanted || Cave != null || StepBack && FirstPerson || (Indoors ? CloseInside : (ThirdPerson || InRoom || ParkingGarage.OnFoot || Hall.In != null) && (Outdoors || Hall.In != null))) && Mode == View.Overview && FollowTarget != null && Avatar.Player != null && FollowTarget == Avatar.Player && Avatar.Player.gameObject.activeInHierarchy;
        /// Inside a shop that's open to the street: always the close camera, and it stays in the room.
        static bool InRoom => Avatar.Player != null && (Town.RoomAt(Avatar.Player.position, out _, out _) || AirHouse.At(Avatar.Player.position) != null);
        /// Inside a workplace, shop or home: over your shoulder at eye level, or pinched all the way out,
        /// the high view with the ceiling and the near walls off. Remembered between sessions.
        public static bool CloseInside
        {
            get => PlayerPrefs.GetInt("camroom", 1) == 1;
            set { PlayerPrefs.SetInt("camroom", value ? 1 : 0); }
        }
        static bool Indoors => Avatar.Player != null && Workplace.RoomAt(Avatar.Player.position, out _, out _);

        /// Just walked in: stand behind you at the door, looking this way into the room.
        public void EnterRoom(float yaw)
        {
            if (!FirstPerson && Cave == null && (!Indoors || !CloseInside) || Mode != View.Overview) return;
            FollowTarget = Avatar.Player; ShoulderDistance = Mathf.Min(ShoulderDistance, 2.7f); ShoulderPitch = 8;
            ShoulderFrom(yaw); Snap();
        }
        public float ShoulderDistance = 3.1f, ShoulderPitch = 8f;
        const float ShoulderMin = 1.7f, ShoulderMax = 5.2f;
        float lookedAt = -10;
        bool wasShoulder;
        Vector3 shoulderPos, shoulderPivot;

        void ZoomBy(float factor)
        {
            if (EyesWanted) { PinchEyes(factor); return; }
            if (Shoulder)
            {
                ShoulderDistance *= factor; if (Cave != null) ShoulderDistance = Mathf.Min(ShoulderDistance, ShoulderMax);      // no high view through solid rock
                if (ShoulderDistance > ShoulderMax + 0.6f)
                {
                    // Pinched all the way out: back to the high view.
                    if (Indoors) { CloseInside = false; Distance = 15; Pitch = 46; ShoulderDistance = 2.7f; return; }
                    ThirdPerson = false; Distance = 11; Pitch = 42; ShoulderDistance = ShoulderMax;
                    return;
                }
                // Pinched all the way in: through your own eyes.
                if (ShoulderDistance < ShoulderMin - 0.3f && PlayerView) { ShoulderDistance = 2.7f; SetFirstPerson(true); return; }
                ShoulderDistance = Mathf.Clamp(ShoulderDistance, ShoulderMin - 0.35f, ShoulderMax + 0.6f);
                return;
            }
            Distance *= factor;
            if (Indoors && !CloseInside && Distance < MinDistance - 0.8f)
            {
                CloseInside = true; ShoulderDistance = 2.7f; ShoulderPitch = 8; FollowTarget = Avatar.Player;
                Yaw = Avatar.Player.eulerAngles.y;
            }
            if (Outdoors && FollowTarget != null && FollowTarget == Avatar.Player && Distance < MinDistance - 0.8f && !ThirdPerson)
            {
                ThirdPerson = true; ShoulderDistance = 3.1f; ShoulderPitch = 8;
                Yaw = Avatar.Player.eulerAngles.y;
            }
            Distance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
        }

        void TiltBy(float d)
        {
            if (Eyes) { ShoulderPitch = Mathf.Clamp(ShoulderPitch + d * 1.5f, -78, 78); return; }
            if (Shoulder) { ShoulderPitch = Mathf.Clamp(ShoulderPitch + d, -35, 62); return; }
            Pitch = Mathf.Clamp(Pitch + d, MinPitch, 75);
        }

        /// Start the over-the-shoulder view looking this way, instead of the way you happen to face.
        public void ShoulderFrom(float yaw) { Yaw = yaw; wasShoulder = true; lookedAt = Clock + 0.6f; shoulderPivotLast = Avatar.Player.position; }

        void ApplyShoulder(bool snap)
        {
            float dt = Tick;
            var me = Avatar.Player;
            if (!wasShoulder) { snap = snap || true; Yaw = me.eulerAngles.y; wasShoulder = true; }
            // Walking: the camera drifts round behind you (a moment after you stop dragging to look).
            var moved = me.position - shoulderPivotLast; moved.y = 0;
            float speed = dt > 0 ? moved.magnitude / Mathf.Max(dt, 1e-4f) : 0;
            shoulderPivotLast = me.position;
            if (!Gun && speed > 0.4f && speed < 20 && Clock - lookedAt > 0.8f && orbitFinger < 0 && !dragging)
            {
                float behind = Mathf.DeltaAngle(Yaw, me.eulerAngles.y);
                if (Mathf.Abs(behind) < 150) Yaw += behind * Mathf.Clamp01(dt * (0.9f + speed * 0.25f));
            }
            gunNow = Mathf.MoveTowards(gunNow, Gun ? 1 : 0, dt * 4);
            aimNow = Mathf.MoveTowards(aimNow, Gun ? Aim : 0, dt * 5.5f);
            dropNow = Mathf.Lerp(dropNow, Gun ? Drop : 0, 1 - Mathf.Exp(-dt * 9));
            sideNow = Mathf.MoveTowards(sideNow, Gun ? Side : 1, dt * 5);
            kick *= Mathf.Exp(-dt * 8);
            float aim = aimNow * aimNow * (3 - 2 * aimNow);
            float k = snap ? 1 : 1 - Mathf.Exp(-dt * Mathf.Lerp(12, 34, gunNow));      // aiming answers your finger at once
            RoundTick(dt);
            yawSmooth = Mathf.LerpAngle(yawSmooth, Yaw + roundYaw, k);
            pitchSmooth = Mathf.Lerp(pitchSmooth, ShoulderPitch + roundPitch, k);
            distanceSmooth = Mathf.Lerp(distanceSmooth, Mathf.Lerp(Mathf.Lerp(ShoulderDistance, Mathf.Min(ShoulderDistance, 2.6f), gunNow), 1.35f, aim), k);
            float h = Avatar.RealHeight;
            var pivot = Lifted(me) + Vector3.up * (h * 0.9f - dropNow + Raise);
            if (StepBack && Lying) pivot = Lifted(me) + Vector3.up * 0.75f - me.forward * 0.9f;
            shoulderPivot = snap ? pivot : Vector3.Lerp(shoulderPivot, pivot, 1 - Mathf.Exp(-dt * 18));
            var rotation = Quaternion.Euler(pitchSmooth - kick.x, yawSmooth + kick.y, 0);
            var right = Quaternion.Euler(0, yawSmooth, 0) * Vector3.right;
            float side = Mathf.Lerp(0.42f, 0.2f, Mathf.InverseLerp(ShoulderMin, ShoulderMax, distanceSmooth));
            side = Mathf.Lerp(Mathf.Lerp(side, 0.5f, gunNow), 0.6f, aim) * sideNow;
            var look = shoulderPivot + right * side;
            var position = look - rotation * Vector3.forward * distanceSmooth;
            // Never inside a wall, a tower or the ground.
            if (Town.I != null) position = OutOfTowers(look, position);
            position = WallClip(look, position);
            position = StayInRoom(me.position, look, position);
            if (Cabin != null) position = Cabin(look, position);
            float floor = Bare(position.x, position.z) + 0.35f;
            if (position.y < floor && Basement.Here == null && !Below && !Lab.Down && Vessel.Here == null) position.y = floor;
            if (Town.I != null && Town.I.Spans.Count > 0)
            {
                // Walking under a freeway: stay below the deck.
                float deck = Town.I.DeckAbove(position.x, position.z, me.position.y + 2.2f, 1.5f);
                if (deck < 9999 && position.y > deck - 0.8f) position.y = Mathf.Max(me.position.y + 1.0f, deck - 0.8f);
            }
            if (Vessel.Here != null) position = Vessel.Here.CameraFit(shoulderPivot, position);
            else if (ParkingGarage.RideY < 0) position = FrontGarage.CameraFit(Lifted(me), ParkingGarage.CameraFit(Lifted(me), position));
            bool war = Cave == null && WarWalls(me.position); if (war) WarView(me.position, h, ref look, ref position);
            if (Hall.At(me.position)) position = Hall.CameraFit(look, position);
            else if (Basement.Here == null) position = AirHouse.CameraFit(Lifted(me), look, position);
            Cam.nearClipPlane = 0.08f;
            float fov = Mathf.Lerp(55, 42, aim);
            if (Cam.fieldOfView != fov) Cam.fieldOfView = snap ? fov : Mathf.MoveTowards(Cam.fieldOfView, fov, dt * 90);
            shoulderPos = snap ? position : Vector3.Lerp(shoulderPos, position, 1 - Mathf.Exp(-dt * Mathf.Lerp(16, 30, gunNow)));
            if (war) shoulderPos = WarEase(me.position, look, shoulderPos);
            Cam.transform.position = AboveMountain(shoulderPos);
            Cam.transform.rotation = Quaternion.LookRotation(look + rotation * Vector3.forward * 4f - shoulderPos);
            Focus = focusSmooth = me.position;
        }
        Vector3 shoulderPivotLast;

        float chaseYaw, chaseDist = 8, yawLag, liftLag, leanIn, lookSp, headingLast, jolt, joltV;
        Vector3 carLast, push, pushV;

        /// How far something in the way has moved the view from where it wants to be, and what (for the test drives).
        public Vector3 Squeeze => push + pulledBy;
        /// How far along its line behind the car the camera sits: 1 is all the way back, less when a building is in the way.
        float pull = 1, pullV, blockedFor, freeFor;
        Vector3 pulledBy;
        public string SqueezedBy { get; private set; } = "";

        /// How far behind an eased value trails its target after the target moved by 'moved' in dt. Exact for
        /// any frame time, so uneven frames don't make it wobble.
        static float Trail(float lag, float moved, float rate, float dt)
        {
            if (dt < 1e-5f) return lag;
            float keep = Mathf.Exp(-rate * dt);
            return lag * keep + moved / (rate * dt) * (1 - keep);
        }

        /// The car hit something this hard (m/s): the view takes a knock.
        public void Knock(float hit) { if (Mode == View.Chase && hit > 5) joltV = Mathf.Min(joltV + hit * 1.6f, 38); }      // several bumps at once don't add up to a bigger one
        public float ChaseSlip;      // degrees sideways: in a slide the camera looks where the car is going, not where it points
        public float ChaseSpeed;     // the car's speed, so the camera eases back as you go faster

        /// Behind the car, swinging round as it turns. Dragging looks around; let go and it settles back.
        /// On a dirt bike: a smaller thing to follow, so the camera sits closer.
        public bool CloseChase;
        /// Towing: further back and higher, so you see the trailer and over it.
        public float TowBack, TowUp;

        void ApplyChase(bool snap)
        {
            float dt = Time.deltaTime > 0 ? Time.deltaTime : Tick;     // the car's own clock
            // Swing back behind the car whenever you're not dragging to look. (On a phone, holding the gas
            // pedal reads as a held mouse button, which used to stop the camera from ever coming back.)
            if (lookFinger < 0 && (Input.touchCount > 0 || !Input.GetMouseButton(0))) { Yaw = Mathf.LerpAngle(Yaw, 0, dt * 1.6f); LookPitch = Mathf.Lerp(LookPitch, 14, dt * 1.6f); }
            float heading = Walker.eulerAngles.y - ChaseSlip * 0.75f;
            float sp = Mathf.Abs(ChaseSpeed);
            // How far ahead you look goes with your speed, but eases: a sudden stop used to tip the whole view in one frame.
            lookSp = snap ? sp : Mathf.Lerp(lookSp, sp, 1 - Mathf.Exp(-dt * 3.5f));
            var car = Walker.position;
            if ((car - carLast).sqrMagnitude > 25 * 25) snap = true;       // the car was moved somewhere else
            if (snap) { yawLag = liftLag = 0; lookSp = sp; headingLast = heading; carLast = car; push = pushV = Vector3.zero; pull = 1; pullV = blockedFor = freeFor = 0; jolt = joltV = 0; }
            // The camera hangs off the car itself, a set distance back, and only the turn, the height and the
            // distance ease. (Easing its place in the world made the car shimmer whenever frames came unevenly.)
            yawLag = Mathf.Clamp(Trail(yawLag, Mathf.DeltaAngle(headingLast, heading), 4.2f, dt), -38, 38);
            liftLag = Mathf.Clamp(Trail(liftLag, car.y - carLast.y, 9f, dt), -1.2f, 1.2f);
            headingLast = heading; carLast = car;
            chaseYaw = heading - yawLag;
            float back = CloseChase ? 4.1f + sp * 0.07f : 6f + sp * 0.11f + TowBack;
            chaseDist = snap ? back : Mathf.Lerp(chaseDist, back, 1 - Mathf.Exp(-dt * 2.2f));
            var at = car - Vector3.up * liftLag;
            // High and back, looking down the road ahead of the car (further ahead the faster you go),
            // so the car sits low in the frame and you can see where you're going.
            var rotation = Quaternion.Euler(Mathf.Clamp(LookPitch - 2, 3, 48), chaseYaw + Yaw, 0);
            var ideal = at + Vector3.up * (1.45f + TowUp) - rotation * Vector3.forward * chaseDist;
            bool under = Basement.In(car), below = CargoTunnel.In(car) || under;
            // A building behind the car pulls the camera in along its own line, so it keeps its place behind the
            // car while you turn. (A push in world directions swung it sideways in corners.)
            var clear = ideal;
            ideal = below ? ideal : PullIn(car, ideal, CloseChase ? 1.2f : 3, snap, dt);
            pulledBy = ideal - clear;
            SqueezedBy = pull < 0.98f ? "building " : "";
            var position = under ? Basement.CameraFit(car, ideal) : below ? CargoTunnel.CameraFit(car, ideal) : ideal;
            float floor = Bare(position.x, position.z) + 0.6f; if (position.y < floor && !below && car.y > -0.6f) { position.y = floor; SqueezedBy += "ground "; }
            // Driving under an overpass: keep the camera below the deck.
            if (Town.I != null && Town.I.Spans.Count > 0)
            {
                float deck = Town.I.DeckAbove(position.x, position.z, car.y + 2.5f, 1.5f);
                if (deck < 9999 && position.y > deck - 1.7f) { position.y = Mathf.Max(car.y + 1.3f, deck - 1.7f); SqueezedBy += "deck "; }
            }
            var open = position; position = ParkingGarage.CameraFit(car, position);
            if (!below) position = FrontGarage.CameraFit(car, HomeGarage.CameraFit(car, position));
            if (position != open) SqueezedBy += "garage ";
            position = DriveWash.CameraFit(car, position);
            if (Mtn.InTube(car)) position = Mtn.TubeFit(car, position); else if (car.z < -5000) position = Abroad.TubeFit(car, position);
            // Squeezed in by a wall or a deck: move in quickly, ease back out.
            var want = AboveMountain(position) - ideal;
            push = snap ? want : Vector3.SmoothDamp(push, want, ref pushV, want.sqrMagnitude > push.sqrMagnitude ? 0.2f : 0.4f, 13, dt);
            float reach = 5.5f + lookSp * 0.4f;
            // Lean the view into the turn you're making, so you see where the road goes.
            leanIn = snap ? 0 : Mathf.Lerp(leanIn, yawLag * 0.45f, 1 - Mathf.Exp(-dt * 5));
            var ahead = at + Quaternion.Euler(0, chaseYaw + leanIn + Yaw, 0) * Vector3.forward * reach + Vector3.up * 1.1f;
            // On a bike with a wall right behind: the camera is almost on top of you, so it looks at the bike.
            if (CloseChase)
            {
                var now = ideal + push - car; now.y = 0;
                ahead = Vector3.Lerp(car + Vector3.up * 0.9f, ahead, Mathf.InverseLerp(0.3f, 0.85f, now.magnitude / Mathf.Max(chaseDist, 1)));
            }
            // Drag down to look up (at the overpasses and towers) while you drive.
            float up = Mathf.Max(0, 4 - LookPitch);
            if (up > 0) ahead += Vector3.up * Mathf.Tan(Mathf.Min(up, 40) * Mathf.Deg2Rad) * (reach + chaseDist) * 1.1f;
            Cam.nearClipPlane = 0.2f;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Mathf.Clamp(58 + sp * 0.4f, 58, 72), snap ? 1 : 1 - Mathf.Exp(-dt * 2));
            // A knock after a crash, gone in a moment.
            float left = Mathf.Min(dt, 0.05f);
            for (; left > 0; left -= 0.01f) { float h = Mathf.Min(left, 0.01f); joltV += (-jolt * 260 - joltV * 13) * h; jolt += joltV * h; }
            var place = ideal + push;
            Cam.transform.position = place + Vector3.up * jolt * 0.06f;
            Cam.transform.rotation = Quaternion.LookRotation(ahead - place) * Quaternion.Euler(jolt, 0, 0);
            Focus = focusSmooth = Walker.position;
        }

        /// Under the ground nothing is a box: the place itself says how far back the camera can go.
        public static System.Func<Vector3, Vector3, Vector3> Cave;

        /// In a shop, pull the camera in along its line until it's inside the walls and under the ceiling.
        static Vector3 StayInRoom(Vector3 me, Vector3 look, Vector3 cam)
        {
            if (Cave != null) return Cave(look, cam);
            if (!Town.RoomAt(me, out var r, out float ceiling) && !Workplace.RoomAt(me, out r, out ceiling)) return cam;
            float k = 1;
            void Fit(float from, float to, float lo, float hi)
            {
                if (to < lo && from > lo) k = Mathf.Min(k, (from - lo) / (from - to));
                if (to > hi && from < hi) k = Mathf.Min(k, (hi - from) / (to - from));
            }
            Fit(look.x, cam.x, r.xMin + 0.3f, r.xMax - 0.3f);      // a shop front with sliding doors is a quarter of a metre thick
            Fit(look.z, cam.z, r.yMin + 0.3f, r.yMax - 0.3f);
            Fit(look.y, cam.y, 0.3f, ceiling - 0.25f);
            return Vector3.Lerp(look, cam, Mathf.Max(k, 0.1f));
        }

        static float roofRoom = 99;

        /// Up on a roof: in front of the wall round it, or whatever else on it stands higher than your line of sight.
        /// In at once, back out slowly.
        static Vector3 RoofClip(Vector3 from, Vector3 cam)
        {
            float len = (cam - from).magnitude, room = len;
            if (len < 0.6f || !RoofMap.Knows(from, 1, 8)) return cam;
            bool was = false;        // one square alone is a cable or a pole
            for (float d = 0.3f; d <= len + 0.2f; d += 0.1f)
            {
                var p = Vector3.LerpUnclamped(from, cam, d / len); bool high = RoofMap.At(p) > p.y - 0.12f;
                if (high && was) { room = Mathf.Max(0.5f, d - 0.35f); break; }
                was = high;
            }
            roofRoom = Mathf.Min(room, roofRoom + Time.deltaTime * 2.5f);
            return Vector3.Lerp(from, cam, roofRoom / len);
        }

        /// On foot: if a wall stands between you and the camera, bring the camera in to just in front of it.
        static Vector3 WallClip(Vector3 from, Vector3 cam)
        {
            if (Basement.Here != null || Lab.Down || Vessel.Here != null) return cam;        // under the ground, the walls out there are out of the way
            if (Rooftops.On != null) return RoofClip(from, cam);
            cam = Manor.ClipCamera(from, cam);
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(cam.x, cam.z);
            float len = (b - a).magnitude;
            if (len < 0.3f) return cam;
            const int steps = 16;
            foreach (var r0 in Car.Solids)
            {
                if (Mathf.Min(r0.width, r0.height) < 0.6f) continue;
                var r = new Rect(r0.x - 0.25f, r0.y - 0.25f, r0.width + 0.5f, r0.height + 0.5f);
                if (r.Contains(a)) continue;
                if (Mathf.Max(a.x, b.x) < r.xMin || Mathf.Min(a.x, b.x) > r.xMax || Mathf.Max(a.y, b.y) < r.yMin || Mathf.Min(a.y, b.y) > r.yMax) continue;
                for (int i = 1; i <= steps; i++)
                {
                    var p = Vector2.Lerp(a, b, i / (float)steps);
                    if (!r.Contains(p)) continue;
                    float k = Mathf.Max(0.12f, (i - 1) / (float)steps);
                    var q = Vector3.Lerp(from, cam, k);
                    cam = q; b = new Vector2(q.x, q.z);
                    break;
                }
            }
            return cam;
        }

        static readonly System.Collections.Generic.List<Rect> nearSolids = new System.Collections.Generic.List<Rect>();

        /// Brings the camera in when a building is in its way, and back out once it's been clear for a moment, so a
        /// row of shops with gaps doesn't pump it in and out.
        Vector3 PullIn(Vector3 car, Vector3 cam, float nearest, bool snap, float dt)
        {
            RoomBehind(car, cam, nearest, out float inside, out float blocked);
            // Out in the open with only a corner across the view: that's gone again in a moment, so wait before moving.
            blockedFor = blocked < inside ? blockedFor + dt : Mathf.Max(0, blockedFor - dt * 2);
            float want = snap || blockedFor > 0.35f ? Mathf.Min(inside, blocked) : inside;
            freeFor = want > pull + 0.01f ? freeFor + dt : 0;
            if (snap) { pull = want; pullV = 0; }
            // A soft spring: quick in, slow out. When the wall ends halfway in, it coasts to a stop. (Mathf.SmoothDamp stops dead there.)
            bool waiting = want > pull && freeFor <= 0.3f; float w = want > pull && !waiting ? 3.3f : 7;
            for (float left = Mathf.Min(dt, 0.1f); left > 0.0001f; left -= 1 / 120f)
            {
                float h = Mathf.Min(left, 1 / 120f);
                pullV += ((waiting ? 0 : want - pull) * w * w - 2 * w * pullV) * h;
                pull += pullV * h;
            }
            pull = Mathf.Clamp(pull, 0.05f, 1);
            return new Vector3(Mathf.Lerp(car.x, cam.x, pull), cam.y + (1 - pull) * 2.5f, Mathf.Lerp(car.z, cam.z, pull));
        }

        /// Where the line from a to b goes into and out of a box, as parts of its length.
        static bool Crosses(Vector2 a, Vector2 b, Rect r, out float from, out float to)
        {
            from = 0; to = 1;
            for (int i = 0; i < 2; i++)
            {
                float d = b[i] - a[i], lo = r.min[i] - a[i], hi = r.max[i] - a[i];
                if (Mathf.Abs(d) < 1e-5f) { if (lo > 0 || hi < 0) return false; continue; }
                lo /= d; hi /= d;
                from = Mathf.Max(from, Mathf.Min(lo, hi)); to = Mathf.Min(to, Mathf.Max(lo, hi));
            }
            return from < to;
        }

        /// How far back the chase camera can go, from 0 to 1 of its line: before it's inside a building, and before
        /// a building it would be past gets between it and the car.
        static void RoomBehind(Vector3 car, Vector3 cam, float nearest, out float inside, out float blocked)
        {
            inside = blocked = 1;
            var a = new Vector2(car.x, car.z);
            var b = new Vector2(cam.x, cam.z);
            float len = (b - a).magnitude;
            if (len < 1f) return;
            nearSolids.Clear();
            float x0 = Mathf.Min(a.x, b.x) - 1, x1 = Mathf.Max(a.x, b.x) + 1, z0 = Mathf.Min(a.y, b.y) - 1, z1 = Mathf.Max(a.y, b.y) + 1;
            // Up on a highway only the tall buildings count: what stands on the ground is far below.
            if (car.y > 3 && Town.I != null)
            {
                foreach (var (foot, top) in Town.I.Roofs)
                    if (top > car.y + 2 && foot.xMax > x0 && foot.xMin < x1 && foot.yMax > z0 && foot.yMin < z1 && !foot.Contains(a)) nearSolids.Add(foot);
            }
            else foreach (var r in Car.Solids)
            {
                if (Mathf.Min(r.width, r.height) < 1.5f || Mathf.Max(r.width, r.height) < 2.6f) continue;    // posts, signs, bridge piers and thin garage walls
                if (r.xMax < x0 || r.xMin > x1 || r.yMax < z0 || r.yMin > z1) continue;
                if (r.Contains(a)) continue;                                      // the car is parked inside it
                nearSolids.Add(r);
            }
            // Shops you can walk into have no footprint to bump into, but the camera stays out in the street too.
            foreach (var (r, _) in Town.Rooms)
                if (r.xMax >= x0 && r.xMin <= x1 && r.yMax >= z0 && r.yMin <= z1 && !r.Contains(a)) nearSolids.Add(r);
            float least = Mathf.Min(1, nearest / len);
            foreach (var r in nearSolids)
            {
                // Half a meter clear of the wall, or less when the car itself is right up against it.
                float away = Mathf.Max(Mathf.Max(r.xMin - a.x, a.x - r.xMax), Mathf.Max(r.yMin - a.y, a.y - r.yMax));
                float gap = Mathf.Clamp(away - 0.05f, 0, 0.5f);
                if (!Crosses(a, b, new Rect(r.x - gap, r.y - gap, r.width + gap * 2, r.height + gap * 2), out float from, out float to)) continue;
                if (to >= 1) inside = Mathf.Min(inside, Mathf.Max(from, least)); else blocked = Mathf.Min(blocked, Mathf.Max(from, least));
            }
        }

        public void Snap() => Apply(true);

        void ApplyClose(bool snap)
        {
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 10);
            yawSmooth = Mathf.LerpAngle(yawSmooth, Yaw, k);
            pitchSmooth = Mathf.Lerp(pitchSmooth, LookPitch, k);
            var pet = Walker.position;
            float h = WalkerHeight;
            var rotation = Quaternion.Euler(pitchSmooth, yawSmooth, 0);
            Cam.nearClipPlane = 0.05f;
            Vector3 position;
            if (Mode == View.Eyes)
            {
                position = pet + Vector3.up * (h * 0.85f) + Quaternion.Euler(0, yawSmooth, 0) * Vector3.forward * (0.25f * h);
            }
            else
            {
                var focus = pet + Vector3.up * (h * 0.7f);
                position = focus - rotation * Vector3.forward * Mathf.Lerp(2.4f, 3.6f, h);
                float floor = Bare(position.x, position.z) + 0.25f; if (position.y < floor && !Below) position.y = floor;
            }
            focusSmooth = Vector3.Lerp(focusSmooth, pet, k);
            Focus = pet;
            Cam.transform.position = AboveMountain(snap ? position : Vector3.Lerp(Cam.transform.position, position, 1 - Mathf.Exp(-Time.deltaTime * 14)));
            Cam.transform.rotation = rotation;
        }
    }
}
