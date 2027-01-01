/// Stand-ins for the parts of the game that need Unity's packages (light, voice, two players).
using System; using System.Collections.Generic; using System.Threading.Tasks; using UnityEngine;
namespace PocketPet {
  public class StubParam { public float value; public void Override(float v) => value = v; }
  public class StubColor { public Color value; public void Override(Color v) => value = v; }
  public class ColorAdjustments { public StubParam postExposure = new StubParam(), saturation = new StubParam(), contrast = new StubParam(); public StubColor colorFilter = new StubColor(); }
  public static class Lighting { public static int SmallDots = 3072; public static void SetHigh(float h) { } public static bool FarInTurn { get; set; } public static float FarKept => 0; public static void Phosphor(bool on) { } public static void SliceFor(float room, float own) { }
    public static Light Sun { get; private set; }
    public static ColorAdjustments Grade { get; private set; }
    public static readonly List<Light> Lamps = new List<Light>();
    public static void SetReach(float meters, int tier) { }
    public static void Build(Transform parent, Camera cam) {}
    public static void SetWoozy(float w) {} public static readonly string[] Ways = {}, Trials = {}; public static readonly float[] Scales = { 1, 1, 1 };
    public static void Plain(Camera c) {} public static void FastShade(bool on) {} public static void ShadeAs(int way) {} public static void Sharp(int tier) {} public static void DrawAt(float s) {} public static void Trial(int which) {}
  }
  public static class OnePass { public enum Way { Apart, Together } public static Way Now { get; set; } public static bool Corners = true, HalfCorners = true; public static bool OneUp; public static string Keep; public static string Found = ""; public static System.Collections.IEnumerator Check(Action<string> write) { yield break; } }
  public class CoopLink : IDisposable {
    public enum State { Off, Starting, Waiting, Connected, Failed }
    public State Now { get; private set; } public string Code { get; private set; } = ""; public string Error { get; private set; } = "";
    public bool IsHost { get; private set; } public string LobbyId { get; private set; } = ""; public bool Reconnecting { get; private set; }
    public readonly Queue<string> Inbox = new Queue<string>(); public event Action Joined, Left;
    public void Host(string worldName = "") { Joined?.Invoke(); Left?.Invoke(); } public void Join(string code) {}
    public static Task<List<(string id, string name)>> FindWorlds() => null;
    public void JoinWorld(string lobbyId, string name) {} public void Reconnect() {} public void Tick() {} public void Pretend() {}
    public void Send(string line, bool sure) {} public void Dispose() {}
  }
  public class CoopVoice {
    public enum State { Off, Starting, On, Failed }
    public State Now { get; private set; } public string Error { get; private set; } = ""; public bool Muted { get; private set; }
    public bool MateTalking => false; public bool MateHere => false;
    public void Start(string code, string displayName) {} public void Stop() {} public void SetMuted(bool muted) {}
  }
}

namespace UnityEngine.Rendering.Universal {
  public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
  public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset { public int msaaSampleCount; public int mainLightShadowmapResolution; public float shadowDistance; public float renderScale; public int shadowCascadeCount; protected override UnityEngine.Rendering.RenderPipeline CreatePipeline() => null; }
  public class UniversalAdditionalCameraData : UnityEngine.MonoBehaviour { public AntialiasingMode antialiasing; public bool renderPostProcessing; }
  public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this UnityEngine.Camera c) => null; }
}
