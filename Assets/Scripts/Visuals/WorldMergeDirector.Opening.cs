using System.Text;
using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed partial class WorldMergeDirector
    {
        private static readonly Vector3 HallCamPos = new Vector3(0f, 2.22f, -8.75f);
        private static readonly Vector3 HallCamLook = new Vector3(0f, 3.0f, 2.0f);
        private const float HallFov = 58f;

        private bool[] lineVoices;
        private bool bootStarted, openStarted, beepStarted, alarmStarted;
        private bool lastLineGlitchStarted, blackoutEntered;
        private bool padStarted, twistStarted, crackStarted, snapDone, ambienceStarted;
        private float nextBurst;

        private void ResetSequenceEvents()
        {
            lineVoices = config != null && config.lines != null ? new bool[config.lines.Length] : System.Array.Empty<bool>();
            bootStarted = openStarted = beepStarted = alarmStarted = false;
            lastLineGlitchStarted = blackoutEntered = false;
            padStarted = twistStarted = crackStarted = snapDone = ambienceStarted = false;
            nextBurst = config != null ? config.glitchStart : 0f;
        }

        private string SkipLabel() => projector ? (english ? "Skip · Right secondary" : "跳过 · 右次键") : english ? "Skip  Space" : "跳过  Space";

        private void ApplyOpening(float t)
        {
            if (t < config.blackoutStart)
            {
                ApplyOpeningHolo(t);
                return;
            }
            if (t < config.blackoutEnd)
            {
                if (!blackoutEntered) EnterBlackout();
                return;
            }
            ApplyOpeningAfterBlackout(t);
        }

        private void EnterBlackout()
        {
            blackoutEntered = true;
            StopAllAudio();
            stage.SetScreenVisible(false);
            stage.SetDustActive(false);
            stage.SetReformActive(false);
            stage.SetAshActive(false);
            stage.HideAllBrightGeometry();
            overlay.SetFade(1f);
            overlay.SetSubtitle("", Color.white, 0f);
            overlay.SetWarning("", 0f, 0f);
            overlay.SetWarningSubtitle("", 0f);
            overlay.SetTitle("", 0f, Color.white);
            overlay.SetHoloCanvasAlpha(0f);
            overlay.SetSkipVisible(false);
            overlay.SetComposite(0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f);
        }

        private void ApplyOpeningHolo(float t)
        {
            stage.SetDarkCameraActive(false);
            stage.SetBrightCameraActive(true);
            stage.SetLanterns(false);
            stage.HideAllBrightGeometry();
            stage.SetEmblems(false, false);
            stage.SetReformActive(false);
            stage.SetAshActive(false);
            stage.SetDustActive(true);
            overlay.SetFade(0f);
            overlay.SetTitle("", 0f, Color.white);
            overlay.SetComposite(0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f);
            overlay.SetSkipVisible(true, SkipLabel());
            overlay.SetHoloCanvasAlpha(1f);

            float glitch = Mathf.Clamp01((t - config.glitchStart) / Mathf.Max(0.1f, config.blackoutStart - config.glitchStart));
            float erode = Mathf.Clamp01((t - (config.glitchStart + 0.2f)) / 2.4f);
            float collapse = Mathf.Clamp01((t - config.collapseStart) / Mathf.Max(0.1f, config.collapseEnd - config.collapseStart));

            // Camera pushes slowly toward the glass; reduced motion removes the handheld tremor.
            float push = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(1,config.warningStart)));
            Vector3 camPos = Vector3.Lerp(new Vector3(0f, 2.15f, -8.95f), new Vector3(0f, 2.24f, -7.05f), push);
            Vector3 look = WorldMergeStage.ScreenCenter;
            if (!reduced && glitch > 0f)
                camPos += new Vector3(Mathf.Sin(t * 53f) * 0.012f, Mathf.Sin(t * 41f + 1.3f) * 0.008f, 0f) * glitch;
            stage.SetCameraPose(camPos, look, 55f);
            if (!reduced && glitch > 0f)
                stage.BrightCamera.transform.rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(t * 37f) * 0.9f * glitch);

            float reveal = Mathf.Clamp01((t - 0.35f) / 3.5f);
            float holoFade = Mathf.Clamp01((t - config.collapseEnd) / 0.12f);
            bool holoVisible = t >= 0.30f && t < config.blackoutStart - 0.04f;
            stage.SetScreenVisible(holoVisible);
            if (holoVisible)
            {
                stage.SetHoloState(reveal, reduced ? glitch * 0.3f : glitch, reduced ? erode * 0.35f : erode, reduced ? holoFade * 0.9f : holoFade);
                float scale = reduced ? Mathf.Lerp(1f, 0.74f, collapse) : Mathf.Lerp(1f, 0.05f, Mathf.Pow(collapse, 1.55f));
                Vector3 offset = reduced || collapse <= 0f ? Vector3.zero
                    : new Vector3(Mathf.Sin(t * 61f) * 0.05f, Mathf.Cos(t * 47f) * 0.04f, 0f) * collapse;
                float roll = reduced ? 0f : Mathf.Sin(t * 43f) * 2.2f * collapse;
                stage.SetScreenPose(scale, roll, offset);
            }
            stage.UpdateDust(t, Mathf.Clamp01(0.28f + reveal * 0.8f), reduced);

            // ---- audio cues ----
            if (!bootStarted && t >= 0.25f) { bootStarted = true; PlayFrom(bootSource, "sfx_boot_hum", Mathf.Max(0f, t - 0.25f)); }
            if (!openStarted && t >= 0.55f) { openStarted = true; PlayFrom(openSource, "sfx_screen_open", Mathf.Max(0f, t - 0.55f)); }
            if (!beepStarted && t >= 2.5f) { beepStarted = true; OneShot(beepSource, "sfx_beep", 0.5f); }
            if (!alarmStarted && t >= config.warningStart + 0.3f)
            {
                alarmStarted = true;
                PlayFrom(alarmSource, "sfx_alarm", Mathf.Max(0f, t - (config.warningStart + 0.3f)), true);
            }
            if (t >= config.glitchStart)
            {
                if (t >= nextBurst && t < config.blackoutStart - 0.1f)
                {
                    OneShot(beepSource, "sfx_glitch_burst", 0.5f);
                    nextBurst = t + 0.44f;
                }
            }

            // ---- IRIS dialogue ----
            string activeLine = "";
            float activeAlpha = 0f;
            for (int i = 0; i < config.lines.Length; i++)
            {
                var line = config.lines[i];
                bool last = i == config.lines.Length - 1;
                if (!lineVoices[i] && t >= line.start && t < line.end && (!last || t < config.glitchStart))
                {
                    lineVoices[i] = true;
                    string path = "iris_" + line.id;
                    var clip = Clip(path);
                    float offset = t - line.start;
                    if (clip && offset < clip.length - 0.15f)
                    {
                        voiceSource.clip = clip;
                        voiceSource.volume = 0.95f;
                        voiceSource.Play();
                        if (offset > 0.02f) voiceSource.time = offset;
                    }
                }
                if (t < line.start || t >= line.end) continue;
                float fadeIn = Mathf.Clamp01((t - line.start) / 0.25f);
                float fadeOut = last ? 1f : Mathf.Clamp01((line.end - t) / 0.28f);
                activeAlpha = Mathf.Min(fadeIn, fadeOut);
                activeLine = config.LineText(line, english);
            }

            // The final sentence is interrupted by the collapse.
            if (t >= config.glitchStart && !lastLineGlitchStarted)
            {
                lastLineGlitchStarted = true;
                voiceSource.Stop();
                string path = "iris_" + config.lines[config.lines.Length - 1].id + "_glitch";
                PlayFrom(glitchVoiceSource, path, Mathf.Max(0f, t - config.glitchStart));
            }

            overlay.SetHoloSignal(t >= config.warningStart
                ? (english ? "SIGNAL UNSTABLE" : "信号不稳定")
                : config.IrisRole(english), .9f*(1-Ease(config.glitchStart-.25f,config.glitchStart,t)));
            overlay.SetHoloHeartbeat(t >= config.warningStart
                ? (english ? "LINK LOST  //  RECONNECTING..." : "链路中断  //  正在重连……")
                : (english ? "SIGNAL 98%  ·  CHANNEL STABLE" : "信号强度 98%  ·  通道稳定"));
            // The glass carries status and the eye. Dialogue is shown once in the bottom subtitle.
            overlay.SetHoloLine("", Color.white, 0f);
            overlay.SetIrisEye(reveal, glitch, t, reduced);
            if (!reduced && glitch > 0f)
                overlay.SetHoloOffset((Hash01(t * 37.1f) - 0.5f) * 14f * glitch, (Hash01(t * 29.3f + 4f) - 0.5f) * 8f * glitch);
            else
                overlay.SetHoloOffset(0f, 0f);

            overlay.SetSubtitle(activeLine, new Color(0.96f, 0.98f, 1f, 1f), activeAlpha);
            overlay.SetWave(activeAlpha > 0.02f ? 1f : 0.35f, glitch);

            // ---- crimson warning at the top of the glass ----
            if (t >= config.warningStart)
            {
                string warning = config.Warning(english);
                float appear = Mathf.Clamp01((t - config.warningStart) / 0.25f);
                if (t < config.glitchStart)
                {
                    overlay.SetWarning("", 0f, 0f);
                    overlay.SetWarningSubtitle(warning, appear);
                }
                else
                {
                    string broken = GlitchText(warning, t, glitch, 0.25f + 0.45f * glitch);
                    float blink = 0.6f + 0.4f * Mathf.Clamp01(Mathf.Sin(t * 33f) * 1.6f + 0.4f);
                    overlay.SetWarning("", 0f, 0f);
                    overlay.SetWarningSubtitle(reduced ? warning : broken, appear * blink);
                }

            }
            else
            {
                overlay.SetWarning("", 0f, 0f);
                overlay.SetWarningSubtitle("", 0f);
            }
        }

        private void ApplyOpeningAfterBlackout(float t)
        {
            float reformTime = t - config.reformStart;
            float rp = reformTime / Mathf.Max(0.1f, config.reformDuration);
            stage.SetLanterns(rp > .68f);
            stage.SetScreenVisible(false);
            stage.SetDustActive(false);
            stage.RevealBrightGeometry(true, true, true);
            stage.SetCameraPose(HallCamPos, HallCamLook, HallFov);
            overlay.SetFade(0f);
            overlay.SetHoloCanvasAlpha(0f);
            overlay.SetWarning("", 0f, 0f);
            overlay.SetWarningSubtitle("", 0f);
            overlay.SetSubtitle("", Color.white, 0f);
            overlay.SetWave(0f, 0f);

            if (t < config.twistStart)
            {
                stage.SetDarkCameraActive(false);
                stage.SetBrightCameraActive(true);
                stage.SetAshActive(false);
                bool particles = rp <= 1.02f;
                stage.SetReformActive(particles);
                stage.SetEmblems(rp >= 0.42f, false);
                if (particles)
                {
                    stage.UpdateReform(Mathf.Min(rp, 1.12f), reduced);
                    stage.HideAllBrightGeometry();
                    stage.RevealBrightGeometry(rp >= 0.34f, rp >= 0.52f, rp >= 0.74f);
                }
                overlay.SetComposite(0f, 0f, 0f, 0f, 0f, 0f, 0f, Mathf.Lerp(0.74f, 1f, Ease(0.25f, 0.8f, rp)), 0f);
                overlay.SetSkipVisible(true, SkipLabel());
                if (!padStarted && t >= config.reformStart)
                {
                    padStarted = true;
                    OneShot(beepSource, "coin_drop", .8f);
                    PlayFrom(padSource, "sfx_reform_pad", Mathf.Max(0f, t - config.reformStart));
                }
                return;
            }

            // ---- dual-world alternation and the stable corrupted hall ----
            float u = t - config.twistStart;
            float d = config.twistDuration;
            float snapAt = d - 0.1f;
            bool snapped = u >= snapAt;
            float mix = 0f, mask = 0f, distort = 0f, split = 0f, tear = 0f, corrupt = 0f, rim = 0f, brightness = 1f;

            if (snapped)
            {
                mix = 1f;
            }
            else if (reduced)
            {
                float glimpse = Ease(0.15f, 0.95f, u) * (1f - Ease(1.15f, 1.95f, u));
                float settle = Ease(2.6f, 5.4f, u);
                mix = Mathf.Max(glimpse, settle);
                distort = settle > 0f ? (1f - Ease(5.4f, snapAt, u)) * 0.08f : 0f;
            }
            else
            {
                float glimpse1 = Ease(0.10f, 0.70f, u) * (1f - Ease(0.95f, 1.65f, u));
                float crack = Ease(2.1f, 3.3f, u);
                float overlap = Ease(3.3f, 4.8f, u);
                float toDark = Ease(4.8f, 6.3f, u);
                if (u < 1.65f)
                {
                    mix = glimpse1;
                    distort = glimpse1 * 0.12f;
                    brightness = 1f - 0.04f * glimpse1;
                }
                else if (u < 2.1f)
                {
                    mix = 0f;
                }
                else if (u < 3.3f)
                {
                    mask = crack * 0.92f;
                    distort = crack * 0.28f;
                    rim = crack;
                    corrupt = crack * 0.35f;
                }
                else if (u < 4.8f)
                {
                    mix = overlap * 0.55f;
                    mask = 0.92f + overlap * 0.23f;
                    distort = 0.28f + overlap * 0.27f;
                    split = overlap * 0.55f;
                    tear = overlap * 0.5f;
                    corrupt = 0.35f + overlap * 0.25f;
                    rim = 1f - overlap * 0.4f;
                    brightness = 1f + 0.08f * Mathf.Sin(u * 6f) * overlap;
                }
                else
                {
                    mix = Mathf.Lerp(0.55f, 1f, toDark);
                    mask = Mathf.Lerp(1.15f, 1.3f, toDark);
                    distort = Mathf.Lerp(0.55f, 0.95f, toDark);
                    split = Mathf.Lerp(0.55f, 0.75f, toDark);
                    tear = Mathf.Lerp(0.5f, 0.75f, toDark);
                    corrupt = Mathf.Lerp(0.6f, 0.75f, toDark);
                    rim = 0.6f * (1f - toDark);
                    brightness = 1f + 0.1f * Mathf.Sin(u * 9f) * (1f - toDark * 0.5f);
                }
            }

            stage.SetDarkCameraActive(true);
            stage.SetBrightCameraActive(!snapped);
            stage.SetEmblems(true, true);
            stage.SetReformActive(false);
            stage.SetAshActive(true);
            stage.UpdateAsh(t, 0f, reduced ? 0.12f : 0.3f, reduced);
            overlay.SetComposite(mix, mask, distort, split, tear, corrupt, rim, brightness, 0f);

            if (!twistStarted && t >= config.twistStart)
            {
                twistStarted = true;
                PlayFrom(twistSource, "sfx_twist_tone", Mathf.Max(0f, t - config.twistStart));
            }
            if (!crackStarted && u >= 2.1f) { crackStarted = true; PlayFrom(crackSource, "sfx_crack_low", Mathf.Max(0f, u - 2.1f)); }
            if (!snapDone && snapped)
            {
                snapDone = true;
                twistSource.Stop();
                crackSource.Stop();
            }
            if (!ambienceStarted && snapped)
            {
                ambienceStarted = true;
                PlayFrom(ambienceSource, "sfx_dark_ambience", Mathf.Max(0f, u - snapAt), true);
            }

            float impactTime = u - snapAt - .18f;
            float titleIn = Ease(0, reduced ? .65f : .09f, impactTime);
            float titleOut = 1f - Ease(config.darkHoldEnd - config.twistStart - 0.95f, config.darkHoldEnd - config.twistStart - 0.25f, u);
            overlay.SetTitle(config.CorruptedTitle(english), titleIn * titleOut, new Color(0.96f, 0.92f, 0.88f, 1f), impactTime, false);
            overlay.SetSkipVisible(t < config.darkHoldEnd, SkipLabel());

            float fade = Ease(config.darkHoldEnd, config.fadeOutEnd, t);
            if (fade > 0f) overlay.SetFade(fade);
            if (t >= config.fadeOutEnd - 0.02f)
            {
                Handoff(MemoryLibraryFlow.BeginMainStory);
            }
        }

        private static string GlitchText(string source, float t, float intensity, float damage)
        {
            if (intensity <= 0.01f || damage <= 0.01f) return source;
            var sb = new StringBuilder(source.Length);
            int tick = Mathf.FloorToInt(t * 11f);
            for (int i = 0; i < source.Length; i++)
            {
                float h = Hash01(i * 13.7f + tick * 7.31f);
                if (h < damage * 0.30f) continue;
                if (h < damage * 0.46f)
                {
                    sb.Append(Hash01(i * 3.1f + tick * 5.7f) < 0.5f ? '#' : '/');
                    continue;
                }
                sb.Append(source[i]);
            }
            return sb.ToString();
        }
    }
}
