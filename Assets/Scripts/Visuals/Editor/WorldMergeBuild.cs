using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    // Standalone Windows x64 build into a fresh, non-overwriting folder under Builds/WorldMerge/.
    // Unlike ArchiveWindowsBuild.Run this never calls EditorApplication.Exit, so it can run both from
    // batchmode (-executeMethod) and from an editor that must stay open.
    public static class WorldMergeBuild
    {
        public static string Build()
        {
            string root = "Builds/WorldMerge";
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
                locationPathName = folder + "/CloudMemoryLibrary.exe",
                options = BuildOptions.CompressWithLz4
            };
            var report = new StringBuilder();
            report.AppendLine("WorldMerge Windows x64 build");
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
            }
            catch (Exception error)
            {
                report.AppendLine("result=Exception");
                report.AppendLine(error.ToString());
            }
            Directory.CreateDirectory("Logs/WorldMerge/build");
            string text = report.ToString();
            File.WriteAllText("Logs/WorldMerge/build/build_log.txt", text);
            File.AppendAllText("Logs/WorldMerge/build/build_history.txt", "---\n" + text);
            return text;
        }
    }
}
