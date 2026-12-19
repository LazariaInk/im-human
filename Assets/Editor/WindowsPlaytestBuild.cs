using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ImHuman.EditorTools
{
    public static class WindowsPlaytestBuild
    {
        private const string Request = "Temp/build-windows.request";
        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            if (File.Exists(Request)) EditorApplication.delayCall += RequestedBuild;
        }
        private static void RequestedBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            Build();
        }
        [MenuItem("I'm Human/Build Windows playtest %#&F6")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Stop Play Mode before building the Windows playtest.");
                return;
            }

            string directory = "Builds/Im-Human-Windows-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss");
            Directory.CreateDirectory(directory);
            string reportPath = Path.Combine(directory, "build-status.txt");
            File.WriteAllText(reportPath, "BUILDING " + DateTimeOffset.Now.ToString("O"));
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = ImHuman.Online.ShipSceneCatalog.BuildPaths(),
                    locationPathName = Path.Combine(directory, "I'm Human.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.StrictMode
                });
                BuildSummary result = report.summary;
                File.WriteAllText(reportPath,
                    result.result + "\n" + result.outputPath + "\nBytes: " + result.totalSize +
                    "\nErrors: " + result.totalErrors + "\nWarnings: " + result.totalWarnings);
                if (result.result != BuildResult.Succeeded)
                    Debug.LogError("Windows playtest build: " + result.result);
            }
            catch (Exception error)
            {
                File.WriteAllText(reportPath, "FAILED\n" + error.GetType().Name);
                Debug.LogException(error);
            }
        }
    }
}
