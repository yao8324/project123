using System;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // Builds and updates the two layers of World Merge UI:
    // 1) the world-space holographic screen content (IRIS identity, waveform, dialogue, crimson warning);
    // 2) the screen-space presentation overlay (dual-world composite, subtitles, title card, skip, black fade).
    public sealed class WorldMergeOverlay : MonoBehaviour
    {
        private static readonly Color Crimson = new Color32(255, 58, 74, 255);
        private static readonly Color Cyan = new Color32(168, 236, 255, 255);
        private static readonly Color Gold = new Color32(255, 220, 150, 255);

        private TMP_FontAsset font, boldFont;
        private Canvas overlayCanvas;
        private RawImage composite;
        private Image fadeImage;
        private TMP_Text subtitle, warningSubtitle, titleCard, skipLabel;
        private Button skipButton;
        private Canvas holoCanvas;
        private TMP_Text holoLine, holoWarning, holoSignal, holoHeader;
        private RawImage holoWave, holoMiniWave;
        private Texture2D waveTexture, miniWaveTexture;
        private float nextWaveUpdate;
        private RawImage irisEye;
        private CanvasGroup holoGroup;

        public Material CompositeMaterial { get; private set; }
        public event Action SkipClicked;

        public void Build(WorldMergeStage stage)
        {
            font = ChooseFont("Regular");
            boldFont = font;
            CompositeMaterial = stage.CompositeMaterial;

            // ---------- Screen-space overlay ----------
            var canvasGo = new GameObject("World Merge Overlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            overlayCanvas = canvasGo.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 32000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var cv = (RectTransform)canvasGo.transform;
            composite = NewRect<RawImage>(cv, "Composite", Vector2.zero, Vector2.zero);
            Stretch(composite.rectTransform);
            composite.texture = stage.BrightTexture;
            composite.material = CompositeMaterial;
            composite.raycastTarget = false;

            // Bottom subtitle block.
            var subBack = NewRect<Image>(cv, "Subtitle backing", Vector2.zero, new Vector2(1120, 78));
            subBack.rectTransform.anchorMin = subBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            subBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            subBack.rectTransform.anchoredPosition = new Vector2(0, 26);
            subBack.color = new Color32(23,28,37,255);
            subBack.raycastTarget = false;
            subBack.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            subtitleBacking = subBack.GetComponent<CanvasGroup>();

            warningSubtitle = NewText(cv, "Warning subtitle", "", 26, Crimson, true, 1120, 40);
            warningSubtitle.rectTransform.anchorMin = warningSubtitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            warningSubtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            warningSubtitle.rectTransform.anchoredPosition = new Vector2(0, -25);

            subtitle = NewText(cv, "Subtitle", "", 28, Color.white, false, 1072, 60);
            subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            subtitle.rectTransform.pivot = new Vector2(0.5f, 0f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0, 34);
            subtitle.lineSpacing = 12;

            // Title card (place name fades in/out).
            titleCard = NewText(cv, "Place title", "", 50, Color.white, true, 1100, 90);
            titleCard.rectTransform.anchorMin = titleCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            titleCard.rectTransform.anchoredPosition = new Vector2(0, -140);
            titleCard.characterSpacing = 14;
            titleCard.color = new Color(0.97f, 0.95f, 0.9f, 0f);

            // Skip button.
            var skipRect = NewRect<Image>(cv, "Skip button", Vector2.zero, new Vector2(190, 46));
            skipRect.rectTransform.anchorMin = skipRect.rectTransform.anchorMax = new Vector2(1f, 1f);
            skipRect.rectTransform.pivot = new Vector2(1f, 1f);
            skipRect.rectTransform.anchoredPosition = new Vector2(-28, -24);
            skipRect.color = new Color(0.06f, 0.1f, 0.14f, 0.72f);
            skipButton = skipRect.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skipRect;
            var colors = skipButton.colors;
            colors.normalColor = new Color(0.06f, 0.1f, 0.14f, 0.72f);
            colors.highlightedColor = new Color(0.1f, 0.2f, 0.26f, 0.9f);
            colors.pressedColor = new Color(0.04f, 0.07f, 0.1f, 0.95f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            skipButton.colors = colors;
            skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            skipLabel = NewText(skipRect.transform, "Skip label", "跳过  Space", 19, new Color(0.86f, 0.94f, 0.98f, 1f), false, 180, 40);
            Stretch(skipLabel.rectTransform);

            // Unscaled black fade used for the hard cut to black and scene handoff.
            fadeImage = NewRect<Image>(cv, "Fade", Vector2.zero, Vector2.zero);
            Stretch(fadeImage.rectTransform);
            fadeImage.color = new Color(0, 0, 0, 1);
            fadeImage.raycastTarget = false;

            // ---------- World-space holographic screen canvas ----------
            var holoGo = new GameObject("Holo Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            holoGo.transform.SetParent(stage.ScreenRoot, false);
            holoGo.layer = WorldMergeStage.BrightLayer;
            holoCanvas = holoGo.GetComponent<Canvas>();
            holoCanvas.renderMode = RenderMode.WorldSpace;
            holoCanvas.worldCamera = stage.BrightCamera;
            holoCanvas.sortingOrder = 5;
            var hrt = (RectTransform)holoGo.transform;
            hrt.sizeDelta = new Vector2(840, 456);
            hrt.localScale = Vector3.one * 0.005f;
            hrt.localPosition = new Vector3(0, 0, -0.012f);
            hrt.localRotation = Quaternion.identity;
            holoGroup = holoGo.GetComponent<CanvasGroup>();

            holoHeader = NewText(hrt, "IRIS header", "IRIS", 34, Cyan, true, 260, 46);
            // Anchored positions are box centres: x = left margin + half box width.
            Anchor(holoHeader.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(196, -111));
            holoHeader.alignment = TextAlignmentOptions.MidlineLeft;
            holoHeader.characterSpacing = 8;
            holoSignal = NewText(hrt, "IRIS role", "", 16, new Color(0.62f, 0.86f, 0.95f, 0.9f), false, 420, 26);
            Anchor(holoSignal.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(278, -150));
            holoSignal.alignment = TextAlignmentOptions.MidlineLeft;

            // Small live signal bars at the top right (decorative waveform).
            var miniGo = new GameObject("Signal meter", typeof(RectTransform), typeof(RawImage));
            miniGo.transform.SetParent(hrt, false);
            miniGo.layer = hrt.gameObject.layer;
            var miniRect = (RectTransform)miniGo.transform;
            miniRect.anchorMin = miniRect.anchorMax = new Vector2(1, 1);
            miniRect.pivot = new Vector2(1, 1);
            miniRect.anchoredPosition = new Vector2(-64, -108);
            miniRect.sizeDelta = new Vector2(150, 40);
            holoMiniWave = miniGo.GetComponent<RawImage>();
            holoMiniWave.raycastTarget = false;
            miniWaveTexture = new Texture2D(160, 40, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            holoMiniWave.texture = miniWaveTexture;

            // A mechanical eye occupies the glass instead of a duplicate dialogue block.
            var eyeObject = new GameObject("IRIS signal eye", typeof(RectTransform), typeof(RawImage));
            eyeObject.transform.SetParent(hrt, false);
            eyeObject.layer = hrt.gameObject.layer;
            irisEye = eyeObject.GetComponent<RawImage>();
            irisEye.texture = Resources.Load<Texture2D>("WorldMerge/IrisSignalEye");
            irisEye.rectTransform.anchorMin = irisEye.rectTransform.anchorMax = irisEye.rectTransform.pivot = Vector2.one * .5f;
            irisEye.raycastTarget = false;
            irisEye.rectTransform.sizeDelta = new Vector2(230, 150);
            irisEye.rectTransform.anchoredPosition = new Vector2(90, 0);

            // Main dialogue text on the glass.
            holoLine = NewText(hrt, "Holo line", "", 34, new Color(0.9f, 0.97f, 1f, 1f), true, 700, 190);
            holoLine.rectTransform.anchorMin = holoLine.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            holoLine.rectTransform.anchoredPosition = new Vector2(0, 6);
            holoLine.lineSpacing = 14;

            // Main waveform band under the line.
            var waveGo = new GameObject("Holo waveform", typeof(RectTransform), typeof(RawImage));
            waveGo.transform.SetParent(hrt, false);
            waveGo.layer = hrt.gameObject.layer;
            var waveRect = (RectTransform)waveGo.transform;
            waveRect.anchorMin = waveRect.anchorMax = new Vector2(0.5f, 0);
            waveRect.pivot = new Vector2(0.5f, 0);
            waveRect.anchoredPosition = new Vector2(0, 88);
            waveRect.sizeDelta = new Vector2(560, 42);
            holoWave = waveGo.GetComponent<RawImage>();
            holoWave.raycastTarget = false;
            waveTexture = new Texture2D(480, 42, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            holoWave.texture = waveTexture;

            holoHeartbeat = NewText(hrt, "Holo footer", "", 15, new Color(0.55f, 0.8f, 0.9f, 0.85f), false, 500, 24);
            Anchor(holoHeartbeat.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50));
            holoHeartbeat.alignment = TextAlignmentOptions.Center;

            // Crimson warning banner at the very top of the glass.
            var warnBackGo = new GameObject("Warning backing", typeof(RectTransform), typeof(Image));
            warnBackGo.transform.SetParent(hrt, false);
            warnBackGo.layer = hrt.gameObject.layer;
            var warnBack = warnBackGo.GetComponent<Image>();
            var wbr = (RectTransform)warnBackGo.transform;
            wbr.anchorMin = wbr.anchorMax = new Vector2(0.5f, 1);
            wbr.pivot = new Vector2(0.5f, 1);
            wbr.anchoredPosition = new Vector2(0, -10);
            wbr.sizeDelta = new Vector2(700, 74);
            warnBack.color = new Color(0.32f, 0.02f, 0.04f, 0f);
            warnBack.raycastTarget = false;
            warningBacking = warnBack;
            holoWarning = NewText(hrt, "Crimson warning", "", 42, Crimson, true, 700, 66);
            holoWarning.rectTransform.anchorMin = holoWarning.rectTransform.anchorMax = new Vector2(0.5f, 1);
            holoWarning.rectTransform.pivot = new Vector2(0.5f, 1);
            holoWarning.rectTransform.anchoredPosition = new Vector2(0, -14);
            holoWarning.characterSpacing = 4;
            holoWarning.gameObject.SetActive(false);
            warnBackGo.SetActive(false);
        }

        private CanvasGroup subtitleBacking;
        private Image warningBacking;
        private TMP_Text holoHeartbeat;

        private static TMP_FontAsset ChooseFont(string style) => ArcaneArchive.Core.LibraryFonts.Create();

        private static readonly Vector2 StretchMin = Vector2.zero;

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 pos)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
        }

        private static T NewRect<T>(Transform parent, string name, Vector2 position, Vector2 size) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go.AddComponent<T>();
        }

        private TMP_Text NewText(Transform parent, string name, string value, float size, Color color, bool bold, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = bold ? boldFont : font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            if (bold) text.fontStyle = FontStyles.Bold;
            return text;
        }

        // ---------- runtime control ----------

        public void SetComposite(float mix, float mask, float distort, float split, float tear, float corrupt, float rim, float brightness, float fadeBlack = 0f, float vignette = 0.32f)
        {
            if (!CompositeMaterial) return;
            CompositeMaterial.SetFloat("_Mix", mix);
            CompositeMaterial.SetFloat("_Mask", mask);
            CompositeMaterial.SetFloat("_Distort", distort);
            CompositeMaterial.SetFloat("_Split", split);
            CompositeMaterial.SetFloat("_Tear", tear);
            CompositeMaterial.SetFloat("_Corrupt", corrupt);
            CompositeMaterial.SetFloat("_Rim", rim);
            CompositeMaterial.SetFloat("_Brightness", brightness);
            CompositeMaterial.SetFloat("_Fade", fadeBlack);
            CompositeMaterial.SetFloat("_Vignette", vignette);
        }

        public void SetFade(float alpha)
        {
            if (!fadeImage) return;
            var c = fadeImage.color;
            c.a = Mathf.Clamp01(alpha);
            fadeImage.color = c;
            fadeImage.raycastTarget = c.a > 0.5f;
        }

        public void SetSubtitle(string text, Color color, float alpha, float y = 118f)
        {
            if (!ArcaneArchive.Core.WorldMergeSettings.Subtitles) alpha = 0;
            if (!subtitle) return;
            subtitle.text = text ?? "";
            var c = new Color(.957f,.906f,.784f,alpha);
            subtitle.color = c;
            var rt = subtitle.rectTransform;
            rt.anchoredPosition = new Vector2(0, 34);
            if (subtitleBacking) subtitleBacking.alpha = Mathf.Clamp01(alpha * 0.87f) * (string.IsNullOrEmpty(text) ? 0f : 1f);
        }

        public void SetWarningSubtitle(string text, float alpha)
        {
            if (!warningSubtitle) return;
            warningSubtitle.text = text ?? "";
            var c = Crimson; c.a = Mathf.Clamp01(alpha);
            warningSubtitle.color = c;
        }

        public void SetHoloCanvasAlpha(float alpha)
        {
            if (holoGroup) holoGroup.alpha = Mathf.Clamp01(alpha);
        }

        public void SetHoloLine(string text, Color color, float alpha)
        {
            if (!holoLine) return;
            holoLine.text = text ?? "";
            var c = color; c.a = alpha;
            holoLine.color = c;
        }

        public void SetIrisEye(float reveal, float glitch, float time, bool reduced)
        {
            if (!irisEye) return;
            float focus = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.0f, 5.4f, time));
            irisEye.rectTransform.anchoredPosition = new Vector2(90 + Mathf.Lerp(-45, 0, focus), 0);
            irisEye.rectTransform.localScale = Vector3.one * Mathf.Lerp(.72f, 1f, focus);
            irisEye.color = Color.Lerp(new Color(1, 1, 1, reveal), new Color(1, .32f, .4f, reveal), glitch * .75f);
        }

        public void SetHoloSignal(string role, float alpha)
        {
            if (holoSignal) { holoSignal.text = role ?? ""; var c = holoSignal.color; c.a = alpha; holoSignal.color = c; }
            if (holoHeader) { var c = holoHeader.color; c.a = alpha; holoHeader.color = c; }
            if (holoHeartbeat) { var c = holoHeartbeat.color; c.a = alpha * 0.85f; holoHeartbeat.color = c; }
        }

        public void SetHoloHeartbeat(string text) { if (holoHeartbeat) holoHeartbeat.text = text ?? ""; }

        public void SetWarning(string text, float alpha, float backingAlpha)
        {
            if (!holoWarning) return;
            holoWarning.gameObject.SetActive(alpha > 0.001f);
            if (warningBacking) { warningBacking.gameObject.SetActive(backingAlpha > 0.001f); var bc = warningBacking.color; bc.a = backingAlpha; warningBacking.color = bc; }
            if (alpha <= 0.001f) return;
            holoWarning.text = text ?? "";
            var c = Crimson; c.a = Mathf.Clamp01(alpha);
            holoWarning.color = c;
        }

        public void SetWarningColor(Color color)
        {
            if (!holoWarning) return;
            holoWarning.color = color;
        }

        public void SetHoloWarningText(string text)
        {
            if (holoWarning) holoWarning.text = text ?? "";
        }

        public void SetWave(float energy, float glitch)
        {
            if (Time.unscaledTime < nextWaveUpdate) return;
            nextWaveUpdate = Time.unscaledTime + .05f;
            PaintWave(waveTexture, energy, glitch, .6f);
            PaintWave(miniWaveTexture, energy * .7f + .18f, glitch, 1.7f);
        }

        private static void PaintWave(Texture2D target, float energy, float glitch, float seed)
        {
            if (!target) return;
            int width = target.width, height = target.height;
            var pixels = new Color32[width * height];
            var tint = new Color32(135, 230, 255, 220);
            int last = height / 2;
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float wave = Mathf.Sin(u * 32 + Time.unscaledTime * 10 + seed) * .54f + Mathf.Sin(u * 77 - Time.unscaledTime * 5) * .25f;
                wave += (Mathf.PerlinNoise(u * 12, Time.unscaledTime * 3) - .5f) * glitch;
                int y = Mathf.Clamp(height / 2 + Mathf.RoundToInt(wave * energy * height * .34f * Mathf.Sin(u * Mathf.PI)), 1, height - 2);
                for (int py = Mathf.Min(last,y)-1; py <= Mathf.Max(last,y)+1; py++)
                    if (py >= 0 && py < height) pixels[py * width + x] = tint;
                last = y;
            }
            target.SetPixels32(pixels);
            target.Apply(false);
        }

        public void SetHoloOffset(float x, float y)
        {
            if (holoCanvas) ((RectTransform)holoCanvas.transform).anchoredPosition = new Vector2(x, y);
        }

        public void SetTitle(string text, float alpha, Color color)
        {
            if (!titleCard) return;
            titleCard.text = text ?? "";
            var c = color; c.a = Mathf.Clamp01(alpha);
            titleCard.color = c;
        }

        public void SetSkipVisible(bool visible, string label = null)
        {
            if (skipButton) skipButton.gameObject.SetActive(visible);
            if (label != null && skipLabel) skipLabel.text = label;
        }

        public void SetSkipLabel(string label)
        {
            if (skipLabel) skipLabel.text = label;
        }

        public void Dispose()
        {
            if (waveTexture) Destroy(waveTexture);
            if (miniWaveTexture) Destroy(miniWaveTexture);
            if (overlayCanvas) Destroy(overlayCanvas.gameObject);
            if (holoCanvas) Destroy(holoCanvas.gameObject);
            if (font && font != TMP_Settings.defaultFontAsset) Destroy(font);
            if (boldFont && boldFont != font && boldFont != TMP_Settings.defaultFontAsset) Destroy(boldFont);
        }
    }
}
