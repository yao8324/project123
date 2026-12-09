"""Rebuild the reference's pointed slit visor and coherent sabatons on the anatomical body."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound29';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R37_Articulated.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST'
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];black=bpy.data.materials['R3_Visor_RecessBlack'];steel=bpy.data.materials['R3_Armor_ShadowSteel'];removed=[];added=[]
for o in list(s.objects):
 if o.type=='MESH' and ((o.name.startswith('R01_') and not o.name.startswith('R01_R8_')) or o.name.startswith(('R35_ClosedVisor','R35_VisorGoldKeel','R35_ToeCap','R06_'))):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
def mesh(name,vs,fs,mat,bone,thick=0,smooth=False):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(mat);o.vertex_groups.new(name=bone).add(list(range(len(vs))),1,'REPLACE')
 for f in me.polygons:f.use_smooth=smooth
 if thick:
  m=o.modifiers.new('Forged thickness','SOLIDIFY');m.thickness=thick;m.offset=-1
 o.modifiers.new('Bone attachment','ARMATURE').object=r;added.append(name);return o
def patch(name,fn,nu,nv,mat,bone,thick=.003,smooth=False):
 vs=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(nu+1)];fs=[]
 for j in range(nv):
  for i in range(nu):a=j*(nu+1)+i;fs.append((a,a+1,a+nu+2,a+nu+1))
 return mesh(name,vs,fs,mat,bone,thick,smooth)
def tube(name,points,radius,mat,bone):
 vs=[];fs=[];N=8;pts=[Vector(p) for p in points]
 for i,p in enumerate(pts):
  d=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized();u=d.cross(Vector((0,1,0)))
  if u.length<.01:u=d.cross(Vector((1,0,0)))
  u.normalize();v=d.cross(u)
  for k in range(N):vs.append(p+radius*(u*math.cos(k*math.tau/N)+v*math.sin(k*math.tau/N)))
 for i in range(len(pts)-1):
  for k in range(N):fs.append((i*N+k,i*N+(k+1)%N,(i+1)*N+(k+1)%N,(i+1)*N+k))
 fs.extend([tuple(reversed(range(N))),tuple((len(pts)-1)*N+k for k in range(N))]);return mesh(name,vs,fs,mat,bone,smooth=True)
profile=[(1.94,.065,.214,-.055),(2.00,.099,.256,-.10),(2.08,.122,.266,-.13),(2.16,.122,.253,-.14),(2.22,.109,.212,-.13),(2.27,.073,.151,-.09),(2.315,.002,.040,.036)]
def interp(z,rows):
 for a,b in zip(rows,rows[1:]):
  if z<=b[0]:
   t=max(0,min(1,(z-a[0])/(b[0]-a[0])));return [x+(y-x)*t for x,y in zip(a[1:],b[1:])]
 return list(rows[-1][1:])
def hp(a,z,inset=0):
 w,front,back=interp(z,profile);cy=(front+back)/2;depth=(front-back)/2
 return Vector(((w-inset)*math.sin(a),cy+(depth-inset)*math.cos(a),z))
def brow(a):return 2.126+.032*abs(math.sin(a))+.018*max(0,-math.cos(a))
# Recessed shell covers the real head behind the dark T-shaped visor opening.
patch('R39_VisorRecess',lambda u,v:hp(u*math.tau,1.945+v*.365,.004),72,36,black,'head',.002,True)
edge=.155
patch('R39_CheekAndRearShell',lambda u,v:hp(edge+u*(math.tau-2*edge),(1.948+.036*abs(math.sin(edge+u*(math.tau-2*edge)))+.025*(1-math.cos(edge+u*(math.tau-2*edge))))*(1-v)+brow(edge+u*(math.tau-2*edge))*v),80,20,ivory,'head',.004,True)
patch('R39_PointedCrown',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+(.014 if math.cos(u*math.tau)>0 else -.003))*(1-v)+2.315*v),80,28,ivory,'head',.004,True)
for sg in [-1,1]:
 a=sg*edge
 tube('R39_VisorGoldEdge_'+str(sg),[hp(a,1.952+t*(brow(a)-1.952)) for t in [i/32 for i in range(33)]],.0028,gold,'head')
 tube('R39_BrowGold_'+str(sg),[hp(sg*(edge+(1.25-edge)*i/40),brow(sg*(edge+(1.25-edge)*i/40))+.015) for i in range(41)],.0028,gold,'head')
 # Sweeping crown ribs give the forehead a pointed, layered profile.
 tube('R39_CrownRib_'+str(sg),[hp(sg*(.74*(1-i/40)),2.16+.15*i/40) for i in range(41)],.0023,gold,'head')
 # Restrained branching engraved relief on the forehead plates.
 for k in range(3):
  z=2.19+k*.026
  tube('R39_CrownLeaf_'+str(sg)+'_'+str(k),[hp(sg*(.20+.38*t),z+.020*math.sin(t*math.pi)) for t in [i/16 for i in range(17)]],.0013,gold,'head')
tube('R39_CenterCrest',[hp(0,2.146+i*.169/40)+Vector((0,.003,0)) for i in range(41)],.0033,gold,'head')
# A single foot shell replaces both the distorted old shoes and the duplicate toe covers.
rows=[(-.115,.045,.073),(-.07,.056,.127),(.00,.064,.177),(.065,.072,.155),(.13,.077,.129),(.20,.074,.104),(.27,.060,.078),(.32,.025,.045),(.335,.006,.025)]
for side,sg in [('L',1),('R',-1)]:
 bone='foot.'+side
 def foot(u,v):
  y=rows[0][0]+(rows[-1][0]-rows[0][0])*v;w,h=interp(y,rows);a=u*math.pi
  return Vector((sg*.205+w*math.cos(a),y,.016+(h-.016)*math.sin(a)))
 patch('R39_SabatonShell_'+side,foot,28,48,ivory,bone,.004,True)
 # Closed sole with a clean heel-to-toe silhouette.
 outline=[(sg*.205+w,y) for y,w,h in rows]+[(sg*.205-w,y) for y,w,h in reversed(rows)];N=len(outline)
 vs=[(x,y,z) for z in [.002,.018] for x,y in outline];fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
 mesh('R39_ClosedSole_'+side,vs,fs,steel,bone)
 for k,y in enumerate([.035,.095,.16,.225,.28]):
  v=(y-rows[0][0])/(rows[-1][0]-rows[0][0])
  tube('R39_SabatonGold_'+side+str(k),[foot(i/32,v)+Vector((0,0,.002)) for i in range(33)],.0017,gold,bone)
 # Seal the toe and heel ends of the upper shell.
 for v in [0,1]:
  pts=[foot(i/28,v) for i in range(29)];mesh('R39_SabatonEnd_'+side+str(v),pts,[tuple(range(len(pts)))],ivory,bone,.003)
# Fit the evaluated new shells to the real anatomical envelope at the ankle and rear head.
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bodypoints=[body.matrix_world@v.co for v in me.vertices];bodyfaces=[list(f.vertices) for f in me.polygons];groupnames={g.index:g.name for g in body.vertex_groups};bodyweights=[{groupnames[g.group]:g.weight for g in v.groups if g.weight>1e-6} for v in me.vertices];tree=BVHTree.FromPolygons(bodypoints,bodyfaces);ev.to_mesh_clear()
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for mod in list(o.modifiers):
  if mod.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=mod.name)
 for vert in o.data.vertices:
  p=o.matrix_world@vert.co
  for iteration in range(6):
   hit,n,i,d=tree.find_nearest(p)
   if (p-hit).dot(n)>=.003:break
   p=hit+n*.0031
  vert.co=o.matrix_world.inverted()@p
 o.data.update()
 # The upper sabaton follows the anatomical ankle transition rather than a rigid foot pivot.
 if name.startswith(('R39_SabatonShell','R39_SabatonGold','R39_SabatonEnd')):
  o.vertex_groups.clear()
  for vert in o.data.vertices:
   hit,n,face,d=tree.find_nearest(o.matrix_world@vert.co);ids=bodyfaces[face];factors=[1/max((bodypoints[i]-hit).length,.00001)**2 for i in ids];total=sum(factors);weights={}
   for i,f in zip(ids,factors):
    for key,w in bodyweights[i].items():weights[key]=weights.get(key,0)+f/total*w
   weights={key:w for key,w in weights.items() if w>1e-5};total=sum(weights.values())
   for key,w in weights.items():
    group=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);group.add([vert.index],w/total,'REPLACE')
r.data.pose_position='POSE';s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R39_HeadFeet.blend'))
(out/'Geometry.json').write_text(json.dumps({'removed':removed,'added':added,'source':'Paladin_R37_Articulated.blend','helmet_height_range_m':[1.94,2.315],'foot_length_m':.45,'scope':'Head/feet geometry only; body, weights of other parts and animation actions retained'},indent=2));print('R39_GEOMETRY',len(removed),len(added))
r.data.pose_position='REST';s.cycles.samples=32;s.render.resolution_x=1200;s.render.resolution_y=1300;s.render.resolution_percentage=100
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_')):o.hide_render=True
for label,pos,center,scale in [('Helmet',(1.2,3,2.2),(0,.05,2.12),.65),('Boots',(1.4,3,.65),(0,.07,.15),.92),('FullBody',(2.5,7,1.3),(0,0,1.15),2.85)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
