using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SurfTour.EditorTools
{
    /// <summary>Menu and command-line builds (design 17).</summary>
    public static class BuildScripts
    {
        const string AndroidPath = "Builds/Android/SurfTour.apk";
        const string IOSPath = "Builds/iOS";

        [MenuItem("Surf Tour/Build Android APK")]
        static void BuildAndroidMenu() => BuildAndroid();

        [MenuItem("Surf Tour/Build iOS Xcode Project")]
        static void BuildIOSMenu() => BuildIOS();

        public static void BuildAndroidCli() { if (!BuildAndroid()) EditorApplication.Exit(1); }
        public static void BuildIOSCli() { if (!BuildIOS()) EditorApplication.Exit(1); }

        static bool BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            return Build(BuildTarget.Android, AndroidPath);
        }

        static bool BuildIOS() => Build(BuildTarget.iOS, IOSPath);

        static bool Build(BuildTarget target, string path)
        {
            ProjectSetup.Run(false);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                target = target,
                locationPathName = path,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var result = report.summary.result;
            Debug.Log("[SurfTour] Build " + target + ": " + result + " (" + report.summary.totalSize + " bytes) -> " + path);
            return result == BuildResult.Succeeded;
        }
    }
}
