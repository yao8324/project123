import bpy,json,sys
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];args=sys.argv[sys.argv.index('--')+1:];out=P/'Docs/KnightFidelity20261108'/args[1];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/args[0]));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];hilt=bpy.data.objects['S01_LeatherGrip'];parts=[o for o in s.objects if o.type=='MESH' and ((o.name.startswith('R56_') and o.name.endswith('.L')) or (o.name.startswith(('R57_Thumb_L','R86_Finger_L')) or (o.name.startswith(('R82_Backhand','R83_Band_R82_Backhand')) and '_L' in o.name)))];rows=[]
poses=[(a.name,f) for a in bpy.data.actions if a.name.startswith('R34_') for f in sorted(set(range(int(a.frame_range[0]),int(a.frame_range[1])+1,4))|{int(a.frame_range[1])})]
for action,frame in poses:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=hilt.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([hilt.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();inside=[];total=0
 for o in parts:
  ev=o.evaluated_get(dg);me=ev.to_mesh()
  for v in me.vertices:
   p=o.matrix_world@v.co;hit,n,face,d=tree.find_nearest(p);signed=(p-hit).dot(n);total+=1
   if signed<-.001:inside.append(-signed)
  ev.to_mesh_clear()
 rows.append({'action':action,'frame':frame,'parts':len(parts),'sampled_vertices':total,'inside_hilt_over_1mm':len(inside),'max_depth_mm':max(inside,default=0)*1000})
(out/'GauntletHiltCheck.json').write_text(json.dumps({'samples':rows,'scope':'New right-hand dorsal armor versus hilt only, nearest-normal vertex sampling; continuous body palm and gameplay procedural overlays not covered'},indent=2));print('GAUNTLET_HILT',rows)
