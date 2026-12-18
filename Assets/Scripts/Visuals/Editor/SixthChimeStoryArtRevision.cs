using System;
using ArcaneArchive.Core;
using UnityEditor;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    /// <summary>Assigns the newly authored story-specific illustrations without rebuilding scenes.</summary>
    public static class SixthChimeStoryArtRevision
    {
        public static void Run()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Art/ThreeBoss/Campaign.asset");
            var rescue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThreeBoss/NPCs/Comics/SixthChime_Rescue.png");
            var records = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThreeBoss/NPCs/Comics/SixthChime_Records.png");
            if (!campaign || !rescue || !records) throw new InvalidOperationException("Sixth Chime story illustration assets are missing.");
            Assign(campaign.chapters[0].aftermathComic[2], records, 0, -.045f);
            Assign(campaign.chapters[0].relayComic[0], records, 0, -.035f);
            for (int i = 0; i < 3; i++) Assign(campaign.chapters[1].introductionComic[i], records, 1, -.025f);
            foreach (var panel in campaign.chapters[1].aftermathComic) Assign(panel, records, 2, -.035f);
            var inner = campaign.chapters[1].relayComic;
            for (int i = 0; i < 4; i++) Assign(inner[i], rescue, 0, -.04f);
            for (int i = 4; i < 7; i++) Assign(inner[i], rescue, 1, -.04f);
            Assign(inner[7], rescue, 0, -.04f);
            var core = campaign.chapters[2].relayComic;
            Assign(core[0], rescue, 2, -.04f);
            Assign(core[1], rescue, 2, -.04f);
            for (int i = 2; i < core.Length; i++) Assign(core[i], rescue, 3, -.045f);
            Assign(campaign.endingComic[0], records, 3, -.04f);
            Assign(campaign.endingComic[2], records, 3, -.055f);
            EditorUtility.SetDirty(campaign);
            AssetDatabase.SaveAssets();
            Debug.Log("SIXTH_CHIME_STORY_ART assigned 8 new illustrated story moments");
        }

        private static void Assign(CampaignDefinition.ComicPanel panel, Texture2D atlas, int tile, float verticalOffset)
        {
            panel.sheet = atlas;
            panel.fullImage = false;
            panel.frame = tile;
            panel.verticalCropOffset = verticalOffset;
        }
    }
}
