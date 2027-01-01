using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Work you do with your hands in the suit story: the tool in your hand, and in the lab the piece itself on the table.
    public partial class Life
    {
        GameObject toolHeld, benchPiece; Transform toolTurn, toolFlame; GunHold toolGrip; string toolIs, benchFor; int toolDone; float toolHitAt = -9; Vector3 benchAt;

        /// Which piece of which suit lies on the table for each job, by how the job's line starts. Suit 0 is the cell on its own.
        static readonly (string Job, int Suit, string[] Parts)[] BenchJobs =
        {
            ("Fold the first plate", 1, new[] { "Chest" }), ("Set the wing hinges", 1, new[] { "WingL", "BladeL0", "BladeL1" }), ("Pour the cell", 0, null), ("Straighten the wing", 1, new[] { "WingL", "BladeL0", "BladeL1" }), ("Weld it back", 1, new[] { "WingL", "BladeL0", "BladeL1" }),
            ("Roll the long plates", 2, new[] { "ThighL" }), ("Line up the feather", 2, new[] { "WingL", "BladeL0", "BladeL1", "BladeL2" }), ("Smoke the plates", 3, new[] { "Chest" }), ("Shut the cell", 0, null), ("Line the wing", 3, new[] { "WingL", "BladeL0", "BladeL1" }),
            ("Ring the cell", 0, null), ("Line the hood", 4, new[] { "Head" }), ("Put spikes", 4, new[] { "FootL", "FootR" }), ("Hang the arms", 5, new[] { "ForeArmL" }), ("Three cells", 0, null), ("Load the boxes", 5, new[] { "ShoulderL" }),
            ("Beat out the helmet", 6, new[] { "Head" }), ("Pack the seals", 6, new[] { "Chest" }), ("Fit the screws", 6, new[] { "ShinL" }), ("Put it together", 7, new[] { "Chest" }), ("Seat the cell", 0, null), ("Lay the copper", 7, new[] { "WingL", "BladeL0", "BladeL1", "BladeL2" })
        };

        void ToolTick(float dt)
        {
            bool lab = workOn && !InMine && Lab.At == Lab.Level.Below; string goal = workOn && chipText != null ? chipText.text : null;
            if (lab) { if (benchFor != goal) LayPiece(goal); if (benchPiece != null) workSee = benchAt; SeeRing(); } else { if (benchPiece != null && !workOn) { Destroy(benchPiece); benchPiece = null; } if (!workOn) benchFor = null; if (!InMine && seeRing != null) SeeRing(); }

            string want = workOn && !cuffed && !muleOn && !suitOn && !sceneOn && mineLoad == null && workHits > 1 && torchHeld == null && Flat(workAt - You.transform.position).magnitude < workReach + 1 ? ToolFor(workIcon, workWord) : null;
            if (want != toolIs || want != null && toolHeld == null) { if (toolHeld != null) Destroy(toolHeld); toolHeld = null; toolIs = want; toolDone = workDone; if (want != null && You.Look != null && You.Look.Hand != null) PickUpTool(want); }
            if (toolHeld == null) return; if (workDone != toolDone) { if (workDone > toolDone) toolHitAt = Time.time; toolDone = workDone; }
            var to = (workSee ?? workAt + Vector3.up * 0.95f) - You.Head; toolGrip.Pitch = Mathf.Clamp(-Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg, -30, 50); float age = Time.time - toolHitAt; bool busy = age < 0.4f;
            // Every press is a blow, a turn or a burst.
            float k = busy ? Mathf.Sin(Mathf.Clamp01(age / 0.36f) * Mathf.PI) : 0; if (toolIs == "hammer") toolTurn.localRotation = Quaternion.Euler(Mathf.Lerp(-34, 26, k), 0, 0); else if (toolIs == "wrench") toolTurn.localRotation = Quaternion.Euler(0, 0, -20 + 70 * k); else if (toolIs == "drill") { toolTurn.Rotate(0, 0, busy ? 1900 * dt : 0, Space.Self); if (busy) toolGrip.Fired(dt); } else if (toolIs == "rod") toolTurn.localRotation = Quaternion.Euler(18 + 9 * Mathf.Sin(age * 9) * (busy ? 1 : 0), 12 * Mathf.Cos(age * 9) * (busy ? 1 : 0), 0);
            if (toolFlame != null) { float n = Mathf.PerlinNoise(Time.time * 23, 0.7f); toolFlame.localScale = new Vector3(1, 1, busy ? 0.95f + 0.4f * n : 0.32f + 0.1f * n); toolFlame.localRotation = Quaternion.Euler(Rig.Eyes ? -13 : 6, 0, 0); }
            if (busy && !Rig.Eyes) { var way = Flat(to); if (way.sqrMagnitude > 0.04f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(way), dt * 8); }
        }

        static string ToolFor(string icon, string word) => word == "Hit" || word == "Beat" ? "hammer" : word == "Hit it" || word == "Cut" ? null : icon == "fire" ? "torch" : icon == "redo" ? "rod" : icon == "wrench" || icon == "drill" ? icon : null;

        void PickUpTool(string kind)
        {
            toolHeld = new GameObject("Tool in hand"); toolHeld.transform.SetParent(transform, false); toolTurn = new GameObject("Tool").transform; toolTurn.SetParent(toolHeld.transform, false); toolFlame = null; Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var k = new Kit();
            Material steel = Shapes.Mat(Shapes.Hex("#9A9DA0"), 0.75f), dark = Shapes.Mat(Shapes.Hex("#2A2725"), 0.25f), wood = Shapes.Mat(Shapes.Hex("#8A5E38"), 0.3f), brass = Shapes.Mat(Shapes.Hex("#B98A3C"), 0.7f);
            if (kind == "torch") { TorchShape(toolTurn, false); toolFlame = new GameObject("Flame").transform; toolFlame.SetParent(toolTurn, false); toolFlame.localPosition = V(0, -0.006f, 0.388f); toolFlame.localRotation = Quaternion.Euler(6, 0, 0); k.Tube(Shapes.Glow(new Color(0.75f, 0.92f, 1f) * 2.2f), Vector3.zero, V(0, 0, 0.09f), 0.009f, 8, true, 0.001f); k.Tube(Shapes.Glow(new Color(0.12f, 0.42f, 1f) * 1.4f), Vector3.zero, V(0, 0, 0.24f), 0.016f, 8, false, 0.001f); k.Build(toolFlame, "Fire", false, true); }
            else
            {
                if (kind == "hammer") { k.Tube(wood, V(0, 0, -0.09f), V(0, 0.004f, 0.27f), 0.015f, 10, true, 0.012f); k.Tube(steel, V(0, 0.055f, 0.265f), V(0, -0.045f, 0.265f), 0.019f, 10); k.Tube(steel, V(0, -0.045f, 0.265f), V(0, -0.068f, 0.265f), 0.026f, 14); k.Tube(steel, V(0, 0.055f, 0.265f), V(0, 0.095f, 0.265f), 0.019f, 10, true, 0.005f); }
                else if (kind == "wrench") { k.Tube(steel, V(0, 0, -0.10f), V(0, 0, 0.22f), 0.011f, 8); k.Tube(steel, V(0, 0, -0.12f), V(0, 0, -0.10f), 0.021f, 12); foreach (int s in new[] { -1, 1 }) { k.Tube(steel, V(0, 0, 0.215f), V(s * 0.026f, 0, 0.245f), 0.012f, 8); k.Tube(steel, V(s * 0.026f, 0, 0.24f), V(s * 0.020f, 0, 0.285f), 0.011f, 8, true, 0.007f); } }
                else if (kind == "rod") { k.Tube(steel, V(0, 0, -0.30f), V(0, 0, 1.05f), 0.011f, 10); k.Tube(dark, V(0, 0, -0.32f), V(0, 0, 0.05f), 0.016f, 10); k.Tube(steel, V(0, 0, 1.05f), V(0, -0.02f, 1.13f), 0.028f, 10); }
                else
                {
                    // The body of the drill stays still in your hand. Only the bit turns.
                    var b = new Kit(); b.Tube(dark, V(0, -0.115f, -0.055f), V(0, 0.01f, -0.025f), 0.021f, 12); b.Tube(brass, V(0, 0.034f, -0.085f), V(0, 0.034f, 0.095f), 0.031f, 16); b.Tube(dark, V(0, 0.034f, -0.105f), V(0, 0.034f, -0.085f), 0.027f, 16); b.Box(dark, V(0, -0.135f, -0.052f), V(0.055f, 0.045f, 0.095f)); b.Build(toolHeld.transform, "Drill", true, true); toolTurn.localPosition = V(0, 0.034f, 0.095f);
                    k.Tube(steel, Vector3.zero, V(0, 0, 0.045f), 0.021f, 8, true, 0.014f); k.Tube(steel, V(0, 0, 0.045f), V(0, 0, 0.13f), 0.0055f, 6);
                }
                k.Build(toolTurn, "Tool", true, true);
            }
            toolHeld.AddComponent<GunTag>().Gun = Mathf.Max(0, Array.FindIndex(Arms.Guns, g => !g.Long)); toolGrip = toolHeld.AddComponent<GunHold>(); toolGrip.Hand = You.Look.Hand; toolGrip.Owner = You.transform; toolGrip.SightLine = 0.12f; toolGrip.Raise = 1; toolGrip.Solo = kind != "rod" && kind != "torch"; if (InMine) LightUp(toolHeld.GetComponentsInChildren<Renderer>(true), You.transform.position);
        }

        /// The piece you're working on, on the near edge of the round table.
        void LayPiece(string goal)
        {
            benchFor = goal; if (benchPiece != null) Destroy(benchPiece); benchPiece = null; int at = goal == null ? -1 : Array.FindIndex(BenchJobs, j => goal.StartsWith(j.Job)); if (at < 0) return; var job = BenchJobs[at];
            var table = Manor.At(3.5f, -97.6f, Lab.Deck + 1.03f); var way = Flat(workAt - table).normalized; var spot = table + way * 0.72f; var g = benchPiece = new GameObject("On the table"); g.transform.SetParent(transform, false); g.transform.position = spot;
            if (job.Parts == null)
            {
                var k = new Kit(); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Material copper = Shapes.Mat(Shapes.Hex("#B06B3E"), 0.7f), steel = Shapes.Mat(Shapes.Hex("#5A5D60"), 0.6f), hot = Shapes.Glow(new Color(2.6f, 1.25f, 0.42f)); int n = goal.StartsWith("Three") ? 3 : 1;
                for (int i = 0; i < n; i++) { float x = (i - (n - 1) * 0.5f) * 0.24f; k.Tube(steel, V(x, 0, 0), V(x, 0.05f, 0), 0.095f, 20); k.Tube(hot, V(x, 0.05f, 0), V(x, 0.27f, 0), 0.062f, 20); for (int r = 0; r < 4; r++) k.Tube(copper, V(x, 0.075f + r * 0.055f, 0), V(x, 0.087f + r * 0.055f, 0), 0.080f, 20); k.Tube(steel, V(x, 0.27f, 0), V(x, 0.31f, 0), 0.078f, 20, true, 0.05f); for (int a = 0; a < 3; a++) { float t = a * 2.094f; k.Tube(steel, V(x + Mathf.Cos(t) * 0.086f, 0.03f, Mathf.Sin(t) * 0.086f), V(x + Mathf.Cos(t) * 0.086f, 0.29f, Mathf.Sin(t) * 0.086f), 0.007f, 6); } }
                k.Build(g.transform, "Cell", true, true); benchAt = spot + Vector3.up * 0.2f; return;
            }
            // The real piece, off the real suit: everything else of it stays hidden.
            var s = Suit.Build(g.transform, spot, Yaw(way), job.Suit); s.enabled = false; foreach (var c in s.GetComponentsInChildren<Collider>(true)) c.enabled = false; foreach (var l in s.GetComponentsInChildren<Light>(true)) l.enabled = false; Bounds? box = null;
            foreach (var r in s.GetComponentsInChildren<Renderer>(true)) { bool show = r is MeshRenderer && Array.Exists(job.Parts, p => r.name == p + " shape"); r.enabled = show; if (!show) continue; if (box == null) box = r.bounds; else { var b = box.Value; b.Encapsulate(r.bounds); box = b; } }
            if (box == null) { Debug.LogError("[PocketPet] Nothing to put on the table for \"" + goal + "\""); return; } s.transform.position += spot + Vector3.up * box.Value.extents.y - box.Value.center; benchAt = spot + Vector3.up * Mathf.Min(box.Value.extents.y, 0.4f);
        }
    }
}
