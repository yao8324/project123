using UnityEngine;
using UnityEngine.AI;
namespace ArcaneArchive.Soulbinder {
 public sealed class SoulbinderActor:MonoBehaviour {
  public int Index {get;private set;}
  public float Health {get;private set;}
  public NavMeshAgent agent;
  SoulbinderLevel level;Transform visual;Vector3 originalPosition;float cooldown,windup,recovery,relocating,stuck;Vector3 lockedDirection,lastPosition;
  bool attacking,recoveringAttack,heavy,shieldBroken;float liveSince,guardTime,guardCooldown;
  LineRenderer attackWarning;
  SoulbinderMotion motion;
  Renderer[] surfaces;
  Material[] fadeMaterials;
  float previousAlpha=1;
  void LateUpdate()
  {
   if(!level || !level.view || surfaces==null)return;
   var eye=level.view.transform;
   var delta=transform.position+Vector3.up*1.46f-eye.position;
   float distance=delta.magnitude;
   float alpha=Vector3.Dot(eye.forward,delta)>-.15f?Mathf.Lerp(.16f,1,Mathf.SmoothStep(0,1,(distance-.39f)/1.12f)):1;
   if(Mathf.Abs(alpha-previousAlpha)<.012f && (alpha!=1 || previousAlpha==1))return;
   previousAlpha=alpha;
   if(fadeMaterials==null)
   {
    var all=new System.Collections.Generic.List<Material>();
    foreach(var surface in surfaces)
     foreach(var mat in surface.materials)
      if(mat)all.Add(mat);
    fadeMaterials=all.ToArray();
   }
   foreach(var mat in fadeMaterials)
   {
    if(!mat || !mat.HasProperty("_BaseColor") || !mat.HasProperty("_Surface"))continue;
    bool blend=alpha<1;
    mat.SetFloat("_Surface",blend?1:0);
    mat.SetInt("_SrcBlend",blend?5:1);
    mat.SetInt("_DstBlend",blend?10:0);
    mat.SetInt("_ZWrite",blend?0:1);
    if(blend)mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
    mat.renderQueue=blend?3000:2000;
    var color=mat.GetColor("_BaseColor");color.a=alpha;mat.SetColor("_BaseColor",color);
   }
  }
  void ReleaseFade(){if(fadeMaterials!=null)foreach(var mat in fadeMaterials)if(mat)Destroy(mat);}
  static readonly int[] LightHits={1,2,2,3,1};
  static readonly float[] Windup={SoulbinderMotion.Windup,1.1f,3,3,1.4f}, Recover={1.1f,1.2f,2.7f,2.2f,2};
  public void Initialize(SoulbinderLevel owner,int index,GameObject model){
   level=owner;Index=index;Health=owner.LightDamage*LightHits[index];heavy=index>=3;var facing=owner.player.transform.position-transform.position;facing.y=0;if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(facing);
   var go=Instantiate(model,transform);go.name=SoulbinderLevel.Names[index]+"_Visual";visual=go.transform;originalPosition=visual.localPosition;
   motion=new SoulbinderMotion(visual,index);
   surfaces=visual.GetComponentsInChildren<Renderer>();
   if(index==2)motion.SetDrawnArrow(level.CreateArrowModel(visual).transform);
   agent=gameObject.AddComponent<NavMeshAgent>();agent.radius=index==3?.6f:.42f;agent.height=2.2f;agent.speed=index==3?1.4f:2;agent.acceleration=8;agent.angularSpeed=180;agent.stoppingDistance=index==2?8:index==3?1.8f:1.4f;
   var capsule=gameObject.AddComponent<CapsuleCollider>();capsule.center=Vector3.up*1.1f;capsule.height=2.2f;capsule.radius=index==3?.65f:.5f;capsule.isTrigger=true;
   gameObject.AddComponent<SoulbinderTarget>().kind=index;lastPosition=transform.position;liveSince=owner.BattleTime;
  }
  public void Hit(float damage,bool empowered,Vector3 source){
   if(level.Model.Slots[Index]!=SoulSlot.Alive)return;
   if(Index==1&&!shieldBroken){
    if(empowered){shieldBroken=true;guardTime=0;CancelAttack();recovery=2;level.Ring(transform.position,1,level.gold,.5f);}
    else if(!attacking&&recovery<=0){
     var to=source-transform.position;to.y=0;
     if(Vector3.Dot(transform.forward,to.normalized)>.5f&&(guardTime>0||guardCooldown<=0)){
      if(guardTime<=0){guardTime=.42f;guardCooldown=2.8f;motion.Walk(0,0,true);}
      level.Ring(transform.position,.75f,level.gold,.18f);
      return;
     }
    }
   }
   Health-=damage;level.Ring(transform.position+Vector3.up*.06f,.55f,empowered?level.gold:level.cyan,.15f);
   if(Health<=0)
   {
    level.Model.Remove(Index);
    if(attackWarning)attackWarning.enabled=false;
    level.Release(Index);
    gameObject.SetActive(false);
    if(!ArcaneArchive.Core.WorldMergeSettings.ReducedMotion && level.Model.Phase==EncounterPhase.Combat)
    {
     foreach(var c in visual.GetComponentsInChildren<Collider>(true))c.enabled=false;
     visual.SetParent(level.transform,true);
     visual.gameObject.AddComponent<SoulRemnant>().Begin(level,Index,source);
    }
   }
  }
  internal void Interrupt(){if(Health<=0)return;CancelAttack();recovery=Mathf.Max(recovery,.5f);}
  void CancelAttack(){attacking=false;recoveringAttack=false;if(attackWarning)attackWarning.enabled=false;motion.Walk(0,0);level.Release(Index);if(agent&&agent.isOnNavMesh){agent.isStopped=true;agent.updatePosition=true;agent.updateRotation=true;}}
  internal void UpdateSpawnPose(){
   float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.5f,level.BattleTime-liveSince));
   visual.localPosition=originalPosition+Vector3.down*(2.7f*(1-progress));
  }
  public void Step(float dt){
   if(!gameObject.activeSelf||!agent||!agent.isOnNavMesh)return;
   bool alive=level.Model.Slots[Index]==SoulSlot.Alive;
   if(!alive){agent.isStopped=true;return;}
   visual.localPosition=originalPosition;cooldown-=dt;recovery-=dt;guardTime-=dt;guardCooldown-=dt;
   if(relocating>0){relocating-=dt;agent.isStopped=true;motion.Walk(dt,0);return;}
   if(guardTime>0){agent.isStopped=true;motion.Walk(dt,0,true);return;}
   var to=level.player.transform.position-transform.position;to.y=0;float distance=to.magnitude;
   if(attacking){agent.isStopped=true;windup-=dt;
    if((Index==2||Index==4)&&windup>.4f&&to.sqrMagnitude>.01f){lockedDirection=to.normalized;transform.rotation=Quaternion.LookRotation(lockedDirection);}
    if(attackWarning&&Index==3)attackWarning.enabled=Mathf.Repeat(windup*5,1)>.3f;
    motion.Attack(Mathf.Min(Windup[Index]-windup,Windup[Index]),Windup[Index]);
    if(windup<=0){
     if(Index==2||Index==4){
      var origin=Index==2?motion.BowPosition:motion.CastingHandPosition;
      level.ThrowAtPlayer(origin,Index==4);FinishAttack();
     }
     else {
      float range=Index==3?2.2f:SoulbinderMotion.Reach;
      bool InStrike(Vector3 offset)=>offset.magnitude<=range&&(Index==3||Vector3.Angle(lockedDirection,offset)<=SoulbinderMotion.HalfAngle);
      var dash=level.player.Dash;
      if(InStrike(to)&&Sight())
       level.Hurt(Index==3?20:Index==1?15:10,transform.position+Vector3.up*1.3f,Index==3,Index!=3,this);
      else if(dash&&dash.CanCheckPerfect){
       var from=dash.StartPosition-transform.position;from.y=0;
       dash.ConsiderNearMiss(InStrike(from)&&SightTo(dash.StartPosition),false);
      }
      FinishAttack();
     }
    }return;
   }
   if(recovery>0){
    agent.isStopped=true;
    if(recoveringAttack)motion.Attack(Windup[Index]+Mathf.Max(0,Recover[Index]-recovery),Windup[Index]);
    else motion.Walk(dt,0);
    return;
   }
   float threshold=Index==0?1.7f:Index==2?12:Index==4?6:Index==3?2.3f:2;
   float earliest=Index==0?4.5f:Index==1?5.7f:Index==2?5.1f:6.3f;
   bool canShoot=Index!=2||level.Model.Cast!=Invocation.Casting;
   if(cooldown<=0&&distance<=threshold&&level.BattleTime>=earliest&&canShoot&&Sight()){
    bool permit=Index==2||level.Acquire(Index,heavy);
    if(permit){attacking=true;windup=Windup[Index];lockedDirection=to.normalized;agent.isStopped=true;
     if(distance<.01f)lockedDirection=transform.forward;
     agent.updateRotation=false;transform.rotation=Quaternion.LookRotation(lockedDirection);
     motion.Attack(0,windup);
     if(Index==3)attackWarning=level.Sector(transform.position+Vector3.up*.04f,2.2f,Vector3.forward,360,level.red,windup);
     else if(Index==0||Index==1)attackWarning=level.Sector(transform.position+Vector3.up*.04f,SoulbinderMotion.Reach,lockedDirection,2*SoulbinderMotion.HalfAngle,level.gold,windup);
     return;}
   }
   agent.isStopped=false;
   motion.Walk(dt,agent.velocity);
   if(Index==2&&distance<5){var away=transform.position-to.normalized*3;if(NavMesh.SamplePosition(away,out var h,2,NavMesh.AllAreas))agent.SetDestination(h.position);}else agent.SetDestination(level.player.transform.position);
   if(distance>threshold&&Vector3.Distance(transform.position,lastPosition)<.004f)stuck+=dt;else stuck=0;
   lastPosition=transform.position;
   if(stuck>=5){stuck=0;CancelAttack();if(level.Relocate(this))relocating=1.2f;}
  }
  bool Sight()=>SightTo(level.player.transform.position);
  bool SightTo(Vector3 feet){var from=transform.position+Vector3.up*1.4f;var delta=feet+Vector3.up-from;return !Physics.Raycast(from,delta.normalized,out var h,delta.magnitude,~0,QueryTriggerInteraction.Ignore)||h.collider.GetComponent<ArcaneArchive.Player.FirstPersonController>();}
  void FinishAttack(){attacking=false;recoveringAttack=true;recovery=Recover[Index];cooldown=Index==2?2.7f:recovery+.5f;agent.updateRotation=true;level.Release(Index);}
  void OnDisable(){if(attackWarning)attackWarning.enabled=false;}
  void OnDestroy(){ReleaseFade();if(level)level.Release(Index);}
 }
}
