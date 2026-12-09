using System;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed class BossDefeatCinematic : MonoBehaviour
    {
        internal enum Subject { Soulbinder, Warden, Knight }

        internal static BossDefeatCinematic Play(Camera camera, Transform boss, Subject subject,
            Material sparks, Action<float> pose, Action finished)
        {
            var shot = new GameObject("Boss defeat cinematic").AddComponent<BossDefeatCinematic>();
            shot.Setup(camera, boss, subject, sparks, pose, finished);
            return shot;
        }

        Camera view;
        Transform boss;
        Subject subject;
        Action<float> pose;
        Action finished;
        Vector3 cameraPosition, bossPosition, bossScale, approach;
        Quaternion cameraRotation, bossRotation;
        float fieldOfView, elapsed;
        LineRenderer[] traces;
        bool cameraMoved;
        float Duration => subject == Subject.Warden ? 3.35f : subject == Subject.Knight ? 3f : 2.8f;

        void Setup(Camera camera, Transform target, Subject kind, Material material, Action<float> samplePose, Action onFinished)
        {
            view = camera;
            boss = target;
            subject = kind;
            pose = samplePose;
            finished = onFinished;
            cameraPosition = view.transform.localPosition;
            cameraRotation = view.transform.localRotation;
            fieldOfView = view.fieldOfView;
            bossPosition = boss.position;
            bossRotation = boss.rotation;
            bossScale = boss.localScale;
            approach = Vector3.ProjectOnPlane(view.transform.position - bossPosition, Vector3.up).normalized;
            if (approach.sqrMagnitude < .01f) approach = -Vector3.forward;

            if (!material) return;
            traces = new LineRenderer[14];
            for (int i = 0; i < traces.Length; i++)
            {
                var part = new GameObject("Defeat fragment");
                part.transform.SetParent(transform, false);
                var trace = part.AddComponent<LineRenderer>();
                trace.sharedMaterial = material;
                trace.positionCount = 2;
                trace.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trace.receiveShadows = false;
                trace.enabled = false;
                traces[i] = trace;
            }
        }

        void LateUpdate()
        {
            if (!view || !boss)
            {
                Complete();
                return;
            }

            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            elapsed += dt;
            float progress = Mathf.Clamp01(elapsed / Duration);
            pose?.Invoke(dt);
            SampleBoss(progress);
            SampleCamera(progress);
            SampleTraces(progress);
            if (progress >= 1) Complete();
        }

        void SampleBoss(float progress)
        {
            if (subject == Subject.Soulbinder)
            {
                float release = Ease(progress, .32f, .94f);
                float recoil = Mathf.Sin(Mathf.Clamp01(progress / .28f) * Mathf.PI);
                boss.SetPositionAndRotation(bossPosition + Vector3.up * (.2f * recoil + 1.6f * release),
                    bossRotation * Quaternion.Euler(-19 * recoil, 28 * release, 15 * release));
                boss.localScale = bossScale * Mathf.Lerp(1, .02f, release);
            }
            else if (subject == Subject.Knight)
            {
                float collapse = Ease(progress, .18f, .72f);
                boss.SetPositionAndRotation(bossPosition + Vector3.down * (.35f * collapse),
                    bossRotation * Quaternion.Euler(15 * collapse, 0, 12 * collapse));
            }
            // The Warden's authored skeletal defeat clip already supplies its fall.
        }

        void SampleCamera(float progress)
        {
            float distance = subject == Subject.Knight ? 7.0f : 5.6f;
            float height = subject == Subject.Knight ? 1.85f : 1.42f;
            float settle = Ease(progress, 0, 1);
            var focus = bossPosition + Vector3.up * (height + (subject == Subject.Soulbinder ? .35f * settle : -.48f * settle));
            var bearing = Quaternion.AngleAxis(Mathf.Lerp(-25f, 24f, settle), Vector3.up) * approach;
            var desired = focus + bearing * (distance - 1.15f * settle) + Vector3.up * Mathf.Lerp(.7f, .20f, settle);
            var offset = desired - focus;
            if (Physics.SphereCast(focus, .16f, offset.normalized, out var hit, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                desired = focus + offset.normalized * Mathf.Clamp(hit.distance - .24f, 1.5f, offset.magnitude);
            view.transform.SetPositionAndRotation(desired, Quaternion.LookRotation(focus - desired));
            view.fieldOfView = Mathf.Lerp(50, 43, settle);
            cameraMoved = true;
        }

        void SampleTraces(float progress)
        {
            if (traces == null) return;
            for (int i = 0; i < traces.Length; i++)
            {
                float start = .27f + i % 5 * .035f;
                float age = (progress - start) / .49f;
                var trace = traces[i];
                trace.enabled = age > 0 && age < 1;
                if (!trace.enabled) continue;
                float angle = i * 137.5f + (subject == Subject.Soulbinder ? age * 72 : 0);
                var direction = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                float radius = Mathf.Lerp(.45f, subject == Subject.Knight ? 3.6f : 2.65f, age);
                float rise = subject == Subject.Soulbinder ? 1.1f + 2.65f * age :
                    subject == Subject.Warden ? .45f + Mathf.Sin(age * Mathf.PI) * (.7f + i % 3 * .3f) :
                    .18f + Mathf.Sin(age * Mathf.PI) * (.30f + i % 4 * .14f);
                var point = bossPosition + Vector3.up * rise + direction * radius;
                trace.SetPosition(0, point - direction * .24f + Vector3.up * .19f);
                trace.SetPosition(1, point);
                trace.startWidth = Mathf.Sin(Mathf.PI * age) * .075f;
                trace.endWidth = 0;
            }
        }

        void OnGUI()
        {
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.black;
            float height = Screen.height * .085f * Ease(elapsed, 0, .18f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - height, Screen.width, height), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.matrix = matrix;
        }

        internal void Cancel()
        {
            finished = null;
            RestoreCamera();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void Complete()
        {
            var next = finished;
            Cancel();
            next?.Invoke();
        }

        void RestoreCamera()
        {
            if (!cameraMoved || !view) return;
            view.transform.SetLocalPositionAndRotation(cameraPosition, cameraRotation);
            view.fieldOfView = fieldOfView;
            cameraMoved = false;
        }

        void OnDestroy() => RestoreCamera();

        static float Ease(float value, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));
    }
}
