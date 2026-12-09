import bpy,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound49';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R58_LayeredWings.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];feathers=[o for o in s.objects if o.type=='MESH' and o.name.startswith('R48Feather_') and len(o.name.split('_'))==4];rows=[]
for label,action,frame in [('Spread',None,1),('Walk','R34_A01_SlowWalk',1),('WalkMid','R34_A01_SlowWalk',18),('Dash','R34_A02_Dash',24),('JumpStart','R34_A03_JumpAttack',1),('JumpOpen','R34_A03_JumpAttack',48),('JumpEnd','R34_A03_JumpAttack',97)]:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);me=ev.to_mesh();bp=[body.matrix_world@v.co for v in me.vertices];tree=BVHTree.FromPolygons(bp,[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();points=[];penetration=[]
 for o in feathers:
  ev=o.evaluated_get(dg);me=ev.to_mesh()
  for v in me.vertices:
   p=o.matrix_world@v.co;assert all(math.isfinite(c) for c in p);points.append(p);hit,n,idx,d=tree.find_nearest(p);signed=(p-hit).dot(n)
   if signed<-.001:penetration.append(-signed)
  ev.to_mesh_clear()
 rows.append({'pose':label,'action':action,'frame':frame,'feather_meshes':len(feathers),'sampled_vertices':len(points),'width_m':max(p.x for p in points)-min(p.x for p in points),'minimum_above_body_feet_m':min(p.z for p in points)-min(p.z for p in bp),'maximum_above_body_head_m':max(p.z for p in points)-max(p.z for p in bp),'inside_body_over_1mm':len(penetration),'maximum_sampled_depth_m':max(penetration,default=0)});print(rows[-1],flush=True)
(out/'WingCheck.json').write_text(json.dumps({'samples':rows,'scope':'Merged feather surfaces, quills and veins versus body; no wing-wing, armor, weapon or frame collision proof and not full timeline'},indent=2))
