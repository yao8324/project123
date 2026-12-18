using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneArchive.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Visuals.Editor
{
    /// <summary>Captures the original runtime presentation in a pre-created isolated profile.</summary>
    [InitializeOnLoad]
    public static class SixthChimeBaselineCapture
    {
        private const string RunningKey = "SixthChime.BaselineCapture";
        private const string RequestFile = ".capture-baseline";
        private static string output;
        private static string logFile;
        private static double enteredAt;
        private static double openingAt;
        private static int sample;
        private static int errors;
        private static bool menuShot;
        private static readonly double[] Times = { 6.0, 25.9, 32.5, 39.5, 41.3, 43.5, 46.1, 49.5 };

        static SixthChimeBaselineCapture()
        {
            EditorApplication.playModeStateChanged += OnPlayState;
            EditorApplication.delayCall += TryRequestedCapture;
        }

        private static void TryRequestedCapture()
        {
            if (!LibraryDataPaths.IsTest || EditorApplication.isPlayingOrWillChangePlaymode) return;
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string request = Path.Combine(root, RequestFile);
            if (!File.Exists(request)) return;
            File.Delete(request);
            Run();
        }

        public static void Run()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string directory = Path.Combine(root, "baseline-capture");
            if (Directory.Exists(directory)) throw new InvalidOperationException("Baseline capture requires a fresh evidence directory.");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "runtime.txt"), "ISOLATED PROFILE " + root + "\n");
            SessionState.SetBool(RunningKey, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                "Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            output = Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), "baseline-capture");
            logFile = Path.Combine(output, "runtime.txt");
            enteredAt = EditorApplication.timeSinceStartup;
            openingAt = 0;
            sample = errors = 0;
            menuShot = false;
            Application.runInBackground = true;
            Type gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            File.AppendAllText(logFile, type + " " + message + "\n" + stack + "\n");
        }

        private static void Capture(string label)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, label + ".png"));
            File.AppendAllText(logFile, "CAPTURE " + label + " scene=" + SceneManager.GetActiveScene().name +
                " frame=" + Time.frameCount + " size=" + Screen.width + "x" + Screen.height + "\n");
        }

        private static void Tick()
        {
            try
            {
                EditorApplication.QueuePlayerLoopUpdate();
                double now = EditorApplication.timeSinceStartup;
                if (now - enteredAt > 120) throw new TimeoutException("Baseline runtime did not finish within 120 seconds.");
                if (now - enteredAt < 3 || Time.frameCount < 10) return;
                if (!menuShot)
                {
                    menuShot = true;
                    Capture("00-title");
                    return;
                }
                if (openingAt == 0)
                {
                    if (now - enteredAt < 5) return;
                    Button button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(candidate =>
                        candidate.GetComponentInChildren<TMP_Text>()?.text == "开始游戏");
                    if (!button || !button.interactable) throw new InvalidOperationException("Original Start Game button is unavailable.");
                    File.AppendAllText(logFile, "INPUT programmatic UI button callback for baseline presentation; physical input is unverified.\n");
                    button.onClick.Invoke();
                    openingAt = now;
                    return;
                }
                double elapsed = now - openingAt;
                if (sample < Times.Length && elapsed >= Times[sample])
                {
                    Capture("opening-" + Times[sample].ToString("00.0", System.Globalization.CultureInfo.InvariantCulture));
                    sample++;
                }
                if (elapsed > 54 && SceneManager.GetActiveScene().name == MemoryLibraryFlow.Riftwatch)
                {
                    if (sample == Times.Length) { Capture("09-landing"); sample++; return; }
                    if (elapsed > 58)
                    {
                        File.AppendAllText(logFile, "RESULT runtime reached campaign; captured samples=" + sample + " errors=" + errors + "\n");
                        Finish();
                    }
                }
            }
            catch (Exception error)
            {
                File.AppendAllText(logFile, "RESULT FAIL " + error + "\n");
                Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            SessionState.EraseBool(RunningKey);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.ExitPlaymode();
        }
    }
}
