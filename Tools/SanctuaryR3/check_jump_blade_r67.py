import bpy,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/MotionRound58'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R67_FrontJumpWindup.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A03_JumpAttack'];body=bpy.data.objects['R28_ContinuousBlackBody'];blade=bpy.data.objects['S01_DiamondSectionBlade'];records=[]
for frame in range(1,99):
 s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(p.vertices) for p in me.polygons]);ev.to_mesh_clear();ev=blade.evaluated_get(dg);me=ev.to_mesh();me.calc_loop_triangles();points=[]
 for tri in me.loop_triangles:
  a,b,c=[blade.matrix_world@me.vertices[i].co for i in tri.vertices]
  for i in range(17):
   for j in range(17-i):points.append(a+(b-a)*(i/16)+(c-a)*(j/16))
 depths=[]
 for p in points:
  h,n,i,d=tree.find_nearest(p);signed=(p-h).dot(n)
  if signed<-.001:depths.append(-signed)
 records.append({'frame':frame,'surface_samples':len(points),'body_inside_over_1mm':len(depths),'max_depth_m':max(depths,default=0)});ev.to_mesh_clear()
(out/'BladeBodySweep.json').write_text(json.dumps({'samples':records,'scope':'Blade triangle surface samples vs anatomical body each integer jump frame; not complete continuous triangle or armor/wing collision proof.'},indent=2));print('BLADE',len(records),[(q['frame'],q['body_inside_over_1mm'],q['max_depth_m']) for q in records if q['body_inside_over_1mm']])
