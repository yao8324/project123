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
        public int shelfAddress; // One-based physical slot; zero means no address assigned yet.
    }

    internal sealed class VisitorCatalogue
    {
        [Serializable]
        private sealed class SavedCatalogue
        {
            public int layoutVersion;
            public VisitorBook[] books;
        }

        private readonly string savePath;

        public VisitorCatalogue(string directory)
        {
            savePath = Path.Combine(directory, "catalogue.json");
        }

        public bool HasSavedCatalogue => File.Exists(ArcaneArchive.Core.LibraryDataPaths.ReadPath(savePath));

        public VisitorBook[] LoadSaved(int capacity)
        {
            if (!HasSavedCatalogue) return Array.Empty<VisitorBook>();
            var saved = JsonUtility.FromJson<SavedCatalogue>(File.ReadAllText(ArcaneArchive.Core.LibraryDataPaths.ReadPath(savePath)));
            if (saved?.books == null || saved.books.Length > capacity ||
                Array.Exists(saved.books, book => book == null || string.IsNullOrWhiteSpace(book.title) ||
                    string.IsNullOrWhiteSpace(book.text)))
                throw new InvalidDataException(L("上次的馆藏无法读取。请重新选择文件或打开示例馆藏。", "Cannot read the saved library. Choose your files again or open a sample."));
            if (saved.layoutVersion != 0 && saved.layoutVersion != 1)
                throw new InvalidDataException(L("馆藏地址版本不受支持。", "Unsupported catalogue address version."));
            if (saved.layoutVersion == 1 && Array.Exists(saved.books, book => book.shelfAddress == 0))
                throw new InvalidDataException(L("馆藏地址记录不完整。", "Incomplete catalogue addresses."));
            // Version zero used centred, redistributed shelves. Preserve those exact positions on migration.
            // The next successful import persists the addresses together with the documents.
            try { _ = new ArchivePlacement(saved.books, legacy: saved.layoutVersion == 0); }
            catch (InvalidDataException) { throw new InvalidDataException(L("馆藏地址记录无法读取。", "Cannot read catalogue addresses.")); }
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
                    errors.Add(Path.GetFileName(path) + L($"：书架已满，本次最多摆放 {capacity} 本。", $" — Library full. The limit is {capacity} books."));
                    continue;
                }
                try
                {
                    var text = ForbiddenBookArchive.DecodeText(ForbiddenBookArchive.ReadTextBytes(path));
                    var title = Path.GetFileNameWithoutExtension(path);
                    if (string.IsNullOrWhiteSpace(title)) throw new InvalidDataException(L("文件名缺少书名。", "Missing file name."));
                    bool markdown = string.Equals(Path.GetExtension(path), ".md", StringComparison.OrdinalIgnoreCase);
                    if (!seen.Add((title, markdown, text)))
                    {
                        errors.Add(Path.GetFileName(path) + L("：馆藏已有此文件。", " — Already in this library."));
                        continue;
                    }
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

            var result = books.Count == originalCount ? Array.Empty<VisitorBook>() : books.ToArray();
            if (result.Length > 0)
            {
                _ = new ArchivePlacement(result);
                if (save) Save(result);
            }
            if (books.Count == originalCount && errors.Count == 0) errors.Add(L("所选文档已在馆藏中。", "These files are already in your library."));
            // The import panel scrolls, so keep every filename and rejection reason available.
            message = string.Join("\n", errors);
            return result;
        }

        private void Save(VisitorBook[] books)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            string temporaryPath = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(new SavedCatalogue { layoutVersion = 1, books = books }));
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
