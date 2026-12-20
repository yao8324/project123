using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArcaneArchive.Core
{
    // Only the running session owns these renderers. Leave both authored desktop assets intact.
    [DefaultExecutionOrder(-9500)]
    internal sealed class PcVrQuality : MonoBehaviour
    {
        static PcVrQuality owner;
        RenderPipelineAsset previous;
        UniversalRenderPipelineAsset profile, hall, stage, appliedSource;
        int frameRate, sync;
        bool active, lastDetail;

        internal static float Density => !TrackedView.Active ? 1 : WorldMergeSettings.VrDetail ? .78f : .55f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialise()
        {
            if (owner || Application.isBatchMode) return;
            var go = new GameObject("Sixth Chime • XR quality");
            owner = go.AddComponent<PcVrQuality>();
            DontDestroyOnLoad(go);
        }

        // The sanctuary has its own renderer, materials and lighting. Keep that renderer
        // for this chapter and restore the hall's independent XR profile when it ends.
        internal static bool EnterStage(UniversalRenderPipelineAsset asset)
        {
            if (!owner || !asset || !TrackedView.Active) return false;
            owner.stage = asset;
            owner.Apply();
            return true;
        }

        internal static void LeaveStage(UniversalRenderPipelineAsset asset)
        {
            if (!owner || owner.stage != asset) return;
            owner.stage = null;
            owner.Apply();
        }

        internal static void Refresh()
        {
            if (owner) owner.Apply();
        }

        void Update()
        {
            if (TrackedView.Active != active || (active && lastDetail != WorldMergeSettings.VrDetail)) Apply();
        }

        void Apply()
        {
            if (!TrackedView.Active) { Restore(); return; }
            if (!active)
            {
                previous = QualitySettings.renderPipeline;
                int high = Array.IndexOf(QualitySettings.names,"Ultra");
                // Start from one common renderer even if desktop Balanced has disabled shadows.
                hall = (high >= 0 ? QualitySettings.GetRenderPipelineAssetAt(high) :
                    GraphicsSettings.currentRenderPipeline) as UniversalRenderPipelineAsset;
                frameRate = Application.targetFrameRate;
                sync = QualitySettings.vSyncCount;
                active = true;
                // Real headset timing belongs to OpenXR. Cap only the editor's simulated input.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = Application.isEditor && !PcVrSession.Live ? 90 : -1;
            }

            bool detail = WorldMergeSettings.VrDetail;
            var source = stage ? stage : hall;
            if (profile && source == appliedSource && detail == lastDetail && QualitySettings.renderPipeline == profile) return;
            lastDetail = detail;
            if (!source) return;

            var next = Instantiate(source);
            next.name = source.name + (detail ? " • VR Detail" : " • VR Performance");
            next.hideFlags = HideFlags.DontSave;
            next.renderScale = detail ? 1f : .88f;
            next.msaaSampleCount = 2;
            next.shadowDistance = Mathf.Min(source.shadowDistance, detail ? 34 : 22);
            next.shadowCascadeCount = Mathf.Min(source.shadowCascadeCount, detail ? 2 : 1);
            next.mainLightShadowmapResolution = Mathf.Min(source.mainLightShadowmapResolution, detail ? 2048 : 1024);
            next.additionalLightsShadowmapResolution = Mathf.Min(source.additionalLightsShadowmapResolution, detail ? 1024 : 512);
            next.maxAdditionalLightsCount = Mathf.Min(source.maxAdditionalLightsCount, detail ? 4 : 2);
            QualitySettings.renderPipeline = next;
            if (profile) Destroy(profile);
            profile = next;
            appliedSource = source;
        }

        void Restore()
        {
            if (!active) return;
            if (QualitySettings.renderPipeline == profile) QualitySettings.renderPipeline = previous;
            if (profile) Destroy(profile);
            QualitySettings.vSyncCount = sync;
            Application.targetFrameRate = frameRate;
            profile = appliedSource = hall = null;
            previous = null;
            active = false;
        }

        void OnDisable()
        {
            Restore();
            if (owner == this) owner = null;
        }
    }
}
