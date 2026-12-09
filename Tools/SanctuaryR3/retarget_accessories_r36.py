"""Transfer authored folded/deployed wing and cloth motion to the R36 anatomical rig."""
import bpy,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound26'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'))
s=bpy.context.scene;old=bpy.data.objects['Paladin_R3_Rig'];old.data.pose_position='POSE'
for o in s.objects:
 for mod in o.modifiers:
  mod.show_viewport=False
names=[b.name for b in old.data.bones if b.name.startswith(('Wing','Feather','Cloth'))];samples={}
for name in ['A01_SlowWalk','A02_Dash','A03_JumpAttack']:
 a=bpy.data.actions[name];old.animation_data.action=a;rows=[]
 for frame in range(int(a.frame_range[0]),int(a.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update()
  rows.append({n:old.pose.bones[n].matrix.to_quaternion()@old.data.bones[n].matrix_local.to_quaternion().inverted() for n in names})
 samples[name]=rows;print('SOURCE_SAMPLED',name,flush=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R36_FittedAnimated.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';ordered=sorted(names,key=lambda n:len(r.pose.bones[n].parent_recursive));mods=[]
for o in s.objects:
 for m in o.modifiers:
  mods.append((m,m.show_viewport));m.show_viewport=False
report=[]
for name,rows in samples.items():
 a=bpy.data.actions['R34_'+name];r.animation_data.action=a;spans=[]
 for frame,row in enumerate(rows,1):
  s.frame_set(frame)
  for n in names:r.pose.bones[n].matrix_basis.identity()
  bpy.context.view_layer.update()
  for n in ordered:
   b=r.pose.bones[n];q=row[n]@b.bone.matrix_local.to_quaternion();m=q.to_matrix().to_4x4();m.translation=b.matrix.translation;b.matrix=m;b.rotation_mode='QUATERNION';bpy.context.view_layer.update()
   b.keyframe_insert('rotation_quaternion',frame=frame,group=n);b.keyframe_insert('location',frame=frame,group=n)
  spans.append(abs(r.pose.bones['WingWrist.R'].tail.x-r.pose.bones['WingWrist.L'].tail.x))
 print('TARGET_BAKED',name,flush=True)
 report.append({'action':a.name,'frames':len(rows),'accessory_bones_keyed':len(names),'wing_wrist_horizontal_span_min_m':min(spans),'wing_wrist_horizontal_span_max_m':max(spans)})
for m,state in mods:m.show_viewport=state
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_start=1;s.frame_end=67;s.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R36_FittedAnimated.blend'))
(out/'AccessoryMotion.json').write_text(json.dumps(report,indent=2));print('R36_ACCESSORIES',report)
s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1300;s.render.resolution_percentage=100
for name,frame,scale in [('A01_SlowWalk',1,4.2),('A02_Dash',24,6.9),('A03_JumpAttack',48,6.9)]:
 r.animation_data.action=bpy.data.actions['R34_'+name];s.frame_set(frame);bpy.context.view_layer.update();center=r.pose.bones['root'].matrix.translation.copy();center.z+=.2
 s.camera.data.ortho_scale=scale;s.camera.location=center+Vector((2,8,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler()
 # Move studio lights with the leap for readable material inspection.
 offsets=[]
 for light in [o for o in s.objects if o.type=='LIGHT']:
  offsets.append((light,light.location.copy()));light.location+=Vector((center.x,center.y,max(0,center.z-1.4)))
 s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
 for light,loc in offsets:light.location=loc
