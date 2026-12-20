using UnityEngine;

namespace ArcaneArchive.Core
{
    // Player-facing preferences for the unified world-merge flow. Stored separately from any save data.
    public static class WorldMergeSettings
    {
        private const string ReducedMotionKey = "CloudMemoryLibrary.ReducedMotion";
        private static bool? reducedMotion;

        public static bool ReducedMotion =>
            reducedMotion ??= LibraryPreferences.GetInt(ReducedMotionKey, 0) == 1;

        public static void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            LibraryPreferences.SetInt(ReducedMotionKey, value ? 1 : 0);
            LibraryPreferences.Save();
        }

        private const string ShakeKey="TheSixthChime.CameraShake";
        public static bool ShakeEnabled => !ReducedMotion && LibraryPreferences.GetInt(ShakeKey,1)==1;
        public static void ToggleShake(){
            LibraryPreferences.SetInt(ShakeKey, ShakeEnabled ? 0 : 1);
            LibraryPreferences.Save();
        }
        private const string VolumeKey = "TheSixthChime.Volume";
        private const string SubtitlesKey = "TheSixthChime.Subtitles";
        private const string QualityKey = "TheSixthChime.Quality";
        private const string VrQualityKey = "TheSixthChime.VR.Quality";
        private static bool? vrDetail;
        public static bool VrDetail => vrDetail ??= LibraryPreferences.GetInt(VrQualityKey,0)==1;
        public static string DisplayQuality => TrackedView.Active ? (VrDetail ? "Ultra" : "Balanced") : Quality;
        private const string SensitivityKey = "TheSixthChime.Sensitivity";
        private const string TurnKey = "TheSixthChime.SnapDegrees";
        private static int? volume, quality, sensitivity, turnDegrees;
        public static int TurnDegrees => turnDegrees ??= LibraryPreferences.GetInt(TurnKey, 30) switch
        {
            0 => 0, 45 => 45, _ => 30
        };
        public static void CycleTurn()
        {
            turnDegrees = TurnDegrees switch { 30 => 45, 45 => 0, _ => 30 };
            LibraryPreferences.SetInt(TurnKey, TurnDegrees);
            LibraryPreferences.Save();
        }
        private static bool? subtitles;
        public static int Volume => volume ??= Mathf.Clamp(LibraryPreferences.GetInt(VolumeKey, 100), 0, 100);
        public static bool Subtitles => subtitles ??= LibraryPreferences.GetInt(SubtitlesKey, 1) != 0;
        public static string Quality => (quality ??= LibraryPreferences.GetInt(QualityKey, 1)) == 1 ? "Ultra" : "Balanced";
        public static float Sensitivity => Mathf.Clamp((sensitivity ??= LibraryPreferences.GetInt(SensitivityKey, 100)) / 100f, .25f, 3f);

        public static void SetVolume(int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            volume = value;
            LibraryPreferences.SetInt(VolumeKey, value);
            LibraryPreferences.Save();
            AudioListener.volume = value / 100f;
        }
        public static void SetSubtitles(bool enabled)
        {
            subtitles = enabled;
            LibraryPreferences.SetInt(SubtitlesKey, enabled ? 1 : 0);
            LibraryPreferences.Save();
        }
        public static void SetQuality(string name)
        {
            if (TrackedView.Active)
            {
                vrDetail = name == "Ultra";
                LibraryPreferences.SetInt(VrQualityKey, vrDetail.Value ? 1 : 0);
                LibraryPreferences.Save();
                PcVrQuality.Refresh();
                return;
            }
            quality = name == "Ultra" ? 1 : 0;
            LibraryPreferences.SetInt(QualityKey, quality.Value);
            LibraryPreferences.Save();
            int index = System.Array.IndexOf(QualitySettings.names, name);
            if (index >= 0) QualitySettings.SetQualityLevel(index, true);
        }
        public static void SetSensitivity(float value)
        {
            sensitivity = Mathf.RoundToInt(Mathf.Clamp(value,.25f,3f)*100);
            LibraryPreferences.SetInt(SensitivityKey, sensitivity.Value);
            LibraryPreferences.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyAudio()
        {
            AudioListener.volume = Volume / 100f;
            var index=System.Array.IndexOf(QualitySettings.names, Quality);
            if(index>=0 && QualitySettings.GetQualityLevel()!=index)QualitySettings.SetQualityLevel(index,true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { reducedMotion = subtitles = vrDetail = null; volume = quality = sensitivity = turnDegrees = null; }
    }
}
