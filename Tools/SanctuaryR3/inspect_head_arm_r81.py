import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R80_ArmorMass.blend'))
r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';bpy.context.view_layer.update();o=bpy.data.objects['R28_ContinuousBlackBody'];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();ps=[o.matrix_world@v.co for v in me.vertices];d={}
for z in [1.94,1.98,2.02,2.06,2.10,2.14,2.18,2.195]:
 a=[p for p in ps if abs(p.z-z)<.012];d[str(z)]=[[min(p[i] for p in a),max(p[i] for p in a)] for i in range(3)] if a else []
ev.to_mesh_clear();d['objects']=[(o.name,len(o.data.vertices),[g.name for g in o.vertex_groups]) for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith(('R65','R74','R69'))]
print('INSPECT_R81',json.dumps(d))
