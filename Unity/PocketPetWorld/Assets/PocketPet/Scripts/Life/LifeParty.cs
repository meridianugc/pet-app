using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A place with a dance floor in a rail city: a techno hall, a beer tent, a beach club. The city says where; the people, the music and the lights come and go with you.
    public class PartyPlace
    {
        public string Name = ""; public Vector3 Mid, Stage; public float W = 10, D = 8;          // the floor's middle and half sizes, along x and z
        public Rect Walls;                                                                          // the room, in the world: loud inside, a thump outside
        public int People = 24; public float Tempo = 124, Loud = 0.34f, Energy = 1; public bool Smooth, Lasers, Seats; public float High = 7;
        public string[] Colors = { "#FFFFFF", "#C8322E", "#3E6BFF" };
        public Func<int, float, bool> Open = (day, hour) => hour >= 22 || hour < 6;
        public List<(Vector3 at, float yaw)> Chairs = new List<(Vector3, float)>();                 // who sits along the tables
    }

    public partial class Life
    {
        PartyPlace party; Transform partyHall; readonly List<Avatar> partyFolk = new List<Avatar>(); readonly List<Light> partyLights = new List<Light>(); readonly List<Transform> partyLasers = new List<Transform>(); int partyMade; float partyStill, partyNext; Vector3 partyLast; bool partyDance;

        static readonly string[] PartyBodies = { "Casual2_Female", "Casual2_Male", "Casual3_Female", "Casual3_Male", "Casual_Male", "Suit_Female", "Casual_Bald" };

        void PartyEnd() { if (partyHall != null) Destroy(partyHall.gameObject); partyHall = null; party = null; partyFolk.Clear(); partyLights.Clear(); partyLasers.Clear(); partyMade = 0; partyDance = false; }

        /// After the clubs at home have set their own music. True while a party abroad has the music.
        bool PartyTick()
        {
            var land = Abroad.Here; var me = InCar ? MePos : You.transform.position; float hour = Save.minute / 60f;
            if (land == null || !land.Built || land.Root == null || EuroCity.Of(land.Id) is not EuroCity city || city.Parties.Count == 0) { if (party != null) PartyEnd(); return false; }
            if (Time.time >= partyNext)
            {
                partyNext = Time.time + 0.5f; PartyPlace best = null; float near = 80;
                foreach (var p in city.Parties) { float far = PartyFar(p, me); if (p == party) far -= 10; if (far < near && p.Open(Save.day % 7, hour)) { near = far; best = p; } }
                if (best != party && (best != null || party == null || PartyFar(party, me) > 95 || !party.Open(Save.day % 7, hour))) { PartyEnd(); party = best; if (party != null) { partyHall = new GameObject("Party").transform; partyHall.SetParent(land.Root, true); } }
            }
            if (party == null || partyHall == null || clubBeat == null) return false;
            var q = party; float away = PartyFar(q, me); bool inside = away <= 0;
            clubBeat.Tempo = q.Tempo; clubBeat.Smooth = q.Smooth; if (inside) clubBeat.Set(q.Loud, 0); else if (away < 60) clubBeat.Set(q.Loud * 0.6f * (1 - away / 60), 0.92f); else clubBeat.Set(0, 0.9f);
            Groove.Hype = Mathf.PingPong(Time.time * 0.02f, 1);
            // One more guest each few frames, so nothing stutters.
            if (Time.frameCount % 3 == 0 && partyMade <= q.People + (q.Seats ? q.Chairs.Count : 0)) PartyGuest(q, partyMade++);
            if (partyLights.Count == 0 && away < 40) PartyRig(q);
            float beat = Groove.Beat, on = Mathf.Pow(Mathf.Abs(Mathf.Cos(beat * Mathf.PI)), 3); int bar = Mathf.FloorToInt(beat / 4);
            for (int i = 0; i < partyLights.Count; i++)
            {
                var l = partyLights[i]; float a = beat * 0.22f + i * 2.1f; var to = q.Mid + new Vector3(Mathf.Sin(a) * q.W * 0.8f, 0, Mathf.Cos(a * 0.7f + i) * q.D * 0.8f);
                l.transform.rotation = Quaternion.LookRotation(to - l.transform.position); l.color = Shapes.Hex(q.Colors[(bar + i) % q.Colors.Length]); l.intensity = q.Lasers ? 6 + 16 * on : 7;
            }
            for (int i = 0; i < partyLasers.Count; i++)
            {
                // Eight bars dark, eight bars of lines cutting through the hall.
                bool show = bar / 8 % 2 == 1; if (partyLasers[i].gameObject.activeSelf != show) partyLasers[i].gameObject.SetActive(show); if (show) partyLasers[i].localRotation = Quaternion.Euler(8 + 7 * Mathf.Sin(beat * 0.4f + i), (i - (partyLasers.Count - 1) / 2f) * 13 + 24 * Mathf.Sin(beat * 0.25f), 0);
            }
            // Stand still on the floor a moment and your body finds the beat.
            bool floor = !InCar && Mathf.Abs(me.x - q.Mid.x) < q.W && Mathf.Abs(me.z - q.Mid.z) < q.D && Mathf.Abs((Rooftops.Aloft ? me.y : SandFeet.Feet) - q.Mid.y) < 3; partyStill = floor && Flat(me - partyLast).sqrMagnitude < 0.0004f ? partyStill + Time.deltaTime : 0; partyLast = me; partyDance = partyStill > 1.6f;
            if (partyDance && youGroove.Now == Groove.Mode.Off) { youGroove.Now = Groove.Mode.Dance; youGroove.Style = Save.day % 6; youGroove.Energy = 0.8f; }
            return true;
        }

        static float PartyFar(PartyPlace p, Vector3 me) { float dx = PocketPet.Num.Max(p.Walls.xMin - me.x, 0, me.x - p.Walls.xMax), dz = PocketPet.Num.Max(p.Walls.yMin - me.z, 0, me.z - p.Walls.yMax); return Mathf.Sqrt(dx * dx + dz * dz); }

        void PartyGuest(PartyPlace q, int i)
        {
            var r = new System.Random(i * 7919 + Save.day * 31); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector3 at; float yaw; var mode = Groove.Mode.Dance;
            if (i == 0) { at = q.Stage; var d = q.Mid - at; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; mode = Groove.Mode.Dj; }
            else if (i <= q.People)
            {
                // Loose rows with room to walk between, closest together by the music.
                int n = i - 1, cols = Mathf.Max(3, Mathf.RoundToInt(Mathf.Sqrt(q.People * q.W / q.D))), rows = Mathf.CeilToInt(q.People / (float)cols); at = q.Mid + new Vector3(((n % cols + 0.5f) / cols * 2 - 1) * q.W * 0.92f + R(-0.5f, 0.5f), 0, ((n / cols + 0.5f) / rows * 2 - 1) * q.D * 0.92f + R(-0.5f, 0.5f));
                var d = q.Stage - at; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + R(-35, 35); int kind = r.Next(12); if (kind == 0) mode = Groove.Mode.Sip; else if (kind == 1) mode = Groove.Mode.Chat;
            }
            else { (at, yaw) = q.Chairs[i - q.People - 1]; mode = r.Next(3) == 0 ? Groove.Mode.Chat : Groove.Mode.Sip; }
            bool sits = i > q.People; if (sits) at += Vector3.up * Sim.SitLift; var a = Avatar.Spawn(partyHall, PartyBodies[r.Next(PartyBodies.Length)], r.Next(1, 6), r.Next(8), q.Lasers ? 1 : r.Next(8), q.Lasers ? 1 : r.Next(6), i == 0 ? "DJ" : "Guest");
            a.transform.position = at; a.transform.rotation = Quaternion.Euler(0, yaw, 0); a.Play(sits ? "sitdown" : "idle"); var g = a.gameObject.AddComponent<Groove>(); g.Now = mode; g.Style = r.Next(6); g.Energy = q.Energy * R(0.7f, 1.1f); partyFolk.Add(a);
        }

        void PartyRig(PartyPlace q)
        {
            for (int i = 0; i < 3; i++) { var l = new GameObject("Party light").AddComponent<Light>(); l.transform.SetParent(partyHall, false); l.transform.position = q.Mid + new Vector3((i - 1) * q.W * 0.7f, q.High, 0); l.type = LightType.Spot; l.spotAngle = 58; l.range = q.High * 2.4f; l.shadows = LightShadows.None; partyLights.Add(l); }
            if (!q.Lasers) return; var face = q.Mid - q.Stage; face.y = 0; var turn = new GameObject("Lasers").transform; turn.SetParent(partyHall, false); turn.position = q.Stage + Vector3.up * 4.4f; turn.rotation = Quaternion.LookRotation(face);
            for (int i = 0; i < 6; i++) { var p = new GameObject("Laser").transform; p.SetParent(turn, false); p.localPosition = new Vector3((i - 2.5f) * 0.7f, 0, 0); var b = Shapes.Box(p, new Vector3(0, 0, 13), new Vector3(0.025f, 0.025f, 26), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF3B30" : "#4CE0A0")), "Line"); foreach (var c in b.GetComponentsInChildren<Collider>()) Destroy(c); p.gameObject.SetActive(false); partyLasers.Add(p); }
        }

        /// For the tours: walk up to a party while it's on and see that it is one.
        IEnumerator PartyShots(EuroCity city, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            int n = 2470; foreach (var p in city.Parties)
            {
                float hour = 23.5f; for (int d = 0; d < 7; d++) { hour = 23.5f; while (!p.Open(Save.day % 7, hour) && hour > 0) hour -= 1; if (hour > 0) break; Save.day++; } /* some are open one morning a week */ Save.minute = Mathf.RoundToInt(hour * 60); test(p.Name + " is open at " + hour, p.Open(Save.day % 7, hour)); Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; You.ResetAll();
                var at = p.Mid; var back = p.Mid - p.Stage; back.y = 0; at += back.normalized * (Mathf.Abs(back.normalized.z) > 0.5f ? p.D : p.W) * 0.9f; at.x = Mathf.Clamp(at.x, p.Mid.x - p.W * 0.8f, p.Mid.x + p.W * 0.8f); at.z = Mathf.Clamp(at.z, p.Mid.z - p.D * 0.9f, p.Mid.z + p.D * 0.9f); SetLow(at, Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg); var roof = p.Mid.y < 0.5f ? null : Rooftops.Decks.Find(q => Mathf.Abs(q.Y - p.Mid.y) < 0.3f && q.Open(at)); if (roof != null) { at.y = roof.Y; You.transform.position = upLast = at; Rooftops.On = roof; Rooftops.Aloft = true; } Abroad.Stream(at, true); Rig.Snap(); int want = p.People + (p.Seats ? p.Chairs.Count : 0); float t = 0; while (t < 60 && (party != p || partyFolk.Count < want)) { t += Time.deltaTime; yield return null; }
                test($"{p.Name}: {partyFolk.Count} people after {t:0} s, {partyLights.Count} lights", party == p && partyFolk.Count >= want && partyLights.Count > 0); t = 0; while (t < 4) { t += Time.deltaTime; yield return null; } test(p.Name + ": you move to the beat" + (partyDance ? "" : $" (you at {You.transform.position}, floor {p.Mid}, still {partyStill:0.0} s)"), partyDance); yield return snap(n++ + "-party", 0.2f); t = 0; while (t < 14) { t += Time.deltaTime; yield return null; } float tall = 0; foreach (var a in partyFolk) if (a != null && a.TryGetComponent<Groove>(out var g)) tall = Mathf.Max(tall, g.Tall); test($"{p.Name}: nobody has grown ({tall:0.00} m to the head)", tall > 0.5f && tall < 2.1f); yield return snap(n++ + "-party-later", 0.2f);
            }
            You.Place(Abroad.Here.Arrive, Abroad.Here.ArriveYaw); float w = 0; while (w < 1.5f) { w += Time.deltaTime; yield return null; } test("the party stays behind", party == null); Save.minute = 13 * 60;
        }
    }
}
