import bpy,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/AnatomyRound24';frames=P/'Logs/R34MotionFrames';frames.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R34_AnimatedAnatomy.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='STUDIO';s.display.shading.color_type='SINGLE';s.display.shading.single_color=(.16,.18,.20);s.display.shading.show_shadows=True;s.display.shading.show_cavity=True;s.display.shading.cavity_type='BOTH';s.display.shading.background_type='WORLD';s.world.color=(.15,.15,.15)
s.render.resolution_x=720;s.render.resolution_y=900;s.render.resolution_percentage=100
for o in bpy.data.objects:
 if o.type in {'EMPTY','ARMATURE'}:o.hide_render=True
floor=bpy.data.objects.get('StudioFloor')
if floor:floor.scale*=20
idx=0
for name,end,scale,cz in [('A01_SlowWalk',67,3.1,1.15),('A02_Dash',58,3.1,1.15),('A03_JumpAttack',97,7.0,3.05)]:
 r.animation_data.action=bpy.data.actions['R34_'+name]
 s.camera.data.ortho_scale=scale;s.camera.location=(3,7,cz+.2);s.camera.rotation_euler=(Vector((0,0,cz))-s.camera.location).to_track_quat('-Z','Y').to_euler()
 for f in range(1,end+1,2):
  s.frame_set(f);bpy.context.view_layer.update()
  center=r.pose.bones['root'].matrix.translation.copy();center.z=cz
  s.camera.location=center+Vector((3,7,.2));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler()
  s.render.filepath=str(frames/('%04d.png'%idx));bpy.ops.render.render(write_still=True);idx+=1
print('R34_MOTION_FRAMES',idx)
