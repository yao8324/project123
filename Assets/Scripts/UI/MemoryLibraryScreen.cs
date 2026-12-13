using static ArcaneArchive.Core.LibraryLanguage;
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
        private bool personalCollection;
        private RectTransform canvas;
        private RectTransform card;
        private GameObject reticle;
        private TMP_Text prompt;
        private TMP_Text status;
        private TMP_FontAsset font;
        private int highlightedBook = -1;
        private bool modal;
        private string importNotice;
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
            // Fit all reading panels and map corners within the reference 16:9 area.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var eventSystem = new GameObject("Memory Library Event System", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            prompt = Text(canvas, "Interaction", "", new Vector2(0, -240), new Vector2(920, 50), 23, Color.white);
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.overflowMode = TextOverflowModes.Ellipsis;
            var plate = Panel(canvas, "Prompt strip", new Vector2(0, mode == Mode.Visitor ? -294 : -240),
                mode == Mode.Visitor ? new Vector2(612, 40) : new Vector2(925, 48), new Color32(15, 34, 52, 218));
            if (mode == Mode.Visitor)
            {
                prompt.fontSize = 18;
                prompt.rectTransform.sizeDelta = new Vector2(588, 36);
            }
            prompt.enableAutoSizing = true;
            prompt.fontSizeMin = 16;
            prompt.fontSizeMax = prompt.fontSize;
            prompt.overflowMode = TextOverflowModes.Ellipsis;
            plate.SetSiblingIndex(prompt.transform.GetSiblingIndex());
            prompt.text = "";
            plate.gameObject.SetActive(false);
            prompt.transform.SetParent(plate, false);
            prompt.rectTransform.anchoredPosition = Vector2.zero;
            reticle = Text(canvas, "Reticle", "·", Vector2.zero, new Vector2(30, 34), 32, Color.white).gameObject;

            if (mode == Mode.Visitor)
            {
                var dot = reticle.GetComponent<TMP_Text>();
                dot.color = CyanTab;
                dot.fontSize = 44;
            }
            switch (mode)
            {
                case Mode.Menu:
                    view.backgroundColor = new Color32(220, 227, 230, 255);
                    ShowMainChoices();
                    break;
                case Mode.Visitor:
                    InstallArchive();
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
            if (languageSettings && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                ReturnFromLanguageSettings();
                return;
            }
            if (handlingBook || seatMoving || !player || !player.Bindings || player.Bindings.SuppressInputThisFrame) return;
            bool rightClick = mode == Mode.Visitor && Mouse.current?.rightButton.wasPressedThisFrame == true;
            if (player.Bindings.MenuAction.WasPressedThisFrame() || rightClick)
            {
                if (readingIndex >= 0) StartCoroutine(PutBookBack());
                else if (languageSettings) ReturnFromLanguageSettings();
                else if (modal && (mode != Mode.Visitor || books.Length > 0)) CloseCard();
                else if (modal && mode == Mode.Visitor) Load(MemoryLibraryFlow.Menu);
                else if (seated && mode == Mode.Visitor) LeaveLounge();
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

            var ray = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            bool canSee = Physics.Raycast(ray, out var hit, 3.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool interact = player.Bindings.InteractAction.WasPressedThisFrame();
            if (mode == Mode.Visitor)
            {
                interact |= Mouse.current?.leftButton.wasPressedThisFrame == true;
                VisitorInput(canSee ? hit.collider : null, interact);
            }
            else UpdateBedroom(interact, player.Bindings.Display("Interact"), canSee ? hit.collider : null);
        }

        private void ChooseFiles(bool append)
        {
            try
            {
                var paths = ForbiddenBookFilePicker.SelectVisitorFiles();
                if (append) AppendFiles(paths);
                else ImportFiles(paths);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException)
            {
                status.text = e is UnauthorizedAccessException ? L("无法读取本地馆藏目录。", "Cannot read the local library folder.") : e.Message;
            }
        }

        internal void ImportFiles(IReadOnlyList<string> paths) => ImportCollection(paths, false);
        internal void AppendFiles(IReadOnlyList<string> paths) => ImportCollection(paths, personalCollection);

        private void ImportCollection(IReadOnlyList<string> paths, bool append)
        {
            if (paths.Count == 0)
            {
                if (status) status.text = L("已取消选择，馆藏没有变化。", "Selection canceled. No files changed.");
                return;
            }
            int originalCount = append ? books.Length : 0;
            VisitorBook[] imported;
            try { imported = catalogue.ImportFiles(paths, ImportLimit, out importNotice, existing: append ? books : null); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                importNotice = L("本地馆藏保存失败。请重试或载入示例馆藏。", "Could not save your library. Retry or open the samples.");
                ShowVisitMenu();
                return;
            }
            int added = Math.Max(0, imported.Length - originalCount);
            int skipped = paths.Count - added;
            if (skipped > 0)
                importNotice = (IsEnglish ? $"Added {added} · Skipped {skipped}" : $"新增 {added} 本，跳过 {skipped} 份") +
                    (string.IsNullOrEmpty(importNotice) ? "" : "\n" + importNotice);
            if (imported.Length > 0) SetBooks(imported, personal: true, append: append);
            if (imported.Length == 0 || !string.IsNullOrEmpty(importNotice)) ShowVisitMenu();
        }

        private void LoadIslandTour()
        {
            try
            {
                string folder = Path.Combine(Application.streamingAssetsPath, "BookIslandTour");
                var paths = Directory.GetFiles(folder, "*.txt");
                var notes = Directory.GetFiles(folder, "*.md");
                Array.Sort(paths, StringComparer.Ordinal);
                Array.Sort(notes, StringComparer.Ordinal);
                var all = new List<string>(paths);
                all.AddRange(notes);
                var tour = catalogue.ImportFiles(all, ImportLimit, out importNotice, save: false);
                if (tour.Length > 0) SetBooks(tour);
                else LoadSamples();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                LoadSamples();
            }
        }

        private void LoadSamples()
        {
            importNotice = null;
            var sample = Array.ConvertAll(sampleBooks, asset => new VisitorBook { title = asset.name, text = asset.text });
            SetBooks(sample);
        }

        private void LoadSaved()
        {
            try
            {
                var saved = catalogue.LoadSaved(ImportLimit);
                importNotice = null;
                if (saved.Length > 0) SetBooks(saved, personal: true);
                else if (status) status.text = L("上次的馆藏没有书籍。请重新选择文件或载入示例馆藏。", "Your saved library is empty. Choose files or open the samples.");
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                e is ArgumentException || e is UnauthorizedAccessException)
            {
                status.text = L("上次的馆藏无法读取。请重新选择文件或打开示例馆藏。", "Cannot read the saved library. Choose your files again or open a sample.");
            }
        }

        private void SetBooks(VisitorBook[] newBooks, bool personal = false, bool append = false, bool trial = false)
        {
            int oldRooms = roomCount;
            float oldEdge = arrival ? dock.position.z + entranceWall.position.z : 0;
            practice = trial;
            recentStart = append ? books.Length : 0;
            if (!append)
            {
                readingList.Clear();
                bookmarks.Clear();
                lastRead = -1;
            }
            personalCollection = personal;
            foreach (var item in bookObjects)
            {
                item.SetActive(false);
                Destroy(item);
            }
            bookObjects.Clear();
            bookTargets.Clear();
            highlightedBook = -1;
            books = newBooks;
            PlaceFiles(append);
            CloseCard();
            destination = guided ? Stop.Terminal : Stop.None;
            if (arrival) RefreshFloor(append && roomCount > oldRooms, oldEdge);
            if (append)
            {
                HighlightBook(books.Length-1);
                string change = roomCount>oldRooms ? (IsEnglish ? $"New wings {roomCount-oldRooms}" : $"新开 {roomCount-oldRooms} 段展廊") : L("已放入现有书柜", "On shelf");
                Announce((IsEnglish ? $"Added {books.Length-recentStart}  ·  {change}  ·  {addresses[^1]}" : $"新增 {books.Length-recentStart} 份  ·  {change}  ·  {addresses[^1]}"));
            }
            else noticeUntil = 0;
        }

        private void ReadBook(int index, int start)
        {
            var book = books[index];
            var content = BookBody(index);
            lastRead = index;
            bookmarks[book] = start;
            int end = Mathf.Min(start + PageCharacters, content.Length);
            if (end < content.Length && char.IsLowSurrogate(content[end])) end--;
            OpenPanel(new Vector2(521, 525));
            card.anchoredPosition = new Vector2(-329, 18);
            Text(card, "Reading guide", L("右键收起   /   滚轮浏览", "Right-click to close    /    Scroll to read"), new Vector2(0, 178), new Vector2(450, 26), 15, Gold);
            Choice(card,readingList.Contains(book) ? L("移出书单", "Unsave") : L("加入书单", "Save"),173,217,116,38,()=>{
                if (pageMotion!=null) return;
                ToggleList(index);
                ReadBook(index,start);
            },readingList.Contains(book),17);
            Text(card, "Book title", BookTitle(index), new Vector2(-64, 217), new Vector2(340, 50), 25, Paper)
                .overflowMode = TextOverflowModes.Ellipsis;
            ScrollingText(card, content.Substring(start, end - start));
            Button(card, L("合上书", "Close"), new Vector2(0, -220), new Vector2(138, 41), () => StartCoroutine(PutBookBack()));
            if (start > 0)
                Button(card, L("上一页", "Previous"), new Vector2(-159, -220), new Vector2(112, 41),
                    () => TurnTo(index, PreviousPage(content, start), false));
            if (end < content.Length)
                Button(card, L("下一页", "Next"), new Vector2(159, -220), new Vector2(112, 41), () => TurnTo(index, end, true));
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
            OpenCard(L("检索馆藏", "Search library"), L("输入标题或正文关键词", "Search by title or full text"));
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
                    float y = 92 - (i - page) * 43;
                    Button(results, BookTitle(index), new Vector2(-77, y),
                        new Vector2(426, 37), () => HighlightBook(index));
                    Text(results, "Address", addresses[index], new Vector2(223, y), new Vector2(150, 37), 17, Ink);
                }
                if (names.Count == 0) Text(results, "No results", L("没有找到匹配的书籍。", "No books found."), Vector2.zero, new Vector2(580, 45), 22, Paper);
            }
            field.onValueChanged.AddListener(query => Refresh(query));
            void Refresh(string query)
            {
                names.Clear();
                page = 0;
                var term = query.Trim();
                for (int i = 0; i < books.Length; i++)
                {
                    if (BookTitle(i).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        BookBody(i).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) names.Add(i);
                }
                Display();
            }
            Button(card, L("上一组", "Previous"), new Vector2(-203, -220), new Vector2(130, 41), () => { if (page >= 5) { page -= 5; Display(); } });
            Button(card, L("继续参观", "Resume visit"), new Vector2(0, -220), new Vector2(150, 41), CloseCard);
            Button(card, L("下一组", "Next"), new Vector2(203, -220), new Vector2(130, 41), () => { if (page + 5 < names.Count) { page += 5; Display(); } });
            Refresh("");
            field.ActivateInputField();
        }

        private void HighlightBook(int index)
        {
            int previous = highlightedBook;
            highlightedBook = index;
            destination = Stop.Shelf;

            TintFile(previous);
            TintFile(highlightedBook);
            CloseCard();
        }

        private void ShowRoomMenu()
        {
            OpenCard(L("主角房间", "Bedroom"), "");
            Button(card, L("继续", "Resume"), new Vector2(0, 49), new Vector2(250, 46), CloseCard);
            Choice(card, SettingsCaption, 0, -22, 250, 46, ShowLanguageSettings);
            Button(card, L("返回主菜单", "Main menu"), new Vector2(0, -94), new Vector2(250, 46), () => Load(MemoryLibraryFlow.Menu));
        }

        private void OpenCard(string title, string subtitle)
        {
            OpenPanel(new Vector2(870, 545));
            Text(card, "Heading", title, new Vector2(0, 214), new Vector2(790, 67), 34, Paper).overflowMode = TextOverflowModes.Ellipsis;
            Text(card, "Subheading", subtitle, new Vector2(0, 163), new Vector2(720, 34), 20, Gold);
        }

        private void OpenPanel(Vector2 size)
        {
            languageSettings = false;
            modal = true;
            panelTime = Time.unscaledTime;
            if (player)
            {
                player.SetGameplayInputEnabled(false);
                player.SetCursorLocked(false);
            }
            SetPrompt("");
            reticle.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            RemoveCard();
            card = Panel(canvas, "Memory Library Panel", Vector2.zero, size,
                mode == Mode.Bedroom ? Ink : new Color32(248, 249, 248, 252));
        }

        private void CloseCard()
        {
            languageSettings = false;
            modal = false;
            desktopOpen = false;
            RemoveCard();
            reticle.SetActive(!seated);
            if (!player) return;
            player.WaitForReleasedControls();
            player.SetGameplayInputEnabled(!seated);
            player.SetCursorLocked(true);
        }

        private void OnDestroy()
        {
            DisposeDirections();
            if (filePaper) Destroy(filePaper);
            if (roomPaper) Destroy(roomPaper);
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

        private void ScrollingText(RectTransform parent, string message)
        {
            var viewport = Panel(parent, "Book page", new Vector2(0, -3), new Vector2(468, 317), Color.white);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var body = Text(viewport, "Original text", message, Vector2.zero, Vector2.zero, 23, Ink);
            var rect = body.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(22, -316);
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
            if (mode == Mode.Visitor) text.fontStyle = FontStyles.Bold;
            text.color = mode != Mode.Bedroom && (color == Paper || color == Gold)
                ? (color == Gold ? new Color32(0, 112, 125, 255) : Ink) : color;
            text.richText = false;
            text.parseCtrlCharacters = false;
            // Keep long English button labels within the same touch targets.
            if (IsEnglish && (name == "Label" || name == "Address"))
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = points;
                text.fontSizeMin = Mathf.Min(points, 14);
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private void Button(RectTransform parent, string label, Vector2 pos, Vector2 size, Action action)
        {
            var rect = Panel(parent, label, pos, size, mode == Mode.Bedroom ? Accent : new Color32(34, 67, 73, 255));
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
