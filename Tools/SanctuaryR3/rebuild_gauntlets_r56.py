"""Build articulated dorsal plates on the evaluated continuous hands, retaining soft black palms."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound47';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R55_CurvedCuirass.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
old=bpy.data.objects.get('R43_AnatomicalGauntlets')
if old:bpy.data.objects.remove(old,do_unlink=True)
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[v.co.copy() for v in me.vertices];normals=[v.normal.copy() for v in me.vertices];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];bins={};tree=BVHTree.FromPolygons(points,[list(f.vertices) for f in me.polygons])
for face in me.polygons:
 c=face.center;sg=1 if c.x>0 else -1;side='L' if sg>0 else 'R';wrist=r.data.bones['wrist.'+side].head_local
 if not(.95<c.z<wrist.z-.010 and .40<abs(c.x)<.60 and abs(c.y)<.18):continue
 # Back of the relaxed hand points outward; palms stay flexible to contact the hilt.
 if face.normal.x*sg<.12:continue
 fingers=[b for b in r.data.bones if b.name.startswith('finger') and b.name.endswith('.'+side)]
 def distance(b):
  d=b.tail_local-b.head_local;t=max(0,min(1,(c-b.head_local).dot(d)/d.length_squared));return (c-b.head_local-d*t).length
 nearest=min(fingers,key=distance);d=nearest.tail_local-nearest.head_local;t=(c-nearest.head_local).dot(d)/d.length_squared
 if c.z>1.125:key='Backhand.'+side
 else:
  if not .08<t<.94:continue
  key=nearest.name
 bins.setdefault(key,[]).append(list(face.vertices))
ev.to_mesh_clear();added=[]
for key,faces in bins.items():
 ids=sorted({i for f in faces for i in f});remap={old:i for i,old in enumerate(ids)};vs=[points[i]+normals[i]*.0045 for i in ids];fs=[[remap[i] for i in f] for f in faces];mesh=bpy.data.meshes.new('R56_'+key);mesh.from_pydata(vs,[],fs);mesh.update();mesh.materials.append(ivory);mesh.materials.append(gold)
 edges={}
 for f in fs:
  for a,b in zip(f,f[1:]+f[:1]):k=tuple(sorted((a,b)));edges[k]=edges.get(k,0)+1
 boundary=[e for e,n in edges.items() if n==1];neighbors={}
 for a,b in boundary:neighbors.setdefault(a,[]).append(b);neighbors.setdefault(b,[]).append(a)
 for iteration in range(8):
  updates={i:mesh.vertices[i].co*.45+sum((mesh.vertices[j].co for j in ns),Vector())/len(ns)*.55 for i,ns in neighbors.items() if len(ns)==2}
  for i,q in updates.items():
   hit,n,face,d=tree.find_nearest(q);mesh.vertices[i].co=hit+n*.0045
 mesh.update()
 for f in mesh.polygons:f.use_smooth=True;f.material_index=0
 # A narrow geometric border follows the smoothed edge instead of coloring jagged whole faces.
 border_vs=[];border_fs=[];border_weights=[]
 for a,b in boundary:
  face=next(f for f in mesh.polygons if a in f.vertices and b in f.vertices);center=face.center
  pa=mesh.vertices[a].co.copy();pb=mesh.vertices[b].co.copy();ia=pa+(center-pa).normalized()*.0009;ib=pb+(center-pb).normalized()*.0009
  start=len(border_vs)
  for q,source_id in [(pa,a),(pb,b),(ib,b),(ia,a)]:
   hit,n,faceid,d=tree.find_nearest(q);border_vs.append(q+n*.00035);border_weights.append(weights[ids[source_id]])
  border_fs.append((start,start+1,start+2,start+3))
 bm=bpy.data.meshes.new('R56_Border_'+key);bm.from_pydata(border_vs,[],border_fs);bm.materials.append(gold);bo=bpy.data.objects.new('R56_Border_'+key,bm);s.collection.objects.link(bo);bo.parent=r
 for i,ws in enumerate(border_weights):
  for name,w in ws.items():
   g=bo.vertex_groups.get(name) or bo.vertex_groups.new(name=name);g.add([i],w,'REPLACE')
 for f in bm.polygons:f.use_smooth=True
 bo.modifiers.new('Anatomical skinning','ARMATURE').object=r;added.append(bo.name)
 o=bpy.data.objects.new('R56_Gauntlet_'+key,mesh);s.collection.objects.link(o);o.parent=r
 for i,old in enumerate(ids):
  for name,w in weights[old].items():
   g=o.vertex_groups.get(name) or o.vertex_groups.new(name=name);g.add([i],w,'REPLACE')
 mod=o.modifiers.new('Forged thickness','SOLIDIFY');mod.thickness=.0015;mod.offset=-1
 o.modifiers.new('Anatomical skinning','ARMATURE').object=r;added.append(o.name)
assert added
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R56_ArticulatedGauntlets.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R55_CurvedCuirass.blend','removed':'R43_AnatomicalGauntlets','added':added,'scope':'Dorsal armor plates; original continuous black hands, palms and sword grip animation preserved; contact validation pending'},indent=2));print('GAUNTLETS',len(added),flush=True)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S02_','C01_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100
hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(bpy.context.evaluated_depsgraph_get());mm=ev.to_mesh();target=sum((hilt.matrix_world@v.co for v in mm.vertices),Vector())/len(mm.vertices);ev.to_mesh_clear()
for label,offset in [('GripOuter',(1,1,.45)),('GripInner',(-1,1,.45))]:
 s.camera.location=target+Vector(offset);s.camera.rotation_euler=(target-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.36;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)

for o in s.objects:
 if o.type=='MESH' and o.name.startswith('S01_'):o.hide_render=True
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();center=Vector((.49,.03,1.10));s.camera.location=center+Vector((2,1,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.32;s.render.filepath=str(out/'OpenHand.png');bpy.ops.render.render(write_still=True)
