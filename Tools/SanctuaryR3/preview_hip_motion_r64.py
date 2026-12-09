import bpy
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R64_CurvedHipFan.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A03_JumpAttack'];s.frame_set(48);bpy.context.view_layer.update()
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
b=bpy.data.objects['R28_ContinuousBlackBody'];ev=b.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();center=sum((b.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear()
s.camera.location=center+Vector((2.5,7,.5));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.9;s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1300;s.render.resolution_percentage=100;s.render.filepath=str(P/'Docs/KnightFidelity20261108/ArmorRound55/Jump.png');bpy.ops.render.render(write_still=True)
