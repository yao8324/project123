using static ArcaneArchive.Core.RiftText;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using ArcaneArchive.UI;
using ArcaneArchive.Player;
using ArcaneArchive.Visuals;

namespace ArcaneArchive.Core
{
    [DisallowMultipleComponent]
    public sealed class BookCampaign : MonoBehaviour
    {
        enum StoryStep { Briefing, Prologue, Archive, Manual, Aftermath, Ending, Report, ArenaReveal, RelayComic }

        float CinematicDuration => step == StoryStep.Ending ? 7f : step == StoryStep.Prologue ? 6f : 2.2f;
        public CampaignDefinition definition;
        public int ChapterIndex { get; private set; } = -1;
        public int Victories { get; private set; }
        public bool Complete { get; private set; }
        public bool ShowingStory { get; private set; }
        public string StoryTitle { get; private set; }
        public string StoryText { get; private set; }
        public string Error { get; private set; }
        public CampaignDefinition.ComicPanel[] StoryPanels { get; private set; }
        public bool FilingArchive { get; private set; }
        public bool ArchiveWardUnlocked { get; private set; }
        public bool PlayingElainePrologue => false;
        internal bool AwardWardInCurrentChapter => Sequential && ChapterIndex==1 && ArchiveWardUnlocked;
        internal void FinishElainePrologue() => ReturnToBook();
        internal bool UnlockArchiveWard()
        {
            if(!FilingArchive || ArchiveWardUnlocked)return false;
            ArchiveWardUnlocked=true;
            if(mainLine) SaveCheckpoint(StoryCheckpoint.FilingMemory,true);
            return true;
        }
        internal bool AdvanceAfterArchive()
        {
            if(!FilingArchive || !ArchiveWardUnlocked)return false;
            FilingArchive=false;
            menu.ResetForbiddenArchiveVisit();
            return BeginField(false, true);
        }

        public bool Sequential { get; private set; }
        public bool Active => ChapterIndex >= 0 && !Complete;
        public CampaignDefinition.Chapter Chapter =>
            definition && ChapterIndex >= 0 && ChapterIndex < definition.chapters.Length
                ? definition.chapters[ChapterIndex] : null;
        public bool CinematicPlaying { get; private set; }
        public float CinematicProgress => CinematicPlaying
            ? Mathf.Clamp01(cinematicElapsed / CinematicDuration) : 1;
        private string ReadableReportPath => LibraryDataPaths.ReadPath(mainLine ? reportPath : StorySlots.SelectedReportPath);
        public bool HasReport => !string.IsNullOrEmpty(reportPath) && File.Exists(ReadableReportPath);
        public string ContinueLabel => step switch
        {
            StoryStep.Prologue => T("进入守望塔大厅"),
            StoryStep.Archive => T("查阅维护手册"),
            StoryStep.Manual => LibraryLanguage.L("前往井底", "Enter the Well"),
            StoryStep.RelayComic => ChapterIndex == definition.chapters.Length - 1 ? T("完成核心封印") : T("前往下一处裂隙"),
            StoryStep.Ending => mainLine ? LibraryLanguage.L("迎接天亮", "Welcome the Dawn") : T("回到书页"),
            StoryStep.Report => T("回到书页"),
            StoryStep.Aftermath when Sequential && ChapterIndex == 0 && !ArchiveWardUnlocked =>
                LibraryLanguage.L("领取现场记录","Collect the field record"),
            StoryStep.Aftermath when Sequential && !string.IsNullOrEmpty(Chapter.repairTask) => T("返回大厅修复"),
            _ => T("继续")
        };
        public bool ReturnsToBook => step == StoryStep.Ending || step == StoryStep.Report;
        internal bool UsesPagedComic => true;
        public bool CanInvestigateHall => mainLine && ShowingStory && step == StoryStep.Manual;

        public bool FieldActive => fieldStation;
        public Vector3 FieldTarget => fieldStation ? fieldStation.transform.position : transform.position;
        public bool FieldStationReachable => CanReachFieldStation();
        public string FieldObjective => findingManual ? (investigatingHall ? LibraryLanguage.L("调查大厅，准备好后返回档案台", "Explore the hall, then return to the archive desk") : LibraryLanguage.L("查看档案台上的手册","Inspect the manual on the desk")) : seekingWell ? LibraryLanguage.L("调查井口","Inspect the well") : T(Chapter?.repairTask);
        public string FieldDetail => findingManual ? T("沿大厅进入，找到发光档案台旁的修复领队。") : T(Chapter?.repairDetail);

        BossEncounter encounter;
        FirstPersonController player;
        CampaignFieldStation fieldStation;
        WorldMergePurifier purifier;
        InputAction fieldInteract;
        float interactionUntil=-1;
        int stationOpenedFrame;
        Vector3 StationFocus => FieldTarget+Vector3.up*(seekingWell?.32f:findingManual?.85f:1.12f);
        bool findingManual, seekingWell;
        public string StationName => seekingWell ? LibraryLanguage.L("井口", "Well") :
            findingManual ? LibraryLanguage.L("维护手册", "Manual") : LibraryLanguage.L("中继站", "Relay");
        bool investigatingHall;
        RecoveryMenu menu;
        StoryStep step;
        int lastActionFrame = -1;
        float cinematicElapsed;
        Transform cinematicCamera;
        SealRepairCinematic seal;
        Camera sealProjector;
        internal RenderTexture SealScreen { get; private set; }

        void StartSealProjection()
        {
            // Isolate the travelling shot from the tracked eye. Only the cinema screen moves.
            SealScreen=new RenderTexture(1280,720,24){ name="Seal projection" };
            sealProjector=new GameObject("Seal projector",typeof(Camera)).GetComponent<Camera>();
            sealProjector.GetUniversalAdditionalCameraData().allowXRRendering=false;
            sealProjector.targetTexture=SealScreen;
            sealProjector.depth=-10;
            sealProjector.nearClipPlane=.1f;
            sealProjector.farClipPlane=30;
            sealProjector.clearFlags=CameraClearFlags.SolidColor;
            sealProjector.backgroundColor=new Color(.045f,.05f,.084f);
            seal.SampleCamera(0,sealProjector);
        }
        Quaternion cameraRotation;
        float cameraFov;
        bool cinematicImpactPlayed;
        Vector3 cameraPosition, shotPosition, shotTarget;
        string reportPath;

        void Awake()
        {
            encounter = GetComponent<BossEncounter>();
            player = GetComponent<FirstPersonController>();
            menu = GetComponent<RecoveryMenu>();
            reportPath = Path.Combine(StorySlots.RunRoot, "Riftwatch", "seal-repair-report.txt");
        }

        void Start()
        {
            if (!definition || !definition.book) return;
            bool entranceReady = menu.TryReturnToCampaignEntrance();
            // Main-line handoff: consume the one-shot arrival before the cover can show, and fall back to the cover if it fails.
            if (MemoryLibraryFlow.ConsumeMainStoryArrival() && entranceReady && ResumeMainStory())
                return;
            menu.ShowBook(definition.book);
        }

        private bool ResumeMainStory()
        {
            var saved = StorySlots.Running;
            if (saved == null) return StartChapter(0, true, true);
            if (saved.checkpoint == StoryCheckpoint.Opening || saved.checkpoint == StoryCheckpoint.Prologue)
                return StartChapter(0, true, true);
            if (saved.checkpoint == StoryCheckpoint.Complete) return false;
            mainLine = Sequential = true;
            ChapterIndex = saved.chapter;
            ArchiveWardUnlocked = saved.ward;
            Victories = ChapterIndex;
            if (saved.checkpoint == StoryCheckpoint.Aftermath || saved.checkpoint == StoryCheckpoint.FilingMemory ||
                saved.checkpoint == StoryCheckpoint.Relay || saved.checkpoint == StoryCheckpoint.RelayStory || saved.checkpoint == StoryCheckpoint.Ending)
                Victories++;
            switch (saved.checkpoint)
            {
                case StoryCheckpoint.Well: return BeginField(false, false, true);
                case StoryCheckpoint.Hall: return BeginField(true);
                case StoryCheckpoint.Archive: Show(definition.archiveTitle, definition.archiveIntro, StoryStep.Archive); break;
                case StoryCheckpoint.Manual: Show(definition.manualTitle, definition.manual, StoryStep.Manual); break;
                case StoryCheckpoint.Briefing: ShowBriefing(); break;
                case StoryCheckpoint.Aftermath: Show(T(Chapter.title) + T(" · 战后"), Chapter.aftermath, StoryStep.Aftermath); break;
                case StoryCheckpoint.FilingMemory:
                    if (saved.ward) return BeginField(false);
                    FilingArchive = true;
                    menu.BeginArchiveExploration();
                    break;
                case StoryCheckpoint.Relay: return BeginField(false);
                case StoryCheckpoint.RelayStory: Show(Chapter.relayComicTitle, Chapter.repairDetail, StoryStep.RelayComic); break;
                case StoryCheckpoint.Ending:
                    Complete = true;
                    Show(definition.endingTitle, definition.ending, StoryStep.Ending);
                    break;
                default: return false;
            }
            return true;
        }

        void Update()
        {
            if (!fieldStation || menu.IsOpen || !player.Bindings) { interactionUntil=-1; return; }
            if (WorldMergePurifier.BlocksGameMenu) { interactionUntil=-1; menu.HideFieldObjective(); return; }
            if (TrackedView.Active) TrackedView.Sample(encounter.View);
            if (!player.Bindings.SuppressInputThisFrame && player.Bindings.InteractPressed) QueueStationUse();
            bool reachable = CanReachFieldStation();
            bool targetingMemory = !reachable && purifier && purifier.HasMemoryAim;
            // A press spent on a memory must not trigger a relay during its approach grace period.
            if (targetingMemory) interactionUntil = -1;
            fieldStation.SetReady(reachable);
            if (TrackedView.Active)
                TrackedAimGuide.Station(encounter.View,transform,fieldStation.transform,StationFocus,reachable);
            if (reachable && Time.unscaledTime<=interactionUntil)
            {
                interactionUntil=-1;
                TryUseFieldStation();
                return;
            }
            string key=player.Bindings.Display("Interact");
            string action=seekingWell ? LibraryLanguage.L("进入井底","Enter the well") : findingManual?T("查阅维护手册"):T(Chapter.repairTask);
            float distance=Vector2.Distance(new Vector2(transform.position.x,transform.position.z),
                new Vector2(FieldTarget.x,FieldTarget.z));
            string hint=reachable?(TrackedView.Active ? key+"  ·  " : T("按 ")+key+"  ")+action:
                distance<=StationReach ? LibraryLanguage.L("对准亮起的目标，移到无遮挡处","Aim at the marker from a clear position") :
                Mathf.CeilToInt(distance)+T(" 米");
            menu.ShowFieldObjective(FieldObjective, seekingWell || findingManual ? "" : FieldDetail, targetingMemory ? "" : hint);
        }

        void OnFieldInteract(InputAction.CallbackContext context)
        {
            if(!player.Bindings.SuppressInputThisFrame)QueueStationUse();
        }

        // Sample input and proximity in the same frame, with a short grace period when walking up.
        void QueueStationUse()
        {
            if(Time.frameCount<=stationOpenedFrame || menu.IsOpen || !player.GameplayInputEnabled ||
               WorldMergePurifier.BlocksGameMenu)return;
            interactionUntil=Time.unscaledTime+.24f;
        }

        float StationReach => findingManual || seekingWell ? 2.1f : 2.55f;

        bool CanReachFieldStation()
        {
            if(!fieldStation || !player.Bindings || !player.GameplayInputEnabled || menu.IsOpen)
                return false;
            if (!purifier) purifier = GetComponent<WorldMergePurifier>();
            Vector3 displacement=transform.position-FieldTarget;
            if(!encounter.View || Mathf.Abs(displacement.y)>=.9f ||
               displacement.x*displacement.x+displacement.z*displacement.z>StationReach*StationReach) return false;
            var eye=encounter.View.transform;
            var ray = TrackedView.Active ? TrackedView.Sample(encounter.View).Pointer : new Ray(eye.position, eye.forward);
            Vector3 focus = StationFocus;
            if (TrackedView.Active ? !TrackedAimGuide.AimedAtStation(ray, focus)
                : Vector3.Angle(ray.direction, focus - ray.origin) > (seekingWell ? 68f : 45f)) return false;
            if (purifier && purifier.MemoryCloserThan(ray, focus)) return false;
            return ArcaneArchive.Interaction.InteractionSight.IsClear(player.transform, eye.position, focus, fieldStation.transform)
                && (!TrackedView.Active || ArcaneArchive.Interaction.InteractionSight.IsClear(
                    player.transform, ray.origin, focus, fieldStation.transform));
        }

        bool BeginField(bool archive, bool keepPosition = false, bool well = false)
        {
            if (!keepPosition && !menu.TryReturnToCampaignEntrance())
            {
                Error = T("大厅入口暂不可用，请从书页重试。");
                Show(StoryTitle, Error, step);
                return false;
            }
            ClearField();
            findingManual=archive;
            seekingWell=well;
            if (mainLine) SaveCheckpoint(well ? StoryCheckpoint.Well : archive ? StoryCheckpoint.Hall : StoryCheckpoint.Relay,ArchiveWardUnlocked);
            Vector2 offset=archive ? new Vector2(0,-4.05f) : Chapter.relayOffset;
            var target=menu.CampaignEntrance+new Vector3(offset.x,0,offset.y);
            if (Physics.Raycast(target+Vector3.up*.7f,Vector3.down,out var floor,1.4f,~0,QueryTriggerInteraction.Ignore))
                target.y=floor.point.y+.02f;
            var station=new GameObject(archive?"Watchkeeper reading station":"Seal repair relay");
            station.transform.position=target;
            fieldStation=station.AddComponent<CampaignFieldStation>();
            fieldStation.Initialize(definition.sealStone,archive,well);
            if (Sequential && !well)
            {
                Vector3 direction = Vector3.ProjectOnPlane(menu.CampaignEntrance - target, Vector3.up);
                fieldStation.PlaceCharacter("Repair foreman", definition.repairForeman, direction, -.86f, true);
                if (!archive && ChapterIndex == definition.chapters.Length - 1)
                    fieldStation.PlaceCharacter("Librarian", definition.librarian, direction, .91f, false);
            }
            stationOpenedFrame=Time.frameCount;
            fieldInteract=player.Bindings.InteractAction;
            fieldInteract.performed+=OnFieldInteract;
            ShowingStory=false;
            menu.Resume();
            return true;
        }

        public bool TryUseFieldStation()
        {
            if (!CanReachFieldStation()) return false;
            if(mainLine && !StorySlots.Flush()) { Error=StorySlots.SaveFailureMessage; menu.ShowCheckpointFailure(); return false; }
            if (seekingWell)
            {
                ClearField();
                seekingWell = false;
                ShowBriefing(true);
                return true;
            }
            bool archive=findingManual;
            if(!archive && mainLine && !WorldMergeProgress.IsNodeSatisfied("repair"+(ChapterIndex+1))
                && !WorldMergeProgress.MarkRepair(ChapterIndex))
            {
                var purifier=GetComponent<WorldMergePurifier>();
                if(purifier) purifier.ShowStoryToast(LibraryLanguage.L("\u4fdd\u5b58\u5931\u8d25\uff0c\u8bf7\u91cd\u8bd5", "Save failed. Try again."));
                return false;
            }
            ClearField();
            if (archive)
            {
                if (investigatingHall) { investigatingHall = false; Show(definition.manualTitle, definition.manual, StoryStep.Manual); }
                else Show(definition.archiveTitle,definition.archiveIntro,StoryStep.Archive);
            }
            else
            {
                if (Chapter.relayComic != null && Chapter.relayComic.Length > 0)
                    Show(Chapter.relayComicTitle, Chapter.repairDetail, StoryStep.RelayComic);
                else
                    AdvanceChapter();
            }
            return true;
        }

        void ClearField()
        {
            interactionUntil=-1;
            if(fieldInteract!=null)
            {
                fieldInteract.performed-=OnFieldInteract;
                fieldInteract=null;
            }
            if (fieldStation)
            {
                fieldStation.gameObject.SetActive(false);
                Destroy(fieldStation.gameObject);
                fieldStation=null;
            }
            if(menu) menu.HideFieldObjective();
        }

        void AdvanceChapter()
        {
            if (ChapterIndex == definition.chapters.Length - 1)
            {
                Complete=true;
                Show(definition.endingTitle,definition.ending,StoryStep.Ending,true);
            }
            else
            {
                ChapterIndex++;
                ShowBriefing();
            }
        }

        public void SkipCurrentCinematic()
        {
            if(CinematicPlaying)cinematicElapsed=CinematicDuration;
        }

        void LateUpdate()
        {
            if (!CinematicPlaying || menu.CurrentPage!=RecoveryMenu.Page.CampaignStory) return;
            cinematicElapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            float progress = CinematicProgress;
            if (progress >= 1)
            {
                StopCinematic();
                if (step == StoryStep.ArenaReveal)
                {
                    ShowingStory = false;
                    menu.Resume();
                }
                else
                    menu.ShowPage(RecoveryMenu.Page.CampaignStory);
                return;
            }
            if (seal)
            {
                seal.Sample(progress);
                if(sealProjector)seal.SampleCamera(progress,sealProjector);
                else if(!TrackedView.Active)seal.SampleCamera(progress,encounter.View);
                float impactTime=step==StoryStep.Prologue?.46f:.84f;
                if(!cinematicImpactPlayed && progress>=impactTime)
                {
                    cinematicImpactPlayed=true;
                    if(encounter.Definition)encounter.PlaySound(encounter.Definition.impactSound,.57f);
                }
                return;
            }
            if (cinematicCamera && !TrackedView.Active)
            {
                float glide = Mathf.SmoothStep(-.8f, .8f, progress);
                float tremor = step == StoryStep.Prologue
                    ? Mathf.Sin(progress * 72f) * Mathf.Sin(progress * Mathf.PI) : 0;
                var position = shotPosition + new Vector3(glide, tremor * .05f, 0);
                var rotation = Quaternion.LookRotation(shotTarget - position) * Quaternion.Euler(0, 0, tremor);
                cinematicCamera.SetPositionAndRotation(position, rotation);
            }
        }

        void OnDisable()
        {
            StopCinematic();
            ClearField();
        }

        public bool StartChapter(int index, bool sequential) => StartChapter(index, sequential, false);

        bool StartChapter(int index, bool sequential, bool fromMainStory)
        {
            if (!definition || definition.chapters == null || index < 0 || index >= definition.chapters.Length ||
                ShowingStory || FieldActive || encounter.IsActive) return false;
            menu.ResetForbiddenArchiveVisit();
            FilingArchive=false;
            ArchiveWardUnlocked=false;
            ChapterIndex = index;
            Sequential = sequential;
            mainLine = sequential && fromMainStory;
            Victories = 0;
            Complete = false;
            Error = null;

            if (index == 0 && sequential && !string.IsNullOrEmpty(definition.prologue))
                Show(definition.prologueTitle, definition.prologue, StoryStep.Prologue, true);
            else
                ShowBriefing();
            return true;
        }

        void Show(string title, string text, StoryStep nextStep, bool cinematic = false)
        {
            StopCinematic();
            StoryTitle = T(title);
            StoryText = T(text);
            StoryPanels=nextStep switch
            {
                StoryStep.Prologue => definition.prologueComic,
                StoryStep.Archive => definition.archiveComic,
                StoryStep.Manual => definition.manualComic,
                StoryStep.Briefing => Chapter?.introductionComic,
                StoryStep.Aftermath => Chapter?.aftermathComic,
                StoryStep.RelayComic => Chapter?.relayComic,
                StoryStep.Ending => definition.endingComic,
                _ => null
            };
            if (mainLine && nextStep == StoryStep.RelayComic && ChapterIndex == definition.chapters.Length - 1 && WorldMergeProgress.PurifiedShelfCount < 3 && StoryPanels != null)
                StoryPanels = System.Array.FindAll(StoryPanels, panel => !panel.caption.Contains("小时候我拿它压纸桥"));
            step = nextStep;
            if (mainLine)
            {
                StoryCheckpoint? checkpoint = nextStep switch
                {
                    StoryStep.Prologue => StoryCheckpoint.Prologue,
                    StoryStep.Archive => StoryCheckpoint.Archive,
                    StoryStep.Manual => StoryCheckpoint.Manual,
                    StoryStep.Briefing => StoryCheckpoint.Briefing,
                    StoryStep.Aftermath => StoryCheckpoint.Aftermath,
                    StoryStep.RelayComic => StoryCheckpoint.RelayStory,
                    StoryStep.Ending => StoryCheckpoint.Ending,
                    _ => null
                };
                if (checkpoint.HasValue) SaveCheckpoint(checkpoint.Value,ArchiveWardUnlocked);
            }
            ShowingStory = true;
            if (cinematic && encounter.View)
            {
                cinematicCamera = encounter.View.transform;
                cameraPosition = cinematicCamera.localPosition;
                cameraRotation = cinematicCamera.localRotation;
                cameraFov=encounter.View.fieldOfView;
                cinematicImpactPlayed=false;
                if (step == StoryStep.ArenaReveal)
                {
                    var boss = encounter.Arena.boss;
                    shotTarget = boss.position + Vector3.up * 1.6f;
                    shotPosition = Vector3.MoveTowards(boss.position, cinematicCamera.position, 7.5f) + Vector3.up * 1.4f;
                }
                else
                {
                    // Frame the archive's central aisle from the safe return side of the scene.
                    shotPosition = new Vector3(0, 2.45f, 7.8f);
                    shotTarget = new Vector3(0, 2.6f, -6f);
                    if (step == StoryStep.Prologue || step == StoryStep.Ending)
                    {
                        var staging = new GameObject("Seal cinematic");
                        staging.transform.position=new Vector3(0,-104f,0);
                        staging.transform.localScale=Vector3.one*3.2f;
                        seal=staging.AddComponent<SealRepairCinematic>();
                        seal.Initialize(step==StoryStep.Ending,definition.sealStone);
                        if(TrackedView.Active)StartSealProjection();
                        else seal.SampleCamera(0,encounter.View);
                    }
                }
                cinematicElapsed = 0;
                CinematicPlaying = true;
            }
            menu.ShowPage(RecoveryMenu.Page.CampaignStory);
        }

        void StopCinematic()
        {
            if(cinematicCamera && !TrackedView.Active)
            {
                cinematicCamera.SetLocalPositionAndRotation(cameraPosition,cameraRotation);
                encounter.View.fieldOfView=cameraFov;
            }
            cinematicCamera = null;
            if (seal)
            {
                if(sealProjector)
                {
                    sealProjector.enabled=false;
                    sealProjector.targetTexture=null;
                    Destroy(sealProjector.gameObject);
                    sealProjector=null;
                }
                if(SealScreen) { SealScreen.Release(); Destroy(SealScreen); SealScreen=null; }
                seal.gameObject.SetActive(false);
                Destroy(seal.gameObject);
                seal = null;
            }
            CinematicPlaying = false;
        }

        void SaveCheckpoint(StoryCheckpoint checkpoint,bool ward)
        {
            if(StorySlots.TryRecord(checkpoint,ChapterIndex,ward))return;
            Error=StorySlots.SaveFailureMessage;
            menu.ShowCheckpointFailure();
            var purifier=GetComponent<WorldMergePurifier>();
            if(purifier)purifier.ShowStoryToast(Error);
        }

        void ShowBriefing(bool cinematic = false) =>
            Show(Chapter.title, Chapter.introduction, StoryStep.Briefing, cinematic);

        public void InvestigateHall()
        {
            if (!CanInvestigateHall) return;
            investigatingHall = true;
            if (BeginField(true, true)) SaveCheckpoint(StoryCheckpoint.Manual,ArchiveWardUnlocked);
        }

        public bool ContinueStory()
        {
            if (!ShowingStory || CinematicPlaying || lastActionFrame == Time.frameCount) return false;
            if(mainLine && !StorySlots.Flush()) { Error=StorySlots.SaveFailureMessage; menu.ShowCheckpointFailure(); return false; }
            lastActionFrame = Time.frameCount;
            switch (step)
            {
                case StoryStep.Prologue:
                    return BeginField(true);
                case StoryStep.Archive:
                    Show(definition.manualTitle, definition.manual, StoryStep.Manual);
                    return true;
                case StoryStep.Manual:
                    if (mainLine) return BeginField(false, true, true);
                    ShowBriefing(true);
                    return true;
                case StoryStep.RelayComic:
                    if (mainLine && ChapterIndex == definition.chapters.Length - 1)
                    {
                        menu.StopStoryAudio();
                        CoreSealSequence.Open(AdvanceChapter);
                        return true;
                    }
                    AdvanceChapter();
                    return true;
                case StoryStep.Ending:
                case StoryStep.Report:
                    CompleteEnding();
                    return true;
                case StoryStep.Aftermath:
                    if(Sequential && ChapterIndex==0 && !ArchiveWardUnlocked)
                    {
                        ShowingStory=false;
                        FilingArchive=true;
                        if (mainLine) SaveCheckpoint(StoryCheckpoint.FilingMemory,ArchiveWardUnlocked);
                        menu.BeginArchiveExploration();
                        return true;
                    }
                    if (!Sequential)
                        ReturnToBook();
                    else if (!string.IsNullOrEmpty(Chapter.repairTask))
                        return BeginField(false);
                    else
                        AdvanceChapter();
                    return true;
            }

            ShowingStory = false;
            bool began;
            if (!string.IsNullOrEmpty(Chapter.externalScene))
                began = SoulbinderCampaignBridge.Enter(this, Chapter.externalScene);
            else if (Chapter.knight)
                began = encounter.BeginKnight(Chapter.knight);
            else
            {
                encounter.definition = Chapter.combat;
                encounter.arenaPrefab = Chapter.arena;
                began = encounter.Begin();
            }
            if (began && Sequential && Chapter.knight)
                Show(T("裂隙化身现身"), "", StoryStep.ArenaReveal, true);
            if (!began)
            {
                Error = T("本关资源暂不可用，请返回书页重试。");
                Show(Chapter.title, Error, StoryStep.Briefing);
            }
            return began;
        }

        internal void FinishExternalChapter(bool won)
        {
            if (!Active || ShowingStory) return;
            if (!won)
            {
                if (MainLineRun) { MemoryLibraryFlow.ReturnToMenu(); return; }
                ReturnToBook();
                return;
            }
            ShowAftermath();
        }

        internal void ExternalSceneFailed(string message)
        {
            Error = T("关卡未能载入，请返回书页重试。");
            Show(Chapter.title, Error, StoryStep.Briefing);
            Debug.LogError("Chapter load failed: " + message);
        }

        public bool AdvanceAfterVictory()
        {
            if (!Active || ShowingStory || FieldActive || encounter.DefeatPlaying || encounter.CurrentState != BossEncounter.State.Won) return false;
            if (!encounter.ReturnToLibrary()) return false;
            ShowAftermath();
            return true;
        }

        void ShowAftermath()
        {
            Victories++;
            Show(T(Chapter.title) + T(" · 战后"), Chapter.aftermath, StoryStep.Aftermath);
        }

        void SaveReport()
        {
            if (string.IsNullOrEmpty(definition.report)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath, definition.report);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Error = T("修复报告未能保存到本机。");
                Debug.LogWarning(Error + " " + error.Message);
            }
        }

        public void OpenSharedArchive()
        {
            string configured = Environment.GetEnvironmentVariable("RIFTWATCH_ARCHIVE_URL");
            string address = string.IsNullOrWhiteSpace(configured) ? "http://127.0.0.1:8765/" : configured;
            if (Uri.TryCreate(address, UriKind.Absolute, out var url) &&
                (url.Scheme == Uri.UriSchemeHttps || (url.IsLoopback && url.Scheme == Uri.UriSchemeHttp)) &&
                string.IsNullOrEmpty(url.UserInfo))
                Application.OpenURL(url.AbsoluteUri);
            else
                Debug.LogWarning("Configure RIFTWATCH_ARCHIVE_URL with an HTTPS URL or a loopback HTTP URL.");
        }

        public void OpenReport()
        {
            if (ShowingStory || FieldActive || encounter.IsActive || !HasReport) return;
            try
            {
                Show(definition.reportTitle, File.ReadAllText(ReadableReportPath), StoryStep.Report);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Show(definition.reportTitle, T("本机的修复报告暂时无法读取。"), StoryStep.Report);
                Debug.LogWarning(error.Message);
            }
        }

        // The continuous main line plays the rebirth once, after the real ending is read.
        // Reports, single-chapter practice and free exploration return to the book page directly.
        public void CompleteEnding()
        {
            if (step == StoryStep.Ending && mainLine)
            {
                if (rebirthRequested) return;
                if (!WorldMergeProgress.CommitEnding(ChapterIndex, ArchiveWardUnlocked))
                {
                    Error=StorySlots.SaveFailureMessage;
                    menu.ShowCheckpointFailure();
                    return;
                }
                rebirthRequested = true;
                SaveReport();
                mainLine = false;
                WorldMergeDirector.PlayRebirth();
                return;
            }
            ReturnToBook();
        }

        public bool MainLineRun => mainLine && Sequential;
        bool mainLine;
        bool rebirthRequested;

        public void ReturnToBook()
        {
            if (encounter.IsActive && !encounter.ReturnToLibrary()) return;
            StopCinematic();
            ClearField();
            FilingArchive=false;
            menu.ResetForbiddenArchiveVisit();
            StoryPanels=null;
            ChapterIndex = -1;
            ShowingStory = false;
            Error = null;
            mainLine = false;
            rebirthRequested = false;
            menu.ShowBook(definition.book);
        }
    }
}

