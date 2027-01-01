using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    public partial class Vesuvius
    {
        public static Mesh Lava; public static Vector3[] LavaLine;
        /// The bed the lava takes, east side, down from the rim to above the road: made with the land, filled only on the nights it runs (LifeVesuvius.cs).
        void LavaBed()
        {
            const int N = 66; const int W = 4; var v = new Vector3[(N + 1) * (W + 1)]; var t = new int[N * W * 6]; LavaLine = new Vector3[N + 1]; int n = 0;
            for (int i = 0; i <= N; i++)
            {
                float r = Rim - 6 + i * 2f, a = (6 + Mathf.Sin(i * 0.21f) * 2.4f + Mathf.Sin(i * 0.077f) * 3) * Mathf.Deg2Rad, half = (1.6f + 2.4f * Mathf.PerlinNoise(i * 0.17f, 4.4f)) * Mathf.Min(1, (N - i) * 0.2f + 0.3f); var c = new Vector3(CX + Mathf.Cos(a) * r, 0, CZ + Mathf.Sin(a) * r); var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                for (int j = 0; j <= W; j++) { var p = c + side * ((j / (float)W * 2 - 1) * half); var g = G(p.x, p.z); v[i * (W + 1) + j] = g + Vector3.up * (0.14f + 0.5f * Mathf.Sin(j * Mathf.PI / W)); if (j == W / 2) LavaLine[i] = g; }
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < W; j++) { int a = i * (W + 1) + j, b = a + 1, c = a + W + 1, d = c + 1; t[n++] = a; t[n++] = b; t[n++] = c; t[n++] = b; t[n++] = d; t[n++] = c; }
            if (Lava != null) UnityEngine.Object.Destroy(Lava); Lava = new Mesh { name = "Lava" }; Lava.vertices = v; Lava.triangles = t; Lava.RecalculateNormals(); Lava.RecalculateBounds();
        }
    }

    /// The mountain isn't done. Most days it only steams (LifeHakone.cs makes the steam). Every third night it throws fire over the bay: best seen from the town, worst seen from the rim.
    public partial class Life
    {
        Transform vesuvBlow, vesuvLava; float vesuvNext, vesuvHurt; AudioSource vesuvRoar;
        bool VesuviusNight => Save.day % 3 == 1 && Save.minute >= 20.5f * 60 && Save.minute < 23.5f * 60;

        void VesuviusTick()
        {
            var land = Abroad.Here; bool here = land != null && land.Id == "vesuvius" && land.Built && land.Root != null;
            if (!here || !VesuviusNight) { if (vesuvBlow != null) { Destroy(vesuvBlow.gameObject); if (here) Toast("The mountain goes quiet, all at once, like somebody shut a door."); } if (vesuvLava != null) Destroy(vesuvLava.gameObject); vesuvBlow = vesuvLava = null; return; }
            var hole = Vesuvius.V3(Vesuvius.CX, Vesuvius.Bottom + 2, Vesuvius.CZ); var me = InCar ? MePos : You.transform.position; float far = Flat(me - hole).magnitude;
            if (vesuvBlow == null)
            {
                vesuvBlow = Flames.Volcano(land.Root, hole); vesuvNext = 0; vesuvLava = new GameObject("Lava").transform; vesuvLava.SetParent(land.Root, false); vesuvLava.gameObject.AddComponent<MeshFilter>().sharedMesh = Vesuvius.Lava; var r = vesuvLava.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = Shapes.Glow(new Color(1, 0.3f, 0.06f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_near"), 1); Haptics.Hit(1); if (Save.First("vesuvius")) Toast("Vesuvius is awake. Everybody in town has come out on their balcony. Nobody's running.");
            }
            if (Time.time > vesuvNext) { vesuvNext = Time.time + UnityEngine.Random.Range(5f, 12); float loud = Mathf.Clamp(1.15f - far / 1500, 0.2f, 1); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/" + (far < 420 ? "thunder_near" : "thunder_far")), loud); if (far < 420) Haptics.Hit(loud * 0.8f); }
            // Up there it rains stones, and the lava's the lava.
            if (Time.time < vesuvHurt || Inside) return; bool onLava = false; if (Vesuvius.LavaLine != null && far < 240) foreach (var p in Vesuvius.LavaLine) if ((p - me).sqrMagnitude < 16) { onLava = true; break; }
            if (onLava) { vesuvHurt = Time.time + 0.8f; Hud.Say("That's lava!", Hud.Coral, 1.4f); Hurt(22, me + Vector3.up); } else if (far < Vesuvius.Rim + 24) { vesuvHurt = Time.time + UnityEngine.Random.Range(1.6f, 3); var at = me + new Vector3(UnityEngine.Random.Range(-7f, 7), 0, UnityEngine.Random.Range(-7f, 7)); at.y = Abroad.H(at.x, at.z); Flames.Blast(at + Vector3.up * 0.4f, 0.8f, at.y); Hud.Say("It's raining stones. Get down off the rim!", Hud.Coral, 1.8f); float near = Flat(at - me).magnitude; if (near < 6) Hurt(20 - near * 2.4f, at); }
        }

        void WireVesuvius(Abroad.Land land)
        {
            Vector3 R(float x, float y, float z) => Vesuvius.V3(x, y, z); Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true }; float top = Vesuvius.Top, cz = Vesuvius.CZ - Vesuvius.Rim;
            var c = SpotThing(land.Root, "crater", "The crater of Vesuvius", At(R(Vesuvius.CX, top + 1, cz + 3.4f), R(Vesuvius.CX, top, cz + 0.6f), 0), new Vector3(3, 2, 1.2f));
            c.Add(new Act { Name = "Look down into it", Minutes = 15, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, 8f) }, Anim = "idle", Line = "A gray bowl you could park a cathedral in, and little threads of steam going straight up. The last time was 1944. It's overdue.", Done = "Three million people live down there. You wave. It feels like the right thing to do." });
            c.Add(new Act { Name = "Throw a stone in", Minutes = 5, Main = Need.Fun, Gain = 12, Anim = "pickup", Line = "You throw. You count. Nine, ten. Click.", Done = "You gave it back something that was its own." });
            if (Vesuvius.FaunAt != Vector2.zero) { var f = Vesuvius.FaunAt; var p = SpotThing(land.Root, "faun", "The dancing faun", At(R(f.x, 1.2f, f.y), R(f.x, 0.05f, f.y + 2.6f), 180), new Vector3(1.4f, 2, 1.4f)); p.Add(new Act { Name = "Dance back", Minutes = 5, Main = Need.Fun, Gain = 22, Also = new[] { (Need.Social, 6f) }, Trains = Skill.Creativity, Xp = 8, Anim = "dance", Line = "He's been holding that step since before there was a Colosseum. You hold it for eleven seconds.", Done = "Tail and all, he's better at it." }); }
            var t = SpotThing(land.Root, "stage", "The stage of the Great Theatre", At(R(-300, 2.2f, -712), R(-300, 1.16f, -710.4f), 180), new Vector3(3, 2, 1.4f)); t.Add(new Act { Name = "Say a line", Minutes = 10, Main = Need.Social, Gain = 24, Also = new[] { (Need.Fun, 12f) }, Trains = Skill.Charisma, Xp = 12, Anim = "talk", Line = "You say it quietly. Five thousand seats hear you.", Done = "A school class from Bergamo claps. Their teacher claps longest." });
            var a = SpotThing(land.Root, "arena", "The middle of the sand", At(R(84, 1, -671), R(84, 0.05f, -673), 0), new Vector3(1.6f, 2, 1.6f)); a.Add(new Act { Name = "Raise a fist to the crowd", Minutes = 5, Main = Need.Fun, Gain = 20, Trains = Skill.Fitness, Xp = 8, Anim = "victory", Line = "In the year 59 the crowd itself got into a fight here, and the Senate shut the place for ten years. Sports fans.", Done = "A lizard on the third row is looking at you. Thumbs unclear." });
            var v = SpotThing(land.Root, "mysteries", "The red room", At(R(-650, 1.6f, -426.4f), R(-650, 0.05f, -423.6f), 180), new Vector3(4, 2, 1)); v.Add(new Act { Name = "Work out what's going on", Minutes = 20, Main = Need.Energy, Gain = 20, Also = new[] { (Need.Fun, 16f) }, Trains = Skill.Creativity, Xp = 14, Anim = "idle", Line = "A woman reads. Another turns round, frightened of something behind you. Somebody's lifting a cloth off something, and doesn't get to finish.", Done = "Two thousand years of professors, and the best answer is still: a wedding, or worse." });
        }

        /// For the "eurovesuvius" tour: the sights, a walk over the seats, the fountain of fire from below, from the bay and from far too close.
        IEnumerator VesuviusShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 R(float x, float y, float z) => Vesuvius.V3(x, Abroad.H(Vesuvius.V3(x, 0, z).x, Vesuvius.V3(x, 0, z).z) + y, z); IEnumerator Play(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
            foreach (var (name, l) in new[] { ("crater-in", new[] { -900f, 1.7f, 137, -900, -50, 232, 80, 11 }), ("faun", new[] { Vesuvius.FaunDoor.x, 1.7f, Vesuvius.FaunDoor.y, Vesuvius.FaunAt.x, 1.4f, Vesuvius.FaunAt.y, 70, 13 }), ("red-room", new[] { -650f, 1.7f, -417, -652, 1.8f, -427, 85, 13 }), ("store", new[] { -527f, 1.7f, -540, -537, 1.5f, -541, 85, 13 }), ("arena", new[] { 60f, 1.7f, -672, 120, 8, -660, 80, 16.6f }), ("stage", new[] { -300f, 1.7f, -676, -300, 3, -709, 80, 13 }) }) yield return look(name, R(l[0], l[1], l[2]), R(l[3], l[4], l[5]), l[6], l[7]);
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.day = 10; Save.minute = 21 * 60; You.ResetAll();
            You.Place(R(-491, 0, -606), 0); Abroad.Stream(You.transform.position, true); yield return Play(14); test("it's going off", vesuvBlow != null && vesuvLava != null); float hp = Save.hp; yield return look("fire-from-the-forum", R(-491, 1.7f, -606), R(-800, 300, 232), 66, 21); yield return look("fire-from-the-town", R(-240, 1.7f, 104), R(-900, 330, 232), 70, 21); yield return look("fire-from-the-air", R(-420, 160, -180), R(-900, 330, 232), 62, 21);
            Save.minute = 21 * 60; You.Look.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; var rim = Vesuvius.V3(Vesuvius.CX, Vesuvius.Top, Vesuvius.CZ - Vesuvius.Rim); You.Place(rim, 0); Abroad.Stream(rim, true); hp = Save.hp; yield return Play(5); yield return snap("2760-too-close", 0.05f); for (float t = 0; t < 25 && Save.hp >= hp; t += Time.deltaTime) yield return null; test($"stones on the rim hurt: {hp:0} to {Save.hp:0}", Save.hp < hp); You.Place(R(-240, 0, 104), 270); Save.hp = hp; Save.minute = 23.8f * 60; yield return null; yield return Play(0.5f); test("and it stops", vesuvBlow == null); Save.minute = 13 * 60;
            // Up the seats of the amphitheatre on foot.
            var low = Vesuvius.V3(84, 0.05f, -646); You.ResetAll(); SetLow(Vesuvius.V3(84, 3, -644.6f), 0); Abroad.Stream(low, true); yield return Play(0.6f); Rig.Yaw = 0; float y0 = SandFeet.Feet, best = y0; var from = You.transform.position; Hud.Stick.ShotPush = Vector2.up; Rig.Cam.enabled = false; Time.captureDeltaTime = 0.05f; for (int i = 0; i < 280 && best <= 9.2f; i++) { Rig.Yaw = 0; best = Mathf.Max(best, SandFeet.Feet); yield return null; } Time.captureDeltaTime = 0; Rig.Cam.enabled = true; Hud.Stick.ShotPush = null; float went = Flat(You.transform.position - from).magnitude; test($"climbed the seats from {y0:0.0} to {best:0.0}, {went:0.0} m", best > 9); yield return snap("2761-top-row", 0.05f);
        }
    }
}
