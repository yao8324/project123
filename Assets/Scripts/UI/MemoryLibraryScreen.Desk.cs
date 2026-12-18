using static ArcaneArchive.Core.LibraryLanguage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private enum Stop { None, Terminal, Shelf, Lounge }
        private Stop destination;
        private bool guided = true, reducedMotion, practice;
        private int lastRead = -1, recentStart;
        // VisitorCatalogue reuses existing document objects when appending; a replacement clears these references.
        private readonly List<VisitorBook> readingList = new();
        private readonly Dictionary<VisitorBook, int> bookmarks = new();
        private float panelTime;
        private string notice;
        private float noticeUntil;
        private Collider lounge;

        private void Announce(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 5.5f;
        }

        private const float DeskX = 0, DeskWidth = 528;
        private TMP_Text scrollHint;
        private bool LibraryFull => personalCollection && books.Length >= ImportLimit;

        private void DeskPanel(bool kiosk)
        {
            OpenPanel(new Vector2(620, 594));
            if (kiosk)
            {
                Box(card, "Stand", 0, -320, 86, 50, Ink);
                Box(card, "Foot", 0, -344, 292, 12, Ink, true);
                Box(card, "Monitor", 0, 0, 632, 606, new Color32(51, 50, 48, 255), true);
                Box(card, "Display", 0, 4, 607, 570, Sheet);
                Box(card, "LED", 276, -292, 9, 3, PaleCyan);
                SmallButton(card, L("关闭", "Close"), Symbol.Close, 250, 236, CloseCard);
            }
            else
            {
                Grain(Box(card, "Board", 0, 0, 626, 600, new Color32(190, 174, 158, 255), true), true);
                Box(card, "Paper edge", 0, -4, 582, 564, new Color32(123, 111, 99, 255));
                Grain(Box(card, "Visitor register", 0, 0, 582, 564, Sheet));
                Box(card, "Clip shadow", 0, 269, 194, 34, new Color32(68, 55, 40, 88), true);
                Box(card, "Clamp", 0, 291, 66, 66, Ink, true);
                Box(card, "Hole", 0, 308, 12, 12, Sheet, true);
                Box(card, "Spring", 0, 277, 190, 32, Ink, true);
                Box(card, "Chrome", 0, 269, 186, 3, Line);
                Rivet(card, -82, 281);
                Rivet(card, 82, 281);
            }
            float y = kiosk ? 236 : 215;
            Icon(card, kiosk ? Symbol.Monitor : Symbol.Library, -242, y, 34, Teal);
            Label(card, "Heading", kiosk ? L("馆藏终端", "Library PC") : L("入馆登记", "Visitor register"),
                -52, y, 320, 50, 31, Ink, true);
            if (!kiosk && personalCollection && catalogue.HasSavedCatalogue)
                ActionButton(card, L("打开上次的本地馆藏", "Open my saved library"), 150, y, 218, 42, LoadSaved, Tone.Plain, Symbol.History, 15);
            else if (kiosk || books.Length > 0)
                SingleLine(Label(card, "Capacity", IsEnglish ? $"{books.Length} / {ImportLimit} files" : $"馆藏  {books.Length} / {ImportLimit}",
                    kiosk ? 134 : 174, y, 164, 36, 17, LibraryFull ? WarmInk : Muted, false, TextAlignmentOptions.MidlineRight));
            Rule(card, 0, y - 35, DeskWidth);
        }

        private Button DeskRow(string title, Symbol icon, float y, Action click, string note = null)
        {
            bool featured = note != null;
            if (featured)
            {
                Box(card, "Outline", 0, y, DeskWidth, 76, Teal, true);
                Box(card, "Inset", 0, y, DeskWidth - 3, 73, Sheet, true);
            }
            var button = Control(card, title, 0, y, DeskWidth - 4, featured ? 72 : 50, click, Tone.Plain);
            var row = (RectTransform)button.transform;
            Icon(row, icon, -226, 0, 25, Teal);
            SingleLine(Label(row, "Label", title, 0, featured ? 12 : 0, 386, 33, featured ? 22 : 19, featured ? Teal : Ink, true));
            if (featured) SingleLine(Label(row, "Format", note, 0, -15, 386, 24, 15, Muted), 12);
            else Rule(card, 0, y - 27, DeskWidth);
            Icon(row, Symbol.Right, 228, 0, 21, Ink);
            return button;
        }

        private void DeskNote(string normal, float y = -154)
        {
            string message = importNotice ?? normal;
            string details = null;
            bool report = !string.IsNullOrEmpty(importNotice);
            importNotice = null;
            if (report)
            {
                int breakAt = message.IndexOf('\n');
                if (breakAt >= 0)
                {
                    details = message.Substring(breakAt + 1).Trim();
                    message = message.Substring(0, breakAt);
                }
            }
            if (!string.IsNullOrEmpty(details))
            {
                status = TextViewport(card, "Notice area", "Import status", "", 0, y + 16, 510, 36, 16,
                    report ? WarmInk : Muted, Teal, false);
                scrollHint = Label(card, "Scroll hint", "", 111, y - 46, 296, 20, 13, Muted, false, TextAlignmentOptions.MidlineRight);
                TextViewport(card, "Details area", "Import details", details, 0, y - 22, 500, 38, 14, Muted, Teal, false);
                SetStatus(message.Replace("\n\n", "\n"));
                scrollHint.text = "";
                return;
            }
            status = TextViewport(card, "Notice area", "Import status", "", 0, y, 510, 66, 16,
                report ? WarmInk : Muted, Teal, false);
            scrollHint = Label(card, "Scroll hint", "", 111, y - 43, 296, 20, 13, Muted, false, TextAlignmentOptions.MidlineRight);
            SetStatus((report ? message : normal).Replace("\n\n", "\n"));
        }

        private void SetStatus(string message)
        {
            if (!status) return;
            status.text = message;
            var scroll = status.GetComponentInParent<ScrollRect>();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
            bool overflow = status.GetPreferredValues(message, status.rectTransform.rect.width, 0).y > scroll.viewport.rect.height;
            scrollHint.text = overflow ? L("滚动查看详情", "Scroll for details") : "";
        }

        private void ToggleChoice(float x, string title, bool on, Action toggle)
        {
            var rect = (RectTransform)Control(card, title, x, -94, 248, 41, toggle, Tone.Plain).transform;
            Box(rect, "Check box", -95, 0, 22, 22, on ? Teal : Muted, true);
            if (on) Icon(rect, Symbol.Check, -95, 0, 17, Color.white);
            else Box(rect, "Unchecked", -95, 0, 19, 19, Sheet, true);
            Label(rect, "Label", title, 21, 0, 174, 34, 17, Ink);
        }

        // Arriving from the rebirth sequence: the hall is restored, IRIS speaks, then the visitor register opens.
        private bool recoveredPrompt;
        private float recoveredPromptUntil;
        private bool registrationAvailable;

        private void ShowRecoveredArrival()
        {
            recoveredPrompt = true;
            recoveredPromptUntil = Time.unscaledTime + 6f;
            registrationAvailable = true;
            destination = Stop.Lounge;
            SetPrompt(L("IRIS：不用急着回答。你也可以先坐一会儿。按 E 登记。",
                "IRIS: No need to answer yet. You can sit for a while. Press E to register."));
        }

        private void ShowVisitMenu()
        {
            if(inRestoredHall){ShowFoyerRegister();return;}
            registrationAvailable = true;
            DeskPanel(false);
            DeskRow(L("接续《纸桥》", "Continue Paper Bridge"), Symbol.Gallery, 126, StartPractice,
                L("三本示例 TXT · 第四本开启新展廊", "Three sample TXT books · the fourth opens a wing"));
            DeskRow(L("我的馆藏", "My library"), Symbol.Folder, 49, ShowPersonalRegister);
            DeskRow(L("浏览示例", "Browse samples"), Symbol.Book, -4, LoadIslandTour);
            DeskRow(L("先逛逛", "Explore for now"), Symbol.Route, -57, CloseCard);
            ToggleChoice(-132, L("IRIS 向导", "Iris guide"), guided, () => { ToggleTour(); ShowVisitMenu(); });
            ToggleChoice(132, L("减少动效", "Less motion"), reducedMotion, () => { reducedMotion = !reducedMotion; ArcaneArchive.Core.WorldMergeSettings.SetReducedMotion(reducedMotion); ShowVisitMenu(); });
            DeskNote(L("TXT / Markdown，UTF-8，每份最多 256 KB，本地资料只保存在此设备。", "TXT / Markdown, UTF-8, up to 256 KB. Personal documents stay on this device."));
            Rule(card, 0, -208, DeskWidth);
            ActionButton(card, L("返回主菜单", "Main menu"), -185, -241, 165, 44, () => Load(ArcaneArchive.Core.MemoryLibraryFlow.Menu), Tone.Plain, Symbol.Left, 16);
            ActionButton(card, SettingsCaption, 0, -241, 165, 44, ShowLanguageSettings, Tone.Plain, Symbol.Settings, 16);
            ActionButton(card, L("继续参观", "Resume visit"), 181, -241, 164, 44, CloseCard, Tone.Main, Symbol.Right, 16);
        }

        private void ShowPersonalRegister()
        {
            DeskPanel(false);
            bool saved = catalogue.HasSavedCatalogue;
            string format = L("TXT / Markdown，UTF-8，每份最多 256 KB", "TXT / Markdown, UTF-8, up to 256 KB each");
            if (saved && !personalCollection)
                DeskRow(L("打开上次的本地馆藏", "Open my saved library"), Symbol.History, 126, LoadSaved, L("文件仅保存在本机", "Stored on this device"));
            else if (personalCollection)
                DeskRow(L("追加文件", "Add files"), Symbol.Plus, 126, () => ChooseFiles(true), format);
            else
                DeskRow(L("导入本地文件", "Import local files"), Symbol.Folder, 126, () => ChooseFiles(false), format);
            if (saved || personalCollection)
                DeskRow(L("替换本地馆藏", "Replace library"), Symbol.Replace, 45, ConfirmReplaceLibrary);
            DeskRow(L("检索馆藏", "Search library"), Symbol.Search, -12, ShowSearch);
            DeskNote(L("示例馆藏独立于个人资料。替换需要再次确认。", "Sample books are kept separately. Replacing requires confirmation."));
            ActionButton(card, L("返回登记", "Back to register"), 0, -240, 260, 44, ShowVisitMenu, Tone.Plain, Symbol.Left, 17);
        }

        private void ConfirmReplaceLibrary()
        {
            DeskPanel(false);
            Label(card, "Confirm", L("替换本地馆藏？", "Replace your saved library?"), 0, 100, 500, 60, 26, Ink, true, TextAlignmentOptions.Center);
            Label(card, "Details", L("新选择的有效文件将成为馆藏。", "The new valid files will become your saved library."), 0, 32, 500, 60, 18, Muted, false, TextAlignmentOptions.Center);
            ActionButton(card, L("选择文件", "Choose files"), 0, -48, 360, 52, () => ChooseFiles(false), Tone.Warning, Symbol.Folder);
            ActionButton(card, L("取消", "Cancel"), 0, -123, 270, 46, ShowPersonalRegister, Tone.Plain, Symbol.Left);
        }

        private void ShowTerminal()
        {
            DeskPanel(true);
            DeskRow(L("检索馆藏", "Search library"), Symbol.Search, 154, ShowSearch, CollectionSummary);
            string add = LibraryFull ? L("馆藏已满", "Library full") :
                personalCollection ? L("添加文件", "Add files") : L("添加本地文件", "Add local files");
            var append = DeskRow(add, Symbol.Plus, 82, OpenLocalImport);
            if (LibraryFull) SetAvailable(append, false);
            DeskRow(L("最近入藏", "Recently added"), Symbol.History, 28, () => ShowSelection(false));
            DeskRow(L("我的书单", "Reading list"), Symbol.Bookmark, -26, () => ShowSelection(true));
            bool demo = practice && books.Length == 3;
            if (demo)
                ActionButton(card, L("加入《纸桥》", "Add Paper Bridge"), 0, -92, DeskWidth, 52, AddPracticeFile, Tone.Warning, Symbol.Gallery);
            else if (practice && books.Length == 4)
                ActionButton(card, L("定位", "Locate") + "  " + BookTitle(3), 0, -92, DeskWidth, 52, () => HighlightBook(3), Tone.Main, Symbol.Route);
            else
                ActionButton(card, L("带我去阅读角", "Take me to the lounge"), 0, -92, DeskWidth, 52, () => LeadTo(Stop.Lounge), Tone.Soft, Symbol.Route);
            DeskNote(demo ? L("第 4 份 TXT 会开启新展廊。加入后，转身前往雾幕，开启向导可跟随金色星尘。",
                "The fourth TXT opens a wing. Turn toward the mist. With Iris on, follow the gold dust.") :
                L("从「最近入藏」选择一本书，开启向导可跟随金色星尘前往书架。", "Choose a recent title. With Iris on, follow the gold dust to its shelf."), -166);
            if (practice)
                ActionButton(card, L("阅读角", "Lounge"), 0, -248, 115, 44, () => LeadTo(Stop.Lounge), Tone.Plain, Symbol.Route, 15);
            Rule(card, 0, -218, DeskWidth);
            ActionButton(card, L("馆藏菜单", "Library menu"), -165, -248, 204, 44, ShowVisitMenu, Tone.Plain, Symbol.Left);
            ActionButton(card, L("继续参观", "Resume visit"), 165, -248, 204, 44, CloseCard, Tone.Plain, Symbol.Right);
        }

        private void OpenLocalImport()
        {
            if (personalCollection || !catalogue.HasSavedCatalogue) { ChooseFiles(personalCollection); return; }
            // Never turn the example catalogue into a user's saved files.
            DeskPanel(true);
            Label(card, "Local collection", L("已有本地馆藏", "Saved library found"), DeskX, 143, DeskWidth, 52, 23, Ink, true);
            Label(card, "Saved library hint",
                L("请先打开个人馆藏，再到馆藏电脑添加文件。", "Open your saved library first, then add files at the library PC."),
                DeskX, 88, DeskWidth, 55, 18, Muted);
            ActionButton(card, L("打开上次的本地馆藏", "Open my saved library"), DeskX, 9, DeskWidth, 56,
                LoadSaved, Tone.Main, Symbol.History);
            DeskNote(L("示例书籍会单独存放，不会混入你的个人馆藏。", "Sample books stay separate from your personal files."));
            ActionButton(card, L("返回电脑", "Back to PC"), -165, -248, 214, 48, ShowTerminal, Tone.Plain, Symbol.Left);
        }

        private void StartPractice() => PracticeImport(false);
        private void AddPracticeFile() => PracticeImport(true);
        private void PracticeImport(bool append)
        {
            try
            {
                string folder = Path.Combine(Application.streamingAssetsPath,"BookIslandTour");
                var paths = Directory.GetFiles(folder,"*.txt").OrderBy(p => p, StringComparer.Ordinal).Take(4).ToArray();
                if (paths.Length != 4 || (append && (!practice || books.Length != 3)))
                    throw new InvalidDataException(L("示例文件不完整", "Sample files missing"));
                var result = catalogue.ImportFiles(append ? paths.Skip(3).ToArray() : paths.Take(3).ToArray(),
                    ImportLimit, out importNotice, save:false, existing:append ? books : null);
                if (result.Length != (append ? 4 : 3)) throw new InvalidDataException(L("示例文件无法载入", "Cannot open the samples"));
                SetBooks(result, false, append, true);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            { SetStatus(L("扩建演示无法载入，请检查示例文件。", "Check the sample files and try again.")); }
        }

        private void ToggleTour()
        {
            guided = !guided;
            nextRoute = 0;
            if (destination == Stop.Shelf)
            {
                Announce(guided ? L("向导已回来，继续带你找书", "Iris is back. Follow her to your book.") : L("自由探索已开启，保留书本定位", "Free roam. Your book stays marked."));
                return;
            }
            if (guided) LeadTo(Stop.Terminal, false);
            else destination = Stop.None;
            Announce(guided ? L("导览已开启，跟随星尘去馆藏电脑", "Follow the stardust to the library PC.") : L("已切换至自由探索，按 G 恢复导览", "Free roam. Press G to bring Iris back."));
        }

        private void LeadTo(Stop stop, bool close = true)
        {
            int old = highlightedBook;
            highlightedBook = -1;
            TintFile(old);
            destination = stop;
            if (close) CloseCard();
        }

        private void ToggleList(int index)
        {
            if (!readingList.Remove(books[index])) readingList.Add(books[index]);
            SaveReadingProgress(books[index]);
        }

        private void VisitorInput(Collider hit, bool interact)
        {
            var keys = Keyboard.current;
            if (keys?.hKey.wasPressedThisFrame == true) ToggleCleanShot();
            if (keys?.bKey.wasPressedThisFrame == true) { ShowSelection(true); return; }
            if (seated) { LoungeInput(interact); return; }
            if (keys?.gKey.wasPressedThisFrame==true) ToggleTour();
            if (keys?.mKey.wasPressedThisFrame==true) { mapHidden=!mapHidden; nextRoute=0; }
            if (keys?.xKey.wasPressedThisFrame==true && destination==Stop.Shelf)
            {
                LeadTo(Stop.None,false);
                Announce(L("已结束定位，按 F 找书或到电脑继续参观", "Route ended. Press F to find a book."));
            }
            if (keys?.fKey.wasPressedThisFrame==true) { ShowSearch(); return; }
            if (hit && bookTargets.TryGetValue(hit,out var i))
            {
                Hover(i);
                SetPrompt((IsEnglish ? $"Click to open  ·  {addresses[i]}  ·  {BookTitle(i)}" : $"左键打开  ·  {addresses[i]}  ·  {BookTitle(i)}"));
                if (interact) StartCoroutine(TakeBook(i));
                return;
            }
            Hover(-1);
            if (hit && hit==terminal)
            {
                SetPrompt(L("馆藏电脑    /    左键使用     ·     添加文件与检索", "Library PC   /   Click to add or find files"));
                if (interact) { if (books.Length == 0) ShowVisitMenu(); else ShowTerminal(); }
            }
            else if (hit && hit==lounge)
            {
                SetPrompt(L("阅读角    /    左键坐下     ·     E  入座", "Lounge   /   Click or press E to sit"));
                if (interact) StartCoroutine(SitInLounge());
            }
            else SetPrompt(VisitHint());
        }
    }
}
