import bpy,math,json
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound50';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R58_LayeredWings.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];specs=[]
for b in r.data.bones:
 if not b.name.startswith('R48Feather_'):continue
 _,side,layer,index=b.name.split('_');count={'Primary':16,'Secondary':15,'Covert':14}[layer];specs.append((b.name,b.parent.name,b.head_local.copy(),b.tail_local.copy(),0,1 if side=='R' else -1,int(index)/(count-1)))
# Three physical wing links fold into a zigzag; each feather turns down around its own root.
newnames=[a[0] for a in specs];oldnames=[b.name for b in r.data.bones if b.name.startswith(('Wing','Feather'))];names=oldnames+newnames;mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,shown in mods:m.show_viewport=False
r.data.pose_position='POSE';actions=[a for a in bpy.data.actions if a.name.startswith('R34_')]
def set_orientation(name,direction,fold,spine):
 b=r.pose.bones[name];rest=b.bone.matrix_local.to_quaternion();axis=b.bone.tail_local-b.bone.head_local;q=axis.normalized().rotation_difference(direction.normalized());q=Quaternion().slerp(q,fold);matrix=(spine@q@rest).to_matrix().to_4x4();matrix.translation=b.matrix.translation;b.matrix=matrix
 if not name.startswith('R48Feather_'):bpy.context.view_layer.update()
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
   for prefix,vec in [('WingRoot.',(sg*.15,-.08,.40)),('WingElbow.',(sg*.025,.015,-.77)),('WingWrist.',(sg*.015,-.015,.60))]:set_orientation(prefix+side,Vector(vec),fold,spine)
  for name,parent,root,tip,width,sg,t in specs:set_orientation(name,Vector((sg*(.03+.06*t),-.025,-1)),fold,spine)
  bpy.context.view_layer.update()
  for n in names:
   b=r.pose.bones[n];b.keyframe_insert('rotation_quaternion',frame=frame,group=n);b.keyframe_insert('location',frame=frame,group=n)
 print('BAKED',action.name,flush=True)
for m,shown in mods:m.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R59_CloseFold.blend'))

(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R58_LayeredWings.blend','change':'Folded root rearward component reduced from -.35 to -.08, feather rearward component from -.12 to -.025; rest geometry and open span retained.','scope':'Native animation candidate; collision and runtime checks required'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1400;s.render.resolution_percentage=100;r.data.pose_position='POSE';s.frame_set(1);s.camera.data.ortho_scale=2.9
for label,pos in [('FoldedFront',(0,8,1.25)),('FoldedSide',(8,0,1.25))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.15))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
