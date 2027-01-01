using UnityEngine;

namespace PocketPet
{
    /// The cutting torch in the mine: it hangs by the gas bottles, you take it, and it burns a plate off a wreck along the
    /// chalk line. Hold the button or keep tapping, or tap the wreck itself.
    public partial class Life
    {
        /// What the button works on, for the ring round it and for a tap on the thing itself.
        Vector3? workSee; Transform seeRing; bool mineHeld;
        GameObject torchHung, torchHeld, torchFlame; GunHold torchGrip; bool hasTorch; float torchLitAt = -9, torchShadeAt; CutPlate cutting;

        // Two of the wrecks in the hall: where they stand and which way they point.
        static readonly Vector3[] Hulks = { new Vector3(52, 58.2f, 0.18f), new Vector3(74, 59.2f, 1.35f) };
        /// A place on a wreck: along it, across it, up.
        Vector3 OnHulk(int n, float along, float across, float up) { var h = Hulks[n]; float c = Mathf.Cos(h.z), s = Mathf.Sin(h.z); return mine.O + new Vector3(h.x + c * along - s * across, up, h.y + s * along + c * across); }
        Vector3 ByHulk(int n, float along, float across) { var p = OnHulk(n, along, across, 0) - mine.O; return Dig(p.x, p.z); }

        class CutPlate
        {
            public Transform T; public GameObject Plate; public LineRenderer Seam; public Renderer[] Skin; public float Done, Cooled; public bool Off;
            const float W = 0.30f, H = 0.215f; public const int Points = 64;
            /// Along the chalk line, 0 to 1, from the lower left corner and round.
            public static Vector3 Line(float k)
            {
                float d = Mathf.Repeat(k, 1.00001f) * 4 * (W + H); if (d < 2 * H) return new Vector3(-W, -H + d, 0.03f); d -= 2 * H; if (d < 2 * W) return new Vector3(-W + d, H, 0.03f); d -= 2 * W; if (d < 2 * H) return new Vector3(W, H - d, 0.03f); d -= 2 * H; return new Vector3(W - d, -H, 0.03f);
            }
            public Vector3 Tip => T.TransformPoint(Line(Mathf.Min(Done, 0.999f)));
        }

        /// The plate that comes off, bolted on with a chalk line round it. Along and across say where on the wreck, and which
        /// way it faces: off the back (across 0) or off a side.
        CutPlate HangPlate(int hulk, float along, float across)
        {
            bool back = Mathf.Abs(across) < 1; var at = OnHulk(hulk, along, across, back ? 1.0f : 1.12f); if (cutting != null && cutting.T != null) { if ((cutting.T.position - at).sqrMagnitude < 0.1f) CutAway(); else cutting.Seam.positionCount = 0; } var o = OnHulk(hulk, 0, 0, 0); var way = Flat(back ? OnHulk(hulk, Mathf.Sign(along), 0, 0) - o : OnHulk(hulk, 0, Mathf.Sign(across), 0) - o).normalized;
            var g = new GameObject("Plate to cut"); g.transform.SetParent(mine.transform, false); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); var c = new CutPlate { T = g.transform };
            Material olive = Shapes.Mat(Shapes.Hex("#5C6643"), 0.35f), rust = Shapes.Mat(Shapes.Hex("#6B3A22"), 0.2f), steel = Shapes.Mat(Shapes.Hex("#8A857C"), 0.6f), black = Shapes.Mat(Shapes.Hex("#151210"), 0.1f), chalk = Shapes.Mat(Shapes.Hex("#EDE7DA"), 0.05f);
            // What it's bolted to stays behind: a scorched frame with the dark inside showing.
            var f = new Kit(); f.Box(black, new Vector3(0, 0, -0.03f), new Vector3(0.62f, 0.45f, 0.02f), Quaternion.identity, Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) { f.Box(rust, new Vector3(s * 0.345f, 0, -0.01f), new Vector3(0.07f, 0.56f, 0.05f), Quaternion.Euler(0, 0, s), Vector2.one, true, true); f.Box(rust, new Vector3(0, s * 0.255f, -0.01f), new Vector3(0.72f, 0.07f, 0.05f), Quaternion.identity, Vector2.one, true, true); f.Box(rust, new Vector3(s * 0.3f, 0, -0.13f), new Vector3(0.05f, 0.3f, 0.22f), Quaternion.identity, Vector2.one, true, true); for (int i = -1; i < 2; i++) f.Tube(steel, new Vector3(s * 0.345f, i * 0.2f, 0.01f), new Vector3(s * 0.345f, i * 0.2f, 0.035f), 0.014f, 6); }
            f.Build(g.transform, "Frame", true, true);
            c.Plate = new GameObject("Plate"); c.Plate.transform.SetParent(g.transform, false); var p = new Kit(); p.Box(olive, Vector3.zero, new Vector3(0.64f, 0.47f, 0.03f), Quaternion.identity, Vector2.one, true, true); p.Box(rust, new Vector3(0.04f, 0.02f, 0.012f), new Vector3(0.34f, 0.22f, 0.012f), Quaternion.Euler(0, 0, 4), Vector2.one, true, true); p.Tube(steel, new Vector3(-0.09f, 0.06f, 0.05f), new Vector3(0.09f, 0.06f, 0.05f), 0.011f, 8); foreach (int s in new[] { -1, 1 }) p.Tube(steel, new Vector3(s * 0.09f, 0.06f, 0.01f), new Vector3(s * 0.09f, 0.06f, 0.055f), 0.011f, 8);
            // Chalk dashes: this is the line.
            for (int i = 0; i < 26; i++) { var a = CutPlate.Line((i + 0.2f) / 26f); var b = CutPlate.Line((i + 0.7f) / 26f); a.z = b.z = 0.018f; if (Mathf.Abs(a.x - b.x) > 0.001f && Mathf.Abs(a.y - b.y) > 0.001f) continue; p.Tube(chalk, a, b, 0.006f, 5); }
            p.Build(c.Plate.transform, "Plate", true, true);
            var l = new GameObject("Seam").AddComponent<LineRenderer>(); l.transform.SetParent(g.transform, false); l.useWorldSpace = false; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthMultiplier = 0.028f; l.numCornerVertices = 2; l.positionCount = 0; c.Seam = l; c.Skin = System.Array.FindAll(g.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer); LightUp(c.Skin, at + way * 0.5f); return cutting = c;
        }
        void CutAway() { if (cutting != null && cutting.T != null) Destroy(cutting.T.gameObject); cutting = null; }

        /// One bite with the flame, n of all of them.
        void CutBite(int n, int all) { if (cutting == null) return; cutting.Done = n / (float)all; torchLitAt = Time.time; CutSparks(cutting.Tip); if (n >= all) { cutting.Off = true; cutting.Plate.SetActive(false); Sfx("impactPlate_heavy_001", 0.7f); Haptics.Hit(0.7f); } }

        static void TorchShape(Transform on, bool hoses)
        {
            Material brass = Shapes.Mat(Shapes.Hex("#B98A3C"), 0.7f), steel = Shapes.Mat(Shapes.Hex("#8A8C8E"), 0.7f), grip = Shapes.Mat(Shapes.Hex("#2A2725"), 0.25f), red = Shapes.Mat(Shapes.Hex("#9A2F24"), 0.3f), blue = Shapes.Mat(Shapes.Hex("#2F5C86"), 0.3f); var k = new Kit(); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            k.Tube(grip, V(0, -0.105f, -0.075f), V(0, 0.005f, -0.03f), 0.019f, 12); k.Tube(brass, V(0, 0.018f, -0.075f), V(0, 0.018f, 0.075f), 0.024f, 14); k.Tube(steel, V(0, 0.018f, 0.075f), V(0, 0.018f, 0.095f), 0.030f, 6); k.Tube(steel, V(0, 0.046f, -0.085f), V(0, 0.056f, 0.06f), 0.006f, 8);
            foreach (int s in new[] { -1, 1 }) { k.Tube(brass, V(s * 0.013f, 0.018f, 0.09f), V(s * 0.011f, 0.018f, 0.30f), 0.0075f, 8); k.Tube(s < 0 ? red : blue, V(s * 0.022f, 0.018f, -0.012f), V(s * 0.047f, 0.018f, -0.012f), 0.013f, 8); }
            k.Tube(brass, V(0, 0.032f, 0.09f), V(0, 0.030f, 0.30f), 0.0065f, 8); k.Tube(brass, V(0, 0.022f, 0.29f), V(0, 0.018f, 0.335f), 0.021f, 12); k.Tube(steel, V(0, 0.018f, 0.33f), V(0, -0.004f, 0.385f), 0.014f, 12, true, 0.009f);
            // Two hoses out of the tail, hanging down.
            if (hoses) foreach (int s in new[] { -1, 1 }) { var a = V(s * 0.012f, 0.012f, -0.075f); for (int i = 1; i <= 9; i++) { float u = i / 9f; var b = V(s * (0.012f + 0.03f * Mathf.Sin(u * 5)), 0.012f - 0.95f * u * u, -0.075f - 0.26f * Mathf.Sin(u * 2.2f)); k.Tube(s < 0 ? red : blue, a, b, 0.0085f, 7); a = b; } }
            k.Build(on, "Torch", true, true);
        }

        /// It hangs from the gas bottles by the wreck, ready to take.
        void HangTorch()
        {
            if (torchHung != null) Destroy(torchHung); hasTorch = false; torchHung = new GameObject("Cutting torch"); torchHung.transform.SetParent(mine.transform, false); torchHung.transform.SetPositionAndRotation(mine.O + new Vector3(55.74f, 1.12f, 55.02f), Quaternion.Euler(8, 250, 0));
            TorchShape(torchHung.transform, true); var k = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#77736D"), 0.5f); k.Tube(steel, new Vector3(0, 0.03f, 0), new Vector3(0, 0.10f, 0), 0.006f, 6); k.Tube(steel, new Vector3(0, 0.10f, 0), new Vector3(0, 0.10f, -0.16f), 0.006f, 6); k.Build(torchHung.transform, "Hook", false, true); LightUp(torchHung.GetComponentsInChildren<Renderer>(true), torchHung.transform.position + Vector3.back * 0.4f);
        }
        void TakeTorch() { if (torchHung != null) Destroy(torchHung); torchHung = null; hasTorch = true; Sfx("metal_hit", 0.4f); AirSounds.Under("hiss", 0.3f); }

        /// In your hands while there's something to cut close by, both hands on it, and the flame at the end of it.
        void TorchTick(float dt)
        {
            bool cut = workOn && workWord == "Cut" && cutting != null && !cutting.Off && hasTorch && !cuffed && !muleOn && mineLoad == null && Flat(workAt - You.transform.position).magnitude < 5 || cutting != null && cutting.Off && Time.time < torchLitAt + 0.1f;
            if (cut && torchHeld == null && You.Look != null && You.Look.Hand != null)
            {
                torchHeld = new GameObject("Torch in hand"); torchHeld.transform.SetParent(transform, false); TorchShape(torchHeld.transform, true); torchHeld.AddComponent<GunTag>().Gun = Mathf.Max(0, System.Array.FindIndex(Arms.Guns, g => !g.Long)); torchGrip = torchHeld.AddComponent<GunHold>(); torchGrip.Hand = You.Look.Hand; torchGrip.Owner = You.transform; torchGrip.SightLine = 0.12f; torchGrip.Raise = 1;
                torchFlame = new GameObject("Flame"); torchFlame.transform.SetParent(torchHeld.transform, false); torchFlame.transform.localPosition = new Vector3(0, -0.006f, 0.388f); torchFlame.transform.localRotation = Quaternion.Euler(6, 0, 0); var k = new Kit(); k.Tube(Shapes.Glow(new Color(0.75f, 0.92f, 1f) * 2.2f), Vector3.zero, new Vector3(0, 0, 0.09f), 0.009f, 8, true, 0.001f); k.Tube(Shapes.Glow(new Color(0.12f, 0.42f, 1f) * 1.4f), Vector3.zero, new Vector3(0, 0, 0.24f), 0.016f, 8, false, 0.001f); k.Build(torchFlame.transform, "Fire", false, true); torchShadeAt = 0;
            }
            if (!cut && torchHeld != null) { Destroy(torchHeld); torchHeld = null; }
            if (torchHeld != null)
            {
                bool hot = Time.time < torchLitAt + 0.5f; float n = Mathf.PerlinNoise(Time.time * 23, 0.4f); torchFlame.transform.localRotation = Quaternion.Euler(Rig.Eyes ? -13 : 6, 0, 0); torchFlame.transform.localScale = new Vector3(1, 1, hot ? 0.95f + 0.4f * n : 0.32f + 0.1f * n); if (hot) torchGrip.Fired(dt * 1.2f); if (hot && !Rig.Eyes && cutting != null) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(Flat(cutting.T.position - You.transform.position)), dt * 8);
                if (cutting != null) { var to = cutting.Tip - You.Head; torchGrip.Pitch = Mathf.Clamp(-Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg, -30, 50); }
                if (Time.time > torchShadeAt) { torchShadeAt = Time.time + 0.2f; LightUp(torchHeld.GetComponentsInChildren<Renderer>(true), You.transform.position); }
            }
            var c = cutting; if (c == null || c.Seam == null) return; int show = Mathf.RoundToInt(c.Done * (CutPlate.Points - 1)) + (c.Done > 0 ? 1 : 0); if (c.Seam.positionCount != show) { c.Seam.positionCount = show; for (int i = 0; i < show; i++) c.Seam.SetPosition(i, CutPlate.Line(i / (CutPlate.Points - 1f) * 0.9999f)); }
            if (c.Off) c.Cooled = Mathf.MoveTowards(c.Cooled, 1, dt / 14); float heat = 1 - c.Cooled; c.Seam.startColor = new Color(1, 0.30f, 0.06f, 0.75f * heat); c.Seam.endColor = Time.time < torchLitAt + 0.4f ? new Color(1, 0.93f, 0.72f, heat) : new Color(1, 0.45f, 0.10f, 0.9f * heat);
        }
        void TorchGone() { if (torchHung != null) Destroy(torchHung); if (torchHeld != null) Destroy(torchHeld); torchHung = torchHeld = null; hasTorch = false; CutAway(); if (seeRing != null) Destroy(seeRing.gameObject); seeRing = null; workSee = null; mineHeld = false; }

        /// A gold ring in the air round the very thing to touch.
        void SeeRing()
        {
            bool on = workOn && workSee != null && !sceneOn && !cuffed && workDone == 0 && (workSee.Value - You.transform.position).magnitude < 16; if (seeRing == null) { if (!on) return; var g = new GameObject("This one"); g.transform.SetParent(mine != null ? mine.transform : transform, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = true; l.positionCount = 36; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthMultiplier = 0.022f; for (int i = 0; i < 36; i++) l.SetPosition(i, new Vector3(Mathf.Cos(i / 36f * 6.2832f), Mathf.Sin(i / 36f * 6.2832f), 0)); seeRing = g.transform; }
            if (seeRing.gameObject.activeSelf != on) seeRing.gameObject.SetActive(on); if (!on) return; var eye = Rig.Cam.transform.position; var to = eye - workSee.Value; float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 4); seeRing.SetPositionAndRotation(workSee.Value + to.normalized * 0.25f, Quaternion.LookRotation(to)); seeRing.localScale = Vector3.one * (0.40f + 0.05f * k); var line = seeRing.GetComponent<LineRenderer>(); line.widthMultiplier = 0.012f + 0.0022f * to.magnitude; line.startColor = line.endColor = new Color(1, 0.78f, 0.34f, 0.5f + 0.4f * k);
        }

        /// Close enough to do the thing the button says.
        bool WorkNear => workOn && !cuffed && !Hud.Busy && Hud.Walking && Flat(workAt - You.transform.position).magnitude < workReach;
        /// A tap on the thing itself does the same as the button.
        bool WorkTap(Vector2 screen)
        {
            if (!WorkNear || muleOn || suitOn) return false; var p = Rig.Cam.WorldToScreenPoint(workSee ?? workAt + Vector3.up); var at = p.z > 0.2f && workSee != null ? new Vector2(p.x, p.y) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); if ((screen - at).magnitude > Screen.height * 0.24f) return false; MinePress(); return true;
        }
    }
}
