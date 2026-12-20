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
            if (WaitForDisplay(BeginStory)) return;
            if (!StorySlots.ContinueSelected())
            {
                if(!string.IsNullOrEmpty(StorySlots.ReadError)||StorySlots.All().Count>0||StorySlots.UnreadableCount>0)ShowStorySlots();
                else NewStory();
                return;
            }
            EnterRunningStory();
        }

        private void LoadStorySlot(string id)
        {
            if (WaitForDisplay(() => LoadStorySlot(id))) return;
            // A failed explicit load must never start a new story or resume the previous slot.
            if (!StorySlots.TrySelect(id) || !StorySlots.ContinueSelected())
            {
                ShowStorySlots();
                return;
            }
            EnterRunningStory();
        }

        private void NewStory()
        {
            if (WaitForDisplay(NewStory)) return;
            if(!StorySlots.TryCreate(out _)){ShowStorySlots();return;}
            EnterRunningStory();
        }

        private void EnterRunningStory()
        {
            startingStory = true;
            if (canvas) canvas.gameObject.SetActive(false);
            var slot = StorySlots.Running;
            if (slot.checkpoint == StoryCheckpoint.Complete) MemoryLibraryFlow.BeginRecoveredLibrary();
            else if (slot.checkpoint == StoryCheckpoint.Opening) WorldMergeDirector.PlayOpening();
            else MemoryLibraryFlow.BeginMainStory();
        }

        // Reuse the illustrated scenes without capturing any reader's files or headset view.
        static string SlotScene(StorySlot slot) => slot.checkpoint switch
        {
            StoryCheckpoint.Opening => "tower",
            StoryCheckpoint.Prologue => "quake",
            StoryCheckpoint.Hall => "hall",
            StoryCheckpoint.Archive or StoryCheckpoint.Manual => "burnedManual",
            StoryCheckpoint.Well => "anchorWell",
            StoryCheckpoint.Briefing or StoryCheckpoint.Aftermath =>
                slot.chapter == 0 ? "lich" : slot.chapter == 1 ? "warden" : "knight",
            StoryCheckpoint.FilingMemory => "shelf",
            StoryCheckpoint.Relay or StoryCheckpoint.RelayStory =>
                slot.chapter == 0 ? "lever" : slot.chapter == 1 ? "gateRelay" : "coreDais",
            StoryCheckpoint.Ending => "lastStroke",
            StoryCheckpoint.Complete => slot.farewellSeen ? "home" : "dawnDesk",
            _ => "hall"
        };

        private void ShowStorySlots()
        {
            OpenPanel(new Vector2(736,590),true);
            var wine = new Color32(96,43,49,255);
            var vellum = new Color32(250,239,215,255);
            var faded = new Color32(116,83,64,255);
            var rule = new Color32(179,125,63,136);
            float xOffset=spatial ? 0 : Mathf.Clamp(canvas.rect.width*.5f-396,0,158);
            var ledger = Area(card,"Register",new Vector2(xOffset,0),new Vector2(736,590));
            Box(ledger,"Shadow",4,-9,760,609,new Color32(30,19,18,78),true,true);
            Box(ledger,"Binding",0,-4,740,592,wine);
            Box(ledger,"Edges",3,-3,727,583,new Color32(199,158,106,255));
            Box(ledger,"Flyleaf",4,0,726,580,vellum);
            Box(ledger,"Spine",-353,0,15,580,wine);
            Box(ledger,"Tooling",-353,0,2,572,Brass);
            foreach(int s in new[]{-1,1})
            {
                Box(ledger,"Margin",10+s*340,0,1,542,rule);
                Rule(ledger,10,s*271,680,rule);
                foreach(int edge in new[]{-330,350})
                    Box(ledger,"Corner",edge,s*271,8,8,Brass).localRotation=Quaternion.Euler(0,0,45);
            }
            void Choice(string text, float x, float y, float width, Action action, bool seal=false, bool enabled=true)
            {
                var row=Area(ledger,text,new Vector2(x,y),new Vector2(width,46));
                var fill=row.gameObject.AddComponent<Image>();
                var button=row.gameObject.AddComponent<Button>();
                button.targetGraphic=fill;
                var colors=button.colors;
                colors.normalColor=seal?wine:Color.clear;
                colors.highlightedColor=colors.selectedColor=seal?new Color32(139,63,53,255):new Color32(187,130,49,42);
                colors.pressedColor=seal?Sepia:rule;
                colors.disabledColor=Color.clear;
                button.colors=colors;
                button.interactable=enabled;
                button.onClick.AddListener(()=>action());
                var word=Label(row,"Choice",text,0,0,width-6,40,19,seal?vellum:enabled?Sepia:new Color32(155,136,107,255),false,TextAlignmentOptions.Center);
                word.raycastTarget=false;
                word.font=LetterFace(IsEnglish,font);
                SingleLine(word,14);
                Rule(row,0,-19,width-(seal?10:48),enabled?Brass:rule);
            }
            var title=Label(ledger,"Story slots",L("故事存档","Story Slots"),-63,224,478,55,38,Sepia);
            title.font=LetterFace(IsEnglish,font);
            title.characterSpacing=3;
            Choice(L("新故事","New Story"),254,224,142,NewStory);
            Rule(ledger,10,188,632,Brass);
            var slots=StorySlots.All();
            var selected=StorySlots.Selected;
            int pages=Mathf.Max(1,(slots.Count+3)/4);
            storySlotPage=Mathf.Clamp(storySlotPage,0,pages-1);
            if(!string.IsNullOrEmpty(StorySlots.WriteError))Label(ledger,"Save error",StorySlots.SaveFailureMessage,10,167,630,34,15,wine);
            else if(StorySlots.UnreadableCount>0)Label(ledger,"Unreadable slots",L("部分旧档无法读取，原件保留。","Some slots cannot be read. Originals are retained."),10,167,630,30,15,wine);
            else Label(ledger,"Folio",L("卷 页  ","F O L I O   ")+(storySlotPage+1).ToString("00")+"  /  "+pages.ToString("00"),10,167,630,26,13,faded,false,TextAlignmentOptions.MidlineRight);
            for(int row=0;row<4;row++)
            {
                float y=111-row*81;
                Rule(ledger,10,y-40,632,rule);
                int index=storySlotPage*4+row;
                if(index>=slots.Count)continue;
                var slot=slots[index];
                bool current=slot.id==selected?.id;
                if(current)Box(ledger,"Bookmark",-318,y,5,58,wine);
                var plate = ChimeStoryFrame.Plate(SlotScene(slot));
                if (plate)
                {
                    var frame = Box(ledger,"Miniature",-252,y,96,62,current?wine:Brass);
                    var picture = Area(frame,"Scene thumbnail",Vector2.zero,new Vector2(92,58)).gameObject.AddComponent<RawImage>();
                    picture.texture = plate;
                    picture.uvRect = ChimeStoryFrame.Crop(plate,92f/58f);
                    picture.raycastTarget = false;
                }
                var stamp=Box(ledger,"Stamp",-295,y-13,26,26,Brass);
                stamp.localRotation=Quaternion.Euler(0,0,45);
                Box(stamp,"Enamel",0,0,24,24,current?wine:vellum);
                Label(ledger,"Number",(index+1).ToString("00"),-295,y-13,38,30,13,current?vellum:Sepia,false,TextAlignmentOptions.Center);
                var heading=Label(ledger,"Slot label",StorySlots.Clock(slot)+"  ·  "+StorySlots.Describe(slot),1,y+14,374,32,20,Sepia);
                SingleLine(heading,15);
                string identity = slot.id.Substring(0,5).ToUpperInvariant();
                var detail=Label(ledger,"Slot activity",StorySlots.TimeLabel(slot)+"    ·    #"+identity,1,y-14,374,24,15,faded);
                SingleLine(detail,13);
                var chapter=Label(ledger,"Chapter",StorySlots.ChapterLabel(slot),264,y+24,135,21,14,wine,true,TextAlignmentOptions.Center);
                SingleLine(chapter,12);
                Choice(L("读档","Load"),264,y-11,120,()=>LoadStorySlot(slot.id),true);
            }
            if(slots.Count==0)Label(ledger,"Empty slots",L("还没有故事存档。","There are no story slots yet."),10,112,600,40,20,faded,false,TextAlignmentOptions.Center);
            Choice(L("上一页","Previous"),-208,-222,152,()=>{storySlotPage--; ShowStorySlots();},false,storySlotPage>0);
            Choice(L("下一页","Next"),228,-222,152,()=>{storySlotPage++; ShowStorySlots();},false,storySlotPage+1<pages);
            Choice(L("返回","Back"),10,-222,152,ShowMainChoices);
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
            bool vr = TrackedView.Active;
            Label(card, "Quality", vr ? L("VR 画质", "VR quality") : L("画质", "Quality"), 205, 80, 355, 32, 20, Muted);
            ActionButton(card, vr ? L("流畅", "Performance") : L("均衡", "Balanced"), 111, 34, 170, 48,
                () => { WorldMergeSettings.SetQuality("Balanced"); ShowLanguageSettings(); },
                WorldMergeSettings.DisplayQuality == "Balanced" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            ActionButton(card, vr ? L("清晰", "Detail") : L("高画质", "High"), 299, 34, 170, 48,
                () => { WorldMergeSettings.SetQuality("Ultra"); ShowLanguageSettings(); },
                WorldMergeSettings.DisplayQuality == "Ultra" ? Tone.Main : Tone.Soft, Symbol.None, 18);
            if(TrackedView.Active)
            {
                Label(card,"Turn",L("右摇杆分段转向","Right stick snap turn"),205,-18,355,32,20,Muted);
                string angle = WorldMergeSettings.TurnDegrees == 0 ? L("关闭","Off") : WorldMergeSettings.TurnDegrees + "°";
                ActionButton(card,angle,205,-62,355,48,()=>{WorldMergeSettings.CycleTurn();ShowLanguageSettings();},Tone.Soft,Symbol.Right,18);
            }
            else
            {
                Label(card, "Sensitivity", L("鼠标灵敏度", "Mouse sensitivity"), 205, -18, 355, 32, 20, Muted);
                ActionButton(card, "−", 65, -62, 70, 48, () => ChangeSensitivity(-.1f), Tone.Soft, Symbol.None, 22);
                Label(card, "Sensitivity value", WorldMergeSettings.Sensitivity.ToString("F1") + "x", 205, -62, 160, 48, 24, Ink, true, TextAlignmentOptions.Center);
                ActionButton(card, "+", 345, -62, 70, 48, () => ChangeSensitivity(.1f), Tone.Soft, Symbol.None, 22);
            }
            ActionButton(card, L("按键设置", "Controls"), -170, -145, 300, 46, ShowControlsSettings, Tone.Soft, Symbol.Settings, 19);
            ActionButton(card, L("镜头晃动", "Camera shake") + (WorldMergeSettings.ShakeEnabled ? L(" · 开", " · On") : L(" · 关", " · Off")), 170, -145, 300, 46,
                ()=>{ WorldMergeSettings.ToggleShake(); ShowLanguageSettings(); }, Tone.Soft, Symbol.Settings, 19).interactable = !WorldMergeSettings.ReducedMotion;
            if (mode == Mode.Menu)
                ActionButton(card, L("显示模式  /  PC VR", "Display mode  /  PC VR"), -170, -232, 300, 48,
                    ShowDisplaySettings, Tone.Soft, Symbol.Settings, 18);
            ActionButton(card, L("返回", "Back"), mode == Mode.Menu ? 170 : 0, -232, mode == Mode.Menu ? 300 : 224, 48, ReturnFromLanguageSettings, Tone.Main, Symbol.Left, 18);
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
                    float y = 176-i*43;
                    Label(card,"Action",action,-187,y,252,40,18,Teal,true);
                    Label(card,"Control",control,112,y,408,40,18,Ink);
                }
                Row(0,L("走动与转向","Move or turn"),L("左摇杆随视线移动，右摇杆左右转向","Move with left stick, turn with right"));
                Row(1,L("选取与交互","Use or select"),L("右手指向，扣动右扳机","Point and press the right trigger"));
                Row(2,L("滚动与翻页","Scroll or turn pages"),L("右摇杆上下滚动，左右翻页","Right stick up/down or left/right"));
                Row(3,L("书单与记忆背包","Books or backpack"),L("左手主键","Left primary button"));
                Row(4,L("移到面前","Bring panel closer"),L("右手主键让书或面板回到正前方","Right primary to re-centre"));
                Row(5,L("返回与暂停","Back or pause"),L("右手次键，演出中可跳过","Right secondary, also skips films"));
                Row(6,L("挥剑与格挡","Strike or guard"),L("左扳机挥剑，右握把举盾","Left trigger or right grip"));
                Row(7,L("技能 1 至 4","Skills 1 to 4"),L("按住左握把，右摇杆上、右、下、左","Hold left grip, flick right stick ↑ → ↓ ←"));
                Row(8,L("突进与跳跃","Dash or jump"),L("按下左摇杆突进，左次键跳跃","Click left stick or press left secondary"));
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
