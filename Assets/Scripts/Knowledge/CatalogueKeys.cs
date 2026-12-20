using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace ArcaneArchive.Knowledge
{
    // Only immutable book strings go to worker threads. The UI awaits the alphabet once
    // before making any prefix requests, so later scans can share it without copying.
    internal sealed class CatalogueKeys
    {
        internal const int BackgroundThreshold = 32768;
        readonly List<string> sources = new();
        readonly List<char> chinese = new();
        readonly HashSet<char> known = new();
        long length;
        bool indexed;

        public void Add(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            sources.Add(text);
            indexed = false;
            length += text.Length;
        }

        internal Task<List<char>> GetChoices(string prefix) =>
            length > BackgroundThreshold && (!indexed || prefix.Length != 0)
                ? Task.Run(() => Choices(prefix)) : Task.FromResult(Choices(prefix));

        List<char> Choices(string prefix)
        {
            if (!indexed)
            {
                foreach (var source in sources)
                foreach (char c in source)
                    if (c >= '\u3400' && c <= '\u9fff' && known.Add(c)) chinese.Add(c);
                indexed = true;
            }
            if (prefix.Length == 0) return chinese;
            var choices = new List<char>(chinese.Count);
            var seen = new HashSet<char>();
            var comparison = StringComparison.Ordinal;
            foreach (char c in prefix)
                if (c < '\u3400' || c > '\u9fff') { comparison = StringComparison.OrdinalIgnoreCase; break; }
            foreach (var source in sources)
            {
                int start = 0;
                while (start + prefix.Length < source.Length)
                {
                    int hit = source.IndexOf(prefix, start, comparison);
                    if (hit == -1 || hit + prefix.Length == source.Length) break;
                    char c = source[hit + prefix.Length];
                    if (known.Contains(c) && seen.Add(c)) choices.Add(c);
                    start = hit + 1;
                }
            }
            foreach (var c in chinese) if (seen.Add(c)) choices.Add(c);
            return choices;
        }

        public static string Backspace(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var offsets = StringInfo.ParseCombiningCharacters(value);
            return value.Substring(0, offsets[^1]);
        }
    }
}
