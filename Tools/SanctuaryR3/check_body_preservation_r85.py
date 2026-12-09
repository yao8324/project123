import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2]
def snapshot(file):
 bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/file))
 o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];names={g.index:g.name for g in o.vertex_groups}
 return {'vertices':[tuple(v.co) for v in o.data.vertices],'faces':[tuple(f.vertices) for f in o.data.polygons],'weights':[sorted((names[g.group],g.weight) for g in v.groups) for v in o.data.vertices],'bones':{b.name:[tuple(row) for row in b.matrix_local] for b in r.data.bones}}
a=snapshot('Paladin_R84_ForgedChest.blend');b=snapshot('Paladin_R85_WristClearance.blend');result={key:a[key]==b[key] for key in a};assert all(result.values()),result
(P/'Docs/KnightFidelity20261108/WristForearmRound76/BodyPreservation.json').write_text(json.dumps(result,indent=2));print('BODY_PRESERVED',result)
