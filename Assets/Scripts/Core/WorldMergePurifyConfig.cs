using System;
using UnityEngine;

namespace ArcaneArchive.Core
{
    [Serializable]
    public class PurifyShardDef
    {
        public string id, nameZh, nameEn, memoryZh, memoryEn, shelfId, color;
        public float x, y, z;
    }

    [Serializable]
    public class PurifyShelfDef
    {
        public string id, nameZh, nameEn, restoreZh, restoreEn;
        public float x, z, yaw;
    }

    [Serializable]
    public class PurifyNodeDef
    {
        public string id;
        public int target;
    }

    // Editable data for the purification example: shard names/memories/positions, shelf positions and pollution nodes.
    public sealed class WorldMergePurifyConfig
    {
        public string hallScene = "IMMonster_ThreeBoss_Book";
        public float collectibleRange = 3.6f;
        public float inspectAimDegrees = 9f;
        public float shelfRange = 3.4f;
        public float shelfAimDegrees = 16f;
        public PurifyNodeDef[] nodes = new PurifyNodeDef[0];
        public PurifyShardDef[] shards = new PurifyShardDef[0];
        public PurifyShelfDef[] shelves = new PurifyShelfDef[0];

        public static WorldMergePurifyConfig Load()
        {
            var asset = Resources.Load<TextAsset>("WorldMerge/purify");
            if (asset != null)
            {
                try
                {
                    var loaded = JsonUtility.FromJson<WorldMergePurifyConfig>(asset.text);
                    if (loaded != null && loaded.shards != null && loaded.shards.Length > 0 &&
                        loaded.shelves != null && loaded.shelves.Length > 0 && loaded.nodes != null && loaded.nodes.Length > 0)
                        return loaded;
                }
                catch (Exception error)
                {
                    Debug.LogWarning("[WorldMerge] purify.json could not be parsed, using built-in defaults: " + error.Message);
                }
            }
            return Defaults();
        }

        public static WorldMergePurifyConfig Defaults()
        {
            return new WorldMergePurifyConfig
            {
                nodes = new[]
                {
                    new PurifyNodeDef { id = "side1", target = 97 },
                    new PurifyNodeDef { id = "side2", target = 94 },
                    new PurifyNodeDef { id = "side3", target = 91 },
                    new PurifyNodeDef { id = "sideAll", target = 90 },
                    new PurifyNodeDef { id = "repair1", target = 70 },
                    new PurifyNodeDef { id = "repair2", target = 40 },
                    new PurifyNodeDef { id = "repair3", target = 10 },
                    new PurifyNodeDef { id = "finalSeal", target = 0 }
                },
                shards = new[]
                {
                    new PurifyShardDef { id = "dawn", nameZh = "晨光碎片", nameEn = "Dawnlight Shard", memoryZh = "小时候，奶奶总把清晨第一缕阳光留在我的书桌上。", memoryEn = "As a child, I remember Grandma leaving the first morning sunlight on my desk.", shelfId = "west_dawn", color = "#FFD27A", x = -2.9f, y = 1.02f, z = 6.55f },
                    new PurifyShardDef { id = "lullaby", nameZh = "摇篮曲碎片", nameEn = "Lullaby Shard", memoryZh = "母亲哼过的摇篮曲，我至今还记得每一句歌词。", memoryEn = "I still remember every line of the lullaby my mother hummed to me.", shelfId = "east_lullaby", color = "#8FD8FF", x = 2.9f, y = 1.02f, z = 5.75f },
                    new PurifyShardDef { id = "paperbridge", nameZh = "纸桥碎片", nameEn = "Paper Bridge Shard", memoryZh = "我用旧试卷叠了一座纸桥，它真的撑住了一枚硬币。", memoryEn = "I folded a bridge from old test papers, and it really held a coin.", shelfId = "west_bridge", color = "#FFA9C8", x = -2.85f, y = 1.02f, z = 4.75f }
                },
                shelves = new[]
                {
                    new PurifyShelfDef { id = "west_dawn", nameZh = "西侧旧书架 · 晨读", nameEn = "West Shelf · Morning Reading", restoreZh = "黑纹退去，散落的旧书重新装订，台灯亮起。", restoreEn = "The dark veins recede, the scattered books are rebound, and the lamp comes on.", x = -4.05f, z = 6.45f, yaw = 90f },
                    new PurifyShelfDef { id = "east_lullaby", nameZh = "东侧旧书架 · 童谣", nameEn = "East Shelf · Lullabies", restoreZh = "红光熄灭，缺页的童谣集补全，暖灯亮起。", restoreEn = "The red light goes out, the missing pages are restored, and a warm lamp glows.", x = 4.05f, z = 5.35f, yaw = -90f },
                    new PurifyShelfDef { id = "west_bridge", nameZh = "西侧旧书架 · 手工", nameEn = "West Shelf · Handcraft", restoreZh = "黑纹消散，压皱的手工书重新装订，台灯点亮。", restoreEn = "The dark veins dissolve, the creased handcraft books are rebound, and the lamp is lit.", x = -4.05f, z = 4.35f, yaw = 90f }
                }
            };
        }

        public static bool English => LibraryLanguage.IsEnglish;
        public static string Pick(string zh, string en) => LibraryLanguage.IsEnglish ? en : zh;

        public string ShardName(int index) => Pick(shards[index].nameZh, shards[index].nameEn);
        public string ShardMemory(int index) => Pick(shards[index].memoryZh, shards[index].memoryEn);
        public string ShelfName(int index) => Pick(shelves[index].nameZh, shelves[index].nameEn);
        public string ShelfRestore(int index) => Pick(shelves[index].restoreZh, shelves[index].restoreEn);

        public int ShelfIndexForShard(int shardIndex)
        {
            if (shards == null || shelves == null || shardIndex < 0 || shardIndex >= shards.Length) return -1;
            string shelfId = shards[shardIndex].shelfId;
            for (int i = 0; i < shelves.Length; i++) if (shelves[i].id == shelfId) return i;
            return -1;
        }

        public int ShardIndexForShelf(int shelfIndex)
        {
            if (shards == null || shelves == null || shelfIndex < 0 || shelfIndex >= shelves.Length) return -1;
            string shelfId = shelves[shelfIndex].id;
            for (int i = 0; i < shards.Length; i++) if (shards[i].shelfId == shelfId) return i;
            return -1;
        }

        public static Color ParseColor(string hex, Color fallback)
        {
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var color) ? color : fallback;
        }
    }
}
