using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Deterministic particle fields for the stage: void dust, reformation sparks and corrupted ash.
    // Positions are pure functions of the sequence clock so debug seeks and skips stay consistent.
    public sealed partial class WorldMergeStage
    {
        private const int DustCount = 220;
        private const int ReformCount = 460;
        private const int AshCount = 250;
        private const float HallHeight = 6.4f;

        private ParticleSystem dustSystem, reformSystem, ashSystem;
        private ParticleSystem.Particle[] dustBuffer, reformBuffer, ashBuffer;
        private DustSeed[] dustSeeds;
        private ReformSeed[] reformSeeds;
        private AshSeed[] ashSeeds;
        private Material particleMaterial;

        private struct DustSeed
        {
            public Vector3 basePos;
            public Vector3 drift;
            public float size, phase, speed, twinkle;
            public Color color;
        }

        private struct ReformSeed
        {
            public Vector3 start, target;
            public int group;
            public float delay, size, swirl, phase;
            public Color color;
        }

        private struct AshSeed
        {
            public Vector3 basePos;
            public float fall, sway, phase, size, angle, radius;
        }

        private void BuildParticles()
        {
            var shader = Resources.Load<Shader>("WorldMerge/StageParticle");
            particleMaterial = Own(new Material(shader));
            var container = Own(new GameObject("Stage Particles"));
            container.transform.SetParent(transform, false);
            particleMaterial.SetFloat("_Softness", 1.15f);

            var rnd = new System.Random(20261217);
            float R() => (float)rnd.NextDouble();

            dustSeeds = new DustSeed[DustCount];
            for (int i = 0; i < DustCount; i++)
            {
                bool near = i % 3 == 0;
                dustSeeds[i] = new DustSeed
                {
                    basePos = new Vector3(Mathf.Lerp(-5.5f, 5.5f, R()), Mathf.Lerp(0.2f, 5.2f, R()), Mathf.Lerp(near ? -9.4f : -8.6f, near ? -6.4f : -2.8f, R())),
                    drift = new Vector3((R() - 0.5f) * 0.05f, 0.02f + R() * 0.045f, (R() - 0.5f) * 0.03f),
                    size = Mathf.Lerp(near ? 0.012f : 0.03f, near ? 0.032f : 0.07f, R()),
                    phase = R() * 6.2832f,
                    speed = 0.35f + R() * 0.8f,
                    twinkle = 0.25f + R() * 0.6f,
                    color = Color.Lerp(new Color(0.55f, 0.85f, 1f, 1f), new Color(1f, 0.82f, 0.5f, 1f), R() * 0.55f)
                };
            }
            dustSystem = MakeSystem("Void dust", DustCount, BrightLayer, container.transform);
            dustBuffer = new ParticleSystem.Particle[DustCount];

            reformSeeds = new ReformSeed[ReformCount];
            for (int i = 0; i < ReformCount; i++)
            {
                int group = i % 5 == 0 ? 0 : i % 5 == 1 || i % 5 == 2 ? 1 : i % 5 == 3 ? 2 : 3;
                reformSeeds[i] = new ReformSeed
                {
                    start = new Vector3(Mathf.Lerp(-6.5f, 6.5f, R()), Mathf.Lerp(0.5f, 6.8f, R()), Mathf.Lerp(-7.8f, 6.5f, R())),
                    target = ReformTarget(group, R()),
                    group = group,
                    delay = R(),
                    size = 0.022f + R() * 0.055f,
                    swirl = 0.35f + R() * 1.15f,
                    phase = R() * 6.2832f,
                    color = Color.Lerp(new Color(1f, 0.78f, 0.4f, 1f), new Color(1f, 0.97f, 0.88f, 1f), R() * 0.7f)
                };
            }
            reformSystem = MakeSystem("Reformation sparks", ReformCount, BrightLayer, container.transform);
            reformBuffer = new ParticleSystem.Particle[ReformCount];

            ashSeeds = new AshSeed[AshCount];
            for (int i = 0; i < AshCount; i++)
            {
                ashSeeds[i] = new AshSeed
                {
                    basePos = new Vector3(Mathf.Lerp(-6.2f, 6.2f, R()), R() * HallHeight, Mathf.Lerp(-8.4f, 8.2f, R())),
                    fall = 0.35f + R() * 0.6f,
                    sway = 0.1f + R() * 0.3f,
                    phase = R() * 6.2832f,
                    size = 0.02f + R() * 0.045f,
                    angle = R() * 6.2832f,
                    radius = 0.35f + R() * 1.15f
                };
            }
            ashSystem = MakeSystem("Corrupted ash", AshCount, DarkLayer, container.transform);
            ashBuffer = new ParticleSystem.Particle[AshCount];
        }

        private static Vector3 ReformTarget(int group, float r)
        {
            float r1 = Mathf.Repeat(r * 7.13f, 1f), r2 = Mathf.Repeat(r * 13.7f, 1f), r3 = Mathf.Repeat(r * 3.37f, 1f);
            switch (group)
            {
                case 0: // floor
                    return new Vector3(Mathf.Lerp(-6.3f, 6.3f, r1), 0.03f, Mathf.Lerp(-8.6f, 8.8f, r2));
                case 1: // shelves and walls
                    return new Vector3((r3 < 0.5f ? -1f : 1f) * Mathf.Lerp(5.4f, 6.3f, r1), Mathf.Lerp(0.5f, 6.4f, r2), Mathf.Lerp(-8.2f, 8.4f, r3));
                case 2: // staircase and furniture
                    return new Vector3(Mathf.Lerp(-0.9f, 2.3f, r1), Mathf.Lerp(0.15f, 4.2f, r2), Mathf.Lerp(0.2f, 5.6f, r3));
                default: // roof frames and windows
                    return r3 < 0.6f
                        ? new Vector3(Mathf.Lerp(-6.1f, 6.1f, r1), Mathf.Lerp(6.9f, 7.45f, r2), Mathf.Lerp(-8.6f, 8.6f, r3))
                        : new Vector3((r1 < 0.5f ? -1f : 1f) * Mathf.Lerp(5.6f, 6.75f, r2), Mathf.Lerp(0.7f, 7.2f, r1), Mathf.Lerp(-8.2f, 8.6f, r3));
            }
        }

        private ParticleSystem MakeSystem(string name, int capacity, int layer, Transform parent)
        {
            var go = Own(new GameObject(name));
            go.transform.SetParent(parent, false);
            go.layer = layer;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = 0.04f;
            main.maxParticles = capacity + 16;
            main.startColor = Color.white;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            ps.Emit(capacity);
            return ps;
        }

        public void SetDustActive(bool active)
        {
            if (dustSystem && dustSystem.gameObject.activeSelf != active) dustSystem.gameObject.SetActive(active);
        }

        public void SetReformActive(bool active)
        {
            if (reformSystem && reformSystem.gameObject.activeSelf != active) reformSystem.gameObject.SetActive(active);
        }

        public void SetAshActive(bool active)
        {
            if (ashSystem && ashSystem.gameObject.activeSelf != active) ashSystem.gameObject.SetActive(active);
        }

        public void UpdateDust(float time, float intensity, bool reduced)
        {
            if (!dustSystem || !dustSystem.gameObject.activeSelf) return;
            int n = Mathf.RoundToInt(DustCount*ArcaneArchive.Core.PcVrQuality.Density);
            for (int i = 0; i < n; i++)
            {
                var seed = dustSeeds[i];
                Vector3 p = seed.basePos + seed.drift * time;
                // Wrap vertical drift within the void volume.
                p.y = Mathf.Repeat(p.y - 0.2f, 5.2f) + 0.2f;
                if (!reduced)
                {
                    p.x += Mathf.Sin(time * seed.speed + seed.phase) * 0.12f;
                    p.z += Mathf.Cos(time * seed.speed * 0.8f + seed.phase) * 0.05f;
                }
                float twinkle = 0.55f + 0.45f * Mathf.Sin(time * (0.6f + seed.twinkle) + seed.phase * 2f);
                Color c = seed.color;
                c.a = Mathf.Clamp01(intensity * twinkle * (0.35f + 0.65f * seed.twinkle));
                dustBuffer[i].position = p;
                dustBuffer[i].startColor = c;
                dustBuffer[i].startSize = seed.size;
                dustBuffer[i].startLifetime = 100000f;
                dustBuffer[i].remainingLifetime = 99999f;
                dustBuffer[i].velocity = Vector3.zero;
            }
            dustSystem.SetParticles(dustBuffer, n);
        }

        private static readonly float[] GroupStart = { 0f, 0.18f, 0.40f, 0.56f };
        private static readonly float[] GroupDuration = { 0.40f, 0.42f, 0.40f, 0.40f };

        public void UpdateReform(float progress, bool reduced)
        {
            if (!reformSystem || !reformSystem.gameObject.activeSelf) return;
            int n = Mathf.RoundToInt(ReformCount*ArcaneArchive.Core.PcVrQuality.Density);
            for (int i = 0; i < n; i++)
            {
                var seed = reformSeeds[i];
                float begin = GroupStart[seed.group] + seed.delay * 0.12f;
                float local = Mathf.Clamp01((progress - begin) / GroupDuration[seed.group]);
                float ease = local * local * (3f - 2f * local);
                Vector3 target = seed.target;
                Vector3 pos = Vector3.Lerp(seed.start, target, ease);
                if (!reduced)
                {
                    float swirl = Mathf.Sin(Mathf.PI * local) * seed.swirl;
                    pos += new Vector3(Mathf.Cos(seed.phase + progress * 9f) * swirl, Mathf.Sin(seed.phase + progress * 7f) * swirl * 0.6f,
                        Mathf.Sin(seed.phase * 1.7f + progress * 5f) * swirl * 0.5f);
                }
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(local * 8f));
                float settle = Mathf.Clamp01((progress - (begin + GroupDuration[seed.group])) / 0.16f);
                float a = fadeIn * (1f - settle);
                Color c = seed.color;
                c.a = Mathf.Clamp01(a * 1.1f);
                reformBuffer[i].position = pos;
                reformBuffer[i].startColor = c;
                reformBuffer[i].startSize = seed.size * (reduced ? 0.9f : 1f);
                reformBuffer[i].startLifetime = 100000f;
                reformBuffer[i].remainingLifetime = 99999f;
                reformBuffer[i].velocity = Vector3.zero;
            }
            reformSystem.SetParticles(reformBuffer, n);
        }

        // convergence 0 = ordinary falling ash; 1 = all ash stops and streams back into the emblem, turning gold.
        public void UpdateAsh(float time, float convergence, float fallSpeed, bool reduced)
        {
            if (!ashSystem || !ashSystem.gameObject.activeSelf) return;
            int n = Mathf.RoundToInt(AshCount*ArcaneArchive.Core.PcVrQuality.Density);
            float c = Mathf.Clamp01(convergence);
            float easeC = c * c * (3f - 2f * c);
            Color ashColor = new Color(0.52f, 0.45f, 0.62f, 1f);
            Color goldColor = new Color(1f, 0.8f, 0.42f, 1f);
            for (int i = 0; i < n; i++)
            {
                var seed = ashSeeds[i];
                float fall = reduced ? fallSpeed * 0.5f : fallSpeed;
                float y = Mathf.Repeat(seed.basePos.y - time * fall * seed.fall, HallHeight);
                float sway = reduced ? 0f : 1f;
                Vector3 falling = new Vector3(
                    seed.basePos.x + Mathf.Sin(time * 0.45f + seed.phase) * seed.sway * sway,
                    y + 0.05f,
                    seed.basePos.z + Mathf.Cos(time * 0.37f + seed.phase) * seed.sway * sway);
                if (easeC <= 0f)
                {
                    ashBuffer[i].position = falling;
                    ashBuffer[i].startColor = new Color(ashColor.r, ashColor.g, ashColor.b, 0.7f * (0.7f + 0.3f * Mathf.Sin(time * 1.3f + seed.phase)));
                    ashBuffer[i].startSize = seed.size;
                }
                else
                {
                    float angle = seed.angle + easeC * 5.5f;
                    float radius = seed.radius * (1f - easeC * 0.94f);
                    Vector3 gather = EmblemAnchor + new Vector3(
                        Mathf.Cos(angle) * radius,
                        -0.15f + Mathf.Sin(seed.phase + easeC * 3f) * 0.35f * (1f - easeC) + easeC * 0.2f,
                        Mathf.Sin(angle) * radius * 0.55f);
                    float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((c - Mathf.Repeat(seed.phase * 0.37f, 0.5f) * 0.4f) * 2.2f));
                    Vector3 pos = Vector3.Lerp(falling, gather, pull);
                    Color col = Color.Lerp(ashColor, goldColor * 1.25f, pull);
                    col.a = Mathf.Lerp(0.7f, 0.95f, pull) * (1f - Mathf.Clamp01((c - 0.9f) / 0.1f));
                    ashBuffer[i].position = pos;
                    ashBuffer[i].startColor = col;
                    ashBuffer[i].startSize = seed.size * (1f - 0.35f * pull);
                }
                ashBuffer[i].startLifetime = 100000f;
                ashBuffer[i].remainingLifetime = 99999f;
                ashBuffer[i].velocity = Vector3.zero;
            }
            ashSystem.SetParticles(ashBuffer, n);
        }
    }
}
