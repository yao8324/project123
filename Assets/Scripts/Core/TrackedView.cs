using System;
using UnityEngine;

namespace ArcaneArchive.Core
{
    // Device-independent seam for a future XR rig. A tracked camera owns its pose
    // and projection. The rig (never gameplay code) decides how to relocate its origin.
    public static partial class TrackedView
    {
        public static bool UseTracking { get; set; }
        public static bool Active => UseTracking || (!PcVrSession.Switching && UnityEngine.XR.XRSettings.isDeviceActive);
        public static event Action<Pose?> SeatRequested;
        public static Transform ReadingAnchor { get; set; }
        public static event Action<Canvas> ReadingCanvasReady;
        // A platform keyboard can feed the existing search field directly.
        public static event Action<TMPro.TMP_InputField> SearchInputReady;
        internal static void BindSearch(TMPro.TMP_InputField field) => SearchInputReady?.Invoke(field);

        internal static void Seat(Pose? target) => SeatRequested?.Invoke(target);
        internal static void Bind(Canvas canvas) => ReadingCanvasReady?.Invoke(canvas);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            ResetControls();
            UseTracking=false;
            ReadingAnchor=null;
            SeatRequested=null;
            ReadingCanvasReady=null;
            SearchInputReady=null;
        }
    }
}
