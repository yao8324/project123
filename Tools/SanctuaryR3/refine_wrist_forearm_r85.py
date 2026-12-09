"""R85: bounded jump wrist articulation and anatomical forearm flexion clearance."""
import bpy,math,json,ast,os
from pathlib import Path
from mathutils import Vector,Quaternion
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WristForearmRound76';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R84_ForgedChest.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects};render('Before_Front');render('Before_Jump',True,'R34_A03_JumpAttack',13)
# Read all authored wrist samples before rewriting; retain the finger curl and sword attachment.
a=bpy.data.actions['R34_A03_JumpAttack'];r.animation_data.action=a;r.data.pose_position='POSE';original={};raw={}
for f in range(int(a.frame_range[0]),int(a.frame_range[1])+1):
 s.frame_set(f);bpy.context.view_layer.update();q=r.pose.bones['wrist.L'].matrix_basis.to_quaternion();sw,tw=q.to_swing_twist('Y');original[f]=[math.degrees(sw.angle),math.degrees(tw)]
 sw=Quaternion().slerp(sw,min(1,math.radians(38)/max(1e-8,sw.angle)));tw=max(-math.radians(70),min(math.radians(70),tw));raw[f]=sw@Quaternion((0,1,0),tw)
# Smooth a three-frame local window and use linear quaternion keys to avoid component overshoot.
for f,q in raw.items():
 prev=raw.get(f-1,q);nxt=raw.get(f+1,q);q=q.slerp(prev.slerp(nxt,.5),.35)
 s.frame_set(f);b=r.pose.bones['wrist.L'];b.rotation_mode='QUATERNION';b.rotation_quaternion=q;b.keyframe_insert('rotation_quaternion',frame=f,group=b.name)
for layer in a.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for c in bag.fcurves:
    if c.data_path=='pose.bones["wrist.L"].rotation_quaternion':
     for k in c.keyframe_points:k.interpolation='LINEAR'
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();changed=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R54_Forearm_'):continue
 side='L' if '_L_' in o.name else 'R';start=r.data.bones['lowerarm01.'+side].head_local;end=r.data.bones['wrist.'+side].head_local;axis=end-start
 for v in o.data.vertices:
  t=(v.co-start).dot(axis)/axis.length_squared;q=max(0,1-t/.70);v.co+=axis*(.22*q)
 if o.name.endswith('_SteelBack'):
  o.data.materials.clear();o.data.materials.append(bpy.data.materials['R3_Armor_IvoryEnamel'])
 changed.append(o.name)
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces);ev.to_mesh_clear()
for name in changed:
 o=bpy.data.objects[name];o.vertex_groups.clear()
 for v in o.data.vertices:
  h,n,fi,d=tree.find_nearest(v.co)
  # Move the inner shell outside the anatomical surface; retain existing raised ornament offset.
  if (v.co-h).dot(n)<.008:v.co=h+n*.008
  ids=faces[fi];factors=[1/max(.001,(pts[i]-h).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,f in zip(ids,factors):
   for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R85_WristClearance.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R84_ForgedChest.blend','changed_forearm_meshes':changed,'wrist_action':a.name,'wrist_bone':'wrist.L','original_wrist_angles_degrees':original,'swing_cap_degrees':38,'twist_cap_degrees':70,'source_body_changed':False,'scope':'Candidate; independent motion, grip and Unity checks required.'},indent=2))
render('After_Front');render('After_Jump',True,'R34_A03_JumpAttack',13);render('Strike_Check',True,'R34_A03_JumpAttack',48)
print('R85_COMPLETE',len(changed),flush=True)
