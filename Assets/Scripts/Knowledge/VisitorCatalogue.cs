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
                throw new InvalidDataException("上次的馆藏无法读取。请重新选择文件或打开示例馆藏。");
            return saved.books;
        }

        public VisitorBook[] ImportFiles(IReadOnlyList<string> paths, int capacity, out string message)
        {
            var books = new List<VisitorBook>();
            var errors = new List<string>();
            foreach (string path in paths)
            {
                if (books.Count == capacity)
                {
                    errors.Add($"书架已满，本次最多摆放 {capacity} 本。");
                    break;
                }
                try
                {
                    var text = ForbiddenBookArchive.DecodeText(ForbiddenBookArchive.ReadTextBytes(path));
                    books.Add(new VisitorBook { title = Path.GetFileNameWithoutExtension(path), text = text });
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    errors.Add($"{Path.GetFileName(path)}：{(e is InvalidDataException ? e.Message : "文件无法读取。")}");
                }
            }

            if (books.Count > 0) Save(books.ToArray());
            if (errors.Count > 3)
            {
                int additional = errors.Count - 3;
                errors.RemoveRange(3, additional);
                errors.Add($"另有 {additional} 项。");
            }
            message = string.Join("\n", errors);
            return books.ToArray();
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
