using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Product photos for the interface: builds the real 3D thing (a gun, a car, a person)
    /// in a little studio far off the map, shoots it once, keeps the picture and puts the
    /// studio away. Ask with Photo.Into(...); the picture appears a few frames later.
    public class Photo : MonoBehaviour
    {
        class Job { public string Key; public Func<Transform, GameObject> Build; public Color Back; public float Yaw, Pitch, Aspect; public bool Face; public readonly List<RawImage> For = new List<RawImage>(); }

        static Photo booth;
        public static bool Busy => booth != null && (booth.now != null || booth.waiting.Count > 0);
        static readonly Dictionary<string, RenderTexture> album = new Dictionary<string, RenderTexture>();
        readonly Queue<Job> waiting = new Queue<Job>();
        Job now;
        GameObject studio;
        Camera cam;
        int frames;

        static readonly Vector3 At = new Vector3(-3400, 0, -3400);

        /// Fills a picture frame with a photo of whatever build() makes. The key must name the look
        /// exactly (model and paint), because each key is only ever shot once.
        public static RawImage Into(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string key, Color back, Func<Transform, GameObject> build, float yaw = 90, float pitch = 8, bool face = false)
        {
            var img = Ui.Rect("Photo", parent).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            Ui.Place(img.rectTransform, anchor, anchor, pos, size);
            key += "/" + Mathf.RoundToInt(size.x / size.y * 10) + ColorUtility.ToHtmlStringRGB(back);
            if (album.TryGetValue(key, out var done) && done != null && done.IsCreated()) { img.texture = done; return img; }
            img.enabled = false;
            if (booth == null) booth = new GameObject("Photo booth").AddComponent<Photo>();
            if (booth.now != null && booth.now.Key == key) { booth.now.For.Add(img); return img; }
            foreach (var j in booth.waiting) if (j.Key == key) { j.For.Add(img); return img; }
            var job = new Job { Key = key, Build = build, Back = back, Yaw = yaw, Pitch = pitch, Aspect = size.x / size.y, Face = face };
            job.For.Add(img);
            booth.waiting.Enqueue(job);
            return img;
        }

        void LateUpdate()
        {
            if (now == null)
            {
                if (waiting.Count > 0) Begin(waiting.Dequeue());
                return;
            }
            frames++;
            if (frames == 2) Frame();
            else if (frames == 3) cam.enabled = true;
            else if (frames == 7)
            {
                cam.enabled = false;
                // Only the finished picture is kept: the four looks a dot and the depth it was shot with take ten times as much.
                var shot = cam.targetTexture;
                var rt = new RenderTexture(shot.width, shot.height, 0) { name = now.Key };
                Graphics.Blit(shot, rt);
                cam.targetTexture = null; shot.Release(); Destroy(shot);
                album[now.Key] = rt;
                foreach (var img in now.For) if (img != null) { img.texture = rt; img.enabled = true; }
                Destroy(studio);
                studio = null; now = null;
            }
        }

        void Begin(Job job)
        {
            job.For.RemoveAll(x => x == null);
            if (job.For.Count == 0) return;   // the panel closed before its turn came
            now = job; frames = 0;
            studio = new GameObject("Studio");
            studio.transform.position = At;
            try { job.Build(studio.transform); }
            catch (Exception e) { Debug.LogWarning("PocketPet photo " + job.Key + ": " + e.Message); }
            var c = new GameObject("Camera"); c.transform.SetParent(studio.transform, false);
            cam = c.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = -30;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = job.Back;
            cam.fieldOfView = 24; cam.nearClipPlane = 0.02f; cam.farClipPlane = 60;
            int h = 256;
            cam.targetTexture = new RenderTexture(Mathf.RoundToInt(h * job.Aspect), h, 24) { antiAliasing = 4, name = job.Key };
        }

        /// Fits the camera around the thing once it has had a frame to settle.
        void Frame()
        {
            Bounds b = default; bool any = false;
            foreach (var r in studio.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (!any) b = new Bounds(At, Vector3.one);
            var focus = b.center; float reach = b.extents.magnitude;
            if (now.Face) { focus = new Vector3(b.center.x, b.max.y - b.size.y * 0.13f, b.center.z); reach = b.size.y * 0.15f; }
            var rot = Quaternion.Euler(now.Pitch, now.Yaw, 0);
            float half = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float dist;
            if (now.Face) dist = reach / Mathf.Tan(half);
            else
            {
                // Fit what the camera actually sees of the box, not the whole ball around it.
                var right = rot * Vector3.right; var up = rot * Vector3.up; var fwd = rot * Vector3.forward; var e = b.extents;
                float w = Mathf.Abs(right.x) * e.x + Mathf.Abs(right.y) * e.y + Mathf.Abs(right.z) * e.z;
                float h = Mathf.Abs(up.x) * e.x + Mathf.Abs(up.y) * e.y + Mathf.Abs(up.z) * e.z;
                float d = Mathf.Abs(fwd.x) * e.x + Mathf.Abs(fwd.y) * e.y + Mathf.Abs(fwd.z) * e.z;
                dist = Mathf.Max(h, w / now.Aspect) * 1.12f / Mathf.Tan(half) + d;
            }
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
            cam.nearClipPlane = Mathf.Max(0.01f, dist * 0.05f);
            cam.farClipPlane = dist + reach * 4 + 5;
            // Two lamps, sized to the thing, so it reads at any hour of the day.
            void Lamp(Vector3 dir, float power)
            {
                var l = new GameObject("Lamp").AddComponent<Light>();
                l.transform.SetParent(studio.transform, false);
                l.type = LightType.Point; l.color = new Color(1, 0.97f, 0.92f);
                float far = reach * 2.2f + 0.2f;
                l.transform.position = focus + rot * dir.normalized * far;
                l.range = far * 3; l.intensity = power * far * far;
            }
            Lamp(new Vector3(0.7f, 0.9f, -1), 1.5f);
            Lamp(new Vector3(-1, 0.3f, -0.6f), 0.7f);
        }
    }
}
