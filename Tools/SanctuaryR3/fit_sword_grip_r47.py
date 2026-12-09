import bpy,math,json,numpy as np
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound37';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R46_MotionEnvelope.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];actions=[a for a in bpy.data.actions if a.name.startswith('R34_')];r.animation_data.action=None;r.data.pose_position='POSE'
for b in r.pose.bones:b.matrix_basis.identity()
axis=(r.data.bones['finger2-1.L'].head_local-r.data.bones['finger5-1.L'].head_local).normalized();down=(r.data.bones['finger3-1.L'].tail_local-r.data.bones['finger3-1.L'].head_local).normalized();inward=-down.cross(axis).normalized()
origin=r.data.bones['finger3-1.L'].head_local;u=inward;v=axis.cross(u).normalized();ring=[]
for finger in range(2,6):
 p=r.data.bones[f'finger{finger}-1.L'].head_local.copy();ring.append(p.copy());total=0
 for j,a in enumerate([55,75,45],1):
  b=r.data.bones[f'finger{finger}-{j}.L'];total+=a;p+=Quaternion(axis,math.radians(total))@(b.tail_local-b.head_local);ring.append(p.copy())
coords=np.array([[(p-origin).dot(u),(p-origin).dot(v)] for p in ring]);A=np.column_stack((2*coords[:,0],2*coords[:,1],np.ones(len(coords))));fit=np.linalg.lstsq(A,(coords*coords).sum(axis=1),rcond=None)[0];center=origin+u*float(fit[0])+v*float(fit[1]);rows=[]
for finger in range(2,6):
 bones=[r.data.bones[f'finger{finger}-{j}.L'] for j in range(1,4)];start=bones[0].head_local.copy()
 def positions(angles):
  p=start.copy();total=0;pts=[]
  for b,a in zip(bones,angles):total+=a;p+=Quaternion(axis,math.radians(total))@(b.tail_local-b.head_local);pts.append(p.copy())
  return pts
 targets=[]
 for p in positions([55,75,45]):
  axial=axis*(p-center).dot(axis);radial=p-center-axial;targets.append(center+axial+radial.normalized()*.029)
 def score(angles):
  pts=positions(angles);cost=sum((p-t).length_squared for p,t in zip(pts,targets))
  for a,b in zip([start]+pts,pts):
   for t in [.25,.5,.75,1]:
    d=a.lerp(b,t)-center;radial=d-axis*d.dot(axis);cost+=15*max(0,.025-radial.length)**2
  return cost
 angles=[55,75,45]
 for step in [12,6,2]:
  for repeat in range(3):
   candidates=[]
   for da in [-step,0,step]:
    for db in [-step,0,step]:
     a=max(25,min(85,angles[0]+da));b=max(40,min(95,angles[1]+db));candidates.append([a,b,b*.6])
   angles=min(candidates,key=score)
 for bone,a in zip(bones,angles):
  pb=r.pose.bones[bone.name];pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion(bone.matrix_local.to_3x3().inverted()@axis,math.radians(a))
 rows.append({'finger':finger,'angles':angles})
bpy.context.view_layer.update()
# Thumb opposition toward the index side, while preserving finger lengths.
target=center+axis*.040-inward*.027
for iteration in range(20):
 for name in ['finger1-3.L','finger1-2.L','finger1-1.L']:
  b=r.pose.bones[name];tip=r.pose.bones['finger1-3.L'].tail;a=tip-b.head;c=target-b.head
  if min(a.length,c.length)<1e-6:continue
  q=a.rotation_difference(c)
  if q.angle>math.radians(8):q=Quaternion(q.axis,math.radians(8))
  b.matrix=Matrix.Translation(b.head)@q.to_matrix().to_4x4()@Matrix.Translation(-b.head)@b.matrix;bpy.context.view_layer.update()
# Reorient the existing complete sword around the same measured handle center.
def centroid(o):return sum((o.matrix_world@v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
oldcenter=centroid(bpy.data.objects['S01_LeatherGrip']);oldaxis=(centroid(bpy.data.objects['S01_GoldCrossguard'])-centroid(bpy.data.objects['S01_Pommel'])).normalized();rotation=oldaxis.rotation_difference(axis)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('S01_'):
  inv=o.matrix_world.inverted()
  for vertex in o.data.vertices:vertex.co=inv@(center+rotation@(o.matrix_world@vertex.co-oldcenter))
grip={b.name:b.rotation_quaternion.copy() for b in r.pose.bones if b.name.startswith('finger') and b.name.endswith('.L')}
# Preserve each locomotion action and add the same sword grip to its anatomical fingers.
mods=[(m,m.show_viewport) for o in s.objects for m in o.modifiers]
for m,shown in mods:m.show_viewport=False
for action in actions:
 r.animation_data.action=action
 for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
  s.frame_set(frame)
  for name,q in grip.items():
   b=r.pose.bones[name];b.rotation_mode='QUATERNION';b.rotation_quaternion=q;b.keyframe_insert('rotation_quaternion',frame=frame,group='SwordGrip')
for m,shown in mods:m.show_viewport=shown
r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R47_SwordGrip.blend'))
(out/'Grip.json').write_text(json.dumps({'source':'Paladin_R46_MotionEnvelope.blend','hand':'MakeHuman .L / production right hand','hilt_center_rest_m':list(center),'hilt_axis_rest':list(axis),'finger_angles':rows,'actions':[a.name for a in actions],'scope':'Existing sword repositioned, real anatomical fingers and gauntlet deform together; surface contact and runtime weapon direction verification pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','S02_','C01_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100
hilt=bpy.data.objects['S01_LeatherGrip'];ev=hilt.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();target=sum((hilt.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear()
for label,offset in [('Palm',Vector((1,1,.45))),('Back',Vector((-1,1,.45)))]:
 s.camera.location=target+offset;s.camera.rotation_euler=(target-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.42;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
