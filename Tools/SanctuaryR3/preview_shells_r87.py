import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ShellThicknessRound78';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R87_SolidArms.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];source=(P/'Tools/SanctuaryR3/restore_shell_thickness_r87.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='preview':exec(ast.get_source_segment(source,node))
preview('After_Close');preview('After_Raised',13)
