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

        private const float DeskX = 158, DeskWidth = 594;
        private const float DeskLeft = 4, DeskRight = 312, DeskHalf = 286;

        private bool LibraryFull => personalCollection && books.Length >= ImportLimit;

        private void DeskPanel(bool kiosk)
        {
            OpenPanel(new Vector2(1000, 610));
            var rail = Box(card, "Archive rail", -342, 0, 316, 610, Night, true);
            hallArt = hallArt ? hallArt : Resources.Load<Texture2D>(ArchiveResources + "ReadingHall");
            if (hallArt)
            {
                var frame = Area(rail, "Frontispiece", new Vector2(0, 188), new Vector2(270, 174));
                var image = frame.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = hallArt;
                image.uvRect = new Rect(.492f, .097f, .494f, .566f);
            }
            else Icon(rail, Symbol.Library, 0, 188, 90, QuietWhite);
            Box(rail, "Gold edge", 0, 99, 270, 3, AmberTab);
            string kind = books.Length == 0 ? L("入馆指南", "Visitor guide") :
                practice ? L("扩建演示", "Expansion demo") : personalCollection ?
                    L("个人馆藏", "My library") : L("示例馆藏", "Samples");
            var title = Label(rail, "Collection type", kind, 0, 60, 266, 41, 24, Color.white, true);
            SingleLine(title);
            if (books.Length == 0)
            {
                Label(rail, "Format guide", L("每种格式在主馆各有 3 个书位。\n导入第 4 份同类文档即可开启展廊。",
                    "The hall fits 3 of each type.\nA fourth opens a new wing."),
                    0, 6, 266, 68, IsEnglish ? 16 : 15, QuietWhite);
            }
            else
            {
                int notes = books.Count(b => b.markdown);
                void Count(float x, string format, int n, Color tint)
                {
                    Box(rail, "Tab", x, 15, 5, 19, tint);
                    Label(rail, "File count", $"{format}   {n}", x + 69, 15, 110, 33, 17, Color.white, true);
                }
                Count(-129, "TXT", books.Length - notes, CyanTab);
                Count(8, "MD", notes, AmberTab);
                var summary = Label(rail, "Collection size", CollectionSummary, 0, -23, 266, 47, 15, QuietWhite);
                SingleLine(summary, 13);
            }
            Rule(rail, 0, -57, 266, new Color32(106, 145, 150, 168));
            var keys = new[] { "WASD", L("鼠标", "Mouse"), "F", "B", "G", "M" };
            var labels = new[] { L("移动", "Move"), L("环视", "Look"), L("检索", "Search"), L("书单", "List"), L("向导", "Guide"), L("地图", "Map") };
            for (int i = 0; i < keys.Length; i++)
            {
                float x = -102 + (i % 2) * 140, y = -95 - (i / 2) * 42;
                Box(rail, "Key", x, y, 64, 29, new Color32(45, 88, 98, 255), true);
                Label(rail, "Key name", keys[i], x, y, 60, 26, 14, Color.white, true, TextAlignmentOptions.Center);
                Label(rail, "Command", labels[i], x + 74, y, 64, 26, 15, QuietWhite);
            }
            if (kiosk) Label(rail, "Privacy", L("文档仅保存在本机", "Stored on this device"), 0, -251, 266, 40,
                16, QuietWhite, false, TextAlignmentOptions.Center);
            else ActionButton(rail, SettingsCaption, 0, -249, 267, 46, ShowLanguageSettings, Tone.Rail, Symbol.Settings, 16);

            Icon(card, kiosk ? Symbol.Monitor : Symbol.Library, -122, 244, 34, Teal);
            Label(card, "Heading", kiosk ? L("馆藏电脑", "Library PC") : L("参观图书馆", "Visit the library"),
                114, 244, 380, 52, 32, Ink, true);
            var count = Label(card, "Capacity", IsEnglish ? $"{books.Length} / {ImportLimit} files" : $"馆藏  {books.Length} / {ImportLimit}",
                372, 242, 166, 38, 17, LibraryFull ? WarmInk : Muted, LibraryFull, TextAlignmentOptions.MidlineRight);
            SingleLine(count);
            Rule(card, DeskX, 202, DeskWidth);
            Rule(card, DeskX, -196, DeskWidth);
        }

        private TMP_Text scrollHint;

        private void DeskNote(string normal)
        {
            bool failed = !string.IsNullOrEmpty(importNotice);
            string message = failed ? importNotice : normal;
            importNotice = null;
            Box(card, "Notice", DeskX, -110, DeskWidth, 140, failed ? PaleGold : Mist, true);
            Icon(card, failed ? Symbol.Alert : Symbol.Info, -109, -69, 21, failed ? WarmInk : Teal);
            string heading = failed ? L("导入结果", "Import report") : L("使用提示", "Tips");
            Label(card, "Note heading", heading, -4, -68, 174, 30, 17, failed ? WarmInk : Teal, true);
            status = TextViewport(card, "Notice area", "Import status", "", 177, -127, 536, 84, failed || IsEnglish ? 16 : 17,
                failed ? WarmInk : Muted, failed ? Brass : Teal, false);
            if (!failed) status.lineSpacing = 6;
            scrollHint = Label(card, "Scroll hint", "", 293, -68, 296, 28, 14, Muted, false, TextAlignmentOptions.MidlineRight);
            SetStatus(message.Replace("\n\n", "\n"));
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
            var b = Control(card, title, x, 4, DeskHalf, 50, toggle, Tone.Row);
            var rect = (RectTransform)b.transform;
            Label(rect, "Label", title, -41, 0, 184, 38, 17, Ink, true);
            Label(rect, "State", on ? L("开", "On") : L("关", "Off"), 56, 0, 42, 30, 15, on ? Teal : Muted, true, TextAlignmentOptions.Center);
            Box(rect, "Switch", 108, 0, 43, 24, on ? Teal : new Color32(129, 148, 150, 255), true);
            Box(rect, "Thumb", 108 + (on ? 9 : -9), 0, 18, 18, Color.white, true);
        }

        private void ShowVisitMenu()
        {
            DeskPanel(false);
            bool saved = catalogue.HasSavedCatalogue;
            if (personalCollection)
            {
                if (LibraryFull)
                    ActionButton(card, L("检索馆藏", "Search library"), DeskLeft, 151, DeskHalf, 62, ShowSearch, Tone.Main, Symbol.Search, 20);
                else
                    ActionButton(card, L("追加文件", "Add files"), DeskLeft, 151, DeskHalf, 62, () => ChooseFiles(true), Tone.Main, Symbol.Plus, 20);
                ActionButton(card, L("替换本地馆藏", "Replace library"), DeskRight, 151, DeskHalf, 62, () => ChooseFiles(false), Tone.Warning, Symbol.Replace);
            }
            else if (saved)
                ActionButton(card, L("打开上次的本地馆藏", "Open my saved library"), DeskX, 151, DeskWidth, 62, LoadSaved, Tone.Main, Symbol.History, 20);
            else
                ActionButton(card, L("导入本地文件", "Import local files"), DeskX, 151, DeskWidth, 62, () => ChooseFiles(false), Tone.Main, Symbol.Folder, 20);

            ActionButton(card, L("载入示例馆藏", "Sample library"), DeskLeft, 78, DeskHalf, 52, LoadIslandTour, Tone.Soft, Symbol.Book);
            ActionButton(card, L("体验扩建   3 + 1", "3 + 1 demo"), DeskRight, 78, DeskHalf, 52, StartPractice, Tone.Soft, Symbol.Gallery);
            ToggleChoice(DeskLeft, L("IRIS 向导", "Iris guide"), guided, () => { ToggleTour(); ShowVisitMenu(); });
            ToggleChoice(DeskRight, L("减少动效", "Less motion"), reducedMotion, () => { reducedMotion = !reducedMotion; ShowVisitMenu(); });

            string formats = L("支持 UTF-8 编码的 TXT 和 Markdown，每份最多 256 KB。",
                "UTF-8 TXT or Markdown, up to 256 KB per file.");
            string help = saved && !personalCollection ?
                L("导入新文件会替换已保存的馆藏。要追加文件，请先打开上次的本地馆藏。",
                  "Importing replaces your saved library. Open it first to add files.") :
                LibraryFull ? L("馆藏已满。可以检索现有书籍，或替换本机保存的整套馆藏。",
                    "Your library is full. Search your books or replace the entire saved library.") :
                personalCollection ? L("追加时会跳过重复文档。替换会覆盖本机保存的馆藏。",
                  "Adding skips duplicates. Replacing overwrites the saved library.") :
                L("可以一次选择多份文档。示例馆藏与扩建演示不会写入个人馆藏。",
                  "Select multiple files at once. Samples and demos leave your personal library untouched.");
            DeskNote(formats + "\n\n" + help);

            ActionButton(card, L("返回主菜单", "Main menu"), -32, -249, 214, 48,
                () => Load(ArcaneArchive.Core.MemoryLibraryFlow.Menu), Tone.Plain, Symbol.Left);
            if (books.Length > 0)
            {
                if (personalCollection && saved)
                    ActionButton(card, L("打开上次的本地馆藏", "Open my saved library"), 164, -249, 212, 48, LoadSaved, Tone.Soft, Symbol.History, 15);
                else if (saved)
                    ActionButton(card, L("导入并替换馆藏", "Import and replace"), 164, -249, 212, 48, () => ChooseFiles(false), Tone.Warning, Symbol.Replace, 15);
                ActionButton(card, L("继续参观", "Resume visit"), 370, -249, 170, 48, CloseCard, Tone.Main, Symbol.Right, 17);
            }
            else if (saved) ActionButton(card, L("导入文件并替换本地馆藏", "Import files and replace my library"),
                275, -249, 360, 48, () => ChooseFiles(false), Tone.Warning, Symbol.Replace, 17);
            else Label(card, "Local only", L("文档仅保存在本机", "Stored on this device"), 290, -249, 330, 38, 16, Muted, false, TextAlignmentOptions.MidlineRight);
        }

        private void ShowTerminal()
        {
            DeskPanel(true);
            ActionButton(card, L("检索馆藏", "Search library"), DeskLeft, 150, DeskHalf, 60, ShowSearch, Tone.Main, Symbol.Search, 20);
            string add = LibraryFull ? L("馆藏已满", "Library full") :
                personalCollection ? L("添加文件", "Add files") : L("添加本地文件", "Add local files");
            var append = ActionButton(card, add, DeskRight, 150, DeskHalf, 60, OpenLocalImport,
                LibraryFull ? Tone.Warning : Tone.Soft, LibraryFull ? Symbol.Info : Symbol.Plus);
            if (LibraryFull) SetAvailable(append, false);
            ActionButton(card, L("最近入藏", "Recently added"), DeskLeft, 77, DeskHalf, 52, () => ShowSelection(false), Tone.Soft, Symbol.History);
            ActionButton(card, L("我的书单", "Reading list"), DeskRight, 77, DeskHalf, 52, () => ShowSelection(true), Tone.Soft, Symbol.Bookmark);
            if (practice && books.Length == 3)
                ActionButton(card, L("加入《纸桥》", "Add Paper Bridge"), DeskX, 9, DeskWidth, 52, AddPracticeFile, Tone.Warning, Symbol.Gallery);
            else
                ActionButton(card, L("带我去阅读角", "Take me to the lounge"), DeskX, 9, DeskWidth, 52, () => LeadTo(Stop.Lounge), Tone.Soft, Symbol.Route);
            DeskNote(practice && books.Length == 3 ?
                L("加入《纸桥》，就有了第 4 份 TXT。回头沿着向导的路线，走近雾幕，看看新开的展廊。\n\n这次演示不会更改个人馆藏。",
                  "Add Paper Bridge as the fourth TXT. Turn around and follow the route through the mist to open a new wing.\n\nThe demo leaves your library untouched.") :
                L("在「最近入藏」中找到刚添加的书。点击书名，跟随紫色路线前往书架。\n\n想坐下读书，可以把书加入书单，再去阅读角。",
                  "Choose a title in Recently added and follow the purple path to its shelf.\n\nSave books to your reading list to read them in the lounge."));
            ActionButton(card, L("馆藏菜单", "Library menu"), -32, -249, 214, 48, ShowVisitMenu, Tone.Plain, Symbol.Left);
            ActionButton(card, L("继续参观", "Resume visit"), 346, -249, 218, 48, CloseCard, Tone.Main, Symbol.Right);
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
            ActionButton(card, L("返回电脑", "Back to PC"), -32, -249, 214, 48, ShowTerminal, Tone.Plain, Symbol.Left);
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
            if (destination == Stop.Shelf)
            {
                Announce(guided ? L("向导已回来，继续带你找书", "Iris is back. Follow her to your book.") : L("已隐藏向导，保留书本定位", "Guide hidden. Your route stays visible."));
                return;
            }
            if (guided) LeadTo(Stop.Terminal, false);
            else destination = Stop.None;
            Announce(guided ? L("导览已开启，跟随紫色箭头去馆藏电脑", "Follow the arrows to the library PC.") : L("已切换至自由探索，按 G 恢复导览", "Free roam. Press G to bring Iris back."));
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
        }

        private void VisitorInput(Collider hit, bool interact)
        {
            var keys = Keyboard.current;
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
                if (interact) ShowTerminal();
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
