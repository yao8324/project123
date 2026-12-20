using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed class ArchiveShelfGuide : MonoBehaviour
    {
        const int Count = 146;
        readonly ParticleSystem.Particle[] dust = new ParticleSystem.Particle[Count];
        ParticleSystem embers;
        Material glow;

        public void Initialize()
        {
            embers = gameObject.AddComponent<ParticleSystem>();
            embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = embers.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Count;
            main.startSpeed = 0;
            var emission = embers.emission;
            emission.enabled = false;
            var shape = embers.shape;
            shape.enabled = false;
            glow = new Material(Resources.Load<Shader>("WorldMerge/StageParticle"));
            glow.SetFloat("_Softness", .63f);
            var rend = embers.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = glow;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        void OnDestroy() { if (glow) Destroy(glow); }

        public void Present(Vector3[] route)
        {
            float time = ArcaneArchive.Core.WorldMergeSettings.ReducedMotion ? 0 : Time.unscaledTime;
            float distance = 0;
            for (int i=1; i<route.Length; i++) distance += Vector3.Distance(route[i-1],route[i]);
            float length = Mathf.Min(10, distance);
            int count=0;
            int limit = Mathf.RoundToInt(Count*ArcaneArchive.Core.PcVrQuality.Density);
            for (int i=0; i<limit; i++)
            {
                float along = Mathf.Repeat(i*(10.37f/limit)+time*1.32f,10.37f);
                if (along>=length || along<.45f) continue;
                float age = Mathf.Repeat(time*.74f+i*.618f,1);
                float falloff = Mathf.Clamp01(length-along)*Mathf.Clamp01(along-.45f)*Mathf.Clamp01(distance-1);
                float pulse = .67f+.33f*Mathf.Cos(along*3-time*4);
                Vector3 p=Sample(route,along);
                p.x+=Mathf.Sin(i*13.1f+age)*.14f;
                p.z+=Mathf.Cos(i*8.83f+age)*.13f;
                p.y+=.075f+age*age*(.17f+.13f*Mathf.Cos(i*1.75f));
                dust[count++]=new ParticleSystem.Particle {
                    position=p, startLifetime=10,remainingLifetime=10,
                    startSize=(i%6==0?.205f:.057f+.036f*age),
                    startColor=new Color(1f,.46f+age*.39f,.11f+age*.23f,
                        Mathf.Sin(age*Mathf.PI)*pulse*falloff*(i%6==0?.45f:.9f))
                };
            }
            if (!embers.isPlaying) embers.Play();
            embers.SetParticles(dust,count);
        }

        private static Vector3 Sample(Vector3[] route, float distance)
        {
            for (int i = 1; i < route.Length; i++)
            {
                float length = Vector3.Distance(route[i - 1], route[i]);
                if (distance <= length && length > .0001f)
                    return Vector3.Lerp(route[i - 1], route[i], distance / length);
                distance -= length;
            }
            return route[route.Length - 1];
        }
    }
}
