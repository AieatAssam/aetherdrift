#if UNITY_IOS
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace Aetherdrift.EditorTools
{
    /// <summary>What Apple asks of an upload and Unity leaves out. Runs on every Xcode project Unity writes.</summary>
    sealed class StorePolish : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            string to = report.summary.outputPath;

            string info = Path.Combine(to, "Info.plist"); var plist = new PlistDocument(); plist.ReadFromFile(info);
            // The Input System package holds step-counter code. The game never calls it, but Apple rejects an upload that has the code and no reason.
            plist.root.SetString("NSMotionUsageDescription", "The Quiet Dark does not use motion data.");
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(info);

            // The engine's code is linked into this framework, so its reasons belong here too. Unity lists most of them only beside its own copy.
            string manifest = Path.Combine(to, "UnityFramework/PrivacyInfo.xcprivacy"); var privacy = new PlistDocument();
            if (File.Exists(manifest)) privacy.ReadFromFile(manifest); else throw new BuildFailedException("No privacy manifest at " + manifest);
            var used = privacy.root["NSPrivacyAccessedAPITypes"]?.AsArray() ?? privacy.root.CreateArray("NSPrivacyAccessedAPITypes");
            foreach (var (category, reason) in new[] { ("SystemBootTime", "35F9.1"), ("DiskSpace", "E174.1"), ("UserDefaults", "CA92.1"), ("FileTimestamp", "C617.1") }) Declare(used, "NSPrivacyAccessedAPICategory" + category, reason);
            privacy.WriteToFile(manifest);

            // Only the app itself may carry a provisioning profile, so tools/store_build.sh hands it over by this name.
            string project = PBXProject.GetPBXProjectPath(to); var pbx = new PBXProject(); pbx.ReadFromFile(project);
            pbx.SetBuildProperty(pbx.GetUnityMainTargetGuid(), "PROVISIONING_PROFILE_SPECIFIER", "$(APP_PROFILE)");
            pbx.WriteToFile(project);
        }

        static void Declare(PlistElementArray used, string category, string reason)
        {
            PlistElementArray reasons = null;
            foreach (var e in used.values) if (e.AsDict()["NSPrivacyAccessedAPIType"].AsString() == category) reasons = e.AsDict()["NSPrivacyAccessedAPITypeReasons"].AsArray();
            if (reasons == null) { var entry = used.AddDict(); entry.SetString("NSPrivacyAccessedAPIType", category); reasons = entry.CreateArray("NSPrivacyAccessedAPITypeReasons"); }
            foreach (var r in reasons.values) if (r.AsString() == reason) return;
            reasons.AddString(reason);
        }
    }
}
#endif
