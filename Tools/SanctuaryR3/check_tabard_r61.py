import bpy,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/DetailRound52';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R61_EmbroideredTabard.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];cloth=bpy.data.objects['R43_CentralTabard'];trim=bpy.data.objects['R61_TabardEmbroidery'];rows=[]
for m in cloth.modifiers:
 if m.type=='SOLIDIFY':m.show_viewport=False
for label,action,frame in [('Rest',None,1),('Walk','R34_A01_SlowWalk',18),('Dash','R34_A02_Dash',24),('Jump','R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=cloth.evaluated_get(dg);me=ev.to_mesh();tree=BVHTree.FromPolygons([cloth.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();ev=trim.evaluated_get(dg);me=ev.to_mesh();signed=[];dist=[]
 for v in me.vertices:
  p=trim.matrix_world@v.co;assert all(math.isfinite(c) for c in p);hit,n,i,d=tree.find_nearest(p);signed.append((p-hit).dot(n));dist.append(d)
 rows.append({'pose':label,'vertices':len(me.vertices),'behind_cloth_over_1mm':sum(d<-.001 for d in signed),'maximum_sampled_distance_m':max(dist),'minimum_signed_distance_m':min(signed)});ev.to_mesh_clear()
(out/'ClothCheck.json').write_text(json.dumps({'samples':rows,'scope':'Embroidery vertices against evaluated front cloth surface in four poses; excludes body/armor intersections and full animation timeline'},indent=2));print(rows)
