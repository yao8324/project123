using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Visuals.Editor
{
    [InitializeOnLoad]
    public static class MemoryLibraryAcceptance
    {
        private const string KeyName = "MemoryLibraryAcceptance";
        private static string Output => Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), "memory-library-acceptance");
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly List<string> Results = new();
        private static readonly List<string> Errors = new();
        private static IEnumerator review;
        private static Keyboard keyboard;
        private static BossTestInputScope inputScope;
        private static double deadline;

        static MemoryLibraryAcceptance()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static void Run()
        {
            if (Directory.Exists(Output)) throw new InvalidOperationException("Acceptance evidence already exists; prepare a fresh isolated profile.");
            Directory.CreateDirectory(Output);
            SessionState.SetBool(KeyName, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                $"Assets/CloudMemoryLibrary/Scenes/{MemoryLibraryFlow.Menu}.unity");
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(KeyName, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            Results.Clear();
            Errors.Clear();
            deadline = EditorApplication.timeSinceStartup + 135;
            Debug.Log("Memory Library review: play mode entered.");
            review = Review();
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if ((type is LogType.Error or LogType.Exception or LogType.Assert) &&
                !stack.Contains("UnityEditor.Search.SearchDatabase"))
                Errors.Add(message + "\n" + stack);
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException($"Scene {SceneManager.GetActiveScene().name}, frame {Time.frameCount}, scaled time {Time.time:0.0}.");
                if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                EditorApplication.QueuePlayerLoopUpdate();
                if (!review.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error.GetBaseException()); }
        }

        private static IEnumerator Review()
        {
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1;
            inputScope = new BossTestInputScope();
            keyboard = InputSystem.AddDevice<Keyboard>("MemoryLibraryAcceptanceKeyboard");
            for (int untilFrame = Time.frameCount + 4; Time.frameCount < untilFrame;) yield return null;
            Check(SceneManager.GetActiveScene().name == MemoryLibraryFlow.Menu, "Dual-mode menu opens.");
            Click("自由体验");
            Click("辉煌的图书馆");
            while (SceneManager.GetActiveScene().name != MemoryLibraryFlow.Visitor) yield return null;
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;

            var player = Object.FindFirstObjectByType<FirstPersonController>();
            var screen = Object.FindFirstObjectByType<MemoryLibraryScreen>();
            double settle = Time.realtimeSinceStartupAsDouble + 2;
            while (!player.IsGrounded && Time.realtimeSinceStartupAsDouble < settle) yield return null;
            Check(player.IsGrounded, $"Library spawn stands on the book deck. Player {player.transform.position}, t={Time.time:F3}, dt={Time.deltaTime:F5}, frame={Time.frameCount}.");
            var field = screen.GetType().GetField("catalogue", Private);
            string scratch = Path.Combine(Output, "Verification-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            field.SetValue(screen, Activator.CreateInstance(field.FieldType, Path.Combine(scratch, "Saved")));
            var importFiles = screen.GetType().GetMethod("ImportFiles", Private);
            string ImportStatus() => GameObject.Find("Import status").GetComponent<TMP_Text>().text;

            string txt = Path.Combine(scratch, "Arrival.txt"), md = Path.Combine(scratch, "Windows.md");
            string bad = Path.Combine(scratch, "Ignored.py");
            string empty = Path.Combine(scratch, "Empty.txt");
            File.WriteAllText(txt, "Visitors hear the bells.");
            string markdown = "# Lookout\n\nCloudlight drifts past the library. **Original Markdown**";
            File.WriteAllText(md, markdown);
            File.WriteAllText(bad, "not part of this collection");
            File.WriteAllText(empty, "");

            importFiles.Invoke(screen, new object[] { Array.Empty<string>() });
            Check(ImportStatus().Contains("已取消选择") && FindButton("载入示例馆藏") && !FindButton("继续参观"),
                "Cancelling an empty selection leaves recovery actions available.");
            importFiles.Invoke(screen, new object[] { new[] { empty } });
            Check(ImportStatus().Contains("0 本书，1 份文件未载入") &&
                GameObject.Find("Import details").GetComponent<TMP_Text>().text.Contains("Empty.txt"),
                "An empty text file shows its filename and the failed import count.");

            Click("载入示例馆藏");
            Check(GameObject.Find("馆藏 01") && GameObject.Find("馆藏 02") &&
                ImportStatus().Contains("本示例书籍") && !ImportStatus().Contains("未载入") && !GameObject.Find("Import details"),
                "Demo books appear, with a success message replacing the error.");

            importFiles.Invoke(screen, new object[] { new[] { txt, md } });
            Check(ImportStatus().Contains("已载入 2 本书") && FindButton("继续参观"),
                "A fully successful import stays visible until the visitor continues.");
            var existingBook = GameObject.Find("馆藏 02");
            importFiles.Invoke(screen, new object[] { Array.Empty<string>() });
            Check(ImportStatus().Contains("已取消选择") && GameObject.Find("馆藏 02") == existingBook && FindButton("继续参观"),
                "Cancelling a new selection keeps the current catalogue available.");

            importFiles.Invoke(screen, new object[] { new[] { txt, md, bad } });
            Check(ImportStatus().Contains("2 本书，1 份文件未载入") &&
                GameObject.Find("Import details").GetComponent<TMP_Text>().text.Contains("Ignored.py"),
                "A partial import shows both counts and identifies the rejected file.");
            Capture("00_Import_Feedback");
            Click("继续参观");
            Check(GameObject.Find("馆藏 01") && GameObject.Find("馆藏 02") && !GameObject.Find("馆藏 03"),
                "Two local text files generate two books; unsupported format is skipped.");
            Check(File.Exists(Path.Combine(scratch, "Saved", "catalogue.json")), "Local catalogue is stored.");
            for (int untilFrame = Time.frameCount + 5; Time.frameCount < untilFrame;) yield return null;
            var start = player.transform.position;
            Keys(Key.W);
            float until = Time.time + .35f;
            while (Time.time < until && Time.realtimeSinceStartupAsDouble < settle + 3) yield return null;
            Keys();
            Check(Vector3.Distance(start, player.transform.position) > .38f && player.IsGrounded, "W moves safely over the deck.");

            var book = GameObject.Find("馆藏 02").GetComponent<Collider>();
            Vector3 stand = book.bounds.center + book.transform.forward * -1.24f;
            PointPlayer(player, stand, book.bounds.center);
            for (int untilFrame = Time.frameCount + 5; Time.frameCount < untilFrame;) yield return null;
            Check(RayHits(book), "Visitor can target the imported Markdown on the 3D shelf.");
            Capture("00_Shelf_Book");
            Keys(Key.E);
            for (int untilFrame = Time.frameCount + 3; Time.frameCount < untilFrame;) yield return null;
            Keys();
            while (!FindButton("合上书")) yield return null;
            var held = GameObject.Find("HeldLibraryBook(Clone)");
            Check(held && !book.gameObject.activeSelf &&
                Quaternion.Angle(held.transform.Find("Moving cover").localRotation, Quaternion.Euler(0, -11, 0)) < 1,
                "Taking a book hides the shelf copy and opens a hinged book held by both hands.");
            Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == markdown),
                "E opens the original Markdown source with no text loss.");
            Capture("01_Reading_Markdown");
            Click("合上书");
            while (!book.gameObject.activeSelf) yield return null;
            Check(!FindButton("合上书"), "Closing the held book restores the shelf copy.");

            TMP_InputField search = null;
            float searchDeadline = Time.realtimeSinceStartup + 4f;
            while (!search && Time.realtimeSinceStartup < searchDeadline)
            {
                Keys(Key.F);
                for (int untilFrame = Time.frameCount + 4; Time.frameCount < untilFrame;) yield return null;
                Keys();
                search = Object.FindFirstObjectByType<TMP_InputField>();
                for (int untilFrame = Time.frameCount + 2; Time.frameCount < untilFrame;) yield return null;
            }
            Check(search, "Search field opens from the shelf.");
            search.text = "Cloudlight";
            Check(FindButton("Windows") && !FindButton("Arrival"), "Search matches words in the original body.");
            Click("Windows");
            Check(book.GetComponent<MeshRenderer>().HasPropertyBlock(), "Selecting a match highlights its book.");
            for (int untilFrame = Time.frameCount + 2; Time.frameCount < untilFrame;) yield return null;
            Keys(Key.Escape);
            for (int untilFrame = Time.frameCount + 3; Time.frameCount < untilFrame;) yield return null;
            Keys();
            Click("打开上次的本地馆藏");
            Check(GameObject.Find("馆藏 02") && !GameObject.Find("馆藏 03") &&
                ImportStatus().Contains("已重新打开 2 本书") && FindButton("继续参观"),
                "Reopening the saved catalogue shows its count and the continue action.");
            Click("返回主菜单");

            while (SceneManager.GetActiveScene().name != MemoryLibraryFlow.Menu) yield return null;
            for (int untilFrame = Time.frameCount + 4; Time.frameCount < untilFrame;) yield return null;
            Click("自由体验");
            Click("主角房间");
            while (SceneManager.GetActiveScene().name != MemoryLibraryFlow.Bedroom) yield return null;
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;
            player = Object.FindFirstObjectByType<FirstPersonController>();
            settle = Time.realtimeSinceStartupAsDouble + 2;
            while (!player.IsGrounded && Time.realtimeSinceStartupAsDouble < settle) yield return null;
            Check(player.IsGrounded, $"Bedroom spawn stands on the floor. Player {player.transform.position}, t={Time.time:F3}, dt={Time.deltaTime:F5}, frame={Time.frameCount}.");
            Capture("02_Room_Spawn");
            var monitor = GameObject.Find("ComputerScreenSurface").GetComponent<Collider>();
            var lamp = GameObject.Find("lampRoundTable").GetComponent<MeshRenderer>();
            var monitorFrame = GameObject.Find("computerScreen").GetComponent<MeshRenderer>();
            Check(!lamp.bounds.Intersects(monitor.bounds) && !lamp.bounds.Intersects(monitorFrame.bounds),
                "Lamp, screen surface and monitor casing have separate space.");
            var chair = GameObject.Find("chairDesk").GetComponent<Collider>();
            PointPlayer(player, GameObject.Find("ChairStand").transform.position, chair.bounds.center);
            for (int untilFrame = Time.frameCount + 5; Time.frameCount < untilFrame;) yield return null;
            Check(RayHits(chair), "The chair can be directly targeted from its free approach.");
            Keys(Key.E);
            for (int untilFrame = Time.frameCount + 4; Time.frameCount < untilFrame;) yield return null;
            Keys();
            var eye = GameObject.Find("ChairEye").transform.position;
            screen = Object.FindFirstObjectByType<MemoryLibraryScreen>();
            var seatedField = screen.GetType().GetField("seated", Private);
            while (!(bool)seatedField.GetValue(screen)) yield return null;
            Check(Vector3.Distance(Camera.main.transform.position, eye) < .005f, "Camera reaches the seated eye anchor.");
            Check(!player.GameplayInputEnabled && !player.GetComponent<CharacterController>().enabled,
                "Sitting locks walking and places the first-person view at the chair.");
            Capture("03_Seated");
            Keys(Key.E);
            while (!FindButton("ArchiveTaskbar")) yield return null;
            Keys();
            Click("ArchiveTaskbar");
            Click("RiftFolder");
            Click("打开文件夹");
            Click("—");
            Check(!FindButton("RiftGame"), "Minimizing hides the file window.");
            Click("ArchiveTaskbar");
            Check(FindButton("RiftGame"), "The taskbar restores the same folder.");
            Click("RiftGame");
            Capture("03_Room_Desktop");
            Click("离开电脑");
            Check(!player.GameplayInputEnabled && Vector3.Distance(Camera.main.transform.position, eye) < .02f,
                "Closing the desktop leaves the player seated.");
            Keys(Key.Escape);
            for (int untilFrame = Time.frameCount + 5; Time.frameCount < untilFrame;) yield return null;
            Keys();
            Check(player.GameplayInputEnabled && player.GetComponent<CharacterController>().enabled,
                "Esc stands up and restores normal player movement.");
            var spot = GameObject.Find("ComputerInteract").transform.position;
            PointPlayer(player, spot, monitor.bounds.center);
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;
            Check(RayHits(monitor), "Computer screen is reachable and unobstructed at the desk.");
            Keys(Key.E);
            for (int untilFrame = Time.frameCount + 3; Time.frameCount < untilFrame;) yield return null;
            Keys();
            while (!FindButton("ArchiveTaskbar")) yield return null;
            Click("ArchiveTaskbar");
            Click("RiftFolder");
            Click("RiftFolder");
            Click("RiftGame");
            Click("打开《裂隙守望》");
            while (SceneManager.GetActiveScene().name != MemoryLibraryFlow.Riftwatch) yield return null;
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;
            Check(FindButton("开始故事") && MemoryLibraryFlow.CanReturnToBedroom,
                "The virtual file opens the existing Riftwatch story book.");
            Capture("04_Riftwatch_Return");
            Click("返回房间");
            while (SceneManager.GetActiveScene().name != MemoryLibraryFlow.Bedroom) yield return null;
            for (int untilFrame = Time.frameCount + 7; Time.frameCount < untilFrame;) yield return null;
            player = Object.FindFirstObjectByType<FirstPersonController>();
            var point = GameObject.Find("RoomReturn").transform.position;
            settle = Time.realtimeSinceStartupAsDouble + 2;
            while (!player.IsGrounded && Time.realtimeSinceStartupAsDouble < settle) yield return null;
            Check(Vector3.Distance(player.transform.position, point) < .25f && player.IsGrounded,
                "Returning from the campaign spawns beside the computer.");
            Check(!MemoryLibraryFlow.CanReturnToBedroom, "The room-return state has been cleared.");
        }

        private static void Capture(string name)
        {
            var source = Camera.main;
            var holder = new GameObject("Memory Library Capture");
            var camera = holder.AddComponent<Camera>();
            camera.CopyFrom(source);
            var overlays = source.GetUniversalAdditionalCameraData().cameraStack;
            if (overlays != null) camera.GetUniversalAdditionalCameraData().cameraStack.AddRange(overlays);
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(item => item.isRootCanvas && item.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var renderTarget = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = RenderTexture.active;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = .2f;
                }
                Canvas.ForceUpdateCanvases();
                camera.targetTexture = renderTarget;
                camera.Render();
                RenderTexture.active = renderTarget;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                }
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(renderTarget);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(holder);
            }
        }

        private static void PointPlayer(FirstPersonController player, Vector3 feet, Vector3 point)
        {
            // White Archive shelves can sit on the upper gallery; probe downwards from the target's own height
            // so the visitor stands on the floor that actually serves the requested object.
            Vector3 probe = new Vector3(feet.x, point.y + 1.2f, feet.z);
            if (Physics.Raycast(probe, Vector3.down, out var floorHit, 9f, ~0, QueryTriggerInteraction.Ignore) && floorHit.normal.y >= .75f)
                feet.y = floorHit.point.y + .05f;
            else
                feet.y = Mathf.Min(feet.y, .2f);
            Vector3 horizontal = point - feet;
            horizontal.y = 0;
            Check(player.TryReturnToSpawn(feet, Quaternion.LookRotation(horizontal)), "Interaction point has standing clearance.");
            Vector3 aim = point - Camera.main.transform.position;
            float pitch = Vector3.SignedAngle(Vector3.ProjectOnPlane(aim, Vector3.up), aim, player.transform.right);
            typeof(FirstPersonController).GetField("pitch", Private).SetValue(player, pitch);
        }

        private static bool RayHits(Collider target)
        {
            var ray = Camera.main.ViewportPointToRay(new Vector3(.5f, .5f));
            if (!Physics.Raycast(ray, out var hit, 3.1f)) return false;
            if (hit.collider != target)
                Debug.Log($"Memory Library review: aim hit {hit.collider.name} at {hit.point}, expected {target.name} at {target.bounds.center}.");
            return hit.collider == target;
        }

        private static void Keys(params Key[] keys) =>
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private static Button FindButton(string label) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == label ||
                b.GetComponentInChildren<TMP_Text>()?.text == label);

        private static void Click(string label)
        {
            var button = FindButton(label);
            Check(button, $"Button available: {label}");
            button.onClick.Invoke();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Results.Add("PASS  " + message);
            Debug.Log("Memory Library review: " + message);
        }

        public static bool KeepEditorOpen;

        private static void Finish(Exception failure)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            inputScope?.Dispose();
            SessionState.EraseBool(KeyName);
            EditorSceneManager.playModeStartScene = null;
            bool passed = failure == null && Errors.Count == 0;
            File.WriteAllLines(Path.Combine(Output, "Results.txt"), Results.Concat(Errors)
                .Concat(failure == null ? Array.Empty<string>() : new[] { "FAIL  " + failure })
                .Concat(new[] { passed ? "RESULT PASS" : "RESULT FAIL" }));
            if (KeepEditorOpen) { EditorApplication.isPlaying = false; return; }
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
