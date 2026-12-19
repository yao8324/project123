using System;
using System.IO;
using UnityEngine;

namespace ArcaneArchive.Core
{
    [Serializable]
    public class PurifySave
    {
        public bool[] shelvesPurified = new bool[0];
        public bool[] shardCollected = new bool[0];
        public bool[] shardUsed = new bool[0];
        public int selected = -1;
        public bool repair1;
        public bool repair2;
        public bool repair3;
        public bool finalSeal;
    }

    // Node-based pollution and shard inventory. Every node is an idempotent flag that pins pollution to its
    // configured target (or lower), so repeated calls never subtract twice. Saved separately from all other data.
    public static class WorldMergeProgress
    {
        public const int Initial = 100;
        private static WorldMergePurifyConfig config;
        private static PurifySave save;
        private static bool loaded;
        private static bool unreadableProgress;
        private static string SavePath => Path.Combine(StorySlots.RunRoot, "WorldMerge", "purify-progress.json");

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            config = null;
            save = null;
            loaded = false;
            unreadableProgress=false;
            Changed = null;
        }

        public static string SaveFilePath => SavePath;
        public static WorldMergePurifyConfig Config => config;

        public static void Load(WorldMergePurifyConfig cfg)
        {
            config = cfg ?? WorldMergePurifyConfig.Load();
            ReloadFromDisk();
        }

        public static void ReloadFromDisk()
        {
            PurifySave disk = null;
            unreadableProgress=false;
            try
            {
                string readPath = LibraryDataPaths.ReadPath(SavePath);
                if (File.Exists(readPath))
                {
                    string json=File.ReadAllText(readPath);
                    if(string.IsNullOrWhiteSpace(json)||!json.TrimEnd().EndsWith("}")||!json.Contains("\"shelvesPurified\""))throw new InvalidDataException("Incomplete restoration progress.");
                    disk=JsonUtility.FromJson<PurifySave>(json);
                    if(disk==null)throw new InvalidDataException("Unreadable restoration progress.");
                }
            }
            catch (Exception error)
            {
                unreadableProgress=true;
                Debug.LogWarning("[WorldMerge] Restoration progress could not be read; original file retained: " + error.GetType().Name);
            }
            save = Normalize(disk, config);
            // A completed story checkpoint is the commit record for the final seal. If the process stopped
            // between the progress write and checkpoint write, an Ending slot can still sign and retry.
            if(StorySlots.Running!=null)save.finalSeal=StorySlots.Running.checkpoint==StoryCheckpoint.Complete;
            loaded = true;
            Changed?.Invoke();
        }

        private static PurifySave Normalize(PurifySave source, WorldMergePurifyConfig cfg)
        {
            var result = new PurifySave();
            int shelfCount = cfg != null && cfg.shelves != null ? cfg.shelves.Length : 0;
            int shardCount = cfg != null && cfg.shards != null ? cfg.shards.Length : 0;
            result.shelvesPurified = new bool[shelfCount];
            result.shardCollected = new bool[shardCount];
            result.shardUsed = new bool[shardCount];
            if (source != null)
            {
                if (source.shelvesPurified != null)
                    for (int i = 0; i < shelfCount && i < source.shelvesPurified.Length; i++) result.shelvesPurified[i] = source.shelvesPurified[i];
                if (source.shardCollected != null)
                    for (int i = 0; i < shardCount && i < source.shardCollected.Length; i++) result.shardCollected[i] = source.shardCollected[i];
                if (source.shardUsed != null)
                    for (int i = 0; i < shardCount && i < source.shardUsed.Length; i++) result.shardUsed[i] = source.shardUsed[i];
                result.repair1 = source.repair1;
                result.repair2 = source.repair2;
                result.repair3 = source.repair3;
                result.finalSeal = source.finalSeal;
                result.selected = source.selected;
            }
            for (int i = 0; i < shardCount; i++)
            {
                int shelf = cfg.ShelfIndexForShard(i);
                if (shelf >= 0 && result.shelvesPurified[shelf]) result.shardUsed[i] = true;
                if (result.shardUsed[i]) result.shardCollected[i] = true;
            }
            if (result.selected < 0 || result.selected >= shardCount || !result.shardCollected[result.selected] || result.shardUsed[result.selected])
                result.selected = -1;
            return result;
        }

        private static bool Persist()
        {
            if(unreadableProgress)return false;
            string temporary=SavePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(temporary, JsonUtility.ToJson(save, true));
                if (File.Exists(SavePath)) File.Replace(temporary, SavePath, null);
                else File.Move(temporary, SavePath);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[WorldMerge] Purify progress could not be saved: " + error.Message);
                return false;
            }
            finally
            {
                try { if(File.Exists(temporary)) File.Delete(temporary); }
                catch(Exception error) when(error is IOException||error is UnauthorizedAccessException) { Debug.LogWarning("[WorldMerge] Temporary save retained."); }
            }
        }

        private static bool Ready => loaded && save != null && config != null;

        // ---- pollution ----
        public static int Pollution => Evaluate();

        public static int Evaluate()
        {
            int value = Initial;
            if (!Ready || config.nodes == null) return value;
            foreach (var node in config.nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.id)) continue;
                if (IsNodeSatisfied(node.id)) value = Mathf.Min(value, Mathf.Clamp(node.target, 0, 100));
            }
            return value;
        }

        public static bool IsNodeSatisfied(string id)
        {
            if (!Ready) return false;
            switch (id)
            {
                case "side1": return IsShelfPurified(0);
                case "side2": return IsShelfPurified(1);
                case "side3": return IsShelfPurified(2);
                case "sideAll": return config.shelves.Length > 0 && PurifiedShelfCount >= config.shelves.Length;
                case "repair1": return save.repair1;
                case "repair2": return save.repair2;
                case "repair3": return save.repair3;
                case "finalSeal": return save.finalSeal;
            }
            return false;
        }

        public static int NodeTarget(string id)
        {
            if (config != null && config.nodes != null)
                foreach (var node in config.nodes)
                    if (node != null && node.id == id) return Mathf.Clamp(node.target, 0, 100);
            return Initial;
        }

        // ---- shards & shelves ----
        public static int PurifiedShelfCount
        {
            get
            {
                if (!Ready) return 0;
                int n = 0;
                foreach (bool done in save.shelvesPurified) if (done) n++;
                return n;
            }
        }

        public static int CollectedCount
        {
            get
            {
                if (!Ready) return 0;
                int n = 0;
                for (int i = 0; i < save.shardCollected.Length; i++) if (save.shardCollected[i] && !save.shardUsed[i]) n++;
                return n;
            }
        }

        public static bool IsShelfPurified(int shelfIndex) => Ready && shelfIndex >= 0 && shelfIndex < save.shelvesPurified.Length && save.shelvesPurified[shelfIndex];
        public static bool IsCollected(int shardIndex) => Ready && shardIndex >= 0 && shardIndex < save.shardCollected.Length && save.shardCollected[shardIndex];
        public static bool IsUsed(int shardIndex) => Ready && shardIndex >= 0 && shardIndex < save.shardUsed.Length && save.shardUsed[shardIndex];
        public static bool IsShardAvailable(int shardIndex) => IsCollected(shardIndex) && !IsUsed(shardIndex);
        public static int Selected => Ready ? save.selected : -1;
        public static bool IsSelected(int shardIndex) => Selected == shardIndex && IsShardAvailable(shardIndex);

        public static bool Select(int shardIndex)
        {
            if (!Ready) return false;
            int wanted = shardIndex >= 0 && IsShardAvailable(shardIndex) ? shardIndex : -1;
            if (save.selected == wanted) return false;
            int prior = save.selected;
            save.selected = wanted;
            if (!Persist()) { save.selected=prior; return false; }
            Changed?.Invoke();
            return true;
        }

        public static bool Collect(int shardIndex)
        {
            if (!Ready || shardIndex < 0 || shardIndex >= save.shardCollected.Length) return false;
            if (save.shardCollected[shardIndex] || save.shardUsed[shardIndex]) return false;
            int shelf = config.ShelfIndexForShard(shardIndex);
            if (shelf >= 0 && save.shelvesPurified[shelf]) return false;
            save.shardCollected[shardIndex] = true;
            if (!Persist()) { save.shardCollected[shardIndex]=false; return false; }
            Changed?.Invoke();
            return true;
        }

        // Returns true only when the shelf is actually purified; any invalid request leaves inventory untouched.
        public static bool Purify(int shelfIndex)
        {
            if (!Ready || shelfIndex < 0 || shelfIndex >= save.shelvesPurified.Length) return false;
            if (save.shelvesPurified[shelfIndex]) return false;
            int shard = config.ShardIndexForShelf(shelfIndex);
            if (shard < 0 || !save.shardCollected[shard] || save.shardUsed[shard]) return false;
            if (save.selected != shard) return false;
            save.shelvesPurified[shelfIndex] = true;
            save.shardUsed[shard] = true;
            save.selected = -1;
            if (!Persist())
            {
                save.shelvesPurified[shelfIndex] = false;
                save.shardUsed[shard] = false;
                save.selected = shard;
                return false;
            }
            Changed?.Invoke();
            return true;
        }

        // ---- main-line repair nodes ----
        public static bool MarkRepair(int chapterIndex)
        {
            if (config == null || save == null) Load(null);
            if (!Ready) return false;
            bool changed = false;
            if (chapterIndex == 0 && !save.repair1) { save.repair1 = true; changed = true; }
            else if (chapterIndex == 1 && !save.repair2) { save.repair2 = true; changed = true; }
            else if (chapterIndex == 2 && !save.repair3) { save.repair3 = true; changed = true; }
            if (!changed) return false;
            if (!Persist())
            {
                if(chapterIndex==0) save.repair1=false;
                else if(chapterIndex==1) save.repair2=false;
                else save.repair3=false;
                return false;
            }
            Changed?.Invoke();
            return true;
        }

        public static bool CommitEnding(int chapter,bool ward)
        {
            if(!Ready)Load(null);
            if(!Ready||StorySlots.Running==null||!StorySlots.Flush())return false;
            if(StorySlots.Running.checkpoint==StoryCheckpoint.Complete)return true;
            bool before=save.finalSeal;
            save.finalSeal=true;
            if(!Persist()){save.finalSeal=before;return false;}
            try { StorySlots.Record(StoryCheckpoint.Complete,chapter,ward); }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException)
            {
                // The previous slot is still authoritative. Roll back the progress file if possible.
                // Reload also reconciles the final flag, covering interruption before this rollback.
                save.finalSeal=before;
                Persist();
                return false;
            }
            Changed?.Invoke();
            return true;
        }

        public static bool MarkFinalSeal()
        {
            if (config == null || save == null) Load(null);
            if (!Ready || save.finalSeal) return false;
            save.finalSeal = true;
            if(!Persist()) { save.finalSeal=false; return false; }
            Changed?.Invoke();
            return true;
        }
    }
}
