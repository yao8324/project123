using System;
using System.Collections.Generic;
using System.Globalization;

namespace ArcaneArchive.Knowledge
{
    // Local, catalogue-specific Chinese input. Give titles priority, then offer the next
    // character of matching passages before falling back to all characters in the books.
    internal sealed class CatalogueKeys
    {
        readonly List<string> sources = new();
        readonly List<char> chinese = new();
        readonly HashSet<char> known = new();

        public void Add(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            sources.Add(text);
            foreach (var c in text)
                if (c >= '\u3400' && c <= '\u9fff' && known.Add(c)) chinese.Add(c);
        }

        public List<char> Choices(string prefix)
        {
            if (prefix.Length == 0) return chinese;
            var choices = new List<char>();
            var seen = new HashSet<char>();
            foreach (var source in sources)
            {
                int start = 0;
                while (start + prefix.Length < source.Length)
                {
                    int hit = source.IndexOf(prefix, start, StringComparison.OrdinalIgnoreCase);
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
