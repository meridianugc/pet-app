using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PocketPet
{
    /// Draws the whole world in one go. A phone's chip keeps the picture it is working on, four looks for every dot, in
    /// its own small memory. The corner shading and the sea used to stop it halfway to look at the depth, so all of that
    /// went out to the phone's memory and back, twice a frame: slow, hot, and over 100 MB to hold it. Now the corner
    /// shading comes after everything is drawn, and the sea looks at the depth of the picture before, moved to where
    /// things are now. Before using it, the game draws a small picture both ways and compares them (Check).
    public static class OnePass
    {
        public enum Way { Apart, Together, TogetherThin }
        /// Thin: the four looks are never given room in the phone's memory at all.
        public static Way Now { get; set; } = Way.Apart;
        /// Corner shading on, whichever way it's drawn.
        public static bool Corners = true;
        /// What Check found, for perf.txt.
        public static string Found = "not checked yet";

        static Camera cam;
        static UniversalAdditionalCameraData data;
        static Material mat;
        static RTHandle depth;              // the last picture's depth
        static bool depthGood;
        static Matrix4x4 lastView;
        static Texture2D[] noise; static int noiseAt;
        static Vector4 corners;             // strength, reach, 1, how far off it fades
        static Action<UniversalResourceData, TextureHandle> setDepthTexture;
        static readonly First first = new First();
        static readonly Last last = new Last();

        static readonly int LastDepth = Shader.PropertyToID("_LastDepth"), LastDepthOn = Shader.PropertyToID("_LastDepthOn"), LastVP = Shader.PropertyToID("_LastVP"),
            Picture = Shader.PropertyToID("_OnePassPicture"), SourceSize = Shader.PropertyToID("_SourceSize"), Params = Shader.PropertyToID("_SSAOParams"),
            Noise = Shader.PropertyToID("_BlueNoiseTexture"), NoiseParams = Shader.PropertyToID("_SSAOBlueNoiseParams"), Projection2 = Shader.PropertyToID("_ProjectionParams2"),
            ViewProjections = Shader.PropertyToID("_CameraViewProjections"), TopLeft = Shader.PropertyToID("_CameraViewTopLeftCorner"),
            XExtent = Shader.PropertyToID("_CameraViewXExtent"), YExtent = Shader.PropertyToID("_CameraViewYExtent"), ZExtent = Shader.PropertyToID("_CameraViewZExtent");

        public static void Build(Camera camera)
        {
            cam = camera; data = camera.GetUniversalAdditionalCameraData(); depthGood = false; noise = null;
            RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.beginCameraRendering += Begin;
            Shader.SetGlobalFloat(LastDepthOn, 0);
        }

        /// The settings and noise pictures the pipeline's own corner shading uses, so both ways look the same.
        static bool Ready()
        {
            if (noise != null && mat != null) return true;
            if (mat == null) { var kept = Resources.Load<Material>("PocketPet/OnePass"); if (kept == null || !kept.shader.isSupported) return false; mat = new Material(kept); }
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            setDepthTexture ??= typeof(UniversalResourceData).GetProperty("cameraDepthTexture", Any)?.GetSetMethod(true)?.CreateDelegate(typeof(Action<UniversalResourceData, TextureHandle>)) as Action<UniversalResourceData, TextureHandle>;
            if (setDepthTexture == null) return false;
            foreach (var f in Features())
            {
                var settings = f.GetType().GetField("m_Settings", Any)?.GetValue(f); if (settings == null) continue;
                float Get(string name) => Convert.ToSingle(settings.GetType().GetField(name, Any).GetValue(settings));
                corners = new Vector4(Get("Intensity"), Get("Radius") * 1.5f, 1, Get("Falloff"));
                // Filled in the first time the pipeline draws its own.
                noise = f.GetType().GetField("m_BlueNoise256Textures", Any)?.GetValue(f) as Texture2D[];
                if (noise != null && (noise.Length == 0 || noise[0] == null)) noise = null;
            }
            return noise != null;
        }

        static List<ScreenSpaceAmbientOcclusion> Features()
        {
            var all = new List<ScreenSpaceAmbientOcclusion>();
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)
                foreach (var renderer in asset.rendererDataList) foreach (var f in renderer.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion s) all.Add(s);
            return all;
        }

        static readonly List<ScreenSpaceAmbientOcclusion> own = new List<ScreenSpaceAmbientOcclusion>();

        /// Every camera, just before it draws: the player's own view goes the new way, mirrors and photos the pipeline's.
        static void Begin(ScriptableRenderContext context, Camera which)
        {
            if (cam == null) return;
            if (own.Count == 0) own.AddRange(Features());
            bool mine = which == cam && Now != Way.Apart && Ready();
            foreach (var f in own) if (f != null && f.isActive != (Corners && !mine)) f.SetActive(Corners && !mine);
            if (which == cam) data.stopNaN = !mine;
            if (!mine) { Shader.SetGlobalFloat(LastDepthOn, 0); if (which == cam) depthGood = false; return; }
            data.scriptableRenderer.EnqueuePass(first); data.scriptableRenderer.EnqueuePass(last);
        }

        /// Before anything is drawn: hands the sea the last depth, and has this picture's depth kept for the next.
        class First : ScriptableRenderPass
        {
            public First() { renderPassEvent = RenderPassEvent.BeforeRenderingOpaques; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var view = frame.Get<UniversalCameraData>();
                var d = graph.GetTextureDesc(res.cameraDepthTexture);
                if (depth == null || depth.rt == null || depth.rt.width != d.width || depth.rt.height != d.height || depth.rt.graphicsFormat != d.format)
                {
                    depth?.Release(); depthGood = false;
                    depth = RTHandles.Alloc(d.width, d.height, d.format, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Clamp, name: "Last depth");
                }
                Shader.SetGlobalTexture(LastDepth, depth.rt); Shader.SetGlobalMatrix(LastVP, lastView); Shader.SetGlobalFloat(LastDepthOn, depthGood ? 1 : 2);
                lastView = view.GetProjectionMatrix() * view.GetViewMatrix(); depthGood = true;
                setDepthTexture(res, graph.ImportTexture(depth));

                if (Now != Way.TogetherThin) return;
                var c = graph.GetTextureDesc(res.cameraColor); if (c.msaaSamples == MSAASamples.None) return;
                c.memoryless = RenderTextureMemoryless.MSAA; res.cameraColor = graph.CreateTexture(c);
                var z = graph.GetTextureDesc(res.cameraDepth); z.memoryless = RenderTextureMemoryless.MSAA; res.cameraDepth = graph.CreateTexture(z);
            }
        }

        /// After everything is drawn: works out the corner shading and lays it over.
        class Last : ScriptableRenderPass
        {
            class Step { public Material Mat; public TextureHandle From, Color; public int Pass; }
            static readonly Matrix4x4[] vp = new Matrix4x4[2];
            static readonly Vector4[] topLeft = new Vector4[2], x = new Vector4[2], y = new Vector4[2], z = new Vector4[2];

            public Last() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; ConfigureInput(ScriptableRenderPassInput.Depth); }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                if (!Corners) return;
                var res = frame.Get<UniversalResourceData>(); var view = frame.Get<UniversalCameraData>();
                var to = graph.GetTextureDesc(res.cameraColor);
                to.msaaSamples = MSAASamples.None; to.bindTextureMS = false; to.memoryless = RenderTextureMemoryless.None; to.clearBuffer = false; to.name = "Picture with corners";
                Set(view, to.width, to.height);
                var soft = to; soft.format = GraphicsFormat.R8G8B8A8_UNorm; soft.name = "Corners"; soft.filterMode = FilterMode.Bilinear;
                var a = graph.CreateTexture(soft); soft.name = "Corners softened"; var b = graph.CreateTexture(soft); var done = graph.CreateTexture(to);
                Add(graph, "Corners", res.cameraDepthTexture, a, 0, default);
                Add(graph, "Soften across", a, b, 1, default);
                soft.name = "Corners"; var c = graph.CreateTexture(soft);
                Add(graph, "Soften down", b, c, 2, default);
                Add(graph, "Lay over", c, done, 3, res.cameraColor);
                res.cameraColor = done;
            }

            static void Add(RenderGraph graph, string name, TextureHandle from, TextureHandle to, int pass, TextureHandle color)
            {
                using var builder = graph.AddRasterRenderPass<Step>(name, out var step);
                step.Mat = mat; step.From = from; step.Color = color; step.Pass = pass;
                builder.UseTexture(from); if (color.IsValid()) builder.UseTexture(color);
                builder.SetRenderAttachment(to, 0, AccessFlags.WriteAll); builder.AllowPassCulling(false);
                builder.SetRenderFunc((Step s, RasterGraphContext go) =>
                {
                    if (s.Color.IsValid()) s.Mat.SetTexture(Picture, s.Color);
                    Blitter.BlitTexture(go.cmd, s.From, new Vector4(1, 1, 0, 0), s.Mat, s.Pass);
                });
            }

            /// The same numbers the pipeline gives its own corner shading.
            static void Set(UniversalCameraData view, int w, int h)
            {
                var v = view.GetViewMatrix(); var p = view.GetProjectionMatrix(); vp[0] = p * v;
                v.SetColumn(3, new Vector4(0, 0, 0, 1)); var back = (p * v).inverse;
                Vector4 tl = back.MultiplyPoint(new Vector4(-1, 1, -1, 1)), tr = back.MultiplyPoint(new Vector4(1, 1, -1, 1)), bl = back.MultiplyPoint(new Vector4(-1, -1, -1, 1));
                topLeft[0] = tl; x[0] = tr - tl; y[0] = bl - tl; z[0] = back.MultiplyPoint(new Vector4(0, 0, 1, 1));
                mat.SetVector(Projection2, new Vector4(1f / view.camera.nearClipPlane, 0, 0, 0));
                mat.SetMatrixArray(ViewProjections, vp); mat.SetVectorArray(TopLeft, topLeft); mat.SetVectorArray(XExtent, x); mat.SetVectorArray(YExtent, y); mat.SetVectorArray(ZExtent, z);
                mat.SetVector(Params, corners); mat.SetVector(SourceSize, new Vector4(w, h, 1f / w, 1f / h));
                noiseAt = (noiseAt + 1) % noise.Length; var n = noise[noiseAt];
                mat.SetTexture(Noise, n); mat.SetVector(NoiseParams, new Vector4(view.camera.pixelWidth / (float)n.width, view.camera.pixelHeight / (float)n.height, UnityEngine.Random.value, UnityEngine.Random.value));
            }
        }

        // ---------- Is it right on this phone? ----------

        /// Draws one small picture each way and keeps the best way whose picture matches the old one.
        public static IEnumerator Check(Action<string> write)
        {
            // The old way has to have drawn once, for its noise pictures.
            for (int i = 0; i < 60 && !Ready(); i++) yield return null;
            if (!Ready()) { Found = "not possible here"; write("DRAWN APART: " + Found); yield break; }
            var clock = System.Diagnostics.Stopwatch.StartNew(); int looks = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset ? asset.msaaSampleCount : 1;
            var small = new RenderTexture(480, 220, 24, RenderTextureFormat.ARGB32) { antiAliasing = Mathf.Max(looks, 1), name = "Check" };
            var read = new Texture2D(480, 220, TextureFormat.RGBA32, false); Color32[] before = null; var best = Way.Apart; string said = "";
            try
            {
                before = Shot(Way.Apart, small, read);
                for (var w = Way.Together; w <= Way.TogetherThin; w++)
                {
                    if (w == Way.TogetherThin && (!SystemInfo.supportsMemorylessTextures || looks < 2 || best == Way.Apart)) break;
                    var now = Shot(w, small, read); long off = 0; int far = 0;
                    for (int i = 0; i < now.Length; i++)
                    {
                        int d = Math.Max(Math.Abs(now[i].r - before[i].r), Math.Max(Math.Abs(now[i].g - before[i].g), Math.Abs(now[i].b - before[i].b)));
                        off += d; if (d > 30) far++;
                    }
                    float mean = off / (float)now.Length, share = far * 100f / now.Length; bool same = mean < 3 && share < 2;
                    said += $"{(said == "" ? "" : ", ")}{w} {(same ? "matches" : "DIFFERS")} ({mean:0.0} of 255, {share:0.0}% of dots far off)";
                    if (same) best = w;
                }
            }
            finally { cam.targetTexture = null; cam.ResetAspect(); Now = best; depthGood = false; small.Release(); UnityEngine.Object.Destroy(small); UnityEngine.Object.Destroy(read); }
            Found = best + ": " + said;
            write($"DRAWN {best} ({looks} looks a dot), checked in {clock.ElapsedMilliseconds} ms: {said}");
        }

        static Color32[] Shot(Way way, RenderTexture to, Texture2D read)
        {
            Now = way; cam.targetTexture = to;
            cam.Render(); cam.Render();     // twice: the sea needs a last picture
            var was = RenderTexture.active; RenderTexture.active = to; read.ReadPixels(new Rect(0, 0, to.width, to.height), 0, 0); RenderTexture.active = was;
            return read.GetPixels32();
        }
    }
}
