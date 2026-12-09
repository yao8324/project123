import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ShieldWingRound82';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R91_ForgedShield.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];source=(P/'Tools/SanctuaryR3/forge_shield_wings_r91.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
render('After_Shield',True);render('After_Spread')
r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(24);bpy.context.view_layer.update();c=Vector((0,0,1.2));s.camera.data.ortho_scale=3.3;s.camera.location=c+Vector((3,8,.2));s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/'Guard_Walk.png');bpy.ops.render.render(write_still=True)
