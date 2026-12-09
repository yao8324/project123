import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HelmetFitRound72'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R81_FittedHelmet.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig']
source=(P/'Tools/SanctuaryR3/refine_helmet_envelope_r81.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
render('After_Front');render('Helmet_Close',close=True);render('Jump_Check','R34_A03_JumpAttack',25)
