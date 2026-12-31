using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// On-foot moves that work anywhere: jumping (LifeJump.cs), and lying down with the rifle wherever you are
    /// (any tower floor above the lobby, any roof, or the street) instead of only on the marked spots.
    public partial class Life
    {
        Image jumpImg, proneImg;

        void SetUpMoves()
        {
            var safe = Hud.Safe;
            SetUpJump();
            Hud.RoundButton(safe, "prone", Shapes.Hex("#2E6B4F"), Color.white, 96, GoProne, out proneImg);
            AtCorner(proneImg, 97, 345, 50);
            Hud.AddCaption(proneImg.transform, "Prone");
            jumpImg.gameObject.SetActive(false);
            proneImg.gameObject.SetActive(false);
        }

        bool OnFootFree => OnFeet && !Hud.Busy;

        void MovesTick()
        {
            bool foot = OnFootFree && !gunOut;
            JumpTick(CanJump && !fistsOn);
            LaddersTick();
            bool prone = foot && !towerRide && (ProneInTower || (HasSniper && (ProneOnRoof || ProneOnStreet)));
            if (proneImg.gameObject.activeSelf != prone) proneImg.gameObject.SetActive(prone);
        }

        bool ProneInTower => InTower && Tower.OnFloor >= 2;
        bool ProneOnRoof => Rooftops.On != null && !InTower && ShopIn == null;
        bool ProneOnStreet => ShopIn == null && !AtWork && You.InTown(You.transform.position) && !Home.IsInside(You.transform.position);

        // ---------- Prone ----------

        void GoProne()
        {
            if (!OnFootFree) return;
            string no = NestBlocked(Save);
            if (no != null) { Toast(no, true); return; }
            var marked = NestAtFeet()?.Copy();
            if (marked != null)
            {
                // A nest right here: lie down exactly at it, and come back to this roof after.
                marked.OnRoof = true; marked.Deck = Rooftops.On; marked.Stand = marked.Door = You.transform.position; marked.Face = Rig.Yaw + 180;
                EnterNest(marked);
                return;
            }
            if (ProneInTower) ProneAtGlass();
            else if (ProneOnRoof) RoofNest(Rooftops.On);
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

        /// On any roof you've climbed onto, in any city: crawl to the nearest edge from where you stand and lie
        /// down behind the rifle there, looking out over the street.
        void RoofNest(Rooftops.Deck d)
        {
            const float In = 1.1f;   // the eye ends up just past the parapet (Eye = Roof + 1.2 ahead)
            var me = You.transform.position;
            float look = Rig.Yaw;
            Vector3 at; float yaw; Rect own;
            if (d.Mapped)
            {
                // A roof known only from the picture from above: walk out from your feet in each direction until the
                // roof ends, and take the nearest edge (or, well in from every edge, the one you're looking at).
                float best = 1e9f; yaw = look; float bestAt = 0;
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f;
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    float t = 0;
                    while (t < 11.5f && RoofMap.Open(new Vector3(me.x, d.Y, me.z) + dir * (t + 0.25f), d.Y)) t += 0.25f;
                    float cost = t + (Mathf.Abs(Mathf.DeltaAngle(look, a)) < 50 ? -2.5f : 0);
                    if (t < 11.5f && cost < best) { best = cost; yaw = a; bestAt = t; }
                }
                if (best > 1e8f) { Toast("No edge to lie at here. Walk nearer the side of the roof.", true); return; }
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                at = new Vector3(me.x, d.Y, me.z) + fwd * Mathf.Max(0, bestAt - In);
                if (RoofMap.Land(at, out float y)) at.y = y;
                own = OwnRoof(at);
            }
            else
            {
                var a = d.Area;
                float x = Mathf.Clamp(me.x, a.xMin + In, a.xMax - In), z = Mathf.Clamp(me.z, a.yMin + In, a.yMax - In);
                if (a.width < In * 2) x = a.center.x;
                if (a.height < In * 2) z = a.center.y;
                float w = me.x - a.xMin, e = a.xMax - me.x, s = me.z - a.yMin, n = a.yMax - me.z;
                float m = Mathf.Min(Mathf.Min(w, e), Mathf.Min(s, n));
                if (m == w) { at = new Vector3(a.xMin + In, d.Y, z); yaw = 270; }
                else if (m == e) { at = new Vector3(a.xMax - In, d.Y, z); yaw = 90; }
                else if (m == s) { at = new Vector3(x, d.Y, a.yMin + In); yaw = 180; }
                else { at = new Vector3(x, d.Y, a.yMax - In); yaw = 0; }
                if (Mathf.Abs(Mathf.DeltaAngle(look, yaw)) > 100 && m > 3)
                {
                    // Well in from every edge and facing away from the nearest: take the edge you're looking at.
                    var f = Quaternion.Euler(0, look, 0) * Vector3.forward;
                    if (Mathf.Abs(f.x) > Mathf.Abs(f.z)) { at = new Vector3(f.x > 0 ? a.xMax - In : a.xMin + In, d.Y, z); yaw = f.x > 0 ? 90 : 270; }
                    else { at = new Vector3(x, d.Y, f.z > 0 ? a.yMax - In : a.yMin + In); yaw = f.z > 0 ? 0 : 180; }
                }
                own = OwnRoof(at);
                if (own.width <= 0) own = a;
            }
            var stand = new Vector3(me.x, me.y, me.z);
            var p = new Perch
            {
                Id = "roof_" + Mathf.RoundToInt(at.x) + "_" + Mathf.RoundToInt(at.z), Name = RoofName(at),
                Roof = at, Door = stand, Stand = stand, Face = look + 180,
                Yaw = yaw, Pitch = Mathf.Clamp(4 + (at.y - Town.GroundY(at.x, at.z, 0)) * 0.35f, 4, 28), Own = own, Far = 300,
                OnRoof = true, Deck = d,
            };
            EnterNest(p);
        }

        /// The building box under a roof spot, so your own roof counts as yours when lines cross it.
        Rect OwnRoof(Vector3 at)
        {
            var q = new Vector2(at.x, at.z); Rect best = default; float bd = 1e9f;
            foreach (var r in Town.Roofs) if (r.foot.Contains(q) && Mathf.Abs(r.top - at.y) < bd) { bd = Mathf.Abs(r.top - at.y); best = r.foot; }
            return bd < 4 ? best : default;
        }

        string RoofName(Vector3 at)
        {
            string area = Abroad.District(at);
            if (string.IsNullOrEmpty(area) && Town.I != null) area = Town.I.District(at);
            return string.IsNullOrEmpty(area) ? "Rooftop" : area + " rooftop";
        }

        /// Flat on the pavement, looking the way the camera looks.
        void ProneHere()
        {
            // On a hill, a beach or a roof the ground isn't at 0 (the eye ended up under the sand, looking up).
            var me = You.transform.position; float ground = me.y > 0.05f ? me.y : SandFeet.Ground(me);
            float yaw = Rig.Yaw;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var p = new Perch
            {
                Id = "prone_" + Mathf.RoundToInt(me.x) + "_" + Mathf.RoundToInt(me.z), Name = "Prone on the street",
                // The scope eye sits 0.85 up and 1.2 ahead of Roof: that puts it 35 cm off the ground, just past your head.
                Roof = new Vector3(me.x, ground, me.z) + fwd * (0.4f - 1.2f) + Vector3.up * (0.35f - 0.85f),
                Door = me, Stand = me - fwd * 0.6f, Face = yaw + 180,
                Yaw = yaw, Pitch = 1, Own = new Rect(me.x - 0.2f, me.z - 0.2f, 0.4f, 0.4f), Far = 240,
            };
            EnterNest(p);
        }
    }
}
