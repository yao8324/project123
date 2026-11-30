using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.Visuals.Editor
{
    public static class RiftwatchPlaytestBuild
    {
        public static void Run()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length < 2 || scenes[0] != ThreeBossBuilder.Scene ||
                !scenes.Contains("Assets/Scenes/SoulbinderComplete.unity"))
                throw new InvalidOperationException("Riftwatch requires both campaign scenes and the book as its first scene.");

            var output = Path.GetFullPath("Builds/Riftwatch-1.0.11-Windows/Riftwatch.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var api = PlayerSettings.GetGraphicsAPIs(target);
            var autoApi = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var mode = PlayerSettings.fullScreenMode;
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 });
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = target,
                    options = BuildOptions.CompressWithLz4
                });
                var result = report.summary;
                File.WriteAllText("Logs/Riftwatch-WindowsBuild.txt",
                    $"{result.result}\nErrors: {result.totalErrors}\nWarnings: {result.totalWarnings}\n{output}\n");
                if (result.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Riftwatch playtest build failed.");
                Debug.Log("RIFTWATCH_BUILD_PASS " + output);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(target, api);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, autoApi);
                PlayerSettings.fullScreenMode = mode;
            }
        }
    }
}

