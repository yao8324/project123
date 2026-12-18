using System.Collections.Generic;
using ArcaneArchive.Core;
using ArcaneArchive.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ArcaneArchive.Visuals
{
    // uGUI layer for the purification example: pollution/backpack HUD, world prompt, toast, inspection view
    // (render-texture 3D shard with drag rotation and scroll zoom) and the Tab memory backpack.
    public sealed partial class WorldMergePurifier
    {
        private static readonly Color Paper = new Color(0.94f, 0.89f, 0.81f, 1f);
        private static readonly Color Gold = new Color(1f, 0.9f, 0.66f, 1f);
        private static readonly Color Brass = new Color(0.78f, 0.62f, 0.38f, 1f);
        private static readonly Color Muted = new Color(0.72f, 0.68f, 0.6f, 1f);
        private static readonly Color Ink = new Color(0.12f, 0.09f, 0.06f, 1f);

        private TMP_FontAsset uiFont, uiBold;
        private GameObject uiCanvas;
        private GameObject hudRoot, promptRoot, toastRoot;
        private Image hudValueBarFill;
        private TMP_Text hudValue, hudBackpack, hudBackpackIcon;
        private Image hudBackpackIconImage;
        private TMP_Text promptLabel;
        private Image toastBack;
        private TMP_Text toastLabel;

        private GameObject inspectPanel;
        private RawImage inspectImage;
        private TMP_Text inspectName, inspectMemory, inspectSub, inspectHint, hudClock;

        private GameObject backpackPanel;
        private RectTransform backpackRows;
        private TMP_Text backpackCount, backpackStatus, selectedShelfCue;
        private Image backpackEmptyIcon;

        private GameObject inspectStage;
        private Transform inspectModel;
        private MeshFilter inspectBodyFilter, inspectOutlineFilter, inspectDetailFilter;
        private Mesh[] artifactBodies, artifactDetails;
        private Camera inspectCam;
        private RenderTexture inspectTexture;
        private Material inspectCoreMaterial, inspectOutlineMaterial, inspectHaloMaterial;
        private readonly Sprite[] shardIcons = new Sprite[8];

        // ---------------- build ----------------

        private void BuildUi()
        {
            uiFont = ChooseFont("Regular");
            uiBold = uiFont;

            var canvasGo = new GameObject("WM Purify UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 0;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 420;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            uiCanvas = canvasGo;
            var cv = (RectTransform)canvasGo.transform;

            BuildHud(cv);
            BuildPromptAndToast(cv);
            BuildInspectPanel(cv);
            BuildBackpackPanel(cv);
            selectedShelfCue = MakeText(cv, "Selected shelf cue", "", 18, Gold, true, TextAlignmentOptions.Center, Vector2.zero, new Vector2(290, 38));
            selectedShelfCue.gameObject.SetActive(false);
            builtUi = true;
        }

        private void BuildHud(RectTransform cv)
        {
            hudRoot = new GameObject("WM HUD", typeof(RectTransform));
            hudRoot.transform.SetParent(cv, false);
            hudRoot.layer = 0;
            var hr = (RectTransform)hudRoot.transform;
            hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;

            var chip = MakeBookPanel(hudRoot.transform, "Pollution Chip", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -20), new Vector2(312, 98), false);
            MakeText(chip.transform, "Pollution label", WorldMergePurifyConfig.Pick("污染值", "Pollution"), 19, new Color(0.84f, 0.76f, 0.64f), false, TextAlignmentOptions.MidlineLeft, new Vector2(-96, 24), new Vector2(100, 28));
            hudClock = MakeText(chip.transform, "Story clock", "05:50", 18, Gold, true, TextAlignmentOptions.Center, new Vector2(0, -33), new Vector2(132,24));
            hudValue = MakeText(chip.transform, "Pollution value", "100", 34, new Color(1f, 0.5f, 0.45f), true, TextAlignmentOptions.MidlineRight, new Vector2(88, 22), new Vector2(110, 42));
            var barBack = MakePanel(chip.transform, "Pollution bar back", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(264, 10), new Color(0.2f, 0.17f, 0.14f, 1f), false);
            hudValueBarFill = MakePanel(barBack.transform, "Pollution bar fill", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(264, 0f), new Color(1f, 0.5f, 0.45f, 1f), false);

            var bagChip = MakeBookPanel(hudRoot.transform, "Backpack Chip", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -126), new Vector2(312, 54), true);
            var bagButton = bagChip.gameObject.AddComponent<Button>();
            bagButton.targetGraphic = bagChip;
            var bagColors = bagButton.colors;
            bagColors.normalColor = Color.white;
            bagColors.highlightedColor = new Color(1.25f, 1.2f, 1.1f, 1f);
            bagColors.pressedColor = new Color(0.8f, 0.76f, 0.7f, 1f);
            bagColors.selectedColor = bagColors.highlightedColor;
            bagColors.fadeDuration = 0.08f;
            bagButton.colors = bagColors;
            bagButton.onClick.AddListener(ToggleBackpack);

            var iconGo = new GameObject("Backpack icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 0;
            iconGo.transform.SetParent(bagChip.transform, false);
            var ir = (RectTransform)iconGo.transform;
            ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = new Vector2(-130, 0);
            ir.sizeDelta = new Vector2(38, 38);
            hudBackpackIconImage = iconGo.GetComponent<Image>();
            hudBackpackIconImage.raycastTarget = false;
            hudBackpackIconImage.color = Color.white;
            hudBackpack = MakeText(bagChip.transform, "Backpack label", "", 20, Paper, false, TextAlignmentOptions.MidlineLeft, new Vector2(18, 0), new Vector2(240, 36));
            hudBackpackIcon = MakeText(bagChip.transform, "Backpack count", "×0", 24, Gold, true, TextAlignmentOptions.MidlineRight, new Vector2(118, 0), new Vector2(70, 36));
        }

        private void BuildPromptAndToast(RectTransform cv)
        {
            var prompt = MakeBookPanel(cv, "WM Prompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 104), new Vector2(820, 54), false);
            promptRoot = prompt.gameObject;
            promptLabel = MakeText(prompt.transform, "Prompt label", "", 21, Paper, false, TextAlignmentOptions.Center, Vector2.zero, new Vector2(780, 40));
            promptRoot.SetActive(false);

            toastBack = MakePanel(cv, "WM Toast", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(900, 46), new Color(0.05f, 0.04f, 0.035f, 0.8f), false);
            toastRoot = toastBack.gameObject;
            toastLabel = MakeText(toastBack.transform, "Toast label", "", 21, Gold, true, TextAlignmentOptions.Center, Vector2.zero, new Vector2(860, 36));
            toastRoot.SetActive(false);
        }

        private void BuildInspectPanel(RectTransform cv)
        {
            var root = MakePanel(cv, "WM Inspect", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.74f), false);
            Stretch(root.rectTransform);
            inspectPanel = root.gameObject;
            var frame = MakeBookPanel(root.transform, "Inspect Frame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 560), false);

            inspectName = MakeText(frame.transform, "Shard name", "", 31, Gold, true, TextAlignmentOptions.MidlineLeft, new Vector2(-176, 234), new Vector2(560, 46));
            inspectSub = MakeText(frame.transform, "Shard subtitle", "", 17, new Color(0.74f, 0.82f, 0.86f), false, TextAlignmentOptions.MidlineLeft, new Vector2(-160, 198), new Vector2(600, 28));

            var stage = new GameObject("Inspect View", typeof(RectTransform), typeof(RawImage));
            stage.layer = 0;
            stage.transform.SetParent(frame.transform, false);
            var sr = (RectTransform)stage.transform;
            sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(-240, -30);
            sr.sizeDelta = new Vector2(420, 420);
            inspectImage = stage.GetComponent<RawImage>();
            inspectImage.raycastTarget = false;
            inspectImage.color = Color.white;

            var well = MakePanel(frame.transform, "Well caption", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240, -256), new Vector2(420, 26), new Color(0, 0, 0, 0), false);
            MakeText(well.transform, "Well hint", WorldMergePurifyConfig.Pick("拖动旋转  ·  滚轮缩放  ·  查看正背面细节", "Drag to rotate  ·  Scroll to zoom  ·  View front and back"), 15, Muted, false, TextAlignmentOptions.Center, Vector2.zero, new Vector2(420, 26));

            MakeText(frame.transform, "Memory caption", WorldMergePurifyConfig.Pick("一段被污染夺走的记忆", "A memory taken by the corruption"), 16, Brass, false, TextAlignmentOptions.MidlineLeft, new Vector2(238, 178), new Vector2(430, 24));
            inspectMemory = MakeText(frame.transform, "Memory line", "", 22, Paper, false, TextAlignmentOptions.TopLeft, new Vector2(238, 108), new Vector2(430, 114));
            inspectHint = MakeText(frame.transform, "Inspect hint", "", 16, Muted, false, TextAlignmentOptions.TopLeft, new Vector2(238, -46), new Vector2(430, 78));

            MakeButton(frame.transform, "Collect", WorldMergePurifyConfig.Pick("收进记忆背包  F", "Store in backpack  F"), new Vector2(122, -176), new Vector2(222, 50),
                new Color(0.72f, 0.56f, 0.32f, 1f), new Color(0.86f, 0.7f, 0.44f, 1f), Ink, true, CollectInspect);
            MakeButton(frame.transform, "Cancel", WorldMergePurifyConfig.Pick("取消  Esc", "Cancel  Esc"), new Vector2(356, -176), new Vector2(222, 50),
                new Color(0.2f, 0.17f, 0.14f, 1f), new Color(0.3f, 0.25f, 0.19f, 1f), Paper, false, () => CloseInspect());

            inspectPanel.SetActive(false);
        }

        private void BuildBackpackPanel(RectTransform cv)
        {
            var root = MakePanel(cv, "WM Backpack", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.74f), false);
            Stretch(root.rectTransform);
            backpackPanel = root.gameObject;
            var frame = MakeBookPanel(root.transform, "Backpack Frame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 560), false);

            MakeText(frame.transform, "Backpack title", WorldMergePurifyConfig.Pick("记忆背包", "Memory Backpack"), 31, Gold, true, TextAlignmentOptions.MidlineLeft, new Vector2(-192, 234), new Vector2(320, 44));
            backpackCount = MakeText(frame.transform, "Backpack count", "", 19, Muted, false, TextAlignmentOptions.MidlineRight, new Vector2(250, 232), new Vector2(260, 30));
            MakePanel(frame.transform, "Backpack rule", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 198), new Vector2(700, 1), new Color(0.6f, 0.48f, 0.3f, 0.5f), false);

            var rowsGo = new GameObject("Rows", typeof(RectTransform));
            rowsGo.layer = 0;
            rowsGo.transform.SetParent(frame.transform, false);
            backpackRows = (RectTransform)rowsGo.transform;
            backpackRows.anchorMin = backpackRows.anchorMax = backpackRows.pivot = new Vector2(0.5f, 0.5f);
            backpackRows.anchoredPosition = new Vector2(0, 22);
            backpackRows.sizeDelta = new Vector2(700, 320);

            MakeText(frame.transform, "Backpack hint",
                WorldMergePurifyConfig.Pick("选用后返回大厅，循菱形标记靠近书架。重复选用以取消。", "Choose a shard and follow its diamond to the shelf. Choose it again to cancel."),
                17, Muted, false, TextAlignmentOptions.Top, new Vector2(0, -180), new Vector2(700, 60));
            backpackStatus = MakeText(frame.transform, "Backpack status", "", 17, Gold, false, TextAlignmentOptions.Center, new Vector2(0, -205), new Vector2(700, 30));
            MakeButton(frame.transform, "Backpack close", WorldMergePurifyConfig.Pick("关闭  Tab", "Close  Tab"), new Vector2(0, -238), new Vector2(220, 42),
                new Color(0.2f, 0.17f, 0.14f, 1f), new Color(0.3f, 0.25f, 0.19f, 1f), Paper, false, () => CloseBackpack());

            backpackPanel.SetActive(false);
        }

        // ---------------- refresh ----------------

        private void RefreshHud()
        {
            if (!builtUi || hudValue == null) return;
            int pollution = WorldMergeProgress.Pollution;
            hudValue.text = pollution.ToString();
            Color color = pollution >= 70 ? new Color(1f, 0.48f, 0.44f) : pollution >= 30 ? new Color(1f, 0.72f, 0.4f) : new Color(0.86f, 0.94f, 0.78f);
            hudValue.color = color;
            if (hudValueBarFill)
            {
                hudValueBarFill.color = color;
                hudValueBarFill.rectTransform.sizeDelta = new Vector2(264f * Mathf.Clamp01(pollution / 100f), 0f);
            }
            if (hudBackpack)
            {
                hudBackpack.text = WorldMergePurifyConfig.Pick("记忆背包  [Tab]", "Memory Backpack  [Tab]");
                hudBackpackIcon.text = "×" + WorldMergeProgress.CollectedCount;
            }
            if (hudBackpackIconImage)
            {
                int icon = -1;
                for (int i = 0; i < config.shards.Length; i++) if (WorldMergeProgress.IsShardAvailable(i)) { icon = i; break; }
                if (icon < 0) icon = 0;
                hudBackpackIconImage.sprite = GetShardIcon(icon);
                hudBackpackIconImage.color = WorldMergeProgress.CollectedCount > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void RefreshBackpackRows()
        {
            if (!builtUi || backpackRows == null) return;
            for (int i = backpackRows.childCount - 1; i >= 0; i--) Destroy(backpackRows.GetChild(i).gameObject);
            if (backpackCount)
            {
                int available = WorldMergeProgress.CollectedCount;
                int total = config.shards.Length;
                backpackCount.text = WorldMergePurifyConfig.Pick("已收集 " + available + " / " + total, "Collected " + available + " / " + total);
            }
            if (backpackStatus) backpackStatus.text = WorldMergePurifyConfig.Pick("污染 ", "Pollution ") + WorldMergeProgress.Pollution + "  ·  " + StorySlots.Clock(StorySlots.Running) + "  ·  " + StorySlots.Describe(StorySlots.Running);
            Button firstAvailable = null;
            var indices = new List<int>();
            for (int i = 0; i < config.shards.Length; i++) indices.Add(i);
            float spacing = Mathf.Min(82f, 280f / Mathf.Max(1, indices.Count));
            for (int n = 0; n < indices.Count; n++)
            {
                int index = indices[n];
                bool selected = WorldMergeProgress.IsSelected(index);
                bool available = WorldMergeProgress.IsShardAvailable(index);
                bool used = WorldMergeProgress.IsUsed(index);
                float y = 100f - n * spacing;
                var row = MakePanel(backpackRows, "Row " + index, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(690, 68),
                    selected ? new Color(0.27f, 0.21f, 0.12f, 0.98f) : new Color(0.15f, 0.13f, 0.11f, 0.97f), true);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.interactable = available;
                if (available && (firstAvailable == null || selected)) firstAvailable = button;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.22f, 1.16f, 1.05f, 1f);
                colors.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
                colors.selectedColor = colors.highlightedColor;
                colors.fadeDuration = 0.08f;
                button.colors = colors;
                int captured = index;
                button.onClick.AddListener(() => OnBackpackRowClicked(captured));

                if (selected)
                    MakePanel(row.transform, "Selected bar", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(4, 56), Gold, false);

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.layer = 0;
                iconGo.transform.SetParent(row.transform, false);
                var ir = (RectTransform)iconGo.transform;
                ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = new Vector2(-300, 0);
                ir.sizeDelta = new Vector2(52, 52);
                var iconImage = iconGo.GetComponent<Image>();
                iconImage.sprite = GetShardIcon(index);
                iconImage.raycastTarget = false;

                MakeText(row.transform, "Name", config.ShardName(index), 23, Paper, true, TextAlignmentOptions.MidlineLeft, new Vector2(-90, 11), new Vector2(360, 32));
                MakeText(row.transform, "Sub", WorldMergePurifyConfig.Pick("对应：", "For: ") + config.ShelfName(config.ShelfIndexForShard(index)), 15, Muted, false, TextAlignmentOptions.MidlineLeft, new Vector2(-90, -17), new Vector2(380, 24));
                MakeText(row.transform, "State", selected ? WorldMergePurifyConfig.Pick("已选", "Selected") : used ? WorldMergePurifyConfig.Pick("已归位", "Restored") : available ? WorldMergePurifyConfig.Pick("选用并定位", "Select") : WorldMergePurifyConfig.Pick("未发现", "Undiscovered"), 20,
                    selected ? Gold : Muted, selected, TextAlignmentOptions.Center, new Vector2(272, 0), new Vector2(120, 36));
            }
            if (backpackOpen && firstAvailable && UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(firstAvailable.gameObject);
        }

        private void OnBackpackRowClicked(int index)
        {
            if (!WorldMergeProgress.IsShardAvailable(index)) return;
            WorldMergeProgress.Select(WorldMergeProgress.IsSelected(index) ? -1 : index);
            CloseBackpack();
        }

        private void UpdateSelectedShelfCue()
        {
            if (!selectedShelfCue) return;
            int shard = WorldMergeProgress.Selected;
            int shelf = shard >= 0 && WorldMergeProgress.IsShardAvailable(shard) ? config.ShelfIndexForShard(shard) : -1;
            bool visible = CanInteract && shelf >= 0 && !WorldMergeProgress.IsShelfPurified(shelf) && !campaign.FieldStationReachable;
            selectedShelfCue.gameObject.SetActive(visible);
            if (!visible) return;
            var definition = config.shelves[shelf];
            Vector3 location = new Vector3(definition.x, 2.85f, definition.z);
            Vector3 point = view.WorldToViewportPoint(location);
            bool onScreen = point.z > 0 && point.x > .13f && point.x < .87f && point.y > .16f && point.y < .86f;
            bool clear = onScreen && ClearSight(view.transform.position, location, Vector3.Distance(view.transform.position, location));
            string cue = "◇";
            if (!clear)
            {
                Vector3 direction = Vector3.ProjectOnPlane(location - view.transform.position, Vector3.up);
                float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(view.transform.forward, Vector3.up), direction, Vector3.up);
                cue = turn < -18f ? "← ◇" : turn > 18f ? "◇ →" : "↑ ◇";
                point = new Vector3(turn < -18f ? .15f : turn > 18f ? .85f : .5f, .72f, 0);
            }
            selectedShelfCue.rectTransform.anchorMin = selectedShelfCue.rectTransform.anchorMax = new Vector2(point.x, point.y);
            selectedShelfCue.rectTransform.anchoredPosition = Vector2.zero;
            selectedShelfCue.text = cue + "  " + config.ShelfName(shelf);
        }

        // ---------------- helpers ----------------

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static TMP_FontAsset ChooseFont(string style) => ArcaneArchive.Core.LibraryFonts.Create();

        private Image MakePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private Image MakeBookPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, bool raycast)
        {
            var image = MakePanel(parent, name, anchorMin, anchorMax, pivot, pos, size, BookPanelStyle.Surface, raycast);
            BookPanelStyle.Attach(image.transform, BookPanelSize.Medium);
            return image;
        }

        private TMP_Text MakeText(Transform parent, string name, string value, float size, Color color, bool bold, TextAlignmentOptions align, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = bold ? uiBold : uiFont;
            text.text = value ?? "";
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.extraPadding = true;
            return text;
        }

        private Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color normal, Color highlighted, Color textColor, bool bold, System.Action click)
        {
            var image = MakePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, normal, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.selectedColor = highlighted;
            colors.pressedColor = highlighted * 0.85f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (click != null) button.onClick.AddListener(() => click());
            var text = MakeText(image.transform, "Label", label, 20, textColor, bold, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(18, 8));
            return button;
        }

        private Sprite GetShardIcon(int index)
        {
            if (index < 0 || index >= shardIcons.Length || index >= config.shards.Length) index = 0;
            if (shardIcons[index] != null) return shardIcons[index];
            Color color = WorldMergePurifyConfig.ParseColor(config.shards[index].color, new Color(0.72f, 0.9f, 1f));
            const int S = 64;
            var tex = Own(new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp });
            var pixels = new Color[S * S];
            Color light = Color.Lerp(color, Color.white, 0.55f);
            Color dark = new Color(color.r * 0.62f, color.g * 0.62f, color.b * 0.62f, 1f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / (S * 0.5f) - 1f;
                    float v = (y + 0.5f) / (S * 0.5f) - 1f;
                    float d = Mathf.Abs(u) * 1.8f + Mathf.Abs(v);
                    Color c = new Color(0, 0, 0, 0);
                    if (index == 0 ? Mathf.Max(Mathf.Abs(u)*1.15f, Mathf.Abs(v)) < .82f : index == 1 ? (new Vector2(u+.42f,v+.12f).sqrMagnitude < .10f || new Vector2(u,v-.20f).sqrMagnitude < .16f || new Vector2(u-.42f,v+.06f).sqrMagnitude < .10f) : (Mathf.Abs(v - (.32f - Mathf.Abs(u)*.52f)) < .13f && Mathf.Abs(u)<.86f) || (Mathf.Abs(v+.48f)<.12f && Mathf.Abs(u)<.78f))
                    {
                        float facet = Mathf.Clamp01(0.5f + (u * 0.9f - v * 0.5f) * 0.55f);
                        c = Color.Lerp(dark, light, facet);
                        if (d > 0.80f) c = Color.Lerp(c, Color.Lerp(color, Color.white, 0.75f), Mathf.Clamp01((d - 0.80f) / 0.12f));
                        if (d < 0.8f)
                        {
                            float band = Mathf.Abs(Mathf.Sin(v * 11f + u * 2.6f));
                            if (band > 0.9f) c = Color.Lerp(c, Color.white, 0.75f);
                            float centerLine = Mathf.Abs(u);
                            if (centerLine < 0.035f) c = Color.Lerp(c, Color.white, 0.4f);
                        }
                        c.a = 1f;
                    }
                    pixels[y * S + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Own(Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f));
            shardIcons[index] = sprite;
            return sprite;
        }

        // ---------------- inspect 3D stage ----------------

        private void EnsureInspectStage()
        {
            if (inspectStage) return;
            inspectTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32) { name = "WM Inspect RT", antiAliasing = 1, filterMode = FilterMode.Bilinear };
            inspectStage = new GameObject("WM Inspect Stage");
            inspectStage.layer = 0;
            inspectStage.transform.SetParent(transform, false);
            inspectStage.transform.position = new Vector3(30f, -320f, 0f);
            inspectStage.transform.rotation = Quaternion.identity;

            inspectModel = new GameObject("Inspect Model").transform;
            inspectModel.SetParent(inspectStage.transform, false);
            inspectModel.localPosition = Vector3.zero;
            inspectModel.localRotation = Quaternion.identity;

            inspectCoreMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/MemoryShard")));
            inspectCoreMaterial.SetFloat("_Glow", 1.25f);
            inspectCoreMaterial.SetFloat("_Pulse", 0.2f);
            inspectOutlineMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ShardOutline")));
            inspectOutlineMaterial.SetFloat("_Pulse", 0.25f);
            inspectHaloMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ShardRune")));
            inspectHaloMaterial.SetFloat("_Alpha", 0.75f);

            artifactBodies = new Mesh[config.shards.Length];
            artifactDetails = new Mesh[config.shards.Length];
            for (int index = 0; index < artifactBodies.Length; index++)
            {
                artifactBodies[index] = Own(MemoryArtifactGeometry.Body(index));
                artifactDetails[index] = Own(MemoryArtifactGeometry.Reverse(index));
            }
            var core = MakeRendererChild(inspectModel, "Inspect artifact", artifactBodies[0], inspectCoreMaterial, Vector3.one);
            core.gameObject.layer = InspectLayer;
            inspectBodyFilter = core.GetComponent<MeshFilter>();
            var outline = MakeRendererChild(inspectModel, "Inspect Contour", artifactBodies[0], inspectOutlineMaterial, Vector3.one * 1.04f);
            outline.gameObject.layer = InspectLayer;
            inspectOutlineFilter = outline.GetComponent<MeshFilter>();
            var detailMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail")));
            var detail = MakeRendererChild(inspectModel, "Inspect reverse detail", artifactDetails[0], detailMaterial, Vector3.one);
            detail.gameObject.layer = InspectLayer;
            inspectDetailFilter = detail.GetComponent<MeshFilter>();
            var haloBuilder = new WorldMergeMeshBuilder();
            haloBuilder.Quad(Vector3.zero, 1.5f, 1.5f, Color.white);
            Mesh haloMesh = Own(haloBuilder.Build("Inspect Halo"));
            var halo = MakeRendererChild(inspectModel, "Inspect Halo", haloMesh, inspectHaloMaterial, Vector3.one);
            halo.gameObject.layer = InspectLayer;
            halo.localPosition = new Vector3(0, 0, -0.05f);

            var camGo = new GameObject("WM Inspect Camera");
            camGo.layer = 0;
            camGo.transform.SetParent(inspectStage.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -InspectDistance);
            camGo.transform.localRotation = Quaternion.identity;
            inspectCam = camGo.AddComponent<Camera>();
            inspectCam.clearFlags = CameraClearFlags.SolidColor;
            inspectCam.backgroundColor = new Color(0.03f, 0.037f, 0.07f, 1f);
            inspectCam.cullingMask = 1 << InspectLayer;
            inspectCam.depth = -5;
            inspectCam.fieldOfView = 32f;
            inspectCam.nearClipPlane = 0.05f;
            inspectCam.farClipPlane = 20f;
            inspectCam.allowHDR = false;
            inspectCam.allowMSAA = false;
            inspectCam.targetTexture = inspectTexture;
            inspectCam.enabled = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            if (inspectImage) inspectImage.texture = inspectTexture;
        }

        private void ApplyInspectVisuals()
        {
            if (inspectIndex < 0) return;
            Color color = WorldMergePurifyConfig.ParseColor(config.shards[inspectIndex].color, new Color(0.72f, 0.9f, 1f));
            if (inspectCoreMaterial)
            {
                inspectCoreMaterial.SetColor("_Color", color);
                inspectCoreMaterial.SetColor("_RimColor", Color.Lerp(color, Color.white, 0.7f));
            }
            if (inspectOutlineMaterial) inspectOutlineMaterial.SetColor("_Color", Color.Lerp(color, Color.white, 0.45f));
            if (inspectHaloMaterial) inspectHaloMaterial.SetColor("_Color", Color.Lerp(color, Color.white, 0.35f));
            if (inspectBodyFilter) inspectBodyFilter.sharedMesh = artifactBodies[inspectIndex];
            if (inspectOutlineFilter) inspectOutlineFilter.sharedMesh = artifactBodies[inspectIndex];
            if (inspectDetailFilter) inspectDetailFilter.sharedMesh = artifactDetails[inspectIndex];
        }

        private void DisposeInspectStage()
        {
            if (inspectCam) inspectCam.targetTexture = null;
            if (inspectStage) Destroy(inspectStage);
            inspectStage = null;
            inspectCam = null;
            inspectModel = null;
        }
    }
}
