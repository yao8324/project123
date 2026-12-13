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
        private static readonly Color Violet = new Color32(85, 42, 186, 255);
        private static readonly Color Night = new Color32(31, 29, 59, 255);
        private static readonly Color Lavender = new Color32(226, 222, 248, 255);
        private static readonly Color Subtle = new Color32(78, 78, 104, 255);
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

        private TMP_Text Copy(RectTransform parent, string value, float x, float y, float width,
            float height, int points, Color color)
        {
            var label = Text(parent, "Caption", value, new Vector2(x, y), new Vector2(width, height), points, color);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private void Choice(RectTransform parent, string title, float x, float y, float w, float h, Action select,
            bool primary = false, int size = 19)
        {
            var rect = Panel(parent, title, new Vector2(x,y), new Vector2(w,h), Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = primary ? Violet : new Color32(237,235,247,255);
            colors.highlightedColor = primary ? new Color32(112,65,219,255) : new Color32(214,204,249,255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? Night : new Color32(190,179,236,255);
            colors.fadeDuration = .10f;
            button.colors = colors;
            button.onClick.AddListener(() => select());
            Text(rect, "Label", title, Vector2.zero, new Vector2(w-14,h-1), size, primary ? Color.white : Night)
                .overflowMode = TextOverflowModes.Ellipsis;
        }

        // A common navigation rail keeps the collection, settings and shortcuts in view.
        private void DeskPanel(bool kiosk)
        {
            OpenPanel(new Vector2(900, 550));
            var rail = Panel(card, "Archive rail", new Vector2(-298,0), new Vector2(304,550), Night);
            Copy(rail, "C L O U D     /     A R C H I V E", 0,226,238,24,13,Lavender);
            Copy(rail, L("云端文档馆", "Cloud Library"), 0,173,238,58,IsEnglish ? 29 : 38,Color.white);
            string kind = practice ? L("扩建演示", "Demo") : personalCollection ? L("个人馆藏", "My library") : L("示例馆藏", "Samples");
            Copy(rail, books.Length == 0 ? L("选择馆藏，开始探索", "Choose a collection") : kind + "    /    " + books.Length + L(" 份", " files"),0,117,238,36,18,Lavender);
            // Diagram of the two formats along the central aisle.
            for (int i=0;i<9;i++)
            {
                float h = 47 + (i*47 % 70);
                Panel(rail, "Spine",new Vector2(-109 + i*27, -43 + h*.5f), new Vector2(19,h),
                    i==2 ? CyanTab : i==6 ? AmberTab : i%3==0 ? Lavender : new Color32(141,118,215,255));
            }
            Panel(rail, "Rule",new Vector2(0,-54),new Vector2(238,1),Lavender);
            Copy(rail,L("WASD  移动\nF  检索\nG  向导", "WASD  Move\nF  Search\nG  Guide"),-56,-139,126,102,IsEnglish ? 16 : 17,Lavender);
            Copy(rail,L("鼠标  环视\nB  书单\nM  地图", "Mouse Look\nB  List\nM  Map"),69,-139,123,102,IsEnglish ? 16 : 17,Lavender);
            if (!kiosk) Choice(rail,SettingsCaption,0,-230,235,44,ShowLanguageSettings,false,17);
            else Copy(rail,L("TXT   /   MD      ·      本机保存", "TXT  /  MD     ·     Local only"),0,-232,238,25,15,Lavender);
            Copy(card,kiosk ? L("馆藏电脑", "Library PC") : L("参观图书馆", "Visit the library"),151,220,500,52,30,Night);
            Panel(card, "Divider",new Vector2(151,179),new Vector2(500,1),Lavender);
        }

        private void DeskNote(string normal)
        {
            status = Copy(card,string.IsNullOrEmpty(importNotice) ? normal : importNotice,
                151,-127,500,104,16,string.IsNullOrEmpty(importNotice) ? Subtle : new Color32(156,52,44,255));
            importNotice = null;
        }

        private void ShowVisitMenu()
        {
            DeskPanel(false);
            if (personalCollection)
            {
                Choice(card,L("追加文件", "Add files"),21,134,241,48,()=>ChooseFiles(true),true);
                Choice(card,L("替换本地馆藏", "Replace library"),281,134,241,48,()=>ChooseFiles(false));
            }
            else Choice(card,catalogue.HasSavedCatalogue ? L("导入文件并替换本地馆藏", "Import files and replace my library") : L("导入本地文件    TXT  /  Markdown", "Import local files    TXT  /  Markdown"),
                151,134,500,48,()=>ChooseFiles(false),true);
            Choice(card,L("载入示例馆藏", "Sample library"),21,74,241,46,LoadIslandTour);
            Choice(card,L("体验扩建   3 + 1", "3 + 1 demo"),281,74,241,46,StartPractice);
            if (catalogue.HasSavedCatalogue)
                Choice(card,L("打开上次的本地馆藏", "Open my saved library"),151,16,500,44,LoadSaved);
            else Copy(card,L("示例与扩建演示不会写入你的个人馆藏。", "Samples leave your personal library untouched."),151,16,500,36,17,Subtle);
            Choice(card,guided ? L("带我参观   ·   开", "Iris guide   ·   On") : L("自由探索   ·   向导关", "Free roam   ·   Off"),21,-42,241,43,
                ()=>{ ToggleTour(); ShowVisitMenu(); },guided,17);
            Choice(card,reducedMotion ? L("减少动效   ·   开", "Less motion   ·   On") : L("减少动效   ·   关", "Less motion   ·   Off"),281,-42,241,43,
                ()=>{ reducedMotion=!reducedMotion; ShowVisitMenu(); },false,17);
            DeskNote((books.Length>0 ? CollectionSummary : L("最多 ", "Up to ") + ImportLimit + L(" 份 UTF-8 文档，每份最多 256 KB", " UTF-8 files, 256 KB each")) +
                L("\n两类文件在主馆各有 3 个书位，同类第 4 份开启新展廊。", "\nThe hall holds 3 of each type. A fourth opens a wing."));
            Choice(card,L("返回主菜单", "Main menu"),21,-219,241,46,()=>Load(ArcaneArchive.Core.MemoryLibraryFlow.Menu));
            if (books.Length>0) Choice(card,L("继续参观", "Resume visit"),281,-219,241,46,CloseCard,true);
        }

        private void ShowTerminal()
        {
            DeskPanel(true);
            Choice(card,L("检索馆藏", "Search library"),21,132,241,50,ShowSearch,true);
            Choice(card,personalCollection ? L("添加文件", "Add files") : L("添加本地文件", "Add local files"),281,132,241,50,OpenLocalImport,true);
            Choice(card,L("最近入藏", "Recently added"),21,69,241,46,()=>ShowSelection(false));
            Choice(card,L("我的书单", "Reading list"),281,69,241,46,()=>ShowSelection(true));
            if (practice && books.Length==3)
                Choice(card,L("示例入藏    /    04 纸桥.txt", "Add sample    /    04 Paper Bridge.txt"),151,6,500,48,AddPracticeFile,true);
            else Choice(card,L("带我去阅读角", "Take me to the lounge"),151,6,500,48,()=>LeadTo(Stop.Lounge));
            Copy(card, CollectionSummary,151,-49,500,38,19,Night);
            DeskNote(practice && books.Length==3 ? L("点「示例入藏」加入第 4 份 TXT，回头看雾幕后的新展廊。\n这是独立演示，不会更改个人馆藏。", "Add the fourth TXT, then turn toward the mist.\nThis demo leaves your own files untouched.") :
                L("添加只在本机进行。已有同名同内容文档会自动跳过。\n点「最近入藏」即可找到刚才添加的文件。", "Files stay on this device. Duplicates are skipped.\nOpen Recently added to locate a new book."));
            Choice(card,L("馆藏菜单", "Library menu"),21,-219,241,46,ShowVisitMenu);
            Choice(card,L("继续参观", "Resume visit"),281,-219,241,46,CloseCard,true);
        }

        private void OpenLocalImport()
        {
            if (personalCollection || !catalogue.HasSavedCatalogue) { ChooseFiles(personalCollection); return; }
            // Never turn the example catalogue into a user's saved files.
            DeskPanel(true);
            Copy(card,L("已有本地馆藏", "Saved library found"),151,112,500,44,24,Night);
            Copy(card,L("请先打开个人馆藏，再到电脑添加文件。\n示例中的书不会混入个人馆藏。", "Open your library before adding files at the PC.\nSample books stay separate."),151,38,500,80,19,Subtle);
            Choice(card,L("打开上次的本地馆藏", "Open my saved library"),151,-41,500,46,LoadSaved,true);
            DeskNote("");
            Choice(card,L("返回电脑", "Back to PC"),151,-219,500,46,ShowTerminal);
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
            { status.text = L("扩建演示无法载入，请检查示例文件。", "Check the sample files and try again."); }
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

        private void ShowSelection(bool saved, int first = 0)
        {
            var indices = saved ? readingList.Select(b=>Array.IndexOf(books,b)).Where(i=>i>=0).Reverse().ToArray()
                : Enumerable.Range(recentStart, books.Length-recentStart).Reverse().ToArray();
            if (first >= indices.Length) first = Mathf.Max(0, first - 5);
            OpenCard(saved ? L("我的书单", "Reading list") : L("最近入藏", "Recently added"), seated ? L("选择一本书，在阅读角继续阅读", "Choose a book to read here.") : L("点击书名，沿紫色箭头前往书柜", "Select a title, then follow the purple arrows."));
            if (indices.Length==0) Copy(card,L("打开书后，点「加入书单」即可在这里找回它。", "Open a book and click Save to add it here."),0,10,540,70,20,Subtle);
            for(int row=0;row<5 && first+row<indices.Length;row++)
            {
                int i=indices[first+row];
                float y=95-56*row;
                Choice(card,BookTitle(i),-155,y,425,46,()=>{
                    if (seated) { RemoveCard(); StartCoroutine(TakeBook(i)); }
                    else HighlightBook(i);
                });
                Copy(card,addresses[i],156,y,165,44,17,Night);
                bool inList=readingList.Contains(books[i]);
                Choice(card,inList ? L("移除", "Remove") : L("加入", "Add"),308,y,108,46,()=>{
                    ToggleList(i); ShowSelection(saved,first);
                },inList,17);
            }
            if(first>0) Choice(card,L("上一组", "Previous"),-227,-218,151,44,()=>ShowSelection(saved,first-5));
            Choice(card,L("关闭", "Close"),0,-218,190,44,CloseCard,true);
            if(first+5<indices.Length) Choice(card,L("下一组", "Next"),227,-218,151,44,()=>ShowSelection(saved,first+5));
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
