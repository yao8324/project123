"""Resolve evaluated rest-surface intersections, preserving the anatomical base mesh."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound26';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R35_ArmoredAnatomy.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';bpy.context.view_layer.update()
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
report=[];invalid_modifiers=[]
for o in list(s.objects):
 if o.type!='MESH' or o.parent!=r or not o.name.startswith('R') or o==body or o.name.startswith('R01_R8_'):continue
 bpy.context.view_layer.objects.active=o
 for mod in list(o.modifiers):
  if mod.type!='ARMATURE':
   backup=o.data.copy();kind=mod.type
   bpy.ops.object.modifier_apply(modifier=mod.name)
   if any(not math.isfinite(c) for v in o.data.vertices for c in v.co):
    o.data=backup;invalid_modifiers.append((o.name,kind))
   else:bpy.data.meshes.remove(backup)
 inv=o.matrix_world.inverted();before=0;after=0;worst=0;moved=0
 # Correct against actual nearest surface point, rather than only its tangent plane.
 for v in o.data.vertices:
  p=o.matrix_world@v.co;hit,n,i,d=tree.find_nearest(p)
  if hit is None:raise RuntimeError((o.name,v.index,list(p)))
  signed=(p-hit).dot(n)
  if signed<-.001:before+=1;worst=max(worst,-signed)
  if signed<.005:
   for iteration in range(6):
    hit,n,i,d=tree.find_nearest(p)
    if (p-hit).dot(n)>=.0049:break
    p=hit+n*.005
   v.co=inv@p;moved+=1
  hit,n,i,d=tree.find_nearest(p)
  if (p-hit).dot(n)<-.001:after+=1
 o.data.update();report.append({'part':o.name,'before_inside_over_1mm':before,'after_inside_over_1mm':after,'before_max_depth_m':worst,'moved':moved})
# Keep the same actions; body geometry, its weights and its proportions are untouched.
r.data.pose_position='POSE';s.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R36_FittedAnimated.blend'))
(out/'RestFit.json').write_text(json.dumps({'invalid_modifier_results_reverted':invalid_modifiers,'parts':report,'before_inside':sum(p['before_inside_over_1mm'] for p in report),'after_inside':sum(p['after_inside_over_1mm'] for p in report),'scope':'Evaluated armor mesh vertex contact in rest pose only; not a triangle or dynamic clearance guarantee'},indent=2));print('R36_REST_FIT',sum(p['before_inside_over_1mm'] for p in report),sum(p['after_inside_over_1mm'] for p in report))
