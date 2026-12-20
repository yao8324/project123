using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Core;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Player;
using ArcaneArchive.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

namespace ArcaneArchive.UI
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed partial class RecoveryMenu : MonoBehaviour
    {
        private Page settingsReturnPage = Page.Menu;
        public enum Page { Explore, Menu, Help, Settings, Gallery, Book, Reading, Upload, Search, Exit, DeepExplore, BattleResult, CombatControls, Equipment, CampaignStory, CampaignFieldPause, CampaignStoryPause, LocalFiles, QueryKeys }
        public ArcaneArchive.Core.KnightDefinition bookKnight;
        public TMP_FontAsset bookKnightFont;
        private ArcaneArchive.Core.BossEncounter Encounter => GetComponent<ArcaneArchive.Core.BossEncounter>();
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Vector3 spawnPosition = new Vector3(0,.08f,7.8f);
        [SerializeField] private DemoBookRecord[] demoBooks;
        private GameObject canvasObject, overlay, body, viewmodel, promptObject, crosshair;
        [SerializeField] private TMP_FontAsset uiFont;
        private TMP_FontAsset font;
        private TMP_FontAsset originalCombatFont;
        private TMP_Text prompt, footer, qualityHint;
        private GameObject checkpointNotice;
        private float checkpointNoticeUntil;
        private GameObject qualityHintObject;
        private float qualityHintUntil;
        private DemoBookRecord selectedBook;
        private MilanQualityOptions qualityOptions;
        private Button balancedQualityButton, ultraQualityButton;
        private int displayedQuality = -1;
        private ArcaneArchive.Core.LibraryInputBindings bindings;
        private readonly System.Collections.Generic.List<BindingVisual> bindingVisuals = new System.Collections.Generic.List<BindingVisual>();
        private sealed class BindingVisual { public string id; public Button button; public TMP_Text label; }
        private bool viewWasActive, syncCursor;
        private readonly Color ink = new Color(.13f,.105f,.094f,.98f);
        private readonly Color paper = new Color(.93f,.89f,.81f);
        private readonly Color brass = new Color(.72f,.60f,.35f);
        public Page CurrentPage { get; private set; }
        public bool IsOpen => CurrentPage != Page.Explore;
        public Button RespawnButton { get; private set; }
        public Button ResumeButton { get; private set; }
        public uint RespawnCount { get; private set; }

        private void Awake()
        {
            if(!player) player=GetComponent<FirstPersonController>();
            if(!player) {Debug.LogError("Arcane Archive menu requires a player.",this);enabled=false;return;}
            var view=player.GetComponentInChildren<FirstPersonViewModel>(true);
            if(view)viewmodel=view.gameObject;
            qualityOptions=player.GetComponent<MilanQualityOptions>();
            font=uiFont;
            if(Encounter)originalCombatFont=Encounter.combatFont;
            if(!font) { Debug.LogError("Arcane Archive requires its baked Chinese SDF font asset.",this);enabled=false;return; }
            canvasObject=new GameObject("ArcaneArchiveUI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=400;canvas.pixelPerfect=true;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            TrackedSurface.Attach(canvas,player.GetComponentInChildren<Camera>(),
                () => (IsOpen || soulPanel) && !CoreSealSequence.IsActive && !WorldMergePurifier.BlocksGameMenu);
            overlay=Panel(canvasObject.transform,"ModalOverlay",Vector2.zero,Vector2.zero,new Color(0,0,0,.62f));
            var rect=(RectTransform)overlay.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            crosshair=Label(canvasObject.transform,"·",Vector2.zero,new Vector2(20,30),28,paper).gameObject;
            promptObject=Panel(canvasObject.transform,"BookPrompt",new Vector2(0,-260),new Vector2(536,64),new Color(.035f,.024f,.032f,.8f));
            promptObject.GetComponent<Image>().sprite=BookPanelStyle.Wash;
            promptObject.GetComponent<Image>().raycastTarget=false;
            prompt=Label(promptObject.transform,"",Vector2.zero,new Vector2(480,65),20,paper);
            qualityHintObject=BookPanel(canvasObject.transform,"QualityHint",Vector2.zero,BookPanelSize.Small,new Vector2(350,44));
            var hintRect=(RectTransform)qualityHintObject.transform;
            hintRect.anchorMin=hintRect.anchorMax=hintRect.pivot=new Vector2(0,1);
            hintRect.anchoredPosition=new Vector2(18,-18);
            qualityHint=Label(qualityHintObject.transform,"",Vector2.zero,new Vector2(330,40),18,paper);
            qualityHintObject.SetActive(false);
            promptObject.SetActive(false);overlay.SetActive(false);
            if(!FindFirstObjectByType<EventSystem>())
            {
                var go=new GameObject("ArchiveEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                go.transform.SetParent(canvasObject.transform,false);
                go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            CurrentPage=Page.Explore;
        }
        private void Update()
        {
            if(soulbinder || (Encounter && Encounter.DefeatPlaying))return;
            if (TrackedView.Active) TrackedView.Sample(canvasObject.GetComponent<Canvas>().worldCamera);
            if (ArcaneArchive.Visuals.WorldMergePurifier.BlocksGameMenu) { if (promptObject) promptObject.SetActive(false); return; }
            UpdateForbiddenArchiveObjective();
            if(Campaign && Campaign.ShowingStory)
            {
                if (CoreSealSequence.IsActive) return;
                var keys=Keyboard.current;
                if(CurrentPage==Page.CampaignStory && Campaign.CinematicPlaying && TrackedView.Cancelled) { Campaign.SkipCurrentCinematic(); return; }
                if((keys?.escapeKey.wasPressedThisFrame==true || TrackedView.Cancelled) && (!player.Bindings || !player.Bindings.SuppressInputThisFrame)) { HandleEscape(); return; }
                if(CurrentPage==Page.CampaignStory && Campaign.CinematicPlaying && keys?.spaceKey.wasPressedThisFrame==true) { Campaign.SkipCurrentCinematic(); return; }
                if(cinematicTitleGroup && Campaign.CinematicPlaying)
                {
                    float progress=Campaign.CinematicProgress;
                    float h=72*Mathf.SmoothStep(0,1,Mathf.Min(progress,1-progress)*8);
                    foreach(var bar in bars) if(bar)bar.sizeDelta=new Vector2(0,h);
                    cinematicTitleGroup.alpha=Mathf.Min(Mathf.Clamp01(progress*6),Mathf.Clamp01((1-progress)*6));
                }
                return;
            }
            var controls=player.Bindings;
            if(controls && !controls.SuppressInputThisFrame &&
                (TrackedView.Cancelled || controls.MenuAction.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame==true))HandleEscape();
            if(controls && !controls.SuppressInputThisFrame && controls.EquipmentAction.WasPressedThisFrame())ToggleEquipment();
            if(qualityHintObject)qualityHintObject.SetActive(!TrackedView.Active && !IsOpen &&
                Time.unscaledTime<qualityHintUntil && !(Campaign && Campaign.FieldActive));
            if(CurrentPage==Page.Settings && displayedQuality!=QualitySettings.GetQualityLevel())RefreshQualitySelection();
        }
        public void ShowCheckpointFailure()
        {
            if(!canvasObject)return;
            if(!checkpointNotice)
            {
                checkpointNotice=Panel(canvasObject.transform,"Checkpoint save error",new Vector2(0,-320),new Vector2(780,44),new Color(.13f,.05f,.035f,.95f));
                checkpointNotice.GetComponent<Image>().raycastTarget=false;
                Label(checkpointNotice.transform,StorySlots.SaveFailureMessage,Vector2.zero,new Vector2(760,40),19,new Color(1,.83f,.56f));
            }
            checkpointNotice.transform.SetAsLastSibling();
            checkpointNotice.SetActive(true);
            checkpointNoticeUntil=Time.unscaledTime+5f;
        }

        private void SaveAndExitStory()
        {
            if(!MemoryLibraryFlow.TryReturnToMenu())ShowCheckpointFailure();
        }

        public void ShowQualityHint(string mode)
        {
            if(!qualityHint)return;
            qualityHint.text=T("画质：")+(mode=="Ultra"?T("高画质"):T("均衡"))+"  ·  F8 / F9";
            qualityHintUntil=Time.unscaledTime+5f;
        }
        private UnityEngine.UI.Button fightShortcut;
        private TMP_Text shortcutLabel;
        private bool aimingAtShortcut;
        private BossFightSkip holdSkip;

        void UpdateFightShortcut()
        {
            bool canSkip=soulbinder ? soulbinder.CanSkipFight : Encounter && Encounter.CanSkipFight;
            bool active=canSkip && !TrackedView.Active && !IsOpen &&
                (soulbinder ? soulbinder.CanFight || soulbinder.Paused : Encounter.CanFight || CurrentPage==Page.Menu);
            if (!active)
            {
                if(fightShortcut)fightShortcut.gameObject.SetActive(false);
                aimingAtShortcut=false;
                return;
            }
            if (!fightShortcut)
            {
                var plate=Panel(canvasObject.transform,"Battle skip",Vector2.zero,new Vector2(221,38),Color.white);
                var rect=(RectTransform)plate.transform;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
                rect.anchoredPosition=new Vector2(20,-17);
                var image=plate.GetComponent<Image>();
                image.raycastTarget=true;
                fightShortcut=plate.AddComponent<UnityEngine.UI.Button>();
                fightShortcut.targetGraphic=image;
                var colors=fightShortcut.colors;
                colors.normalColor=new Color(.06f,.035f,.025f,.37f);
                colors.highlightedColor=colors.selectedColor=new Color(.44f,.26f,.09f,.88f);
                colors.pressedColor=new Color(.22f,.13f,.06f,.95f);
                fightShortcut.colors=colors;
                shortcutLabel=Label(plate.transform,"",Vector2.zero,new Vector2(217,36),17,paper);
                shortcutLabel.raycastTarget=false;
                fightShortcut.onClick.AddListener(()=>
                {
                    if(!aimingAtShortcut && CurrentPage!=Page.Menu)return;
                    if(IsOpen)Resume();
                    aimingAtShortcut=false;
                    if(soulbinder)soulbinder.SkipFight();else Encounter.SkipFight();
                });
            }
            fightShortcut.gameObject.SetActive(true);
            bool pointer=!IsOpen && Keyboard.current?.leftAltKey.isPressed==true;
            if(pointer!=aimingAtShortcut)
            {
                aimingAtShortcut=pointer;
                if(!IsOpen)
                {
                    player.SetCursorLocked(!pointer);
                    player.WaitForReleasedControls();
                    var combat=GetComponent<PlayerCombat>();
                    if(combat)combat.SuppressUntilReleased();
                }
            }
            shortcutLabel.text=IsOpen||pointer?ArcaneArchive.Core.LibraryLanguage.L("跳过本场战斗","Skip this battle"):
                ArcaneArchive.Core.LibraryLanguage.L("长按 F6 跳过 · 左Alt 鼠标","Hold F6 · Skip / LAlt · Cursor");
            if(!holdSkip)holdSkip=soulbinder?soulbinder.GetComponent<BossFightSkip>():Encounter.GetComponent<BossFightSkip>();
            if(holdSkip && holdSkip.Progress>0)
                shortcutLabel.text=ArcaneArchive.Core.LibraryLanguage.L("跳过战斗  ","Skipping  ")+Mathf.FloorToInt(holdSkip.Progress*100)+"%";
        }

        private void LateUpdate()
        {
            UpdateFightShortcut();
            if(checkpointNotice && Time.unscaledTime>=checkpointNoticeUntil)checkpointNotice.SetActive(false);
            if (objectiveGroup && fieldHud.activeSelf)
            {
                objectiveGroup.alpha=Mathf.MoveTowards(objectiveGroup.alpha,objectiveVisible?1:0,Time.unscaledDeltaTime*6);
                if (!objectiveVisible && objectiveGroup.alpha<=0) fieldHud.SetActive(false);
            }
            // Runs after the player's legacy Esc cursor handler.
            if(IsOpen)player.SetCursorLocked(false);
            else if(syncCursor){syncCursor=false;player.SetCursorLocked(true);}
            if(ArcaneArchive.Visuals.WorldMergePurifier.BlocksGameMenu){UpdateWorldGuidance();return;}
            if(soulbinder)
            {
                if (TrackedView.Active || soulPanel || soulHint) PresentSoulbinder();
                if(crosshair)crosshair.SetActive(!IsOpen && soulbinder.Started && !soulbinder.IsPaused && !soulPanel);
                return;
            }
            UpdateWorldGuidance();
        }
        public void HandleEscape()
        {
            if(Campaign && Campaign.ShowingStory)
            {
                if(CoreSealSequence.IsActive)return;
                if(CurrentPage==Page.Help)ShowPage(Page.Settings);
                else if(CurrentPage==Page.Settings)ShowPage(Page.CampaignStoryPause);
                else if(CurrentPage==Page.CampaignStoryPause)ShowPage(Page.CampaignStory);
                else ShowPage(Page.CampaignStoryPause);
                return;
            }
            if(Encounter && Encounter.IsFinished){ShowPage(Page.BattleResult);return;}
            switch(CurrentPage)
            {
                case Page.Explore:Open();break;
                case Page.Menu:case Page.Book:case Page.DeepExplore:case Page.CampaignFieldPause:Resume();break;
                case Page.Reading:
                    if(archiveReadingRecord && selectedBook==archiveReadingRecord)ShowPage(archiveReadingReturn);
                    else if(selectedBook)ShowBook(selectedBook);else Open();break;
                case Page.Equipment:if(equipmentFromMenu)Open();else Resume();break;
                case Page.Settings:ShowPage(settingsReturnPage);break;
                case Page.Upload:if(StoryArchive)Resume();else Open();break;
                case Page.Search:ShowPage(Page.Upload);break;
                case Page.LocalFiles:ShowPage(Page.Upload);break;
                case Page.QueryKeys:ShowPage(Page.Search);break;
                default:Open();break;
            }
        }
        internal void HideForDefeatShot()
        {
            if (IsOpen && viewmodel) viewmodel.SetActive(viewWasActive);
            overlay.SetActive(false);
            CurrentPage = Page.Explore;
            HidePrompt();
            crosshair.SetActive(false);
            syncCursor = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        public void Open()=>ShowPage(Page.Menu);
        public void Resume()
        {
            if(Campaign && Campaign.ShowingStory)return;
            if(Encounter && Encounter.IsFinished){ShowPage(Page.BattleResult);return;}
            if(!IsOpen)return;
            StopStoryAudio();
            if(player.Bindings)player.Bindings.Cancel();
            selectedBook=null;
            var melee=GetComponent<PlayerMelee>();if(melee)melee.SuppressUntilReleased();
            overlay.SetActive(false);CurrentPage=Page.Explore;HidePrompt();crosshair.SetActive(true);
            if(viewmodel)viewmodel.SetActive(viewWasActive);
            player.WaitForReleasedControls();player.SetGameplayInputEnabled(true);syncCursor=true;
            if(soulbinder) soulbinder.ResumeFromMenu();
            if(Encounter && Encounter.IsActive && Encounter.Combat)Encounter.Combat.SuppressUntilReleased();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        public void ShowPrompt(string message)
        {
            if(IsOpen||!prompt)return;
            // The carried volume fills the lower right of the tracked view. Reserve
            // the upper strip for the action, clear of both the page and the hand ray.
            var area = (RectTransform)promptObject.transform;
            float height = TrackedView.Active && IsCarryingArchiveBook ? 246f : -260f;
            if (area.anchoredPosition.y != height) area.anchoredPosition = new Vector2(0, height);
            if(prompt.text!=message)prompt.text=message;
            if(!promptObject.activeSelf)promptObject.SetActive(true);
        }
        public void HidePrompt(){if(promptObject && promptObject.activeSelf)promptObject.SetActive(false);}
        public void ShowBook(DemoBookRecord book)
        {
            if(!book)return;selectedBook=book;ShowPage(book.opensTrial?Page.DeepExplore:Page.Book);
        }
        public void ShowPage(Page page)
        {
            StopStoryAudio();
            if(page==Page.CampaignStory && CurrentPage!=Page.CampaignStoryPause && Campaign && !Campaign.CinematicPlaying)
            {currentPages=null;currentPageIndex=0;}
            if(page==Page.Explore){Resume();return;}
            if(page==Page.Settings && CurrentPage!=Page.Settings) settingsReturnPage=CurrentPage;
            if(page==Page.Menu && Campaign && Campaign.MainLineRun && !Encounter.IsActive)page=Page.CampaignFieldPause;
            else if(page==Page.Menu && Campaign && Campaign.FieldActive)page=Page.CampaignFieldPause;
            else if(page==Page.Menu && Campaign && Campaign.FilingArchive)page=Page.Upload;
            HideFieldObjective();
            if(player.Bindings)player.Bindings.Cancel();
            if(page==Page.DeepExplore && (!selectedBook || !selectedBook.opensTrial))page=Page.Menu;
            if(page==Page.Menu)selectedBook=null;
            if((page==Page.Book||page==Page.Reading)&&!selectedBook)page=Page.Gallery;
            if(!IsOpen&&viewmodel)viewWasActive=viewmodel.activeSelf;
            player.SetGameplayInputEnabled(false);player.SetCursorLocked(false);syncCursor=false;
            if(viewmodel)viewmodel.SetActive(false);
            CurrentPage=page;HidePrompt();crosshair.SetActive(false);overlay.SetActive(true);
            if(body){body.SetActive(false);Destroy(body);}
            bool cinematic=page==Page.CampaignStory && Campaign && Campaign.CinematicPlaying;
            overlay.GetComponent<Image>().color=new Color(0,0,0,cinematic?0f:.62f);
            cinematicTitleGroup=null;
            if(cinematic)
            {
                BuildCampaignCinematic();
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if(page==Page.CampaignStory && Campaign && Campaign.StoryPanels?.Length>0)
            {
                overlay.GetComponent<Image>().color=InkNight;
                footer=null;
                body=Panel(overlay.transform,"Illustrated chapter",Vector2.zero,new Vector2(1280,720),InkPaper);
                BuildPagedCampaignComic(body.transform,Campaign.StoryPanels);
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if(Campaign && Campaign.definition && (page==Page.DeepExplore || (page==Page.Menu && !Encounter.IsActive)))
            {
                footer=null;
                BuildCampaignBook();
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if(page==Page.CampaignStoryPause)
            {
                footer=null;
                BuildStoryPause();
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if (page==Page.CampaignFieldPause || (page==Page.Menu && (soulbinder || (Encounter && Encounter.IsActive))))
            {
                footer=null;
                overlay.GetComponent<Image>().color=new Color(.01f,.012f,.024f,.43f);
                BuildPause(page==Page.Menu);
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if(page==Page.Upload && StoryArchive && AtMemoryCircle)
            {
                footer=null;
                body=Panel(overlay.transform,"Field record",Vector2.zero,new Vector2(710,404),Color.white);
                var record=BookPanelStyle.AttachLargeCover(body.transform);
                BuildForbiddenArchive(record);
                Button(record,T("返回"),new Vector2(0,-125),new Vector2(220,40),Resume);
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            Transform content=BuildBookFrame("Page_"+page);
            var inner=content.gameObject;
            if(Campaign)
            {
                BookLabel(content,ArcaneArchive.Core.LibraryLanguage.L("第六声钟响", "The Sixth Chime"),new Vector2(-205,241),new Vector2(320,35),24,paper);
                BookDecoration(content,"Heading rule",new Vector2(12,213),new Vector2(764,1),new Color(.38f,.31f,.22f));
            }
            else
            {
                Label(content,"ARCANE ARCHIVE",new Vector2(-270,246),new Vector2(350,42),25,brass);
                Label(content,page==Page.Equipment ? LibraryLanguage.L("第六声钟响  /  属性与装备","The Sixth Chime  /  Equipment") : T("魔法图书馆  /  UI 展示版"),new Vector2(245,246),new Vector2(350,36),17,paper);
                Panel(content,"Rule",new Vector2(0,211),new Vector2(880,1),brass);
            }
            footer=Label(inner.transform,Campaign?"":T("界面演示 · 资料功能待接入"),new Vector2(0,-256),new Vector2(800,28),15,new Color(.7f,.66f,.57f));
            if(page!=Page.Menu && page!=Page.BattleResult && page!=Page.Equipment && page!=Page.CampaignStory && page!=Page.CampaignFieldPause)Button(inner.transform,T("返回"),new Vector2(-378,-205),new Vector2(130,40),HandleEscape);
            if(page!=Page.BattleResult && page!=Page.CampaignStory)Button(inner.transform,"×",new Vector2(Campaign?417:450,241),new Vector2(40,36),Resume);
            switch(page)
            {
                case Page.Menu:BuildMenu(inner.transform);break;
                case Page.CampaignStory:BuildCampaignStory(inner.transform);break;

                case Page.Help:BuildHelp(inner.transform);break;
                case Page.Settings:BuildSettings(inner.transform);break;
                case Page.Gallery:BuildGallery(inner.transform);break;
                case Page.Book:BuildBook(inner.transform);break;
                case Page.DeepExplore:BuildDeepExplore(inner.transform);break;
                case Page.Reading:BuildReading(inner.transform);break;
                case Page.Upload:BuildForbiddenArchive(inner.transform);break;
                case Page.Search:BuildForbiddenSearch(inner.transform);break;
                case Page.LocalFiles:BuildArchiveControls(inner.transform,true);break;
                case Page.QueryKeys:BuildArchiveControls(inner.transform,false);break;
                case Page.Exit:BuildExit(inner.transform);break;
                case Page.BattleResult:BuildBattleResult(inner.transform);break;
                case Page.CombatControls:BuildCombatControls(inner.transform);break;
                case Page.Equipment:BuildEquipment(inner.transform);break;
            }
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        private void BuildMenu(Transform p)
        {
            Label(p,T("知识成书，\n归藏于此。"),new Vector2(-245,70),new Vector2(350,160),37,paper);
            Label(p,T("漫游古老书廊，探索你的知识馆藏。\n\n当前为界面原型，资料服务尚未接入。"),new Vector2(-245,-85),new Vector2(350,130),18,new Color(.73f,.68f,.58f));
            ResumeButton=Button(p,T("继续探索"),new Vector2(235,154),new Vector2(330,44),Resume);
            Button(p,T("馆藏界面预览"),new Vector2(235,100),new Vector2(330,44),()=>ShowPage(Page.Gallery));
            Button(p,T("操作说明"),new Vector2(235,46),new Vector2(330,44),()=>ShowPage(Page.Help));
            Button(p,T("设置预览"),new Vector2(235,-8),new Vector2(330,44),()=>ShowPage(Page.Settings));
            RespawnButton=Button(p,T("返回大厅入口"),new Vector2(235,-62),new Vector2(330,44),ReturnToSpawn);
            Button(p,T("退出应用"),new Vector2(235,-116),new Vector2(330,44),()=>ShowPage(Page.Exit));
            Button(p,TrackedView.Active?LibraryLanguage.L("属性与装备","Equipment"):T("属性与装备  [I]"),new Vector2(235,-170),new Vector2(330,44),()=>{equipmentFromMenu=true;ShowPage(Page.Equipment);});
            footer.text=TrackedView.Active ? LibraryLanguage.L("右次键继续探索","Right secondary to resume") : T("Esc 继续探索  ·  返回入口沿用原有恢复功能");
        }
        private void ReturnToSpawn()
        {
            if(!IsOpen)return;
            if(player.TryReturnToSpawn(spawnPosition,Quaternion.identity)){RespawnCount++;footer.text=T("已回到入口，点击继续探索");}
            else footer.text=T("入口暂不可用，请稍后重试");
        }
        private void BuildHelp(Transform p)
        {
            if(bindings!=player.Bindings)
            {
                if(bindings)bindings.Changed-=RefreshBindingLabels;
                bindings=player.Bindings;
                if(bindings)bindings.Changed+=RefreshBindingLabels;
            }
            bindingVisuals.Clear();
            Label(p,T("探索指南"),new Vector2(0,164),new Vector2(700,48),30,brass);
            if(TrackedView.Active) { TrackedGuide(p); return; }
            var move=InfoRow(p,"HelpRow_0",T("移动"),"",112,38);
            BindingButton(move.transform,"Forward",40,92);
            BindingButton(move.transform,"Backward",148,92);
            BindingButton(move.transform,"Left",256,92);
            BindingButton(move.transform,"Right",364,92);
            InfoRow(p,"HelpRow_1",T("环视"),T("鼠标"),74,38);
            string[] actions={T("突进 / 奔跑"),T("跳跃"),T("蹲下"),T("查看演示书籍"),T("返回 / 菜单"),T("重新锁定鼠标")};
            string[] ids={"Sprint","Jump","Crouch","Interact","Menu","Relock"};
            for(int i=0;i<ids.Length;i++)
            {
                var row=InfoRow(p,"HelpRow_"+(i+2),actions[i],"",36-i*38,38);
                BindingButton(row.transform,ids[i],300,220);
            }
            var reset=Button(p,T("恢复默认按键"),new Vector2(290,-205),new Vector2(240,40),()=>{if(bindings)bindings.RestoreDefaults();});
            reset.targetGraphic.color=Color.white;
            var resetColors=reset.colors;
            resetColors.normalColor=brass;
            resetColors.highlightedColor=resetColors.selectedColor=new Color(.88f,.76f,.48f);
            resetColors.pressedColor=new Color(.58f,.46f,.25f);
            reset.colors=resetColors;
            reset.GetComponentInChildren<TMP_Text>().color=ink;
            RefreshBindingLabels();
        }
        private void BindingButton(Transform parent,string id,float x,float width)
        {
            var button=Button(parent,"",new Vector2(x,0),new Vector2(width,34),null);
            if(bindings && !bindings.IsReadOnly(id))button.onClick.AddListener(()=>bindings.Begin(id));
            button.name="Bind_"+id;
            var label=button.GetComponentInChildren<TMP_Text>();
            label.enableAutoSizing=true;label.fontSizeMin=14;label.fontSizeMax=18;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            bindingVisuals.Add(new BindingVisual{id=id,button=button,label=label});
        }
        private void RefreshBindingLabels()
        {
            if((CurrentPage!=Page.Help && CurrentPage!=Page.CombatControls)||!bindings)return;
            foreach(var visual in bindingVisuals)
            {
                if(!visual.button||!visual.label)continue;
                string text=bindings.Display(visual.id);
                if(visual.id=="Menu" && text!="Esc")text+=" / Esc";
                if(visual.id=="Forward")text=T("前 · ")+text;
                if(visual.id=="Backward")text=T("后 · ")+text;
                if(visual.id=="Left")text=T("左 · ")+text;
                if(visual.id=="Right")text=T("右 · ")+text;
                bool readOnly=bindings.IsReadOnly(visual.id);
                visual.label.text=text+(readOnly?T("（固定）"):"");
                visual.button.interactable=!readOnly&&!bindings.IsRebinding;
            }
            footer.text=bindings.Status??T("点击可用按键换绑 · 鼠标左右键固定 · Esc 取消");
        }
        private void BuildSettings(Transform p)
        {
            Label(p,T("设置"),new Vector2(0,164),new Vector2(700,48),30,brass);
            var qualityRow=InfoRow(p,"SettingsRow_0",TrackedView.Active?LibraryLanguage.L("VR 画质","VR quality"):T("画质模式"),"",101,56);
            balancedQualityButton=Button(qualityRow.transform,TrackedView.Active?LibraryLanguage.L("流畅","Performance"):T("均衡（F8）"),new Vector2(72,0),new Vector2(190,42),()=>SelectQuality("Balanced"));
            ultraQualityButton=Button(qualityRow.transform,TrackedView.Active?LibraryLanguage.L("清晰","Detail"):T("高画质（F9）"),new Vector2(280,0),new Vector2(190,42),()=>SelectQuality("Ultra"));
            balancedQualityButton.interactable=ultraQualityButton.interactable=TrackedView.Active || qualityOptions!=null;
            RefreshQualitySelection();
            if(TrackedView.Active)
                InfoRow(p,"SettingsRow_1",LibraryLanguage.L("交互","Selection"),LibraryLanguage.L("右手指向 · 右扳机确认","Point right · Right trigger to select"),44,56);
            else BuildMouseSensitivity(p);
            BuildAudioAndLanguage(p);
        }

        void BuildMouseSensitivity(Transform p)
        {
            var sensitivityRow=InfoRow(p,"SettingsRow_1",T("鼠标灵敏度"),"",44,56);
            var value=Label(sensitivityRow.transform,player.MouseSensitivityMultiplier.ToString("F2")+"x",new Vector2(340,0),new Vector2(94,40),20,paper);
            var sliderObject=Panel(sensitivityRow.transform,"MouseSensitivity",new Vector2(105,0),new Vector2(330,42),Color.clear);
            var track=Panel(sliderObject.transform,"Track",Vector2.zero,new Vector2(310,4),new Color(.35f,.30f,.22f));
            track.GetComponent<Image>().raycastTarget=false;
            var fillArea=Panel(sliderObject.transform,"FillArea",Vector2.zero,new Vector2(310,4),Color.clear);
            fillArea.GetComponent<Image>().raycastTarget=false;
            var fill=Panel(fillArea.transform,"Fill",Vector2.zero,Vector2.zero,brass);
            var fillRect=(RectTransform)fill.transform;
            fillRect.anchorMin=Vector2.zero;fillRect.anchorMax=Vector2.one;fillRect.offsetMin=fillRect.offsetMax=Vector2.zero;
            fill.GetComponent<Image>().raycastTarget=false;
            var handleArea=Panel(sliderObject.transform,"HandleArea",Vector2.zero,new Vector2(310,28),Color.clear);
            handleArea.GetComponent<Image>().raycastTarget=false;
            var handle=Panel(handleArea.transform,"Handle",Vector2.zero,new Vector2(12,0),paper);
            var slider=sliderObject.AddComponent<Slider>();
            slider.fillRect=fillRect;slider.handleRect=(RectTransform)handle.transform;slider.targetGraphic=handle.GetComponent<Image>();
            slider.minValue=.25f;slider.maxValue=3f;slider.wholeNumbers=false;slider.SetValueWithoutNotify(player.MouseSensitivityMultiplier);
            slider.onValueChanged.AddListener(v=>{player.SetMouseSensitivityMultiplier(v);ArcaneArchive.Core.WorldMergeSettings.SetSensitivity(v);value.text=player.MouseSensitivityMultiplier.ToString("F2")+"x";});
        }

        void BuildAudioAndLanguage(Transform p)
        {
            var audioRow=InfoRow(p,"SettingsRow_2",T("音量"),"",-13,56);
            var volume=Label(audioRow.transform,ArcaneArchive.Core.WorldMergeSettings.Volume+"%",new Vector2(180,0),new Vector2(140,42),21,paper);
            void AdjustVolume(int step)
            {
                ArcaneArchive.Core.WorldMergeSettings.SetVolume(ArcaneArchive.Core.WorldMergeSettings.Volume+step);
                volume.text=ArcaneArchive.Core.WorldMergeSettings.Volume+"%";
                var clip=Resources.Load<AudioClip>("WorldMerge/Audio/sfx_beep");
                if(clip)AudioSource.PlayClipAtPoint(clip,player.transform.position);
            }
            Button(audioRow.transform,"−",new Vector2(72,0),new Vector2(92,42),()=>AdjustVolume(-10));
            Button(audioRow.transform,"+",new Vector2(285,0),new Vector2(92,42),()=>AdjustVolume(10));
            var languages=InfoRow(p,"LanguageRow",T("语言"),"",-70,56);
            void SetLanguage(bool english)
            {
                ArcaneArchive.Core.LibraryLanguage.SelectEnglish(english);
                ShowPage(Page.Settings);
            }
            var zh=Button(languages.transform,"简体中文",new Vector2(72,0),new Vector2(190,42),()=>SetLanguage(false));
            var en=Button(languages.transform,"English",new Vector2(280,0),new Vector2(190,42),()=>SetLanguage(true));
            SetQualityButtonState(zh,!ArcaneArchive.Core.LibraryLanguage.IsEnglish);
            SetQualityButtonState(en,ArcaneArchive.Core.LibraryLanguage.IsEnglish);
            var hintsRow=InfoRow(p,"BossHintsRow",ArcaneArchive.Core.LibraryLanguage.L("音画与提示","Presentation"),"",-127,56);
            var hintsButton=Button(hintsRow.transform,"",new Vector2(273,0),new Vector2(151,42),null);
            hintsButton.name="BossHintsToggle";
            System.Action refreshHints=()=>{hintsButton.GetComponentInChildren<TMP_Text>().text=ArcaneArchive.Core.BossPresentationSettings.ShowHints?T("提示：开启"):T("提示：关闭");SetQualityButtonState(hintsButton,ArcaneArchive.Core.BossPresentationSettings.ShowHints);};
            hintsButton.onClick.AddListener(()=>{ArcaneArchive.Core.BossPresentationSettings.ShowHints=!ArcaneArchive.Core.BossPresentationSettings.ShowHints;refreshHints();});
            refreshHints();
            Button(hintsRow.transform,ArcaneArchive.Core.LibraryLanguage.L("减少动效","Low motion")+": "+(ArcaneArchive.Core.WorldMergeSettings.ReducedMotion?"✓":"×"),new Vector2(-52,0),new Vector2(148,42),()=>{ArcaneArchive.Core.WorldMergeSettings.SetReducedMotion(!ArcaneArchive.Core.WorldMergeSettings.ReducedMotion);ShowPage(Page.Settings);});
            Button(hintsRow.transform,ArcaneArchive.Core.LibraryLanguage.L("字幕","Subtitles")+": "+(ArcaneArchive.Core.WorldMergeSettings.Subtitles?"✓":"×"),new Vector2(110,0),new Vector2(148,42),()=>{ArcaneArchive.Core.WorldMergeSettings.SetSubtitles(!ArcaneArchive.Core.WorldMergeSettings.Subtitles);ShowPage(Page.Settings);});
            Button(p,ArcaneArchive.Core.LibraryLanguage.L("按键设置","Controls"),new Vector2(0,-188),new Vector2(220,40),()=>ShowPage(Page.Help));
            footer.text=T("设置即时生效并保存 · Boss 战提示也可在暂停时设置");
        }
        private void SelectQuality(string name)
        {
            if(TrackedView.Active)WorldMergeSettings.SetQuality(name);
            else if(qualityOptions)qualityOptions.Select(name);
            else return;
            RefreshQualitySelection();
        }
        private void RefreshQualitySelection()
        {
            displayedQuality=QualitySettings.GetQualityLevel();
            string current=TrackedView.Active ? WorldMergeSettings.DisplayQuality : QualitySettings.names[displayedQuality];
            SetQualityButtonState(balancedQualityButton,current=="Balanced");
            SetQualityButtonState(ultraQualityButton,current=="Ultra");
        }
        private void SetQualityButtonState(Button button,bool selected)
        {
            if(!button)return;
            button.targetGraphic.color=selected?new Color(.43f,.33f,.17f):new Color(.24f,.20f,.14f);
            var text=button.GetComponentInChildren<TMP_Text>();if(text)text.color=selected?new Color(1f,.94f,.76f):paper;
        }
        private GameObject InfoRow(Transform parent,string name,string key,string value,float y,float height,UnityEngine.Events.UnityAction action=null)
        {
            var normal = BookPanelStyle.Toolbar;
            var row = BookPanel(parent,name,new Vector2(0,y),BookPanelSize.Small,new Vector2(820,height-3),normal);
            var background = row.GetComponent<Image>();
            var left = Label(row.transform,key,new Vector2(-270,0),new Vector2(224,height-8),20,paper);
            left.alignment=TextAlignmentOptions.MidlineLeft;
            var right = Label(row.transform,value,new Vector2(166,0),new Vector2(472,height-8),20,new Color(.78f,.74f,.65f));
            right.alignment=TextAlignmentOptions.MidlineRight;
            var events = row.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID=EventTriggerType.PointerEnter };
            enter.callback.AddListener(_=>{background.color=BookPanelStyle.Hover;left.color=brass;right.color=paper;});
            var exit = new EventTrigger.Entry { eventID=EventTriggerType.PointerExit };
            exit.callback.AddListener(_=>{background.color=normal;left.color=paper;right.color=new Color(.78f,.74f,.65f);});
            events.triggers.Add(enter);events.triggers.Add(exit);
            if(action!=null)
            {
                var click = new EventTrigger.Entry { eventID=EventTriggerType.PointerClick };
                click.callback.AddListener(data=>{
                    var pointer=data as PointerEventData;
                    if(pointer!=null && pointer.button==PointerEventData.InputButton.Left)action();
                });
                events.triggers.Add(click);
            }
            return row;
        }

        private void BuildGallery(Transform p)
        {
            Label(p,T("我的馆藏"),new Vector2(0,166),new Vector2(760,44),30,brass);
            Label(p,T("用户导入的资料  ·  当前 0 份"),new Vector2(0,153),new Vector2(760,28),18,new Color(.78f,.74f,.65f));
            InfoRow(p,"CollectionImport",T("导入资料"),T("查看导入流程  >"),90,44,()=>ShowPage(Page.Upload));
            InfoRow(p,"CollectionSearch",T("检索馆藏"),T("标题 / 文件名 / 关键词  >"),46,44,()=>ShowPage(Page.Search));
            var header=BookPanel(p,"CollectionHeader",new Vector2(0,2),BookPanelSize.Small,new Vector2(820,36));
            CollectionColumn(header.transform,T("标题 / 原文件名"),-231,300);
            CollectionColumn(header.transform,T("格式"),-20,100);
            CollectionColumn(header.transform,T("类别"),122,140);
            CollectionColumn(header.transform,T("书架位置"),292,170);
            var rule=Panel(p,"CollectionHeaderRule",new Vector2(0,-16),new Vector2(820,1),new Color(brass.r,brass.g,brass.b,.3f));
            rule.GetComponent<Image>().raycastTarget=false;
            Label(p,T("馆藏为空"),new Vector2(0,-60),new Vector2(760,40),25,paper);
            Label(p,T("成功导入的文件才会出现在这里。"),new Vector2(0,-98),new Vector2(760,32),18,new Color(.78f,.74f,.65f));
            Label(p,T("每份资料对应一本馆藏书籍；场景装饰书不计入馆藏。"),new Vector2(0,-142),new Vector2(820,32),18,new Color(.78f,.74f,.65f));
            footer.text=T("界面预览 · 导入服务待接入 · 当前没有用户资料");
        }
        private void CollectionColumn(Transform parent,string text,float x,float width)
        {
            var label=Label(parent,text,new Vector2(x,0),new Vector2(width,30),18,brass);
            label.alignment=TextAlignmentOptions.MidlineLeft;
        }
        private void BuildBook(Transform p)
        {
            Label(p,selectedBook.title,new Vector2(0,166),new Vector2(800,48),30,brass);
            var cover=Panel(p,"ArchiveTome",new Vector2(-310,-10),new Vector2(190,270),selectedBook.coverColor);
            Panel(cover.transform,"GiltTop",new Vector2(0,123),new Vector2(164,1),brass);
            Panel(cover.transform,"GiltBottom",new Vector2(0,-123),new Vector2(164,1),brass);
            Label(cover.transform,"ARCANE\nARCHIVE",new Vector2(0,67),new Vector2(160,85),22,brass);
            Label(cover.transform,selectedBook.title,new Vector2(0,-43),new Vector2(160,130),26,paper);
            Label(p,selectedBook.category+" · "+selectedBook.fileType,new Vector2(113,95),new Vector2(570,44),25,brass);
            var description=Label(p,selectedBook.summary+T("\n\n关键词：")+selectedBook.keywords,new Vector2(113,-5),new Vector2(570,154),21,paper);
            description.alignment=TextAlignmentOptions.Center;
            Button(p,T("阅读预览"),new Vector2(-35,-151),new Vector2(230,44),()=>ShowPage(Page.Reading));
            Button(p,T("返回书廊"),new Vector2(261,-151),new Vector2(230,44),Resume);
            footer.text=T("演示书籍 · 当前内容为阅读预览");
        }
        private Button GildedExploreButton(Transform parent,Vector2 position,UnityEngine.Events.UnityAction action)
        {
            var go=Panel(parent,"DeepExploreButton",position,new Vector2(210,60),Color.white);
            var button=go.AddComponent<Button>();button.onClick.AddListener(action);
            var colors=button.colors;
            colors.normalColor=new Color(.065f,.022f,.11f);
            colors.highlightedColor=colors.selectedColor=new Color(.24f,.065f,.36f);
            colors.pressedColor=new Color(.035f,.012f,.055f);
            colors.fadeDuration=.16f;button.colors=colors;
            button.targetGraphic.CrossFadeColor(colors.normalColor,0f,true,true);
            var ornament=new GameObject("GildedFiligree",typeof(RectTransform),typeof(CanvasRenderer),typeof(GildedFiligree));
            ornament.transform.SetParent(go.transform,false);
            var rect=(RectTransform)ornament.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var graphic=ornament.GetComponent<GildedFiligree>();graphic.color=new Color(.66f,.30f,1f);graphic.raycastTarget=false;
            Label(go.transform,T("深入探索"),new Vector2(0,1),new Vector2(118,30),21,new Color(.97f,.88f,1f));
            return button;
        }
        private void BuildDeepExplore(Transform p)
        {
            Label(p,T("封印之下"),new Vector2(0,153),new Vector2(800,55),33,brass);
            Label(p,selectedBook.title+T(" · 选择挑战"),new Vector2(0,85),new Vector2(820,45),23,paper);
            Button(p,T("缄默典狱长 · 维纶"),new Vector2(-205,-10),new Vector2(370,60),()=>StartSelectedEncounter(false));
            Label(p,T("封印之书 · 禁忌试炼"),new Vector2(-205,-72),new Vector2(370,55),20,paper);
            if(bookKnight)
            {
                Button(p,T("封印圣骑士"),new Vector2(205,-10),new Vector2(370,60),()=>StartSelectedEncounter(true));
                Label(p,T("守门誓约 · 剑盾挑战"),new Vector2(205,-72),new Vector2(370,55),20,paper);
            }
            Label(p,T("选择对手，进入封印试炼。"),new Vector2(0,-145),new Vector2(820,42),20,new Color(.78f,.66f,.57f));
            footer.text=TrackedView.Active ? LibraryLanguage.L("右次键暂停或返回图书馆","Right secondary to pause or return") : T("进入后可随时按 Esc 暂停或返回图书馆");
        }
        public void StartEncounter()
        {
            StartSelectedEncounter(bookKnight);
        }
        public void StartSelectedEncounter(bool knight)
        {
            if(CurrentPage!=Page.DeepExplore || !selectedBook || !selectedBook.opensTrial)
            {if(footer)footer.text=T("请从大厅封印之书进入试炼");return;}
            if(!Encounter || Encounter.IsActive)return;
            if(knight && !bookKnight)return;
            Encounter.combatFont=knight && bookKnightFont?bookKnightFont:originalCombatFont;
            if(!(knight?Encounter.BeginKnight(bookKnight):Encounter.Begin()))footer.text=T("封印厅暂不可用，请检查战斗资源");
        }
        private void BuildBattleResult(Transform p)
        {
            if(Campaign && Campaign.Active){BuildCampaignResult(p);return;}
            bool won=Encounter && Encounter.CurrentState==ArcaneArchive.Core.BossEncounter.State.Won;
            Label(p,Encounter?Encounter.ResultTitle:T("试炼结束"),new Vector2(0,110),new Vector2(800,65),36,brass);
            Label(p,Encounter?T(Encounter.ResultDescription):"",new Vector2(0,15),new Vector2(820,100),23,paper);
            Button(p,T("再次挑战"),new Vector2(-175,-110),new Vector2(270,48),()=>Encounter.Retry());
            Button(p,T("返回图书馆"),new Vector2(175,-110),new Vector2(270,48),()=>Encounter.ReturnToLibrary());
            footer.text="I AM A MONSTER";
        }
        void TrackedGuide(Transform p)
        {
            string[] rows = {
                LibraryLanguage.L("左摇杆移动或按下突进 · 右摇杆转向 · 左次键跳跃","Left stick to move or click to dash · Right to turn · Left secondary to jump"),
                LibraryLanguage.L("右手指向 · 射线变金后扣右扳机交互","Point with your right hand · Press right trigger when the ray turns gold"),
                LibraryLanguage.L("左主键打开背包 · 右主键将面板移回正前方","Left primary for bag · Right primary to centre panel"),
                LibraryLanguage.L("左扳机挥剑 · 右握把格挡或弹反","Left trigger to strike · Right grip to guard or parry"),
                LibraryLanguage.L("按住左握把，右摇杆上、右、下、左施放技能 1 至 4","Hold left grip and flick right stick up, right, down or left for skills 1–4"),
                LibraryLanguage.L("技能只需冷却 · 普攻、突进和防御消耗体力","Skills use cooldowns · Strikes, dashes and guards cost stamina")
            };
            for(int i=0;i<rows.Length;i++) Label(p, rows[i], new Vector2(0,98-i*45), new Vector2(838,42),19,paper);
            footer.text=LibraryLanguage.L("右次键返回","Right secondary to go back");
        }

        private void BuildCombatControls(Transform p)
        {
            if(bindings!=player.Bindings)
            {
                if(bindings)bindings.Changed-=RefreshBindingLabels;
                bindings=player.Bindings;if(bindings)bindings.Changed+=RefreshBindingLabels;
            }
            bindingVisuals.Clear();
            Label(p,T("战斗按键"),new Vector2(0,155),new Vector2(800,50),30,brass);
            if(TrackedView.Active) { TrackedGuide(p); return; }
            var fire=InfoRow(p,"AttackBinding",T("剑术连斩"),"",90,52);BindingButton(fire.transform,"Attack",280,220);
            var absorb=InfoRow(p,"AbsorbBinding",T("举盾 / 弹反 / 吞印"),"",38,52);BindingButton(absorb.transform,"Absorb",280,220);
            Label(p,T("1 破誓重斩   2 缄眼盾击   3 踏影突刺   4 回旋封印\n左键三段连斩；右键举盾瞬间可弹反近战，按住格挡。\n技能只需冷却。普攻、突进和防御消耗体力。I 查看属性。\n激光横移，环波跳跃，裂地侧移；冲撞锁线后侧闪。"),new Vector2(0,-90),new Vector2(850,150),18,paper);
            RefreshBindingLabels();
        }
        private void BuildReading(Transform p)
        {
            Label(p,selectedBook.title+T(" · 阅读预览"),new Vector2(0,170),new Vector2(800,44),27,brass);
            var surface=BookPanel(p,"ReadingPaper",new Vector2(0,-10),BookPanelSize.Medium,new Vector2(850,292),paper);
            var scroll=surface.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.scrollSensitivity=24f;scroll.movementType=ScrollRect.MovementType.Clamped;
            surface.AddComponent<RectMask2D>();scroll.viewport=(RectTransform)surface.transform;
            var text=Label(surface.transform,selectedBook.previewText,Vector2.zero,new Vector2(780,700),23,new Color(.17f,.14f,.11f));
            text.alignment=TextAlignmentOptions.TopLeft;text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;text.raycastTarget=true;
            var tr=(RectTransform)text.transform;tr.anchorMin=tr.anchorMax=new Vector2(.5f,1);tr.pivot=new Vector2(.5f,1);tr.anchoredPosition=new Vector2(0,-18);
            tr.sizeDelta=new Vector2(780,Mathf.Max(292,text.GetPreferredValues(selectedBook.previewText,780,Mathf.Infinity).y+36));
            scroll.content=tr;scroll.verticalNormalizedPosition=1;
            footer.text=TrackedView.Active ? LibraryLanguage.L("右摇杆滚动 · 右次键返回","Right stick to scroll · Right secondary to return") : T("示例排版 · 滚轮阅读 · Esc 返回馆藏卡片");
        }
        private void BuildUpload(Transform p)
        {
            Label(p,T("导入资料 · 流程预览"),new Vector2(0,166),new Vector2(760,44),30,brass);
            InfoRow(p,"ImportStep_0",T("01  选择文件"),T("选择本地资料"),104,48);
            InfoRow(p,"ImportStep_1",T("02  整理信息"),T("确认标题、类别与关键词"),56,48);
            InfoRow(p,"ImportStep_2",T("03  确认归档"),T("保存文件与元数据，分配书架位置"),8,48);
            Label(p,T("TXT / Markdown：馆内阅读  ·  图片：馆内预览"),new Vector2(0,-43),new Vector2(820,30),18,paper);
            Label(p,T("PDF / Word / PPT：保存文件信息，使用系统程序打开"),new Vector2(0,-77),new Vector2(820,30),18,paper);
            Button(p,T("选择文件 · 待接入"),new Vector2(0,-136),new Vector2(300,44),null).interactable=false;
            footer.text=T("尚未接入文件选择、复制或元数据保存");
        }
        private void BuildSearch(Transform p)
        {
            Label(p,T("检索馆藏 · 界面预览"),new Vector2(0,166),new Vector2(760,44),30,brass);
            InfoRow(p,"SearchScope",T("检索范围"),T("已成功导入的用户资料"),108,48);
            InfoRow(p,"SearchFields",T("检索字段"),T("标题 / 原文件名 / 关键词"),60,48);
            InfoRow(p,"SearchRule",T("匹配方式"),T("不区分大小写的模糊匹配"),12,48);
            Label(p,T("当前馆藏为空"),new Vector2(0,-55),new Vector2(760,40),25,paper);
            Label(p,T("先导入资料，再搜索并定位对应的书籍与书架。"),new Vector2(0,-101),new Vector2(820,40),18,new Color(.78f,.74f,.65f));
            footer.text=T("界面预览 · 检索与场景高亮待接入");
        }
        private void BuildExit(Transform p)
        {
            Label(p,T("离开魔法图书馆？"),new Vector2(0,90),new Vector2(760,60),32,paper);
            Label(p,T("确认后关闭运行中的应用。"),new Vector2(0,22),new Vector2(760,42),20,paper);
            Button(p,T("继续探索"),new Vector2(-155,-85),new Vector2(250,48),Resume);
            Button(p,T("确认退出"),new Vector2(155,-85),new Vector2(250,48),()=>{
#if UNITY_EDITOR
                footer.text=T("编辑器中不退出；请使用顶部 Play 按钮停止运行");
#else
                Application.Quit();
#endif
            });
        }
        private GameObject BookPanel(Transform parent, string name, Vector2 position, BookPanelSize preset,
            Vector2? size = null, Color? surface = null)
        {
            var panel = Panel(parent, name, position, size ?? BookPanelStyle.DefaultSize(preset), surface ?? BookPanelStyle.Surface);
            BookPanelStyle.Attach(panel.transform, preset);
            return panel;
        }

        private GameObject Panel(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            go.GetComponent<Image>().color=color;return go;
        }
        private TMP_Text Label(Transform parent,string message,Vector2 pos,Vector2 size,int fontSize,Color color)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            var text=go.GetComponent<TextMeshProUGUI>();text.font=bookKnight && bookKnightFont?bookKnightFont:Encounter && Encounter.KnightMode && Encounter.combatFont?Encounter.combatFont:font;text.text=message;text.fontSize=Mathf.Max(fontSize,18);text.color=color;
            text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.richText=false;
            text.textWrappingMode=TextWrappingModes.Normal;text.extraPadding=true;
            if (ArcaneArchive.Core.LibraryLanguage.IsEnglish)
            {
                text.enableAutoSizing=true;
                text.fontSizeMin=13;
                text.fontSizeMax=text.fontSize;
            }
            return text;
        }
        private Button Button(Transform parent,string title,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action)
            => BookButton(parent, title, pos, size, action, false, false);
        private void OnDisable()
        {
            if(player && player.Bindings)player.Bindings.Cancel();
            if(overlay)overlay.SetActive(false);
            if(canvasObject)canvasObject.SetActive(false);
            if(player&&IsOpen){player.SetGameplayInputEnabled(true);player.SetCursorLocked(false);}
            if(viewmodel&&IsOpen)viewmodel.SetActive(viewWasActive);
            CurrentPage=Page.Explore;
        }
        private void OnEnable()
        {
            if(canvasObject)canvasObject.SetActive(true);
            HidePrompt();
        }
        private void OnDestroy()
        {
            if(bindings)bindings.Changed-=RefreshBindingLabels;
            if(canvasObject)Destroy(canvasObject);
        }
    }
}

