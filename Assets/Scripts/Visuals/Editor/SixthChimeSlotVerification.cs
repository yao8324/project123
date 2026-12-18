using System;
using System.IO;
using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    public static class SixthChimeSlotVerification
    {
        public static void Run()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string result = Path.Combine(root, "slot-verification.txt");
            if (File.Exists(result)) throw new InvalidOperationException("Prepare a new test profile.");
            void Check(bool condition, string text)
            {
                if (!condition) throw new InvalidOperationException("FAIL " + text);
                File.AppendAllText(result, "PASS " + text + "\n");
                Debug.Log("PASS " + text);
            }
            var first = StorySlots.Create();
            WorldMergeProgress.Load(null);
            Check(WorldMergeProgress.Pollution == 100 && WorldMergeProgress.CollectedCount == 0, "A new slot starts clean.");
            Check(WorldMergeProgress.Collect(0) && WorldMergeProgress.Collect(1) && WorldMergeProgress.Select(1), "Two shards and the selected shard save in the first slot.");
            StorySlots.Record(StoryCheckpoint.Hall, 0, false);
            string originalFile = WorldMergeProgress.SaveFilePath;
            string before = File.ReadAllText(originalFile);
            StorySlots.EndRun();
            Check(StorySlots.ContinueSelected() && StorySlots.Running.checkpoint == StoryCheckpoint.Hall, "Continue resolves the explicit saved checkpoint.");
            WorldMergeProgress.Load(null);
            Check(WorldMergeProgress.CollectedCount == 2 && WorldMergeProgress.Selected == 1, "Inventory and selection reload when continuing.");
            var second = StorySlots.Create();
            WorldMergeProgress.Load(null);
            Check(first.id != second.id && StorySlots.All().Count == 2 && WorldMergeProgress.Pollution == 100 && WorldMergeProgress.CollectedCount == 0, "New story creates a separately selectable slot with fresh pollution.");
            Check(File.ReadAllText(originalFile) == before, "Creating another slot preserves the first slot byte for byte.");
            StorySlots.Select(first.id);
            Check(StorySlots.ContinueSelected(), "Old slot can be selected and continued.");
            WorldMergeProgress.Load(null);
            Check(WorldMergeProgress.CollectedCount == 2, "Returning to the first slot restores both shards.");
            StorySlots.BeginPractice();
            WorldMergeProgress.Load(null);
            WorldMergeProgress.MarkRepair(0);
            StorySlots.EndRun();
            StorySlots.Select(first.id);
            StorySlots.ContinueSelected();
            WorldMergeProgress.Load(null);
            Check(WorldMergeProgress.Pollution == 100 && File.ReadAllText(originalFile) == before, "Practice writes cannot alter the selected story's data.");
            StorySlots.Record(StoryCheckpoint.RelayStory, 0, false);
            Check(StorySlots.Clock(StorySlots.Selected) == "05:53", "The cover clock follows a chapter checkpoint rather than pollution.");
            StorySlots.Select(second.id);
            string corrupt = Path.Combine(root, "Stories", second.id, "story.json");
            File.WriteAllText(corrupt, "synthetic unreadable record");
            Check(StorySlots.Selected == null && !string.IsNullOrEmpty(StorySlots.ReadError) && File.ReadAllText(corrupt) == "synthetic unreadable record", "Malformed slots are preserved and do not advertise Continue.");
            StorySlots.Select(first.id);
            File.AppendAllText(result, "RESULT PASS (checkpoint and isolation logic)\n");
        }
    }
}
