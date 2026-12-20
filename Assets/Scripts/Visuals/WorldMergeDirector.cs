using System;
using System.Collections.Generic;
using ArcaneArchive.Core;
using ArcaneArchive.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ArcaneArchive.Visuals
{
    // Owns the opening and rebirth sequences. Natural end, skip and repeated input all go through Handoff.
    public sealed partial class WorldMergeDirector : MonoBehaviour
    {
        private enum Sequence { Opening, Rebirth }

        private static WorldMergeDirector running;
        private Sequence sequence;
        private bool handingOff;
        private bool ready;
        private WorldMergeConfig config;
        private WorldMergeStage stage;
        private WorldMergeOverlay overlay;
        private bool reduced, english;
        private float elapsed;
        private GameObject ownEventSystemGo;
        private Action replayComplete;
        private readonly List<Camera> suspendedCameras = new();
        private readonly List<AudioListener> suspendedListeners = new();
        private readonly List<GameObject> suspendedEventSystems = new();

        private AudioSource bootSource, openSource, beepSource, voiceSource, glitchVoiceSource;
        private AudioSource alarmSource, padSource, twistSource, crackSource, ambienceSource, sweepSource;

        public static bool Busy => running != null;
        internal static WorldMergeDirector Active => running;
        internal float Elapsed => elapsed;
        internal bool Dawn => sequence==Sequence.Rebirth;
        internal bool SignalLost => config!=null && elapsed>=config.warningStart && elapsed<config.reformStart;
        internal bool Reformed => config!=null && elapsed>=config.reformStart;
        internal WorldMergeOverlay Overlay => overlay;
        internal WorldMergeStage Stage => stage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => running = null;

        public static void PlayOpening()
        {
            if (running) return;
            running = Create(Sequence.Opening);
        }

        public static void PlayRebirth()
        {
            if (running) return;
            running = Create(Sequence.Rebirth);
        }

        public static void ReplayOpening(Action completed)
        {
            if (running || completed == null) return;
            running = Create(Sequence.Opening, completed);
        }

        private static WorldMergeDirector Create(Sequence seq, Action replay = null)
        {
            var go = new GameObject("World Merge Director");
            DontDestroyOnLoad(go);
            var director = go.AddComponent<WorldMergeDirector>();
            director.sequence = seq;
            director.replayComplete = replay;
            director.Begin();
            return director;
        }

        // Show authored camera moves as a film on a stationary surface. The
        // tracked camera continues to receive poses throughout the sequence.
        internal const int ProjectionLayer = 27;
        Camera projector;
        int previousMask;
        CameraClearFlags previousClear;
        Color previousBackground;

        void BeginProjection()
        {
            if (!TrackedView.Active) return;
            projector = Camera.main;
            if (!projector)
            {
                foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    if (cam.isActiveAndEnabled && !cam.targetTexture) { projector=cam; break; }
            }
            if (!projector) return;
            previousMask = projector.cullingMask;
            previousClear = projector.clearFlags;
            previousBackground = projector.backgroundColor;
            projector.cullingMask = 1 << ProjectionLayer;
            projector.clearFlags = CameraClearFlags.SolidColor;
            projector.backgroundColor = Color.black;
        }

        void RestoreProjection()
        {
            if (!projector) return;
            projector.cullingMask = previousMask;
            projector.clearFlags = previousClear;
            projector.backgroundColor = previousBackground;
            projector = null;
        }

        void OnDestroy() => RestoreProjection();

        private void Begin()
        {
            config = WorldMergeConfig.Load();
            reduced = WorldMergeSettings.ReducedMotion;
            english = LibraryLanguage.IsEnglish;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            BeginProjection();
            SuspendScenePresentation();
            // The two stage cameras only feed RenderTextures. Keep an actual display
            // camera beneath the overlay, even while both stage cameras are off.
            var output = new GameObject("Projection backdrop").AddComponent<Camera>();
            output.transform.SetParent(transform, false);
            output.clearFlags = CameraClearFlags.SolidColor;
            output.backgroundColor = Color.black;
            output.cullingMask = 0;
            output.enabled = !projector;
            output.depth = -100;
            output.targetDisplay = 0;
            EnsureEventSystem();

            int width = Screen.width > 0 ? Screen.width : 1280;
            int height = Screen.height > 0 ? Screen.height : 720;
            if (projector)
            {
                width = ArcaneArchive.Core.PcVrQuality.Density < .6f ? 1280 : 1600;
                height = width*9/16;
            }
            var stageGo = new GameObject("World Merge Stage");
            stageGo.transform.SetParent(transform, false);
            stage = stageGo.AddComponent<WorldMergeStage>();
            if (!stage.Build(width, height))
            {
                Debug.LogError("[WorldMerge] Stage build failed; continuing directly to the next scene.");
                Handoff(sequence == Sequence.Opening ? MemoryLibraryFlow.BeginMainStory : MemoryLibraryFlow.BeginRecoveredLibrary);
                return;
            }
            var overlayGo = new GameObject("World Merge Overlay");
            overlayGo.transform.SetParent(transform, false);
            overlay = overlayGo.AddComponent<WorldMergeOverlay>();
            overlay.Build(stage);
            if (projector) overlay.Project(projector,ProjectionLayer);
            overlay.SkipClicked += RequestSkip;
            CreateAudio();
            ResetSequenceEvents();
            elapsed = 0f;
            ApplyFrame(0f);
            ready = true;
        }

        private void SuspendScenePresentation()
        {
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (cam.enabled && cam != projector) { suspendedCameras.Add(cam); cam.enabled = false; }
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (listener.enabled) { suspendedListeners.Add(listener); listener.enabled = false; }
            foreach (var es in FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                suspendedEventSystems.Add(es.gameObject);
                es.gameObject.SetActive(false);
            }
        }

        private void RestoreScenePresentation()
        {
            RestoreProjection();
            foreach (var cam in suspendedCameras) if (cam) cam.enabled = true;
            foreach (var system in suspendedEventSystems) if (system) system.SetActive(true);
        }

        private void EnsureEventSystem()
        {
            ownEventSystemGo = new GameObject("World Merge Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            ownEventSystemGo.transform.SetParent(transform, false);
            ownEventSystemGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private AudioSource MakeSource(string name, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        private void CreateAudio()
        {
            gameObject.AddComponent<AudioListener>();
            bootSource = MakeSource("Boot", 0.72f);
            openSource = MakeSource("Open", 0.58f);
            beepSource = MakeSource("Beep", 0.5f);
            voiceSource = MakeSource("Voice", 0.95f);
            glitchVoiceSource = MakeSource("Voice glitch", 0.95f);
            alarmSource = MakeSource("Alarm", 0.42f);
            padSource = MakeSource("Reform pad", 0.62f);
            twistSource = MakeSource("Twist tone", 0.5f);
            crackSource = MakeSource("Crack", 0.68f);
            ambienceSource = MakeSource("Ambience", 0.6f);
            sweepSource = MakeSource("Rebirth sweep", 0.68f);
        }

        private void StopAllAudio()
        {
            foreach (var s in new[] { bootSource, openSource, beepSource, voiceSource, glitchVoiceSource, alarmSource, padSource, twistSource, crackSource, ambienceSource, sweepSource })
                if (s) s.Stop();
        }

        private static AudioClip Clip(string name) => Resources.Load<AudioClip>("WorldMerge/Audio/" + name);

        private void PlayFrom(AudioSource source, string clipName, float startOffset, bool loop = false)
        {
            if (!source) return;
            var clip = Clip(clipName);
            if (!clip) return;
            source.clip = clip;
            source.loop = loop;
            source.Play();
            if (startOffset > 0.02f && startOffset < clip.length - 0.1f) source.time = startOffset;
        }

        private void OneShot(AudioSource source, string clipName, float volume = 1f)
        {
            if (!source) return;
            var clip = Clip(clipName);
            if (clip) source.PlayOneShot(clip, volume);
        }

        private static bool debugFreeze;

        private void Update()
        {
            if (!ready || handingOff) return;
            if (projector)
            {
                TrackedView.Sample(projector);
                if (TrackedView.Centered) overlay.CenterScreen(projector);
                if (TrackedView.Cancelled) { RequestSkip(); return; }
            }
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                RequestSkip();
                return;
            }
            if (debugFreeze) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            elapsed += dt;
            ApplyFrame(elapsed);
        }

        private void RequestSkip()
        {
            if (handingOff) return;
            OneShot(beepSource, "sfx_ui_click", 0.5f);
            Handoff(sequence == Sequence.Opening ? MemoryLibraryFlow.BeginMainStory : MemoryLibraryFlow.BeginRecoveredLibrary);
        }

        private void ApplyFrame(float t)
        {
            if (sequence == Sequence.Opening) ApplyOpening(t);
            else ApplyRebirth(t);
        }

        // Single re-entry guard shared by natural finish, skip and repeated presses.
        private void Handoff(Action arrive)
        {
            if (handingOff) return;
            handingOff = true;
            ready = false;
            if (replayComplete == null)
            {
                // Keep the curtain through activation. An overlay canvas renders even
                // with its scene cameras disabled, including the previous title.
                var curtain = new GameObject("Curtain", typeof(RectTransform), typeof(Canvas),
                    typeof(UnityEngine.UI.Image));
                curtain.transform.SetParent(transform, false);
                var canvas = curtain.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32760;
                curtain.GetComponent<UnityEngine.UI.Image>().color = Color.black;
            }
            StopAllAudio();
            if (overlay) { overlay.Dispose(); overlay = null; }
            if (stage) { stage.Dispose(); stage = null; }
            if (ownEventSystemGo) { ownEventSystemGo.SetActive(false); Destroy(ownEventSystemGo); ownEventSystemGo = null; }
            if (TryGetComponent<AudioListener>(out var ownListener)) ownListener.enabled = false;
            // The old scene still owns the next black frame. Its listener will
            // be unloaded with that scene, just as the new listener comes online.
            foreach (var listener in suspendedListeners) if (listener) listener.enabled = true;
            if (replayComplete != null)
            {
                if (running == this) running = null;
                RestoreScenePresentation();
                Destroy(gameObject);
                replayComplete();
                return;
            }
            StartCoroutine(Transfer(arrive));
        }

        private System.Collections.IEnumerator Transfer(Action arrive)
        {
            // Submit black before the synchronous load can block the main thread.
            yield return null;
            var prior = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            try { arrive(); }
            catch { RestoreScenePresentation(); Destroy(gameObject); throw; }
            for (int n = 0; n < 120 && prior == UnityEngine.SceneManagement.SceneManager.GetActiveScene(); n++)
                yield return null;
            // Keep the film score in control until the destination is active.
            if (running == this) running = null;
            if (prior == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
                RestoreScenePresentation();
            yield return null;
            Destroy(gameObject);
        }

        internal void DebugSeek(float t)
        {
            elapsed = t;
            ApplyFrame(t);
        }

        private static float Ease(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        private static float Hash01(float x)
        {
            float h = Mathf.Sin(x * 12.9898f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }
    }
}
