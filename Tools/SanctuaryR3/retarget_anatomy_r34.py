"""Retarget actual R3 locomotion to continuous R33 anatomy, retaining new rest proportions."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/AnatomyRound24';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'))
old=bpy.data.objects['Paladin_R3_Rig'];s=bpy.context.scene;fps=s.render.fps
mapping={'root':'Pelvis','spine03':'Spine','head':'Head'}
for newside,oldside in [('L','R'),('R','L')]:
 for n,a in [('upperarm01','UpperArm'),('lowerarm01','Forearm'),('wrist','Hand'),('upperleg01','Thigh'),('lowerleg01','Shin'),('foot','Foot')]:mapping[n+'.'+newside]=a+'.'+oldside
samples={}
for name in ['A01_SlowWalk','A02_Dash','A03_JumpAttack']:
 old.animation_data.action=bpy.data.actions[name];a=old.animation_data.action;rows=[]
 for frame in range(int(a.frame_range[0]),int(a.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update();row={}
  for target,source in mapping.items():
   b=old.pose.bones[source];delta=b.matrix.to_quaternion()@b.bone.matrix_local.to_quaternion().inverted()
   row[target]=(delta.copy(),(b.matrix.translation-b.bone.head_local).copy())
  rows.append(row)
 samples[name]=rows
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R33_Proportions.blend'))
s=bpy.context.scene;o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];r.animation_data_create();s.render.fps=fps
sub=next(m for m in o.modifiers if m.type=='SUBSURF');sub.show_viewport=False
ordered=sorted(mapping,key=lambda n:len(r.pose.bones[n].parent_recursive))
base=[v.co.copy() for v in o.data.vertices];edges=[tuple(e.vertices) for e in o.data.edges];lengths=[(base[a]-base[b]).length for a,b in edges]
footgroups={g.index for g in o.vertex_groups if g.name.startswith(('foot.','toe'))}
footindices=[v.index for v in o.data.vertices if sum(g.weight for g in v.groups if g.group in footgroups)>.5]
reports=[]
for name,rows in samples.items():
 action=bpy.data.actions.new('R34_'+name);action.use_fake_user=True;r.animation_data.action=action
 for b in r.pose.bones:b.rotation_mode='QUATERNION';b.matrix_basis.identity()
 maxstretch=0;minfoot=99;maxlift=0
 for frame,row in enumerate(rows,1):
  s.frame_set(frame)
  for b in r.pose.bones:b.matrix_basis.identity()
  bpy.context.view_layer.update()
  for target in ordered:
   b=r.pose.bones[target];delta,shift=row[target];q=delta@b.bone.matrix_local.to_quaternion();m=q.to_matrix().to_4x4();m.translation=b.matrix.translation
   if target=='root':m.translation=b.bone.head_local+shift
   b.matrix=m;bpy.context.view_layer.update()
  ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh();low=min(mesh.vertices[i].co.z for i in footindices);ev.to_mesh_clear()
  # Keep grounded clips in contact; preserve the jump clip's authored airborne height.
  if name!='A03_JumpAttack' or low<0:
   b=r.pose.bones['root'];m=b.matrix.copy();m.translation.z-=low;b.matrix=m;bpy.context.view_layer.update()
  ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh();minfoot=min(minfoot,min(mesh.vertices[i].co.z for i in footindices));maxlift=max(maxlift,min(mesh.vertices[i].co.z for i in footindices))
  stretch=max((mesh.vertices[a].co-mesh.vertices[b].co).length/max(l,1e-8) for (a,b),l in zip(edges,lengths));maxstretch=max(maxstretch,stretch)
  assert all(math.isfinite(c) for v in mesh.vertices for c in v.co);ev.to_mesh_clear()
  for target in ordered:
   b=r.pose.bones[target];b.keyframe_insert('rotation_quaternion',frame=frame,group=target);b.keyframe_insert('location',frame=frame,group=target)
 reports.append({'action':action.name,'frames':len(rows),'min_sampled_foot_height_m':minfoot,'max_sampled_foot_height_m':maxlift,'max_edge_stretch':maxstretch})
sub.show_viewport=True
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_start=1;s.frame_end=67;s.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R34_AnimatedAnatomy.blend'))
(out/'RetargetCheck.json').write_text(json.dumps({'fps':fps,'mapping':mapping,'actions':reports,'source_body':'Paladin_R33_Proportions.blend','source_animation':'Paladin_R3_Animated.blend','scope':'Body-only migration; no armor/wings/weapon, no runtime replacement; surface self-intersection and stance foot sliding still require review'},indent=2));print('R34_RETARGET',reports)
# Actual pose evidence for the three imported actions, without armor hiding joints.
s.cycles.samples=20;s.render.resolution_x=900;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.camera.data.ortho_scale=3.2
for name,frame in [('A01_SlowWalk',18),('A02_Dash',24),('A03_JumpAttack',48)]:
 r.animation_data.action=bpy.data.actions['R34_'+name];s.frame_set(frame);bpy.context.view_layer.update()
 center=o.matrix_world@r.pose.bones['root'].head;center.z=max(1.1,center.z)
 s.camera.location=center+Vector((3,6,.35));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
