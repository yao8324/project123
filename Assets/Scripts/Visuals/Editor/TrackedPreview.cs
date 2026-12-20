using System;
using System.IO;
using ArcaneArchive.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArcaneArchive.Visuals.Editor
{
    // This adapter only runs for an explicitly started preview. The normal Play
    // button and player builds keep their usual input, data and start scene.
    [InitializeOnLoad]
    internal static class TrackedPreview
    {
        const string Menu = "Arcane Archive/跟踪交互预览/";
        const string Visitor = Menu + "白馆";
        const string Story = Menu + "主线";
        const string Tour = Menu + "录制白馆导览";
        const string Hardware = "Arcane Archive/PC VR 真机测试/";
        const string Session = "SixthChime.TrackedPreview";
        const string PreviousScene = Session + ".PreviousScene";

        static TrackedPreview() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem(Visitor, true), MenuItem(Story, true), MenuItem(Tour, true)]
        [MenuItem(Hardware+"白馆",true), MenuItem(Hardware+"主线",true)]
        static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorUtility.scriptCompilationFailed &&
            !LibraryDataPaths.IsTest && !TrackedView.Active && TrackedView.ReadControls == null;

        [MenuItem(Visitor)]
        static void OpenVisitor() => Start(MemoryLibraryFlow.Visitor);

        [MenuItem(Tour)]
        static void RecordVisitor() => Start(MemoryLibraryFlow.Visitor, record: true);

        [MenuItem(Story)]
        static void OpenStory() => Start(MemoryLibraryFlow.Menu);

        [MenuItem(Hardware+"白馆")]
        static void DeviceVisit() => Start(MemoryLibraryFlow.Visitor,true);

        [MenuItem(Hardware+"主线")]
        static void DeviceStory() => Start(MemoryLibraryFlow.Menu,true);

        static void Start(string scene,bool hardware=false,bool record=false)
        {
            if (!CanStart()) return;
            var entry = AssetDatabase.LoadAssetAtPath<SceneAsset>($"Assets/CloudMemoryLibrary/Scenes/{scene}.unity");
            if (!entry) throw new FileNotFoundException(scene);
            var previous = EditorSceneManager.playModeStartScene;
            var path = Path.GetFullPath($"Logs/TheSixthChime/Preview-{Guid.NewGuid():N}");
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, LibraryDataPaths.TestMarker), LibraryDataPaths.TestMarkerContents);
            SessionState.SetString(PreviousScene, previous ? AssetDatabase.GetAssetPath(previous) : "");
            SessionState.SetString(Session, path);
            try
            {
                Environment.SetEnvironmentVariable(LibraryDataPaths.TestRootVariable, path);
                LibraryDataPaths.RequireIsolatedTestRoot();
                SessionState.SetBool("SixthChime.PcVr",hardware);
                SessionState.SetBool(Tour, record);
                EditorSceneManager.playModeStartScene = entry;
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                Restore(path);
                throw;
            }
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            var path = SessionState.GetString(Session, "");
            if (path.Length == 0) return;
            if (state == PlayModeStateChange.ExitingPlayMode) TrackedTourRecorder.Stop();
            if (state == PlayModeStateChange.EnteredEditMode) Restore(path);
            if (state != PlayModeStateChange.EnteredPlayMode || TrackedView.Active || SessionState.GetBool("SixthChime.PcVr",false)) return;
            TrackedView.ReadControls = Read;
            TrackedView.UseTracking = true;
            lookSpeed = move = Vector2.zero;
            if (SessionState.GetBool(Tour, false)) TrackedTourRecorder.Begin();
            Debug.Log("跟踪交互预览 · 鼠标指向，中键或 V 选择，J/L 左右看，U/O 上下看，Y 重新居中，方向键翻页或滚动，N 返回。使用独立测试存档。");
        }

        static void Restore(string path)
        {
            if (TrackedView.ReadControls == Read)
            {
                TrackedView.ReadControls = null;
                TrackedView.UseTracking = false;
            }
            if (Environment.GetEnvironmentVariable(LibraryDataPaths.TestRootVariable) == path)
                Environment.SetEnvironmentVariable(LibraryDataPaths.TestRootVariable, null);
            var previous = SessionState.GetString(PreviousScene, "");
            EditorSceneManager.playModeStartScene = previous.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseBool("SixthChime.PcVr");
            SessionState.EraseBool(Tour);
            SessionState.EraseString(PreviousScene);
            SessionState.EraseString(Session);
        }

        static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        static Vector2 lookSpeed, move;

        static TrackedControls Read(Camera eye)
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return default;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            var input = new TrackedControls();
            bool typing = selected && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
            if (keys != null && !typing)
            {
                int yaw = Axis(keys.lKey.isPressed, keys.jKey.isPressed);
                int pitch = Axis(keys.oKey.isPressed, keys.uKey.isPressed);
                float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
                var target = Vector2.ClampMagnitude(new Vector2(yaw, pitch), 1);
                // A quick tap makes a small correction. A longer press turns at full speed.
                lookSpeed = Vector2.MoveTowards(lookSpeed, target, dt * (target == Vector2.zero ? 14 : 7));
                if (lookSpeed.sqrMagnitude > 0)
                {
                    var angles = eye.transform.eulerAngles;
                    float step = dt * 82f;
                    float tilt = Mathf.Clamp(Mathf.DeltaAngle(0, angles.x) + lookSpeed.y * step, -76f, 76f);
                    eye.transform.rotation = Quaternion.Euler(tilt, angles.y + lookSpeed.x * step, 0);
                }

                var stick = new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
                move = Vector2.MoveTowards(move, stick.normalized, dt * (stick == Vector2.zero ? 9 : 5));
                input.Move = move;
                input.Navigate = new Vector2(Axis(keys.rightArrowKey.isPressed, keys.leftArrowKey.isPressed),
                    Axis(keys.upArrowKey.isPressed, keys.downArrowKey.isPressed));
                input.Select = keys.vKey.isPressed;
                input.Back = keys.nKey.isPressed;
                input.Recenter = keys.yKey.isPressed;
                input.List = keys.pKey.isPressed;
                input.Strike = keys.qKey.isPressed;
                input.Guard = keys.kKey.isPressed;
            }
            else lookSpeed = move = Vector2.zero;
            if (mouse != null)
            {
                Cursor.visible = true;
                input.Pointer = eye.ScreenPointToRay(mouse.position.ReadValue());
                input.Select |= mouse.middleButton.isPressed;
            }
            return input;
        }
    }
}
