"""Anatomy-shaped forearm and shin armor with continuous curved sections."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound56';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R64_CurvedHipFan.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];steel=bpy.data.materials['R3_Armor_ShadowSteel'];added=[];removed=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith(('R03_R16_Rerebrace','R03_R16_FittedRerebrace','R03_R10_PointElbow','R03_ElbowWingGold','R03_ElbowArticulatedWing')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(points,faces);ev.to_mesh_clear();misses=[]
for side in ['L','R']:
 for label,start,end,clearance in [('UpperArm','upperarm01','lowerarm01',.012),('Elbow','lowerarm01','wrist',.016)]:
  a=r.data.bones[start+'.'+side].head_local.copy();b=r.data.bones[end+'.'+side].head_local.copy();axis=(b-a).normalized();front=Vector((0,1,0));front=(front-axis*front.dot(axis)).normalized();across=axis.cross(front).normalized()
  def surface(angle,v,offset=0):
   # Pointed upper edge over the joint; higher cut at the back allows flexion.
   lo=.24 if label=='UpperArm' else -.13;hi=.91 if label=='UpperArm' else .18
   if label=='Elbow':
    lo+=.07*abs(math.sin(angle));hi-=.045*abs(math.sin(angle))
   t=lo+(hi-lo)*v;c=a.lerp(b,t);direction=front*math.cos(angle)+across*math.sin(angle);hit,n,i,d=tree.ray_cast(c,direction,.35)
   if hit is None:misses.append((label,side,t,angle));hit=c+direction*.058
   radius=(hit-c).length+clearance+offset
   ridge=(.008 if label=='UpperArm' else .018)*max(0,math.cos(angle))**12*math.sin(math.pi*v)**.5
   return c+direction*(radius+ridge)
  name='R65_'+label+'_'+side;bone=start+'.'+side
  patch(name+'_IvoryFront',lambda u,v:surface(-1.48+2.96*u,v),48,40,ivory,bone,.0035,True)
  if label=='UpperArm':patch(name+'_SteelBack',lambda u,v:surface(1.48+(math.tau-2.96)*u,v,-.002),48,40,steel,bone,.0025,True)
  for angle in [-1.48,1.48]:tube(name+'_GiltSide'+str(angle),[surface(angle,j/40,.002) for j in range(41)],.0024,gold,bone)
  for v in [0,1]:tube(name+'_GiltRim'+str(v),[surface(-1.48+2.96*i/48,v,.002) for i in range(49)],.0024,gold,bone)
  tube(name+'_CentralKeel',[surface(0,.04+.92*j/40,.002) for j in range(41)],.0021,gold,bone)
  for branch in range(1):
   t=.20+branch*.20
   for sg in [-1,1]:tube(name+'_Branch'+str(branch)+str(sg),[surface(sg*.90*(j/24),t+.10*j/24,.002) for j in range(25)],.0013,gold,bone)
# Transfer body weights to the curved shell and matching trim together.
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 # Enforce nearest-normal clearance after radial fitting, including elbow folds.
 for v in o.data.vertices:
  for _ in range(6):
   hit,n,face,d=tree.find_nearest(v.co)
   if (v.co-hit).dot(n)>=.008:break
   v.co=hit+n*.0082
 o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,face,d=tree.find_nearest(v.co);ids=faces[face];factors=[1/max(.001,(points[i]-hit).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,val in weights[vi].items():ws[key]=ws.get(key,0)+w/total*val
  for key,w in ws.items():
   group=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);group.add([v.index],w,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R65_ArticulatedArms.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R64_CurvedHipFan.blend','removed':removed,'added':added,'raycast_misses':len(misses),'scope':'Body-following upper arm shells and compact elbow caps; runtime and motion verification pending'},indent=2));print('LIMB_BUILD',len(added),'raycast misses',len(misses),flush=True)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
for label,action,frame,pos,center,scale in [('Front',None,1,(0,8,1.2),(0,0,1.17),2.7),('Arms',None,1,(1.5,6,1.8),(0,.02,1.65),1.25),('Jump','R34_A03_JumpAttack',48,(3,7,.3),(0,0,1.2),3.1)]:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();shift=Vector()
 if action:
  ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();c=sum((body.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();shift=c-Vector(center);pos=c+Vector(pos);center=c
  for o in s.objects:
   if o.type=='LIGHT':o.location+=shift
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
 for o in s.objects:
  if o.type=='LIGHT':o.location-=shift
