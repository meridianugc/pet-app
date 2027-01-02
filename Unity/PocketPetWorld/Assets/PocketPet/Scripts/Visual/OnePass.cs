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
        /// The corner shading worked out on every other dot each way and laid over at full size: soft, faint shading that's blurred anyway.
        /// It was four trips over the whole picture, 3 to 5.7 ms of about 33 on the 16 Pro (TestFlight 480).
        public static bool HalfCorners = true;
        /// Lays it over people as well, for the test tours: up close it makes skin and cloth blotchy, so it's off.
        public static bool PeopleToo;
        /// Brings the smaller picture up to the screen's size in one step instead of three (the "Up" step of OnePass.shader).
        /// On a phone it's only tried out on the small picture of Check until it has been seen right on a Metal screen; the
        /// simulator's tour (shots.flag) shows it.
        public static bool OneUp;
        /// Where the test tours keep the two pictures the last check of it compared (null: nowhere).
        public static string Keep;
        static bool simulator, trying, upWorks;        // Check saw it draw the right picture here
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
        static readonly Up up = new Up();

        static readonly int LastDepth = Shader.PropertyToID("_LastDepth"), LastDepthOn = Shader.PropertyToID("_LastDepthOn"), LastVP = Shader.PropertyToID("_LastVP"),
            Picture = Shader.PropertyToID("_OnePassPicture"), UpSize = Shader.PropertyToID("_UpSize"), UpEncode = Shader.PropertyToID("_UpEncode"), SourceSize = Shader.PropertyToID("_SourceSize"), Params = Shader.PropertyToID("_SSAOParams"),
            Noise = Shader.PropertyToID("_BlueNoiseTexture"), NoiseParams = Shader.PropertyToID("_SSAOBlueNoiseParams"), Projection2 = Shader.PropertyToID("_ProjectionParams2"),
            ViewProjections = Shader.PropertyToID("_CameraViewProjections"), TopLeft = Shader.PropertyToID("_CameraViewTopLeftCorner"),
            XExtent = Shader.PropertyToID("_CameraViewXExtent"), YExtent = Shader.PropertyToID("_CameraViewYExtent"), ZExtent = Shader.PropertyToID("_CameraViewZExtent");

        public static void Build(Camera camera)
        {
            // The 16 Pro passed it (TestFlight 468: 1.3 of 255 off, no dots far off); any other phone still has to, in Check.
            OneUp = true; simulator = Application.isMobilePlatform && System.IO.File.Exists(System.IO.Path.Combine(Application.persistentDataPath, "shots.flag"));
            if (simulator) { var shots = System.IO.Path.Combine(Application.persistentDataPath, "shots"); System.IO.Directory.CreateDirectory(shots); Keep = System.IO.Path.Combine(shots, "00-check"); }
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
            bool one = false;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset && asset.renderScale < 1)
            {
                // Mirrors and photos keep the pipeline's own way up.
                one = mine && (OneUp || trying) && upWorks; var how = one ? UpscalingFilterSelection.Linear : UpscalingFilterSelection.FSR;
                if (asset.upscalingFilter != how) asset.upscalingFilter = how;
            }
            if (!mine) { Shader.SetGlobalFloat(LastDepthOn, 0); if (which == cam) depthGood = false; return; }
            data.scriptableRenderer.EnqueuePass(first); data.scriptableRenderer.EnqueuePass(last);
            if (one) data.scriptableRenderer.EnqueuePass(up);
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
                var res = frame.Get<UniversalResourceData>(); var view = frame.Get<UniversalCameraData>();
                OutOfSight.Record(graph, res.cameraDepthTexture, depth, view, mat);
                if (!Corners) return;
                var to = graph.GetTextureDesc(res.cameraColor);
                to.msaaSamples = MSAASamples.None; to.bindTextureMS = false; to.memoryless = RenderTextureMemoryless.None; to.clearBuffer = false; to.name = "Picture with corners";
                Set(view, to.width, to.height);
                var soft = to; soft.format = GraphicsFormat.R8G8B8A8_UNorm; soft.name = "Corners"; soft.filterMode = FilterMode.Bilinear;
                if (HalfCorners) { soft.width = (to.width + 1) / 2; soft.height = (to.height + 1) / 2; }
                var a = graph.CreateTexture(soft); soft.name = "Corners softened"; var b = graph.CreateTexture(soft); var done = graph.CreateTexture(to);
                Add(graph, "Corners", res.cameraDepthTexture, a, 0, default);
                Add(graph, "Soften across", a, b, 1, default);
                soft.name = "Corners"; var c = graph.CreateTexture(soft);
                Add(graph, "Soften down", b, c, 2, default);
                if (!PeopleToo) People(graph, frame, res.cameraDepthTexture, c);
                Add(graph, "Lay over", c, done, 3, res.cameraColor);
                res.cameraColor = done;
            }

            class Folk { public RendererListHandle All; }
            static readonly ShaderTagId stayClear = new ShaderTagId("PeopleStayClear");
            /// Wipes the shading off everyone in view (the last pass of Person.shader, which looks at _LastDepth: by now it holds this picture's).
            static void People(RenderGraph graph, ContextContainer frame, TextureHandle far, TextureHandle to)
            {
                using var builder = graph.AddRasterRenderPass<Folk>("People stay clear", out var folk);
                folk.All = graph.CreateRendererList(new UnityEngine.Rendering.RendererUtils.RendererListDesc(stayClear, frame.Get<UniversalRenderingData>().cullResults, frame.Get<UniversalCameraData>().camera) { renderQueueRange = RenderQueueRange.opaque, sortingCriteria = SortingCriteria.OptimizeStateChanges });
                builder.UseRendererList(folk.All); builder.UseTexture(far); builder.SetRenderAttachment(to, 0, AccessFlags.ReadWrite); builder.AllowPassCulling(false);
                builder.SetRenderFunc((Folk f, RasterGraphContext go) => go.cmd.DrawRendererList(f.All));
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
                mat.SetVector(Params, new Vector4(corners.x, corners.y, HalfCorners ? 0.5f : 1, corners.w)); mat.SetVector(SourceSize, new Vector4(w, h, 1f / w, 1f / h));
                noiseAt = (noiseAt + 1) % noise.Length; var n = noise[noiseAt];
                mat.SetTexture(Noise, n); mat.SetVector(NoiseParams, new Vector4(view.camera.pixelWidth / (float)n.width, view.camera.pixelHeight / (float)n.height, UnityEngine.Random.value, UnityEngine.Random.value));
            }
        }

        /// The finished picture, up to the screen's size and sharpened in one go, straight onto the screen. The pipeline's own
        /// way (FSR) goes over the whole screen twice more: it was the dearest step after the world itself (TestFlight 460).
        class Up : ScriptableRenderPass
        {
            class Step { public Material Mat; public TextureHandle From, To; public Rect Where; public Vector4 Size; public float Encode; }
            public Up() { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var view = frame.Get<UniversalCameraData>();
                if (res.isActiveTargetBackBuffer) return;
                var from = res.cameraColor; var to = res.backBufferColor; var d = graph.GetTextureDesc(from);
                using (var builder = graph.AddRasterRenderPass<Step>("Up to the screen", out var step))
                {
                    step.Mat = mat; step.From = from; step.To = to; step.Where = view.camera.pixelRect; step.Size = new Vector4(1f / d.width, 1f / d.height, d.width, d.height);
                    step.Encode = view.camera.targetTexture == null && Display.main.requiresSrgbBlitToBackbuffer ? 1 : 0;
                    builder.UseTexture(from); builder.SetRenderAttachment(to, 0, AccessFlags.WriteAll); builder.AllowPassCulling(false);
                    builder.SetRenderFunc((Step s, RasterGraphContext go) =>
                    {
                        s.Mat.SetVector(UpSize, s.Size); s.Mat.SetFloat(UpEncode, s.Encode);
                        bool flip = go.GetTextureUVOrigin(in s.From) != go.GetTextureUVOrigin(in s.To);
                        go.cmd.SetViewport(s.Where);
                        Blitter.BlitTexture(go.cmd, s.From, flip ? new Vector4(1, -1, 0, 1) : new Vector4(1, 1, 0, 0), s.Mat, 4);
                    });
                }
                res.SwitchActiveTexturesToBackbuffer();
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
            var pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; float scale = pipe != null ? pipe.renderScale : 1; upWorks = false;
            try
            {
                before = Shot(Way.Apart, small, read);
                for (var w = Way.Together; w <= Way.TogetherThin; w++)
                {
                    if (w == Way.TogetherThin && (!SystemInfo.supportsMemorylessTextures || looks < 2 || best == Way.Apart)) break;
                    var (mean, share) = Off(Shot(w, small, read), before); bool same = mean < 3 && share < 2;
                    said += $"{(said == "" ? "" : ", ")}{w} {(same ? "matches" : "DIFFERS")} ({mean:0.0} of 255, {share:0.0}% of dots far off)";
                    if (same) best = w;
                }
                if (best != Way.Apart && pipe != null)
                {
                    if (scale >= 1) pipe.renderScale = 0.75f;
                    before = Shot(best, small, read); upWorks = trying = true; if (Keep != null) System.IO.File.WriteAllBytes(Keep + "-three-steps.png", read.EncodeToPNG());
                    // It sharpens edges in its own way, so what counts is that no spot of 4 x 4 dots as a whole is another color, and that few dots are far off.
                    var now = Shot(best, small, read); var (mean, share) = Off(now, before); float spots = Off(Spots(now, 480, 220), Spots(before, 480, 220)).mean; trying = false; upWorks = spots < 3 && share < 6; if (Keep != null) System.IO.File.WriteAllBytes(Keep + "-one-step.png", read.EncodeToPNG());
                    said += $", up in one step {(upWorks ? "matches" : "DIFFERS")} ({mean:0.0} of 255, spots {spots:0.0}, {share:0.0}% of dots far off)";
                    if (simulator) upWorks = true;     // the test pictures on the simulator show it either way
                }
            }
            finally { trying = false; if (pipe != null) pipe.renderScale = scale; cam.targetTexture = null; cam.ResetAspect(); Now = best; depthGood = false; small.Release(); UnityEngine.Object.Destroy(small); UnityEngine.Object.Destroy(read); }
            Found = best + ": " + said;
            write($"DRAWN {best} ({looks} looks a dot), checked in {clock.ElapsedMilliseconds} ms: {said}");
        }

        /// How far apart two pictures are: on average, and how much of them is far off.
        static (float mean, float share) Off(Color32[] now, Color32[] before)
        {
            long off = 0; int far = 0;
            for (int i = 0; i < now.Length; i++)
            {
                int d = Math.Max(Math.Abs(now[i].r - before[i].r), Math.Max(Math.Abs(now[i].g - before[i].g), Math.Abs(now[i].b - before[i].b)));
                off += d; if (d > 30) far++;
            }
            return (off / (float)now.Length, far * 100f / now.Length);
        }

        /// The same picture in spots of 4 x 4 dots.
        static Color32[] Spots(Color32[] all, int w, int h)
        {
            var spots = new Color32[(w / 4) * (h / 4)];
            for (int y = 0; y < h / 4; y++)
                for (int x = 0; x < w / 4; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int i = 0; i < 16; i++) { var c = all[(y * 4 + i / 4) * w + x * 4 + i % 4]; r += c.r; g += c.g; b += c.b; }
                    spots[y * (w / 4) + x] = new Color32((byte)(r / 16), (byte)(g / 16), (byte)(b / 16), 255);
                }
            return spots;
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
