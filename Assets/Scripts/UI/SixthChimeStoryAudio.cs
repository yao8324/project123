using System.Collections;
using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.UI
{
    /// <summary>Only the English opening narrator speaks over illustrated pages.</summary>
    internal sealed class SixthChimeStoryAudio : MonoBehaviour
    {
        internal float PenDelay { get; private set; }
        private AudioSource source;
        private bool tapping;
        internal float TapTime => tapping && source && source.isPlaying ? source.time : -1f;
        private Coroutine cueRoutine;

        internal void Show(CampaignDefinition.ComicPanel panel)
        {
            Stop();
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
            source.volume = 1;
            if (LibraryLanguage.IsEnglish && panel.speaker == "档案旁白")
            {
                // Same content key as Tools/TheSixthChime/build_story_voice.py.
                using var sha = System.Security.Cryptography.SHA256.Create();
                var bytes = System.Text.Encoding.UTF8.GetBytes(panel.speaker + "\n" + panel.caption);
                var key = System.BitConverter.ToString(sha.ComputeHash(bytes), 0, 8).Replace("-", "").ToLowerInvariant();
                source.clip = Resources.Load<AudioClip>("WorldMerge/StoryVoice/" + key + "_en");
                if (source.clip) source.Play();
            }
            PenDelay=1.45f;
            cueRoutine = StartCoroutine(PlayPanel(panel));
        }

        internal void Stop()
        {
            if (cueRoutine != null) StopCoroutine(cueRoutine);
            cueRoutine = null;
            tapping=false;
            if (source) source.Stop();
        }

        private IEnumerator PlayPanel(CampaignDefinition.ComicPanel panel)
        {
            string caption = panel.caption;
            bool knocks = caption.Contains("手柄拉到底") || caption.Contains("听。她还在等你");
            if (knocks)
            {
                PlayCue("copper_knock"); yield return new WaitForSecondsRealtime(.27f);
                PlayCue("copper_knock"); yield return new WaitForSecondsRealtime(.64f);
                PlayCue("copper_knock"); yield return new WaitForSecondsRealtime(.26f);
            }
            if(caption.Contains("\u603b\u8981\u8865\u7b2c\u4e09\u4e0b"))
            {
                yield return new WaitForSecondsRealtime(PenDelay);
                var taps=Resources.Load<AudioClip>("WorldMerge/InkStory/two_knocks");
                if(taps){ source.clip=taps; source.volume=.85f; tapping=true; source.Play(); }
            }
            if (caption.Contains("小时候我拿它压纸桥")) PlayCue("coin_drop");
            cueRoutine = null;
        }

        private void PlayCue(string cue)
        {
            var clip = Resources.Load<AudioClip>("WorldMerge/Audio/" + cue);
            if (clip) source.PlayOneShot(clip, .68f);
        }

        private void OnDisable() => Stop();
    }
}
