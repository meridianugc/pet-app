using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Lady Vesper's Friday party (every night is Friday to Conrad Vale). Board her with masks on, swim up to the stern in the
    /// dark, or step off the tender as a guest. However you come, you leave by the sea gate on a jet ski, with what was behind
    /// the painting in the owner's cabin.
    public partial class Life
    {
        class VesperGuest { public Avatar Body; public string Role; public Vector3 At; }
        Transform vesperRoot, vesperPicture, vesperSafe, vesperDial, vesperRib, vesperLight; readonly List<GameObject> vesperHaul = new List<GameObject>(); readonly List<VesperGuest> vesperFolk = new List<VesperGuest>(); JewelPerson vesperHand, vesperSteward; int vesperStep; float vesperFolkWait, vesperUninvited; bool vesperParty;
        Car vesperSki; int vesperSkiAt = -1; bool vesperBegun, vesperRang, vesperKnown, vesperOpen, vesperAway; int vesperClicks, vesperTook; float vesperSpin, vesperSweet, vesperTried, vesperSwing, vesperLimit, vesperRide; bool vesperRiding; Vector3 vesperFrom;
        static readonly int[] VesperWorth = { 62000, 48000, 38000, 55000, 34000 }; static readonly string[] VesperThing = { "Cash", "Four watches", "A diamond bracelet", "Gold bars", "Bearer bonds" };

        static Vector3 VS(float u, float y, float v) => Town.Vesper(u, y, v);
        static readonly Vector3 VesperBeach = new Vector3(168, 0, -704.5f);
        static bool OnBoard(Vector3 p) => p.y > -2 && p.y < 2 && Town.OnVesper(p.x, p.z);
        bool VesperHours => Save.minute >= 19 * 60 || Save.minute < 4 * 60;
        bool InVesperCabin(Vector3 p) => p.x > VS(Town.VesperBulk, 0, 0).x && p.z > VS(0, 0, Town.VesperSide).z && OnBoard(p);

        ScorePlan VesperPlan() => new ScorePlan
        {
            Place = "The Lady Vesper", Job = "the yacht job", From = "The bartender",
            Tip = "See the white boat off Main Beach, all lit up? Conrad Vale's. Parties every night, sleeps till noon. Man doesn't trust banks, so guess what's behind the painting in his cabin.",
            CaseHint = "Case her first. The yacht from the beach, then swim out for the stern, the deckhand on the side deck, Vale himself, and the cabin window.", TalkTold = "a yacht",
            Shots = new[] { "The yacht", "The stern platform", "The deckhand", "Conrad Vale", "The cabin window" }, Gear = new[] { 9000, 6000, 14000 }, WayName = new[] { "Boarding", "Swim up", "Guest list" }, WayArt = new[] { "motor-boat", "person-swimming", "cocktail-glass" },
            GearWhat = new[] { "a tender with a quiet engine, two masks and a jet ski", "a black wetsuit, a dry bag and a jet ski", "evening clothes, two invitations and a jet ski" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Safe, ScoreHand.Job.Face }, When = new[] { "after eight at night", "after nine at night", "between eight and midnight" },
            Opener = new[] { "The tender's at the water. Masks when we're on deck.", "Swim to the stern and keep to the sea side. I'll talk you through the dial.", "The tender's waiting. You look expensive. Stay that way." },
            Time = way => way == 0 ? Save.minute >= 20 * 60 || Save.minute < 3 * 60 : way == 1 ? Save.minute >= 21 * 60 || Save.minute < 4 * 60 : Save.minute >= 20 * 60, Front = () => VesperBeach, Start = way => way == 1 ? VS(-2, 0, 0) : VesperBeach, Wait = VesperCurb,
            Snoop = () => vesperStep > 0 && Flat(You.transform.position - VS(10, 0, 0)).magnitude < 75 && VesperHours, Around = () => vesperStep > 0 && Flat(You.transform.position - VS(12, 0, 0)).magnitude < 95, Spot = VesperShot, CanSee = (n, eye) => n != 0 || !OnBoard(You.transform.position), Model = VesperModel,
        };

        Vector3? vesperCurb, vesperDock; float vesperYaw, vesperDockYaw;
        Vector3 VesperCurb()
        {
            if (vesperCurb == null) { vesperCurb = CurbBy(new Vector3(168, 0, -676), out vesperYaw); vesperDock = CurbBy(Town.MarinaDesk + new Vector3(0, 0, 4), out vesperDockYaw); }
            BigScores[3].WaitYaw = vesperAway ? vesperDockYaw : vesperYaw; return vesperAway ? vesperDock.Value : vesperCurb.Value;
        }

        (Vector3 at, float reach) VesperShot(int n) => n == 0 ? (VS(20, 1.5f, 0), 90) : n == 1 ? (VS(-1, 0, 0), 26) : n == 2 ? ((vesperHand?.Body != null ? vesperHand.Body.transform.position : VS(18, 0, -3.7f)) + Vector3.up * 1.3f, vesperParty ? 24 : 0) : n == 3 ? ((VesperOwner?.Body != null ? VesperOwner.Body.transform.position : VS(9.6f, 0, -1.6f)) + Vector3.up * 1.5f, vesperParty ? 24 : 0) : (VS(29, 1.4f, 4.4f), 24);
        VesperGuest VesperOwner => vesperFolk.Find(g => g.Role == "owner");

        // ---------- Aboard, any night ----------

        void VesperTick()
        {
            var me = InCar ? MePos : You.transform.position; float far = Flat(me - VS(20, 0, 0)).magnitude; if (Abroad.Here != null || Inside) far = 999;
            if (vesperStep == 0) { if (far > 170 && !(ScoreOn && sc == 3)) return; VesperProps(); vesperStep = 1; }
            else if (far > 230 && !(ScoreOn && sc == 3)) { VesperGone(); return; }
            bool party = VesperHours; if (party != vesperParty && (!ScoreOn || sc != 3)) { vesperParty = party; vesperStep = 1; foreach (var g in vesperFolk) if (g.Body != null) Destroy(g.Body.gameObject); vesperFolk.Clear(); vesperHand = vesperSteward = null; vesperLight.gameObject.SetActive(party); }
            if (vesperParty && vesperStep <= VesperSpots.Length && (vesperFolkWait -= Time.deltaTime) <= 0) { vesperFolkWait = 0.12f; VesperArrive(vesperStep - 1); vesperStep++; }
            if (vesperParty) VesperGlow(me);
            bool calm = !(ScoreOn && sc == 3 && jobAlarm); if (calm) { if (vesperHand != null) GuardWalk(Time.deltaTime, VesperRounds, 0.95f, vesperHand); if (vesperSteward != null) GuardWalk(Time.deltaTime, VesperService, 0.9f, vesperSteward); }
            // Somebody aboard nobody invited.
            if (ScoreOn || InCar || !vesperParty || !OnBoard(me) || vesperHand?.Body == null) { vesperUninvited = 0; return; }
            float was = vesperUninvited; vesperUninvited += Time.deltaTime; if (was < 3 && vesperUninvited >= 3) NpcLine(vesperHand.Body, "Sir? Ma'am? Whose guest are you?", 3); if (was < 12 && vesperUninvited >= 12) { NpcLine(vesperHand.Body, "Private party. Mind the step.", 3); vesperUninvited = 0; You.ResetAll(); You.Place(VS(-6.5f, 0, 1.5f), 270); Rig.Snap(); Sfx("impactSoft_medium_001", 0.8f); Hud.Say("Over the side you go.", Hud.Coral, 3); }
        }

        /// Under her roof on a party night the lamps bounce off cream and varnish: warm all round, not just under each lamp.
        void VesperGlow(Vector3 me)
        {
            float u = me.x - Town.VesperX, v = me.z - Town.VesperZ; if (u < Town.VesperHouse || u > Town.VesperEnd || v < Town.VesperSide || v > Town.VesperBeam) return;
            float k = Mathf.Clamp01((u - Town.VesperHouse) / 1.5f) * 0.55f; RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#C9AE86"), k); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#A98D68"), k); RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#6F5539"), k);
        }

        void VesperGone() { if (vesperRoot != null) Destroy(vesperRoot.gameObject); vesperRoot = null; vesperFolk.Clear(); vesperHaul.Clear(); vesperHand = vesperSteward = null; vesperStep = 0; vesperParty = false; }

        static readonly Vector3[] VesperRounds = { VS(31.8f, 0, -3.7f), VS(14, 0, -3.7f), VS(9.8f, 0, -3.5f), VS(2.4f, 0, -2.2f), VS(2.4f, 0, 0.4f), VS(2.4f, 0, -2.2f), VS(9.8f, 0, -3.5f), VS(14, 0, -3.7f) };
        static readonly Vector3[] VesperService = { VS(18.6f, 0, 0.2f), VS(23.2f, 0, 0.9f), VS(18.6f, 0, 0.2f), VS(14.0f, 0, 0.4f), VS(10.4f, 0, 0.9f), VS(14.0f, 0, 0.4f) };
        static readonly (string role, string model, float u, float v, float yaw, PocketPet.Gesture.Kind does, int skin, int hair, int top, int bottom)[] VesperSpots =
        {
            ("owner", "Suit_Male", 9.6f, -1.6f, 30, PocketPet.Gesture.Kind.Sip, 1, 6, 9, 9), ("hand", "Security", 31.8f, -3.7f, 270, PocketPet.Gesture.Kind.None, 3, 0, 1, 1), ("steward", "Suit_Female", 18.6f, 0.2f, 90, PocketPet.Gesture.Kind.Cup, 2, 3, 9, 1), ("dj", "Casual3_Male", 11.6f, 3.95f, 180, PocketPet.Gesture.Kind.Type, 4, 2, 6, 1),
            ("barman", "Suit_Male", 5.2f, -4.0f, 0, PocketPet.Gesture.Kind.Pour, 2, 1, 0, 1), ("guest", "Suit_Female", 10.4f, -0.5f, 215, PocketPet.Gesture.Kind.Talk, 0, 4, 7, 7), ("guest", "Casual2_Female", 4.1f, 2.5f, 160, PocketPet.Gesture.Kind.Sip, 3, 5, 10, 2), ("guest", "Suit_Male", 5.1f, 2.3f, 215, PocketPet.Gesture.Kind.Talk, 5, 0, 3, 3),
            ("guest", "Casual3_Female", 8.9f, 1.0f, 200, PocketPet.Gesture.Kind.Clap, 1, 2, 4, 1), ("guest", "Casual2_Male", 7.6f, 1.1f, 150, PocketPet.Gesture.Kind.Sip, 2, 7, 8, 2), ("guest", "Suit_Female", 19.6f, 2.6f, 120, PocketPet.Gesture.Kind.Film, 4, 1, 2, 2), ("guest", "Suit_Male", 21.0f, 1.3f, 20, PocketPet.Gesture.Kind.Sip, 0, 3, 5, 5),
        };

        void VesperArrive(int i)
        {
            var s = VesperSpots[i]; var a = Avatar.Spawn(vesperRoot, s.model, s.skin, s.hair, s.top, s.bottom, s.role == "owner" ? "Conrad Vale" : s.role == "hand" ? "Deckhand" : s.role == "steward" ? "Steward" : "Guest"); a.transform.SetPositionAndRotation(VS(s.u, 0, s.v), Quaternion.Euler(0, s.yaw, 0)); a.Play("idle", false, true); HandsOf(a).Set(s.does);
            vesperFolk.Add(new VesperGuest { Body = a, Role = s.role, At = a.transform.position }); if (s.role == "hand") vesperHand = new JewelPerson { Body = a, Role = "guard", Pause = 2, Leg = 1, Yaw = s.yaw }; if (s.role == "steward") vesperSteward = new JewelPerson { Body = a, Role = "steward", Pause = 1, Leg = 1, Yaw = s.yaw };
        }

        // ---------- The picture, the safe, the tender ----------

        void VesperProps()
        {
            vesperRoot = new GameObject("Lady Vesper, loose things").transform; vesperRoot.SetParent(Town.transform, false); Material C(string h, float g = 0.4f) => Shapes.Mat(Shapes.Hex(h), g); var gold = C("#C9A24E", 0.85f); var steel = C("#8E979F", 0.8f); var dark = C("#1A1E24", 0.6f); const float x = Town.VesperEnd - 0.62f;
            // A seascape in a gold frame, on a hinge at its left edge.
            vesperPicture = new GameObject("Seascape").transform; vesperPicture.SetParent(vesperRoot, false); vesperPicture.position = VS(x - 0.03f, 1.47f, 2.64f); var k = new Kit { Chart = true }; k.Box(gold, new Vector3(0, 0, -0.44f), new Vector3(0.035f, 0.78f, 0.9f)); k.Box(C("#6F9FB8", 0.15f), new Vector3(-0.02f, 0.12f, -0.44f), new Vector3(0.006f, 0.42f, 0.76f)); k.Box(C("#1F4E6B", 0.3f), new Vector3(-0.021f, -0.19f, -0.44f), new Vector3(0.006f, 0.26f, 0.76f)); for (int i = 0; i < 7; i++) k.Box(C("#DDE7E6", 0.2f), new Vector3(-0.0245f, -0.1f - i * 0.03f, -0.2f - i * 53 % 48 / 100f), new Vector3(0.002f, 0.007f, 0.1f + i % 3 * 0.05f)); k.Dome(C("#F2C98A", 0.1f), new Vector3(-0.021f, 0.02f, -0.6f), 0.05f, 0.06f, 14, 5); k.Tri(C("#F4EFE2", 0.1f), new Vector3(-0.026f, -0.06f, -0.34f), new Vector3(-0.026f, 0.14f, -0.31f), new Vector3(-0.026f, -0.06f, -0.24f), Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(C("#F4EFE2", 0.1f), new Vector3(-0.026f, -0.06f, -0.24f), new Vector3(-0.026f, 0.14f, -0.31f), new Vector3(-0.026f, -0.06f, -0.34f), Vector2.zero, Vector2.zero, Vector2.zero); k.Build(vesperPicture, "Frame");
            // The safe door, its dial and its handle, hinged on the same side.
            k = new Kit { Chart = true }; foreach (float y in new[] { 1.13f, 1.81f }) k.Box(steel, VS(x + 0.25f, y, 2.2f), new Vector3(0.46f, 0.03f, 0.78f)); foreach (float v in new[] { 1.82f, 2.58f }) k.Box(steel, VS(x + 0.25f, 1.47f, v), new Vector3(0.46f, 0.68f, 0.03f)); k.Box(steel, VS(x + 0.25f, 1.45f, 2.2f), new Vector3(0.44f, 0.016f, 0.74f)); k.Build(vesperRoot, "Safe");
            vesperSafe = new GameObject("Safe door").transform; vesperSafe.SetParent(vesperRoot, false); vesperSafe.position = VS(x + 0.03f, 1.47f, 2.56f); k = new Kit { Chart = true }; k.Box(dark, new Vector3(0, 0, -0.36f), new Vector3(0.06f, 0.64f, 0.71f)); k.Box(steel, new Vector3(-0.032f, 0, -0.36f), new Vector3(0.006f, 0.56f, 0.63f)); k.Tube(steel, new Vector3(-0.035f, 0.02f, -0.6f), new Vector3(-0.1f, 0.02f, -0.6f), 0.018f, 12); k.Tube(steel, new Vector3(-0.1f, 0.12f, -0.6f), new Vector3(-0.1f, -0.1f, -0.6f), 0.014f, 12); foreach (float y in new[] { 0.2f, -0.2f }) k.Tube(steel, new Vector3(0.0f, y - 0.05f, 0.0f), new Vector3(0, y + 0.05f, 0), 0.022f, 12); k.Build(vesperSafe, "Door");
            vesperDial = new GameObject("Dial").transform; vesperDial.SetParent(vesperSafe, false); vesperDial.localPosition = new Vector3(-0.036f, 0.04f, -0.3f); k = new Kit { Chart = true }; k.Tube(dark, Vector3.zero, new Vector3(-0.02f, 0, 0), 0.105f, 40); k.Tube(steel, new Vector3(-0.02f, 0, 0), new Vector3(-0.06f, 0, 0), 0.045f, 28); var mark = C("#F4F1E6", 0.2f); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; bool ten = i % 5 == 0; Vector3 R(float r) => new Vector3(-0.0215f, Mathf.Cos(a) * r, Mathf.Sin(a) * r); k.Tube(mark, R(ten ? 0.078f : 0.088f), R(0.1f), ten ? 0.0022f : 0.0012f, 4, false); } k.Build(vesperDial, "Numbers");
            // What's in it.
            bool full = Save.day - Score(3).doneDay >= 7 || Score(3).doneDay > Save.day; vesperHaul.Clear(); GameObject Thing(int n, float v, float y, Action<Kit> make) { var t = new GameObject(VesperThing[n]).transform; t.SetParent(vesperRoot, false); t.position = VS(x + 0.24f, y, v); var q = new Kit { Chart = true }; make(q); q.Build(t, "Thing"); t.gameObject.SetActive(full); vesperHaul.Add(t.gameObject); return t.gameObject; }
            var paper = C("#E2E6D6", 0.1f); var note = C("#8FA889", 0.1f); var band = C("#B0533A", 0.2f); Thing(0, 2.36f, 1.46f, q => { for (int i = 0; i < 12; i++) { var at = new Vector3(i / 6 * 0.17f - 0.08f, 0.026f + i / 2 % 3 * 0.052f, i % 2 * 0.17f - 0.08f); q.Box(paper, at, new Vector3(0.155f, 0.048f, 0.066f)); q.Box(note, at + Vector3.up * 0.0245f, new Vector3(0.155f, 0.001f, 0.066f)); q.Box(band, at, new Vector3(0.03f, 0.05f, 0.068f)); } });
            Thing(1, 2.0f, 1.46f, q => { q.Box(C("#5A2F22", 0.3f), new Vector3(0, 0.02f, 0), new Vector3(0.24f, 0.04f, 0.26f)); for (int i = 0; i < 4; i++) { float z = -0.09f + i * 0.06f; q.Tube(i % 2 == 0 ? gold : steel, new Vector3(-0.02f, 0.045f, z), new Vector3(-0.02f, 0.062f, z), 0.022f, 20); q.Tube(mark, new Vector3(-0.02f, 0.062f, z), new Vector3(-0.02f, 0.063f, z), 0.018f, 20); q.Box(i % 2 == 0 ? C("#2A1C14") : steel, new Vector3(-0.02f, 0.046f, z), new Vector3(0.17f, 0.007f, 0.02f)); } });
            Thing(2, 2.44f, 1.15f, q => { q.Box(C("#1C2F4E", 0.15f), new Vector3(0, 0.02f, 0), new Vector3(0.2f, 0.04f, 0.16f)); q.Box(C("#ECE9E0", 0.1f), new Vector3(0, 0.041f, 0), new Vector3(0.18f, 0.004f, 0.14f)); for (int i = 0; i < 22; i++) { float a = i * Mathf.PI / 11; q.Dome(C("#EAF6FF", 0.98f), new Vector3(Mathf.Cos(a) * 0.06f, 0.044f, Mathf.Sin(a) * 0.045f), 0.0075f, 0.009f, 6, 3); } });
            Thing(3, 2.18f, 1.15f, q => { for (int i = 0; i < 6; i++) q.Box(gold, new Vector3(0, 0.02f + i / 3 * 0.038f, (i % 3 - 1) * 0.07f), new Vector3(0.22f, 0.035f, 0.06f)); }); Thing(4, 1.94f, 1.15f, q => { q.Box(C("#C8B38A", 0.1f), new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.06f, 0.2f)); q.Box(C("#8E2A20", 0.2f), new Vector3(0, 0.062f, 0), new Vector3(0.03f, 0.004f, 0.205f)); });
            // The tender: grey tubes, a teak floor, a console and a small outboard.
            vesperRib = new GameObject("Tender").transform; vesperRib.SetParent(vesperRoot, false); vesperRib.SetPositionAndRotation(new Vector3(VesperBeach.x, Town.OceanY, -708.5f), Quaternion.Euler(0, 180, 0)); k = new Kit { Chart = true }; var tube = C("#D9DDE0", 0.35f); foreach (int e in new[] { -1, 1 }) { k.Tube(tube, new Vector3(e * 0.85f, 0.3f, -2.1f), new Vector3(e * 0.85f, 0.32f, 1.2f), 0.25f, 20); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; k.Tube(tube, new Vector3(e * Mathf.Cos(a) * 0.85f, 0.32f + i * 0.02f, 1.2f + Mathf.Sin(a) * 1.2f), new Vector3(e * Mathf.Cos(b) * 0.85f, 0.34f + i * 0.02f, 1.2f + Mathf.Sin(b) * 1.2f), 0.25f, 18); } k.Tube(dark, new Vector3(e * 1.1f, 0.33f, -2.0f), new Vector3(e * 1.1f, 0.35f, 1.2f), 0.03f, 8); }
            k.Box(PocketPet.Surf.Get("planks", "#A9764A"), new Vector3(0, 0.12f, -0.4f), new Vector3(1.3f, 0.06f, 3.4f)); k.Box(C("#F2F0E8"), new Vector3(0, 0.55f, 0.35f), new Vector3(0.6f, 0.8f, 0.45f)); k.Box(dark, new Vector3(0, 1.05f, 0.45f), new Vector3(0.56f, 0.3f, 0.03f)); k.Tube(dark, new Vector3(-0.14f, 0.92f, 0.08f), new Vector3(0.14f, 0.92f, 0.08f), 0.018f, 10); k.Box(C("#23416B", 0.2f), new Vector3(0, 0.42f, -0.9f), new Vector3(1.0f, 0.5f, 0.5f)); k.Box(dark, new Vector3(0, 0.62f, -2.25f), new Vector3(0.34f, 0.5f, 0.42f)); k.Box(dark, new Vector3(0, 0.05f, -2.3f), new Vector3(0.1f, 0.9f, 0.16f)); k.Build(vesperRib, "Boat"); vesperRib.gameObject.SetActive(ScoreOn && sc == 3 && jobWay != 1);
            // Lamps and the music, for the nights.
            vesperLight = new GameObject("Party light").transform; vesperLight.SetParent(vesperRoot, false); foreach (var (u, v, hex) in new[] { (5f, 0f, "#FFD9A0"), (11f, 1.5f, "#FF9FC8"), (15.4f, 0.8f, "#FFE6C0"), (20.6f, 0.8f, "#FFE6C0"), (26.4f, 1.0f, "#FFE0B8"), (30.8f, 0.6f, "#FFE0B8") }) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(vesperLight, false); l.transform.position = VS(u, 2.35f, v); l.type = LightType.Point; l.range = 8; l.intensity = u > 13 ? 2.6f : 1.5f; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; }
            var song = Resources.Load<AudioClip>("PocketPet/Radio/neon2"); if (song != null) { var s = vesperLight.gameObject.AddComponent<AudioSource>(); s.clip = song; s.loop = true; s.volume = 0.3f; s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = 90; s.rolloffMode = AudioRolloffMode.Linear; vesperLight.position = VS(11, 1, 3.5f); foreach (Transform t in vesperLight) t.position -= VS(11, 1, 3.5f); s.Play(); } vesperLight.gameObject.SetActive(false); vesperOpen = false; vesperSwing = 0;
        }

        // ---------- The job ----------

        void VesperJob(float dt, Vector3 me, bool aboard)
        {
            if (!vesperBegun) { vesperBegun = true; vesperRang = vesperKnown = vesperOpen = vesperAway = vesperRiding = false; vesperClicks = vesperTook = 0; vesperSwing = vesperLimit = vesperRide = jobSeen = 0; vesperTried = 0; vesperSweet = UnityEngine.Random.Range(0.25f, 0.8f); if (jobWay != 1) vesperRib?.gameObject.SetActive(true); }
            if (jobWay == 1 && jobT > 6 && crewPartner != null && crewPartner.gameObject.activeSelf) crewPartner.gameObject.SetActive(false);   // in the car, on the radio
            if (vesperRiding) { TenderRide(dt); return; }
            if (boating && MyCar == vesperSki) { if (Flat(MyCar.transform.position - craftHome[vesperSkiAt].at).magnitude < 13) { ExitCar(); if (crewPartner != null && jobWay != 1) { crewPartner.gameObject.SetActive(true); } SetWaypoint(Plan.Wait(), Hand0.Name); } return; }
            if (!aboard) { if (job == JobPhase.Go && jobWay != 1 && vesperRib != null && Flat(me - vesperRib.position).magnitude < 6.5f) JobButton("motor-boat", () => { vesperRiding = true; vesperRide = 0; vesperFrom = vesperRib.position; You.ResetAll(); Sfx("ui_select_003", 0.6f); }, 0, Hud.Gold); return; }
            if (vesperRib != null && jobWay != 1 && Flat(vesperRib.position - VS(-4, 0, 0)).magnitude > 5) vesperRib.gameObject.SetActive(false);
            if (jobAlarm && !vesperRang) VesperRings(me);
            bool cabin = InVesperCabin(me), sideDeck = !cabin && me.z < VS(0, 0, Town.VesperSide).z;
            if (jobWay == 0 && !jobAlarm) { if (jobMaskAt == 0) { jobMaskAt = Time.time; NpcLine(crewPartner, "Say when.", 2.5f); } JobButton("detective", () => { Mask(true); Alarm(130 + (HasShot(0) ? 20 : 0)); }, 0, Hud.Coral); return; }
            if (jobWay == 1 && !jobAlarm && vesperHand?.Body != null && !cabin && Sees(vesperHand.Body, me, dt, true)) { NpcLine(vesperHand.Body, "Hey! Who's that? Man on deck!", 3); Alarm(75); }
            if (jobWay == 2 && !jobAlarm) GuestTick(dt, me, w: cabin);
            // Vale gives it up quickly with a mask in front of him.
            if (jobAlarm && !vesperKnown && VesperOwner?.Body is { } o && Flat(me - o.transform.position).magnitude < 2.4f) JobButton("speech-balloon", () => { vesperKnown = true; NpcLine(o, "Nine, twenty-two, forty! It's insured, it's all insured!", 4); Hud.Say("You have the numbers.", Hud.Gold, 3); }, 0, Hud.Gold);
            SafeTick(dt, me, cabin);
            // The sea gate.
            if (!jobButtonUp && (jobBag > 0 || jobAlarm) && Flat(me - VS(Town.VesperGateU, 0, -3.7f)).magnitude < 1.7f) JobButton("motor-boat", SkiAway, 0, Hud.Mint);
            else if (!jobButtonUp && jobBag > 0 && jobT % 24 < dt) Hud.Say("The jet ski's at the sea gate, by the bar.", Hud.Gold, 3);
        }

        void TenderRide(float dt)
        {
            vesperRide += dt / 11; float t = Mathf.SmoothStep(0, 1, vesperRide); Vector3 a = vesperFrom, b = new Vector3(143, Town.OceanY, -728), c = VS(-4.4f, Town.OceanY, 0); Vector3 At(float q) => Vector3.Lerp(Vector3.Lerp(a, b, q), Vector3.Lerp(b, c, q), q); var p = At(t); p.y = Town.OceanY + Mathf.Sin(Time.time * 2.1f) * 0.05f; var dir = Flat(At(Mathf.Min(1, t + 0.02f)) - At(Mathf.Max(0, t - 0.02f))); if (dir.sqrMagnitude < 1e-4f) dir = Vector3.right; vesperRib.SetPositionAndRotation(p, Quaternion.LookRotation(dir) * Quaternion.Euler(-4 * Mathf.Sin(t * Mathf.PI), 0, Mathf.Sin(Time.time * 1.7f) * 2));
            Town.Afloat = vesperRide < 1; Vector3 Seat(float x, float z) => vesperRib.TransformPoint(new Vector3(x, 0.16f, z)); You.transform.position = Seat(0.45f, -0.35f); if (vesperRide < dt / 11 * 1.5f) You.transform.rotation = vesperRib.rotation; You.Look.Play("idle", false, true); if (crewPartner != null) { crewPartner.transform.SetPositionAndRotation(Seat(0, -0.25f), vesperRib.rotation); crewPartner.Play("idle", false, true); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Type); }
            if (vesperRide < 1) return; vesperRiding = false; Town.Afloat = false; You.ResetAll(); You.Place(VS(-1.2f, 0, 0), 90); Rig.Snap(); if (crewPartner != null) { crewPartner.transform.position = VS(2.4f, 0, 0.8f); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); } jobTrail.Clear(); jobTrail.Add(VS(2.4f, 0, 0.8f)); if (jobWay == 2 && VesperOwner?.Body != null) NpcLine(VesperOwner.Body, "Welcome aboard! Drinks on your right!", 3.5f);
        }

        void GuestTick(float dt, Vector3 me, bool w)
        {
            var o = VesperOwner; if (o?.Body == null || crewPartner == null) return;
            // Your partner corners Vale; that's how long you have.
            if (partnerAt == null) { if (Flat(me - o.At).magnitude < 3.4f) { partnerAt = o.At + Quaternion.Euler(0, 30, 0) * new Vector3(0, 0, 1.15f); partnerYaw = 210; NpcLine(crewPartner, "Mr. Vale! Tell me about the regatta. All of it.", 4); vesperLimit = 110 + 80 * Hand1.Skill + (HasShot(3) ? 25 : 0); } else BankNote("Walk your partner over to Vale", Hud.Gold); return; }
            if (partnerThere) HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Talk); vesperLimit -= dt; BankNote("VALE'S TALKING  " + (int)Mathf.Max(0, vesperLimit) / 60 + ":" + ((int)Mathf.Max(0, vesperLimit) % 60).ToString("00"), vesperLimit < 20 ? Hud.Coral : Hud.Gold);
            var st = vesperSteward?.Body; if (st != null && w && vesperTook == 0 && jobHold == 0 && me.x < VS(26, 0, 0).x && Sees(st, me, dt, true)) { NpcLine(st, "Excuse me, that's private! Conrad!", 3); Alarm(70); }
            if (vesperLimit <= 0) { BankNote("", Color.white); if (w || jobBag > 0) { NpcLine(o.Body, "Would you excuse me one moment? I left something in the cabin.", 3); Alarm(65); } else { partnerAt = null; partnerThere = false; } }
        }

        /// One picture, three numbers. Hold to turn the dial, let go when you feel it click.
        void SafeTick(float dt, Vector3 me, bool cabin)
        {
            if (vesperPicture == null) return; var at = VS(Town.VesperEnd - 1.3f, 0, 2.2f); bool here = cabin && Flat(me - at).magnitude < 1.35f; vesperSwing = Mathf.MoveTowards(vesperSwing, vesperOpen ? 2 : here ? 1 : 0, dt * 1.4f); vesperPicture.localRotation = Quaternion.Euler(0, 118 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(vesperSwing)), 0); vesperSafe.localRotation = Quaternion.Euler(0, 112 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(vesperSwing - 1)), 0);
            if (!here || vesperSwing < 0.95f) return;
            if (vesperOpen)
            {
                int n = vesperHaul.FindIndex(g => g != null && g.activeSelf); if (n < 0) return; JobButton("money-bag", null, jobHold / 1.1f, Hud.Mint); if (!(scoreHeld || jobHeld)) { jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); return; }
                jobHold += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Box); if (jobHold < 1.1f) return; jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); vesperHaul[n].SetActive(false); vesperTook++; jobTaken++; int worth = Mathf.RoundToInt(VesperWorth[n] * (0.9f + 0.2f * Mathf.PerlinNoise(Save.day * 0.37f, n))); jobBag += worth; Sfx("jingle_money", 0.5f); Hud.Say(VesperThing[n] + "  +$" + worth.ToString("N0"), Hud.Mint, 1.6f); return;
            }
            bool held = scoreHeld || jobHeld; if (vesperKnown) { JobButton("locked", null, jobHold / 2.2f, Hud.Gold); if (!held) { jobHold = 0; return; } jobHold += dt; vesperDial.localRotation = Quaternion.Euler(jobHold * 400, 0, 0); if (jobHold > 2.2f) OpenVesperSafe(); return; }
            float give = 0.045f + (jobWay == 1 ? 0.04f * Hand1.Skill : 0) + (HasShot(4) ? 0.015f : 0); JobButton("locked", null, vesperSpin, Mathf.Abs(vesperSpin - vesperSweet) < give && held ? Hud.Mint : Hud.Gold);
            if (held)
            {
                float was = vesperSpin; vesperSpin += dt * 0.3f; if (vesperSpin > 1) { vesperSpin -= 1; was = 0; } HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Repair); vesperTried = 1; vesperDial.localRotation = Quaternion.Euler((vesperClicks % 2 == 0 ? 360 : -360) * vesperSpin, 0, 0);
                if ((int)(was * 24) != (int)(vesperSpin * 24)) Sfx("ui_click_002_b", 0.16f); if (was < vesperSweet && vesperSpin >= vesperSweet) { Sfx("lock_pick", 0.9f); Buzz(); }
                BankNote("Number " + (vesperClicks + 1) + " of 3. Let go on the click", Hud.Gold); return;
            }
            HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); if (vesperTried == 0) return; vesperTried = 0;
            if (Mathf.Abs(vesperSpin - vesperSweet) < give) { vesperClicks++; Sfx("lock_open", 0.6f); Buzz(); vesperSweet = Mathf.Repeat(vesperSpin + UnityEngine.Random.Range(0.35f, 0.75f), 0.85f) + 0.1f; if (vesperClicks < 3) { Hud.Say(vesperClicks == 1 ? "One." : "Two. One more.", Hud.Mint, 1.6f); return; } OpenVesperSafe(); }
            else { Sfx("ui_error_004", 0.35f); if (jobWay == 1) Hud.Say(Hand1.Name + ": Past it. Go round again, slower.", Hud.Gold, 2.4f); else Hud.Say("Past it. Go round again.", Hud.Coral, 2); }
        }
        void OpenVesperSafe() { vesperOpen = true; jobHold = 0; vesperSpin = 0; BankNote("", Color.white); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); Sfx("lock_open", 1); Hud.Say("Hello, Conrad.", Hud.Gold, 2.5f); }

        void VesperRings(Vector3 me)
        {
            vesperRang = true; BankNote("", Color.white); Mask(true); partnerAt = null; partnerThere = false; if (jobBell != null) jobBell.volume = 0.25f; if (crewPartner != null && crewPartner.gameObject.activeSelf) { HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); NpcLine(crewPartner, jobWay == 0 ? "Evening, everybody! Hands up, drinks down! Nobody goes swimming!" : "Well, that's the party over. Move!", 3.5f); }
            var music = vesperLight != null ? vesperLight.GetComponent<AudioSource>() : null; if (music != null) music.Stop();
            foreach (var g in vesperFolk) { if (g.Body == null) continue; g.Body.LookAt = null; HandsOf(g.Body).Set(PocketPet.Gesture.Kind.None); if (g.Role == "guest" && g.At.GetHashCode() % 2 == 0) Scared.Start(g.Body, Scared.Doing.Hide, me, g.Body.transform.position, 400); else { WoundPose.On(g.Body).Arms = WoundPose.Hands.Up; g.Body.Play("idle", false, true); } }
        }

        void SkiAway()
        {
            var at = new Vector3(VesperX(12), Town.OceanY, -769.5f); if (vesperSki == null) { vesperSki = Car.Spawn(transform, MarinaCrafts[0], at, 90); vesperSki.Fuel = 100; vesperSki.SetUpSound(); vesperSki.Bumped += v => { Sfx("impactSoft_medium_000", 0.4f); Buzz(); }; vesperSkiAt = crafts.Count; crafts.Add(vesperSki); craftHome.Add((new Vector3(Town.MarinaDockX - 2.4f, Town.OceanY, -742), 180, new Vector3(Town.MarinaDockX - 0.9f, 0, -742))); }
            vesperSki.gameObject.SetActive(true); vesperSki.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0)); if (crewPartner != null) crewPartner.gameObject.SetActive(false); Unmask(); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None);
            // The driver brings the car round to the marina.
            vesperAway = true; if (crewCar != null) crewCar.transform.SetPositionAndRotation(Plan.Wait(), Quaternion.Euler(0, Plan.WaitYaw, 0)); StartBoat(vesperSkiAt); SetWaypoint(craftHome[vesperSkiAt].stand, "The marina dock"); Hud.Say(Hand0.Name + ": I'm round at the marina. Bring it in at the dock.", Hud.Gold, 4);
        }
        static float VesperX(float u) => Town.VesperX + u;

        void VesperOver() { vesperBegun = vesperAway = vesperRiding = false; Town.Afloat = false; if (vesperRib != null) vesperRib.gameObject.SetActive(false); if (vesperSki != null && MyCar != vesperSki) vesperSki.gameObject.SetActive(false); }

        // ---------- The model ----------

        void VesperModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#E9E2D0"); var cut = C("#BFA97F"); var hull = C("#2B3F5C", 0.4f); var sea = C("#6FA5B8", 0.5f); var teak = C("#C79A66"); const float q = 0.56f; Vector3 At(float u, float y, float v) => OnTable(u * q + 1, y, v * q * 1.5f + 8); void B(Material m, float u0, float u1, float y0, float y1, float v0, float v1) { var a = At(u0, y0, v0); var b = At(u1, y1, v1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            B(sea, -9, 50, -0.1f, 0, -11, 12); B(C("#E3CFA0"), -9, 50, 0, 0.12f, 9.5f, 12); B(teak, -2.6f, 0, 0, 0.2f, -3.6f, 3.6f); B(hull, 0, 33.2f, 0, 0.7f, -4.5f, 4.5f); for (int i = 0; i < 9; i++) { float w = 4.5f * Mathf.Sqrt(1 - Mathf.Pow((i + 0.5f) / 9, 2.2f)); B(hull, 33.2f + i * 1.2f, 34.4f + i * 1.2f, 0, 0.75f, -w, w); } B(teak, 0, 33, 0.7f, 0.74f, -4.3f, 4.3f);
            const float t = 0.3f, y0 = 0.74f, y1 = 2.0f; B(card, 13, 29.95f, y0, y1, -3 - t / 2, -3 + t / 2); B(card, 31.05f, 33.2f, y0, y1, -3 - t / 2, -3 + t / 2); B(card, 13, 33.2f, y0, y1, 4.1f, 4.4f); B(card, 13, 13.4f, y0, y1, -3, -1.3f); B(card, 13, 13.4f, y0, y1, 2.7f, 4.4f); B(cut, 24, 24.3f, y0, y1, -3, 0.45f); B(cut, 24, 24.3f, y0, y1, 1.55f, 4.4f); B(card, 32.9f, 33.3f, y0, y1, -4.4f, 4.4f); B(cut, 24.3f, 26.4f, y0, 1.2f, 2.1f, 4.1f); B(C("#8E2A20", 0.4f), 32.4f, 32.9f, 1.2f, 1.7f, 1.7f, 2.7f); B(cut, 3.9f, 6.5f, y0, 1.4f, -3.7f, -3.0f); B(cut, 15.1f, 18.1f, y0, 1.4f, -1.7f, -1.0f);
            void Pawn(float u, float v, string hex, float y = 0.74f) { var m = C(hex, 0.5f); k.Cyl(m, At(u, y, v), 0.021f, 0.011f, 16); k.Tube(m, At(u, y + 0.15f, v), At(u, y + 1.05f, v), 0.014f, 14, true, 0.008f); k.Dome(m, At(u, y + 0.95f, v), 0.014f, 0.026f, 12, 5); } Pawn(9.6f, -1.6f, "#C9A24E"); Pawn(18, -3.7f, "#22262E"); Pawn(19, 0.2f, "#22262E"); foreach (var (u, v) in new[] { (4.1f, 2.5f), (7.6f, 1.1f), (20f, 2.6f) }) Pawn(u, v, "#E9E2D0"); Pawn(-6, s.approach == 1 ? 3 : 1, "#B23A34", 0); if (s.approach != 1) Pawn(-6, -1, "#B23A34", 0);
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF5A4A" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = s.approach == 0 ? new[] { (3f, 9.6f), (-6, 4), (-1, 0), (9, -1), (9, -3.7f), (30.5f, -3.7f), (30.5f, 1), (31.8f, 2.2f) } : s.approach == 1 ? new[] { (10f, 9.6f), (-3.5f, 5), (-1, 0), (2.4f, -2.2f), (9, -3.7f), (30.5f, -3.7f), (30.5f, 1), (31.8f, 2.2f) } : new[] { (3f, 9.6f), (-6, 4), (-1, 0), (9, 0.6f), (13, 0.7f), (24, 1), (31.8f, 2.2f) };
                for (int i = 0; i + 1 < way.Length; i++) { gk.Tube(glow, At(way[i].Item1, 1.05f, way[i].Item2), At(way[i + 1].Item1, 1.05f, way[i + 1].Item2), 0.006f, 6); gk.Dome(glow, At(way[i + 1].Item1, 1.0f, way[i + 1].Item2), 0.011f, 0.014f, 8, 3); } gk.Tube(glow, At(8.5f, 0.9f, -4.6f), At(20, 0.3f, -9), 0.004f, 6); gk.Tube(glow, At(20, 0.3f, -9), At(48, 0.3f, -9), 0.004f, 6); ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); (float, float, float) M(float u, float y, float v) => (u * q + 1, y, v * q * 1.5f + 8); PinShots(root, new[] { M(22, 2.0f, 4.4f), M(-1, 0.3f, 1), M(18, 1.8f, -3.7f), M(9.6f, 1.8f, -1.6f), M(29, 1.7f, 4.4f) });
        }
    }
}
