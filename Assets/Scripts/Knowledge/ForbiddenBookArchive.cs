using static ArcaneArchive.Core.LibraryLanguage;
using ArcaneArchive.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ArcaneArchive.Knowledge
{
    internal sealed class ForbiddenBook
    {
        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public bool IsSealed { get; internal set; }

        internal ForbiddenBook(string id, string title, string text, bool isSealed)
        {
            Id = id;
            Title = title;
            Text = text;
            IsSealed = isSealed;
        }
    }

    // Archive records live under persistentDataPath and are keyed by file content.
    internal sealed class ForbiddenBookArchive
    {
        public const int MaximumBytes = 256 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string directory;

        public ForbiddenBookArchive(string directory)
        {
            this.directory = directory;
        }

        public ForbiddenBook ImportFile(string path, out bool alreadyArchived)
        {
            return Import(Path.GetFileNameWithoutExtension(path), ReadTextBytes(path), out alreadyArchived);
        }

        internal static byte[] ReadTextBytes(string path)
        {
            var extension = Path.GetExtension(path);
            if (!string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(L("请选择 TXT 或 Markdown（.md）文件。", "Select a TXT or Markdown (.md) file."));

            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > MaximumBytes)
                throw new InvalidDataException(L("文件超过 256 KB，请选择更短的文本。", "File exceeds 256 KB. Choose a shorter document."));

            using var reader = new BinaryReader(stream);
            return reader.ReadBytes(MaximumBytes + 1);
        }

        public ForbiddenBook ImportSample(string title, string text, out bool alreadyArchived)
        {
            return Import(title, Utf8.GetBytes(text), out alreadyArchived);
        }

        private ForbiddenBook Import(string title, byte[] bytes, out bool alreadyArchived)
        {
            string text = DecodeText(bytes);
            using var sha = SHA256.Create();
            var id = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            var record = Path.Combine(directory, id + ".book");
            Directory.CreateDirectory(directory);
            string readableRecord = LibraryDataPaths.ReadPath(record);
            alreadyArchived = File.Exists(readableRecord);
            if (!alreadyArchived)
            {
                var temporary = Path.Combine(directory, Path.GetRandomFileName());
                try
                {
                    using (var writer = new BinaryWriter(File.Open(temporary, FileMode.CreateNew), Utf8))
                    {
                        writer.Write(string.IsNullOrWhiteSpace(title) ? L("无题禁书", "Untitled") : title);
                        writer.Write(text);
                    }

                    try { File.Move(temporary, record); }
                    catch (IOException) when (File.Exists(record)) { alreadyArchived = true; }
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
            }

            return ReadRecord(alreadyArchived ? LibraryDataPaths.ReadPath(record) : record);
        }

        internal static string DecodeText(byte[] bytes)
        {
            if (bytes.Length == 0 || bytes.Length > MaximumBytes)
                throw new InvalidDataException(L("请选择不超过 256 KB 的非空文本。", "Select a nonempty file up to 256 KB."));

            string text;
            try
            {
                text = Utf8.GetString(bytes).TrimStart('\uFEFF');
            }
            catch (DecoderFallbackException)
            {
                throw new InvalidDataException(L("文件不是有效的 UTF-8 文本，请转换编码后重试。", "This file is not valid UTF-8. Convert it and try again."));
            }

            if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0') >= 0)
                throw new InvalidDataException(L("文件没有可阅读的文本内容。", "No readable text found."));

            return text;
        }

        public List<ForbiddenBook> Search(string query)
        {
            var results = new List<ForbiddenBook>();
            var term = query.Trim();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var directories = new[] { directory, LibraryDataPaths.LegacyDirectoryFor(directory) };
            foreach (var source in directories)
            {
                if (source == null || !Directory.Exists(source)) continue;
                foreach (var record in Directory.EnumerateFiles(source, "*.book"))
                {
                    if (!seen.Add(Path.GetFileName(record))) continue;
                    var book = ReadRecord(record);
                    string shownTitle = RiftText.T(book.Title);
                    string shownText = RiftText.T(book.Text);
                    if (term.Length == 0 ||
                        book.Title.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        book.Text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        shownTitle.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        shownText.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                        results.Add(book);
                }
            }
            results.Sort((left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(left.Title, right.Title));
            return results;
        }

        private ForbiddenBook ReadRecord(string record)
        {
            var id = Path.GetFileNameWithoutExtension(record);
            using var stored = new BinaryReader(File.OpenRead(record), Utf8);
            return new ForbiddenBook(id, stored.ReadString(), stored.ReadString(), File.Exists(LibraryDataPaths.ReadPath(SealPath(id))));
        }

        public void Seal(ForbiddenBook book)
        {
            Directory.CreateDirectory(directory);
            using (File.Open(SealPath(book.Id), FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read)) { }
            book.IsSealed = true;
        }

        private string SealPath(string id) => Path.Combine(directory, id + ".sealed");
    }
}

