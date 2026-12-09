"""Right-hand grip around a measured 36 mm hilt; continuous black body remains visible."""
import bpy,math,json,numpy as np
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R30_AnatomyRig.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];out=P/'Docs/KnightFidelity20261108/AnatomyRound22';out.mkdir(parents=True,exist_ok=True)
for b in r.pose.bones:b.matrix_basis.identity()
axis=(r.data.bones['finger2-1.R'].head_local-r.data.bones['finger5-1.R'].head_local).normalized()
down=(r.data.bones['finger3-1.R'].tail_local-r.data.bones['finger3-1.R'].head_local).normalized()
normal=down.cross(axis).normalized()
if normal.x<0:normal=-normal
# Fit a shared handle axis to a naturally curled hand before optimizing contact.
ringpts=[]
for finger in range(2,6):
 p=r.data.bones[f'finger{finger}-1.R'].head_local.copy();ringpts.append(p.copy());total=0
 for j,a in enumerate([55,75,45],1):
  b=r.data.bones[f'finger{finger}-{j}.R'];total+=a;p+=Quaternion(-axis,math.radians(total))@(b.tail_local-b.head_local);ringpts.append(p.copy())
u=normal;v=axis.cross(u).normalized();origin=r.data.bones['finger3-1.R'].head_local
coords=np.array([[(p-origin).dot(u),(p-origin).dot(v)] for p in ringpts]);A=np.column_stack((2*coords[:,0],2*coords[:,1],np.ones(len(coords))));rhs=(coords*coords).sum(axis=1);fit=np.linalg.lstsq(A,rhs,rcond=None)[0]
center=origin+u*float(fit[0])+v*float(fit[1])+normal*.025
radius=.018
# Hilt dimensions are explicit; this is a grip-fitting prop, not a new final sword design.
bpy.ops.mesh.primitive_cylinder_add(vertices=48,radius=radius,depth=.24,location=center)
hilt=bpy.context.object;hilt.name='R32_GripCalibrationHilt';hilt.rotation_euler=Vector((0,0,1)).rotation_difference(axis).to_euler();bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
for vertex in hilt.data.vertices:vertex.co-=normal*vertex.co.dot(normal)/3
mat=bpy.data.materials.new('R32_GripLeather');mat.diffuse_color=(.12,.038,.018,1);mat.use_nodes=True;bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=mat.diffuse_color;bs.inputs['Roughness'].default_value=.75;hilt.data.materials.append(mat)
for f in hilt.data.polygons:f.use_smooth=True
hilt.parent=r;hilt.vertex_groups.new(name='wrist.R').add(list(range(len(hilt.data.vertices))),1,'REPLACE');hilt.modifiers.new('Attached to palm','ARMATURE').object=r
s.camera.data.ortho_scale=.40;s.render.resolution_x=1200;s.render.resolution_y=1200;s.cycles.samples=32
viewtarget=center+Vector((0,0,.028))
def render(label,offset):
 s.camera.location=viewtarget+Vector(offset);s.camera.rotation_euler=(viewtarget-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
render('OpenHand',(1,.65,.20))
rows=[]
for finger in range(2,6):
 bones=[r.data.bones[f'finger{finger}-{j}.R'] for j in range(1,4)];origin=bones[0].head_local.copy();directions=[b.tail_local-b.head_local for b in bones]
 def positions(angles):
  pts=[];p=origin.copy();total=0
  for a,d in zip(angles,directions):total+=a;p=p+Quaternion(-axis,math.radians(total))@d;pts.append(p.copy())
  return pts
 initial=positions([55,75,45]);targets=[]
 for p in initial:
  axial=axis*(p-center).dot(axis);radial=p-center-axial
  targets.append(center+axial+radial.normalized()*.030)
 def score(angles):
  pts=positions(angles);value=sum((p-t).length_squared for p,t in zip(pts,targets))
  for a,b in zip([origin]+pts,pts):
   for f in [.25,.5,.75,1]:
    p=a.lerp(b,f);d=p-center-axis*(p-center).dot(axis);value+=20*max(0,.025-d.length)**2
  return value
 angles=[55.,75.,45.]
 for step in [15,7,3,1]:
  for iteration in range(4):
   choices=[]
   for da in [-step,0,step]:
    for db in [-step,0,step]:
     a=max(25,min(80,angles[0]+da));b=max(45,min(95,angles[1]+db));candidate=[a,b,b*.60];choices.append((score(candidate),candidate))
   angles=min(choices,key=lambda q:q[0])[1]
 for bone,angle in zip(bones,angles):
  pb=r.pose.bones[bone.name];pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion(bone.matrix_local.to_3x3().inverted()@(-axis),math.radians(angle))
 rows.append({'finger':finger,'flex_degrees':angles,'score':score(angles)})
bpy.context.view_layer.update()
# Oppose the thumb toward the index side of the same hilt using bounded CCD steps.
target=center+axis*.046+normal*.026
for iteration in range(28):
 for name in ['finger1-3.R','finger1-2.R','finger1-1.R']:
  b=r.pose.bones[name];tip=r.pose.bones['finger1-3.R'].tail.copy();a=tip-b.head;c=target-b.head
  if a.length<1e-6 or c.length<1e-6:continue
  q=a.rotation_difference(c)
  if q.angle>math.radians(10):q=Quaternion(q.axis,math.radians(10))
  b.matrix=Matrix.Translation(b.head)@q.to_matrix().to_4x4()@Matrix.Translation(-b.head)@b.matrix;bpy.context.view_layer.update()
thumb_error=(r.pose.bones['finger1-3.R'].tail-target).length
# Store a reusable finger-only action; neutral and grip can be inspected on the timeline.
r.animation_data_create();action=bpy.data.actions.new('R32_RightHand_Grip');r.animation_data.action=action;action.use_fake_user=True
for b in r.pose.bones:
 if not b.name.startswith('finger') or not b.name.endswith('.R'):continue
 b.rotation_mode='QUATERNION';grip=b.rotation_quaternion.copy();b.rotation_quaternion=Quaternion();b.keyframe_insert('rotation_quaternion',frame=1,group='RightHand');b.rotation_quaternion=grip;b.keyframe_insert('rotation_quaternion',frame=20,group='RightHand');b.keyframe_insert('rotation_quaternion',frame=40,group='RightHand')
s.frame_start=1;s.frame_end=40;s.frame_set(20)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R32_GripStudy.blend'))
render('Grip_Palm',(1,.65,.20));render('Grip_Outer',(-1,.5,.20))
body=bpy.data.objects['R28_ContinuousBlackBody'];ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh();depths=[]
for vertex in mesh.vertices:
 p=body.matrix_world@vertex.co;d=p-center;axial=d.dot(axis)
 if abs(axial)<.12:
  radial=d-axis*axial;other=axis.cross(normal);rho=math.sqrt((radial.dot(normal)/.012)**2+(radial.dot(other)/.018)**2);depth=radial.length*(1/max(rho,1e-6)-1)
  if depth>0:depths.append(depth)
ev.to_mesh_clear()
report={'hilt_cross_section_m':[.024,.036],'sampled_surface_vertices_inside_hilt':len(depths),'maximum_sampled_hilt_penetration_m':max(depths,default=0),'hilt_diameter_m':radius*2,'hilt_length_m':.24,'fingers':rows,'thumb_target_error_m':thumb_error,'scope':'Single-hand fitting study on actual skinned body. Calibration hilt; full sword, attack animation and surface intersection acceptance not completed.'}
(out/'GripStudy.json').write_text(json.dumps(report,indent=2));print('R32_GRIP_STUDY_COMPLETE',report)
