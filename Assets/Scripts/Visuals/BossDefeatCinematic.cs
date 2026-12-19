using System;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed partial class BossDefeatCinematic : MonoBehaviour
    {
        internal enum Subject { Soulbinder, Warden, Knight }

        internal static BossDefeatCinematic Play(Camera camera, Transform boss, Subject subject,
            Material sparks, Action<float> pose, Action finished, Transform destination = null)
        {
            var shot = new GameObject("Boss defeat cinematic").AddComponent<BossDefeatCinematic>();
            shot.destination = destination;
            shot.Setup(camera, boss, subject, sparks, pose, finished);
            return shot;
        }

        Camera view;
        Transform boss;
        Subject subject;
        Action<float> pose;
        Action finished;
        Vector3 cameraPosition, bossPosition, approach;
        SoulVeil veil;
        Quaternion cameraRotation;
        float fieldOfView, elapsed;
        LineRenderer[] traces;
        bool cameraMoved;
        Light rim;
        float safeDistance;
        bool still, shakeEnabled;
        readonly RaycastHit[] obstacles=new RaycastHit[24];
        GameObject weapon;
        float Duration => subject == Subject.Warden ? 3.8f : subject == Subject.Knight ? 5.6f : 3.65f;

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
            approach = Vector3.ProjectOnPlane(view.transform.position - bossPosition, Vector3.up).normalized;
            if (approach.sqrMagnitude < .01f) approach = -Vector3.forward;

            still = ArcaneArchive.Core.WorldMergeSettings.ReducedMotion;
            shakeEnabled = ArcaneArchive.Core.WorldMergeSettings.ShakeEnabled;
            var model=view.GetComponentInChildren<ArcaneArchive.Player.FirstPersonViewModel>();
            if(model){weapon=model.gameObject;weapon.SetActive(false);}
            rim=gameObject.AddComponent<Light>();
            rim.type=LightType.Point;
            rim.range=kind==Subject.Knight?7:5;
            rim.shadows=LightShadows.None;
            rim.color=kind==Subject.Soulbinder?new Color(.68f,.46f,1):
                kind==Subject.Warden?new Color(.53f,.85f,1):new Color(1,.69f,.31f);
            rim.intensity=0;
            transform.position=bossPosition-approach*1.2f+Vector3.up*2.3f;
            PrepareFinale(material);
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
            RestoreBones();
            pose?.Invoke(dt * Mathf.SmoothStep(.02f, 1, elapsed / .42f));
            SampleFinale(progress);
            SampleBoss(progress);
            if(!ArcaneArchive.Core.TrackedView.Active)SampleCamera(progress);
            SampleTraces(progress);
            if (progress >= 1) Complete();
        }

        void SampleBoss(float progress)
        {
            if (subject == Subject.Soulbinder)
            {
                float fall=Ease(progress,.24f,.63f);
                float recoil=Mathf.Sin(Ease(progress,0,.28f)*Mathf.PI);
                Tilt("Chest",-16*recoil+31*fall,boss.right);
                Tilt("Head",-12*recoil+24*Ease(progress,.32f,.56f),boss.right);
                Tilt("FrontCloth",-18*fall,boss.right);
                Tilt("BackCloth",22*Ease(progress,.34f,.65f),boss.right);
                boss.position=bossPosition+Vector3.up*(.12f*recoil-.28f*fall);
                if(progress>.36f)
                {
                    veil ??= new SoulVeil(boss);
                    veil.Sample(Ease(progress,.36f,.82f));
                }
            }
        }

        void SampleCamera(float progress)
        {
            float move = still ? .48f : Ease(progress, 0, .93f);
            float impact = shakeEnabled ? Mathf.Exp(-progress * 18) : 0;
            float yaw, height, distance, lift, fov;
            switch(subject)
            {
                case Subject.Soulbinder:
                    // Follow the released soul and let the empty altar come into frame.
                    float rise=Ease(progress,.28f,.93f);
                    height=1.98f+.18f*rise;
                    yaw=Mathf.Lerp(-22,18,move);
                    distance=6.15f+.78f*move;
                    lift=.32f-.94f*move;
                    fov=49-4*move;
                    break;
                case Subject.Warden:
                    height=1.52f-.81f*Ease(progress,.15f,.75f);
                    yaw=Mathf.Lerp(18,-9,move);
                    distance=5.35f-.88f*move;
                    lift=.42f+1.56f*move;
                    fov=49-6*move;
                    break;
                default:
                    height=2.18f-.68f*Ease(progress,.2f,.75f);
                    yaw=Mathf.Lerp(-10,32,move);
                    distance=7.25f+1.52f*move;
                    lift=-1.24f+1.58f*move;
                    fov=51-6*move;
                    break;
            }
            var focus=bossPosition+Vector3.up*height;
            if (destination && !still)
            {
                var toward = Vector3.ProjectOnPlane(destination.position-bossPosition, Vector3.up);
                focus += Vector3.ClampMagnitude(toward, 2.3f)*Ease(progress,.58f,.98f);
            }
            var bearing=Quaternion.AngleAxis(yaw,Vector3.up)*approach;
            var offset=bearing*distance+Vector3.up*lift;
            float limit=offset.magnitude;
            int count=Physics.SphereCastNonAlloc(focus,.16f,offset.normalized,obstacles,limit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=obstacles[i];
                if(hit.transform.IsChildOf(boss) || hit.transform.IsChildOf(view.transform.root)) continue;
                limit=Mathf.Min(limit,Mathf.Max(.5f,hit.distance-.14f));
            }
            safeDistance=!cameraMoved?limit:Mathf.Min(limit,safeDistance+Time.unscaledDeltaTime*4);
            var desired=focus+offset.normalized*safeDistance;
            var roll=Quaternion.Euler(0,0,impact*1.45f*Mathf.Sin(elapsed*44));
            view.transform.SetPositionAndRotation(desired,Quaternion.LookRotation(focus-desired)*roll);
            view.fieldOfView=fov+4*impact;
            rim.intensity=(subject==Subject.Knight?10:6)*Ease(progress,0,.18f)*(1-Ease(progress,.5f,.92f));
            cameraMoved=true;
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
            if(ArcaneArchive.Core.TrackedView.Active)return;
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.black;
            float height = Screen.height * .09f * Ease(elapsed, 0, .22f) * (1-Ease(elapsed,Duration-.30f,Duration));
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
            if(subject==Subject.Soulbinder && boss && elapsed>0)boss.position=bossPosition;
            elapsed=0;
            veil?.Release();veil=null;
            RestoreFinale();
            if(weapon){weapon.SetActive(true);weapon=null;}
            if (!cameraMoved || !view || ArcaneArchive.Core.TrackedView.Active) return;
            view.transform.SetLocalPositionAndRotation(cameraPosition, cameraRotation);
            view.fieldOfView = fieldOfView;
            cameraMoved = false;
        }

        void OnDestroy() => RestoreCamera();

        static float Ease(float value, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));
    }
}
