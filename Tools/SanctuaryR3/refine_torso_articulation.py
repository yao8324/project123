"""R23: separate lower breastplate and three articulated abdominal lames.
Original meshes are retained as fake-user data blocks for idempotent regeneration.
"""
import bpy, bmesh, math, json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2]
path=P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'
bpy.ops.wm.open_mainfile(filepath=str(path))
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.data.pose_position='REST'
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
names=['R02_CurvedBreastShell','R02_SeparateBackShell','R02_R16_FittedGiltRelief']
for name in names:
 o=bpy.data.objects[name];key='R23_Source_'+name
 saved=bpy.data.meshes.get(key)
 if not saved:saved=o.data.copy();saved.name=key;saved.use_fake_user=True
 o.data=saved.copy()
for o in list(s.objects):
 if o.name.startswith('R23_'):bpy.data.objects.remove(o,do_unlink=True)
v=[];f=[]
for name in names[:2]:
 o=bpy.data.objects[name];off=len(v);v.extend(o.matrix_world@p.co for p in o.data.vertices);f.extend(tuple(off+i for i in face.vertices) for face in o.data.polygons)
tree=BVHTree.FromPolygons(v,f)
def cutheight(x):return 1.48+.065*min(1,abs(x)/.25)
for name in names:
 o=bpy.data.objects[name];bm=bmesh.new();bm.from_mesh(o.data);inv=o.matrix_world.inverted()
 for q in bm.verts:q.co=o.matrix_world@q.co;q.co.z-=cutheight(q.co.x)
 bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.00001,plane_co=(0,0,0),plane_no=(0,0,1),clear_inner=True,clear_outer=False)
 for q in bm.verts:q.co.z+=cutheight(q.co.x);q.co=inv@q.co
 bm.to_mesh(o.data);bm.free();o.data.update()
created=[]
def point(theta,z,lift):
 direction=Vector((math.sin(theta),math.cos(theta),0));origin=direction*2;origin.z=z
 hit=tree.ray_cast(origin,-direction)[0]
 assert hit is not None,(theta,z)
 return hit+direction*lift

def make(name,verts,faces,mat,weight):
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(mat)
 for face in me.polygons:face.use_smooth=True
 o.modifiers.new('Plate thickness','SOLIDIFY').thickness=.003 if mat==ivory else .001
 b=o.modifiers.new('Forged rounded lip','BEVEL');b.width=.0007;b.segments=2
 # Each rigid lame bridges a different fraction of the pelvis/chest motion.
 for bone,w in [('Spine',weight),('Pelvis',1-weight)]:
  if w>0:o.vertex_groups.new(name=bone).add(list(range(len(verts))),w,'REPLACE')
 o.modifiers.new('Articulated waist skin','ARMATURE').object=r
 created.append({'name':name,'vertices':len(verts),'spine_weight':weight})
 return o
N=96
for j in range(3):
 zbase=1.326+j*.056;weight=[.15,.50,.85][j];verts=[];faces=[];trim=[]
 for k in range(5):
  t=k/4
  for i in range(N):
   a=i*math.tau/N;z=zbase+t*.078+.055*abs(math.sin(a))
   verts.append(point(a,z,.006+.004*(1-t)))
 faces=[(row*N+i,row*N+(i+1)%N,(row+1)*N+(i+1)%N,(row+1)*N+i) for row in range(4) for i in range(N)]
 make('R23_AbdominalLame_'+str(j),verts,faces,ivory,weight)
 for edge in [0,1]:
  for i in range(N):
   a=i*math.tau/N;z=zbase+.004+edge*.004+.055*abs(math.sin(a));trim.append(point(a,z,.012))
 make('R23_AbdominalGiltLip_'+str(j),trim,[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)],gold,weight)
# Gilt edge follows the new pointed lower breastplate cut, closing the visual transition.
verts=[]
for edge in [0,1]:
 for i in range(N):
  a=i*math.tau/N;z=1.48
  for _ in range(5):z=cutheight(point(a,z,0).x)+.002+edge*.004
  verts.append(point(a,z,.0025))
make('R23_BreastplateGiltHem',verts,[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)],gold,1)
r.data.pose_position='POSE';bpy.ops.wm.save_as_mainfile(filepath=str(path))
out=P/'Docs/KnightFidelity20261108/TorsoRound13';out.mkdir(parents=True,exist_ok=True)
(out/'Geometry.json').write_text(json.dumps({'scope':'Lower chest cut and overlapping waist articulation; no rig or action replacement','bones':len(r.data.bones),'actions':[a.name for a in bpy.data.actions],'created':created},indent=2))
r.data.pose_position='REST'
for o in s.objects:
 if o.name.startswith(('W01_','W02_','S01_','S02_','R01_R8_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
for label,pos in [('Front',(0,6,1.2)),('ThreeQuarter',(3,6,1.6))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler()
 s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R23_TORSO_COMPLETE')
