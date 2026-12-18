using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ArcaneArchive.Knowledge
{
    /// <summary>Local reading positions and saved books are keyed by complete document identity and collection type.</summary>
    internal sealed class VisitorReadingProgress
    {
        [Serializable] internal sealed class Entry { public string id; public bool listed; public int offset; }
        [Serializable] private sealed class State { public Entry[] entries; }
        private readonly Dictionary<string, Entry> entries = new();
        private readonly string path;
        private bool writable = true;
        internal VisitorReadingProgress(string directory)
        {
            path = Path.Combine(directory, "reading-progress.json");
            try
            {
                string source = ArcaneArchive.Core.LibraryDataPaths.ReadPath(path);
                if (!File.Exists(source)) return;
                var state = JsonUtility.FromJson<State>(File.ReadAllText(source));
                if (state?.entries == null) throw new InvalidDataException("Reading progress is incomplete.");
                foreach (var entry in state.entries)
                    if (entry != null && !string.IsNullOrEmpty(entry.id) && entry.offset >= 0) entries[entry.id] = entry;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException || error is UnauthorizedAccessException)
            {
                writable = false;
                Debug.LogWarning("Reading progress could not be read; saved data is preserved.");
            }
        }
        internal static string Identity(VisitorBook book, bool personal)
        {
            string value = (personal ? "personal" : "sample") + "\0" + book.title + "\0" + book.markdown + "\0" + book.text;
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }
        internal Entry Get(VisitorBook book, bool personal)
        {
            entries.TryGetValue(Identity(book, personal), out var entry);
            return entry;
        }
        internal void Record(VisitorBook book, bool personal, bool listed, int offset)
        {
            string id = Identity(book, personal);
            entries[id] = new Entry { id = id, listed = listed, offset = Mathf.Max(0, offset) };
            if (!writable) return;
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary, JsonUtility.ToJson(new State { entries = new List<Entry>(entries.Values).ToArray() }));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save reading progress on this device.");
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Debug.LogWarning("Reading progress temporary file was retained."); }
            }
        }
    }
}
