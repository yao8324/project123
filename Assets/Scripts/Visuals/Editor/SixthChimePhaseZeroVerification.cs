using System;
using System.IO;
using System.Reflection;
using ArcaneArchive.Core;
using ArcaneArchive.Soulbinder;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    public static class SixthChimePhaseZeroVerification
    {
        public static void Run()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string resultPath = Path.Combine(root, "phase-zero-result.txt");
            if (File.Exists(resultPath)) throw new InvalidOperationException("Use a fresh synthetic profile for phase-zero verification.");
            void Log(string text)
            {
                File.AppendAllText(resultPath, text + "\n");
                Debug.Log(text);
            }
            void Check(bool condition, string text)
            {
                if (!condition) throw new InvalidOperationException("FAIL " + text);
                Log("PASS " + text);
            }

            try
            {
                Log("Test profile: " + root);
                Check(LibraryDataPaths.Root == root && root != Application.persistentDataPath, "Game data routes to the synthetic root.");
                try
                {
                    Environment.SetEnvironmentVariable(LibraryDataPaths.TestRootVariable, Application.persistentDataPath);
                    bool rejected = false;
                    try { LibraryDataPaths.RequireIsolatedTestRoot(); }
                    catch (InvalidOperationException) { rejected = true; }
                    Check(rejected, "An override pointing to actual player data is rejected before disk writes.");
                }
                finally { Environment.SetEnvironmentVariable(LibraryDataPaths.TestRootVariable, root); }

                string legacy = Path.Combine(root, ".legacy-player-data");
                string OldFile(string relative, string contents)
                {
                    // Match the canonical separators used by LegacyPath on Windows.
                    string path = Path.GetFullPath(Path.Combine(legacy, relative));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, contents);
                    return path;
                }

                const string oldPurify = "{\"shelvesPurified\":[false,false,false],\"shardCollected\":[true,false,false],\"shardUsed\":[false,false,false],\"selected\":0}";
                string oldProgress = OldFile("WorldMerge/purify-progress.json", oldPurify);
                WorldMergeProgress.Load(null);
                Check(WorldMergeProgress.IsCollected(0) && WorldMergeProgress.Selected == 0 && WorldMergeProgress.Pollution == 100,
                    "Existing-format purification data is read from the synthetic legacy directory.");
                Check(WorldMergeProgress.MarkRepair(0) && WorldMergeProgress.Pollution == 70, "The legacy profile can advance using the current save format.");
                Check(File.Exists(WorldMergeProgress.SaveFilePath) && File.ReadAllText(oldProgress) == oldPurify, "Advancing writes the current profile and retains the legacy source byte for byte.");
                WorldMergeProgress.ReloadFromDisk();
                Check(WorldMergeProgress.Pollution == 70, "Current saved progress takes precedence over legacy progress.");

                const string oldSoul = "{\"version\":1,\"bossDefeated\":true,\"decision\":\"Contract\",\"assistTokens\":1}";
                string oldSoulPath = OldFile("soulbinder-v2.json", oldSoul);
                string soulPath = Path.Combine(root, "soulbinder-v2.json");
                Check(SoulbinderCheckpoint.Read(LibraryDataPaths.ReadPath(soulPath), out var record, out _) && record.assistTokens == 1,
                    "An old soulbinder decision remains readable.");
                record.decision = "Contain";
                record.assistTokens = 0;
                Check(SoulbinderCheckpoint.Write(soulPath, record, out _) && File.ReadAllText(oldSoulPath) == oldSoul,
                    "Updating a soulbinder decision preserves the legacy file.");

                const string oldCatalogue = "{\"books\":[{\"title\":\"Test memory\",\"text\":\"A synthetic bell.\",\"markdown\":false}]}";
                string oldCataloguePath = OldFile("MemoryLibrary/catalogue.json", oldCatalogue);
                Type catalogueType = typeof(BookCampaign).Assembly.GetType("ArcaneArchive.Knowledge.VisitorCatalogue", true);
                object catalogue = Activator.CreateInstance(catalogueType, Path.Combine(root, "MemoryLibrary"));
                var books = (Array)catalogueType.GetMethod("LoadSaved", BindingFlags.Public | BindingFlags.Instance).Invoke(catalogue, new object[] { 100 });
                Check(books.Length == 1 && File.ReadAllText(oldCataloguePath) == oldCatalogue, "The actual catalogue loader finds a synthetic legacy catalogue and preserves its original text.");

                string oldReport = OldFile("Riftwatch/seal-repair-report.txt", "Synthetic repair report");
                string oldBindings = OldFile("input-bindings.json", "{\"bindings\":[]}");
                Check(LibraryDataPaths.ReadPath(Path.Combine(root, "Riftwatch/seal-repair-report.txt")) == oldReport, "Legacy report path is available read-only.");
                Check(LibraryDataPaths.ReadPath(Path.Combine(root, "input-bindings.json")) == oldBindings, "Legacy input path is available read-only.");

                const string oldPrefs = "{\"entries\":[{\"key\":\"CloudMemoryLibrary.ReducedMotion\",\"value\":1}]}";
                string oldPrefsPath = OldFile("test-preferences.json", oldPrefs);
                Check(LibraryPreferences.GetInt("CloudMemoryLibrary.ReducedMotion") == 1, "The isolated preferences read a synthetic existing preference.");
                LibraryPreferences.SetInt("CloudMemoryLibrary.ReducedMotion", 0);
                LibraryPreferences.Save();
                Check(File.Exists(Path.Combine(root, "test-preferences.json")) && File.ReadAllText(oldPrefsPath) == oldPrefs,
                    "Test preference writes are confined to this profile and preserve the synthetic legacy settings.");

                Log("RESULT PASS (storage logic; real input and platform-specific preference migration require separate verification)");
            }
            catch (Exception error)
            {
                Log("RESULT FAIL " + error);
                throw;
            }
        }
    }
}
