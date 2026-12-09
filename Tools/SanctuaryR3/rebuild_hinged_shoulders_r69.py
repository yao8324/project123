import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ShoulderRound60';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R67_FrontJumpWindup.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[];gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R44_','R53_')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for side,sg in [('L',1),('R',-1)]:
 for label in ['Top','Front','Back']:
  b=r.data.edit_bones.new('R69_'+label+'.'+side);b.head=(sg*.25,.015,1.865);b.tail=(sg*.25,.115,1.865);b.parent=r.data.edit_bones['upperarm01.'+side].parent
bpy.ops.object.mode_set(mode='OBJECT')
for side,sg in [('L',1),('R',-1)]:
 specs=[('Top',(.22,.015,1.895),(.425,.015,1.96),(0,1,0),(0,0,1),.075),('Front',(.25,.095,1.865),(.40,.105,1.80),(0,.12,.99),(0,.99,-.12),.065),('Back',(.25,-.07,1.865),(.40,-.075,1.80),(0,-.12,.99),(0,-.99,-.12),.065)]
 for label,aa,bb,cc,nn,width in specs:
  bone='R69_'+label+'.'+side;a=Vector(aa);b=Vector(bb);cross=Vector(cc);normal=Vector(nn)
  def leaf(u,t):
   q=2*u-1;w=width*(.65+.35*math.sin(math.pi*t))*max(.001,1-t)**.65;p=a.lerp(b,t)+cross*q*w+normal*(.022*(1-q*q)*math.sin(math.pi*t));p+=normal*(.012 if label=='Top' else .006 if label=='Front' else 0);p.x*=sg;return p
  name='R69_Plate_'+side+'_'+label;patch(name,leaf,16,24,ivory,bone,.003,True)
  for edge in [0,1]:tube(name+'_Rim'+str(edge),[leaf(edge,j/32) for j in range(33)],.0025,gold,bone)
  tube(name+'_Keel',[leaf(.5,j/32)+normal*.002 for j in range(33)],.002,gold,bone)
  for k in range(2):
   for edge in [0,1]:tube(name+'_Vein'+str(k)+str(edge),[leaf(.5+(edge-.5)*j/16,.22+k*.25+.13*j/16)+normal*.002 for j in range(17)],.001,gold,bone)
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,_ in mods:m.show_viewport=False
r.data.pose_position='POSE'
for action in [a for a in bpy.data.actions if a.name.startswith('R34_')]:
 r.animation_data.action=action
 for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
  s.frame_set(frame);bpy.context.view_layer.update();sp=r.pose.bones['spine03'];torso=sp.matrix.to_quaternion()@sp.bone.matrix_local.to_quaternion().inverted()
  for side,sg in [('L',1),('R',-1)]:
   arm=r.pose.bones['upperarm01.'+side];delta=torso.inverted()@arm.matrix.to_quaternion()@arm.bone.matrix_local.to_quaternion().inverted();lift=min(1,abs(delta.angle)/1.6)
   for label,axis,angle in [('Top',(0,1,0),-sg*.70),('Front',(0,0,1),-sg*1.15),('Back',(0,0,1),sg*.35)]:
    b=r.pose.bones['R69_'+label+'.'+side];hinge=Quaternion(Vector(axis),angle*lift)
    if label=='Front':hinge=Quaternion(Vector((0,1,0)),-sg*1.20*lift)@hinge
    q=torso@hinge@b.bone.matrix_local.to_quaternion();m=q.to_matrix().to_4x4();m.translation=arm.matrix.translation+torso@(b.bone.head_local-arm.bone.head_local);b.rotation_mode='QUATERNION';b.matrix=m;b.keyframe_insert('rotation_quaternion',frame=frame,group=b.name);b.keyframe_insert('location',frame=frame,group=b.name)
for m,shown in mods:m.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R69_HingedShoulders.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R67_FrontJumpWindup.blend','removed':removed,'added':added,'new_bones':6,'scope':'Three rigid shoulder panels per side with fixed local hinges; no large clearance translation or per-vertex fitting. Verification pending.'},indent=2));print('R69_COMPLETE')
