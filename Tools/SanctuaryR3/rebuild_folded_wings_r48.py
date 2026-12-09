import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound38';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R47_SwordGrip.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];made=[];r.data.pose_position='REST'
for o in list(s.objects):
 if o.type=='MESH' and (o.name.startswith('W02_') or (o.name.startswith('W01_') and o.name!='W01_BackHarness')):bpy.data.objects.remove(o,do_unlink=True)
source=(P/'Tools/SanctuaryR3/rebuild_silhouette_r41.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','tube']:exec(ast.get_source_segment(source,node))
specs=[];paths={};main=[]
for side,sg in [('R',1),('L',-1)]:
 paths[side]=[Vector((sg*x,y,z)) for x,y,z in [(.22,-.24,1.86),(.72,-.26,2.12),(1.48,-.29,2.29),(2.08,-.31,2.36)]]
 for layer,count in [('Primary',16),('Secondary',15),('Covert',14)]:
  for i in range(count):
   t=i/(count-1);x=.35+1.68*t;z=1.93+.42*t;y={'Primary':-.36,'Secondary':-.32,'Covert':-.28}[layer];root=Vector((sg*x,y,z))
   if layer=='Primary':tip=Vector((sg*(.70+2.02*t),y+.025,1.12+1.13*t));width=.095+.025*math.sin(t*math.pi)
   elif layer=='Secondary':tip=Vector((sg*(x+.24+.47*t),y+.025,z-.42+.24*t));width=.083
   else:tip=Vector((sg*(x+.12+.27*t),y+.025,z-.23+.11*t));width=.070
   parent=('WingRoot.' if x<.72 else 'WingElbow.' if x<1.48 else 'WingWrist.')+side;name=f'R48Feather_{side}_{layer}_{i}';specs.append((name,parent,root,tip,width,sg,t))
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for side in paths:
 for j,prefix in enumerate(['WingRoot.','WingElbow.','WingWrist.']):
  name=prefix+side;b=r.data.edit_bones[name];b.head=paths[side][j];b.tail=paths[side][j+1];main.append(name)
for name,parent,root,tip,width,sg,t in specs:
 b=r.data.edit_bones.new(name);b.head=root;b.tail=tip;b.parent=r.data.edit_bones[parent];b.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
for name,parent,root,tip,width,sg,t in specs:
 d=(tip-root).normalized();cross=Vector((-d.z,0,d.x)).normalized()
 def point(v,u):
  center=root.lerp(tip,v)+Vector((sg*.045*math.sin(math.pi*v),.012*math.sin(math.pi*v),.025*math.sin(math.pi*v)))
  w=width*math.sin(math.pi*v)**.65*(1-.34*v);return center+cross*u*w+Vector((0,.007*(1-abs(u))*math.sin(math.pi*v),0))
 nu=6;nv=20;vs=[point(j/nv,k/nu*2-1) for j in range(nv+1) for k in range(nu+1)];fs=[]
 for j in range(nv):
  for k in range(nu):a=j*(nu+1)+k;fs.append((a,a+1,a+nu+2,a+nu+1))
 mesh(name,vs,fs,gold,name,.002);tube(name+'_Quill',[point(j/24,0)+Vector((0,.001,0)) for j in range(1,24)],.0017,name)
 for row in range(1,7):
  v=.12+row*.105
  for sign in [-1,1]:tube(name+'_Vein'+str(row)+str(sign),[point(v+.065*k/4,sign*.88*k/4)+Vector((0,.0015,0)) for k in range(5)],.00065,name)
for side in paths:
 for j,prefix in enumerate(['WingRoot.','WingElbow.','WingWrist.']):
  name=prefix+side;a,b=paths[side][j:j+2];tube('R48_Frame_'+name,[a.lerp(b,k/10) for k in range(11)],.023,name)
  vs=[];fs=[];N=20;M=10
  for row in range(M+1):
   theta=math.pi*row/M
   for k in range(N):phi=math.tau*k/N;vs.append(a+Vector((.045*math.sin(theta)*math.cos(phi),.045*math.cos(theta),.045*math.sin(theta)*math.sin(phi))))
  for row in range(M):
   for k in range(N):fs.append((row*N+k,row*N+(k+1)%N,(row+1)*N+(k+1)%N,(row+1)*N+k))
  mesh('R48_Hinge_'+name,vs,fs,gold,name)
# Three physical wing links fold into a zigzag; each feather turns down around its own root.
newnames=[a[0] for a in specs];oldnames=[b.name for b in r.data.bones if b.name.startswith(('Wing','Feather'))];names=oldnames+newnames;mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,shown in mods:m.show_viewport=False
r.data.pose_position='POSE';actions=[a for a in bpy.data.actions if a.name.startswith('R34_')]
def set_orientation(name,direction,fold,spine):
 b=r.pose.bones[name];rest=b.bone.matrix_local.to_quaternion();axis=b.bone.tail_local-b.bone.head_local;q=axis.normalized().rotation_difference(direction.normalized());q=Quaternion().slerp(q,fold);matrix=(spine@q@rest).to_matrix().to_4x4();matrix.translation=b.matrix.translation;b.matrix=matrix;bpy.context.view_layer.update()
for action in actions:
 r.animation_data.action=action;start,end=map(int,action.frame_range)
 for frame in range(start,end+1):
  s.frame_set(frame)
  for n in names:r.pose.bones[n].matrix_basis.identity();r.pose.bones[n].rotation_mode='QUATERNION'
  bpy.context.view_layer.update();parent=r.pose.bones['WingRoot.R'].parent;spine=parent.matrix.to_quaternion()@parent.bone.matrix_local.to_quaternion().inverted()
  if 'SlowWalk' in action.name:fold=.98+.02*math.sin(frame*math.tau/max(end-start,1))
  elif 'Dash' in action.name:fold=.06+.04*math.sin(frame*math.tau/max(end-start,1))
  else:fold=.95*(1-math.sin(math.pi*(frame-start)/max(end-start,1)))
  for side,sg in [('R',1),('L',-1)]:
   for prefix,vec in [('WingRoot.',(sg*.38,-.05,.40)),('WingElbow.',(sg*.10,-.06,-.77)),('WingWrist.',(sg*.08,-.04,.60))]:set_orientation(prefix+side,Vector(vec),fold,spine)
  for name,parent,root,tip,width,sg,t in specs:set_orientation(name,Vector((sg*(.07+.12*t),-.10,-1)),fold,spine)
  for n in names:
   b=r.pose.bones[n];b.keyframe_insert('rotation_quaternion',frame=frame,group=n);b.keyframe_insert('location',frame=frame,group=n)
 print('BAKED',action.name,flush=True)
for m,shown in mods:m.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R48_ArticulatedWings.blend'))
(out/'Wings.json').write_text(json.dumps({'source':'Paladin_R47_SwordGrip.blend','feather_count':len(specs),'new_feather_bones':len(newnames),'actions':[a.name for a in actions],'scope':'New three-link folding with individual feather hinges; collision and runtime integration pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1200;s.render.resolution_percentage=100
for label,rest,scale in [('Spread',True,6.0),('Folded',False,3.6)]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);s.camera.location=(0,8,1.35);s.camera.rotation_euler=(Vector((0,0,1.35))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
