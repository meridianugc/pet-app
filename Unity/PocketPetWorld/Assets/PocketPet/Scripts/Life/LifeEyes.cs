using UnityEngine;

namespace PocketPet
{
    /// First person on foot: what your body does while the view looks through its eyes (Core/EyeView.cs is the camera).
    /// The stick walks you the way you look, sideways and backward without turning round. When something else moves you
    /// (walking to a thing you tapped, sitting, an elevator), the view goes with the body. Things you do with your whole
    /// body are watched from behind, so you see them.
    public partial class Life
    {
        Vector3 eyesPos; float eyesYaw, eyesLed, eyesBack; bool eyesAim;

        /// Did something besides your own feet move you since last frame?
        void EyesBefore()
        {
            var t = You.transform; var d = t.position - eyesPos; d.y = 0;
            if (d.sqrMagnitude > 0.0004f || Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, eyesYaw)) > 2)
            {
                eyesLed = CameraRig.Clock + 0.3f;
                // A door or a tapped place set you facing its own way: don't turn back to where you looked before.
                if (eyesAim) EyesLetGo();
            }
        }

        void EyesAfter() { eyesPos = You.transform.position; eyesYaw = You.transform.eulerAngles.y; }

        /// The stick, as first person walks it.
        Vector2 EyesWalk(Vector2 v)
        {
            if (!Rig.Eyes) return v;
            // One thumb is enough: leaning the stick aside also turns you, unless another finger is looking around.
            if (!gunOut && Rig.LookedAgo > 0.6f && v.sqrMagnitude > 0.02f) Rig.Yaw += v.x * 75 * Mathf.Clamp01(v.y + 0.35f) * Time.deltaTime;
            if (v.y < 0) v *= Mathf.Lerp(1, 0.7f, -v.y);
            return v;
        }

        void EyesTick()
        {
            if (!CameraRig.FirstPerson) { EyesLetGo(); Rig.StepBack = false; Rig.BodyLeads = false; Rig.Glance = null; ShowViewButton(); return; }
            var job = You.Current; bool doing = job != null && job.Step == Sim.Job.Phase.Do; var hands = You.Hands != null ? You.Hands.Now : PocketPet.Gesture.Kind.None;
            bool whole = You.Lying || You.Bike != null || You.Swim != null && You.Swim.Swimming || dying || HandsBusy || You.Look.Current == "victory" || WatchMe || hands == PocketPet.Gesture.Kind.Drink && !You.Sitting
                || hands == PocketPet.Gesture.Kind.Lift || hands == PocketPet.Gesture.Kind.Jacks || hands == PocketPet.Gesture.Kind.Pushup
                || doing && !You.Sitting && (You.Look.Current == "run" || You.Look.Current == "walk" || You.Look.Current == "jump" || You.Look.Current == "climb" || You.Look.Current == "roll");
            // Cooking, washing up, taking something out of the fridge: there's more to see from behind than of a cupboard door.
            whole |= doing && !You.Sitting && hands == PocketPet.Gesture.Kind.None && !job.Act.App && !IsDoorAct(job.Act) && job.Act.Minutes > 5;
            if (whole) eyesBack = CameraRig.Clock + 0.35f;
            Rig.StepBack = CameraRig.Clock < eyesBack;
            if (You.Lying && !Rig.Lying) { Rig.Yaw = You.transform.eulerAngles.y + 150; Rig.ShoulderPitch = 32; }
            Rig.Lying = You.Lying;

            bool walks = Hud.Walking && !InCar && !garageRide && !onCoaster && !Sniping && !InBootCamp && !armyScript;
            bool free = Rig.Eyes && walks && !OnLadder && job == null && !You.OnPath && !You.Sitting && CameraRig.Clock >= eyesLed;
            if (!free && !Rig.BodyLeads) Rig.LetBodyLead();
            Rig.BodyLeads = !free;
            Rig.Glance = doing && !job.Act.App && (hands != PocketPet.Gesture.Kind.None && hands != PocketPet.Gesture.Kind.Call && hands != PocketPet.Gesture.Kind.Talk && hands != PocketPet.Gesture.Kind.Salute && hands != PocketPet.Gesture.Kind.Attention || job.Act.Prop != null || job.Thing != null && job.Thing.Touch.HasValue) ? 30 : doing ? 3 : (float?)null;
            // With a gun up, aiming already turns you (LifeAim.cs). Behind cover the wall does.
            if (free && !inCover && rollLeft <= 0 && vaultAt < 0)
            {
                if (!gunOut || !You.AimYaw.HasValue) You.AimYaw = Rig.Yaw;
                GunPose.On(You.Look).Strafe = eyesAim = true;
            }
            else EyesLetGo();
            ShowViewButton();
        }

        void EyesLetGo()
        {
            if (!eyesAim) return;
            eyesAim = false;
            if (!gunOut) { You.AimYaw = null; GunPose.On(You.Look).Strafe = false; }
        }

        void ShowViewButton() => Hud.ShowView(Rig.FollowTarget != You.transform ? 0 : CameraRig.FirstPerson ? 1 : 2);

        /// The view button: back to you first if you're looking elsewhere, then first person and third person in turn.
        void SwitchView()
        {
            if (InPlane || flyRide || bullOn) return;
            if (Rig.FollowTarget != You.transform) { Rig.FollowTarget = You.transform; Rig.Distance = 9; return; }
            Rig.SetFirstPerson(!CameraRig.FirstPerson);
        }
    }
}
