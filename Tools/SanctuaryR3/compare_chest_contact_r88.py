import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];rows=[]
for file in ['Paladin_R87_SolidArms.blend','Paladin_R88_SolidTorso.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/file));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A03_JumpAttack'];s.frame_set(18);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();o=bpy.data.objects['R28_ContinuousBlackBody'];ev=o.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();o=bpy.data.objects['R55_CurvedCuirass'];ev=o.evaluated_get(dg);me=ev.to_mesh();hits=[]
 for v in me.vertices:
  h,n,fi,d=tree.find_nearest(v.co);signed=(v.co-h).dot(n)
  if signed<-.001:hits.append({'vertex':v.index,'layer':'outer' if v.index<len(me.vertices)//2 else 'inner','depth_mm':-signed*1000})
 ev.to_mesh_clear();rows.append({'file':file,'frame':18,'hits':hits})
(P/'Docs/KnightFidelity20261108/PortraitLightingRound79/ChestContactComparison.json').write_text(json.dumps(rows,indent=2));print('CHEST_CONTACT',rows)
