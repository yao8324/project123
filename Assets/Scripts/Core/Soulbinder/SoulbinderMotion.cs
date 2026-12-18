using System;
using UnityEngine;

namespace ArcaneArchive.Soulbinder
{
    internal sealed class SoulbinderMotion
    {
        internal const float Windup = .9f;
        internal const float Reach = 2f;
        internal const float HalfAngle = 45f;

        const float RaisedAt = .68f;
        const float FollowThroughAt = 1.12f;
        const float RestAt = 1.55f;
        const float StepLength = .67f;
        static readonly Vector3 BladeBindDirection = new Vector3(-.10f, -.76f, 0).normalized;

        static readonly AttackPose Ready = new AttackPose(
            new Vector3(-.43f, 1.1f, .14f), new Vector3(-.08f, -.98f, .18f), 0, 0, 0);
        static readonly AttackPose Raised = new AttackPose(
            new Vector3(-.55f, 2.33f, -.22f), new Vector3(-.35f, .9f, -.29f), -32, -11, -.08f);
        static readonly AttackPose Contact = new AttackPose(
            new Vector3(-.27f, 1.45f, .76f), new Vector3(.03f, -.15f, 1), 24, 14, .11f);
        static readonly AttackPose FollowThrough = new AttackPose(
            new Vector3(.2f, 1.09f, .43f), new Vector3(.65f, -.7f, .3f), 39, 21, .08f);

        readonly int kind;
        readonly float size;
        readonly Transform root, pelvis, chest, head, frontCloth, backCloth, grimoire;
        readonly Transform thighL, shinL, footL, thighR, shinR, footR;
        readonly Transform armL, forearmL, handL, armR, forearmR, handR;
        readonly Vector3 pelvisBind, footLBind, footRBind, handLBind, handRBind, grimoireBind;
        static readonly AttackPose ShieldWindup = new AttackPose(
            new Vector3(-.67f, 1.76f, -.18f), new Vector3(-.87f, .33f, -.36f), -44, 3, -.055f);
        float stepPhase, stride, flightPhase, breath;
        Vector3 stepDirection = Vector3.forward;
        Transform drawnArrow;

        internal SoulbinderMotion(Transform visual, int kind)
        {
            root = visual;
            this.kind = kind;
            size = kind == -1 ? 3.5f / 2.2f : kind == 3 ? 2.7f / 2.2f : 1;
            pelvis = root.Find("Pelvis");
            if (!pelvis)
                throw new InvalidOperationException(visual.name + " is missing its skeleton");

            chest = pelvis.Find("Chest");
            head = chest.Find("Head");
            frontCloth = (kind == 4 ? chest : pelvis).Find("FrontCloth");
            backCloth = (kind == 4 ? chest : pelvis).Find("BackCloth");
            grimoire = chest.Find("Grimoire");
            if (grimoire) grimoireBind = grimoire.localPosition;
            thighL = pelvis.Find("ThighL");
            shinL = thighL.Find("ShinL");
            footL = shinL.Find("FootL");
            thighR = pelvis.Find("ThighR");
            shinR = thighR.Find("ShinR");
            footR = shinR.Find("FootR");
            armL = chest.Find("UpperArmL");
            forearmL = armL.Find("ForearmL");
            handL = forearmL.Find("HandL");
            armR = chest.Find("UpperArmR");
            forearmR = armR.Find("ForearmR");
            handR = forearmR.Find("HandR");
            pelvisBind = pelvis.localPosition;
            footLBind = root.InverseTransformPoint(footL.position);
            footRBind = root.InverseTransformPoint(footR.position);
            handLBind = root.InverseTransformPoint(handL.position);
            handRBind = root.InverseTransformPoint(handR.position);
            Walk(0, 0);
        }

        internal Vector3 BowPosition => handL.position;
        internal Vector3 CastingHandPosition => handR.position;
        internal void SetDrawnArrow(Transform arrow)
        {
            drawnArrow = arrow;
            drawnArrow.gameObject.SetActive(false);
        }

        internal void Walk(float dt, Vector3 velocity, bool guarding = false)
        {
            var local = root.InverseTransformDirection(velocity);
            local.y = 0;
            if (local.sqrMagnitude > .001f) stepDirection = local.normalized;
            Walk(dt, local.magnitude, guarding);
        }

        internal void Walk(float dt, float speed, bool guarding = false)
        {
            if (drawnArrow) drawnArrow.gameObject.SetActive(false);
            if (kind == 4)
            {
                Hover(dt, 0, 0);
                return;
            }
            stride = Mathf.MoveTowards(stride, Mathf.InverseLerp(.04f, 1.1f, speed), dt * 7);
            stepPhase = Mathf.Repeat(stepPhase + speed * dt / (2 * StepLength * size), 1);
            float swing = Mathf.Cos(stepPhase * 2 * Mathf.PI) * stride;
            breath += dt * 2.4f;
            float idle = Mathf.Sin(breath) * (1 - stride);
            float transfer = Mathf.Sin(stepPhase * 2 * Mathf.PI) * stride;
            float bob = -Mathf.Cos(stepPhase * 4 * Mathf.PI) * stride;
            pelvis.localPosition = pelvisBind + new Vector3(.042f * transfer, -.06f + .024f * bob, 0);
            chest.localRotation = Quaternion.Euler(7 * stride + 1.8f * idle - 2 * bob, -11 * swing, -4 * transfer);
            head.localRotation = Quaternion.Euler(-4 * stride - idle + bob, 8 * swing, 3 * transfer);
            frontCloth.localRotation = Quaternion.Euler(-10 * stride + 5 * bob, 0, 5 * swing);
            backCloth.localRotation = Quaternion.Euler(11 * stride - 4 * bob, 0, -6 * swing);

            StepLeg(thighL, shinL, footL, footLBind, stepPhase);
            StepLeg(thighR, shinR, footR, footRBind, Mathf.Repeat(stepPhase + .5f, 1));
            if (kind == 3)
            {
                HoldHammer(Vector3.Lerp((handRBind + handLBind) * .5f, new Vector3(0, 1.63f, .52f), .7f),
                    Quaternion.Euler(4 * swing, 5 * swing, 0));
                return;
            }
            if (kind != 0)
            {
                Vector3 left = guarding ? new Vector3(.14f, 1.35f, .4f) : handLBind;
                PoseArm(armL, forearmL, handL, left + Vector3.forward * (-.09f * swing), Vector3.right);
                PoseArm(armR, forearmR, handR, handRBind + Vector3.forward * (.11f * swing), Vector3.left);
                handL.rotation = root.rotation * Quaternion.Euler(0, guarding ? -25 : 0, guarding ? 12 : 0);
                handR.rotation = root.rotation * Quaternion.Euler(-8 * swing, 0, 0);
                UpdateGrimoire(dt, 0);
                return;
            }
            PoseArm(armL, forearmL, handL, new Vector3(.36f, 1.08f, .08f - .18f * swing), Vector3.right);
            PoseArm(armR, forearmR, handR, Ready.Wrist + Vector3.forward * (.13f * swing), Vector3.left);
            handR.rotation = root.rotation * Quaternion.Euler(-10 * swing, 0, 0)
                * Quaternion.FromToRotation(BladeBindDirection, Ready.Blade);
        }

        internal void Attack(float time, float duration)
        {
            stride = 0;
            if (kind == 4)
            {
                Hover(0, Mathf.Clamp01(time / duration), Mathf.Clamp01((time - duration) / .6f));
                return;
            }
            if (kind == 2 || kind == 3)
            {
                AimWeapon(time, duration);
                return;
            }
            time *= Windup / duration;
            AttackPose pose;
            var preparation = kind == 1 ? ShieldWindup : Raised;
            if (time < RaisedAt)
                pose = AttackPose.Between(Ready, preparation, time / RaisedAt);
            else if (time < Windup)
                pose = AttackPose.Between(preparation, Contact, (time - RaisedAt) / (Windup - RaisedAt));
            else if (time < FollowThroughAt)
                pose = AttackPose.Between(Contact, FollowThrough, (time - Windup) / (FollowThroughAt - Windup));
            else
                pose = AttackPose.Between(FollowThrough, Ready, (time - FollowThroughAt) / (RestAt - FollowThroughAt));

            float brace = Mathf.Clamp01(time / .22f) * (1 - Mathf.InverseLerp(FollowThroughAt, RestAt, time));
            pelvis.localPosition = pelvisBind + new Vector3(0, -.06f - .035f * brace, pose.Shift);
            chest.localRotation = Quaternion.Euler(pose.Pitch, pose.Yaw, -4 * brace);
            head.localRotation = Quaternion.Euler(-pose.Pitch * .45f, -pose.Yaw * .7f, 0);
            frontCloth.localRotation = Quaternion.Euler(-15 * brace, 0, 0);
            backCloth.localRotation = Quaternion.Euler(10 * brace, 0, 0);

            float plant = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RaisedAt - .18f, Windup - .04f, time))
                * (1 - Mathf.InverseLerp(FollowThroughAt, RestAt, time));
            SolveLimb(thighL, shinL, footL, footLBind + Vector3.forward * (.17f * plant)
                + Vector3.up * (.095f * Mathf.Sin(Mathf.PI * plant)), Vector3.forward);
            SolveLimb(thighR, shinR, footR, footRBind - Vector3.forward * (.14f * brace), Vector3.forward);
            footL.rotation = footR.rotation = root.rotation;
            PoseArm(armL, forearmL, handL, new Vector3(.36f - (kind == 1 ? .15f : 0) * brace, 1.08f + .22f * brace, .08f + .28f * brace), Vector3.right);
            handL.rotation = root.rotation;
            PoseArm(armR, forearmR, handR, pose.Wrist, new Vector3(-1, -.2f, .15f));
            handR.rotation = root.rotation * Quaternion.FromToRotation(BladeBindDirection, pose.Blade);
        }

        void AimWeapon(float time, float duration)
        {
            float windup = Mathf.Clamp01(time / duration);
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(duration, duration + .56f, time));
            float brace = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .38f, time)) * (1 - release);
            pelvis.localPosition = pelvisBind + new Vector3(0, -.06f - .055f * brace, .06f * brace);
            chest.localRotation = Quaternion.Euler(4 * brace, (kind == 2 ? -18 : -10) * brace, 0);
            head.localRotation = Quaternion.Euler(kind == 2 ? -12 * brace : 0, 11 * brace, 0);
            frontCloth.localRotation = Quaternion.Euler(-12 * brace, 0, 0);
            backCloth.localRotation = Quaternion.identity;
            if (kind == 3)
                pelvis.localPosition += Vector3.down * (.095f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.87f, 1, windup)) * brace);
            SolveLimb(thighL, shinL, footL, footLBind + Vector3.forward * (.14f * brace), Vector3.forward);
            SolveLimb(thighR, shinR, footR, footRBind - Vector3.forward * (.18f * brace), Vector3.forward);
            footL.rotation = footR.rotation = root.rotation;

            if (kind == 3)
            {
                float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .68f, windup));
                float strike = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.87f, 1, windup));
                float weight = (strike * 30 - 12 * lift) * brace;
                chest.localRotation *= Quaternion.Euler(weight, 8 * strike * brace, 0);
                head.localRotation *= Quaternion.Euler(-weight * .55f, 0, 0);
                var ready = (handLBind + handRBind) * .5f;
                var raised = Vector3.Lerp(ready, new Vector3(0, 2.56f, .05f), lift);
                var center = Vector3.Lerp(Vector3.Lerp(raised, new Vector3(0, 1.4f, .78f), strike), ready, release);
                var turn = Quaternion.Euler(48 * lift + 88 * strike, 4 * lift, 23 * lift - 68 * strike);
                HoldHammer(center, Quaternion.Slerp(turn, Quaternion.identity, release));
                return;
            }

            var behindShoulder = new Vector3(-.25f, 1.86f, -.35f);
            var nock = new Vector3(.22f, 1.49f, .55f);
            var draw = new Vector3(-.24f, 1.57f, .13f);
            Vector3 right;
            if (windup < .27f)
                right = Vector3.Lerp(handRBind, behindShoulder, Mathf.SmoothStep(0, 1, windup / .27f));
            else if (windup < .58f)
                right = Vector3.Lerp(behindShoulder, nock, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.27f, .58f, windup)));
            else
                right = Vector3.Lerp(nock, draw, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, .94f, windup)));
            var bow = Vector3.Lerp(handLBind, new Vector3(.24f, 1.59f, .59f), Mathf.InverseLerp(.24f, .65f, windup));
            PoseArm(armL, forearmL, handL, Vector3.Lerp(bow, handLBind, release), Vector3.right);
            float snap = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(duration, duration + .25f, time));
            right += new Vector3(-.08f, .025f, -.19f) * snap;
            chest.localRotation *= Quaternion.Euler(-4 * snap, -7 * snap, 0);
            PoseArm(armR, forearmR, handR, Vector3.Lerp(right, handRBind, release), Vector3.left);
            handL.rotation = root.rotation * Quaternion.Euler(26 * brace, -12 * brace, -16 * brace);
            if (drawnArrow)
            {
                drawnArrow.gameObject.SetActive(windup >= .24f && time < duration);
                Vector3 direction = windup < .58f ? root.forward : (root.forward + Vector3.up).normalized;
                drawnArrow.SetPositionAndRotation(handR.position + direction * .17f, Quaternion.LookRotation(direction));
            }
        }

        void HoldHammer(Vector3 center, Quaternion turn)
        {
            Vector3 halfGrip = (handLBind - handRBind) * .5f;
            PoseArm(armR, forearmR, handR, center - turn * halfGrip, Vector3.left);
            handR.rotation = root.rotation * turn;
            Vector3 secondGrip = root.InverseTransformPoint(handR.position) + turn * (2 * halfGrip);
            PoseArm(armL, forearmL, handL, secondGrip, Vector3.right);
            handL.rotation = handR.rotation;
        }

        void Hover(float dt, float charge, float release)
        {
            flightPhase = Mathf.Repeat(flightPhase + dt * 6, 2 * Mathf.PI);
            float beat = Mathf.Sin(flightPhase);
            float lift = Mathf.SmoothStep(0, 1, charge) * (1 - release);
            pelvis.localPosition = pelvisBind + Vector3.up * (.20f + .095f * beat + .16f * lift);
            chest.localRotation = Quaternion.Euler(18 * lift, 0, 4 * beat);
            head.localRotation = Quaternion.Euler(-11 * lift, 0, 0);
            frontCloth.localRotation = Quaternion.Euler(8 * beat, -24 * beat, 15 * beat);
            backCloth.localRotation = Quaternion.Euler(8 * beat, 24 * beat, -15 * beat);
            Vector3 raised = Vector3.up * (.28f * lift + .18f) + Vector3.forward * (.26f * lift);
            PoseArm(armL, forearmL, handL, handLBind + raised, Vector3.right);
            float throwProgress = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, 1, charge)) * (1 - release);
            var casting = Vector3.Lerp(handRBind + raised, new Vector3(-.26f, 1.77f, .65f), throwProgress);
            PoseArm(armR, forearmR, handR, casting, Vector3.left);
            handL.rotation = root.rotation;
            handR.rotation = root.rotation * Quaternion.Euler(40 * throwProgress, 0, -30 * lift);
        }

        internal void Cast(float time, float duration, bool sweep)
        {
            float charge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, duration * .78f, time));
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(duration * .78f, duration, time));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(duration, duration + .63f, time));
            float action = charge * (1 - settle);
            pelvis.localPosition = pelvisBind + Vector3.down * (.06f + .08f * action);
            chest.localRotation = Quaternion.Euler(13 * release * action, (-25 * charge + 56 * release) * action, 0);
            float arc = Mathf.Sin(Mathf.PI * release);
            chest.localRotation *= Quaternion.Euler(-9 * action * (1 - release), 0, -9 * arc);
            head.localRotation = Quaternion.Euler((-11 + 16 * release) * action, (15 - 34 * release) * action, 5 * arc);
            frontCloth.localRotation = Quaternion.Euler(-9 * action, 0, 0);
            backCloth.localRotation = Quaternion.Euler(10 * action, 0, 0);
            SolveLimb(thighL, shinL, footL, footLBind, Vector3.forward);
            SolveLimb(thighR, shinR, footR, footRBind, Vector3.forward);
            footL.rotation = footR.rotation = root.rotation;
            Vector3 hand = Vector3.Lerp(new Vector3(-.76f, 3.11f, -.05f),
                sweep ? new Vector3(.49f, 2.15f, .9f) : new Vector3(-.36f, 2.63f, 1.02f), release);
            hand += (sweep ? new Vector3(-.14f, -.24f, .53f) : new Vector3(-.21f, .21f, .24f)) * arc;
            PoseArm(armR, forearmR, handR, Vector3.Lerp(handRBind, hand, action), Vector3.left);
            PoseArm(armL, forearmL, handL, handLBind + (Vector3.up + Vector3.forward) * (.25f * action), Vector3.right);
            handR.rotation = root.rotation * Quaternion.Euler(0, -55 * release * action, -65 * action);
            UpdateGrimoire(Time.deltaTime, action);
        }

        void UpdateGrimoire(float dt, float charge)
        {
            if (!grimoire) return;
            flightPhase = Mathf.Repeat(flightPhase + dt * 3, 2 * Mathf.PI);
            grimoire.localPosition = grimoireBind + Vector3.up * (.065f * Mathf.Sin(flightPhase) + .21f * charge);
            grimoire.localRotation = Quaternion.Euler(0, 16 * charge, 9 * charge);
        }

        void StepLeg(Transform thigh, Transform shin, Transform foot, Vector3 bind, float phase)
        {
            // During stance the foot travels backward at the same speed the actor travels forward.
            float travel = 2 * phase;
            float lift = 0;
            float forward = StepLength * (.5f - travel);
            if (travel > 1)
            {
                float swing = travel - 1;
                forward = StepLength * (Mathf.SmoothStep(0, 1, swing) - .5f);
                lift = Mathf.Sin(swing * Mathf.PI);
            }
            Vector3 offset = (stepDirection * forward + Vector3.up * (.23f * lift)) * (stride * size);
            SolveLimb(thigh, shin, foot, bind + offset, Vector3.forward);
            float ankle = travel > 1 ? Mathf.Lerp(32, -19, travel - 1) * lift : 0;
            foot.rotation = root.rotation * Quaternion.Euler(ankle * stride * stepDirection.z, 0, 0);
        }

        void PoseArm(Transform arm, Transform forearm, Transform hand, Vector3 wrist, Vector3 bend)
        {
            SolveLimb(arm, forearm, hand, wrist, bend);
            hand.localRotation = Quaternion.identity;
        }

        void SolveLimb(Transform upper, Transform lower, Transform end, Vector3 localTarget, Vector3 localBend)
        {
            upper.localRotation = lower.localRotation = Quaternion.identity;
            Vector3 toTarget = root.TransformPoint(localTarget) - upper.position;
            float upperLength = Vector3.Distance(upper.position, lower.position);
            float lowerLength = Vector3.Distance(lower.position, end.position);
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
                upperLength + lowerLength - .001f);
            Vector3 direction = toTarget.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(root.TransformDirection(localBend), direction).normalized;
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2 * distance);
            float height = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
            Vector3 toJoint = direction * along + bend * height;
            Vector3 target = upper.position + direction * distance;

            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, toJoint) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, target - lower.position) * lower.rotation;
        }

        readonly struct AttackPose
        {
            internal readonly Vector3 Wrist, Blade;
            internal readonly float Yaw, Pitch, Shift;

            internal AttackPose(Vector3 wrist, Vector3 blade, float yaw, float pitch, float shift)
            {
                Wrist = wrist;
                Blade = blade.normalized;
                Yaw = yaw;
                Pitch = pitch;
                Shift = shift;
            }

            internal static AttackPose Between(AttackPose a, AttackPose b, float progress)
            {
                float t = Mathf.SmoothStep(0, 1, progress);
                return new AttackPose(Vector3.Lerp(a.Wrist, b.Wrist, t), Vector3.Slerp(a.Blade, b.Blade, t),
                    Mathf.Lerp(a.Yaw, b.Yaw, t), Mathf.Lerp(a.Pitch, b.Pitch, t), Mathf.Lerp(a.Shift, b.Shift, t));
            }
        }
    }
}
