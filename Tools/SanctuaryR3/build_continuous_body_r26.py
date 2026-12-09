"""Continuous closed fitted underbody; review candidate before replacing production FBX."""
import bpy, bmesh, math, json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.data.pose_position='REST'
out=P/'Docs/KnightFidelity20261108/BodyRound16';out.mkdir(parents=True,exist_ok=True)
parts=[]
def ell(name,center,scale):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=20,location=center)
 o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);parts.append(o);return o

def loft(name,rows):
 # Catmull-Rom interpolation makes the anatomical sections flow without ring ledges.
 dense=[]
 for j in range(len(rows)-1):
  a=rows[max(0,j-1)];b=rows[j];c=rows[j+1];d=rows[min(len(rows)-1,j+2)]
  for k in range(6):
   t=k/6
   dense.append(tuple(.5*(2*b[q]+(-a[q]+c[q])*t+(2*a[q]-5*b[q]+4*c[q]-d[q])*t*t+(-a[q]+3*b[q]-3*c[q]+d[q])*t*t*t) for q in range(5)))
 rows=dense+[rows[-1]]
 vs=[];fs=[];N=40
 for x,y,z,rx,ry in rows:
  for k in range(N):
   a=k*math.tau/N;vs.append((x+rx*math.cos(a),y+ry*math.sin(a),z))
 for j in range(len(rows)-1):
  for k in range(N):fs.append((j*N+k,j*N+(k+1)%N,(j+1)*N+(k+1)%N,(j+1)*N+k))
 fs.extend([tuple(reversed(range(N))),tuple((len(rows)-1)*N+k for k in range(N))])
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);parts.append(o);return o
# Ribcage, waist and pelvis form one continuous volume, with anatomically changing sections.
loft('Core',[(0,0,1.10,.095,.073),(0,-.008,1.18,.175,.105),(0,-.012,1.28,.179,.115),(0,0,1.39,.135,.087),(0,0,1.47,.145,.095),(0,0,1.58,.185,.118),(0,.006,1.70,.207,.125),(0,0,1.79,.21,.106),(0,0,1.84,.14,.075),(0,0,1.90,.066,.061),(0,0,2.025,.063,.060)])
ell('Cranium',(0,0,2.115),(.079,.080,.126));ell('Jaw',(0,.010,2.023),(.060,.064,.077))
for side,sg in [('R',1),('L',-1)]:
 # Clavicle bridge meets deltoid, not a floating shoulder ball.
 o=ell('Trapezius'+side,(sg*.205,-.008,1.79),(.115,.076,.070))
 ell('Deltoid'+side,(sg*.285,0,1.77),(.069,.073,.092))
 loft('Arm'+side,[(sg*.29,0,1.82,.052,.059),(sg*.303,.003,1.73,.060,.063),(sg*.319,.01,1.63,.053,.060),(sg*.34,.02,1.50,.044,.047),(sg*.345,.032,1.44,.050,.054),(sg*.351,.048,1.34,.046,.052),(sg*.36,.08,1.18,.032,.037),(sg*.36,.095,1.12,.032,.033)])
 # Palm and existing finger shapes seed the continuous hand under the segmented gauntlet.
 # Use the actual gauntlet palm rather than a guessed mitten below its fingers.
 for old in list(s.objects):
  if old.type!='MESH' or not old.name.startswith(('R04_RightGripFinger','R04_RightOpposedThumb','R04_R12_LeftFinger','R04_R12_LeftThumb','R04_RightPalm','R04_R12_LeftPalmUnderlayer')):continue
  if not any(g.name=='Hand.'+side for g in old.vertex_groups):continue
  o=old.copy();o.data=old.data.copy();s.collection.objects.link(o);o.matrix_world=old.matrix_world.copy();o.parent=None;o.modifiers.clear();o.vertex_groups.clear()
  # The closed finger under-surface stays below each metal plate.
  center=sum((v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
  for v in o.data.vertices:v.co=center+(v.co-center)*.94
  parts.append(o)
 loft('Leg'+side,[(sg*.13,0,1.35,.035,.045),(sg*.145,0,1.27,.063,.075),(sg*.15,0,1.21,.079,.089),(sg*.15,-.005,1.16,.084,.091),(sg*.15,-.002,1.05,.079,.092),(sg*.15,.004,.91,.071,.083),(sg*.15,.010,.78,.059,.067),(sg*.15,.015,.66,.050,.056),(sg*.15,-.006,.55,.058,.069),(sg*.15,-.017,.43,.061,.073),(sg*.15,-.009,.30,.044,.052),(sg*.15,0,.13,.031,.037),(sg*.15,.025,.065,.035,.041)])
 ell('Foot'+side,(sg*.15,.095,.066),(.043,.136,.042))
# Fuse all intersections, then remove only detached finger seed fragments if any.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='R26_ContinuousHumanUnderbody'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.modifiers.new('Watertight body union','REMESH');m.mode='VOXEL';m.voxel_size=.006;m.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=m.name)
bm=bmesh.new();bm.from_mesh(o.data)
remaining=set(bm.verts);components=[]
while remaining:
 seed=remaining.pop();group={seed};stack=[seed]
 while stack:
  v=stack.pop()
  for e in v.link_edges:
   u=e.other_vert(v)
   if u in remaining:remaining.remove(u);group.add(u);stack.append(u)
 components.append(group)
components.sort(key=len,reverse=True)
detached=sum(len(c) for c in components[1:])
if detached:bmesh.ops.delete(bm,geom=[v for c in components[1:] for v in c],context='VERTS')
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
m=o.modifiers.new('Anatomical surface relaxation','SMOOTH');m.factor=.65;m.iterations=7;bpy.ops.object.modifier_apply(modifier=m.name)
# Keep weight transitions local to each anatomical chain. No wing/cloth influence.
def smooth(a,b,z):
 t=max(0,min(1,(z-a)/(b-a)));return t*t*(3-2*t)
for n in ['Pelvis','Spine','Head']+[p+'.'+side for side in ['R','L'] for p in ['UpperArm','Forearm','Hand','Thigh','Shin','Foot']]:o.vertex_groups.new(name=n)
for v in o.data.vertices:
 x,y,z=v.co;side='R' if x>0 else 'L';ax=abs(x)
 if ax>.235 and z>1.015:
  if z>1.68:
   t=smooth(.21,.30,ax);weights={'UpperArm.'+side:t,'Spine':1-t}
  elif z>1.40:
   t=smooth(1.43,1.57,z);weights={'UpperArm.'+side:t,'Forearm.'+side:1-t}
  else:
   t=smooth(1.13,1.24,z);weights={'Forearm.'+side:t,'Hand.'+side:1-t}
 elif z<1.25:
  if z>1.10:
   t=smooth(1.10,1.24,z);weights={'Pelvis':t,'Thigh.'+side:1-t}
  elif z>.56:
   t=smooth(.59,.73,z);weights={'Thigh.'+side:t,'Shin.'+side:1-t}
  else:
   t=smooth(.105,.22,z);weights={'Shin.'+side:t,'Foot.'+side:1-t}
 elif z>1.84:
  t=smooth(1.84,1.98,z);weights={'Spine':1-t,'Head':t}
 else:
  t=smooth(1.35,1.54,z);weights={'Pelvis':1-t,'Spine':t}
 for n,w in weights.items():
  if w>0:o.vertex_groups[n].add([v.index],w,'REPLACE')
mat=bpy.data.materials.get('R26_CharcoalFlexibleBody') or bpy.data.materials.new('R26_CharcoalFlexibleBody');mat.use_nodes=True
bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.022,.027,.033,1);bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=.72
mat.diffuse_color=(.022,.027,.033,1);o.data.materials.clear();o.data.materials.append(mat)
for f in o.data.polygons:f.use_smooth=True
o.parent=r;o.modifiers.new('Continuous human skin','ARMATURE').object=r
# Rerebrace and its matching gilt are fitted as one assembly outside the upper-arm volume.
for plate in s.objects:
 if plate.type!='MESH' or not plate.name.startswith(('R03_R16_FittedRerebrace','R03_R16_RerebraceGilt')):continue
 bone=next(g.name for g in plate.vertex_groups if g.name.startswith('UpperArm.'))
 b=r.data.bones[bone];axis=(b.tail_local-b.head_local).normalized();inv=plate.matrix_world.inverted();plate.data=plate.data.copy()
 for v in plate.data.vertices:
  p=plate.matrix_world@v.co;center=b.head_local+axis*(p-b.head_local).dot(axis)
  v.co=inv@(center+(p-center)*1.22)
# The side review exposed floating knee shields inherited from the old armor.
# Move each shield and all its trim together onto the continuous knee envelope.
for side in ['R','L']:
 pieces=[a for a in s.objects if a.type=='MESH' and a.name.startswith(('R05_PointKneeShield','R05_KneeGoldBorder','R05_KneeCenterRidge')) and any(g.name=='Shin.'+side for g in a.vertex_groups)]
 shell=next(a for a in pieces if a.name.startswith('R05_PointKneeShield'))
 back=min((shell.matrix_world@v.co).y for v in shell.data.vertices)
 delta=.078-back
 for a in pieces:
  a.data=a.data.copy();inv=a.matrix_world.inverted()
  for v in a.data.vertices:
   p=a.matrix_world@v.co;p.y+=delta;v.co=inv@p
# Superseded disconnected filler meshes are removed from this candidate only.
removed=[]
for old in list(s.objects):
 if old.type=='MESH' and old.name.startswith(('R24_','R01_NeckFlexibleUnderlayer','R02_R10_WaistFlexibleUnderlayer','R03_R16_UpperArmUnderlayer')):
  removed.append(old.name);bpy.data.objects.remove(old,do_unlink=True)
bm=bmesh.new();bm.from_mesh(o.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0,bad
report={'vertices':len(o.data.vertices),'faces':len(o.data.polygons),'nonmanifold_edges':bad,'connected_components':1,'detached_seed_vertices_removed':detached,'superseded_fillers':removed,'body_height':max(v.co.z for v in o.data.vertices)-min(v.co.z for v in o.data.vertices),'scope':'Continuous underbody candidate. Existing armor retained; visual fit and dynamic intersection review still required.'}
(out/'BodyMeshValidation.json').write_text(json.dumps(report,indent=2));print('BODY_VALIDATION',report)
r['continuous_body_R26']=True;r.data.pose_position='POSE'
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R26_BodyCandidate.blend'))
r.data.pose_position='REST';s.view_layers[0].material_override=None;s.cycles.samples=20;s.render.resolution_x=900;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
hidden={a.name:a.hide_render for a in s.objects}
for mode in ['Body','Armor']:
 for a in s.objects:
  if a.type=='MESH' and a.parent==r:a.hide_render=(a!=o) if mode=='Body' else a.name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_'))
 for label,pos in [('Front',(0,6,1.2)),('Side',(6,0,1.2))]:
  s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.14))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(mode+'_'+label+'.png'));bpy.ops.render.render(write_still=True)
print('R26_BODY_CANDIDATE_COMPLETE')
