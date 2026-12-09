"""Route jump windup through front/upper space, clear of rear wing roots."""
import bpy,math,json
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/MotionRound58';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R66_ForgedWings.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';action=bpy.data.actions['R34_A03_JumpAttack'];r.animation_data.action=action
# Preserve all other authored curves, including root travel, wing folds and grip fingers.
keys=[(1,(.35,0,-1),(.35,0,-1),0),(10,(.6,.55,.4),(-.4,.35,.85),.6),(22,(.6,.55,.4),(-.4,.35,.85),1),(36,(.6,.55,.4),(-.4,.35,.85),1),(48,(.25,.85,-.25),(.05,.8,-.6),1),(60,(.3,.5,-.8),(.05,.65,-.75),1),(80,(.35,0,-1),(.35,0,-1),0),(98,(.35,0,-1),(.35,0,-1),0)]
def sample(frame):
 for a,b in zip(keys,keys[1:]):
  if frame<=b[0]:
   t=max(0,min(1,(frame-a[0])/(b[0]-a[0])));t=t*t*(3-2*t)
   return Vector(a[1]).lerp(Vector(b[1]),t),Vector(a[2]).lerp(Vector(b[2]),t),a[3]+(b[3]-a[3])*t
 return Vector(keys[-1][1]),Vector(keys[-1][2]),0
# Read every original frame before modifying keys to avoid cumulative interpolation changes.
blade=bpy.data.objects['S01_DiamondSectionBlade'];grip=bpy.data.objects['S01_LeatherGrip'];gc=sum((grip.matrix_world@v.co for v in grip.data.vertices),Vector())/len(grip.data.vertices);bp=[blade.matrix_world@v.co for v in blade.data.vertices];blade_axis=(max(bp,key=lambda p:(p-gc).length)-gc).normalized()
original={}
for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
 s.frame_set(frame);bpy.context.view_layer.update();original[frame]={n:r.pose.bones[n].matrix.to_quaternion().copy() for n in ['upperarm01.L','lowerarm01.L','wrist.L']}
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,_ in mods:m.show_viewport=False
for frame in original:
 s.frame_set(frame);bpy.context.view_layer.update();up,low,blend=sample(frame)
 spine=r.pose.bones['spine03'];torso=spine.matrix.to_quaternion()@spine.bone.matrix_local.to_quaternion().inverted()
 bt=max(0,min(1,(frame-36)/12));bt=bt*bt*(3-2*bt);sword=Vector((.05,.10,1)).lerp(Vector((.05,.9,-.7)),bt)
 for name,direction in [('upperarm01.L',up),('lowerarm01.L',low),('wrist.L',sword)]:
  b=r.pose.bones[name];rest=b.bone.matrix_local.to_quaternion();axis=blade_axis if name=='wrist.L' else b.bone.tail_local-b.bone.head_local;target=torso@axis.normalized().rotation_difference(direction.normalized())@rest;q=original[frame][name].slerp(target,blend);m=q.to_matrix().to_4x4();m.translation=b.matrix.translation;b.matrix=m;bpy.context.view_layer.update();b.keyframe_insert('rotation_quaternion',frame=frame,group=name)
for m,shown in mods:m.show_viewport=shown
s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R67_FrontJumpWindup.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R66_ForgedWings.blend','action':action.name,'modified_bones':['upperarm01.L','lowerarm01.L','wrist.L'],'frames':len(original),'scope':'New front/upper sword-arm windup and downward follow-through; grip, wings, locomotion and root curves retained. Collision and visual review pending.'},indent=2))
s.cycles.samples=20;s.render.resolution_x=1100;s.render.resolution_y=1300;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=4.1
body=bpy.data.objects['R28_ContinuousBlackBody']
for frame in [22,36,48]:
 s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();c=sum((body.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();shift=c-Vector((0,0,1.15))
 for o in s.objects:
  if o.type=='LIGHT':o.location+=shift
 s.camera.location=c+Vector((2.6,8,.4));s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/('Jump'+str(frame)+'.png'));bpy.ops.render.render(write_still=True)
 for o in s.objects:
  if o.type=='LIGHT':o.location-=shift
print('R67_COMPLETE')
