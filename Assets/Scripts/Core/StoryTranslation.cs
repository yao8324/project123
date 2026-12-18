using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.Core
{
    /// <summary>Only authored story lines are translated here, never imported personal text.</summary>
    internal static class StoryTranslation
    {
        [Serializable] private sealed class Line { public string zh; public string en; }
        [Serializable] private sealed class Payload { public Line[] lines; }
        private static Dictionary<string, string> translations;

        public static bool TryTranslate(string source, out string result)
        {
            if (translations == null)
            {
                translations = new Dictionary<string, string>();
                var asset = Resources.Load<TextAsset>("WorldMerge/story-translation");
                var data = asset ? JsonUtility.FromJson<Payload>(asset.text) : null;
                if (data?.lines != null)
                    foreach (var line in data.lines)
                        if (!string.IsNullOrEmpty(line.zh) && !string.IsNullOrEmpty(line.en)) translations[line.zh] = line.en;
            }
            return translations.TryGetValue(source, out result);
        }
    }
}
