import bpy,json,sys,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
file=args[0] if args else 'Paladin_R35_ArmoredAnatomy.blend';folder=args[1] if len(args)>1 else 'ArmorRound25'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/file))
r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];s=bpy.context.scene;report=[]
band_names={x['old'] for x in json.loads((P/'Docs/KnightFidelity20261108/GiltSurfaceRound74/Changes.json').read_text())['bands']}
meshes=[o for o in s.objects if o.type=='MESH' and o.parent==r];missing=[]
for o in meshes:
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),o.name
 for g in o.vertex_groups:
  if g.name not in r.data.bones:missing.append((o.name,g.name))
assert not missing,missing
poses=[('Rest',None,1)]
for action in [a for a in bpy.data.actions if a.name.startswith('R34_')]:
 start,end=map(int,action.frame_range)
 for frame in sorted(set(range(start,end+1,4))|{end}):poses.append((action.name+':'+str(frame),action.name,frame))
for label,action,frame in poses:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);me=ev.to_mesh();bvh=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();parts=[]
 for o in meshes:
  if not (o.name in band_names or o.name.startswith(('R83_Band_','R82_BackhandShell_','R82_BackhandRidge_'))):continue
  ev=o.evaluated_get(dg);me=ev.to_mesh();inside=0;depth=0
  for v in me.vertices:
   p=o.matrix_world@v.co;hit,n,i,d=bvh.find_nearest(p);signed=(p-hit).dot(n)
   if signed<-.001:inside+=1;depth=max(depth,-signed)
  parts.append({'part':o.name,'sampled_vertices':len(me.vertices),'inside_over_1mm':inside,'max_sampled_depth_m':depth});ev.to_mesh_clear()
 report.append({'pose':label,'parts':parts})
out=P/'Docs/KnightFidelity20261108'/folder/'GiltMotionCheck.json';out.write_text(json.dumps({'rig_bones':len(r.data.bones),'skinned_meshes':len(meshes),'missing_groups':missing,'samples':report,'limitation':'Nearest-normal vertex sampling, not watertight triangle collision proof; includes shell inner surfaces'},indent=2));print('R35_SURFACE_CHECK',[(q['pose'],sum(p['inside_over_1mm'] for p in q['parts']),max(p['max_sampled_depth_m'] for p in q['parts'])) for q in report])
