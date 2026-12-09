import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound37';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R47_SwordGrip.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];hilt=bpy.data.objects['S01_LeatherGrip'];rows=[];groups={g.index for g in body.vertex_groups if g.name.endswith('.L') and g.name.startswith(('wrist','finger'))}
for action,frame in [('R34_A01_SlowWalk',1),('R34_A01_SlowWalk',18),('R34_A02_Dash',24),('R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=hilt.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([hilt.matrix_world@v.co for v in me.vertices],[list(p.vertices) for p in me.polygons]);ev.to_mesh_clear();ev=body.evaluated_get(dg);me=ev.to_mesh();inside=[];near=0;sampled=0
 for v in me.vertices:
  if sum(g.weight for g in v.groups if g.group in groups)<.5:continue
  p=body.matrix_world@v.co;hit,n,i,d=tree.find_nearest(p);signed=(p-hit).dot(n);sampled+=1
  if signed<-.001:inside.append(-signed)
  if abs(signed)<.004:near+=1
 ev.to_mesh_clear();rows.append({'action':action,'frame':frame,'hand_vertices':sampled,'inside_hilt_over_1mm':len(inside),'maximum_depth_m':max(inside,default=0),'within_4mm_surface_vertices':near})
(out/'ContactCheck.json').write_text(json.dumps({'samples':rows,'scope':'Evaluated hand surface versus existing hilt nearest-normal vertex samples; no triangle or continuous-time proof. Gauntlet and runtime attack direction not included.'},indent=2));print(rows)
