import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];rpt=json.loads((P/'Docs/KnightFidelity20261108/JointRound61/ArmorMotionSweep.json').read_text());q=max(rpt['samples'],key=lambda q:max(x['max_sampled_depth_m'] for x in q['parts'] if x['part'].startswith('R65_Elbow')));item=max([x for x in q['parts'] if x['part'].startswith('R65_Elbow')],key=lambda x:x['max_sampled_depth_m']);action,frame=q['pose'].split(':')
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R70_JointClearance.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(int(frame));bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();body=bpy.data.objects['R28_ContinuousBlackBody'];ev=body.evaluated_get(dg);me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];weights=[[(body.vertex_groups[g.group].name,g.weight) for g in v.groups] for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces);ev.to_mesh_clear();o=bpy.data.objects[item['part']];ev=o.evaluated_get(dg);me=ev.to_mesh();best=None
for v in me.vertices:
 h,n,f,d=tree.find_nearest(v.co);signed=(v.co-h).dot(n)
 if best is None or signed<best[0]:best=(signed,v.index,list(v.co),list(h),f)
i=best[1];print('WORST',q['pose'],item['part'],best);print('ARMOR_WEIGHTS',[(o.vertex_groups[g.group].name,g.weight) for g in o.data.vertices[i].groups]);print('BODY_WEIGHTS',weights[faces[best[-1]][0]]);print('REST_VERTEX',list(o.data.vertices[i].co));ev.to_mesh_clear()
