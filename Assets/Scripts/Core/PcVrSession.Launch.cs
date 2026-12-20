using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.Core
{
    public sealed partial class PcVrSession
    {
        public enum DisplayMode { Auto, Desktop, Headset }
        enum Connection { Desktop, Checking, NoRuntime, NoHeadset, Running }
        const string ModeKey = "Chime.DisplayMode";
        Connection connection;
        XRDisplaySubsystem display;
        bool ownsLoader;
        float lostAt = -1f;
        public static bool Switching => session && session.connection == Connection.Checking;
        public static bool Live => session && session.connection == Connection.Running;
        public static DisplayMode Mode { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLaunch()
        {
            session = null;
            Mode = DisplayMode.Auto;
        }

        internal static DisplayMode ResolveMode(string[] args, int stored, bool dedicatedTest)
        {
            if (Array.Exists(args, arg => arg == "-chime-desktop" || arg == "-noXR"))
                return DisplayMode.Desktop;
            if (dedicatedTest || Array.Exists(args, arg => arg == "-chime-vr"))
                return DisplayMode.Headset;
            return stored == 1 || stored == 2 ? (DisplayMode)stored : DisplayMode.Auto;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Launch()
        {
            if (session || Application.isBatchMode) return;
            bool hardware = false;
#if UNITY_EDITOR
            hardware = UnityEditor.SessionState.GetBool("SixthChime.PcVr", false);
#endif
            Mode = ResolveMode(Environment.GetCommandLineArgs(), LibraryPreferences.GetInt(ModeKey), hardware);
            // Test fixtures and the mouse preview must not take control of a connected headset.
            if (LibraryDataPaths.IsTest && !hardware) return;
            if (Mode != DisplayMode.Desktop) EnsureSession().RequestMode(Mode);
        }

        static PcVrSession EnsureSession()
        {
            if (!session)
            {
                session = new GameObject("Sixth Chime • PC VR").AddComponent<PcVrSession>();
                DontDestroyOnLoad(session.gameObject);
            }
            return session;
        }

        // Switching is deliberately limited to the title, outside combat, reading and films.
        public static void Choose(DisplayMode mode)
        {
            if (Switching || SceneManager.GetActiveScene().name != MemoryLibraryFlow.Menu) return;
            Mode = mode;
            LibraryPreferences.SetInt(ModeKey, (int)mode);
            LibraryPreferences.Save();
            EnsureSession().RequestMode(mode);
        }

        void RequestMode(DisplayMode mode)
        {
            if (mode == DisplayMode.Desktop)
            {
                StopTracking();
                connection = Connection.Desktop;
            }
            else if (!Live && !Switching && TrackedView.ReadControls == null)
                StartCoroutine(Connect());
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        // Query only the standard OpenXR runtime registration. Never start a vendor tool ourselves.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int RegGetValueW(IntPtr root, string key, string value, uint flags,
            IntPtr type, IntPtr data, ref uint size);
#endif
        static bool RuntimeConfigured()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var manifest = Environment.GetEnvironmentVariable("XR_RUNTIME_JSON");
            if (!string.IsNullOrWhiteSpace(manifest)) return File.Exists(manifest);
            uint length = 0;
            try
            {
                int result = RegGetValueW(new IntPtr(unchecked((int)0x80000002)),
                    @"SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime", 2, IntPtr.Zero, IntPtr.Zero, ref length);
                return result == 0 && length > 2;
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
            {
                return true; // Let the installed XR loader make the decision.
            }
#else
            return false;
#endif
        }

        bool StartDisplay()
        {
            var settings = XRGeneralSettings.Instance;
            manager = settings ? settings.Manager : null;
            if (!manager) return false;
            if (!manager.activeLoader)
            {
                manager.InitializeLoaderSync();
                if (!manager.activeLoader) return false;
                ownsLoader = true;
                manager.StartSubsystems();
            }
            display = manager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
            return display != null;
        }

        static bool HeadAvailable()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid && (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool valid) || valid)
                && TrackedView.HeadPose(head, out _, out var rotation) && Quaternion.Dot(rotation, rotation) > .5f;
        }

        IEnumerator Connect()
        {
            connection = Connection.Checking;
            // XR Management needs initialized graphics. Wait until the first Start pass has completed.
            yield return null;
            if (!XRSettings.isDeviceActive && !RuntimeConfigured())
            {
                connection = Connection.NoRuntime;
                yield break;
            }
            bool started;
            try { started = StartDisplay(); }
            catch (Exception e)
            {
                Debug.LogWarning("[The Sixth Chime] OpenXR could not start. " + e.Message);
                started = false;
            }
            float until = Time.realtimeSinceStartup + 6f;
            while (started && Time.realtimeSinceStartup < until)
            {
                if (display.running && HeadAvailable())
                {
                    connection = Connection.Running;
                    lostAt = -1;
                    TrackedView.UseTracking = true;
                    TrackedView.SeatRequested += OnSeat;
                    Application.onBeforeRender += UpdatePose;
                    yield break;
                }
                yield return null;
            }
            StopTracking();
            connection = Connection.NoHeadset;
        }

        void Update()
        {
            if (!Live || SceneManager.GetActiveScene().name != MemoryLibraryFlow.Menu) return;
            if (display != null && display.running && InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid)
                lostAt = -1;
            else if (lostAt < 0) lostAt = Time.realtimeSinceStartup;
            else if (Time.realtimeSinceStartup - lostAt > 5f)
            {
                StopTracking();
                connection = Connection.NoHeadset;
            }
        }

        public static string Status()
        {
            if (TrackedView.ReadControls != null && !Live) return L("跟踪交互预览", "Tracked preview");
            switch (session ? session.connection : Connection.Desktop)
            {
                case Connection.Checking: return L("正在连接头显…", "Connecting to headset…");
                case Connection.NoRuntime: return L("未检测到 OpenXR，已使用桌面模式", "No OpenXR runtime found. Using desktop mode.");
                case Connection.NoHeadset: return L("头显未就绪，已使用桌面模式", "Headset unavailable. Using desktop mode.");
                case Connection.Running:
                    if (!HeadAvailable()) return L("等待头显恢复跟踪", "Waiting for headset tracking");
                    bool left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).isValid;
                    bool right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid;
                    return L("头显已连接", "Headset connected") + "   ·   " +
                        (left && right ? L("左右手柄已连接", "Both controllers connected") :
                         left ? L("等待右手柄", "Waiting for right controller") :
                         right ? L("等待左手柄", "Waiting for left controller") : L("等待两个手柄", "Waiting for controllers"));
                default: return L("桌面模式", "Desktop mode");
            }
        }

        void StopTracking()
        {
            TrackedView.SeatRequested -= OnSeat;
            Application.onBeforeRender -= UpdatePose;
            ReleaseCamera();
            seat = null;
            calibrated = false;
            if (Live) TrackedView.UseTracking = false;
            display = null;
            if (ownsLoader && manager && manager.activeLoader)
            {
                try { manager.DeinitializeLoader(); } // XR Management stops the subsystems here.
                catch (Exception e) { Debug.LogWarning("[The Sixth Chime] OpenXR shutdown. " + e.Message); }
            }
            ownsLoader = false;
            manager = null;
        }
    }
}
