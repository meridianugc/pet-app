using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Walk up to anyone on the sidewalk and try your luck. Most say no, some buy,
    /// and now and then someone makes trouble (or turns out to be a cop).
    public partial class Life
    {
        static readonly string[] NoLines =
        {
            "No thanks, I'm good.", "Not interested.", "Uh... no.", "I'm late for work, sorry.", "Get away from me.",
            "Do I look like I want that?", "Nah. Good luck though.", "My mom lives on this street!", "Hard pass.", "Not today, man.",
        };
        static readonly string[] YesLines =
        {
            "...What have you got?", "Keep your voice down. How much?", "Funny you ask. I was looking.", "Okay, okay. Quick, though.", "You read my mind.",
        };

        readonly HashSet<Avatar> askedToday = new HashSet<Avatar>();
        Avatar pitchWho;
        float pitchUntil;
        int askedDay = -1;

        void SetUpStreetSales()
        {
            if (Traffic == null) return;
            Traffic.Watcher = You.transform;
            Traffic.Hold = a => (a == pitchWho && Time.time < pitchUntil)
                || (You.Current != null && You.Current.Thing != null && You.Current.Thing.transform == a.transform && (a.transform.position - You.transform.position).magnitude < 6);
            foreach (var a in Traffic.People)
            {
                var col = a.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
                var t = a.gameObject.AddComponent<Thing>();
                t.Id = "passerby"; t.Title = "Passer-by";
                t.Dynamic = true; t.Follow = a.transform;
                t.Refresh();
                var who = a;
                t.Add(new Act { Name = "Say hi", Minutes = 1, Main = Need.Social, Gain = 8, Line = "Hey, how's it going?", OnDone = l => l.Toast("They smile and nod back.") });
                t.Add(new Act
                {
                    Name = "Offer to sell", Minutes = 1, Line = "Psst. Need anything?",
                    Blocked = s => !s.dealOn ? "Only with the after-dark side hustle" : s.wanted > 0 ? "Not with the police after you" :  Stock() == 0 ? "Your stash is empty" : null,
                    OnDone = l => l.StreetPitch(who),
                });
            }
        }

        void StreetPitch(Avatar who, int force = -1)
        {
            if (PartnerAround) { Toast("Not with " + MateName + " around.", true); return; }
            if (askedDay != Save.day) { askedDay = Save.day; askedToday.Clear(); }
            pitchWho = who; pitchUntil = Time.time + 5;
            if (askedToday.Contains(who) && force < 0) { Toast("\"I already told you no.\"", true); return; }
            askedToday.Add(who);
            bool night = true;   // people buy at any hour now
            float charm = Skills.Level(Save.skills[(int)Skill.Charisma]) * 0.03f;
            float yes = (night ? 0.36f : 0.16f) + charm;
            float trouble = (night ? 0.08f : 0.14f) + Save.heat / 600f;
            float roll = UnityEngine.Random.value;
            int outcome = force >= 0 ? force : roll < yes ? 0 : roll < yes + trouble ? 2 : 1;
            if (outcome == 1)
            {
                Save.heat = Mathf.Min(100, Save.heat + 1);
                NpcLine(who, Lines.StreetNo());
                return;
            }
            if (outcome == 2)
            {
                // A cop in plain clothes, once the heat is up.
                if (!Grace && Save.heat >= 50 && UnityEngine.Random.value < 0.35f) { Busted(); return; }
                Save.heat = Mathf.Min(100, Save.heat + 14);
                Sfx("ui_error_004", 0.5f);
                NpcLine(who, "I'm calling the cops on you!");
                Toast("They pull out a phone.  Heat " + Mathf.RoundToInt(Save.heat) + "/100", true);
                Hud.Say("Time to get out of here.", Hud.Coral, 3);
                return;
            }
            var have = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0 && !BulkOnly(g)) have.Add(g);
            if (have.Count == 0) { Toast("\"Velvet? Halo? That's way out of my league.\" Sell those in bulk (Kingpin on your phone).", true); return; }
            int good = have[UnityEngine.Random.Range(0, have.Count)];
            int qty = Mathf.Min(Save.dealStock[good], UnityEngine.Random.Range(1, 3));
            int pay = qty * Mathf.RoundToInt(StreetPrice(good, You.transform.position) * UnityEngine.Random.Range(0.95f, 1.2f));
            pitchUntil = Time.time + 30;
            Hud.OpenModal("Passer-by", new Vector2(820, 400), out var body);
            string yesLine = Lines.StreetYes();
            NpcLine(who, yesLine);
            var text = Ui.Label("Text", body, "\"" + yesLine + "\"\n\nThey want " + qty + " " + Goods[good].name.ToLower() + " for $" + pay + "." + (night ? "" : "\nIt's broad daylight, so this draws extra heat."), 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var sell = Hud.Pill(body, "Sell · $" + pay, Hud.Mint, Hud.Ink, 24, () =>
            {
                Hud.CloseModal();
                pitchUntil = Time.time + 2;
                if (Save.dealStock[good] < qty) { Toast("You don't have enough left.", true); return; }
                Save.dealStock[good] -= qty;
                Save.heat = Mathf.Min(100, Save.heat + (night ? 5 : 10) + good * 2);
                Save.dealSales += qty;
                Save.lastDealDay = Save.day;
                DirtyEarn(pay);
                You.Look.Play("pickup", true);
                Toast("Sold on the street. +$" + pay + " dirty cash   Heat " + Mathf.RoundToInt(Save.heat) + "/100", Save.heat >= 60);
            });
            Ui.Place((RectTransform)sell.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(320, 74));
            var no = Hud.Pill(body, "Never mind", new Color(1, 1, 1, 0.14f), Color.white, 24, () => { Hud.CloseModal(); pitchUntil = Time.time + 1; });
            Ui.Place((RectTransform)no.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 74));
        }

        IEnumerator StreetShots(Func<string, float, IEnumerator> snap)
        {
            if (Traffic == null) yield break;
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 5; Save.minute = 21 * 60 + 30;
            Save.dealOn = true; Save.dealStock = new[] { 4, 2, 1, 0, 0, 0, 0, 0, 0 };
            Avatar who = null;
            foreach (var a in Traffic.People) { who = a; break; }
            if (who == null) yield break;
            pitchWho = who; pitchUntil = Time.time + 60;
            var f = who.transform.forward; f.y = 0; f.Normalize();
            You.Place(who.transform.position + f * 1.1f, Quaternion.LookRotation(-f).eulerAngles.y);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = who.transform.position + Vector3.up; Rig.Yaw = Quaternion.LookRotation(f).eulerAngles.y + 70; Rig.Pitch = 22; Rig.Distance = 6;
            yield return snap("166-street-face", 2.0f);
            StreetPitch(who, 0);
            yield return snap("167-street-sale", 1.0f);
            Hud.CloseModal();
            pitchWho = null;
            Save.dealOn = false; Save.dealStock = new int[9]; Save.heat = 0;
        }
    }
}
