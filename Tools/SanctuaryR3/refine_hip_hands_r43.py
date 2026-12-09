import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound33';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R42_ProportionCandidate.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];removed=[]
for o in list(s.objects):
 if o.name.startswith('R04_') or (o.name.startswith('C01_') and 'Front' in o.name):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
def make(name,vs,fs,mat,bone,thick=.003):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(mat)
 for f in me.polygons:f.use_smooth=True
 o.vertex_groups.new(name=bone).add(list(range(len(vs))),1,'REPLACE')
 m=o.modifiers.new('Forged thickness','SOLIDIFY');m.thickness=thick;m.offset=-1
 o.modifiers.new('Body rig','ARMATURE').object=r;return o
def trim(name,pts,bone,radius=.003):
 pts=[Vector(p) for p in pts];vs=[];fs=[]
 for i,p in enumerate(pts):
  d=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized();u=d.cross(Vector((0,1,0))).normalized();v=d.cross(u)
  for k in range(6):vs.append(p+radius*(u*math.cos(k*math.tau/6)+v*math.sin(k*math.tau/6)))
 for i in range(len(pts)-1):
  for k in range(6):fs.append((i*6+k,i*6+(k+1)%6,(i+1)*6+(k+1)%6,(i+1)*6+k))
 return make(name,vs,fs,gold,bone,.0005)
# Plate surfaces follow the actual continuous hand, sharing its original deformation weights.
groups={g.index:g.name for g in body.vertex_groups};wanted={i for i,n in groups.items() if n.startswith(('finger','wrist'))}
eligible={v.index for v in body.data.vertices if sum(g.weight for g in v.groups if g.group in wanted)>.72}
faces=[p for p in body.data.polygons if all(i in eligible for i in p.vertices)];ids=sorted({i for p in faces for i in p.vertices});remap={old:i for i,old in enumerate(ids)}
vs=[body.data.vertices[i].co+body.data.vertices[i].normal*.0035 for i in ids]
hand=make('R43_AnatomicalGauntlets',vs,[[remap[i] for i in p.vertices] for p in faces],ivory,'root',.0015);hand.vertex_groups.clear()
for g in body.vertex_groups:hand.vertex_groups.new(name=g.name)
for old,new in remap.items():
 for g in body.data.vertices[old].groups:hand.vertex_groups[g.group].add([new],g.weight,'REPLACE')
# Single narrow center tabard leaves knees and both legs visible.
vs=[];N=24
for j in range(N+1):
 t=j/N;z=1.32-.765*t;w=.073*(1-.28*t);y=.215+.020*math.sin(math.pi*t)
 for k in range(9):
  u=k/4-1;vs.append((u*w,y+.010*math.cos(u*math.pi),z-.075*(1-abs(u))*t**12))
fs=[]
for j in range(N):
 for k in range(8):a=j*9+k;fs.append((a,a+1,a+10,a+9))
cloth=make('R43_CentralTabard',vs,fs,ivory,'root',.002)
# Weight to existing front cloth chain, using names present in native rig.
chains=[b.name for b in r.data.bones if 'Cloth' in b.name and 'Front' in b.name];print('CLOTH_CHAINS',chains,flush=True)
for side,sg in [('R',1),('L',-1)]:
 edge=[Vector(vs[j*9+(8 if sg>0 else 0)])+Vector((0,.003,0)) for j in range(N+1)];trim('R43_TabardEdge_'+side,edge,'root',.002)
# Three short curved hip petals, with diagonals opening the silhouette around the thighs.
for sg,side in [(1,'L'),(-1,'R')]:
 for layer in range(3):
  z=1.24-.105*layer
  pts=[Vector((sg*x,y,zz)) for x,y,zz in [(.075,.191,z),(.178,.182,z+.035),(.245,.130,z-.105),(.214,.178,z-.225),(.116,.209,z-.095)]]
  center=sum(pts,Vector())/5+Vector((0,.025,0));name='R43_HipPetal_'+side+str(layer)
  make(name,pts+[center],[(i,(i+1)%5,5) for i in range(5)],ivory,'upperleg01.'+side,.004);trim(name+'_Gold',pts+[pts[0]],'upperleg01.'+side,.0025)
# Hip plates bridge pelvis and thighs; inherit nearby body weights instead of a rigid thigh attachment.
from mathutils.bvhtree import BVHTree
surface=BVHTree.FromPolygons([v.co for v in body.data.vertices],[list(f.vertices) for f in body.data.polygons])
for ob in s.objects:
 if not ob.name.startswith('R43_HipPetal_'):continue
 ob.vertex_groups.clear()
 for g in body.vertex_groups:ob.vertex_groups.new(name=g.name)
 for v in ob.data.vertices:
  hit,normal,index,dist=surface.find_nearest(v.co);face=body.data.polygons[index];weights={};total=0
  for vi in face.vertices:
   bv=body.data.vertices[vi];w=1/max(.002,(bv.co-hit).length)**2;total+=w
   for g in bv.groups:weights[g.group]=weights.get(g.group,0)+g.weight*w
  for gi,w in weights.items():ob.vertex_groups[gi].add([v.index],w/total,'REPLACE')
# Reuse front cloth animation chains with normalized height-based weights.
for ob in list(s.objects):
 if not ob.name.startswith(('R43_CentralTabard','R43_TabardEdge')):continue
 ob.vertex_groups.clear()
 for name in chains:ob.vertex_groups.new(name=name)
 for v in ob.data.vertices:
  vals=[]
  for name in chains:
   b=r.data.bones[name];z=(b.head_local.z+b.tail_local.z)*.5
   vals.append(1/(.06+abs(v.co.z-z))**3)
  total=sum(vals)
  for name,w in zip(chains,vals):ob.vertex_groups[name].add([v.index],w/total,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R43_HipHands.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R42_ProportionCandidate.blend','removed':removed,'hand_surface_vertices':len(vs) if not ids else len(ids),'hand_surface_faces':len(faces),'scope':'Candidate with anatomical hand weights and existing front cloth chains; runtime and full contact validation pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.ortho_scale=2.7
for label,pos in [('Front',(0,8,1.20)),('ThreeQuarter',(3,7,1.2))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.17))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
