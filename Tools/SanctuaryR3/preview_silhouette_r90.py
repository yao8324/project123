import bpy,ast
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/SilhouetteRound81'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R90_Silhouette.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig']
import os
source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(source,node))
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',18)
