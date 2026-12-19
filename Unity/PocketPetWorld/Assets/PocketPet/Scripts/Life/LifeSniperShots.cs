using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for the sniper: the shop, the nests, the scopes, the bullet cam.
    public partial class Life
    {
        void AimAt(Vector3 target)
        {
            var d = target - Eye;
            aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            aimPitch = -Mathf.Asin(Mathf.Clamp(d.y / Mathf.Max(d.magnitude, 0.01f), -1, 1)) * Mathf.Rad2Deg;
            swayT = 0;
        }

        /// A person standing still in clear view, between the given distances.
        Walker StillTarget(float near, float far)
        {
            Walker pick = null; float best = 1e9f;
            foreach (var w in crowd)
            {
                if (w.Body == null || w.State == 3 || w.State == 5) continue;
                float d = (w.Pos - Eye).magnitude;
                if (d < near || d > far || Blocked(Eye, w.Pos + Vector3.up * 1.2f)) continue;
                float score = Mathf.Abs(d - (near + far) / 2);
                if (score < best) { best = score; pick = w; }
            }
            if (pick != null) { pick.State = 1; pick.Pause = 60; pick.Body.Play("idle", false, true); }
            return pick;
        }

        IEnumerator SniperShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            if (ShopIn != null) LeaveShop();
            You.ResetAll();
            SetSpeed(1);
            Save.day = 10; Save.minute = 14 * 60; Save.money = 30000; Save.dirty = 60000; Save.wanted = 0; Save.heat = 10;
            Save.dealOn = true; Save.dealSales = 30; Save.permit = true;
            Save.guns = new List<int> { 0 }; Save.gun = 0;
            Save.ammo = new[] { 48, 0, 0, 80 };

            // 301-302 The shop's long guns.
            OutfittersTick();
            EnterShop();
            OpenOutfitters(4);
            yield return snap("301-sniper-shop", 2f);
            Hud.CloseModal();
            Cam(Outfitters.O + new Vector3(10.4f, 1.4f, 8.6f), 90, 14, 5.5f);
            yield return snap("302-long-gun-case", 2f);
            BuyGun(Arms.Hawkeye, false, true);
            BuyScope(2, true);
            Hud.CloseModal();
            LeaveShop();
            Save.scope = 1;

            // 303 The fire escape on Main Street.
            var main = perches.Find(p => p.Id == "mainst");
            var city = perches.Find(p => p.Id == "city");
            var halden = perches.Find(p => p.Id == "halden");
            if (main != null)
            {
                You.Place(main.Stand, main.Face);
                Cam(main.Door + Vector3.up * (main.Roof.y * 0.5f), main.Face, 14, main.Roof.y + 16);
                yield return snap("303-mainst-ladder", 3f);

                // 304 Through the Scout 4x.
                EnterNest(main);
                wind = Vector3.zero;
                yield return new WaitForSecondsRealtime(2f);
                var w = StillTarget(40, 110);
                yield return snap("304a-wide-view", 1.5f);
                scoped = true; zoomIx = 1;
                if (w != null) AimAt(w.Pos + Vector3.up * 1.2f);
                else Debug.Log("[shots] no sniper target at Main St, lanes " + lanes.Count);
                holding = true;
                yield return snap("304-scope-scout", 1.5f);

                // 305 The Marksman at 9x.
                Save.scope = 2; zoomIx = 2;
                lens.texture = lensClean;
                if (w != null) AimAt(w.Pos + Vector3.up * 1.25f);
                yield return snap("305-scope-marksman", 1.5f);

                // 306-308 Take the shot, ride the bullet.
                if (w != null)
                {
                    AimAt(w.Pos + Vector3.up * 1.2f);
                    yield return new WaitForSecondsRealtime(0.3f);
                    boltAt = 0;
                    SniperFire();
                    if (bullets.Count > 0) { camBullet = bullets[bullets.Count - 1]; camBullet.Cam = true; Time.timeScale = 0.05f; }
                    yield return snap("306-bullet-cam", 0.35f);
                    yield return snap("307-impact", 1.2f);
                    Time.timeScale = 1; camHoldUntil = -1; camBullet = null;
                    yield return snap("308-down-in-scope", 1.0f);
                }
                LeaveNest(false);
            }

            // 309-310 Halden Tower with the Phantom, day and night.
            if (halden != null)
            {
                Save.scopesOwned |= 8; Save.scope = 3; Save.suppressor = true;
                EnterNest(halden);
                wind = new Vector3(2.2f, 0, 0);
                zoomIx = 1;
                yield return new WaitForSecondsRealtime(2f);
                var w = StillTarget(110, 240);
                scoped = true;
                if (w != null) AimAt(w.Pos + Vector3.up * 1.2f);
                holding = true;
                yield return snap("309-halden-phantom", 2f);
                Save.minute = 23 * 60;
                yield return new WaitForSecondsRealtime(1f);
                nightVision = true;
                yield return snap("310-night-vision", 1.5f);
                nightVision = false;
                LeaveNest(false);
                Save.minute = 14 * 60;
            }

            // 311-313 Maple City, a contract, and the police at the ladder.
            if (city != null)
            {
                Save.scope = 2;
                EnterNest(city);
                zoomIx = 0;
                yield return new WaitForSecondsRealtime(2f);
                contractCool = 0;
                TakeContract();
                yield return snap("311a-hit-wide", 1.5f);
                scoped = true;
                if (contract != null) { contract.State = 1; contract.Pause = 60; zoomIx = 1; AimAt(contract.Pos + Vector3.up * 1.3f); }
                yield return snap("311-city-contract", 2f);
                respondAt = Time.time + 0.1f;
                yield return new WaitForSecondsRealtime(0.5f);
                yield return snap("312-police-coming", 1f);
                LeaveNest(true);
                Cam(city.Stand, city.Face, 30, 22);
                yield return snap("313-cops-at-ladder", 2.5f);
                Save.wanted = 0;
                ClearFoes();
            }

            // 314 Vic's back room has a sniper too.
            OpenVicArms();
            yield return snap("314-vic-ghost", 1.5f);
            Hud.CloseModal();
        }
    }
}
