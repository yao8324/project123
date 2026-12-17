using System;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool languageSettings;
        private bool freeExploreMenu;
        private bool startingStory;
        private Texture2D hallArt;
        private static string SettingsCaption => L("设置  /  Settings", "Settings  /  设置");

        private void MenuBackground()
        {
            var paper = Box(canvas, "Cover paper", 0, 0, 0, 0, Sheet);
            Fill(paper);
            paper.SetAsFirstSibling();
            hallArt = Resources.Load<Texture2D>(ArchiveResources + "ReadingHall");
            if (!hallArt) return;
            var art = Area(paper, "Reading hall", Vector2.zero, Vector2.zero);
            Fill(art);
            var image = art.gameObject.AddComponent<LibraryCover>();
            image.raycastTarget = false;
            image.texture = hallArt;
        }

        private void ShowMainChoices()
        {
            freeExploreMenu = false;
            OpenPanel(new Vector2(1280, 720), true);
            // Both entry points remain on the left of the suspended book on every aspect ratio.
            const int left = -536;
            Icon(card, Symbol.Library, left + 18, 210, 42, Teal);
            var imprint = Caption(card, IsEnglish ? "云端记忆图书馆" : "CLOUD MEMORY LIBRARY", left + 269, 210, 422, Teal);
            imprint.characterSpacing = IsEnglish ? 10 : 5;

            var title = Label(card, "Heading", L("云端记忆图书馆", "Cloud Memory\nLibrary"),
                left + 273, IsEnglish ? 105 : 114, 552, IsEnglish ? 155 : 118, IsEnglish ? 63 : 68, Ink);
            title.font = DisplayFace();
            title.characterSpacing = IsEnglish ? -.7f : 1.25f;
            title.lineSpacing = -6;
            Box(card, "Gold foil", left + 35, IsEnglish ? 9 : 36, 66, 3, Brass);
            Rule(card, left + 250, IsEnglish ? 9 : 36, 364, new Color32(163, 139, 94, 125));

            void Entrance(string text, float y, bool main, Action action)
            {
                float w = main ? 422 : 386, h = main ? 88 : 64;
                float x = left + w / 2;
                Box(card, "Cast shadow", x, y - 6, w + 26, h + 26, new Color32(52, 32, 12, 110), true, true);
                Box(card, "Edge", x, y - 2, w, h + 4, main ? Brass : WarmInk);
                var plate = Box(card, "Sign", x, y, w - 2, h - 2, main ? Sheet : new Color32(255, 218, 171, 255));
                Grain(plate, !main);
                var button = Control(plate, text, 0, 0, w - 8, h - 8, action, Tone.Plain);
                var rect = (RectTransform)button.transform;
                foreach (int side in new[] { -1, 1 })
                {
                    Rule(rect, 0, side * (h / 2 - 6), w - 12, new Color32(142, 102, 52, 95));
                    if (!main) continue;
                    Rivet(rect, side * 195, 28);
                    Rivet(rect, side * 195, -28);
                }
                var label = Label(rect, "Label", text, -14, 0, w - 122, h - 12, main ? 34 : 26, main ? Night : Ink, true);
                label.font = DisplayFace();
                SingleLine(label, 19);
                Icon(rect, Symbol.Right, w / 2 - 61, 0, main ? 34 : 27, main ? Teal : Ink);
            }
            float offset = IsEnglish ? -19 : 0;
            Entrance(L("开始游戏", "Start Game"), -44 + offset, true, BeginStory);
            Entrance(L("自由体验", "Free Explore"), -150 + offset, false, ShowFreeExploreChoices);
            ActionButton(card, SettingsCaption, left + 80, -240 + offset, 190, 44, ShowLanguageSettings,
                Tone.Plain, Symbol.Settings, 17);
        }

        private void BeginStory()
        {
            if (startingStory) return;
            startingStory = true;
            WorldMergeDirector.PlayOpening();
        }

        private void ShowFreeExploreChoices()
        {
            freeExploreMenu = true;
            OpenPanel(new Vector2(900, 580));
            Icon(card, Symbol.Library, -390, 246, 34, Teal);
            Label(card, "Heading", L("自由体验", "Free Explore"), -190, 246, 360, 52, 31, Ink, true);
            var hint = Label(card, "Subheading", L("两处场所与原有房间", "Two places and your room"), 210, 246, 320, 34, 16, Muted, false, TextAlignmentOptions.MidlineRight);
            SingleLine(hint);
            Rule(card, 0, 210, 780);
            Label(card, "Note", L("自由体验不会改变主线进度，也不会播放开场。", "Free exploration does not change main story progress or replay the opening."), 0, 170, 780, 34, 16, Muted);
            ActionButton(card, L("辉煌的图书馆", "The Glorious Library"), 0, 96, 620, 68, () => Load(MemoryLibraryFlow.Visitor), Tone.Main, Symbol.Right, 24);
            Label(card, "Glorious hint", L("明亮的图书馆：导入资料、检索、阅读与扩建展廊", "The bright library: import files, search, read and extend wings"), 0, 48, 620, 26, 14, Muted);
            ActionButton(card, L("污染后的图书馆", "The Corrupted Library"), 0, -20, 620, 68, MemoryLibraryFlow.EnterRiftwatchFromMenu, Tone.Soft, Symbol.Right, 24);
            Label(card, "Corrupted hint", L("污染后的大厅：原《裂隙守望》书页与章节练习", "The corrupted hall: Riftwatch book page and chapter practice"), 0, -68, 620, 26, 14, Muted);
            ActionButton(card, L("主角房间", "Bedroom"), 0, -136, 620, 58, () => Load(MemoryLibraryFlow.Bedroom), Tone.Plain, Symbol.Room, 20);
            ActionButton(card, SettingsCaption, -110, -220, 230, 46, ShowLanguageSettings, Tone.Plain, Symbol.Settings, 17);
            ActionButton(card, L("返回", "Back"), 140, -220, 230, 46, ShowMainChoices, Tone.Plain, Symbol.Left, 17);
        }

        private void ShowLanguageSettings()
        {
            OpenPanel(new Vector2(680, 520));
            languageSettings = true;
            Icon(card, Symbol.Globe, -274, 196, 31, Teal);
            Label(card, "Settings title", L("设置", "Settings"), -44, 196, 390, 54, 31, Ink, true);
            SmallButton(card, L("关闭", "Close"), Symbol.Close, 273, 196, ReturnFromLanguageSettings);
            Rule(card, 0, 148, 580);
            Label(card, "Language", L("显示语言  /  Language", "Language  /  显示语言"), 0, 113, 580, 32, 18, Muted);
            void Language(string name, float x, bool english)
            {
                bool selected = IsEnglish == english;
                ActionButton(card, name, x, 50, 280, 62, () => SelectLanguage(english),
                    selected ? Tone.Main : Tone.Soft, selected ? Symbol.Check : Symbol.None, 20);
            }
            Language("简体中文", -150, false);
            Language("English", 150, true);
            Label(card, "Motion", L("减少动效  /  Reduced motion", "Reduced motion  /  减少动效"), 0, -2, 580, 32, 18, Muted);
            void Motion(string name, float x, bool on)
            {
                bool selected = WorldMergeSettings.ReducedMotion == on;
                ActionButton(card, name, x, -56, 280, 58, () =>
                {
                    WorldMergeSettings.SetReducedMotion(on);
                    ShowLanguageSettings();
                }, selected ? Tone.Main : Tone.Soft, selected ? Symbol.Check : Symbol.None, 20);
            }
            Motion(L("开启", "On"), -150, true);
            Motion(L("关闭", "Off"), 150, false);
            Label(card, "Motion status",
                L("开启后，开场与重生演出关闭频闪和大幅扭曲，保留可理解的状态变化。",
                  "When on, the opening and rebirth skip flicker and heavy distortion while keeping state changes readable."),
                0, -118, 580, 54, 16, Muted, false, TextAlignmentOptions.Center);
            ActionButton(card, L("返回", "Back"), 0, -205, 190, 48, ReturnFromLanguageSettings, Tone.Soft, Symbol.Left);
        }

        private void ReturnFromLanguageSettings()
        {
            if (mode == Mode.Visitor) ShowVisitMenu();
            else if (mode == Mode.Bedroom) ShowRoomMenu();
            else if (freeExploreMenu) ShowFreeExploreChoices();
            else ShowMainChoices();
        }

        private void SelectLanguage(bool english)
        {
            if (IsEnglish == english) return;
            SelectEnglish(english);
            // Re-label in place. Never reload the save, navigate away, or rebuild the floor.
            for (int i=0; i<books.Length; i++)
            {
                addresses[i] = arrival ? ArchivePlacement.Address(places[i]) :
                    (IsEnglish ? $"Slot {places[i]+1:00}" : $"书位 {places[i]+1:00}");
                if (!arrival) continue;
                var cover = bookObjects[i].transform.Find("Document cover");
                cover.Find("File title").GetComponent<TextMeshPro>().text = BookTitle(i);
                cover.Find("Shelf label").GetComponent<TextMeshPro>().text =
                    (books[i].markdown ? "MD" : "TXT") + "   /   " + addresses[i];
            }
            noticeUntil = summaryUntil = nextRoute = 0;
            ShowLanguageSettings();
        }

        private string BookTitle(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Title(books[index]) : books[index].title;

        private string BookBody(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Body(books[index]) : books[index].text;
    }
}
