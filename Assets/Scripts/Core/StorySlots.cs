using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ArcaneArchive.Core
{
    public enum StoryCheckpoint
    {
        Opening, Prologue, Hall, Archive, Manual, Briefing, Aftermath, FilingMemory, Relay, RelayStory, Ending, Complete, Well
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
        public bool farewellSeen;
    }

    /// <summary>Story identity and safe checkpoints are independent of pollution and personal books.</summary>
    public static class StorySlots
    {
        private static StorySlot running;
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
                catch (Exception error) when (error is InvalidDataException || error is IOException || error is ArgumentException || error is UnauthorizedAccessException)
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
            practiceRoot = null;
            return slot;
        }

        public static bool ContinueSelected()
        {
            var slot = Selected;
            if (slot == null) return false;
            running = slot;
            practiceRoot = null;
            return true;
        }

        public static void MarkFarewellSeen(string id)
        {
            var slot = Read(id);
            if (slot.checkpoint != StoryCheckpoint.Complete || slot.farewellSeen) return;
            slot.farewellSeen = true;
            Save(slot);
            if (running?.id == id) running.farewellSeen = true;
        }

        public static void Select(string id)
        {
            Read(id);
            Directory.CreateDirectory(Folder);
            WriteAtomic(SelectedPath, id);
        }

        public static IReadOnlyList<StorySlot> All()
        {
            if (!Directory.Exists(Folder)) return Array.Empty<StorySlot>();
            var slots = new List<StorySlot>();
            string[] folders;
            try { folders = Directory.GetDirectories(Folder); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            { ReadError = error.Message; return slots; }
            foreach (string directory in folders)
            {
                try { slots.Add(Read(Path.GetFileName(directory))); }
                catch (Exception error) when (error is InvalidDataException || error is IOException || error is ArgumentException || error is UnauthorizedAccessException)
                {
                    // Keep corrupt directories available for recovery. Never guess their chapter from pollution.
                    Debug.LogWarning("[The Sixth Chime] Story slot cannot be read: " + Path.GetFileName(directory));
                }
            }
            return slots.OrderByDescending(slot => slot.created, StringComparer.Ordinal).ToArray();
        }

        public static void Record(StoryCheckpoint checkpoint, int chapter, bool ward)
        {
            if (running == null || running.checkpoint == StoryCheckpoint.Complete) return;
            var next = new StorySlot { id = running.id, created = running.created, checkpoint = checkpoint, chapter = chapter, ward = ward };
            Save(next);
            running = next;
        }

        public static void BeginPractice()
        {
            running = null;
            practiceRoot = Path.Combine(LibraryDataPaths.Root, "Practice", Guid.NewGuid().ToString("N"));
        }

        public static void EndRun()
        {
            running = null;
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
            string chapter = slot.chapter switch {
                1 => LibraryLanguage.L("内环","Inner ring"),
                2 => LibraryLanguage.L("圣堂","Sanctuary"),
                _ => slot.checkpoint == StoryCheckpoint.Briefing || slot.checkpoint == StoryCheckpoint.Aftermath
                    ? LibraryLanguage.L("井底","Well") : LibraryLanguage.L("大厅","Hall")
            };
            string node = slot.checkpoint switch
            {
                StoryCheckpoint.Opening => LibraryLanguage.L("IRIS 求救", "IRIS's call"),
                StoryCheckpoint.Prologue => LibraryLanguage.L("灾变档案", "Disaster record"),
                StoryCheckpoint.Hall => LibraryLanguage.L("寻找维护手册", "Find the maintenance manual"),
                StoryCheckpoint.Archive or StoryCheckpoint.Manual => LibraryLanguage.L("维护手册", "Maintenance manual"),
                StoryCheckpoint.Well => LibraryLanguage.L("井口", "Well entrance"),
                StoryCheckpoint.Briefing => LibraryLanguage.L("战斗前", "Before battle"),
                StoryCheckpoint.Aftermath => LibraryLanguage.L("战后记录", "After the battle"),
                StoryCheckpoint.FilingMemory => LibraryLanguage.L("封藏现场记忆", "Archive the field memory"),
                StoryCheckpoint.Relay => LibraryLanguage.L("中继站前", "Before the relay"),
                StoryCheckpoint.RelayStory => LibraryLanguage.L("中继站已接通", "Relay restored"),
                StoryCheckpoint.Ending => LibraryLanguage.L("终幕签字前", "Before the final signature"),
                StoryCheckpoint.Complete => LibraryLanguage.L("辉煌的图书馆", "The Glorious Library"),
                _ => ""
            };
            return slot.checkpoint == StoryCheckpoint.Complete ? node : chapter + " · " + node;
        }

        private static StorySlot Read(string id)
        {
            if (!Guid.TryParseExact(id, "N", out _)) throw new InvalidDataException("Invalid story slot identity.");
            string path = Path.Combine(Folder, id, "story.json");
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json) || !json.TrimEnd().EndsWith("}") ||
                !json.Contains("\"version\"") || !json.Contains("\"checkpoint\""))
                throw new InvalidDataException("Incomplete story slot.");
            var slot = JsonUtility.FromJson<StorySlot>(json);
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
                if (!File.Exists(path)) { File.Move(temp, path); return; }
                // A scanner can momentarily hold the just-written checkpoint on Windows.
                // Retry only while both files still exist. Never delete the previous slot.
                for (int attempt=0; ; attempt++)
                {
                    try { File.Replace(temp, path, null); break; }
                    catch (IOException) when (attempt<4 && File.Exists(temp) && File.Exists(path))
                    { System.Threading.Thread.Sleep(10 << attempt); }
                }
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => EndRun();
    }
}
