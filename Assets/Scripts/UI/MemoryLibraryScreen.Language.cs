using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool languageSettings;
        private static string SettingsCaption => L("设置  /  Settings", "Settings  /  设置");

        private void ShowMainChoices()
        {
            OpenCard(L("云端记忆图书馆", "Cloud Memory Library"), L("选择体验", "Choose your experience"));
            Button(card, L("参观图书馆", "Visit the library"), new Vector2(0, 86), new Vector2(490, 62), () => Load(MemoryLibraryFlow.Visitor));
            Button(card, L("进入主角房间", "Enter the bedroom"), new Vector2(0, 9), new Vector2(490, 62), () => Load(MemoryLibraryFlow.Bedroom));
            Choice(card, SettingsCaption, 0, -68, 490, 54, ShowLanguageSettings);
            Text(card, "Summary", L("参观馆藏，或通过房间里的电脑进入《裂隙守望》。", "Explore the library or play Riftwatch on the bedroom PC."),
                new Vector2(0, -160), new Vector2(705, 55), 22, Paper);
        }

        private void ShowLanguageSettings()
        {
            OpenPanel(new Vector2(784, 460));
            languageSettings = true;
            bool dark = mode == Mode.Bedroom;
            var ink = dark ? Color.white : Night;
            var note = dark ? Lavender : Subtle;
            Text(card, "Settings title", L("设置", "Settings"), new Vector2(0, 167),
                new Vector2(650, 54), 34, ink);
            Text(card, "Language", L("显示语言  /  Language", "Language  /  显示语言"), new Vector2(0, 87),
                new Vector2(660, 40), 22, note);
            Choice(card, "简体中文", -157, 19, 294, 62, () => SelectLanguage(false), !IsEnglish, 22);
            Choice(card, "English", 157, 19, 294, 62, () => SelectLanguage(true), IsEnglish, 22);
            Text(card, "Language status",
                L("当前语言为简体中文。选择会自动保存。\n个人文档的文件名和正文保持原样。",
                  "English selected. Saved automatically.\nYour own file names and text stay in their original language."),
                new Vector2(0, -68), new Vector2(710, 78), 18, note);
            Choice(card, L("返回", "Back"), 0, -161, 256, 51, ReturnFromLanguageSettings, true);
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
