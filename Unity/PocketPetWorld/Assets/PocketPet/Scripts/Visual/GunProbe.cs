using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Asks the graphics chip where things really are. The town is drawn from shapes the game itself can't read
    /// (their spare copies are thrown away to save memory), so a tiny camera draws just the depth of a small spot
    /// and the numbers come back a frame or two later. Used for two things: putting a bullet mark exactly on the
    /// wall, ledge or car door the bullet hit, and finding how tall the things around a gunfight are (FightMap).
    /// If a device can't do it, Works stays false and gunfights carry on without exact marks.
    public class GunProbe : MonoBehaviour
    {
        const int Small = 16, Large = 192;

        static GunProbe me;
        Camera cam;
        Material read;
        RenderTexture smallDepth, smallOut, largeDepth, largeOut;
        bool flipped, tested;
        int askedFrame = -1;
        float nextSpot;

        public static bool Works { get => works && !Off; private set => works = value; }
        static bool works;
        /// For the test tours: play as if this device couldn't do it.
        public static bool Off;
        public static string State { get; private set; } = "not tried yet";
        /// Spots looked at so far, and how many had something there (for the test tour).
        public static int Asked, Found;

        struct Spot { public Vector3 From, Dir, Up; public float Near, Far, Half; public Action<Look> Then; public bool You; }
        readonly Queue<Spot> spots = new Queue<Spot>();

        /// What one spot looks like: the depth picture, and how to turn it back into places.
        public struct Look
        {
            public float[] Far;             // meters along the view, or a negative number where there's nothing
            public int Size;
            public Vector3 Origin, Right, Up, Forward;
            public float Half;
            public Vector3 Walker;          // where you were when it was drawn

            public bool At(float u, float v, out Vector3 point, out Vector3 normal)
            {
                point = normal = Vector3.zero;
                int x = Mathf.Clamp((int)((u * 0.5f + 0.5f) * Size), 1, Size - 2), y = Mathf.Clamp((int)((v * 0.5f + 0.5f) * Size), 1, Size - 2);
                float d = Far[y * Size + x];
                if (d < 0) return false;
                point = Place(x, y, d);
                // The slope from whichever neighbor is on the same surface.
                float l = Far[y * Size + x - 1], r = Far[y * Size + x + 1], b = Far[(y - 1) * Size + x], t = Far[(y + 1) * Size + x];
                float Step(float back, float ahead) => back < 0 && ahead < 0 ? 0 : back < 0 ? ahead - d : ahead < 0 ? d - back : Mathf.Abs(d - back) < Mathf.Abs(ahead - d) ? d - back : ahead - d;
                float cell = Half * 2 / Size, sx = Step(l, r) / cell, sy = Step(b, t) / cell;
                normal = (Right * sx + Up * sy - Forward).normalized;
                return true;
            }

            Vector3 Place(int x, int y, float d) => Origin + Right * (((x + 0.5f) / Size * 2 - 1) * Half) + Up * (((y + 0.5f) / Size * 2 - 1) * Half) + Forward * d;
        }

        static GunProbe I
        {
            get
            {
                if (me != null) return me;
                me = new GameObject("Gun probe").AddComponent<GunProbe>();
                me.SetUp();
                return me;
            }
        }

        void SetUp()
        {
            var shader = Resources.Load<Shader>("PocketPet/DepthRead");
            if (shader == null || !shader.isSupported || !SystemInfo.supportsAsyncGPUReadback || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat)) { State = "this device can't"; tested = true; return; }
            read = new Material(shader);
            cam = gameObject.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.aspect = 1; cam.allowMSAA = false; cam.allowHDR = false; cam.useOcclusionCulling = false;
            cam.clearFlags = CameraClearFlags.Depth;
            cam.cullingMask = ~(1 << 5 | 1 << 1 | 1 << 2);      // no interface, no effects, no fallen bodies
            Lighting.Plain(cam);
            Targets(Small, out smallDepth, out smallOut);
            // First, a block put somewhere nobody goes: does it come back the right way up and the right distance off?
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(block.GetComponent<Collider>());
            block.transform.position = new Vector3(0.5f, -3000 + 0.5f, 5);
            block.transform.localScale = new Vector3(1, 1, 2);
            var spot = new Spot { From = new Vector3(0, -3000, 0), Dir = Vector3.forward, Near = 1, Far = 9, Half = 1 };
            Draw(spot, smallDepth, smallOut, Small, look =>
            {
                Destroy(block);
                float Mid(int x, int y) => look.Far[(Small / 4 + y * Small / 2) * Small + Small / 4 + x * Small / 2];
                bool up = Mathf.Abs(Mid(1, 1) - 4) < 0.05f && Mid(1, 0) < 0, down = Mathf.Abs(Mid(1, 0) - 4) < 0.05f && Mid(1, 1) < 0;
                bool side = Mid(0, 0) < 0 && Mid(0, 1) < 0;
                flipped = down; Works = (up || down) && side; tested = true;
                State = Works ? "works" + (down ? " (upside down, turned back)" : "") : "wrong numbers back: " + Mid(0, 0) + " " + Mid(1, 0) + " " + Mid(0, 1) + " " + Mid(1, 1);
                Debug.Log("[PocketPet] Gun probe: " + State);
            });
        }

        readonly List<Renderer> yours = new List<Renderer>(), held = new List<Renderer>();
        /// The gun in your hands, which hangs beside you and not on you.
        public static GameObject Gun;
        /// What else goes about with you without being part of you (what hangs on the view, what's loose in the game's own hands), looked through only for whoever is this close.
        public static readonly List<Transform> Carried = new List<Transform>();
        /// Leaves your own body out of the picture, or puts it back.
        void Yours(bool hide)
        {
            if (hide) { yours.Clear(); if (Avatar.Player != null) Avatar.Player.GetComponentsInChildren(yours); if (Gun != null) { Gun.GetComponentsInChildren(held); yours.AddRange(held); } foreach (var c in Carried) if (c != null && Avatar.Player != null) for (int i = 0; i < c.childCount; i++) { var k = c.GetChild(i); if (!k.gameObject.activeSelf || Gun != null && k == Gun.transform) continue; var d = k.position - Avatar.Player.position; if (d.x * d.x + d.z * d.z > 2.6f || Mathf.Abs(d.y) > 3 || k == Avatar.Player || Avatar.Player.IsChildOf(k)) continue; k.GetComponentsInChildren(held); yours.AddRange(held); } yours.RemoveAll(r => r.forceRenderingOff); }
            foreach (var r in yours) if (r != null) r.forceRenderingOff = hide;
        }

        static void Targets(int size, out RenderTexture depth, out RenderTexture plain)
        {
            depth = new RenderTexture(size, size, 32, RenderTextureFormat.Depth) { name = "Gun probe depth", filterMode = FilterMode.Point };
            plain = new RenderTexture(size, size, 0, RenderTextureFormat.RFloat) { name = "Gun probe numbers", filterMode = FilterMode.Point };
            depth.Create(); plain.Create();
        }

        void Draw(Spot s, RenderTexture depth, RenderTexture plain, int size, Action<Look> then)
        {
            transform.SetPositionAndRotation(s.From, Quaternion.LookRotation(s.Dir, s.Up != Vector3.zero ? s.Up : Mathf.Abs(s.Dir.y) > 0.99f ? Vector3.forward : Vector3.up));
            cam.orthographicSize = s.Half; cam.nearClipPlane = s.Near; cam.farClipPlane = s.Far;
            cam.targetTexture = depth;
            if (s.You) Yours(true);
            cam.Render();
            if (s.You) Yours(false);
            cam.targetTexture = null;
            Graphics.Blit(depth, plain, read);
            var look = new Look { Size = size, Origin = s.From, Right = transform.right, Up = transform.up, Forward = transform.forward, Half = s.Half, Walker = Avatar.Player != null ? Avatar.Player.position : s.From };
            bool turn = flipped;
            AsyncGPUReadback.Request(plain, 0, TextureFormat.RFloat, r =>
            {
                if (this == null) return;
                if (r.hasError) { if (!tested) { tested = true; State = "no numbers came back"; } return; }
                var raw = r.GetData<float>();
                look.Far = new float[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = raw[(turn ? size - 1 - y : y) * size + x];
                        if (SystemInfo.usesReversedZBuffer) d = 1 - d;
                        look.Far[y * size + x] = d > 0.9999f ? -1 : Mathf.Lerp(s.Near, s.Far, d);
                    }
                then(look);
            });
        }

        /// Looks along a line for the surface near where a bullet should have landed. Half is how wide a patch to
        /// look at, in meters each way; before is how far in front of it to start (short for walls, so leaves don't count). Then is called a frame or two later. False when there's no time for it.
        public static bool Ask(Vector3 from, Vector3 dir, float at, float half, float before, Action<Look> then)
        {
            var p = I;
            if (!Works || p.spots.Count >= 5) return false;
            // Only a slice around the spot, so nobody standing in between gets in the picture.
            p.spots.Enqueue(new Spot { From = from + dir * (at - before), Dir = dir, Near = 0.02f, Far = 4.2f, Half = half, Then = then });
            return true;
        }

        /// Straight down at a patch of ground, the picture's up being the way you're going. From is up to four meters above it.
        public static bool AskDown(Vector3 from, Vector3 going, float half, Action<Look> then)
        {
            var p = I;
            if (!Works || p.spots.Count >= 5) return false;
            p.spots.Enqueue(new Spot { From = from, Dir = Vector3.down, Up = going, Near = 0.02f, Far = 4.2f, Half = half, Then = then });
            return true;
        }

        /// The wall you're at, seen from behind your back as if you weren't there: half is how far it looks up, down and to each side.
        public static bool AskWall(Vector3 from, Vector3 dir, float half, Action<Look> then)
        {
            var p = I;
            if (!Works || p.spots.Count >= 3) return false;
            p.spots.Enqueue(new Spot { From = from, Dir = dir, Near = 0.02f, Far = 4.2f, Half = half, Then = then, You = true });
            return true;
        }

        /// A whole side of a building in one fine picture, from straight in front of it.
        public static bool Face(Vector3 from, Vector3 dir, float half, float far, Action<Look> then)
        {
            var p = I;
            if (!Works || p.askedFrame == Time.frameCount) return false;
            if (p.largeDepth == null) Targets(Large, out p.largeDepth, out p.largeOut);
            p.askedFrame = Time.frameCount;
            p.Draw(new Spot { From = from, Dir = dir, Near = 0.02f, Far = far, Half = half, You = true }, p.largeDepth, p.largeOut, Large, then);
            return true;
        }

        /// The ground and everything on it, seen from straight above: from up at y = top down to y = bottom.
        public static bool FromAbove(Vector3 center, float half, float top, float bottom, Action<Look> then, bool you = false)
        {
            var p = I;
            if (!Works || p.askedFrame == Time.frameCount) return false;
            if (p.largeDepth == null) Targets(Large, out p.largeDepth, out p.largeOut);
            p.askedFrame = Time.frameCount;
            p.Draw(new Spot { From = new Vector3(center.x, top + 0.05f, center.z), Dir = Vector3.down, Near = 0.05f, Far = top - bottom + 0.05f, Half = half, You = you }, p.largeDepth, p.largeOut, Large, then);
            return true;
        }

        /// Gets it ready before the first shot, so nothing hitches in the middle of a fight.
        public static void WarmUp() { var _ = I; }

        /// Lets go of the big picture once the fight is over.
        public static void Rest()
        {
            if (me == null || me.largeDepth == null) return;
            me.largeDepth.Release(); me.largeOut.Release(); Destroy(me.largeDepth); Destroy(me.largeOut);
            me.largeDepth = me.largeOut = null;
        }

        void LateUpdate()
        {
            using var part = FrameParts.In("gun shine");
            if (spots.Count == 0 || askedFrame == Time.frameCount || Time.unscaledTime < nextSpot) return;
            askedFrame = Time.frameCount;
            nextSpot = Time.unscaledTime + (PerfLog.OlderPhone ? 0.14f : 0.08f);
            var s = spots.Dequeue();
            Asked++;
            Draw(s, smallDepth, smallOut, Small, look => { if (look.At(0, 0, out _, out _)) Found++; s.Then(look); });
        }
    }
}
