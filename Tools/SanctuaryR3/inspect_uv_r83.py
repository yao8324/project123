import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R82_DrapedArmor.blend'))
rows=[]
for o in bpy.context.scene.objects:
 if o.type=='MESH' and o.name.startswith(('R81_','R82_Backhand','R80_','R76_','C01_Folded','R43_Central')):
  rows.append((o.name,len(o.data.uv_layers),len(o.data.polygons)))
print('UV_AUDIT',json.dumps(rows[:40]));print('MISSING_UV',sum(o.type=='MESH' and not len(o.data.uv_layers) for o in bpy.context.scene.objects))
