using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ArcaneArchive.Core;
using ArcaneArchive.Soulbinder;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TMPro;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
 [InitializeOnLoad] public static class ThreeBossCampaignAcceptance
 {
  static string Output=>Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(),"three-boss-acceptance");
  const string Key="ThreeBossAcceptance";const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  static Keyboard keyboard;static IEnumerator run;static BossEncounter e;static BookCampaign campaign;static RecoveryMenu menu;static FirstPersonController player;static BossTestInputScope input;
  static readonly List<string> checks=new List<string>(),errors=new List<string>();static double deadline;
  static ThreeBossCampaignAcceptance(){EditorApplication.playModeStateChanged+=Changed;}
  public static void Run(){if(Directory.Exists(Output))throw new InvalidOperationException("Acceptance evidence already exists; prepare a fresh isolated profile.");Directory.CreateDirectory(Output);SessionState.SetBool(Key,true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ThreeBossBuilder.Scene);EditorApplication.isPlaying=true;}
  static void Changed(PlayModeStateChange state){if(!SessionState.GetBool(Key,false) || state!=PlayModeStateChange.EnteredPlayMode)return;checks.Clear();errors.Clear();deadline=EditorApplication.timeSinceStartup+500;run=Review();Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}
  static void Log(string msg,string stack,LogType type){if((type==LogType.Exception || type==LogType.Error || type==LogType.Assert)&&!stack.Contains("UnityEditor.Search"))errors.Add(msg+"\n"+stack);}
  static void Tick(){try{if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Campaign acceptance timed out");EditorApplication.QueuePlayerLoopUpdate();if(!run.MoveNext())Finish(null);}catch(Exception ex){Finish(ex.GetBaseException().ToString());}}
  static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add("PASS "+text);}
  static object Call(string method,params object[] args)=>typeof(BossEncounter).GetMethod(method,Flags).Invoke(e,args);
  static void Set(string field,object value)=>typeof(BossEncounter).GetField(field,Flags).SetValue(e,value);
  static IEnumerator Frames(int count=2){int start=Time.frameCount;while(Time.frameCount<start+count)yield return null;}
  static Button Button(string text)=>Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.gameObject.activeInHierarchy && b.GetComponentInChildren<TMP_Text>() && b.GetComponentInChildren<TMP_Text>().text==text);
  static RawImage ImpactImage(Component owner,string imageName)
  {
   var layer=owner.transform.Find("Combat impact");
   return layer.Find(imageName).GetComponent<RawImage>();
  }

  static IEnumerator Review()
  {
   Application.runInBackground=true;
   for(int i=0;i<8;i++)yield return null;
   e=Object.FindFirstObjectByType<BossEncounter>();campaign=e.GetComponent<BookCampaign>();menu=e.GetComponent<RecoveryMenu>();player=e.GetComponent<FirstPersonController>();input=new BossTestInputScope();keyboard=InputSystem.AddDevice<Keyboard>("CampaignAcceptanceKeyboard");
   Check(campaign && campaign.definition.chapters.Length==3,"Exactly three data-driven book chapters");
   Check(menu.CurrentPage==RecoveryMenu.Page.DeepExplore && !e.IsActive,"Startup opens the campaign book without auto-launching knight");
   Check(campaign.definition.book.title.Contains("裂隙守望"),"Riftwatch is displayed on the campaign book");
   Check(Vector3.Distance(player.transform.position,menu.CampaignEntrance)<.8f &&
     Physics.Raycast(player.transform.position+Vector3.up*.2f,Vector3.down,.6f,~0,QueryTriggerInteraction.Ignore),
      "Starting book spawns the player on the safe central aisle");
   Check(!Physics.SphereCast(e.View.transform.position,.15f,e.View.transform.forward,out _,2.4f,~0,QueryTriggerInteraction.Ignore),
      "Spawn has clear space in front of the player's view");
   var reportPath=Path.Combine(Output,"test-seal-repair-report.txt");
   File.Delete(reportPath);
   typeof(BookCampaign).GetField("reportPath",Flags).SetValue(campaign,reportPath);
   var storyFont=Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).First(x=>x.text==campaign.definition.book.title || campaign.definition.book.title.StartsWith(x.text+" ",StringComparison.Ordinal)).font;
   var storyCopy=campaign.definition.book.title+campaign.definition.book.summary+campaign.definition.endingTitle+campaign.definition.ending
     +campaign.definition.prologueTitle+campaign.definition.prologue+campaign.definition.archiveTitle+campaign.definition.archiveIntro
     +campaign.definition.manualTitle+campaign.definition.manual+campaign.definition.reportTitle+campaign.definition.report
     +string.Concat(campaign.definition.chapters.Select(ch=>ch.title+ch.introduction+ch.aftermath+ch.repairTask+ch.repairDetail))
     +string.Concat(campaign.definition.chapters.Where(ch=>ch.knight).Select(ch=>ch.knight.openingDialogue+ch.knight.openingReply+ch.knight.phaseDialogue+ch.knight.phaseReply))
     +string.Concat(campaign.definition.chapters.Select(ch=>ch.relayComicTitle))
     +string.Concat(campaign.definition.archiveComic.Concat(campaign.definition.endingComic)
      .Concat(campaign.definition.chapters.Where(ch=>ch.relayComic!=null).SelectMany(ch=>ch.relayComic))
      .Select(panel=>panel.speaker+panel.caption));
   Check(campaign.definition.repairForeman && campaign.definition.librarian,"Campaign defines two 3D characters");
   string missing=new string(storyCopy.Where(c=>!char.IsWhiteSpace(c)).Distinct().Where(c=>!storyFont.HasCharacter(c,true,true)).ToArray());
   Check(missing.Length==0,"Campaign font renders new copy; missing glyphs: "+missing);
   Check(Button("在线档案馆"),"Book includes an entry for the shared archive");
   Check(Button("开始故事"),"Book exposes continuous story start");
   foreach(var chapter in campaign.definition.chapters)Check(Button(chapter.title.Replace(" · ","  ")),"Book exposes single challenge: "+chapter.title);
   Check(!campaign.StartChapter(-1,true) && !campaign.StartChapter(3,true),"Invalid chapter indices rejected");
   CaptureUI("BookUI");Button("开始故事").onClick.Invoke();
   Check(campaign.ShowingStory && campaign.CinematicPlaying && !player.GameplayInputEnabled && !e.IsActive,
     "Prologue plays before combat and locks player input");
   Check(!campaign.ContinueStory(),"Prologue cannot be advanced before the shot ends");
   menu.HandleEscape();
   Check(campaign.ShowingStory && menu.CurrentPage==RecoveryMenu.Page.CampaignStory,"Escape cannot bypass pending story");
   Check(!campaign.StartChapter(2,false),"Cannot replace a chapter while its introduction is open");
   var seal=Object.FindFirstObjectByType<SealRepairCinematic>();
   Check(seal && seal.transform.childCount>8&&seal.transform.lossyScale.x>=3,"Prologue stages a monumental physical seal");
   var establishingRotation=e.View.transform.rotation;
   while(campaign.CinematicProgress<.44f)yield return null;
   Check(Quaternion.Angle(establishingRotation,e.View.transform.rotation)>18,"Prologue cuts from the low wide shot to an oblique close-up");
   var piece=seal.transform.Find("Seal segment 1");
   var initialPosition=piece.localPosition;
   while(campaign.CinematicProgress<.74f)yield return null;
   Check(Vector3.Distance(initialPosition,piece.localPosition)>.10f,"Seal segments separate during the prologue");
   CaptureUI("PrologueCinematic");
   while(campaign.CinematicPlaying)yield return null;
   CaptureUI("StoryUI");
   ReviewComic();
   Button("进入守望塔大厅").onClick.Invoke();
   var discovery=ReviewFieldObjective("Archive investigation");
   while(discovery.MoveNext())yield return null;
   Check(campaign.StoryTitle==campaign.definition.archiveTitle,"Prologue leads through real exploration to the archive terminal");
   CaptureUI("ArchiveUI");
   var storyFrames=Frames();while(storyFrames.MoveNext())yield return null;
   Check(campaign.StoryPanels.Any(panel=>panel.speaker=="修复领队" && panel.fullImage) &&
    campaign.StoryPanels.Any(panel=>panel.speaker.Contains("馆员")),"Archive conversation features the foreman and librarian voice");
   ReviewComic();
   Button("查阅维护手册").onClick.Invoke();
   storyFrames=Frames();while(storyFrames.MoveNext())yield return null;
   Check(campaign.StoryTitle==campaign.definition.manualTitle,"Archive opens the seal repair manual");
   ReviewComic();
   Button("前往修复现场").onClick.Invoke();
   Check(campaign.CinematicPlaying && campaign.ChapterIndex==0,"Mission briefing starts the first repair stage");
   while(campaign.CinematicPlaying)yield return null;
   for(int chapter=0;chapter<3;chapter++)
   {
    var previousGraphicsPipeline=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
    var previousQualityPipeline=QualitySettings.renderPipeline;
    var previousAmbientSky=RenderSettings.ambientSkyColor;var previousAmbientEquator=RenderSettings.ambientEquatorColor;var previousAmbientGround=RenderSettings.ambientGroundColor;
    float previousReflection=RenderSettings.reflectionIntensity;
    Check(campaign.ChapterIndex==chapter,"Sequential order chapter "+chapter);
    if(chapter==2)e.enabled=true;
    Check(campaign.ContinueStory(),"Introduction launches actual encounter "+chapter);
    if(chapter==2)
    {
     Check(campaign.CinematicPlaying&&!player.GameplayInputEnabled&&e.KnightMode&&e.CurrentState==BossEncounter.State.Intro,
       "The 90 percent milestone opens the final boss reveal in the actual arena with combat paused");
     while(campaign.CinematicProgress<.45f)yield return null;
     CaptureUI("RiftAvatarReveal");
     while(campaign.CinematicPlaying)yield return null;
     Check(player.GameplayInputEnabled&&!campaign.ShowingStory,"The reveal restores player input");
    }
    if(chapter==0 && !string.IsNullOrEmpty(campaign.Chapter.externalScene)){var soul=ReviewSoulbinder();while(soul.MoveNext())yield return null;continue;}
    var frames=Frames();while(frames.MoveNext())yield return null;
    if(chapter==1 && campaign.ArchiveWardUnlocked)
    {
     Call("SetState",BossEncounter.State.Observe);
     Set("focusLost",false);
     float wardHealth=e.Combat.Health;
     Check(!e.Combat.TakeDamage(5)&&e.Combat.Health==wardHealth,"Sealed archive ward carries into chapter two");
     e.Combat.Tick(2);
     Check(e.Combat.TakeDamage(100000)&&e.CurrentState==BossEncounter.State.Lost,"Ward protects only one hit per attempt");
     e.Retry();
    }
    // Exercise real Update, controller input and enemy decisions before controlled combat assertions.
    e.enabled=true;player.enabled=true;Set("focusLost",false);menu.Resume();
    var released=Frames(6);while(released.MoveNext())yield return null;
    Vector3 walkStart=player.transform.position;
    InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W));InputSystem.Update();
    double walkUntil=EditorApplication.timeSinceStartup+1.2;
    while(EditorApplication.timeSinceStartup<walkUntil){Set("focusLost",false);InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W));yield return null;}
    InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
    checks.Add("MOVE_DIAGNOSTIC pos="+player.transform.position+" start="+walkStart+" dt="+Time.deltaTime+" input="+((InputAction)typeof(FirstPersonController).GetField("moveAction",Flags).GetValue(player)).ReadValue<Vector2>()+" enabled="+player.GameplayInputEnabled+" locked="+player.CursorIsLocked+" paused="+player.SimulationPaused+" release="+typeof(FirstPersonController).GetField("waitForInputRelease",Flags).GetValue(player)+" page="+menu.CurrentPage);
    Check(Vector3.Distance(walkStart,player.transform.position)>.5f,"Real WASD moves character with collision "+chapter);
    double aiUntil=EditorApplication.timeSinceStartup+10;bool warned=false,attacked=false;float startHealth=e.Combat.Health;
    while(EditorApplication.timeSinceStartup<aiUntil && !e.IsFinished){Set("focusLost",false);warned|=e.CurrentState==BossEncounter.State.Telegraph;attacked|=e.CurrentState==BossEncounter.State.Attack;yield return null;}
    Check(warned && attacked,"Unmodified enemy AI telegraphs and attacks "+chapter);
    Check(e.BossDistanceTravelled>0 || chapter==2,"Enemy actively repositions "+chapter);
    checks.Add("LIVE AI chapter "+chapter+" player health "+startHealth+" -> "+e.Combat.Health);
    e.enabled=false;player.enabled=false;Set("focusLost",false);if(e.IsFinished)e.Retry();menu.Resume();
    Check(e.IsActive && !e.IsFinished,"Live encounter active "+chapter);
    Check(e.KnightMode==(chapter==2),"Correct combat type "+chapter);
    Check(e.Definition.displayName.Contains(chapter==0?"缚魂":chapter==1?"典狱":"骑士"),"Correct boss identity "+chapter);
    Check(Object.FindObjectsByType<BossArena>(FindObjectsSortMode.None).Length==1,"Only one active arena "+chapter);
    Check(Object.FindObjectsByType<BossCombatHUD>(FindObjectsSortMode.None).Length==1,"Only one combat HUD "+chapter);
    Check(!campaign.AdvanceAfterVictory(),"Cannot advance while battle unfinished "+chapter);
    Check(Physics.Raycast(player.transform.position+Vector3.up,Vector3.down,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Player spawn has walkable support "+chapter);
    Call("SetState",BossEncounter.State.Observe);
    e.Combat.Tick(2);
    var overlay=e.GetComponent<CombatImpactFeedback>();
    var edge=ImpactImage(e,"Damage vignette");
    var direction=ImpactImage(e,"Incoming direction");
    var source=e.View.transform.position+e.View.transform.right*3;
    float health=e.Combat.Health;
    var guardProperty=typeof(PlayerCombat).GetProperty(nameof(PlayerCombat.Guarding));
    guardProperty.SetValue(e.Combat,true);
    Check(!e.Combat.ReceiveHit(6,e.View.transform.position+e.View.transform.forward*3,true)
      &&e.Combat.Health==health&&edge.color.b>edge.color.r&&edge.color.a>0,"Full guard shows blue feedback "+chapter);
    guardProperty.SetValue(e.Combat,false);
    e.Combat.Tick(2);
    Check(e.Combat.ReceiveHit(Mathf.Min(10,health*.5f),source,false,1)&&e.Combat.Health<health&&edge.color.r>edge.color.b&&edge.color.a>0,
      "Actual player damage triggers red feedback "+chapter);
    Check(direction.color.a>0&&direction.rectTransform.anchoredPosition.x>0,"Damage from the right indicates the right side "+chapter);
    if(chapter==1)CaptureUI("DirectionalDamage");
    overlay.ResetFeedback();
    Check(!e.Combat.ReceiveHit(10,source,false)&&!edge.gameObject.activeInHierarchy,"Invulnerability suppresses feedback "+chapter);
    e.Combat.Tick(2);
    e.Combat.TakeDamage(100000);Check(e.CurrentState==BossEncounter.State.Lost,"Player damage causes loss "+chapter);
    Check(!campaign.AdvanceAfterVictory(),"Loss cannot advance chapter "+chapter);
    Check(!Button("进入下一关"),"Loss has no next-level button "+chapter);
    Button("重试本关").onClick.Invoke();
    Check(e.CurrentState==BossEncounter.State.Intro && e.Combat.Health==e.Definition.playerHealth && e.BossHealth==e.Definition.health,"Retry restores player and boss health "+chapter);
    Check(campaign.ChapterIndex==chapter && !campaign.ShowingStory,"Retry stays in current chapter without repeating story "+chapter);
    Check(!edge.gameObject.activeInHierarchy,"Retry clears impact feedback "+chapter);
    Call("SetState",BossEncounter.State.Observe);Set("focusLost",false);
    Capture("Chapter"+(chapter+1),false);Capture("Boss"+(chapter+1),true);
    if(chapter==2 && Environment.GetCommandLineArgs().Contains("-campaign-render-diagnostic"))Capture("Boss3_SingleSample",true,1);
    if(chapter==2)ReviewKnightBodyScale();
    var melee=e.GetComponent<PlayerMelee>();int hits=0;bool phase2=false;
    while(!e.IsFinished && hits<100)
    {
     Call("ClearAttacks");Call("SetState",BossEncounter.State.Observe);Set("focusLost",false);
     e.Arena.boss.localPosition=Vector3.zero;e.Arena.boss.localRotation=Quaternion.identity;
     player.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,-2));
     e.View.transform.rotation=Quaternion.LookRotation(e.Arena.boss.position+Vector3.up*1.3f-e.View.transform.position);Physics.SyncTransforms();
     melee.RestoreStamina(1000);float before=e.BossHealth;
     Check(melee.TryLightAttack(),"Player can begin melee "+chapter+"/"+hits);
     for(int frame=0;frame<90 && !e.IsFinished;frame++)e.Combat.Tick(1/30f);
     Check(e.BossHealth<before,"Actual melee collision damages boss "+chapter+"/"+hits);
     if(hits==0)Check(ImpactImage(e,"Confirmed hit").color.a>0,"Actual melee collision confirms the hit "+chapter);
     phase2|=e.Phase==2;hits++;
     if(hits%8==0){frames=Frames();while(frames.MoveNext())yield return null;}
    }
    Check(phase2,"Melee crosses phase threshold "+chapter);
    Check(e.CurrentState==BossEncounter.State.Won && e.BossHealth==0,"Real repeated melee reaches victory "+chapter);
    Check(e.DefeatPlaying && menu.CurrentPage!=RecoveryMenu.Page.BattleResult && !player.GameplayInputEnabled &&
     !campaign.AdvanceAfterVictory(),"Boss defeat animation locks input and delays the result "+chapter);
    var eyeBefore=e.View.transform.localRotation;
    frames=Frames(8);while(frames.MoveNext())yield return null;
    Check(Quaternion.Angle(eyeBefore,e.View.transform.localRotation)>1,"Defeat scene uses an animated boss camera "+chapter);
    while(e.DefeatPlaying)yield return null;
    Check(menu.CurrentPage==RecoveryMenu.Page.BattleResult && !player.GameplayInputEnabled,"Victory freezes input and opens result "+chapter);
    CaptureUI("Victory"+chapter);var next=Button("查看战后记录");Check(next,"Victory exposes progression button "+chapter);next.onClick.Invoke();
    Check(campaign.ShowingStory && !e.IsActive && e.ActiveAttackCount==0,"Victory progression cleans combat and opens aftermath "+chapter+" story="+campaign.ShowingStory+" active="+e.IsActive+" attacks="+e.ActiveAttackCount+" message="+e.Message+" position="+e.transform.position);
    Check(!campaign.AdvanceAfterVictory(),"Repeated progression cannot double-advance "+chapter);
    frames=Frames();while(frames.MoveNext())yield return null;
    Check(Object.FindObjectsByType<BossArena>(FindObjectsSortMode.None).Length==0 && Object.FindObjectsByType<BossCombatHUD>(FindObjectsSortMode.None).Length==0,"Old arena and HUD destroyed "+chapter);
    if(chapter==2)
    {
     Check(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline==previousGraphicsPipeline,"Knight exit restores graphics pipeline");
     Check(QualitySettings.renderPipeline==previousQualityPipeline,"Knight exit restores quality pipeline");
     Check(RenderSettings.ambientSkyColor==previousAmbientSky && RenderSettings.ambientEquatorColor==previousAmbientEquator && RenderSettings.ambientGroundColor==previousAmbientGround,"Knight exit restores ambient colors");
     Check(Mathf.Approximately(RenderSettings.reflectionIntensity,previousReflection),"Knight exit restores reflection intensity");
    }
    Check(campaign.ContinueStory(),"Aftermath opens an in-world relay task "+chapter);
    var relay=ReviewFieldObjective("Relay "+chapter);
    while(relay.MoveNext())yield return null;
    frames=Frames();while(frames.MoveNext())yield return null;
   }
   Check(campaign.Complete && campaign.Victories==3 && campaign.ShowingStory,"Three actual victories reach final story");
   Check(campaign.StoryTitle=="终幕 · 新的守望" && campaign.StoryText.Contains("巡检"),"Ending records the restored seal and next inspection");
   Check(campaign.CinematicPlaying&&!player.GameplayInputEnabled,"Seal restoration triggers the ending cinematic");
   var restoredSeal=Object.FindFirstObjectByType<SealRepairCinematic>();
   Check(restoredSeal && restoredSeal.transform.Find("Repairer 1") && restoredSeal.transform.Find("Repairer 2"),"Two repairers are staged at the damaged seal");
   while(campaign.CinematicProgress<.4f)yield return null;
   var stylus=restoredSeal.transform.Find("Runic stylus");
   var firstStroke=stylus.localPosition;
   while(campaign.CinematicProgress<.53f)yield return null;
   Check(Vector3.Distance(firstStroke,stylus.localPosition)>.03f,"Repairer moves the stylus while writing the rune");
   CaptureUI("RepairCinematic");
   while(campaign.CinematicProgress<.91f)yield return null;
   var repairedPiece=restoredSeal.transform.Find("Seal segment 1");
   Check(repairedPiece.localPosition.magnitude<.02f,"The repaired seal closes its gap");
   while(campaign.CinematicPlaying)yield return null;
   Check(!Object.FindFirstObjectByType<SealRepairCinematic>(),"Cinematic-only objects are removed after playback");
   CaptureUI("EndingUI");campaign.ContinueStory();Check(menu.CurrentPage==RecoveryMenu.Page.DeepExplore && !e.IsActive,"Ending returns to replayable book");
   Check(campaign.HasReport&&File.ReadAllText(reportPath)==campaign.definition.report,"Full completion persists the repair report locally");
   Button("查看修复报告").onClick.Invoke();
   Check(campaign.StoryTitle==campaign.definition.reportTitle&&campaign.StoryText==campaign.definition.report,"Book opens the saved repair report");
   campaign.ReturnToBook();
   Check(campaign.StartChapter(1,false),"Single-chapter selection works after full completion");
   var wait=Frames();while(wait.MoveNext())yield return null;Check(campaign.ContinueStory(),"Selected Warden chapter starts");
   wait=Frames();while(wait.MoveNext())yield return null;e.enabled=false;Set("focusLost",false);Call("SetState",BossEncounter.State.Observe);e.DamageBoss(100000,false);
   while(e.DefeatPlaying)yield return null;
   Check(campaign.AdvanceAfterVictory(),"Single chapter has aftermath");wait=Frames();while(wait.MoveNext())yield return null;campaign.ContinueStory();
   Check(!campaign.Complete && menu.CurrentPage==RecoveryMenu.Page.DeepExplore,"Single victory does not claim full-game completion");
   Check(campaign.StartChapter(0,true) && campaign.Victories==0,"New campaign resets progress");campaign.ReturnToBook();
   var archiveAfterLoss=ReviewArchiveAfterSoulbinderLoss();
   while(archiveAfterLoss.MoveNext())yield return null;
   var skipFights=ReviewSkipFights();
   while(skipFights.MoveNext())yield return null;
   Check(errors.Count==0,"No runtime error / exception during the full campaign");
  }
  static IEnumerator ReviewSkipFights()
  {
   for(int chapter=0;chapter<3;chapter++)
   {
    Check(campaign.StartChapter(chapter,false),"Skip regression opens chapter "+(chapter+1));
    var frames=Frames();while(frames.MoveNext())yield return null;
    Check(campaign.ContinueStory(),"Skip regression starts chapter "+(chapter+1));
    SoulbinderLevel soulbinder=null;
    if(chapter==0)
    {
     while(!soulbinder || !soulbinder.Started || SoulbinderCampaignBridge.Transitioning)
     {soulbinder=Object.FindFirstObjectByType<SoulbinderLevel>();yield return null;}
     soulbinder.Automated=true;
     soulbinder.SaveOverride=Path.GetFullPath(Path.Combine(Output,"test-soulbinder-save.json"));
     for(int i=0;i<200 && soulbinder.Model.Phase==EncounterPhase.Intro;i++)soulbinder.Step(.02f,false);
     soulbinder.Model.Damage(0,1000);
     soulbinder.Step(.02f,false);
     Check(soulbinder.Model.Phase==EncounterPhase.Lost,"Skip remains available after first-chapter defeat");
    }
    else
    {
     frames=Frames();while(frames.MoveNext())yield return null;
     if(chapter==2)e.Finish(false);
     else menu.Open();
    }
    InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.F6));
    frames=Frames(4);while(frames.MoveNext())yield return null;
    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
    if(chapter==0)
    {
     Check(soulbinder.DefeatPlaying && soulbinder.Model.Phase==EncounterPhase.Won && !soulbinder.ConsoleOpen,
      "Skipping the lost first fight plays Soulbinder defeat before the console");
     while(soulbinder.DefeatPlaying)yield return null;
     Check(soulbinder.ConsoleOpen,"Skipped first fight keeps the soul choice and opens its console");
     soulbinder.Choose("Contain");soulbinder.ExitDemo();
     while(SoulbinderCampaignBridge.Active)yield return null;
    }
    else
    {
     Check(e.FightSkipped && e.DefeatPlaying && e.CurrentState==BossEncounter.State.Won && e.ActiveAttackCount==0,
      "Skip plays the defeat animation and clears hazards "+(chapter+1));
     while(e.DefeatPlaying)yield return null;
     var aftermath=Button("查看战后剧情");
     Check(menu.CurrentPage==RecoveryMenu.Page.BattleResult && aftermath,"Skip reaches the normal result "+(chapter+1));
     aftermath.onClick.Invoke();
    }
    Check(campaign.ShowingStory && campaign.Victories==1,"Skip opens the regular aftermath "+(chapter+1));
    campaign.ReturnToBook();
   }
  }

  static IEnumerator ReviewArchiveAfterSoulbinderLoss()
  {
   Check(campaign.StartChapter(0,false),"First chapter can be selected for the archive-after-loss regression");
   var frames=Frames();while(frames.MoveNext())yield return null;
   Check(campaign.ContinueStory(),"First chapter practice starts");
   SoulbinderLevel level=null;
   while(!level || !level.Started || SoulbinderCampaignBridge.Transitioning)
   {level=Object.FindFirstObjectByType<SoulbinderLevel>();yield return null;}
   level.Automated=true;
   level.SaveOverride=Path.GetFullPath(Path.Combine(Output,"test-soulbinder-save.json"));
   for(int i=0;i<200 && level.Model.Phase==EncounterPhase.Intro;i++)level.Step(.02f,false);
   level.Model.Damage(0,1000);level.Step(.02f,false);
   Check(level.Model.Phase==EncounterPhase.Lost,"First chapter reaches defeat before opening the archive");
   level.BackToMenu();
   while(SoulbinderCampaignBridge.Active)yield return null;
   Check(menu.CurrentPage==RecoveryMenu.Page.DeepExplore && !Object.FindFirstObjectByType<SoulbinderLevel>(),
    "Exiting defeat unloads the first chapter and restores the book");
   Button("记忆上传阵").onClick.Invoke();
   frames=Frames(8);while(frames.MoveNext())yield return null;
   Check(player.GameplayInputEnabled && player.CursorIsLocked && !menu.IsOpen,
    "Archive exploration remains interactive after defeat");
   var melee=player.GetComponent<PlayerMelee>();
   uint swing=melee.SwingSequence,dash=player.Dash.DashSequence;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Digit1,UnityEngine.InputSystem.Key.LeftShift));
   frames=Frames(6);while(frames.MoveNext())yield return null;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   frames=Frames();while(frames.MoveNext())yield return null;
   Check(melee.SwingSequence==swing && !melee.Busy && !melee.TryLightAttack() &&
    Enumerable.Range(0,4).All(index=>!melee.TrySkill(index)) &&
    player.Dash.DashSequence==dash && !player.Dash.TryStart(Vector2.up),
    "Archive after defeat blocks ordinary attacks, all four skills and combat dash");
   campaign.ReturnToBook();
  }
  static IEnumerator ReviewSoulbinder(){
   SoulbinderLevel level=null;
   while(!level||!level.Started||SoulbinderCampaignBridge.Transitioning){level=Object.FindFirstObjectByType<SoulbinderLevel>();yield return null;}
   level.Automated=true;level.SaveOverride=Path.GetFullPath(Path.Combine(Output,"test-soulbinder-save.json"));
   Check(!player.gameObject.activeInHierarchy,"Original player suspended during additive first chapter");
   Check(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(x=>x.enabled)==1,"One active audio listener in new hall");
   Check(!SoulbinderCampaignBridge.Return(true),"Unfinished first chapter cannot advance");
   for(int i=0;i<200&&level.Model.Phase==EncounterPhase.Intro;i++)level.Step(.02f,false);
   Check(level.Actors.All(x=>x),"All five minion types spawn in integrated chapter");
   var firstMelee=level.player.GetComponent<PlayerMelee>();
   Check(firstMelee && firstMelee.view && firstMelee.loadout==player.GetComponent<PlayerMelee>().loadout,"All chapters use the same sword and shield loadout");
   var controls=ReviewFirstChapterControls(level,firstMelee);while(controls.MoveNext())yield return null;
   Check(level.Begin(true),"Restart after shared input verification");
   for(int i=0;i<100;i++)level.Step(.02f,false);
   var overlay=level.GetComponent<CombatImpactFeedback>();
   var edge=ImpactImage(level,"Damage vignette");
   var guarding=typeof(PlayerCombat).GetProperty("Guarding");
   guarding.SetValue(level.Combat,true);
   level.Hurt(10,level.view.transform.position+level.player.transform.forward*3);
   Check(edge.color.b>edge.color.r&&edge.color.a>0&&level.Model.PlayerHealth==100,"First chapter block shows blue feedback without health loss");
   overlay.ResetFeedback();
   guarding.SetValue(level.Combat,false);
   level.Step(.20f,false);
   var source=level.view.transform.position-level.view.transform.right*3;
   level.Hurt(10,source);
   level.Step(.02f,false);
   Check(level.Model.PlayerHealth==90&&edge.color.r>edge.color.b&&edge.color.a>0,"First chapter batches damage before red feedback");
   Check(ImpactImage(level,"Incoming direction").rectTransform.anchoredPosition.x<0,"First chapter damage from the left indicates the left side");
   level.Model.Damage(0,1000);level.Step(.02f,false);
   Check(level.Model.Phase==EncounterPhase.Lost&&!SoulbinderCampaignBridge.Return(true),"First chapter loss cannot advance");
   Check(level.Begin(true),"First chapter retry succeeds");for(int i=0;i<100;i++)level.Step(.02f,false);
   Check(level.Actors.All(x=>x)&&level.Model.PlayerHealth==100,"Retry restores legion and player");
   Check(!edge.gameObject.activeInHierarchy,"First chapter retry clears impact feedback");
   for(int i=0;i<3;i++)level.HitTarget(10+i,1000,true,level.player.transform.position);
   Check(ImpactImage(level,"Confirmed hit").color.a>0,"First chapter confirms damage to an anchor");
   for(int i=0;i<5;i++)level.HitTarget(i,1000,true,level.player.transform.position);
   level.Step(.02f,false);level.player.enabled=false;
   for(int shot=0;shot<120&&level.Model.Phase==EncounterPhase.Combat;shot++){
    level.player.TryReturnToSpawn(level.boss.position+new Vector3(0,.2f,-2.5f),Quaternion.identity);
    level.view.transform.rotation=Quaternion.LookRotation(level.boss.position+Vector3.up*1.8f-level.view.transform.position);Physics.SyncTransforms();
    firstMelee.RestoreStamina(1000);level.Fire();for(int f=0;f<36;f++)level.Step(.02f,false);
    if(shot%8==0)yield return null;
   }
   Check(level.Model.Phase==EncounterPhase.Won,"Actual sword contacts defeat integrated first boss");
   Check(level.DefeatPlaying && !level.player.GameplayInputEnabled,"Soulbinder defeat animates before returning control");
   level.OpenConsole();
   Check(!level.ConsoleOpen,"Soulbinder console waits for the defeat animation");
   while(level.DefeatPlaying)yield return null;
   Check(level.player.GameplayInputEnabled,"Normal Soulbinder victory restores control for the walk to the console");
   level.OpenConsole();level.Choose("Contain");level.ExitDemo();
   while(SoulbinderCampaignBridge.Active)yield return null;
   Check(player.gameObject.activeInHierarchy&&campaign.Victories==1&&campaign.ShowingStory,"Console decision restores original player and first aftermath");
   Check(!Object.FindFirstObjectByType<SoulbinderLevel>(),"New arena unloaded after victory");
   var frames=Frames();while(frames.MoveNext())yield return null;
   Check(campaign.ContinueStory(),"First aftermath opens an in-world relay task");
   Check(campaign.FilingArchive && !campaign.FieldActive,"First victory returns to the physical library ritual");
   var archive=ReviewIntegratedArchive();while(archive.MoveNext())yield return null;
   var relay=ReviewFieldObjective("Outer ring relay");while(relay.MoveNext())yield return null;
   frames=Frames();while(frames.MoveNext())yield return null;
  }
  static IEnumerator ReviewFirstChapterControls(SoulbinderLevel level,PlayerMelee melee)
  {
   var soulMenu=level.player.GetComponent<RecoveryMenu>();
   level.Automated=false;
   var frames=Frames(5);while(frames.MoveNext())yield return null;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.I));
   frames=Frames(6);while(frames.MoveNext())yield return null;
   Check(soulMenu.CurrentPage==RecoveryMenu.Page.Equipment && level.IsPaused && !level.player.GameplayInputEnabled,
       "I opens the shared equipment page and pauses the first chapter");
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   frames=Frames(4);while(frames.MoveNext())yield return null;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.I));
   frames=Frames(6);while(frames.MoveNext())yield return null;
   level.Automated=true;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   frames=Frames(4);while(frames.MoveNext())yield return null;
   Check(soulMenu.CurrentPage==RecoveryMenu.Page.Explore && !level.IsPaused && level.player.GameplayInputEnabled,
       "I closes first chapter equipment and resumes the fight");
   for(int i=0;i<4;i++)
   {
    melee.RestoreStamina(1000);
    melee.DrainStamina(1000);
    Check(melee.Exhausted && !melee.TryLightAttack() && melee.TrySkill(i) && melee.Stamina==0 &&
        melee.Action==i+1 && melee.Cooldown(i)==melee.loadout.skills[i].cooldown,
        "At zero stamina, only cooldown gates skill "+(i+1));
    for(int step=0;step<55;step++)level.Combat.Tick(.02f,false);
    Check(!melee.Busy && !melee.TrySkill(i),"Skill cannot repeat before cooldown ends "+(i+1));
   }
   melee.RestoreStamina(1000);
   level.Combat.Tick(melee.loadout.staminaExhaustionTime,false);
   float stamina=melee.Stamina;
   Check(level.player.Dash.TryStart(Vector2.right) && melee.Stamina<stamina,
       "First chapter Shift dash uses the same stamina pool as melee");
   level.player.Dash.Cancel(false);
  }
  static void ReviewKnightBodyScale()
  {
   var root=e.Arena.boss;
   var movementBody=root.GetComponent<CapsuleCollider>();
   var rig=root.GetComponent<KnightVisuals>().sanctuaryR3.actor.transform;
   var body=rig.parent.GetComponent<CapsuleCollider>();
   root.localPosition=Vector3.zero;
   root.localRotation=Quaternion.identity;
   player.transform.position=root.position+Vector3.up*.08f+root.forward*8;
   Physics.SyncTransforms();
   Check(rig.parent.localScale==Vector3.one*2 && body && body.isTrigger &&
       Mathf.Approximately(body.bounds.size.y,movementBody.bounds.size.y*2),
       "Knight model and damage trigger double in size after retry");
   Check(root.localScale==Vector3.one && Mathf.Approximately(movementBody.radius,.42f)
       && Mathf.Approximately(movementBody.height,2.28f),
       "Knight movement capsule retains its original dimensions");
   var newHitPoint=new Vector3(root.position.x,body.bounds.max.y-.15f,root.position.z);
   var ray=new Ray(newHitPoint-root.forward*2,root.forward);
   Check(body.Raycast(ray,out _,4) && !movementBody.Raycast(ray,out _,4),
       "Projectiles can intersect the taller damage trigger beyond the old capsule");

   e.BeginKnightMove(KnightMove.OathCombo);
   const float originalReach=5.4f;
   var warning=((GameObject)typeof(BossEncounter).GetField("knightWarning",Flags).GetValue(e)).GetComponentInChildren<LineRenderer>();
   float warningRadius=Vector3.Distance(warning.GetPosition(0),warning.GetPosition(21));
   Vector3 inside=root.position+e.KnightCommittedForward*(originalReach-.05f);
   Vector3 outside=root.position+e.KnightCommittedForward*(originalReach+.05f);
   Check(Mathf.Abs(warningRadius-originalReach)<.001f &&
       (bool)Call("KnightCovers",inside,inside+Vector3.up*1.5f,0) &&
       !(bool)Call("KnightCovers",outside,outside+Vector3.up*1.5f,0),
       "Knight combo warning and actual damage stay at the original 5.4 metre range");

   e.BeginKnightMove(KnightMove.SealThrust);
   warning=GameObject.Find("Knight telegraph: SealThrust").GetComponentInChildren<LineRenderer>();
   Check(Mathf.Abs(Vector3.Distance(warning.GetPosition(0),warning.GetPosition(1))-1.6f)<.001f &&
       Mathf.Abs(Vector3.Distance(warning.GetPosition(1),warning.GetPosition(2))-8.3f)<.001f,
       "Knight thrust keeps its original strip width and distance at an eight metre target");

   e.BeginKnightMove(KnightMove.Heavenfall);
   warning=GameObject.Find("Knight telegraph: Heavenfall").GetComponentInChildren<LineRenderer>();
   var center=e.KnightHeavenfallPoint(0);
   Check(Mathf.Abs(Vector3.ProjectOnPlane(warning.GetPosition(0)-center,Vector3.up).magnitude-2.8f)<.001f,
       "Knight lightning retains its original 2.8 metre warning radius");

   Call("ClearAttacks");
   Call("SetState",BossEncounter.State.Observe);
   player.transform.position=root.position+Vector3.up*.08f-root.forward*2;
   Physics.SyncTransforms();
   Vector3 eye=e.View.transform.position;
   Vector3 newPoint=body.ClosestPoint(eye);
   float reach=(Vector3.Distance(eye,newPoint)+Vector3.Distance(eye,movementBody.ClosestPoint(eye)))*.5f;
   e.View.transform.rotation=Quaternion.LookRotation(newPoint-eye);
   float health=e.BossHealth;
   Check(e.TryMeleeHit(reach,90,1,0,false) && e.BossHealth<health,
       "Melee reaches the wider damage trigger from outside the original capsule reach");
  }

  static IEnumerator ReviewIntegratedArchive()
  {
   var isolated=Path.Combine(Application.temporaryCachePath,"Integration112Archive",Guid.NewGuid().ToString("N"));
   var archiveField=typeof(RecoveryMenu).GetField("forbiddenArchive",Flags);
   archiveField.SetValue(menu,Activator.CreateInstance(archiveField.FieldType,new object[]{isolated}));
   var circle=(Renderer)typeof(RecoveryMenu).GetField("memoryCircle",Flags).GetValue(menu);
   var shelf=(Component)typeof(RecoveryMenu).GetField("archiveShelf",Flags).GetValue(menu);
   var shelfType=shelf.GetType();
   Check(player.TryReturnToSpawn(circle.bounds.center+Vector3.up*.08f,Quaternion.identity),"Original floor magic circle is reachable");
   typeof(RecoveryMenu).GetMethod("TryUseMemoryCircle",Flags).Invoke(menu,new object[]{true});
   Check(Button("选择示例记忆")&&Button("选择本地文件"),"Original in-world ritual offers both import methods");
   Button("选择示例记忆").onClick.Invoke();
   var frames=Frames(5);while(frames.MoveNext())yield return null;
   Check(GameObject.Find("CarriedForbiddenBook"),"Imported record manifests as a held book");
   Vector3 focus=(Vector3)shelfType.GetProperty("FocusPoint",Flags|BindingFlags.Public).GetValue(shelf);
   Vector3 approach=(Vector3)shelfType.GetProperty("ApproachPoint",Flags|BindingFlags.Public).GetValue(shelf);
   Vector3 aim=Vector3.ProjectOnPlane(focus-approach,Vector3.up);
   Check(player.TryReturnToSpawn(approach+Vector3.up*.08f,Quaternion.LookRotation(aim)),"Existing physical bookshelf is reachable");
   frames=Frames();while(frames.MoveNext())yield return null;
   shelfType.GetMethod("Interact",Flags|BindingFlags.Public).Invoke(shelf,new object[]{null});
   Check(campaign.ArchiveWardUnlocked&&Button("接通外环中继"),"Sealing grants the ward and resumes the maintenance story");
   Button("阅读这本书").onClick.Invoke();
   Check(menu.CurrentPage==RecoveryMenu.Page.Reading,"Retained sealed record remains readable");
   menu.HandleEscape();
   Button("接通外环中继").onClick.Invoke();
   frames=Frames(5);while(frames.MoveNext())yield return null;
  }


  static void ReviewComic()
  {
   var panels=campaign.StoryPanels;
   Check(panels!=null&&panels.Length>0&&panels.All(p=>p.sheet&&!string.IsNullOrEmpty(p.caption)),"Maintenance story has illustrated panels with captions");
   while(Button("下一格"))Button("下一格").onClick.Invoke();
   Check(Button(campaign.ContinueLabel),"Reading every panel offers the appropriate continuation");
  }
  static IEnumerator ReviewFieldObjective(string name)
  {
   Check(campaign.FieldActive && player.GameplayInputEnabled && !e.IsActive,name+" enters interactive exploration");
   Check(!campaign.TryUseFieldStation(),name+" cannot be skipped from the entrance");
   player.enabled=true;
   Vector3 heading=campaign.FieldTarget-player.transform.position;
   heading.y=0;
   Check(player.TryReturnToSpawn(player.transform.position,Quaternion.LookRotation(heading)),name+" has a valid hallway start");
   var wait=Frames(6);while(wait.MoveNext())yield return null;
   if(name=="Archive investigation")
   {
    menu.HandleEscape();
    Check(menu.CurrentPage==RecoveryMenu.Page.CampaignFieldPause && !player.GameplayInputEnabled,"Story exploration has a dedicated pause menu");
    CaptureUI("PauseUI");
    Button("继续任务").onClick.Invoke();
    wait=Frames(6);while(wait.MoveNext())yield return null;
    var station=Object.FindFirstObjectByType<CampaignFieldStation>();
    Check(station && station.transform.Find("Repair foreman") &&
     station.transform.Find("Repair foreman").GetComponentInChildren<MeshRenderer>(),
     "The foreman is physically present beside the archive");
    Check(!station.transform.Find("Librarian"),"Trapped librarian stays offstage before the rescue");
    CaptureUI("HallObjective");
   }
   double deadline=EditorApplication.timeSinceStartup+3.5;
   while(Vector3.Distance(campaign.FieldTarget,player.transform.position)>1.45f && EditorApplication.timeSinceStartup<deadline)
   {
    InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W));
    yield return null;
   }
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   InputSystem.Update();
   Check(Vector3.Distance(campaign.FieldTarget,player.transform.position)<=1.65f,name+" target is reachable with WASD");
   if(name=="Archive investigation")
   {
    Check(player.TryReturnToSpawn(player.transform.position,Quaternion.LookRotation(Vector3.Cross(Vector3.up,heading))),
      "Player can stand beside the archive with the camera turned away");
    typeof(FirstPersonController).GetField("pitch",Flags).SetValue(player,53f);
    var sideView=Frames(5);while(sideView.MoveNext())yield return null;
    var objective=Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
    Check(objective.Any(text=>text.text.StartsWith("按 E") && text.text.Contains("查阅维护手册")),
      "The archive shows the exact interaction prompt even with the camera turned down and sideways");
   }
   var relayChapter=campaign.Chapter;
   if(name=="Relay 2")
   {
    var station=Object.FindFirstObjectByType<CampaignFieldStation>();
    Check(station && station.transform.Find("Repair foreman") && station.transform.Find("Librarian") &&
     station.transform.Find("Librarian").GetComponentInChildren<MeshRenderer>(),
     "Both 3D characters are present at the final registration desk");
    CaptureUI("RescueStation");
   }
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.E));
   InputSystem.Update();
   var interactFrames=Frames(4);while(interactFrames.MoveNext())yield return null;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   Check(!campaign.FieldActive&&campaign.ShowingStory,name+" advances through the actual E interaction binding");
   if(name=="Relay 1" || name=="Relay 2")
   {
    Check(campaign.StoryTitle==relayChapter.relayComicTitle && campaign.StoryPanels.Length>1 &&
     !campaign.CinematicPlaying && !player.GameplayInputEnabled,
     name+" opens the illustrated scene before the next chapter");
    Check(!Object.FindFirstObjectByType<CampaignFieldStation>(),name+" releases the station and its actors");
    ReviewComic();
    CaptureUI(name=="Relay 1"?"LibrarianSignal":"LibraryRescue");
    Button(campaign.ContinueLabel).onClick.Invoke();
    Check(!ReferenceEquals(campaign.Chapter,relayChapter) || campaign.Complete,
     name+" continues from the last panel into the next story step");
   }
  }
  static void CaptureUI(string name)
  {
   var go=new GameObject("UI acceptance camera");var c=go.AddComponent<Camera>();c.CopyFrom(e.View);c.transform.SetPositionAndRotation(e.View.transform.position,e.View.transform.rotation);
   var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(x=>x.isRootCanvas && x.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
   foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=c;canvas.planeDistance=c.nearClipPlane+.08f;}
   Canvas.ForceUpdateCanvases();var rt=RenderTexture.GetTemporary(1280,720,24);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),tex.EncodeToPNG());
   foreach(var canvas in canvases){canvas.worldCamera=null;canvas.renderMode=RenderMode.ScreenSpaceOverlay;}
   c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
  }
  static void Capture(string name,bool close,int samples=0)
  {
   var go=new GameObject("Acceptance camera");var c=go.AddComponent<Camera>();c.CopyFrom(e.View);
   c.transform.position=close?e.Arena.boss.position+e.Arena.boss.forward*5.8f+e.Arena.boss.right*3+Vector3.up*2.6f:e.Arena.spawn.position+new Vector3(0,2.8f,1);
   c.transform.LookAt(e.Arena.boss.position+Vector3.up*1.5f);c.fieldOfView=close?42:72;
   // Match the active URP target; a forced single-sample target produced depth-edge speckles.
   if(samples==0){var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;samples=pipeline?pipeline.msaaSampleCount:1;}
   c.allowMSAA=samples>1;
   var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,samples);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
  }
  static void Finish(string failure)
  {
   if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}input?.Dispose();Application.logMessageReceived-=Log;EditorApplication.update-=Tick;SessionState.SetBool(Key,false);
   if(errors.Count>0 && failure==null)failure="Runtime error log is nonempty";
   File.WriteAllText(Path.Combine(Output,"Acceptance.txt"),"Play Mode: real WASD input and autonomous AI smoke checks, followed by controlled repeated-melee and campaign flow checks. Not a first-time human playthrough or Windows native runtime check.\n"+string.Join("\n",checks)+"\nERRORS\n"+string.Join("\n",errors)+"\nFailure: "+(failure??"none"));
   Debug.Log("THREE_BOSS_ACCEPTANCE "+(failure??"PASS"));if(KeepEditorOpen){EditorApplication.isPlaying=false;return;}EditorApplication.Exit(failure==null?0:1);
  }
  public static bool KeepEditorOpen;
 }
}
