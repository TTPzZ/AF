using System;
using System.IO;
using AF.Client.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AF.Client.Editor
{
    public static class AFBuildPipeline
    {
        private const string ScenesDir = "Assets/_Project/Scenes";

        [MenuItem("AF/Build Windows Client (Windowed 1280x720)")]
        public static void BuildWindowsClientFromMenu()
        {
            BuildWindowsClientInternal(exitOnFail: false);
        }

        public static void BuildWindowsClientFromCli()
        {
            BuildWindowsClientInternal(exitOnFail: true);
        }

        private static void BuildWindowsClientInternal(bool exitOnFail)
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string outputDir = Path.Combine(repoRoot, "builds", "WindowsClient");
            Directory.CreateDirectory(outputDir);
            string exePath = Path.Combine(outputDir, "AF.exe");

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.productName = "AF";

            string[] scenes =
            {
                ScenesDir + "/" + AFSceneNames.HomesteadScene + ".unity",
                ScenesDir + "/" + AFSceneNames.BossArenaScene + ".unity"
            };

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"AFBuildPipeline failed: {summary.result} (errors: {summary.totalErrors})");
                if (exitOnFail) EditorApplication.Exit(1);
                return;
            }

            string configPath = Path.Combine(outputDir, ClientRuntimeConfig.ConfigFileName);
            if (!File.Exists(configPath))
            {
                var cfg = new AfClientConfigFile
                {
                    backendBaseUrl = ClientRuntimeConfig.DefaultBackendUrl,
                    defaultHostAddress = ClientRuntimeConfig.DefaultHostAddress
                };
                File.WriteAllText(configPath, JsonUtility.ToJson(cfg, prettyPrint: true));
            }

            Debug.Log($"AFBuildPipeline succeeded: {exePath} ({summary.totalSize / (1024 * 1024)} MB)");
            if (exitOnFail) EditorApplication.Exit(0);
        }
    }
}
