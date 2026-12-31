#if UNITY_IOS
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEditor.iOS.Xcode.Extensions;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Prepares the exported Xcode project so the native app can embed UnityFramework:
    /// the game data ships inside the framework, and the bridge header is public.
    public static class XcodePostProcess
    {
        /// Unity 6.3 holds a hot phone to 30 frames a second, and a very hot one to 15, whatever the game asks for.
        /// The game picks its own pace for a hot phone (FramePace), so this hands the choice back to it.
        static void OwnPace(string path)
        {
            string file = Path.Combine(path, "Classes", "UnityAppController+Thermal.mm");
            if (!File.Exists(file)) { Debug.LogWarning("[PocketPet] No thermal frame rate code in the Xcode project."); return; }
            string text = File.ReadAllText(file);
            var start = Regex.Match(text, @"adjustFrameRateForThermalState:\s*\([^)]*\)\s*(\w+)\s*\{");
            if (!start.Success) { Debug.LogWarning("[PocketPet] The thermal frame rate code has changed, hot phones stay held to 30:\n" + text); return; }
            File.WriteAllText(file, text.Insert(start.Index + start.Length, "\n    return " + start.Groups[1].Value + ";   // Pocket Pet paces itself\n"));
            Debug.Log("[PocketPet] The game picks its own pace on a hot phone.");
        }

        /// The picture iOS shows by itself while it opens the app: the same dark as the loading screen that follows
        /// it (PocketPetLoading.mm), so one runs into the other without a flash.
        static void DarkLaunch(string path)
        {
            int n = 0;
            foreach (var file in Directory.GetFiles(path, "LaunchScreen*.storyboard"))
            {
                string text = File.ReadAllText(file), was = text;
                text = Regex.Replace(text, "<color key=\"backgroundColor\"[^>]*/>", "<color key=\"backgroundColor\" red=\"0.043\" green=\"0.055\" blue=\"0.078\" alpha=\"1\" colorSpace=\"custom\" customColorSpace=\"sRGB\"/>");
                text = Regex.Replace(text, "<imageView (?!hidden)", "<imageView hidden=\"YES\" ");
                if (text != was) { File.WriteAllText(file, text); n++; }
            }
            if (n == 0) Debug.LogWarning("[PocketPet] No launch screen found to darken."); else Debug.Log("[PocketPet] " + n + " launch screens darkened.");
        }

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string framework = project.GetUnityFrameworkTargetGuid();

            string data = project.FindFileGuidByProjectPath("Data");
            // Only the app itself holds the game's data. Since the days Unity sat inside another app the framework carried a second
            // copy that nothing read, so the game took twice its room on a phone (TestFlight 478: 800 MB for nothing).
            if (data == null)
                Debug.LogWarning("[PocketPet] Data folder not found in the Xcode project.");

            string header = project.FindFileGuidByProjectPath("Libraries/Plugins/iOS/PocketPetBridge.h");
            if (header != null) project.AddPublicHeaderToBuild(framework, header);
            else Debug.LogWarning("[PocketPet] Bridge header not found in the Xcode project.");

            project.SetBuildProperty(framework, "ENABLE_BITCODE", "NO");
            // Local reminders (Plugins/iOS/PocketPetNotify.mm).
            project.AddFrameworkToProject(framework, "UserNotifications.framework", false);
            project.AddFrameworkToProject(framework, "AVFoundation.framework", false);   // spoken lines (PocketPetSpeak.mm)
            AddWidget(project, path);
            project.WriteToFile(projectPath);

            string umbrella = Path.Combine(path, "UnityFramework", "UnityFramework.h");
            if (File.Exists(umbrella))
            {
                string text = File.ReadAllText(umbrella);
                if (!text.Contains("PocketPetBridge.h"))
                    File.WriteAllText(umbrella, text + "\n#import <UnityFramework/PocketPetBridge.h>\n");
            }
            OwnPace(path);
            DarkLaunch(path);
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Photo mode saves the pictures you take in the game to your Photos.");
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.root.SetString("CFBundleDisplayName", "Pocket Pet");
            // Lets the game pick any beat the screen can show, so it can hold an even 40 frames a second
            // when 60 is too much (see FramePace). The game itself never asks for more than 60.
            plist.root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true);
            // The game folder shows in the Files app (On My iPhone > Pocket Pet), so the save and
            // errors.txt can be shared when something goes wrong.
            plist.root.SetBoolean("UIFileSharingEnabled", true);
            plist.root.SetBoolean("LSSupportsOpeningDocumentsInPlace", true);
            plist.WriteToFile(plistPath);
            Debug.Log("[PocketPet] Xcode project prepared.");
        }

        /// Adds the home screen widget (Unity/PocketPetWorld/Widget) as an app extension.
        /// Delete Widget/enabled to leave it out.
        static void AddWidget(PBXProject project, string path)
        {
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Widget"));
            if (!File.Exists(Path.Combine(source, "enabled"))) { Debug.Log("[PocketPet] Widget is turned off."); return; }
            string folder = Path.Combine(path, "PocketPetWidget");
            Directory.CreateDirectory(folder);
            foreach (var name in new[] { "PocketPetWidget.swift", "Info.plist", "PocketPetWidget.entitlements" })
                File.Copy(Path.Combine(source, name), Path.Combine(folder, name), true);
            File.Copy(Path.Combine(source, "PocketPet.entitlements"), Path.Combine(path, "PocketPet.entitlements"), true);

            string main = project.GetUnityMainTargetGuid();
            string team = PlayerSettings.iOS.appleDeveloperTeamID;
            string ext = project.AddAppExtension(main, "PocketPetWidget", "com.meridianugc.pocketpet.widget", "PocketPetWidget/Info.plist");
            string swift = project.AddFile("PocketPetWidget/PocketPetWidget.swift", "PocketPetWidget/PocketPetWidget.swift");
            project.AddFileToBuild(ext, swift);
            project.AddFile("PocketPetWidget/Info.plist", "PocketPetWidget/Info.plist");
            project.AddFile("PocketPetWidget/PocketPetWidget.entitlements", "PocketPetWidget/PocketPetWidget.entitlements");
            project.AddFrameworkToProject(ext, "WidgetKit.framework", false);
            project.AddFrameworkToProject(ext, "SwiftUI.framework", false);
            foreach (var config in project.BuildConfigNames())
            {
                string guid = project.BuildConfigByName(ext, config);
                project.SetBuildPropertyForConfig(guid, "SWIFT_VERSION", "5.0");
                project.SetBuildPropertyForConfig(guid, "IPHONEOS_DEPLOYMENT_TARGET", "17.0");
                project.SetBuildPropertyForConfig(guid, "TARGETED_DEVICE_FAMILY", "1,2");
                project.SetBuildPropertyForConfig(guid, "PRODUCT_BUNDLE_IDENTIFIER", "com.meridianugc.pocketpet.widget");
                project.SetBuildPropertyForConfig(guid, "PRODUCT_NAME", "PocketPetWidget");
                project.SetBuildPropertyForConfig(guid, "INFOPLIST_FILE", "PocketPetWidget/Info.plist");
                project.SetBuildPropertyForConfig(guid, "CODE_SIGN_ENTITLEMENTS", "PocketPetWidget/PocketPetWidget.entitlements");
                project.SetBuildPropertyForConfig(guid, "CODE_SIGN_STYLE", "Automatic");
                project.SetBuildPropertyForConfig(guid, "SKIP_INSTALL", "YES");
                project.SetBuildPropertyForConfig(guid, "LD_RUNPATH_SEARCH_PATHS", "$(inherited) @executable_path/Frameworks @executable_path/../../Frameworks");
                project.SetBuildPropertyForConfig(guid, "ENABLE_BITCODE", "NO");
                project.SetBuildPropertyForConfig(guid, "SWIFT_EMIT_LOC_STRINGS", "NO");
                if (!string.IsNullOrEmpty(team)) project.SetBuildPropertyForConfig(guid, "DEVELOPMENT_TEAM", team);
            }
            project.AddFile("PocketPet.entitlements", "PocketPet.entitlements");
            project.SetBuildProperty(main, "CODE_SIGN_ENTITLEMENTS", "PocketPet.entitlements");
            Debug.Log("[PocketPet] Widget extension added.");
        }
    }
}
#endif
