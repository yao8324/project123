using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneArchive.Core
{
    public static class MemoryLibraryFlow
    {
        public const string Menu = "MemoryLibraryMenu";
        public const string Visitor = "MemoryLibraryVisit";
        public const string Bedroom = "MemoryLibraryRoom";
        public const string Riftwatch = "IMMonster_ThreeBoss_Book";

        private static bool enteredFromBedroom;
        private static bool returningFromRiftwatch;

        public static bool CanReturnToBedroom =>
            enteredFromBedroom && SceneManager.GetActiveScene().name == Riftwatch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            enteredFromBedroom = false;
            returningFromRiftwatch = false;
        }

        public static void EnterRiftwatch()
        {
            enteredFromBedroom = true;
            SceneManager.LoadScene(Riftwatch);
        }

        public static void ReturnToBedroom()
        {
            if (!CanReturnToBedroom) return;
            enteredFromBedroom = false;
            returningFromRiftwatch = true;
            SceneManager.LoadScene(Bedroom);
        }

        internal static bool ConsumeBedroomReturn()
        {
            bool result = returningFromRiftwatch;
            returningFromRiftwatch = false;
            return result;
        }
    }
}

