using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Under the ice off Norrhamn (Tools/blender/mine/ice.py): the bed of the fjord, the ice over it, and the freighter Halvard,
    /// lying broken in two at forty meters. What's solid is kept as half-meter blocks, since down here there's no floor plan:
    /// you go in through a hatch in a wall that has become a floor. Heights are from the water's surface, which is zero.
    public partial class Workplace
    {
        public const float IceW = 144, IceD = 216; const int IceX = 288, IceZ = 432, IceY = 96; byte[] iceBlocks; WarGround iceTop;
        Transform icePlate; Material icePlateHot; float icePlateCut; Quaternion icePlateTurn; Vector3 icePlateAt; float icePlateFell = -1;
        /// The middle of the surface, before the shelf the hole is over.
        public Vector3 IceO => O + new Vector3(72, 0, 6);
        public Vector3 IceSpot(string name, int which = 0) => IceO + War.Spot(name, which);

        void UnderIce()
        {
            BaseName = "Under the ice"; TownName = "Norrhamn"; War = WarGround.Put(root, "ice", IceO); iceTop = WarGround.Put(root, "icetop", IceO);
            var f = Resources.Load<TextAsset>("PocketPet/War/ice/vox"); if (f == null) Debug.LogError("[PocketPet] The wreck's blocks are missing.");
            else
            {
                iceBlocks = new byte[IceX * IceZ * IceY / 8]; var raw = f.bytes; Resources.UnloadAsset(f);
                using (var on = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(raw, 14, raw.Length - 14), System.IO.Compression.CompressionMode.Decompress)) { int at = 0, n; while (at < iceBlocks.Length && (n = on.Read(iceBlocks, at, iceBlocks.Length - at)) > 0) at += n; }
            }
            // The day, at the top of the hole you came in by.
            var day = new Material(Shapes.Glow(new Color(0.62f, 0.90f, 0.96f) * 1.5f)); iceOwn.Add(day); var k = new Kit(); var c = IceSpot("hole"); const int S = 22; for (int i = 0; i < S; i++) { Vector3 R(int j) { float a = j * Mathf.PI * 2 / S; return c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (3.7f + 0.5f * Mathf.Sin(j * 2.3f)); } k.Tri(day, c, R(i), R(i + 1), Vector2.zero, Vector2.right, Vector2.up); k.Tri(day, c, R(i + 1), R(i), Vector2.zero, Vector2.right, Vector2.up); } k.Build(root, "Daylight", false, false);
            BuildIcePlate(); entryAt = centerAt = c + Vector3.down * 3.2f;
        }
        readonly List<Object> iceOwn = new List<Object>();
        void IceAway() { foreach (var o in iceOwn) if (o != null) Destroy(o); iceOwn.Clear(); }

        /// Is this block solid? Everything past the edges is.
        public bool Ice(Vector3 p)
        {
            var q = p - IceO; int x = Mathf.FloorToInt((q.x + 72) * 2), z = Mathf.FloorToInt((q.z + 6) * 2), y = Mathf.FloorToInt((q.y + 48) * 2); if (iceBlocks == null) return false; if (x < 0 || z < 0 || y < 0 || x >= IceX || z >= IceZ) return true; if (y >= IceY) return Flat2(q).magnitude > 3.6f;
            int i = (x * IceZ + z) * IceY + y; if (InDoorway(p)) return PlateInWay(p); if ((iceBlocks[i >> 3] & (0x80 >> (i & 7))) != 0) return true; return PlateInWay(p);
        }
        static Vector2 Flat2(Vector3 q) => new Vector2(q.x, q.z - 14);
        float IceFloor(Vector3 p) { p.y += 0.4f; for (; p.y > IceO.y - 48; p.y -= 0.5f) if (Ice(p)) return Mathf.Ceil((p.y - IceO.y) * 2) / 2 + IceO.y; return IceO.y - 48; }
        float IceRoof(Vector3 p) { for (; p.y < IceO.y; p.y += 0.5f) if (Ice(p)) return Mathf.Floor((p.y - IceO.y) * 2) / 2 + IceO.y; return IceO.y + 4; }
        public bool IceClear(Vector3 a, Vector3 b) { float len = Vector3.Distance(a, b); for (float d = 0.4f; d < len - 0.4f; d += 0.4f) if (Ice(Vector3.Lerp(a, b, d / len))) return false; return true; }
        Vector3 IceCamera(Vector3 look, Vector3 cam, float len)
        {
            float ok = 0.12f; for (float d = 0.3f; d <= len; d += 0.15f) { var p = Vector3.Lerp(look, cam, d / len); if (Ice(p) || Ice(p + Vector3.up * 0.25f) || Ice(p + Vector3.down * 0.25f) || Ice(p + Vector3.right * 0.25f) || Ice(p + Vector3.left * 0.25f)) break; ok = d; } return Vector3.Lerp(look, cam, ok / len);
        }
        /// Room for something round this big, here?
        public bool IceRoom(Vector3 p, float r) { if (Ice(p)) return false; for (int i = 0; i < 3; i++) { var o = Vector3.zero; o[i] = r; if (Ice(p + o) || Ice(p - o)) return false; } if (r > 0.8f) for (int i = 0; i < 8; i++) if (Ice(p + new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1) * r * 0.6f)) return false; return true; }
        /// The nearest open water to a spot.
        public Vector3 IceFree(Vector3 p, float r) { if (IceRoom(p, r)) return p; for (float far = 0.3f; far < 9; far += 0.3f) for (int i = 0; i < 26; i++) { float a = i * 2.4f, y = 1 - (i + 0.5f) / 13; var q = p + new Vector3(Mathf.Cos(a) * Mathf.Sqrt(1 - y * y), y, Mathf.Sin(a) * Mathf.Sqrt(1 - y * y)) * far; if (IceRoom(q, r)) return q; } return p; }

        // ---------- The plate somebody welded across the engine room door ----------

        public Vector3 PlateAt => icePlateAt; public bool PlateOpen => icePlateFell >= 0; public float PlateCut => icePlateCut;
        void BuildIcePlate()
        {
            icePlateAt = IceSpot("door"); var along = (IceSpot("hold") - icePlateAt).normalized; var up = Vector3.ProjectOnPlane(IceSpot("hatch") - IceSpot("hold"), along).normalized; icePlateTurn = Quaternion.LookRotation(along, up);
            icePlate = new GameObject("Welded plate").transform; icePlate.SetParent(root, false); icePlate.SetPositionAndRotation(icePlateAt + along * 0.35f, icePlateTurn); var k = new Kit { Chart = true }; Material steel = Shapes.Mat(Shapes.Hex("#5B5F5C"), 0.35f), rib = Shapes.Mat(Shapes.Hex("#3E4546"), 0.4f), rust = Shapes.Mat(Shapes.Hex("#6B4630"), 0.12f); icePlateHot = new Material(Shapes.Glow(new Color(0.16f, 0.13f, 0.11f))); iceOwn.Add(icePlateHot);
            k.Box(steel, Vector3.zero, new Vector3(2.3f, 2.9f, 0.05f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(rib, new Vector3(e * 0.55f, 0, 0.06f), new Vector3(0.09f, 2.7f, 0.09f), 0, 0.5f, true, true); k.Box(rib, new Vector3(0, e * 0.85f, 0.06f), new Vector3(2.1f, 0.09f, 0.08f), 0, 0.5f, true, true); k.Box(rust, new Vector3(e * 0.8f, -0.9f, 0.03f), new Vector3(0.35f, 0.7f, 0.012f), 0, 0.5f, true, true); }
            // The weld round the edge: that's what the flame goes along.
            var old = new System.Random(4); for (int i = 0; i < 74; i++) { float t = i / 74f * 10.4f; var p = t < 2.3f ? new Vector3(t - 1.15f, 1.45f) : t < 5.2f ? new Vector3(1.15f, 1.45f - (t - 2.3f)) : t < 7.5f ? new Vector3(1.15f - (t - 5.2f), -1.45f) : new Vector3(-1.15f, -1.45f + (t - 7.5f)); float s = 0.045f + (float)old.NextDouble() * 0.03f; k.Box(icePlateHot, p + new Vector3(0, 0, 0.03f), new Vector3(s * 1.9f, s * 1.9f, s), 0, 0.5f, true, true); }
            k.Build(icePlate, "Plate", true, true);
        }
        /// The doorway behind it. The blocks are half a meter and the ship leans, so they'd leave less of a gap than you see.
        bool InDoorway(Vector3 p) { if (icePlate == null || (p - icePlateAt).sqrMagnitude > 5) return false; var q = Quaternion.Inverse(icePlateTurn) * (p - icePlateAt); return Mathf.Abs(q.z) < 1 && Mathf.Abs(q.x) < 1.3f && Mathf.Abs(q.y) < 1.3f; }
        bool PlateInWay(Vector3 p) { if (icePlate == null || PlateOpen) return false; var q = Quaternion.Inverse(icePlateTurn) * (p - icePlate.position); return Mathf.Abs(q.z) < 0.35f && Mathf.Abs(q.x) < 1.2f && Mathf.Abs(q.y) < 1.5f; }
        /// A flame or a fist on it. True if it was there.
        public bool HitPlate(Vector3 at, float much, bool cut)
        {
            if (icePlate == null || PlateOpen) return false; var q = Quaternion.Inverse(icePlateTurn) * (at - icePlate.position); if (Mathf.Abs(q.z) > (cut ? 0.4f : 1.2f) || Mathf.Abs(q.x) > 1.4f || Mathf.Abs(q.y) > 1.7f) return false;
            if (cut) icePlateCut = Mathf.Min(1, icePlateCut + much * 0.055f); Shapes.SetColor(icePlateHot, Color.Lerp(new Color(0.16f, 0.13f, 0.11f), new Color(4, 1.9f, 0.6f), icePlateCut)); if (icePlateCut >= 1) icePlateFell = 0; return true;
        }
        /// It tips into the dark and sinks, slowly, the way steel does down there.
        public void PlateTick(float dt)
        {
            if (icePlateFell < 0 || icePlateFell > 4 || icePlate == null) return; icePlateFell += dt; icePlate.position += (Vector3.down * 0.55f - icePlateTurn * Vector3.forward * 0.5f) * dt * Mathf.Clamp01(icePlateFell) * Mathf.Clamp01(3.2f - icePlateFell); icePlate.rotation = icePlateTurn * Quaternion.Euler(-Mathf.SmoothStep(0, 74, icePlateFell / 3.2f), 0, 6 * icePlateFell); Shapes.SetColor(icePlateHot, Color.Lerp(new Color(4, 1.9f, 0.6f), new Color(0.2f, 0.12f, 0.09f), icePlateFell / 3));
        }
    }
}
