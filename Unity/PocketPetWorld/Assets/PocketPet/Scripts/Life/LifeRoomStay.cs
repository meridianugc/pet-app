using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Rooms are only there while you need them. A room is built when you walk in, stays for a little
    /// while after you leave in case you turn around, and is then taken down with everything it made.
    public partial class Life
    {
        const float RoomStays = 20;
        readonly Dictionary<string, float> bizLeft = new Dictionary<string, float>();
        readonly List<string> bizDone = new List<string>();

        void RoomsTick()
        {
            // Not while something is still playing out from in there (a race, a film, a heist).
            if (Time.frameCount % 30 != 0 || garageRide) return;
            bizDone.Clear();
            foreach (var kv in bizRooms)
            {
                if (kv.Value == null || kv.Value == ShopIn || kv.Key == bizIn) { bizLeft.Remove(kv.Key); if (kv.Value == null) bizDone.Add(kv.Key); continue; }
                if (!bizLeft.TryGetValue(kv.Key, out float at)) bizLeft[kv.Key] = Time.time;
                else if (Time.time - at > RoomStays) bizDone.Add(kv.Key);
            }
            // One at a time, so no single frame has much to do.
            if (bizDone.Count > 0) { DropBiz(bizDone[0]); return; }
            Stale(ref yachtRoom, ref yachtLeft); Stale(ref chopRoom, ref chopLeft); Stale(ref sparkLab, ref sparkLeft);
        }
        float yachtLeft, chopLeft, sparkLeft;

        /// The same for a room with a field of its own.
        void Stale(ref Workplace room, ref float left)
        {
            if (room == null || room == ShopIn) { left = 0; return; }
            if (left == 0) left = Time.time;
            else if (Time.time - left > RoomStays) { left = 0; TakeDown(ref room); }
        }

        /// Takes a business room down now. The next visit builds it again.
        void DropBiz(string id)
        {
            bizLeft.Remove(id);
            if (!bizRooms.TryGetValue(id, out var room) || room == ShopIn && room != null) return;
            bizRooms.Remove(id);
            TakeDown(ref room);
        }

        IEnumerator SweepFittings()
        {
            yield return null; yield return null;
            Town.Fit.Sweep();
            sweeping = false;
        }
        bool sweeping;
    }
}
