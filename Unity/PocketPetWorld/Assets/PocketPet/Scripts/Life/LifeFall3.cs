using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 1, missions seven and eight: Nico in the red car, and Silas Crane running west with the one person who can clear you.
    public partial class Life
    {
        // ---------- 7. Old Friends ----------

        IEnumerator FriendsCall()
        {
            yield return Tell(OldVic, Picked("vic safe") ? "I'm on my sister's couch and I still found him before you did." : "I found him. I didn't even have to stand up.");
            yield return Tell(OldVic, "Red Sprint, Union Avenue, engine running. He's waiting for somebody to tell him where to go.");
            yield return Tell(OldVic, "He'll run when he sees you. Don't do anything I'd have to lie about.");
        }

        IEnumerator FriendsChase()
        {
            var near = new Vector3(590, 0, -206); Goal("racing-car", "Find Nico on Union Avenue. Take a car", near, "Union Avenue"); while (Flat(MePos - near).magnitude > 150) yield return null; var car = NicoCar(near, out _); goalAt = car.transform.position; ShowWay();
            float told = 0; while (!InCar || Flat(MePos - car.transform.position).magnitude > 42) { if (!InCar && Flat(MePos - car.transform.position).magnitude < 30 && Time.time > told) { told = Time.time + 12; GoalText("Get in a car. He's about to run"); } yield return null; }
            { var back = Curb(car.transform.position - car.transform.forward * 30); Mark(back.at, back.yaw, true); } ClearWaypoint(false, true); yield return Phone(Nico, (Nico, "Is that you behind me? Oh, no. No, no, no.")); Sfx("skid", 0.4f);
            var run = new[] { new Vector3(350, 0, -260), new Vector3(470, 0, -60), new Vector3(710, 0, -112), new Vector3(410, 0, -330), new Vector3(650, 0, -60), new Vector3(290, 0, -206) }; int leg = 0; var w = DriveTo(car, run[0], 24, true); float lost = 0; Goal("racing-car", "Stop Nico's car. Ram it, or shoot the tires"); bool shot = false;
            while (w.Health > 0)
            {
                if (w.There || w.Left < 14) { leg = (leg + 1) % run.Length; w = DriveTo(car, run[leg], 24, true); } w.Top = ChaseSpeed(w, 27); float d = Flat(car.transform.position - MePos).magnitude; lost = d > 170 ? lost + Time.deltaTime : Mathf.Max(0, lost - Time.deltaTime); if (lost > 9) { StoryFail("Nico got away"); yield return null; }
                if (!shot && hurtCars.TryGetValue(car, out var h) && h.Mine) { shot = true; Tale.style = false; } GoalBar(w.Health / 100, Hud.Coral); yield return null;
            }
            w.Go = false; GoalBar(-1, default); Goal("racing-car", "He's done running"); Flames.Burn(car.transform.TransformPoint(new Vector3(0, 0.8f, 1.6f)), 0.5f, 60, true, car.transform); while (w.V > 0.2f) yield return null; storyCarAt = car.transform.position; storyCarYaw = car.transform.eulerAngles.y;
        }

        IEnumerator FriendsTalk()
        {
            Car car = null; foreach (var g in storyOld.ToArray()) if (g != null && g.TryGetComponent<Car>(out var c)) { car = c; storyOld.Remove(g); storyThings.Add(g); } if (car == null) { if (storyCarAt == default) { var c = Curb(new Vector3(590, 0, -206)); storyCarAt = c.at; storyCarYaw = c.yaw; } car = StoryCar("bl-sprint", "#A3202B", storyCarAt, storyCarYaw); }
            var at = Spot(car.transform.position - car.transform.right * 2.4f, 0.5f); var nico = Cast(Nico, at, Yaw(at, MePos)); Sfx("car_door", 0.5f); WoundPose.On(nico).Arms = WoundPose.Hands.Up; Mark(Spot(at - car.transform.right * 6, 0.6f), Yaw(at - car.transform.right * 6, at));
            Goal("busts-in-silhouette", "Get out and talk to Nico", at, "Nico"); yield return GetTo(at, 4.5f, true); WoundPose.Off(nico); yield return Meet(nico);
            yield return Tell(Nico, "Okay. Okay. You always could drive.", nico); yield return Tell(Me, "You took it off the hook in my house.", You.Look); yield return Tell(Nico, "He bought my brother's debts. Every one of them. Then he put the papers on the table and asked about your day.", nico);
            yield return Tell(Nico, "It was small things. Where you park. When you sleep. Then it was the jacket, and it was too late for small.", nico); yield return Tell(Nico, "There's a woman. Josie Bell. She keeps his books. She wrote down what he paid for that tape.", nico);
            yield return Choose("Nico Vale", "Eleven years. He's standing there with his hands shaking.", ("Let him go", "waving-hand", "Leave town. Don't come back"), ("Give him to Hale", "police-officer", "He tells her everything he told you"), ("Settle it here", "boxing-glove", "One fight. Then you're done"));
            if (chose == 0) { Pick_("nico free", "nico jailed", "nico beaten"); yield return Tell(Me, "Go. Before I remember more of it.", You.Look); yield return Tell(Nico, "I'll make this right. I don't know how. I will.", nico); CloseScene(); storyWalk.Add(Stroll(nico, Spot(at + Quaternion.Euler(0, 120, 0) * Vector3.forward * 45, 0.5f), 4.2f)); yield return Hold_(3); }
            else if (chose == 1) { Pick_("nico jailed", "nico free", "nico beaten"); yield return Tell(Me, "You're going to tell a detective all of that. Slowly.", You.Look); yield return Tell(Nico, "Yeah. I think I'd like to.", nico); CloseScene(); WoundPose.On(nico).Arms = WoundPose.Hands.Up; yield return Phone(Hale, (Hale, "A patrol car's a block away. Stay with him."), (Hale, "Josie Bell. That's a name I didn't have.")); }
            else
            {
                Pick_("nico beaten", "nico free", "nico jailed"); yield return Tell(Me, "Put your hands up. The other way.", You.Look); yield return Tell(Nico, "Fair enough.", nico); CloseScene(); gunOut = false; var b = StartBrawl(nico, false);
                if (b != null) { b.Hp = b.Full = 74; b.Skill = 0.35f; b.Temper = 1; fistsOn = true; fistUpUntil = Time.time + 12; Goal("boxing-glove", "Settle it"); while (!b.Beaten && b.Now != Scuffle.Do.Quit && nico != null && !nico.Limp && brawls.Contains(b)) { GoalBar(b.Hp / b.Full, Hud.Coral); yield return null; } } GoalBar(-1, default); yield return Hold_(1.2f); yield return Tell(Me, "Now we're done.");
            }
            storyCarAt = default;
        }

        // ---------- 8. Westbound ----------

        Vector3? westStart; Vector3 WestStart { get { if (westStart == null) westStart = OnInterstate(-150); return westStart.Value; } }

        /// The westbound side of I-10 there.
        Vector3 OnInterstate(float x)
        {
            EnsureRoadGraph(); Vector3 best = new Vector3(x, 0, PocketPet.Town.I10Z); float bd = 1e9f;
            foreach (var e in rEdges) { if (!e.Road.Name.StartsWith("I-10 West")) continue; Vector3 a = rNodes[e.A].P, b = rNodes[e.B].P; if (Mathf.Min(a.x, b.x) > x || Mathf.Max(a.x, b.x) < x) continue; var p = Vector3.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, x)); float d = Mathf.Abs(p.z - PocketPet.Town.I10Z); if (d < bd) { bd = d; best = p; float y = Mathf.Lerp(float.IsNaN(rNodes[e.A].Y) ? 0 : rNodes[e.A].Y, float.IsNaN(rNodes[e.B].Y) ? 0 : rNodes[e.B].Y, Mathf.InverseLerp(a.x, b.x, x)); best.y = y; } }
            best.y = PocketPet.Town.GroundY(best.x, best.z, 40); return best;
        }

        IEnumerator WestCall()
        {
            yield return Tell(Josie, "Is this... okay. My name's Josie Bell. I keep Silas Crane's books.");
            yield return Tell(Josie, "I have the page. What he paid for the tape, who he paid, all of it. He just found out I have it.");
            yield return Tell(Josie, "He's putting me in a car. The interstate, west. Please. He's coming back.");
        }

        IEnumerator WestChase()
        {
            var start = WestStart; Goal("motorway", "Catch Crane on I-10 West. Take a fast car", start, "I-10 West"); while (!InCar || Flat(MePos - start).magnitude > 130) { if (!InCar && Flat(MePos - start).magnitude < 160) GoalText("You need a car for this"); yield return null; }
            var first = OnInterstate(start.x - 70); var crane = StoryCar("bl-luxe", "#141519", first, 270); crane.transform.position = first; { var b = OnInterstate(start.x + 40); if (InCar) Mark(MePos, MyCar.transform.eulerAngles.y, true); else Mark(b, 270, true); }
            ClearWaypoint(false, true); var end = WestDive.Mouth + new Vector3(-70, 0, 0); end.y = WestDive.Line[WestDive.Line.Count - 1].y; var w = DriveTo(crane, WestDive.Mouth + new Vector3(4, 0, 0), 26, true); foreach (var p in WestDive.Line) if (p.x < WestDive.Mouth.x) w.Path.Add(Flat(p)); Relimit(w, 26);
            Goal("motorway", "Stay with Crane's car. Josie's in it"); Watch(crane, "Crane", "#E24A3B"); Chaser("bl-suv", "#1B1D22", 42); float t0 = Time.time, lost = 0, all = w.Left, lineAt = Time.time + 8; int sent = 1, said = 0;
            var lines = new (Who who, string line)[] { (Crane, "You do turn up. I'll give you that."), (Josie, "I'm in the back! He took my phone, but he forgot the other one!"), (Crane, "Do you know what's at the other end of this road? The ocean. I've bought most of it."), (Josie, "The notebook! I'm going to throw it! Look for red!") };
            while (WestDive.In(crane.transform.position) < 30 && !w.There)
            {
                float d = Flat(crane.transform.position - MePos).magnitude; w.Top = ChaseSpeed(w, 33); w.Health = Mathf.Max(w.Health, 40); lost = d > 230 ? lost + Time.deltaTime : Mathf.Max(0, lost - Time.deltaTime); if (lost > 10) { StoryFail("Crane got away with Josie"); yield return null; }
                float done = 1 - w.Left / all; if (sent < 3 && done > sent * 0.3f) { sent++; Chaser(sent == 2 ? "bl-v8" : "bl-suv", "#2A2D33", 48); } if (Save.hp < 50) Tale.style = false;
                if (Time.time > lineAt && said < 3) { var l = lines[said++]; lineAt = Time.time + 17; StoryLine(l.who, l.line); } if (said < 4 && WestDive.In(crane.transform.position) > -120) { said = 4; StoryLine(lines[3].who, lines[3].line); }
                GoalBar(Mathf.Clamp01(1 - d / 230), d < 120 ? Hud.Mint : Hud.Coral); yield return null;
            }
            Unwatch(); crane.gameObject.SetActive(false); foreach (var h in hounds) h.Out = true;
        }

        void Relimit(Wheel w, float top) { int n = w.Path.Count; var l = new float[n]; for (int i = 0; i < n; i++) l[i] = i < w.Limit.Length - 60 ? w.Limit[i] : top; w.Limit = l; w.Top = top; }

        /// Somebody on the phone while you've got your hands full.
        void StoryLine(Who w, string line) { Voice.Say(line, w.Her, w.Voice, w.Pitch, w.Rate, 1, true); Hud.Say(line, Shapes.Hex(w.Color), LineTime(line)); }

        IEnumerator WestTunnel()
        {
            var at = Footing(WestDive.Mouth + new Vector3(26, 0, 8.5f)); var g = Prop("Josie's notebook", at + Vector3.up * 0.03f, 24); Shapes.RoundedBox(g.transform, new Vector3(0, 0.05f, 0), new Vector3(0.34f, 0.07f, 0.46f), Shapes.Mat(Shapes.Hex("#D22F27"), 0.35f), "Cover", false, 0.015f); Shapes.Box(g.transform, new Vector3(0.012f, 0.05f, 0), new Vector3(0.33f, 0.045f, 0.45f), Shapes.Mat(Shapes.Hex("#F1ECDD"), 0.2f), "Pages"); { var beam = new GameObject("Glow").AddComponent<Light>(); beam.transform.SetParent(g.transform, false); beam.transform.localPosition = Vector3.up * 0.8f; beam.type = LightType.Point; beam.range = 5; beam.intensity = 1.4f; beam.color = Shapes.Hex("#FFB38A"); beam.shadows = LightShadows.None; }
            GoalBar(-1, default); Mark(Footing(WestDive.Mouth + new Vector3(70, 0, 5)), 270, true); Goal("open-book", "Josie threw something. Find the red notebook", at, "The notebook"); while (Flat(MePos - at).magnitude > (InCar ? 6.5f : 2.6f) || InCar && Mathf.Abs(MyCar.Speed) > 6) yield return null; ClearWaypoint(false, true); Sfx("cash_rustle", 0.7f); Drop(g);
            Goal("open-book", "One page is torn out. She still has it"); yield return Hold_(1.5f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Crane, (Crane, "You kept your money. I told you I'd never touch it."), (Crane, "I have your friend's word, your good name, and the only witness you've got."), (Me, "Where are you taking her?"), (Crane, "Somewhere with a view. Bring the dog. He'll like the beach."));
            yield return Tell(Me, Picked("nico free") ? "Nico, if you meant it, now's the time." : Picked("nico jailed") ? "Hale's got Nico. I've got a notebook. It's a start." : "One name down. One to go."); yield return ActCard();
        }

        IEnumerator ActCard()
        {
            OpenScene(); var m = WestDive.Mouth; float y = Footing(m + new Vector3(60, 0, 0)).y; EyeFrom(m + new Vector3(78, y + 9, 26), m + new Vector3(0, y + 5, 0), 42, new Vector3(-1.6f, 0, -0.3f)); Sfx("jingle_skill", 0.8f);
            var t = Ui.Label("Act", scene_, "THE FALL", 96, Color.white, true); t.raycastTarget = false; Ui.Shadow(t, 0.7f, 5); Ui.Place(t.rectTransform, Center, Center, new Vector2(0, 60), new Vector2(1500, 130)); var u = Ui.Label("Next", scene_, "Act 1 complete   ·   Next, High Tide", 34, Hud.Gold, true); u.raycastTarget = false; Ui.Shadow(u, 0.7f, 3); Ui.Place(u.rectTransform, Center, Center, new Vector2(0, -30), new Vector2(1500, 56)); skip = false; for (float s = 0; s < 6 && !skip; s += Time.deltaTime) yield return null; CloseScene();
        }
    }
}
