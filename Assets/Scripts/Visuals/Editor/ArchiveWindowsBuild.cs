using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    internal static class ArchiveWindowsBuild
    {
        public static void Run()
        {
            bool nativeSmoke = Environment.GetCommandLineArgs().Contains("-archive-native-qa");
            var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target = BuildTarget.StandaloneWindows64,
                locationPathName = nativeSmoke ? "Builds/ArchiveNativeQA/IMMonster.exe" : "Builds/ArchiveStory/IMMonster.exe",
                options = BuildOptions.CompressWithLz4,
                extraScriptingDefines = nativeSmoke ? new[] { "ARCHIVE_NATIVE_QA" } : Array.Empty<string>()
            });
            Debug.Log($"ARCHIVE_WINDOWS_BUILD {build.summary.result} ({build.summary.totalSize} bytes)");
            EditorApplication.Exit(build.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
