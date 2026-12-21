using System;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        Action returnFromTools;

        TrackedCataloguePanel OpenDocumentControls(string title, Symbol icon, string hint, Action back)
        {
            OpenPanel(new Vector2(890, 594), indexSheets: true);
            PageHeading(title, icon, hint);
            Rule(card, 0, 198, 810);
            returnFromTools = back;
            return new TrackedCataloguePanel(card,
                (parent, word, at, size, tap, main) => ActionButton((RectTransform)parent, word,
                    at.x, at.y, size.x, size.y, tap, main ? Tone.Main : Tone.Soft),
                (parent, word, at, size) => Label((RectTransform)parent,"Caption",word,
                    at.x, at.y, size.x, size.y, 20, Ink, true, TextAlignmentOptions.Center),
                () => pointer.Bind(card));
        }

        void ChooseTrackedFiles(bool append)
        {
            int free = ImportLimit - (append && personalCollection ? books.Length : 0);
            Action back = append ? ShowTerminal : ShowPersonalRegister;
            var tools = OpenDocumentControls(append ? L("追加文件","Add files") : L("导入本地文件","Import local files"),
                Symbol.Folder, L("UTF-8 文本   ·   TXT / MD   ·   每份 256 KB","UTF-8   ·   TXT / MD   ·   256 KB per file"), back);
            tools.Files(free, false, paths => ImportCollection(paths, append && personalCollection), back);
        }

        void OpenSearchKeys(string initial)
        {
            var keys = new CatalogueKeys();
            for (int i = 0; i < books.Length; i++) keys.Add(BookTitle(i));
            for (int i = 0; i < books.Length; i++) keys.Add(BookBody(i));
            void Back() => ShowSearchResults(initial);
            var tools = OpenDocumentControls(L("检索馆藏","Search library"), Symbol.Search,
                L("用右扳机输入，汉字取自馆藏","Point at a key and press the right trigger."), Back);
            tools.Keyboard(keys, initial, 160, ShowSearchResults, Back);
        }
    }

    public sealed partial class RecoveryMenu
    {
        string draftSearch;

        void BuildArchiveControls(Transform parent, bool files)
        {
            var tools = new TrackedCataloguePanel(parent,
                (root, word, at, size, tap, main) => BookButton(root, word, at, size, () => tap(), main, false),
                (root, word, at, size) => Label(root, word, at, size, 20, brass));
            if (files)
            {
                tools.Files(1, true, paths => ImportArchivePath(paths[0]), HandleEscape);
                footer.text = L("UTF-8 文本   ·   TXT / MD   ·   256 KB","UTF-8   ·   TXT / MD   ·   256 KB");
                return;
            }
            var keys = new CatalogueKeys();
            try
            {
                var records = Archive.Search("");
                foreach (var book in records) keys.Add(book.Title);
                foreach (var book in records) keys.Add(book.Text);
            }
            catch (Exception error) when (IsArchiveError(error)) { footer.text = error.Message; }
            tools.Keyboard(keys, draftSearch, 100, SearchArchive, HandleEscape);
        }
    }
}
