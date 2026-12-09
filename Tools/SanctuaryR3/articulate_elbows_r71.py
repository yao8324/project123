"""Rigid elbow cups carried by a bisecting joint, with bounded sliding clearance."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ElbowRound62';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R70_LateralCouters.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';bound=[]
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for side in ['L','R']:
 src=r.data.edit_bones['lowerarm01.'+side];b=r.data.edit_bones.new('R71_Elbow.'+side);b.head=src.head;b.tail=src.tail;b.roll=src.roll;b.parent=src.parent;b.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R70_Elbow_'):
  side='L' if '_L_' in o.name else 'R';o.vertex_groups.clear();o.vertex_groups.new(name='R71_Elbow.'+side).add(list(range(len(o.data.vertices))),1,'REPLACE');bound.append(o.name)
# Include shell thickness in samples, while leaving each cup as a rigid shape.
for name in bound:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for mod in list(o.modifiers):
  if mod.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=mod.name)
# Keep the couter on the outside of the bend: narrower rigid sector and shorter axial lips.
for name in bound:
 o=bpy.data.objects[name];side='L' if '_L_' in name else 'R';a=r.data.bones['lowerarm01.'+side].head_local.copy();b=r.data.bones['wrist.'+side].head_local.copy();axis=(b-a).normalized();front=Vector((0,1,0));front=(front-axis*front.dot(axis)).normalized();across=axis.cross(front);mid=math.pi/2 if side=='L' else -math.pi/2
 for v in o.data.vertices:
  z=(v.co-a).dot(axis);rad=v.co-a-axis*z;angle=math.atan2(rad.dot(across),rad.dot(front));delta=(angle-mid+math.pi)%math.tau-math.pi;angle=mid+delta*.65;v.co=a+axis*z*.85+(front*math.cos(angle)+across*math.sin(angle))*rad.length
caps={side:[o.matrix_world@v.co for o in s.objects if o.name in bound and ('_L_' if side=='L' else '_R_') in o.name for v in o.data.vertices] for side in ['L','R']}
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers if o!=body]
for m,_ in mods:m.show_viewport=False
records=[];r.data.pose_position='POSE'
for action in [a for a in bpy.data.actions if a.name.startswith('R34_')]:
 r.animation_data.action=action
 for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
  for side in ['L','R']:
   up=r.pose.bones['upperarm02.'+side];low=r.pose.bones['lowerarm01.'+side];b=r.pose.bones['R71_Elbow.'+side];uq=up.matrix.to_quaternion()@up.bone.matrix_local.to_quaternion().inverted();lq=low.matrix.to_quaternion()@low.bone.matrix_local.to_quaternion().inverted();shoulder=r.pose.bones['upperarm01.'+side];wrist=r.pose.bones['wrist.'+side];restmid=((low.bone.head_local-shoulder.bone.head_local).normalized()+(wrist.bone.head_local-low.bone.head_local).normalized()).normalized();posedmid=((low.matrix.translation-shoulder.matrix.translation).normalized()+(wrist.matrix.translation-low.matrix.translation).normalized()).normalized();restout=Vector((1 if side=='L' else -1,0,0));restout=(restout-restmid*restout.dot(restmid)).normalized();bend=-((shoulder.matrix.translation-low.matrix.translation).normalized()+(wrist.matrix.translation-low.matrix.translation).normalized());baseout=uq@restout;baseout=(baseout-posedmid*baseout.dot(posedmid)).normalized();blend=max(0,min(1,(bend.length-.08)/.35));posedout=baseout.lerp(bend.normalized() if bend.length>.001 else baseout,blend);posedout=(posedout-posedmid*posedout.dot(posedmid)).normalized();rb=Matrix((restout,restmid.cross(restout),restmid)).transposed();pb=Matrix((posedout,posedmid.cross(posedout),posedmid)).transposed();q=(pb@rb.inverted()).to_quaternion()@b.bone.matrix_local.to_quaternion();m=q.to_matrix().to_4x4();m.translation=low.matrix.translation;base=m.translation.copy()
   for iteration in range(8):
    skin=m@b.bone.matrix_local.inverted();worst=0;push=Vector()
    for p in caps[side]:
     pos=skin@p;hit,n,idx,d=tree.find_nearest(pos);deficit=.003-(pos-hit).dot(n)
     if deficit>worst:worst=deficit;push=n*(deficit+.001)
    if worst<=0:break
    proposal=m.translation+push;delta=proposal-base
    if delta.length>.045:proposal=base+delta.normalized()*.045
    m.translation=proposal
   records.append({'action':action.name,'frame':frame,'side':side,'slide_m':(m.translation-base).length,'sampled_deficit_m':max(0,worst)})
   b.rotation_mode='QUATERNION';b.matrix=m;b.keyframe_insert('rotation_quaternion',frame=frame,group=b.name);b.keyframe_insert('location',frame=frame,group=b.name)
for mod,shown in mods:mod.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R71_BisectorElbows.blend'))
(out/'Articulation.json').write_text(json.dumps({'source':'Paladin_R70_LateralCouters.blend','new_bones':['R71_Elbow.L','R71_Elbow.R'],'meshes':bound,'records':records,'scope':'Rigid joint bisector and at most45mm clearance slide; independent verification and visual review required.'},indent=2));print('R71_COMPLETE',len(bound),len(records),max(q['slide_m'] for q in records),max(q['sampled_deficit_m'] for q in records))
