#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Prepares the exported Xcode project so the native app can embed UnityFramework:
    /// the game data ships inside the framework, and the bridge header is public.
    public static class XcodePostProcess
    {
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string framework = project.GetUnityFrameworkTargetGuid();

            string data = project.FindFileGuidByProjectPath("Data");
            if (data != null)
                project.AddFileToBuildSection(framework, project.GetResourcesBuildPhaseByTarget(framework), data);
            else
                Debug.LogWarning("[PocketPet] Data folder not found in the Xcode project.");

            string header = project.FindFileGuidByProjectPath("Libraries/Plugins/iOS/PocketPetBridge.h");
            if (header != null) project.AddPublicHeaderToBuild(framework, header);
            else Debug.LogWarning("[PocketPet] Bridge header not found in the Xcode project.");

            project.SetBuildProperty(framework, "ENABLE_BITCODE", "NO");
            // Local reminders (Plugins/iOS/PocketPetNotify.mm).
            project.AddFrameworkToProject(framework, "UserNotifications.framework", false);
            project.WriteToFile(projectPath);

            string umbrella = Path.Combine(path, "UnityFramework", "UnityFramework.h");
            if (File.Exists(umbrella))
            {
                string text = File.ReadAllText(umbrella);
                if (!text.Contains("PocketPetBridge.h"))
                    File.WriteAllText(umbrella, text + "\n#import <UnityFramework/PocketPetBridge.h>\n");
            }
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.root.SetString("CFBundleDisplayName", "Pocket Pet");
            plist.WriteToFile(plistPath);
            Debug.Log("[PocketPet] Xcode project prepared.");
        }
    }
}
#endif
