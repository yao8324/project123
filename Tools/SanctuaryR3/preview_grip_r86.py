import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/FingerArmorRound77';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R86_FingerShells.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];source=(P/'Tools/SanctuaryR3/rebuild_fingers_r86.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='preview':exec(ast.get_source_segment(source,node).replace('Vector((1,1,.35))','Vector((1,-.3,-.5))'))
preview('Grip_Side',True)
