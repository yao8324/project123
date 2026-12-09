import bpy
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound49';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R58_LayeredWings.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='POSE'
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1200;s.render.resolution_percentage=100
for name,action,frame,offset,scale in [('Folded','R34_A01_SlowWalk',1,(0,8,0),4.3),('FoldedSide','R34_A01_SlowWalk',1,(8,0,0),4.3),('JumpSpread','R34_A03_JumpAttack',48,(0,8,.15),6.0)]:
 r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();center=sum((body.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();shift=center-Vector((0,0,1.17))
 for o in s.objects:
  if o.type=='LIGHT':o.location+=shift
 s.camera.location=center+Vector(offset);s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
 for o in s.objects:
  if o.type=='LIGHT':o.location-=shift
