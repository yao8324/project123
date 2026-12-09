import bpy,json
from mathutils import Vector
r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';rows={}
for o in bpy.context.scene.objects:
 if o.type=='MESH' and o.name.startswith('S01_'):
  pts=[o.matrix_world@v.co for v in o.data.vertices];rows[o.name]={'center':list(sum(pts,Vector())/len(pts)),'min':[min(p[i] for p in pts) for i in range(3)],'max':[max(p[i] for p in pts) for i in range(3)],'groups':[g.name for g in o.vertex_groups]}
print('SWORD',json.dumps(rows));print('HAND',json.dumps({b.name:[list(b.head_local),list(b.tail_local)] for b in r.data.bones if b.name.endswith('.L') and b.name.startswith(('wrist','finger'))}))
