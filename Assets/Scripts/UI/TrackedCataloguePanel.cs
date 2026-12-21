using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    // Both paper themes supply their own button and text factories. No native dialogs in VR.
    internal sealed class TrackedCataloguePanel
    {
        internal delegate Button Key(Transform root, string title, Vector2 pos, Vector2 size, Action action, bool primary);
        internal delegate TMP_Text Caption(Transform root, string title, Vector2 pos, Vector2 size);
        readonly Key button;
        readonly Caption label;
        readonly RectTransform page;
        readonly Action refresh;

        internal TrackedCataloguePanel(Transform parent, Key button, Caption label, Action refresh = null)
        {
            this.button = button;
            this.label = label;
            this.refresh = refresh;
            page = new GameObject("Document controls", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(parent, false);
            page.sizeDelta = new Vector2(800, 380);
            if (refresh != null) page.anchoredPosition = new Vector2(0, -12);
        }

        void Clear()
        {
            foreach (Transform child in page)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        static TMP_Text Plain(TMP_Text text)
        {
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 14;
            text.enableAutoSizing = true;
            return text;
        }

        TMP_Text Line(string caption, float x, float y, float width) =>
            Plain(label(page, caption, new Vector2(x,y), new Vector2(width, 41)));

        Button Choice(string caption, float x, float y, float width, Action click, bool primary = false, bool enabled = true)
        {
            var item = button(page, caption, new Vector2(x,y), new Vector2(width,42), click, primary);
            Plain(item.GetComponentInChildren<TMP_Text>());
            item.interactable = enabled;
            return item;
        }

        internal void Files(int limit, bool single, Action<string[]> submit, Action cancel)
        {
            const int perPage = 5;
            var parents = new Stack<(string label, List<LocalDocuments.Entry> rows, int index)>();
            var selected = new List<string>();
            var rows = LocalDocuments.Places();
            string title = L("电脑上的位置", "Locations on this PC");
            int first = 0;
            int request = 0;
            string notice = "";

            void Up()
            {
                if (parents.Count == 0) { cancel(); return; }
                request++;
                (title, rows, first) = parents.Pop();
                notice = "";
                Render();
            }

            async void Browse(LocalDocuments.Entry folder)
            {
                int id = ++request;
                parents.Push((title, rows, first));
                first = 0;
                title = folder.Name;
                rows = new List<LocalDocuments.Entry>();
                notice = L("正在读取…", "Opening folder…");
                Render();
                try
                {
                    var next = await Task.Run(() => LocalDocuments.ReadFolder(folder.Path));
                    if (!page || !page.gameObject.activeInHierarchy || request != id) return;
                    rows = next;
                    notice = rows.Count == 0 ? L("这里没有 TXT 或 Markdown 文件", "No TXT or Markdown files here") : "";
                }
                catch (Exception error) when (LocalDocuments.Unavailable(error))
                {
                    if (!page || !page.gameObject.activeInHierarchy || request != id) return;
                    notice = L("无法访问，请选择其他位置", "Cannot open this folder. Choose another location.");
                }
                Render();
            }

            void Pick(LocalDocuments.Entry row)
            {
                if (row.Folder) { Browse(row); return; }
                if (single) { submit(new[] { row.Path }); return; }
                if (!selected.Remove(row.Path) && selected.Count < limit) selected.Add(row.Path);
                Render();
            }

            void Render()
            {
                Clear();
                Choice(parents.Count > 0 ? L("上一级","Up") : L("取消","Cancel"), -324, 162, 138, Up);
                Line(title, -47, 162, 398);
                int pages = Mathf.Max(1, (rows.Count + perPage - 1) / perPage);
                Line((first / perPage + 1) + " / " + pages, 289, 162, 193);
                if (notice.Length > 0) Line(notice, 0, 17, 734);
                for (int i = first; i < rows.Count && i < first + perPage; i++)
                {
                    var row = rows[i];
                    bool chosen = selected.Contains(row.Path);
                    string prefix = row.Folder ? L("文件夹   /   ", "Folder   /   ") : chosen ? L("已选   ·   ", "Selected   ·   ") :
                        row.TooLarge ? L("超过 256 KB   ·   ", "Over 256 KB   ·   ") : "";
                    Choice(prefix + row.Name, 0, 108 - (i - first) * 50, 774, () => Pick(row), chosen,
                        row.Folder || (!row.TooLarge && (single || chosen || selected.Count < limit)));
                }
                Choice(L("上一页","Previous"), -318, -153, 139, () => { first -= perPage; Render(); }, false, first > 0);
                Choice(L("下一页","Next"), -166, -153, 139, () => { first += perPage; Render(); }, false, first + perPage < rows.Count);
                if (single) Line(L("选取一份 TXT / MD", "Choose one TXT / MD"), 127, -153, 390);
                else
                {
                    if (selected.Count > 0)
                        Choice(L("清空","Clear"), 4, -153, 133, () => { selected.Clear(); Render(); });
                    string count = selected.Count + " / " + limit;
                    Choice(L("导入  ", "Import  ") + count, 240, -153, 284,
                        () => submit(selected.ToArray()), true, selected.Count > 0);
                }
                refresh?.Invoke();
            }
            Render();
        }

        internal async void Keyboard(CatalogueKeys keys, string initial, int limit, Action<string> submit, Action cancel)
        {
            const int perPage = 40;
            string value = initial ?? "";
            var prepare = keys.GetChoices("");
            if (!prepare.IsCompleted)
            {
                Line(L("正在整理馆藏汉字…","Preparing characters…"), 0, 12, 700);
                Choice(L("取消","Cancel"), 0, -153, 171, cancel);
                refresh?.Invoke();
            }
            var han = await prepare;
            if (!page) return;
            bool chinese = !IsEnglish && han.Count > 0;
            int first = 0, revision = 0;
            TMP_Text entry = null;
            var letters = new Button[Mathf.Min(perPage,han.Count)];
            var glyphs = new TMP_Text[letters.Length];
            Button previous = null, nextPage = null;
            TMP_Text counter = null;
            List<char> choices = han;

            // Bind the keys once. A new prefix only changes their lettering, and paging
            // only moves the window across the completed result.
            void Paint()
            {
                for (int i=0; i<letters.Length; i++)
                {
                    bool show = first + i < choices.Count;
                    letters[i].gameObject.SetActive(show);
                    if (!show) continue;
                    letters[i].interactable = true;
                    letters[i].name = glyphs[i].text = choices[first+i].ToString();
                }
                previous.interactable = first > 0;
                nextPage.interactable = first + perPage < choices.Count;
                counter.text = (1 + first / perPage) + " / " + ((choices.Count + perPage - 1) / perPage);
            }

            async void Suggest()
            {
                int request = ++revision;
                var pending = keys.GetChoices(value);
                if (!pending.IsCompleted)
                {
                    foreach (var key in letters) key.interactable = false;
                    previous.interactable = nextPage.interactable = false;
                    counter.text = "…";
                }
                var ready = await pending;
                if (request != revision || !page || !counter || !chinese) return;
                first = 0;
                choices = ready;
                Paint();
            }

            void Type(string next)
            {
                if (next.Length > limit || next == value) return;
                value = next;
                entry.text = value.Length > 0 ? value : L("输入关键词","Type a keyword");
                if (chinese) Suggest();
            }

            void Render()
            {
                revision++;
                Clear();
                entry = Line(value.Length > 0 ? value : L("输入关键词","Type a keyword"), -103, 163, 572);
                Choice(L("退格", "Delete"), 288, 163, 192, () => Type(CatalogueKeys.Backspace(value)));
                if (chinese)
                {
                    for (int i = 0; i < letters.Length; i++)
                    {
                        int index = i;
                        var key = Choice(han[i].ToString(), (i % 10 - 4.5f) * 77, 110 - i / 10 * 52, 70,
                            () => Type(value + choices[first+index]));
                        letters[i] = key;
                        glyphs[i] = key.GetComponentInChildren<TMP_Text>();
                    }
                    previous = Choice(L("上页", "Previous"), -309, -98, 145, () => { first -= perPage; Paint(); });
                    counter = Line("", -145, -98, 160);
                    nextPage = Choice(L("下页", "Next"), 12, -98, 130, () => { first += perPage; Paint(); });
                    Suggest();
                }
                else
                {
                    string[] lines = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM.-_" };
                    for (int row = 0; row < lines.Length; row++)
                    for (int col = 0; col < lines[row].Length; col++)
                    {
                        string key = lines[row][col].ToString();
                        Choice(key, (col - (lines[row].Length - 1) * .5f) * 77, 110 - row * 52, 70, () => Type(value + key));
                    }
                    Choice(L("空格","Space"), -152, -98, 460, () => Type(value + " "));
                }
                Choice(L("清空","Clear"), 242, -98, 282, () => Type(""));
                bool singleLayout = IsEnglish && han.Count == 0;
                Choice(L("取消","Cancel"), singleLayout ? -195 : -297, -153, singleLayout ? 375 : 171, cancel);
                if (!singleLayout)
                    Choice(chinese ? "ABC  123" : L("馆藏汉字","Chinese"), -58, -153, 270,
                        () => { first = 0; chinese = !chinese; Render(); }, false, han.Count > 0);
                Choice(L("检索", "Search"), singleLayout ? 195 : 240, -153, singleLayout ? 375 : 285, () => submit(value), true);
                refresh?.Invoke();
            }
            Render();
        }
    }
}
