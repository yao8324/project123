"""Body-only anatomical rebuild from CC0 MakeHuman topology. No armor fit imposed."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];source=P/'Blender/SanctuaryR3/ReferenceHuman';out=P/'Docs/KnightFidelity20261108/AnatomyRound18';out.mkdir(parents=True,exist_ok=True)
verts=[];faces=[];groups={};group=''
for line in (source/'base.obj').read_text().splitlines():
 if line.startswith('v '):verts.append(Vector(tuple(map(float,line.split()[1:4]))))
 elif line.startswith('g '):group=line[2:];groups.setdefault(group,[])
 elif line.startswith('f '):
  ids=[int(w.split('/')[0])-1 for w in line.split()[1:]];groups[group].extend(ids)
  if group=='body':faces.append(ids)
recipe={'african-male-young':1/3,'asian-male-young':1/3,'caucasian-male-young':1/3,'universal-male-young-averagemuscle-averageweight':.35,'universal-male-young-maxmuscle-averageweight':.65}
for name,weight in recipe.items():
 for l in (source/(name+'.target')).read_text().splitlines():
  if not l.strip() or l.startswith('#'):continue
  w=l.split();verts[int(w[0])]+=Vector(tuple(map(float,w[1:4])))*weight
used=sorted(set(i for f in faces for i in f));low=min(verts[i].y for i in used);high=max(verts[i].y for i in used);scale=2.24/(high-low)
def convert(v):return Vector((v.x*scale,v.z*scale,(v.y-low)*scale))
vs=[convert(v) for v in verts]
joints={n:sum((vs[i] for i in set(ids)),Vector())/len(set(ids)) for n,ids in groups.items() if n.startswith('joint-')}
# Repose using authored anatomical skin weights, rather than distorting the silhouette by x scaling.
skel=json.loads((source/'default.mhskel').read_text());weights=json.loads((source/'default_weights.mhw').read_text())['weights']
def joint(key):
 ids=skel['joints'][key];return sum((vs[i] for i in ids),Vector())/len(ids)
def endpoints(name):
 b=skel['bones'][name];return joint(b['head']),joint(b['tail'])
def mapping(a,b,c,d):
 old=b-a;new=d-c;q=old.rotation_difference(new);ratio=new.length/old.length;axis=old.normalized()
 def apply(p):
  v=p-a;return c+q@(v+axis*v.dot(axis)*(ratio-1))
 return apply
transforms={};posejoints={}
for side in ['L','R']:
 shoulder=endpoints('upperarm01.'+side)[0];elbow=endpoints('lowerarm01.'+side)[0];wrist=endpoints('wrist.'+side)[0];handend=endpoints('wrist.'+side)[1]
 sg=1 if shoulder.x>0 else -1
 newelbow=shoulder+Vector((sg*.115,0,-math.sqrt((elbow-shoulder).length**2-.115**2)))
 newwrist=newelbow+Vector((sg*.085,.018,-math.sqrt((wrist-elbow).length**2-.085**2-.018**2)))
 newhand=newwrist+Vector((sg*.025,0,-math.sqrt((handend-wrist).length**2-.025**2)))
 ua=mapping(shoulder,elbow,shoulder,newelbow);fa=mapping(elbow,wrist,newelbow,newwrist);ha=mapping(wrist,handend,newwrist,newhand)
 hip=endpoints('upperleg01.'+side)[0];knee=endpoints('lowerleg01.'+side)[0];ankle=endpoints('foot.'+side)[0]
 newknee=Vector((hip.x,knee.y,knee.z));newankle=Vector((sg*.205,ankle.y,ankle.z));th=mapping(hip,knee,hip,newknee);sh=mapping(knee,ankle,newknee,newankle)
 for name in skel['bones']:
  if not name.endswith('.'+side):continue
  if name.startswith('upperarm'):transforms[name]=ua
  elif name.startswith('lowerarm'):transforms[name]=fa
  elif name.startswith(('wrist','finger')):transforms[name]=ha
  elif name.startswith('upperleg'):transforms[name]=th
  elif name.startswith('lowerleg'):transforms[name]=sh
  elif name.startswith(('foot','toe')):transforms[name]=lambda p,delta=newankle-ankle:p+delta
 posejoints[side]={'shoulder':list(shoulder),'elbow':list(newelbow),'wrist':list(newwrist),'hip':list(hip),'knee':list(newknee),'ankle':list(newankle)}
# Metacarpals and all finger descendants must inherit the wrist transform too.
for name in skel['bones']:
 if name in transforms:continue
 parent=skel['bones'][name]['parent']
 while parent:
  if parent in transforms:transforms[name]=transforms[parent];break
  parent=skel['bones'][parent]['parent']
accum=[Vector() for _ in vs];sums=[0.0]*len(vs)
for name,items in weights.items():
 fn=transforms.get(name,lambda p:p)
 for i,w in items:
  accum[i]+=fn(vs[i])*w;sums[i]+=w
vs=[accum[i]/sums[i] if sums[i]>0 else p for i,p in enumerate(vs)]
# Eight-head reference: landmark targets are normalized heights read from the concept.
# This body has its own geometry and future rest joints; do not force the old knight rig onto it.
mapid={i:j for j,i in enumerate(used)};bodyvs=[vs[i] for i in used];bodyfs=[[mapid[i] for i in f] for f in faces]
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
me=bpy.data.meshes.new('R28_AnatomicalBody');me.from_pydata(bodyvs,[],bodyfs);me.update();o=bpy.data.objects.new('R28_ContinuousBlackBody',me);s.collection.objects.link(o)
bm=bmesh.new();bm.from_mesh(me);boundary=[e for e in bm.edges if e.is_boundary];bmesh.ops.holes_fill(bm,edges=boundary,sides=0);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
for f in me.polygons:f.use_smooth=True
mat=bpy.data.materials.new('R28_MatteCharcoal');mat.diffuse_color=(.010,.013,.017,1);mat.use_nodes=True;bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=mat.diffuse_color;bs.inputs['Roughness'].default_value=.78;bs.inputs['Specular IOR Level'].default_value=.20;me.materials.append(mat)
m=o.modifiers.new('Anatomical surface subdivision','SUBSURF');m.levels=1;m.render_levels=2
# Pure body review: no armor, no wings, no weapon, matching relaxed pose.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.006));floor=bpy.context.object;floor.name='StudioFloor';fm=bpy.data.materials.new('StudioWarmGray');fm.diffuse_color=(.22,.22,.22,1);floor.data.materials.append(fm)
s.world=bpy.data.worlds.new('StudioWorld');s.world.color=(.10,.10,.10)
for name,loc,power,size in [('Key',(3,4,5),650,4),('Fill',(-3,2,3),250,3),('Rim',(0,-3,4),400,3)]:
 bpy.ops.object.light_add(type='AREA',location=loc);a=bpy.context.object;a.name=name;a.data.energy=power;a.data.shape='DISK';a.data.size=size;a.rotation_euler=(Vector((0,0,1.1))-a.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(0,6,1.15));s.camera=bpy.context.object;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.52
s.render.engine='CYCLES';s.cycles.samples=32;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.view_settings.view_transform='AgX'
# Keep anatomical joint landmarks as hidden empties for the later new-rig fitting step.
coll=bpy.data.collections.new('AnatomicalLandmarks');s.collection.children.link(coll)
for n,p in joints.items():
 e=bpy.data.objects.new(n,None);coll.objects.link(e);e.location=p;e.empty_display_size=.015;e.hide_render=True
bpy.context.view_layer.objects.active=o;bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
for label,pos in [('Front',(0,6,1.12)),('Side',(6,0,1.12)),('Back',(0,-6,1.12)),('ThreeQuarter',(3,6,1.4))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.12))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
s.camera.location=(0,6,1.12);s.camera.rotation_euler=(Vector((0,0,1.12))-s.camera.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R28_Anatomy.blend'))
bm=bmesh.new();bm.from_mesh(me);bad=sum(not e.is_manifold for e in bm.edges)
remaining=set(bm.verts);components=[]
while remaining:
 stack=[remaining.pop()];count=0
 while stack:
  v=stack.pop();count+=1
  for edge in v.link_edges:
   other=edge.other_vert(v)
   if other in remaining:remaining.remove(other);stack.append(other)
 components.append(count)
bm.free();assert bad==0 and len(components)==1,(bad,components)
sections={}
for name,z,limit in [('chest',1.70,.24),('waist',1.40,.24),('pelvis',1.20,.25)]:
 pts=[v.co for v in me.vertices if abs(v.co.z-z)<.02 and abs(v.co.x)<limit]
 sections[name]={'height':z,'width':max(v.x for v in pts)-min(v.x for v in pts),'depth':max(v.y for v in pts)-min(v.y for v in pts)}
report={'source_commit':(source/'source_commit.txt').read_text().strip(),'recipe':recipe,'height':2.24,'pose_landmarks':posejoints,'vertices':len(me.vertices),'components':components,'sections':sections,'nonmanifold_edges':bad,'joints':{k:list(v) for k,v in joints.items()},'scope':'Body-only anatomical candidate, not rigged or integrated in Unity'}
(out/'Anatomy.json').write_text(json.dumps(report,indent=2));print('R28_ANATOMY_COMPLETE',len(me.vertices),bad)

for a in s.objects:
 if a.type=='EMPTY':a.hide_render=True
original=o.location.copy();o.location.x=-1.6
for x,angle in [(0,math.pi/2),(1.6,math.pi)]:
 duplicate=o.copy();duplicate.data=o.data;s.collection.objects.link(duplicate);duplicate.location=(x,0,0);duplicate.rotation_euler.z=angle
s.camera.location=(0,8,1.1);s.camera.rotation_euler=(Vector((0,0,1.1))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=5.1
s.render.resolution_x=2100;s.render.resolution_y=1150;s.render.filepath=str(out/'Body_ThreeViews.png');bpy.ops.render.render(write_still=True)
