import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R83_GiltBands.blend'))
r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';rows=[]
for o in bpy.context.scene.objects:
 if not o.name.startswith('R83_Band_'):continue
 me=o.data;longest=max((me.vertices[e.vertices[0]].co-me.vertices[e.vertices[1]].co).length for e in me.edges)
 if longest>.06:rows.append((o.name,longest,[[min(v.co[i] for v in me.vertices),max(v.co[i] for v in me.vertices)] for i in range(3)]))
print('LONG_BAND_EDGES',json.dumps(rows))
