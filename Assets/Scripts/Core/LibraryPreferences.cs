using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArcaneArchive.Core
{
    /// <summary>Player preferences use Unity's normal store; isolated test processes use a separate file.</summary>
    public static class LibraryPreferences
    {
        [Serializable]
        private sealed class Entry
        {
            public string key;
            public int value;
        }

        [Serializable]
        private sealed class PreferencesFile
        {
            public List<Entry> entries = new List<Entry>();
        }

        private static string cachedRoot;
        private static PreferencesFile testPreferences;

        public static int GetInt(string key, int defaultValue = 0)
        {
            if (!LibraryDataPaths.IsTest)
            {
                if (PlayerPrefs.HasKey(key)) return PlayerPrefs.GetInt(key, defaultValue);
                return LegacyLibraryPreferences.TryGetInt(key, out int previous) ? previous : defaultValue;
            }
            var entry = TestPreferences().entries.Find(item => item.key == key);
            return entry == null ? defaultValue : entry.value;
        }

        public static void SetInt(string key, int value)
        {
            if (!LibraryDataPaths.IsTest)
            {
                PlayerPrefs.SetInt(key, value);
                return;
            }

            var preferences = TestPreferences();
            var entry = preferences.entries.Find(item => item.key == key);
            if (entry == null)
            {
                entry = new Entry { key = key };
                preferences.entries.Add(entry);
            }
            entry.value = value;
        }

        public static void Save()
        {
            if (!LibraryDataPaths.IsTest)
            {
                PlayerPrefs.Save();
                return;
            }

            var preferences = TestPreferences();
            string path = Path.Combine(cachedRoot, "test-preferences.json");
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(preferences, true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private static PreferencesFile TestPreferences()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            if (cachedRoot == root && testPreferences != null) return testPreferences;

            string path = LibraryDataPaths.ReadPath(Path.Combine(root, "test-preferences.json"));
            var loaded = File.Exists(path) ? JsonUtility.FromJson<PreferencesFile>(File.ReadAllText(path)) : null;
            testPreferences = loaded ?? new PreferencesFile();
            if (testPreferences.entries == null) testPreferences.entries = new List<Entry>();
            cachedRoot = root;
            return testPreferences;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            cachedRoot = null;
            testPreferences = null;
        }
    }
}
