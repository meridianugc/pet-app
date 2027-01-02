using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pasadena: tour "westpasadena", pictures 4230 on; "westpasadenaroads" checks every lane there, drives over the bridge, all streets and the road down to the Rose Bowl, both ways.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] PasadenaViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 4230; const float T = West.TownY; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 72) => l.Add((n++ + "-" + name, hour, true, new Vector3(x, T + y, z), new Vector3(tx, T + ty, tz), fov)); const float D = -12;
            P("bridge-from-glendale", 13, -2006, 1.8f, 3484, -2006, 1, 3560); P("bridge-walk", 13, -1996.5f, 1.8f, 3590, -1994, 2, 3640); P("bridge-from-below", 13, -1940, D + 1.8f, 3600, -2006, -5, 3612); P("bridge-from-drive", 13, -1950, -5.2f, 3664, -2006, -5, 3650); P("bridge-from-above", 13, -1890, 34, 3520, -2006, -4, 3610, 64); P("bridge-evening", 20.5f, -1998, 1.8f, 3530, -1998, 1.5f, 3600);
            P("bowl-gate", 13, -2068, D + 1.8f, 3612, -2094, D + 8, 3606); P("bowl-inside", 13, -2112, D + 1.8f, 3606, -2160, D + 4, 3606); P("bowl-field", 13, -2160, D + 1.8f, 3606, -2100, D + 8, 3600); P("bowl-from-above", 13, -2030, 45, 3520, -2160, D, 3606, 64); P("bowl-night", 21, -2068, D + 1.8f, 3612, -2094, D + 8, 3606); P("bowl-field-night", 21, -2120, D + 1.8f, 3612, -2200, D + 8, 3600); P("bowl-parking", 13, -2050, D + 1.8f, 3644, -2075, D + 2, 3600);
            P("arroyo", 13, -1916, D + 1.8f, 3606, -1970, D + 1, 3570); P("arroyo-stream", 13, -1960, D + 1.6f, 3566, -1930, D + 0.5f, 3552); P("drive-top", 13, -1890, 1.8f, 3716, -1893, -1, 3690);
            P("city-hall", 13, -2176, 1.8f, 3852, -2176, 12, 3880); P("city-hall-across", 13, -2150, 1.8f, 3838, -2176, 18, 3880); P("city-hall-way-in", 13, -2176, 1.8f, 3868, -2176, 4, 3900); P("city-hall-court", 13, -2176, 1.8f, 3955, -2176, 12, 3885); P("city-hall-walk", 13, -2197, 1.8f, 3948, -2198, 2, 3900); P("city-hall-night", 20.5f, -2176, 1.8f, 3852, -2176, 16, 3880); P("city-hall-from-above", 13, -2120, 60, 3820, -2176, 10, 3900, 64);
            P("old-pasadena", 13, -2010, 1.8f, 3760, -2030, 4, 3790); P("colorado-blvd", 13, -2003, 1.8f, 3870, -1985, 4, 3900); P("fair-oaks", 13, -2060, 1.8f, 3852, -2080, 4, 3864); P("lake-ave", 13, -2050, 1.8f, 3980, -2070, 6, 3995);
            foreach (var h in West.Homes) if (Town.BungalowAt(h)) { if (n > 4262) break; var t = Quaternion.Euler(0, h.Turn, 0); l.Add(($"{n++}-bungalow-{h.N}", n % 3 == 0 ? 20.5f : 13, true, h.At + t * new Vector3(-6, 1.8f, 11.5f), h.At + t * new Vector3(0.5f, 2.2f, -4), 74)); }
            n = 4264; P("bungalow-street", 13, -2217, 1.8f, 3738, -2180, 3, 3748); P("craftsman-house", 13, -1945, 1.8f, 3743, -1947, 4, 3795); P("craftsman-door", 13, -1947, 1.8f, 3781, -1947, 2, 3793); P("craftsman-pond", 13, -1970, 1.8f, 3762, -1958, 2, 3786); P("craftsman-night", 20.5f, -1945, 1.8f, 3765, -1947, 4, 3795); P("garden-gate", 13, -1947, 1.8f, 3983, -1947, 3, 3996); P("moon-bridge", 13, -1940, 1.7f, 4022, -1953, 1.5f, 4038); P("tea-house", 13, -1936, 1.8f, 4036, -1927, 2, 4014); P("garden-path", 13, -1978, 1.8f, 4046, -1965, 1, 4030); P("garden-night", 20.5f, -1940, 1.7f, 4022, -1953, 1.5f, 4038);
            P("pasadena-from-above", 13, -1850, 120, 4160, -2070, 0, 3800, 64); P("pasadena-night-above", 21, -1850, 90, 3480, -2070, 0, 3800, 64); return l.ToArray();
        }
        static bool PasadenaRoad(West.Road r) => r == West.ArroyoDrive || West.LaRoads.Contains(r) && r.Box.yMax > 3700 && r.Box.xMax < -1800 && r.Box.xMin > -2300;

        IEnumerator PasadenaRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = new Vector3(-2120, West.TownY, 3790); var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("4280-start", 1);
            WestLanes(land, note, r => PasadenaRoad(r)); yield return snap("4281-lanes-checked", 1); Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => PasadenaRoad(r)); note(WestWhole());
        }
    }
}
