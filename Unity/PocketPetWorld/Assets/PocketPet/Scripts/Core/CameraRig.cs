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
        public Rect Bounds = new Rect(-10, -20, 46, 38);

        Vector3 focusSmooth;
        float yawSmooth, pitchSmooth, distanceSmooth;
        Vector2 lastSingle;
        float lastPinch, lastTwist;
        bool dragging;
        public bool Dragged { get; private set; }
        Vector2 downAt;

        const float MinDistance = 4.5f;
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
        public void HandleGestures(bool overUi)
        {
            Dragged = false;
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
                FollowTarget = null;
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
                    FollowTarget = null;
                    float metersPerPixel = Distance * 1.2f / Screen.height;
                    var right = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
                    var forward = Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
                    Focus -= (right * delta.x + forward * delta.y) * metersPerPixel;
                    Focus.x = Mathf.Clamp(Focus.x, Bounds.xMin, Bounds.xMax);
                    Focus.z = Mathf.Clamp(Focus.z, Bounds.yMin, Bounds.yMax);
                }
            }
            if (up)
            {
                Dragged = dragging && (position - downAt).magnitude > Screen.dpi * 0.08f + 6;
                dragging = false;
            }
        }

        public bool IsTap(Vector2 position) => (position - downAt).magnitude <= Screen.dpi * 0.08f + 6;

        public void LookAt(Vector3 point, float distance = -1)
        {
            Focus = point;
            if (distance > 0) Distance = distance;
        }

        void LateUpdate() => Apply(false);

        void Apply(bool snap)
        {
            if (FollowTarget != null) Focus = Vector3.Lerp(Focus, FollowTarget.position, Time.deltaTime * 2.5f);
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 8);
            focusSmooth = Vector3.Lerp(focusSmooth, Focus, k);
            yawSmooth = Mathf.LerpAngle(yawSmooth, Yaw, k);
            pitchSmooth = Mathf.Lerp(pitchSmooth, Pitch, k);
            distanceSmooth = Mathf.Lerp(distanceSmooth, Distance, k);
            // Zoomed in, the camera tilts a little lower for a more personal angle.
            float zoomTilt = Mathf.InverseLerp(MaxDistance, MinDistance, distanceSmooth) * 10;
            var rotation = Quaternion.Euler(pitchSmooth - zoomTilt, yawSmooth, 0);
            Cam.transform.position = focusSmooth + Vector3.up * 0.4f - rotation * Vector3.forward * distanceSmooth;
            Cam.transform.rotation = rotation;
        }
    }
}
