using System;
using UnityEngine;

namespace PocketPet
{
    /// Going inside your homes at the beach, up in Pinecrest, in Italia and in Sverige.
    public partial class Life
    {
        Workplace homeRoom; HomePlace homeRoomOf; float homeRoomLeft;
        static readonly Vector3 HomeRoomAt = new Vector3(560, 0, 30);

        /// The room behind this home's front door. One is up at a time: they all stand in the same place.
        Workplace Residence(HomePlace h)
        {
            if (homeRoom != null && homeRoomOf == h) return homeRoom;
            if (homeRoom != null) TakeDown(ref homeRoom);
            homeRoom = Ready("home:" + h.Key); homeRoomOf = h; homeRoomLeft = 0;
            homeRoom.Exit.Add(new Act { Name = "Go outside", Minutes = 1, OnDone = l => l.LeaveResidence() });
            WireHome(homeRoom, h);
            return homeRoom;
        }

        string ResidenceBlocked(HomePlace h) => OwnsHome(h) == 0 ? "You don't own it" : OwnsHome(h) == 2 ? "Vacationers are staying here (take it off the rental site first)" : Save.wanted > 0 ? "Lose the police first" : null;

        void EnterResidence(HomePlace h)
        {
            if (h == null || InCar) return;
            var room = Residence(h);
            bool withYou = Mochi.Riding || (Mochi.transform.position - You.transform.position).magnitude < 14;
            ShopIn = room;
            You.ResetAll();
            You.Grid = room.Grid;
            You.Place(room.Entry, room.EntryYaw);
            if (withYou) Mochi.GoInside(room.Grid, room.Entry + new Vector3(1.0f, 0, 1.0f));
            MochiAway = !withYou;
            ShopCamera();
            Sfx("ui_open_002", 0.5f);
            if (Save.First("home" + h.Key)) Toast("Welcome to " + h.Name + ". Everything you do at Maple Lane, you can do here. The door on the right wall goes down to your garage and vault.");
        }

        void LeaveResidence()
        {
            var h = homeRoomOf;
            if (h == null || !HomeDoor(h, out var stand, out float face)) { ExitVault(Home.GaragePanelStand); return; }
            StepOutside(stand, face + 180);
        }

        /// Out of a room and onto the street here, wherever in the world that is.
        void StepOutside(Vector3 at, float yaw)
        {
            if (at.z < -5000 && at.y > 0) Abroad.Feet = at.y; at.y = 0;
            // A few steps clear of the door, so the camera behind you isn't looking out through it.
            var clear = at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.7f; if (at.z < -5000) Abroad.Stream(at, true); if (Town.Walkable(clear)) at = clear;
            ExitVault(at);
            You.Place(at, yaw);
            if (at.z < -5000) { Abroad.Stream(at, true); Rig.Bounds = Town.CamBounds; }
            Rig.Yaw = yaw; Rig.Snap();
        }

        void HomeRoomTick() => Stale(ref homeRoom, ref homeRoomLeft);

        /// "Go inside" and the stairs, on the front door of one of these homes.
        void HomeDoorActs(Thing door, string key)
        {
            var h = HomeOf(key);
            if (h.Residence) door.Acts.Insert(0, new Act { Name = "Go inside", Minutes = 1, Blocked = s => ResidenceBlocked(h), OnDone = l => l.EnterResidence(h) });
            door.Add(new Act { Name = "Go down to the vault", Minutes = 0, Blocked = s => DownBlocked(h), OnDone = l => l.DownFrom(h) });
            door.Add(new Act { Name = "Garage, vault and tunnel", Minutes = 0, Blocked = s => OwnsHome(h) == 0 ? "You don't own it" : null, OnDone = l => l.OpenHomeUps(h) });
        }
    }
}
