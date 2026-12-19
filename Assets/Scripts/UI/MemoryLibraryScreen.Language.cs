using System;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool languageSettings;

        private bool startingStory;
        private RectTransform poster;
        private static readonly Color32 Sepia = new(64, 41, 33, 255);
        private int storySlotPage;
        private LibraryInputBindings settingsBindings;
        private InputActionAsset titleActions;
        private bool controlsSettings;
        private AudioSource volumePreview;
        private Action settingsRefresh;
        private static string SettingsCaption => L("设置  /  Settings", "Settings  /  设置");

        private void MenuBackground()
        {
            var paper = Box(canvas,"Jacket",0,0,0,0,new Color32(247,229,204,255));
            Fill(paper);
            paper.SetAsFirstSibling();
            var texture = Resources.Load<Texture2D>("WorldMerge/SixthChimePoster");
            poster = Area(paper,"The Sixth Chime",Vector2.zero,new Vector2(1080,720));
            var image = poster.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var fit = poster.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)texture.width/texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var lightLayer=Area(poster,"Clock and door",Vector2.zero,Vector2.zero);
            Fill(lightLayer);
            lightLayer.gameObject.AddComponent<CoverClock>().raycastTarget=false;
        }

        void CoverChoice(string text, float y, Action click, bool primary=false)
        {
            var row = Area(card,text,new Vector2(0,y),new Vector2(389,45));
            row.gameObject.AddComponent<Image>().color=Color.clear;
            var label = Label(row,"Choice",text,0,0,382,44,primary?28:22,Color.white,false,TextAlignmentOptions.Center);
            label.font=LetterFace(IsEnglish,font);
            label.raycastTarget=false;
            label.characterSpacing=primary?3:2;
            var button=row.gameObject.AddComponent<Button>();
            button.targetGraphic=label;
            var colors=button.colors;
            colors.normalColor=Sepia;
            colors.highlightedColor=colors.selectedColor=new Color32(158,93,14,255);
            colors.pressedColor=new Color32(102,51,13,255);
            colors.fadeDuration=.12f;
            button.colors=colors;
            button.onClick.AddListener(()=>click());
            var underline=Box(row,"Gold leaf",0,-20,primary?139:92,1,new Color32(190,123,34,220));
            row.gameObject.AddComponent<CoverHover>().Bind(underline);
        }

        private void ShowMainChoices()
        {

            var saved = StorySlots.Selected;
            string selectedError=StorySlots.ReadError;
            var slots=StorySlots.All();
            bool recovery=saved==null && (!string.IsNullOrEmpty(selectedError)||StorySlots.UnreadableCount>0||slots.Count>0);
            bool completed = saved?.checkpoint == StoryCheckpoint.Complete;
            OpenPanel(new Vector2(400,300),true);
            card.SetParent(poster,false);
            card.anchorMin=card.anchorMax=new Vector2(.769f,.44f);
            card.pivot=new Vector2(.5f,.5f);
            card.anchoredPosition=Vector2.zero;
            string primary=completed?L("回到图书馆","Return to the Library"):saved!=null?L("继续","Continue"):L("开始游戏","Start Game");
            void Slots() { storySlotPage=0; ShowStorySlots(); }
            if(recovery) CoverChoice(L("恢复存档","Recover a story"),-27,Slots,true);
            else CoverChoice(primary,-27,BeginStory,true);
            Rule(card,0,-54,178,new Color32(165,117,55,200));
            float y=-84;
            if(saved!=null || recovery)
            {
                string checkpoint=recovery?L("旧档已保留，请选择存档","Choose a slot · previous data kept"):
                    StorySlots.Clock(saved)+"   ·   "+StorySlots.Describe(saved);
                SingleLine(Label(card,"Checkpoint",checkpoint,0,-73,400,25,15,Sepia,false,TextAlignmentOptions.Center),12);
                CoverChoice(L("存档","Story Slots"),-111,Slots);
                y=-158;
            }
            CoverChoice(L("设置","Settings"),y,ShowLanguageSettings);
            CoverChoice(L("退出","Quit Game"),y-47,Application.Quit);
        }

        private void BeginStory()
        {
            if (startingStory) return;
            if (!StorySlots.ContinueSelected())
            {
                if(!string.IsNullOrEmpty(StorySlots.ReadError)||StorySlots.All().Count>0||StorySlots.UnreadableCount>0)ShowStorySlots();
                else NewStory();
                return;
            }
            startingStory = true;
            if (canvas) canvas.gameObject.SetActive(false);
            var slot = StorySlots.Running;
            if (slot.checkpoint == StoryCheckpoint.Complete) MemoryLibraryFlow.BeginRecoveredLibrary();
            else if (slot.checkpoint == StoryCheckpoint.Opening) WorldMergeDirector.PlayOpening();
            else MemoryLibraryFlow.BeginMainStory();
        }

        private void NewStory()
        {
            if (startingStory) return;
            if(!StorySlots.TryCreate(out _)){ShowStorySlots();return;}
            startingStory = true;
            if (canvas) canvas.gameObject.SetActive(false);
            WorldMergeDirector.PlayOpening();
        }

        private void ShowStorySlots()
        {
            OpenPanel(new Vector2(840, 590));
            Label(card, "Story slots", L("存档", "Story Slots"), 0, 247, 720, 52, 32, Ink);
            ActionButton(card, L("新故事", "New Story"), 275, 247, 150, 42, NewStory, Tone.Soft, Symbol.Right, 17);
            var slots = StorySlots.All();
            if(!string.IsNullOrEmpty(StorySlots.WriteError))Label(card,"Save error",StorySlots.SaveFailureMessage,0,196,715,32,17,WarmInk);
            else if(StorySlots.UnreadableCount>0)Label(card,"Unreadable slots",L("部分旧档无法读取，原件保留。","Some slots cannot be read. Originals are retained."),0,196,715,32,17,WarmInk);
            int pages = Mathf.Max(1, (slots.Count + 3) / 4);
            storySlotPage = Mathf.Clamp(storySlotPage, 0, pages - 1);
            for (int row = 0; row < 4 && storySlotPage * 4 + row < slots.Count; row++)
            {
                var slot = slots[storySlotPage * 4 + row];
                float y = 150 - row * 86;
                Label(card, "Slot label", StorySlots.Clock(slot) + "  ·  " + StorySlots.Describe(slot), -100, y + 15, 520, 35, 20, Ink);
                Label(card, "Slot created", slot.created, -100, y - 9, 520, 24, 14, Muted);
                ActionButton(card, L("选中", "Select"), 275, y, 150, 46, () => { if(StorySlots.TrySelect(slot.id))ShowMainChoices();else ShowStorySlots(); }, Tone.Main, Symbol.Check, 18);
            }
            if (slots.Count == 0) Label(card, "Empty slots", L("还没有故事存档。", "There are no story slots yet."), 0, 65, 710, 52, 22, Muted);
            ActionButton(card, L("上一页", "Previous"), -250, -225, 175, 42, () => { if (storySlotPage > 0) storySlotPage--; ShowStorySlots(); }, Tone.Soft, Symbol.Left, 16);
            ActionButton(card, L("下一页", "Next"), 250, -225, 175, 42, () => { if (storySlotPage + 1 < pages) storySlotPage++; ShowStorySlots(); }, Tone.Soft, Symbol.Right, 16);
            ActionButton(card, L("返回", "Back"), 0, -225, 200, 42, ShowMainChoices, Tone.Soft, Symbol.Left, 17);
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
            ActionButton(card, "−", 65, 132, 70, 48, () => ChangeVolume(-10), Tone.Soft, Symbol.None, 22).gameObject.name = "MasterVolumeDown";
            Label(card, "Volume value", WorldMergeSettings.Volume + "%", 205, 132, 160, 48, 25, Ink, true, TextAlignmentOptions.Center);
            ActionButton(card, "+", 345, 132, 70, 48, () => ChangeVolume(10), Tone.Soft, Symbol.None, 22);
            Label(card, "Quality", L("画质", "Quality"), 205, 80, 355, 32, 20, Muted);
            ActionButton(card, L("均衡", "Balanced"), 111, 34, 170, 48, () => { WorldMergeSettings.SetQuality("Balanced"); ShowLanguageSettings(); }, WorldMergeSettings.Quality == "Balanced" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            ActionButton(card, L("高画质", "High"), 299, 34, 170, 48, () => { WorldMergeSettings.SetQuality("Ultra"); ShowLanguageSettings(); }, WorldMergeSettings.Quality == "Ultra" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            Label(card, "Sensitivity", L("鼠标灵敏度", "Mouse sensitivity"), 205, -18, 355, 32, 20, Muted);
            ActionButton(card, "−", 65, -62, 70, 48, () => ChangeSensitivity(-.1f), Tone.Soft, Symbol.None, 22);
            Label(card, "Sensitivity value", WorldMergeSettings.Sensitivity.ToString("F1") + "x", 205, -62, 160, 48, 24, Ink, true, TextAlignmentOptions.Center);
            ActionButton(card, "+", 345, -62, 70, 48, () => ChangeSensitivity(.1f), Tone.Soft, Symbol.None, 22);
            ActionButton(card, L("按键设置", "Controls"), -170, -145, 300, 46, ShowControlsSettings, Tone.Soft, Symbol.Settings, 19);
            ActionButton(card, L("镜头晃动", "Camera shake") + (WorldMergeSettings.ShakeEnabled ? L(" · 开", " · On") : L(" · 关", " · Off")), 170, -145, 300, 46,
                ()=>{ WorldMergeSettings.ToggleShake(); ShowLanguageSettings(); }, Tone.Soft, Symbol.Settings, 19).interactable = !WorldMergeSettings.ReducedMotion;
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
            if (spatial)
            {
                OpenPanel(new Vector2(800,590));
                controlsSettings=true;
                Label(card,"Control title",L("手柄操作","Controller guide"),0,242,710,52,30,Ink);
                void Row(int i, string action, string control)
                {
                    float y = 176-i*48;
                    Label(card,"Action",action,-187,y,252,40,18,Teal,true);
                    Label(card,"Control",control,112,y,408,40,18,Ink);
                }
                Row(0,L("走动","Move"),L("左摇杆，跟随视线方向","Left stick, relative to your view"));
                Row(1,L("选取与交互","Use or select"),L("右手指向，扣动右扳机","Point and press the right trigger"));
                Row(2,L("滚动与翻页","Scroll or turn pages"),L("右摇杆上下滚动，左右翻页","Right stick up/down or left/right"));
                Row(3,L("书单与记忆背包","Books or backpack"),L("左手主键","Left primary button"));
                Row(4,L("移到面前","Bring panel closer"),L("右手主键让书或面板回到正前方","Right primary to re-centre"));
                Row(5,L("返回与暂停","Back or pause"),L("右手次键，演出中可跳过","Right secondary, also skips films"));
                Row(6,L("挥剑与格挡","Strike or guard"),L("左扳机挥剑，右握把举盾","Left trigger or right grip"));
                Row(7,L("技能 1 至 4","Skills 1 to 4"),L("按住左握把，右摇杆上、右、下、左","Hold left grip, flick right stick ↑ → ↓ ←"));
                ActionButton(card,L("返回","Back"),0,-237,228,48,ShowLanguageSettings,Tone.Main,Symbol.Left,18);
                return;
            }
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
            if (directBridge) CloseCard();
            else if (mode == Mode.Visitor) ShowVisitMenu();
            else if (mode == Mode.Bedroom) ShowRoomMenu();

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
            if (directBridge) addresses[0]=L("阅读角","Reading corner");
            noticeUntil = summaryUntil = nextRoute = 0;
            ShowLanguageSettings();
        }

        private string BookTitle(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Title(books[index]) : books[index].title;

        private string BookBody(int index) => !personalCollection && IsEnglish
            ? TourTranslations.Body(books[index]) : books[index].text;
    }
}
