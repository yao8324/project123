"""Fit existing ornate armor and accessory chains onto R34 continuous anatomy."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound25';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R34_AnimatedAnatomy.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
with bpy.data.libraries.load(str(P/'Blender/SanctuaryR3/Paladin_R27_ArmorCandidate.blend'),link=False) as (src,dst):dst.objects=list(src.objects)
old=next(o for o in dst.objects if o and o.type=='ARMATURE');old.data.pose_position='REST';old.animation_data_clear()
mapping={'Root':'root','Pelvis':'root','Spine':'spine03','Head':'head'}
for side,ns in [('R','L'),('L','R')]:
 for oldn,newn in [('UpperArm','upperarm01'),('Forearm','lowerarm01'),('Hand','wrist'),('Thigh','upperleg01'),('Shin','lowerleg01'),('Foot','foot')]:mapping[oldn+'.'+side]=newn+'.'+ns
transforms={}
for name,target in mapping.items():
 a=old.data.bones[name];b=r.data.bones[target];start=b.head_local.copy();end=b.tail_local.copy()
 for prefix,nxt in [('UpperArm','lowerarm01'),('Forearm','wrist'),('Thigh','lowerleg01'),('Shin','foot')]:
  if name.startswith(prefix+'.'):end=r.data.bones[nxt+'.'+target.split('.')[-1]].head_local.copy()
 if name=='Spine':start=Vector((0,0,1.40));end=Vector((0,0,1.804))
 if name=='Pelvis':start=Vector((0,0,1.22));end=Vector((0,0,1.40))
 if name in ['Head','Root']:transforms[name]=Matrix.Identity(4);continue
 sourceaxis=(a.tail_local-a.head_local);axis=end-start;q=sourceaxis.rotation_difference(axis);rot=q.to_matrix().to_4x4()
 # Scale along the segment, keep radial armor thickness unchanged before surface clearance.
 u=sourceaxis.normalized();scale=Matrix.Identity(3);ratio=axis.length/sourceaxis.length
 if name.startswith(('Hand.','Foot.')):ratio=1.0 # Weapon and foot armor must not inherit a short wrist helper's length.
 for i in range(3):
  for j in range(3):scale[i][j]+=(ratio-1)*u[i]*u[j]
 transforms[name]=Matrix.Translation(start)@rot@scale.to_4x4()@Matrix.Translation(-a.head_local)
access=[b for b in old.data.bones if b.name not in mapping]
for b in access:
 parent=b.parent
 while parent and parent.name not in mapping:parent=parent.parent
 transforms[b.name]=transforms[parent.name] if parent else Matrix.Identity(4)
# Bring across wing/cloth chains so their meshes remain skinned to one complete rig.
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in access:
 n=r.data.edit_bones.new(b.name);t=transforms[b.name];n.head=t@b.head_local;n.tail=t@b.tail_local;n.align_roll(t.to_3x3()@b.matrix_local.to_3x3().col[2]);mapping[b.name]=n.name
for b in access:
 if b.parent:r.data.edit_bones[mapping[b.name]].parent=r.data.edit_bones[mapping[b.parent.name]]
bpy.ops.object.mode_set(mode='OBJECT')
# Actual neutral body surface gives a minimum armor clearance, including helmet and joint coverage.
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bvh=BVHTree.FromPolygons([v.co for v in me.vertices],[list(p.vertices) for p in me.polygons]);ev.to_mesh_clear()
added=[];skipped=[];fitcounts=0;largest=0
exclude=('R26_','R00_','R01_NeckFlexibleUnderlayer','R01_R17_NeckArticulation','R20_')
for o in dst.objects:
 if not o or o.type!='MESH' or not o.vertex_groups:continue
 if o.name.startswith(exclude) or 'Underbody' in o.name or 'FlexibleUnderlayer' in o.name:
  skipped.append(o.name);continue
 if not all(g.name in mapping for g in o.vertex_groups):skipped.append(o.name);continue
 s.collection.objects.link(o);world=(old.matrix_basis @ o.matrix_parent_inverse @ o.matrix_basis) if o.parent==old else o.matrix_basis.copy();o.data=o.data.copy();groupnames={g.index:g.name for g in o.vertex_groups}
 fit=o.name.startswith('R') and not o.name.startswith('R01_R8_')
 gold=all('Gold' in m.name or 'Gilt' in m.name for m in o.data.materials if m)
 clearance=.018 if gold else .014
 if o.name.startswith(('R02_CurvedBreastShell','R05_ThighArmor','R23_AbdominalLame')):
  bpy.context.view_layer.objects.active=o
  m=o.modifiers.new('Fitting subdivisions','SUBSURF');m.subdivision_type='SIMPLE';m.levels=2
  while o.modifiers.find(m.name)>0:bpy.ops.object.modifier_move_up(modifier=m.name)
  bpy.ops.object.modifier_apply(modifier=m.name)
 for v in o.data.vertices:
  p=world@v.co;weight=sum(g.weight for g in v.groups)
  q=sum((transforms[groupnames[g.group]]@p*g.weight for g in v.groups),Vector())/weight if weight else p
  if fit:
   hit,normal,index,dist=bvh.find_nearest(q)
   signed=(q-hit).dot(normal)
   if signed<clearance:
    d=clearance-signed;q+=normal*d;fitcounts+=1;largest=max(largest,d)
  v.co=q
 o.parent=r;o.matrix_parent_inverse=Matrix.Identity(4);o.matrix_world=Matrix.Identity(4);o.hide_render=False;o.hide_viewport=False
 for mod in list(o.modifiers):
  if mod.type=='ARMATURE':mod.object=r
 for g in o.vertex_groups:g.name=mapping[groupnames[g.index]]
 added.append(o.name)
# Add a closed, angular face visor and toe coverage on the real new body.
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];goldmat=bpy.data.materials['R3_Wings_AntiqueGold']
def part(name,vs,fs,mat,bone,thickness=.003):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);ob.parent=r;me.materials.append(mat);ob.vertex_groups.new(name=bone).add(list(range(len(vs))),1,'REPLACE')
 mod=ob.modifiers.new('Plate thickness','SOLIDIFY');mod.thickness=thickness
 mod=ob.modifiers.new('Attachment','ARMATURE');mod.object=r;added.append(name);return ob
zs=[1.965,2.00,2.05,2.092,2.105,2.15,2.20,2.235]
width=[.035,.075,.100,.108,.108,.102,.085,.028]
depth=[.205,.237,.265,.266,.262,.248,.216,.166]
vs=[]
for z,w,d in zip(zs,width,depth):
 for j in range(9):
  u=(j-4)/4;vs.append((u*w,d-.055*abs(u)**1.5,z))
fs=[]
for i in range(len(zs)-1):
 for j in range(8):
  if i==3 and j in [1,2,5,6]:continue
  a=i*9+j;fs.append((a,a+1,a+10,a+9))
part('R35_ClosedVisor',vs,fs,ivory,'head')
ridge=[]
for z,d in zip(zs,depth):ridge.extend([(-.004,d+.004,z),(.004,d+.004,z)])
part('R35_VisorGoldKeel',ridge,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(zs)-1)],goldmat,'head',.002)
# Rounded toe sabatons bridge the toes as forged plates, not individual toe-shaped gloves.
for side,sg in [('L',1),('R',-1)]:
 verts=[];faces=[];N=40;rows=12
 for j in range(rows+1):
  t=j/rows*math.pi/2
  for i in range(N):
   a=i/N*math.tau;verts.append((sg*.205+.077*math.sin(t)*math.cos(a),.155+.150*math.sin(t)*math.sin(a),.020+.078*math.cos(t)))
 for j in range(rows):
  for i in range(N):faces.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
 ob=part('R35_ToeCap_'+side,verts,faces,ivory,'foot.'+side)
 for face in ob.data.polygons:face.use_smooth=True
# Remove imported orphan rig; keep its data only as a provenance-free unused block until purge on save.
bpy.data.objects.remove(old,do_unlink=True)
r.data.pose_position='POSE';s.frame_set(1)
# Native file contains R34 body actions, all fitted armor, and accessory bones for further animation transfer.
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R35_ArmoredAnatomy.blend'))
(out/'Assembly.json').write_text(json.dumps({'source_body':'Paladin_R34_AnimatedAnatomy.blend','source_armor':'Paladin_R27_ArmorCandidate.blend','fitted_meshes':len(added),'added_accessory_bones':len(access),'fitted_vertices':fitcounts,'largest_clearance_displacement_m':largest,'skipped':skipped,'added':added,'scope':'Candidate rest fitting, accessory motion not migrated; no collision acceptance or production replacement'},indent=2));print('R35_ASSEMBLY',len(added),len(access),fitcounts,largest)
r.data.pose_position='REST';s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
# Body/armor proportions first; full wings shown separately, same actual model.
for name in added:
 o=bpy.data.objects[name]
 if name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_')):o.hide_render=True
s.camera.data.ortho_scale=2.9
for label,pos in [('Front',(0,7,1.2)),('ThreeQuarter',(3,7,1.3))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
for name in added:bpy.data.objects[name].hide_render=False
s.camera.data.ortho_scale=6.8;s.render.resolution_x=1600;s.render.resolution_y=1200;s.camera.location=(0,9,1.7);s.camera.rotation_euler=(Vector((0,0,1.7))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/'FullWings.png');bpy.ops.render.render(write_still=True)
