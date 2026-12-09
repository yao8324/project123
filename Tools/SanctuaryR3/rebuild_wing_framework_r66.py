"""Replace placeholder rods, balls and box harness with forged wing fittings."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound57';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R65_FittedArms.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];steel=bpy.data.materials['R3_Armor_ShadowSteel']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name=='W01_BackHarness' or o.name.startswith(('R48_Frame_','R48_Hinge_')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Move each complete wing assembly rearward to clear the raised upper arm.
wing_offset=Vector((0,-.070,0))
for ob in s.objects:
 if ob.type=='MESH' and ob.name.startswith('R48Feather_'):
  inv=ob.matrix_world.inverted()
  for v in ob.data.vertices:v.co=inv@(ob.matrix_world@v.co+wing_offset)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:
 if b.name.startswith(('WingRoot.','WingElbow.','WingWrist.','R48Feather_')):b.head+=wing_offset;b.tail+=wing_offset
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
for side in ['R','L']:
 for prefix in ['WingRoot.','WingElbow.','WingWrist.']:
  name=prefix+side;b=r.data.bones[name];a=b.head_local.copy();end=b.tail_local.copy();axis=(end-a).normalized();front=Vector((0,1,0));front=(front-axis*front.dot(axis)).normalized();across=axis.cross(front).normalized()
  def center(t):return a.lerp(end,t)+across*.014*math.sin(math.pi*t)
  def radius(t):return .017+.019*math.sin(math.pi*t)**.65
  # Flattened tapered forging instead of a constant-radius rod.
  def frame(u,v):
   ang=u*math.tau;return center(v)+across*(radius(v)*math.cos(ang))+front*(.015*math.sin(ang))
  patch('R66_ForgedLink_'+name,frame,20,36,gold,name,0,True)
  for t in [0,1]:
   pts=[frame(i/20,t) for i in range(20)];mesh('R66_LinkEnd_'+name+str(t),pts,[tuple(range(20))],gold,name)
  for sign in [-1,1]:
   tube('R66_LinkRaisedEdge_'+name+str(sign),[center(t)+across*(sign*radius(t)*.73)+front*.013 for t in [i/36 for i in range(37)]],.002,gold,name)
  # Radial medallion hinge: dark recess, gilt rim, eight raised petals and central boss.
  def disk(label,rad,depth,mat,yoff):
   vs=[];fs=[];N=48
   for off in [-depth/2,depth/2]:
    for i in range(N):
     q=math.tau*i/N;vs.append(a+Vector((rad*math.cos(q),yoff+off,rad*math.sin(q))))
   fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
   return mesh(label+name,vs,fs,mat,name)
  disk('R66_HingeBase_',.046,.018,gold,.003);disk('R66_HingeInset_',.035,.004,steel,.015);disk('R66_HingeBoss_',.012,.009,gold,.022)
  for rad in [.040,.017]:tube('R66_HingeRing_'+name+str(rad),[a+Vector((rad*math.cos(math.tau*i/48),.023,rad*math.sin(math.tau*i/48))) for i in range(49)],.0026,gold,name)
  for j in range(8):
   ang=math.tau*j/8;d=Vector((math.cos(ang),0,math.sin(ang)));tangent=Vector((-math.sin(ang),0,math.cos(ang)))
   pts=[a+d*.019+Vector((0,.024,0)),a+d*.028+tangent*.004+Vector((0,.026,0)),a+d*.037+Vector((0,.024,0)),a+d*.028-tangent*.004+Vector((0,.026,0))]
   mesh('R66_HingePetal_'+name+str(j),pts,[(0,1,2,3)],gold,name,.0015,True)
# Shield-shaped harness shell, shallow and curved, replacing the rectangular block.
outline=[(0,1.945),(.15,1.89),(.17,1.75),(.105,1.59),(0,1.52),(-.105,1.59),(-.17,1.75),(-.15,1.89)]
vs=[(0,-.286,1.75)]+[(x,-.245,z) for x,z in outline];fs=[(0,i+1,(i+1)%8+1) for i in range(8)]
mesh('R66_BackHarness',vs,fs,ivory,'spine03',.012,True)
tube('R66_HarnessBorder',[(x,-.248,z) for x,z in outline+[outline[0]]],.004,gold,'spine03')
tube('R66_HarnessKeel',[(0,-.249,1.535),(0,-.290,1.75),(0,-.249,1.93)],.004,gold,'spine03')
for side in ['R','L']:
 a=r.data.bones['WingRoot.'+side].head_local.copy();sg=1 if a.x>0 else -1
 tube('R66_HarnessStrut_'+side,[Vector((sg*.055,-.27,1.79)),Vector((sg*.13,-.275,1.84)),a],.014,gold,'spine03')
# New fittings use existing hinge bones; no animation or feather geometry is rebaked.
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R66_ForgedWings.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R65_FittedArms.blend','removed':removed,'added':added,'scope':'Wing frame and harness geometry only; 90 feather shapes and three clips retained; complete wing assemblies moved 70mm rearward for raised-arm clearance.'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1200;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,rest,pos,center,scale in [('Spread',True,(0,8,1.4),(0,0,1.35),6.0),('Folded',False,(0,8,1.2),(0,0,1.2),3.05),('Back',False,(2,-7,1.5),(0,-.1,1.35),2.8),('Hinge',True,(1,4,2.3),(.72,-.25,2.12),.48)]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);bpy.context.view_layer.update();s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R66_COMPLETE',len(added))
