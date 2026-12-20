using System;
using System.Collections;
using System.IO;
using ArcaneArchive.Knowledge;
using UnityEngine;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private VisitorReadingProgress readingProgress;
        private AudioSource epilogueSource;
        private bool bridgePlayed, lampRead, letterRead, reversePlayed;
        private bool newWingAwaiting, wingDialogueSpoken, followingPlayer;
        private float wingThresholdZ;
        private Stop beforeWing;
        private Mesh recoveredLampMesh, recoveredDesk;
        private Material recoveredLampMaterial;

        private string soulChoice;
        private void BuildRecoveredLamps()
        {
            if (!arrival) return;
            var shader = Resources.Load<Shader>("WorldMerge/ArtifactDetail");
            if (!shader) return;
            recoveredLampMesh = ArcaneArchive.Visuals.MemoryArtifactGeometry.CopperLantern(true);
            recoveredLampMaterial = new Material(shader);
            var table = new GameObject("Recovered registration desk",typeof(MeshRenderer),typeof(MeshFilter),typeof(BoxCollider));
            table.transform.SetParent(arrival.parent,true);
            table.transform.position=arrival.position+new Vector3(-1.525f,0,2.91f);
            table.transform.rotation=Quaternion.Euler(0,180,0);
            table.GetComponent<MeshFilter>().sharedMesh=recoveredDesk=ArcaneArchive.Visuals.CampaignFieldStation.WritingDesk(false);
            table.GetComponent<MeshRenderer>().sharedMaterial=recoveredLampMaterial;
            var bounds=table.GetComponent<BoxCollider>();
            bounds.center=new Vector3(0,.40f,0);
            bounds.size=new Vector3(1.24f,.80f,.68f);
            soulChoice=ArcaneArchive.Soulbinder.SoulbinderCheckpoint.ForStory(ArcaneArchive.Core.StorySlots.SelectedRoot)?.decision;
            foreach (float x in new[] { -1.8f, -1.25f })
            {
                var lamp = new GameObject("Recovered copper lantern", typeof(MeshFilter), typeof(MeshRenderer));
                lamp.transform.SetParent(arrival.parent, true);
                lamp.transform.position = arrival.position + new Vector3(x, .805f, 2.91f);
                lamp.GetComponent<MeshFilter>().sharedMesh = recoveredLampMesh;
                lamp.GetComponent<MeshRenderer>().sharedMaterial = recoveredLampMaterial;
                var lightObject = new GameObject("Warm lantern light");
                lightObject.transform.SetParent(lamp.transform, false);
                lightObject.transform.localPosition = Vector3.up*.25f;
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f,.66f,.27f); light.intensity = .5f; light.range = 1.6f;
                if(soulChoice=="Contain" && x < -1.5f)
                {
                    light.color=new Color(.66f,.47f,1);light.intensity=1.4f;
                    lamp.AddComponent<ArcaneArchive.Visuals.LibraryAtmosphere>().Motes(lightObject.transform.position,
                        Quaternion.identity,new Vector3(.19f,.26f,.19f),new Color(.65f,.44f,1),.065f,12);
                }
            }
        }

        private void RestoreReadingProgress()
        {
            if (readingProgress == null) return;
            foreach (var book in books)
            {
                var entry = readingProgress.Get(book, personalCollection);
                if (entry == null) continue;
                if (entry.listed && !readingList.Contains(book)) readingList.Add(book);
                int offset = Mathf.Clamp(entry.offset, 0, Mathf.Max(0, book.text.Length - 1));
                bookmarks[book] = offset;
            }
        }
        private void SaveReadingProgress(VisitorBook book)
        {
            if (readingProgress == null) return;
            bookmarks.TryGetValue(book, out int offset);
            readingProgress.Record(book, personalCollection, readingList.Contains(book), offset);
        }

        private bool IsStorySample(VisitorBook book, string name)
        {
            if (personalCollection || book.title != Path.GetFileNameWithoutExtension(name)) return false;
            bool markdown = Path.GetExtension(name) == ".md";
            if (book.markdown != markdown) return false;
            try
            {
                string filename = Path.Combine(Application.streamingAssetsPath, "BookIslandTour", name);
                return book.text == ForbiddenBookArchive.DecodeText(ForbiddenBookArchive.ReadTextBytes(filename));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is InvalidDataException)
            { return false; }
        }
        private void ReadStorySample(int index, string pageText)
        {
            var book = books[index];
            if (!bridgePlayed && IsStorySample(book, "04 纸桥.txt") &&
                (pageText.Contains("摇篮曲") || pageText.IndexOf("lullaby", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                bridgePlayed = true;
                PlayEpilogueCue("lullaby_complete");
            }
            if (!practice && !personalCollection)
            {
                lampRead |= IsStorySample(book, "04 灯语.md");
                letterRead |= IsStorySample(book, "18 回信.md");
            }
        }
        private void ClosedStorySample()
        {
            if (practice || personalCollection || !lampRead || !letterRead || reversePlayed) return;
            reversePlayed = true;
            StartCoroutine(DoubleLampEasterEgg());
        }
        private IEnumerator DoubleLampEasterEgg()
        {
            PlayEpilogueCue("lullaby_reverse");
            Announce(L("IRIS：那两盏留着吧。", "IRIS: Leave those two lamps lit."));
            yield return new WaitForSecondsRealtime(1.8f);
            PlayEpilogueCue("copper_knock"); yield return new WaitForSecondsRealtime(.29f);
            PlayEpilogueCue("copper_knock"); yield return new WaitForSecondsRealtime(.67f);
            PlayEpilogueCue("copper_knock");
        }
        private void PlayEpilogueCue(string name)
        {
            if (!epilogueSource)
            {
                epilogueSource = gameObject.AddComponent<AudioSource>();
                epilogueSource.playOnAwake = false;
                epilogueSource.spatialBlend = 0;
            }
            var clip = Resources.Load<AudioClip>("WorldMerge/Audio/" + name);
            if (clip) epilogueSource.PlayOneShot(clip, .8f);
        }
        private void UpdateWingStory()
        {
            if (!newWingAwaiting || !player) return;
            float distance = player.transform.position.z - wingThresholdZ;
            if (!wingDialogueSpoken && distance < 4.8f)
            {
                wingDialogueSpoken = true;
                followingPlayer = true;
                beforeWing = destination;
                Announce(L("IRIS：这一段，我没有见过。你先走吧，这次，我跟着你。", "IRIS: I have never seen this part. You go first. This time, I will follow you."));
            }
            if (followingPlayer && distance < -1.3f)
            {
                followingPlayer = false;
                newWingAwaiting = false;
                destination = beforeWing;
                nextRoute = 0;
                Announce(spatial ? L("左主键打开书单，找找「摇篮曲」。","Open the book list with left primary and look for ‘lullaby’.") : L("试试按 F 搜索「摇篮曲」。", "Press F and try searching for ‘lullaby’."));
            }
        }
    }
}
