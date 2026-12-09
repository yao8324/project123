import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound48';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R57_RigidThumb.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];hilt=bpy.data.objects['S01_LeatherGrip'];parts=[o for o in s.objects if o.type=='MESH' and ((o.name.startswith('R56_') and o.name.endswith('.L')) or o.name.startswith('R57_Thumb_L'))];rows=[]
for action,frame in [('R34_A01_SlowWalk',1),('R34_A01_SlowWalk',18),('R34_A02_Dash',24),('R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=hilt.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([hilt.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();inside=[];total=0
 for o in parts:
  ev=o.evaluated_get(dg);me=ev.to_mesh()
  for v in me.vertices:
   p=o.matrix_world@v.co;hit,n,face,d=tree.find_nearest(p);signed=(p-hit).dot(n);total+=1
   if signed<-.001:inside.append(-signed)
  ev.to_mesh_clear()
 rows.append({'action':action,'frame':frame,'parts':len(parts),'sampled_vertices':total,'inside_hilt_over_1mm':len(inside),'max_depth_mm':max(inside,default=0)*1000})
(out/'GauntletHiltCheck.json').write_text(json.dumps({'samples':rows,'scope':'New right-hand dorsal armor versus hilt only, nearest-normal vertex sampling; continuous body palm and gameplay procedural overlays not covered'},indent=2));print('GAUNTLET_HILT',rows)
