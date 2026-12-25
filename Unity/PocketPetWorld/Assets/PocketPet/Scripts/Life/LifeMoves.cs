using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// On-foot moves that work anywhere: a hop, and lying down with the rifle wherever you are
    /// (any tower floor above the lobby, any roof, or the street) instead of only on the marked spots.
    public partial class Life
    {
        Image jumpImg, proneImg;
        bool hopping;

        void SetUpMoves()
        {
            var safe = Hud.Safe;
            Hud.RoundButton(safe, "up", Hud.Glass, Color.white, 96, Jump, out jumpImg);
            Ui.Place(jumpImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 136), new Vector2(96, 96));
            Hud.AddCaption(jumpImg.transform, "Jump");
            Hud.RoundButton(safe, "prone", Shapes.Hex("#2E6B4F"), Color.white, 96, GoProne, out proneImg);
            Ui.Place(proneImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 24), new Vector2(96, 96));
            Hud.AddCaption(proneImg.transform, "Prone");
            jumpImg.gameObject.SetActive(false);
            proneImg.gameObject.SetActive(false);
        }

        bool OnFootFree => Hud.Walking && !InCar && !Sniping && creator == null && !Hud.Busy && !InBootCamp && !armyScript && !palmBusy && !InTank && !InHeli && !InShip && !InJet && !InPlane;

        void MovesTick()
        {
            bool foot = OnFootFree && !gunOut;
            if (jumpImg.gameObject.activeSelf != foot) jumpImg.gameObject.SetActive(foot);
            bool prone = foot && (ProneInTower || (HasSniper && ProneOnStreet));
            if (proneImg.gameObject.activeSelf != prone) proneImg.gameObject.SetActive(prone);
        }

        bool ProneInTower => InTower && Tower.OnFloor >= 2;
        bool ProneOnStreet => ShopIn == null && !AtWork && You.InTown(You.transform.position) && !Home.IsInside(You.transform.position);

        // ---------- Jump ----------

        void Jump()
        {
            if (hopping || !OnFootFree) return;
            if (You.Current != null) You.ResetAll();
            StartCoroutine(Hop());
        }

        IEnumerator Hop()
        {
            hopping = true;
            var body = You.Look != null ? You.Look.Body : null;
            You.Look?.Play("jump", true);
            Sfx("ui_click_002", 0.25f);
            float t = 0, len = 0.62f, h = 0.55f;
            while (t < len && body != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / len);
                body.localPosition = new Vector3(0, 4 * h * u * (1 - u), 0);
                yield return null;
            }
            if (body != null) body.localPosition = Vector3.zero;
            if (You.Look != null && You.Look.Current == "jump") You.Look.Play("idle");
            hopping = false;
        }

        // ---------- Prone ----------

        void GoProne()
        {
            if (!OnFootFree) return;
            string no = NestBlocked(Save);
            if (no != null) { Toast(no, true); return; }
            if (ProneInTower) ProneAtGlass();
            else if (ProneOnStreet) ProneHere();
            else Toast("Find a spot with a view first: any tower floor above the lobby, a roof, or out on the street.", true);
        }

        /// Crawl to the nearest glass (or the roof parapet) from wherever you're standing and set up there.
        void ProneAtGlass()
        {
            const float W = 28, D = 18, In = 1.1f;   // the floor plate; the back wall is the elevator core
            var local = You.transform.position - Tower.O;
            float x = Mathf.Clamp(local.x, In, W - In), z = Mathf.Clamp(local.z, In, D - 2.2f);
            float front = z, west = x, east = W - x;
            Vector3 at; float yaw; string side;
            if (front <= west && front <= east) { at = new Vector3(Mathf.Clamp(x, 1.6f, W - 1.6f), 0, In); yaw = 180; side = "f"; }
            else if (west <= east) { at = new Vector3(In, 0, Mathf.Clamp(z, 1.6f, D - 3)); yaw = 270; side = "w"; }
            else { at = new Vector3(W - In, 0, Mathf.Clamp(z, 1.6f, D - 3)); yaw = 90; side = "e"; }
            WindowNest(towerIn, Tower.OnFloor, "prone_" + side + Mathf.RoundToInt(side == "f" ? at.x : at.z), Tower.O + at, yaw);
        }

        /// Flat on the pavement, looking the way the camera looks.
        void ProneHere()
        {
            var me = You.transform.position; me.y = 0;
            float yaw = Rig.Yaw;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var p = new Perch
            {
                Id = "prone_" + Mathf.RoundToInt(me.x) + "_" + Mathf.RoundToInt(me.z), Name = "Prone on the street",
                // The scope eye sits 0.85 up and 1.2 ahead of Roof: that puts it 35 cm off the ground, just past your head.
                Roof = me + fwd * (0.4f - 1.2f) + Vector3.up * (0.35f - 0.85f),
                Door = me, Stand = me - fwd * 0.6f, Face = yaw + 180,
                Yaw = yaw, Pitch = 1, Own = new Rect(me.x - 0.2f, me.z - 0.2f, 0.4f, 0.4f), Far = 240,
            };
            EnterNest(p);
        }
    }
}
