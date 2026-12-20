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

        internal bool LetterPlaying => farewellPlaying;
        internal bool QuietReading => seated || readingIndex>=0;
        internal bool VisitingMenu => modal;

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

            bool visiting = mode == Mode.Visitor;
            var plate = Box(canvas, "Prompt strip", 0, visiting ? 51 : 96, visiting ? 742 : 820, 48,
                visiting ? Sheet : new Color32(15, 46, 56, 234), !visiting);
            if (visiting) Grain(plate);
            plate.anchorMin = plate.anchorMax = new Vector2(.5f, 0);
            prompt = Label(plate, "Interaction", "", 0, 0, plate.sizeDelta.x - 36, 42, visiting ? 18 : 21, visiting ? Ink : Color.white,
                false, TextAlignmentOptions.Center);
            SingleLine(prompt, 15);
            plate.gameObject.SetActive(false);
            if (visiting)
            {
                reticle = Area(canvas, "Reticle", Vector2.zero, new Vector2(24, 24)).gameObject;
                Icon((RectTransform)reticle.transform, Symbol.Reticle, 0, 0, 25, new Color32(255, 255, 255, 240));
                Icon((RectTransform)reticle.transform, Symbol.Reticle, 0, 0, 20, Teal);
            }
            else reticle = Text(canvas, "Reticle", "·", Vector2.zero, new Vector2(30, 34), 32, Color.white).gameObject;
            switch (mode)
            {
                case Mode.Menu:
                    StorySlots.EndRun();
                    view.backgroundColor = new Color32(220, 227, 230, 255);
                    MenuBackground();
                    ShowMainChoices();
                    break;
                case Mode.Visitor:
                    InstallArchive();
                    catalogue = new VisitorCatalogue(Path.Combine(ArcaneArchive.Core.LibraryDataPaths.Root, "MemoryLibrary"));
                    readingProgress = new VisitorReadingProgress(Path.Combine(ArcaneArchive.Core.LibraryDataPaths.Root, "MemoryLibrary"));
                    reducedMotion = WorldMergeSettings.ReducedMotion;
                    if (arrival) { SetBooks(Array.Empty<VisitorBook>()); LightReadingRoom(); }
                    if (MemoryLibraryFlow.ConsumeRecoveredLibraryArrival()) { BuildRecoveredLamps(); PrepareFarewell(); ShowRecoveredArrival(); }
                    else if (arrival) ShowRecoveredArrival();
                    else ShowVisitMenu();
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
            if (!systemFont) systemFont = LibraryFonts.Create();
            return systemFont ? systemFont : bakedFont;
        }

        private void Update()
        {
            UpdateDisplayStatus();
            if (spatial != TrackedView.Active) SetSpatialMode(TrackedView.Active);
            var input = spatial ? TrackedView.Sample(view) : default;
            bool back = spatial && TrackedView.Cancelled;
            if (farewellPlaying || replayOpening || handlingBook || pageMotion!=null || seatMoving)
            {
                if (spatial && farewellPlaying && letterSkip)
                {
                    if (TrackedView.Centered) PositionPanel(false);
                    pointer.PointAt(letterSkip, input, true);
                }
                else if (spatial) pointer.ClearPoint();
                if (farewellPlaying && back) farewellSkip = true;
                if (pageMotion != null && (back || player.Bindings.MenuAction.WasPressedThisFrame() ||
                    Mouse.current?.rightButton.wasPressedThisFrame == true)) StartCoroutine(PutBookBack());
                return;
            }
            if (spatial && modal && card && !back && PointAtPanel(input)) return;
            if (readingIndex>=0)
            {
                var keys = Keyboard.current;
                if (keys?.pageDownKey.wasPressedThisFrame == true || keys?.rightArrowKey.wasPressedThisFrame == true)
                    ChangeLeaf(1);
                else if (keys?.pageUpKey.wasPressedThisFrame == true || keys?.leftArrowKey.wasPressedThisFrame == true)
                    ChangeLeaf(-1);
            }
            if(mode==Mode.Visitor && daylight)daylight.SetFloat("_Reading",Mathf.MoveTowards(daylight.GetFloat("_Reading"),seated || readingIndex>=0?1:0,Time.unscaledDeltaTime*1.45f));
            if (settingsBindings && settingsBindings.IsRebinding) return;
            if (controlsSettings && (back || Keyboard.current?.escapeKey.wasPressedThisFrame == true)) { ShowLanguageSettings(); return; }
            if (languageSettings && (back || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
            {
                ReturnFromLanguageSettings();
                return;
            }
            if (!player || !player.Bindings || player.Bindings.SuppressInputThisFrame) return;
            bool rightClick = mode == Mode.Visitor && Mouse.current?.rightButton.wasPressedThisFrame == true;
            if (back || player.Bindings.MenuAction.WasPressedThisFrame() || rightClick)
            {
                if (returnFromTools != null) { returnFromTools(); return; }
                if (readingIndex >= 0) StartCoroutine(PutBookBack());
                else if (languageSettings) ReturnFromLanguageSettings();
                else if (modal && (mode != Mode.Visitor || books.Length > 0)) CloseCard();
                else if (modal && mode == Mode.Visitor) CloseCard();
                else if (seated && mode == Mode.Visitor) LeaveLounge();
                else if (seated) StandUp();
                else if (directBridge) ShowLanguageSettings();
                else if (mode == Mode.Visitor) ShowVisitMenu();
                else ShowRoomMenu();
                return;
            }
            if (modal)
            {
                return;
            }
            var ray = spatial ? input.Pointer : view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            bool canSee = Physics.Raycast(ray, out var hit, 3.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (spatial)
            {
                if (seated || cleanShot) pointer.ClearPoint();
                else pointer.DrawPoint(canSee ? hit.point : ray.GetPoint(1.5f),canSee && (bookTargets.ContainsKey(hit.collider) || hit.collider==lounge || hit.collider==terminal));
            }
            bool interact = player.Bindings.InteractAction.WasPressedThisFrame() || (spatial && TrackedView.Selected);
            if (mode == Mode.Visitor)
            {
                interact |= Mouse.current?.leftButton.wasPressedThisFrame == true;
                VisitorInput(canSee ? hit.collider : null, interact);
            }
            else UpdateBedroom(interact, player.Bindings.Display("Interact"), canSee ? hit.collider : null);
        }

        private void ChooseFiles(bool append)
        {
            if (spatial) { ChooseTrackedFiles(append); return; }
            try
            {
                var paths = ForbiddenBookFilePicker.SelectVisitorFiles();
                if (append) AppendFiles(paths);
                else ImportFiles(paths);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException)
            {
                SetStatus(e is UnauthorizedAccessException ? L("无法读取本地馆藏目录。", "Cannot read the local library folder.") : e.Message);
            }
        }

        internal void ImportFiles(IReadOnlyList<string> paths) => ImportCollection(paths, false);
        internal void AppendFiles(IReadOnlyList<string> paths) => ImportCollection(paths, personalCollection);

        private void ImportCollection(IReadOnlyList<string> paths, bool append)
        {
            if (paths.Count == 0)
            {
                SetStatus(L("已取消选择，馆藏没有变化。", "Selection canceled. No files changed."));
                return;
            }
            int originalCount = append ? books.Length : 0;
            VisitorBook[] imported;
            try { imported = catalogue.ImportFiles(paths, ImportLimit, out importNotice, existing: append ? books : null); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
            {
                ShowImportResult(L("本地馆藏保存失败。", "Could not save your library."),L("旧馆藏和位置保留，请重试。", "The previous collection and addresses are retained. Try again."),append?ShowTerminal:ShowPersonalRegister);
                return;
            }
            int added = Math.Max(0, imported.Length - originalCount);
            int skipped = paths.Count - added;
            string details = importNotice;
            string bookCount = added == 1 ? "1 book" : added + " books";
            string failedCount = skipped == 1 ? "1 file" : skipped + " files";
            string summary = skipped > 0
                ? L(added + " 本书，" + skipped + " 份文件未载入", "Added " + bookCount + ", " + failedCount + " not loaded")
                : L("已载入 " + added + " 本书", "Loaded " + bookCount);
            if (added == 0)
            {
                importNotice=null;
                ShowImportResult(summary,details,append?ShowTerminal:ShowPersonalRegister);
                return;
            }
            SetBooks(imported, personal: true, append: append);
            if (!append) HighlightBook(imported.Length - 1);
            if(!reducedMotion && arrival)StartCoroutine(SendToShelf(bookObjects[^1]));
            importNotice = null;
            if (skipped>0 || !string.IsNullOrEmpty(details))ShowImportResult(summary,details,CloseCard);
            else Announce(summary + "  ·  " + addresses[^1]);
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
                if (tour.Length > 0)
                {
                    SetBooks(tour);
                    importNotice = L("已载入 " + tour.Length + " 本示例书籍（仅作展示，不写入个人馆藏）",
                        "Loaded " + tour.Length + " sample books (display only, not saved)");
                    if (guided) HighlightBook(0);
                    Announce(importNotice);
                    importNotice = null;
                }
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
                if (saved.Length > 0)
                {
                    SetBooks(saved, personal: true);
                    importNotice = L("已重新打开 " + saved.Length + " 本书", "Reopened " + saved.Length + " books");
                    ShowVisitMenu();
                }
                else SetStatus(L("上次的馆藏没有书籍。请重新选择文件或载入示例馆藏。", "Your saved library is empty. Choose files or open the samples."));
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                e is ArgumentException || e is UnauthorizedAccessException)
            {
                SetStatus(L("上次的馆藏无法读取。请重新选择文件或打开示例馆藏。", "Cannot read the saved library. Choose your files again or open a sample."));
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
            RestoreReadingProgress();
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
            if (append && roomCount > oldRooms && !wingDialogueSpoken) { newWingAwaiting = true; wingThresholdZ = oldEdge; }
        }

        private void HighlightBook(int index)
        {
            int previous = highlightedBook;
            highlightedBook = index;
            destination = Stop.Shelf;
            beginDeparture = true;

            TintFile(previous);
            TintFile(highlightedBook);
            CloseCard();
        }

        private void ShowRoomMenu()
        {
            OpenPanel(new Vector2(510, 438));
            Icon(card, Symbol.Room, 0, 158, 37, Teal);
            Label(card, "Heading", L("主角房间", "Bedroom"), 0, 98, 430, 60, 32, Ink, true, TextAlignmentOptions.Center);
            ActionButton(card, L("继续", "Resume"), 0, 19, 386, 56, CloseCard, Tone.Main, Symbol.Right, 20);
            ActionButton(card, SettingsCaption, 0, -54, 386, 52, ShowLanguageSettings, Tone.Soft, Symbol.Settings);
            ActionButton(card, L("返回主菜单", "Main menu"), 0, -137, 386, 49, () => Load(MemoryLibraryFlow.Menu), Tone.Plain, Symbol.Home);
        }

        private void OpenPanel(Vector2 size, bool cover = false, bool indexSheets = false)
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
            if (cover)
            {
                card = Area(canvas, "Memory Library Panel", Vector2.zero, size);
                return;
            }

            veilUI = Box(canvas, "Focus", 0, 0, 0, 0, new Color32(27, 23, 20, 70));
            Fill(veilUI);
            card = Area(canvas, "Memory Library Panel", Vector2.zero, size);
            Box(card, "Elevation", 0, -6, size.x + 34, size.y + 34, new Color32(7, 30, 36, 93), true, true);
            if (desktopOpen && mode == Mode.Bedroom)
                card.gameObject.AddComponent<Image>();
            else
            {
                if (indexSheets)
                {
                    var stack = Box(card, "Index sheets", 4, -5, size.x, size.y, new Color32(217, 207, 186, 255));
                    stack.localRotation = Quaternion.Euler(0, 0, -1.3f);
                    Box(card, "Second sheet", -3, -3, size.x, size.y, Sheet).localRotation = Quaternion.Euler(0, 0, .8f);
                }
                Grain(Box(card, "Paper", 0, 0, size.x, size.y, Sheet));
            }
        }

        private void CloseCard()
        {
            languageSettings = false;
            modal = false;
            desktopOpen = false;
            RemoveCard();
            if (spatial) pointer.ClearPoint();
            reticle.SetActive(!spatial && !seated && !cleanShot);
            if (!player) return;
            player.WaitForReleasedControls();
            player.SetGameplayInputEnabled(!seated);
            player.SetCursorLocked(true);
        }

        private void OnDestroy()
        {
            EndLetterFilm();
            if(trackedSeat)TrackedView.Seat(null);
            if(bookSpace)Destroy(bookSpace.gameObject);
            DisposeDirections();
            if (settingsBindings && settingsRefresh != null) settingsBindings.Changed -= settingsRefresh;
            if (titleActions) Destroy(titleActions);
            ReleaseMask(corners);
            ReleaseMask(shadow);
            if (stationery) Destroy(stationery);
            if (filePaper) Destroy(filePaper);
            if (sheet) Destroy(sheet);
            if (roomPaper) Destroy(roomPaper);
            ReleaseFinishes();
            if (wallpaper) Destroy(wallpaper);
            if (recoveredDesk) Destroy(recoveredDesk);
            if (recoveredLampMesh) Destroy(recoveredLampMesh);
            if (recoveredLampMaterial) Destroy(recoveredLampMaterial);
        }

        private void RemoveCard()
        {
            returnFromTools = null;
            queuedStory = null;
            if (veilUI)
            {
                veilUI.gameObject.SetActive(false);
                Destroy(veilUI.gameObject);
                veilUI = null;
            }
            if (!card) return;
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
            card = null;
        }

        private void SetPrompt(string message)
        {
            prompt.text = message;
            prompt.transform.parent.gameObject.SetActive(!cleanShot && message.Length > 0);
        }

        private void Load(string scene) => SceneManager.LoadScene(scene);

        // A stable content width prevents long filenames from changing the layout when the thumb appears.
        private TMP_Text TextViewport(RectTransform parent, string name, string bodyName, string message,
            float x, float y, float w, float h, int points, Color ink, Color thumb, bool reading)
        {
            var viewport = Panel(parent, name, new Vector2(x, y), new Vector2(w, h), Color.clear);
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            if (reading) mask.softness = new Vector2Int(0, 10);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var body = Label(viewport, bodyName, message, 0, 0, w - 24, h, points, ink, false, TextAlignmentOptions.TopLeft);
            body.lineSpacing = reading ? 8 : 2;
            var rect = body.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(-24, h);
            rect.anchoredPosition = Vector2.zero;
            var fit = body.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = rect;
            scroll.horizontal = false;
            scroll.inertia = !reducedMotion;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = reading ? 46 : 30;

            var track = Panel(parent, "Scroll track", new Vector2(x + w * .5f - 9, y), new Vector2(18, h), Color.clear);
            Box(track, "Rail", 0, 0, 4, h, Line, true);
            var slideArea = Area(track, "Slide", Vector2.zero, new Vector2(6, h - 18));
            var handle = Box(slideArea, "Handle", 0, 0, 0, 18, thumb, true);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = handle.GetComponent<Image>();
            bar.value = 1;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalNormalizedPosition = 1;
            return body;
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
