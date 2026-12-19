using System;
using System.IO;
using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    public static class SixthChimeSlotVerification
    {
        public static void CheckOrders()
        {
            string report=Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(),"orders.txt");
            if(File.Exists(report)) throw new InvalidOperationException("Use fresh profile");
            void Assert(bool value,string note)
            {
                if(!value) throw new InvalidOperationException(note);
                File.AppendAllText(report,"PASS "+note+"\n");
            }
            foreach(var order in new[]{"012","120","201","210","021","102","late","none"})
            {
                StorySlots.Create();
                WorldMergeProgress.Load(null);
                Assert(WorldMergeProgress.Pollution==100,order+" clean");
                if(order=="late" || order=="none")
                    Assert(WorldMergeProgress.MarkRepair(0) && WorldMergeProgress.Pollution==70,order+" optional");
                if(order!="none")
                {
                    int count=0;
                    foreach(char letter in order=="late"?"210":order)
                    {
                        int i=letter-'0';
                        int shelf=WorldMergeProgress.Config.ShelfIndexForShard(i);
                        int before=WorldMergeProgress.Pollution;
                        Assert(WorldMergeProgress.Collect(i) && WorldMergeProgress.Select(i),order+" collect "+i);
                        WorldMergeProgress.ReloadFromDisk();
                        Assert(WorldMergeProgress.Selected==i && !WorldMergeProgress.Purify((shelf+1)%3),order+" mismatch "+i);
                        Assert(WorldMergeProgress.Purify(shelf) && !WorldMergeProgress.Purify(shelf),order+" restore "+i);
                        WorldMergeProgress.ReloadFromDisk();
                        int expected=Math.Min(before,++count==3?90:new[]{97,94,91}[i]);
                        Assert(WorldMergeProgress.Pollution==expected && WorldMergeProgress.IsUsed(i) && WorldMergeProgress.PurifiedShelfCount==count,order+" reload "+expected);
                    }
                }
                StorySlots.EndRun();
            }
            StorySlots.Create();
            WorldMergeProgress.Load(null);
            Assert(WorldMergeProgress.Collect(0) && WorldMergeProgress.Select(0),"prepare locked file");
            using(var locked=File.Open(WorldMergeProgress.SaveFilePath,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                Assert(!WorldMergeProgress.Collect(1) && !WorldMergeProgress.IsCollected(1) && !WorldMergeProgress.Select(-1) && WorldMergeProgress.Selected==0 && !WorldMergeProgress.Purify(0) && !WorldMergeProgress.MarkRepair(0) && !WorldMergeProgress.MarkFinalSeal() && WorldMergeProgress.Pollution==100,"locked file rollback");
            Assert(WorldMergeProgress.Purify(0),"retry after unlocking");
            File.AppendAllText(report,"RESULT PASS\n");
        }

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
            Check(StorySlots.ContinueSelected(), "Healthy story still opens alongside broken slot");
            foreach (string invalid in new[]{"", "{", "{}", JsonUtility.ToJson(new StorySlot{id=second.id, version=99})})
            {
                File.WriteAllText(corrupt,invalid);
                Check(StorySlots.All().Count==1 && File.ReadAllText(corrupt)==invalid,"Unreadable record isolated without rewriting");
            }
            if(Application.platform==RuntimePlatform.WindowsEditor)
            {
                string healthy=Path.Combine(root,"Stories",first.id,"story.json");
                string previous=File.ReadAllText(healthy);
                bool refused=false;
                using(var locked=File.Open(healthy,FileMode.Open,FileAccess.Read,FileShare.None))
                {
                    try { StorySlots.Record(StoryCheckpoint.Ending,2,true); }
                    catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { refused=true; }
                }
                Check(refused && File.ReadAllText(healthy)==previous && StorySlots.Running.checkpoint==StoryCheckpoint.RelayStory,
                    "Locked Windows save retains previous disk and running checkpoint");
            }
            else File.AppendAllText(result,"SKIP Windows file-sharing lock semantics; deterministic atomic write injection follows.\n");
            var previousCheckpoint=StorySlots.Running.checkpoint;
            string currentPath=Path.Combine(StorySlots.RunRoot,"story.json");
            string oldContents=File.ReadAllText(currentPath);
            StorySlots.SetWriteFailureForTest(true);
            try
            {
                Check(!StorySlots.TryRecord(StoryCheckpoint.Aftermath,1,true) && StorySlots.Running.checkpoint==previousCheckpoint && !string.IsNullOrEmpty(StorySlots.WriteError),"Injected checkpoint failure leaves the running durable state and exposes a retry.");
                Check(File.ReadAllText(currentPath)==oldContents && !StorySlots.Flush(),"Failed write and repeated retry preserve previous disk bytes.");
            }
            finally { StorySlots.SetWriteFailureForTest(false); }
            Check(StorySlots.Flush() && StorySlots.Selected.checkpoint==StoryCheckpoint.Aftermath,"Retry persists the pending checkpoint exactly once.");
            File.WriteAllText(Path.Combine(root,"Stories","selected-slot.txt"),"invalid-id");
            Check(StorySlots.Selected==null && !string.IsNullOrEmpty(StorySlots.ReadError) && StorySlots.All().Count==1 && StorySlots.UnreadableCount==1,"Invalid selection and malformed slot preserve the remaining healthy slot.");
            Check(StorySlots.TrySelect(first.id) && StorySlots.Selected.checkpoint==StoryCheckpoint.Aftermath,"A valid slot can be selected after recovery.");
            StorySlots.Record(StoryCheckpoint.Ending,2,true);
            WorldMergeProgress.Load(null);
            WorldMergeProgress.MarkRepair(0); WorldMergeProgress.MarkRepair(1); WorldMergeProgress.MarkRepair(2);
            Check(WorldMergeProgress.Pollution==10,"Before signature pollution remains ten.");
            StorySlots.SetWriteFailureForTest(true);
            try
            {
                Check(!WorldMergeProgress.CommitEnding(2,true) && WorldMergeProgress.Pollution==10 && StorySlots.Selected.checkpoint==StoryCheckpoint.Ending,"Failed final checkpoint rolls back pollution and retains unsigned ending.");
                WorldMergeProgress.ReloadFromDisk();
                Check(WorldMergeProgress.Pollution==10,"Cold progress after failed signature remains ten.");
            }
            finally { StorySlots.SetWriteFailureForTest(false); }
            Check(WorldMergeProgress.CommitEnding(2,true) && WorldMergeProgress.Pollution==0 && StorySlots.Selected.checkpoint==StoryCheckpoint.Complete,"Successful retry commits zero and completed story.");
            WorldMergeProgress.ReloadFromDisk();
            Check(WorldMergeProgress.Pollution==0,"Completed story reload keeps final seal.");
            StorySlots.Create();
            Directory.CreateDirectory(Path.GetDirectoryName(WorldMergeProgress.SaveFilePath));
            File.WriteAllText(WorldMergeProgress.SaveFilePath,"{broken progress");
            WorldMergeProgress.Load(null);
            Check(!WorldMergeProgress.Collect(0) && File.ReadAllText(WorldMergeProgress.SaveFilePath)=="{broken progress","Unreadable progress rejects writes and preserves source bytes.");
            File.AppendAllText(result, "RESULT PASS (checkpoint and isolation logic)\n");
        }
    }
}
