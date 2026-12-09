import bpy,math,json,ast
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/DetailRound42';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R50_FeatherLayers.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';gold=bpy.data.materials['R3_Wings_AntiqueGold'];made=[]
source=(P/'Tools/SanctuaryR3/rebuild_silhouette_r41.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','tube']:exec(ast.get_source_segment(source,node))
feathers=[b for b in r.data.bones if b.name.startswith('R48Feather_')];before=sum(o.type=='MESH' for o in s.objects)
for b in feathers:
 root=b.head_local;axis=b.tail_local-root;length=axis.length;axis.normalize();sg=1 if '_R_' in b.name else -1
 items=[o for o in s.objects if o.type=='MESH' and (o.name==b.name or o.name.startswith(b.name+'_'))]
 for o in items:
  inv=o.matrix_world.inverted()
  for vert in o.data.vertices:
   p=o.matrix_world@vert.co;t=max(0,min(1,(p-root).dot(axis)/length));curve=math.sin(math.pi*t);p+=Vector((sg*.025*curve,.012*curve,.012*curve));vert.co=inv@p
  bpy.context.view_layer.objects.active=o
  for m in list(o.modifiers):
   if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 bpy.ops.object.select_all(action='DESELECT')
 for o in items:o.select_set(True)
 bpy.context.view_layer.objects.active=next(o for o in items if o.name==b.name);bpy.ops.object.join()
 print('MERGED',b.name,flush=True)
# Raised gold embroidered branching motif follows the front surface of the center cloth.
cloth=bpy.data.objects['R43_CentralTabard'];new=[]
def cp(x,z):
 t=max(0,min(1,(1.32-z)/.765));w=.073*(1-.28*t);u=max(-1,min(1,x/w));y=.215+.020*math.sin(math.pi*t)+.010*math.cos(u*math.pi)
 return Vector((x,y+.0035,z))
new.append(tube('R51_TabardStem',[cp(0,1.24-i*.65/64) for i in range(65)],.002,'root'))
for row in range(8):
 z=1.19-row*.072
 for sg in [-1,1]:
  pts=[cp(sg*(.003+.034*t),z+.030*t+.010*math.sin(t*math.pi)) for t in [k/20 for k in range(21)]];new.append(tube(f'R51_TabardBranch_{row}_{sg}',pts,.0013,'root'))
  # Small pointed gilt leaf on the branch tip, with relief curvature.
  start=cp(sg*.025,z+.019);end=cp(sg*.041,z+.052);direction=end-start;cross=Vector((-direction.z,0,direction.x)).normalized();vs=[];fs=[]
  for j in range(13):
   t=j/12;c=start.lerp(end,t);width=.0048*math.sin(math.pi*t)
   for u in [-1,0,1]:vs.append(c+cross*u*width+Vector((0,.002*(1-abs(u))*math.sin(math.pi*t),0)))
  for j in range(12):
   for k in range(2):a=j*3+k;fs.append((a,a+1,a+4,a+3))
  new.append(mesh(f'R51_TabardLeaf_{row}_{sg}',vs,fs,gold,'root',.0008))
# Cloth ornaments inherit the same spatially varying cloth-chain weights.
chains=[b.name for b in r.data.bones if 'Cloth' in b.name and 'Front' in b.name]
for o in new:
 o.vertex_groups.clear()
 for n in chains:o.vertex_groups.new(name=n)
 for v in o.data.vertices:
  vals=[1/(.06+abs(v.co.z-(r.data.bones[n].head_local.z+r.data.bones[n].tail_local.z)*.5))**3 for n in chains];total=sum(vals)
  for n,w in zip(chains,vals):o.vertex_groups[n].add([v.index],w/total,'REPLACE')
# Combine embroidery by material while retaining all cloth vertex groups.
bpy.ops.object.select_all(action='DESELECT')
for o in new:o.select_set(True)
bpy.context.view_layer.objects.active=new[0];bpy.ops.object.join();new[0].name='R51_TabardEmbroidery'
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R51_SurfaceDetail.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R50_FeatherLayers.blend','mesh_objects_before':before,'mesh_objects_after':sum(o.type=='MESH' for o in s.objects),'feather_meshes':len(feathers),'cloth_ornament':'central raised gold stem, eight mirrored branch pairs, sixteen pointed leaves','scope':'Whole appearance candidate; pose contact and Unity verification pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1200;s.render.resolution_percentage=100
for label,rest,scale,pos,center in [('Spread',True,6,(0,8,1.35),(0,0,1.35)),('Folded',False,3.4,(0,8,1.25),(0,0,1.2)),('Tabard',True,1.0,(.3,5,.98),(0,.2,.96))]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
