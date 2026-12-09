"""Fan silhouette and embossed barbs; keep the three-link action semantics."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound67';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R74_CleanHelmet.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[];removed=[];specs=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for b in r.data.bones:
 if not b.name.startswith('R48Feather_'):continue
 _,side,layer,index=b.name.split('_');count={'Primary':16,'Secondary':15,'Covert':14}[layer];t=int(index)/(count-1);sg=1 if side=='R' else -1;root=b.head_local.copy();tip=root.copy()
 if layer=='Primary':tip.x=sg*(.60+2.25*t)*.92;tip.z=.97+1.49*t**1.18;width=.088+.008*math.sin(math.pi*t)
 elif layer=='Secondary':tip.x=root.x+sg*(.24+.50*t)*.92;tip.z=root.z-.42+.50*t;width=.072
 else:tip.x=root.x+sg*(.12+.27*t)*.92;tip.z=root.z-.23+.21*t;width=.055
 tip.y=root.y+.025
 if layer=='Primary':tip=root+(tip-root)*1.25
 specs.append((b.name,b.parent.name,root,tip,width,sg,t))
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith('R48Feather_'):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for name,parent,root,tip,width,sg,t in specs:r.data.edit_bones[name].tail=tip
bpy.ops.object.mode_set(mode='OBJECT')
for name,parent,root,tip,width,sg,t in specs:
 d=(tip-root).normalized();cross=Vector((-d.z,0,d.x)).normalized()
 def point(u,v):
  q=2*u-1;center=root.lerp(tip,v)+Vector((sg*.045*math.sin(math.pi*v),.025*math.sin(math.pi*v),-.025*math.sin(math.pi*v)));w=width*math.sin(math.pi*v)**.70*(1-.20*v)
  # Relief is in the feather surface, avoiding hundreds of separate floating tubes.
  barbs=.0006*(.5+.5*math.cos(math.tau*16*(v-.10*abs(q))))*math.sin(math.pi*v)*max(0,1-abs(q))**.35
  return center+cross*q*w+Vector((0,.010*(1-abs(q))*math.sin(math.pi*v)+barbs,0))
 patch(name,point,16,64,gold,name,.002,True)
 tube(name+'_Quill',[point(.5,j/40)+Vector((0,.0015,0)) for j in range(1,40)],.0018,gold,name)
 # Edge catches light across the broad gold fan; tapering surface keeps a pointed tip.
 for edge in [0,1]:tube(name+'_Rim'+str(edge),[point(edge,j/32)+Vector((0,.0004,0)) for j in range(1,32)],.00065,gold,name)
 items=[bpy.data.objects[n] for n in added if n==name or n.startswith(name+'_')]
 for o in items:
  bpy.context.view_layer.objects.active=o
  for m in list(o.modifiers):
   if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 bpy.ops.object.select_all(action='DESELECT')
 for o in items:o.select_set(True)
 bpy.context.view_layer.objects.active=bpy.data.objects[name];bpy.ops.object.join()
# Recompute feather orientations from the changed rest axes, preserving all body/weapon curves.
source=(P/'Tools/SanctuaryR3/compact_wings_r59.py').read_text();start=source.index('# Three physical wing links');end=source.index("r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile")
exec(source[start:end])
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R76_FanWings.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R74_CleanHelmet.blend','feather_count':len(specs),'change':'Outer long feathers fan outward/up; three overlapping layers; 16 embossed barb rows in each curved surface, raised quills and narrow rims; rebaked only wing and feather action channels.','scope':'Visual candidate pending contact and Unity checks; not promoted.'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1500;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,rest,pos,center,scale in [('Spread',True,(0,8,1.4),(0,0,1.4),5.8),('Folded',False,(0,8,1.2),(0,0,1.2),3.6),('Feather',True,(2,5,1.9),(1.55,-.30,1.9),1.25)]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);bpy.context.view_layer.update();s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R76_COMPLETE',len(specs),flush=True)
