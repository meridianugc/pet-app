using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Tours of what you can buy out west (WestEstate.cs), part of the West tours (LifeWestShots.cs) so they write the same report.
    /// "westhomes" (1-7), "westhomes2" (8-13) and "westhomes3" (the Valley): every home for sale, its garage court, buying it, its rooms, garage, vault, tunnel and renting it out.
    /// "westbiz", "westbiz2" and "westbiz3" (the Valley): every business, its front, buying it, the room behind the door and its page. Then the For Sale app, state by state.
    /// Pictures called "place-..." are for the phone (Resources/PocketPet/Places).
    public partial class Life
    {
        string wallsOnly;

        IEnumerator WestEstateTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            void Check(string what, bool ok, string more = "") => note($"{(ok ? "PASS" : "FAIL")}  {what}{(more == "" ? "" : ": " + more)}");
            IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; Save.garage = 2; Save.money = 0; Save.dirty = 0; Stand(WestEstate.Homes[0].Stand, WestEstate.Homes[0].Face); note($"{HeldMB()} MB held to begin with");
            // Three turns each: "westhomes", "westhomes2" and "westhomes3" (the Valley), the businesses the same way.
            int Turn = OnlyShots.EndsWith("2") ? 2 : OnlyShots.EndsWith("3") ? 3 : 1; int Part(int i, int a, int b) => i < a ? 1 : i < b ? 2 : 3;
            foreach (var key in new[] { "west1" }) Check("homes in the list", Homes.Count(h => h.Kind == "west") == WestEstate.Homes.Length + 1 && Save.westHomes.Length == WestEstate.Homes.Length + 1); foreach (var p in EveryPlace) if (p.Land == "west" && !DoorOf(p, out _, out _)) Check("a door for " + p.Key, false);

            IEnumerator Look(string name, Vector3 eye, Vector3 target, float fov, float wait = 2f)
            {
                var back = eye - (target - eye).normalized * 3; back.y = Abroad.Level(back.x, back.z, eye.y); Abroad.Feet = back.y; You.ResetAll(); You.Grid = null; You.Place(back, 0);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.3f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                WestRush(eye, 420); Town.FrontsNow(eye); yield return Wait(30); bool photo = name.StartsWith("place-"); if (photo) Hud.Root.gameObject.SetActive(false); yield return snap(name, wait); Hud.Root.gameObject.SetActive(true);
                note($"{name}: draws {draws.LastValue}, triangles {tris.LastValue}, {HeldMB()} MB held");
            }
            void Stand(Vector3 at, float yaw) { Abroad.Feet = at.y; at.y = 0; You.ResetAll(); You.Grid = null; You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }

            if (OnlyShots.StartsWith("westhomes"))
            {
                // The pieces themselves first: how long each step takes, and nothing solid that can't be seen.
                var clock = new System.Diagnostics.Stopwatch(); float worst = 0; string slow = ""; int courts = 0;
                foreach (var p in Town.WestParcels) if (p.Name.StartsWith("Garage court")) { courts++; if (p.Root != null) Town.ParcelDown(p); bool up = false; int step = 0; while (!up) { clock.Restart(); up = Town.ParcelStep(p); float ms = (float)clock.Elapsed.TotalMilliseconds; step++; if (ms > worst) { worst = ms; slow = p.Name + " step " + step; } } Town.ParcelDown(p); }
                Check("every home has its garage court", courts == WestEstate.Homes.Length, courts + " courts"); note($"longest court step {worst:0.0} ms ({slow})"); wallsOnly = "Garage court"; for (int r = 0; r < 5; r++) yield return WestWalls(land, note, snap, r); wallsOnly = null;
                foreach (var w in WestEstate.Homes)
                {
                    if (Part(w.K - 1, 7, 13) != Turn) continue; var h = HomeOf(w.Key); string id = w.K.ToString("00"); var q = Quaternion.Euler(0, West.Yaw + w.Turn, 0); var front = West.W(w.At); Vector3 At(float x, float y, float z) => front + q * new Vector3(x, y, z); int s = w.Side;
                    // For the phone: across the street from both corners, and nearer.
                    yield return Look($"place-{w.Key}-left", At(-9, 2.3f, 14.5f), At(0.5f, 3.0f, 0), 62); yield return Look($"place-{w.Key}-right", At(9, 2.3f, 14.5f), At(-0.5f, 3.0f, 0), 62); yield return Look($"place-{w.Key}-front", At(1.5f, 1.9f, 13), At(0, 3.2f, 0), 68);
                    Check(w.Key + " nobody lives there", !DoorFolk().Exists(l => (Flat(l.Home.Door) - Flat(w.Door)).magnitude < 4));
                    // Buying it, the honest way, then with dirty cash.
                    Save.westHomes[w.K] = 0; Save.money = w.Price - 1; BuyWestHome(w.K); Check(w.Key + " not without the money", Save.westHomes[w.K] == 0); Save.money = w.Price + 500; WestRush(w.Stand, 160); Stand(w.Stand, w.Face); yield return Wait(12); var thing = FindThing("westhome" + w.K);
                    Check(w.Key + " its front door is there", thing != null && Flat(thing.Stand - w.Stand).magnitude < 0.1f); Check(w.Key + " you can stand at the door", !land.Hit(new Vector2(w.Stand.x, w.Stand.z), w.Stand.y));
                    BuyWestHome(w.K); Check(w.Key + " bought", OwnsHome(h) == 1 && Save.money == 500, "$" + Save.money); Hud.CloseModal(); yield return Wait(8); Hud.CloseModal();
                    if (w.K == 1 || w.K == 8) { bought = null; ShowBought(w.Key); yield return snap("1-" + id + "-its-yours", 1.5f); Hud.CloseModal(); }
                    Stand(w.Stand, w.Face); yield return Wait(10); yield return snap($"1-{id}-a-at-the-door", 1);
                    // The garage: built, where the court says, with room to stand in front of it.
                    GiveUp(h, UpGarage | UpVault | UpBook | UpTunnel); homeGaragesDirty = true; Save.tunnelLine = true; Stand(w.InCourt(s * WestEstate.GarageX, 1), w.Face); yield return Wait(60);
                    Check(w.Key + " garage stands", homeGarages.TryGetValue(w.Key, out var g) && g.Root != null, g?.Root == null ? "none" : $"{(g.Root.position - w.Garage).magnitude:0.0} m off"); var c = West.W(w.Court); Vector3 In(float x, float y, float z) => c + q * new Vector3(x, y, z);
                    yield return Look($"1-{id}-b-court", In(-s * 6, 2.0f, 12), In(s * 1.5f, 1.6f, -6), 74); yield return Look($"1-{id}-c-garden", In(-s * 4.5f, 1.8f, -11), In(s * 0.5f, 1.0f, -22), 78);
                    // Walk from the street through the court to the garden, and to the front door.
                    { int bad = 0; string where = ""; for (float z = 2; z > -14.2f; z -= 0.25f) { var p = In(-s * 6.2f, 0, z); if (land.Hit(new Vector2(p.x, p.z), w.At.y)) { bad++; if (where == "") where = $"{z:0.0} m in"; } } Check(w.Key + " way through the court is open", bad == 0, where); }
                    // Inside.
                    Stand(w.Stand, w.Face); yield return Wait(4); EnterResidence(h); yield return Wait(50); var room = ShopIn; Check(w.Key + " rooms", room != null && room.Things.Count > 10, room == null ? "none" : room.Things.Count + " things"); yield return snap($"1-{id}-d-inside", 1.5f);
                    if (room != null) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = room.Center; Rig.Pitch = 58; Rig.Yaw = 0; Rig.Distance = 22; Rig.Snap(); yield return snap($"1-{id}-e-from-above", 1); }
                    Check(w.Key + " down is open", DownBlocked(h) == null, DownBlocked(h) ?? ""); DownFrom(h); yield return Wait(40); Check(w.Key + " to the vault", ShopIn == Vault && Under == h); SurfaceHome(false); yield return Wait(40); Check(w.Key + " back up the stairs", ShopIn != null && ShopIn != Vault); BookFrom(h); yield return Wait(30); Check(w.Key + " to the hideout", ShopIn == SecretRoom); SurfaceHome(true); yield return Wait(30);
                    LeaveResidence(); yield return Wait(30); Check(w.Key + " out at its own door", ShopIn == null && Flat(MePos - w.Stand).magnitude < 4 && !land.Hit(new Vector2(MePos.x, MePos.z), w.Stand.y), $"{Flat(MePos - w.Stand).magnitude:0.0} m from it");
                    LetWestHome(w.K, true); Check(w.Key + " can't walk in on the guests", ResidenceBlocked(h) != null && OwnsHome(h) == 2); Hud.CloseModal();
                }
                Save.westPaidDay = -1; Save.minute = 9 * 60 + 5; int before = Save.money; for (int d = 0; d < 6 && Save.money == before; d++) { Save.day++; WestHomesTick(); } Check("rent comes in the morning", Save.money > before, "$" + (Save.money - before)); Save.minute = 13 * 60;
                for (int k = 1; k < Save.westHomes.Length; k++) Save.westHomes[k] = 0; Save.westHomes[1] = 0; Save.money = 0; Save.dirty = Mathf.CeilToInt(WestEstate.Home(8).Price * 1.25f) + 10; BuyWestHome(8); note($"with dirty cash: {(OwnsHome(HomeOf("west8")) == 1 ? "bought" : "not bought (dealing off: " + !Save.dealOn + ")")}, dirty left {Save.dirty}"); note($"{HeldMB()} MB held at the end"); yield break;
            }

            // A street tree stands right in front of this one: its photo is taken from under it.
            if (Turn == 3) foreach (var f in WestEstate.Fronts) if (f.Id == "wboots") { var q = Quaternion.LookRotation(Quaternion.Euler(0, f.Face + 180, 0) * Vector3.forward); foreach (var (n, x, z) in new[] { ("near", -2.6f, 4.2f), ("near2", 3.2f, 4.2f) }) yield return Look("place-wboots-" + n, f.Door + q * new Vector3(x, 1.7f, z), f.Door + q * new Vector3(0, 2.6f, 0), 84); }
            foreach (var f in WestEstate.Fronts)
            {
                if (Part(f.No, 10, 19) != Turn) continue;
                var d = Ceo.Def(f.Id); var q = Quaternion.LookRotation(Quaternion.Euler(0, f.Face + 180, 0) * Vector3.forward); Vector3 At(float x, float y, float z) => f.Door + q * new Vector3(x, y, z);
                yield return Look($"place-{f.Id}-left", At(-6.5f, 2.0f, 9.5f), At(0.3f, 2.9f, 0), 66); yield return Look($"place-{f.Id}-right", At(6.5f, 2.0f, 9.5f), At(-0.3f, 2.9f, 0), 66); yield return Look($"place-{f.Id}-front", At(0.6f, 1.8f, 8.5f), At(0, 2.6f, 0), 70);
                Check(f.Id + " its own shop front", WestEstate.Seen.Contains(f.Id)); Stand(f.Stand, f.Face); yield return Wait(12); var thing = FindThing("biz-" + f.Id); Check(f.Id + " its door is there", thing != null); Check(f.Id + " you can stand at the door", !land.Hit(new Vector2(f.Stand.x, f.Stand.z), f.Stand.y));
                Save.money = d.Price + 1000; BuyBiz(f.Id); var b = E.Get(f.Id); Check(f.Id + " bought", b != null && Save.money == 1000, "$" + Save.money); Hud.CloseModal(); yield return Wait(8); Hud.CloseModal(); if (b == null) continue;
                Stand(f.Stand, f.Face); yield return Wait(4); EnterBiz(f.Id); yield return Wait(50); Check(f.Id + " room", ShopIn != null && ShopIn.Things.Count > 3, ShopIn == null ? "none" : ShopIn.Things.Count + " things"); yield return snap("2-" + f.Id + "-inside", 1.5f);
                LeaveBiz(); yield return Wait(30); Check(f.Id + " out at its own door", ShopIn == null && Flat(MePos - f.Stand).magnitude < 4 && !land.Hit(new Vector2(MePos.x, MePos.z), f.Stand.y), $"{Flat(MePos - f.Stand).magnitude:0.0} m from it");
                note($"{f.Id}: demand x{DemandLift(b, d):0.00}");
            }
            if (Turn != 1) { note($"{HeldMB()} MB held at the end"); yield break; }
            OpenCeo("wsurf"); yield return snap("3-business-page", 2); Hud.CloseModal(); OpenBizAbout("woil"); yield return snap("3-about", 2); Hud.CloseModal();
            Save.empire.owned.RemoveAll(b => WestBiz(b.id) && b.id != "wdiner"); for (int k = 1; k < Save.westHomes.Length; k++) Save.westHomes[k] = 0; Save.westHomes[2] = 1; Save.money = 3000000;
            foreach (var region in new[] { WestEstate.CA, WestEstate.TX, WestEstate.CO }) foreach (var group in new[] { "Homes", "Business" }) { saleLand = region; saleGroup = group; salePick = null; OpenForSale(); yield return snap($"3-sale-{region}-{group.ToLower()}", 2); }
            Hud.CloseModal(); OpenPlace(PlaceOf("west4"), OpenForSale); yield return snap("3-place-for-sale", 2); OpenPlace(PlaceOf("west2"), OpenMyPlaces); yield return snap("3-place-yours", 2); OpenMyPlaces(); yield return snap("3-my-places", 2); OpenMap("west", "west2"); yield return snap("3-map", 2); Hud.CloseModal(); note($"{HeldMB()} MB held at the end");
        }
    }
}
