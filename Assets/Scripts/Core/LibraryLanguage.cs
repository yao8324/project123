using UnityEngine;

namespace ArcaneArchive.Core
{
    /// <summary>One local language preference for the library, the bedroom and Riftwatch.</summary>
    public static class LibraryLanguage
    {
        private const string Preference = "CloudMemoryLibrary.Language";
        private static bool? english;
        private static string Key => Application.isBatchMode ? Preference + ".Batch" : Preference;
        public static bool IsEnglish => english ??= PlayerPrefs.GetInt(Key, 0) == 1;
        public static string L(string chinese, string translation) => IsEnglish ? translation : chinese;

        public static void SelectEnglish(bool selected)
        {
            english = selected;
            PlayerPrefs.SetInt(Key, selected ? 1 : 0);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => english = null;
    }
}
