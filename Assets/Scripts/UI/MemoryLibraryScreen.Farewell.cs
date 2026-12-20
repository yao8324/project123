using System;
using System.Collections;
using System.IO;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private string farewellSlot;
        private bool farewellPlaying, farewellSkip, farewellDone;
        private float farewellTime, farewellRestUntil;
        private static readonly Vector3 ClockCenter = new(3.46f,4.46f,.919f);
        private static readonly Vector3 FriendPosition = new(2.09f,1.39f,-1.73f);
        private static TMP_FontAsset letterSong, letterRoman;
        private static readonly Color32 LetterPaper = new(246, 239, 222, 255);
        private static readonly Color32 MorningGold = new(243, 208, 143, 255);

        private void PrepareFarewell()
        {
            if (daylight) daylight.SetFloat("_Morning", 12);
            var slot = StorySlots.Selected;
            if (slot?.checkpoint != StoryCheckpoint.Complete) return;
            farewellDone = slot.farewellSeen;
            if (!farewellDone) farewellSlot = slot.id;
        }

        private bool FinishBridge(int index) =>
            seated && !farewellDone && farewellSlot != null && bridgePlayed &&
            index >= 0 && index < books.Length && IsStorySample(books[index], "04 纸桥.txt");

        private static float Progress(float time, float start, float end) =>
            Ease(Mathf.InverseLerp(start, end, time));

        private static float Exposure(float time, float start, float end, float fade) =>
            Progress(time, start, start + fade) * (1 - Progress(time, end - fade, end));

        private static TMP_FontAsset LetterFace(bool roman, TMP_FontAsset fallback)
        {
            if (roman && !letterRoman) letterRoman = TMP_FontAsset.CreateFontAsset("Georgia", "Regular", 90);
            if (!roman && !letterSong) letterSong = TMP_FontAsset.CreateFontAsset("SimSun", "Regular", 90);
            var face = roman ? letterRoman : letterSong;
            return face ? face : fallback;
        }

        private TMP_Text LetterLine(RectTransform root, string text, float x, float y, int size, Color32 color,
            bool latin = false, float spacing = 3)
        {
            if (spatial) size = Mathf.RoundToInt(size * 1.16f);
            var line = Label(root, "Letter", text, x, y, 1140, 256, size, color, false, TextAlignmentOptions.Center);
            var face = LetterFace(latin || IsEnglish, font);
            if (face.HasCharacters(text.Replace("\n", ""), out uint[] _, false, true)) line.font = face;
            line.characterSpacing = spacing;
            line.lineSpacing = 19;
            line.raycastTarget = false;
            line.alpha = 0;
            return line;
        }

        private (TMP_Text line, float start, float end)[] WriteFarewell(RectTransform root)
        {
            TMP_Text Verse(string zh, string en) => LetterLine(root, L(zh,en), 0, 0, 26, LetterPaper);
            var memory = soulChoice=="Contract" ? L("IRIS · 它陪你走到了天亮。","IRIS · The soul walked with you until dawn.") :
                soulChoice=="Contain" ? L("IRIS · 你看，它在灯里睡得很安稳。","IRIS · Look, it sleeps peacefully in the lamp.") : "";
            return new[]
            {
                (Verse("我曾以为，\n只要记住所有的过去，\n就不会再失去任何东西。",
                    "I thought that if I remembered everything,\nI would never lose anything again."), 19.65f, 25.38f),
                (Verse("可我守着整座图书馆的记忆，\n却从未见过六点零一分的阳光。",
                    "I kept every memory in this library.\nYet I had never seen the light of 6:01."), 25.38f, 32.53f),
                (Verse("谢谢你，来自另一个世界的旅人。\n你让我第一次，开始期待一件\n还没有发生的事情。",
                    "Thank you, traveler from another world.\nFor the first time, I look forward to something\nthat hasn't happened yet."), 32.53f, 41.73f),
                (Verse("原来，人们在分别的时候，\n可以如此自然地说出那三个字。",
                    "How easily people say these words\nwhen they part."), 41.73f, 45.72f),
                (LetterLine(root, L("明天见。","See you tomorrow."), 0, 8, 42, MorningGold, spacing: 6), 46.6f, 49.9f),
                (LetterLine(root, "— IRIS", 152, -68, 17, LetterPaper, true, 8), 47.65f, 49.9f),
                (LetterLine(root, L("第六声钟响","THE SIXTH CHIME"), 0, 55, 44, MorningGold, spacing: 10), 50.1f, 54f),
                (LetterLine(root, L("THE SIXTH CHIME","06:01"), 0, 2, 16, LetterPaper, !IsEnglish, 16), 50.45f, 54f),
                (LetterLine(root, L("故事已经结束，而这里的时间，仍在继续。",
                    "The story ends here. Time goes on."), 0, -76, 22, LetterPaper), 50.9f, 54f),
                (Verse("图书馆已重新开放。\n现在，你可以自由探索，书写属于自己的记忆。",
                    "The library is open again.\nExplore freely and write memories of your own."), 54.1f, 57.8f),
                (LetterLine(root,memory,0,-137,21,MorningGold),14.7f,18.7f)
            };
        }

        private void AddFarewellSkip(RectTransform root)
        {
            var backing = Box(root,"Skip background",-82,36,142,46,new Color32(9,38,39,197),true);
            backing.anchorMin = backing.anchorMax = new Vector2(1,0);
            var label = Label(root,"Skip",L("跳过演出","Skip"),-82,36,142,46,spatial ? 21 : 16,
                new Color32(255,248,229,244),false,TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(1,0);
            label.raycastTarget = true;
            letterSkip = label.rectTransform;
            label.outlineColor = new Color32(24,19,15,165);
            label.outlineWidth = .14f;
            var button = label.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            button.onClick.AddListener(() => farewellSkip = true);
        }

        private IEnumerator PlayFarewell()
        {
            farewellPlaying = true;
            SetPrompt("");
            if (spatial) PositionPanel(false);
            farewellSkip = false;
            farewellTime = 0;
            var eye = view.transform.position;
            var facing = view.transform.rotation;
            float fov = view.fieldOfView;
            var root = Area(canvas,"Tomorrow",Vector2.zero,Vector2.zero);
            Fill(root);
            var score = root.gameObject.AddComponent<AudioSource>();
            var voice = root.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            var spoken = new AudioClip[5];
            for(int i=0;i<spoken.Length;i++)
                spoken[i]=Resources.Load<AudioClip>("WorldMerge/Audio/iris_farewell_"+i);
            int nextLine=0;
            try
            {
                if (epilogueSource) epilogueSource.Stop();
                player.SetCursorLocked(false);
                overlay.gameObject.SetActive(false);
                HideStardust();
                var shade = Box(root,"Fade",0,0,0,0,Color.black);
                Fill(shade);
                var fade = shade.GetComponent<Image>();
                var words = WriteFarewell(root);
                // This line spans pale paper and then the guide's face.
                var memory = words[^1].line;
                Image captionPlate = null;
                if (!string.IsNullOrEmpty(memory.text))
                {
                    var strip = Box(root,"Memory caption",0,-137,Mathf.Clamp(memory.preferredWidth+58,320,1130),
                        54,Color.clear,true);
                    strip.SetSiblingIndex(memory.transform.GetSiblingIndex());
                    captionPlate = strip.GetComponent<Image>();
                }
                AddFarewellSkip(root);
                if (spatial) BeginLetterFilm(root);
                var lens = letterLens ? letterLens : view;
                var origin = letterLens ? lounge.bounds.center + Vector3.up * (lounge.bounds.size.y * .47f) : eye;
                var direction = letterLens ? benchFacing : facing;
                score.playOnAwake = false;
                score.spatialBlend = 0;
                score.clip = Resources.Load<AudioClip>("WorldMerge/Audio/tomorrow");
                var flip = Resources.Load<AudioClip>("WorldMerge/Audio/sfx_pageflip");
                bool turned = false, signed = false;
                if (score.clip) score.Play();
                double start = Time.realtimeSinceStartupAsDouble;
                while (!farewellSkip)
                {
                    var keys = Keyboard.current;
                    if (keys?.spaceKey.wasPressedThisFrame == true || keys?.enterKey.wasPressedThisFrame == true) break;
                    float t = farewellTime = (float)(Time.realtimeSinceStartupAsDouble - start);
                    if (t >= 58.75f) break;
                    bool signature = t >= 44.6f && t < 50.1f;
                    if (letterLens)
                    {
                        // Don't render the room a second time behind text-only frames.
                        letterLens.enabled = letterPicture.enabled = t < 20 || signature;
                    }
                    if (t < 20) FilmMorning(lens, t, origin, direction, letterLens ? 66f : fov);
                    else
                    {
                        bookCamera.enabled = false;
                        if (!letterLens)
                        {
                            view.transform.SetPositionAndRotation(eye, facing);
                            view.fieldOfView = fov;
                        }
                        if (iris)
                        {
                            iris.gameObject.SetActive(!letterLens && t > 57 && guided && !cleanShot);
                            if (iris.gameObject.activeSelf) SitWithIris();
                        }
                    }
                    while (nextLine<spoken.Length && t>=words[nextLine].start+.1f)
                    {
                        int i=nextLine++;
                        voice.Stop();
                        float offset=t-words[i].start-.1f;
                        if (spoken[i] && offset<spoken[i].length)
                        {
                            voice.clip=spoken[i];
                            voice.time=offset;
                            voice.Play();
                        }
                    }
                    score.volume=Mathf.MoveTowards(score.volume,voice.isPlaying?.39f:.82f,Time.unscaledDeltaTime*2);
                    if (!turned && t >= 14.55f) { turned = true; if (flip) score.PlayOneShot(flip,.28f); }
                    if (!signed && t >= 48.95f) { signed = true; if (flip) score.PlayOneShot(flip,.22f); }
                    float black = Exposure(t,18.85f,58.75f,1.15f);
                    foreach (var word in words)
                        word.line.alpha = Exposure(t,word.start,word.end,.49f);
                    if (captionPlate) captionPlate.color = new Color(.017f,.038f,.043f,memory.alpha*.83f);
                    // Return to the clock behind the last signature.
                    if (signature)
                    {
                        Shot(lens,ClockCenter + new Vector3(0,0,-3.08f),ClockCenter + Vector3.down*.55f,42);
                        black -= (spatial ? .12f : .23f) * Exposure(t,44.6f,50.1f,.85f);
                    }
                    fade.color = spatial ? new Color(.021f,.048f,.05f,black*.91f) : new Color(0,0,0,black);
                    yield return null;
                }
            }
            finally
            {
                if (voice) voice.Stop();
                if (score) score.Stop();
                EndLetterFilm();
                if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
                if (view && !TrackedView.Active) { view.transform.SetPositionAndRotation(eye, facing); view.fieldOfView = fov; }
                if (daylight) daylight.SetFloat("_Morning",15);
                if (shelfBookInHand) shelfBookInHand.SetActive(true);
                if (iris)
                {
                    iris.gameObject.SetActive(false);
                    visor.localRotation = headRest;
                    eastArm.localRotation = eastRest;
                    westArm.localRotation = westRest;
                }
                ReleaseHeldVolume();
                shelfBookInHand = null;
                handlingBook = farewellPlaying = false;
                destination = guided ? Stop.Terminal : Stop.None;
                noticeUntil = 0;
                if (player && this && isActiveAndEnabled) CloseCard();
            }
            if(revisiting)yield break;
            farewellRestUntil = Time.unscaledTime + 3.2f;
            farewellDone = true;
            if (directBridge)
            {
                directBridge=false;
                pathInk.SetFloat("_FinalPage",0);
                var volume=bookObjects[lastRead].transform;
                volume.localScale=originalBookScale;
                volume.SetPositionAndRotation(originalShelf.position,originalShelf.rotation);
                addresses[lastRead]=originalAddress;
                registrationAvailable=true;
                OpenVolumes(false);
                if(!seated)LeadTo(Stop.Terminal,false);
                Announce(spatial ? L("图书馆已开放 · 右手次键起身，左手主键查看书单","Library open · Right secondary to stand, left primary for books") : L("图书馆已开放 · Esc 起身后再次按 Esc 打开馆藏","Library open · Esc to stand, then Esc for your collection"));
            }
            try { StorySlots.MarkFarewellSeen(farewellSlot); }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save the farewell checkpoint: " + e.Message);
                Announce(L("未能保存尾声记录。","Could not save the epilogue."));
            }
        }

        // All shots use the live hall, its restored lights, the reading rig and the guide's joints.
        private void FilmMorning(Camera lens, float t, Vector3 eye, Quaternion facing, float fov)
        {
            var pose = heldBook.transform;
            var clock = ClockCenter;
            var companion = FriendPosition;
            if (daylight) daylight.SetFloat("_Morning",12 + Mathf.Clamp(Mathf.Floor(t)-6,0,3));
            bool showBook = t < 1.75f || (t >= 14 && t < 16.55f);
            if (letterLens) heldBook.SetActive(showBook);
            else bookCamera.enabled = showBook;
            if (iris) iris.gameObject.SetActive(t < 5.9f || t >= 16.55f);
            if (t < 5.9f)
            {
                float rise = Progress(t,0,1.7f);
                // First close the book in the player's hands, then set it down.
                pose.localPosition = ReadingPosition + Vector3.Lerp(Tucked,
                    new Vector3(-.07f,-.56f,.09f),rise);
                pose.localRotation = ReadingRotation * Quaternion.Euler(-23*rise,0,0);
                float tilt = Progress(t,.28f,5.9f);
                var cameraEye = eye + new Vector3(-.43f,.34f,.21f)*(reducedMotion ? 1 : tilt);
                var aim = Quaternion.LookRotation(clock - cameraEye + Vector3.left*.36f);
                lens.transform.SetPositionAndRotation(cameraEye, reducedMotion ? aim : Quaternion.Slerp(facing,aim,tilt));
                lens.fieldOfView = Mathf.Lerp(fov,49,reducedMotion ? 0 : tilt);
                PoseFriend(companion,clock,t,0);
            }
            else if (t < 10)
            {
                float move = reducedMotion ? .5f : Progress(t,5.9f,10);
                Shot(lens,clock + new Vector3(-.16f,.015f,-3.22f + .41f*move),clock,42);
            }
            else if (t < 12)
            {
                float move = reducedMotion ? .5f : Progress(t,10,12);
                Shot(lens,new Vector3(2.56f+.39f*move,1.85f,-.61f),new Vector3(3.81f,1.74f,1.04f),40);
            }
            else if (t < 14)
            {
                var lamps = arrival.position + new Vector3(-1.525f,1.11f,2.91f);
                float move = reducedMotion ? .5f : Progress(t,12,14);
                Shot(lens,lamps + new Vector3(.66f-.17f*move,.58f,-1.19f),lamps,39);
            }
            else if (t < 16.55f)
            {
                Shot(lens,eye,eye+benchFacing*Vector3.forward,55);
                SetCover(CoverOpen);
                UpdateGrip(1);
                float a = Progress(t,14.48f,15.86f);
                float lift = Mathf.Sin(a*Mathf.PI);
                pose.localPosition = ReadingPosition + new Vector3(0,-.024f,.07f);
                pose.localRotation = Quaternion.Euler(-12,6,-3);
                turningLeaf.gameObject.SetActive(a > 0 && a < 1);
                if (turningLeaf.gameObject.activeSelf)
                {
                    if (turningLeaf.Find("Leaf").GetComponent<MeshFilter>().sharedMesh != sheet) PrepareSheet();
                    CurlPage(a,true,false);
                    Flex(1,lift,0,lift);
                }
                rightHand.localPosition = RightGrip + new Vector3(.036f,-.019f,-.045f)*lift;
                rightHand.localRotation = Quaternion.Euler(0,-14*lift,-7*lift);
            }
            else
            {
                Shot(lens,eye,companion,48);
                PoseFriend(companion,clock,t,Progress(t,16.55f,17.65f));
            }
        }

        private static void Shot(Camera lens, Vector3 position, Vector3 target, float angle)
        {
            lens.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            lens.fieldOfView = angle;
        }

        private void SitWithIris()
        {
            float clearance = spatial ? Mathf.InverseLerp(.55f,1.1f,Vector3.Distance(view.transform.position,FriendPosition)) : 1;
            iris.gameObject.SetActive(clearance > 0);
            if (clearance <= 0) return;
            PoseFriend(FriendPosition,ClockCenter,Time.unscaledTime,1, false);
            iris.localScale *= clearance;
        }

        private void PoseFriend(Vector3 at, Vector3 clock, float t, float turn, bool waveGoodbye = true)
        {
            if (!iris) return;
            iris.localScale = Vector3.one*.88f;
            iris.position = at + Vector3.up*(reducedMotion ? 0 : Mathf.Sin(t*2.3f)*.019f);
            Quaternion LookAway(Vector3 p) => Quaternion.LookRotation(Vector3.ProjectOnPlane(at-p,Vector3.up));
            var audience = letterLens ? letterLens : view;
            iris.rotation = Quaternion.Slerp(LookAway(clock),LookAway(audience.transform.position),turn);
            visor.localRotation = Quaternion.Euler(-18*(1-turn),0,turn*10)*headRest;
            float wave = waveGoodbye ? Exposure(t,17.5f,19.88f,.46f) : 0;
            eastArm.localRotation = Quaternion.Euler(12,0,4+wave*(106+Mathf.Sin(t*8)*15))*eastRest;
            westArm.localRotation = Quaternion.Euler(9,0,-4)*westRest;
        }
    }
}
