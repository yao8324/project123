using System;
using System.Collections;
using System.Collections.Generic;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    /// <summary>The final trace accepts ordered pointer movement or an accessible confirmed guide.</summary>
    public sealed class CoreSealSequence : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private static CoreSealSequence active;
        internal static bool IsActive => active;
        private readonly Vector2[] route = { new(-290, -68), new(-205, 45), new(-98, 85), new(12, -55), new(135, 32), new(280, -68) };
        private readonly List<Image> traces = new();
        private readonly List<AudioSource> pausedSources = new();
        private RectTransform traceArea;
        private TMP_FontAsset font;
        private TMP_Text guidance;
        private int next;
        private bool dragging, confirmed, ending;
        private Action onComplete;
        private AudioSource audioSource;
        private Texture2D markTexture;
        private Sprite markSprite;
        private Color gold = new(.9f, .7f, .35f);
        private Color ivory = new(.95f, .90f, .80f);
        private static string L(string zh, string en) => LibraryLanguage.L(zh, en);

        public static void Open(Action complete)
        {
            if (active) return;
            var root = new GameObject("Final core seal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            active = root.AddComponent<CoreSealSequence>();
            active.onComplete = complete;
            active.Build();
        }

        private void Build()
        {
            font = LibraryFonts.Create();
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            DrawBackground();
            Text(transform, L("最后一笔", "The Last Stroke"), new Vector2(0, 258), new Vector2(900, 70), 42, gold);
            Text(transform, L("馆员：从门里，往外。", "Librarian: From inside the door, outward."), new Vector2(0, 185), new Vector2(850, 45), 26, ivory);
            traceArea = Rect(transform, "Trace from inside to outside", Vector2.zero, new Vector2(830, 320));
            var paper = traceArea.gameObject.AddComponent<Image>();
            paper.color = new Color(.13f, .15f, .17f, .98f);
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 delta = route[i] - route[i - 1];
                var line = Picture(traceArea, "Stroke " + i, (route[i] + route[i - 1]) * .5f, new Vector2(delta.magnitude, 9), new Color(.31f, .29f, .25f));
                line.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                traces.Add(line);
            }
            for (int i = 0; i < route.Length; i++) Picture(traceArea, "Point " + i, route[i], Vector2.one * (i == 0 ? 34 : 17), i == 0 ? gold : ivory);
            Text(traceArea, L("门内 · 起笔", "INSIDE · START"), route[0] + Vector2.down * 49, new Vector2(170, 30), 21, gold);
            Text(traceArea, L("门外 · 收笔", "OUTSIDE · END"), route[^1] + Vector2.down * 49, new Vector2(170, 30), 21, ivory);
            guidance = Text(transform, L("按住起点，沿光线移动至门外。", "Hold the starting point and follow the line outward."), new Vector2(0, -195), new Vector2(1000, 50), 24, ivory);
            Button(L("请馆员引导 · Enter", "Guide the stroke · Enter"), new Vector2(0, -270), Guide);
        }

        private void Update()
        {
            if (!confirmed && Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)) Guide();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (confirmed || data.button != PointerEventData.InputButton.Left || !Local(data, out var point)) return;
            ResetTrace();
            if (Vector2.Distance(point, route[0]) > 44)
            {
                guidance.text = L("请从门内的灯记号开始。", "Begin at the lamp mark inside the door.");
                return;
            }
            dragging = true;
            next = 1;
        }

        public void OnDrag(PointerEventData data)
        {
            if (!dragging || confirmed || !Local(data, out var point)) return;
            if (Vector2.Distance(point, route[next]) < 42)
            {
                traces[next - 1].color = gold;
                next++;
                if (next == route.Length) Confirm();
            }
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (dragging && !confirmed) ResetTrace();
        }
        private bool Local(PointerEventData data, out Vector2 point) => RectTransformUtility.ScreenPointToLocalPointInRectangle(traceArea, data.position, data.pressEventCamera, out point);
        private void ResetTrace()
        {
            dragging = false;
            next = 0;
            foreach (var line in traces) line.color = new Color(.31f, .29f, .25f);
        }
        private void Guide()
        {
            if (confirmed) return;
            confirmed = true;
            dragging = false;
            StartCoroutine(GuideStroke());
        }
        private IEnumerator GuideStroke()
        {
            foreach (var line in traces)
            {
                line.color = gold;
                yield return new WaitForSecondsRealtime(.23f);
            }
            StartCoroutine(Bells());
        }
        private void Confirm()
        {
            if (confirmed) return;
            confirmed = true;
            dragging = false;
            StartCoroutine(Bells());
        }
        private IEnumerator Bells()
        {
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source != audioSource && source.isPlaying) { source.Pause(); pausedSources.Add(source); }
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            var background = DrawBackground();
            var clock = Rect(transform, "Clock face", new Vector2(0, 12), new Vector2(430, 430)).gameObject.AddComponent<RawImage>();
            clock.texture = Resources.Load<Texture2D>("WorldMerge/ChimeDial0559Double");
            clock.raycastTarget = false;
            var marks = new Image[6];
            var dialMarks = new Image[6];
            markTexture = new Texture2D(32,32,TextureFormat.RGBA32,false);
            for(int y=0;y<32;y++) for(int x=0;x<32;x++)
                markTexture.SetPixel(x,y,Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f)) < 15.3f ? Color.white : Color.clear);
            markTexture.Apply();
            markSprite = Sprite.Create(markTexture,new Rect(0,0,32,32),new Vector2(.5f,.5f),32);
            Vector2[] dotPixels = { new(380,155),new(518,235),new(518,395),new(380,475),new(241,395),new(241,235) };
            for (int i = 0; i < 6; i++)
            {
                marks[i] = Picture(transform, "Bell mark " + (i + 1), new Vector2(-100 + 40 * i, -240), new Vector2(21, 8), new Color(.27f, .26f, .23f));
                Vector2 position = new Vector2(dotPixels[i].x-380,380-dotPixels[i].y) * (430f/760f);
                dialMarks[i] = Picture(clock.rectTransform,"Clock copper mark " + (i+1),position,new Vector2(13,13),new Color(.22f,.15f,.12f));
                dialMarks[i].sprite = markSprite;
            }
            var caption = Text(transform, "", new Vector2(0, -290), new Vector2(900, 46), 24, ivory);
            Text(transform, L("污染 10", "POLLUTION 10"), new Vector2(0, 286), new Vector2(400, 40), 24, ivory);
            Button(L("跳过演出", "Skip sequence"), new Vector2(465,-303), Finish);
            float[] times = { 0f, 1.2f, 2.4f, 3.6f, 4.8f, 7.2f };
            float start = Time.realtimeSinceStartup;
            for (int i = 0; i < times.Length; i++)
            {
                while (Time.realtimeSinceStartup - start < times[i]) yield return null;
                marks[i].color = gold;
                dialMarks[i].color = gold;
                if (WorldMergeSettings.Subtitles) caption.text = L("钟声", "Chime") + "   " + new string('│', i + 1);
                if (i == 4) audioSource.Stop();
                Play(i == 4 ? "chime_cut" : "chime_full");
                if (i == 4) { background.color = new Color(.25f, .035f, .045f); if (!WorldMergeSettings.ReducedMotion) clock.rectTransform.localEulerAngles = new Vector3(0, 0, -2); }
                if (i == 5) { background.color = new Color(.25f, .18f, .10f); clock.rectTransform.localEulerAngles = Vector3.zero; }
            }
            while (Time.realtimeSinceStartup - start < 10f) yield return null;
            clock.texture = Resources.Load<Texture2D>("WorldMerge/ChimeDial0601");
            caption.text = WorldMergeSettings.Subtitles ? L("♪　原来是这样唱的。", "♪ So that's how it goes.") : "";
            Play("lullaby_fourth");
            while (Time.realtimeSinceStartup - start < 12f) yield return null;
            Finish();
        }
        private void Play(string clip)
        {
            var sound = Resources.Load<AudioClip>("WorldMerge/Audio/" + clip);
            if (sound) audioSource.PlayOneShot(sound, .7f);
        }
        private void Finish()
        {
            if (ending) return;
            ending = true;
            StopAllCoroutines();
            audioSource.Stop();
            gameObject.SetActive(false);
            var callback = onComplete;
            onComplete = null;
            active = null;
            callback?.Invoke();
            Destroy(gameObject);
        }
        private void OnDestroy()
        {
            foreach (var source in pausedSources) if (source) source.UnPause();
            if (active == this) active = null;
            if (font) Destroy(font);
            if (markSprite) Destroy(markSprite);
            if (markTexture) Destroy(markTexture);
        }
        private Image DrawBackground()
        {
            var rect = Rect(transform, "Veil", Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.045f,.05f,.065f,1f);
            return image;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = size; rect.anchoredPosition = at;
            return rect;
        }
        private Image Picture(Transform parent, string name, Vector2 at, Vector2 size, Color color)
        {
            var image = Rect(parent, name, at, size).gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        private TMP_Text Text(Transform parent, string content, Vector2 at, Vector2 size, int pointSize, Color color)
        {
            var label = Rect(parent, "Text", at, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = content; label.fontSize = pointSize; label.color = color; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; return label;
        }
        private void Button(string label, Vector2 at, Action click)
        {
            var display = Picture(transform, label, at, new Vector2(280, 46), new Color(.23f,.18f,.11f));
            display.raycastTarget = true;
            var button = display.gameObject.AddComponent<Button>();
            button.targetGraphic = display; button.onClick.AddListener(() => click());
            Text(display.transform, label, Vector2.zero, new Vector2(275,40), 22, ivory);
        }
    }
}
