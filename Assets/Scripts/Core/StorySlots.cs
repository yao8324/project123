using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ArcaneArchive.Core
{
    public enum StoryCheckpoint
    {
        Opening, Prologue, Hall, Archive, Manual, Briefing, Aftermath, FilingMemory, Relay, RelayStory, Ending, Complete,
        WellEntrance, SoulConsole, ArchiveCarried, CoreTrace
    }

    [Serializable]
    public sealed class StorySlot
    {
        public int version = 1;
        public string id;
        public string created;
        public StoryCheckpoint checkpoint;
        public int chapter;
        public bool ward;
    }

    /// <summary>Story identity and safe checkpoints are independent of pollution and personal books.</summary>
    public static class StorySlots
    {
        private static StorySlot running;
        private static bool pendingSave;
        public static string WriteError { get; private set; }
        public static int UnreadableCount { get; private set; }
        private static string practiceRoot;
        private static string Folder => Path.Combine(LibraryDataPaths.Root, "Stories");
        private static string SelectedPath => Path.Combine(Folder, "selected-slot.txt");
        public static string ReadError { get; private set; }
        public static StorySlot Running => running;
        public static string RunRoot => running != null ? Path.Combine(Folder, running.id) : practiceRoot ?? LibraryDataPaths.Root;
        public static string SelectedReportPath => Selected is StorySlot slot ? Path.Combine(Folder, slot.id, "Riftwatch", "seal-repair-report.txt") : Path.Combine(LibraryDataPaths.Root,"Riftwatch","seal-repair-report.txt");

        public static StorySlot Selected
        {
            get
            {
                ReadError = null;
                if (!File.Exists(SelectedPath)) return null;
                try { return Read(File.ReadAllText(SelectedPath).Trim()); }
                catch (Exception error) when (IsStorageError(error))
                {
                    ReadError = error.Message;
                    return null;
                }
            }
        }

        public static StorySlot Create()
        {
            var slot = new StorySlot { id = Guid.NewGuid().ToString("N"), created = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'"), checkpoint = StoryCheckpoint.Opening };
            Save(slot);
            Select(slot.id);
            running = slot;
            pendingSave = false;
            WriteError = null;
            practiceRoot = null;
            return slot;
        }

        public static bool TryCreate(out StorySlot slot)
        {
            try { slot = Create(); return true; }
            catch (Exception error) when (IsStorageError(error)) { WriteError = error.Message; slot = null; return false; }
        }

        public static bool ContinueSelected()
        {
            var slot = Selected;
            if (slot == null) return false;
            running = slot;
            pendingSave = false;
            WriteError = null;
            practiceRoot = null;
            return true;
        }

        public static void Select(string id)
        {
            Read(id);
            Directory.CreateDirectory(Folder);
            WriteAtomic(SelectedPath, id);
        }

        public static bool TrySelect(string id)
        {
            try { Select(id); WriteError = null; return true; }
            catch (Exception error) when (IsStorageError(error)) { WriteError = error.Message; return false; }
        }

        public static IReadOnlyList<StorySlot> All()
        {
            UnreadableCount = 0;
            if (!Directory.Exists(Folder)) return Array.Empty<StorySlot>();
            var slots = new List<StorySlot>();
            string[] directories;
            try { directories = Directory.GetDirectories(Folder); }
            catch (Exception error) when (IsStorageError(error)) { ReadError = error.Message; UnreadableCount = 1; return slots; }
            foreach (string directory in directories)
            {
                try { slots.Add(Read(Path.GetFileName(directory))); }
                catch (Exception error) when (IsStorageError(error))
                {
                    UnreadableCount++;
                    // Keep corrupt directories available for recovery. Never guess their chapter from pollution.
                    Debug.LogWarning("[The Sixth Chime] Story slot cannot be read: " + Path.GetFileName(directory));
                }
            }
            return slots.OrderByDescending(slot => slot.created, StringComparer.Ordinal).ToArray();
        }

        public static bool Record(StoryCheckpoint checkpoint, int chapter, bool ward)
        {
            if (running == null) return false;
            if (running.checkpoint == StoryCheckpoint.Complete) return Flush();
            running = new StorySlot { id = running.id, created = running.created, checkpoint = checkpoint, chapter = chapter, ward = ward };
            pendingSave = true;
            return Flush();
        }

        /// <summary>Retry the current checkpoint atomically. The previous durable checkpoint survives a failure.</summary>
        public static bool Flush()
        {
            if (!pendingSave || running == null) return true;
            try
            {
                Save(running);
                pendingSave = false;
                WriteError = null;
                return true;
            }
            catch (Exception error) when (IsStorageError(error))
            {
                WriteError = error.Message;
                Debug.LogWarning("[The Sixth Chime] Story checkpoint remains unsaved: " + error.GetType().Name);
                return false;
            }
        }

        private static bool IsStorageError(Exception error) => error is IOException || error is InvalidDataException ||
            error is ArgumentException || error is UnauthorizedAccessException || error is NotSupportedException;

        public static void BeginPractice()
        {
            running = null;
            pendingSave = false;
            WriteError = null;
            practiceRoot = Path.Combine(LibraryDataPaths.Root, "Practice", Guid.NewGuid().ToString("N"));
        }

        public static void EndRun()
        {
            running = null;
            pendingSave = false;
            WriteError = null;
            practiceRoot = null;
        }

        public static string Clock(StorySlot slot)
        {
            if (slot == null || slot.checkpoint == StoryCheckpoint.Opening) return "05:50";
            if (slot.checkpoint == StoryCheckpoint.Complete || slot.checkpoint == StoryCheckpoint.Ending) return "06:01";
            int completedRelays = slot.chapter + (slot.checkpoint == StoryCheckpoint.RelayStory || slot.checkpoint == StoryCheckpoint.Ending ? 1 : 0);
            return completedRelays switch { 1 => "05:53", 2 => "05:56", 3 => "05:59", _ => "05:50" };
        }

        public static string Describe(StorySlot slot)
        {
            if (slot == null) return "";
            string battle = slot.chapter switch { 0 => LibraryLanguage.L("井底", "The Well"), 1 => LibraryLanguage.L("封锁环", "Lock Ring"), _ => LibraryLanguage.L("圣堂", "Sanctuary") };
            string node = slot.checkpoint switch
            {
                StoryCheckpoint.Opening => LibraryLanguage.L("IRIS 求救", "IRIS's call"),
                StoryCheckpoint.Prologue => LibraryLanguage.L("灾变档案", "Disaster record"),
                StoryCheckpoint.Hall => LibraryLanguage.L("寻找维护手册", "Find the maintenance manual"),
                StoryCheckpoint.Archive or StoryCheckpoint.Manual => LibraryLanguage.L("维护手册", "Maintenance manual"),
                StoryCheckpoint.WellEntrance => LibraryLanguage.L("井口 · 准备下井", "Well entrance"),
                StoryCheckpoint.SoulConsole => LibraryLanguage.L("井底 · 北侧控制台", "Well · North console"),
                StoryCheckpoint.ArchiveCarried => LibraryLanguage.L("大厅 · 手持现场记录", "Hall · Carrying field record"),
                StoryCheckpoint.CoreTrace => LibraryLanguage.L("核心 · 最后一笔", "Core · The last stroke"),
                StoryCheckpoint.Briefing => battle,
                StoryCheckpoint.Aftermath => battle + LibraryLanguage.L(" · 战后", " · After the battle"),
                StoryCheckpoint.FilingMemory => LibraryLanguage.L("封藏现场记忆", "Archive the field memory"),
                StoryCheckpoint.Relay => LibraryLanguage.L("中继站前", "Before the relay"),
                StoryCheckpoint.RelayStory => LibraryLanguage.L("中继站已接通", "Relay restored"),
                StoryCheckpoint.Ending => LibraryLanguage.L("终幕签字前", "Before the final signature"),
                StoryCheckpoint.Complete => LibraryLanguage.L("辉煌的图书馆", "The Glorious Library"),
                _ => ""
            };
            return node;
        }

        private static StorySlot Read(string id)
        {
            if (!Guid.TryParseExact(id, "N", out _)) throw new InvalidDataException("Invalid story slot identity.");
            string path = Path.Combine(Folder, id, "story.json");
            var slot = JsonUtility.FromJson<StorySlot>(File.ReadAllText(path));
            if (slot == null || slot.id != id || slot.version != 1 || slot.chapter < 0 || slot.chapter > 2 ||
                !Enum.IsDefined(typeof(StoryCheckpoint), slot.checkpoint))
                throw new InvalidDataException("Invalid story checkpoint; original slot retained.");
            return slot;
        }

        private static void Save(StorySlot slot)
        {
            string directory = Path.Combine(Folder, slot.id);
            Directory.CreateDirectory(directory);
            WriteAtomic(Path.Combine(directory, "story.json"), JsonUtility.ToJson(slot, true));
        }

        private static void WriteAtomic(string path, string contents)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, contents);
#if UNITY_EDITOR
                if (failWriteForTest) { LibraryDataPaths.RequireIsolatedTestRoot(); throw new IOException("Synthetic write failure"); }
#endif
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception error) when (IsStorageError(error)) { Debug.LogWarning("Could not remove a temporary story checkpoint."); }
            }
        }

#if UNITY_EDITOR
        private static bool failWriteForTest;
        public static void SetWriteFailureForTest(bool value)
        {
            LibraryDataPaths.RequireIsolatedTestRoot();
            failWriteForTest = value;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => EndRun();
    }
}
