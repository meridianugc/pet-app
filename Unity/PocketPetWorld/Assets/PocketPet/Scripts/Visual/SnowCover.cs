using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// A small map of the roofs around you, seen from above. Snow reads it to know what lies under a roof, an awning or
    /// a bridge and stays bare. Only there while snow lies on the ground, and drawn again every few steps, a few shapes a frame.
    public static class SnowCover
    {
        const float Wide = 150, Again = 14; const int Pixels = 512, AFrame = 90;
        static RenderTexture shown, next; static CommandBuffer cmd; static Material mat;
        static readonly List<Renderer> over = new List<Renderer>(); static readonly List<Material> mats = new List<Material>();
        static int done = -1; static Vector3 drawnAt = Vector3.one * 1e6f, nextAt; static float due;
        static readonly int MapId = Shader.PropertyToID("_CoverMap"), AtId = Shader.PropertyToID("_CoverAt"), FromId = Shader.PropertyToID("_CoverFrom");

        /// The town changed (a roof lifted off, a house moved): look again.
        public static void Stale() => drawnAt = Vector3.one * 1e6f;

        /// at: where you stand. all: the whole map now, for test pictures.
        public static void Tick(Vector3 at, float deep, bool all = false)
        {
            if (deep <= 0.001f)
            {
                if (shown != null) { shown.Release(); next.Release(); Object.Destroy(shown); Object.Destroy(next); shown = next = null; done = -1; Stale(); Shader.SetGlobalVector(AtId, Vector4.zero); }
                return;
            }
            if (mat == null) { var kept = Resources.Load<Material>("PocketPet/Grass"); if (kept == null || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat)) return; mat = new Material(kept) { name = "Roofs" }; }
            if (shown == null) { shown = New(); next = New(); cmd ??= new CommandBuffer { name = "Roofs from above" }; }
            var off = at - drawnAt;
            if (done < 0)
            {
                if (new Vector2(off.x, off.z).magnitude < Again && Mathf.Abs(off.y) < 2.5f || !all && Time.unscaledTime < due) return;
                nextAt = at; Meadow.Overhead(at, Wide / 2, at.y + 1.6f, over); done = 0;
                cmd.Clear(); cmd.SetRenderTarget(next); cmd.ClearRenderTarget(true, true, new Color(-1000, 0, 0, 0)); Graphics.ExecuteCommandBuffer(cmd);
            }
            int stop = all ? over.Count : Mathf.Min(over.Count, done + AFrame);
            cmd.Clear(); cmd.SetRenderTarget(next); cmd.SetGlobalVector(FromId, new Vector4(nextAt.x, nextAt.z, 1 / Wide, nextAt.y - 30));
            for (; done < stop; done++)
            {
                var r = over[done]; if (r == null) continue;
                r.GetSharedMaterials(mats);
                for (int i = 0; i < mats.Count; i++) if (mats[i] != null && mats[i].renderQueue < 2900) cmd.DrawRenderer(r, mat, i, 2);
            }
            Graphics.ExecuteCommandBuffer(cmd);
            if (done < over.Count) return;
            done = -1; due = Time.unscaledTime + 0.8f; drawnAt = nextAt; (shown, next) = (next, shown); over.Clear();
            Shader.SetGlobalTexture(MapId, shown); Shader.SetGlobalVector(AtId, new Vector4(drawnAt.x, drawnAt.z, 1 / Wide, 1));
        }

        static RenderTexture New() => new RenderTexture(Pixels, Pixels, 16, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = "Roofs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
    }
}
