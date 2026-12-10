using System;
using System.Collections.Generic;
using System.IO;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen : MonoBehaviour
    {
        public enum Mode { Menu, Visitor, Bedroom }

        [SerializeField] private Mode mode;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera view;
        [SerializeField] private TMP_FontAsset bakedFont;
        [SerializeField] private Transform[] shelfSlots;
        [SerializeField] private GameObject bookPrefab;
        [SerializeField] private MeshRenderer computerScreen;
        [SerializeField] private Transform roomReturn;
        [SerializeField] private TextAsset[] sampleBooks;

        private static readonly Color Ink = new Color32(15, 34, 52, 255);
        private static readonly Color Accent = new Color32(36, 92, 112, 255);
        private static readonly Color Paper = new Color32(241, 244, 236, 255);
        private static readonly Color Gold = new Color32(250, 212, 134, 255);
        private static TMP_FontAsset systemFont;
        private readonly Dictionary<Collider, int> bookTargets = new();
        private readonly List<GameObject> bookObjects = new();
        private VisitorBook[] books = Array.Empty<VisitorBook>();
        private VisitorCatalogue catalogue;
        private RectTransform canvas;
        private RectTransform card;
        private GameObject reticle;
        private TMP_Text prompt;
        private TMP_FontAsset font;
        private MeshRenderer highlighted;
        private int highlightedBook = -1;
        private bool modal;
        private string importNotice;
        private string importDetails;
        private const int PageCharacters = 1800;

        private void Start()
        {
            font = ChooseFont();
            var root = new GameObject("Memory Library UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = (RectTransform)root.transform;
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var eventSystem = new GameObject("Memory Library Event System", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            prompt = Text(canvas, "Interaction", "", new Vector2(0, -240), new Vector2(920, 50), 23, Color.white);
            prompt.enableAutoSizing = true;
            prompt.fontSizeMin = 16;
            prompt.fontSizeMax = 23;
            prompt.overflowMode = TextOverflowModes.Ellipsis;
            var plate = Panel(canvas, "Prompt strip", new Vector2(0, -240), new Vector2(925, 48), new Color32(15, 34, 52, 218));
            plate.SetSiblingIndex(prompt.transform.GetSiblingIndex());
            prompt.text = "";
            plate.gameObject.SetActive(false);
            prompt.transform.SetParent(plate, false);
            prompt.rectTransform.anchoredPosition = Vector2.zero;
            reticle = Text(canvas, "Reticle", "·", Vector2.zero, new Vector2(30, 34), 32, Color.white).gameObject;

            switch (mode)
            {
                case Mode.Menu:
                    OpenCard("云端记忆图书馆", "选择体验");
                    Button(card, "参观图书馆", new Vector2(0, 55), new Vector2(490, 62), () => Load(MemoryLibraryFlow.Visitor));
                    Button(card, "进入主角房间", new Vector2(0, -30), new Vector2(490, 62), () => Load(MemoryLibraryFlow.Bedroom));
                    Text(card, "Summary", "参观馆藏，或通过房间里的电脑进入《裂隙守望》。",
                        new Vector2(0, -127), new Vector2(705, 55), 22, Paper);
                    break;
                case Mode.Visitor:
                    catalogue = new VisitorCatalogue(Path.Combine(Application.persistentDataPath, "MemoryLibrary"));
                    ShowVisitMenu();
                    break;
                case Mode.Bedroom:
                    ApplyMonitorWallpaper();
                    if (MemoryLibraryFlow.ConsumeBedroomReturn())
                    {
                        var screen = computerScreen.bounds.center;
                        screen.y = roomReturn.position.y;
                        player.TryReturnToSpawn(roomReturn.position, Quaternion.LookRotation(screen - roomReturn.position));
                    }
                    break;
            }
        }

        private TMP_FontAsset ChooseFont()
        {
            if (systemFont) return systemFont;
            foreach (var candidate in new[] { "Microsoft YaHei", "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC" })
            {
                systemFont = TMP_FontAsset.CreateFontAsset(candidate, "Regular", 50);
                if (systemFont && systemFont.HasCharacter('馆', false, true)) return systemFont;
                if (systemFont) Destroy(systemFont);
                systemFont = null;
            }
            return bakedFont;
        }

        private void Update()
        {
            if (handlingBook || seatMoving || !player || !player.Bindings || player.Bindings.SuppressInputThisFrame) return;
            if (player.Bindings.MenuAction.WasPressedThisFrame())
            {
                if (readingIndex >= 0) StartCoroutine(PutBookBack());
                else if (modal) CloseCard();
                else if (seated) StandUp();
                else if (mode == Mode.Visitor) ShowVisitMenu();
                else ShowRoomMenu();
                return;
            }
            if (modal)
            {
                if (desktopOpen) UpdateDesktopKeys();
                return;
            }

            string interactKey = player.Bindings.Display("Interact");
            string menuKey = player.Bindings.Display("Menu");
            var ray = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            bool canSee = Physics.Raycast(ray, out var hit, 3.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool interact = player.Bindings.InteractAction.WasPressedThisFrame();
            if (mode == Mode.Visitor)
            {
                if (Keyboard.current?.fKey.wasPressedThisFrame == true && books.Length > 0)
                {
                    ShowSearch();
                    return;
                }
                if (canSee && bookTargets.TryGetValue(hit.collider, out int book))
                {
                    SetPrompt($"{books[book].title}   ·   [{interactKey}] 拿起阅读");
                    if (interact) StartCoroutine(TakeBook(book));
                }
                else
                {
                    string hint = highlightedBook >= 0 ? $"前往书架，查看高亮书籍：{books[highlightedBook].title}" :
                        $"走近书架并对准一本书   ·   [F] 检索   ·   [{menuKey}] 馆藏菜单";
                    SetPrompt(books.Length > 0 ? hint : $"[{menuKey}] 载入馆藏");
                }
            }
            else UpdateBedroom(interact, interactKey, canSee ? hit.collider : null);
        }

        private void ShowVisitMenu()
        {
            OpenCard("参观图书馆", "选择馆藏来源");
            Button(card, "选择本地 TXT / Markdown", new Vector2(0, 105), new Vector2(475, 48), ChooseFiles);
            Button(card, "载入示例馆藏", new Vector2(0, 47), new Vector2(475, 48), LoadSamples);
            if (catalogue.HasSavedCatalogue)
                Button(card, "打开上次的本地馆藏", new Vector2(0, -11), new Vector2(475, 48), LoadSaved);
            Text(card, "Import status", importNotice ?? "选择本地文本或示例，载入后前往书架阅读。",
                new Vector2(0, -66), new Vector2(745, 46), 20, Paper);
            if (!string.IsNullOrEmpty(importDetails))
                ScrollingText(card, "Import details", importDetails, new Vector2(0, -141),
                    new Vector2(745, 98), new Color32(23, 52, 71, 255), Paper, 18);
            if (books.Length > 0)
                Button(card, "继续参观", new Vector2(140, -221), new Vector2(205, 43), CloseCard);
            Button(card, "返回主菜单", new Vector2(-140, -221), new Vector2(205, 43), () => Load(MemoryLibraryFlow.Menu));
        }

        private void ChooseFiles()
        {
            string[] paths;
            try { paths = ForbiddenBookFilePicker.SelectVisitorFiles(); }
            catch (Exception e) when (e is IOException || e is PlatformNotSupportedException)
            {
                ShowImportFeedback("无法选择本地文件。", e.Message);
                return;
            }
            ImportFiles(paths);
        }

        internal void ImportFiles(IReadOnlyList<string> paths)
        {
            if (paths.Count == 0)
            {
                ShowImportFeedback("已取消选择。可以重新选择文件或载入示例馆藏。");
                return;
            }

            VisitorBook[] imported;
            string details;
            try { imported = catalogue.ImportFiles(paths, shelfSlots.Length, out details); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                ShowImportFeedback("本地馆藏保存失败。请重试或载入示例馆藏。");
                return;
            }

            if (imported.Length > 0) SetBooks(imported);
            int skipped = paths.Count - imported.Length;
            string notice = skipped == 0
                ? $"已载入 {imported.Length} 本书。点击「继续参观」前往书架。"
                : $"已载入 {imported.Length} 本书，{skipped} 份文件未载入。";
            ShowImportFeedback(notice, details);
        }

        private void ShowImportFeedback(string notice, string details = null)
        {
            importNotice = notice;
            importDetails = details;
            ShowVisitMenu();
        }

        private void LoadSamples()
        {
            var sample = Array.ConvertAll(sampleBooks, asset => new VisitorBook { title = asset.name, text = asset.text });
            SetBooks(sample);
            ShowImportFeedback($"已载入 {sample.Length} 本示例书籍。点击「继续参观」前往书架。");
        }

        private void LoadSaved()
        {
            try
            {
                var saved = catalogue.LoadSaved(shelfSlots.Length);
                if (saved.Length == 0)
                {
                    ShowImportFeedback("上次的馆藏没有书籍。请重新选择文件或载入示例馆藏。");
                    return;
                }
                SetBooks(saved);
                ShowImportFeedback($"已重新打开 {saved.Length} 本书。点击「继续参观」前往书架。");
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                e is ArgumentException || e is UnauthorizedAccessException)
            {
                ShowImportFeedback("上次的馆藏无法读取。请重新选择文件或载入示例馆藏。");
            }
        }

        private void SetBooks(VisitorBook[] newBooks)
        {
            foreach (var item in bookObjects)
            {
                item.SetActive(false);
                Destroy(item);
            }
            bookObjects.Clear();
            bookTargets.Clear();
            highlighted = null;
            highlightedBook = -1;
            books = newBooks;
            for (int i = 0; i < books.Length; i++)
            {
                var slot = shelfSlots[i];
                var item = Instantiate(bookPrefab, slot.position, slot.rotation);
                item.name = $"馆藏 {i + 1:00}";
                bookObjects.Add(item);
                bookTargets.Add(item.GetComponent<Collider>(), i);
            }
        }

        private void ReadBook(int index, int start)
        {
            var book = books[index];
            var content = book.text;
            int end = Mathf.Min(start + PageCharacters, content.Length);
            if (end < content.Length && char.IsLowSurrogate(content[end])) end--;
            OpenPanel(new Vector2(521, 525));
            card.anchoredPosition = new Vector2(-329, 18);
            Text(card, "Book title", book.title, new Vector2(0, 217), new Vector2(471, 50), 27, Paper)
                .overflowMode = TextOverflowModes.Ellipsis;
            ScrollingText(card, "Original text", content.Substring(start, end - start),
                new Vector2(0, 7), new Vector2(468, 329), Paper, Ink, 23);
            Button(card, "合上书", new Vector2(0, -220), new Vector2(138, 41), () => StartCoroutine(PutBookBack()));
            if (start > 0)
                Button(card, "上一页", new Vector2(-159, -220), new Vector2(112, 41),
                    () => TurnTo(index, PreviousPage(content, start), false));
            if (end < content.Length)
                Button(card, "下一页", new Vector2(159, -220), new Vector2(112, 41), () => TurnTo(index, end, true));
        }

        private static int PreviousPage(string content, int start)
        {
            int previous = 0;
            for (int next = 0; next < start;)
            {
                previous = next;
                next += PageCharacters;
                if (next < content.Length && char.IsLowSurrogate(content[next])) next--;
            }
            return previous;
        }

        private void ShowSearch()
        {
            OpenCard("检索馆藏", "输入书名或正文关键词，选择结果后会高亮对应书籍");
            var input = Panel(card, "Search field", new Vector2(0, 124), new Vector2(580, 49), Paper);
            var value = Text(input, "Value", "", Vector2.zero, new Vector2(548, 45), 22, Ink);
            value.alignment = TextAlignmentOptions.MidlineLeft;
            var field = input.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = input.GetComponent<Image>();
            field.textViewport = input;
            field.textComponent = value;
            field.characterLimit = 160;
            var names = new List<int>();
            int page = 0;
            var results = Area(card, "Results", new Vector2(0, -28), new Vector2(720, 240));
            void Display()
            {
                foreach (Transform child in results) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
                int end = Mathf.Min(page + 5, names.Count);
                for (int i = page; i < end; i++)
                {
                    int index = names[i];
                    Button(results, books[index].title, new Vector2(0, 92 - (i - page) * 43),
                        new Vector2(580, 37), () => HighlightBook(index));
                }
                if (names.Count == 0) Text(results, "No results", "没有找到匹配的书籍。", Vector2.zero, new Vector2(580, 45), 22, Paper);
            }
            field.onValueChanged.AddListener(query => Refresh(query));
            void Refresh(string query)
            {
                names.Clear();
                page = 0;
                var term = query.Trim();
                for (int i = 0; i < books.Length; i++)
                {
                    if (books[i].title.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        books[i].text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) names.Add(i);
                }
                Display();
            }
            Button(card, "上一组", new Vector2(-203, -220), new Vector2(130, 41), () => { if (page >= 5) { page -= 5; Display(); } });
            Button(card, "继续参观", new Vector2(0, -220), new Vector2(150, 41), CloseCard);
            Button(card, "下一组", new Vector2(203, -220), new Vector2(130, 41), () => { if (page + 5 < names.Count) { page += 5; Display(); } });
            Refresh("");
            field.ActivateInputField();
        }

        private void HighlightBook(int index)
        {
            if (highlighted) highlighted.SetPropertyBlock(null);
            highlightedBook = index;
            highlighted = bookObjects[index].GetComponent<MeshRenderer>();
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", Gold);
            properties.SetColor("_EmissionColor", Gold * .8f);
            highlighted.SetPropertyBlock(properties);
            CloseCard();
        }

        private void ShowRoomMenu()
        {
            OpenCard("主角房间", "");
            Button(card, "继续", new Vector2(0, 49), new Vector2(250, 46), CloseCard);
            Button(card, "返回主菜单", new Vector2(0, -22), new Vector2(250, 46), () => Load(MemoryLibraryFlow.Menu));
        }

        private void OpenCard(string title, string subtitle)
        {
            OpenPanel(new Vector2(870, 545));
            Text(card, "Heading", title, new Vector2(0, 214), new Vector2(790, 67), 34, Paper).overflowMode = TextOverflowModes.Ellipsis;
            Text(card, "Subheading", subtitle, new Vector2(0, 163), new Vector2(720, 34), 20, Gold);
        }

        private void OpenPanel(Vector2 size)
        {
            modal = true;
            if (player)
            {
                player.SetGameplayInputEnabled(false);
                player.SetCursorLocked(false);
            }
            SetPrompt("");
            reticle.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            RemoveCard();
            card = Panel(canvas, "Memory Library Panel", Vector2.zero, size, Ink);
        }

        private void CloseCard()
        {
            modal = false;
            desktopOpen = false;
            RemoveCard();
            reticle.SetActive(true);
            if (!player) return;
            player.WaitForReleasedControls();
            player.SetGameplayInputEnabled(!seated);
            player.SetCursorLocked(true);
        }

        private void OnDestroy()
        {
            if (wallpaper) Destroy(wallpaper);
        }

        private void RemoveCard()
        {
            if (!card) return;
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
            card = null;
        }

        private void SetPrompt(string message)
        {
            prompt.text = message;
            prompt.transform.parent.gameObject.SetActive(message.Length > 0);
        }

        private void Load(string scene) => SceneManager.LoadScene(scene);

        private void ScrollingText(RectTransform parent, string name, string message,
            Vector2 position, Vector2 bounds, Color surface, Color ink, int points)
        {
            var viewport = Panel(parent, name + " viewport", position, bounds, surface);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var body = Text(viewport, name, message, Vector2.zero, Vector2.zero, points, ink);
            var rect = body.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(22, 13 - bounds.y);
            rect.offsetMax = new Vector2(-22, -13);
            body.alignment = TextAlignmentOptions.TopLeft;
            var size = body.gameObject.AddComponent<ContentSizeFitter>();
            size.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = rect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
        }

        private TMP_Text Text(RectTransform parent, string name, string value, Vector2 pos, Vector2 size, int points, Color color)
        {
            var rect = Area(parent, name, pos, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = points;
            text.color = color;
            text.richText = false;
            text.parseCtrlCharacters = false;
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private void Button(RectTransform parent, string label, Vector2 pos, Vector2 size, Action action)
        {
            var rect = Panel(parent, label, pos, size, Accent);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => action());
            Text(rect, "Label", label, Vector2.zero, size - new Vector2(20, 0), 22, Color.white).overflowMode = TextOverflowModes.Ellipsis;
        }

        private static RectTransform Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var rect = Area(parent, name, pos, size);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        private static RectTransform Area(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
