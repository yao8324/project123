import bpy
from mathutils.bvhtree import BVHTree
from pathlib import Path
bpy.ops.wm.open_mainfile(filepath=str(Path(__file__).resolve().parents[2]/'Blender/SanctuaryR3/Paladin_R94_LayeredLegs.blend'));r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];bpy.context.scene.frame_set(24);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();body=bpy.data.objects['R28_ContinuousBlackBody'];ev=body.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co for v in me.vertices],[tuple(f.vertices) for f in me.polygons]);o=bpy.data.objects['R94_AnatomicalSideCuisse_R'];ov=o.evaluated_get(dg);om=ov.to_mesh();rows=[]
for v in om.vertices:
 h,n,i,d=tree.find_nearest(v.co);signed=(v.co-h).dot(n)
 if signed<-.001:rows.append((round(signed*1000,2),v.index,tuple(round(x,3) for x in o.data.vertices[v.index].co),[(o.vertex_groups[g.group].name,round(g.weight,2)) for g in o.data.vertices[v.index].groups],tuple(round(x,3) for x in h)))
print(sorted(rows)[:5])
