using System;
using System.Collections;
using System.IO;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using TMPro;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.XR;

namespace ArcaneArchive.Visuals.Editor
{
    // Only the isolated editor preview can start a take. A real headset always owns its pose.
    internal sealed class TrackedTourRecorder : IDisposable
    {
        const int Fps = 30;
        const int Frames = 375;
        static TrackedTourRecorder active;
        readonly Func<Camera, TrackedControls> previous = TrackedView.ReadControls;
        readonly float previousStep = Time.captureDeltaTime;
        readonly string path = LibraryDataPaths.RequireIsolatedTestRoot();
        Texture2D pixels;
        MediaEncoder encoder;
        Camera eye;
        Collider desk;
        Transform samples;
        int frame;

        // Seconds, look yaw/pitch/roll, pointer yaw/pitch, stick strength.
        // Pause at the hanging book before looking back towards the terminal.
        static readonly float[,] Beats =
        {
            { 0, -1, 1.2f, 0, 9, 12, 0 },
            { 0.56f, 1, 1, -0.12f, 5, 10, 0 },
            { 1.34f, 14, -10, 0.64f, 9, -3, 0.22f },
            { 1.83f, 12, -8, 0.51f, 11, -4, 0.59f },
            { 2.57f, -6, 6.7f, -0.45f, -4, 12, 0.79f },
            { 3.09f, -13, 8.2f, -0.52f, -14, 9, 0.94f },
            { 3.8f, -14, 7, 0, -16, 7, 0.8f },
            { 4.46f, -6, 3.7f, 0.27f, -9, 10, 0.91f },
            { 5.2f, 7, -5, 0.71f, 3, 7, 0.46f },
            { 5.52f, 7.8f, -5.45f, 0.79f, 6, 4, 0.18f },
            { 5.95f, 5, -3, 0.45f, 4, 6, 0.16f },
            { 6.73f, -17, 6.4f, -0.31f, -14, 12, 0.87f },
            { 7.7f, -7, 8, 0, -10, 6, 0.94f },
            { 8.28f, -3, 5.2f, 0.45f, -8, 8, 0.62f },
            { 8.82f, -4, 7, 0.21f, -3, 5, 0.38f },
            { 9.18f, -4, 7, 0.1f, -3, 4, 0.19f },
            { 9.75f, -4, 6.5f, 0, -1, 4, 0 },
            { 10.36f, -4, 6.8f, 0, 3, 3, 0 },
            { 11.03f, -6, 4.8f, -0.3f, -9, 1, 0 },
            { 11.65f, -4.3f, 7, 0, -8, 8, 0 },
            { 12.52f, -4.1f, 7.4f, 0, -3, 8, 0 }
        };

        static bool Simulated => LibraryDataPaths.IsTest && TrackedView.Active &&
            !PcVrSession.Live && !XRSettings.isDeviceActive;

        internal static void Begin()
        {
            if (active != null || !Simulated) return;
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            if (!player) return;
            active = new TrackedTourRecorder();
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            player.StartCoroutine(active.Record(player));
        }

        internal static void Stop() => active?.Dispose();

        public void Dispose()
        {
            if (active != this) return;
            active = null;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            if (TrackedView.ReadControls == Drive) TrackedView.ReadControls = previous;
            Time.captureDeltaTime = previousStep;
            if (pixels) UnityEngine.Object.Destroy(pixels);
            encoder?.Dispose();
            if (frame == Frames) Debug.Log("VR 模拟导览录制完成 · " + path);
            else Debug.LogWarning("VR 模拟导览中止，已恢复手动操作 · " + path);
        }

        IEnumerator Record(FirstPersonController player)
        {
            var end = new WaitForEndOfFrame();
            try
            {
                // Allow the visitor room, word labels and world-space panel to initialise.
                for (int i = 0; i < 12; ++i) yield return end;
                if (active != this || !Simulated) yield break;
                eye = player.GetComponentInChildren<Camera>();
                var terminal = GameObject.Find("Search terminal");
                desk = terminal ? terminal.GetComponent<Collider>() : null;
                if (!eye || !desk || previousStep != 0) yield break;
                int w = Screen.width & ~1, h = Screen.height & ~1;
                if (w < 320 || h < 180) yield break;
                var settings = new VideoTrackAttributes
                {
                    frameRate = new MediaRational(Fps), width = (uint)w, height = (uint)h, includeAlpha = false
                };
                encoder = new MediaEncoder(Path.Combine(path, "VR-preview.mp4"), settings);
                pixels = new Texture2D(w, h, TextureFormat.RGBA32, false);
                Time.captureDeltaTime = 1f / Fps;
                TrackedView.ReadControls = Drive;
                for (frame = 0; frame < Frames; frame++)
                {
                    yield return end;
                    if (active != this || !Simulated || !eye || !desk || TrackedView.ReadControls != Drive ||
                        Screen.width / 2 != w / 2 || Screen.height / 2 != h / 2) yield break;
                    pixels.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                    pixels.Apply(false, false);
                    if (!encoder.AddFrame(pixels)) yield break;
                    if (frame is 14 or 96 or 162 or 285 or 368)
                        File.WriteAllBytes(Path.Combine(path, $"preview-{frame:000}.png"), pixels.EncodeToPNG());
                }
            }
            finally { Dispose(); }
        }

        TrackedControls Drive(Camera camera)
        {
            if (!Simulated || !desk || camera != eye) return default;
            float t = frame / (float)Fps;
            int i = 0;
            while (i < Beats.GetLength(0) - 2 && Beats[i + 1, 0] < t) ++i;
            float u = Mathf.InverseLerp(Beats[i, 0], Beats[i + 1, 0], t);
            float Channel(int n) => Mathf.SmoothStep(Beats[i, n], Beats[i + 1, n], u);
            var view = eye.transform;
            float yaw = Channel(1) + .21f * Mathf.Sin(1.9f * t) + .13f * Mathf.Sin(5.13f * t);
            view.rotation = Quaternion.Euler(Channel(2) + .18f * Mathf.Sin(2.33f * t), yaw,
                Channel(3) + .12f * Mathf.Cos(2.07f * t));
            var hand = view.position + Quaternion.Euler(0, .72f * yaw + .28f * Channel(4), 0) *
                new Vector3(.198f + .014f * Mathf.Sin(3.31f * t), -.236f + .013f * Mathf.Cos(1.9f * t), .278f);
            var aim = view.position + Quaternion.Euler(Channel(5), Channel(4), 0) * Vector3.forward * 2.6f;
            var centre = desk.bounds.center;
            var goal = centre + new Vector3(.16f + .13f * Mathf.Sin(t * 1.8f), 0, -1.56f);
            var to = Vector3.ProjectOnPlane(goal - view.position, Vector3.up);
            var direction = Quaternion.Euler(0, -yaw, 0) * to.normalized;
            float strength = Mathf.Min(Channel(6), to.magnitude * 1.3f) * (.97f + .028f * Mathf.Sin(11.9f * t));
            var input = new TrackedControls();
            if (strength > .001f) input.Move = new Vector2(direction.x, direction.z) * (.19f + .81f * strength);
            aim = Vector3.Lerp(aim, centre + new Vector3(.024f * Mathf.Sin(4 * t), .016f * Mathf.Cos(5 * t), 0),
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8.33f, 8.93f, t)));
            input.Select = frame >= 302 && frame < 306 && to.magnitude < .5f;
            if (frame == 316)
            {
                foreach (var label in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                    if (label.text == "浏览示例" || label.text == "Browse samples") { samples = label.transform; break; }
            }
            if (samples)
                aim = Vector3.Lerp(hand + Quaternion.Euler(3, -8, 0) * Vector3.forward * .84f,
                    samples.position + Vector3.right * (.01f * Mathf.Sin(4 * t)),
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10.52f, 11.64f, t)));
            input.Pointer = new Ray(hand, (aim - hand).normalized);
            return input;
        }
    }
}
