"""Transfer local anatomical joint weights to fitted plates and their matched gold ornaments."""
import bpy,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound27';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R36_FittedAnimated.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';bpy.context.view_layer.update()
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[body.matrix_world@v.co for v in me.vertices];polys=[list(f.vertices) for f in me.polygons];groupnames={g.index:g.name for g in body.vertex_groups};weights=[{groupnames[g.group]:g.weight for g in v.groups if g.weight>1e-6} for v in me.vertices];assert all(weights);tree=BVHTree.FromPolygons(points,polys);ev.to_mesh_clear()
rows=[]
for o in s.objects:
 if o.type!='MESH' or o.parent!=r or not o.name.startswith(('R02_','R03_','R05_','R23_','R27_')):continue
 original=len(o.vertex_groups);o.vertex_groups.clear();maximum=0
 for v in o.data.vertices:
  p=o.matrix_world@v.co;hit,n,face,d=tree.find_nearest(p);near=polys[face];blend=[1/max((points[i]-hit).length,.00001)**2 for i in near];total=sum(blend);merged={}
  for i,a in zip(near,blend):
   for name,w in weights[i].items():merged[name]=merged.get(name,0)+a/total*w
  merged={name:w for name,w in merged.items() if w>1e-5};norm=sum(merged.values());maximum=max(maximum,len(merged))
  for name,w in merged.items():
   group=o.vertex_groups.get(name) or o.vertex_groups.new(name=name);group.add([v.index],w/norm,'REPLACE')
 rows.append({'part':o.name,'previous_groups':original,'new_groups':len(o.vertex_groups),'max_vertex_influences':maximum})
r.data.pose_position='POSE';s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R37_Articulated.blend'))
(out/'Attachment.json').write_text(json.dumps({'parts':rows,'method':'Nearest surface polygon inverse-distance blend of evaluated anatomical weights; rest geometry unchanged','scope':'Candidate flexible articulation; rigid steel appearance and dynamic clearance require review'},indent=2));print('R37_ARTICULATION',len(rows))
