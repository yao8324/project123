import bpy,json,statistics
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound50';rows=[]
for source in ['Paladin_R58_LayeredWings.blend','Paladin_R59_CloseFold.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/source));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';body=bpy.data.objects['R28_ContinuousBlackBody'];wings=[o for o in s.objects if o.type=='MESH' and o.name.startswith('R48')]
 for action,frame in [('R34_A01_SlowWalk',1),('R34_A01_SlowWalk',18),('R34_A03_JumpAttack',1)]:
  r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);me=ev.to_mesh();bp=[body.matrix_world@v.co for v in me.vertices];ev.to_mesh_clear();low=min(p.z for p in bp);high=max(p.z for p in bp);torso=[p for p in bp if low+.58*(high-low)<p.z<low+.83*(high-low)];back=min(p.y for p in torso);trees={};owners={}
  for label,prefixes in [('armor',('R02_SeparateBackShell','W01_BackHarness','R53_','R55_')),('cloth',('C01_','R43_CentralTabard'))]:
   vs=[];fs=[];fn=[]
   for o in s.objects:
    if o.type!='MESH' or not o.name.startswith(prefixes):continue
    ev=o.evaluated_get(dg);me=ev.to_mesh();offset=len(vs);vs.extend(o.matrix_world@v.co for v in me.vertices);fs.extend([i+offset for i in f.vertices] for f in me.polygons);fn.extend([o.name]*len(me.polygons));ev.to_mesh_clear()
   owners[label]=fn;trees[label]=BVHTree.FromPolygons(vs,fs)
  wp=[];contacts=[];near={'armor':0,'cloth':0};closest={'armor':1e9,'cloth':1e9}
  for o in wings:
   ev=o.evaluated_get(dg);me=ev.to_mesh()
   for v in me.vertices:
    p=o.matrix_world@v.co;wp.append(p)
    for label,tree in trees.items():
     hit,n,i,d=tree.find_nearest(p);closest[label]=min(closest[label],d)
     if d<.002:
      near[label]+=1
      if len(contacts)<30:contacts.append({'wing':o.name,'target':owners[label][i],'distance_mm':d*1000})
   ev.to_mesh_clear()
  rows.append({'source':source,'action':action,'frame':frame,'wing_vertices':len(wp),'rear_extent_from_torso_back_plane_m':back-min(p.y for p in wp),'median_rear_offset_from_back_plane_m':back-statistics.median(p.y for p in wp),'vertices_within_2mm':near,'closest_sampled_distance_m':closest,'near_contacts':contacts});print(rows[-1],flush=True)
(out/'FoldClearance.json').write_text(json.dumps({'samples':rows,'scope':'World-Y rear-envelope comparison in matched poses; distances to selected armor and cloth surfaces only. Not full triangle intersection or full animation collision proof.'},indent=2))
