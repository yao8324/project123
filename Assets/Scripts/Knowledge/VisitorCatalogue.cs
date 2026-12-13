using static ArcaneArchive.Core.LibraryLanguage;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArcaneArchive.Knowledge
{
    [Serializable]
    internal sealed class VisitorBook
    {
        public string title;
        public string text;
        public bool markdown; // Older catalogues have no format information and default to plain text.
    }

    internal sealed class VisitorCatalogue
    {
        [Serializable]
        private sealed class SavedCatalogue
        {
            public VisitorBook[] books;
        }

        private readonly string savePath;

        public VisitorCatalogue(string directory)
        {
            savePath = Path.Combine(directory, "catalogue.json");
        }

        public bool HasSavedCatalogue => File.Exists(savePath);

        public VisitorBook[] LoadSaved(int capacity)
        {
            if (!HasSavedCatalogue) return Array.Empty<VisitorBook>();
            var saved = JsonUtility.FromJson<SavedCatalogue>(File.ReadAllText(savePath));
            if (saved?.books == null || saved.books.Length > capacity ||
                Array.Exists(saved.books, book => book == null || string.IsNullOrWhiteSpace(book.title) ||
                    string.IsNullOrWhiteSpace(book.text)))
                throw new InvalidDataException(L("上次的馆藏无法读取。请重新选择文件或打开示例馆藏。", "Cannot read the saved library. Choose your files again or open a sample."));
            return saved.books;
        }

        public VisitorBook[] ImportFiles(IReadOnlyList<string> paths, int capacity, out string message, bool save = true,
            VisitorBook[] existing = null)
        {
            var books = new List<VisitorBook>(existing ?? Array.Empty<VisitorBook>());
            int originalCount = books.Count;
            var seen = new HashSet<(string, bool, string)>();
            foreach (var item in books) seen.Add((item.title, item.markdown, item.text));
            var errors = new List<string>();
            foreach (string path in paths)
            {
                if (books.Count == capacity)
                {
                    errors.Add((IsEnglish ? $"Library full. The limit is {capacity} books." : $"书架已满，本次最多摆放 {capacity} 本。"));
                    break;
                }
                try
                {
                    var text = ForbiddenBookArchive.DecodeText(ForbiddenBookArchive.ReadTextBytes(path));
                    var title = Path.GetFileNameWithoutExtension(path);
                    if (string.IsNullOrWhiteSpace(title)) throw new InvalidDataException(L("文件名缺少书名。", "Missing file name."));
                    bool markdown = string.Equals(Path.GetExtension(path), ".md", StringComparison.OrdinalIgnoreCase);
                    if (!seen.Add((title, markdown, text))) continue;
                    books.Add(new VisitorBook
                    {
                        title = title, text = text,
                        markdown = markdown
                    });
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    var reason = e is InvalidDataException ? e.Message : L("文件无法读取。", "Cannot read this file.");
                    errors.Add(Path.GetFileName(path) + L("：", " — ") + reason);
                }
            }

            if (save && books.Count > originalCount) Save(books.ToArray());
            if (books.Count == originalCount && errors.Count == 0) errors.Add(L("所选文档已在馆藏中。", "These files are already in your library."));
            if (errors.Count > 3)
            {
                int additional = errors.Count - 3;
                errors.RemoveRange(3, additional);
                errors.Add((IsEnglish ? $"Plus {additional} more." : $"另有 {additional} 项。"));
            }
            message = string.Join("\n", errors);
            return books.Count == originalCount ? Array.Empty<VisitorBook>() : books.ToArray();
        }

        private void Save(VisitorBook[] books)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            string temporaryPath = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(new SavedCatalogue { books = books }));
                if (File.Exists(savePath)) File.Replace(temporaryPath, savePath, null);
                else File.Move(temporaryPath, savePath);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }
    }
}
