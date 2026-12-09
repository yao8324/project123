"""R27 curved shoulder and hip armor fitted over the continuous R26 body."""
import bpy, bmesh, math, json
from mathutils import Vector
from pathlib import Path
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R26_BodyCandidate.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.data.pose_position='REST'
out=P/'Docs/KnightFidelity20261108/ArmorRound17';out.mkdir(parents=True,exist_ok=True)
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];removed=[];created=[]
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R03_LayeredShoulder','R03_ShoulderGold','R03_ShoulderOuter','R03_R11_Shoulder','R21_Shoulder','R05_R11_Hip')):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
def mesh(name,vs,fs,mat,bone,solid=0):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(mat)
 for f in me.polygons:f.use_smooth=True
 o.vertex_groups.new(name=bone).add(list(range(len(vs))),1,'REPLACE')
 if solid:
  m=o.modifiers.new('Forged plate thickness','SOLIDIFY');m.thickness=solid;m.offset=-1
  bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=m.name);o.select_set(False)
 o.modifiers.new('Armor attachment','ARMATURE').object=r;created.append(name);return o

def tube(name,pts,radius,bone):
 vs=[];fs=[];N=8
 for i,p in enumerate(pts):
  p=Vector(p);d=Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)])
  d.normalize();u=d.cross(Vector((0,1,0)))
  if u.length<.01:u=d.cross(Vector((1,0,0)))
  u.normalize();v=d.cross(u).normalized()
  for k in range(N):vs.append(p+radius*(u*math.cos(k*math.tau/N)+v*math.sin(k*math.tau/N)))
 for i in range(len(pts)-1):
  for k in range(N):fs.append((i*N+k,i*N+(k+1)%N,(i+1)*N+(k+1)%N,(i+1)*N+k))
 fs.extend([tuple(reversed(range(N))),tuple((len(pts)-1)*N+k for k in range(N))]);return mesh(name,vs,fs,gold,bone)

def patch(name,fn,nu,nv,bone):
 vs=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(nu+1)];fs=[]
 for j in range(nv):
  for i in range(nu):a=j*(nu+1)+i;fs.append((a,a+1,a+nu+2,a+nu+1))
 mesh(name,vs,fs,ivory,bone,.005)
 for edge,pts in [('Lower',[fn(i/nu,1) for i in range(nu+1)]),('Left',[fn(0,j/nv) for j in range(nv+1)]),('Right',[fn(1,j/nv) for j in range(nv+1)])]:tube(name+'_Gilt_'+edge,pts,.0023,bone)
for side,sg in [('R',1),('L',-1)]:
 bone='UpperArm.'+side
 # Real three-dimensional cup covers the shoulder from front to rear and outside.
 def cap(u,v):
  phi=u*math.tau;theta=.04+v*1.65
  return (sg*(.285+.086*math.sin(theta)*math.cos(phi)),.105*math.sin(theta)*math.sin(phi),1.775+.112*math.cos(theta)-.015*v*max(0,-math.cos(phi)))
 patch('R27_ShoulderCup_'+side,cap,72,24,bone)
 # Lower overlapping shoulder lames curve around the arm instead of front-only fans.
 for layer in range(2):
  def lame(u,v,layer=layer):
   a=-math.pi*.48+u*math.pi*.96;z=1.78-layer*.047-v*.065
   x=.295+(1.78-z)*.16
   rad=.080+layer*.005+v*.008
   return (sg*(x+rad*math.cos(a)),.110*math.sin(a),z-.018*math.sin(u*math.pi))
  patch('R27_ShoulderLame_'+side+str(layer),lame,40,10,bone)
 # Subtle central engraved-looking ridge tracks the real cup surface.
 tube('R27_ShoulderCrest_'+side,[Vector(cap(.25,k/32)) + Vector((0,.002,0)) for k in range(8,33)],.0018,bone)
 for layer in range(3):
  def hip(u,v,layer=layer):
   # A narrowing curved petal, crossing front to outside of each hip.
   angle=.35+.32*v+(u-.5)*1.85*(1-.94*v)
   rad=.137+.006*layer+.006*math.sin(v*math.pi)
   z=1.37-layer*.09-.19*v+.025*math.sin(u*math.pi)*(1-v)
   return (sg*(.105+rad*math.sin(angle)),rad*math.cos(angle),z)
  name='R27_HipPetal_'+side+str(layer)
  patch(name,hip,40,18,'Pelvis')
  tube(name+'_Center',[Vector(hip(.5,k/30))+Vector((0,.0015,0)) for k in range(3,30)],.0018,'Pelvis')
# Chest, abdominal plates and their matching ornament receive a shared gentle sternum-to-waist profile.
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith(('R02_CurvedBreastShell','R02_R16_FittedGiltRelief','R23_')):continue
 o.data=o.data.copy();inv=o.matrix_world.inverted()
 for v in o.data.vertices:
  p=o.matrix_world@v.co
  if p.y>0:
   p.y+=.018*math.exp(-((p.z-1.68)/.16)**2)*(1-min(1,abs(p.x)/.26)**2)
  v.co=inv@p
# Reduce the hidden underbody density without opening the continuous surface.
o=bpy.data.objects['R26_ContinuousHumanUnderbody'];bpy.context.view_layer.objects.active=o
m=o.modifiers.new('Underbody game density','DECIMATE');m.ratio=.28;bpy.ops.object.modifier_move_up(modifier=m.name);bpy.ops.object.modifier_apply(modifier=m.name)
bm=bmesh.new();bm.from_mesh(o.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
r['armor_R27']=True;r.data.pose_position='POSE';bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R27_ArmorCandidate.blend'))
(out/'Geometry.json').write_text(json.dumps({'removed':removed,'created':created,'body_vertices':len(o.data.vertices),'body_nonmanifold_edges':bad,'scope':'Candidate armor geometry, visual and pose review pending'},indent=2))
r.data.pose_position='REST';s.view_layers[0].material_override=None;s.cycles.samples=24;s.render.resolution_x=900;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
for a in s.objects:
 if a.type=='MESH' and a.parent==r:a.hide_render=a.name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_'))
for label,pos in [('Front',(0,6,1.2)),('Side',(6,0,1.2)),('ThreeQuarter',(3,6,1.5))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.14))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R27_COMPLETE')
