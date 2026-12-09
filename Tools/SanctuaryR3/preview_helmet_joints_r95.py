import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HelmetJointRound86'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R95_HelmetJoints.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig']
source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
for o in s.objects:
 if o.name.startswith('R91_Grip'):o.hide_render=True
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update()
s.camera.data.ortho_scale=1.12;center=Vector((0,.03,1.80));s.camera.location=center+Vector((2.0,8,0));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/'UpperBody_Detail.png');bpy.ops.render.render(write_still=True)
for o in s.objects:
 if o.type=='MESH' and o.parent==r and o.name!='R28_ContinuousBlackBody':o.hide_render=True
render('Body_Front');render('Body_Quarter',True)
print('R95_PREVIEW_COMPLETE')
