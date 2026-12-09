import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HipGiltRound80'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R89_FittedHipGilt.blend'));r=bpy.data.objects['Paladin_Anatomy_Rig'];s=bpy.context.scene
records=json.loads((out/'Changes.json').read_text());poses=[(None,1)]+[(a.name,f) for a in bpy.data.actions if a.name.startswith('R34_') for f in range(int(a.frame_range[0]),int(a.frame_range[1])+1)];results=[]
for action,frame in poses:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();cache={};bad=[];worst=0
 for row in records:
  name=row['shell']
  if name not in cache:
   o=bpy.data.objects[name];ev=o.evaluated_get(dg);me=ev.to_mesh();n=len(me.vertices)//2;me.calc_loop_triangles();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.loop_triangles if all(i<n for i in f.vertices)],all_triangles=True);ev.to_mesh_clear();cache[name]=tree
  tree=cache[name];o=bpy.data.objects[row['part']];ev=o.evaluated_get(dg);me=ev.to_mesh();depths=[]
  for v in me.vertices:
   h,n,fi,d=tree.find_nearest(v.co);signed=(v.co-h).dot(n)
   if signed<-.001:depths.append(-signed)
  if depths:bad.append({'part':o.name,'vertices_inside_over_1mm':len(depths),'depth_mm':max(depths)*1000})
  ev.to_mesh_clear()
 results.append({'action':action,'frame':frame,'contacts':bad})
(out/'GiltMotionCheck.json').write_text(json.dumps({'samples':results,'limitation':'Vertex nearest outward armor normal; not full triangle collision or cloth contact proof.'},indent=2));print('R89_GILT_CHECK',len(poses),'poses',sum(bool(r['contacts']) for r in results),'with contact',max([c['depth_mm'] for r in results for c in r['contacts']] or [0]),flush=True)
