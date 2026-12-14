using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // The warm paper and petrol inks echo the reading hall. Cyan and amber are reserved for file types.
        private static readonly Color Sheet = new Color32(253, 252, 247, 255);
        private static readonly Color Ink = new Color32(20, 49, 60, 255);
        private static readonly Color Muted = new Color32(77, 99, 105, 255);
        private static readonly Color Teal = new Color32(7, 99, 104, 255);
        private static readonly Color Night = new Color32(19, 58, 68, 255);
        private static readonly Color Mist = new Color32(232, 241, 239, 255);
        private static readonly Color Line = new Color32(206, 220, 218, 255);
        private static readonly Color Brass = new Color32(182, 122, 40, 255);
        private static readonly Color WarmInk = new Color32(138, 77, 13, 255);
        private static readonly Color PaleGold = new Color32(254, 243, 220, 255);
        private static readonly Color PaleCyan = new Color32(217, 241, 240, 255);
        private static readonly Color QuietWhite = new Color32(208, 229, 228, 255);
        private static readonly Color Violet = new Color32(89, 62, 174, 255);
        private static TMP_FontAsset mediumFont, displayFont, englishDisplayFont;
        private Sprite corners, shadow;
        private RectTransform veilUI;

        private enum Tone { Main, Soft, Plain, Rail, Row, Warning }

        // Two small sliced masks per scene keep outlines and shadows independent of resolution.
        private Sprite MaskSprite(bool soft)
        {
            Sprite sprite = soft ? shadow : corners;
            if (sprite) return sprite;
            const int side = 64;
            var map = new Texture2D(side, side, TextureFormat.Alpha8, false)
            {
                name = soft ? "Library shadow" : "Library corner",
                wrapMode = TextureWrapMode.Clamp
            };
            var data = new byte[side * side];
            float radius = soft ? 11f : 8f;
            float inset = soft ? 17f : 1f;
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float u = Mathf.Abs(x + .5f - side * .5f) + radius + inset - side * .5f;
                    float v = Mathf.Abs(y + .5f - side * .5f) + radius + inset - side * .5f;
                    float d = new Vector2(Mathf.Max(0, u), Mathf.Max(0, v)).magnitude - radius;
                    float alpha = soft ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-10, 17, d)) : Mathf.Clamp01(.5f - d);
                    data[y * side + x] = (byte)Mathf.RoundToInt(255 * alpha);
                }
            map.LoadRawTextureData(data);
            map.Apply(false, true);
            sprite = Sprite.Create(map, new Rect(0, 0, side, side), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, Vector4.one * (soft ? 30 : 11));
            if (soft) shadow = sprite;
            else corners = sprite;
            return sprite;
        }

        private static void ReleaseMask(Sprite sprite)
        {
            if (!sprite) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h, Color color,
            bool round = false, bool soft = false)
        {
            var rect = Panel(parent, name, new Vector2(x, y), new Vector2(w, h), color);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            if (round || soft)
            {
                image.sprite = MaskSprite(soft);
                image.type = Image.Type.Sliced;
            }
            return rect;
        }

        private void Rule(RectTransform parent, float x, float y, float width, Color? tint = null)
            => Box(parent, "Rule", x, y, width, 1, tint ?? Line);

        private static LibrarySymbol Icon(RectTransform parent, Symbol kind, float x, float y, float size, Color color)
        {
            var rect = Area(parent, kind.ToString(), new Vector2(x, y), Vector2.one * size);
            var icon = rect.gameObject.AddComponent<LibrarySymbol>();
            icon.color = color;
            icon.Draw(kind);
            return icon;
        }

        private TMP_FontAsset Medium()
        {
            if (mediumFont) return mediumFont;
            mediumFont = TMP_FontAsset.CreateFontAsset("Microsoft YaHei", "Bold", 56);
            if (!mediumFont) mediumFont = font;
            if (mediumFont != font) mediumFont.TryAddCharacters("…_");
            return mediumFont;
        }

        private TMP_FontAsset DisplayFace()
        {
            if (IsEnglish)
            {
                if (!englishDisplayFont) englishDisplayFont = TMP_FontAsset.CreateFontAsset("Georgia", "Regular", 96);
                return englishDisplayFont ? englishDisplayFont : Medium();
            }
            if (!displayFont)
            {
                displayFont = TMP_FontAsset.CreateFontAsset("SimSun", "Regular", 104);
                if (!displayFont) displayFont = Medium();
            }
            return displayFont;
        }

        private static void SingleLine(TMP_Text text, int min = 14)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (min >= text.fontSize) return;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = min;
            text.enableAutoSizing = true;
        }

        private TMP_Text Label(RectTransform parent, string name, string value, float x, float y, float w, float h,
            int size, Color color, bool strong = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Text(parent, name, value, new Vector2(x, y), new Vector2(w, h), size, color);
            if (strong) label.font = Medium();
            label.alignment = align;
            return label;
        }

        private TMP_Text Caption(RectTransform parent, string value, float x, float y, float w, Color color)
        {
            var t = Label(parent, "Section", value, x, y, w, 24, 14, color, true);
            t.characterSpacing = 3;
            SingleLine(t, 12);
            return t;
        }

        private Texture2D stationery;
        private void Grain(RectTransform parent, bool wood = false)
        {
            if (!stationery)
            {
                const int n = 256;
                var pixels = new Color32[n*n];
                var rng = new System.Random(54);
                for (int i = 0; i < pixels.Length; i++)
                {
                    float v = Mathf.PerlinNoise((i % n) * .024f, (i / n) * .51f);
                    pixels[i] = new Color32(88, 51, 19, (byte)(rng.Next(36) + v * 43));
                }
                stationery = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Paper tooth" };
                stationery.SetPixels32(pixels);
                stationery.Apply(false, true);
            }
            var layer = Area(parent, "Grain", Vector2.zero, parent.sizeDelta - Vector2.one * 6);
            var grain = layer.gameObject.AddComponent<RawImage>();
            grain.texture = stationery;
            grain.color = new Color(1, 1, 1, wood ? .85f : .115f);
            grain.uvRect = new Rect(0, 0, layer.sizeDelta.x / (wood ? 510 : 256), layer.sizeDelta.y / 256);
            grain.raycastTarget = false;
        }

        private void Rivet(RectTransform root, float x, float y)
        {
            Box(root, "Stud", x, y, 10, 10, Brass, true);
            Box(root, "Slot", x, y, 7, 1, Ink).localRotation = Quaternion.Euler(0, 0, 35);
        }

        private Button Control(RectTransform parent, string name, float x, float y, float w, float h,
            Action callback, Tone tone = Tone.Soft)
        {
            var rect = Box(parent, name, x, y, w, h, Color.white, true);
            var button = rect.gameObject.AddComponent<Button>();
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = tone switch
            {
                Tone.Main => Teal,
                Tone.Soft => Mist,
                Tone.Rail => new Color32(36, 80, 89, 255),
                Tone.Plain => new Color32(222, 238, 237, 0),
                Tone.Warning => PaleGold,
                _ => Sheet
            };
            colors.highlightedColor = tone switch
            {
                Tone.Main => new Color32(10, 126, 127, 255),
                Tone.Rail => new Color32(52, 103, 110, 255),
                Tone.Warning => new Color32(250, 225, 173, 255),
                _ => new Color32(213, 235, 232, 255)
            };
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = tone switch
            {
                Tone.Main => Night,
                Tone.Rail => Teal,
                Tone.Warning => new Color32(240, 207, 154, 255),
                _ => new Color32(185, 218, 215, 255)
            };
            colors.disabledColor = new Color32(231, 235, 232, 155);
            colors.fadeDuration = reducedMotion ? 0 : .11f;
            image.canvasRenderer.SetColor(colors.normalColor);
            button.colors = colors;
            button.onClick.AddListener(() => callback());
            return button;
        }

        private Button ActionButton(RectTransform parent, string label, float x, float y, float w, float h,
            Action click, Tone tone = Tone.Soft, Symbol symbol = Symbol.None, int size = 18)
        {
            var button = Control(parent, label, x, y, w, h, click, tone);
            var rect = (RectTransform)button.transform;
            Color ink = tone switch
            {
                Tone.Main or Tone.Rail => Color.white,
                Tone.Warning => WarmInk,
                Tone.Plain => Teal,
                _ => Ink
            };
            bool icon = symbol != Symbol.None;
            float span = w - (icon ? 46 : 16);
            var t = Label(rect, "Label", label, icon ? 15 : 0, 0, span, h - 3, size, ink, true, TextAlignmentOptions.Center);
            SingleLine(t);
            if (icon)
            {
                float width = Mathf.Min(span, t.GetPreferredValues(label).x);
                Icon(rect, symbol, -width * .5f - 5, 0, Mathf.Min(23, size + 4), ink);
            }
            return button;
        }

        private Button SmallButton(RectTransform parent, string name, Symbol icon, float x, float y, Action click,
            Tone style = Tone.Plain)
        {
            var button = Control(parent, name, x, y, 40, 40, click, style);
            Icon((RectTransform)button.transform, icon, 0, 0, 20, style == Tone.Main ? Color.white : Teal);
            return button;
        }

        private static void SetAvailable(Button button, bool available)
        {
            button.interactable = available;
            foreach (var g in button.GetComponentsInChildren<Graphic>())
            {
                if (g == button.targetGraphic) continue;
                Color c = g.color;
                c.a = available ? 1f : .42f;
                g.color = c;
            }
        }

        private void PageHeading(string title, Symbol symbol, string subtitle)
        {
            Icon(card, symbol, -386, 247, 32, Teal);
            Label(card, "Heading", title, -98, 247, 506, 52, 31, Ink, true);
            var hint = Label(card, "Subheading", subtitle, 165, 247, 362, 35, 16, Muted, false, TextAlignmentOptions.MidlineRight);
            SingleLine(hint);
            SmallButton(card, L("关闭", "Close"), Symbol.Close, 385, 247, CloseCard);
        }
    }
}
