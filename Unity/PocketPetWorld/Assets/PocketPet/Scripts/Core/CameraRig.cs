using UnityEngine;

namespace PocketPet
{
    /// A dollhouse camera: drag with one finger to slide around the house, pinch to zoom,
    /// twist with two fingers to turn. It glides smoothly and can follow the pet.
    public class CameraRig : MonoBehaviour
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

        const float MinDistance = 4.5f;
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
            rig.Cam.farClipPlane = 120;
            rig.Cam.clearFlags = CameraClearFlags.SolidColor;
            rig.Cam.backgroundColor = Shapes.Hex("#BFE3F5");
            camGo.AddComponent<AudioListener>();
            rig.Apply(true);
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
            if (IgnoreFinger != -99) { dragging = false; HandleOrbit(); return; }   // a thumb is on the walk stick: another finger looks around
            orbitFinger = -1;
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                float pinch = Vector2.Distance(a.position, b.position);
                float twist = Mathf.Atan2(b.position.y - a.position.y, b.position.x - a.position.x) * Mathf.Rad2Deg;
                if (b.phase == TouchPhase.Began || a.phase == TouchPhase.Began) { lastPinch = pinch; lastTwist = twist; }
                Distance = Mathf.Clamp(Distance * lastPinch / Mathf.Max(pinch, 1), MinDistance, MaxDistance);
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
                if (Mathf.Abs(wheel) > 0.01f) Distance = Mathf.Clamp(Distance * (1 - wheel * 0.1f), MinDistance, MaxDistance);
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
                        Pitch = Mathf.Clamp(Pitch - delta.y * 0.12f * scale, MinPitch, 75);
                    }
                }
            }
            if (up)
            {
                Dragged = dragging && (position - downAt).magnitude > Screen.dpi * 0.08f + 6;
                dragging = false;
            }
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
                Pitch = Mathf.Clamp(Pitch - d.y * 0.12f * scale, MinPitch, 75);
                if (d.sqrMagnitude > 0.5f) Dragged = true;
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

        void LateUpdate()
        {
            if (Mode == View.Scope) return;
            Apply(false);
            if (Woozy > 0.001f)
            {
                float t = Time.time, a = Woozy;
                Cam.transform.rotation *= Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.6f * a, Mathf.Sin(t * 0.73f + 1f) * 2.6f * a, (Mathf.Sin(t * 0.57f) * 0.7f + Mathf.Sin(t * 1.9f) * 0.3f) * 6f * a);
            }
        }

        void Apply(bool snap)
        {
            if (Mode == View.Scope) return;
            if (Mode == View.Chase && Walker != null) { ApplyChase(snap); return; }
            if (Cam.fieldOfView != 42) Cam.fieldOfView = snap ? 42 : Mathf.MoveTowards(Cam.fieldOfView, 42, Time.unscaledDeltaTime * 30);
            if (Mode != View.Overview && Walker != null) { ApplyClose(snap); return; }
            if (Cam.nearClipPlane < 0.3f) Cam.nearClipPlane = 0.3f;
            if (FollowTarget != null) Focus = Vector3.Lerp(Focus, FollowTarget.position, Time.deltaTime * 4f);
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
            if (low > 0)
            {
                float floor = Dunes.H(position.x, position.z) + 0.45f;
                if (position.y < floor) position.y = floor;
            }
            if (Bounds.width > 200 && FollowTarget != null && Town.I != null) position = OutOfTowers(focusSmooth, position);
            Cam.transform.position = position;
            Cam.transform.rotation = rotation;
        }

        /// On foot outside: if the camera would end up inside a tall building (a tower downtown),
        /// slide it in toward you until it's just in front of the wall.
        static Vector3 OutOfTowers(Vector3 focus, Vector3 cam)
        {
            bool Inside(Vector3 p)
            {
                foreach (var (foot, top) in Town.I.Roofs)
                    if (top > 12 && p.y < top + 0.5f && p.x > foot.xMin - 0.6f && p.x < foot.xMax + 0.6f && p.z > foot.yMin - 0.6f && p.z < foot.yMax + 0.6f) return true;
                return false;
            }
            if (!Inside(cam)) return cam;
            const int steps = 30;
            for (int i = 1; i <= steps; i++)
                if (Inside(Vector3.Lerp(focus, cam, i / (float)steps))) return Vector3.Lerp(focus, cam, Mathf.Max(0.08f, (i - 1) / (float)steps));
            return cam;
        }

        float chaseYaw, chaseDist = 8;
        Vector3 lookSmooth;
        public float ChaseSpeed;     // the car's speed, so the camera eases back as you go faster

        /// Behind the car, swinging round as it turns. Dragging looks around; let go and it settles back.
        void ApplyChase(bool snap)
        {
            float dt = Time.unscaledDeltaTime;
            // Swing back behind the car whenever you're not dragging to look. (On a phone, holding the gas
            // pedal reads as a held mouse button, which used to stop the camera from ever coming back.)
            if (lookFinger < 0 && (Input.touchCount > 0 || !Input.GetMouseButton(0))) { Yaw = Mathf.LerpAngle(Yaw, 0, dt * 1.6f); LookPitch = Mathf.Lerp(LookPitch, 14, dt * 1.6f); }
            float heading = Walker.eulerAngles.y;
            float sp = Mathf.Abs(ChaseSpeed);
            chaseYaw = snap ? heading : Mathf.LerpAngle(chaseYaw, heading, dt * 2.6f);
            chaseDist = snap ? 9f : Mathf.Lerp(chaseDist, 8.8f + sp * 0.16f, dt * 2);
            // High and back, looking down the road ahead of the car (further ahead the faster you go),
            // so the car sits low in the frame and you can see where you're going.
            var rotation = Quaternion.Euler(Mathf.Clamp(LookPitch + 4, 3, 48), chaseYaw + Yaw, 0);
            var position = Walker.position + Vector3.up * 3.0f - rotation * Vector3.forward * chaseDist;
            position = KeepOutOfBuildings(Walker.position, position);
            float floor = Dunes.H(position.x, position.z) + 0.6f; if (position.y < floor) position.y = floor;
            // Driving under an overpass: keep the camera below the deck.
            if (Town.I != null && Town.I.Spans.Count > 0)
            {
                float deck = Town.I.DeckAbove(position.x, position.z, Walker.position.y + 2.5f, 1.5f);
                if (deck < 9999 && position.y > deck - 1.7f) position.y = Mathf.Max(Walker.position.y + 1.3f, deck - 1.7f);
            }
            float reach = 5.5f + sp * 0.5f;
            var ahead = Walker.position + Quaternion.Euler(0, chaseYaw + Yaw, 0) * Vector3.forward * reach + Vector3.up * 0.6f;
            // Drag down to look up (at the overpasses and towers) while you drive.
            float up = Mathf.Max(0, 4 - LookPitch);
            if (up > 0) ahead += Vector3.up * Mathf.Tan(Mathf.Min(up, 40) * Mathf.Deg2Rad) * (reach + chaseDist) * 1.1f;
            lookSmooth = snap ? ahead : Vector3.Lerp(lookSmooth, ahead, 1 - Mathf.Exp(-dt * 6));
            Cam.nearClipPlane = 0.2f;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Mathf.Clamp(54 + sp * 0.45f, 54, 68), snap ? 1 : dt * 2);
            Cam.transform.position = snap ? position : Vector3.Lerp(Cam.transform.position, position, 1 - Mathf.Exp(-dt * 10));
            Cam.transform.rotation = Quaternion.LookRotation(lookSmooth - Cam.transform.position);
            Focus = focusSmooth = Walker.position;
        }

        static readonly System.Collections.Generic.List<Rect> nearSolids = new System.Collections.Generic.List<Rect>();

        /// If a building stands between the car and the chase camera, slide the camera in to just
        /// in front of the wall (and up a little) so it never ends up buried inside a building.
        static Vector3 KeepOutOfBuildings(Vector3 car, Vector3 cam)
        {
            var a = new Vector2(car.x, car.z);
            var b = new Vector2(cam.x, cam.z);
            float len = (b - a).magnitude;
            if (len < 1f) return cam;
            nearSolids.Clear();
            float x0 = Mathf.Min(a.x, b.x) - 1, x1 = Mathf.Max(a.x, b.x) + 1, z0 = Mathf.Min(a.y, b.y) - 1, z1 = Mathf.Max(a.y, b.y) + 1;
            foreach (var r in Car.Solids)
            {
                if (Mathf.Min(r.width, r.height) < 1.5f) continue;              // posts, signs and thin garage walls
                if (r.xMax < x0 || r.xMin > x1 || r.yMax < z0 || r.yMin > z1) continue;
                if (r.Contains(a)) continue;                                      // the car is parked inside it
                nearSolids.Add(new Rect(r.x - 0.5f, r.y - 0.5f, r.width + 1, r.height + 1));
            }
            if (nearSolids.Count == 0) return cam;
            const int steps = 24;
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                foreach (var r in nearSolids)
                {
                    if (!r.Contains(p)) continue;
                    float k = Mathf.Max((i - 1) / (float)steps, Mathf.Min(1, 3f / len));
                    var flat = Vector2.Lerp(a, b, k);
                    return new Vector3(flat.x, cam.y + (1 - k) * 2.5f, flat.y);
                }
            }
            return cam;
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
                float floor = Dunes.H(position.x, position.z) + 0.25f; if (position.y < floor) position.y = floor;
            }
            focusSmooth = Vector3.Lerp(focusSmooth, pet, k);
            Focus = pet;
            Cam.transform.position = snap ? position : Vector3.Lerp(Cam.transform.position, position, 1 - Mathf.Exp(-Time.deltaTime * 14));
            Cam.transform.rotation = rotation;
        }
    }
}
