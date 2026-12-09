"""R91 curved shield and feather relief; keep existing rig, grip and actions."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ShieldWingRound82';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R90_Silhouette.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[];gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];leather=bpy.data.materials.get('R3_Leather_Dark')
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
def render(label,close=False):
 r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';c=Vector((-.392,.22,1.16)) if close else Vector((0,0,1.2));s.camera.data.ortho_scale=1.55 if close else 6.2;s.camera.location=c+Vector((1.8,8,.25));s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
if not os.environ.get('KNIGHT_SKIP_PREVIEWS'):render('Before_Shield',True)
old=bpy.data.objects['S02_IvoryKiteShield'];outline=[v.co.copy() for v in old.data.vertices[1:]];xmin=min(p.x for p in outline);xmax=max(p.x for p in outline);zmin=min(p.z for p in outline);zmax=max(p.z for p in outline);cx=(xmin+xmax)/2;cz=(zmin+zmax)/2
outline=[Vector((cx+(p.x-cx)*.78/(xmax-xmin),0,cz+(p.z-cz)*1.20/(zmax-zmin))) for p in outline];center=Vector((cx,0,cz+.04));bone='lowerarm01.R'
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('S02_IvoryKiteShield','S02_GoldRim','S02_ShieldReinforcingRib','S02_BrokenRingEmblem')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Smooth radial dome, tessellated before thickness; integrated perimeter material.
N=112;M=28
boundary=[]
for k in range(N):
 t=k/N*len(outline);i=int(t);boundary.append(outline[i].lerp(outline[(i+1)%len(outline)],t-i))
def pos(q,p):
 v=center.lerp(p,q);v.y=.19+.14*(v.z-cz)+.12*(1-q*q)+.35*(v.x-cx)+.055;return v
vs=[pos(0,boundary[0])]+[pos(j/M,boundary[k]) for j in range(1,M+1) for k in range(N)];fs=[];mi=[]
for k in range(N):fs.append((0,1+k,1+(k+1)%N));mi.append(0)
for j in range(1,M):
 for k in range(N):
  a=1+(j-1)*N+k;b=1+(j-1)*N+(k+1)%N;c=1+j*N+(k+1)%N;d=1+j*N+k;fs.extend([(a,b,c),(a,c,d)]);mi.extend([1 if j>=M-2 else 0]*2)
o=mesh('S02_R91_DomedShield',vs,fs,ivory,bone,.004,True);o.data.materials.append(gold)
for f,index in zip(o.data.polygons,mi):f.material_index=index
if sum(f.normal.y for f in o.data.polygons)<0:
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
o.modifiers[0].use_even_offset=False
# Cast ornament onto the actual dome, avoiding old floating straight ribs.
from mathutils.bvhtree import BVHTree
tree=BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices],[list(f.vertices) for f in o.data.polygons],all_triangles=True)
def front(x,z,lift=.003):
 h,n,fi,d=tree.ray_cast(Vector((x,2,z)),Vector((0,-1,0)),3)
 if h is None:raise RuntimeError('Shield ornament outside silhouette '+str((x,z)))
 return h+Vector((0,lift,0))
# Three forged keels, narrow at the point and broader toward the shoulder.
for k in [-1,0,1]:
 def ridge(u,t):
  z=cz-.48+t*.96;xc=cx+k*(.025+.16*t);width=.009*(.3+.7*math.sin(math.pi*t));q=2*u-1;p=front(xc+q*width,z,.003+.009*(1-q*q)*math.sin(math.pi*t));return p
 patch('S02_R91_Rib_'+str(k),ridge,8,48,gold,bone,.002,True)
# Broken ring emblem follows the curve, with a broad metallic section.
for idx,(a,b) in enumerate([(20,160),(200,340)]):
 def band(u,t):
  angle=math.radians(a+(b-a)*t);radius=.17+(u-.5)*.022;return front(cx+radius*math.cos(angle),cz+.02+radius*math.sin(angle),.017+.003*math.sin(math.pi*u))
 patch('S02_R91_SealRing_'+str(idx),band,8,64,gold,bone,.003,True)
# Keep the held grip fixed; extend its existing mounts to the new canted shield back.
for idx,name in enumerate(['S02_R12_GripMount','S02_R12_GripMount.001']):
 mount=bpy.data.objects[name];points=[v.co.copy() for v in mount.data.vertices];c=sum(points,Vector())/len(points);c.y=max(p.y for p in points);end=front(c.x,c.z,-.010);tube('S02_R91_MountExtension_'+str(idx),[c,c.lerp(end,.5),end],.010,gold,bone)
# Small edge bosses give the shield a forged construction without extra free-floating trim.
for k in range(0,N,7):
 c=pos(.955,boundary[k]);c.y+=.003
 bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=.007,location=c);boss=bpy.context.object;boss.name='S02_R91_Rivet_'+str(k);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);boss.parent=r;boss.data.materials.append(gold);boss.vertex_groups.new(name=bone).add(list(range(len(boss.data.vertices))),1,'REPLACE');boss.modifiers.new('Bone attachment','ARMATURE').object=r
 for f in boss.data.polygons:f.use_smooth=True
 added.append(boss.name)
# Raise the existing feather relief coherently across its surface, quill and edge.
wings=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R48Feather_'):continue
 b=r.data.bones.get(o.name)
 if not b:continue
 a=b.head_local;axis=b.tail_local-a;direction=axis.normalized();cross=Vector((-direction.z,0,direction.x)).normalized();layer=o.name.split('_')[2];width={'Primary':.096,'Secondary':.072,'Covert':.055}[layer]
 for v in o.data.vertices:
  t=max(0,min(1,(v.co-a).dot(axis)/axis.length_squared));middle=a.lerp(b.tail_local,t)+Vector(((1 if '_R_' in o.name else -1)*.045*math.sin(math.pi*t),.025*math.sin(math.pi*t),-.025*math.sin(math.pi*t)));q=max(-1,min(1,(v.co-middle).dot(cross)/max(.003,width*math.sin(math.pi*t)**.70*(1-.20*t))));shape=math.sin(math.pi*t)*max(0,1-q*q)
  v.co.y+=.012*shape+.0012*shape*(.5+.5*math.cos(math.tau*24*(t-.10*abs(q))))
 wings.append(o.name)
for name in added:
 o=bpy.data.objects[name];uv=o.data.uv_layers.new(name='UVMap')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p.x/.25,p.z/.25)
 bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),name
# Hold the shield in front of the torso instead of swinging it through the legs.
# Only the native right arm (Unity left shield arm) rotation channels are replaced.
guard_records=[]
for action in [a for a in bpy.data.actions if a.name.startswith('R34_')]:
 r.data.pose_position='POSE';r.animation_data.action=action;s.frame_set(1);bpy.context.view_layer.update();targets={}
 for name in ['upperarm01.R','upperarm02.R','lowerarm01.R','lowerarm02.R','wrist.R']:
  pb=r.pose.bones.get(name)
  if not pb:continue
  q=pb.rotation_quaternion.copy();angle=18 if name=='upperarm01.R' else 5 if name=='lowerarm01.R' else 0
  if angle:
   base=pb.matrix.to_quaternion()@q.inverted();q=base.inverted()@Quaternion((1,0,0),math.radians(angle))@base@q
  targets[name]=q.normalized()
 changed=[]
 for layer in action.layers:
  for strip in layer.strips:
   for bag in strip.channelbags:
    for fc in bag.fcurves:
     name=next((n for n in targets if fc.data_path=='pose.bones["'+n+'"].rotation_quaternion'),None)
     if name is None:continue
     for kp in fc.keyframe_points:
      kp.co.y=targets[name][fc.array_index];kp.handle_left.y=kp.co.y;kp.handle_right.y=kp.co.y
     changed.append(fc.data_path+':'+str(fc.array_index))
 guard_records.append({'action':action.name,'rotation_channels':changed})
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();(out/'GuardPoseChanges.json').write_text(json.dumps(guard_records,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R91_ForgedShield.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R90_Silhouette.blend','added':added,'removed':removed,'feathers_changed':wings,'shield_width_m':.78,'shield_height_m':1.20,'dome_rise_m':.12,'shell_thickness_m':.004,'body_changed':False,'shield_arm_guard_rotation_changed':True,'status':'Candidate pending motion and Unity validation'},indent=2))
if not os.environ.get('KNIGHT_SKIP_PREVIEWS'):render('After_Shield',True);render('After_Spread')
print('R91_COMPLETE',len(added),len(wings),flush=True)
