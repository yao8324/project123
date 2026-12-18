using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ArcaneArchive.Core
{
    /// <summary>Uses the project's licensed CJK font so the game does not depend on a Windows system font.</summary>
    public static class LibraryFonts
    {
        public static TMP_FontAsset Create()
        {
            Font source = Resources.Load<Font>("WorldMerge/NotoSansCJKsc-Regular");
            if (!source) return TMP_Settings.defaultFontAsset;
            var asset = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            if (!asset) return TMP_Settings.defaultFontAsset;
            asset.name = "The Sixth Chime CJK";
            asset.TryAddCharacters("第六声钟响图书馆开始游戏继续故事迎接天亮…_！。，：；、—·《》“”0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!?.,-'()[]%");
            return asset;
        }
    }
}
