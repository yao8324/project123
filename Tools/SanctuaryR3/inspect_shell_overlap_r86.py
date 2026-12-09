import bpy,json
from pathlib import Path
from collections import Counter
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R86_FingerShells.blend'));rows=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH' or not o.name.startswith(('R54_Forearm_','R65_UpperArm_')) or not o.name.endswith(('IvoryFront','SteelBack')):continue
 pts=[tuple(round(c,5) for c in v.co) for v in o.data.vertices];c=Counter(pts);faces=Counter(tuple(sorted(pts[i] for i in f.vertices)) for f in o.data.polygons)
 n=len(o.data.vertices)//2;ds=[(o.data.vertices[i].co-o.data.vertices[i+n].co).length for i in range(n)]
 rows.append({'paired_min_thickness_mm':min(ds)*1000,'paired_below_0_1mm':sum(d<.0001 for d in ds),'paired_below_0_5mm':sum(d<.0005 for d in ds),'part':o.name,'vertices':len(pts),'coincident_vertices_10micron':sum(v-1 for v in c.values()),'faces':len(o.data.polygons),'coincident_faces_10micron':sum(v-1 for v in faces.values())})
(P/'Docs/KnightFidelity20261108/FingerArmorRound77/ShellOverlapInspection.json').write_text(json.dumps(rows,indent=2));print('OVERLAP',rows)
