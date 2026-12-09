"""Reference-led silhouette pass: low-arched wing structure, layered narrow feathers, pointed shoulders."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector, Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/SilhouetteRound31';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R39_HeadFeet.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];made=[]
# Capture authored accessory orientation before changing rest proportions. Disable all expensive surface modifiers while baking.
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,show in mods:m.show_viewport=False
names=[b.name for b in r.data.bones if b.name.startswith(('Wing','Feather'))];samples={}
for action in list(bpy.data.actions):
 if not action.name.startswith('R34_'):continue
 r.animation_data.action=action;r.data.pose_position='POSE';rows=[]
 for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update();rows.append({n:r.pose.bones[n].matrix.to_quaternion()@r.data.bones[n].matrix_local.to_quaternion().inverted() for n in names})
 samples[action.name]=rows
for m,show in mods:m.show_viewport=show
r.data.pose_position='REST'
def warp(p):
 q=p.copy();q.x*=.74;q.z=1.83+(p.z-1.83)*.43+.09*math.sin(math.pi*min(abs(p.x)/3.1,1));return q
for o in list(s.objects):
 if o.type!='MESH':continue
 if o.name.startswith('W01_') and o.name!='W01_BackHarness':bpy.data.objects.remove(o,do_unlink=True);continue
 if o.name.startswith('R27_ShoulderLame'):bpy.data.objects.remove(o,do_unlink=True);continue
 if o.name.startswith('W02_'):
  inv=o.matrix_world.inverted()
  for v in o.data.vertices:v.co=inv@warp(o.matrix_world@v.co)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for name in names:
 b=r.data.edit_bones[name];b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT')
def mesh(name,vs,fs,mat,bone,thick=0):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(mat)
 for f in me.polygons:f.use_smooth=True
 o.vertex_groups.new(name=bone).add(list(range(len(vs))),1,'REPLACE')
 if thick:m=o.modifiers.new('Plate thickness','SOLIDIFY');m.thickness=thick;m.offset=-1
 o.modifiers.new('Attachment','ARMATURE').object=r;made.append(name);return o
def tube(name,pts,radius,bone):
 pts=[Vector(p) for p in pts];vs=[];fs=[];N=6
 for i,p in enumerate(pts):
  d=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized();u=d.cross(Vector((0,1,0))).normalized();v=d.cross(u)
  for k in range(N):vs.append(p+radius*(u*math.cos(k*math.tau/N)+v*math.sin(k*math.tau/N)))
 for i in range(len(pts)-1):
  for k in range(N):fs.append((i*N+k,i*N+(k+1)%N,(i+1)*N+(k+1)%N,(i+1)*N+k))
 fs.extend([tuple(reversed(range(N))),tuple((len(pts)-1)*N+k for k in range(N))]);return mesh(name,vs,fs,gold,bone)
feathers=0
for side,sg,bodySide in [('R',1,'L'),('L',-1,'R')]:
 for layer,count in [('Primary',16),('Secondary',15),('Covert',14)]:
  for i in range(count):
   t=i/(count-1);x=.38+1.67*t;z=1.96+.39*t;y={'Primary':-.31,'Secondary':-.265,'Covert':-.22}[layer]
   root=Vector((sg*x,y,z))
   if layer=='Primary':tip=Vector((sg*(.70+2.02*t),y+.025,1.12+1.13*t));width=.095+.025*math.sin(t*math.pi)
   elif layer=='Secondary':tip=Vector((sg*(x+.24+.47*t),y+.025,z-.42+.24*t));width=.083
   else:tip=Vector((sg*(x+.12+.27*t),y+.025,z-.23+.11*t));width=.070
   bone=('WingRoot.' if t<.28 else 'WingElbow.' if t<.67 else 'WingWrist.')+side
   d=(tip-root).normalized();cross=Vector((-d.z,0,d.x)).normalized()
   def point(v,u):
    center=root.lerp(tip,v)+Vector((sg*.08*math.sin(math.pi*v),.018*math.sin(math.pi*v),.055*math.sin(math.pi*v)))
    w=width*math.sin(math.pi*v)**.65*(1-.34*v)
    return center+cross*(u*w)+Vector((0,.009*(1-abs(u))*math.sin(math.pi*v),0))
   nu=6;nv=20;vs=[point(j/nv,i/nu*2-1) for j in range(nv+1) for i in range(nu+1)];fs=[]
   for j in range(nv):
    for k in range(nu):a=j*(nu+1)+k;fs.append((a,a+1,a+nu+2,a+nu+1))
   name='R40_Feather_'+side+'_'+layer+'_'+str(i);mesh(name,vs,fs,gold,bone,.002);feathers+=1
   tube(name+'_Quill',[point(j/24,0)+Vector((0,.001,0)) for j in range(1,24)],.0017,bone)
   for row in range(1,7):
    v=.12+row*.105
    for sign in [-1,1]:tube(name+'_Etch'+str(row)+str(sign),[point(v+.065*k/4,sign*.88*k/4)+Vector((0,.0015,0)) for k in range(5)],.00065,bone)
 # Pointed overlapping shoulder petals replace blunt lower strips; inner shoulder cup remains.
 for layer in range(3):
  base=[(.21,.08,1.86),(.39,.025,1.955),(.435,.02,1.815),(.335,.145,1.735),(.22,.145,1.80)]
  pts=[Vector((sg*(.25+(x-.25)*(1-layer*.10)),y+.006*layer,z-.046*layer)) for x,y,z in base]
  center=sum(pts,Vector())/len(pts)+Vector((0,.035,0));vs=pts+[center];fs=[(i,(i+1)%len(pts),len(pts)) for i in range(len(pts))]
  bone='upperarm01.'+bodySide;name='R40_PointedPauldron_'+side+str(layer);mesh(name,vs,fs,ivory,bone,.005);tube(name+'_Gold',pts+[pts[0]],.0026,bone)
# Author folding for the new wing layout: outer tips travel down beside the back.
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,state in mods:m.show_viewport=False
r.data.pose_position='POSE'
for name,rows in samples.items():
 r.animation_data.action=bpy.data.actions[name]
 for frame,row in enumerate(rows,1):
  s.frame_set(frame)
  for n in names:
   b=r.pose.bones[n];b.rotation_mode='QUATERNION';b.matrix_basis.identity()
  for side,sg in [('R',1),('L',-1)]:
   b=r.pose.bones['WingRoot.'+side]
   if 'SlowWalk' in name: angle=78+2*math.sin(frame*math.tau/max(len(rows),1))
   elif 'Dash' in name: angle=12+4*math.sin(frame*math.tau/max(len(rows),1))
   else: angle=60-56*math.sin(math.pi*(frame-1)/max(len(rows)-1,1))
   basis=b.bone.matrix_local.to_quaternion()
   b.rotation_quaternion=basis.inverted()@Quaternion((0,1,0),math.radians(sg*angle))@basis
  for n in names:
   b=r.pose.bones[n];b.keyframe_insert('rotation_quaternion',frame=frame,group=n);b.keyframe_insert('location',frame=frame,group=n)
for m,state in mods:m.show_viewport=state
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R41_Silhouette.blend'))
(out/'Geometry.json').write_text(json.dumps({'source':'Paladin_R39_HeadFeet.blend','new_feathers':feathers,'wing_rest_x_scale':.74,'wing_rest_height_scale':.43,'new_meshes':len(made),'retargeted_actions':list(samples),'scope':'Whole silhouette candidate; no visual similarity score claimed and not yet runtime replacement'},indent=2));print('R40_CREATED',feathers,len(made),flush=True)
s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1200;s.render.resolution_percentage=100
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
for label,rest,scale in [('Spread',True,5.9),('Folded',False,3.6)]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);s.camera.location=(0,8,1.35);s.camera.rotation_euler=(Vector((0,0,1.35))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
