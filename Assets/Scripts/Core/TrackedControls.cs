using System;
using UnityEngine;
using UnityEngine.XR;

namespace ArcaneArchive.Core
{
    // Buttons are held states. Sample once per frame so held triggers cannot
    // activate a second panel or page when the first one disappears.
    public struct TrackedControls
    {
        public Ray Pointer;
        // Optional world poses. A missing hand falls back independently to the authored rig.
        public Pose? LeftHand, RightHand;
        public Vector2 Move, Navigate;
        public bool Select, Back, Recenter, List, Strike, Guard, Jump, Dash, SkillModifier;
        public int Skill; // 0 at rest, 1..4 for the four existing skill slots.
    }

    public static partial class TrackedView
    {
        // The optional provider supplies world-space aim. Without one use the
        // XR module, with centre-eye pointing if controller pose is unavailable.
        public static Func<Camera, TrackedControls> ReadControls { get; set; }
        public static bool HideReadingHands { get; set; }

        public static Transform SwordGrip { get; set; }
        public static Transform ShieldGrip { get; set; }
        public static bool HideCombatHands { get; set; }

        static int lastFrame = -2;
        static TrackedControls current, previous;
        static Transform sampledEye;
        static Vector3 sampledPosition;
        static bool axisArmed;
        static bool waitForRelease;
        static bool Current => lastFrame == Time.frameCount && Active;
        internal static bool Selected => Current && current.Select && !previous.Select;
        internal static bool Cancelled => Current && current.Back && !previous.Back;
        internal static bool Centered => Current && current.Recenter && !previous.Recenter;
        internal static bool ListPressed => Current && current.List && !previous.List;
        internal static bool JumpPressed => Current && current.Jump && !previous.Jump;
        internal static bool DashPressed => Current && current.Dash && !previous.Dash;
        internal static bool AttackHeld => Current && current.Strike;
        internal static bool GuardHeld => Current && current.Guard;
        internal static bool GuardStarted => GuardHeld && !previous.Guard;
        internal static bool SkillHeld => Current && current.Skill > 0;
        internal static bool SkillPressed(int slot) => SkillHeld && previous.Skill == 0 && current.Skill == slot + 1;
        internal static int PageStep { get; private set; }
        // The same stick is used by a page or by locomotion, never by a skill and a turn.
        internal static int TurnStep => Current && !current.SkillModifier && !previous.SkillModifier &&
            current.Skill == 0 && previous.Skill == 0 && !current.List && !current.Back ? PageStep : 0;

        internal static void TurnPointer(Camera eye, Vector3 previousEye, Quaternion turn)
        {
            if (!Current || !eye) return;
            current.LeftHand = TurnHand(current.LeftHand);
            current.RightHand = TurnHand(current.RightHand);
            Pose? TurnHand(Pose? hand) => hand.HasValue ?
                new Pose(eye.transform.position + turn * (hand.Value.position - previousEye), turn * hand.Value.rotation) : null;
            sampledPosition = eye.transform.position;
            var ray = current.Pointer;
            current.Pointer = new Ray(eye.transform.position + turn * (ray.origin - previousEye), turn * ray.direction);
            TrackedAimGuide.Aim(eye, current.Pointer, current.Select);
        }

        static void ResetControls()
        {
            lastFrame = -2;
            current = previous = default;
            sampledEye = null;
            waitForRelease = false;
            axisArmed = false;
            PageStep = 0;
            ReadControls = null;
            HideReadingHands = false;
            SwordGrip = ShieldGrip = null;
            HideCombatHands = false;
        }

        internal static TrackedControls Sample(Camera view)
        {
            if (!Active || !view) return default;
            if (lastFrame == Time.frameCount) return current;
            PcVrSession.Track(view);
            bool startup = lastFrame != Time.frameCount - 1;
            lastFrame = Time.frameCount;
            previous = current;
            current = ReadControls != null ? ReadControls(view) : DeviceControls(view.transform);
            sampledEye = view.transform;
            sampledPosition = sampledEye.position;
            // A trigger held through a wall must not click the next target on returning.
            if (PcVrSession.HeadBlocked || waitForRelease)
            {
                waitForRelease = current.Select || current.Strike;
                current.Select = current.Strike = false;
            }
            if (current.Pointer.direction.sqrMagnitude < .001f)
                current.Pointer = new Ray(view.transform.position,view.transform.forward);
            TrackedAimGuide.Aim(view,current.Pointer,current.Select);
            if (startup)
            {
                previous = current;
                axisArmed = false;
            }
            float x = current.Navigate.x;
            PageStep = 0;
            if (current.Navigate.sqrMagnitude < .32f * .32f) axisArmed = true;
            if (axisArmed && Mathf.Abs(x) > .72f && Mathf.Abs(x) > Mathf.Abs(current.Navigate.y))
            {
                PageStep = x > 0 ? 1 : -1;
                axisArmed = false;
            }
            return current;
        }

        // Some runtimes expose only the analogue value for triggers and grips.
        static bool Pressed(InputDevice hand, InputFeatureUsage<bool> button, InputFeatureUsage<float> axis, bool held)
        {
            if (hand.TryGetFeatureValue(button, out bool down)) return down;
            return hand.TryGetFeatureValue(axis, out float pressure) && pressure > (held ? .35f : .7f);
        }

        internal static bool HeadPose(InputDevice head, out Vector3 point, out Quaternion rotation)
        {
            // Use a matched pair of poses when the runtime doesn't report a separate centre eye.
            if (head.TryGetFeatureValue(CommonUsages.centerEyePosition, out point) &&
                head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation)) return true;
            rotation = Quaternion.identity;
            return head.TryGetFeatureValue(CommonUsages.devicePosition, out point) &&
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation);
        }

        internal static bool TryHand(bool left, out Pose pose)
        {
            var hand = left ? current.LeftHand : current.RightHand;
            pose = hand.GetValueOrDefault();
            if (!Current || !sampledEye || !hand.HasValue || PcVrSession.HeadBlocked ||
                !(Quaternion.Dot(pose.rotation,pose.rotation) > .5f) ||
                !((pose.position - sampledPosition).sqrMagnitude < 4f)) return false;
            // Walking can move the rig after Update's first input sample.
            pose.position += sampledEye.position - sampledPosition;
            return true;
        }

        static bool ReadHand(InputDevice hand, Vector3 origin, Quaternion toWorld, Vector3 eye, out Pose pose)
        {
            pose = default;
            if (!hand.isValid || (hand.TryGetFeatureValue(CommonUsages.isTracked, out bool visible) && !visible) ||
                !hand.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 point) ||
                !hand.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation) ||
                !((point - origin).sqrMagnitude < 4f) || !(Quaternion.Dot(rotation, rotation) > .5f)) return false;
            pose = new Pose(eye + toWorld * (point - origin), toWorld * rotation);
            return true;
        }

        static void ReadHands(Transform eye, InputDevice left, InputDevice right, ref TrackedControls input)
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid || (head.TryGetFeatureValue(CommonUsages.isTracked, out bool valid) && !valid) ||
                !HeadPose(head, out var origin, out var facing) || !(Quaternion.Dot(facing,facing) > .5f)) return;
            var toWorld = eye.rotation * Quaternion.Inverse(facing);
            if (ReadHand(left, origin, toWorld, eye.position, out var sword)) input.LeftHand = sword;
            if (!ReadHand(right, origin, toWorld, eye.position, out var shield)) return;
            input.RightHand = shield;
            // The laser uses the OpenXR aim pose, not the shield's grip rotation.
            if (right.TryGetFeatureValue(new InputFeatureUsage<Vector3>("PointerPosition"), out var aim) &&
                right.TryGetFeatureValue(new InputFeatureUsage<Quaternion>("PointerRotation"), out var turn) &&
                Quaternion.Dot(turn,turn) > .5f && (aim - origin).sqrMagnitude < 4f)
                input.Pointer = new Ray(eye.position + toWorld * (aim-origin), toWorld * turn * Vector3.forward);
            else input.Pointer = new Ray(shield.position,shield.rotation * Vector3.forward);
        }

        static TrackedControls DeviceControls(Transform eye)
        {
            var input = new TrackedControls();
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            ReadHands(eye, left, right, ref input);
            if (left.isValid)
            {
                left.TryGetFeatureValue(CommonUsages.primary2DAxis, out input.Move);
                left.TryGetFeatureValue(CommonUsages.primaryButton, out input.List);
                left.TryGetFeatureValue(CommonUsages.secondaryButton, out input.Jump);
                left.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out input.Dash);
                input.Strike = Pressed(left, CommonUsages.triggerButton, CommonUsages.trigger, current.Strike);
                input.SkillModifier = Pressed(left, CommonUsages.gripButton, CommonUsages.grip, current.SkillModifier);
            }
            if (!right.isValid) return input;
            right.TryGetFeatureValue(CommonUsages.primary2DAxis, out input.Navigate);
            input.Guard = Pressed(right, CommonUsages.gripButton, CommonUsages.grip, current.Guard);

            // Hold the off-hand grip and flick up, right, down or left.
            // Latch one skill until the stick is returned to centre.
            if (input.SkillModifier)
            {
                var axis = input.Navigate;
                if (current.Skill > 0 && axis.magnitude > .32f) input.Skill = current.Skill;
                else if (axis.magnitude > .75f)
                    input.Skill = Mathf.Abs(axis.x) > Mathf.Abs(axis.y)
                        ? (axis.x > 0 ? 2 : 4) : (axis.y > 0 ? 1 : 3);
            }
            right.TryGetFeatureValue(CommonUsages.secondaryButton, out input.Back);
            right.TryGetFeatureValue(CommonUsages.primaryButton, out input.Recenter);
            input.Select = Pressed(right, CommonUsages.triggerButton, CommonUsages.trigger, current.Select);

            return input;
        }
    }
}
