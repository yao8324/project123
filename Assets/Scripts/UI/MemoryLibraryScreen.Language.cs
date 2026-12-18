using System;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool languageSettings;
        private bool freeExploreMenu;
        private bool startingStory;
        private Texture2D hallArt;
        private RenderTexture titleHallTexture;
        private LibraryCover titleCover;
        private RectTransform coverPaper;
        private Camera titleHallCamera;
        private int storySlotPage;
        private LibraryInputBindings settingsBindings;
        private InputActionAsset titleActions;
        private bool controlsSettings;
        private AudioSource volumePreview;
        private Action settingsRefresh;
        private static string SettingsCaption => L("设置  /  Settings", "Settings  /  设置");

        private void MenuBackground()
        {
            coverPaper = Box(canvas, "Cover paper", 0, 0, 0, 0, new Color32(9, 18, 28, 255));
            Fill(coverPaper);
            coverPaper.SetAsFirstSibling();
            var art = Area(coverPaper, "Reading hall", Vector2.zero, Vector2.zero);
            Fill(art);
            titleCover = art.gameObject.AddComponent<LibraryCover>();
            titleCover.raycastTarget = false;
            var hall = Resources.Load<GameObject>("WorldMerge/CampaignHall");
            if (hall)
            {
                var scene = Instantiate(hall);
                scene.name = "Title campaign hall";
                scene.transform.SetParent(transform, true);
                foreach (var node in scene.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = WorldMergeStage.DarkLayer;
                var cameraObject = new GameObject("Title hall camera");
                cameraObject.transform.SetParent(transform, true);
                cameraObject.transform.SetPositionAndRotation(new Vector3(0, 2.4f, 7.8f), Quaternion.LookRotation(new Vector3(0, 2.6f, -6f) - new Vector3(0, 2.4f, 7.8f)));
                titleHallCamera = cameraObject.AddComponent<Camera>();
                titleHallCamera.cullingMask = 1 << WorldMergeStage.DarkLayer;
                titleHallCamera.fieldOfView = 60;
                titleHallCamera.clearFlags = CameraClearFlags.SolidColor;
                titleHallCamera.backgroundColor = new Color(0.035f, 0.043f, 0.055f);
                titleHallCamera.allowHDR = false;
                titleHallCamera.allowMSAA = false;
                var data = titleHallCamera.GetUniversalAdditionalCameraData();
                data.renderShadows = false;
                data.renderPostProcessing = false;
                titleHallTexture = new RenderTexture(1280, 720, 24);
                titleHallTexture.name = "The Sixth Chime title hall";
                titleHallCamera.targetTexture = titleHallTexture;
                titleCover.texture = titleHallTexture;
            }
            else
            {
                hallArt = Resources.Load<Texture2D>(ArchiveResources + "ReadingHall");
                titleCover.texture = hallArt;
            }
        }

        private void ShowMainChoices()
        {
            freeExploreMenu = false;
            var saved = StorySlots.Selected;
            bool completed = saved?.checkpoint == StoryCheckpoint.Complete;
            string clock = StorySlots.Clock(saved);
            if (titleCover) titleCover.color = completed ? new Color(1f, 0.9f, 0.73f) : new Color(0.67f, 0.71f, 0.78f);
            OpenPanel(new Vector2(1280, 720), true);
            var gold = new Color32(213, 171, 108, 255);
            var white = new Color32(246, 237, 214, 255);
            var dim = new Color32(205, 204, 196, 255);
            Label(card, "Heading", L("第六声钟响", "THE SIXTH CHIME"), -296, 206, 568, 100, IsEnglish ? 48 : 62, white).font = DisplayFace();
            Label(card, "Second language", L("THE SIXTH CHIME", "第六声钟响"), -296, 150, 550, 40, 24, gold);
            Rule(card, -296, 116, 460, gold);
            Label(card, "Tagline", completed ? L("下次开馆，我来给你们留灯。", "I'll leave the lamps on for you next time.") :
                L("图书馆早已消亡，黎明却从未到来。", "The library fell long ago. Yet dawn never came."),
                -296, 76, 540, 50, 20, dim);

            var dialObject = new GameObject("Tower clock", typeof(RectTransform), typeof(RawImage));
            dialObject.transform.SetParent(card, false);
            var dial = dialObject.GetComponent<RawImage>();
            dial.rectTransform.anchorMin = dial.rectTransform.anchorMax = dial.rectTransform.pivot = Vector2.one * .5f;
            dial.rectTransform.sizeDelta = new Vector2(435, 435);
            dial.rectTransform.anchoredPosition = new Vector2(270, 62);
            dial.texture = Resources.Load<Texture2D>("WorldMerge/ChimeDial" + clock.Replace(":", ""));
            dial.raycastTarget = false;
            Label(card, "Story clock", clock, 270, -160, 250, 55, 32, gold, align: TextAlignmentOptions.Center);

            string primary = completed ? L("回到图书馆", "Return to the Library") : saved != null ? L("继续故事", "Continue Story") : L("开始游戏", "Start Game");
            ActionButton(card, primary, -342, 12, 440, 78, BeginStory, Tone.Main, Symbol.Right, 29);
            if (saved != null)
                Label(card, "Checkpoint", StorySlots.Describe(saved), -342, -48, 440, 24, 16, dim);
            else if (!string.IsNullOrEmpty(StorySlots.ReadError))
                Label(card, "Unreadable checkpoint", L("旧档无法读取，已保留原件。", "The previous slot could not be read and has been retained."), -342, -48, 440, 30, 16, dim);
            ActionButton(card, L("回忆档案", "Memory Archive"), -342, -100, 440, 48, ShowFreeExploreChoices, Tone.Soft, Symbol.Library, 21);
            ActionButton(card, L("故事存档", "Story Slots"), -342, -158, 440, 48, () => { storySlotPage = 0; ShowStorySlots(); }, Tone.Soft, Symbol.Library, 21);
            if (saved != null)
                ActionButton(card, L("重新开始", "New Story"), -342, -215, 440, 48, NewStory, Tone.Soft, Symbol.Right, 19);
            ActionButton(card, L("设置", "Settings"), -455, -280, 210, 42, ShowLanguageSettings, Tone.Soft, Symbol.Settings, 18);
            ActionButton(card, L("退出游戏", "Quit Game"), -228, -280, 210, 42, Application.Quit, Tone.Soft, Symbol.Close, 18);
        }

        private void BeginStory()
        {
            if (startingStory) return;
            if (!StorySlots.ContinueSelected()) { NewStory(); return; }
            startingStory = true;
            var slot = StorySlots.Running;
            if (slot.checkpoint == StoryCheckpoint.Complete) MemoryLibraryFlow.BeginRecoveredLibrary();
            else if (slot.checkpoint == StoryCheckpoint.Opening) WorldMergeDirector.PlayOpening();
            else MemoryLibraryFlow.BeginMainStory();
        }

        private void NewStory()
        {
            if (startingStory) return;
            StorySlots.Create();
            startingStory = true;
            WorldMergeDirector.PlayOpening();
        }

        private void ShowStorySlots()
        {
            OpenPanel(new Vector2(840, 590));
            Label(card, "Story slots", L("故事存档", "Story Slots"), 0, 247, 720, 52, 32, Ink);
            var slots = StorySlots.All();
            int pages = Mathf.Max(1, (slots.Count + 3) / 4);
            storySlotPage = Mathf.Clamp(storySlotPage, 0, pages - 1);
            for (int row = 0; row < 4 && storySlotPage * 4 + row < slots.Count; row++)
            {
                var slot = slots[storySlotPage * 4 + row];
                float y = 150 - row * 86;
                Label(card, "Slot label", StorySlots.Clock(slot) + "  ·  " + StorySlots.Describe(slot), -100, y + 15, 520, 35, 20, Ink);
                Label(card, "Slot created", slot.created, -100, y - 9, 520, 24, 14, Muted);
                ActionButton(card, L("选中", "Select"), 275, y, 150, 46, () => { StorySlots.Select(slot.id); ShowMainChoices(); }, Tone.Main, Symbol.Check, 18);
            }
            if (slots.Count == 0) Label(card, "Empty slots", L("还没有故事存档。", "There are no story slots yet."), 0, 65, 710, 52, 22, Muted);
            ActionButton(card, L("上一页", "Previous"), -250, -225, 175, 42, () => { if (storySlotPage > 0) storySlotPage--; ShowStorySlots(); }, Tone.Soft, Symbol.Left, 16);
            ActionButton(card, L("下一页", "Next"), 250, -225, 175, 42, () => { if (storySlotPage + 1 < pages) storySlotPage++; ShowStorySlots(); }, Tone.Soft, Symbol.Right, 16);
            ActionButton(card, L("返回", "Back"), 0, -225, 200, 42, ShowMainChoices, Tone.Soft, Symbol.Left, 17);
        }

        private void ShowFreeExploreChoices()
        {
            freeExploreMenu = true;
            OpenPanel(new Vector2(900, 580));
            Label(card, "Heading", L("回忆档案", "Memory Archive"), -145, 230, 650, 52, 32, Ink, true);
            Rule(card, 0, 190, 780);
            Label(card, "Note", L("参观、练习和回放不会改变主线进度。", "Visits, practice and replays leave the story unchanged."), 0, 157, 780, 34, 17, Muted);
            ActionButton(card, L("参观辉煌的图书馆", "Visit the Glorious Library"), 0, 97, 650, 59, () => Load(MemoryLibraryFlow.Visitor), Tone.Main, Symbol.Library, 23);
            ActionButton(card, L("污染区练习与报告", "Practice and Repair Report"), 0, 25, 650, 59, MemoryLibraryFlow.EnterRiftwatchFromMenu, Tone.Soft, Symbol.Right, 23);
            ActionButton(card, L("馆外接收站", "Receiving Room"), 0, -47, 650, 59, () => Load(MemoryLibraryFlow.Bedroom), Tone.Soft, Symbol.Room, 23);
            var replay = ActionButton(card, L("重看 IRIS 求救", "Replay IRIS's Call"), 0, -119, 650, 59, () => WorldMergeDirector.ReplayOpening(ShowFreeExploreChoices), Tone.Soft, Symbol.Right, 23);
            var saved = StorySlots.Selected;
            replay.interactable = saved != null && saved.checkpoint != StoryCheckpoint.Opening;
            if (!replay.interactable) Label(card, "Replay lock", L("观看正篇开场后解锁。", "Unlocked after watching the story opening."), 0, -159, 650, 24, 16, Muted);
            ActionButton(card, SettingsCaption, -110, -224, 230, 46, ShowLanguageSettings, Tone.Plain, Symbol.Settings, 17);
            ActionButton(card, L("返回", "Back"), 140, -224, 230, 46, ShowMainChoices, Tone.Plain, Symbol.Left, 17);
        }

        private void ShowLanguageSettings()
        {
            if (settingsBindings && settingsRefresh != null) settingsBindings.Changed -= settingsRefresh;
            settingsRefresh = null;
            controlsSettings = false;
            OpenPanel(new Vector2(880, 610));
            languageSettings = true;
            Label(card, "Settings title", L("设置", "Settings"), -180, 255, 400, 48, 32, Ink, true);
            Rule(card, 0, 224, 790);
            Label(card, "Language", L("显示语言", "Language"), -205, 180, 355, 32, 20, Muted);
            ActionButton(card, "简体中文", -302, 132, 170, 48, () => SelectLanguage(false), !IsEnglish ? Tone.Main : Tone.Soft, Symbol.None, 18);
            ActionButton(card, "English", -110, 132, 170, 48, () => SelectLanguage(true), IsEnglish ? Tone.Main : Tone.Soft, Symbol.None, 18);
            Label(card, "Motion", L("减少动效", "Reduced motion"), -205, 80, 355, 32, 20, Muted);
            ActionButton(card, WorldMergeSettings.ReducedMotion ? L("开启", "On") : L("关闭", "Off"), -205, 34, 355, 48, () => { WorldMergeSettings.SetReducedMotion(!WorldMergeSettings.ReducedMotion); ShowLanguageSettings(); }, Tone.Soft, Symbol.Check, 18);
            Label(card, "Subtitles", L("演出字幕", "Cinematic subtitles"), -205, -18, 355, 32, 20, Muted);
            ActionButton(card, WorldMergeSettings.Subtitles ? L("开启", "On") : L("关闭", "Off"), -205, -62, 355, 48, () => { WorldMergeSettings.SetSubtitles(!WorldMergeSettings.Subtitles); ShowLanguageSettings(); }, Tone.Soft, Symbol.Check, 18);
            Label(card, "Volume", L("主音量", "Master volume"), 205, 180, 355, 32, 20, Muted);
            ActionButton(card, "−", 65, 132, 70, 48, () => ChangeVolume(-10), Tone.Soft, Symbol.None, 22);
            Label(card, "Volume value", WorldMergeSettings.Volume + "%", 205, 132, 160, 48, 25, Ink, true, TextAlignmentOptions.Center);
            ActionButton(card, "+", 345, 132, 70, 48, () => ChangeVolume(10), Tone.Soft, Symbol.None, 22);
            Label(card, "Quality", L("画质", "Quality"), 205, 80, 355, 32, 20, Muted);
            ActionButton(card, L("均衡", "Balanced"), 111, 34, 170, 48, () => { WorldMergeSettings.SetQuality("Balanced"); ShowLanguageSettings(); }, WorldMergeSettings.Quality == "Balanced" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            ActionButton(card, L("高画质", "High"), 299, 34, 170, 48, () => { WorldMergeSettings.SetQuality("Ultra"); ShowLanguageSettings(); }, WorldMergeSettings.Quality == "Ultra" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            Label(card, "Sensitivity", L("鼠标灵敏度", "Mouse sensitivity"), 205, -18, 355, 32, 20, Muted);
            ActionButton(card, "−", 65, -62, 70, 48, () => ChangeSensitivity(-.1f), Tone.Soft, Symbol.None, 22);
            Label(card, "Sensitivity value", WorldMergeSettings.Sensitivity.ToString("F1") + "x", 205, -62, 160, 48, 24, Ink, true, TextAlignmentOptions.Center);
            ActionButton(card, "+", 345, -62, 70, 48, () => ChangeSensitivity(.1f), Tone.Soft, Symbol.None, 22);
            ActionButton(card, L("按键设置", "Controls"), 0, -145, 620, 46, ShowControlsSettings, Tone.Soft, Symbol.Settings, 19);
            ActionButton(card, L("返回", "Back"), 0, -245, 224, 48, ReturnFromLanguageSettings, Tone.Main, Symbol.Left, 18);
        }

        private void ChangeVolume(int step)
        {
            WorldMergeSettings.SetVolume(WorldMergeSettings.Volume + step);
            if (!volumePreview) volumePreview = gameObject.AddComponent<AudioSource>();
            volumePreview.spatialBlend = 0;
            var clip = Resources.Load<AudioClip>("WorldMerge/Audio/sfx_beep");
            if (clip) volumePreview.PlayOneShot(clip);
            ShowLanguageSettings();
        }

        private void ChangeSensitivity(float step)
        {
            WorldMergeSettings.SetSensitivity(WorldMergeSettings.Sensitivity + step);
            if (player) player.SetMouseSensitivityMultiplier(WorldMergeSettings.Sensitivity);
            ShowLanguageSettings();
        }

        private void ShowControlsSettings()
        {
            if (!settingsBindings)
            {
                if (player && player.Bindings) settingsBindings = player.Bindings;
                else
                {
                    var source = Resources.Load<InputActionAsset>("WorldMerge/TitleInputActions");
                    if (!source) { ShowLanguageSettings(); return; }
                    titleActions = Instantiate(source);
                    settingsBindings = gameObject.AddComponent<LibraryInputBindings>();
                    settingsBindings.Initialize(titleActions);
                }
            }
            OpenPanel(new Vector2(800, 590));
            controlsSettings = true;
            Label(card, "Control title", L("按键设置", "Controls"), 0, 245, 710, 52, 30, Ink);
            string[] ids = { "Forward", "Backward", "Left", "Right", "Sprint", "Jump", "Crouch", "Interact", "Menu" };
            string[] names = { L("前进", "Forward"), L("后退", "Backward"), L("左移", "Left"), L("右移", "Right"), L("奔跑", "Sprint"), L("跳跃", "Jump"), L("蹲下", "Crouch"), L("交互", "Interact"), L("暂停", "Pause") };
            var labels = new System.Collections.Generic.List<(string id, Button button)>();
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i]; float x = i % 2 == 0 ? -175 : 175; float y = 170 - i / 2 * 72;
                var button = ActionButton(card, names[i] + " · " + settingsBindings.Display(id), x, y, 316, 48, () => settingsBindings.Begin(id), Tone.Soft, Symbol.None, 18);
                labels.Add((id, button));
            }
            var status = Label(card, "Binding status", settingsBindings.Status ?? L("点击动作后按下新按键。", "Select an action, then press the new key."), 0, -180, 710, 44, 17, Muted);
            void Refresh()
            {
                if (!status) return;
                for (int i = 0; i < labels.Count; i++)
                {
                    labels[i].button.GetComponentInChildren<TMP_Text>().text = names[i] + " · " + settingsBindings.Display(labels[i].id);
                    labels[i].button.interactable = !settingsBindings.IsRebinding;
                }
                status.text = settingsBindings.Status ?? L("点击动作后按下新按键。", "Select an action, then press the new key.");
            }
            settingsRefresh = Refresh;
            settingsBindings.Changed += settingsRefresh;
            ActionButton(card, L("恢复默认", "Reset defaults"), -135, -246, 235, 46, settingsBindings.RestoreDefaults, Tone.Soft, Symbol.None, 18);
            ActionButton(card, L("返回", "Back"), 135, -246, 235, 46, ShowLanguageSettings, Tone.Main, Symbol.Left, 18);
        }

        private void ReturnFromLanguageSettings()
        {
            if (mode == Mode.Visitor) ShowVisitMenu();
            else if (mode == Mode.Bedroom) ShowRoomMenu();
            else if (freeExploreMenu) ShowFreeExploreChoices();
            else ShowMainChoices();
        }

        private void SelectLanguage(bool english)
        {
            if (IsEnglish == english) return;
            SelectEnglish(english);
            // Re-label in place. Never reload the save, navigate away, or rebuild the floor.
            for (int i=0; i<books.Length; i++)
            {
                addresses[i] = arrival ? ArchivePlacement.Address(places[i]) :
                    (IsEnglish ? $"Slot {places[i]+1:00}" : $"书位 {places[i]+1:00}");
                if (!arrival) continue;
                var cover = bookObjects[i].transform.Find("Document cover");
                cover.Find("File title").GetComponent<TextMeshPro>().text = BookTitle(i);
                cover.Find("Shelf label").GetComponent<TextMeshPro>().text =
                    (books[i].markdown ? "MD" : "TXT") + "   /   " + addresses[i];
            }
            noticeUntil = summaryUntil = nextRoute = 0;
            ShowLanguageSettings();
        }

        private string BookTitle(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Title(books[index]) : books[index].title;

        private string BookBody(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Body(books[index]) : books[index].text;
    }
}
