using System;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Visuals;
using UnityEngine;

namespace ArcaneArchive.Core
{
    [CreateAssetMenu(menuName="Arcane Archive/Book Campaign")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        [Serializable] public sealed class Chapter
        {
            public string title;
            public string externalScene;
            [TextArea(3,12)] public string introduction, aftermath;
            public string repairTask;
            [TextArea(2,5)] public string repairDetail;
            public Vector2 relayOffset;
            public BossDefinition combat;
            public BossArena arena;
            public KnightDefinition knight;
        }
        public DemoBookRecord book;
        public Chapter[] chapters;
        public string prologueTitle;
        [TextArea(3,12)] public string prologue;
        public string archiveTitle;
        [TextArea(3,8)] public string archiveIntro;
        public string manualTitle;
        [TextArea(3,8)] public string manual;
        public Material sealStone;
        public string endingTitle;
        [TextArea(5,20)] public string ending;
        public string reportTitle;
        [TextArea(3,8)] public string report;
    }
}
