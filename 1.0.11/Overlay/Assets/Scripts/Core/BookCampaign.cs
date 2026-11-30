using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using ArcaneArchive.UI;
using ArcaneArchive.Player;
using ArcaneArchive.Visuals;

namespace ArcaneArchive.Core
{
    [DisallowMultipleComponent]
    public sealed class BookCampaign : MonoBehaviour
    {
        enum StoryStep { Briefing, Prologue, Archive, Manual, Aftermath, Ending, Report, ArenaReveal }

        float CinematicDuration => step == StoryStep.Ending ? 7f : step == StoryStep.Prologue ? 6f : 2.2f;
        public CampaignDefinition definition;
        public int ChapterIndex { get; private set; } = -1;
        public int Victories { get; private set; }
        public bool Complete { get; private set; }
        public bool ShowingStory { get; private set; }
        public string StoryTitle { get; private set; }
        public string StoryText { get; private set; }
        public string Error { get; private set; }
        public bool Sequential { get; private set; }
        public bool Active => ChapterIndex >= 0 && !Complete;
        public CampaignDefinition.Chapter Chapter =>
            definition && ChapterIndex >= 0 && ChapterIndex < definition.chapters.Length
                ? definition.chapters[ChapterIndex] : null;
        public bool CinematicPlaying { get; private set; }
        public float CinematicProgress => CinematicPlaying
            ? Mathf.Clamp01((Time.unscaledTime - cinematicStart) / CinematicDuration) : 1;
        public bool HasReport => File.Exists(reportPath);
        public string ContinueLabel => step switch
        {
            StoryStep.Prologue => "进入守望塔大厅",
            StoryStep.Archive => "查阅维护手册",
            StoryStep.Manual => "前往修复现场",
            StoryStep.Ending or StoryStep.Report => "回到书页",
            StoryStep.Aftermath when Sequential && !string.IsNullOrEmpty(Chapter.repairTask) => "返回大厅修复",
            _ => "继续"
        };
        public bool ReturnsToBook => step == StoryStep.Ending || step == StoryStep.Report;

        public bool FieldActive => fieldStation;
        public Vector3 FieldTarget => fieldStation ? fieldStation.transform.position : transform.position;
        public string FieldObjective => findingManual ? "寻找维护手册" : Chapter?.repairTask;
        public string FieldDetail => findingManual ? "沿大厅进入，找到发光的档案台。" : Chapter?.repairDetail;

        BossEncounter encounter;
        FirstPersonController player;
        CampaignFieldStation fieldStation;
        InputAction fieldInteract;
        bool findingManual;
        RecoveryMenu menu;
        StoryStep step;
        int lastActionFrame = -1;
        float cinematicStart;
        Transform cinematicCamera;
        SealRepairCinematic seal;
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
            reportPath = Path.Combine(Application.persistentDataPath, "Riftwatch", "seal-repair-report.txt");
        }

        void Start()
        {
            if (!definition || !definition.book) return;
            menu.TryReturnToCampaignEntrance();
            menu.ShowBook(definition.book);
        }

        void Update()
        {
            if (!fieldStation || menu.IsOpen || !player.Bindings) return;
            bool reachable = CanReachFieldStation();
            string key=player.Bindings.Display("Interact");
            string action=findingManual?"查阅维护手册":Chapter.repairTask;
            float distance=Vector2.Distance(new Vector2(transform.position.x,transform.position.z),
                new Vector2(FieldTarget.x,FieldTarget.z));
            string hint=reachable?"按 "+key+"  "+action:
                "靠近后按 "+key+"  ·  "+Mathf.CeilToInt(distance)+" 米";
            menu.ShowFieldObjective(FieldObjective, FieldDetail, hint);
        }

        void OnFieldInteract(InputAction.CallbackContext context)
        {
            if(!player.Bindings.SuppressInputThisFrame)
                TryUseFieldStation();
        }

        bool CanReachFieldStation()
        {
            if(!fieldStation || !player.Bindings || !player.GameplayInputEnabled || menu.IsOpen)
                return false;
            Vector3 displacement=transform.position-FieldTarget;
            return Mathf.Abs(displacement.y)<.9f &&
                displacement.x*displacement.x+displacement.z*displacement.z<=2.1f*2.1f;
        }

        bool BeginField(bool archive)
        {
            if (!menu.TryReturnToCampaignEntrance())
            {
                Error = "大厅入口暂不可用，请从书页重试。";
                Show(StoryTitle, Error, step);
                return false;
            }
            ClearField();
            findingManual=archive;
            Vector2 offset=archive ? new Vector2(0,-4.05f) : Chapter.relayOffset;
            var target=menu.CampaignEntrance+new Vector3(offset.x,0,offset.y);
            if (Physics.Raycast(target+Vector3.up*.7f,Vector3.down,out var floor,1.4f,~0,QueryTriggerInteraction.Ignore))
                target.y=floor.point.y+.02f;
            var station=new GameObject(archive?"Watchkeeper reading station":"Seal repair relay");
            station.transform.position=target;
            fieldStation=station.AddComponent<CampaignFieldStation>();
            fieldStation.Initialize(definition.sealStone,archive);
            fieldInteract=player.Bindings.InteractAction;
            fieldInteract.performed+=OnFieldInteract;
            ShowingStory=false;
            menu.Resume();
            return true;
        }

        public bool TryUseFieldStation()
        {
            if (!CanReachFieldStation()) return false;
            bool archive=findingManual;
            ClearField();
            if (archive)
                Show(definition.archiveTitle,definition.archiveIntro,StoryStep.Archive);
            else
                AdvanceChapter();
            return true;
        }

        void ClearField()
        {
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
                SaveReport();
                Show(definition.endingTitle,definition.ending,StoryStep.Ending,true);
            }
            else
            {
                ChapterIndex++;
                ShowBriefing();
            }
        }

        void LateUpdate()
        {
            if (!CinematicPlaying) return;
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
                seal.SampleCamera(progress,encounter.View);
                float impactTime=step==StoryStep.Prologue?.46f:.84f;
                if(!cinematicImpactPlayed && progress>=impactTime)
                {
                    cinematicImpactPlayed=true;
                    if(encounter.Definition)encounter.PlaySound(encounter.Definition.impactSound,.57f);
                }
                return;
            }
            if (cinematicCamera)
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

        public bool StartChapter(int index, bool sequential)
        {
            if (!definition || definition.chapters == null || index < 0 || index >= definition.chapters.Length ||
                ShowingStory || FieldActive || encounter.IsActive) return false;
            ChapterIndex = index;
            Sequential = sequential;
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
            StoryTitle = title;
            StoryText = text;
            step = nextStep;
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
                        seal.SampleCamera(0,encounter.View);
                    }
                }
                cinematicStart = Time.unscaledTime;
                CinematicPlaying = true;
            }
            menu.ShowPage(RecoveryMenu.Page.CampaignStory);
        }

        void StopCinematic()
        {
            if(cinematicCamera)
            {
                cinematicCamera.SetLocalPositionAndRotation(cameraPosition,cameraRotation);
                encounter.View.fieldOfView=cameraFov;
            }
            cinematicCamera = null;
            if (seal)
            {
                seal.gameObject.SetActive(false);
                Destroy(seal.gameObject);
                seal = null;
            }
            CinematicPlaying = false;
        }

        void ShowBriefing(bool cinematic = false) =>
            Show(Chapter.title, Chapter.introduction, StoryStep.Briefing, cinematic);

        public bool ContinueStory()
        {
            if (!ShowingStory || CinematicPlaying || lastActionFrame == Time.frameCount) return false;
            lastActionFrame = Time.frameCount;
            switch (step)
            {
                case StoryStep.Prologue:
                    return BeginField(true);
                case StoryStep.Archive:
                    Show(definition.manualTitle, definition.manual, StoryStep.Manual);
                    return true;
                case StoryStep.Manual:
                    ShowBriefing(true);
                    return true;
                case StoryStep.Ending:
                case StoryStep.Report:
                    ReturnToBook();
                    return true;
                case StoryStep.Aftermath:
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
                Show("裂隙化身现身", "", StoryStep.ArenaReveal, true);
            if (!began)
            {
                Error = "本关资源暂不可用，请返回书页重试。";
                Show(Chapter.title, Error, StoryStep.Briefing);
            }
            return began;
        }

        internal void FinishExternalChapter(bool won)
        {
            if (!Active || ShowingStory) return;
            if (!won)
            {
                ReturnToBook();
                return;
            }
            ShowAftermath();
        }

        internal void ExternalSceneFailed(string message)
        {
            Error = "关卡未能载入，请返回书页重试。";
            Show(Chapter.title, Error, StoryStep.Briefing);
            Debug.LogError("Chapter load failed: " + message);
        }

        public bool AdvanceAfterVictory()
        {
            if (!Active || ShowingStory || FieldActive || encounter.CurrentState != BossEncounter.State.Won) return false;
            if (!encounter.ReturnToLibrary()) return false;
            ShowAftermath();
            return true;
        }

        void ShowAftermath()
        {
            Victories++;
            Show(Chapter.title + " · 战后", Chapter.aftermath, StoryStep.Aftermath);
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
                Error = "修复报告未能保存到本机。";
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
                Show(definition.reportTitle, File.ReadAllText(reportPath), StoryStep.Report);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Show(definition.reportTitle, "本机的修复报告暂时无法读取。", StoryStep.Report);
                Debug.LogWarning(error.Message);
            }
        }

        public void ReturnToBook()
        {
            if (encounter.IsActive && !encounter.ReturnToLibrary()) return;
            StopCinematic();
            ClearField();
            ChapterIndex = -1;
            ShowingStory = false;
            Error = null;
            menu.ShowBook(definition.book);
        }
    }
}

