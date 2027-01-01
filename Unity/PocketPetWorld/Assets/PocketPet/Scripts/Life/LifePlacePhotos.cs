using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Takes the picture of every place you can own, for My Places and For Sale (tours "photoshome" and
    /// "photosabroad"), and writes each country's map file. Two pictures of each place, near and far: the
    /// better one is cut to size and goes in Resources/PocketPet/Places.
    public partial class Life
    {
        /// The map file of a country that is built right now, with everything worth finding in it.
        LandMap ReadLand(Abroad.Land land, Dictionary<string, Aurelia.DoorSpot> doors)
        {
            var m = LandMap.From(land, doors);
            var ids = new Dictionary<string, string>();
            var biz = land.Id == "italy" ? ItalyBiz : land.Id == "sweden" ? SwedenBiz : new string[0];
            foreach (var id in biz) if (Ceo.Def(id) != null) ids[Ceo.Def(id).Name] = id;
            var names = Nation(land.Id) == "italy" ? Aurelia.HomeNames : Norrhamn.HomeNames;
            for (int i = 0; i < names.Length; i++) ids[names[i]] = (Nation(land.Id) == "italy" ? "italy" : "sweden") + i;
            foreach (var e in EuroHome.All) ids[e.Name] = e.Key; foreach (var e in EuroBiz.All) if (e.Land == land.Id) ids[e.Name] = e.Key;
            foreach (var p in AwayPlaces(land))
            {
                ids.TryGetValue(p.Name, out var id);
                string cat = id == null ? p.Cat : Ceo.Def(id) != null || EuroBiz.Of(id) != null ? "Shops" : "Home";
                m.places.Add(new LandMap.Place { name = p.Name, cat = cat, pic = id == null ? AwayPic(p.Name, p.Pic, p.Cat) : null, id = id, x = p.At.x, z = p.At.z, sx = p.Go.x, sy = p.Go.y, sz = p.Go.z, face = p.Face });
            }
            return m;
        }

        /// The places a tree, an awning or a wall got in front of: "photosagain" (home) and "photosagain2" (Italy) take these closer up.
        static readonly string[] Retake = { "carwash", "maple", "nestnook", "threadhem", "tattoo", "spa", "outfit", "airport", "hotelf", "trattoria", "italy5", "gondole", "gelato", "italy4" };

        IEnumerator PlacePhotos(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1); CameraRig.ThirdPerson = true;

            IEnumerator Shoot(string key, Vector3 stand, float face, Abroad.Land land)
            {
                var toDoor = Quaternion.Euler(0, face, 0) * Vector3.forward;
                bool again = OnlyShots.StartsWith("photosagain");
                if (again && Array.IndexOf(Retake, key) < 0) yield break;
                foreach (var (tag, back, up, aim, turn, fov) in again ? new[] { ("close", 7.5f, 1.9f, 2.9f, 0f, 78f), ("left", 8.5f, 2.2f, 2.8f, 38f, 74f), ("right", 8.5f, 2.2f, 2.8f, -38f, 74f), ("wide", 20f, 3.2f, 3.6f, -12f, 62f), ("across", 28f, 5f, 5.5f, 32f, 60f), ("across2", 28f, 5f, 5.5f, -40f, 60f) }
                    : new[] { ("near", 13f, 2.6f, 3.4f, 22f, 62f), ("far", 30f, 9f, 6f, -28f, 58f) })
                {
                    Save.minute = 15.5f * 60;
                    var eye = stand - Quaternion.Euler(0, turn, 0) * toDoor * back;
                    float ground = Mathf.Max(stand.y, land != null ? Abroad.H(eye.x, eye.z) : Town.GroundY(eye.x, eye.z, stand.y));
                    eye.y = ground + up;
                    var target = stand + toDoor * 2 + Vector3.up * aim;
                    You.ResetAll(); You.Grid = null; You.Place(eye - (target - eye).normalized * 4 - Vector3.up * up, 0);
                    Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = land != null ? 1 : 0.3f;
                    Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                    yield return null;
                    if (land != null)
                    {
                        Abroad.Stream(eye, true);
                        PocketPet.Town.EuroRush = true;
                        for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, eye, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; }
                        PocketPet.Town.EuroRush = false;
                    }
                    Hud.Root.gameObject.SetActive(false);
                    yield return snap(key + "-" + tag, land != null ? 0.6f : 1.6f);
                }
            }

            if (OnlyShots == "photoshome" || OnlyShots == "photosagain")
            {
                foreach (var h in Homes) if (h.Land == "" && HomeDoor(h, out var s, out float f)) yield return Shoot(h.Key, s, f, null);
                foreach (var site in PocketPet.Town.BaySites)
                {
                    if (Array.IndexOf(ItalyBiz, site.Id) >= 0 || Array.IndexOf(SwedenBiz, site.Id) >= 0 || site.Stand == Vector3.zero) continue;
                    yield return Shoot(site.Id, site.Stand, site.Face, null);
                }
                foreach (var s in Shops) yield return Shoot(s.id, Town.ShopStand(s.id), 0, null);
                yield return Shoot("halden", Town.HaldenStand, 0, null);
                yield return Shoot("airport", PocketPet.Town.TerminalStand, 0, null);
            }
            else
                foreach (var id in OnlyShots == "photosagain2" ? new[] { "italy" } : OnlyShots == "photoscities" ? EuroCity.All.ConvertAll(c => c.Id).ToArray() : new[] { "italy", "sweden", "norrland" })
                {
                    if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                    var land = Abroad.Lands.Find(l => l.Id == id);
                    yield return BuildLand(land, null);
                    Abroad.Here = land; Save.abroad = id; land.Root.gameObject.SetActive(true);
                    var doors = DoorsOf(id);
                    File.WriteAllText(Path.Combine(folder, id + "-report.txt"), JsonUtility.ToJson(ReadLand(land, doors)));
                    foreach (var d in doors) if (d.Value.Ok) yield return Shoot((d.Key.StartsWith("home") ? (Nation(id) == "italy" ? "italy" : "sweden") + d.Key.Substring(4) : d.Key), d.Value.Stand, d.Value.Face, land);
                }
            Hud.Root.gameObject.SetActive(true);
            Rig.Mode = CameraRig.View.Overview;
        }
    }
}
