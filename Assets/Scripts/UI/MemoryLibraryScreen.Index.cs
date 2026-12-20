using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private const int RowsPerPage = 5;

        private void ShowSearch() => ShowSearchResults("");

        private void ShowSearchResults(string initial)
        {
            OpenPanel(new Vector2(890, 594), indexSheets: true);
            PageHeading(L("检索馆藏", "Search library"), Symbol.Search,
                spatial ? L("用右扳机选书，定位到书架", "Select a title with the right trigger") : L("点击书名，定位到书架", "Choose a title to find its shelf"));
            Box(card, "Search outline", 0, 168, 813, 61, Muted, true);
            var input = Panel(card, "Search field", new Vector2(0, 168), new Vector2(810, 58), Sheet);
            var surface = input.GetComponent<Image>();
            surface.sprite = MaskSprite(false);
            surface.type = Image.Type.Sliced;
            Icon(input, Symbol.Search, -371, 0, 24, Teal);
            var mask = Area(input, "Input viewport", Vector2.zero, new Vector2(666, 48));
            mask.gameObject.AddComponent<RectMask2D>();
            var value = Label(mask, "Value", "", 0, 0, 660, 42, 21, Ink);
            var placeholder = Label(mask, "Placeholder", L("输入书名或正文关键词", "Search titles and full text"),
                0, 0, 660, 42, 19, Muted);
            var field = input.gameObject.AddComponent<TMP_InputField>();
            if (spatial)
            {
                mask.anchoredPosition = new Vector2(-78, 0);
                mask.sizeDelta = new Vector2(508, 48);
                value.rectTransform.sizeDelta = placeholder.rectTransform.sizeDelta = new Vector2(502, 42);
                ActionButton(input, L("键盘", "Keyboard"), 267, 0, 137, 45,
                    () => OpenSearchKeys(field.text), Tone.Main);
            }
            field.targetGraphic = surface;
            field.textViewport = mask;
            field.textComponent = value;
            field.placeholder = placeholder;
            field.characterLimit = 160;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.customCaretColor = true;
            field.caretColor = Teal;
            field.caretWidth = 2;
            field.selectionColor = new Color32(75, 179, 180, 90);
            field.richText = false;
            var clear = SmallButton(input, L("清空", "Clear"), Symbol.Close, 371, 0, () =>
            {
                field.text = "";
                field.ActivateInputField();
            });

            var matches = new List<int>();
            int first = 0;
            var results = Area(card, "Results", Vector2.zero, new Vector2(810, 398));
            var counter = PageCounter();
            Button previous = null, next = null;
            previous = PageButton(false, () => { first -= RowsPerPage; Display(); });
            next = PageButton(true, () => { first += RowsPerPage; Display(); });

            void Display()
            {
                foreach (Transform child in results)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                int end = Mathf.Min(first + RowsPerPage, matches.Count);
                for (int j = first; j < end; j++)
                {
                    int index = matches[j];
                    BookRow(results, index, 101 - (j - first) * 63, () => HighlightBook(index));
                }
                if (matches.Count == 0)
                    EmptyList(results, L("没有匹配的书籍", "No matches"),
                        L("试试更短的关键词，或清空输入查看全部馆藏。", "Try a shorter keyword or clear the search to see every book."));
                if (matches.Count == 1 && !string.IsNullOrWhiteSpace(field.text))
                    ShowExcerpt(results, matches[0], field.text.Trim());
                UpdatePager(first, matches.Count, counter, previous, next);
                // Search replaces rows inside an existing card.
                if (spatial) pointer.Bind(card);
            }

            // Capture the displayed language and book order while the panel owns the collection.
            // Worker threads only compare the strings, never Unity objects or changing preferences.
            var titles = new string[books.Length];
            var bodies = new string[books.Length];
            long length = 0;
            for (int i = 0; i < books.Length; i++)
            {
                titles[i] = BookTitle(i);
                bodies[i] = BookBody(i);
                length += bodies[i].Length;
            }

            int revision = 0;
            async void Refresh(string query)
            {
                int request = ++revision;
                matches.Clear();
                first = 0;
                clear.gameObject.SetActive(query.Length > 0);
                string term = query.Trim();

                List<int> FindMatches()
                {
                    var found = new List<int>();
                    for (int i = 0; i < titles.Length; i++)
                        if (term.Length == 0 || titles[i].IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            bodies[i].IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                            found.Add(i);
                    return found;
                }

                if (spatial && term.Length != 0 && length > CatalogueKeys.BackgroundThreshold)
                {
                    results.gameObject.SetActive(false);
                    previous.interactable = next.interactable = false;
                    counter.text = L("检索中…","Searching…");
                    var found = await Task.Run(FindMatches);
                    if (revision != request || !results || !field) return;
                    matches = found;
                }
                else matches = FindMatches();
                results.gameObject.SetActive(true);
                Display();
            }
            field.onValueChanged.AddListener(Refresh);
            field.onSubmit.AddListener(_ => { if (!field.wasCanceled && matches.Count == 1) HighlightBook(matches[0]); });
            field.SetTextWithoutNotify(initial);
            Refresh(initial);
            if (spatial) ArcaneArchive.Core.TrackedView.BindSearch(field);
            else field.ActivateInputField();
        }

        private void ShowExcerpt(RectTransform parent, int index, string query)
        {
            // Only render a short, plain-text window. Never pass document markup to TMP.
            string body = BookBody(index);
            int hit = body.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            int start = Math.Max(0, hit - 24);
            int end = Math.Min(body.Length, start + 112);
            if (start > 0 && char.IsLowSurrogate(body[start])) --start;
            if (end < body.Length && char.IsLowSurrogate(body[end])) --end;
            string excerpt = body.Substring(start, end - start);
            excerpt = string.Join(" ", excerpt.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            if (start > 0) excerpt = "…" + excerpt.TrimStart('，', '。', '、', ',', '.', ' ');
            if (end < body.Length) excerpt += "…";

            var paper = Box(parent, "Preview", 0, -55, 810, 194, Color.clear);
            Icon(paper, Symbol.Book, -367, 58, 23, Teal);
            Label(paper, "Preview heading", hit >= 0 ? L("匹配原文", "Matching passage") : L("开篇预览", "Opening lines"),
                -189, 58, 305, 32, 18, Teal, true);
            Label(paper, "Enter hint", spatial ? L("用右扳机选取书架","Select the shelf with the right trigger") : L("按 Enter 键定位书架", "Press Enter to find the shelf"),
                190, 58, 368, 32, 16, Muted, false, TextAlignmentOptions.MidlineRight);
            var text = Label(paper, "Excerpt", excerpt, 0, -26, 748, 108, 18, Ink, false, TextAlignmentOptions.TopLeft);
            text.lineSpacing = 4;
            text.overflowMode = TextOverflowModes.Ellipsis;

            int match = excerpt.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (match < 0) return;
            // Tint the match in the mesh. User text, including literal angle brackets, stays unchanged.
            text.OnPreRenderText += info =>
            {
                for (int i = 0; i < info.characterCount; i++)
                {
                    var ch = info.characterInfo[i];
                    if (!ch.isVisible || ch.index < match || ch.index >= match + query.Length) continue;
                    var colors = info.meshInfo[ch.materialReferenceIndex].colors32;
                    for (int n = 0; n < 4; n++) colors[ch.vertexIndex + n] = WarmInk;
                }
            };
        }

        private void ShowSelection(bool saved, int first = 0)
        {
            int[] indices = saved ? readingList.Select(b => Array.IndexOf(books, b)).Where(i => i >= 0).Reverse().ToArray()
                : Enumerable.Range(recentStart, books.Length - recentStart).Reverse().ToArray();
            if (first >= indices.Length) first = Mathf.Max(0, first - RowsPerPage);
            OpenPanel(new Vector2(890, 594), indexSheets: true);
            PageHeading(saved ? L("我的书单", "Reading list") : L("最近入藏", "Recently added"),
                saved ? Symbol.Bookmark : Symbol.History, seated ?
                L("点击书名，在阅读角打开", "Choose a title to read here") :
                spatial ? L("用右扳机选书，定位到书架", "Select a title with the right trigger") : L("点击书名，定位到书架", "Choose a title to find its shelf"));
            Rule(card, 0, 198, 810);
            if (indices.Length == 0)
                EmptyList(card, L("书单还是空的", "Your reading list is empty"),
                    L("阅读时点击「加入书单」，就能在这里找到它。", "Choose Save while reading to keep a book here."));
            for (int row = 0; row < RowsPerPage && first + row < indices.Length; row++)
            {
                int index = indices[first + row];
                BookRow(card, index, 155 - row * 74, () =>
                {
                    if (seated) { RemoveCard(); StartCoroutine(TakeBook(index)); }
                    else HighlightBook(index);
                }, () =>
                {
                    ToggleList(index);
                    ShowSelection(saved, first);
                });
            }
            var previous = PageButton(false, () => ShowSelection(saved, first - RowsPerPage));
            var next = PageButton(true, () => ShowSelection(saved, first + RowsPerPage));
            UpdatePager(first, indices.Length, PageCounter(), previous, next);
        }

        private void BookRow(RectTransform root, int index, float y, Action choose, Action toggle = null)
        {
            bool md = books[index].markdown;
            bool withList = toggle != null;
            float dx = withList ? 65 : 0;
            float height = withList ? 66 : 58;
            string name = BookTitle(index);
            var b = Control(root, name, -dx, y, 810 - dx * 2, height, choose, Tone.Plain);
            var rect = (RectTransform)b.transform;
            Box(rect, "Format", -352 + dx, 0, 70, 30, new Color32(230, 224, 211, 255), true);
            Label(rect, "Extension", md ? "MD" : "TXT", -352 + dx, 0, 70, 30, 15, md ? WarmInk : Teal, true, TextAlignmentOptions.Center);
            var title = Label(rect, "Label", name, withList ? -76 : -116, 0, withList ? 310 : 360, 38, 20, Ink, true);
            SingleLine(title, 16);
            var address = Label(rect, "Address", addresses[index], withList ? 193 : 157, 0, 180, 34, 16, Muted, false, TextAlignmentOptions.MidlineRight);
            SingleLine(address);
            if (!withList)
                Label(rect, "Find shelf", L("定位书架", "Find shelf"), 315, 0, 109, 34, 16, Teal, true, TextAlignmentOptions.Center);
            Icon(rect, Symbol.Right, 378 - dx, 0, 18, Teal);
            if (withList)
            {
                bool listed = readingList.Contains(books[index]);
                ActionButton(root, listed ? L("移除", "Remove") : L("加入", "Add"), 347, y, 114, 41, toggle,
                    listed ? Tone.Soft : Tone.Main, listed ? Symbol.Minus : Symbol.Plus, 16);
            }
            Rule(root, 0, y - height * .5f - 1, 805);
        }

        private void EmptyList(RectTransform root, string title, string help)
        {
            Icon(root, Symbol.Book, -1, 32, 60, Teal);
            Label(root, "No results", title, 0, -34, 730, 50, 23, Ink, true, TextAlignmentOptions.Center);
            Label(root, "Empty hint", help, 0, -80, 748, 45, 18, Muted, false, TextAlignmentOptions.Center);
        }

        private Button PageButton(bool next, Action click) =>
            ActionButton(card, next ? L("下一组", "Next") : L("上一组", "Previous"), next ? 325 : -325, -235, 160, 46,
                click, Tone.Soft, next ? Symbol.Right : Symbol.Left, 17);

        private TMP_Text PageCounter() =>
            Label(card, "Page count", "", 0, -235, 420, 42, 17, Muted, false, TextAlignmentOptions.Center);

        private static void UpdatePager(int first, int count, TMP_Text label, Button previous, Button next)
        {
            int pages = Math.Max(1, (count + RowsPerPage - 1) / RowsPerPage);
            int here = first / RowsPerPage + 1;
            label.text = IsEnglish ? $"{count} {(count == 1 ? "book" : "books")}    ·    {here} / {pages}" :
                $"共 {count} 本    ·    第 {here} / {pages} 页";
            previous.gameObject.SetActive(pages > 1);
            next.gameObject.SetActive(pages > 1);
            SetAvailable(previous, first > 0);
            SetAvailable(next, first + RowsPerPage < count);
        }
    }
}
