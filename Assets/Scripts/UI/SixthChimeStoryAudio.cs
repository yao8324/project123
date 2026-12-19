using System.Collections;
using System.Security.Cryptography;
using System.Text;
using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.UI
{
    /// <summary>Plays authored comic voice clips and story-specific acoustic cues. Imported books never enter this path.</summary>
    internal sealed class SixthChimeStoryAudio : MonoBehaviour
    {
        internal float PenDelay { get; private set; }
        private AudioSource source;
        private Coroutine voice;

        internal void Show(CampaignDefinition.ComicPanel panel)
        {
            Stop();
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
            PenDelay=1.45f;
            voice = StartCoroutine(PlayPanel(panel));
        }

        internal void Stop()
        {
            if (voice != null) StopCoroutine(voice);
            voice = null;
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
            if (caption == "书库？") yield return new WaitForSecondsRealtime(.85f);
            var bytes = Encoding.UTF8.GetBytes((panel.speaker ?? "") + "\n" + caption);
            string serial;
            using (var algorithm = SHA256.Create()) serial = System.BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant().Substring(0, 16);
            var clip = Resources.Load<AudioClip>("WorldMerge/StoryVoice/" + serial + (LibraryLanguage.IsEnglish ? "_en" : "_zh"));
            if (clip) source.PlayOneShot(clip, .88f);
            if(caption.Contains("\u603b\u8981\u8865\u7b2c\u4e09\u4e0b"))
            {
                if(clip) PenDelay=clip.length+.08f;
                yield return new WaitForSecondsRealtime(PenDelay);
                var taps=Resources.Load<AudioClip>("WorldMerge/InkStory/two_knocks");
                if(taps)source.PlayOneShot(taps,.85f);
            }
            if (caption.Contains("小时候我拿它压纸桥")) PlayCue("coin_drop");
            voice = null;
        }

        private void PlayCue(string cue)
        {
            var clip = Resources.Load<AudioClip>("WorldMerge/Audio/" + cue);
            if (clip) source.PlayOneShot(clip, .68f);
        }

        private void OnDisable() => Stop();
    }
}
