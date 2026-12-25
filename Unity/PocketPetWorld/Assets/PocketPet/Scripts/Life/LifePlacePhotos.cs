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
        IEnumerator PlacePhotos(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1); CameraRig.ThirdPerson = true;

            IEnumerator Shoot(string key, Vector3 stand, float face, Abroad.Land land)
            {
                var toDoor = Quaternion.Euler(0, face, 0) * Vector3.forward;
                foreach (var (tag, back, up, aim, turn, fov) in new[] { ("near", 13f, 2.6f, 3.4f, 22f, 62f), ("far", 30f, 9f, 6f, -28f, 58f) })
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

            if (OnlyShots == "photoshome")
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
                foreach (var id in new[] { "italy", "sweden", "norrland" })
                {
                    if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                    var land = Abroad.Lands.Find(l => l.Id == id);
                    yield return BuildLand(land, null);
                    Abroad.Here = land; Save.abroad = id; land.Root.gameObject.SetActive(true);
                    var doors = id == "italy" ? Aurelia.Doors : id == "sweden" ? Norrhamn.Doors : Norrland.Doors;
                    File.WriteAllText(Path.Combine(folder, id + "-report.txt"), JsonUtility.ToJson(LandMap.From(land, doors)));
                    foreach (var d in doors) if (d.Value.Ok) yield return Shoot((d.Key.StartsWith("home") ? (id == "italy" ? "italy" : "sweden") + d.Key.Substring(4) : d.Key), d.Value.Stand, d.Value.Face, land);
                }
            Hud.Root.gameObject.SetActive(true);
            Rig.Mode = CameraRig.View.Overview;
        }
    }
}
