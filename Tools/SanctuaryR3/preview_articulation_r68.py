import bpy
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArticulationRound59/SlideCheck'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R68_IndependentShoulders.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody']
# Same material separation is retained by the existing Unity importer name mapping.
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
for label,action,frame in [('Front',None,1),('Windup','R34_A03_JumpAttack',22),('Jump','R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();center=sum((body.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();shift=center-Vector((0,0,1.15))
 for light in s.objects:
  if light.type=='LIGHT':light.location+=shift
 s.camera.location=center+Vector((2.4 if action else 0,8,.25));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=3.1;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
 for light in s.objects:
  if light.type=='LIGHT':light.location-=shift
