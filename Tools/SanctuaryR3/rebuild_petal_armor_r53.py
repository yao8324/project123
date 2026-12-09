"""Rebuild pointed petal pauldrons and sharpen the helmet on continuous R52 anatomy."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound44';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R52_Silhouette.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[];removed=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
# Retain only the fitted lowest shoulder cup as an overlapping joint cover.
for o in list(s.objects):
 if o.name.startswith('R44_') and not any('_'+side+'2' in o.name for side in ['L','R']):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
for side,sg in [('L',1),('R',-1)]:
 bone='upperarm01.'+side
 specs=[('Top',(.22,0,1.925),(.53,.005,1.985),(0,1,0),(0,0,1),.115),('Front',(.23,.133,1.825),(.48,.10,1.94),(0,.28,.96),(0,.96,-.28),.108),('Back',(.23,-.11,1.825),(.48,-.08,1.94),(0,-.28,.96),(0,-.96,-.28),.108)]
 for label,aa,bb,cc,nn,width in specs:
  a=Vector(aa);b=Vector(bb);cross=Vector(cc).normalized();normal=Vector(nn).normalized()
  def leaf(u,t):
   q=2*u-1;w=width*(.72+.42*math.sin(math.pi*t))*max(.0001,1-t)**.65
   p=a.lerp(b,t)+cross*(q*w)+normal*(.028*(1-q*q)*math.sin(math.pi*t));p.x*=sg;return p
  name='R53_Petal_'+side+'_'+label
  patch(name,leaf,16,32,ivory,bone,.004,True)
  for edge in [0,1]:tube(name+'_Gilt'+str(edge),[leaf(edge,j/32) for j in range(33)],.0032,gold,bone)
  tube(name+'_RaisedKeel',[leaf(.5,j/32)+normal*.002 for j in range(33)],.0026,gold,bone)
  for j in range(3):
   start=.19+j*.18
   for edge in [0,1]:tube(name+'_Vein'+str(j)+str(edge),[leaf(.5+(edge-.5)*k/16,start+.16*k/16)+normal*.002 for k in range(17)],.0012,gold,bone)
# Sharpen the crown and lower visor while retaining the enclosing anatomical envelope.
reshaped=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R39_') or o.name.startswith(('R39_Sabaton','R39_ClosedSole')):continue
 for v in o.data.vertices:
  p=v.co;upper=max(0,min(1,(p.z-2.18)/.11));front=max(0,min(1,(p.y-.04)/.12));lower=max(0,min(1,(2.085-p.z)/.13))
  p.z+=.045*upper**2;p.x*=1-.10*lower*front;p.y+=.012*lower*front
 reshaped.append(o.name)
# Fit the actual head and its enclosing helmet together to a shorter, narrower head unit.
def headmap(p):
 q=p.copy();blend=max(0,min(1,(q.z-1.91)/.065))*max(0,min(1,(.27-abs(q.x))/.10))
 q.x*=1-.085*blend;q.y=.04+(q.y-.04)*(1-.085*blend);q.z-=(q.z-1.94)*.15*blend
 return q
for o in s.objects:
 if o.type!='MESH' or not(o.parent==r or any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)):continue
 if o.name.startswith(('R48','W01_','W02_','R53_','R44_','R01_R8_')):continue
 for v in o.data.vertices:v.co=headmap(v.co)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:
 if b.name.startswith(('Wing','R48')):continue
 b.head=headmap(b.head);b.tail=headmap(b.tail)
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
# Apply thickness and fit only new petals to the neutral continuous body.
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 for v in o.data.vertices:
  for _ in range(4):
   hit,n,i,d=tree.find_nearest(v.co)
   if (v.co-hit).dot(n)>=.007:break
   v.co=hit+n*.0071
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R53_PetalArmor.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R52_Silhouette.blend','removed':removed,'added':added,'helmet_reshaped':reshaped,'scope':'Pointed shoulder and helmet candidate, requires motion and visual review'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=32;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
for label,pos,center,scale in [('Front',(0,8,1.2),(0,0,1.17),2.7),('UpperThreeQuarter',(2.2,6,2.1),(0,0,1.88),1.25),('Side',(6,0,1.7),(0,0,1.55),1.8)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A03_JumpAttack'];s.frame_set(48);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();center=sum((body.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();s.camera.location=center+Vector((3,7,.5));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=3.1;s.render.filepath=str(out/'Jump.png');bpy.ops.render.render(write_still=True)
