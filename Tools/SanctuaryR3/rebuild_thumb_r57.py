"""Rigid thumb phalanx caps replace pose-envelope-distorted soft armor."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound48';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R56_FittedGauntlets.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[];removed=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith(('R56_Gauntlet_finger1','R56_Border_finger1')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();misses=[]
# Infer the dorsal direction from the held hilt in the actual grip pose.
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update()
hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(bpy.context.evaluated_depsgraph_get());hm=ev.to_mesh();hc=sum((hilt.matrix_world@v.co for v in hm.vertices),Vector())/len(hm.vertices);ev.to_mesh_clear();dorsals={}
for idx in range(2,4):
 name='finger1-'+str(idx)+'.L';b=r.data.bones[name];skin=r.pose.bones[name].matrix@b.matrix_local.inverted();center=skin@((b.head_local+b.tail_local)*.5);axis=skin.to_3x3()@(b.tail_local-b.head_local).normalized();d=center-hc;d-=axis*d.dot(axis);dorsals[idx]=skin.to_3x3().inverted()@d.normalized()
r.data.pose_position='REST';bpy.context.view_layer.update()
for side,sg in [('L',1),('R',-1)]:
 for idx in range(2,4):
  bone='finger1-'+str(idx)+'.'+side;b=r.data.bones[bone];a=b.head_local.copy();end=b.tail_local.copy();axis=(end-a).normalized();dorsal=dorsals[idx].copy();dorsal.x*=sg;dorsal=(dorsal-axis*dorsal.dot(axis)).normalized();cross=axis.cross(dorsal).normalized()
  def cap(u,v):
   angle=(2*u-1)*1.05;t=.13+.73*v;c=a.lerp(end,t);direction=dorsal*math.cos(angle)+cross*math.sin(angle);hit,n,i,d=tree.ray_cast(c,direction,.07)
   if hit is None:misses.append((bone,u,v));radius=.011
   else:radius=(hit-c).length
   return c+direction*(radius+.0045)
  name='R57_Thumb_'+side+str(idx);patch(name,cap,24,20,ivory,bone,.0015,True)
  for u in [0,1]:tube(name+'_Side'+str(u),[cap(u,j/20) for j in range(21)],.00065,gold,bone)
  for v in [0,1]:tube(name+'_Rim'+str(v),[cap(j/24,v) for j in range(25)],.00065,gold,bone)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R57_RigidThumb.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R56_FittedGauntlets.blend','removed':removed,'added':added,'raycast_misses':len(misses),'misses_by_bone':{b:sum(m[0]==b for m in misses) for b in set(m[0] for m in misses)},'scope':'Rigid thumb caps, no vertex push fitting; actual open/closed hand contact review required'},indent=2));print('THUMB',len(added),'misses',len(misses),flush=True)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S02_','C01_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update();hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(bpy.context.evaluated_depsgraph_get());mm=ev.to_mesh();target=sum((hilt.matrix_world@v.co for v in mm.vertices),Vector())/len(mm.vertices);ev.to_mesh_clear()
for label,offset in [('GripOuter',(1,1,.45)),('GripInner',(-1,1,.45))]:
 s.camera.location=target+Vector(offset);s.camera.rotation_euler=(target-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.36;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('S01_'):o.hide_render=True
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();center=Vector((.49,.03,1.10));s.camera.location=center+Vector((2,1,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.32;s.render.filepath=str(out/'OpenHand.png');bpy.ops.render.render(write_still=True)
