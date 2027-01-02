using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves and what you can do in the capitals (EuroCityCapital.cs): the one thing everybody does at the famous spot, jumping off what's tall
    /// enough, and what each city adds for itself.
    public partial class Life
    {
        static Vector3 CapAt(Capital c, float x, float y, float z) => c.At3(x, y, z);

        void WireCapital(Abroad.Land land, Capital c)
        {
            var d = c.Its.Do; if (d.name == null) return; var at = CapAt(c, d.x, d.y, d.z);
            var t = SpotThing(land.Root, c.Id + "do", d.name, new Aurelia.DoorSpot { Door = at + Vector3.up * 0.8f, Stand = at, Face = 0, Ok = true }, new Vector3(1.6f, 1.6f, 1.6f));
            t.Add(new Act { Name = d.act, Minutes = d.minutes, Main = d.need, Gain = d.gain, Cost = d.cost, Trains = Skill.Charisma, Xp = 6, Anim = "wave", Line = d.line, Done = d.done });
        }

        bool capitalOn;
        void CapitalTick()
        {
            var land = Abroad.Here; if (land == null || !land.Built || land.Root == null || !(EuroCity.Of(land.Id) is Capital)) { if (capitalOn) { capitalOn = false; BaseEnd(); } return; }
            capitalOn = true; BaseTick(InCar ? MePos : You.transform.position, Time.deltaTime);
        }

        // ---------- The tour's pictures ----------

        IEnumerator CapitalShots(Capital c, Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            foreach (var (name, a, b, fov, hour) in c.Its.Views ?? new (string, Vector3, Vector3, float, float)[0]) yield return look(name, c.At3(a.x, a.y, a.z), c.At3(b.x, b.y, b.z), fov, hour);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.money = Mathf.Max(Save.money, 5000); Save.minute = 11 * 60;
            var land0 = Abroad.Here; var d = c.Its.Do; if (d.name != null) { SetLow(CapAt(c, d.x, d.y, d.z), 0); Abroad.Stream(You.transform.position, true); yield return null; string took = ""; Abroad.Feet = d.y; Abroad.FeetWatch = w => took += " [" + w.Substring(0, Mathf.Min(600, w.Length)) + "]"; yield return Play(0.8f); Abroad.FeetWatch = null; test($"{d.name}: you can stand there ({SandFeet.Feet:0.0}, level {Abroad.Level(You.transform.position.x, You.transform.position.z, d.y):0.0}, aloft {Rooftops.Aloft}, you {You.transform.position.x - land0.Origin.x:0.0},{You.transform.position.y:0.00},{You.transform.position.z - land0.Origin.y:0.0}, keeping to {Abroad.Feet:0.0}, decks {land0?.Decks.Count}, hilly {Abroad.Hilly(You.transform.position)}, in the air {You.InAir}, aboard {Vessel.With(You.transform.position, out _)}, roof {Rooftops.On != null}{took})", Town.Walkable(You.transform.position) && Mathf.Abs(SandFeet.Feet - Mathf.Max(0, d.y)) < 1.2f); yield return snap(c.Id + "-the-famous-spot", 0.05f); }
            int n = 0; foreach (var deck in TowerCity.Leaps.ToArray())
            {
                if (++n > 2) break; var a = deck.Area; var at = new Vector3(a.xMax - 0.9f, deck.Y, a.center.y); for (int i = 0; i < 20 && !deck.Open(at); i++) at = new Vector3(a.xMax - 0.9f, deck.Y, Mathf.Lerp(a.yMin, a.yMax, (i + 0.5f) / 20)); You.ResetAll(); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0)); Rooftops.On = deck; Rooftops.Aloft = true; upLast = at; Rig.Yaw = 90; Rig.Snap(); Abroad.Stream(at, true); yield return Play(0.6f); test($"roof {n}: room at the edge ({deck.Y:0} m)", deck.Open(You.transform.position));
                Save.leapDay = -1; BaseGo(Vector3.right); test("you jumped", baseRun != null); yield return Play(1.6f); yield return snap(c.Id + "-jump-" + n, 0.05f); if (baseRun != null) BaseOpen(); yield return Until(() => baseRun == null, 400); test("you came down somewhere you can stand" + (baseRun != null ? " (still in the air)" : $" ({You.transform.position}, feet {Abroad.Feet:0.0})"), baseRun == null && (Rooftops.On != null || Town.Walkable(You.transform.position)));
            }
            Save.money = money; Save.minute = minute;
        }
    }
}
