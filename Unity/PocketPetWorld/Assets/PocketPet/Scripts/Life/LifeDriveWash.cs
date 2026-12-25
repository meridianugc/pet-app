using UnityEngine;

namespace PocketPet
{
    /// Driving through Sudsy Car Wash. No tapping: roll in under the sign and the wash takes over, a slow track
    /// pulls the car through, and it comes out gleaming. $18, or nothing if the place is yours.
    public partial class Life
    {
        DriveWash washWorks; bool washOn, washSeen;
        const int WashPrice = 18; const float WashPace = 2.3f;

        /// How far your car is into the wash, or -1 when it isn't in there.
        public float WashAlong
        {
            get
            {
                if (!InCar || MyCar == null || Town == null) return -1;
                var p = MyCar.transform.position; var r = Town.WashTunnel; return p.y < 3 && r.Contains(new Vector2(p.x, p.z)) ? r.yMax - p.z : -1;
            }
        }
        public bool Washing => washOn;

        void WashTick()
        {
            var r = Town.WashTunnel; if (r.width < 1) return;
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; float away = (new Vector2(me.x, me.z) - r.center).magnitude;
            if (washWorks == null) { if (away < 75) washWorks = DriveWash.Build(null, r); }
            else if (away > 120) { Destroy(washWorks.gameObject); washWorks = null; washOn = false; return; }
            if (washWorks == null || !washWorks.Ready) return;

            float s = WashAlong;
            if (s < 0) { if (washOn) { washOn = false; washWorks.Car = null; } washSeen = false; return; }
            // Only from the front, and not if you're racing through with someone after you.
            if (!washSeen) { washSeen = true; if (s < 4 && MyCar.Speed > 0 && MyCar.Speed < 10) StartWash(); }
            if (washOn && s > r.height - 1.2f) { washOn = false; washWorks.Car = null; WashDone(); }
        }

        void StartWash()
        {
            bool mine = Save.realty.biz.Contains("carwash");
            if (!mine && !CanBuy(Save, WashPrice)) { Toast("A wash is $" + WashPrice + ". You can still drive on through.", true); return; }
            if (!mine) { Spend(WashPrice, "Car wash"); Sfx("jingle_money", 0.4f); }
            washOn = true; Toast(mine ? "On the house, boss. Hands off the wheel." : "The works, $" + WashPrice + ". Hands off the wheel.");
            washWorks.Long = Mathf.Clamp(MyCar.Length, 1.8f, 7); washWorks.Wide = Mathf.Clamp(MyCar.Width, 0.7f, 2.6f); washWorks.Tall = WashTall(); washWorks.Car = MyCar.transform;
        }

        float WashTall()
        {
            float top = 0, y = MyCar.transform.position.y; foreach (var m in MyCar.GetComponentsInChildren<MeshRenderer>()) if (m.enabled && m.bounds.size.y < 4) top = Mathf.Max(top, m.bounds.max.y - y);
            return Mathf.Clamp(top, 1, 2.6f);
        }

        void WashDone()
        {
            var t = MyCar.transform; Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 15);
            DriveWash.Shine(t, MyCar.Width, washWorks.Tall, MyCar.Length); Burst(t.position + t.forward * 1.5f + Vector3.up * 1.6f, Color.white); Sfx("ui_confirmation_002", 0.6f);
            Toast("Your " + MyCar.Spec.Name + " came out gleaming.");
        }

        /// The track has the car: a steady crawl down the middle. The brake still stops it, and reverse still backs you out.
        void WashDrive()
        {
            if (!washOn || reverseGear) return;
            var r = Town.WashTunnel; var p = MyCar.transform.position; float v = MyCar.Speed;
            MyCar.Nitro = MyCar.Handbrake = false;
            if (v > WashPace + 0.35f) { MyCar.Throttle = 0; MyCar.Brake = Mathf.Max(MyCar.Brake, Mathf.Clamp((v - WashPace) * 0.3f, 0.1f, 1)); }
            else MyCar.Throttle = MyCar.Brake > 0.1f || v > WashPace ? 0 : Mathf.Clamp((WashPace - v) * 0.4f, 0.08f, 0.35f);
            var to = new Vector3(r.center.x - p.x, 0, -5); MyCar.Steer = Mathf.Clamp(Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) / 22f, -1, 1);
        }
    }
}
