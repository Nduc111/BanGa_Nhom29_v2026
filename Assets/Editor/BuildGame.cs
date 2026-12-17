using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CI.Build
{
    public static class BuildGame
    {
        [MenuItem("Bắn Gà/Build Windows x64")]
        public static void Windows()
        {
            string destination = Path.Combine(Path.GetDirectoryName(Application.dataPath),
                "Build", "Windows", "BanGaVuTru.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            PlayerSettings.productName = "Bắn Gà Vũ Trụ";
            PlayerSettings.companyName = "Nhom29";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.MaximizedWindow;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Scene_Main.unity" },
                locationPathName = destination,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build: " + report.summary.result + ", " + report.summary.totalErrors + " error(s).");
            Debug.Log("Windows build succeeded: " + destination);
        }
    }
}
