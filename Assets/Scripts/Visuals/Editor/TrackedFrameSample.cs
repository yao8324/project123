using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ArcaneArchive.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace ArcaneArchive.Visuals.Editor
{
    // Opt-in only, in an isolated Play session. Never query the physical controllers for a preview.
    internal sealed class TrackedFrameSample
    {
        const string Menu = "Arcane Archive/PC VR 真机测试/记录 30 秒性能";
        static TrackedFrameSample current;
        readonly List<float> frames = new(4096), gpu = new(4096);
        readonly string folder = LibraryDataPaths.RequireIsolatedTestRoot();
        readonly string scene = SceneManager.GetActiveScene().name;
        readonly bool preview = TrackedView.ReadControls != null;
        readonly bool detail = WorldMergeSettings.VrDetail;
        XRDisplaySubsystem display;
        double start, nextScan;
        float refresh;
        int lastFrame, skipped, scans, head, left, right;

        [MenuItem(Menu, true)]
        static bool Available() => current == null && EditorApplication.isPlaying && !EditorApplication.isPaused &&
            LibraryDataPaths.IsTest && TrackedView.Active && (PcVrSession.Live || TrackedView.ReadControls != null);

        [MenuItem(Menu)]
        static void Begin()
        {
            if (!Available()) return;
            var sample = new TrackedFrameSample();
            if (!sample.preview)
            {
                var manager = XRGeneralSettings.Instance?.Manager;
                sample.display = manager?.activeLoader?.GetLoadedSubsystem<XRDisplaySubsystem>();
                if (sample.display == null || !sample.display.running)
                {
                    Debug.LogWarning("OpenXR 显示尚未就绪，未开始记录。");
                    return;
                }
            }
            current = sample;
            sample.lastFrame = Time.frameCount;
            sample.start = EditorApplication.timeSinceStartup;
            RenderPipelineManager.beginCameraRendering += sample.Frame;
            EditorApplication.update += sample.Poll;
            EditorApplication.playModeStateChanged += sample.StateChanged;
            Debug.Log("开始记录 30 秒帧时间，请保持当前画质和场景。");
        }

        void StateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
        }

        void Stop()
        {
            RenderPipelineManager.beginCameraRendering -= Frame;
            EditorApplication.update -= Poll;
            EditorApplication.playModeStateChanged -= StateChanged;
            current = null;
        }

        // Multiple cameras, stacked views and multipass stereo can render in the same player frame.
        void Frame(ScriptableRenderContext context, Camera camera)
        {
            int number = Time.frameCount;
            if (!camera || camera.cameraType != CameraType.Game || number <= lastFrame) return;
            skipped += number - lastFrame - 1;
            lastFrame = number;
            float ms = Time.unscaledDeltaTime * 1000;
            if (ms > 0 && float.IsFinite(ms)) frames.Add(ms);
            if (display != null && display.running && display.TryGetAppGPUTimeLastFrame(out float seconds) &&
                seconds > 0 && float.IsFinite(seconds)) gpu.Add(seconds * 1000);
        }

        static int Tracked(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked) ? 1 : 0;
        }

        void Poll()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || EditorApplication.isPaused ||
                !TrackedView.Active || preview != (TrackedView.ReadControls != null) ||
                (!preview && (!PcVrSession.Live || display == null || !display.running)) ||
                detail != WorldMergeSettings.VrDetail || (now >= nextScan && (!LibraryDataPaths.IsTest || SceneManager.GetActiveScene().name != scene)))
            {
                Stop();
                Debug.LogWarning("测试状态、场景或画质已改变，请在稳定后重新记录。");
                return;
            }
            if (now >= nextScan)
            {
                nextScan = now + .25;
                if (!preview)
                {
                    scans++;
                    head += Tracked(XRNode.Head);
                    left += Tracked(XRNode.LeftHand);
                    right += Tracked(XRNode.RightHand);
                    if (display.TryGetDisplayRefreshRate(out float hz) && hz > 0 && float.IsFinite(hz)) refresh = hz;
                }
            }
            if (now - start < 30) return;
            Stop();
            if (frames.Count == 0 || !LibraryDataPaths.IsTest || LibraryDataPaths.RequireIsolatedTestRoot() != folder)
            {
                Debug.LogWarning("未录得游戏相机画面，或测试目录已经切换。");
                return;
            }
            var report = new StringBuilder();
            report.AppendLine(preview ? "编辑器跟踪预览（模拟输入）" : "编辑器 PC VR（OpenXR）");
            report.AppendLine($"{scene} · {(detail ? "清晰" : "流畅")} · {now - start:F1} s");
            report.AppendLine("头显刷新率  " + (refresh > 0 ? $"{refresh:F2} Hz" : "未提供"));
            if (scans > 0) report.AppendLine($"设备有效抽样  头显 {head}/{scans}  左手 {left}/{scans}  右手 {right}/{scans}");
            report.AppendLine("游戏帧间隔  " + Summary(frames));
            report.AppendLine("XR 应用 GPU 时间  " + Summary(gpu));
            report.AppendLine($"未采样的游戏帧  {skipped}。游戏帧间隔包含编辑器与同步开销，无法推断串流或合成器掉帧。");
            var path = Path.Combine(folder, $"frames-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
            try
            {
                File.WriteAllText(path, report.ToString());
                Debug.Log(report.ToString() + path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("帧记录无法保存。 " + e.Message);
            }
        }

        static string Summary(List<float> values)
        {
            if (values.Count == 0) return "未提供";
            values.Sort();
            int n = values.Count;
            float median = (values[(n - 1) / 2] + values[n / 2]) * .5f;
            return $"{n} 帧  中位 {median:F2} ms  P95 {values[Mathf.CeilToInt(n * .95f) - 1]:F2} ms";
        }
    }
}
