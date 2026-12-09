import bpy
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R37_Articulated.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE'
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1300;s.render.resolution_percentage=100;s.camera.data.ortho_scale=2.9
for label,action,frame in [('Dash','R34_A02_Dash',24),('Jump','R34_A03_JumpAttack',48)]:
 r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();center=r.pose.bones['root'].matrix.translation.copy();center.z-=.05
 s.camera.location=center+Vector((3,7,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();lights=[]
 for o in s.objects:
  if o.type=='LIGHT':lights.append((o,o.location.copy()));o.location+=Vector((center.x,center.y,max(0,center.z-1.2)))
 s.render.filepath=str(P/'Docs/KnightFidelity20261108/ArmorRound27'/(label+'.png'));bpy.ops.render.render(write_still=True)
 for o,p in lights:o.location=p
