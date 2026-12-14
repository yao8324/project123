using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool languageSettings;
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

            void Entrance(string text, float y, bool main, string scene)
            {
                float w = main ? 422 : 386, h = main ? 88 : 64;
                float x = left + w / 2;
                Box(card, "Cast shadow", x, y - 6, w + 26, h + 26, new Color32(52, 32, 12, 110), true, true);
                Box(card, "Edge", x, y - 2, w, h + 4, main ? Brass : WarmInk);
                var plate = Box(card, "Sign", x, y, w - 2, h - 2, main ? Sheet : new Color32(255, 218, 171, 255));
                Grain(plate, !main);
                var button = Control(plate, text, 0, 0, w - 8, h - 8, () => Load(scene), Tone.Plain);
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
            Entrance(L("参观图书馆", "Visit the library"), -52 + offset, true, MemoryLibraryFlow.Visitor);
            Entrance(L("进入主角房间", "Enter the bedroom"), -158 + offset, false, MemoryLibraryFlow.Bedroom);
            ActionButton(card, SettingsCaption, left + 80, -250 + offset, 190, 44, ShowLanguageSettings,
                Tone.Plain, Symbol.Settings, 17);
        }

        private void ShowLanguageSettings()
        {
            OpenPanel(new Vector2(680, 428));
            languageSettings = true;
            Icon(card, Symbol.Globe, -274, 152, 31, Teal);
            Label(card, "Settings title", L("设置", "Settings"), -44, 152, 390, 54, 31, Ink, true);
            SmallButton(card, L("关闭", "Close"), Symbol.Close, 273, 152, ReturnFromLanguageSettings);
            Rule(card, 0, 104, 580);
            Label(card, "Language", L("显示语言  /  Language", "Language  /  显示语言"), 0, 69, 580, 32, 18, Muted);
            void Language(string name, float x, bool english)
            {
                bool selected = IsEnglish == english;
                ActionButton(card, name, x, 6, 280, 62, () => SelectLanguage(english),
                    selected ? Tone.Main : Tone.Soft, selected ? Symbol.Check : Symbol.None, 20);
            }
            Language("简体中文", -150, false);
            Language("English", 150, true);
            Label(card, "Language status",
                L("语言偏好自动保存。个人文档的书名与原文保持不变。",
                  "Settings save automatically. Your books stay in their original language."),
                0, -65, 580, 64, 16, Muted, false, TextAlignmentOptions.Center);
            ActionButton(card, L("返回", "Back"), 0, -150, 190, 48, ReturnFromLanguageSettings, Tone.Soft, Symbol.Left);
        }

        private void ReturnFromLanguageSettings()
        {
            if (mode == Mode.Visitor) ShowVisitMenu();
            else if (mode == Mode.Bedroom) ShowRoomMenu();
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
