using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace ArcaneArchive.Core
{
    public sealed partial class PcVrSession : MonoBehaviour
    {
        static PcVrSession session;
        XRManagerSettings manager;
        Camera eye;
        Pose rest;
        Pose? seat;
        Vector3 origin;
        Quaternion neutral;
        bool calibrated;
        HeadClearance clearance;
        internal static bool HeadBlocked => Live && session.clearance?.Blocked == true;

        void OnSeat(Pose? target)
        {
            seat = target;
            calibrated = false;
        }

        internal static void Track(Camera view)
        {
            if (!Live || !view.isActiveAndEnabled) return;
            if (session.eye != view)
            {
                session.ReleaseCamera();
                session.eye = view;
                var body = view.GetComponentInParent<CharacterController>();
                if (body) session.clearance = new HeadClearance(view, body.transform);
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
            if (clearance != null)
            {
                var parent = eye.transform.parent;
                clearance.Evaluate(seat.HasValue || !parent ? anchor.position : parent.TransformPoint(anchor.position));
            }
        }

        void ReleaseCamera()
        {
            clearance?.Clear();
            clearance = null;
            if (!eye) return;
            eye.transform.SetLocalPositionAndRotation(rest.position, rest.rotation);
        }

        void OnDestroy()
        {
            if (session != this) return;
            StopTracking();
            session = null;
        }
    }
}
