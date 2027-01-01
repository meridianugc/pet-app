using UnityEngine;

namespace PocketPet
{
    /// Dancing, hands and wounds turn a person's bones on top of the clip. Every one of those turns goes back before the
    /// animator looks again: now and then it takes the shape it finds for how the body is built (switched on again, a new
    /// movement), and then somebody who danced or flinched walked around bent over for good.
    /// This half looks first, before anybody has turned anything; BonesBackLate puts it all back at the end of Update.
    [DefaultExecutionOrder(-1000)]
    public class BonesBack : MonoBehaviour
    {
        static readonly string[] Names = { "Hips", "Abdomen", "Torso", "Neck", "Head", "Shoulder.L", "Shoulder.R", "UpperArm.L", "UpperArm.R", "LowerArm.L", "LowerArm.R", "Fist.L", "Fist.R" };
        readonly Transform[] bones = new Transform[13]; readonly Quaternion[] plain = new Quaternion[13];
        Avatar who; Transform bound; Groove groove; Gesture hands; WoundPose wound; bool kept; float look;

        public static void On(GameObject person)
        {
            if (person.TryGetComponent<BonesBack>(out var b)) { b.look = 0; return; } if (!person.TryGetComponent<Avatar>(out var a)) return;
            b = person.AddComponent<BonesBack>(); b.who = a; person.AddComponent<BonesBackLate>().Early = b;
        }

        void LateUpdate()
        {
            kept = false; if (who == null || who.Limp || who.Asleep || who.Body == null) return;
            if ((look -= Time.deltaTime) <= 0) { look = 2; TryGetComponent(out groove); TryGetComponent(out hands); TryGetComponent(out wound); }
            if (!(groove != null && groove.enabled && groove.Now != Groove.Mode.Off || hands != null && hands.Busy || wound != null && !wound.Idle)) return;
            if (who.Body != bound)
            {
                bound = who.Body; System.Array.Clear(bones, 0, bones.Length);
                foreach (var t in bound.GetComponentsInChildren<Transform>(true)) { int i = System.Array.IndexOf(Names, t.name); if (i >= 0 && bones[i] == null) bones[i] = t; }
            }
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) plain[i] = bones[i].localRotation; kept = true;
        }

        public void Restore() { if (!kept || who == null || who.Limp || who.Body != bound) return; for (int i = 0; i < bones.Length; i++) if (bones[i] != null) bones[i].localRotation = plain[i]; }
    }
}
