"""Fit armor against a sampled anatomical motion envelope, preserving native rig and topology."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound47';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R56_ArticulatedGauntlets.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];parts=[o for o in s.objects if o.type=='MESH' and o.name.startswith(('R56_',))]
# Remove static modifiers first so evaluated and editable topology correspond.
for o in parts:
 bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
original={o.name:[v.co.copy() for v in o.data.vertices] for o in parts}
poses=[(None,1),(bpy.data.actions['R34_A01_SlowWalk'],1),(bpy.data.actions['R34_A03_JumpAttack'],48)]
records=[]
for sweep in range(3):
 for action,frame in poses:
  r.data.pose_position='POSE' if action else 'REST'
  if action:r.animation_data.action=action
  s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
  trees=[tree]
  if action:
   hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(dg);hm=ev.to_mesh();trees.append(BVHTree.FromPolygons([hilt.matrix_world@v.co for v in hm.vertices],[list(f.vertices) for f in hm.polygons]));ev.to_mesh_clear()
  skin={b.name:(r.pose.bones[b.name].matrix@b.matrix_local.inverted()) if action else Matrix.Identity(4) for b in r.data.bones};moved=0;depth=0
  for o in parts:
   names={g.index:g.name for g in o.vertex_groups};forward=r.matrix_world.inverted()@o.matrix_world;back=forward.inverted();ev=o.evaluated_get(dg);mesh=ev.to_mesh();targets=[]
   assert len(mesh.vertices)==len(o.data.vertices),(o.name,len(mesh.vertices),len(o.data.vertices))
   for v in mesh.vertices:
    p=o.matrix_world@v.co;hits=[t.find_nearest(p) for t in trees];hit,n,idx,d=min(hits,key=lambda h:(p-h[0]).dot(h[1]));signed=(p-hit).dot(n)
    if signed<.0015:targets.append((v.index,hit+n*.002));depth=max(depth,.0015-signed)
   ev.to_mesh_clear()
   for index,target in targets:
    v=o.data.vertices[index];weights=[(skin[names[g.group]],g.weight) for g in v.groups if g.weight>1e-7];total=sum(w for m,w in weights)
    if total==0:continue
    matrix=Matrix([[sum(m[i][j]*w/total for m,w in weights) for j in range(4)] for i in range(4)])
    q=back@(matrix.inverted_safe()@(r.matrix_world.inverted()@target));delta=q-v.co
    if delta.length>.015:delta*=.015/delta.length
    v.co+=delta;moved+=1
   o.data.update()
  records.append({'sweep':sweep,'action':action.name if action else 'Rest','frame':frame,'corrected_vertices':moved,'max_clearance_deficit_m':depth});print('POSE',sweep,action.name if action else 'Rest',frame,moved,round(depth,4),flush=True)
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update()
drift={o.name:max((v.co-original[o.name][v.index]).length for v in o.data.vertices) for o in parts}
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R56_FittedGauntlets.blend'))
(out/'GauntletFitting.json').write_text(json.dumps({'source':'Paladin_R56_ArticulatedGauntlets.blend','sampled_poses':len(poses),'sweeps':3,'max_rest_vertex_displacement_m':drift,'records':records,'scope':'Sampled motion-envelope candidate. Verification required; not all frames or triangle collision proof.'},indent=2))

r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update()
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S02_','C01_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100
hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(bpy.context.evaluated_depsgraph_get());mm=ev.to_mesh();target=sum((hilt.matrix_world@v.co for v in mm.vertices),Vector())/len(mm.vertices);ev.to_mesh_clear()
for label,offset in [('GripOuter',(1,1,.45)),('GripInner',(-1,1,.45))]:
 s.camera.location=target+Vector(offset);s.camera.rotation_euler=(target-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.36;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)

for o in s.objects:
 if o.type=='MESH' and o.name.startswith('S01_'):o.hide_render=True
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();center=Vector((.49,.03,1.10));s.camera.location=center+Vector((2,1,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.32;s.render.filepath=str(out/'OpenHand.png');bpy.ops.render.render(write_still=True)
