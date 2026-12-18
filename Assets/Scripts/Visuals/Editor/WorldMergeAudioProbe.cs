using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneArchive.Core;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Visuals.Editor
{
    // Real-time opening run: samples every playing AudioSource each 0.25 s until the opening hands off,
    // giving a textual record of the voiced opening ("with sound") without external recording tools.
    public static class WorldMergeAudioProbe
    {
        private const string KeyName = "WorldMergeAudioProbe";
        private static string Output => Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), "opening-audio-probe");
        private static string LogFile => Path.Combine(Output, "audio_log.txt");
        private static string logFile;
        private static readonly Stack<IEnumerator> Stack = new Stack<IEnumerator>();
        private static bool subscribed;
        private static double deadline;

        public static void Run()
        {
            if (Directory.Exists(Output)) throw new InvalidOperationException("Audio probe evidence already exists; prepare a fresh isolated profile.");
            Directory.CreateDirectory(Output);
            logFile = SpaceSkipCheck ? Output + "/skip_space_log.txt" : LogFile;
            File.WriteAllText(logFile, "Opening real-time audio sample (every 0.25s): playing AudioSource -> clip@time\n");
            SessionState.SetBool(KeyName, true);
            if (!subscribed)
            {
                EditorApplication.playModeStateChanged += OnPlayMode;
                subscribed = true;
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                $"Assets/CloudMemoryLibrary/Scenes/{MemoryLibraryFlow.Menu}.unity");
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(KeyName, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            deadline = EditorApplication.timeSinceStartup + 120;
            Stack.Clear();
            Stack.Push(Review());
            EditorApplication.update += Tick;
        }

        private static bool Step()
        {
            if (Stack.Count == 0) return false;
            var top = Stack.Peek();
            if (!top.MoveNext()) { Stack.Pop(); return true; }
            if (top.Current is IEnumerator nested) Stack.Push(nested);
            return true;
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Opening audio probe timed out");
                if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                EditorApplication.QueuePlayerLoopUpdate();
                if (!Step()) Finish(null);
            }
            catch (Exception error)
            {
                File.AppendAllText(logFile, "FAIL " + error.GetBaseException() + "\nRESULT FAIL\n");
                Finish(error);
            }
        }

        private static void Finish(Exception failure)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(KeyName);
            EditorSceneManager.playModeStartScene = null;
            if (failure == null) File.AppendAllText(logFile, "RESULT PASS\n");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        public static bool SpaceSkipCheck;

        private static IEnumerator Review()
        {
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1;
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;
            Button start = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b =>
                b.GetComponentInChildren<TMP_Text>()?.text == "开始游戏");
            if (start == null) throw new Exception("开始游戏 button not found");
            if (SpaceSkipCheck)
            {
                var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("AudioProbeKeyboard");
                yield return null;
                var settings = new BossTestInputScope();
                var scopeType = typeof(BossTestInputScope);
                start.onClick.Invoke();
                while (!WorldMergeDirector.Busy) yield return null;
                float waited = 0;
                while (waited < 1.5f) { waited += Time.unscaledDeltaTime; yield return null; }
                File.AppendAllText(logFile, "space-skip check: keyboard.current=" + (UnityEngine.InputSystem.Keyboard.current != null ? UnityEngine.InputSystem.Keyboard.current.name : "null") +
                    " scene=" + SceneManager.GetActiveScene().name + " busy=" + WorldMergeDirector.Busy + "\n");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Space));
                double downUntil = Time.realtimeSinceStartupAsDouble + 0.12;
                while (Time.realtimeSinceStartupAsDouble < downUntil) yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                float until = Time.realtimeSinceStartup + 2.5f;
                while (Time.realtimeSinceStartup < until && Object.FindFirstObjectByType<WorldMergeDirector>() != null) yield return null;
                File.AppendAllText(logFile, "space-skip result: directorGone=" + (Object.FindFirstObjectByType<WorldMergeDirector>() == null) +
                    " scene=" + SceneManager.GetActiveScene().name + " campaign=" + (Object.FindFirstObjectByType<BookCampaign>() != null) + "\n");
                UnityEngine.InputSystem.InputSystem.RemoveDevice(kb);
                settings.Dispose();
                yield break;
            }
            start.onClick.Invoke();
            while (!WorldMergeDirector.Busy) yield return null;
            float startTime = Time.realtimeSinceStartup;
            double next = 0;
            string last = "";
            while (WorldMergeDirector.Busy && Time.realtimeSinceStartup - startTime < 70)
            {
                float t = Time.realtimeSinceStartup - startTime;
                if (t >= next)
                {
                    next += 0.25;
                    var parts = new List<string>();
                    foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                    {
                        if (!source.isPlaying || source.clip == null || source.volume <= 0.01f) continue;
                        parts.Add(source.name + ":" + source.clip.name + "@" + source.time.ToString("F2"));
                    }
                    parts.Sort(StringComparer.Ordinal);
                    string line = "t=" + t.ToString("F2") + " " + string.Join(" ", parts);
                    if (line != last)
                    {
                        File.AppendAllText(logFile, line + "\n");
                        last = line;
                    }
                }
                yield return null;
            }
            File.AppendAllText(logFile, "handoff scene=" + SceneManager.GetActiveScene().name + " after " +
                (Time.realtimeSinceStartup - startTime).ToString("F2") + "s\n");
        }
    }
}
