import bpy,json,math
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R29_AnatomyRig.blend'))
o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];next(m for m in o.modifiers if m.type=='SUBSURF').show_viewport=False
results={}
for label,rotations in [('Arm',[('upperarm01.L',70),('lowerarm01.L',95)]),('Leg',[('upperleg01.L',65),('lowerleg01.L',-100)])]:
 for b in r.pose.bones:b.matrix_basis.identity()
 for name,d in rotations:
  b=r.pose.bones[name];b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion(b.bone.matrix_local.to_3x3().inverted()@Vector((1,0,0)),math.radians(d))
 bpy.context.view_layer.update();ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();rows=[]
 for e in o.data.edges:
  a,b=e.vertices;old=(o.data.vertices[a].co-o.data.vertices[b].co).length;new=(me.vertices[a].co-me.vertices[b].co).length
  rows.append((new/max(old,1e-8),e.index,old,new))
 results[label]=[]
 for ratio,idx,old,new in sorted(rows,reverse=True)[:8]:
  edge=o.data.edges[idx];results[label].append({'ratio':ratio,'old':old,'new':new,'verts':[{'id':i,'p':list(o.data.vertices[i].co),'weights':{o.vertex_groups[g.group].name:g.weight for g in o.data.vertices[i].groups}} for i in edge.vertices]})
 ev.to_mesh_clear()
out=P/'Docs/KnightFidelity20261108/AnatomyRound20';out.mkdir(parents=True,exist_ok=True);(out/'WeightDiagnosis.json').write_text(json.dumps(results,indent=2));print(json.dumps(results,indent=2))
