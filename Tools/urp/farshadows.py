"""Changes one file of our own copy of Unity's render pipeline (Tools/urp/copy.sh makes the copy, it's never kept in here):
the two far slices of the sun's shadows are drawn every other picture, by turns, and kept in between. The near two, where
things move past close by, are drawn every time. A slice that's kept goes with the place it was drawn from, so nothing
swims; after a jump, a quick turn or new light everything is drawn at once. The game switches it with _FarShadowsInTurn."""
import sys

path = sys.argv[1] + "/Runtime/Passes/MainLightShadowCasterPass.cs"
text = open(path, encoding="utf-8-sig").read().replace("\r\n", "\n")


def swap(old, new, times=1):
    global text
    if text.count(old) != times:
        sys.exit(f"farshadows: expected {times} of, found {text.count(old)}: {old[:80]}")
    text = text.replace(old, new)


swap("""        // Constants and Statics
""", """        // Pocket Life: the far slices by turns
        private RTHandle m_TurnsTexture;
        private bool m_Turns;
        private int m_Kept, m_Turn, m_Settle, m_LastFrame = -100, m_LastCount;
        private float m_LastDistance;
        private Light m_LastLight;
        private readonly ShadowSliceData[] m_KeptSlices = new ShadowSliceData[k_MaxCascades];
        private readonly Vector4[] m_KeptSpheres = new Vector4[k_MaxCascades];
        private static Material s_ClearSlice;
        private static int s_ClearPass = -1;
        private static readonly int s_InTurn = Shader.PropertyToID("_FarShadowsInTurn"), s_KeptId = Shader.PropertyToID("_FarShadowsKept");

        private void PickTurns(UniversalCameraData cameraData, Light light)
        {
            m_Kept = 0;
            m_Turns = Shader.GetGlobalFloat(s_InTurn) > 0.5f && m_ShadowCasterCascadesCount >= 3 && cameraData.cameraType == CameraType.Game
                && cameraData.renderType == CameraRenderType.Base && cameraData.camera.targetTexture == null;
            if (m_Turns && s_ClearSlice == null)
            {
                s_ClearSlice = Resources.Load<Material>("PocketPet/OnePass");
                s_ClearPass = s_ClearSlice != null ? s_ClearSlice.FindPass("Clear a slice") : -1;
            }
            if (!m_Turns || s_ClearPass < 0) { m_Turns = false; return; }

            bool fresh = ShadowUtils.ShadowRTReAllocateIfNeeded(ref m_TurnsTexture, m_RenderTargetWidth, m_RenderTargetHeight, k_ShadowmapBufferBits, name: "Shadows by turns");
            fresh |= !m_TurnsTexture.rt.IsCreated() || Time.frameCount - m_LastFrame > 4 || m_LastCount != m_ShadowCasterCascadesCount
                || m_LastDistance != cameraData.maxShadowDistance || m_LastLight != light;
            m_LastFrame = Time.frameCount; m_LastCount = m_ShadowCasterCascadesCount; m_LastDistance = cameraData.maxShadowDistance; m_LastLight = light;
            m_Turn ^= 1; if (fresh) m_Settle = 3; else if (m_Settle > 0) m_Settle--;
            for (int i = 2; i < m_ShadowCasterCascadesCount; ++i)
            {
                Vector4 now = m_CascadeSplitDistances[i], was = m_KeptSpheres[i];
                bool near = Mathf.Abs(now.w - was.w) < 0.01f * now.w && (now - was).sqrMagnitude < 2.5f * 2.5f
                    && Vector3.Dot(m_CascadeSlices[i].viewMatrix.GetRow(2), m_KeptSlices[i].viewMatrix.GetRow(2)) > 0.99999f;
                // After a jump the game itself takes a picture or two to show and hide what belongs there.
                if ((i & 1) == m_Turn && !near) m_Settle = 3;
                bool keep = m_Settle == 0 && (i & 1) == m_Turn && near;
                if (keep) { m_Kept |= 1 << i; m_CascadeSlices[i] = m_KeptSlices[i]; m_CascadeSplitDistances[i] = was; }
                else { m_KeptSlices[i] = m_CascadeSlices[i]; m_KeptSpheres[i] = now; }
            }
            Shader.SetGlobalFloat(s_KeptId, Shader.GetGlobalFloat(s_KeptId) + (m_Kept != 0 ? 1 : 0));
        }

        // Constants and Statics
""")
swap("""            m_MainLightShadowmapTexture?.Release();

#if URP""", """            m_MainLightShadowmapTexture?.Release();
            m_TurnsTexture?.Release();

#if URP""")
swap("""            m_CascadeBorder = shadowData.mainLightShadowCascadeBorder;
            m_CreateEmptyShadowmap = false;
""", """            m_CascadeBorder = shadowData.mainLightShadowCascadeBorder;
            m_CreateEmptyShadowmap = false;
            PickTurns(cameraData, light);
""")
swap("""                {
                    Vector4 shadowBias = ShadowUtils""", """                {
                    if (isRenderGraph && (m_Kept & (1 << cascadeIndex)) != 0) continue;
                    if (isRenderGraph && m_Kept != 0)
                    {
                        // The picture still holds the last one: wipe only this slice.
                        cmd.SetViewport(new Rect(m_CascadeSlices[cascadeIndex].offsetX, m_CascadeSlices[cascadeIndex].offsetY, m_CascadeSlices[cascadeIndex].resolution, m_CascadeSlices[cascadeIndex].resolution));
                        cmd.DrawProcedural(Matrix4x4.identity, s_ClearSlice, s_ClearPass, MeshTopology.Triangles, 3);
                    }
                    Vector4 shadowBias = ShadowUtils""")
swap("""                {
                    if (useRenderGraph)
""", """                {
                    if (useRenderGraph && (m_Kept & (1 << cascadeIndex)) != 0) continue;
                    if (useRenderGraph)
""")
swap("""                        builder.UseRendererList(passData.shadowRendererListsHandle[cascadeIndex]);
""", """                        if ((m_Kept & (1 << cascadeIndex)) == 0) builder.UseRendererList(passData.shadowRendererListsHandle[cascadeIndex]);
""")
swap("""                    shadowTexture = UniversalRenderer.CreateRenderGraphTexture(""", """                    if (m_Turns)
                        shadowTexture = graph.ImportTexture(m_TurnsTexture, new ImportResourceParams { clearOnFirstUse = m_Kept == 0, clearColor = Color.black, discardOnLastUse = false });
                    else shadowTexture = UniversalRenderer.CreateRenderGraphTexture(""")
open(path, "w", encoding="utf-8").write(text)
print("farshadows: done")
