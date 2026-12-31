using UnityEngine;

namespace PocketPet
{
    /// You're always somewhere you can walk. If anything ever leaves you behind a wall or off the edge of a room,
    /// you're put back on the last open floor you stood on.
    public partial class Life
    {
        Vector3 stayAt; HouseGrid stayOn; bool stayKnown;
        float strayFor, strayLook;
        /// How many times you've been put back (the test tours read this).
        int broughtBack;

        static readonly Vector2Int[] Beside = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        void StayTick()
        {
            // Rides, seats, jumps, swims and scripts move you themselves.
            if (!OnFootFree || garageRide || OnLadder || Rooftops.On != null || tunnelBusy || dying || flyRide || Leaping || cartRiding || You.Current != null || You.OnPath || You.Sitting || You.Lying || You.InAir || You.Bike != null || You.Swim != null && You.Swim.Swimming || !You.gameObject.activeInHierarchy) { strayFor = 0; return; }
            // About a ship her own decks and rails keep you in; the ground's rules know nothing of them.
            if (Vessel.Here != null) { strayFor = 0; stayKnown = false; return; }
            strayLook += Time.deltaTime;
            if (strayLook < 0.2f) return;
            float dt = strayLook; strayLook = 0;
            var me = You.transform.position; var g = You.Grid; bool room = g != Home.Grid;
            if (stayOn != g) { stayOn = g; stayKnown = false; strayFor = 0; }
            if (StandsWell(g, room, me)) { stayAt = me; stayKnown = true; strayFor = 0; return; }
            // Tight against the furniture or a wall, but with a way out: fine.
            if (WayOut(g, room, me)) { strayFor = 0; return; }
            // In town, only once you've tried to walk and can't.
            if (room || You.Pushing) strayFor += dt;
            if (strayFor > 0.6f) BringBack();
        }

        bool StandsWell(HouseGrid g, bool room, Vector3 p)
        {
            var c = HouseGrid.ToCell(p);
            return room || !You.InTown(p) ? g.Walkable(c) : Town.I == null || Town.I.StepOk(p, p);
        }

        bool WayOut(HouseGrid g, bool room, Vector3 p)
        {
            if (room || !You.InTown(p))
            {
                var c = HouseGrid.ToCell(p);
                if (!g.InBounds(c)) return false;
                foreach (var s in Beside) if (g.Walkable(c + s) && !g.HasWall(c, c + s)) return true;
                return false;
            }
            for (int i = 0; i < 8; i++) if (Town.I.StepOk(p, p + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 0.4f)) return true;
            return false;
        }

        void BringBack()
        {
            strayFor = 0;
            var g = You.Grid; bool room = g != Home.Grid; var me = Flat(You.transform.position); Vector3? to = null;
            if (stayKnown && StandsWell(g, room, stayAt) && (room || Flat(stayAt - me).magnitude < 80)) to = stayAt;
            else if (room)
            {
                // The nearest open floor that leads to the door, or the door itself.
                Vector2Int door = ShopIn != null && ShopIn.Grid == g ? HouseGrid.ToCell(ShopIn.Entry) : default; bool known = g.Walkable(door);
                bool Leads(Vector2Int c) { if (!known || c == door) return true; var way = g.FindPath(c, door); return way[way.Count - 1] == door; }
                float best = known ? 2.6f * 2.6f : float.MaxValue; if (known) to = ShopIn.Entry;
                for (int x = 0; x < g.Width; x++) for (int z = 0; z < g.Depth; z++)
                {
                    var c = new Vector2Int(g.MinX + x, g.MinZ + z); if (!g.Walkable(c)) continue;
                    float far = (HouseGrid.ToWorld(c) - me).sqrMagnitude; if (far < best && Leads(c)) { best = far; to = HouseGrid.ToWorld(c); }
                }
            }
            else
                for (float r = 1; r < 60 && to == null; r += 1)
                    for (int i = 0; i < 16 && to == null; i++)
                    {
                        var p = me + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * r;
                        if (StandsWell(g, false, p) && WayOut(g, false, p)) to = p;
                    }
            if (to == null) return;
            broughtBack++;
            Debug.Log("Brought back in from " + me + " to " + to.Value + (ShopIn != null ? " in " + ShopIn.Id : ""));
            var at = to.Value; at.y = You.transform.position.y; You.Place(at, You.transform.eulerAngles.y);
            Rig.Focus = at; Rig.Snap();
        }
    }
}
