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

        private enum Arrival { None, MainStory, RecoveredLibrary }

        private static bool enteredFromBedroom;
        private static bool enteredFromMenu;
        private static bool returningFromRiftwatch;
        private static Arrival arrival;

        public static bool CanReturnToBedroom =>
            enteredFromBedroom && SceneManager.GetActiveScene().name == Riftwatch;
        public static bool CanReturnToMenu =>
            enteredFromMenu && SceneManager.GetActiveScene().name == Riftwatch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            enteredFromBedroom = false;
            enteredFromMenu = false;
            returningFromRiftwatch = false;
            arrival = Arrival.None;
        }

        // Bedroom computer or its virtual desktop: returning leads back to the bedroom.
        public static void EnterRiftwatch()
        {
            if (!LibraryDataPaths.IsTest) { ReturnToMenu(); return; }
            StorySlots.BeginPractice();
            enteredFromBedroom = true;
            enteredFromMenu = false;
            arrival = Arrival.None;
            SceneManager.LoadScene(Riftwatch);
        }

        // Free-experience entry from the main menu: the corrupted library's own book page, returning to the menu.
        public static void EnterRiftwatchFromMenu()
        {
            if (!LibraryDataPaths.IsTest) { ReturnToMenu(); return; }
            StorySlots.BeginPractice();
            enteredFromBedroom = false;
            enteredFromMenu = true;
            arrival = Arrival.None;
            SceneManager.LoadScene(Riftwatch);
        }

        public static void ReturnToBedroom()
        {
            if (!CanReturnToBedroom) return;
            enteredFromBedroom = false;
            returningFromRiftwatch = true;
            SceneManager.LoadScene(Bedroom);
        }

        public static void ReturnToMenu() => TryReturnToMenu();

        public static bool TryReturnToMenu()
        {
            if (StorySlots.Running != null && (!WorldMergeProgress.Flush() || !StorySlots.Flush())) return false;
            StorySlots.EndRun();
            enteredFromBedroom = false;
            enteredFromMenu = false;
            arrival = Arrival.None;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Menu);
            return true;
        }

        // Shared handoff for a natural opening finish and every skip: both enter the same campaign start.
        public static void BeginMainStory()
        {
            enteredFromBedroom = false;
            enteredFromMenu = true;
            arrival = Arrival.MainStory;
            SceneManager.LoadScene(Riftwatch);
        }

        // Single-use: BookCampaign.Start consumes it so the old cover never flashes and a reload cannot replay the start.
        internal static bool ConsumeMainStoryArrival()
        {
            bool result = arrival == Arrival.MainStory;
            arrival = Arrival.None;
            return result;
        }

        public static void BeginRecoveredLibrary()
        {
            enteredFromBedroom = false;
            enteredFromMenu = false;
            arrival = Arrival.RecoveredLibrary;
            SceneManager.LoadScene(Visitor);
        }

        internal static bool ConsumeRecoveredLibraryArrival()
        {
            bool result = arrival == Arrival.RecoveredLibrary;
            arrival = Arrival.None;
            return result;
        }

        internal static bool ConsumeBedroomReturn()
        {
            bool result = returningFromRiftwatch;
            returningFromRiftwatch = false;
            return result;
        }
    }
}
