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
  const string Output="Logs/RiftwatchAcceptance";
  const string Key="ThreeBossAcceptance";const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  static Keyboard keyboard;static IEnumerator run;static BossEncounter e;static BookCampaign campaign;static RecoveryMenu menu;static FirstPersonController player;static BossTestInputScope input;
  static readonly List<string> checks=new List<string>(),errors=new List<string>();static double deadline;
  static ThreeBossCampaignAcceptance(){EditorApplication.playModeStateChanged+=Changed;}
  public static void Run(){Directory.CreateDirectory(Output);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(ThreeBossBuilder.Scene);EditorApplication.isPlaying=true;}
  static void Changed(PlayModeStateChange state){if(!SessionState.GetBool(Key,false) || state!=PlayModeStateChange.EnteredPlayMode)return;checks.Clear();errors.Clear();deadline=EditorApplication.timeSinceStartup+300;run=Review();Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}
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
   var storyFont=Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).First(x=>campaign.definition.book.title.StartsWith(x.text+" ",StringComparison.Ordinal)).font;
   var storyCopy=campaign.definition.book.title+campaign.definition.book.summary+campaign.definition.endingTitle+campaign.definition.ending
     +campaign.definition.prologueTitle+campaign.definition.prologue+campaign.definition.archiveTitle+campaign.definition.archiveIntro
     +campaign.definition.manualTitle+campaign.definition.manual+campaign.definition.reportTitle+campaign.definition.report
     +string.Concat(campaign.definition.chapters.Select(ch=>ch.title+ch.introduction+ch.aftermath+ch.repairTask+ch.repairDetail))
     +string.Concat(campaign.definition.chapters.Where(ch=>ch.knight).Select(ch=>ch.knight.openingDialogue+ch.knight.openingReply+ch.knight.phaseDialogue+ch.knight.phaseReply));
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
   Button("进入守望塔大厅").onClick.Invoke();
   var discovery=ReviewFieldObjective("Archive investigation");
   while(discovery.MoveNext())yield return null;
   Check(campaign.StoryTitle==campaign.definition.archiveTitle,"Prologue leads through real exploration to the archive terminal");
   CaptureUI("ArchiveUI");
   var storyFrames=Frames();while(storyFrames.MoveNext())yield return null;
   Button("查阅维护手册").onClick.Invoke();
   storyFrames=Frames();while(storyFrames.MoveNext())yield return null;
   Check(campaign.StoryTitle==campaign.definition.manualTitle,"Archive opens the seal repair manual");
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
   Check(campaign.AdvanceAfterVictory(),"Single chapter has aftermath");wait=Frames();while(wait.MoveNext())yield return null;campaign.ContinueStory();
   Check(!campaign.Complete && menu.CurrentPage==RecoveryMenu.Page.DeepExplore,"Single victory does not claim full-game completion");
   Check(campaign.StartChapter(0,true) && campaign.Victories==0,"New campaign resets progress");campaign.ReturnToBook();
   Check(errors.Count==0,"No runtime error / exception during the full campaign");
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
   var overlay=level.GetComponent<CombatImpactFeedback>();
   var edge=ImpactImage(level,"Damage vignette");
   var guarding=typeof(SoulbinderLevel).GetField("guarding",Flags);
   guarding.SetValue(level,true);
   level.Hurt(10,level.view.transform.position+level.player.transform.forward*3);
   Check(edge.color.b>edge.color.r&&edge.color.a>0&&level.Model.PlayerHealth==100,"First chapter block shows blue feedback without health loss");
   overlay.ResetFeedback();
   guarding.SetValue(level,false);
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
   var view=level.view.transform;
   var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
   obstacle.transform.position=view.position+view.forward*.25f;
   obstacle.transform.localScale=Vector3.one*.10f;
   Physics.SyncTransforms();
   level.Fire();
   var nearby=level.GetComponentsInChildren<LineRenderer>().Single(line=>line.name=="玩家秘文弹轨迹");
   var initialHead=nearby.GetPosition(1);
   Check(Vector3.Dot(initialHead-nearby.GetPosition(0),view.forward)>0,
     "Point-blank shots leave the player toward the contact");
   level.Step(.024f,false);
   Check(Vector3.Dot(nearby.GetPosition(1)-initialHead,view.forward)>.01f,
     "Player tracer's leading end travels toward the reticle");
   Check(Vector3.Dot(nearby.GetPosition(1)-view.position,view.forward)<.202f,
     "Point-blank tracer stays in front of its blocking surface");
   obstacle.SetActive(false);
   Object.Destroy(obstacle);
   level.Step(.08f,false);
   Check(!nearby.gameObject.activeSelf,"Spent player tracers are retired");
   for(int shot=0;shot<120&&level.Model.Phase==EncounterPhase.Combat;shot++){
    level.player.TryReturnToSpawn(level.boss.position+new Vector3(0,.2f,-2.5f),Quaternion.identity);
    level.view.transform.rotation=Quaternion.LookRotation(level.boss.position+Vector3.up*1.8f-level.view.transform.position);Physics.SyncTransforms();
    level.Fire();for(int f=0;f<17;f++)level.Step(.02f,false);
    if(shot%8==0)yield return null;
   }
   Check(level.Model.Phase==EncounterPhase.Won,"Actual projectile ray hits defeat integrated first boss");
   level.OpenConsole();level.Choose("Contain");level.ExitDemo();
   while(SoulbinderCampaignBridge.Active)yield return null;
   Check(player.gameObject.activeInHierarchy&&campaign.Victories==1&&campaign.ShowingStory,"Console decision restores original player and first aftermath");
   Check(!Object.FindFirstObjectByType<SoulbinderLevel>(),"New arena unloaded after victory");
   var frames=Frames();while(frames.MoveNext())yield return null;
   Check(campaign.ContinueStory(),"First aftermath opens an in-world relay task");
   var relay=ReviewFieldObjective("Outer ring relay");while(relay.MoveNext())yield return null;
   frames=Frames();while(frames.MoveNext())yield return null;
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
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.E));
   InputSystem.Update();
   var interactFrames=Frames(4);while(interactFrames.MoveNext())yield return null;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   Check(!campaign.FieldActive&&campaign.ShowingStory,name+" advances through the actual E interaction binding");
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
   Debug.Log("THREE_BOSS_ACCEPTANCE "+(failure??"PASS"));EditorApplication.Exit(failure==null?0:1);
  }
 }
}
