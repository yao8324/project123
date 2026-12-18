using UnityEngine;

namespace ArcaneArchive.Core
{
    public static class BossPresentationSettings
    {
        public const string HintsKey="ArcaneArchive.BossCombatHints";
        public static bool ShowHints
        {
            get=>LibraryPreferences.GetInt(HintsKey,1)!=0;
            set{LibraryPreferences.SetInt(HintsKey,value?1:0);LibraryPreferences.Save();}
        }
    }
}
