import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R82_DrapedArmor.blend'))
print('R83_PARTS',json.dumps([(o.name,len(o.data.vertices),[m.name for m in o.data.materials]) for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith(('R55_','R80_','R81_','R82_Backhand','R64_','R69_','R63_','R54_'))]))
