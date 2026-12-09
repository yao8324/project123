import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R81_FittedHelmet.blend'))
r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';rows=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH' or not o.name.startswith(('C01_','R43_','R61_','R56_Gauntlet_Back','R54_Shin')):continue
 pts=[o.matrix_world@v.co for v in o.data.vertices]
 rows.append({'name':o.name,'vertices':len(pts),'bounds':[[round(min(p[i] for p in pts),4),round(max(p[i] for p in pts),4)] for i in range(3)],'mods':[(m.type,getattr(m,'levels',None)) for m in o.modifiers],'groups':[g.name for g in o.vertex_groups]})
print('R82_INSPECT',json.dumps(rows))
