import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/LayeredLegsRound85'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R94_LayeredLegs.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig']
source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
for o in s.objects:
 if o.name.startswith('R91_Grip'):o.hide_render=True
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
for o in s.objects:
 if o.type=='MESH' and o.parent==r and o.name!='R28_ContinuousBlackBody':o.hide_render=True
render('Body_Front');render('Body_Quarter',True)
print('R94_PREVIEW_COMPLETE')
