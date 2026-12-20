using System;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace ArcaneArchive.Core
{
    // Only the dedicated test entry or launch switch may take ownership of tracking.
    public sealed class PcVrSession : MonoBehaviour
    {
        static PcVrSession session;
        XRManagerSettings manager;
        Camera eye;
        Pose rest;
        Pose? seat;
        Vector3 origin;
        Quaternion neutral;
        bool calibrated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Launch()
        {
            bool requested = Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-chime-vr");
#if UNITY_EDITOR
            requested |= UnityEditor.SessionState.GetBool("SixthChime.PcVr", false);
#endif
            if (!requested || session) return;
            var settings = XRGeneralSettings.Instance;
            var xr = settings ? settings.Manager : null;
            if (xr && xr.activeLoader) return;
            if (xr) xr.InitializeLoaderSync();
            if (!xr || !xr.activeLoader)
            {
                Debug.LogWarning("PC VR unavailable. Connect the headset and activate the PC OpenXR runtime before launch. Continuing in desktop mode.");
                return;
            }
            xr.StartSubsystems();
            session = new GameObject("Sixth Chime • PC VR").AddComponent<PcVrSession>();
            DontDestroyOnLoad(session.gameObject);
            session.manager = xr;
            TrackedView.UseTracking = true;
            TrackedView.SeatRequested += session.OnSeat;
            Application.onBeforeRender += session.UpdatePose;
        }

        void OnSeat(Pose? target)
        {
            seat = target;
            calibrated = false;
        }

        internal static void Track(Camera view)
        {
            if (!session || !view.isActiveAndEnabled) return;
            if (session.eye != view)
            {
                session.ReleaseCamera();
                session.eye = view;
                session.rest = new Pose(view.transform.localPosition, view.transform.localRotation);
                session.calibrated = false;
            }
            session.UpdatePose();
        }

        void UpdatePose()
        {
            if (!eye || !eye.isActiveAndEnabled) return;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid || (head.TryGetFeatureValue(CommonUsages.isTracked, out bool valid) && !valid) ||
                !TrackedView.HeadPose(head, out var point, out var facing) || Quaternion.Dot(facing, facing) < .5f) return;
            if (!calibrated)
            {
                origin = point;
                neutral = Quaternion.Euler(0, -facing.eulerAngles.y, 0);
                calibrated = true;
            }
            var anchor = seat ?? rest;
            var basis = anchor.rotation * neutral;
            var pos = anchor.position + basis * (point - origin);
            if (seat.HasValue) eye.transform.SetPositionAndRotation(pos, basis * facing);
            else eye.transform.SetLocalPositionAndRotation(pos, basis * facing);
        }

        void ReleaseCamera()
        {
            if (!eye) return;
            eye.transform.SetLocalPositionAndRotation(rest.position, rest.rotation);
        }

        void OnDestroy()
        {
            if (session != this) return;
            TrackedView.SeatRequested -= OnSeat;
            Application.onBeforeRender -= UpdatePose;
            ReleaseCamera();
            TrackedView.UseTracking = false;
            session = null;
            if (!manager || !manager.activeLoader) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}
