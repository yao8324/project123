using System;
using System.Linq;
using ArcaneArchive.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    public static class SixthChimeOpeningRevision
    {
        public static void Run()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Art/ThreeBoss/Campaign.asset");
            if (!campaign) throw new InvalidOperationException("Campaign definition missing.");
            var prologue = campaign.prologueComic;
            var archive = campaign.archiveComic;
            var manual = campaign.manualComic;
            campaign.prologueTitle = "守望塔档案 · 灾变当夜";
            campaign.archiveTitle = "门后第三下";
            campaign.manualTitle = "《第一封印维护手册》";
            campaign.prologueComic = new[]
            {
                Panel(prologue[0], "档案旁白", "数百年前，守印人把异界生物封在塔下。后来塔上建起图书馆。巡检表换过很多本，最后一本，已经很久没人签字了。"),
                Panel(prologue[0], "档案旁白", "昨夜，地震撕开封印。居民已经撤离。修复小组进入主馆，仍有一人没有出来。"),
                Panel(prologue[1], "修复领队", "终于来了。会用盾吗？算了，站我前面。今天你当守望者。"),
                Panel(prologue[1], "IRIS · 耳边", "她刚才说“昨夜”，对吗？我听她说这句话，已经听了很多年。")
            };
            campaign.archiveComic = new[]
            {
                Panel(archive[0], "修复领队", "侧厅已经空了。书库那扇门卡死的时候，值班馆员还在里面。以前她隔着门听见我敲两下，总要补第三下。你听。"),
                Panel(archive[1], "馆员 · 传声印", "……书库……别拉……再过十分钟，就该开馆了……"),
                Panel(archive[0], "修复领队", "刚才这截，传声印已经放了六遍。我们得弄清她现在在哪儿。"),
                Panel(archive[1], "IRIS", "很多声音在这里都会重复。先给她留一句，她从来没听过的话。"),
                Panel(archive[0], "修复领队", "手册写着先做什么。最后那一笔往哪边走，只有门里那本簿子上还看得清。")
            };
            campaign.manualComic = new[]
            {
                Panel(manual[0], "", "外环：关闭三处被占据的锚点，阻止裂隙回流。去井底，解除缚魂者的控制。"),
                Panel(manual[0], "", "内环：接续封锁回路，校验守卫指令。去封锁环，恢复书库传声印。"),
                Panel(manual[0], "", "核心：最后一笔必须一气刻完。收笔方向见原始巡检簿。最后一幅图的箭头随烧焦的纸角缺失。")
            };
            campaign.prologue = string.Join("\n", campaign.prologueComic.Select(panel => panel.caption));
            campaign.archiveIntro = string.Join("\n", campaign.archiveComic.Select(panel => panel.caption));
            campaign.manual = string.Join("\n", campaign.manualComic.Select(panel => panel.caption));
            campaign.book.title = "第六声钟响  /  THE SIXTH CHIME";
            campaign.book.category = "回忆档案";
            campaign.book.summary = "图书馆已毁多年，门后的馆员却说，再过十分钟就该开馆了。接住求救，修复三重封印，把所有人带回黎明。";
            EditorUtility.SetDirty(campaign);
            EditorUtility.SetDirty(campaign.book);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CloudMemoryLibrary/Resources/WorldMerge/TheSixthChimeIcon.png");
            if (icon)
            {
                foreach (var target in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone })
                {
                    var sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
                    if (sizes.Length > 0) PlayerSettings.SetIcons(target, Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Any);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("SIXTH_CHIME_OPENING_REVISION completed dialogue and icon assets");
        }

        private static CampaignDefinition.ComicPanel Panel(CampaignDefinition.ComicPanel source, string speaker, string caption) =>
            new CampaignDefinition.ComicPanel { sheet = source.sheet, fullImage = source.fullImage, frame = source.frame, verticalCropOffset = source.verticalCropOffset, speaker = speaker, caption = caption };
    }
}
