using System;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Visuals;
using UnityEngine;

namespace ArcaneArchive.Core
{
    [CreateAssetMenu(menuName="Arcane Archive/Book Campaign")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        [Serializable] public sealed class ComicPanel
        {
            public Texture2D sheet;
            public bool fullImage;
            [Range(0, 3)] public int frame;
            [Range(-.07f, .07f)] public float verticalCropOffset;
            public string speaker;
            [TextArea(2, 5)] public string caption;
        }
        [Serializable] public sealed class Chapter
        {
            public string title;
            public string externalScene;
            public string repairTask;
            [TextArea(2,5)] public string repairDetail;
            public Vector2 relayOffset;
            [TextArea(3,12)] public string introduction, aftermath;
            public ComicPanel[] introductionComic, aftermathComic;
            public string relayComicTitle;
            public ComicPanel[] relayComic;
            public BossDefinition combat;
            public BossArena arena;
            public KnightDefinition knight;
        }
        public DemoBookRecord book;
        public string prologueTitle, sealBreakTitle;
        [TextArea(3,12)] public string prologueText, sealBreakText;
        public ComicPanel[] prologueComic, sealBreakComic;
        public Chapter[] chapters;
        [TextArea(3,12)] public string prologue;
        public string archiveTitle, manualTitle, reportTitle;
        [TextArea(3,8)] public string archiveIntro, manual, report;
        public Material sealStone;
        public GameObject repairForeman, librarian;
        public ComicPanel[] archiveComic, manualComic;
        public string endingTitle;
        [TextArea(5,20)] public string ending;
        public ComicPanel[] endingComic;
    }
}
