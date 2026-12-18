using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed partial class WorldMergeDirector
    {
        private bool rebirthSweepStarted, rebirthVoiceStarted;

        // ~12 s epilogue after the final seal: ash reverses into the emblem, the rift cools from red to gold,
        // the dark hall gives way to the glorious library and IRIS speaks again.
        private void ApplyRebirth(float t)
        {
            float duration = config.rebirthDuration;
            stage.SetScreenVisible(false);
            stage.SetLanterns(true, true);
            stage.SetDustActive(false);
            stage.SetReformActive(false);
            stage.RevealBrightGeometry(true, true, true);
            stage.SetEmblems(true, true);
            stage.SetCameraPose(HallCamPos, HallCamLook, HallFov);
            stage.SetBrightCameraActive(true);
            stage.SetDarkCameraActive(true);
            overlay.SetHoloCanvasAlpha(0f);
            overlay.SetWarning("", 0f, 0f);
            overlay.SetWarningSubtitle("", 0f);
            overlay.SetFade(0f);
            overlay.SetSkipVisible(true, SkipLabel());

            float convergence = Ease(0.35f, 6.2f, t);
            stage.SetAshActive(true);
            stage.UpdateAsh(t, convergence, 0.35f, reduced);

            // Same hanging emblem: its vein lines go dark first, then relight in gold as the hall is restored.
            float extinguish = 1f - Ease(0.15f, 1.45f, t);
            float reignite = Ease(1.7f, 5.4f, t);
            if (stage.EmblemDarkMaterial)
            {
                float veins = Mathf.Max(extinguish, reignite);
                float pulse = 0.86f + 0.14f * Mathf.Sin(t * 2.6f);
                stage.EmblemDarkMaterial.SetFloat("_GoldVein", reignite);
                stage.EmblemDarkMaterial.SetFloat("_Corruption", veins);
                stage.EmblemDarkMaterial.SetFloat("_Emission", 1.35f * veins * pulse);
            }
            if (stage.EmblemBrightMaterial)
            {
                stage.EmblemBrightMaterial.SetFloat("_Glow", Mathf.Lerp(0.75f, 1.35f, Ease(3.0f, 7.0f, t)));
                stage.EmblemBrightMaterial.SetFloat("_Fade", Mathf.Lerp(0.35f, 1f, Ease(2.8f, 7.0f, t)));
            }

            float reveal = Ease(config.rebirthBrightStart, config.rebirthBrightEnd, t);
            float mix = 1f - reveal;
            float settle = 1f - Ease(0f, 5.6f, t);
            float distort = settle * (reduced ? 0.10f : 0.5f);
            float split = settle * (reduced ? 0f : 0.35f);
            float tear = settle * (reduced ? 0f : 0.4f);
            float brightness = Mathf.Lerp(0.95f, 1.04f, reveal);
            overlay.SetComposite(mix, 0f, distort, split, tear, 0f, 0f, brightness, 0f, 0.3f);

            if (!rebirthSweepStarted)
            {
                rebirthSweepStarted = true;
                PlayFrom(sweepSource, "sfx_rebirth_sweep", 0f);
            }
            if (!rebirthVoiceStarted && t >= config.rebirthVoiceStart)
            {
                rebirthVoiceStarted = true;
                string path = "voice_" + (english ? "en_" : "zh_") + "08";
                PlayFrom(voiceSource, path, Mathf.Max(0f, t - config.rebirthVoiceStart));
            }

            string text = config.RecoveryText(english);
            float subAlpha = Ease(config.rebirthVoiceStart - 0.15f, config.rebirthVoiceStart + 0.3f, t) *
                             (1f - Ease(duration - 0.9f, duration - 0.35f, t));
            overlay.SetSubtitle(text, new Color(1f, 0.95f, 0.84f, 1f), subAlpha);

            float titleAlpha = Ease(config.rebirthTitleIn, config.rebirthTitleIn + 0.6f, t) *
                               (1f - Ease(config.rebirthTitleOut - 0.8f, config.rebirthTitleOut, t));
            overlay.SetTitle(config.GloriousTitle(english), titleAlpha, new Color(1f, 0.95f, 0.84f, 1f));

            if (t >= duration)
            {
                Handoff(MemoryLibraryFlow.BeginRecoveredLibrary);
            }
        }
    }
}
