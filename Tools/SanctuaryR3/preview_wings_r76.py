import bpy
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WingRound67'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R76_FanWings.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig']
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1500;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,rest,pos,center,scale in [('Spread',True,(0,8,1.4),(0,0,1.4),5.8),('Folded',False,(0,8,1.2),(0,0,1.2),3.6),('Feather',True,(2,5,1.9),(1.55,-.30,1.9),1.25)]:
 r.data.pose_position='REST' if rest else 'POSE';s.frame_set(1);bpy.context.view_layer.update();s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
