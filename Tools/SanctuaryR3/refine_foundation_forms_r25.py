"""R25 core armor forms after skeleton R24: seated pauldrons, shaped chest, tapered thighs.
Stores source mesh data blocks so repeated execution is not cumulative.
"""
import bpy, bmesh, math, json, hashlib
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];path=P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'
bpy.ops.wm.open_mainfile(filepath=str(path));s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig']
assert r.get('foundation_R24'),'Requires the corrected R24 skeleton'
r.data.pose_position='REST';report=[]
shoulders=('R03_LayeredShoulder','R03_ShoulderGold','R03_ShoulderOuter','R03_R11_Shoulder','R21_Shoulder')
chest=('R02_CurvedBreastShell','R02_R16_FittedGiltRelief')
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith(shoulders+chest+('R05_ThighArmor',)):continue
 key='R25Base_'+hashlib.sha1(o.name.encode()).hexdigest()[:12];source=bpy.data.meshes.get(key)
 if source is None:source=o.data.copy();source.name=key;source.use_fake_user=True
 o.data=source.copy();o.data.name='R25Work_'+o.name;inv=o.matrix_world.inverted()
 if o.name.startswith(shoulders):
  for v in o.data.vertices:
   p=o.matrix_world@v.co
   # Lower the full plate/trim assembly together and flatten its excessive upright crown.
   p.z=1.81+(p.z-1.81)*.88-.045
   v.co=inv@p
  report.append({'part':o.name,'change':'Seat shoulder armour lower; compress vertical crown 12%'})
 elif o.name.startswith(chest):
  for v in o.data.vertices:
   p=o.matrix_world@v.co
   dome=math.exp(-((p.z-1.76)/.10)**2)
   p.y+=.014*dome*math.exp(-((abs(p.x)-.105)/.07)**2)-.004*dome*math.exp(-(p.x/.025)**2)
   if p.z>1.845:p.z-=.022*math.exp(-(p.x/.065)**2)*min(1,(p.z-1.845)/.04)
   v.co=inv@p
  report.append({'part':o.name,'change':'Double-curved chest with shallow neck notch; matching gold follows same surface'})
 else:
  bone=next(g.name for g in o.vertex_groups if g.name.startswith('Thigh.'));b=r.data.bones[bone]
  a=b.head_local.copy();end=b.tail_local.copy();axis=(end-a).normalized()
  front=Vector((0,1,0));front=(front-axis*front.dot(axis)).normalized();wide=axis.cross(front).normalized()
  rows=[(-.025,.082,.090),(.10,.094,.100),(.27,.093,.102),(.48,.082,.092),(.71,.069,.078),(.94,.059,.068)]
  verts=[];faces=[];N=48
  for t,rx,ry in rows:
   for k in range(N):
    ang=math.tau*k/N
    # A restrained front keel follows the quadriceps rather than an egg-shaped bulge.
    frontScale=1+.035*max(0,math.sin(ang))**6
    verts.append(inv@(a.lerp(end,t)+wide*rx*math.cos(ang)+front*ry*math.sin(ang)*frontScale))
  for j in range(len(rows)-1):
   for k in range(N):faces.append((j*N+k,j*N+(k+1)%N,(j+1)*N+(k+1)%N,(j+1)*N+k))
  faces.extend([tuple(reversed(range(N))),tuple((len(rows)-1)*N+k for k in range(N))])
  mat=o.data.materials[0];me=bpy.data.meshes.new(o.name+'_R25');me.from_pydata(verts,[],faces);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.materials.append(mat);o.data=me
  for face in me.polygons:face.use_smooth=len(face.vertices)==4
  o.vertex_groups.clear();o.vertex_groups.new(name=bone).add(list(range(len(verts))),1,'REPLACE')
  report.append({'part':o.name,'change':'Closed tapered thigh shell, widest near hip and narrower toward knee','bone':bone,'rows':rows})
# Catch the left/right source-mesh collision that occurred during the first rerun.
for prefix in ['R03_R11_ShoulderShell','R05_ThighArmor']:
 parts=[o for o in s.objects if o.type=='MESH' and o.name.startswith(prefix)]
 assert len(parts)==2,(prefix,len(parts))
 for o in parts:
  bone=next(g.name for g in o.vertex_groups if g.name.startswith(('UpperArm.','Thigh.')))
  xs=[(o.matrix_world@v.co).x for v in o.data.vertices]
  assert min(xs)>0 if bone.endswith('.R') else max(xs)<0,(o.name,bone,min(xs),max(xs))
r.data.pose_position='POSE';r['foundation_forms_R25']=True;bpy.ops.wm.save_as_mainfile(filepath=str(path))
out=P/'Docs/KnightFidelity20261108/FoundationRound15';out.mkdir(parents=True,exist_ok=True)
(out/'Geometry.json').write_text(json.dumps({'scope':'Core forms only; same R24 skeleton and actions','changes':report,'bones':len(r.data.bones)},indent=2))
r.data.pose_position='REST'
clay=bpy.data.materials.get('R24_ReviewClay') or bpy.data.materials.new('R25_Clay');clay.diffuse_color=(.42,.44,.47,1)
for o in s.objects:
 if o.type=='MESH' and o.parent==r:o.hide_render=o.name.startswith(('W01_','W02_','S01_','S02_','R01_R8_','C01_')) or any(k in o.name for k in ['Gilt','Gold','Laurel','Relief','Woven'])
s.view_layers[0].material_override=clay;s.cycles.samples=24;s.render.resolution_x=900;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
for label,pos in [('Front_Clay',(0,6,1.2)),('ThreeQuarter_Clay',(3,6,1.6))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R25_FOUNDATION_FORMS_COMPLETE')
