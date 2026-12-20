using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Core;
using System;
using System.Collections.Generic;
using System.IO;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
namespace ArcaneArchive.Soulbinder {
 public sealed partial class SoulbinderLevel : MonoBehaviour {
  public FirstPersonController player;
  public Camera view;
  public Transform boss;
  public GameObject[] minionModels;
  public Transform[] anchorLocks;
  public GameObject[] stairBarriers;
  public Transform console;
  public Font font;
  public Material violet, gold, red, cyan;
  public AudioClip castSound, hitSound, breakSound;
  public readonly EncounterModel Model=new EncounterModel();
  public SoulbinderActor[] Actors=new SoulbinderActor[5];
  public static readonly Vector3[] SpawnPoints={new Vector3(-7.8f,.15f,-1.2f),new Vector3(-5,.15f,-3),new Vector3(7.8f,.15f,-1.2f),new Vector3(-1.7f,.15f,8),new Vector3(1.7f,.15f,8)};
  public static readonly string[] Names={"砍刀兵","剑盾兵","弓箭手","重锤兵","幽灵"};
  public float Power => Combat ? Combat.Power : 0;
  public float Shield => Combat ? Combat.Guard : 100;
  public bool Paused {get;private set;}
  public bool Started {get;private set;}
  public bool ConsoleOpen {get;private set;}
  public bool Completed {get;private set;}
  bool CampaignMode=>ArcaneArchive.Core.SoulbinderCampaignBridge.Active;
  public bool Automated;
  public string SaveOverride;
  public string Message {get;private set;}="靠近并击碎紫色水晶，切断增援。击败缚魂者后前往北侧控制台。";
  public string SaveError {get;private set;}
  internal bool AtConsole => IsNearConsole;
  internal bool PendingSaveError => SaveError!=null && !continueUnsaved;
  public SoulbinderRecord Record {get;private set;}
  public int SimultaneousSpawnFrame {get;private set;}=-1;
  public float BattleTime=>Model.Time;
  readonly List<SoulArrow> arrows=new List<SoulArrow>();
  readonly List<Transient> effects=new List<Transient>();
  readonly HashSet<int> melee=new HashSet<int>();
  AudioSource audioSource;
  int heavyOwner=-1,lastBatch;
  float nextMelee;
  float pendingBoss,pendingPlayer,sweepAt,sweepClock,sweepProximity;
  Vector3 sweepFacing,magicAim;
  float magicClock,magicAt;
  bool magicReleased;
  LineRenderer[] magicWarnings;
  public int MagicVolleyCount {get;private set;}
  public int MagicBoltsFired {get;private set;}
  public int ActiveMagicBolts=>arrows.FindAll(a=>a.bossMagic).Count;
  public bool MagicCharging=>magicClock>0&&!magicReleased;
  bool focusPaused,terminalHandled,continueUnsaved;
  BossDefeatCinematic defeatShot;
  public bool DefeatPlaying => defeatShot && defeatShot.isActiveAndEnabled;
  internal bool CanSkipFight => CampaignMode && Started && !Completed && !ConsoleOpen &&
      !DefeatPlaying && Model.Phase != EncounterPhase.Won && Model.Phase != EncounterPhase.Lost;
  float elapsed,shakeUntil;
  SoulbinderMotion bossMotion;
  Vector3 cameraBase;
  string savePath=>string.IsNullOrWhiteSpace(SaveOverride)?Path.Combine(ArcaneArchive.Core.StorySlots.RunRoot,"soulbinder-v2.json"):ArcaneArchive.Core.LibraryDataPaths.SaveOverride("soulbinder-v2.json",SaveOverride);
  class SoulArrow {
   public Transform spirals;
   public GameObject visual;
   public Vector3 pos,velocity;
   public float life,damage,gravity,blastRadius;
   public bool bossMagic;
   public LineRenderer landingWarning;
  }
  class Transient {public GameObject obj;public float until;}
  void Start(){gameObject.AddComponent<LibraryAtmosphere>().Install(boss);gameObject.AddComponent<SoulbinderHallDetail>().Install(anchorLocks);
   audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;cameraBase=view.transform.localPosition;PrepareSwordShield();
   if(CampaignMode)gameObject.AddComponent<BossFightSkip>().Bind(() => CanSkipFight && !IsPaused, () => player.CursorIsLocked, SkipFight, font);
   Model.Reset();player.SetGameplayInputEnabled(false);player.SetCursorLocked(false);player.enabled=false;SoulbinderCheckpoint.Read(ArcaneArchive.Core.LibraryDataPaths.ReadPath(savePath),out var r,out var err);Record=r;SaveError=err;
   if(!CampaignMode)return;
   // Only a valid record belonging to the active run can bypass this encounter.
   if(ArcaneArchive.Core.SoulbinderCampaignBridge.SequentialStory && SoulbinderCheckpoint.Valid(r)){
    ContinueSaved();
    return;
   }
   Begin();
  }
  public bool Begin(bool skip=false){
   if(!Preflight(out string error)){Message=error;return false;}
   ClearBattle();Model.Reset(skip);Model.Begin();lastBatch=0;elapsed=shakeUntil=0;
   magicClock=0;magicAt=8;magicReleased=false;MagicVolleyCount=0;MagicBoltsFired=0;magicWarnings=null;
   sweepAt=6;sweepClock=0;sweepProximity=0;heavyOwner=-1;melee.Clear();nextMelee=0;pendingBoss=pendingPlayer=0;
   Started=true;Paused=false;Completed=false;ConsoleOpen=false;terminalHandled=false;continueUnsaved=false;SaveError=null;
   player.enabled=true;player.TryReturnToSpawn(new Vector3(0,.2f,-11.5f),Quaternion.identity);player.SetGameplayInputEnabled(true);player.SetCursorLocked(true);player.WaitForReleasedControls();ResetSwordShield();
   boss.gameObject.SetActive(true);boss.position=new Vector3(0,0,5.7f);boss.rotation=Quaternion.Euler(0,180,0);
   if(bossMotion==null)bossMotion=new SoulbinderMotion(boss,-1);
   bossMotion.Walk(0,0);
   foreach(var b in stairBarriers)b.SetActive(true);foreach(var a in anchorLocks)a.gameObject.SetActive(true);
   Message="五座召唤印将同时成形 · 准备战斗";return true;
  }
  public bool Preflight(out string error){
   error=null;if(!player||!view||!boss||minionModels==null||minionModels.Length!=5||anchorLocks==null||anchorLocks.Length!=3||!console){error="关卡配置缺失：未封门，请检查引用。";return false;}
   if(!Combat || !meleeCombat || !meleeCombat.loadout || !meleeCombat.view || !combatDefinition || !combatFont || !equipment){error="关卡缺少统一的剑盾配置。";return false;}
   for(int i=0;i<5;i++)if(!minionModels[i]||!NavMesh.SamplePosition(SpawnPoints[i],out var h,1,NavMesh.AllAreas)||Vector3.Distance(h.position,new Vector3(0,0,-11.5f))<6||StaticBlocked(h.position)){error="召唤落点不可用："+Names[i];return false;}
   return true;
  }
  public void ContinueSaved(){if(!SoulbinderCheckpoint.Valid(Record))return;ClearBattle();Model.Reset();Model.RestoreVictory();Started=true;Completed=false;terminalHandled=true;Paused=false;player.enabled=true;player.TryReturnToSpawn(new Vector3(0,.2f,9),Quaternion.identity);player.SetGameplayInputEnabled(true);player.SetCursorLocked(true);boss.gameObject.SetActive(false);foreach(var b in stairBarriers)b.SetActive(false);foreach(var a in anchorLocks)a.gameObject.SetActive(false);Message="战斗已结束 · 前往北侧控制台处理灵魂契约";}
  public void TogglePause()
  {
   if(!Started || Completed || ConsoleOpen || Model.Phase==EncounterPhase.Lost)return;
   if(Paused){equipment.Resume();return;}
   if(equipment.IsOpen)return;
   Paused=true;
   foreach(var a in Actors)if(a&&a.agent&&a.agent.isOnNavMesh)a.agent.isStopped=true;
   SetInput(false);
   equipment.Open();
  }
  internal void ResumeFromMenu()
  {
   Paused=false;
   SetInput(true);
  }
  void SetInput(bool active){player.enabled=active;player.SetGameplayInputEnabled(active);player.SetCursorLocked(active);player.WaitForReleasedControls();if(Combat)Combat.SuppressUntilReleased();}
  void OnApplicationFocus(bool hasFocus){if(Automated)return;if(!hasFocus&&Started&&!Paused&&!Completed&&!ConsoleOpen&&Model.Phase!=EncounterPhase.Lost){focusPaused=true;TogglePause();}else if(hasFocus&&focusPaused){focusPaused=false;Message="已暂停 · 点击继续后恢复战斗";}}
  void Update(){
   if(!player||!view||Automated||DefeatPlaying)return;
   if(TrackedView.Active)
   {
    TrackedView.Sample(view);
    if(ConsoleOpen && TrackedView.Cancelled){ReturnToHall();return;}
   }
   if(Started && Model.Phase==EncounterPhase.Lost && Keyboard.current?.enterKey.wasPressedThisFrame==true)
   {
    Begin(true);
    return;
   }
   if(Started&&!Completed&&!ConsoleOpen&&player.Bindings)
   {
    var controls=player.Bindings;
    bool menuPressed=!controls.SuppressInputThisFrame &&
        (TrackedView.Cancelled || controls.MenuAction.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame==true);
    if(equipment && equipment.IsOpen)
    {
     if(menuPressed)equipment.HandleEscape();
     else if(!controls.SuppressInputThisFrame && controls.EquipmentAction.WasPressedThisFrame())equipment.ToggleEquipment();
     if(combatHud)combatHud.Refresh();
     return;
    }
    if(menuPressed)TogglePause();
    if(CanFight && controls.EquipmentAction.WasPressedThisFrame()){equipment.ToggleEquipment();Combat.SuppressUntilReleased();}
   }
   if(combatHud)combatHud.Refresh();
   if(!Started||IsPaused||Completed||Model.Phase==EncounterPhase.Lost){HideConsoleGuide();return;}
   Step(Time.deltaTime,!Automated);
  }
  public void Step(float dt,bool input){
   if(dt<=0||IsPaused||Completed||DefeatPlaying)return;
   elapsed+=dt;
   for(int i=effects.Count-1;i>=0;i--)if(elapsed>=effects[i].until){if(effects[i].obj)Retire(effects[i].obj);effects.RemoveAt(i);}
   var previousPhase=Model.Phase;Model.Tick(dt,heavyOwner!=-1);if(previousPhase==EncounterPhase.Intro&&Model.Phase==EncounterPhase.Combat)Message="战斗开始 · 击败缚魂者";
   SyncActors();
   if(Model.Phase==EncounterPhase.Won||Model.Phase==EncounterPhase.Lost)HandleTerminal();
   if(Model.Phase==EncounterPhase.Intro){var p=player.transform.position;p.x=Mathf.Clamp(p.x,-2,2);p.z=Mathf.Clamp(p.z,-13,-10);if((p-player.transform.position).sqrMagnitude>.001f)player.TryReturnToSpawn(p,player.transform.rotation);Message="五类军团同时降临 · 成形前双方无敌";return;}
   if(Model.Phase==EncounterPhase.Won){if(!DefeatPlaying){PresentConsoleGuide();if(input)Interact();}return;}
   if(Model.Phase!=EncounterPhase.Combat)return;
   Combat.Tick(input ? Mathf.Min(player.PlayerDeltaTime,.1f) : dt, input);
   TickBoss(dt);
   for(int i=0;i<5;i++)if(Actors[i])Actors[i].Step(dt);
   TickArrows(dt);
   if(player.Dash)player.Dash.ConfirmPerfect();
   if(pendingBoss>0)impact.ConfirmHit();
   Model.Damage(pendingBoss,pendingPlayer);pendingBoss=pendingPlayer=0;
   if(Model.Phase==EncounterPhase.Won||Model.Phase==EncounterPhase.Lost)HandleTerminal();
   if(!ArcaneArchive.Core.TrackedView.Active)
    view.transform.localPosition=cameraBase+(elapsed<shakeUntil && ArcaneArchive.Core.WorldMergeSettings.ShakeEnabled?UnityEngine.Random.insideUnitSphere*.025f:Vector3.zero);
  }
  public bool TryAbsorb()=>Combat && Combat.TryAbsorb();
  void Interact(){
   var bindings=player.Bindings;
   if(ShowConsoleGuide&&IsNearConsole&&player.GameplayInputEnabled&&player.CursorIsLocked&&bindings&&
      !bindings.SuppressInputThisFrame&&bindings.InteractPressed)OpenConsole();
  }
  public void Fire(){if(Combat)Combat.TryFire();}
  public void FirePlayerBolt(float amount,bool empowered){
   Vector3 start=view.transform.position+view.transform.forward*.5f;
   Vector3 end=start+view.transform.forward*45;
   if(Physics.Raycast(view.transform.position,view.transform.forward,out var hit,45,~0,QueryTriggerInteraction.Collide)){
    end=hit.point;var target=hit.collider.GetComponent<SoulbinderTarget>();if(target)HitTarget(target.kind,amount,empowered,player.transform.position);
   }
   Beam(start,end,empowered?gold:cyan,empowered?.08f:.025f,.1f);Play(hitSound,.18f);
  }
  public void HitTarget(int kind,float damage,bool empowered,Vector3 attacker){
   if(Model.Phase!=EncounterPhase.Combat)return;
   if(kind==-1){pendingBoss+=damage;Ring(boss.position+.1f*Vector3.up,.65f,empowered?gold:violet,.18f);}
   else if(kind>=10){int a=kind-10;bool before=Model.Anchors[a];Model.DamageAnchor(a,damage);impact.ConfirmHit();if(before&&!Model.Anchors[a]){Combat.RestoreHealth(10);Message="水晶已击碎 · 切断一路增援 · 恢复10生命";Play(breakSound,.6f);Ring(anchorLocks[a].position,1.5f,gold,1);anchorLocks[a].gameObject.SetActive(false);SyncActors();}}
   else if(kind>=0&&kind<5&&Actors[kind]&&Model.Slots[kind]==SoulSlot.Alive){float before=Actors[kind].Health;Actors[kind].Hit(damage,empowered,attacker);if(Actors[kind].Health<before)impact.ConfirmHit();}
  }
  void SyncActors(){
   Vector3[] introPositions=null;
   if(Model.Phase==EncounterPhase.Intro&&lastBatch!=Model.BatchSerial){
    introPositions=new Vector3[5];bool valid=true;for(int i=0;i<5;i++)valid&=LegalSpawn(i,out introPositions[i]);
    for(int i=0;i<5;i++)for(int j=0;j<i;j++)if(Vector3.Distance(introPositions[i],introPositions[j])<1.3f)valid=false;
    if(!valid){ClearBattle();Model.Reset();Started=false;SetInput(false);foreach(var b in stairBarriers)b.SetActive(false);Message="开场落点被阻挡：五类召唤整批撤销，请重新进入。";return;}
   }
   if(lastBatch!=Model.BatchSerial){lastBatch=Model.BatchSerial;SimultaneousSpawnFrame=Time.frameCount;Play(castSound,.55f);}
   for(int i=0;i<5;i++){
    var slot=Model.Slots[i];
    if((slot==SoulSlot.Forming||slot==SoulSlot.Alive)&&!Actors[i]){
     Vector3 pos;bool legal=introPositions!=null;if(legal)pos=introPositions[i];else legal=LegalSpawn(i,out pos);if(!legal){Model.Remove(i);continue;}
     var go=new GameObject(Names[i]);go.transform.position=pos;var a=go.AddComponent<SoulbinderActor>();Actors[i]=a;a.Initialize(this,i,minionModels[i]);Ring(pos+Vector3.up*.04f,.9f,violet,1.5f);
    }
    if(slot==SoulSlot.Empty&&Actors[i]){Release(Actors[i].Index);Retire(Actors[i].gameObject);Actors[i]=null;}
    if(slot==SoulSlot.Forming&&Actors[i])Actors[i].UpdateSpawnPose();
   }
  }
  bool StaticBlocked(Vector3 p){foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.65f,p+Vector3.up*1.7f,.4f,~0,QueryTriggerInteraction.Ignore))if(!c.transform.IsChildOf(player.transform))return true;return false;}
  bool LegalSpawn(int i,out Vector3 p){
   p=SpawnPoints[i];for(int n=0;n<12;n++){
    var v=SpawnPoints[i]+new Vector3(Mathf.Sin(n*2.4f),0,Mathf.Cos(n*2.4f))*(n==0?0:.6f+n*.18f);
    if(!NavMesh.SamplePosition(v,out var h,.8f,NavMesh.AllAreas))continue;
    if(StaticBlocked(h.position))continue;
    if(Vector3.Distance(h.position,player.transform.position)<(Model.Phase==EncounterPhase.Intro?6:2.5f))continue;
    bool overlap=false;for(int j=0;j<5;j++)if(j!=i&&Actors[j]&&Vector3.Distance(h.position,Actors[j].transform.position)<1.3f)overlap=true;
    if(!overlap){p=h.position;return true;}
   }return false;
  }
  public bool Relocate(SoulbinderActor actor){if(!Model.Anchors[EncounterModel.Source[actor.Index]]||!LegalSpawn(actor.Index,out var p)){Model.Remove(actor.Index);return false;}actor.agent.Warp(p);Ring(p,.9f,violet,1.2f);return true;}
  public bool Acquire(int id,bool heavy){
   if(Model.Phase!=EncounterPhase.Combat)return false;
   if(heavy){if(Model.HeavyLocked||heavyOwner!=-1||Model.Time<6.3f)return false;heavyOwner=id;return true;}
   int max=Model.Cast==Invocation.Casting?1:2;
   if(elapsed<nextMelee||melee.Count>=max)return false;melee.Add(id);nextMelee=elapsed+.6f;return true;
  }
  public void Release(int id){melee.Remove(id);if(heavyOwner==id)heavyOwner=-1;}
  public void Hurt(float amount,Vector3 origin,bool unblockable=false,bool parryable=false,SoulbinderActor source=null){
   parryAttacker=source;
   Combat.ReceiveHit(amount,origin,!unblockable,-1,parryable);
   parryAttacker=null;
  }
  void TickBoss(float dt){
   if(elapsed<bossStaggerUntil){bossMotion.Walk(dt,0);return;}
   if(Model.Cast==Invocation.Casting){Message=Model.Channel?"群体召唤引导 · 2.4秒内造成180实际伤害可打断":"群体召唤 · 正在预约缺失军团";bossMotion.Cast(Model.CastTime,EncounterModel.SummonCastDuration,false);if(UnityEngine.Random.value<dt*3)Ring(boss.position+.06f*Vector3.up,1.8f,violet,.7f);return;}
   if(Model.Cast==Invocation.Stagger){bossMotion.Walk(dt,0);Message="召唤已打断 · 趁僵直攻击";return;}
   Vector3 to=player.transform.position-boss.position;to.y=0;
   if(magicClock>0){
    magicClock+=dt;
    bossMotion.Cast(magicClock,1.25f,false);
    if(!magicReleased){
     if(magicClock<.9f)magicAim=player.transform.position+Vector3.up*1.1f+Vector3.ClampMagnitude(player.ActualVelocity,6)*.25f;
     UpdateMagicWarnings();if(to.sqrMagnitude>.01f)boss.forward=to.normalized;
     Message="缚魂者 · 扇形魂弹蓄力 · 侧移、格挡或吞印";
     if(magicClock>=1.25f){magicReleased=true;MagicVolleyCount++;var origin=boss.position+Vector3.up*2;var direction=(magicAim-origin).normalized;
      for(int i=-1;i<=1;i++)ShootArrow(origin,Quaternion.AngleAxis(i*10,Vector3.up)*direction,true);
      Play(castSound,.5f);Message="三发魂弹 · 命中伤害14 · 可吞印";
     }
    }
    if(magicClock>=2.15f&&!arrows.Exists(a=>a.bossMagic)){magicClock=0;magicAt=elapsed+7;Release(6);}return;
   }
   if(sweepClock>0){sweepClock+=dt;if(sweepClock<.8f){sweepFacing=to.normalized;boss.forward=sweepFacing;}
    bossMotion.Cast(sweepClock,1.2f,true);
    if(sweepClock>=1.2f&&sweepClock-dt<1.2f){
     Ring(boss.position+.05f*Vector3.up,3.2f,red,.25f);
     bool InSweep(Vector3 offset)=>offset.magnitude<=3.2f&&Vector3.Dot(sweepFacing,offset.normalized)>=.5f;
     var dash=player.Dash;
     if(InSweep(to))Hurt(16,boss.position+Vector3.up*1.4f,false,true);
     else if(dash&&dash.CanCheckPerfect){
      var from=dash.StartPosition-boss.position;from.y=0;
      dash.ConsiderNearMiss(InSweep(from),false);
     }
    }
    if(sweepClock>=3){sweepClock=0;sweepAt=elapsed+6;Release(5);}return;
   }
   if(Model.Cast!=Invocation.Idle){bossMotion.Cast(EncounterModel.SummonCastDuration+Model.CastTime,EncounterModel.SummonCastDuration,false);return;}
   sweepProximity=to.magnitude<=3?sweepProximity+dt:0;
   if(sweepProximity>=.8f&&elapsed>=sweepAt&&Acquire(5,true)){sweepClock=.001f;sweepFacing=to.normalized;sweepWarning=Sector(boss.position,3.2f,to.normalized,120,red,1.2f);Message="近身横扫 · 后退或绕后";return;}
   if(to.magnitude>3&&to.magnitude<23&&elapsed>=magicAt&&BossSight()&&Acquire(6,true)){
    magicClock=.001f;magicReleased=false;magicAim=player.transform.position+Vector3.up*1.1f;magicWarnings=new LineRenderer[3];
    for(int i=0;i<3;i++){var go=new GameObject("Boss_Magic_Telegraph");var line=go.AddComponent<LineRenderer>();line.sharedMaterial=gold;line.positionCount=2;line.startWidth=line.endWidth=.035f;magicWarnings[i]=line;effects.Add(new Transient{obj=go,until=elapsed+1.25f});}
    UpdateMagicWarnings();Ring(boss.position+Vector3.up*2,.7f,violet,1.25f);Play(castSound,.3f);return;
   }
   if(to.sqrMagnitude>.01f)boss.rotation=Quaternion.RotateTowards(boss.rotation,Quaternion.LookRotation(to),dt*35);
   // Stay within central north lane; sampled navigation prevents crossing props.
   var desired=new Vector3(Mathf.Sin(elapsed*.18f)*2,0,3.5f+Mathf.Cos(elapsed*.13f)*1.5f);
   var previousPosition=boss.position;
   var step=Vector3.MoveTowards(previousPosition,desired,dt*.35f);
   if(NavMesh.SamplePosition(step,out var nav,.5f,NavMesh.AllAreas))boss.position=nav.position;
   bossMotion.Walk(dt,(boss.position-previousPosition)/dt);
  }
  bool BossSight(){var from=boss.position+Vector3.up*2;var delta=player.transform.position+Vector3.up*1.1f-from;return !Physics.Raycast(from,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)||hit.collider.transform.IsChildOf(player.transform);}
  void UpdateMagicWarnings(){if(magicWarnings==null)return;var origin=boss.position+Vector3.up*2;var direction=(magicAim-origin).normalized;for(int i=0;i<3;i++)if(magicWarnings[i]){magicWarnings[i].SetPosition(0,origin);magicWarnings[i].SetPosition(1,origin+Quaternion.AngleAxis((i-1)*10,Vector3.up)*direction*18);}}
  SoulSkullVisual skulls;
  public void ShootArrow(Vector3 origin,Vector3 direction,bool bossMagic=false){
   GameObject go;
   if(bossMagic){
    MagicBoltsFired++;
    skulls ??= new SoulSkullVisual();
    go=skulls.Create(origin,direction);
   }else{
    go=CreateArrowModel();
    go.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(direction));
   }
   go.name=bossMagic?"Boss_可吞印魂弹":"可吞印魂箭";
   arrows.Add(new SoulArrow{visual=go,spirals=bossMagic?go.transform.Find("Spirals"):null,pos=origin,velocity=direction.normalized*(bossMagic?11:8),life=bossMagic?4:6,damage=bossMagic?14:10,bossMagic=bossMagic});
  }
  internal GameObject CreateArrowModel(Transform parent=null){
   var arrow=new GameObject("魂箭");
   if(parent)arrow.transform.SetParent(parent,false);
   AddProjectilePart(arrow.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.036f,.036f,.59f),Quaternion.identity,gold);
   AddProjectilePart(arrow.transform,PrimitiveType.Cube,Vector3.forward*.31f,new Vector3(.085f,.03f,.085f),Quaternion.Euler(0,45,0),violet);
   AddProjectilePart(arrow.transform,PrimitiveType.Cube,Vector3.back*.24f,new Vector3(.11f,.035f,.12f),Quaternion.identity,violet);
   return arrow;
  }
  GameObject AddProjectilePart(Transform parent,PrimitiveType shape,Vector3 localPosition,Vector3 scale,Quaternion rotation,Material mat){
   var part=GameObject.CreatePrimitive(shape);var collider=part.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
   if(parent)part.transform.SetParent(parent,false);
   part.transform.SetLocalPositionAndRotation(localPosition,rotation);
   part.transform.localScale=scale;
   part.GetComponent<Renderer>().sharedMaterial=mat;
   return part;
  }
  internal void ThrowAtPlayer(Vector3 origin,bool fireball){
   Vector3 landing=player.transform.position;
   if(NavMesh.SamplePosition(landing,out var floor,1,NavMesh.AllAreas))landing=floor.position;
   Vector3 flat=landing-origin;float rise=flat.y;flat.y=0;
   float distance=Mathf.Max(.05f,flat.magnitude);
   float gravity=fireball?13:16;
   float speed=Mathf.Sqrt(gravity*distance*distance/(2*Mathf.Max(.05f,distance-rise)));
   float duration=distance/speed;
   Vector3 direction=flat.sqrMagnitude>.0025f?flat.normalized:view.transform.forward;
   Vector3 velocity=(direction+Vector3.up)*speed;
   float radius=fireball?1.1f:.5f;
   var visual=fireball?AddProjectilePart(null,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.42f,Quaternion.identity,red):CreateArrowModel();
   visual.name=fireball?"幽灵火球":"抛射魂箭";
   visual.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(velocity));
   var trail=visual.AddComponent<TrailRenderer>();trail.sharedMaterial=fireball?red:violet;trail.time=.2f;trail.startWidth=fireball?.28f:.05f;trail.endWidth=0;
   var marker=Sector(landing+Vector3.up*.04f,radius,Vector3.forward,360,red,duration+.05f);
   arrows.Add(new SoulArrow{visual=visual,pos=origin,velocity=velocity,life=duration,damage=fireball?15:10,
    gravity=gravity,blastRadius=fireball?radius:0,landingWarning=marker});
  }
  void TickArrows(float dt){for(int i=arrows.Count-1;i>=0;i--){var a=arrows[i];
    float step=Mathf.Min(dt,a.life);
    Vector3 gravity=Vector3.down*a.gravity;
    Vector3 delta=(a.velocity+.5f*gravity*step)*step;
    a.velocity+=gravity*step;
    if(a.landingWarning)a.landingWarning.enabled=Mathf.Repeat(a.life*5,1)>.28f;
    Vector3 closest=a.pos+delta*Mathf.Clamp01(Vector3.Dot(view.transform.position-a.pos,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
    bool remove=false;
    if(Combat.CanAbsorb(closest)){player.Dash.RegisterContact();Combat.AbsorbHit();Ring(closest,.4f,cyan,.3f);remove=true;}
    else{
     Vector3 body=player.transform.position+Vector3.up*1.05f;
     Vector3 source=a.pos;
     if(a.gravity>0)source=body-Vector3.ProjectOnPlane(a.velocity,Vector3.up).normalized;
     Vector3 nearBody=a.pos+delta*Mathf.Clamp01(Vector3.Dot(body-a.pos,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
     if(Vector3.Distance(nearBody,body)<.65f){Hurt(a.damage,source);remove=true;}
     else if(Physics.Raycast(a.pos,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)&&!hit.collider.GetComponent<SoulbinderActor>()&&!hit.collider.GetComponent<SoulbinderTarget>()){
      if(hit.collider.transform.IsChildOf(player.transform))Hurt(a.damage,source);
      delta=hit.point-a.pos;remove=true;
     }
     if(a.blastRadius>0&&(remove||a.life<=dt)){
      Vector3 impact=a.pos+delta;
      if(Vector3.Distance(impact,player.transform.position)<a.blastRadius)Hurt(a.damage,a.pos);
      Ring(impact+Vector3.up*.03f,a.blastRadius,red,.24f);
     }
    }
    CheckProjectileDodge(a,delta,step);
    a.pos+=delta;a.life-=dt;
    a.visual.transform.position=a.pos;
    if(a.gravity>0&&a.velocity.sqrMagnitude>.001f)a.visual.transform.rotation=Quaternion.LookRotation(a.velocity);
    if(a.bossMagic){
     if(a.spirals)a.spirals.Rotate(0,0,280*step);
     if(remove){
      for(int j=0;j<7;j++){
       float angle=j*Mathf.PI*2/7;
       Vector3 ray=a.visual.transform.rotation*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),-.4f);
       Beam(a.pos+.07f*ray,a.pos+(.26f+.06f*(j%3))*ray,j%2==0?cyan:violet,.021f,.09f+.018f*j);
      }
     }
    }
    if(remove||a.life<=0)RemoveArrow(i,a);
   }}
  void HandleTerminal(){if(terminalHandled)return;terminalHandled=true;Combat.SuppressUntilReleased();if(combatHud)combatHud.Hide();CancelMagic();bool won=Model.Phase==EncounterPhase.Won;
   foreach(var a in Actors)if(a){Ring(a.transform.position,1,violet,1.2f);Retire(a.gameObject);}Actors=new SoulbinderActor[5];
   foreach(var a in arrows){if(a.landingWarning)Retire(a.landingWarning.gameObject);Retire(a.visual);}arrows.Clear();melee.Clear();heavyOwner=-1;
   SetInput(false);
   if(won)
   {
    foreach(var fx in effects)Retire(fx.obj);
    effects.Clear();
    impact.ResetFeedback();
    Combat.EndCombat();
    HideConsoleGuide();
    Play(breakSound, .6f);
    defeatShot = BossDefeatCinematic.Play(view, boss, BossDefeatCinematic.Subject.Soulbinder, violet,
        null, FinishVictory, console);
   }
   else Message="你被军团击败 · 重试会重置锚点、军团和生命";
  }

  internal void SkipFight()
  {
   if (!CanSkipFight) return;
   terminalHandled = false;
   Paused = false;
   Model.RestoreVictory();
   HandleTerminal();
  }

  void FinishVictory()
  {
   boss.gameObject.SetActive(false);
   foreach(var barrier in stairBarriers)barrier.SetActive(false);
   foreach(var anchor in anchorLocks)anchor.gameObject.SetActive(false);
   Record=new SoulbinderRecord{bossDefeated=true};
   Save();
   Message="缚魂者已败 · 灵魂停止敌对 · 前往北侧控制台 [交互]";
   SetInput(true);
  }
  public bool Save(){continueUnsaved=false;bool ok=SoulbinderCheckpoint.Write(savePath,Record,out string e);SaveError=e;return ok;}
  public void Choose(string decision){if(Model.Phase!=EncounterPhase.Won||!(decision=="Contain"||decision=="Contract"))return;Record=new SoulbinderRecord{bossDefeated=true,decision=decision,assistTokens=decision=="Contract"?1:0};Save();Message=decision=="Contract"?"契约已建立 · 保留一次未来援助资格":"灵魂已安全收容"; Play(breakSound,.25f); Ring(player.transform.position + Vector3.forward*.6f, decision=="Contract"?.65f:1.8f,gold,1.2f);}
  public void ExitDemo(){if(!ConsoleOpen || Completed || Record==null||Record.decision=="Pending")return;if(SaveError!=null&&!continueUnsaved)return;
   if(ArcaneArchive.Core.SoulbinderCampaignBridge.SequentialStory && !ArcaneArchive.Core.StorySlots.TryRecord(ArcaneArchive.Core.StoryCheckpoint.Aftermath,0,false))
   {SaveError=ArcaneArchive.Core.StorySlots.SaveFailureMessage;return;}
   ConsoleOpen=false;Completed=true;SetInput(false);if(CampaignMode)ArcaneArchive.Core.SoulbinderCampaignBridge.Return(true);
  }
  public void AllowUnsaved(){continueUnsaved=true;}
  public void OpenConsole(){if(Model.Phase==EncounterPhase.Won && !DefeatPlaying){ConsoleOpen=true;HideConsoleGuide();SetInput(false);}}
  public void ReturnToHall(){ConsoleOpen=false;SetInput(true);}
  public void BackToMenu(){if(CampaignMode){if(!ArcaneArchive.Core.StorySlots.Flush()){SaveError=ArcaneArchive.Core.StorySlots.SaveFailureMessage;if(equipment)equipment.ShowCheckpointFailure();return;}ArcaneArchive.Core.SoulbinderCampaignBridge.Return(false);return;}ClearBattle();Message="靠近并击碎紫色水晶，切断增援。击败缚魂者后前往北侧控制台。";Started=false;Completed=false;ConsoleOpen=false;Paused=false;SetInput(false);}
  void Retire(GameObject obj){if(!obj)return;obj.SetActive(false);Destroy(obj);}
  void CancelMagic(){magicClock=0;magicReleased=false;if(magicWarnings!=null)foreach(var line in magicWarnings)if(line)Retire(line.gameObject);magicWarnings=null;}
  void ClearBattle(){if(DefeatPlaying)defeatShot.Cancel();HideConsoleGuide();CancelMagic();foreach(var a in Actors)if(a){a.gameObject.SetActive(false);Retire(a.gameObject);}Actors=new SoulbinderActor[5];foreach(var a in arrows)if(a.visual)Retire(a.visual);arrows.Clear();foreach(var e in effects)if(e.obj)Retire(e.obj);effects.Clear();}
  void OnDestroy(){foreach(var fill in menuButtonFills)if(fill)Destroy(fill);ClearBattle();skulls?.Release();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
  void Play(AudioClip clip,float volume){if(clip&&audioSource)audioSource.PlayOneShot(clip,volume);}
  public void Beam(Vector3 start,Vector3 end,Material mat,float width,float life){var go=new GameObject("秘文轨迹");var lr=go.AddComponent<LineRenderer>();lr.sharedMaterial=mat;lr.positionCount=2;lr.SetPosition(0,start);lr.SetPosition(1,end);lr.startWidth=lr.endWidth=width;effects.Add(new Transient{obj=go,until=elapsed+life});}
  public void Ring(Vector3 center,float radius,Material mat,float life){Sector(center,radius,Vector3.forward,360,mat,life);}
  public LineRenderer Sector(Vector3 center,float radius,Vector3 forward,float angle,Material mat,float life){
   var go=new GameObject("攻击预警");var lr=go.AddComponent<LineRenderer>();lr.sharedMaterial=mat;lr.startWidth=lr.endWidth=.045f;int n=48;lr.positionCount=n+3;
   for(int i=0;i<=n;i++)lr.SetPosition(i,center+Quaternion.AngleAxis(-angle/2+angle*i/n,Vector3.up)*forward*radius);
   lr.SetPosition(n+1,angle>=359?lr.GetPosition(0):center);lr.SetPosition(n+2,lr.GetPosition(0));effects.Add(new Transient{obj=go,until=elapsed+life});return lr;
  }
  GUIStyle label,heading,button,small;
  readonly Texture2D[] menuButtonFills=new Texture2D[3];
  void Styles()
  {
   if(label!=null)return;
   var paperColor=new Color(.94f,.89f,.79f);
   var universal = Resources.Load<Font>("WorldMerge/NotoSansCJKsc-Regular"); if (universal) font = universal;
   label=new GUIStyle(GUI.skin.label){font=font,fontSize=20,wordWrap=true};
   label.normal.textColor=paperColor;
   heading=new GUIStyle(label){fontSize=32};
   small=new GUIStyle(label){fontSize=15};
   button=new GUIStyle{font=font,fontSize=21,wordWrap=true,alignment=TextAnchor.MiddleCenter};
   menuButtonFills[0]=MenuButtonFill(new Color(.8f,.54f,.27f,.12f));
   menuButtonFills[1]=MenuButtonFill(BookPanelStyle.Hover);
   menuButtonFills[2]=MenuButtonFill(BookPanelStyle.Pressed);
   button.normal.background=menuButtonFills[0];
   button.hover.background=menuButtonFills[1];
   button.active.background=menuButtonFills[2];
   button.focused.background=menuButtonFills[1];
   button.normal.textColor=button.hover.textColor=button.active.textColor=button.focused.textColor=paperColor;
  }
  static Texture2D MenuButtonFill(Color fill)
  {
   var texture=new Texture2D(96,24,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
   for(int y=0;y<24;y++)for(int x=0;x<96;x++){
    var c=fill;
    c.a*=Mathf.Sin(Mathf.PI*x/95)*Mathf.Clamp01(Mathf.Min(y,23-y)*.35f);
    texture.SetPixel(x,y,c);
   }
   texture.Apply(false,true);
   return texture;
  }
  void Bar(Rect r,float ratio,Color c){GUI.color=new Color(.07f,.06f,.11f,.95f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(ratio),r.height),Texture2D.whiteTexture);GUI.color=Color.white;}
  void Panel(Rect r, BookPanelSize size = BookPanelSize.Large) => BookPanelStyle.Draw(r, size);
  bool Button(float x,float y,float w,string text)=>GUI.Button(new Rect(x,y,w,44),text,button);
  static void DimWorld()
  {
   var prior=GUI.color;
   GUI.color=new Color(.01f,.012f,.024f,.43f);
   GUI.DrawTexture(new Rect(0,0,1440,900),Texture2D.whiteTexture);
   GUI.color=prior;
  }
  void DrawSoulChoice()
  {
   string L(string zh,string en)=>ArcaneArchive.Core.LibraryLanguage.L(zh,en);
   bool error=SaveError!=null && !continueUnsaved;
   bool contract=Record?.decision=="Contract", contain=Record?.decision=="Contain";
   float h=error?562:440, y=(900-h)*.5f;
   DimWorld();
   Panel(new Rect(332,y,776,h));
   var title=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter};
   var note=new GUIStyle(label){alignment=TextAnchor.MiddleCenter,fontSize=18};
   GUI.Label(new Rect(405,y+57,630,55),L("残留的灵魂","The remaining soul"),title);
   GUI.Label(new Rect(405,y+111,630,48),contract ? L("契约已立。后续主线战斗生命降至 20% 时，灵魂会救你一次。","Bound. Once in a later story fight, at 20% HP the soul will save you.") :
    contain ? L("灵魂已在灯中安歇。","The soul rests in the lantern.") :
    L("让它在灯中安歇，还是与你同行？","Let it rest in the lamp, or take it with you?"),note);
   if(Button(405,y+175,300,(contain?"◆  ":"")+L("安置灵魂","Let it rest")))Choose("Contain");
   if(Button(735,y+175,300,(contract?"◆  ":"")+L("缔结契约","Form a pact")))Choose("Contract");
   float row=y+247;
   if(error){
    GUI.Label(new Rect(412,row,616,55),T("未保存：")+SaveError,small);
    if(Button(405,row+58,300,T("重试保存")))Save();
    if(Button(735,row+58,300,L("不保存，继续","Continue unsaved")))AllowUnsaved();
    row+=122;
   }
   GUI.enabled=(contain||contract) && !error;
   if(Button(510,row,420,CampaignMode?L("发送安全信号","Send the safety signal"):T("完成关卡并离场")))ExitDemo();
   GUI.enabled=true;
   if(Button(510,row+58,420,L("暂时离开","Step away")))ReturnToHall();
  }
  void OnGUI(){if(TrackedView.Active || !view || DefeatPlaying || (equipment && equipment.IsOpen))return;Styles();float sx=Screen.width/1440f,sy=Screen.height/900f;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(sx,sy,1));
   if(!Started){Panel(new Rect(410,195,620,510));GUI.Label(new Rect(455,230,540,60),T("缚魂者 · 五印同召 V3"),heading);GUI.Label(new Rect(455,310,530,95),T(Message),label);
    if(Button(455,430,530,T("进入大厅 · 开始完整关卡")))Begin();if(CampaignMode){if(Button(455,490,530,T("返回主菜单")))BackToMenu();}else if(Record!=null&&Button(455,490,530,T("继续已保存的战后进度")))ContinueSaved();GUI.Label(new Rect(455,565,530,100),T("WASD 移动 / Shift 冲刺 / 左键连斩 / 右键格挡、弹反和吞印\n1–4 技能 / I 装备 / E 交互 / Esc 暂停"),small);return;}
   if(Completed){Panel(new Rect(380,220,680,440));GUI.Label(new Rect(430,260,580,60),T("关卡完成"),heading);GUI.Label(new Rect(430,340,580,110),(Record.decision=="Contract"?T("你与灵魂建立契约。未来援助资格 ×1。"):T("你解除了敌对束缚，灵魂得到安全收容。"))+"\n"+(SaveError==null?T("进度已保存。"):T("本次选择未保存。")),label);if(Button(430,500,280,T("重新挑战")))Begin(true);if(Button(730,500,280,CampaignMode?T("返回主菜单"):T("返回主菜单")))BackToMenu();return;}
   if(ConsoleOpen){DrawSoulChoice();return;}
   if(Model.Phase==EncounterPhase.Lost)
   {
    DimWorld();
    Panel(new Rect(470,280,500,340));
    var center=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter};
    GUI.Label(new Rect(510,345,420,55),T("挑战失败"),center);
    if(Button(510,440,420,T("重新挑战")+" · Enter"))Begin(true);
    if(Button(510,500,420,T("返回主菜单")))BackToMenu();
    return;
   }
   if(Model.Phase==EncounterPhase.Won){ DrawConsoleGuide(sx,sy); return; }
   if(Model.Cast==Invocation.Casting){GUI.Label(new Rect(450,167,650,32),Model.Channel?T("引导中 · 伤害 ×1.25 · 180伤害打断"):T("群体召唤"),small);Bar(new Rect(450,201,540,6),Model.CastTime/EncounterModel.SummonCastDuration,new Color(.86f,.58f,1));}
   if(Model.Channel){GUI.Label(new Rect(450,211,650,28),T("打断进度 ")+(int)Model.InterruptProgress+" / 180",small);Bar(new Rect(450,241,540,6),Model.InterruptProgress/EncounterModel.InterruptThreshold,new Color(1,.7f,.2f));}
   for(int a=0;a<3;a++){GUI.Label(new Rect(35,(CanSkipFight?118:32)+a*30,280,28),new[]{T("西侧水晶 · 砍刀 / 剑盾"),T("东侧水晶 · 弓箭"),T("北侧水晶 · 重锤 / 幽灵")}[a]+(Model.Anchors[a]?"  "+(int)Model.AnchorHealth[a]:T("  已击碎")),small);}
   GUI.Label(new Rect(1190,35,220,40),T("军团 ")+Model.Occupied+" / 5",small);
   DrawConsoleGuide(sx,sy);
   if(Physics.Raycast(view.transform.position,view.transform.forward,out var aim,40,~0,QueryTriggerInteraction.Collide)){var t=aim.collider.GetComponent<SoulbinderTarget>();if(t&&t.kind>=0&&t.kind<5&&Actors[t.kind])GUI.Label(new Rect(590,480,500,40),T(Names[t.kind])+"  "+(int)Actors[t.kind].Health,small);}
  }
 }

}
