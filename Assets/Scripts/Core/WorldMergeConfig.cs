using System;
using UnityEngine;

namespace ArcaneArchive.Core
{
    [Serializable]
    public sealed class WorldMergeLine
    {
        public string id;
        public string zh;
        public string en;
        public float start;
        public float end;
    }

    // Editable script/timing for the opening and rebirth sequences. Loaded from Resources/WorldMerge/opening.json.
    [Serializable]
    public sealed class WorldMergeConfig
    {
        public float openingDuration = 51.8f;
        public string warningZh = "污染值增高！传送中...";
        public string warningEn = "Contamination rising! Transferring...";
        public string corruptedTitleZh = "污染后的图书馆";
        public string corruptedTitleEn = "The Corrupted Library";
        public string gloriousTitleZh = "辉煌的图书馆";
        public string gloriousTitleEn = "The Glorious Library";
        public string irisRoleZh = "图书馆最后的管理意识  //  信号已接入";
        public string irisRoleEn = "LAST LIBRARY CONSCIOUSNESS  //  SIGNAL LINKED";
        public string irisRecoveryZh = "你把光带回来了。这里还有空着的书架……愿意留下一段你世界里的记忆吗？";
        public string irisRecoveryEn = "You brought the light back. There are still empty shelves here... would you leave a memory from your world?";
        public WorldMergeLine[] lines = Array.Empty<WorldMergeLine>();
        public float warningStart = 25.6f;
        public float glitchStart = 28.6f;
        public float collapseStart = 28.8f;
        public float collapseEnd = 31.85f;
        public float blackoutStart = 32f;
        public float blackoutEnd = 33f;
        public float reformStart = 33f;
        public float reformDuration = 6.5f;
        public float twistStart = 40.6f;
        public float twistDuration = 6.65f;
        public float darkHoldEnd = 51.2f;
        public float fadeOutEnd = 51.8f;
        public float rebirthDuration = 11.9f;
        public float rebirthBrightStart = 3.0f;
        public float rebirthBrightEnd = 7.6f;
        public float rebirthVoiceStart = 4.2f;
        public float rebirthTitleIn = 7.2f;
        public float rebirthTitleOut = 10.4f;
        public float rebirthVoiceEndFallback = 11.6f;

        public string Warning(bool english) => english ? warningEn : warningZh;
        public string CorruptedTitle(bool english) => english ? corruptedTitleEn : corruptedTitleZh;
        public string GloriousTitle(bool english) => english ? gloriousTitleEn : gloriousTitleZh;
        public string IrisRole(bool english) => english ? irisRoleEn : irisRoleZh;
        public string RecoveryText(bool english) => english ? irisRecoveryEn : irisRecoveryZh;
        public string LineText(WorldMergeLine line, bool english) => english ? line.en : line.zh;

        public static WorldMergeConfig Load()
        {
            var asset = Resources.Load<TextAsset>("WorldMerge/opening");
            if (asset)
            {
                try
                {
                    var loaded = JsonUtility.FromJson<WorldMergeConfig>(asset.text);
                    if (loaded != null && loaded.lines != null && loaded.lines.Length > 0) return loaded;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[WorldMerge] opening.json unreadable, using built-in timings: " + e.Message);
                }
            }
            return Defaults();
        }

        public static WorldMergeConfig Defaults()
        {
            var c = new WorldMergeConfig();
            c.lines = new[]
            {
                new WorldMergeLine { id = "01", start = 4.3f, end = 6.9f, zh = "……连上了。屏幕前的你，能听见吗？", en = "Connection established. Can you hear me, out there?" },
                new WorldMergeLine { id = "02", start = 7.0f, end = 9.3f, zh = "我是 IRIS，图书馆最后的管理者。", en = "I am IRIS, the last keeper of the library." },
                new WorldMergeLine { id = "03", start = 9.5f, end = 14.7f, zh = "很久以前，裂隙摧毁了这里。污染渗进每一页书，连时间也被扭曲了。", en = "Long ago, the rift destroyed this place. Corruption seeped into every page, and even time was twisted." },
                new WorldMergeLine { id = "04", start = 15.0f, end = 18.0f, zh = "有时，我还能看见阳光照在从前的书架上。", en = "Sometimes I can still see sunlight on the shelves as they were." },
                new WorldMergeLine { id = "05", start = 18.2f, end = 21.7f, zh = "你来自另一个世界。只有你能进入两界交汇的地方。", en = "You come from another world. Only you can enter where the two worlds meet." },
                new WorldMergeLine { id = "06", start = 21.9f, end = 25.2f, zh = "请净化这里，让图书馆重现昔日的辉煌。", en = "Please cleanse this place, and let the library shine as it once did." },
                new WorldMergeLine { id = "07", start = 26.2f, end = 32f, zh = "等等，信号……请别断开！我还……在……这……", en = "Wait, the signal... please do not disconnect! I am still... here..." }
            };
            return c;
        }
    }
}
