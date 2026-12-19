using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    // Standalone Windows x64 build into a fresh, non-overwriting folder under Builds/TheSixthChime/.
    // Unlike ArchiveWindowsBuild.Run this never calls EditorApplication.Exit, so it can run both from
    // batchmode (-executeMethod) and from an editor that must stay open.
    public static class WorldMergeBuild
    {
        const string Menu = "Arcane Archive/构建 Windows x64";

        [MenuItem(Menu, true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorUtility.scriptCompilationFailed && !BuildPipeline.isBuildingPlayer;

        [MenuItem(Menu)]
        static void BuildFromMenu() => Build();

        public static string Build()
        {
            string root = "Builds/TheSixthChime";
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string folder = root + "/win64-" + stamp;
            int suffix = 2;
            while (Directory.Exists(folder)) folder = root + "/win64-" + stamp + "-" + (suffix++);
            Directory.CreateDirectory(folder);
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.StandaloneWindows64,
                locationPathName = folder + "/TheSixthChime.exe",
                options = BuildOptions.CompressWithLz4
            };
            var report = new StringBuilder();
            report.AppendLine("The Sixth Chime Windows x64 build");
            report.AppendLine("time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("folder=" + Path.GetFullPath(folder));
            report.AppendLine("scenes=" + string.Join("; ", scenes));
            try
            {
                BuildReport build = BuildPipeline.BuildPlayer(options);
                report.AppendLine("result=" + build.summary.result);
                report.AppendLine("totalSize=" + build.summary.totalSize);
                report.AppendLine("totalTime=" + build.summary.totalTime);
                report.AppendLine("totalErrors=" + build.summary.totalErrors + " totalWarnings=" + build.summary.totalWarnings);
                foreach (var step in build.steps)
                    report.AppendLine("step=" + step.name + " seconds=" + step.duration.TotalSeconds.ToString("F1"));
                // Bee can flag its optional editor type database pass as failed on a
                // non-ASCII path even when the player succeeds. Ask Unity to verify
                // the editor assemblies again before returning to Play.
                if (!Application.isBatchMode && build.summary.result == BuildResult.Succeeded &&
                    EditorUtility.scriptCompilationFailed)
                    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
            }
            catch (Exception error)
            {
                report.AppendLine("result=Exception");
                report.AppendLine(error.ToString());
            }
            string text = report.ToString();
            string logPath = Path.Combine(folder, "build_log.txt");
            File.WriteAllText(logPath, text);
            Debug.Log("Windows x64 · " + logPath);
            return text;
        }
    }
}
