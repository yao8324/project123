"""Coherent sleeve trims and elbow volume, preserving smooth forged surfaces."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/JointRound61';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R69_HingedShoulders.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';changed=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith(('R54_Forearm_','R65_UpperArm_','R65_Elbow_')):continue
 side='L' if sum(v.co.x for v in o.data.vertices)>0 else 'R';upper=o.name.startswith('R65_UpperArm_');elbow=o.name.startswith('R65_Elbow_');a=r.data.bones[('upperarm01.' if upper else 'lowerarm01.')+side].head_local.copy();b=r.data.bones[('lowerarm01.' if upper else 'wrist.')+side].head_local.copy();axis=b-a;length=axis.length;axis.normalize()
 for v in o.data.vertices:
  p=o.matrix_world@v.co;t=(p-a).dot(axis)/length;radial=p-(a+axis*t*length)
  if upper:nt=.27+(t-.24)*(.55/.67);scale=1.12
  elif elbow:nt=.015+(t-.015)*.62;scale=1.28
  else:nt=.15+(t-.025)*(.81/.935);scale=1.12
  v.co=o.matrix_world.inverted()@(a+axis*nt*length+radial*scale)
 changed.append(o.name)
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces);ev.to_mesh_clear()
for name in changed:
 o=bpy.data.objects[name];o.vertex_groups.clear()
 for v in o.data.vertices:
  h,n,f,d=tree.find_nearest(v.co);ids=faces[f];factors=[1/max(.001,(pts[i]-h).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,val in weights[vi].items():ws[key]=ws.get(key,0)+w/total*val
  for key,w in ws.items():
   g=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);g.add([v.index],w,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R70_JointClearance.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R69_HingedShoulders.blend','modified':changed,'method':'Coherent axial shortening near elbow and radial forging volume; skin weights resampled at modified surfaces; clips retained, no per-vertex collision push','scope':'Candidate; motion and visual verification pending'},indent=2));print('R70',len(changed))
