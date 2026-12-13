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

            void Entrance(string text, string line, float y, Symbol icon, bool main, string scene)
            {
                const float width = 432, height = 86;
                float x = left + width / 2;
                Box(card, "Paper shadow", x, y - 5, width + 34, height + 34, new Color32(24, 56, 61, 38), true, true);
                var b = Control(card, text, x, y, width, height, () => Load(scene), main ? Tone.Main : Tone.Row);
                var rect = (RectTransform)b.transform;
                Color ink = main ? Color.white : Ink;
                Icon(rect, icon, -171, 0, 32, main ? Color.white : Teal);
                Box(rect, "Divider", -137, 0, 1, 42, main ? new Color32(222, 243, 241, 90) : Line);
                Label(rect, "Label", text, 25, 13, 278, 36, 22, ink, true);
                var note = Label(rect, "Summary", line, 25, -16, 278, 25, 15, main ? QuietWhite : Muted);
                SingleLine(note, 13);
                Icon(rect, Symbol.Right, 178, 0, 24, main ? Color.white : Teal);
            }
            float offset = IsEnglish ? -19 : 0;
            Entrance(L("参观图书馆", "Visit the library"),
                L("带上本地文档，或从示例馆藏开始", "Bring your files or try our samples"),
                -52 + offset, Symbol.Book, true, MemoryLibraryFlow.Visitor);
            Entrance(L("进入主角房间", "Enter the bedroom"),
                L("在房间的电脑上打开《裂隙守望》", "Play Riftwatch on the bedroom PC"),
                -154 + offset, Symbol.Room, false, MemoryLibraryFlow.Bedroom);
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
