import bpy,math,json
from pathlib import Path
from mathutils import Vector,Quaternion
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArticulationRound59';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R67_FrontJumpWindup.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST'
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for side in ['L','R']:
 src=r.data.edit_bones['upperarm01.'+side];b=r.data.edit_bones.new('R68_Pauldron.'+side);b.head=src.head;b.tail=src.tail;b.roll=src.roll;b.parent=src.parent;b.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT');bound=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('R53_','R44_')):
  side='L' if sum((o.matrix_world@v.co).x for v in o.data.vertices)>0 else 'R';o.vertex_groups.clear();o.vertex_groups.new(name='R68_Pauldron.'+side).add(list(range(len(o.data.vertices))),1,'REPLACE');bound.append(o.name)
caps={side:[o.matrix_world@v.co for o in s.objects if o.type=='MESH' and o.name in bound and ('R68_Pauldron.'+side) in o.vertex_groups for v in o.data.vertices] for side in ['L','R']}
body=bpy.data.objects['R28_ContinuousBlackBody'];corrections=[]
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,_ in mods:
 if m not in list(body.modifiers):m.show_viewport=False
r.data.pose_position='POSE'
for action in [a for a in bpy.data.actions if a.name.startswith('R34_')]:
 r.animation_data.action=action
 for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update();sp=r.pose.bones['spine03'];torso=sp.matrix.to_quaternion()@sp.bone.matrix_local.to_quaternion().inverted()
  ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
  for side in ['L','R']:
   arm=r.pose.bones['upperarm01.'+side];b=r.pose.bones['R68_Pauldron.'+side];delta=torso.inverted()@arm.matrix.to_quaternion()@arm.bone.matrix_local.to_quaternion().inverted();limited=Quaternion().slerp(delta,.25);q=torso@limited@b.bone.matrix_local.to_quaternion();m=q.to_matrix().to_4x4();lift=min(1,abs(delta.angle)/1.57);m.translation=arm.matrix.translation+torso@Vector(((1 if side=='L' else -1)*.085*lift,.025*lift,.075*lift));base=m.translation.copy()
   for iteration in range(12):
    skin=m@b.bone.matrix_local.inverted();worst=0;push=Vector()
    for p in caps[side]:
     point=skin@p;hit,n,idx,dist=tree.find_nearest(point);deficit=.004-(point-hit).dot(n)
     if deficit>worst:worst=deficit;push=n*(deficit+.001)
    if worst<=0:break
    m.translation+=push
   corrections.append({'action':action.name,'frame':frame,'side':side,'translation_m':(m.translation-base).length,'residual_deficit_m':max(0,worst)})
   b.matrix=m;b.rotation_mode='QUATERNION';b.keyframe_insert('rotation_quaternion',frame=frame,group=b.name);b.keyframe_insert('location',frame=frame,group=b.name)
for m,shown in mods:m.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R68_IndependentShoulders.blend'))
(out/'ShoulderClearance.json').write_text(json.dumps(corrections,indent=2))
(out/'Articulation.json').write_text(json.dumps({'source':'Paladin_R67_FrontJumpWindup.blend','bones_added':['R68_Pauldron.L','R68_Pauldron.R'],'bound_meshes':bound,'response':'25% of arm rotation relative to torso, up to 75mm lift and 85mm outward slide, 25mm forward slide','scope':'Candidate; collision and visual verification pending'},indent=2));print('R68_BOUND',len(bound))
