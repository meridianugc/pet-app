using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stays after the story. The people who walked out of the mine turn up in the street and know you when they see you;
    /// two of them work in the lab; a board down there fills up with the notes people send; and Mochi has a helmet.
    public partial class Life
    {
        // ---------- In the street ----------

        class Freed { public Avatar A; public Vector3 Home; internal Who W; public string Line; public int Stage; public float Since; }
        Freed caller; float callerAt = 90; int callerLast = -1;

        /// What they were called down there, who they are up here, and what they've been meaning to say.
        static readonly (int bed, string name, string model, int skin, float pitch, string line)[] MineFolk =
        {
            (19, "Nineteen", "Worker_Female", 2, 1.02f, "You held the gate. I'm number nineteen. I'm called Rosa now. I was always called Rosa."),
            (63, "Sixty-three", "Casual3_Male", 3, 0.9f, "I've got a window. I stand at it. My wife thinks I'm mad, and I just stand there."),
            (7, "Seven", "Suit_Male", 0, 0.82f, "I was down there eleven years. Do you know they've changed the money?"),
            (112, "One-twelve", "Casual2_Female", 4, 1.08f, "I started a bakery. We don't put salt in anything. People complain. I don't care."),
            (88, "Eighty-eight", "Casual_Bald", 1, 0.86f, "My boy asked who carried me up. I told him, a lamp with legs."),
            (140, "One-forty", "Casual3_Male", 5, 0.96f, "I drive a bus now. If you ever want to go anywhere on the ground, it's free."),
            (31, "Thirty-one", "Casual3_Female", 2, 1.12f, "I count the steps up to my flat. Forty-two. Every one of them's mine."),
            (201, "Two-oh-one", "Casual_Male", 0, 1, "I'd only been there four days when you came. The others won't let me complain about anything."),
            (55, "Fifty-five", "OldClassy_Female", 3, 0.98f, "They gave us our own names back in an envelope. Imagine. In an envelope."),
            (96, "Ninety-six", "Casual2_Male", 4, 0.93f, "I fix lifts. I know. I know. But somebody has to, and I always check who's in the basement."),
        };
        static readonly string[] ToldFolk = { "It's you! It's actually you. My sister is not going to believe this.", "You're Saltfire. You're shorter without it.", "I had a poster. I've got two posters now.", "Thank you for the bus. I was on the bus." };
        static readonly string[] RumorFolk = { "Did you hear it last night? Over the roofs? My cousin says it's a drone. It isn't a drone.", "Somebody pulled a man out of the bay and left. Didn't even give a name.", "They say it only comes when you need it. I hope I never see it, then." };
        static readonly string[] GaveFolk = { "There were three of them over the bridge this morning. Three!", "My niece has started welding. She's got a drawing on her wall. You wouldn't know anything about that." };

        /// Now and then, when you're on foot in a town with nothing else going on.
        void FreedTick(float dt)
        {
            if (caller != null) { FreedWalks(dt); return; } if (Shooting || (callerAt -= dt) > 0) return; callerAt = 20; if (Save.suits.next <= 22 && Pit.saved == 0 || !StoryFree || WingsOn || InCar || suitOn || Inside || ShopIn != null || Underground || Lab.Down || InMine || Abroad.Here != null || InVilla || You.Sitting || You.Lying || Save.wanted > 0 || !You.gameObject.activeInHierarchy || You.transform.position.z < -5000 || AtHomeLot(You.transform.position) || Hud.Busy) return;
            FreedComes(UnityEngine.Random.Range(0, 1000)); callerAt = UnityEngine.Random.Range(210f, 420f);
        }

        bool FreedComes(int dice)
        {
            var me = You.transform.position; var look = Flat(Rig.Cam.transform.forward).normalized; Vector3 at = default; bool ok = false; for (int i = 0; i < 12 && !ok; i++) { var way = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (25 + i * 6), 0) * look; at = me + way * 17; ok = Town.Walkable(at); for (float s = 2; ok && s < 17; s += 1) ok = Town.Walkable(me + way * s); } if (!ok) return false; at = OnGround(at);
            string[] others = Recalls("end_told") ? ToldFolk : Recalls("end_gave") ? GaveFolk : Recalls("end_rumor") ? RumorFolk : null; Who w; string line; string model; int skin, hair = dice % 7;
            if (others != null && (Pit.saved == 0 || dice % 3 == 0)) { model = new[] { "Casual_Male", "Casual3_Female", "Casual2_Male", "Casual2_Female" }[dice / 3 % 4]; skin = dice % 6; line = others[dice / 3 % others.Length]; w = new Who { Id = "street", Name = "Somebody", Model = model, Color = "#7FB3D5", Voice = model.Contains("Female") ? 1 : 2, Pitch = 1.05f, Rate = 1.05f }; }
            else { if (Pit.saved == 0) return false; int n = Mathf.Clamp(Mathf.CeilToInt(MineFolk.Length * Pit.saved / 206f), 3, MineFolk.Length), i = dice % n; if (i == callerLast) i = (i + 1) % n; callerLast = i; var f = MineFolk[i]; model = f.model; skin = f.skin; line = f.line; w = new Who { Id = "bed" + f.bed, Name = f.name, Model = model, Color = "#D8B27A", Voice = model.Contains("Female") ? 1 : f.pitch < 0.9f ? 3 : 2, Pitch = f.pitch, Rate = 0.98f }; }
            var a = Avatar.Spawn(transform, model, skin, hair, 1 + dice % 9, dice % 5, w.Name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Yaw(at, me), 0)); a.Play("walk", true, true); caller = new Freed { A = a, Home = at, W = w, Line = line }; return true;
        }

        void FreedWalks(float dt)
        {
            var f = caller; if (f.A == null) { caller = null; return; } f.Since += dt; var t = f.A.transform; var me = You.transform.position; var to = Flat((f.Stage == 2 ? f.Home : me) - t.position); if (f.Since > 60 || to.magnitude > 45 || InMine || !You.gameObject.activeInHierarchy && f.Stage < 2 && to.magnitude > 30) { Destroy(f.A.gameObject); caller = null; return; }
            if (f.Stage == 0 || f.Stage == 2)
            {
                if (to.magnitude < (f.Stage == 0 ? 2.1f : 1.2f)) { if (f.Stage == 2) { Destroy(f.A.gameObject); caller = null; return; } f.Stage = 1; f.Since = 0; f.A.Play("victory", true, false); f.A.LookAt = You.Head; if (!InCar && StoryFree) StartCoroutine(Tell(f.W, f.Line, f.A, false)); Haptics.Hit(0.2f); return; }
                var step = to.normalized * Mathf.Min(to.magnitude, 1.7f * dt); var p = t.position + step; if (!Town.Walkable(p)) { if (f.Stage == 0) { f.Stage = 2; return; } Destroy(f.A.gameObject); caller = null; return; } t.SetPositionAndRotation(OnGround(p), Quaternion.Slerp(t.rotation, Quaternion.LookRotation(to), dt * 6)); f.A.Play("walk", false, true); return;
            }
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : t.forward), dt * 5); f.A.LookAt = You.Head; if (f.Since > 1.6f) f.A.Play("idle", false, true); if (f.Since > 7.5f) { f.Stage = 2; f.Since = 0; f.A.LookAt = null; }
        }

        // ---------- In the lab ----------

        readonly List<LabFriend> labHands = new List<LabFriend>(); GameObject thanks; int thanksShown = -1;

        /// Two who asked if there was any work going, and the board with the notes on it.
        void LabFolk()
        {
            bool there = AfterOpen && labRoom != null && labRoom.Ready && Lab.Yours && Pit.saved > 60; if (there && labHands.Count == 0) { foreach (var (x, z, m, s, face) in new[] { (9.5f, -92f, "Worker_Female", 2, 40f), (-3.5f, -92.5f, "Casual3_Male", 3, 300f) }) { var at = LabNear(Manor.At(x, z, Lab.Deck)); at.y = Lab.Floor(at); if (float.IsNaN(at.y)) at.y = Lab.Deck; var a = Avatar.Spawn(transform, m, s, s, 9, 1, "From the mine"); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, face, 0)); a.Play("idle", true, true); labHands.Add(new LabFriend { Look = a, At = at, Yaw = face }); } }
            else if (!there && labHands.Count > 0) { foreach (var h in labHands) if (h.Look != null) Destroy(h.Look.gameObject); labHands.Clear(); }
            foreach (var h in labHands) { if (h.Look == null) continue; bool near = Lab.Down && !suitOn && Flat(You.transform.position - h.At).magnitude < 4; h.Look.LookAt = near ? (Vector3?)You.Head : null; h.Look.transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(h.Look.transform.eulerAngles.y, near ? Yaw(h.At, You.transform.position) : h.Yaw, Time.deltaTime * 140), 0); labRoom.Under(h.At, 0.34f); }
            int notes = AfterOpen && labRoom != null && labRoom.Ready && Lab.Yours ? Mathf.Min(28, Save.suits.calls) + 100 * Save.suits.laps.Count : -1; if (notes == thanksShown) return; thanksShown = notes; if (thanks != null) { foreach (var f in thanks.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(thanks); thanks = null; } if (notes >= 0) ThanksBoard(notes % 100);
        }

        static readonly string[] NoteColors = { "#F6E9C8", "#F4C8C0", "#C9E3D3", "#CFE0F2", "#FFF3A8", "#EADCF2" };
        /// Cork in an oak frame on two legs: a note or a drawing for every call, and a medal on a nail for every race.
        void ThanksBoard(int notes)
        {
            var at = LabNear(Manor.At(6.4f, -90.5f, Lab.Deck)); at.y = Lab.Floor(at); if (float.IsNaN(at.y)) at.y = Lab.Deck; thanks = new GameObject("The board"); thanks.transform.SetParent(transform, false); thanks.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0)); var k = new Kit { Chart = true }; Material oak = PocketPet.Surf.Get("planks", "#8A5F3A"), cork = Shapes.Mat(Shapes.Hex("#B98A55"), 0.05f), iron = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f), ink = Shapes.Mat(Shapes.Hex("#3A4660"), 0.1f), red = Shapes.Mat(Shapes.Hex("#C8372D"), 0.5f);
            k.Box(cork, V3(0, 1.45f, 0), V3(2.1f, 1.2f, 0.04f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(oak, V3(e * 1.08f, 1.45f, 0), V3(0.08f, 1.36f, 0.08f), 0, 0.5f, true, true); k.Box(oak, V3(0, 1.45f + e * 0.64f, 0), V3(2.24f, 0.08f, 0.08f), 0, 0.5f, true, true); k.Tube(iron, V3(e * 0.95f, 0.02f, 0), V3(e * 0.95f, 0.8f, 0), 0.022f, 8); k.Tube(iron, V3(e * 0.95f, 0.03f, -0.32f), V3(e * 0.95f, 0.03f, 0.32f), 0.022f, 8); }
            var dice = new System.Random(5); for (int i = 0; i < notes; i++)
            {
                float x = -0.9f + i % 7 * 0.3f + (float)dice.NextDouble() * 0.05f, y = 1.88f - i / 7 * 0.29f + (float)dice.NextDouble() * 0.04f, tilt = (float)dice.NextDouble() * 14 - 7, w = 0.2f + (float)dice.NextDouble() * 0.05f, h = 0.2f; var q = Quaternion.Euler(0, 0, tilt); var m = Shapes.Mat(Shapes.Hex(NoteColors[dice.Next(NoteColors.Length)]), 0.05f); var c = V3(x, y, 0.024f + i % 3 * 0.001f); k.Box(m, c, V3(w, h, 0.003f), q, Vector2.one, true, true);
                if (dice.Next(3) == 0) { k.Box(ink, c + q * V3(0, -0.01f, 0.003f), V3(0.012f, 0.09f, 0.001f), q, Vector2.one); foreach (int e in new[] { -1, 1 }) { k.Box(red, c + q * V3(e * 0.045f, 0.012f, 0.003f), V3(0.085f, 0.018f, 0.001f), q * Quaternion.Euler(0, 0, e * 24), Vector2.one); k.Box(ink, c + q * V3(e * 0.014f, -0.065f, 0.003f), V3(0.01f, 0.04f, 0.001f), q, Vector2.one); } k.Box(ink, c + q * V3(0, 0.045f, 0.003f), V3(0.03f, 0.03f, 0.001f), q, Vector2.one); } else for (int j = 0; j < 4; j++) k.Box(ink, c + q * V3(-0.01f - j % 2 * 0.012f, 0.05f - j * 0.032f, 0.003f), V3(w * (0.72f - j % 2 * 0.14f), 0.007f, 0.001f), q, Vector2.one); k.Tube(red, c + q * V3(0, h * 0.42f, 0.002f), c + q * V3(0, h * 0.42f, 0.02f), 0.011f, 8);
            }
            int hung = 0; for (int i = 0; i < Courses.Length; i++) { int won = LapOf(i) > 0 ? MedalFor(i, LapOf(i)) : -1; if (won < 0) continue; float x = -0.6f + hung++ * 0.4f; var c = SkyMedals[won].c; var gold = Shapes.Mat(c * 0.9f, 0.75f); k.Tube(iron, V3(x, 2.12f, 0.03f), V3(x, 2.12f, 0.09f), 0.007f, 6); foreach (int e in new[] { -1, 1 }) k.Box(e < 0 ? red : ink, V3(x + e * 0.02f, 2.02f, 0.07f + e * 0.002f), V3(0.035f, 0.2f, 0.003f), Quaternion.Euler(0, 0, e * -9), Vector2.one); k.Tube(gold, V3(x, 1.9f, 0.062f), V3(x, 1.9f, 0.078f), 0.062f, 24); k.Tube(gold, V3(x, 1.9f, 0.078f), V3(x, 1.9f, 0.083f), 0.045f, 24); }
            k.Build(thanks.transform, "Board", true, true);
        }

        // ---------- Mochi ----------

        GameObject mochiHat;
        void GiveMochi()
        {
            Save.suits.mochi = true; if (!Shooting) Save.Write(); Sfx("shop_wrench", 0.5f); Haptics.Hit(0.4f); Hud.Say("A helmet, about the size of a grapefruit.", Hud.Gold, 3.4f); LabSays(Ines, "There was a bit of plate left over. It has holes for the ears. I measured while she slept. Don't make a thing of it.", LabInes);
        }

        /// The same white shell and dark visor as yours, with somewhere for the ears to go. It sits on her head and moves with it.
        void MochiTick()
        {
            if (Mochi == null || Save.suits.mochi == (mochiHat != null)) return; if (!Save.suits.mochi) { Destroy(mochiHat); mochiHat = null; return; } var head = FindDeep(Mochi.transform, "Head"); if (head == null) return; if (!Mochi.gameObject.activeInHierarchy) return;
            var t = Mochi.transform; mochiHat = new GameObject("Mochi's helmet"); var h = mochiHat.transform; h.SetPositionAndRotation(head.position + t.up * 0.045f + t.forward * 0.035f, t.rotation); var k = new Kit { Chart = true }; Material shell = Shapes.Mat(Shapes.Hex("#E9E4D8"), 0.62f), trim = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f), copper = Shapes.Mat(Shapes.Hex("#C8743A"), 0.75f), visor = Shapes.Mat(Shapes.Hex("#14181E"), 0.95f), lamp = Shapes.Glow(Shapes.Hex("#FF9A3C"));
            k.Dome(shell, V3(0, 0, -0.01f), 0.108f, 0.092f, 26, 10); k.Ring(trim, V3(0, -0.012f, -0.01f), 0.111f, 0.016f, 30); const int N = 12; Vector3 V_(int i, float y, float r) { float a = Mathf.Lerp(-68, 68, i / (float)N) * Mathf.Deg2Rad; return V3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r - 0.01f); }
            for (int i = 0; i < N; i++) { k.Face(visor, V_(i, 0.012f, 0.114f), V_(i, 0.05f, 0.104f), V_(i + 1, 0.05f, 0.104f), V_(i + 1, 0.012f, 0.114f), Vector2.one); k.Tube(copper, V_(i, 0.052f, 0.104f), V_(i + 1, 0.052f, 0.104f), 0.0035f, 5, false); k.Tube(copper, V_(i, 0.01f, 0.114f), V_(i + 1, 0.01f, 0.114f), 0.0035f, 5, false); }
            foreach (int e in new[] { -1, 1 }) { k.Tube(copper, V3(e * 0.056f, 0.066f, -0.012f), V3(e * 0.064f, 0.082f, -0.014f), 0.034f, 14, true, 0.029f); for (int j = 0; j < 3; j++) k.Box(trim, V3(e * (0.108f - j * 0.004f), 0.03f + j * 0.013f, -0.045f), V3(0.006f, 0.005f, 0.045f), e * 14); k.Tube(trim, V3(e * 0.107f, 0, 0), V3(e * 0.074f, -0.085f, 0.012f), 0.005f, 6); }
            k.Box(copper, V3(0, 0.09f, -0.012f), V3(0.014f, 0.012f, 0.13f)); k.Tube(lamp, V3(0, 0.035f, -0.108f), V3(0, 0.035f, -0.125f), 0.016f, 12); k.Tube(trim, V3(0, 0.035f, -0.1f), V3(0, 0.035f, -0.12f), 0.021f, 12); k.Build(h, "Helmet", true, true); h.SetParent(head, true);
        }
    }
}
