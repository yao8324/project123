using UnityEngine;

namespace ArcaneArchive.Core
{
    // Player-facing preferences for the unified world-merge flow. Stored separately from any save data.
    public static class WorldMergeSettings
    {
        private const string ReducedMotionKey = "CloudMemoryLibrary.ReducedMotion";
        private static bool? reducedMotion;

        public static bool ReducedMotion =>
            reducedMotion ??= PlayerPrefs.GetInt(ReducedMotionKey, 0) == 1;

        public static void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            PlayerPrefs.SetInt(ReducedMotionKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => reducedMotion = null;
    }
}
