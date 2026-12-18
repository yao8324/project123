using System;
using System.IO;
using UnityEngine;

namespace ArcaneArchive.Core
{
    /// <summary>
    /// Resolves game data before any component can load or save it. Test processes must opt into
    /// a prepared directory; malformed test configuration fails closed instead of using player data.
    /// </summary>
    public static class LibraryDataPaths
    {
        public const string TestRootVariable = "SIXTH_CHIME_TEST_ROOT";
        public const string TestMarker = ".sixth-chime-test-root";
        public const string TestMarkerContents = "The Sixth Chime isolated test profile";

        public static bool IsTest => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestRootVariable));

        public static string Root => IsTest ? RequireIsolatedTestRoot() : Application.persistentDataPath;

        public static string RequireIsolatedTestRoot()
        {
            string configured = Environment.GetEnvironmentVariable(TestRootVariable);
            if (string.IsNullOrWhiteSpace(configured) || !Path.IsPathRooted(configured))
                throw new InvalidOperationException("Set " + TestRootVariable + " to a prepared absolute test directory before running a probe.");

            string root = Path.GetFullPath(configured).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string playerRoot = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (ContainsPath(root, playerRoot) || ContainsPath(playerRoot, root))
                throw new InvalidOperationException("The test directory overlaps Unity's player data directory.");

            var directory = new DirectoryInfo(root);
            bool insideEvidence = false;
            for (var parent = directory; parent != null; parent = parent.Parent)
            {
                if (!parent.Exists || (parent.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Test directories must already exist and must not contain filesystem links.");
                if (parent.Name == "TheSixthChime" && parent.Parent?.Name == "Logs" && parent.FullName != directory.FullName)
                    insideEvidence = true;
            }

            string marker = Path.Combine(root, TestMarker);
            if (!insideEvidence || !File.Exists(marker) || (File.GetAttributes(marker) & FileAttributes.ReparsePoint) != 0 ||
                File.ReadAllText(marker).Trim() != TestMarkerContents)
                throw new InvalidOperationException("The test root must be a prepared profile beneath Logs/TheSixthChime with a valid isolation marker.");

            return root;
        }

        // The original product used the same company and a different product-directory name.
        // Resolving legacy files never copies or changes them. Each writer uses the current root.
        public static string ReadPath(string currentPath)
        {
            return ResolveCompatibleReadPath(currentPath, Root, LegacyRoot);
        }

        public static string LegacyDirectoryFor(string currentDirectory)
        {
            string candidate = LegacyPath(currentDirectory, Root, LegacyRoot);
            return candidate != null && Directory.Exists(candidate) ? candidate : null;
        }

        private static string LegacyRoot => IsTest
            ? Path.Combine(Root, ".legacy-player-data")
            : Path.Combine(Path.GetDirectoryName(Root), "Riftwatch");

        public static string ResolveCompatibleReadPath(string currentPath, string root, string legacyRoot)
        {
            if (File.Exists(currentPath)) return currentPath;
            string legacyPath = LegacyPath(currentPath, root, legacyRoot);
            return legacyPath != null && File.Exists(legacyPath) ? legacyPath : currentPath;
        }

        private static string LegacyPath(string currentPath, string root, string legacyRoot)
        {
            string target = Path.GetFullPath(currentPath);
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            legacyRoot = Path.GetFullPath(legacyRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!ContainsPath(root, target) || root == target || string.Equals(root, legacyRoot, StringComparison.OrdinalIgnoreCase))
                return null;
            return Path.Combine(legacyRoot, target.Substring(root.Length + 1));
        }

        public static string SaveOverride(string defaultName, string overridePath)
        {
            if (string.IsNullOrWhiteSpace(overridePath)) return Path.Combine(Root, defaultName);
            string testRoot = RequireIsolatedTestRoot();
            string fullPath = Path.GetFullPath(overridePath);
            if (!ContainsPath(testRoot, fullPath) || fullPath == testRoot)
                throw new InvalidOperationException("A test save override must be contained in the isolated profile.");
            return fullPath;
        }

        private static bool ContainsPath(string ancestor, string candidate)
        {
            return string.Equals(ancestor, candidate, StringComparison.OrdinalIgnoreCase) ||
                   candidate.StartsWith(ancestor + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
