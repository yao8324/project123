using static ArcaneArchive.Core.LibraryLanguage;
using System;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private enum DesktopWindow { None, Files, RiftFolder }
        private enum DesktopItem { None, Files, RiftFolder, RiftGame }

        private DesktopWindow desktopWindow;
        private DesktopWindow minimizedWindow;
        private DesktopItem selectedDesktopItem;
        private DesktopItem lastDesktopClick;
        private float lastDesktopClickTime = -1;
        private bool desktopOpen;
        private Texture2D wallpaper;

        private static readonly Color DesktopNavy = new Color32(16, 45, 59, 255);
        private static readonly Color DesktopTeal = new Color32(32, 107, 112, 255);
        private static readonly Color DesktopCloud = new Color32(237, 244, 243, 255);
        private static readonly Color DesktopSelected = new Color32(199, 230, 221, 255);

        private void ShowComputer()
        {
            desktopOpen = true;
            desktopWindow = minimizedWindow = DesktopWindow.None;
            selectedDesktopItem = lastDesktopClick = DesktopItem.None;
            DrawDesktop();
        }

        private void DrawDesktop()
        {
            OpenPanel(new Vector2(1050, 590));
            card.GetComponent<Image>().color = DesktopNavy;
            var background = Area(card, "Wallpaper", Vector2.zero, card.sizeDelta).gameObject.AddComponent<RawImage>();
            if (!wallpaper) wallpaper = CreateWallpaper();
            background.texture = wallpaper;
            background.raycastTarget = false;

            DesktopIcon(card, L("档案文件", "Archive"), new Vector2(-419, 191), new Vector2(142, 82), DesktopItem.Files, true);
            if (desktopWindow == DesktopWindow.None)
                LeftDesktopText(card, "Open archive hint", L("双击「档案文件」查找《裂隙守望》", "Double-click Archive to find Riftwatch."),
                    new Vector2(-303, 129), new Vector2(366, 34), DesktopCloud);
            var dock = Panel(card, "Taskbar", new Vector2(0, -270), new Vector2(1050, 50), DesktopNavy);
            DesktopButton(dock, L("档案文件", "Archive"), new Vector2(-410, 0), new Vector2(134, 36), DesktopTeal, Color.white, ToggleFiles).name = "ArchiveTaskbar";
            DesktopButton(dock, L("离开电脑", "Leave PC"), new Vector2(405, 0), new Vector2(136, 36), DesktopTeal, Color.white, CloseCard);
            if (seated)
                DesktopButton(dock, L("起身", "Get up"), new Vector2(274, 0), new Vector2(96, 36), DesktopTeal, Color.white, StandUp);
            Text(dock, "System time", DateTime.Now.ToString("HH:mm"), new Vector2(495, 0), new Vector2(48, 34), 15, DesktopCloud);
            if (desktopWindow != DesktopWindow.None) DrawFileWindow();
        }

        private void DrawFileWindow()
        {
            var frame = Panel(card, "File window", new Vector2(59, 20), new Vector2(802, 439), DesktopCloud);
            var bar = Panel(frame, "Title bar", new Vector2(0, 200), new Vector2(802, 39), DesktopNavy);
            LeftDesktopText(bar, "Title", L("档案浏览器", "File Explorer"), new Vector2(-260, 0), new Vector2(246, 32), Color.white);
            DesktopButton(bar, "—", new Vector2(327, 0), new Vector2(42, 31), DesktopTeal, Color.white, MinimizeFiles);
            DesktopButton(bar, "×", new Vector2(374, 0), new Vector2(42, 31), DesktopTeal, Color.white, CloseFiles);

            var location = Panel(frame, "Location bar", new Vector2(0, 154), new Vector2(780, 40), Color.white);
            DesktopButton(location, "←", new Vector2(-349, 0), new Vector2(59, 30), DesktopCloud, DesktopNavy, OpenFiles);
            string path = desktopWindow == DesktopWindow.RiftFolder ? L("档案文件  /  剧情档案  /  裂隙守望", "Archive  /  Stories  /  Riftwatch") : L("档案文件  /  剧情档案", "Archive  /  Stories");
            LeftDesktopText(location, "Location", path, new Vector2(-26, 0), new Vector2(555, 34), DesktopNavy);

            var side = Panel(frame, "Navigation", new Vector2(-308, -17), new Vector2(160, 292), new Color32(219, 233, 232, 255));
            DesktopButton(side, L("剧情档案", "Stories"), new Vector2(0, 104), new Vector2(139, 38), DesktopSelected, DesktopNavy, OpenFiles);
            var list = Panel(frame, "File list", new Vector2(88, -15), new Vector2(608, 289), Color.white);
            LeftDesktopText(list, "File headings", L("名称                                           类型", "Name                                     Type"),
                new Vector2(-4, 121), new Vector2(563, 32), DesktopNavy);

            if (desktopWindow == DesktopWindow.Files)
                DesktopIcon(list, L("裂隙守望                                    文件夹", "Riftwatch                                Folder"), new Vector2(0, 72),
                    new Vector2(564, 54), DesktopItem.RiftFolder, false);
            else
                DesktopIcon(list, L("裂隙守望                                    游戏档案", "Riftwatch                                Game"), new Vector2(0, 72),
                    new Vector2(564, 54), DesktopItem.RiftGame, false);

            var foot = Panel(frame, "Status bar", new Vector2(0, -192), new Vector2(780, 42), new Color32(219, 233, 232, 255));
            LeftDesktopText(foot, "Selection information", selectedDesktopItem == DesktopItem.None
                ? L("双击列表项打开", "Double-click an item to open it.") : L("按 Enter 打开选中的项目", "Press Enter to open the selection."),
                new Vector2(-176, 0), new Vector2(398, 33), DesktopNavy);
            if (selectedDesktopItem == DesktopItem.RiftFolder)
                DesktopButton(foot, L("打开文件夹", "Open folder"), new Vector2(267, 0), new Vector2(194, 33), DesktopTeal, Color.white, OpenRiftFolder);
            if (selectedDesktopItem == DesktopItem.RiftGame)
                DesktopButton(foot, L("打开《裂隙守望》", "Open Riftwatch"), new Vector2(267, 0), new Vector2(194, 33), DesktopTeal, Color.white, MemoryLibraryFlow.EnterRiftwatch);
        }

        private void DesktopIcon(RectTransform root, string label, Vector2 position, Vector2 bounds, DesktopItem item, bool onWallpaper)
        {
            bool selected = selectedDesktopItem == item;
            var button = Panel(root, item.ToString(), position, bounds,
                selected ? DesktopSelected : onWallpaper ? new Color32(11, 54, 65, 190) : DesktopCloud);
            var icon = Panel(button, "Icon", new Vector2(onWallpaper ? 0 : -246, onWallpaper ? 17 : -2),
                new Vector2(32, 22), item == DesktopItem.RiftGame ? DesktopTeal : new Color32(232, 175, 87, 255));
            if (item != DesktopItem.RiftGame)
                Panel(icon, "Folder tab", new Vector2(-7, 12), new Vector2(15, 6), new Color32(243, 191, 103, 255));
            var text = Text(button, "Label", label, new Vector2(onWallpaper ? 0 : 24, onWallpaper ? -20 : 0),
                new Vector2(onWallpaper ? 127 : 480, 35), 17, onWallpaper && !selected ? Color.white : DesktopNavy);
            if (!onWallpaper) text.alignment = TextAlignmentOptions.MidlineLeft;

            var control = button.gameObject.AddComponent<Button>();
            control.targetGraphic = button.GetComponent<Image>();
            control.onClick.AddListener(() => SelectDesktopItem(item));
        }

        private void SelectDesktopItem(DesktopItem item)
        {
            if (lastDesktopClick == item && Time.unscaledTime - lastDesktopClickTime < .48f)
            {
                OpenDesktopItem(item);
                return;
            }
            selectedDesktopItem = lastDesktopClick = item;
            lastDesktopClickTime = Time.unscaledTime;
            DrawDesktop();
        }

        private void OpenDesktopItem(DesktopItem item)
        {
            switch (item)
            {
                case DesktopItem.Files: OpenFiles(); break;
                case DesktopItem.RiftFolder: OpenRiftFolder(); break;
                case DesktopItem.RiftGame: MemoryLibraryFlow.EnterRiftwatch(); break;
            }
        }

        private void OpenFiles() => SetDesktopWindow(DesktopWindow.Files);
        private void OpenRiftFolder() => SetDesktopWindow(DesktopWindow.RiftFolder);

        private void SetDesktopWindow(DesktopWindow window)
        {
            desktopWindow = window;
            selectedDesktopItem = lastDesktopClick = DesktopItem.None;
            DrawDesktop();
        }

        private void MinimizeFiles()
        {
            minimizedWindow = desktopWindow;
            SetDesktopWindow(DesktopWindow.None);
        }

        private void CloseFiles()
        {
            minimizedWindow = DesktopWindow.None;
            SetDesktopWindow(DesktopWindow.None);
        }

        private void ToggleFiles()
        {
            if (desktopWindow != DesktopWindow.None) MinimizeFiles();
            else SetDesktopWindow(minimizedWindow != DesktopWindow.None ? minimizedWindow : DesktopWindow.Files);
        }

        private void UpdateDesktopKeys()
        {
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true) OpenDesktopItem(selectedDesktopItem);
            else if (Keyboard.current?.backspaceKey.wasPressedThisFrame == true && desktopWindow == DesktopWindow.RiftFolder) OpenFiles();
        }

        private void LeftDesktopText(RectTransform parent, string name, string value, Vector2 pos, Vector2 size, Color color)
        {
            Text(parent, name, value, pos, size, 18, color).alignment = TextAlignmentOptions.MidlineLeft;
        }

        private Button DesktopButton(RectTransform parent, string label, Vector2 pos, Vector2 size, Color surface, Color text, Action click)
        {
            var rect = Panel(parent, label, pos, size, surface);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => click());
            Text(rect, "Label", label, Vector2.zero, size, 16, text);
            return button;
        }

        private void ApplyMonitorWallpaper()
        {
            wallpaper = CreateWallpaper();
            var surface = new MaterialPropertyBlock();
            surface.SetTexture("_BaseMap", wallpaper);
            surface.SetColor("_BaseColor", Color.white);
            surface.SetTexture("_EmissionMap", wallpaper);
            surface.SetColor("_EmissionColor", Color.white * .45f);
            surface.SetFloat("_Smoothness", .03f);
            computerScreen.SetPropertyBlock(surface);
        }

        private static Texture2D CreateWallpaper()
        {
            const int width = 360, height = 202;
            var background = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Cloud Library desktop wallpaper" };
            var pixels = new Color32[width * height];
            var dark = new Color32(13, 46, 65, 255);
            var sea = new Color32(40, 112, 117, 255);
            var mist = new Color32(112, 154, 139, 255);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float ridge = .36f + .14f * Mathf.Sin(u * 5.4f - .8f) + u * .15f;
                    Color value = Color.Lerp(dark, sea, .20f + u * .56f);
                    if (v < ridge) value = Color.Lerp(sea, mist, Mathf.Clamp01((ridge - v) * 3.7f));
                    if (Mathf.Abs(v - ridge) < .004f) value = Color.Lerp(value, mist, .65f);
                    if (v < ridge - .09f) value = Color.Lerp(value, dark, .37f);
                    pixels[y * width + x] = value;
                }
            background.SetPixels32(pixels);
            background.Apply(false, true);
            return background;
        }
    }
}

