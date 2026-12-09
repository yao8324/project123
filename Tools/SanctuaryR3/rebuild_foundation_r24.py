"""R24 body foundation: change the skeleton AND fitted meshes, not just armor decoration.
Repeatable from a preserved pre-foundation native baseline; keeps names/weights/actions.
"""
import bpy, math, json, shutil
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];current=P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend';baseline=P/'Blender/SanctuaryR3/Paladin_R3_PreFoundationR24.blend'
bpy.ops.wm.open_mainfile(filepath=str(current))
if bpy.data.objects['Paladin_R3_Rig'].get('foundation_R24'):
 assert baseline.exists();bpy.ops.wm.open_mainfile(filepath=str(baseline))
else:
 if baseline.exists():bpy.ops.wm.open_mainfile(filepath=str(baseline))
 else:shutil.copy2(current,baseline)
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.data.pose_position='REST'
old={b.name:(b.matrix_local.copy(),b.length,b.head_local.copy(),b.tail_local.copy()) for b in r.data.bones}
out=P/'Docs/KnightFidelity20261108/FoundationRound14';out.mkdir(parents=True,exist_ok=True)
def zmap(z):
 rows=[(0,0),(.13,.13),(.62,.66),(1.13,1.23),(1.30,1.39),(1.78,1.81),(1.94,1.96),(2.28,2.28)]
 for (a,b),(c,d) in zip(rows,rows[1:]):
  if a<=z<=c:return b+(d-b)*(z-a)/(c-a)
 return z

def core_bounds():
 report={}
 for key,prefixes in [('chest',('R02_CurvedBreastShell',)),('shoulders',('R03_R11_ShoulderShell','R03_LayeredShoulderShell')),('head',('R01_R7_OpenVisorHelmet',)),('hips',('R05_R11_HipShell',))]:
  pts=[o.matrix_world@v.co for o in s.objects if o.type=='MESH' and o.name.startswith(prefixes) for v in o.data.vertices]
  if pts:report[key]={'width':max(v.x for v in pts)-min(v.x for v in pts),'bottom':min(v.z for v in pts),'top':max(v.z for v in pts)}
 report['joints']={n:list(r.data.bones[n].head_local) for n in ['Pelvis','Spine','Head','UpperArm.R','Forearm.R','Hand.R','Thigh.R','Shin.R','Foot.R']}
 return report
before=core_bounds()
# Store a neutral clay comparison of the actual meshes, not a new concept rendering.
clay=bpy.data.materials.new('R24_ReviewClay');clay.diffuse_color=(.42,.44,.47,1);clay.use_nodes=True
bs=next(n for n in clay.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.42,.44,.47,1);bs.inputs['Roughness'].default_value=.65
s.cycles.samples=20;s.render.resolution_x=900;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
s.camera.location=(0,6,1.2);s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler()
original_hidden={o.name:o.hide_render for o in s.objects}
def review(label):
 for o in s.objects:
  if o.type=='MESH' and o.parent==r:
   o.hide_render=o.name.startswith(('W01_','W02_','S01_','S02_','R01_R8_','C01_')) or any(k in o.name for k in ['Gilt','Gold','Laurel','Relief','Woven'])
 s.view_layers[0].material_override=clay;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
 s.view_layers[0].material_override=None
 for o in s.objects:o.hide_render=original_hidden.get(o.name,False)
review('Before_Clay')
bpy.context.view_layer.objects.active=r;r.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:
 n=b.name
 if n.startswith(('Wing','Feather_')):
  b.head+=Vector((0,0,.05));b.tail+=Vector((0,0,.05));continue
 if n.startswith(('UpperArm.','Forearm.','Hand.')):
  sg=1 if n.endswith('.R') else -1
  points={'UpperArm':((.29,0,1.81),(.34,.02,1.50)),'Forearm':((.34,.02,1.50),(.36,.08,1.18)),'Hand':((.36,.08,1.18),(.36,.13,1.05))}
  h,t=points[n.split('.')[0]];b.head=(h[0]*sg,h[1],h[2]);b.tail=(t[0]*sg,t[1],t[2])
 else:
  for attr in ['head','tail']:
   p=getattr(b,attr).copy();p.z=zmap(p.z)
   if n.startswith(('Thigh.','Shin.','Foot.')):p.x*=.15/.18
   elif n.startswith('Cloth.'):p.x*=.85
   setattr(b,attr,p)
 b.align_roll(old[n][0].to_3x3()@Vector((0,0,1)))
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
new={b.name:(b.matrix_local.copy(),b.length) for b in r.data.bones}
def follow(p,o,radial=1,stretch=True):
 total=Vector();amount=0
 for group in o['groups']:
  name,w=group
  if name not in old:continue
  q=old[name][0].inverted()@p;q.x*=radial;q.z*=radial
  if stretch:q.y*=new[name][1]/old[name][1]
  total+=(new[name][0]@q)*w;amount+=w
 return total/amount if amount else p
changed=[]
for o in s.objects:
 if o.type!='MESH' or o.parent!=r:continue
 o.data=o.data.copy();inv=o.matrix_world.inverted();name=o.name
 for v in o.data.vertices:
  p=o.matrix_world@v.co
  groups=[(o.vertex_groups[g.group].name,g.weight) for g in v.groups]
  if name.startswith(('R02_','R23_','C01_')) or (name.startswith('R05_') and any(n=='Pelvis' for n,w in groups)):
   scale=.84+.04*max(0,min(1,(p.z-1.39)/.40));p.x*=scale;p.y*=.94;p.z=zmap(p.z)
  elif name.startswith('R01_') and not name.startswith('R01_R8_'):
   p.x*=.90;p.y*=.94;p.z=zmap(p.z)
  elif name.startswith(('R03_','R21_Shoulder')):p=follow(p,{'groups':groups},.90)
  elif name.startswith(('R05_','R06_','R21_Greave')):p=follow(p,{'groups':groups},.90)
  elif name.startswith(('R04_','S01_','S02_')):p=follow(p,{'groups':groups},1,False)
  else:p=follow(p,{'groups':groups})
  v.co=inv@p
 changed.append(name)
# Closed flexible cores keep the pelvis/elbow joints anatomical when cloth or plates move.
steel=bpy.data.materials['R3_Armor_ShadowSteel']
for name,center,radii,bone in [('R24_PelvisUnderlayer',(0,0,1.20),(.17,.115,.13),'Pelvis')]+[(f'R24_ElbowUnderlayer_{side}',tuple(r.data.bones['Forearm.'+side].head_local),(.060,.062,.065),'Forearm.'+side) for side in ['R','L']]:
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,location=center)
 o=bpy.context.object;o.name=name;o.scale=radii;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.parent=r;o.data.materials.append(steel)
 for f in o.data.polygons:f.use_smooth=True
 o.vertex_groups.new(name=bone).add(list(range(len(o.data.vertices))),1,'REPLACE')
 o.modifiers.new('Flexible joint skin','ARMATURE').object=r
r['foundation_R24']=True
review('After_Clay')
after=core_bounds();r.data.pose_position='POSE'
bpy.ops.wm.save_as_mainfile(filepath=str(current))
(out/'Measurements.json').write_text(json.dumps({'before':before,'after':after,'mesh_count':len(changed),'bones':len(r.data.bones),'actions':[a.name for a in bpy.data.actions],'scope':'First foundation correction; not final resemblance or retarget/collision acceptance'},indent=2))
print('FOUNDATION_R24_COMPLETE')
