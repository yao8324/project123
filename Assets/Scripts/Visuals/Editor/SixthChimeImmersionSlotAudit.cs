using System;
using System.IO;
using ArcaneArchive.Core;
using UnityEngine;
using UnityEditor;

namespace ArcaneArchive.Visuals.Editor
{
    /// <summary>Checks only fictional slots inside the prepared test root.</summary>
    public static class SixthChimeImmersionSlotAudit
    {
        public static void Fixed()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string evidence = Path.Combine(root, "immersion-slot-fixed.txt");
            void Check(bool ok, string message)
            {
                if (!ok) throw new InvalidOperationException(message);
                File.AppendAllText(evidence, "PASS " + message + "\n");
                Debug.Log("PASS " + message);
            }
            var first = StorySlots.Create();
            Check(StorySlots.Record(StoryCheckpoint.WellEntrance,0,false), "New WellEntrance can be stored without renumbering old checkpoints");
            Check((int)StoryCheckpoint.Complete == 11 && (int)StoryCheckpoint.WellEntrance == 12, "Legacy enum values preserved");
            string healthyPath = Path.Combine(root,"Stories",first.id,"story.json");
            string before = File.ReadAllText(healthyPath);
            var second = StorySlots.Create();
            string selected = Path.Combine(root,"Stories","selected-slot.txt");
            File.WriteAllText(selected,"invalid-id-fixture");
            Check(StorySlots.Selected == null && !string.IsNullOrEmpty(StorySlots.ReadError), "Invalid selection produces recovery text instead of throwing");
            foreach (string bytes in new[]{"", "{", "{\"version\":99}"})
            {
                string id=Guid.NewGuid().ToString("N");string dir=Path.Combine(root,"Stories",id);Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir,"story.json"),bytes);
                Check(StorySlots.All().Count==2 && StorySlots.UnreadableCount>0,"Healthy slots survive a malformed or incompatible record");
            }
            Check(StorySlots.TrySelect(first.id)&&StorySlots.ContinueSelected(),"Healthy old record remains selectable");
            StorySlots.SetWriteFailureForTest(true);
            try
            {
                Check(!StorySlots.Record(StoryCheckpoint.SoulConsole,0,false)&&!string.IsNullOrEmpty(StorySlots.WriteError),"Synthetic atomic write failure is visible");
                Check(File.ReadAllText(healthyPath)==before,"Previous durable checkpoint remains byte-for-byte intact");
                Check(!StorySlots.Flush(),"Save and exit cannot claim success while failure persists");
            }
            finally { StorySlots.SetWriteFailureForTest(false); }
            Check(StorySlots.Flush()&&StorySlots.Selected.checkpoint==StoryCheckpoint.SoulConsole,"Retry persists the current checkpoint");
            Check(StorySlots.TrySelect(second.id)&&StorySlots.ContinueSelected()&&StorySlots.Running.checkpoint==StoryCheckpoint.Opening,"New story still has its own independent state");
            File.AppendAllText(evidence,"RESULT PASS\n");
        }

        public static void Baseline()
        {
            SixthChimePhaseZeroVerification.Run();
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string evidence = Path.Combine(root, "immersion-slot-audit.txt");
            void Log(string message) { File.AppendAllText(evidence, message + "\n"); Debug.Log(message); }
            var healthy = StorySlots.Create();
            StorySlots.Record(StoryCheckpoint.Manual, 0, false);
            string selected = Path.Combine(root, "Stories", "selected-slot.txt");
            File.WriteAllText(selected, "invalid-id-fixture");
            try { Log("K05 invalid selected id: " + (StorySlots.Selected == null ? "returned null" : "returned a slot")); }
            catch (Exception error) { Log("K05 reproduced: invalid selected ID throws " + error.GetType().Name); }
            var bad = Guid.NewGuid().ToString("N");
            string badRoot = Path.Combine(root, "Stories", bad);
            Directory.CreateDirectory(badRoot);
            string badPath = Path.Combine(badRoot, "story.json");
            string incompatible = "{\"version\":99,\"id\":\"" + bad + "\",\"chapter\":0,\"checkpoint\":0}";
            File.WriteAllText(badPath, incompatible);
            try { Log("K05 list with incompatible slot: count " + StorySlots.All().Count); }
            catch (Exception error) { Log("K05 reproduced: one incompatible slot interrupts enumeration: " + error.GetType().Name); }
            Log("Healthy slot and incompatible raw bytes retained: " + (File.Exists(Path.Combine(root,"Stories",healthy.id,"story.json")) && File.ReadAllText(badPath) == incompatible));
            Log("Build scenes: " + string.Join(" | ", Array.ConvertAll(EditorBuildSettings.scenes, scene => (scene.enabled ? "enabled " : "disabled ") + scene.path)));
            Log("RESULT BASELINE OBSERVED");
        }
    }
}
